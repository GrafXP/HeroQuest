using System;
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

namespace HeroQuest.Lighthouse;

// 12 Chart floor, 13 Sounding room, 14 The return beam, 20 False horizon, and the way back up to the well.
public partial class Lighthouse
{
    // [texts]
    private const string ChartWords = "The chart shows this hall: four mirrors, and grooves between them. An arrow points at the eye in the east.";
    private const string ReflectWords = "In the painted water a stair is mirrored. Above the water there is none.";
    // [/texts]

    /// <summary>The four mirrors hang in one plane, like letters on a page: A and B above, C and D below.</summary>
    private const float HighY = -31f, LowY = -42f, ChartX = 6f, ChartZ = -4f;
    private readonly Mirror[] _chart = new Mirror[4];
    private Node3D _lens;
    private Scallop _eye;
    private float _tip;

    /// <summary>The stops of the four mirrors as text, "/" sends an eastbound ray up. For the tests.</summary>
    public string Letters => string.Concat(System.Linq.Enumerable.Select(_chart, m => m.Stop == 0 ? "/" : "\\"));

    private void Flip(params int[] which)
    {
        if (Did("lens")) return;
        foreach (int i in which) _chart[i].Turn();
    }

    /// <summary>All of them back to where they stood when this part of the riddle began.</summary>
    private void ResetChart()
    {
        if (Did("lens")) return;
        foreach (var glass in _chart) glass.Go(Did("drain") ? 1 : 0);
    }

    private void ChartHall()
    {
        const float roof = -29f, sea = -51f;
        _m.Open("ChartHall");
        _m.Shell(-15, 15, -53, roof + 4.4f, -9, 15, Lime, new Hole[]
        {
            new('E', 9, 3, Chart, 4), new('W', 9, 3, Chart, 4), new('W', 9, 3, Low, 4), new('W', -3, 10, Low, 5),
        }, level: Low, roofPits: new[] { new Pit(ColumnX - .7f, ColumnX + .7f, ColumnZ - .7f, ColumnZ + .7f) });
        _m.Frame(V(15, Chart, 9), -Pi / 2f);
        _m.Frame(V(-15, Chart, 9), Pi / 2f, sign: Gold);
        _m.Frame(V(-15, Low, 9), Pi / 2f, sign: Sea);
        // Two floors in the south, a stair between them, and the sea in front.
        _m.Gallery(-15, 15, 5, 12, Chart, Surface.PlanksX, "NS");
        _m.Gallery(11.5f, 15, 12, 15, Chart, Surface.PlanksX, "W");
        _m.Ledge(-15, 15, 4, 15, -47, Low, sides: "N");
        _m.Stair(V(-10.5f, Low, 13.5f), V(11.5f, Chart, 13.5f), 2.9f, open: true, wood: true);
        _m.Rail(V(-14.8f, Chart, 5.1f), V(14.8f, Chart, 5.1f));
        _m.Rail(V(-14.8f, Chart, 11.9f), V(11.4f, Chart, 11.9f));
        foreach (float x in new[] { -9f, 0f, 9f }) _m.Pillar(x, 5.4f, Low, Chart - .5f, .44f);
        Deep(V(0, sea + 1.4f, -2.5f), V(30, 2, 13));
        Pool(-15, 15, -9, 4, sea);

        // ---- the machine ----
        Lamp("GreatLamp", V(-14.2f, HighY, ChartZ), Vector3.Right);
        var at = new[] { V(-ChartX, HighY, ChartZ), V(ChartX, HighY, ChartZ), V(-ChartX, LowY, ChartZ), V(ChartX, LowY, ChartZ) };
        for (int i = 0; i < 4; i++)
        {
            _chart[i] = Glass("Mirror" + "ABCD"[i], 1.35f, at[i], Vector3.Right, Vector3.Up, Vector3.Down);
            bool turned = Did("lens") ? i is 0 or 2 : Did("drain");
            if (turned) _chart[i].Go(1, true);
            // A bracket from the wall behind holds each of them.
            Paint.Beam(at[i] + V(0, 0, -5), at[i] + V(0, 0, -1.2f), .2f, .2f, Mason.Iron);
            Paint.Shaft(at[i] + V(0, 0, -1.3f), at[i] + V(0, 0, -.95f), .3f, .22f, Brass, 12);
        }
        // Grooves on the wall behind, wherever light can go.
        const float back_ = -8.93f;
        void Track(float x0, float y0, float x1, float y1)
        {
            // A dark channel between two gilt edges.
            var a = V(x0, y0, back_);
            var b = V(x1, y1, back_);
            var out_ = (b - a).Normalized().Cross(Vector3.Back) * .34f;
            Paint.Beam(a, b, .6f, .06f, Night, out_);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(a + out_ * s, b + out_ * s, .09f, .14f, Gold, out_);
        }
        Track(-14.8f, HighY, -ChartX, HighY);
        Track(-ChartX, LowY, -ChartX, roof + 4f);
        Track(-ChartX, LowY, ChartX, LowY);
        Track(ChartX, sea, ChartX, HighY);
        Track(ChartX, HighY, 14.8f, HighY);
        // Rods show what turns together: a square one, a round one, a twisted one.
        Paint.Beam(at[0] + V(0, 1.9f, -4.6f), at[1] + V(0, 1.9f, -4.6f), .34f, .34f, Sea);
        Paint.Shaft(at[2] + V(0, -1.9f, -4.6f), at[3] + V(0, -1.9f, -4.6f), .19f, .19f, Coral, 10);
        for (int i = 0; i < 26; i++) Paint.Shaft(at[1].Lerp(at[2], i / 26f) + V(.09f * Sin(i), .09f * Cos(i), -4.7f), at[1].Lerp(at[2], (i + 1) / 26f) + V(.09f * Sin(i + 1), .09f * Cos(i + 1), -4.7f), .07f, .07f, Foam, 6);

        var crank = Crank("ChartCrank", V(-2.4f, Chart, 6.6f), Lang.Key("Turn the upper pair"), () => Flip(0, 1));
        crank.When = () => !Did("lens");
        var lower = Quill("ChartFeatherCD", V(0, -40, -8.6f), 0, size: 1.35f);
        lower.When = () => !Did("lens");
        lower.Struck += () => Flip(2, 3);
        Paint.Shaft(V(0, LowY - 1.5f, -8.6f), V(0, -40.9f, -8.6f), .1f, .1f, Coral, 8);

        // ---- the shell on the ground of the sea, and the sleeve it drains ----
        var deep = Shell("DeepShell", V(ChartX, sea + 1f, ChartZ), Vector3.Up, true, Did("drain"), 1.7f);
        var sleeve = _m.Put(new StaticBody3D { Name = "Sleeve", CollisionLayer = Combat.Layers.World, CollisionMask = 0 }, V(-10.6f, -45.6f, -6.6f));
        sleeve.AddToGroup("noclimb");
        VaultKit.Cylinder(sleeve, 1.15f, 11.4f, -5.7f);
        sleeve.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 1.15f, BottomRadius = 1.15f, Height = 11.4f, RadialSegments = 24, Material = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.12f, .5f, .58f, .52f), Roughness = .05f, RimEnabled = true, Rim = .8f, EmissionEnabled = true, Emission = new Color("1a6f7c"), EmissionEnergyMultiplier = .5f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        if (Did("drain")) sleeve.QueueFree();
        for (int i = 0; i < 16; i++) foreach (float y in new[] { -51f, -39.7f }) Paint.Shaft(V(-10.6f, y, -6.6f) + Radial(i * Tau / 16f) * 1.2f, V(-10.6f, y, -6.6f) + Radial((i + 1) * Tau / 16f) * 1.2f, .09f, .09f, Gold, 6);
        // Slates on two sides hide the feather from everywhere but the west.
        _m.Box(-9.35f, -9.15f, -44.4f, -39.6f, -7.9f, -5.3f, Surface.Stone, Slate, "Walls", "NSEWTB");
        _m.Box(-11.4f, -9.15f, -44.4f, -39.6f, -5.4f, -5.2f, Surface.Stone, Slate, "Walls", "NSEWTB");
        var hidden = Quill("ChartFeatherBC", V(-10.3f, -42.2f, -6.6f), -Pi / 2f, size: 1.25f);
        hidden.When = () => !Did("lens");
        hidden.Struck += () => Flip(1, 2);
        Paint.Shaft(V(-10.3f, -51, -6.6f), V(-10.3f, -43.1f, -6.6f), .12f, .1f, Foam, 8);

        var door = Door("SleeveDoor", V(-15.5f, Low, 9), true, Did("drain"));
        var boat = _m.Put(new MeshInstance3D { Name = "LittleBoat", Mesh = _m.Loose(() =>
        {
            Paint.Beam(V(-.5f, 0, 0), V(.5f, 0, 0), .3f, .2f, Coral);
            Paint.Tri(V(-.5f, .1f, 0), V(-.85f, .16f, 0), V(-.5f, -.1f, 0), Coral);
            Paint.Shaft(V(0, 0, 0), V(0, .8f, 0), .03f, .02f, Mason.Pine, 5);
            Paint.Tri(V(.04f, .75f, 0), V(.04f, .15f, 0), V(.5f, .15f, 0), Foam);
        }) }, V(ChartX, Did("drain") ? HighY : sea + .3f, -8.6f));
        deep.Changed += _ =>
        {
            Mark("drain");
            Music.Sting("solved");
            Sfx.Play("water_out", sleeve.GlobalPosition, 2f, .7f);
            Sfx.Play("stone_slide", sleeve.GlobalPosition);
            DungeonDirector.Rumble(this, .12f, 50f);
            sleeve.CollisionLayer = 0;
            var sink = CreateTween();
            sink.TweenProperty(sleeve, "position:y", -58f, 2.8f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            sink.TweenCallback(Callable.From(sleeve.QueueFree));
            CreateTween().TweenProperty(boat, "position:y", HighY, 7f).SetTrans(Tween.TransitionType.Sine);
            door.Open();
            Overlay.Whisper("The water leaves the glass. A door opens on this floor, and a little boat climbs the right groove, up to the light.");
        };

        // ---- the eye and the lens ----
        _eye = Shell("EastEye", V(14.7f, HighY, ChartZ), Vector3.Left, true, Did("lens"), 1.9f, 2f);
        _eye.Changed += _ =>
        {
            Mark("lens");
            foreach (string gate in new[] { "ReturnBeam/WickEntry", "FalseHorizon/HorizonDoor" }) GetNodeOrNull<Gate>(gate)?.Open();
            if (_spill != null) _spill.Lit = true;
            Music.Sting("breath_taken");
            DungeonDirector.Rumble(this, .16f, 60f);
            Sfx.Play("hour_turn", V(0, -35, -7));
            Overlay.Whisper("A pin drops into the great lens, and it stays upright. The way to the keeper of the light is open.");
        };
        _tip = Did("lens") ? 1f : 0f;
        _lens = _m.Put(new Node3D { Name = "GreatLens" }, V(0, -35.6f, -7.2f));
        _lens.AddChild(new MeshInstance3D { Mesh = _m.Loose(() =>
        {
            foreach (var (r, w, col) in new[] { (2.7f, .16f, Gold), (2.05f, .08f, Brass), (1.4f, .08f, Brass), (.75f, .08f, Brass) })
                for (int i = 0; i < 28; i++) Paint.Shaft(Radial(i * Tau / 28f) * r, Radial((i + 1) * Tau / 28f) * r, w, w, col, 6);
            for (int i = 0; i < 8; i++) Paint.Shaft(Radial(i * Tau / 8f) * .7f, Radial(i * Tau / 8f) * 2.7f, .05f, .05f, Brass, 5);
        }) });
        _lens.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 2.6f, BottomRadius = 2.6f, Height = .1f, RadialSegments = 32, Material = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.7f, .95f, 1f, .3f), Roughness = .05f, Metallic = .1f, RimEnabled = true, Rim = 1f, EmissionEnabled = true, Emission = Light.Sea, EmissionEnergyMultiplier = .35f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        foreach (int s in new[] { -1, 1 }) Paint.Beam(V(s * 2.95f, -35.6f, -9), V(s * 2.95f, -35.6f, -6.9f), .2f, .24f, Mason.Iron);

        // Around every mirror a disc on the wall, in the colour of the rod that turns it. B and C hang on two.
        foreach (var (x, y, one, two) in new[] { (-ChartX, HighY, Sea, Sea), (ChartX, HighY, Sea, Foam), (-ChartX, LowY, Coral, Foam), (ChartX, LowY, Coral, Coral) })
        {
            Paint.At = new Transform3D(new Basis(Vector3.Right, Pi / 2f), V(x, y, back_ + .02f));
            Paint.Ring(Vector3.Zero, 1.75f, .5f, Night, 34);
            Paint.Ring(Up(.02f), 1.68f, .16f, one, 34);
            Paint.Ring(Up(.02f), 1.44f, .1f, two, 34);
            Paint.At = Transform3D.Identity;
        }
        // The chart itself, on a desk at the rail.
        ChartDesk(V(2.6f, Chart, 6.3f));
        _m.Put(new Sight { Name = "ChartSight", Words = ChartWords, Near = 2f }, V(2.6f, Chart + .3f, 7f));
        var reset = _m.Put(new StrikeStone { Name = "ChartReset" }, V(8.6f, Low, 6.4f));
        reset.Struck += ResetChart;
        Paint.Ring(V(8.6f, Low + .012f, 6.4f), .8f, .1f, Mason.Red, 28, .25f);

        // The way home: a gate that only this side can open.
        var back = Door("HomeGate", V(-15.5f, Chart, 9), true, Did("way"));
        var valve = Crank("HomeCrank", V(-13.4f, Chart, 6.8f), Lang.Key("Open the way up"), () => { Mark("way"); back.Open(); Music.Sting("solved"); });
        valve.When = () => !Did("way");

        _m.Put(new ArrowRack { Fills = 30 }, V(-6f, Low, 14f));
        _m.Put(new ArrowRack { Fills = 30 }, V(12.6f, Chart, 6f));
        foreach (var (at_, out_) in new[] { (V(-15, Chart + 3.4f, 11.6f), Vector3.Right), (V(15, Chart + 3.4f, 6.4f), Vector3.Left), (V(4, Chart + 3.4f, 15), Vector3.Forward), (V(-6, Chart + 3.4f, 15), Vector3.Forward), (V(15, Low + 3.4f, 8), Vector3.Left), (V(-2, Low + 3f, 15), Vector3.Forward), (V(-15, Low + 3.4f, 5.4f), Vector3.Right) }) _m.Sconce(at_, out_, 9f, 1.5f);
        _m.Shine(V(12, roof + 3.6f, 2), V(2, sea, -5), 34f, 6f, new Color(.75f, .93f, 1f), 1.8f);
        foreach (float x in new[] { -11.4f, 11.4f }) Pennant(V(x, roof + 3f, -8.95f), 0, 1.8f, 7f, x < 0 ? Coral : Sea);
        for (int i = 0; i < 6; i++) Paint.Beam(V(-13f + i * 5.2f, roof + 4f, -9), V(-13f + i * 5.2f, roof + 4f, 15), .4f, .5f, Mason.Iron);
        Barrel(V(13.8f, Low, 13.8f));
        Barrel(V(12.8f, Low, 14.1f), .85f);
        Coil(V(5, Low, 13.8f), .7f);
        Jug(V(-14, Low, 14.2f), true);
        Jug(V(14.2f, Chart, 11.2f));
        Rest("ChartRest", V(12.6f, Chart, 9), Pi / 2f, V(4, 3, 5));
        Rest("SoundingRest", V(-11.6f, Low, 10.4f), -.4f, V(6, 3, 5));
        _m.Close();

        // A shaft with a counterweight, up to the west door of the well.
        _m.Open("HomeShaft");
        _m.Shell(-24, -16, Chart, 8, -3, 12, Lime, new Hole[] { new('E', 0, 3, 0, 4), new('E', 9, 3, Chart, 4) }, level: Chart);
        _m.Gallery(-24, -16, -3, 6.5f, 0, Surface.PlanksZ, "S");
        _m.Rail(V(-23.8f, 0, 6.4f), V(-22.2f, 0, 6.4f));
        _m.Rail(V(-17.6f, 0, 6.4f), V(-16.2f, 0, 6.4f));
        _m.Frame(V(-16, 0, 0), -Pi / 2f, sign: Sea);
        _m.Frame(V(-16, Chart, 9), -Pi / 2f);
        var deck = _m.Loose(() =>
        {
            for (int i = 0; i < 6; i++) Paint.Beam(V(-1.5f, -.06f, -1.25f + i * .5f), V(1.5f, -.06f, -1.25f + i * .5f), .48f, .12f, Mason.Pine * Paint.Range(.8f, 1.05f));
            foreach (int s in new[] { -1, 1 }) { Paint.Beam(V(s * 1.4f, -.2f, -1.5f), V(s * 1.4f, -.2f, 1.5f), .2f, .2f, Tar); foreach (int e in new[] { -1, 1 }) Paint.Shaft(V(s * 1.42f, -.1f, e * 1.42f), Up(2.95f), .035f, .035f, Mason.Rope, 4); }
        });
        var stone = _m.Loose(() =>
        {
            Paint.Shaft(Vector3.Zero, Up(1.3f), .5f, .5f, Slate, 12);
            foreach (float y in new[] { .1f, 1.1f }) Paint.Shaft(Up(y), Up(y + .14f), .55f, .55f, Brass, 12);
            Paint.Shaft(Up(1.3f), Up(2.05f), .07f, .07f, Mason.Iron, 6);
        });
        // Below, it comes to rest on the floor and not in it.
        const float lip = .03f;
        _m.Put(new Hoist { Name = "HomeHoist", Rise = -Chart - lip, Seconds = 9f, Wheel = 6f, Weight = V(-2.6f, .1f, 1.2f), LowerStone = V(2.8f, -lip, -2.4f), UpperStone = V(2.9f, -Chart - lip, -3f), Deck = deck, Stone = stone, Raised = !Did("way") }, V(-20, Chart + lip, 8.8f));
        foreach (float y in new[] { -28f, -20f, -12f, 3f }) _m.Sconce(V(-24, y, 5), Vector3.Right, 8f, 1.3f);
        Pennant(V(-20, 7, -2.95f), 0, 1.6f, 5f, Coral);
        Jug(V(-23, 0, -2));
        Coil(V(-22.6f, Chart, -1.6f), .7f);
        _m.Close();
    }

    /// <summary>The machine as a drawing: thin lines for grooves, dots for mirrors, an arrow to the eye.</summary>
    private void ChartDesk(Vector3 foot)
    {
        foreach (int s in new[] { -1, 1 }) Paint.Block(foot + V(s * 1.3f, 0, .1f), V(.18f, .95f, .9f), Tar, rough: .005f);
        _m.Solid(foot, V(3f, 1.1f, 1.3f));
        // +Y of the drawing leans away from the reader, who stands in the south.
        Paint.At = new Transform3D(new Basis(Vector3.Right, -.95f), foot + Up(1.22f));
        Vector3 P(float x, float y, float lift) => new(x, y, lift);
        Paint.Block(V(0, -.95f, -.1f), V(3.1f, 1.9f, .1f), Mason.Oak, rough: .004f);
        Paint.Quad(P(-1.45f, -.86f, .01f), P(1.45f, -.86f, .01f), P(1.45f, .86f, .01f), P(-1.45f, .86f, .01f), Foam);
        Paint.Quad(P(-1.45f, -.86f, .014f), P(1.45f, -.86f, .014f), P(1.45f, -.6f, .014f), P(-1.45f, -.6f, .014f), Sea);
        const float x = .62f, high = .42f, low = -.32f;
        foreach (var (a, b, c, d) in new[] { (-1.36f, high, -x, high), (-x, low, -x, .84f), (-x, low, x, low), (x, -.7f, x, high), (x, high, 1.2f, high) }) Stroke(P, a, b, c, d, .035f, .018f, Night);
        foreach (var (a, b) in new[] { (-x, high), (x, high), (-x, low), (x, low) }) { Disc(P, a, b, .1f, .022f, Gold); Disc(P, a, b, .06f, .024f, Night); }
        foreach (var (a, b, c, d) in new[] { (x + .12f, -.1f, x, .08f), (x - .12f, -.1f, x, .08f), (.95f, high + .12f, 1.14f, high), (.95f, high - .12f, 1.14f, high) }) Stroke(P, a, b, c, d, .035f, .02f, Coral);
        Disc(P, 1.28f, high, .11f, .022f, Coral, 16);
        Disc(P, 1.28f, high, .05f, .026f, Foam, 12);
        Paint.Tri(P(-x - .1f, .72f, .02f), P(-x + .1f, .72f, .02f), P(-x, .85f, .02f), Gold);
        Paint.Tri(P(x - .1f, -.72f, .02f), P(x + .1f, -.72f, .02f), P(x, -.56f, .02f), Gold);
        Paint.At = Transform3D.Identity;
    }

    private void ChartWork(float dt)
    {
        if (_lens == null) return;
        _tip = MoveToward(_tip, _eye.On ? 1f : 0f, dt * .5f);
        _lens.Rotation = new Vector3(Pi / 2f * SmoothStep(0f, 1f, _tip), 0, 0);
    }

    private PilotLamp _spill;

    /// <summary>Behind the glass: from here the last feather can be seen, and both of the others.</summary>
    private void ReturnBeam()
    {
        _m.Open("ReturnBeam");
        _m.Shell(-30, -16, Low, -37, -9, 13, Lime, new Hole[] { new('E', 9, 3, Low, 4), new('E', -3, 10, Low, 5), new('S', -23, 3, Low, 4), new('W', 0, 3, Low, 4) });
        _m.Frame(V(-16, Low, 9), -Pi / 2f);
        _m.Frame(V(-23, Low, 13), Pi, sign: Gold);
        _m.Frame(V(-30, Low, 0), Pi / 2f);
        Bars(V(-15.5f, Low, -3), 10f, 5f, true);
        Door("WickEntry", V(-23, Low, 13.5f), false, Did("lens"));
        Salt(V(-30, LowY, ChartZ), Vector3.Right, 1.1f);
        var chain = Crank("ReturnChain", V(-17.4f, Low, 3.6f), Lang.Key("Turn the upper pair"), () => Flip(0, 1));
        chain.When = () => !Did("lens");
        _m.Line(Sea, .06f, 0f, V(-17.4f, Low + 1f, 3.6f), V(-16.1f, Low + 5.6f, 3.6f));
        _m.Put(new ArrowRack { Fills = 30 }, V(-17.2f, Low, 5.6f));
        foreach (var (at, out_) in new[] { (V(-23, Low + 3.4f, -9), Vector3.Back), (V(-30, Low + 3.4f, 6), Vector3.Right), (V(-20, Low + 3.4f, 13), Vector3.Forward), (V(-16, Low + 3.4f, 5), Vector3.Left) }) _m.Sconce(at, out_, 8f, 1.3f);
        Pennant(V(-26, -37.6f, -8.95f), 0, 1.5f, 4.4f, Sea);
        Coil(V(-27.4f, Low, 11.8f), .7f);
        Barrel(V(-29.2f, Low, -8.1f));
        Barrel(V(-28.2f, Low, -8.3f), .85f);
        Jug(V(-29.2f, Low, 12), true);
        Rest("ReturnRest", V(-20, Low, 9), Pi / 2f, V(5, 3, 4));
        _m.Close();
    }

    /// <summary>What the lens spills lands here. A stair that is only there in the reflection stands behind the canvas.</summary>
    private void FalseHorizon()
    {
        _m.Open("FalseHorizon");
        _m.Shell(-42, -31, Low, -36, -7, 7, Lime, new Hole[] { new('E', 0, 3, Low, 4) });
        _m.Frame(V(-31, Low, 0), -Pi / 2f);
        Door("HorizonDoor", V(-30.5f, Low, 0), true, Did("lens"));
        const float y = Low + 2.6f;
        _spill = Lamp("SpillLamp", V(-31.8f, y, 5.4f), Vector3.Left, Did("lens"));
        var glass = Glass("HorizonMirror", V(-37.4f, y, 5.4f), Vector3.Left, Vector3.Up, Vector3.Forward);
        if (Did("horizon")) glass.Go(1, true);
        Paint.Shaft(V(-37.4f, Low, 5.4f), V(-37.4f, y - .95f, 5.4f), .26f, .1f, Slate, 10);
        _m.Solid(V(-37.4f, Low, 5.4f), .28f, 1.5f);
        Cradle(glass, Vector3.Down);
        Crank("HorizonCrank", V(-37.4f, Low, 3.8f), Lang.Key("Turn the mirror"), glass.Turn);
        Salt(V(-37.4f, -36.05f, 5.4f), Vector3.Down);
        var moon = Shell("Moon", V(-37.4f, y, -2.6f), Vector3.Back, true, Did("horizon"), 1.2f);
        Paint.Shaft(V(-37.4f, Low, -2.75f), V(-37.4f, y - .6f, -2.75f), .1f, .07f, Brass, 8);
        // The canvas from wall to wall: a sea, and the reflection of a stair in it.
        var canvas = _m.Put(new StaticBody3D { Name = "Canvas", CollisionLayer = Combat.Layers.World, CollisionMask = 0 }, V(-36.5f, Low, -3.4f));
        canvas.AddToGroup("noclimb");
        VaultKit.Box(canvas, V(11, 8, .2f), Up(4f));
        canvas.AddChild(new MeshInstance3D { Mesh = _m.Loose(() =>
        {
            Vector3 P(float x, float h, float lift) => new(x, h, .11f + lift);
            Paint.Quad(P(-5.5f, 3.4f, 0), P(5.5f, 3.4f, 0), P(5.5f, 8f, 0), P(-5.5f, 8f, 0), Paint("e8b98f"));
            Paint.Quad(P(-5.5f, 0, 0), P(5.5f, 0, 0), P(5.5f, 3.4f, 0), P(-5.5f, 3.4f, 0), Sea * .8f);
            for (int i = 0; i < 26; i++) { float x = Paint.Range(-5.2f, 4.6f), h = Paint.Range(.2f, 3.2f); Stroke(P, x, h, x + Paint.Range(.4f, 1.2f), h, .05f, .006f, Foam * Paint.Range(.7f, 1f)); }
            for (int i = 0; i < 7; i++) { float x = 1.2f + i * .38f, h = 3.1f - i * .34f; Stroke(P, x, h, x + .4f, h, .07f, .01f, Night); Stroke(P, x + .38f, h, x + .38f, h - .34f, .07f, .01f, Night); }
            Disc(P, -.9f, 5.6f, .7f, .006f, Foam, 22);
            for (int i = 0; i < 4; i++) { float x = -4.4f + i * 2.6f, h = 6.4f + .5f * Sin(i * 2f); foreach (int s in new[] { -1, 1 }) Stroke(P, x, h, x + s * .5f, h + .22f, .06f, .008f, Night); }
        }) });
        if (Did("horizon")) canvas.QueueFree();
        moon.Changed += _ =>
        {
            Mark("horizon");
            Music.Sting("solved");
            Sfx.Play("page_turn", canvas.GlobalPosition + Up(3f), 3f, .6f);
            canvas.CollisionLayer = 0;
            var roll = CreateTween();
            roll.TweenProperty(canvas, "scale:y", .04f, 1.3f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
            roll.Parallel().TweenProperty(canvas, "position:y", -36.4f, 1.3f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        };
        _m.Ledge(-42, -39.4f, -7, -3.6f, Low, Low + 2f, Surface.PlanksX, Mason.Oak, sides: "ES");
        _m.Stair(V(-35.4f, Low, -5.4f), V(-39.4f, Low + 2f, -5.4f), 2.4f);
        _m.Put(new Coffer { Name = "HorizonCoffer", Id = "coffer_lighthouse_horizon", Holds = new[] { "sunwort:2" }, Arrows = 10 }, V(-41f, Low + 2f, -5.3f), Pi / 2f);
        _m.Put(new Sight { Name = "ReflectSight", Words = ReflectWords, Near = 2.2f }, V(-34.6f, Low + .3f, -2f));
        _m.Sconce(V(-42, Low + 3.6f, 2), Vector3.Right, 7f, 1.2f);
        _m.Sconce(V(-33, Low + 3.4f, -7), Vector3.Back, 6f, 1.1f);
        _m.Close();
    }
}
