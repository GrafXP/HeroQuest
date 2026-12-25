using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Foes;
using HeroQuest.Monastery;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Lighthouse;

// 07 Dry magazine, 08 Cork butts, 09 Blind corner, 10 Pilot's gallery, 19 Blind pilot's bunk, 11 Net loft.
public partial class Lighthouse
{
    // [texts]
    private const string RackWords = "A rack for five bows. Whoever kept them here took good care of the string.";
    private const string BunkWords = "Three dots, scratched into the boards one behind the other. Somebody lay here for a long time and looked out.";
    private const string SeaChartWords = "A sea chart in crayon. It ends where the paper ends, and there a small ship waves.";
    // [/texts]

    /// <summary>Under the glass of the well. The bow, and its first arrow painted along the wall.</summary>
    private void DryMagazine()
    {
        _m.Open("DryMagazine");
        _m.Shell(-9, 9, Stores, -5, -8, 8, Lime, new Hole[] { new('E', 0, 3, Stores, 4) }, ground: false, roof: false);
        _m.Slab(-9.5f, 9.5f, -8.5f, 8.5f, Stores, 1.6f, Surface.PlanksX, Mason.Oak * 1.2f, new Pit(-1.7f, 1.7f, -1.7f, 1.7f), new Pit(ColumnX - .7f, ColumnX + .7f, ColumnZ - .7f, ColumnZ + .7f));
        _m.Box(-1.7f, 1.7f, Stores - 2.6f, Stores - 1.6f, -1.7f, 1.7f, Surface.Stone, Slate, "Floors", "T");
        // The great light passes in a pipe of glass.
        _m.Put(new MeshInstance3D { Name = "ColumnGlass", Mesh = new CylinderMesh { TopRadius = .62f, BottomRadius = .62f, Height = 18f, RadialSegments = 20, CapTop = false, CapBottom = false, Material = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled, AlbedoColor = new Color(.6f, .9f, .95f, .16f), Roughness = .05f, RimEnabled = true, Rim = .7f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V(ColumnX, -13, ColumnZ));
        _m.Put(new StaticBody3D { Name = "ColumnBody", CollisionLayer = Combat.Layers.Grille, CollisionMask = 0 }, V(ColumnX, Stores, ColumnZ)).AddToGroup("noclimb");
        VaultKit.Cylinder(_m.Room.GetNode("ColumnBody"), .66f, 17f);
        foreach (float y in new[] { Stores, -17f, -12f, -7f }) for (int i = 0; i < 16; i++) Paint.Shaft(V(ColumnX, y + .1f, ColumnZ) + Radial(i * Tau / 16f) * .68f, V(ColumnX, y + .1f, ColumnZ) + Radial((i + 1) * Tau / 16f) * .68f, .08f, .08f, Gold, 6);

        // The rack with one bow left.
        var rack = V(1.2f, Stores, -7.4f);
        Paint.Block(rack, V(5.4f, .3f, 1f), Tar, rough: .006f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(rack + V(s * 2.5f, .3f, -.2f), V(.24f, 2.5f, .24f), Mason.Oak, rough: .006f);
        Paint.Beam(rack + V(-2.7f, 2.7f, -.2f), rack + V(2.7f, 2.7f, -.2f), .2f, .2f, Tar);
        for (int i = 0; i < 5; i++)
        {
            float x = -1.8f + i * .9f;
            Paint.Shaft(rack + V(x, 2.5f, -.12f), rack + V(x, 2.62f, .24f), .05f, .035f, Brass, 6);
            Paint.At = new Transform3D(new Basis(Vector3.Right, Pi / 2f), rack + V(x, 1.4f, -.34f));
            Paint.Ring(Vector3.Zero, .26f, .26f, Night, 14);
            Paint.Ring(Up(.01f), .2f, .2f, TheSink.Signs[i].SrgbToLinear() * (i == 1 ? 1f : .5f), 12);
            Paint.At = Transform3D.Identity;
        }
        _m.Solid(rack, V(5.4f, .3f, 1f));
        var door = Door("ButtsDoor", V(9.5f, Stores, 0), true, Did("bow"));
        _m.Put(new Keepsake { Name = "Bow", Id = "bow", Event = "lighthouse_bow", Lift = 1.15f }, rack + V(-.9f, .02f, 1.3f));
        if (!Did("bow")) _watch += () => { if (Did("bow") && !door.IsOpen && Hero(this) is { } hero && hero.Current != Player.PlayerController.State.Find) { door.Open(); hero.TakeArrows(30); } };
        _m.Put(new Sight { Name = "RackSight", Words = RackWords, Near = 1.8f }, rack + V(1.8f, .4f, 1.2f));
        _m.Put(new ArrowRack { Fills = 30 }, V(5.2f, Stores, -6.9f));

        // A painted flight of arrows along the south wall, and around to the door. The last one is a feather.
        for (int i = 0; i < 9; i++)
        {
            var at = V(-7f + i * 1.55f, Stores + 2.6f + .9f * Sin(i * .4f), 7.93f);
            Paint.At = new Transform3D(new Basis(Vector3.Up, Pi) * new Basis(Vector3.Back, .3f * Cos(i * .4f)), at);
            var col = i % 2 == 0 ? Night : Coral;
            Paint.Quad(V(-.5f, -.02f, .02f), V(.5f, -.02f, .02f), V(.5f, .02f, .02f), V(-.5f, .02f, .02f), col);
            Paint.Tri(V(-.5f, -.1f, .025f), V(-.5f, .1f, .025f), V(-.72f, 0, .025f), col);
            foreach (int s in new[] { -1, 1 }) Paint.Tri(V(.32f, 0, .025f), V(.56f, 0, .025f), V(.6f, s * .13f, .025f), Gold);
            Paint.At = Transform3D.Identity;
        }
        foreach (var (x, z, k) in new[] { (-7.9f, 6.8f, 1f), (-6.9f, 7.1f, .8f), (-8f, 5.7f, .9f), (7.8f, 6.8f, 1f), (6.8f, 7.1f, .9f) }) Barrel(V(x, Stores, z), k);
        for (int i = 0; i < 3; i++) Coil(V(-7.6f + i * 1.3f, Stores, 1.6f - i * .3f), .5f);
        foreach (float z in new[] { -5f, 5f }) { _m.Sconce(V(9, Stores + 3.4f, z), Vector3.Left, 8f, 1.4f); _m.Sconce(V(-9, Stores + 3.4f, z), Vector3.Right, 8f, 1.4f); }
        Pennant(V(-8.95f, -13, 0), Pi / 2f, 1.6f, 6f, Coral);
        _m.Frame(V(9, Stores, 0), -Pi / 2f, sign: Gold);
        Jug(V(8.2f, Stores, -7.2f), true);
        Rest("StoresRest", V(3.6f, Stores, 4.4f), -Pi / 2f, V(8, 3, 6));
        _m.Close();
    }

    /// <summary>Three feathers: a near one, one behind bars, one over a beam.</summary>
    private void CorkButts()
    {
        _m.Open("CorkButts");
        _m.Shell(10, 38, Stores, -14, -5, 5, Lime, new Hole[] { new('W', 0, 3, Stores, 4), new('E', 0, 3, Stores, 4) });
        _m.Frame(V(10, Stores, 0), Pi / 2f);
        _m.Frame(V(38, Stores, 0), -Pi / 2f, sign: Gold);
        // The line. Its middle sinks when all three feathers are set.
        var gate = Door("ButtsGrille", V(16, Stores, 0), true, Did("butts"), Gate.Make.Grille);
        Bars(V(16, Stores, -3.25f), 3.5f, 8f, true);
        Bars(V(16, Stores, 3.25f), 3.5f, 8f, true);
        Bars(V(16, Stores + 4f, 0), 3f, 4f, true);
        bool done = Did("butts");
        var feathers = new[] { Quill("Feather1", V(24, Stores + 2f, -3f), -Pi / 2f, true, done), Quill("Feather2", V(31, Stores + 2.3f, 3.2f), -Pi / 2f, true, done), Quill("Feather3", V(37.2f, -16.1f, 0), -Pi / 2f, true, done) };
        foreach (var feather in feathers)
            feather.Struck += () =>
            {
                int set = feathers.Count(f => f.Down);
                if (set < 3 || Did("butts")) return;
                Mark("butts");
                gate.Open();
                Music.Sting("solved");
            };
        Paint.Shaft(V(24, Stores, -3f), V(24, Stores + 1.3f, -3f), .12f, .09f, Brass, 8);
        Paint.Shaft(V(31, Stores, 3.2f), V(31, Stores + 1.6f, 3.2f), .12f, .09f, Brass, 8);
        Bars(V(29.4f, Stores + .9f, 3.2f), 1.7f, 2.8f, true);
        _m.Box(29.1f, 29.7f, Stores, Stores + .9f, 1.6f, 5, Surface.Stone, Slate);
        // The beam one has to shoot over.
        _m.Box(30.7f, 31.3f, -19.3f, -18.6f, -5, 5, Surface.PlanksZ, Mason.Oak, "Walls", "NSEWTB");
        // Cork wherever an arrow may land.
        _m.Box(37.5f, 38, -18, -14, -5, 5, Surface.Straw, Cork, "Walls", "NSWB");
        foreach (var (z0, z1) in new[] { (-5f, -1.9f), (1.9f, 5f) }) _m.Box(37.5f, 38, Stores, -18, z0, z1, Surface.Straw, Cork, "Walls", "NSW");
        _m.Box(25.6f, 26, Stores, Stores + 3.4f, -4.9f, -1.4f, Surface.Straw, Cork);
        for (int i = 0; i < 14; i++)
        {
            var at = V(37.45f, Paint.Range(-21f, -14.6f), Paint.Range(2.1f, 4.7f) * (i % 2 == 0 ? 1 : -1));
            Paint.Shaft(at, at + V(-.7f, Paint.Range(-.1f, .1f), Paint.Range(-.1f, .1f)), .016f, .016f, Mason.Pine, 5);
        }
        _m.Put(new ArrowRack { Fills = 30 }, V(12.4f, Stores, -4f));
        for (int i = 0; i < 5; i++) Paint.Ring(V(12f + i * .8f, Stores + .01f, 0), .16f, .16f, Gold, 6);
        foreach (float x in new[] { 13f, 21f, 34f }) { _m.Sconce(V(x, Stores + 4.4f, -5), Vector3.Back, 8f, 1.4f); _m.Sconce(V(x, Stores + 4.4f, 5), Vector3.Forward, 8f, 1.4f); }
        for (int i = 0; i < 7; i++) Paint.Beam(V(12f + i * 4f, -14.2f, -5), V(12f + i * 4f, -14.2f, 5), .3f, .4f, Tar);
        Pennant(V(18.4f, -14.8f, -4.95f), 0, 1.4f, 4f, Sea);
        Pennant(V(18.4f, -14.8f, 4.95f), Pi, 1.4f, 4f, Coral);
        Jug(V(11, Stores, 4.2f));
        _m.Close();
    }

    /// <summary>The shutter stands in a cage. Only from one side does a gap show the feather at its hinge.</summary>
    private void BlindCorner()
    {
        const float y = Stores + 2.6f;
        _m.Open("BlindCorner");
        _m.Shell(39, 53, Stores, -14, -6, 16, Lime, new Hole[] { new('W', 0, 3, Stores, 4), new('S', 46, 3, Stores, 4) });
        _m.Frame(V(39, Stores, 0), Pi / 2f);
        _m.Frame(V(46, Stores, 16), Pi, sign: Sea);
        // The wall across the room.
        _m.Box(39, 46.5f, Stores, -14, 5.6f, 6.4f, Surface.Plaster, Lime, "Walls", "NS");
        _m.Box(49.5f, 53, Stores, -14, 5.6f, 6.4f, Surface.Plaster, Lime, "Walls", "NS");
        _m.Box(46.5f, 49.5f, Stores + 4f, -14, 5.6f, 6.4f, Surface.Plaster, Lime, "Walls", "NSB");
        var door = Door("CornerDoor", V(48, Stores, 6), false, Did("corner"));
        Lamp("CornerLamp", V(52.3f, y, -3), Vector3.Left);
        var shutter = _m.Put(new Screen { Name = "CornerShutter", Period = 0f, Across = Vector3.Left, Away = Did("corner") }, V(44, y, -3));
        Glass("CornerMirror", V(41, y, -3), Vector3.Left, Vector3.Back);
        Paint.Shaft(V(41, Stores, -3), V(41, y - .95f, -3), .18f, .09f, Brass, 9);
        _m.Solid(V(41, Stores, -3), .2f, 1.5f);
        var shell = Shell("CornerShell", V(41, y, 5.45f), Vector3.Forward, true, Did("corner"), 1.25f);
        shell.Changed += _ => { Mark("corner"); door.Open(); Music.Sting("solved"); };
        Groove(V(41, y - .8f, 5.56f), V(41, Stores + .9f, 5.56f), V(46.4f, Stores + .9f, 5.56f));

        // The cage: stone to the south with one gap, bars where the ray goes through.
        const float top = Stores + 4.6f;
        _m.Box(42.4f, 44.55f, Stores, top, -1.8f, -1.4f, Surface.Stone, Wet, "Walls", "NSEWT");
        _m.Box(45.4f, 47.6f, Stores, top, -1.8f, -1.4f, Surface.Stone, Wet, "Walls", "NSEWT");
        _m.Box(42.4f, 47.6f, top, top + .4f, -6, -1.4f, Surface.Stone, Wet, "Walls", "NSEWTB");
        foreach (float x in new[] { 42.6f, 47.4f })
        {
            Bars(V(x, Stores, -2.9f), 2.2f, 4.6f, true);
            _m.Box(x - .2f, x + .2f, Stores, top, -6, -4f, Surface.Stone, Wet, "Walls", "NSEW");
        }
        _m.Box(42.8f, 44.45f, Stores, top, -4.5f, -4.25f, Surface.Stone, Slate, "Walls", "NSEW");
        _m.Box(45.5f, 47.2f, Stores, top, -4.5f, -4.25f, Surface.Stone, Slate, "Walls", "NSEW");
        var feather = Quill("CornerFeather", V(44.97f, Stores + 1.7f, -5.3f), 0, true, Did("corner"));
        Paint.Shaft(V(44.97f, Stores, -5.3f), V(44.97f, Stores + 1f, -5.3f), .1f, .08f, Brass, 8);
        feather.Struck += () => { shutter.Away = true; Sfx.Play("vane_turn", shutter.GlobalPosition); };
        Paint.Shaft(V(44.4f, Stores + 1f, -4.1f), V(44.4f, top, -3.1f), .06f, .06f, Mason.Iron, 6);
        // What the light of the lamp throws onto the wall: the shutter, and an arm that ends at its hinge.
        for (int i = 0; i < 12; i++)
        {
            Vector3 S(float a, float r) => V(39.04f, y + Sin(a) * r, -3.4f + Cos(a) * r);
            Paint.Tri(S(i * Tau / 12f, 0), S(i * Tau / 12f, 1.05f), S((i + 1) * Tau / 12f, 1.05f), Night * .6f);
        }
        Paint.Quad(V(39.04f, y - .1f, -4.3f), V(39.04f, y + .1f, -4.3f), V(39.04f, y - .4f, -5.8f), V(39.04f, y - .6f, -5.8f), Night * .6f);

        _m.Put(new ArrowRack { Fills = 30 }, V(51.8f, Stores, 4.4f));
        foreach (var (x, z, k) in new[] { (52f, 8.2f, 1f), (51f, 7.6f, .85f), (40.2f, 15f, 1f), (40.4f, 13.8f, .8f) }) Barrel(V(x, Stores, z), k);
        Coil(V(51.6f, Stores, 14.6f), .6f);
        _m.Sconce(V(53, Stores + 3.6f, 2), Vector3.Left, 8f, 1.3f);
        _m.Sconce(V(39, Stores + 3.6f, 3.4f), Vector3.Right, 7f, 1.1f);
        _m.Sconce(V(53, Stores + 3.6f, 11), Vector3.Left, 8f, 1.3f);
        _m.Sconce(V(39, Stores + 3.6f, 11), Vector3.Right, 8f, 1.3f);
        Pennant(V(43, -14.6f, 15.95f), Pi, 1.4f, 4f, Sea);
        Jug(V(52, Stores, -5.2f));
        Jug(V(41.4f, Stores, 7.4f));
        _m.Close();
    }

    /// <summary>
    /// The mirror hangs on the far wall and a feather turns it. The first shot sends the ray to the landing, and that
    /// lifts the hood from the place to which the second shot sends it again.
    /// </summary>
    private void PilotsGallery()
    {
        const float helm = -28f, foot = -38f, y = -25f;
        _m.Open("PilotsGallery");
        _m.Shell(42, 62, foot, -12, 17, 50, Lime, new Hole[] { new('N', 46, 3, Stores, 4), new('W', 24, 3, Chart, 4), new('W', 40, 3, helm, 4) }, level: Stores - 1f);
        _m.Ledge(42, 62, 17, 21, foot, Stores, sides: "S");
        _m.Ledge(42, 48, 21, 26.4f, foot, Chart, sides: "SE");
        _m.Ledge(42, 45.4f, 33.4f, 44, foot, helm, sides: "NSE");
        _m.Frame(V(46, Stores, 17), 0);
        _m.Frame(V(42, Chart, 24), Pi / 2f, sign: Gold);
        _m.Frame(V(42, helm, 40), Pi / 2f);
        Deep(V(52, foot + 1.4f, 33), V(20, 2, 34));
        Pool(42, 62, 17, 50, foot + .8f);
        foreach (var (x0, x1) in new[] { (42.2f, 46f), (57f, 61.8f) }) _m.Rail(V(x0, Stores, 20.9f), V(x1, Stores, 20.9f));

        // The helm: a round deck on a mast, with a wheel that steers nothing.
        var deck = V(52, helm, 36);
        Round(deck, 0f, 3.3f, .5f, Mason.Oak * 1.3f, parts: 24);
        Paint.Shaft(deck with { Y = foot }, deck - Up(.5f), .8f, .5f, Mason.Iron, 14);
        _m.Solid(deck with { Y = foot }, .75f, 9.4f);
        for (int i = 0; i < 6; i++) Paint.Beam(deck + Radial(i * Tau / 6f) * .6f - Up(2.4f), deck + Radial(i * Tau / 6f) * 2.8f - Up(.5f), .16f, .2f, Mason.Iron);
        Paint.Block(deck + V(0, 0, -1.6f), V(.5f, 1.1f, .5f), Mason.Oak, rough: .006f);
        _m.Solid(deck + V(0, 0, -1.6f), V(.5f, 1.4f, .5f));
        for (int i = 0; i < 8; i++)
        {
            float a = i * Tau / 8f, b = (i + 1) * Tau / 8f;
            Vector3 W(float t, float r) => deck + V(Cos(t) * r, 1.3f + Sin(t) * r, -1.26f);
            Paint.Shaft(W(a, .08f), W(a, .74f), .03f, .03f, Mason.Pine, 6);
            Paint.Shaft(W(a, .56f), W(b, .56f), .045f, .045f, Brass, 6);
        }
        _m.Put(new ArrowRack { Fills = 30 }, deck + V(2f, 0, -1.4f));
        Rest("HelmRest", deck + V(-.6f, 0, .6f), Pi, V(4.4f, 3, 4.4f));
        Rest("PilotRest", V(46, Stores, 19), Pi, V(4, 3, 3));

        Lamp("PilotLamp", V(42.8f, y, 48.4f), Vector3.Right);
        var glass = Glass("PilotMirror", V(52, y, 48.4f), Vector3.Right, Vector3.Up, Vector3.Forward);
        Paint.Beam(V(52, y, 50), V(52, y, 49.3f), .16f, .16f, Mason.Iron);
        Cradle(glass, Vector3.Back);
        Paint.Beam(V(52, y - 1.9f, 50), V(52, y - 1.9f, 48.7f), .12f, .12f, Mason.Iron);
        var feather = Quill("PilotFeather", V(52, y - 1.7f, 48.5f), Pi, size: 1.25f);
        feather.When = () => !Did("pilot");
        feather.Struck += glass.Turn;
        var hood = _m.Put(new Screen { Name = "PilotHood", Period = 0f, Across = Vector3.Up, Away = Did("landing"), Rail = V(0, 0, 1.3f) }, V(52, y + 6f, 48.4f));
        var bridge = _m.Put(new LeafWay { Name = "HelmLanding", Glass = false, From = V(49f, helm, 36), To = V(45.3f, helm, 36), StartOn = Did("landing") }, Vector3.Zero);
        var first = Shell("LandingShell", V(52, y, 21.25f), Vector3.Back, true, Did("landing"), 1.4f);
        first.Changed += _ =>
        {
            Mark("landing");
            bridge.Set(true);
            hood.Away = true;
            Sfx.Play("bridge_fall", V(47, helm, 36), -5f, 1.2f);
            Overlay.Whisper("The landing folds out and holds. High on the far wall the same rod has pulled a hood aside.");
        };
        // A rod runs from the landing up to the hood.
        _m.Line(Gold, .06f, 0f, V(42.2f, helm + .4f, 36), V(42.2f, helm + .4f, 49.7f), V(42.2f, y + 6f, 49.7f), V(54.9f, y + 6f, 49.7f));
        foreach (float x in new[] { 51f, 54.9f }) Paint.Shaft(V(x, y + 6f, 49.62f), V(x, y + 6f, 50), .09f, .13f, Mason.Iron, 8);
        var way = _m.Put(new LeafWay { Name = "PilotStair", From = V(43.7f, helm, 33.5f), To = V(43.7f, Chart, 26.3f), StartOn = Did("pilot") }, Vector3.Zero);
        var door = Door("PilotDoor", V(41.5f, Chart, 24), true, Did("pilot"));
        var second = Shell("StairLight", V(52, -13.1f, 48.4f), Vector3.Down, true, Did("pilot"), 1.4f);
        second.Changed += _ => { Mark("pilot"); way.Set(true); door.Open(); Music.Sting("solved"); };
        _m.Line(Gold, .05f, 0f, V(52, -12.8f, 49.2f), V(42.1f, -12.8f, 49.2f), V(42.1f, -12.8f, 30f), V(42.1f, helm, 30f));

        foreach (float z in new[] { 27f, 41f }) _m.Window(V(61.98f, -26, z), -Pi / 2f, 2f, 7f);
        _m.Shine(V(61, -15, 30), V(50, helm, 36), 34f, 6f, new Color(.8f, .95f, 1f), 2f);
        foreach (var (at, out_) in new[] { (V(60, Stores + 3.4f, 17), Vector3.Back), (V(62, -24, 34), Vector3.Left), (V(42, -24.4f, 43), Vector3.Right), (V(42, Chart + 3.2f, 27.6f), Vector3.Right), (V(58, -26, 50), Vector3.Forward), (V(46, -26, 50), Vector3.Forward) }) _m.Sconce(at, out_, 8.5f, 1.4f);
        Pennant(V(56, -14, 49.95f), Pi, 1.8f, 7f, Coral);
        Pennant(V(47.4f, -14, 49.95f), Pi, 1.8f, 7f, Sea);
        Jug(V(60.6f, Stores, 18.2f), true);
        Jug(V(47.2f, Chart, 21.8f));
        _m.Close();
    }

    /// <summary>Three boards with a knothole each. Only from the height of the bunk do they lie in one line.</summary>
    private void BlindPilotsBunk()
    {
        const float low = -28f, z = 42.6f;
        _m.Open("Bunk");
        _m.Shell(33, 41, low, -23.4f, 37, 47, Lime, new Hole[] { new('E', 40, 3, low, 4) });
        _m.Frame(V(41, low, 40), -Pi / 2f);
        // Boards from wall to wall south of the door.
        _m.Box(33, 39.2f, low, -23.4f, 41, 41.2f, Surface.PlanksX, Mason.Oak, "Walls", "NS");
        void Board(float x, float hole)
        {
            const float half = .19f;
            foreach (var (y0, y1, z0, z1) in new[] { (low, hole - half, 41.2f, 47f), (hole + half, -23.4f, 41.2f, 47f), (hole - half, hole + half, 41.2f, z - half), (hole - half, hole + half, z + half, 47f) })
                _m.Box(x - .07f, x + .07f, y0, y1, z0, z1, Surface.PlanksZ, Mason.Oak * .9f, "Walls", "EWTBNS");
            for (int i = 0; i < 10; i++) Paint.Shaft(V(x + .08f, hole + Sin(i * Tau / 10f) * .27f, z + Cos(i * Tau / 10f) * .27f), V(x + .08f, hole + Sin((i + 1) * Tau / 10f) * .27f, z + Cos((i + 1) * Tau / 10f) * .27f), .02f, .02f, Foam, 4);
        }
        Board(38.4f, low + 1.22f);
        Board(36.9f, low + 1.36f);
        Board(35.4f, low + 1.5f);
        var feather = Quill("BunkFeather", V(33.7f, low + 1.6f, z), Pi / 2f, true, Did("bunk"));
        // The bunk stands along the wall, where one lies and looks out.
        Paint.Block(V(39.9f, low, 45.6f), V(1.9f, .5f, 2.4f), Mason.Oak, rough: .008f);
        Paint.Block(V(39.9f, low + .5f, 45.6f), V(1.8f, .2f, 2.3f), Foam * .9f, rough: .03f);
        Paint.Block(V(39.9f, low + .62f, 46.4f), V(1.2f, .24f, .5f), Coral, rough: .04f);
        _m.Solid(V(39.9f, low, 45.6f), V(1.9f, .7f, 2.4f));
        _m.Put(new Sight { Name = "BunkSight", Words = BunkWords, Near = 1.5f }, V(39.9f, low + .4f, 44f));
        var coffer = _m.Put(new Coffer { Name = "BunkCoffer", Id = "coffer_lighthouse_bunk", Holds = new[] { "honey:2" } }, V(34.6f, low, Did("bunk") ? 38.1f : 36.6f), 0);
        feather.Struck += () =>
        {
            Mark("bunk");
            Music.Sting("solved");
            Sfx.Play("stone_slide", coffer.GlobalPosition);
            CreateTween().TweenProperty(coffer, "position:z", 38.1f, 1.2f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        };
        Picture(V(36.9f, low + 2.7f, 40.96f), Pi, 1.1f, .8f, p =>
        {
            Paint.Quad(p(-1f, -.7f, .008f), p(1f, -.7f, .008f), p(1f, .7f, .008f), p(-1f, .7f, .008f), Foam);
            for (int i = 0; i < 4; i++) for (int k = 0; k < 6; k++) Stroke(p, -.9f + k * .3f, -.5f + i * .22f + .05f * (k % 2), -.6f + k * .3f, -.5f + i * .22f + .05f * ((k + 1) % 2), .03f, .012f, Sea);
            Paint.Tri(p(.62f, .3f, .014f), p(.92f, .3f, .014f), p(.77f, .56f, .014f), Coral);
            Disc(p, -.6f, .4f, .16f, .014f, Gold);
        });
        _m.Put(new Sight { Name = "ChartSight", Words = SeaChartWords, Near = 1.8f }, V(36.9f, low + .3f, 39.8f));
        _m.Sconce(V(33, low + 3f, 39), Vector3.Right, 6f, 1.2f);
        _m.Sconce(V(41, low + 3.4f, 43), Vector3.Left, 5f, 1f);
        _m.Put(new ArrowRack { Fills = 30 }, V(40.2f, low, 37.9f));
        _m.Close();
    }

    /// <summary>A Shrike has made its home under the roof. There is a shed to duck into.</summary>
    private void NetLoft()
    {
        _m.Open("NetLoft");
        _m.Shell(16, 41, Chart, -18, 17, 35, Lime, new Hole[] { new('E', 24, 3, Chart, 4), new('N', 18.5f, 3, Chart, 4) }, floor: Surface.PlanksX, floorTint: Mason.Oak * 1.2f);
        _m.Frame(V(41, Chart, 24), -Pi / 2f);
        _m.Frame(V(18.5f, Chart, 17), 0, sign: Gold);
        var door = Door("NetDoor", V(18.5f, Chart, 16.5f), false, Did("shrike"));
        // It only comes when somebody steps under its roof. Otherwise it would hear the hero through the wall of the gallery.
        var room = _m.Room;
        Hawk bird = null;
        VaultKit.Trigger(room, new BoxShape3D { Size = V(24, 8, 17) }, V(28.5f, Chart + 4f, 26)).BodyEntered += _ =>
        {
            if (bird != null || Did("shrike")) return;
            bird = (Hawk)Foe.Make("shrike");
            (bird.Name, bird.High, bird.Wide, bird.Cage) = ("LoftShrike", 6.2f, 4.6f, new Vector2(7f, 3.6f));
            bird.Fell += _ =>
            {
                Mark("shrike");
                door.Open();
                Music.Sting("solved");
            };
            bird.Position = V(28.5f, Chart + .1f, 26);
            Callable.From(() => room.AddChild(bird)).CallDeferred();
        };
        // The shed for the nets: a roof on four posts.
        var shed = V(28.5f, Chart, 26);
        foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) { Paint.Block(shed + V(s * 2f, 0, e * 1.6f), V(.22f, 2.3f, .22f), Mason.Oak, rough: .006f); _m.Solid(shed + V(s * 2f, 0, e * 1.6f), V(.24f, 2.3f, .24f)); }
        _m.Box(shed.X - 2.4f, shed.X + 2.4f, Chart + 2.3f, Chart + 2.55f, shed.Z - 2f, shed.Z + 2f, Surface.PlanksX, Mason.Oak * .9f, "Walls", "NSEWTB");
        // Nets hang from the roof in long bights, corks and glass floats in them.
        // Each hangs by short ends from a rope along the ceiling, and the rope from every beam it passes.
        const float head = -18.62f;
        void Head(float z, float x0, float x1)
        {
            Paint.Shaft(V(x0, head, z), V(x1, head, z), .03f, .03f, Mason.Rope, 5);
            for (int i = 0; i < 6; i++)
            {
                float x = 18f + i * 4.2f;
                if (x < x0 - .1f || x > x1 + .1f) continue;
                Vector3 l = V(x - .2f, head, z), r = V(x + .2f, head, z);
                foreach (var (p, q) in new[] { (l, l + Up(.6f)), (l + Up(.6f), r + Up(.6f)), (r + Up(.6f), r) }) Paint.Shaft(p, q, .028f, .028f, Mason.Rope, 5);
            }
            foreach (var (x, wall) in new[] { (x0, 16f), (x1, 41f) }) if (Abs(x - wall) < .1f) Paint.Shaft(V(x, head, z), V(x + (wall < 20f ? .12f : -.12f), head, z), .09f, .05f, Mason.Iron, 8);
        }
        void Net(Vector3 a, Vector3 b, float drop)
        {
            const int nx = 9, ny = 5;
            Vector3 N(int i, int j) => a.Lerp(b, i / (float)nx) - Up(drop * j / ny + 1.1f * Sin(Pi * i / nx) * (.3f + j / (float)ny)) + V(0, 0, .1f * Sin(i * 1.7f + j));
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++) { Paint.Shaft(N(i, j), N(i + 1, j + 1), .018f, .018f, Mason.Rope, 3); Paint.Shaft(N(i + 1, j), N(i, j + 1), .018f, .018f, Mason.Rope, 3); }
            for (int i = 0; i <= nx; i++) { var knot = N(i, 0); Paint.Shaft(knot, V(knot.X, head, a.Z), .018f, .018f, Mason.Rope, 3); }
            for (int i = 1; i < nx; i += 2) Paint.Boulder(N(i, ny), .16f, i % 4 == 1 ? Sea * 1.6f : Cork, 1f, 0f, 3, 8, true);
        }
        Head(33.8f, 16, 41);
        Head(18, 22.2f, 39);
        Net(V(17, -19, 33.8f), V(29, -19, 33.8f), 4.4f);
        Net(V(29.6f, -19, 33.8f), V(40.4f, -19, 33.8f), 4.4f);
        Net(V(24, -19, 18), V(38, -19, 18), 4f);
        for (int i = 0; i < 6; i++) Paint.Beam(V(18f + i * 4.2f, -18.3f, 17), V(18f + i * 4.2f, -18.3f, 35), .34f, .46f, Tar);
        foreach (var (x, z, k) in new[] { (17.2f, 33.8f, 1f), (18.3f, 34.1f, .9f), (17.1f, 32.6f, .8f), (39.8f, 34f, 1f), (39.9f, 18.2f, 1f) }) Barrel(V(x, Chart, z), k);
        Coil(V(37.4f, Chart, 19), .7f);
        Coil(V(22.2f, Chart, 33.2f), .6f);
        _m.Put(new ArrowRack { Fills = 30 }, V(39.6f, Chart, 21));
        _m.Put(new ArrowRack { Fills = 30 }, V(17.2f, Chart, 27));
        foreach (var (at, out_) in new[] { (V(41, Chart + 4f, 29), Vector3.Left), (V(16, Chart + 4f, 23), Vector3.Right), (V(16, Chart + 4f, 31), Vector3.Right), (V(26, Chart + 4f, 35), Vector3.Forward), (V(34, Chart + 4f, 17), Vector3.Back) }) _m.Sconce(at, out_, 9f, 1.5f);
        _m.Window(V(24, -24.6f, 34.98f), Pi, 2f, 4.6f);
        _m.Window(V(34, -24.6f, 34.98f), Pi, 2f, 4.6f);
        _m.Shine(V(29, -19.4f, 34), V(28, Chart, 24), 40f, 5f, new Color(.8f, .95f, 1f), 1.8f);
        Jug(V(40, Chart, 27), true);
        Jug(V(17, Chart, 18.2f));
        Rest("LoftRest", V(39, Chart, 24), Pi / 2f, V(3.4f, 3, 4));
        _m.Close();

        _m.Open("NetWalk");
        _m.Shell(16, 21, Chart, -27.5f, 6.5f, 16, Lime, new Hole[] { new('S', 18.5f, 3, Chart, 4), new('W', 9, 3, Chart, 4) });
        _m.Sconce(V(21, Chart + 3f, 11), Vector3.Left, 6.5f, 1.2f);
        Coil(V(20, Chart, 7.6f));
        Jug(V(20.2f, Chart, 15));
        _m.Close();
    }
}
