using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>
/// Trail C. Somebody on the moor has counted the hours by the shadows of thirteen stones. Three breakfasts and the stone
/// circle belong together at the peat cut; the garden over the root cellar or the late stone have the other half of what
/// the board on the hill wants to know.
/// </summary>
public partial class TheMissingHour : Trail
{
    // [texts]
    private const string Title = "The Missing Hour";
    private const string TableLook = "Three burnt circles on a stone table, a copper cup with a chipped rim, and a little sun on a bow. The pin in the middle throws its shadow away from the sun.";
    private const string NoShade = "The cup stands in the light, and its bottom leaves no mark. Soot only comes off in the shade.";
    private const string Stamped = "A mark in the soot, as long as the shadow.";
    private const string StripOff = "Long, short, long. The soot comes off the table in one strip. Its first mark has thirteen little lines around it.";
    private const string DialLook = "Thirteen small stones on a ring, thirteen pegs around it. Three of the small stones are low, as low as three of the big ones out there.";
    private const string DialWrong = "The peg springs back. The small ring does not stand like the big one.";
    private const string PegWrong = "The small ring stands like the big one, and the peg springs back all the same. From low stone to low stone it is five steps, five, and three.";
    private const string DialRight = "Where the two long ways begin the peg stays down. A frame with three slits rises from the edge.";
    private const string NoStrip = "A press in front of a wall of peat, and a crack in the wall. A strip belongs between its jaws, and a frame with three slits.";
    private const string PeatLook = "The soot strip hangs in its frame. One of its ends is chipped like the cup. The short mark has a notch, and the hill runs down to the right.";
    private const string FoldWrong = "The two halves lie on each other, and the holes make no picture.";
    private const string FoldRight = "The two halves lie on each other, and their holes make a boot. It has a heel and a toe.";
    private const string ToeFirst = "Toe first, the boot tips over and fills with water. It drains again. Nobody walks like that.";
    private const string Stencil = "Heel, then toe. The press lets go of a thin plate with the shape of a boot. Its heel stands on the right, its toe points west.";
    // [/texts]

    protected override string Name_ => Title;
    protected override string[] Steps => new[] { "trail_c1", "trail_c2", "trail_c3", "trail_c4", "trail_c5", "trail_c6" };
    protected override string Emblem => "hour";
    private static readonly Color Peat = Paint("4a372b"), Soot = Paint("26242a"), Turf = Paint("6c7a45"), Copper = Paint("b5673b"), Straw = Paint("d8b46a");

    protected override void Raise()
    {
        ThreeBreakfasts();
        BrokenCircle();
        PressedDay();
        GardenUnderTheFloor();
        LateStone();
        HourWithNoSun();
    }

    // ---- C1: the breakfast table at the Moor fire ---------------------------------------------------------------
    private Transform3D _tableAt;
    private Node3D _sun, _cup, _shade, _soot;
    private readonly Node3D[] _marks = new Node3D[3];
    private int _hour = 1, _cupAt;
    private float _dip, _bow = Pi / 2f;
    private const float Table = .78f;

    /// <summary>The bow of the sun, from one end of the table to the other. 0 morning, 1 noon, 2 evening.</summary>
    private static float BowAt(int k) => Pi - .42f - k * (Pi - .84f) / 2f;

    private void ThreeBreakfasts()
    {
        const string id = "trail_c1";
        // It looks to the fire in the north. The morning is on the left of whoever stands in front of it.
        var at = _tableAt = Facing(247f, 400.6f, 180f);
        Paint.At = at;
        Paint.Firm = true;
        foreach (float x in new[] { -1.15f, 1.15f }) Paint.Block(new Vector3(x, -.35f, 0), new Vector3(.5f, 1.02f, .8f), Slate, rough: .02f);
        Paint.Block(new Vector3(0, .62f, 0), new Vector3(3.3f, .16f, 1.15f), Grey, rough: .014f);
        Paint.Firm = false;
        // The bow on which the little sun travels, with three notches.
        for (int i = 0; i < 18; i++)
        {
            Vector3 P(float a) => new(Cos(a) * 1.55f, Table + Sin(a) * 1.15f, -.42f);
            float a = Pi * i / 18f, b = Pi * (i + 1) / 18f;
            Paint.Shaft(P(a), P(b), .03f, .03f, Bronze, 6);
        }
        for (int i = 0; i < 3; i++)
        {
            var p = new Vector3(Cos(BowAt(i)) * 1.55f, Table + Sin(BowAt(i)) * 1.15f, -.42f);
            Paint.Ring3(p, Vector3.Back, .07f, .014f, Gold, 10);
            // The burnt circles.
            float x = -1f + i;
            Paint.Ring(new Vector3(x, Table + .004f, .12f), .3f, .3f, Paint("5a5048"), 20);
            Paint.Ring(new Vector3(x, Table + .008f, .12f), .27f, .05f, Soot, 20, i == 1 ? 0f : .02f);
        }
        // The pin that throws the shadow.
        Paint.Shaft(new Vector3(0, Table, -.3f), new Vector3(0, Table + .5f, -.3f), .035f, .012f, Bronze, 7);
        // Three wooden plates and a kettle. Somebody was always up.
        foreach (var (x, z) in new[] { (-1.35f, -.32f), (1.4f, -.3f) }) { Paint.Shaft(new Vector3(x, Table, z), new Vector3(x, Table + .03f, z), .15f, .17f, Pine, 12); Paint.Boulder(new Vector3(x, Table + .06f, z), .07f, Straw, .7f, 0f, 2, 7); }
        Flush("BreakfastTable", 130f);

        _soot = Put(Thing("SootStrip", () => Paint.Block(new Vector3(0, Table + .001f, .46f), new Vector3(2.7f, .012f, .16f), Soot, rough: .002f)), at);
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            _marks[i] = Put(Thing("Mark", () => SootMark(k == 1)), at * Shift(-1f + i, Table + .02f, .46f));
        }
        _sun = Put(Thing("LittleSun", () =>
        {
            Paint.Shaft(new Vector3(0, 0, -.04f), new Vector3(0, 0, .05f), .12f, .12f, Gold, 14);
            for (int i = 0; i < 8; i++) { var d = new Vector3(Cos(i * Tau / 8f), Sin(i * Tau / 8f), 0); Paint.Shaft(d * .13f, d * .21f, .02f, .006f, Gold, 5); }
        }), at);
        _cup = Put(Thing("CopperCup", () =>
        {
            Paint.Shaft(Vector3.Zero, Up(.2f), .12f, .16f, Copper, 14);
            for (int i = 0; i < 12; i++) if (i != 3) Paint.Shaft(Radial(i * Tau / 12f) * .155f + Up(.2f), Radial((i + 1) * Tau / 12f) * .155f + Up(.2f), .018f, .018f, Copper * 1.25f, 5);
            Paint.Beam(new Vector3(0, .24f, -.1f), new Vector3(0, .3f, -.52f), .05f, .04f, Iron);
        }), at);
        var dark = new StandardMaterial3D { AlbedoColor = new Color(.04f, .05f, .08f, .62f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        var shade = Thing("PinShade", () => Paint.Quad(new Vector3(-.05f, 0, 0), new Vector3(.05f, 0, 0), new Vector3(.025f, 0, 1f), new Vector3(-.025f, 0, 1f), Soot));
        shade.MaterialOverride = dark;
        shade.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _shade = Put(shade, at);
        Use("MoveSun", at * Shift(-1.35f, 0, 1f), Lang.Key("Move the sun on"), () => { _hour = (_hour + 1) % 3; Sfx.Play("clockwork", at * Up(1.6f), -14f, 1.6f); }, () => !Did(id), 1.3f).Star = new Vector3(0, 1.35f, -.6f);
        Use("MoveCup", at * Shift(0, 0, 1f), Lang.Key("Slide the cup"), () => { _cupAt = (_cupAt + 1) % 3; Sfx.Play("stone_slide", at * Up(.8f), -14f, 2f); }, () => !Did(id) && _dip <= 0f, 1.3f).Star = new Vector3(0, 1.35f, -.6f);
        Use("PressCup", at * Shift(1.35f, 0, 1f), Lang.Key("Press the cup down"), PressCup, () => !Did(id) && _dip <= 0f, 1.3f).Star = new Vector3(0, 1.35f, -.6f);
        Look("TableLook", at * Shift(0, 0, 1.8f), TableLook, 1.7f);
        Post(id, 249.4f, 399.4f, 200f, "ring");
        foreach (var mark in _marks) mark.Visible = Did(id);
        _soot.Visible = !Did(id);
        PoseTable(1f);
    }

    /// <summary>A long mark or a short one, scraped out of the soot.</summary>
    private void SootMark(bool noon)
    {
        float half = noon ? .09f : .33f;
        Paint.Block(Vector3.Zero, new Vector3(half * 2f, .006f, .05f), Bone, rough: .001f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * half, 0, 0), new Vector3(.02f, .006f, .1f), Bone, rough: .001f);
    }

    private void PressCup()
    {
        _dip = 1f;
        bool shade = _cupAt == 2 - _hour;
        Sfx.Play("stone_knock", _cup.GlobalPosition, -6f, 1.7f);
        if (!shade) { Tell(NoShade); return; }
        bool fresh = !_marks[_cupAt].Visible;
        _marks[_cupAt].Visible = true;
        if (System.Array.TrueForAll(_marks, m => m.Visible))
        {
            _soot.Visible = false;
            Solve("trail_c1", _tableAt * Up(1.2f), StripOff);
        }
        else if (fresh) Tell(Stamped);
    }

    private void PoseTable(float ease)
    {
        _bow = Lerp(_bow, BowAt(_hour), ease);
        var sun = new Vector3(Cos(_bow) * 1.55f, Table + Sin(_bow) * 1.15f, -.42f);
        _sun.Transform = _tableAt * new Transform3D(Basis.Identity, sun);
        // The shadow falls away from the sun: long to the sides, short at noon.
        var pin = new Vector3(0, Table + .012f, -.3f);
        float side = -Cos(_bow) / Max(.35f, Sin(_bow)) * .92f;
        var tip = new Vector3(Clamp(side, -1.05f, 1.05f), Table + .012f, .12f);
        var run = tip - pin;
        _shade.Transform = _tableAt * new Transform3D(new Basis(Vector3.Up, Atan2(run.X, run.Z)) * Basis.FromScale(new Vector3(1f, 1f, run.Length())), pin);
        var cup = _tableAt.AffineInverse() * _cup.Position;
        _cup.Position = _tableAt * new Vector3(Lerp(cup.X, -1f + _cupAt, ease), Table + .16f * (1f - Sin(Min(1f, _dip) * Pi)), .12f);
    }

    // ---- C2: the broken circle ----------------------------------------------------------------------------------
    private Transform3D _circle;
    private Node3D _dial, _slits;
    private readonly Node3D[] _pegs = new Node3D[13];
    private int _shift = 4, _pushed = -1;
    private float _push;
    private static float Stone(int i) => i * Tau / 13f;

    private void BrokenCircle()
    {
        const string id = "trail_c2";
        var at = _circle = new Transform3D(Basis.Identity, Land.Landmark("Moor circle") + Up(.27f));
        Paint.At = at;
        Paint.Ring(Up(.012f), 1.36f, .34f, Slate, 40);
        Paint.Ring(Up(.016f), 1.38f, .03f, Bronze, 40);
        Paint.Ring(Up(.016f), 1.02f, .03f, Bronze, 40);
        // An arrow that runs with the sun.
        for (int i = 0; i < 7; i++) Paint.Beam(Radial(-.9f + i * .11f) * .86f + Up(.014f), Radial(-.79f + i * .11f) * .86f + Up(.014f), .03f, .01f, Gold);
        Paint.Tri(Radial(.02f) * .86f + Up(.02f), Radial(-.13f) * .94f + Up(.02f), Radial(-.13f) * .78f + Up(.02f), Gold);
        Flush("DialRing", 90f);
        // Small stones like the big ones: three of them low.
        _dial = Put(new Node3D { Name = "Dial" }, at);
        _dial.AddChild(Thing("SmallStones", () =>
        {
            for (int i = 0; i < 13; i++)
            {
                float a = Stone(i);
                Paint.Menhir(Radial(a) * 1.19f, new Vector3(.24f, i % 5 == 2 ? .13f : .42f + .05f * (i * 7 % 3), .15f), -a - Pi / 2f, i % 5 == 2 ? Copper : Bone, .03f, 0f);
            }
        }));
        for (int i = 0; i < 13; i++)
        {
            int k = i;
            _pegs[i] = Put(Thing("Peg", () => { Paint.Shaft(Up(-.05f), Up(.12f), .055f, .05f, Bronze, 8); Paint.Shaft(Up(.12f), Up(.15f), .075f, .06f, Gold, 8); }), at * new Transform3D(Basis.Identity, Radial(Stone(i)) * 1.62f));
            Use($"Peg{i + 1}", at * new Transform3D(Basis.Identity, Radial(Stone(i)) * 1.95f), Lang.Key("Press the peg"), () => PressPeg(k), () => !Did(id) && _push <= 0f, .95f).Star = -Radial(Stone(i)) * .33f + Up(.42f);
        }
        var crank = new Handle { Name = "DialCrank", Does = Lang.Key("Turn the small stones"), When = () => !Did(id) };
        crank.Turned += () => _shift = (_shift + 1) % 13;
        Put(crank, new Transform3D(Basis.Identity, On(330f + 1.4f, 382f - 3.6f)));
        _slits = Put(Thing("ThreeSlits", () =>
        {
            Paint.Block(Vector3.Zero, new Vector3(.9f, .08f, .08f), Bronze, rough: .002f);
            Paint.Block(Up(.55f), new Vector3(.9f, .07f, .08f), Bronze, rough: .002f);
            // The gaps are five, five and three wide.
            float x = -.42f;
            foreach (float gap in new[] { 0f, .3f, .3f, .18f }) { x += gap; Paint.Block(new Vector3(x, .07f, 0), new Vector3(.06f, .5f, .06f), Bronze, rough: .002f); }
        }), at * new Transform3D(new Basis(Vector3.Up, -Stone(2) + Pi / 2f), Radial(Stone(2)) * 2.05f - Up(.8f)));
        Look("DialLook", new Transform3D(Basis.Identity, On(330f + 1.4f, 382f - 4.9f)), DialLook, 1.8f);
        Post(id, 334.6f, 377.6f, 160f, "boot");
        if (Did(id)) (_shift, _pushed) = (0, 2);
        PoseDial(1f);
    }

    private void PressPeg(int i)
    {
        (_pushed, _push) = (i, 1f);
        Sfx.Play("stone_knock", _pegs[i].GlobalPosition, -6f, 1.8f);
        if (_shift != 0) Tell(DialWrong);
        else if (i != 2) Tell(PegWrong);
        else
        {
            Sfx.Play("stone_lock", _pegs[i].GlobalPosition, 0f, .9f);
            Solve("trail_c2", _circle * new Vector3(0, 1.2f, 0), DialRight);
        }
    }

    private void PoseDial(float ease)
    {
        _dial.Basis = new Basis(Vector3.Up, LerpAngle(_dial.Basis.GetEuler().Y, -_shift * Tau / 13f, ease));
        for (int i = 0; i < 13; i++)
        {
            bool down = i == _pushed && (_push > .25f || Did("trail_c2"));
            var p = Radial(Stone(i)) * 1.62f - Up(down ? .1f : 0f);
            _pegs[i].Position = _pegs[i].Position.Lerp(_circle * p, ease);
        }
        var frame = Radial(Stone(2)) * 2.05f;
        _slits.Position = _slits.Position.Lerp(_circle * (frame + Up(Did("trail_c2") ? 0f : -.8f)), ease * .4f);
    }

    // ---- C3: the peat cut -----------------------------------------------------------------------------------------
    private Transform3D _peatAt;
    private Node3D _band, _leftHalf, _rightHalf, _slitFrame, _bootShape, _plate;
    private bool _turned, _folded, _heel;
    private int _slide;
    private float _drain;
    private const int CrackNotch = 3;
    private static float BandAt(int k) => -.9f + .45f * k;
    /// <summary>Where the noon mark sits on the strip, from its middle, when the chipped end hangs on the right.</summary>
    private const float Noon = -.45f;

    private void PressedDay()
    {
        const string id = "trail_c3";
        var at = _peatAt = Facing(366f, 410f, 0f);
        Paint.At = at;
        Paint.Firm = true;
        // A bank of peat, cut straight, with the spade still in it.
        for (int i = 0; i < 7; i++) for (int j = 0; j < 4; j++) Paint.Block(new Vector3(-1.8f + i * .6f, -.7f + j * .62f, -.95f), new Vector3(.62f, .63f, 1f), Peat * Paint.Range(.78f, 1.15f), rough: .03f);
        for (int i = 0; i < 7; i++) Paint.Boulder(new Vector3(-1.9f + i * .64f, 1.78f, -.95f), Paint.Range(.42f, .56f), Turf * Paint.Range(.85f, 1.15f), .45f, 0f, 2, 7, true);
        Paint.Firm = false;
        Paint.Block(new Vector3(0, .1f, -.44f), new Vector3(.05f, 1.6f, .03f), Paint("120d0b"), rough: .012f);
        // The press: two posts, a rail with notches, and two foot plates.
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * 2.05f, -.4f, -.1f), new Vector3(.18f, 2.25f, .18f), Tar, rough: .008f);
        Paint.Beam(new Vector3(-2.15f, .62f, -.12f), new Vector3(2.15f, .62f, -.12f), .1f, .1f, Pine);
        Paint.Beam(new Vector3(-2.15f, 1.72f, -.12f), new Vector3(2.15f, 1.72f, -.12f), .1f, .1f, Pine);
        Paint.Block(new Vector3(0, -.25f, .55f), new Vector3(2f, .34f, .6f), Slate, rough: .012f);
        Paint.Firm = false;
        for (int i = 0; i < 5; i++) Paint.Block(new Vector3(BandAt(i) + (i == CrackNotch ? 0f : 0f), .66f, -.05f), new Vector3(.04f, .05f, .05f), Iron, rough: .001f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * .42f, .09f, .55f), new Vector3(.62f, .05f, .46f), Pine, rough: .004f);
        Signs.Draw(Paint, "toe", new Vector3(-.42f, .4f, .56f), .1f, Bronze, Bronze);
        Paint.Shaft(new Vector3(2.35f, -.2f, -.5f), new Vector3(2.55f, 1.25f, -.75f), .03f, .03f, Wood, 6);
        Flush("PeatPress", 150f);
        Paint.At = at * new Transform3D(new Basis(Vector3.Right, -Pi / 2f), new Vector3(-.42f, .145f, .55f));
        Signs.Draw(Paint, "heel", new Vector3(-.12f, 0, 0), .44f, Tar, Tar);
        Paint.At = at * new Transform3D(new Basis(Vector3.Right, -Pi / 2f), new Vector3(.42f, .145f, .55f));
        Signs.Draw(Paint, "toe", new Vector3(.08f, 0, 0), .44f, Tar, Tar);
        Flush("FootPlates", 60f);

        _slitFrame = Put(Thing("SlitFrame", () =>
        {
            foreach (float x in new[] { -1f, 0f, 1f })
                foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(x + s * .05f, .72f, -.16f), new Vector3(.03f, .95f, .03f), Bronze, rough: .002f);
        }), at);
        // The strip: two halves that fold at the noon mark.
        var hang = Put(new Node3D { Name = "Strip" }, at);
        hang.AddChild(_band = new Node3D { Name = "Band", Position = new Vector3(0, 1.17f, -.03f) });
        _band.AddChild(_leftHalf = new Node3D { Name = "Left", Position = new Vector3(Noon, 0, 0) });
        _band.AddChild(_rightHalf = new Node3D { Name = "Right", Position = new Vector3(Noon, 0, 0) });
        // Both halves are painted on both sides: when one is folded over, one looks at its back.
        void Half(Node3D half, int s, float far, bool chipped, string sign)
        {
            half.AddChild(Thing("Half", () =>
            {
                Paint.Block(new Vector3(s * far / 2f, -.26f, 0), new Vector3(far, .52f, .014f), Soot, rough: .002f);
                foreach (int f in new[] { -1, 1 })
                {
                    Paint.At = new Transform3D(new Basis(Vector3.Up, f > 0 ? 0f : Pi), Vector3.Zero);
                    float m = f * s;
                    Paint.Block(new Vector3(m * far * .5f, .12f, .009f), new Vector3(far * .72f, .035f, .006f), Bone, rough: .001f);
                    Signs.Draw(Paint, sign, new Vector3(m * .62f, -.09f, .01f), .42f, Peat * 2.2f, Peat * 2.2f, f < 0);
                    if (chipped) Paint.Face(new Vector3(m * far, .27f, .012f), new Vector3(m * (far - .2f), .27f, .012f), new Vector3(m * far, .02f, .012f), Vector3.Forward * 9f, Copper);
                    Paint.At = Transform3D.Identity;
                }
                if (s > 0) Paint.Block(new Vector3(0, .2f, .004f), new Vector3(.07f, .1f, .03f), Copper, rough: .002f);
                if (s > 0) Paint.Block(new Vector3(.0f, .1f, .012f), new Vector3(.14f, .035f, .006f), Bone, rough: .001f);
            }));
        }
        Half(_leftHalf, -1, .95f, false, "heel");
        Half(_rightHalf, 1, 1.45f, true, "toe");
        _bootShape = Thing("BootShape", () => { Paint.Block(new Vector3(0, -.24f, 0), new Vector3(1f, .48f, .01f), Soot, rough: .002f); Signs.Draw(Paint, "boot", new Vector3(0, 0, .012f), .82f, Gold, Gold); });
        _band.AddChild(_bootShape);
        _bootShape.Position = new Vector3(Noon + .62f, -.02f, .05f);
        _plate = Put(Thing("BootPlate", () => { Paint.Block(new Vector3(0, -.2f, 0), new Vector3(.8f, .4f, .012f), Bronze * .8f, rough: .002f); Signs.Draw(Paint, "boot", new Vector3(0, 0, .01f), .66f, Tar, Tar); }), at * new Transform3D(new Basis(Vector3.Right, -.5f), new Vector3(0, .42f, .7f)));
        bool Open() => Did("trail_c1") && Did("trail_c2") && !Did(id);
        Use("TurnStrip", at * Shift(-1.5f, 0, .9f), Lang.Key("Turn the strip around"), () => { _turned = !_turned; Sfx.Play("glass_unfold", at * Up(1.2f), -10f, 1.4f); }, () => Open() && !_folded, 1.2f).Star = new Vector3(0, 2f, -.8f);
        Use("SlideStrip", at * Shift(1.5f, 0, .9f), Lang.Key("Slide the strip"), () => { _slide = (_slide + 1) % 5; Sfx.Play("stone_slide", at * Up(1.2f), -14f, 2f); }, () => Open() && !_folded, 1.2f).Star = new Vector3(0, 2f, -.8f);
        Put(new Knob { Name = "FoldStrip", Says = () => _folded ? Lang.Key("Unfold the strip") : Lang.Key("Fold the strip"), When = () => Open() && _drain <= 0f, Near = 1.15f, Done = Fold, Star = new Vector3(0, 1.75f, -1.1f) }, at * Shift(0, 0, 1.45f));
        Use("PressHeel", at * Shift(-.55f, 0, .95f), Lang.Key("Press the heel"), () => Tread(true), () => Open() && _folded && _drain <= 0f, 1.05f).Star = new Vector3(.13f, .55f, -.4f);
        Use("PressToe", at * Shift(.55f, 0, .95f), Lang.Key("Press the toe"), () => Tread(false), () => Open() && _folded && _drain <= 0f, 1.05f).Star = new Vector3(-.13f, .55f, -.4f);
        Put(new Knob { Name = "PeatLook", Late = true, Star = null, Near = 1.9f, Does = Lang.Key("Look at it"), Done = () => Tell(Did("trail_c1") && Did("trail_c2") ? PeatLook : NoStrip) }, at * Shift(0, 0, 2f));
        Post(id, 369.4f, 411.4f, 20f, "onion", "row");
        if (Did(id)) (_turned, _slide, _folded) = (true, CrackNotch, true);
        OutfitPeat();
        PosePeat(1f);
    }

    private bool Fitting => _turned && _slide == CrackNotch;

    private void Fold()
    {
        _folded = !_folded;
        _heel = false;
        Sfx.Play(_folded ? "glass_fold" : "glass_unfold", _peatAt * Up(1.2f), -4f, 1f);
        if (_folded) Tell(Fitting ? FoldRight : FoldWrong);
    }

    private void Tread(bool heel)
    {
        Sfx.Play("stone_knock", _peatAt * new Vector3(heel ? -.4f : .4f, .2f, .5f), -3f, heel ? .9f : 1.2f);
        if (!Fitting) { Tell(FoldWrong); return; }
        if (heel) { _heel = true; Fx.Dust(this, _peatAt * new Vector3(0, .5f, -.2f), .5f); return; }
        if (!_heel)
        {
            _drain = 1.6f;
            Sfx.Play("water_rise", _peatAt * Up(.5f), -10f, 1.6f);
            Tell(ToeFirst);
            return;
        }
        Solve("trail_c3", _peatAt * new Vector3(0, 1.1f, .4f), Stencil);
        OutfitPeat();
    }

    private void OutfitPeat()
    {
        bool strip = Did("trail_c1");
        (_band.Visible, _slitFrame.Visible) = (strip, Did("trail_c2"));
        _plate.Visible = Did("trail_c3");
    }

    private void PosePeat(float ease)
    {
        // Turned around, the strip shows its back, and the chipped end is on the other side.
        float x = BandAt(_slide) - BandAt(CrackNotch) - Noon * (_turned ? 1f : -1f);
        _band.Position = new Vector3(Lerp(_band.Position.X, x, ease), 1.17f, -.03f);
        _band.Rotation = new Vector3(0, Lerp(_band.Rotation.Y, _turned ? 0f : Pi, ease), 0);
        _leftHalf.Rotation = new Vector3(0, Lerp(_leftHalf.Rotation.Y, _folded ? _turned ? Pi - .02f : -Pi + .02f : 0f, ease), 0);
        _bootShape.Visible = _folded && Fitting && Abs(_leftHalf.Rotation.Y) > 2.6f;
    }

    protected override void Heard(string id)
    {
        if (id is "trail_c1" or "trail_c2") OutfitPeat();
        if (id is "trail_c3" or "trail_c4" or "trail_c5") OutfitBoard();
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta, ease = 1f - Exp(-8f * dt);
        if (Hero is not { } hero) return;
        var here = hero.GlobalPosition;
        TickLoads(dt);
        _dip = MoveToward(_dip, 0f, dt * 2.2f);
        _push = MoveToward(_push, 0f, dt * 1.6f);
        _drain = MoveToward(_drain, 0f, dt);
        if (here.DistanceTo(_tableAt.Origin) < 40f) PoseTable(ease);
        if (here.DistanceTo(_circle.Origin) < 40f) PoseDial(ease);
        if (here.DistanceTo(_peatAt.Origin) < 40f) PosePeat(ease);
        if (here.DistanceTo(_bedAt.Origin) < 40f) PoseBed(ease, dt);
        if (here.DistanceTo(_laneAt) < 60f) PoseLane(ease);
        if (here.DistanceTo(_boardAt.Origin) < 40f) TickBoard(dt, hero);
    }
}
