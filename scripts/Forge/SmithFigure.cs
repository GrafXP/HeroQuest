using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;

namespace HeroQuest.Forge;

/// <summary>The warden where nobody fights: he offers something, he works, he sits with a cup.</summary>
public partial class SmithFigure : Node3D
{
    public string Clip = "Idle";
    /// <summary>He is there as long as this holds.</summary>
    public Func<bool> When = () => true;
    /// <summary>Whether the three collars are still on his hammer.</summary>
    public bool Collars = true;
    private AnimationPlayer _anim;
    private StaticBody3D _body;
    private double _beat;

    public override void _Ready()
    {
        var model = GD.Load<PackedScene>("res://assets/characters/smith/smith.glb").Instantiate<Node3D>();
        model.Rotation = new Vector3(0, 0, 0);
        AddChild(model);
        Core.ToonMaterials.ApplyCreature(model, .008f, "Glow");
        foreach (MeshInstance3D mesh in model.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (mesh.Name.ToString().StartsWith("SmithCollar")) mesh.Visible = Collars;
        }
        _anim = model.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        _anim.GetAnimation(Clip).LoopMode = Animation.LoopModeEnum.Linear;
        _anim.Play(Clip);
        _anim.Seek(GD.Randf() * _anim.CurrentAnimationLength);
        AddChild(_body = new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0 });
        _body.AddToGroup("noclimb");
        VaultKit.Cylinder(_body, .7f, 3.2f);
    }

    public override void _PhysicsProcess(double delta)
    {
        bool here = When();
        if (here != Visible)
        {
            Visible = here;
            _body.CollisionLayer = here ? Layers.World : 0u;
        }
        if (!here || Clip != "Work") return;
        // The hammer comes down on frame 24 of 48.
        double now = _anim.CurrentAnimationPosition;
        if (_beat < .8 && now >= .8 && DungeonDirector.Hero(this) is { } hero && hero.GlobalPosition.DistanceTo(GlobalPosition) < 46f) Sfx.Play("anvil_ring", GlobalPosition + Vector3.Up, -4f, (float)GD.RandRange(.94, 1.06));
        _beat = now;
    }
}
