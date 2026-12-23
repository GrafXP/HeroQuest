using System.Collections.Generic;
using Godot;
using HeroQuest.Dungeon;

namespace HeroQuest.World.Island;

/// <summary>
/// Enemies that belong to a place. They are only there while the hero is near. Whoever falls stays away
/// until the hero has been gone for a while.
/// </summary>
public partial class Den : Node3D
{
    public PackedScene Foe;
    /// <summary>Where they stand, in world space.</summary>
    public Vector3[] Spots;
    public float Wake = 80f, Sleep = 115f, Return = 240f;

    public int Awake { get; private set; }
    /// <summary>Somebody still lives here, awake or not.</summary>
    public bool Standing => _fallen == null || System.Array.Exists(_fallen, gone => !gone);
    private Node3D[] _foes;
    private bool[] _fallen;
    private float _tick, _away;

    public override void _Ready()
    {
        _foes = new Node3D[Spots.Length];
        _fallen = new bool[Spots.Length];
    }

    public override void _PhysicsProcess(double delta)
    {
        if ((_tick -= (float)delta) > 0f) return;
        _tick = .5f;
        if (DungeonDirector.Hero(this) is not { } hero) return;
        float far = hero.GlobalPosition.DistanceTo(GlobalPosition);
        _away = far > Sleep ? _away + .5f : 0f;
        if (_away > Return) System.Array.Clear(_fallen);
        Awake = 0;
        for (int i = 0; i < Spots.Length; i++)
        {
            bool there = _foes[i] != null && IsInstanceValid(_foes[i]);
            if (_foes[i] != null && (!there || _foes[i] is Combat.IHasHealth { Health: <= 0 }))
            {
                _fallen[i] = true;
                if (!there) _foes[i] = null;
            }
            if (there && far > Sleep)
            {
                _foes[i].QueueFree();
                _foes[i] = null;
            }
            else if (_foes[i] == null && !_fallen[i] && far < Wake)
            {
                var foe = _foes[i] = Foe.Instantiate<Node3D>();
                if (foe is Combat.Gnarl gnarl) gnarl.RespawnDelay = 0f;
                foe.Position = ToLocal(Spots[i] + Vector3.Up * .05f);
                foe.Rotation = new Vector3(0, GD.Randf() * Mathf.Tau, 0);
                AddChild(foe);
            }
            if (_foes[i] != null) Awake++;
        }
    }
}
