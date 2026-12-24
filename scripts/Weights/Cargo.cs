using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.World;
using static HeroQuest.World.Painter;

namespace HeroQuest.Weights;

/// <summary>Counts on a scale. The hero weighs three, and what the hero carries comes on top.</summary>
public interface IWeighs
{
    int Weight { get; }
}

/// <summary>What can be carried. The number is its weight, and as many golden studs show it on the thing itself.</summary>
public enum Load { Jar = 1, Stone = 2, Iron = 4 }

/// <summary>
/// Something the hero lifts over the head, puts down and throws. It is a simulated body only while it moves. As soon
/// as it stands it holds still, and on a Deck it goes where the deck goes, so nothing trembles or slides off a scale.
/// </summary>
public partial class Cargo : RigidBody3D, IUsable, IHittable, IWeighs
{
    public static readonly StringName Group = "cargo";
    private const float Fragile = 4.6f;

    [Export] public Load Kind = Load.Stone;
    /// <summary>Broken or lost, it comes back to where it stood in the beginning. Puzzles need that.</summary>
    [Export] public bool Returns = true;
    /// <summary>Belongs to a scale and cannot be lifted.</summary>
    [Export] public bool Fixed;
    /// <summary>The iron that wears a crown. One machine in the monastery asks for it.</summary>
    [Export] public bool Crowned;
    /// <summary>For a jar that was an Urn before: surely a heart in it, or how likely one is.</summary>
    public bool Treat;
    public float Chance = .4f;
    /// <summary>A jar has gone to pieces, and here.</summary>
    public event Action<Vector3> Broke;

    private enum Mode { Loose, Standing, Held, Gone }
    private Mode _mode = Mode.Loose;

    public int Weight => (int)Kind;
    /// <summary>Metres from the foot to the top, and half its width.</summary>
    public float Tall => Kind switch { Load.Jar => .62f, Load.Stone => .5f, _ => .44f };
    public float Wide => Kind switch { Load.Jar => .27f, Load.Stone => .29f, _ => .3f };
    /// <summary>The scale it stands on, or null.</summary>
    public Deck On { get; internal set; }
    public bool Standing => _mode == Mode.Standing;
    public bool Held => _mode == Mode.Held;
    /// <summary>Slow enough for a scale to take it over.</summary>
    internal bool Slow => _mode == Mode.Standing || _mode == Mode.Loose && _still > .06f;
    /// <summary>What is carried on the palms while the body waits.</summary>
    public MeshInstance3D Model { get; private set; }

    public string Prompt => "Lift";
    public Vector3 Spot => GlobalPosition;
    public float Range => 1.25f;
    public bool Minor => true;

    private static readonly Mesh[] Shapes = new Mesh[5];
    private Transform3D _home;
    private Vector3 _before;
    private float _still, _flight, _away;
    private Node3D _thrower;
    private IHittable _struck;
    private CollisionShape3D _shape;
    private SphereShape3D _feeler;
    private PhysicsShapeQueryParameters3D _query;

    public override void _Ready()
    {
        AddToGroup(Group);
        AddToGroup("noclimb");
        AddToGroup(Groups.Hittable);
        if (!Fixed) AddToGroup(IUsable.Group);
        AddChild(Model = new MeshInstance3D { Name = "Model", Mesh = Shapes[Crowned ? 3 : (int)Kind] ??= Shape(Kind, Crowned) });
        // Boxes stand better on each other than round things do.
        AddChild(_shape = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Wide * 1.8f, Tall, Wide * 1.8f) }, Position = Vector3.Up * Tall / 2f });
        Mass = 12f * Weight;
        FreezeMode = FreezeModeEnum.Kinematic;
        LinearDamp = .1f;
        // It never tips over. The model turns in flight instead.
        (AxisLockAngularX, AxisLockAngularY, AxisLockAngularZ) = (true, true, true);
        PhysicsMaterialOverride = new PhysicsMaterial { Friction = .9f, Bounce = .05f };
        _feeler = new SphereShape3D { Radius = Wide + .1f };
        _query = new PhysicsShapeQueryParameters3D { Shape = _feeler, CollisionMask = Layers.Hittable | Layers.Enemy, CollideWithAreas = true };
        _home = GlobalTransform;
        Enter(Mode.Loose);
    }

    /// <summary>Its size and its studs, one for each weight, on all four sides.</summary>
    private static Mesh Shape(Load kind, bool crowned)
    {
        var paint = new Painter(77 + (int)kind);
        void Studs(float out_, float high, float gap, int rows)
        {
            int each = (int)kind / rows;
            for (int side = 0; side < 4; side++)
            {
                var front = Radial(side * Mathf.Pi / 2f);
                var along = Radial(side * Mathf.Pi / 2f + Mathf.Pi / 2f);
                for (int row = 0; row < rows; row++)
                    for (int i = 0; i < each; i++)
                    {
                        var at = front * out_ + along * (i - (each - 1) / 2f) * gap + Up(high + row * gap);
                        paint.Shaft(at, at + front * .035f, .042f, .024f, Gold, 8);
                    }
            }
        }
        switch (kind)
        {
            case Load.Jar:
                var clay = Paint("b56a43");
                float[] high = { 0f, .1f, .27f, .42f, .5f, .57f, .62f }, wide = { .16f, .22f, .27f, .22f, .13f, .14f, .17f };
                for (int i = 0; i < 6; i++) paint.Shaft(Up(high[i]), Up(high[i + 1]), wide[i], wide[i + 1], clay * (i is 2 ? 1.12f : i is 4 or 5 ? .8f : 1f), 12);
                paint.Ring(Up(.625f), .13f, .035f, clay * .7f, 16);
                Studs(.262f, .27f, .1f, 1);
                break;
            case Load.Stone:
                var grey = Paint("9b9a92");
                paint.Block(Vector3.Zero, new Vector3(.56f, .5f, .56f), grey, taper: .05f, rough: .012f);
                paint.Block(Up(.07f), new Vector3(.585f, .05f, .585f), grey * .66f, rough: .004f);
                paint.Block(Up(.38f), new Vector3(.572f, .05f, .572f), grey * .66f, rough: .004f);
                Studs(.276f, .25f, .13f, 1);
                break;
            default:
                var iron = Paint("4d5564");
                paint.Shaft(Vector3.Zero, Up(.06f), .3f, .3f, iron * .8f, 8);
                paint.Shaft(Up(.06f), Up(.32f), .285f, .22f, iron, 8);
                paint.Shaft(Up(.32f), Up(.36f), .22f, .12f, iron * 1.2f, 8);
                // A ring to hold it by.
                for (int i = 0; i < 9; i++)
                {
                    Vector3 Bend(int k) => Up(.35f) + new Vector3(.09f * Mathf.Cos(k * Mathf.Pi / 9f), .09f * Mathf.Sin(k * Mathf.Pi / 9f), 0);
                    paint.Shaft(Bend(i), Bend(i + 1), .022f, .022f, iron * 1.35f, 6);
                }
                Studs(.243f, .14f, .1f, 2);
                if (!crowned) break;
                // Five points around the ring.
                paint.Shaft(Up(.34f), Up(.42f), .2f, .21f, Gold, 10);
                for (int i = 0; i < 5; i++)
                {
                    var d = Radial(i * Mathf.Tau / 5f);
                    paint.Shaft(d * .19f + Up(.4f), d * .23f + Up(.58f), .05f, 0f, Gold, 5);
                    paint.Shaft(d * .205f + Up(.38f), d * .235f + Up(.38f), .03f, .02f, Paint("38b2a6"), 6);
                }
                break;
        }
        var stone = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        return paint.Bake(stone);
    }

    private void Enter(Mode mode)
    {
        _mode = mode;
        _still = 0f;
        bool here = mode is Mode.Loose or Mode.Standing;
        Freeze = mode != Mode.Loose;
        CollisionLayer = here ? Layers.World | Layers.Hittable : 0;
        CollisionMask = here ? Layers.World | Layers.Grille : 0;
        Visible = mode != Mode.Gone;
        if (mode != Mode.Loose) (_flight, _thrower, _struck) = (0f, null, null);
    }

    // ---- in the hands ---------------------------------------------------------------------------------
    public bool CanUse(PlayerController hero) => Slow && !Fixed && Mathf.Abs(GlobalPosition.Y - hero.GlobalPosition.Y) < 1.5f && Before(hero, GlobalPosition);

    /// <summary>In front of the hero. The nearest thing may well stand behind.</summary>
    internal static bool Before(PlayerController hero, Vector3 at) => hero.Facing.Dot(((at - hero.GlobalPosition) with { Y = 0f }).Normalized()) > .3f;
    public void Use(PlayerController hero) => hero.Lift(this);

    /// <summary>The hero takes it. What stood on it falls down.</summary>
    internal void Take()
    {
        On?.Lose(this);
        Enter(Mode.Held);
        Above(GetTree(), GlobalPosition + Vector3.Up * Tall, Wide, this);
    }

    /// <summary>Back into the world at this place, still or thrown.</summary>
    internal void Let(Vector3 at, Vector3 speed, Node3D thrower = null)
    {
        GlobalTransform = new Transform3D(Basis.Identity, at);
        Enter(Mode.Loose);
        ResetPhysicsInterpolation();
        LinearVelocity = _before = speed;
        if (thrower != null) (_flight, _thrower) = (3f, thrower);
    }

    /// <summary>Whatever stands on a place that is no longer there starts to fall.</summary>
    internal static void Above(SceneTree tree, Vector3 top, float wide, Cargo not = null)
    {
        foreach (var node in tree.GetNodesInGroup(Group))
        {
            if (node is not Cargo { Standing: true } other || other == not) continue;
            var d = other.GlobalPosition - top;
            if (d.Y is < -.12f or > .25f || Mathf.Max(Mathf.Abs(d.X), Mathf.Abs(d.Z)) > wide + other.Wide) continue;
            other.Fall();
        }
    }

    /// <summary>It has lost its footing, and so has what stands on it.</summary>
    public void Fall()
    {
        if (_mode != Mode.Standing) return;
        On?.Lose(this);
        Enter(Mode.Loose);
        LinearVelocity = _before = Vector3.Down * .4f;
        Above(GetTree(), GlobalPosition + Vector3.Up * Tall, Wide, this);
    }

    /// <summary>A scale takes it over.</summary>
    internal void Rest(Deck deck)
    {
        Model.Rotation = Vector3.Zero;
        Enter(Mode.Standing);
        On = deck;
    }

    /// <summary>Back to the beginning, wherever it is now.</summary>
    public void Return()
    {
        if (Held) return;
        On?.Lose(this);
        GlobalTransform = _home;
        Enter(Mode.Loose);
        ResetPhysicsInterpolation();
        LinearVelocity = _before = Vector3.Zero;
        Model.Rotation = Vector3.Zero;
    }

    // ---- on its own --------------------------------------------------------------------------------------
    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (_mode == Mode.Gone && (_away -= dt) <= 0f)
        {
            Return();
            Model.Scale = Vector3.One * .05f;
            CreateTween().TweenProperty(Model, "scale", Vector3.One, .35f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            Fx.Dust(GetParent(), GlobalPosition, .6f);
        }
        if (_mode != Mode.Loose) return;
        var speed = LinearVelocity;
        // A sudden change of speed is a blow. Gravity alone adds a quarter of a metre per second in one step.
        float blow = (speed - _before).Length();
        if (blow > 1.6f)
        {
            if (Kind == Load.Jar && blow > Fragile) { Break(); return; }
            Sfx.Play(Kind == Load.Jar ? "stone_knock" : "stone_stop", GlobalPosition, Mathf.Clamp(-14f + blow * 1.6f, -14f, -2f), Kind switch { Load.Jar => 1.5f, Load.Stone => 1.15f, _ => .85f });
            if (blow > 3f) Fx.Dust(GetParent(), GlobalPosition + Vector3.Up * .05f, .3f * Weight);
        }
        if (_flight > 0f)
        {
            _flight -= dt;
            Model.RotateObjectLocal(Vector3.Right, -speed.Length() * dt * .55f);
            Strike(speed);
            if (_mode != Mode.Loose) return;
            if (blow > 1.6f && speed.Y > -1f) _flight = Mathf.Min(_flight, .12f);
        }
        else if (!Model.Rotation.IsZeroApprox())
            Model.Quaternion = Model.Quaternion.Normalized().Slerp(Quaternion.Identity, 1f - Mathf.Exp(-16f * dt));
        _before = LinearVelocity;
        _still = LinearVelocity.LengthSquared() < .02f ? _still + dt : 0f;
        if (_still > .16f)
        {
            Model.Rotation = Vector3.Zero;
            Enter(Mode.Standing);
        }
        if (GlobalPosition.Y < _home.Origin.Y - 40f) Lose();
    }

    /// <summary>Whatever it flies into feels its weight.</summary>
    private void Strike(Vector3 speed)
    {
        if (speed.LengthSquared() < 9f) return;
        _query.Transform = new Transform3D(Basis.Identity, GlobalPosition + Vector3.Up * Tall / 2f);
        _query.Exclude = new() { GetRid() };
        foreach (var hit in GetWorld3D().DirectSpaceState.IntersectShape(_query, 6))
        {
            var target = Hittables.Find(hit["collider"].AsGodotObject());
            if (target == null || target == _struck || target is PlayerController or Cargo { Standing: false }) continue;
            _struck = target;
            var along = (speed with { Y = 0f }).Normalized();
            target.TakeHit(new HitInfo
            {
                Source = _thrower, Origin = GlobalPosition - along, Direction = along, Point = GlobalPosition + Vector3.Up * Tall / 2f,
                Damage = Kind switch { Load.Jar => 1, Load.Stone => 2, _ => 4 }, Knockback = 3f + Weight, Ranged = true,
            });
            if (Kind == Load.Jar) { Break(); return; }
            LinearVelocity = _before = new Vector3(-speed.X * .15f, Mathf.Max(speed.Y, .5f), -speed.Z * .15f);
            _flight = .1f;
            return;
        }
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (_mode is Mode.Held or Mode.Gone || Fixed) return false;
        if (Kind == Load.Jar) Break();
        else Sfx.Play("stone_knock", GlobalPosition, -4f, Kind == Load.Iron ? .8f : 1f);
        return true;
    }

    private void Break()
    {
        var at = GlobalPosition + Vector3.Up * .3f;
        Sfx.Play("urn_break", at);
        VaultKit.Shatter(GetParent(), at, new Color("b86a42"));
        if (!Returns) Urn.Spill(GetParent(), GlobalPosition, Treat, Chance);
        Above(GetTree(), GlobalPosition + Vector3.Up * Tall, Wide, this);
        Broke?.Invoke(GlobalPosition);
        Lose();
    }

    private void Lose()
    {
        On?.Lose(this);
        if (!Returns) { Enter(Mode.Gone); QueueFree(); return; }
        Enter(Mode.Gone);
        _away = 2.5f;
    }

    public override void _ExitTree()
    {
        On?.Lose(this);
        if (Model != null && IsInstanceValid(Model) && Model.GetParent() != this) Model.QueueFree();
    }

    // For the tests.
    public string ModeName => _mode.ToString();
}
