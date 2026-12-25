using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.World.Island;

/// <summary>
/// A platform on a rope with a stone as counterweight. The weight of the hero is all it needs: whoever
/// steps on is carried to the other end. A strike stone at each end calls it back. With a Lean it does not hang from
/// a wheel but runs along a cable, up a slope, and its counterweight comes down beside it.
/// </summary
public partial class Hoist : Node3D
{
    /// <summary>Metres between the lower and the upper stop.</summary>
    public float Rise = 40f;
    /// <summary>How far the upper stop lies beside the lower one.</summary>
    public Vector3 Lean = Vector3.Zero;
    public float Seconds = 16f;
    /// <summary>The wheel, above the upper stop.</summary>
    public float Wheel = 5f;
    /// <summary>Where the counterweight hangs and where the strike stones stand, from the lower stop.</summary>
    public Vector3 Weight = new(-3.6f, 0, 0), LowerStone = new(2.6f, 0, 2.6f), UpperStone;
    public Mesh Deck, Stone;
    public float Half = 1.5f;
    /// <summary>Height of the boards to the left and right of the deck. In front and behind one steps on and off.</summary>
    public float Walls;
    /// <summary>Something still holds it where it is.</summary>
    public bool Held;
    /// <summary>Begins at the upper stop.</summary>
    public bool Raised;
    /// <summary>How evenly it runs: 0 gathers speed all the way to the middle, 1 has reached it after a few seconds.</summary>
    public float Even;
    /// <summary>It has come to rest: true at the top.</summary
    public event System.Action<bool> Came;

    /// <summary>0 at the bottom, 1 at the top.</summary>
    public float Place { get; private set; }
    public bool Moving { get; private set; }
    private AnimatableBody3D _deck;
    private AnimatableBody3D _weight;
    private Aabb _bulk;
    private MeshInstance3D _rope, _back;
    private MeshInstance3D _wheel;
    private SoundLoop _creak;
    private float _time, _wait, _from, _apart;
    private bool _up, _left = true;

    public override void _Ready()
    {
        _deck = new AnimatableBody3D { Name = "Deck", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = true };
        _deck.AddToGroup("noclimb");
        _deck.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Half * 2f, .3f, Half * 2f) }, Position = Vector3.Down * .15f });
        if (Walls > 0f)
            foreach (int s in new[] { -1, 1 }) VaultKit.Box(_deck, new Vector3(.12f, Walls, Half * 2f), new Vector3(s * (Half - .06f), Walls / 2f, 0));
        _deck.AddChild(new MeshInstance3D { Mesh = Deck });
        AddChild(_deck);
        AddChild(_weight = new AnimatableBody3D { Name = "Weight", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = true });
        _weight.AddToGroup("noclimb");
        _weight.AddChild(new MeshInstance3D { Mesh = Stone });
        _bulk = Stone.GetAabb();
        if (_bulk.Size.X > .3f) _weight.AddChild(new CollisionShape3D { Shape = Stone.CreateConvexShape() });
        var hemp = VaultKit.Pigment(new Color("c79a5b"));
        MeshInstance3D Rope(Vector3 at)
        {
            // One metre long: its scale is its length.
            var rope = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .06f, BottomRadius = .06f, Height = 1f, RadialSegments = 6, Rings = 1, Material = hemp }, Position = at, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
            AddChild(rope);
            return rope;
        }
        if (Lean == Vector3.Zero)
        {
            _rope = Rope(Vector3.Zero);
            _back = Rope(Weight);
            // It stands in the plane of its two ropes, and is as wide as they hang apart.
            _apart = new Vector2(Weight.X, Weight.Z).Length();
            var axle = new Node3D { Name = "Axle", Position = new Vector3(Weight.X / 2f, Rise + Wheel, Weight.Z / 2f), Rotation = new Vector3(0, Mathf.Atan2(Weight.Z, -Weight.X), 0) };
            AddChild(axle);
            axle.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .08f, BottomRadius = .08f, Height = .9f, RadialSegments = 10, Rings = 1, Material = VaultKit.Pigment(new Color("4a4550")) }, Rotation = new Vector3(Mathf.Pi / 2f, 0, 0) });
            _wheel = VaultKit.Make("Cog", axle);
            _wheel.Scale = new Vector3(_apart / 3.4f, _apart / 3.4f, 1f);
        }
        _creak = SoundLoop.On(this, "clockwork", 0f, Vector3.Up, .5f);
        foreach (var (at, top) in new[] { (LowerStone, false), (UpperStone, true) })
        {
            var stone = new StrikeStone { Name = top ? "UpperStone" : "LowerStone", Position = at };
            stone.Struck += () => { if (!Moving && (Place > .5f) != top) Go(top); };
            AddChild(stone);
        }
        if (Raised) Place = 1f;
        Settle();
    }

    /// <summary>Sends it to one of its ends.</summary>
    public void Go(bool up)
    {
        if (Held) return;
        (Moving, _up, _time, _from) = (true, up, 0f, Place);
        Sfx.Play("vane_turn", _deck.GlobalPosition);
        _creak.Level = 1f;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (DungeonDirector.Hero(this) is not { } hero) return;
        var at = _deck.ToLocal(hero.GlobalPosition);
        bool over = Mathf.Abs(at.X) < Half + .3f && Mathf.Abs(at.Z) < Half + .3f;
        bool aboard = over && at.Y is > -.2f and < 1.6f && hero.IsOnFloor() && hero.Current != PlayerController.State.Dead;
        // Half way the weight goes past the deck, close enough to push somebody off it.
        bool rides = Moving && over && at.Y is > -.3f and < 4f;
        _weight.CollisionLayer = rides ? 0u : Layers.World;
        if (!Moving)
        {
            // Arriving does not send it straight back: the hero has to step off first.
            if (!aboard) (_left, _wait) = (true, 0f);
            else if (_left && (_wait += dt) > .9f)
            {
                _left = false;
                Go(Place < .5f);
            }
            return;
        }
        // Nobody gets crushed.
        if (!_up && over && at.Y < -.2f && at.Y > -4f || !rides && BelowWeight(hero.GlobalPosition)) { _creak.Level = 0f; return; }
        _creak.Level = 1f;
        _time += dt;
        float t = Mathf.Min(1f, _time / Seconds);
        // Gathers speed over the first eighth of the way and loses it over the last.
        const float ramp = .125f;
        float steady = (t < ramp ? t * t / (2f * ramp) : t > 1f - ramp ? 1f - ramp - (1f - t) * (1f - t) / (2f * ramp) : t - ramp / 2f) / (1f - ramp);
        Place = Mathf.Lerp(_from, _up ? 1f : 0f, Mathf.Lerp(t * t * (3f - 2f * t), steady, Even));
        Settle();
        if (t < 1f) return;
        Moving = false;
        _creak.Level = 0f;
        Sfx.Play("stone_stop", _deck.GlobalPosition);
        DungeonDirector.Rumble(this, .06f, 60f);
        Came?.Invoke(_up);
    }

    /// <summary>Whether the counterweight is about to come down on somebody. On a cable it also comes from the side.</summary>
    private bool BelowWeight(Vector3 hero)
    {
        if (_bulk.Size.X <= .3f) return false;
        var p = _weight.ToLocal(hero) - _bulk.GetCenter();
        float room = Lean == Vector3.Zero ? .34f : .7f;
        if (Mathf.Abs(p.X) > _bulk.Size.X / 2f + room || Mathf.Abs(p.Z) > _bulk.Size.Z / 2f + room) return false;
        float foot = p.Y + _bulk.Size.Y / 2f;
        return foot > -4f && (_up || Lean != Vector3.Zero) && foot < (Lean == Vector3.Zero ? -.2f : _bulk.Size.Y - .1f);
    }

    private void Settle()
    {
        var way = Vector3.Up * Rise + Lean;
        _deck.Position = way * Place;
        _weight.Position = Weight + way * (1f - Place);
        if (_wheel == null) return;
        _wheel.Rotation = new Vector3(0, 0, Rise * Place / (_apart / 2f));
        Hang(_rope, Vector3.Zero, _deck.Position.Y + 2.9f);
        Hang(_back, Weight, _weight.Position.Y + 2f);
    }

    private void Hang(MeshInstance3D rope, Vector3 at, float low)
    {
        float high = Rise + Wheel;
        rope.Position = new Vector3(at.X, (low + high) / 2f, at.Z);
        rope.Scale = new Vector3(1f, Mathf.Max(.05f, high - low), 1f);
    }
}
