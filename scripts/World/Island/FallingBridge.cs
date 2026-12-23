using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;

namespace HeroQuest.World.Island;

/// <summary>A bridge of planks and ropes, drawn up by whoever crossed it last. When its rope is cut it falls across. The node is the hinge; the bridge reaches along -Z.</summary>
public partial class FallingBridge : Node3D, IMechanism
{
    public float Length = 10f, Width = 1.7f;
    /// <summary>Radians below the level once it is down, and above it while it is up.</summary>
    public float Slope = .1f, Up = 1.32f;
    public Mesh Deck;
    public string Id = "";

    public bool IsDown { get; private set; }
    private AnimatableBody3D _deck;

    public override void _Ready()
    {
        IsDown = GameState.Done.Contains(Id);
        _deck = new AnimatableBody3D { Name = "Deck", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = false, Rotation = new Vector3(IsDown ? -Slope : Up, 0, 0) };
        _deck.AddToGroup("noclimb");
        _deck.AddToGroup("wood");
        VaultKit.Box(_deck, new Vector3(Width, .16f, Length), new Vector3(0, -.08f, -Length / 2f));
        _deck.AddChild(new MeshInstance3D { Mesh = Deck });
        AddChild(_deck);
    }

    public void Set(bool on)
    {
        if (!on || IsDown) return;
        IsDown = true;
        GameState.Finish(Id);
        var tween = CreateTween();
        tween.SetProcessMode(Tween.TweenProcessMode.Physics);
        tween.TweenProperty(_deck, "rotation:x", -Slope, 1.7f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
        // The first contact comes at 4/11 of a bounce curve.
        var land = CreateTween();
        land.TweenInterval(1.7f * 4f / 11f);
        land.TweenCallback(Callable.From(() =>
        {
            var tip = _deck.ToGlobal(new Vector3(0, 0, -Length));
            Sfx.Play("bridge_fall", tip, -2f, 1.2f);
            Fx.Dust(GetParent(), tip, 1.8f);
            DungeonDirector.Rumble(this, .2f, 40f);
        }));
    }
}
