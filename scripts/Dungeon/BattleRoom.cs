using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>
/// Shuts the entrance, brings in its enemies and opens the exit when all have fallen. The
/// enemies are this node's children in the scene; they are taken out on load and return as
/// fresh copies, so the fight can be repeated after a defeat.
/// </summary>
public partial class BattleRoom : Node3D
{
    [Export] public Vector3 Size = new(12, 5, 12);
    [Export] public NodePath Entrance;
    [Export] public NodePath Exit;
    [Export] public NodePath Seed;
    /// <summary>With a name, a fight that was won stays won.</summary>
    [Export] public string Id = "";

    public bool Running { get; private set; }
    public bool Cleared { get; private set; }
    private readonly List<(PackedScene Scene, Transform3D At)> _roster = new();
    private readonly List<Node3D> _alive = new();
    private PlayerController _hero;
    private float _time;
    private int _spawned;

    public override void _Ready()
    {
        Cleared = Id != "" && Core.GameState.Done.Contains(Id);
        foreach (var child in GetChildren().OfType<CharacterBody3D>().ToArray())
        {
            _roster.Add((GD.Load<PackedScene>(child.SceneFilePath), child.Transform));
            RemoveChild(child);
            child.QueueFree();
        }
        VaultKit.Trigger(this, new BoxShape3D { Size = Size }, Vector3.Up * Size.Y / 2f).BodyEntered += body =>
        {
            if (body is PlayerController { Hearts: > 0 } player) Begin(player);
        };
    }

    private void Begin(PlayerController hero)
    {
        if (Running || Cleared) return;
        Running = true;
        _time = 0f;
        _spawned = 0;
        if (_hero == null) hero.Respawned += Reset;
        _hero = hero;
        GetNodeOrNull<Gate>(Entrance)?.Close();
    }

    public override void _ExitTree()
    {
        if (_hero != null) _hero.Respawned -= Reset;
        _hero = null;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Running) return;
        _time += (float)delta;
        while (_spawned < _roster.Count && _time > .7f + .35f * _spawned) Spawn(_roster[_spawned++]);
        _alive.RemoveAll(e => !IsInstanceValid(e) || e is IHasHealth { Health: <= 0 });
        if (_spawned < _roster.Count || _alive.Count > 0) return;
        Running = false;
        Cleared = true;
        if (Id != "") Core.GameState.Finish(Id);
        GetNodeOrNull<Gate>(Entrance)?.Open();
        GetNodeOrNull<Gate>(Exit)?.Open();
        GetNodeOrNull<GaleSeed>(Seed)?.Reveal();
    }

    private void Spawn((PackedScene Scene, Transform3D At) entry)
    {
        var enemy = entry.Scene.Instantiate<CharacterBody3D>();
        enemy.Transform = entry.At;
        if (enemy is Gnarl gnarl) gnarl.RespawnDelay = 0f;
        AddChild(enemy);
        enemy.ResetPhysicsInterpolation();
        _alive.Add(enemy);
        Fx.Dust(this, enemy.GlobalPosition + Vector3.Up * .05f, 1.4f);
        Sfx.Play("orb_burst", enemy.GlobalPosition + Vector3.Up * .5f, 1f, .7f);
        VaultKit.Shatter(this, enemy.GlobalPosition + Vector3.Up * .5f, VaultKit.Breath, 12, 4f, true);
        var visual = enemy.GetNode<Node3D>("Visual");
        visual.Scale = Vector3.One * .05f;
        visual.CreateTween().TweenProperty(visual, "scale", Vector3.One, .4f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        if (enemy is IProvokable foe) foe.Provoke();
    }

    /// <summary>The hero fell: clear the floor and wait at the door again.</summary>
    private void Reset()
    {
        if (!Running) return;
        Running = false;
        foreach (var enemy in GetChildren().OfType<CharacterBody3D>()) enemy.QueueFree();
        _alive.Clear();
        GetNodeOrNull<Gate>(Entrance)?.Open();
    }
}
