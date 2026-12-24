using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.World.Island;

/// <summary>The iron hatch at the foot of the great chimney. It has a handle on the inside only. Once open it stays open.</summary>
public partial class SootHatch : Node3D, IUsable
{
    private const string Id = "chimney_hatch";
    public Mesh Leaf;
    /// <summary>What there is to say about it from the outside.</summary>
    public string Outside_ = "";
    public bool Open { get; private set; }
    private AnimatableBody3D _leaf;

    /// <summary>The inside lies towards +X.</summary>
    private bool Inside(PlayerController hero) => ToLocal(hero.GlobalPosition).X > .1f;
    private bool _in;
    public string Prompt => _in ? "Push it open" : "Look at it";
    public Vector3 Spot => GlobalPosition + new Vector3(0, .6f, .88f);
    public float Range => 1.9f;
    public bool CanUse(PlayerController hero) { _in = Inside(hero); return !Open; }

    public override void _Ready()
    {
        AddToGroup(IUsable.Group);
        Open = GameState.Done.Contains(Id);
        AddChild(_leaf = new AnimatableBody3D { Name = "Leaf", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = false });
        _leaf.AddToGroup("noclimb");
        VaultKit.Box(_leaf, new Vector3(.18f, 2.3f, 1.76f), new Vector3(0, 1.15f, .88f));
        _leaf.AddChild(new MeshInstance3D { Mesh = Leaf });
        if (Open) _leaf.Rotation = new Vector3(0, -1.9f, 0);
    }

    public void Use(PlayerController hero)
    {
        if (!Inside(hero))
        {
            DungeonDirector.Hud(this)?.Whisper(Outside_);
            return;
        }
        Open = true;
        GameState.Finish(Id);
        Sfx.Play("gate_open", GlobalPosition + Vector3.Up, 0f, 1.2f);
        Fx.Dust(GetParent(), Spot, 1.4f);
        var swing = CreateTween();
        swing.SetProcessMode(Tween.TweenProcessMode.Physics);
        swing.TweenProperty(_leaf, "rotation:y", -1.9f, 1.5f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
    }
}
