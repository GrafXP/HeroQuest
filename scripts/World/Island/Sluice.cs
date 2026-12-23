using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;

namespace HeroQuest.World.Island;

/// <summary>
/// The gate in the dam of the lake. While it is shut, the water pours over the crest. Once somebody has struck the
/// switch far out on its pillar, it rises for good, and the lake sinks to the level of the old river.
/// </summary>
public partial class Sluice : Node3D, IMechanism
{
    public const string Id = "lake_fallen";
    private const float Lift = 3.9f, LiftTime = 6f;

    public Island Island;
    public Mesh Slab;
    /// <summary>The water over the crest, and the one that shoots through the gate.</summary>
    public Node3D Fall, Race;
    public CpuParticles3D Spray, Churn;
    /// <summary>The wheel between the towers, from the foot of the gate.</summary>
    public Vector3 Wheel = new(0, 13f, 0);

    public bool Open { get; private set; }
    private AnimatableBody3D _gate;
    private MeshInstance3D _wheel, _chain;
    private SoundLoop _roar, _grind;
    private float _time;

    public override void _Ready()
    {
        _gate = new AnimatableBody3D { Name = "Gate", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = false };
        _gate.AddToGroup("noclimb");
        VaultKit.Box(_gate, new Vector3(4.7f, 4f, .4f), Vector3.Up * 2f);
        _gate.AddChild(new MeshInstance3D { Mesh = Slab });
        AddChild(_gate);
        _wheel = VaultKit.Make("Cog", this, Wheel);
        _wheel.Scale = Vector3.One * .8f;
        AddChild(_chain = new MeshInstance3D
        {
            Name = "Chain", Mesh = new CylinderMesh { TopRadius = .07f, BottomRadius = .07f, Height = 1f, RadialSegments = 6, Rings = 1, Material = VaultKit.Pigment(new Color("4a4b59"), polish: .5f) },
        });
        _roar = SoundLoop.On(this, "waterfall", 0f, Vector3.Up * 3f, 1.5f);
        _grind = SoundLoop.On(this, "clockwork", 0f, Wheel, .5f);
        _grind.Pitch = _grind.PitchScale = .55f;
        Open = GameState.Done.Contains(Id);
        Raise(Open ? Lift : 0f);
        Flow();
    }

    private void Raise(float high)
    {
        _gate.Position = Vector3.Up * high;
        _wheel.Rotation = new Vector3(0, 0, high / 1.36f);
        float low = high + 3.9f;
        _chain.Position = new Vector3(0, (low + Wheel.Y) / 2f, 0);
        _chain.Scale = new Vector3(1f, Wheel.Y - low, 1f);
    }

    public void Set(bool on)
    {
        if (!on || Open) return;
        Open = true;
        GameState.Finish(Id);
        var move = CreateTween();
        move.SetProcessMode(Tween.TweenProcessMode.Physics);
        move.TweenInterval(1f);
        move.TweenCallback(Callable.From(() =>
        {
            Sfx.Play("bridge_fall", GlobalPosition + Vector3.Up * 8f, 6f, .55f);
            if (DungeonDirector.Hero(this) is { } hero) hero.Rumble(.12f);
            _grind.Level = 1f;
            DungeonDirector.Hud(this)?.Whisper("In the south, iron lets go of iron. The lake begins to fall.");
        }));
        move.TweenMethod(Callable.From<float>(Raise), 0f, Lift, LiftTime).SetTrans(Tween.TransitionType.Sine);
        move.Parallel().TweenCallback(Callable.From(() => Island.Ebb(false))).SetDelay(.8f);
        move.TweenCallback(Callable.From(() =>
        {
            _grind.Level = 0f;
            Sfx.Play("stone_stop", GlobalPosition + Vector3.Up * 8f, 4f, .6f);
        }));
        var end = CreateTween();
        end.TweenInterval(Waters.EbbTime + 2f);
        end.TweenCallback(Callable.From(() => Music.Sting("solved")));
    }

    public override void _Process(double delta)
    {
        if ((_time -= (float)delta) > 0f) return;
        _time = .1f;
        Flow();
    }

    private void Flow()
    {
        if (Land.Current is not { } land) return;
        bool over = land.Lake > Land.LakeFull - .05f, race = Open && _gate.Position.Y > .5f, wild = race && !Island.Waters.Low;
        Fall.Visible = over;
        Spray.Emitting = over || wild;
        Race.Visible = race;
        Churn.Emitting = wild;
        _roar.Level = wild ? 1f : over ? .75f : .3f;
    }
}
