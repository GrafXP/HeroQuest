using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Monastery;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Lighthouse;

// 15 Wick room, 16 Lens chamber, 17 Upward boat.
public partial class Lighthouse
{
    // [texts]
    private const string SpotWords = "Low in the glass there is a dark spot, as large as a hand. It is on the outside.";
    // [/texts]

    /// <summary>The middle of the warden's floor and how far it reaches.</summary>
    private static readonly Vector3 Lens = new(-23, Low, 42);
    private const float Ring = 13f, Walk = 10.3f;
    public const int Posts = 6;

    /// <summary>What the fight asks for, without a fight: a feather behind a turning hood, light on a mask, an arrow into the wick.</summary>
    private void WickRoom()
    {
        _m.Open("WickRoom");
        _m.Shell(-30, -16, Low, -36, 14, 26, Lime, new Hole[] { new('N', -23, 3, Low, 4), new('S', -23, 3, Low, 4) });
        _m.Frame(V(-23, Low, 14), 0);
        _m.Frame(V(-23, Low, 26), Pi, sign: Gold);
        var door = Door("LensDoor", V(-23, Low, 26.5f), false, Did("wick"));
        const float z = 20f, y = Low + 3f;
        var lamp = Lamp("WickLamp", V(-29.3f, y, z), Vector3.Right, Did("wick"));
        var mask = _m.Put(new PracticeMask { Name = "Mask", Broken = Did("wick") }, V(-17.2f, Low, z), -Pi / 2f);
        var feather = Quill("WickFeather", V(-28.4f, Low + 1.6f, z), Pi / 2f);
        Paint.Shaft(V(-28.4f, Low, z), V(-28.4f, Low + .9f, z), .16f, .12f, Brass, 10);
        var hood = _m.Put(new TurningHood { Name = "Hood" }, V(-28.4f, Low, z));
        float left = 0f;
        feather.When = () => !Did("wick") && left <= 0f;
        feather.Struck += () => { left = 5.5f; lamp.Lit = true; feather.Rest(true); };
        _watch += () =>
        {
            mask.Clear = lamp.Lit;
            if (left <= 0f || (left -= 1f / Engine.PhysicsTicksPerSecond) > 0f || Did("wick")) return;
            lamp.Lit = false;
            feather.Rest(false);
        };
        mask.Pierced += () =>
        {
            Mark("wick");
            door.Open();
            Music.Sting("solved");
        };
        _m.Put(new Tablet { Name = "WickWord", Text = "In the light every hood is clear. What burns inside can be reached by nothing but an arrow." }, V(-20f, Low, 15.4f), 0);
        _m.Put(new ArrowRack { Fills = 30 }, V(-25.6f, Low, 25f));
        foreach (float x in new[] { -28f, -18f }) { _m.Sconce(V(x, Low + 3.6f, 14), Vector3.Back, 7f, 1.2f); _m.Sconce(V(x, Low + 3.6f, 26), Vector3.Forward, 7f, 1.2f); }
        Pennant(V(-26.4f, -37, 25.95f), Pi, 1.4f, 4.6f, Coral);
        Pennant(V(-19.6f, -37, 25.95f), Pi, 1.4f, 4.6f, Coral);
        Picture(V(-23f, Low + 5.6f, 14.04f), 0, 2.6f, 1.05f, SecondWarden);
        Jug(V(-29.2f, Low, 24.9f), true);
        Jug(V(-28.4f, Low, 25.3f), true);
        Jug(V(-16.8f, Low, 25.2f));
        Rest("WickRest", V(-23, Low, 23f), Pi, V(8, 3, 4));
        _m.Close();
    }

    /// <summary>A figure with a lamp for a head, between posts that shine on it.</summary>
    private void SecondWarden(Func<float, float, float, Vector3> p)
    {
        var tone = TheSink.Signs[1].SrgbToLinear();
        for (int i = 0; i < 6; i++) { float x = -2.2f + i * .88f; Stroke(p, x, -.95f, x, .3f, .05f, .008f, Brass); Disc(p, x, .36f, .1f, .01f, Gold); }
        for (int i = 0; i < 7; i++) Stroke(p, -2.4f + i * .7f, -.96f, -2f + i * .7f, -.9f, .05f, .01f, Foam);
        Paint.Tri(p(-.5f, -.92f, .012f), p(.5f, -.92f, .012f), p(0, .5f, .012f), tone * .8f);
        Disc(p, 0, .55f, .34f, .016f, Brass, 18);
        Disc(p, 0, .55f, .28f, .018f, Foam, 18);
        Paint.Tri(p(-.09f, .4f, .022f), p(.09f, .4f, .022f), p(0, .78f, .022f), Coral);
        for (int i = 0; i < 3; i++) Stroke(p, Cos(.5f + i * 1.07f) * .32f, .55f + Sin(.5f + i * 1.07f) * .32f, Cos(.5f + i * 1.07f) * .6f, .55f + Sin(.5f + i * 1.07f) * .55f, .11f, .014f, Brass);
        Stroke(p, .62f, -.9f, .62f, .9f, .04f, .014f, Mason.Pine);
    }

    // ---- the chamber -------------------------------------------------------------------------------------------
    private readonly Beacon[] _posts = new Beacon[Posts];
    private MeshInstance3D _pipes;
    private StandardMaterial3D _pipeGlow;
    /// <summary>The last act: a feather opens the light of the next post, clockwise.</summary>
    public bool Linked { get; private set; }

    /// <summary>Where the warden stands in front of a post.</summary>
    public static Vector3 PostAt(int i) => Lens + Radial(i * Tau / Posts) * Walk;
    /// <summary>The post that the feather of this one opens.</summary>
    public int Fed(int i) => Linked ? (i + 1) % Posts : i;
    public bool Armed(int i) => _posts[i].Armed;
    public void Arm(int i, bool on) => _posts[i].Set(on);
    public Vector3 QuillAt(int i) => _posts[i].GetNode<Node3D>("Feather").GlobalPosition;
    /// <summary>A stripe on the floor shows where the warden goes next. -1: nowhere.</summary>
    public void Stripe(int post) { for (int i = 0; i < Posts; i++) _posts[i].Marked = i == post; }

    public void Link(bool on)
    {
        Linked = on;
        _pipeGlow.EmissionEnergyMultiplier = on ? 1.4f : .05f;
    }

    /// <summary>All as it was before the fight.</summary>
    public void Quiet()
    {
        for (int i = 0; i < Posts; i++) if (_posts[i] != null) _posts[i].Set(false);
        Stripe(-1);
        Link(false);
    }

    private void LensChamber()
    {
        _m.Open("LensChamber");
        Neck(Lens, Ring, 3, 2f, .4f);
        Neck(Lens, Ring, 1, 2f, .4f);
        Drum(Lens, Ring, 15f, new[] { (-Pi / 2f, 3.4f, 0f, 4.6f), (Pi / 2f, 3.4f, 0f, 4.6f) }, Wet * 1.1f, Sea * .8f, 42, 1.7f);
        _m.Slab(Lens.X - Ring - 1f, Lens.X + Ring + 1f, Lens.Z - Ring - .4f, Lens.Z + Ring + .4f, Low, 1f, Surface.Flags, Deck);
        _m.Box(Lens.X - Ring - 1f, Lens.X + Ring + 1f, Low + 15f, Low + 16f, Lens.Z - Ring - 1f, Lens.Z + Ring + 1f, Surface.Stone, Wet, "Walls", "B");
        // Rings of the lens in the floor, and a gallery in the middle that stands still.
        foreach (var (r, w, col) in new[] { (12.6f, .2f, Brass), (Walk + .9f, .1f, Foam), (Walk - .9f, .1f, Foam), (6.6f, .16f, Gold), (3.5f, .3f, Gold) }) Paint.Ring(Lens + Up(.012f), r, w, col, 72);
        Paint.Ring(Lens + Up(.014f), 3.2f, 3.2f, Night * 1.4f, 40);
        for (int i = 0; i < 12; i++) Paint.Tri(Lens + Radial(i * Tau / 12f - .06f) * .7f + Up(.02f), Lens + Radial(i * Tau / 12f + .06f) * .7f + Up(.02f), Lens + Radial(i * Tau / 12f) * 2.9f + Up(.02f), i % 2 == 0 ? Gold : Brass);
        for (int i = 0; i < 48; i++) if (i % 2 == 0) Paint.Ring(Lens + Radial(i * Tau / 48f) * Walk + Up(.014f), .12f, .12f, Foam * .8f, 8);
        foreach (float a in new[] { .3f, .3f + Pi }) _m.Put(new ArrowRack { Fills = 30 }, Lens + Radial(a) * 2.6f);
        for (int i = 0; i < Posts; i++)
        {
            float a = i * Tau / Posts;
            int me = i;
            var post = _posts[i] = _m.Put(new Beacon { Name = $"Post{i + 1}" }, PostAt(i), -a - Pi / 2f);
            post.Struck += () => { if (GetNodeOrNull<BossRoom>("LensChamber/Lair")?.Boss is Lamplighter { Asleep: false, Fallen: false }) Arm(Fed(me), true); };
            // Half columns that carry the ribs of the roof.
            var foot = Lens + Radial(a + Pi / 6f) * (Ring - .05f);
            if (i is not (1 or 4)) { _m.Solid(foot, .4f, 10.6f); Paint.Shaft(foot, foot + Up(10.6f), .42f, .34f, Deck, 10); Paint.Shaft(foot + Up(10.6f), foot + Up(11.2f), .36f, .7f, Brass, 10); }
            Paint.Beam(foot + Up(11f), Lens + Radial(a + Pi / 6f) * 2f + Up(14.4f), .4f, .5f, Mason.Iron);
        }
        // The pipes from post to post. They lie dark until the warden opens them.
        _pipeGlow = new StandardMaterial3D { AlbedoColor = new Color("a7672f"), EmissionEnabled = true, Emission = Light.White, EmissionEnergyMultiplier = .05f };
        var pipes = new Painter(52);
        for (int i = 0; i < Posts; i++)
            for (int k = 0; k < 8; k++)
            {
                float a = i * Tau / Posts + .08f, b = (i + 1) * Tau / Posts - .08f;
                pipes.Shaft(Lens + Radial(Lerp(a, b, k / 8f)) * 12.1f + Up(.12f), Lens + Radial(Lerp(a, b, (k + 1) / 8f)) * 12.1f + Up(.12f), .11f, .11f, Brass, 7);
                if (k is 3 or 5) { float m = Lerp(a, b, (k + .5f) / 8f); foreach (int s in new[] { -1, 1 }) pipes.Beam(Lens + Radial(m) * 12.1f + Up(.26f), Lens + Radial(m - .035f) * (12.1f + s * .3f) + Up(.26f), .07f, .05f, Gold); }
            }
        _m.Put(_pipes = new MeshInstance3D { Name = "Pipes", Mesh = pipes.Bake(_pipeGlow) }, Vector3.Zero);

        Door("LensGate", Lens + V(0, 0, -Ring - 1f), false, true);
        Door("LensExit", Lens + V(0, 0, Ring + 1f), false, false);
        _m.Put(new BossRoom { Name = "Lair", Scene = "res://scenes/Lamplighter.tscn", Size = V(17, 6, 17), BossAt = Radial(0f) * Walk, BossYaw = 90f, Entrance = "../LensGate", Exit = "../LensExit", Id = "lighthouse_warden" }, Lens);
        if (Did("warden"))
        {
            // The warden stays, and looks after the light.
            var keeper = GD.Load<PackedScene>("res://scenes/Lamplighter.tscn").Instantiate<Lamplighter>();
            keeper.Relieved = true;
            _m.Put(keeper, PostAt(3) + Radial(Pi) * .6f, -Pi / 2f);
        }
        for (int i = 0; i < 6; i++) _m.Sconce(Lens + Radial(Pi / 6f + .22f + i * Tau / 6f) * (Ring - .1f) + Up(4.2f), -Radial(Pi / 6f + .22f + i * Tau / 6f), 9f, 1.4f);
        _m.Shine(Lens + V(4, 14f, 3), Lens, 40f, 8f, new Color(.82f, .95f, 1f), 2f);
        _m.Shine(Lens + V(-5, 14f, -5), Lens + V(1, 0, 3), 36f, 5f, new Color(.7f, .92f, 1f), 1.8f);
        _m.Put(new Sight { Name = "SpotSight", Words = SpotWords, Near = 1.8f }, Lens + Radial(.5f) * 12f + Up(.4f));
        Paint.Block(Lens + Radial(.5f) * 12.4f + Up(.3f), V(.2f, .3f, .24f), Night * .5f, -.5f, rough: .03f);
        _m.Close();
    }

    /// <summary>The ship that sailed down the bottle goes up again as soon as the great lamp points at the sky.</summary>
    private void UpwardBoat()
    {
        const float roof = Low + 8f;
        var foot = V(-23, Low, 66f);
        _m.Open("UpwardBoat");
        _m.Shell(-32, -14, Low, roof, 58, 70, Lime, new Hole[] { new('N', -23, 3, Low, 4) }, roofPits: new[] { new Pit(foot.X - 2.4f, foot.X + 2.4f, foot.Z - 2.4f, foot.Z + 2.4f) });
        _m.Frame(V(-23, Low, 58), 0);
        _m.Shell(foot.X - 2.4f, foot.X + 2.4f, roof + 1f, Low + 26f, foot.Z - 2.4f, foot.Z + 2.4f, Wet, Array.Empty<Hole>(), Surface.Stone, ground: false, roof: false);
        _m.Put(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(5f, 5f), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(.86f, .96f, 1f) * 1.6f, CullMode = BaseMaterial3D.CullModeEnum.Disabled } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, foot + Up(25.6f)).RotationDegrees = new Vector3(90, 0, 0);
        var hull = _m.Loose(ShipHull);
        var none = _m.Loose(() => Paint.Block(Vector3.Zero, V(.1f, .1f, .1f), Slate));
        var boat = _m.Put(new Hoist { Name = "Boat", Rise = 14f, Seconds = 8f, Wheel = 6f, Weight = V(-.9f, 40f, 0), LowerStone = V(0, -66, 0), UpperStone = V(0, -66, 3), Deck = hull, Stone = none, Held = !Over }, foot + Up(1.4f));
        _m.Put(new Portal { Name = "WayUp", Scene = Outside, Arrival = "LighthouseStair", Size = V(4, 2, 4) }, foot + Up(10f));
        // A quay around the ship.
        _m.Ledge(foot.X - 5f, foot.X - 1.6f, foot.Z - 3f, foot.Z + 3f, Low, Low + 1.4f, Surface.PlanksX, Mason.Oak * 1.2f);
        _m.Ledge(foot.X + 1.6f, foot.X + 5f, foot.Z - 3f, foot.Z + 3f, Low, Low + 1.4f, Surface.PlanksX, Mason.Oak * 1.2f);
        _m.Stair(V(foot.X + 3.2f, Low, foot.Z - 5.8f), V(foot.X + 3.2f, Low + 1.4f, foot.Z - 3f), 2.6f);
        _m.Stair(V(foot.X - 3.2f, Low, foot.Z - 5.8f), V(foot.X - 3.2f, Low + 1.4f, foot.Z - 3f), 2.6f);
        Pool(foot.X - 1.6f, foot.X + 1.6f, foot.Z - 3f, foot.Z + 3f, Low + .5f);
        // Between the quays a kerb at either end holds the water in.
        foreach (int s in new[] { -1, 1 }) _m.Box(foot.X - 1.6f, foot.X + 1.6f, Low, Low + .58f, foot.Z + s * 3.1f - .2f, foot.Z + s * 3.1f + .2f, Surface.Stone, Slate, "Walls", "NST");

        // The great lamp. It has pointed down since anybody can remember.
        var lamp = V(-28.6f, Low, 61.4f);
        Paint.Shaft(lamp, lamp + Up(.5f), 1.1f, .9f, Slate, 18);
        foreach (int s in new[] { -1, 1 }) Paint.Block(lamp + V(0, .4f, s * .98f), V(.5f, 2.2f, .2f), Mason.Iron, rough: .005f);
        _m.Solid(lamp, 1.15f, 2.8f);
        var head = _m.Put(new Node3D { Name = "GreatHead", Rotation = new Vector3(0, 0, Over ? 0f : Pi) }, lamp + Up(2.2f));
        head.AddChild(new MeshInstance3D { Mesh = _m.Loose(() =>
        {
            Paint.Shaft(Up(-.8f), Up(-.3f), .35f, .82f, Brass * .8f, 18);
            Paint.Shaft(Up(-.3f), Up(.6f), .82f, .86f, Brass, 18);
            Paint.Shaft(Up(.6f), Up(.76f), .95f, .95f, Gold, 20);
            Paint.Shaft(V(0, 0, -1f), V(0, 0, 1f), .12f, .12f, Mason.Iron, 9);
        }) });
        var glow = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Light.White * 1.7f };
        head.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .78f, BottomRadius = .78f, Height = .05f, RadialSegments = 24, Material = glow }, Position = Up(.79f) });
        var ray = _m.Put(new PilotLamp { Name = "GreatRay", Way = Over ? Vector3.Up : Vector3.Down, Bare = true, Lit = Over }, lamp + Up(3.2f));
        var turn = Crank("GreatCrank", V(-28.6f, Low, 59.3f), Lang.Key("Turn the great lamp"), () =>
        {
            GameState.Finish(Story);
            boat.Held = false;
            Music.Sting("breath_taken");
            Sfx.Play("hour_turn", head.GlobalPosition);
            var tween = CreateTween();
            tween.TweenProperty(head, "rotation:z", 0f, 2.4f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
            tween.TweenCallback(Callable.From(() => { (ray.Way, ray.Lit) = (Vector3.Up, true); Sfx.Play("shell_light", head.GlobalPosition, 4f, .6f); }));
            Overlay.Announce("The Light Goes Up", "Over the sea the beam turns again, and what crawls at night keeps away from it.");
        });
        turn.When = () => !Over;
        foreach (var (at, out_) in new[] { (V(-32, Low + 3.4f, 66), Vector3.Right), (V(-14, Low + 3.4f, 62), Vector3.Left), (V(-14, Low + 3.4f, 68), Vector3.Left), (V(-23, Low + 4f, 70), Vector3.Forward) }) _m.Sconce(at, out_, 8.5f, 1.4f);
        Pennant(V(-18.6f, roof - .6f, 69.95f), Pi, 1.6f, 5f, Sea);
        Pennant(V(-27.4f, roof - .6f, 69.95f), Pi, 1.6f, 5f, Coral);
        Barrel(V(-15f, Low, 69));
        Barrel(V(-15.9f, Low, 69.2f), .85f);
        Coil(V(-16f, Low, 60f), .7f);
        Rest("BoatRest", V(-23, Low, 60), Pi, V(6, 3, 4));
        _m.Close();
    }
}

/// <summary>A post of the lens chamber: a feather on the wall, and above the warden's path a lamp that it opens. +Z looks to the middle.</summary>
public partial class Beacon : Node3D
{
    public bool Armed { get; private set; }
    public bool Marked;
    public event Action Struck;
    private Feather _feather;
    private MeshInstance3D _ray, _stripe;
    private OmniLight3D _light;
    private StandardMaterial3D _glow;
    private float _k, _m;

    public override void _Ready()
    {
        // The node stands on the warden's path. The wall is 2.7 m behind it.
        var paint = new Painter(53);
        var wall = new Vector3(0, 0, -2.35f);
        paint.Shaft(wall, wall + Up(.4f), .42f, .34f, Mason.Slate, 12);
        paint.Shaft(wall + Up(.3f), wall + Up(7.4f), .2f, .14f, Bronze, 10);
        foreach (float y in new[] { .5f, 1.3f, 5f, 7.2f }) paint.Shaft(wall + Up(y), wall + Up(y + .12f), .27f, .27f, Gold, 10);
        paint.Beam(wall + Up(7.3f), Up(7.6f), .16f, .2f, Bronze);
        paint.Shaft(Up(7.2f), Up(8f), .75f, .3f, Mason.Iron, 16);
        paint.Shaft(Up(7.08f), Up(7.24f), .84f, .84f, Gold, 18);
        AddChild(new MeshInstance3D { Mesh = paint.Bake(Light.Paint) });
        var post = new StaticBody3D { Name = "Post", CollisionLayer = Layers.World, CollisionMask = 0, Position = wall };
        post.AddToGroup("noclimb");
        VaultKit.Cylinder(post, .4f, .4f);
        VaultKit.Cylinder(post, .2f, 7.4f);
        AddChild(post);
        AddChild(_feather = new Feather { Name = "Feather", Position = wall + new Vector3(0, 2.7f, .32f), Size = 1.35f });
        _feather.When = () => !Armed;
        _feather.Struck += () => { _feather.Rest(false); Struck?.Invoke(); };
        // Thin enough that whoever stands in it can still be seen.
        var beam = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/lightbeam.gdshader") };
        beam.SetShaderParameter("power", .3f);
        AddChild(_ray = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .55f, BottomRadius = 1.35f, Height = 7.1f, RadialSegments = 22, Rings = 1, CapTop = false, CapBottom = false, Material = beam }, Position = Up(3.55f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
        _light = VaultKit.Light(this, Up(2.6f), Light.White, 8f, 0f);
        _glow = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoColor = new Color(1f, .8f, .45f, 0f) };
        AddChild(_stripe = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(.7f, 6.4f), Material = _glow }, Position = new Vector3(0, .03f, 3.6f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
    }

    public void Set(bool on)
    {
        if (on == Armed) return;
        Armed = on;
        Sfx.Play(on ? "shell_light" : "glass_fold", GlobalPosition + Up(4f), on ? 2f : -4f, on ? .8f : 1.1f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _k = MoveToward(_k, Armed ? 1f : 0f, dt * 4f);
        _m = MoveToward(_m, Marked ? 1f : 0f, dt * 3f);
        (_ray.Visible, _stripe.Visible) = (_k > .01f, _m > .01f);
        _ray.Scale = new Vector3(.3f + .7f * _k, 1f, .3f + .7f * _k);
        _light.LightEnergy = 1.7f * _k;
        _glow.AlbedoColor = _glow.AlbedoColor with { A = _m * (.55f + .2f * Sin(Time.GetTicksMsec() * .008f)) };
    }
}

/// <summary>A drum of split silk that turns around a feather. It is open on one side.</summary>
public partial class TurningHood : AnimatableBody3D
{
    private const float R = 1f, High = 3f, Seconds = 5f;
    private const int Parts = 16, Gap = 5;
    private float _time;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask, SyncToPhysics) = (Layers.World, 0, false);
        AddToGroup("noclimb");
        var paint = new Painter(54);
        for (int i = 0; i < Parts; i++)
        {
            float a = i * Tau / Parts, b = (i + 1) * Tau / Parts;
            foreach (float y in new[] { .08f, High }) paint.Shaft(Radial(a) * R + Up(y), Radial(b) * R + Up(y), .05f, .05f, Bronze, 6);
            if (i < Gap) continue;
            var col = Painter.Paint(i % 2 == 0 ? "b8503f" : "c96a52");
            foreach (var inside in new[] { Up(1f), Radial((a + b) / 2f) * 6f })
            {
                paint.Face(Radial(a) * R + Up(.1f), Radial(b) * R + Up(.1f), Radial(b) * R + Up(High), inside, col);
                paint.Face(Radial(a) * R + Up(.1f), Radial(b) * R + Up(High), Radial(a) * R + Up(High), inside, col);
            }
            var body = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(.12f, High, Tau * R / Parts * 1.06f) }, Transform = new Transform3D(new Basis(Vector3.Up, -(a + b) / 2f), Radial((a + b) / 2f) * R + Up(High / 2f)) };
            AddChild(body);
        }
        // Torn ribbons mark the open side.
        foreach (int i in new[] { 0, Gap }) for (int k = 0; k < 4; k++) paint.Quad(Radial(i * Tau / Parts) * R + Up(2.9f - k * .7f), Radial(i * Tau / Parts) * (R + .04f) + Up(2.6f - k * .7f), Radial(i * Tau / Parts + (i == 0 ? .16f : -.16f)) * R + Up(2.4f - k * .7f), Radial(i * Tau / Parts + (i == 0 ? .1f : -.1f)) * R + Up(2.8f - k * .7f), Gold, .3f);
        AddChild(new MeshInstance3D { Mesh = paint.Bake(Light.Paint) });
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        Rotation = new Vector3(0, Tau * _time / Seconds, 0);
    }
}

/// <summary>A hood of glass on a stand. In the light it is clear, and an arrow finds the wick in it. +Z looks into the room.</summary>
public partial class PracticeMask : StaticBody3D, IHittable, INamed
{
    public string Label => "Hood";
    public bool Clear, Broken;
    public event Action Pierced;
    private StandardMaterial3D _glass;
    private MeshInstance3D _flame;
    private bool _told;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask) = (Layers.World | Layers.Hittable, 0);
        AddToGroup("noclimb");
        AddToGroup("hittable");
        var paint = new Painter(55);
        paint.Shaft(Vector3.Zero, Up(.3f), .7f, .6f, Mason.Slate, 14);
        paint.Shaft(Up(.3f), Up(2.2f), .14f, .12f, Bronze, 10);
        for (int i = 0; i < 8; i++) { float a = i * Tau / 8f; paint.Beam(Up(1.9f) + Radial(a) * .2f, Up(.7f) + Radial(a) * .75f, .32f, .03f, Painter.Paint("27404f")); }
        for (int i = 0; i < 18; i++) foreach (var (y, r) in new[] { (2.25f, .62f), (3.7f, .5f) }) paint.Shaft(Up(y) + Radial(i * Tau / 18f) * r, Up(y) + Radial((i + 1) * Tau / 18f) * r, .07f, .07f, Gold, 6);
        paint.Shaft(Up(3.7f), Up(4.15f), .5f, .06f, Bronze, 14);
        AddChild(new MeshInstance3D { Mesh = paint.Bake(Light.Paint) });
        _glass = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.86f, .93f, .9f, .96f), Roughness = .12f, RimEnabled = true, Rim = .7f };
        AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .5f, BottomRadius = .62f, Height = 1.45f, RadialSegments = 22, Material = _glass }, Position = Up(2.98f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddChild(_flame = new MeshInstance3D { Mesh = new SphereMesh { Radius = .15f, Height = .5f, RadialSegments = 12, Rings = 8, Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, .82f, .5f) * 1.6f } }, Position = Up(2.9f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        VaultKit.Cylinder(this, .65f, 4f);
        if (Broken) _flame.Visible = false;
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (Broken) return false;
        if (!Clear || !hit.Ranged)
        {
            Sfx.Play("glass_ring", GlobalPosition + Up(3f), -2f);
            if (!_told && !Clear) DungeonDirector.Hud(this)?.Whisper("The glass is blind and too hard. Something has to shine on it.");
            _told = true;
            return false;
        }
        Broken = true;
        _flame.Visible = false;
        Sfx.Play("glass_ring", GlobalPosition + Up(3f), 2f, .7f);
        VaultKit.Shatter(GetParent(), GlobalPosition + Up(3f), new Color("ffe2a1"), 22, 5f, true);
        Pierced?.Invoke();
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        float a = Clear || Broken ? .2f : .96f;
        _glass.AlbedoColor = _glass.AlbedoColor with { A = MoveToward(_glass.AlbedoColor.A, a, (float)delta * 2.4f) };
        _flame.Scale = Vector3.One * (1f + .12f * Sin(Time.GetTicksMsec() * .013f));
    }
}
