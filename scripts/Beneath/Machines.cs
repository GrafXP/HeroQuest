using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Forge;
using HeroQuest.Lighthouse;
using HeroQuest.Monastery;
using HeroQuest.Player;
using HeroQuest.Weights;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Beneath;

/// <summary>A line of light in the floor, from a stone to what it moves. It fills from the stone on.</summary>
public partial class Vein : Node3D
{
    public Func<bool> On = () => false;
    public Color Tint = new("9a86ff");
    public Vector3[] Line = Array.Empty<Vector3>();
    private readonly List<(ShaderMaterial Look, float At)> _parts = new();
    private float _place, _long;

    public override void _Ready()
    {
        // In metres, and as many pieces as it needs to see it run.
        for (int i = 0; i + 1 < Line.Length; i++)
        {
            Vector3 a = Line[i], b = Line[i + 1];
            float run = a.DistanceTo(b);
            var way = (b - a) / run;
            int n = Max(1, RoundToInt(run / 1.2f));
            for (int k = 0; k < n; k++)
            {
                var look = VaultKit.Pigment(Tint.Darkened(.55f), .02f);
                var up = Abs(way.Y) > .9f ? Vector3.Right : Vector3.Up;
                var side = way.Cross(up).Normalized();
                AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(.09f, .03f, run / n + .02f) }, MaterialOverride = look, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    Transform = new Transform3D(new Basis(side, side.Cross(way), -way), a + way * run * (k + .5f) / n), VisibilityRangeEnd = 60f,
                });
                _parts.Add((look, _long + run * (k + .5f) / n));
            }
            _long += run;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float want = On() ? 1f : 0f;
        if (_place == want) return;
        _place = MoveToward(_place, want, (float)delta * Max(.7f, 9f / Max(1f, _long)));
        foreach (var (look, at) in _parts)
        {
            float k = Clamp((_place * (_long + 1.5f) - at) / 1.5f, 0f, 1f);
            look.SetShaderParameter("glow", .02f + 1.7f * k);
            look.SetShaderParameter("pigment", Tint.Darkened(.55f).Lerp(Tint, k));
        }
    }
}

/// <summary>A ladder of rope and slats that lies rolled up on its edge, and hangs down for good once somebody has kicked it. The origin is its foot, +Z looks away from the wall.</summary>
public partial class RopeLadder : Node3D
{
    public float High = 6f, Wide = 1.7f;
    public bool Down;
    private StaticBody3D _body;
    private Node3D _roll, _hang;

    public override void _Ready()
    {
        var paint = new Painter(911);
        AddChild(_body = new StaticBody3D { Name = "Rungs", CollisionLayer = Down ? Layers.World : 0u, CollisionMask = 0 });
        VaultKit.Box(_body, new Vector3(Wide, High, .24f), new Vector3(0, High / 2f, .12f));
        foreach (int s in new[] { -1, 1 }) paint.Shaft(new Vector3(s * Wide * .42f, -High, .16f), new Vector3(s * Wide * .42f, .05f, .16f), .05f, .05f, Mason.Rope, 6);
        for (float y = .3f; y < High; y += .42f) paint.Beam(new Vector3(-Wide * .5f, y - High, .2f), new Vector3(Wide * .5f, y - High, .2f), .16f, .08f, (int)(y / .42f) % 4 == 0 ? Mason.Red : Mason.Oak * paint.Range(.85f, 1.15f), Vector3.Back);
        AddChild(_hang = new Node3D { Position = Up(High), Scale = Down ? Vector3.One : new Vector3(1, .02f, 1), Visible = Down });
        _hang.AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
        for (int i = 0; i < 5; i++) paint.Shaft(new Vector3(-Wide * .5f, .16f + .1f * Sin(i * 1.3f), -.05f + .1f * Cos(i * 1.3f)), new Vector3(Wide * .5f, .16f + .1f * Sin(i * 1.3f), -.05f + .1f * Cos(i * 1.3f)), .06f, .06f, i == 0 ? Mason.Red : Mason.Oak, 6);
        AddChild(_roll = new Node3D { Position = Up(High), Visible = !Down });
        _roll.AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
    }

    public void Drop()
    {
        if (Down) return;
        Down = true;
        (_roll.Visible, _hang.Visible) = (false, true);
        Sfx.Play("rope_cut", GlobalPosition + Up(High), -4f, .8f);
        var fall = CreateTween();
        fall.TweenProperty(_hang, "scale:y", 1f, .55f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
        fall.TweenCallback(Callable.From(() => { _body.CollisionLayer = Layers.World; Sfx.Play("stone_knock", GlobalPosition + Up(.3f), -4f, .9f); }));
    }
}

/// <summary>
/// Two decks on one rope. The basket hangs level with the floor over a pit, the other deck rests on the floor beside it.
/// A brake holds both of them until somebody stands on the deck, and then the heavier side goes down. The basket has a
/// wet floor, so a step may ride in it that nobody sees.
/// </summary>
public partial class TwinDecks : Node3D
{
    public const int DeckWeight = 1;
    public const float Half = 1.2f;
    /// <summary>Where the two hang, from this node, and how far they go.</summary>
    public Vector3 BasketAt, DeckAt;
    public float Travel = 6.5f, Wheel = 11f, Speed = 1.7f;
    public Mesh BasketMesh, DeckMesh, WheelMesh;
    /// <summary>A pin holds it with the deck at the top.</summary>
    public bool Pinned;
    /// <summary>0 as in the beginning, 1 with the deck at the top.</summary>
    public float Place { get; private set; }
    public WetStone Step { get; private set; }
    public int BasketLoad { get; private set; }
    public int DeckLoad { get; private set; }
    private Deck _basket, _deck;
    private MeshInstance3D _ropeA, _ropeB;
    private Node3D _wheel;
    private MeshInstance3D[] _studsA, _studsB;
    private ShaderMaterial _lit, _dark;
    private SoundLoop _creak;
    private float _alone;

    public override void _Ready()
    {
        AddChild(_basket = new Deck { Name = "Basket", Half = Vector2.One * Half, Position = BasketAt });
        _basket.AddChild(new MeshInstance3D { Mesh = BasketMesh });
        _basket.AddChild(Step = new WetStone { Name = "PassengerStep", Bare = true, Size = 1.9f, Position = Up(.01f), Tint = new Color("7fd6e8") });
        AddChild(_deck = new Deck { Name = "RiderDeck", Half = Vector2.One * Half, Built = DeckWeight, Position = DeckAt });
        _deck.AddChild(new MeshInstance3D { Mesh = DeckMesh });
        var hemp = VaultKit.Pigment(new Color("c79a5b"));
        MeshInstance3D Rope()
        {
            var rope = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .05f, BottomRadius = .05f, Height = 1f, RadialSegments = 6, Rings = 1, Material = hemp }, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
            AddChild(rope);
            return rope;
        }
        (_ropeA, _ropeB) = (Rope(), Rope());
        AddChild(_wheel = new Node3D { Position = ((BasketAt + DeckAt) / 2f) with { Y = Wheel } });
        _wheel.AddChild(new MeshInstance3D { Mesh = WheelMesh });
        // What each side weighs is shown on a slate between them.
        _lit = VaultKit.Pigment(new Color("ffd572"), 1.6f);
        _dark = VaultKit.Pigment(new Color("4a4656"));
        var ball = new SphereMesh { Radius = .085f, Height = .13f, RadialSegments = 10, Rings = 5 };
        MeshInstance3D[] Row(Vector3 at) => Enumerable.Range(0, 7).Select(i =>
        {
            var stud = new MeshInstance3D { Mesh = ball, Position = at + Up(i * .24f), MaterialOverride = _dark };
            AddChild(stud);
            return stud;
        }).ToArray();
        var mid = (BasketAt + DeckAt) / 2f + Vector3.Left * (Half + .82f);
        var along = (BasketAt - DeckAt).Normalized();
        (_studsA, _studsB) = (Row(mid + along * .28f + Up(.5f)), Row(mid - along * .28f + Up(.5f)));
        _creak = SoundLoop.On(this, "clockwork", 0f, Up(2f), .3f);
        if (Pinned) Place = 1f;
        Settle();
    }

    private void Settle()
    {
        float t = Place;
        _basket.MoveTo(BasketAt + Vector3.Down * Travel * t);
        _deck.MoveTo(DeckAt + Up(Travel * t));
        _wheel.Rotation = new Vector3(Travel * t / 1.1f, 0, 0);
        void Hang(MeshInstance3D rope, Vector3 at)
        {
            float low = at.Y + 2.1f;
            rope.Position = new Vector3(at.X, (low + Wheel) / 2f, at.Z);
            rope.Scale = new Vector3(1f, Max(.05f, Wheel - low), 1f);
        }
        Hang(_ropeA, BasketAt + Vector3.Down * Travel * t);
        Hang(_ropeB, DeckAt + Up(Travel * t));
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (DungeonDirector.Hero(this) is not { } hero) return;
        BasketLoad = _basket.Weigh(dt) + (Step.Kept ? WetStone.Heavy : 0);
        DeckLoad = _deck.Weigh(dt);
        for (int i = 0; i < 7; i++) (_studsA[i].MaterialOverride, _studsB[i].MaterialOverride) = (i < BasketLoad ? _lit : _dark, i < DeckLoad ? _lit : _dark);
        float want = Place;
        if (Pinned) want = 1f;
        else if (_deck.Boarded) (want, _alone) = (BasketLoad > DeckLoad ? 1f : BasketLoad < DeckLoad ? 0f : Place, 0f);
        else if (Place > 0f && hero.GlobalPosition.Y < GlobalPosition.Y + 3f && hero.IsOnFloor())
        {
            // Nobody is up there any more: the water wheel winds everything back.
            if ((_alone += dt) > 4f) want = 0f;
        }
        else _alone = 0f;
        // Nobody gets crushed.
        if (want < Place && _deck.Blocked || want > Place && _basket.Blocked) want = Place;
        bool moves = !IsEqualApprox(want, Place);
        _creak.Level = moves ? 1f : 0f;
        if (!moves) return;
        Place = MoveToward(Place, want, dt * Speed / Travel);
        Settle();
        if (IsEqualApprox(Place, want)) Sfx.Play("stone_stop", _deck.GlobalPosition, -4f, 1.2f);
    }
}

/// <summary>
/// Three paddle wheels on one shaft, each with a ring in it. While the brake is off the current turns them until they
/// reach a stop of stone, and there the rings stand in one line. Let go, a spring turns every one back to where it was.
/// The shaft runs along Z.
/// </summary>
public partial class StopWheels : Node3D
{
    public Func<bool> Loose = () => false;
    public float R = 2.7f, Gap = 3f;
    public Mesh WheelMesh;
    /// <summary>A ratchet holds them at the stop.</summary>
    public bool Locked;
    public bool InLine => _place >= .999f;
    public RingTarget[] Rings { get; private set; }
    private static readonly float[] Rests = { 1.05f, -1.35f, 1.7f };
    private readonly Node3D[] _wheels = new Node3D[3];
    private SoundLoop _rush;
    private float _place;

    public override void _Ready()
    {
        Rings = new RingTarget[3];
        for (int i = 0; i < 3; i++)
        {
            AddChild(_wheels[i] = new Node3D { Position = Vector3.Forward * i * Gap });
            _wheels[i].AddChild(new MeshInstance3D { Mesh = WheelMesh });
            _wheels[i].AddChild(Rings[i] = new RingTarget { Name = $"WheelRing{i + 1}", Position = Vector3.Down * R });
        }
        _place = Locked ? 1f : 0f;
        _rush = SoundLoop.On(this, "clockwork", 0f, Vector3.Zero, .4f);
        Pose();
    }

    private void Pose()
    {
        float k = _place * _place * (3f - 2f * _place);
        for (int i = 0; i < 3; i++) _wheels[i].Rotation = new Vector3(0, 0, Rests[i] * (1f - k));
    }

    public override void _PhysicsProcess(double delta)
    {
        float want = Locked || Loose() ? 1f : 0f;
        _rush.Level = IsEqualApprox(want, _place) ? 0f : 1f;
        if (IsEqualApprox(want, _place)) return;
        _place = MoveToward(_place, want, (float)delta * (want > _place ? .5f : .9f));
        Pose();
        if (_place >= 1f) Sfx.Play("stone_stop", GlobalPosition, 0f, .8f);
    }
}

/// <summary>A tall vessel of bronze with a window, that fills with cold water or hot iron.</summary>
public partial class Vessel : Node3D
{
    public bool Hot, Full;
    public const float R = 1.35f, High = 2.8f;
    private MeshInstance3D _fill, _stream;
    private OmniLight3D _light;
    private float _place;
    private static readonly Dictionary<bool, Mesh> Shapes = new();
    /// <summary>Where the stream comes from, from this node.</summary>
    public Vector3 Spout = new(0, 7, 0);

    public override void _Ready()
    {
        if (!Shapes.TryGetValue(Hot, out var shape))
        {
            var paint = new Painter(913);
            Color skin = Hot ? Paint("5a4450") : Paint("3f5c6a"), sign = (Hot ? new Color("ff9a4a") : new Color("7fd6e8")).SrgbToLinear();
            paint.Shaft(Up(-.5f), Up(0), .3f, R * .8f, skin * .8f, 16);
            for (int i = 0; i < 16; i++)
            {
                // Staves with slits between them, through which one sees how full it is.
                float a = i * Tau / 16f;
                paint.Block(Radial(a) * R, new Vector3(.12f, High, .34f), skin * paint.Range(.85f, 1.1f), -a, rough: .006f);
            }
            foreach (float y in new[] { 0f, High * .5f, High }) paint.Ring3(Up(y), Vector3.Up, R + .05f, .09f, y == 0f || y == High ? Bronze : sign * .8f, 28);
            for (int i = 0; i < 4; i++) paint.Shaft(Radial(i * Tau / 4f + .3f) * R + Up(High), Up(High + 2.4f), .045f, .045f, Mason.Iron, 6);
            Shapes[Hot] = shape = paint.Bake(House.Look);
        }
        AddChild(new MeshInstance3D { Mesh = shape });
        var look = Hot ? VaultKit.Pigment(new Color("ff9238"), 2.4f) : VaultKit.Pigment(new Color("6fd3e6"), .7f, 1f);
        AddChild(_fill = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = R - .1f, BottomRadius = R - .1f, Height = 1f, RadialSegments = 20, Material = look }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        float fall = Spout.Y - .3f;
        AddChild(_stream = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .12f, BottomRadius = .19f, Height = fall, RadialSegments = 10, Material = look }, Position = new Vector3(0, .3f + fall / 2f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _light = VaultKit.Light(this, Up(High + .6f), Hot ? VaultKit.Flame : new Color("8fdcf0"), 11f, 0f);
        _place = Full ? 1f : 0f;
        Settle();
    }

    private void Settle()
    {
        _fill.Visible = _place > .01f;
        _fill.Scale = new Vector3(1, Max(.01f, _place * (High - .3f)), 1);
        _fill.Position = Up(.1f + _place * (High - .3f) / 2f);
        _stream.Visible = Full;
        _light.LightEnergy = (Hot ? 2.4f : 1.3f) * _place;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_place == (Full ? 1f : 0f)) { _stream.Visible = Full; return; }
        _place = MoveToward(_place, Full ? 1f : 0f, (float)delta * .3f);
        Settle();
    }
}

/// <summary>The eyelid over the hollow: ten bars of iron that meet in the middle, close enough to walk on, and fold away for good.</summary>
public partial class Eyelid : Node3D
{
    public float R = 9f;
    /// <summary>What stands in the middle and stays free.</summary>
    public float Hole = 2.4f;
    public bool Open;
    private readonly List<Node3D> _leaves = new();
    private StaticBody3D _body;

    public override void _Ready()
    {
        // One can stand on it and see through.
        AddChild(_body = new StaticBody3D { Name = "Lashes", CollisionLayer = Open ? 0u : Layers.World, CollisionMask = 0 });
        _body.AddToGroup("noclimb");
        _body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = R, Height = .2f }, Position = Vector3.Down * .1f });
        const int count = 10;
        var paint = new Painter(914);
        float wide = Tau / count;
        for (int i = 0; i <= 8; i++)
        {
            float a = (i / 8f - .5f) * wide * .92f;
            var way = new Vector3(Cos(a), 0, Sin(a));
            paint.Shaft(new Vector3(-R, 0, 0) + way * R, new Vector3(-R, 0, 0) + way * Hole, .045f, .035f, i % 4 == 0 ? Bronze * .8f : Mason.Iron * 1.2f, 6);
        }
        for (float r = Hole; r <= R; r += 1.1f)
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f - .5f) * wide * .92f, b = ((i + 1) / 6f - .5f) * wide * .92f;
                paint.Beam(new Vector3(-R + Cos(a) * r, 0, Sin(a) * r), new Vector3(-R + Cos(b) * r, 0, Sin(b) * r), .07f, .07f, r < Hole + .1f ? Bronze : Mason.Iron);
            }
        var leaf = paint.Bake(House.Look);
        for (int i = 0; i < count; i++)
        {
            // Every leaf turns on the rim.
            float a = i * wide;
            var foot = new Node3D { Position = Radial(a) * R, Rotation = new Vector3(0, -a, 0) };
            var hinge = new Node3D();
            AddChild(foot);
            foot.AddChild(hinge);
            hinge.AddChild(new MeshInstance3D { Mesh = leaf });
            hinge.Rotation = new Vector3(0, 0, Open ? 1.5f : 0f);
            _leaves.Add(hinge);
        }
    }

    public void Fold()
    {
        if (Open) return;
        Open = true;
        Sfx.Play("bridge_fall", GlobalPosition, 0f, .8f);
        var fold = CreateTween().SetParallel();
        for (int i = 0; i < _leaves.Count; i++) fold.TweenProperty(_leaves[i], "rotation:z", 1.5f, 1.8f).SetDelay(i * .12f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
        _body.CollisionLayer = 0;
    }
}

/// <summary>
/// A bell of glass as tall as a house. A root in the roof holds it; without the root it comes down on its stand. Its
/// crown has a crack, and only a heavy blade that comes from above goes through there.
/// </summary>
public partial class GlassBell : Node3D
{
    public const float R = 2.5f, High = 4f;
    /// <summary>Metres that it hangs above its stand.</summary>
    public float Drop = 7f;
    public bool Fallen, Broken;
    public event Action Landed, Shattered;
    private Node3D _bell, _crown, _chain;
    private Crown _hit;
    private float _speed;
    private bool _falling;
    private static Mesh _frame, _cap;
    private StandardMaterial3D _glass;

    /// <summary>The crown of the bell. It takes the blow and hands it on.</summary>
    public sealed partial class Crown : StaticBody3D, IHittable, INamed
    {
        public GlassBell Of;
        public string Label => "Cracked Crown";
        public bool TakeHit(in HitInfo hit) => Of.Struck(hit);
    }

    public override void _Ready()
    {
        if (_frame == null)
        {
            var paint = new Painter(915);
            float Wide(float t) => R * (t < .75f ? 1f - .28f * Pow(t / .75f, 2f) : .72f * Sqrt(Max(0f, 1f - Pow((t - .75f) / .27f, 2f))) + .02f);
            for (int i = 0; i < 10; i++)
                for (int k = 0; k < 10; k++)
                {
                    float a = i * Tau / 10f, t = k / 10f * .97f, u = (k + 1) / 10f * .97f;
                    paint.Shaft(Radial(a) * Wide(t) + Up(t * High), Radial(a) * Wide(u) + Up(u * High), .05f, .05f, Bronze * .8f, 5);
                }
            foreach (float t in new[] { 0f, .3f, .75f }) paint.Ring3(Up(t * High), Vector3.Up, Wide(t), t == 0f ? .13f : .06f, t == 0f ? Gold : Bronze, 30);
            _frame = paint.Bake(House.Look);
            // The crown: a cap with a ring, and a crack across it.
            paint.Shaft(Up(-.12f), Up(.06f), .95f, .82f, Paint("a8c9cf"), 14);
            paint.Shaft(Up(.06f), Up(.16f), .82f, .5f, Paint("c9e4e6"), 14);
            var p = new Vector3(-.8f, .1f, .1f);
            for (int i = 0; i < 8; i++) { var q = new Vector3(-.8f + .2f * (i + 1), .13f + .05f * Sin((i + 1) * .39f), paint.Range(-.22f, .22f)); paint.Beam(p, q, .07f, .08f, Paint("141322")); p = q; }
            paint.Ring(Up(.17f), .42f, .07f, Gold, 24);
            _cap = paint.Bake(House.Look);
        }
        AddChild(_bell = new Node3D { Name = "Bell", Position = Up(Fallen ? 0f : Drop) });
        _bell.AddChild(new MeshInstance3D { Mesh = _frame });
        _glass = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.62f, .86f, .92f, .17f), Roughness = .08f, RimEnabled = true, Rim = 1f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        _bell.AddChild(new MeshInstance3D { Name = "Glass", Mesh = new CylinderMesh { TopRadius = R * .72f, BottomRadius = R * .99f, Height = High * .75f, RadialSegments = 30, CapTop = false, CapBottom = false, Material = _glass }, Position = Up(High * .375f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _bell.AddChild(_crown = new Node3D { Position = Up(High) });
        _crown.AddChild(new MeshInstance3D { Mesh = _cap });
        _hit = new Crown { Name = "Crown", Of = this, CollisionLayer = Layers.World | Layers.Hittable, CollisionMask = 0 };
        _hit.AddToGroup("noclimb");
        _hit.AddToGroup("hittable");
        VaultKit.Cylinder(_hit, 1.5f, .5f, -.36f);
        _crown.AddChild(_hit);
        var body = new StaticBody3D { Name = "Shell", CollisionLayer = Layers.World, CollisionMask = 0 };
        body.AddToGroup("noclimb");
        VaultKit.Cylinder(body, R * .86f, High - .4f);
        _bell.AddChild(body);
        // What it hangs on, up to the root.
        var links = new Painter(918);
        for (int i = 0; i < 11; i++) links.Ring3(Up(High + .3f + i * .32f), i % 2 == 0 ? Vector3.Right : Vector3.Back, .17f, .05f, Mason.Iron * 1.3f, 10);
        _bell.AddChild(_chain = new MeshInstance3D { Mesh = links.Bake(House.Look), Visible = !Fallen });
        if (Broken) Gone();
    }

    private void Gone()
    {
        _crown.Visible = false;
        _hit.CollisionLayer = 0;
        _bell.GetNode<StaticBody3D>("Shell").CollisionLayer = 0;
        _bell.GetNode<MeshInstance3D>("Glass").Visible = false;
    }

    public void Release()
    {
        if (Fallen || _falling) return;
        _falling = true;
        _chain.Visible = false;
        Sfx.Play("rope_cut", _bell.GlobalPosition + Up(High), 2f, .6f);
    }

    internal bool Struck(in HitInfo hit)
    {
        var at = _crown.GlobalPosition;
        if (Broken) return false;
        if (!Fallen || hit.Weapon != WeaponId.Greatsword || !hit.Falling)
        {
            Sfx.Play("great_glass", at, 0f, hit.Weapon == WeaponId.Greatsword ? .8f : 1.2f);
            if (Fallen) DungeonDirector.Hud(this)?.Whisper(hit.Weapon == WeaponId.Greatsword ? "The whole bell sings, and the crack runs on by a finger. The blow has to come from above." : "It rings, and holds. This wants more weight, and it wants it from above.");
            return false;
        }
        Broken = true;
        Sfx.Play("glass_break", at, 4f);
        for (int i = 0; i < 6; i++) VaultKit.Shatter(GetParent(), at + Radial(i * Tau / 6f) * 1.2f - Up(.8f * (i % 3)), new Color("bfe6ee"), 22, 6f);
        DungeonDirector.Rumble(this, .25f, 24f);
        Gone();
        Shattered?.Invoke();
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_falling) return;
        // It never comes down on anybody.
        if (DungeonDirector.Hero(this) is { } hero)
        {
            var at = ToLocal(hero.GlobalPosition);
            if (new Vector2(at.X, at.Z).Length() < R + .5f && at.Y < _bell.Position.Y + .2f && at.Y > -1f) { _speed = 0f; return; }
        }
        _speed += 14f * (float)delta;
        _bell.Position = Up(Max(0f, _bell.Position.Y - _speed * (float)delta));
        if (_bell.Position.Y > 0f) return;
        (_falling, Fallen) = (false, true);
        Sfx.Play("great_glass", GlobalPosition + Up(2f), 6f, .5f);
        Sfx.Play("slam", GlobalPosition, 0f, .8f);
        DungeonDirector.Rumble(this, .3f, 30f);
        for (int i = 0; i < 6; i++) Fx.Dust(GetParent(), GlobalPosition + Radial(i * Tau / 6f) * R, 1.3f);
        Landed?.Invoke();
    }
}

/// <summary>Burnt clay around a casting. Only the greatsword goes through it.</summary>
public partial class ClayShell : StaticBody3D, IHittable, INamed
{
    public string Label => "Burnt Clay";
    public Vector3 Size = new(2f, 1.2f, 2f);
    public float Left = 4f;
    public Func<bool> When = () => true;
    public bool Broken;
    public event Action Shattered;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask) = (Broken ? 0u : Layers.World | Layers.Hittable, 0);
        AddToGroup("noclimb");
        AddToGroup("hittable");
        VaultKit.Box(this, Size, Up(Size.Y / 2f));
        var paint = new Painter(916);
        Color clay = Paint("9a6a4c"), dark = Paint("2a1c1a");
        // Four walls of clay, open at the top, where the metal goes in.
        foreach (int s in new[] { -1, 1 })
            for (int i = 0; i < 4; i++)
            {
                float k = (i - 1.5f) / 4f;
                paint.Block(new Vector3(k * Size.X, 0, s * (Size.Z / 2f - .12f)), new Vector3(Size.X / 4f - .02f, Size.Y * paint.Range(.92f, 1f), .24f), clay * paint.Range(.8f, 1.05f), rough: .03f);
                paint.Block(new Vector3(s * (Size.X / 2f - .12f), 0, k * Size.Z), new Vector3(.24f, Size.Y * paint.Range(.92f, 1f), Size.Z / 4f - .02f), clay * paint.Range(.8f, 1.05f), rough: .03f);
            }
        foreach (int s in new[] { -1, 1 })
        {
            var p = new Vector3(-.3f, .05f, s * (Size.Z / 2f + .012f));
            for (int i = 0; i < 6; i++) { var q = new Vector3(paint.Range(-.35f, .35f) * Size.X, Size.Y * (i + 1) / 6f, p.Z); paint.Beam(p, q, .05f, .03f, dark, Vector3.Back); p = q; }
        }
        AddChild(new MeshInstance3D { Name = "Clay", Mesh = paint.Bake(House.Look), Visible = !Broken });
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (Broken) return false;
        var at = GlobalPosition + Up(Size.Y * .6f);
        if (!When())
        {
            Sfx.Play("stone_knock", at, 0f, .8f);
            DungeonDirector.Hud(this)?.Whisper("The form is empty. As long as nothing is in it, it gives, and does not break.");
            return false;
        }
        if (hit.Weapon != WeaponId.Greatsword)
        {
            Sfx.Play("arrow_stone", at);
            DungeonDirector.Hud(this)?.Whisper("The clay is burnt as hard as stone. It has a crack, for somebody with a heavier blade.");
            return false;
        }
        Left -= hit.Damage;
        VaultKit.Shatter(GetParent(), at, new Color("a87350"), 24, 5f);
        DungeonDirector.Rumble(this, .15f, 16f);
        Sfx.Play("wall_break", at, Left > 0f ? -6f : -1f, 1.3f);
        if (Left > 0f) return true;
        Broken = true;
        CollisionLayer = 0;
        GetNode<MeshInstance3D>("Clay").Visible = false;
        for (int i = 0; i < 3; i++) VaultKit.Shatter(GetParent(), at + Radial(i * 2.1f) * .6f, new Color("8a5a42"), 18, 6f);
        Shattered?.Invoke();
        return true;
    }
}

/// <summary>A plate that stands in the way of a ray, or not. What moves it is somebody else's business.</summary>
public partial class LightStop : Optic
{
    public Func<bool> Shut = () => false;
    public LightStop() => Girth = 1.1f;
    public override void Take(Vector3 way, List<Vector3> on) { if (!Shut()) on.Add(way); }
}
