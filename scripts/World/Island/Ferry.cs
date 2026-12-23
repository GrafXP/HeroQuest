using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.World.Island;

/// <summary>
/// A raft on a rope between two landings. Whoever turns its windlass rides to the other side, high above the drowned
/// road. When the lake falls it comes to rest on the ground, wherever it is. It looks along -Z, and one boards it from +X.
/// </summary>
public partial class Ferry : Node3D, IUsable
{
    public const float HalfLong = 2.9f, HalfWide = 2f;
    private const float Speed = 4.3f, Rail = -1.72f;

    /// <summary>Both ends, on the surface of the full lake.</summary>
    public Vector3 From, To;
    public Mesh Hull, Crank;

    /// <summary>0 at the ferry house, 1 at the mill.</summary>
    public float Place { get; private set; }
    public bool Moving { get; private set; }
    /// <summary>There is no water left to carry it.</summary>
    public bool Aground { get; private set; }

    public string Prompt => "Turn the windlass";
    public Vector3 Spot => _deck.ToGlobal(new Vector3(-1.1f, .45f, 0));
    public float Range => 1.7f;
    public bool CanUse(PlayerController hero) => !Moving && !Aground;

    private AnimatableBody3D _deck;
    private Node3D _crank;
    private MeshInstance3D _ahead, _behind;
    private SoundLoop _creak;
    private float _time, _from, _length, _bob;
    private bool _over;

    public override void _Ready()
    {
        AddToGroup(IUsable.Group);
        _length = From.DistanceTo(To);
        _deck = new AnimatableBody3D { Name = "Deck", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = true, Transform = new Transform3D(Basis.LookingAt(To - From, Vector3.Up), From) };
        _deck.AddToGroup("noclimb");
        _deck.AddToGroup("wood");
        VaultKit.Box(_deck, new Vector3(HalfWide * 2f, .5f, HalfLong * 2f), Vector3.Up * .17f);
        // The gangplank reaches over to the pier.
        VaultKit.Box(_deck, new Vector3(.6f, .1f, 1.7f), new Vector3(HalfWide + .25f, .39f, 0));
        VaultKit.Box(_deck, new Vector3(.14f, 1f, HalfLong * 2f), new Vector3(-HalfWide + .08f, .9f, 0));
        VaultKit.Box(_deck, new Vector3(.5f, .9f, .9f), new Vector3(-1.5f, .85f, 0));
        _deck.AddChild(new MeshInstance3D { Mesh = Hull });
        _deck.AddChild(_crank = new Node3D { Position = new Vector3(-1.42f, 1.22f, 0) });
        _crank.AddChild(new MeshInstance3D { Mesh = Crank });
        AddChild(_deck);
        var hemp = VaultKit.Pigment(new Color("c79a5b"));
        MeshInstance3D Rope()
        {
            var rope = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .05f, BottomRadius = .05f, Height = 1f, RadialSegments = 6, Rings = 1, Material = hemp }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _deck.AddChild(rope);
            return rope;
        }
        (_ahead, _behind) = (Rope(), Rope());
        _creak = SoundLoop.On(_deck, "clockwork", 0f, Vector3.Up, .5f);
        _creak.Pitch = _creak.PitchScale = .8f;
        Settle();
    }

    public void Use(PlayerController hero) => Go(Place < .5f);

    /// <summary>Somebody rings for it on that side.</summary>
    public bool Call(bool mill)
    {
        if (Moving || Aground || Place > .5f == mill) return false;
        Go(mill);
        return true;
    }

    private void Go(bool over)
    {
        (Moving, _over, _time, _from) = (true, over, 0f, Place);
        Sfx.Play("vane_turn", _deck.GlobalPosition, -2f, .8f);
        _creak.Level = 1f;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _bob += dt;
        if (Moving)
        {
            _time += dt;
            // Two seconds to get going, two to come to rest.
            float all = Mathf.Abs((_over ? 1f : 0f) - _from) * _length, seconds = all / Speed + 2f, t = Mathf.Min(_time, seconds);
            float gone = t < 2f ? Speed * t * t / 4f : t > seconds - 2f ? all - Speed * (seconds - t) * (seconds - t) / 4f : Speed * (t - 1f);
            Place = _from + (_over ? 1f : -1f) * gone / _length;
            _crank.Rotation = new Vector3(_crank.Rotation.X + dt * 3.4f, 0, 0);
            if (_time >= seconds) Stop();
        }
        if (Moving || Land.Current is { } land && land.Lake < Land.LakeFull) Settle();
    }

    private void Stop()
    {
        Moving = false;
        _creak.Level = 0f;
        Sfx.Play("stone_knock", _deck.GlobalPosition, -6f, .7f);
    }

    private void Settle()
    {
        var at = From.Lerp(To, Place);
        if (Land.Current is { } land)
        {
            float ground = float.MinValue;
            for (int i = 0; i < 9; i++)
            {
                var p = at + _deck.Basis * new Vector3((i % 3 - 1) * 1.8f, 0, (i / 3 - 1) * 2.6f);
                ground = Mathf.Max(ground, land.HeightAt(p.X, p.Z));
            }
            at.Y = Mathf.Max(land.Lake, ground + .1f);
            Aground = at.Y > land.Lake + .001f;
            if (Aground && Moving) Stop();
        }
        _deck.Position = at;
        // Far from its ends the rope hangs down into the water.
        Hang(_ahead, -1f, (1f - Place) * _length);
        Hang(_behind, 1f, Place * _length);
    }

    private static void Hang(MeshInstance3D rope, float way, float left)
    {
        var from = new Vector3(Rail, 1.22f, way * (HalfLong - .3f));
        var to = new Vector3(Rail, Mathf.Lerp(1.3f, -.35f, Mathf.Clamp((left - 2f) / 9f, 0f, 1f)), way * Mathf.Min(12f, left + 5f));
        var run = to - from;
        rope.Position = (from + to) / 2f;
        rope.Basis = new Basis(new Quaternion(Vector3.Up, run.Normalized())) * Basis.FromScale(new Vector3(1f, run.Length(), 1f));
    }
}

/// <summary>A bell on each landing. It calls the ferry from the other side.</summary>
public partial class FerryBell : Node3D, IUsable
{
    public Ferry Ferry;
    /// <summary>The one at the mill.</summary>
    public bool Mill;
    public string Prompt => "Call the ferry";
    public Vector3 Spot => GlobalPosition;
    public float Range => 1.7f;
    private Node3D _pivot;
    private float _swing, _time;

    public override void _Ready()
    {
        AddToGroup(IUsable.Group);
        AddChild(_pivot = new Node3D { Position = Vector3.Up * 2.05f });
        VaultKit.Make("Bell", _pivot, Vector3.Down * .62f).Scale = Vector3.One * .42f;
        SetProcess(false);
    }

    public bool CanUse(PlayerController hero) => !Ferry.Moving && !Ferry.Aground && Ferry.Place > .5f != Mill;

    public void Use(PlayerController hero)
    {
        if (!Ferry.Call(Mill)) return;
        (_swing, _time) = (1f, 0f);
        Sfx.Play("bell_small", GlobalPosition + Vector3.Up * 1.6f, 0f, 1.3f);
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _swing = Mathf.MoveToward(_swing, 0f, (float)delta * .5f);
        _pivot.Rotation = new Vector3(.5f * _swing * Mathf.Sin(_time * 8f), 0, 0);
        if (_swing <= 0f) SetProcess(false);
    }
}
