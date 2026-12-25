using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>
/// Trail H. The house on the rim of the Sink broke in two, and both halves still have something to say to each other. A
/// row of slabs keeps the knock of the toll keeper, a beam of light goes down the chimney, three pots in the cellar learn
/// the same knock, and a window lies on the floor of the Sink. The wind that comes of it is in BothHalvesOfAHouse.Echo.cs.
/// </summary>
public partial class BothHalvesOfAHouse : Trail
{
    // [texts]
    private const string Title = "Both Halves of a House";
    private const string RoadLook = "A model of the old road, from the toll house to the farm, with four stones in it and a little cart. In front of it four slabs lie in the ground. At one end of them stands the sign of the toll house, at the other the sign of the farm.";
    private const string CartKnocks = "The little cart knocks twice, rolls on without a sound, and knocks once more.";
    private const string PegsOut = "The bar rises a hand's breadth and falls. All the slabs come up again.";
    private const string BarUp = "Two slabs, a gap, and one: the bar goes up as it once did for every cart. A strip of copper slides out of the post, with holes in it in the same rhythm, and on the way it falls down a chute, towards the Sink. On the post somebody has drawn a shutter that is broken in the middle.";
    private const string LensLook = "A lens on a stand catches the light, by day the sun's and by night that of its own little lamp, and throws it onto a mirror in half a shutter. The shutter swings, and the mirror tips. In the chimney two flues are open.";
    private const string FlueRubble = "Down there it is black, and one smells old soot. The flue ends in rubble.";
    private const string FlueGreen = "The flue has no floor any more. Far, far below, between broken tiles, a little green rectangle.";
    private const string LightRubble = "The light falls into the flue and lies on rubble.";
    private const string LightFalls = "The light falls into the flue and does not stop. Far below something green flashes up, and in the chimney a cord goes tight that has hung slack for a long time.";
    private const string PotsLook = "Three pots under three drips, and two lids. What drips onto a lid runs on into the next pot. The middle pot is cracked: whatever it catches runs out on that side. The last one has a second mouth further down, and a float in it that wants to go up.";
    private const string PotsSing = "The last pot is full to the brim, and it begins to sing: two short notes and a long one. The float lifts a roll of clay out of the wall with the same three marks, and the water finds a crack that leads down to the floor of the Sink.";
    private const string WindowLook = "A window with five slats lies on the rubble, and its red hinges are on the wrong side. It belongs to the shutter that still hangs up there on the rim. What is missing up there must be here, and what is there must not be here twice.";
    private const string SlatsClash = "The window comes up halfway. Slat strikes against slat somewhere, or a gap stays open, and it falls back onto the rubble.";
    private const string WindowUp = "The window stands. Where the other half has a slat it has a gap, and the other way round. A hook catches it from above, and when the Sink breathes, it opens and closes like the jaw of a bellows.";
    // [/texts]

    protected override string Name_ => Title;
    protected override string[] Steps => new[] { "trail_h1", "trail_h2", "trail_h3", "trail_h4", "trail_h5", "trail_h6" };
    protected override string Emblem => "shutter";
    private static readonly Color Green = Paint("38625a"), Tile = Paint("9c4932"), Glass = Paint("a9d3cf"), Basalt = Paint("49525c"), Copper = Paint("c9773f"), Cloth = Paint("d9c79c"), Beam_ = Paint("fff0b0");
    private float _time;

    /// <summary>The floor of the Sink in its middle.</summary>
    private Vector3 Middle => new(Land.SinkCenter.X, Land.Sink.Floor, Land.SinkCenter.Y);
    private static Transform3D Towards(Vector3 at, Vector3 to) => new(new Basis(Vector3.Up, Atan2(to.X - at.X, to.Z - at.Z)), at);
    /// <summary>The half house on the rim, in the frame in which TheSink has built it: +Z looks into the Sink, the edge is at 3.4.</summary>
    private Transform3D House_()
    {
        const float a = 331f;
        float r = Land.Sink.RimAt(a) + 3.4f;
        return Towards(On(Middle.X + Cos(DegToRad(a)) * r, Middle.Z + Sin(DegToRad(a)) * r) - Up(.1f), Middle);
    }

    protected override void Raise()
    {
        TollWithoutBooth();
        RoomWithNoFloor();
        DryWaterfall();
        WindowInTheGround();
        EchoGoesUp();
        AgainstTheWater();
    }

    // ---- H1: the toll without a booth ------------------------------------------------------------------------------------
    private Transform3D _tollAt;
    private readonly Node3D[] _slabs = new Node3D[4];
    private readonly bool[] _pressed = new bool[4];
    private static readonly bool[] Knock = { true, true, false, true };
    private Node3D _miniCart, _bar, _strip;
    private float _cartRun = -1f, _barUp;
    private bool _barTries;
    private int _knocked;
    private static float SlabX(int i) => -2.4f + i * 1.6f;

    private void TollWithoutBooth()
    {
        const string id = "trail_h1";
        bool done = Did(id);
        var at = _tollAt = Facing(464.4f, 551f, 0f);
        Paint.At = at;
        // The way with its two ends: in the west the toll house, in the east the farm.
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -.3f, 1.3f), new Vector3(7.8f, .33f, 1.9f), Grey * .78f, rough: .02f);
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * 4.05f, -.4f, .55f), new Vector3(s * 4.05f, 1.45f, .55f), .07f, .06f, Tar, 7);
        // The model stands behind it, and whoever built it stood on the other side: its toll house is on the right.
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * 1.5f, -.3f, -1f), new Vector3(.2f, 1.1f, .6f), Tar, rough: .006f);
        Paint.Block(new Vector3(0, .78f, -1f), new Vector3(3.9f, .1f, .95f), Pine, rough: .005f);
        Paint.Firm = false;
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Block(new Vector3(s * 4.05f, 1f, .6f), new Vector3(.62f, .6f, .05f), Bone, rough: .003f);
            Signs.Draw(Paint, s < 0 ? "toll" : "farm", new Vector3(s * 4.05f, 1.3f, .63f), .5f, Tar, Red);
        }
        Paint.Block(new Vector3(0, .88f, -1f), new Vector3(3.7f, .04f, .85f), Moss * .8f, rough: .01f);
        Paint.Block(new Vector3(0, .91f, -.92f), new Vector3(3.5f, .02f, .3f), Lime * .8f, rough: .004f);
        for (int i = 0; i < 4; i++) Paint.Block(new Vector3(-StoneX(i), .92f, -.92f), new Vector3(.26f, i == 2 ? .012f : .05f, .3f), i == 2 ? Grey * .6f : Grey, rough: .006f);
        // Small as they are, one knows them again.
        Paint.Block(new Vector3(1.6f, .9f, -1.22f), new Vector3(.34f, .26f, .26f), Grey, rough: .01f);
        Paint.Beam(new Vector3(1.42f, 1.2f, -1.22f), new Vector3(1.78f, 1.2f, -1.22f), .3f, .06f, Tile);
        Paint.Beam(new Vector3(1.44f, 1.08f, -1.02f), new Vector3(1.44f, 1.08f, -.72f), .03f, .03f, Red);
        Paint.Block(new Vector3(-1.6f, .9f, -1.22f), new Vector3(.4f, .2f, .28f), Lime, rough: .01f);
        Paint.Beam(new Vector3(-1.84f, 1.16f, -1.22f), new Vector3(-1.36f, 1.16f, -1.22f), .34f, .08f, Bronze);
        foreach (int s in new[] { -1, 1 }) Signs.Draw(Paint, s > 0 ? "toll" : "farm", new Vector3(s * 1.6f, .83f, -.51f), .1f, Bone, Bone);
        // The bar at the farm end.
        Paint.Firm = true;
        Paint.Block(new Vector3(4.9f, -.3f, 2.1f), new Vector3(.36f, 1.25f, .36f), Grey, rough: .02f);
        Paint.Firm = false;
        Flush("TollRoad", 200f, false);
        for (int i = 0; i < 4; i++)
        {
            _slabs[i] = Put(Thing("Slab", () => { Paint.Block(Up(-.05f), new Vector3(1.2f, .1f, 1.3f), Grey, rough: .008f); foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * .42f, .055f, -.4f), new Vector3(s * .42f, .055f, .4f), .05f, .012f, Bronze); }), at);
        }
        _miniCart = Put(Thing("MiniCart", () => { Paint.Block(Up(.05f), new Vector3(.2f, .08f, .16f), Red, rough: .004f); foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .06f, .04f, e * .085f), new Vector3(s * .06f, .04f, e * .1f), .045f, .045f, Tar, 9); }), at);
        _bar = Put(Thing("TollBar", () => { for (int i = 0; i < 8; i++) Paint.Beam(new Vector3(0, 0, -i * .3f), new Vector3(0, 0, -(i + 1) * .3f), .09f, .09f, i % 2 == 0 ? Red : Bone); }), at);
        _strip = Put(Thing("PunchedStrip", () => PunchedStrip()), at * new Transform3D(new Basis(Vector3.Right, -.5f), new Vector3(4.9f, .98f, 2.36f)));
        LeverAt("RoadCrank", at * Shift(2.6f, 0, -.7f), Lang.Key("Send the little cart"), () => { (_cartRun, _knocked) = (0f, 0); }, () => _cartRun < 0f).Near = 1.4f;
        LeverAt("BarLever", at * Shift(4.1f, 0, 2.6f), Lang.Key("Raise the bar"), RaiseBar, () => !_barTries && !Did(id)).Near = 1.4f;
        Look("RoadLook", at * Shift(-1.2f, 0, .1f), RoadLook, 1.5f);
        PostAt(id, Facing(469.6f, 550.2f, 10f), "hoops", "chimneys");
        if (done) { (_barUp, _pressed[0], _pressed[1], _pressed[3]) = (1f, true, true, true); }
        PoseToll(1f);
    }

    /// <summary>Where a stone lies on the model, counted from the toll house.</summary>
    private static float StoneX(int i) => -1.05f + i * .7f;

    /// <summary>Two holes, a gap, and one more.</summary>
    private void PunchedStrip()
    {
        Paint.Block(new Vector3(0, -.02f, 0), new Vector3(.62f, .02f, .16f), Copper, rough: .001f);
        for (int i = 0; i < 4; i++) if (Knock[i]) Paint.Shaft(new Vector3(-.21f + i * .14f, .001f, 0), new Vector3(-.21f + i * .14f, .006f, 0), .045f, .045f, Tar, 10);
    }

    private void RaiseBar()
    {
        _barTries = true;
        bool right = Enumerable.Range(0, 4).All(i => _pressed[i] == Knock[i]);
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(v => _barUp = v), 0f, right ? 1f : .18f, right ? 1.2f : .4f);
        tween.TweenCallback(Callable.From(() =>
        {
            if (right) { _barTries = false; Solve("trail_h1", _tollAt * new Vector3(4.9f, 1.2f, 2.2f), BarUp); OutfitEcho(); return; }
            Array.Clear(_pressed);
            Sfx.Play("coffer_locked", _tollAt * new Vector3(4.9f, 1f, 2f), -4f, .8f);
            Tell(PegsOut);
        }));
        if (right) return;
        tween.TweenMethod(Callable.From<float>(v => _barUp = v), .18f, 0f, .3f);
        tween.TweenCallback(Callable.From(() => _barTries = false));
    }

    private void TickToll(float dt, Player.PlayerController hero)
    {
        if (_cartRun >= 0f)
        {
            _cartRun += dt / 5f;
            // It starts at the toll house, on the right, and knocks on every stone that is still there.
            for (int i = _knocked; i < 4; i++)
            {
                if (Lerp(-1.6f, 1.6f, _cartRun) < StoneX(i)) break;
                _knocked = i + 1;
                if (Knock[i]) Sfx.Play("stone_knock", _miniCart.GlobalPosition, 0f, 1.25f);
            }
            if (_cartRun >= 1f) { _cartRun = -1f; Tell(CartKnocks); }
        }
        if (!Did("trail_h1") && !_barTries && hero.IsOnFloor())
        {
            var here = _tollAt.AffineInverse() * hero.GlobalPosition;
            for (int i = 0; i < 4; i++)
                if (!_pressed[i] && Abs(here.X - SlabX(i)) < .56f && Abs(here.Z - 1.3f) < .62f && Abs(here.Y) < .5f)
                {
                    _pressed[i] = true;
                    Sfx.Play("stone_stop", _slabs[i].GlobalPosition, -5f, 1.4f);
                }
        }
        PoseToll(1f - Exp(-10f * dt));
    }

    private void PoseToll(float ease)
    {
        for (int i = 0; i < 4; i++)
        {
            float now = (_tollAt.AffineInverse() * _slabs[i].Position).Y;
            _slabs[i].Transform = _tollAt * Shift(SlabX(i), Lerp(now, _pressed[i] ? .035f : .11f, ease), 1.3f);
        }
        float t = _cartRun < 0f ? 0f : _cartRun, x = Lerp(-1.6f, 1.6f, t), hop = 0f;
        for (int i = 0; i < 4; i++) if (Knock[i]) hop = Max(hop, .05f * Max(0f, 1f - Abs(x - StoneX(i)) / .16f));
        _miniCart.Transform = _tollAt * Shift(-x, .93f + hop, -.92f);
        _bar.Transform = _tollAt * new Transform3D(new Basis(Vector3.Right, _barUp * 1.25f), new Vector3(4.9f, 1.05f, 2.1f));
        _strip.Visible = Did("trail_h1");
    }

    // ---- H2: the room with no floor --------------------------------------------------------------------------------------
    private Transform3D _roomAt;
    private Node3D _halfShutter, _mirror, _spot;
    private Cord _rayIn, _rayOut, _tautCord;
    private int _swing, _tip;
    private float _lit;
    private bool _toldRubble;
    private const int RightSwing = 5, WrongSwing = 4, RightTip = 1;
    private static readonly Vector3 LensAt = new(2.75f, 1.62f, .55f), MirrorAt = new(.75f, 1.45f, 1.05f);
    /// <summary>Where the light lands: along the back wall and over the breast of the chimney, at three heights.</summary>
    private static Vector3 SpotAt(int swing, int tip) => new(.2f - .55f * swing, .8f + .5f * tip, swing < 4 ? -3.98f : -3.1f);

    private void RoomWithNoFloor()
    {
        const string id = "trail_h2";
        bool done = Did(id);
        var at = _roomAt = House_();
        Paint.At = at;
        // The two flues in the breast of the chimney.
        foreach (int s in new[] { WrongSwing, RightSwing })
        {
            var p = SpotAt(s, RightTip);
            Paint.Shaft(p + new Vector3(0, 0, -.06f), p + new Vector3(0, 0, .03f), .2f, .2f, Basalt, 14);
            Paint.Shaft(p + new Vector3(0, 0, .03f), p + new Vector3(0, 0, .035f), .15f, .15f, Paint("15181d"), 14);
        }
        // The lens on three legs, with a little lamp for the nights.
        for (int i = 0; i < 3; i++) Paint.Shaft(new Vector3(LensAt.X, 1.35f, LensAt.Z), new Vector3(LensAt.X, .14f, LensAt.Z) + Radial(i * Tau / 3f + .3f) * .42f, .03f, .035f, Tar, 6);
        var aim = (MirrorAt - LensAt).Normalized();
        Paint.Ring3(LensAt, aim, .2f, .035f, Bronze, 18);
        Paint.Shaft(LensAt - aim * .015f, LensAt + aim * .015f, .18f, .18f, Glass, 16);
        Paint.Shaft(LensAt - aim * .45f - Up(.14f), LensAt - aim * .45f + Up(.12f), .09f, .07f, Bronze, 9);
        Paint.Beam(LensAt - aim * .45f - Up(.12f), LensAt - Up(.2f), .03f, .03f, Bronze);
        // The post the shutter swings on.
        Paint.Shaft(MirrorAt + new Vector3(0, -1.35f, 0), MirrorAt + new Vector3(0, .95f, 0), .055f, .05f, Tar, 7);
        Flush("SignalRoom", 120f, false);
        VaultKit.Light(this, at * (LensAt - aim * .4f + Up(.2f)), VaultKit.Flame, 2.6f, .7f);
        _halfShutter = Put(new Node3D { Name = "HalfShutter" }, at);
        _halfShutter.AddChild(Thing("Leaf", () =>
        {
            foreach (float y in new[] { -.7f, .72f }) Paint.Beam(new Vector3(0, y, 0), new Vector3(.85f, y, 0), .07f, .08f, Green * .8f);
            for (int i = 0; i < 4; i++) if (i != 2) Paint.Block(new Vector3(.14f + i * .2f, -.7f, 0), new Vector3(.18f, 1.42f, .05f), Green * Paint.Range(.9f, 1.15f), rough: .005f);
        }));
        _mirror = Put(Thing("ShutterMirror", () => { Paint.Shaft(new Vector3(0, 0, -.02f), new Vector3(0, 0, .02f), .19f, .19f, Bronze, 16); Paint.Shaft(new Vector3(0, 0, .02f), new Vector3(0, 0, .026f), .16f, .16f, Paint("dfe9ea"), 16); }), at);
        var glow = new StandardMaterial3D { AlbedoColor = new Color(1f, .93f, .66f, .5f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        _rayIn = Put(new Cord(Beam_, .035f) { Name = "RayIn", MaterialOverride = glow, VisibilityRangeEnd = 90f }, Transform3D.Identity);
        _rayOut = Put(new Cord(Beam_, .035f) { Name = "RayOut", MaterialOverride = glow, VisibilityRangeEnd = 90f }, Transform3D.Identity);
        _spot = Put(Thing("LightSpot", () => Paint.Shaft(Vector3.Zero, new Vector3(0, 0, .012f), .17f, .17f, Colors.White, 16)), at);
        ((MeshInstance3D)_spot).MaterialOverride = glow;
        _rayIn.Span(at * LensAt, at * MirrorAt);
        // It runs out through the flue and down to the window below.
        _tautCord = Put(new Cord(Rope, .03f) { Name = "TautCord", VisibilityRangeEnd = 260f }, Transform3D.Identity);
        Use("SwingShutter", at * new Transform3D(Basis.Identity, new Vector3(.55f, .15f, .2f)), Lang.Key("Swing the shutter"), () => { _swing = (_swing + 1) % 7; _toldRubble = false; Sfx.Play("vane_turn", _mirror.GlobalPosition, -8f, 1.4f); }, () => !Did(id), 1.05f).Star = new Vector3(.2f, 1.75f, .7f);
        Use("TipMirror", at * new Transform3D(Basis.Identity, new Vector3(1.75f, .15f, .15f)), Lang.Key("Tip the mirror"), () => { _tip = (_tip + 1) % 3; _toldRubble = false; Sfx.Play("mirror_turn", _mirror.GlobalPosition, -10f, 1.6f); }, () => !Did(id), 1.05f).Star = new Vector3(-.85f, 1.3f, .8f);
        foreach (int s in new[] { WrongSwing, RightSwing })
        {
            bool right = s == RightSwing;
            Use(right ? "FlueLeft" : "FlueRight", at * new Transform3D(Basis.Identity, new Vector3(SpotAt(s, 1).X + (right ? -.12f : .12f), .15f, -2.35f)), Lang.Key("Look down the flue"), () => Tell(right ? FlueGreen : FlueRubble), () => !Did(id), .95f).Star = new Vector3(right ? .12f : -.12f, 1.5f, -.6f);
        }
        Look("LensLook", at * new Transform3D(Basis.Identity, new Vector3(2.4f, .15f, -.75f)), LensLook, 1.1f);
        var post = at * new Vector3(4.9f, 0, -5.4f);
        PostAt(id, Towards(On(post.X, post.Z), On(post.X, post.Z) + at.Basis * new Vector3(.4f, 0, -1f)), "shutter", "hoops");
        // The other half of the window hangs from the edge. One sees it from the floor of the Sink.
        Paint.At = at;
        foreach (float x in new[] { -2.9f, -.1f }) Paint.Beam(new Vector3(x, -.1f, 1.6f), new Vector3(x, .25f, 4.9f), .14f, .14f, Tar);
        Paint.At = HangingAt;
        WindowFrame(1);
        for (int i = 0; i < 5; i++) if (Above[i]) Slat(-1f + i * .5f);
        Flush("HangingHalf", 240f);
        if (done) (_swing, _tip, _lit) = (RightSwing, RightTip, 2f);
        PoseRoom(1f);
    }

    private Transform3D HangingAt => House_() * new Transform3D(new Basis(Vector3.Right, .95f), new Vector3(-1.5f, -.77f, 3.5f));

    private void TickRoom(float dt)
    {
        PoseRoom(1f - Exp(-9f * dt));
        if (Did("trail_h2") || _tip != RightTip || _swing is not (RightSwing or WrongSwing)) { _lit = 0f; return; }
        if ((_lit += dt) < 1f) return;
        if (_swing == WrongSwing) { if (!_toldRubble) { _toldRubble = true; Tell(LightRubble); } return; }
        Sfx.Play("shell_light", _roomAt * SpotAt(RightSwing, RightTip), -2f, 1.2f);
        Solve("trail_h2", _roomAt * SpotAt(RightSwing, RightTip) + _roomAt.Basis.Z * .3f, LightFalls);
        OutfitEcho();
    }

    private void PoseRoom(float ease)
    {
        var inv = _roomAt.AffineInverse();
        var goal = SpotAt(_swing, _tip);
        var now = ease >= 1f ? goal : (inv * _spot.Position).Lerp(goal, ease);
        _spot.Transform = _roomAt * new Transform3D(Basis.Identity, now with { Z = now.X < -1.62f ? -3.05f : -3.98f });
        var end = now with { Z = now.X < -1.62f ? -3.06f : -3.98f };
        _rayOut.Span(_roomAt * MirrorAt, _roomAt * end);
        // A mirror looks halfway between where the light comes from and where it goes.
        var face = ((LensAt - MirrorAt).Normalized() + (end - MirrorAt).Normalized()).Normalized();
        _mirror.Transform = _roomAt * new Transform3D(Basis.LookingAt(-face, Vector3.Up), MirrorAt + face * .03f);
        _halfShutter.Transform = _roomAt * new Transform3D(new Basis(Vector3.Up, Atan2(face.X, face.Z)), MirrorAt);
        _tautCord.Visible = Did("trail_h2");
        if (_tautCord.Visible) _tautCord.Span(_roomAt * new Vector3(2.7f, -.3f, 3.9f), _windowAt * new Vector3(1.4f, 2.3f, -.2f));
    }

    // ---- H3: the dry waterfall -------------------------------------------------------------------------------------------
    private Transform3D _potsAt;
    private Swapper _lids;
    private readonly Node3D[] _floats = new Node3D[3], _drips = new Node3D[3];
    private Node3D _crackedPot, _roll;
    private int _crack = 1;
    private readonly float[] _level = new float[3];
    private float _singing;
    private static float PotX(int i) => (i - 1) * 1.15f;

    private bool Covered(int place) => _lids.Held != place && _lids.Holds[place] >= 0;

    /// <summary>How much runs into each pot, in drips.</summary>
    private (int A, int B, int C) Flows()
    {
        int a = Covered(0) ? 0 : 1, b = 1 + (1 - a), c = 1;
        // A lid on the middle pot sends everything on to the last one, but the crack does as well, if it looks that way.
        if (Covered(1)) { c += b; b = 0; }
        // Under a lid nothing gets in. It runs over the edge onto the floor.
        if (Covered(2)) c = 0;
        if (b > 0 && _crack == 0) c += b;
        if (!Covered(3)) c -= 1;
        return (a, b, Max(0, c));
    }

    private void DryWaterfall()
    {
        const string id = "trail_h3";
        bool done = Did(id);
        // On the ledge before the cellar behind the falling water, against the rock.
        var at = _potsAt = Facing(521.8f, 453.4f, 90f);
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -.6f, -.2f), new Vector3(3.8f, 1.05f, .95f), Basalt, rough: .04f);
        Paint.Block(new Vector3(0, .4f, -.75f), new Vector3(3.8f, 2.1f, .35f), Basalt * .85f, rough: .06f);
        Paint.Firm = false;
        // The gutter with three holes, wet and green.
        Paint.Beam(new Vector3(-1.9f, 2.3f, -.2f), new Vector3(1.9f, 2.22f, -.2f), .22f, .1f, Slate);
        for (int i = 0; i < 9; i++) Paint.Shaft(new Vector3(-1.8f + i * .44f, 2.2f, -.12f), new Vector3(-1.8f + i * .44f, 2.2f - Paint.Range(.1f, .3f), -.12f), .025f, 0f, Moss, 5);
        for (int i = 0; i < 3; i++)
        {
            if (i == 1) continue;
            Pot(new Vector3(PotX(i), .45f, -.1f), i == 2 ? .34f : .27f);
        }
        // The second mouth of the last pot, lower down, and a little gutter from pot to pot.
        Paint.Shaft(new Vector3(PotX(2) + .24f, .68f, .06f), new Vector3(PotX(2) + .46f, .74f, .18f), .075f, .1f, Clay, 9);
        Paint.Shaft(new Vector3(PotX(2) + .46f, .74f, .18f), new Vector3(PotX(2) + .465f, .742f, .183f), .07f, .07f, Tar, 9);
        for (int i = 0; i < 2; i++) Paint.Beam(new Vector3(PotX(i) + .3f, .96f, -.1f), new Vector3(PotX(i + 1) - .26f, .9f, -.1f), .1f, .03f, Clay * .8f);
        // A peg for the lids that lie about.
        Flush("PotShelf", 90f, false);
        _crackedPot = Put(Thing("CrackedPot", () =>
        {
            Pot(Vector3.Zero, .27f);
            var crack = new[] { new Vector3(.25f, .08f, .03f), new Vector3(.285f, .18f, -.04f), new Vector3(.28f, .28f, .04f), new Vector3(.25f, .43f, -.01f) };
            for (int k = 0; k < 3; k++) Paint.Beam(crack[k], crack[k + 1], .045f, .03f, Soot, Vector3.Back);
            Paint.Beam(new Vector3(.27f, .2f, 0), new Vector3(.42f, .02f, 0), .05f, .02f, Glass, Vector3.Back);
        }), at * Shift(PotX(1), .45f, -.1f));
        for (int i = 0; i < 3; i++)
        {
            _drips[i] = Put(Thing("Drip", () => { for (int k = 0; k < 3; k++) Paint.Shaft(Up(-.12f - k * .32f), Up(-.2f - k * .32f), .012f, .022f, Glass, 6); }), at * Shift(PotX(i), 2.2f, -.12f));
            _floats[i] = Put(Thing("Float", () => { Paint.Shaft(Vector3.Zero, Up(.5f), .018f, .018f, Pine, 5); Paint.Boulder(Vector3.Zero, .09f, Bronze, .7f, 0f, 2, 8); Paint.Face(Up(.5f), new Vector3(0, .38f, 0), new Vector3(.16f, .44f, 0), Vector3.Forward * 9f, i == 2 ? Red : Bone); }), at);
        }
        _lids = Put(new Swapper
        {
            Name = "PotLids", Things = Enumerable.Range(0, 2).Select(_ => (Node3D)Thing("Lid", () => { Paint.Shaft(Up(0f), Up(.05f), .3f, .27f, Pine, 14); Paint.Shaft(Up(.05f), Up(.11f), .05f, .06f, Bronze, 8); })).ToArray(),
            Holds = done ? new[] { 0, -1, -1, 1, -1, -1 } : new[] { -1, -1, -1, -1, 0, 1 }, Near = .85f, Raise = .16f, Reach = Vector3.Zero, Sound = "stone_stop",
            Places = new[] { Shift(PotX(0), .93f, -.1f), Shift(PotX(1), .93f, -.1f), Shift(PotX(2), 1.02f, -.1f), new Transform3D(new Basis(Vector3.Forward, .9f) * Basis.FromScale(Vector3.One * .42f), new Vector3(PotX(2) + .48f, .75f, .19f)), Shift(-1.62f, .47f, .1f), Shift(-1.62f, .55f, .1f) },
            When = () => !Did(id),
        }, at);
        for (int i = 0; i < 6; i++)
        {
            // One reaches for them from the front. The two that lie about lie on top of each other.
            var knob = _lids.GetNode<Knob>($"Place{i + 1}");
            var stand = new Vector3(i < 3 ? PotX(i) : i == 3 ? 1.95f : i == 4 ? -1.75f : -2.35f, -.02f, i == 3 ? .85f : 1f);
            knob.Star = _lids.Places[i].Origin + Up(.35f) - stand;
            knob.Position = stand;
        }
        Use("TurnPot", at * Shift(PotX(1) - .5f, 0, 1.05f), Lang.Key("Turn the pot"), () => { _crack = (_crack + 1) % 4; Sfx.Play("stone_slide", _crackedPot.GlobalPosition, -12f, 1.8f); }, () => !Did(id), .8f).Star = new Vector3(.5f, 1.35f, -.9f);
        Look("PotsLook", at * Shift(.55f, 0, 1.9f), PotsLook, 1f);
        _roll = Put(Thing("ClayRoll", () => { Paint.Shaft(new Vector3(-.3f, 0, 0), new Vector3(.3f, 0, 0), .11f, .11f, Clay, 12); foreach (var (x, long_) in new[] { (-.19f, false), (-.06f, false), (.16f, true) }) Paint.Block(new Vector3(x, .09f, .05f), new Vector3(long_ ? .17f : .06f, .04f, .06f), Bone, rough: .002f); }), at * Shift(.3f, 1.75f, -.5f));
        PostAt(id, Facing(521f, 456.6f, 60f), "hoops");
        if (done) _crack = 0;
        PosePots(1f);
    }

    private static readonly Color Soot = Paint("2c2a2e");

    /// <summary>A round pot, open at the top.</summary>
    private void Pot(Vector3 foot, float r)
    {
        Paint.Shaft(foot, foot + Up(.16f), r * .62f, r, Clay, 14);
        Paint.Shaft(foot + Up(.16f), foot + Up(.36f), r, r * .86f, Clay * 1.05f, 14);
        Paint.Ring3(foot + Up(.4f), Vector3.Up, r * .9f, .035f, Clay * .9f, 16);
        Paint.Shaft(foot + Up(.36f), foot + Up(.37f), r * .84f, r * .84f, Paint("2d4a52"), 14);
    }

    private void TickPots(float dt)
    {
        var (a, b, c) = Flows();
        bool done = Did("trail_h3");
        float[] want = { a * .33f, Min(b, 2) * .2f, done ? 1f : c / 3f };
        for (int i = 0; i < 3; i++)
        {
            _level[i] = MoveToward(_level[i], want[i], dt * .45f);
            _drips[i].Transform = _potsAt * Shift(PotX(i), 2.2f - (_time * 1.1f + i * .11f) % .32f, -.12f);
        }
        PosePots(1f - Exp(-9f * dt));
        if (done || _level[2] < .99f) { _singing = 0f; return; }
        if ((_singing += dt) < .8f) return;
        Sfx.Play("pipe_note", _crackedPot.GlobalPosition, 0f, 1.2f);
        Solve("trail_h3", _potsAt * new Vector3(PotX(2), 1.4f, .1f), PotsSing);
        OutfitEcho();
    }

    private void PosePots(float ease)
    {
        float now = (_potsAt.Basis.Inverse() * _crackedPot.Basis).GetEuler().Y;
        _crackedPot.Transform = _potsAt * new Transform3D(new Basis(Vector3.Up, LerpAngle(now, -_crack * Pi / 2f, ease)), new Vector3(PotX(1), .45f, -.1f));
        if (ease >= 1f && Did("trail_h3")) _level[2] = 1f;
        for (int i = 0; i < 3; i++) _floats[i].Transform = _potsAt * Shift(PotX(i) + .1f, .78f + .5f * _level[i], -.14f);
        _roll.Visible = Did("trail_h3");
    }

    // ---- H4: the window in the ground -------------------------------------------------------------------------------------
    private Transform3D _windowAt;
    private Node3D _sash;
    private readonly Node3D[] _slats = new Node3D[5];
    private readonly bool[] _raised = { true, true, true, true, true };
    /// <summary>The slats of the half that still hangs above, from its red hinges on. Below, the hinges are on the other side.</summary>
    private static readonly bool[] Above = { true, false, true, true, false };
    private static bool Needed(int i) => !Above[4 - i];
    private float _stands;
    private bool _heaving;

    private void WindowInTheGround()
    {
        const string id = "trail_h4";
        bool done = Did(id);
        var way = ((House_().Origin - Middle) with { Y = 0f }).Normalized();
        var foot = Middle + way * 19.4f;
        var at = _windowAt = Towards(On(foot.X, foot.Z), Middle);
        Paint.At = at;
        Paint.Firm = true;
        for (int i = 0; i < 6; i++) Paint.Block(new Vector3(-1.6f + i * .64f, -.35f, -.75f - .2f * (i % 2)), new Vector3(.7f, .62f + .12f * (i % 3), .6f), Lime * Paint.Range(.55f, .75f), Paint.Range(-.3f, .3f), .1f, .06f);
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * 1.62f, -.4f, -.2f), new Vector3(s * 1.62f, .5f, -.2f), .1f, .09f, Iron, 8);
        Paint.Firm = false;
        for (int i = 0; i < 9; i++) Paint.Block(new Vector3(Paint.Range(-2.2f, 2.2f), .02f, Paint.Range(-.9f, .3f)), new Vector3(.5f, .08f, .4f), Tile * Paint.Range(.7f, 1f), Paint.Range(0f, 3f), rough: .04f);
        Flush("WindowBed", 160f, false);
        _sash = Put(new Node3D { Name = "Sash" }, at);
        _sash.AddChild(Thing("Frame", () => WindowFrame(-1), 160f));
        for (int i = 0; i < 5; i++)
        {
            int k = i;
            _sash.AddChild(_slats[i] = Thing("Slat", () => Slat(0f), 160f));
            Use($"Slat{i + 1}", Along_(at, -1.1f + i * .55f, 1f), "", () => { _raised[k] = !_raised[k]; Sfx.Play("page_turn", _slats[k].GlobalPosition, -5f, _raised[k] ? .8f : .7f); }, () => !_heaving && !Did(id), .72f).Says = () => _raised[k] ? Lang.Key("Fold the slat away") : Lang.Key("Put the slat back");
            GetNode<Knob>($"Slat{i + 1}").Star = new Vector3(0, 1.15f, -.9f);
        }
        Lamp(at * new Vector3(-1.62f, .5f, -.2f));
        LeverAt("SashLever", Along_(at, 2.5f, .5f), Lang.Key("Raise the window"), Heave, () => !_heaving && !Did(id)).Near = 1.35f;
        // On this side of the window: on the other one stands a coffer.
        Use("LookUp", Along_(at, 3.7f, .9f), Lang.Key("Look up to the rim"), () => Peek(_windowAt * new Vector3(3.7f, 1.7f, 1f), HangingAt * new Vector3(0, .85f, 0), 3f), null, 1.15f).Star = new Vector3(0, 1.6f, 0);
        Look("WindowLook", Along_(at, 0, 2f), WindowLook, 1.1f);
        PostAt(id, at * new Transform3D(Basis.Identity, new Vector3(-3.6f, On((at * new Vector3(-3.6f, 0, 0)).X, (at * new Vector3(-3.6f, 0, 0)).Z).Y - at.Origin.Y, 0)), "hoops");
        if (done) { for (int i = 0; i < 5; i++) _raised[i] = Needed(i); _stands = 1f; }
        PoseWindow(1f);
    }

    /// <summary>A lantern on a stick: down here one sees little else.</summary>
    private void Lamp(Vector3 foot)
    {
        Put(Thing("LampStick", () => { Paint.Shaft(Vector3.Zero, Up(1.9f), .045f, .035f, Tar, 6); Paint.Beam(Up(1.85f), new Vector3(0, 1.95f, .42f), .05f, .05f, Tar); }), new Transform3D(_windowAt.Basis, foot));
        var hook = foot + _windowAt.Basis * new Vector3(0, 1.92f, .4f);
        VaultKit.Make("Lantern", this, hook).Scale = Vector3.One * .62f;
        VaultKit.Light(this, hook - Up(.4f), VaultKit.Flame, 6f, 1.5f);
    }

    /// <summary>A frame of 2.9 by 1.8 metres, with red hinges on one side: 1 is the right one as it is painted.</summary>
    private void WindowFrame(int hinge)
    {
        foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * 1.4f, 0, 0), new Vector3(s * 1.4f, 1.75f, 0), .12f, .14f, Pine, Vector3.Right);
        foreach (float y in new[] { .06f, 1.7f }) Paint.Beam(new Vector3(-1.46f, y, 0), new Vector3(1.46f, y, 0), .12f, .14f, Pine, Vector3.Up);
        foreach (float y in new[] { .4f, 1.35f }) Paint.Block(new Vector3(-hinge * 1.58f, y - .16f, 0), new Vector3(.34f, .34f, .26f), Red * 1.3f, rough: .003f);
    }

    private void Slat(float x) => Paint.Block(new Vector3(x, .12f, 0), new Vector3(.47f, 1.5f, .07f), Green * Paint.Range(.95f, 1.2f), rough: .006f);

    private void Heave()
    {
        _heaving = true;
        bool right = Enumerable.Range(0, 5).All(i => _raised[i] == Needed(i));
        Sfx.Play("rope_brake", _windowAt.Origin, -4f, .8f);
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(v => _stands = v), 0f, right ? 1f : .55f, right ? 1.4f : .8f);
        tween.TweenCallback(Callable.From(() =>
        {
            if (right) { _heaving = false; Sfx.Play("stone_lock", _sash.GlobalPosition, 0f, 1.1f); Solve("trail_h4", _sash.GlobalPosition + Up(1f), WindowUp); OutfitEcho(); return; }
            Sfx.Play("dummy_fall", _sash.GlobalPosition, -2f, .9f);
            Tell(SlatsClash);
        }));
        if (right) return;
        tween.TweenMethod(Callable.From<float>(v => _stands = v), .55f, 0f, .5f);
        tween.TweenCallback(Callable.From(() => _heaving = false));
    }

    private void PoseWindow(float ease)
    {
        // Solved, it opens and closes a little with the breath of the hole.
        float sway = Did("trail_h4") ? .05f * Sin(_time * 1.1f) : 0f;
        _sash.Transform = _windowAt * new Transform3D(new Basis(Vector3.Right, Lerp(-1.12f, 0f, _stands) + sway), new Vector3(0, .42f, -.2f));
        for (int i = 0; i < 5; i++)
        {
            float now = _slats[i].Transform.Basis.GetEuler().Y, goal = _raised[i] ? 0f : 1.42f;
            _slats[i].Transform = new Transform3D(new Basis(Vector3.Up, ease >= 1f ? goal : Lerp(now, goal, ease)), new Vector3(-1f + i * .5f, .0f, 0));
        }
    }

    // ---- all of them ------------------------------------------------------------------------------------------------------
    protected override void Heard(string id)
    {
        if (id is "trail_h1" or "trail_h2" or "trail_h3" or "trail_h4") OutfitEcho();
        if (id == "trail_h5") OutfitPipe();
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        if (Hero is not { } hero) return;
        var here = hero.GlobalPosition;
        if (here.DistanceTo(_tollAt.Origin) < 40f) TickToll(dt, hero);
        if (here.DistanceTo(_roomAt.Origin) < 40f) TickRoom(dt);
        if (here.DistanceTo(_potsAt.Origin) < 30f) TickPots(dt);
        if (here.DistanceTo(_windowAt.Origin) < 40f)
        {
            PoseWindow(1f - Exp(-9f * dt));
            // The cord would run right across the view up to the rim.
            _tautCord.Visible = Did("trail_h2") && GetNodeOrNull("Spyglass") == null;
        }
        TickEcho(dt, here);
        if (here.DistanceTo(_pipeAt.Origin) < 40f) TickPipe(dt);
    }
}
