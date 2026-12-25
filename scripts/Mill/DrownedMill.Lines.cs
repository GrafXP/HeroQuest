using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Monastery;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Mill;

// 07 Sixth coat, 08 Ropewalk, 09 Rigger's blind, 20 Sailmaker's cubby, 10 The double lashing.
public partial class DrownedMill
{
    // [texts]
    private const string CoatWords = "Five hooks are empty. The sixth coat is too large for anybody on the ferry, and it still drips.";
    private const string LittleCoatWords = "A small coat. Six names are stitched into its hem, and one of them is much larger than the others.";
    // [/texts]

    /// <summary>In the dry shadow of a wheel hangs a coat, and through its loop an axe.</summary>
    private void SixthCoat()
    {
        _m.Open("SixthCoat");
        _m.Shell(-84, -67, Quay, 11, -9, 5, Lime, new Hole[] { new('E', -1, 3, Quay, 4), new('S', -77, 3, Quay, 4) }, floor: Surface.PlanksX, floorTint: Mason.Oak * 1.1f);
        _m.Frame(V(-67, Quay, -1), -Pi / 2f);
        _m.Frame(V(-77, Quay, 5), Pi, sign: Amber);
        var door = Door("RopeDoor", V(-77, Quay, 5.5f), false, Did("axe"));
        // Six hooks on a board, and what hangs on the last.
        Paint.Block(V(-83.7f, Quay + 2.5f, -2f), V(.2f, .5f, 9f), Tar_, rough: .006f);
        for (int i = 0; i < 6; i++)
        {
            float z = -5.6f + i * 1.44f;
            Paint.Shaft(V(-83.6f, Quay + 2.7f, z), V(-83.3f, Quay + 2.78f, z), .05f, .04f, Brass, 6);
            Paint.At = new Transform3D(new Basis(Vector3.Up, Pi / 2f) * new Basis(Vector3.Right, Pi / 2f), V(-83.55f, Quay + 3.3f, z));
            Paint.Ring(Vector3.Zero, .2f, .2f, Night, 14);
            if (i < 5) Paint.Ring(Up(.01f), .15f, .15f, TheSink.Signs[i].SrgbToLinear() * (i == 2 ? 1f : .5f), 12);
            Paint.At = Transform3D.Identity;
        }
        // The coat: a bell of oilskin with arms, as wide as a door.
        var hook = V(-83.1f, Quay + 2.75f, 1.6f);
        for (int i = 0; i < 16; i++)
        {
            float a = -Pi / 2f + Pi * i / 16f, b = -Pi / 2f + Pi * (i + 1) / 16f;
            Vector3 C(float t, float y, float r) => hook + V(Cos(t) * r * .5f - .2f, -y, Sin(t) * r * (1f + .05f * Cos(t * 9f)));
            foreach (var (y0, y1, r0, r1) in new[] { (0f, .5f, .2f, .75f), (.5f, 1.4f, .75f, .85f), (1.4f, 2.6f, .85f, 1.1f) })
            {
                Paint.Quad(C(a, y0, r0), C(b, y0, r0), C(b, y1, r1), C(a, y1, r1), Amber * (.62f + .16f * (i % 2)), .04f);
            }
        }
        foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 5; i++) Paint.Shaft(hook + V(.12f, -.4f - i * .32f, s * (.72f + i * .06f)), hook + V(.14f, -.72f - i * .32f, s * (.78f + i * .06f)), .19f, .2f, Amber * .6f, 8);
        for (int i = 0; i < 4; i++) Paint.Shaft(hook + V(.36f, -.7f - i * .42f, .02f), hook + V(.42f, -.7f - i * .42f, .02f), .06f, .05f, Gold, 8);
        Paint.Ring(V(-82.5f, Quay + .012f, 1.6f), .8f, .8f, Night, 20);
        _m.Put(new Sight { Name = "CoatSight", Words = CoatWords, Near = 1.8f }, V(-82.4f, Quay + .3f, 2.6f));
        _m.Put(new Keepsake { Name = "Axe", Id = "axe", Event = Prefix + "axe", Lift = 1.1f }, V(-81.4f, Quay + .02f, 0f));
        if (!Did("axe")) _watch += () => { if (Did("axe") && !door.IsOpen && Hero(this) is { } hero && hero.Current != Player.PlayerController.State.Find) { door.Open(); Music.Sting("solved"); } };
        // The stopped wheel, half of it behind the wall.
        _m.Put(new MillWheel { Name = "CoatWheel", R = 3.6f, Wide = 1.4f }, V(-74.6f, Quay + 2.6f, -8.2f));
        _m.Solid(V(-74.6f, Quay, -8.2f), V(7f, 6f, 1.6f));
        foreach (var (at, out_) in new[] { (V(-84, Quay + 3.6f, 4), Vector3.Right), (V(-67, Quay + 3.4f, 3.4f), Vector3.Left), (V(-80, Quay + 4f, -9), Vector3.Back) }) _m.Sconce(at, out_, 8f, 1.4f);
        _m.Window(V(-69.6f, Quay + 3.4f, -8.98f), 0, 1.6f, 3.6f);
        _m.Shine(V(-70, 9.6f, -8), V(-81, Quay, 0), 30f, 6f, new Color(1f, .9f, .7f), 2.2f);
        for (int i = 0; i < 4; i++) Paint.Beam(V(-82f + i * 4.6f, 10.7f, -9), V(-82f + i * 4.6f, 10.7f, 5), .34f, .5f, Tar_);
        Barrel(V(-68.2f, Quay, -7.6f));
        Coil(V(-69.6f, Quay, 3.6f), .6f);
        Jug(V(-68.1f, Quay, 4), true);
        Rest("CoatRest", V(-70, Quay, 1), Pi / 2f, V(5, 3, 6));
        _m.Close();
    }

    /// <summary>Three lines: one for the hand, one for the throw, one for the way back.</summary>
    private void Ropewalk()
    {
        const float roof = 11f;
        _m.Open("Ropewalk");
        _m.Shell(-84, -70, -6, roof, 6, 38, Lime, new Hole[] { new('N', -77, 3, Quay, 4), new('E', 30, 3, Quay, 4) }, level: Quay);
        _m.Ledge(-84, -70, 6, 19, -6, Quay, Surface.PlanksX, Mason.Oak * 1.1f, sides: "S");
        _m.Ledge(-84, -70, 28, 38, -6, Quay, Surface.PlanksX, Mason.Oak * 1.1f, rim: false, sides: "N");
        _m.Frame(V(-77, Quay, 6), 0);
        _m.Frame(V(-70, Quay, 30), -Pi / 2f, sign: Pond);
        Deep(V(-77, -4.6f, 23.5f), V(14, 2, 9));
        Pool_(-84, -70, 19, 28, -5.2f);

        // The mooring: whoever holds an axe only has to use it.
        _m.Box(-84, -78.5f, Quay, roof, 12, 12.6f, Surface.Plaster, Lime, "Walls", "NS");
        _m.Box(-75.5f, -70, Quay, roof, 12, 12.6f, Surface.Plaster, Lime, "Walls", "NS");
        _m.Box(-78.5f, -75.5f, Quay + 4f, roof, 12, 12.6f, Surface.Plaster, Lime, "Walls", "NSB");
        var gate = Door("MooringGate", V(-77, Quay, 12.3f), false, Did("mooring"));
        Line("Mooring", V(-80.4f, Quay, 10.4f), Pi, "mooring", () => { gate.Open(); Music.Sting("solved"); }, high: roof - Quay - .4f);

        // The span: the line is on the far side of nine metres of nothing.
        const float run = 9.1f;
        var planks = _m.Loose(() =>
        {
            for (int i = 0; i < 18; i++) Paint.Block(V((i + .5f) * run / 18f, -.15f, 0), V(run / 18f - .02f, .15f, 2.3f), Mason.Oak * Paint.Range(.84f, 1.1f), rough: .006f);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(V(0, -.26f, s * 1f), V(run, -.26f, s * 1f), .2f, .28f, Tar_);
        });
        var hull = new List<Vector3>();
        foreach (int s in new[] { -1, 1 }) hull.AddRange(new[] { V(0, 0, s * 1.15f), V(run, 0, s * 1.15f), V(0, -.35f, s * 1.15f), V(run, -.35f, s * 1.15f) });
        var span = _m.Put(new WeightBridge { Name = "Span", Model = planks, Hull = hull.ToArray(), Raised = 1.15f, Long = run, Wide = 2.3f, StartDown = Did("span") }, V(-78.6f, Quay, 28.05f), Pi / 2f);
        Line("SpanLine", V(-74.4f, Quay, 29.2f), Pi, "span", () => { span.Set(true); Music.Sting("solved"); }, high: roof - Quay - .4f);
        _m.Line(Paint("8a6a42"), .07f, .2f, V(-74.4f, roof - .4f, 29.2f), V(-78.6f, roof - .2f, 26f), V(-78.6f, 9f, 24.6f));

        // The sleeve: iron on this side. Bars keep the hero away from the other.
        Bars(V(-77, Quay, 32f), 14f, roof - Quay, false);
        Timber(V(-73.4f, Quay + 1.75f, 37.96f), Pi);
        Boots(V(-73.4f, Quay, 30.6f), 0, 1);
        Boots(V(-81.2f, Quay, 29.6f), .7f, 2);
        var door = Door("BlindDoor", V(-69.5f, Quay, 30), true, Did("sleeve"));
        Line("SleeveLine", V(-77.3f, Quay, 33.8f), Pi, "sleeve", () => { door.Open(); Music.Sting("solved"); }, true, roof - Quay - .4f);
        _m.Put(new Tablet { Name = "RopeWord", Text = "An axe goes where it is sent. It comes back to where you are." }, V(-82.6f, Quay, 14.4f), Pi / 2f + .3f);
        // What gave the room its name: long ropes on hooks, and a wheel that twists them.
        for (int k = 0; k < 5; k++) _m.Line(Mason.Rope * Paint.Range(.7f, 1f), .045f, .5f + .1f * k, V(-83.6f, 7.4f + k * .5f, 13.4f), V(-83.6f, 7.4f + k * .5f, 25f), V(-83.6f, 7.4f + k * .5f, 37.4f));
        foreach (var (at, out_) in new[] { (V(-70, Quay + 3.4f, 9), Vector3.Left), (V(-70, Quay + 3.4f, 16), Vector3.Left), (V(-84, Quay + 3.4f, 18), Vector3.Right), (V(-84, Quay + 3.4f, 31), Vector3.Right), (V(-70, Quay + 3.4f, 35.4f), Vector3.Left), (V(-78.6f, Quay + 3.4f, 38), Vector3.Forward) }) _m.Sconce(at, out_, 8.5f, 1.4f);
        _m.Window(V(-83.98f, 2.6f, 23.5f), Pi / 2f, 1.8f, 4.4f);
        _m.Shine(V(-83, 8.4f, 23.5f), V(-74, -4, 24), 34f, 5f, new Color(1f, .9f, .7f), 2f);
        for (int i = 0; i < 7; i++) Paint.Beam(V(-84, roof - .3f, 8f + i * 4.8f), V(-70, roof - .3f, 8f + i * 4.8f), .34f, .5f, Tar_);
        Coil(V(-71.4f, Quay, 17.6f), .7f);
        Jug(V(-82.8f, Quay, 7.2f));
        Jug(V(-71.2f, Quay, 28.9f));
        Rest("SpanRest", V(-77, Quay, 15.6f), Pi, V(8, 3, 5));
        Rest("SleeveRest", V(-77, Quay, 30f), Pi, V(8, 3, 3));
        _m.Close();
    }

    private Hoist _riggerLift;

    /// <summary>
    /// Two bulkheads hide two lines. One throw into the timber, and the place where one waits for the axe decides which
    /// of them it meets on its way home.
    /// </summary>
    private void RiggersBlind()
    {
        const float x0 = -58f, z0 = 28.4f, roof = 14.4f;
        _m.Open("RiggersBlind");
        _m.Shell(-69, -42, Quay, roof, 26, 41, Lime, new Hole[] { new('W', 30, 3, Quay, 4), new('N', -44.5f, 3, Loft, 4), new('N', -64.2f, 3, 5.2f, 4) }, floor: Surface.PlanksX, floorTint: Mason.Oak * 1.1f);
        _m.Frame(V(-69, Quay, 30), Pi / 2f);
        _m.Frame(V(-44.5f, Loft, 26), 0, sign: Amber);
        _m.Frame(V(-64.2f, 5.2f, 26), 0);
        Bars(V(-55.5f, Quay, 32.7f), 27f, 7f, false);
        Timber(V(x0, Quay + 1.75f, 40.96f), Pi, 2.6f);
        Boots(V(x0, Quay, z0), 0, 1);
        Boots(V(x0 + 8f, Quay, z0), -.55f, 2);
        Boots(V(x0 - 8f, Quay, z0), .55f, 2);
        // The bulkheads, each with a slit of bars at the height of the eyes.
        foreach (var (a, b) in new[] { (-57f, -49.4f), (-66.6f, -59f) })
        {
            _m.Box(a, b, Quay, Quay + 1.25f, 33.4f, 33.8f, Surface.PlanksX, Mason.Oak * .9f, "Walls", "NSEWT");
            _m.Box(a, b, Quay + 1.75f, Quay + 6f, 33.4f, 33.8f, Surface.PlanksX, Mason.Oak * .9f, "Walls", "NSEWTB");
            Bars(V((a + b) / 2f, Quay + 1.25f, 33.6f), b - a, .5f, false);
            foreach (float x in new[] { a, b }) Paint.Block(V(x, Quay, 33.6f), V(.3f, 6.2f, .6f), Tar_, rough: .006f);
        }
        _riggerLift = null;
        var deck = _m.Loose(() =>
        {
            for (int i = 0; i < 6; i++) Paint.Beam(V(-1.5f, -.06f, -1.25f + i * .5f), V(1.5f, -.06f, -1.25f + i * .5f), .48f, .12f, Mason.Pine * Paint.Range(.8f, 1.05f));
            foreach (int s in new[] { -1, 1 }) { Paint.Beam(V(s * 1.4f, -.2f, -1.5f), V(s * 1.4f, -.2f, 1.5f), .2f, .2f, Tar_); foreach (int e in new[] { -1, 1 }) Paint.Shaft(V(s * 1.42f, -.1f, e * 1.42f), Up(2.95f), .035f, .035f, Mason.Rope, 4); }
        });
        var stone = _m.Loose(() => { for (int i = 0; i < 3; i++) Paint.Boulder(V(0, .4f + i * .55f, 0), .55f - .08f * i, Paint("cdbb93"), .8f, 0f, 3, 8, true); Paint.Shaft(Up(1.6f), Up(2.1f), .06f, .06f, Mason.Rope, 5); });
        _riggerLift = _m.Put(new Hoist { Name = "RiggerLift", Rise = Loft - Quay - Lip, Seconds = 5f, Wheel = 3.6f, Weight = V(1.5f, .1f, 2.3f), LowerStone = V(-2.4f, -Lip, 1.6f), UpperStone = V(-2.4f, Loft - Quay - Lip, -2.2f), Deck = deck, Stone = stone, Held = !Did("rigger") }, V(-44.5f, Quay + Lip, 29.7f));
        _m.Gallery(-48, -42, 26, 28.1f, Loft, Surface.PlanksX, "SW");
        _m.Rail(V(-47.8f, Loft, 28f), V(-46.2f, Loft, 28f));
        Line("RiggerLine", V(x0 + 4f, Quay, z0 + 6.3f), Pi, "rigger", () => { _riggerLift.Held = false; Music.Sting("solved"); Overlay.Whisper("Behind the boards a line has parted. In the corner a sack drops, and the lift hangs free."); }, true, 9f);
        // The other line holds a sail. It rolls out into a way up.
        var sail = _m.Put(new LeafWay { Name = "SailRamp", Glass = false, Wide = 2f, From = V(-52.8f, Quay, 27.2f), To = V(-61.8f, 5.2f, 27.2f), StartOn = Did("cubby") }, Vector3.Zero);
        _m.Gallery(-66.6f, -61.8f, 26, 28.3f, 5.2f, Surface.PlanksX, "SEW");
        Line("SailLine", V(x0 - 4f, Quay, z0 + 6.3f), Pi, "cubby", () => { sail.Set(true); Music.Sting("solved"); }, true, 9f);
        foreach (var (at, out_) in new[] { (V(-69, Quay + 3.4f, 34.6f), Vector3.Right), (V(-42, Quay + 3.4f, 35f), Vector3.Left), (V(-52, Quay + 6.6f, 26), Vector3.Back), (V(-58, Quay + 4.6f, 41), Vector3.Forward), (V(-42, Loft + 3f, 30), Vector3.Left) }) _m.Sconce(at, out_, 9f, 1.5f);
        _m.Window(V(-68.98f, 6.6f, 37), Pi / 2f, 1.8f, 4f);
        _m.Window(V(-42.02f, 4.4f, 37), -Pi / 2f, 1.8f, 4f);
        _m.Shine(V(-68, 12, 37), V(-56, Quay, 31), 34f, 5f, new Color(1f, .9f, .7f), 2f);
        for (int i = 0; i < 6; i++) Paint.Beam(V(-67f + i * 4.8f, roof - .3f, 26), V(-67f + i * 4.8f, roof - .3f, 41), .4f, .5f, Tar_);
        Sack(V(-43, Quay, 26.9f));
        Barrel(V(-48.4f, Quay, 26.9f), .9f);
        Jug(V(-67.8f, Quay, 26.9f), true);
        Rest("BlindRest", V(-66, Quay, 30f), -Pi / 2f, V(5, 3, 4));
        _m.Close();
    }

    /// <summary>A room for one who sews.</summary>
    private void SailmakersCubby()
    {
        const float y = 5.2f;
        _m.Open("Cubby");
        _m.Shell(-68, -56, y, y + 5f, 15, 25, Lime, new Hole[] { new('S', -64.2f, 3, y, 4) }, floor: Surface.PlanksZ, floorTint: Mason.Oak * 1.1f);
        _m.Frame(V(-64.2f, y, 25), Pi);
        _m.Put(new Coffer { Name = "CubbyCoffer", Id = "coffer_mill_cubby", Holds = new[] { "bread:2", "honey" } }, V(-58.2f, y, 16.4f), -.2f);
        // Sails in all states, and the small coat on a hook of its own.
        for (int k = 0; k < 3; k++) for (int i = 0; i < 6; i++) Paint.Quad(V(-67.8f + .05f * i, y + 4.4f - .1f * k, 16f + k * 2.6f + i * .36f), V(-67.8f + .05f * (i + 1), y + 4.4f - .1f * k, 16f + k * 2.6f + (i + 1) * .36f), V(-67.5f, y + 1.2f + .3f * Sin(i), 16f + k * 2.6f + (i + 1) * .36f), V(-67.5f, y + 1.2f + .3f * Sin(i), 16f + k * 2.6f + i * .36f), k == 1 ? Amber : Cream, .2f);
        Paint.Block(V(-61.4f, y + .78f, 16f), V(3.4f, .12f, 1.2f), Mason.Oak, rough: .006f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(V(-61.4f + s * 1.4f, y, 16f), V(.2f, .8f, 1f), Tar_, rough: .004f);
        _m.Solid(V(-61.4f, y, 16f), V(3.4f, .9f, 1.2f));
        var hook = V(-56.2f, y + 2f, 20.6f);
        for (int i = 0; i < 8; i++) { float a = Pi / 2f + Pi * i / 8f, b = a + Pi / 8f; Vector3 C(float t, float h, float r) => hook + V(Cos(t) * r * .5f, -h, Sin(t) * r); Paint.Quad(C(a, 0, .1f), C(b, 0, .1f), C(b, .3f, .26f), C(a, .3f, .26f), Amber); Paint.Quad(C(a, .3f, .26f), C(b, .3f, .26f), C(b, 1f, .4f), C(a, 1f, .4f), Amber * .85f, .05f); }
        _m.Put(new Sight { Name = "LittleCoat", Words = LittleCoatWords, Near = 1.8f }, V(-56.8f, y + .3f, 20.6f));
        _m.Lantern(V(-62, y + 3.6f, 20), 1.2f, 9f, 1.8f);
        Jug(V(-57, y, 24.2f));
        _m.Close();
    }

    /// <summary>One throw, one way home, and two lines on it.</summary>
    private void DoubleLashing()
    {
        const float x0 = -50f, z0 = 23.2f, roof = 17f;
        _m.Open("DoubleLashing");
        _m.Shell(-54, -36, 2, roof, 8, 25, Lime, new Hole[] { new('S', -44.5f, 3, Loft, 4), new('N', -46, 3, Loft, 4) }, level: Loft);
        _m.Ledge(-54, -36, 21, 25, 2, Loft, Surface.PlanksX, Mason.Oak * 1.1f, sides: "N");
        _m.Ledge(-54, -36, 8, 11.6f, 2, Loft, Surface.PlanksX, Mason.Oak * 1.1f, rim: false, sides: "S");
        _m.Frame(V(-44.5f, Loft, 25), Pi);
        _m.Frame(V(-46, Loft, 8), 0, sign: Pond);
        Deep(V(-45, 3.4f, 16.3f), V(18, 2, 9.4f));
        Pool_(-54, -36, 11.6f, 21, 2.8f);
        // A paddle of the great wheel stands still in front of the wall, with timber above it.
        _m.Box(x0 - 1.7f, x0 + 1.7f, Loft, Loft + 3.6f, 10.9f, 11.5f, Surface.PlanksX, Mason.Oak * .9f, "Walls", "NSEWT");
        Timber(V(x0, Loft + 1.75f, 11.54f), 0, 2.6f);
        Boots(V(x0, Loft, z0), Pi, 1);
        Boots(V(x0 + 8f, Loft, z0), Pi - .55f, 2);
        const float run = 9.5f;
        var planks = _m.Loose(() =>
        {
            for (int i = 0; i < 19; i++) Paint.Block(V((i + .5f) * run / 19f, -.15f, 0), V(run / 19f - .02f, .15f, 2.3f), Mason.Oak * Paint.Range(.84f, 1.1f), rough: .006f);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(V(0, -.26f, s * 1f), V(run, -.26f, s * 1f), .2f, .28f, Tar_);
        });
        var hull = new List<Vector3>();
        foreach (int s in new[] { -1, 1 }) hull.AddRange(new[] { V(0, 0, s * 1.15f), V(run, 0, s * 1.15f), V(0, -.35f, s * 1.15f), V(run, -.35f, s * 1.15f) });
        bool done = Did("lashing");
        var bridge = _m.Put(new WeightBridge { Name = "LoftBridge", Model = planks, Hull = hull.ToArray(), Raised = .62f, Long = run, Wide = 2.3f, StartDown = done }, V(-38f, Loft, 21.05f), Pi / 2f);
        // On the way from the timber to the second mark lie (2, 9) and (6, 3), measured from the first. They hang from the roof over nothing.
        var lines = new Lashing[2];
        for (int i = 0; i < 2; i++)
        {
            var at = i == 0 ? V(x0 + 2f, Loft, z0 - 8.75f) : V(x0 + 6f, Loft, z0 - 2.92f);
            Paint.Shaft(at - Up(7f), at, .16f, .13f, Mason.Oak, 9);
            lines[i] = _m.Put(new Lashing { Name = $"Lashing{i + 1}", Sleeved = true, High = roof - Loft - .4f, Cut = done }, at, 0);
            lines[i].Parted += () =>
            {
                if (!lines.All(l => l.Cut)) { Overlay.Whisper("One of two. The bridge has dropped a little and hangs askew."); return; }
                Mark("lashing");
                bridge.Set(true);
                Music.Sting("solved");
            };
        }
        foreach (var (at, out_) in new[] { (V(-54, Loft + 3.4f, 23), Vector3.Right), (V(-36, Loft + 3.4f, 23.6f), Vector3.Left), (V(-54, Loft + 3.4f, 10), Vector3.Right), (V(-36, Loft + 3.4f, 10), Vector3.Left) }) _m.Sconce(at, out_, 9f, 1.5f);
        _m.Window(V(-36.02f, 6, 16.4f), -Pi / 2f, 1.8f, 5f);
        _m.Shine(V(-37, 14.6f, 16.4f), V(-48, 3, 16), 34f, 6f, new Color(1f, .9f, .7f), 2.2f);
        for (int i = 0; i < 4; i++) Paint.Beam(V(-54, roof - .3f, 9.6f + i * 4.6f), V(-36, roof - .3f, 9.6f + i * 4.6f), .4f, .5f, Tar_);
        Jug(V(-53, Loft, 24.2f), true);
        Rest("LashingRest", V(-46, Loft, 23), 0, V(9, 3, 3.6f));
        _m.Close();

        _m.Open("Catwalk");
        _m.Shell(-48, -44, Loft, Loft + 4.4f, 5, 7, Rough, new Hole[] { new('N', -46, 3, Loft, 4), new('S', -46, 3, Loft, 4) }, Surface.Stone);
        _m.Close();
    }
}
