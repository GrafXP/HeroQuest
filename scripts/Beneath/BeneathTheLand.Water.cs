using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Forge;
using HeroQuest.Mill;
using HeroQuest.Monastery;
using HeroQuest.Player;
using HeroQuest.Weights;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Beneath;

// The water: 04 Drowned stair, 05 The passenger, 06 Flood organ, 07 Cold spout, 20 Dry note.
public partial class BeneathTheLand
{
    // [texts]
    private const string StairWords = "The stair goes down into the water, and on the other side of the wall another one comes up. The wall ends somewhere below the surface.";
    private const string PassengerWords = "Two decks on one rope, and a slate between them that counts. The basket carries two for the stone. Somebody who weighs as much as you do would have to ride with it.";
    private const string OrganWords = "Every pipe is made for water, and every one is dry. Behind them, between the bars, a tarred line runs down from the weir. On this side it wears iron.";
    private const string NoteWords = "Five pipes, and one of them has a stopper in its mouth. It would sound if water ran down on either side of it.";
    private const string SpoutWords = "Three paddle wheels on one shaft, each with a ring in it. A brake holds them. A stop of stone waits where all three rings would stand in one line.";
    // [/texts]

    /// <summary>04: the wall between the two halves reaches below the water. A step on the drain takes the water away.</summary>
    private void DrownedStair()
    {
        _m.Open("DrownedStair");
        const float bed = -5f;
        _m.Shell(-37, -21, bed, 7.4f, -8, 8, Stone, new Hole[] { new('E', 0, 3, 0, 4), new('W', 0, 3, 0, 4) }, floor: Surface.Stone, floorTint: Dusk * 1.3f, level: 0f);
        _m.Frame(V(-21, 0, 0), -Pi / 2f);
        _m.Frame(V(-37, 0, 0), Pi / 2f, sign: Cold.SrgbToLinear());
        _m.Ledge(-25, -21, -8, 8, bed, 0f, tint: Flag);
        _m.Ledge(-37, -33, -8, 8, bed, 0f, tint: Flag);
        // Down on this side, and up on the other one.
        _m.Ledge(-27.6f, -24.9f, 5, 8, bed, 0f, tint: Flag);
        _m.Stair(V(-26.3f, bed, -3f), V(-26.3f, 0, 5f), 2.6f, tint: Rough);
        _m.Ledge(-33.1f, -30.4f, -8, -5, bed, 0f, tint: Flag);
        _m.Stair(V(-31.7f, bed, 3f), V(-31.7f, 0, -5f), 2.6f, tint: Rough);
        // The wall hangs from the roof and ends below the water.
        _m.Box(-29.5f, -28.5f, bed + 2.7f, 7.4f, -8, 8, Surface.Stone, Rough, "Walls", "EWB");
        for (int i = 0; i < 8; i++) Paint.Block(V(-29f, bed + 2.5f, -7f + i * 2f), V(1.24f, .5f, 1.96f), Dressed * Paint.Range(.6f, .85f), rough: .02f);
        bool pinned = Did("wheel");
        var pool = _m.Put(new Basin { Name = "StairWater", X0 = -33f, X1 = -25f, Z0 = -8, Z1 = 8, Bed = bed, Level = pinned ? bed : -.5f, Speed = 1.7f }, Vector3.Zero);
        var near = Wet("DrainNear", V(-23f, 0, -5f), Cold, 2);
        var far = Wet("DrainFar", V(-35f, 0, 5f), Cold, 2);
        Line(near, Cold, V(-24.3f, 0, -5), V(-24.96f, 0, -5));
        Line(far, Cold, V(-33.7f, 0, 5), V(-33.04f, 0, 5));
        bool told = false;
        _watch += () =>
        {
            bool dry = near.Pressed || far.Pressed || Did("wheel");
            float want = dry ? bed : -.5f;
            if (IsEqualApprox(pool.Want, want)) return;
            pool.Go(want);
            Sfx.Play(dry ? "water_fall" : "water_rise", V(-29, -1, 0), 0f, 1f);
            if (!dry && !told && Hero(this) is { } hero && hero.GlobalPosition.X < -33f) { told = true; Overlay.Whisper("Behind you the water comes back. It only stayed away as long as you were standing over there."); }
        };
        _m.Put(new Cargo { Name = "PassengerStone", Kind = Load.Stone }, V(-30.6f, bed + .02f, 5.6f));
        if (!pinned) _m.Put(new Sight { Name = "StairSight", Words = StairWords, Near = 2f }, V(-24.4f, .3f, 1.6f));
        for (int i = 0; i < 14; i++) Paint.Boulder(V(Paint.Range(-32.6f, -25.6f), bed, Paint.Range(-7.6f, 7.6f)), Paint.Range(.12f, .34f), Moss * Paint.Range(.6f, 1f), .6f, 0f, 2, 7);
        foreach (float z in new[] { -7.9f, 7.9f }) for (int i = 0; i < 5; i++) Paint.Block(V(-31.8f + i * 1.4f, bed, z), V(1.2f, 4.6f, .1f), Moss * Paint.Range(.4f, .6f), rough: .02f);
        Stalactites(-36, -22, -7, 7, 7.4f, 20, 1.6f);
        Drips(V(-29, 7, 0), 4f, 12, 7f);
        Glimmers((V(-21, 3.4f, 5), Vector3.Left), (V(-21, 3.4f, -5.6f), Vector3.Left), (V(-37, 3.4f, -5), Vector3.Right), (V(-37, 3.4f, 5.6f), Vector3.Right));
        Glimmer(V(-29f, -1.4f, -8), Vector3.Back, Cold, 8f, 1.3f);
        Glimmer(V(-29f, -1.4f, 8), Vector3.Forward, Cold, 8f, 1.3f);
        Jug(V(-22, 0, 7), true);
        Jug(V(-36, 0, -7));
        Rest("StairRest", V(-22.4f, 0, 0), Pi / 2f, V(3, 3, 5));
        Rest("StairFar", V(-35.6f, 0, 0), Pi / 2f, V(3, 3, 5));
        _m.Close();
    }

    /// <summary>05: a stone of two and a step of three go down, and the hero goes up.</summary>
    private void ThePassenger()
    {
        _m.Open("ThePassenger");
        const float x0 = -54, x1 = -38, deep = -7.4f;
        var pit = new Pit(-48.42f, -45.58f, 2.08f, 4.92f);
        _m.Shell(x0, x1, 0, 14, -8, 8, Stone, new Hole[] { new('E', 0, 3, 0, 4), new('N', -47, 3, Loft, 4) }, ground: false);
        _m.Slab(x0 - .5f, x1 + .5f, -8.5f, 8.5f, 0, 1f, Surface.Flags, Flag, pit);
        _m.Shell(pit.X0, pit.X1, deep, -1f, pit.Z0, pit.Z1, Rough, Array.Empty<Hole>(), Surface.Stone, floor: Surface.Stone, roof: false);
        _m.Frame(V(x1, 0, 0), -Pi / 2f);
        _m.Frame(V(-47, Loft, -8), 0, sign: Cold.SrgbToLinear());
        // The gallery, where the other deck arrives.
        _m.Ledge(x0, -43.4f, -8, -4.1f, Loft - .5f, Loft, Surface.PlanksX, Mason.Oak, rim: false);
        for (int i = 0; i < 4; i++) Paint.Beam(V(-53.4f + i * 3.2f, Loft - .6f, -4.2f), V(-53.4f + i * 3.2f, Loft - 2.6f, -7.9f), .3f, .34f, Tar);
        bool done = Did("wheel");
        var decks = _m.Put(new TwinDecks
        {
            Name = "Decks", BasketAt = V(-47, 0, 3.5f), DeckAt = V(-47, .12f, -2.7f), Travel = Loft - .12f, Wheel = 12.6f, Pinned = done,
            BasketMesh = _m.Loose(() =>
            {
                Paint.Block(Vector3.Down * .2f, V(2.36f, .19f, 2.36f), Paint("33364a"), rough: .006f);
                for (int i = 0; i < 4; i++) { var c = Radial(Pi / 4f + i * Pi / 2f) * 1.6f; Paint.Shaft(c, Up(2.2f), .04f, .04f, Mason.Rope, 6); }
                foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 2; k++) Paint.Beam(V(s * 1.14f, .1f + k * .16f, -1.14f), V(s * 1.14f, .1f + k * .16f, 1.14f), .09f, .1f, Mason.Pine * Paint.Range(.7f, .9f));
            }),
            DeckMesh = _m.Loose(() =>
            {
                Paint.Block(Vector3.Down * .2f, V(2.36f, .19f, 2.36f), Mason.Oak * .8f, rough: .006f);
                for (int i = 0; i < 6; i++) Paint.Block(V(-1f + i * .4f, -.02f, 0), V(.37f, .03f, 2.3f), Mason.Pine * Paint.Range(.7f, .95f), rough: .004f);
                for (int i = 0; i < 4; i++) { var c = Radial(Pi / 4f + i * Pi / 2f) * 1.6f; Paint.Shaft(c, Up(2.2f), .04f, .04f, Mason.Rope, 6); }
            }),
            WheelMesh = _m.Loose(() =>
            {
                Paint.Shaft(V(-.2f, 0, 0), V(.2f, 0, 0), 3.1f, 3.1f, Mason.Oak * .6f, 28);
                Paint.Shaft(V(-.26f, 0, 0), V(-.14f, 0, 0), 3.25f, 3.25f, Bronze * .8f, 28);
                Paint.Shaft(V(.14f, 0, 0), V(.26f, 0, 0), 3.25f, 3.25f, Bronze * .8f, 28);
                for (int i = 0; i < 6; i++) { float a = i * Tau / 6f; Paint.Shaft(V(.3f, 0, 0), V(.3f, Cos(a) * 3f, Sin(a) * 3f), .12f, .1f, Gold * .8f, 6); Paint.Shaft(V(-.3f, 0, 0), V(-.3f, Cos(a) * 3f, Sin(a) * 3f), .12f, .1f, Gold * .8f, 6); }
            }),
        }, Vector3.Zero);
        // The slate that counts, behind the studs.
        Paint.Block(V(-49.18f, 0, .4f), V(.16f, 2.5f, 1.3f), Mason.Slate * .7f, rough: .01f);
        _m.Solid(V(-49.18f, 0, .4f), V(.16f, 2.4f, 1.3f));
        Paint.Block(V(-49.18f, 2.46f, .4f), V(.3f, .16f, 1.5f), Bronze, rough: .004f);
        // The water wheel that drives them, and the vane that stops it.
        var wheel = _m.Put(new MillWheel { Name = "PassengerWheel", R = 3.4f, Wide = 1.8f, Want = done ? 0f : .16f }, V(-51.6f, 9.4f, 6.4f), 0f);
        var ladder = _m.Put(new RopeLadder { Name = "LoftLadder", High = Loft, Down = done }, V(-42.6f, 0, -4.08f), 0f);
        _m.Box(-43.45f, -41.6f, 0f, Loft, -8, -4.1f, Surface.Stone, Rough, "Walls", "ESWT", Surface.Flags, Flag);
        var vane = _m.Put(new Vane { Name = "WheelVane", Stays = true, Turned = done, Size = 1.1f }, V(-44f, 9.6f, 7.7f), Pi);
        vane.Struck += () =>
        {
            decks.Pinned = true;
            wheel.Want = 0f;
            ladder.Drop();
            Solve("wheel");
            Overlay.Whisper("The wheel stops, and a pin falls into the rope. Now the deck stays up here, whoever stands on the other one.");
        };
        if (!done) _m.Put(new Sight { Name = "PassengerSight", Words = PassengerWords, Near = 2f }, V(-50.2f, .3f, .4f));
        _m.Put(new Rinse { Name = "PassengerBasin" }, V(-40f, 0, 6.4f));
        _m.Put(new ArrowRack { Fills = 30 }, V(-51f, Loft, -7.6f));
        Stalactites(-53, -39, -7, 7, 14, 14, 1.6f);
        Tendril(.28f, V(-54, 11, -3), V(-53.2f, 8f, -2), V(-53.6f, 4f, 0), V(-52.8f, .2f, 1.6f));
        Glimmers((V(-38, 3.4f, 5), Vector3.Left), (V(-54, 3.4f, -2), Vector3.Right), (V(-54, 3.4f, 6), Vector3.Right), (V(-38, 9.4f, -5), Vector3.Left), (V(-52, 9.6f, -8), Vector3.Back));
        Glimmer(V(-44f, 11.4f, 8f), Vector3.Forward, Cold, 7f, 1.6f);
        Jug(V(-39, 0, -7), true);
        Jug(V(-53, 0, 7));
        Jug(V(-53, Loft, -5.4f));
        Rest("PassengerRest", V(-40f, 0, 0), Pi / 2f, V(3, 3, 5));
        Rest("LoftRest", V(-47, Loft, -6.2f), 0, V(6, 3, 3));
        _m.Close();
    }

    /// <summary>06: a glide of nineteen metres, and a line that only an axe on its way home can reach.</summary>
    private void FloodOrgan()
    {
        _m.Open("FloodOrgan");
        const float x0 = -60, x1 = -38, z0 = -38, z1 = -9, bed = -9f, level = -6f, lip = -11.5f, front = -30.5f;
        _m.Shell(x0, x1, bed, 14, z0, z1, Stone, new Hole[] { new('S', -47, 3, Loft, 4), new('E', -33, 3, Balcony, 4), new('W', -33, 3, Balcony, 4) }, floor: Surface.Stone, floorTint: Dusk, level: Balcony);
        _m.Frame(V(-47, Loft, z1), Pi);
        _m.Frame(V(x1, Balcony, -33), -Pi / 2f, sign: Cold.SrgbToLinear());
        _m.Frame(V(x0, Balcony, -33), Pi / 2f);
        _m.Ledge(-52, -42, lip, z1, bed, Loft, tint: Flag, rim: true);
        _m.Ledge(x0, x1, z0, front, bed, Balcony, tint: Flag, rim: false);
        _m.Put(new Basin { Name = "OrganWater", X0 = x0, X1 = x1, Z0 = front, Z1 = z1, Bed = bed, Level = level }, Vector3.Zero);
        // Whoever falls short swims back to a dry ladder. Halfway up it has a shelf.
        _m.Ledge(-52, -42, lip - 1.7f, lip, bed, 0f, tint: Flag);
        _m.Holds(V(-50f, level - 1.2f, lip - 1.7f), Vector3.Forward, 2.2f, 7.1f);
        _m.Holds(V(-47.6f, 0, lip), Vector3.Forward, 2.2f, Loft - .1f);
        bool done = Did("organ");
        // The organ: pipes along the balcony, behind bars that let a blade pass.
        const float fence = -34.9f;
        Bars(V(-49.8f, Balcony, fence), 15.6f, 3.2f, false);
        Paint.Block(V(-49.8f, Balcony + 3.2f, fence), V(16f, .5f, .6f), Bronze * .8f, rough: .008f);
        foreach (float x in new[] { -57.75f, -41.85f }) { Paint.Block(V(x, Balcony, fence), V(.5f, 9f, .6f), Dressed * .8f, rough: .014f); _m.Solid(V(x, Balcony, fence), V(.5f, 9f, .6f)); }
        foreach (float x in new[] { -58.9f, -39.95f }) { Paint.Block(V(x, Balcony, fence), V(2.2f, 1.1f, .5f), Dressed * .6f, rough: .014f); Bars(V(x, Balcony + 1.1f, fence), 2.2f, 2.6f, false); _m.Solid(V(x, Balcony, fence), V(2.2f, 1.1f, .5f)); }
        for (int i = 0; i < 9; i++)
        {
            float x = -55f + i * 1.5f, h = 6.4f + 3f * Sin(i * Pi / 8f) + (i % 2) * .7f;
            var col = (i % 2 == 0 ? Paint("4f7480") : Paint("5d8a8f")) * Paint.Range(.85f, 1.05f);
            Paint.Shaft(V(x, Balcony + 1.2f, -35.7f), V(x, Balcony + h, -35.7f), .4f, .44f, col, 14);
            Paint.Shaft(V(x, Balcony, -35.7f), V(x, Balcony + 1.2f, -35.7f), .12f, .4f, Bronze * .8f, 14);
            Paint.Quad(V(x - .2f, Balcony + 1.5f, -35.27f), V(x + .2f, Balcony + 1.5f, -35.27f), V(x + .16f, Balcony + 1.9f, -35.27f), V(x - .16f, Balcony + 1.9f, -35.27f), Night);
            Paint.Ring3(V(x, Balcony + h, -35.7f), Vector3.Up, .46f, .06f, Bronze, 16);
        }
        // The soundboard, where an axe finds a hold.
        for (int i = 0; i < 5; i++) Paint.Block(V(-59.66f + i * .6f, Balcony, -37.92f), V(.7f, 4.6f, .14f), Mason.Pine * Paint.Range(.75f, 1f), rough: .008f);
        Paint.Ring3(V(-58.8f, Balcony + 1.7f, -37.82f), Vector3.Back, .55f, .05f, Mason.Red, 20);
        var tie = _m.Put(new Lashing { Name = "OrganTie", Sleeved = true, High = 9f, Cut = done }, V(-52.75f, Balcony, -35.8f), 0f);
        foreach (var (p, col) in new[] { (V(-58.8f, Balcony, -32.4f), Hot), (V(-46.1f, Balcony, -33.6f), Cold) }) { Paint.Ring(p + Up(.015f), .7f, .1f, Bronze, 24); Paint.Ring(p + Up(.015f), .3f, .3f, col.SrgbToLinear(), 16); }
        var gate = Door("OrganGate", V(x1 + .5f, Balcony, -33), true, done);
        var falls = Enumerable.Range(0, 3).Select(i => _m.Put(new MeshInstance3D { Mesh = new BoxMesh { Size = V(1.6f, 15f, .12f), Material = FallingWater }, Visible = done, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V(-59.8f, 1.4f, -26f + i * 5f), Pi / 2f)).ToArray();
        for (int i = 0; i < 3; i++) { Paint.Block(V(-59.7f, 8.9f, -26f + i * 5f), V(.8f, .5f, 2.2f), Dressed * .8f, rough: .014f); Paint.Ring3(V(-59.5f, 9.3f, -26f + i * 5f), Vector3.Right, .8f, .12f, Bronze * .8f, 18); }
        tie.Parted += () =>
        {
            Solve("organ", gate);
            Sfx.Play("flood_organ", V(-49, 2, -35), 4f);
            Rumble(this, .15f, 60f);
            foreach (var fall in falls) fall.Visible = true;
            Overlay.Whisper("The weir comes up. Water runs through the pipes, and the whole wall draws a breath and sings.");
        };
        if (!done) _m.Put(new Sight { Name = "OrganSight", Words = OrganWords, Near = 2.2f }, V(-52f, Balcony + .3f, -33.4f));
        Stalactites(-59, -39, -29, -13, 14, 30, 3f);
        Glimmers((V(-38, 9.6f, -14), Vector3.Left), (V(-60, 9.6f, -14), Vector3.Right), (V(-38, 1.6f, -27), Vector3.Left), (V(-60, 1.4f, -30.8f), Vector3.Right), (V(-38, 1.6f, -36.6f), Vector3.Left));
        Glimmer(V(-46, -4.6f, -11.5f), Vector3.Forward, Cold, 9f, 1.3f);
        Glimmer(V(-49, 5.4f, -38), Vector3.Back, Cold, 12f, 2f);
        _m.Shine(V(-49, 13.6f, -24), V(-49, -2, -34), 26f, 7f, new Color("bfe6f2"), 2.2f);
        Jug(V(-59, Balcony, -31.4f), true);
        Jug(V(-39, Balcony, -31.4f));
        Rest("OrganRest", V(-47, Loft, -10f), 0, V(5, 3, 2));
        Rest("BalconyRest", V(-46, Balcony, -32), 0, V(16, 3, 2.6f));
        _m.Close();
    }

    private static StandardMaterial3D FallingWater => _falling ??= new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.6f, .86f, .95f, .55f), Roughness = .1f, EmissionEnabled = true, Emission = new Color("4f9fb5"), EmissionEnergyMultiplier = .5f };
    private static StandardMaterial3D _falling;

    /// <summary>20: a pipe that only sounds between two wet ones.</summary>
    private void DryNote()
    {
        _m.Open("DryNote");
        _m.Shell(-69, -61, Balcony, 4.4f, -38, -28, Rough, new Hole[] { new('E', -33, 3, Balcony, 4) }, Surface.Stone, floorTint: Dusk * 1.5f);
        bool done = Did("note");
        // Five pipes on the north wall. The fourth one is stopped.
        const int stopped = 3;
        for (int i = 0; i < 5; i++)
        {
            float x = -67.6f + i * 1.3f;
            Paint.Shaft(V(x, Balcony, -37.3f), V(x, Balcony + 1f, -37.3f), .12f, .38f, Bronze * .8f, 12);
            Paint.Shaft(V(x, Balcony + 1f, -37.3f), V(x, Balcony + 3.4f + .5f * Sin(i * 1.4f), -37.3f), .38f, .4f, Paint("5d8a8f") * Paint.Range(.8f, 1f), 14);
            Paint.Quad(V(x - .18f, Balcony + 1.3f, -36.92f), V(x + .18f, Balcony + 1.3f, -36.92f), V(x + .14f, Balcony + 1.7f, -36.92f), V(x - .14f, Balcony + 1.7f, -36.92f), i == stopped ? Mason.Red : Night);
            if (i == stopped) Paint.Shaft(V(x, Balcony + 1.5f, -36.95f), V(x, Balcony + 1.5f, -36.6f), .16f, .12f, Mason.Oak, 10);
        }
        // A spout with two arms, two pipes apart. A handle moves it along.
        int place = done ? stopped : 1;
        float PipeX(int i) => -67.6f + i * 1.3f;
        var spout = _m.Put(new Node3D { Name = "TwinSpout" }, V(PipeX(place), 3.2f, -36.6f));
        spout.AddChild(new MeshInstance3D { Mesh = _m.Loose(() =>
        {
            Paint.Shaft(V(-1.3f, 0, 0), V(1.3f, 0, 0), .14f, .14f, Bronze, 10);
            foreach (int s in new[] { -1, 1 }) { Paint.Shaft(V(s * 1.3f, 0, 0), V(s * 1.3f, -.4f, 0), .15f, .2f, Bronze, 10); Paint.Ring3(V(s * 1.3f, -.4f, 0), Vector3.Up, .2f, .04f, Gold, 12); }
            Paint.Shaft(Vector3.Zero, V(0, .9f, 0), .1f, .1f, Mason.Iron, 8);
        }) });
        foreach (int s in new[] { -1, 1 }) spout.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .09f, BottomRadius = .14f, Height = 4.6f, RadialSegments = 8, Material = FallingWater }, Position = V(s * 1.3f, -2.7f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        Paint.Beam(V(-69, 4.1f, -36.6f), V(-61, 4.1f, -36.6f), .24f, .24f, Mason.Iron);
        var ferry = _m.Put(new Node3D { Name = "LittleFerry" }, V(-62.6f, Balcony, done ? -31.6f : -36.4f));
        ferry.AddChild(new MeshInstance3D { Mesh = _m.Loose(() =>
        {
            // A ferry as long as an arm, with a seat for one.
            for (int i = 0; i < 6; i++) { float t = i / 5f, w = .42f * Sin(Pi * (.18f + .64f * t)); Paint.Block(V(0, .1f + .05f * Abs(t - .5f), -.8f + t * 1.6f), V(w * 2f, .2f, .3f), Mason.Pine * Paint.Range(.7f, .95f), rough: .01f); }
            Paint.Shaft(V(0, .2f, .3f), V(0, 1.1f, .3f), .03f, .02f, Mason.Oak, 6);
            Paint.Block(V(0, .3f, -.3f), V(.5f, .06f, .2f), Mason.Red, rough: .004f);
        }) });
        ferry.Visible = done;
        void Serve() => PutLate("DryNote", new Coffer { Name = "NoteCoffer", Id = Prefix + "coffer_note", Holds = new[] { "bread:2", "honey" }, Arrows = 20 }, V(-62.6f, Balcony, -30.4f), Pi);
        if (done) Serve();
        Crank("SpoutCrank", V(-65, Balcony, -31.4f), Lang.Key("Turn the spout"), () =>
        {
            if (Did("note")) return;
            place = place % 3 + 1;
            Sfx.Play("water_rise", V(PipeX(place), 0, -36.6f), -8f, 1.5f);
            spout.CreateTween().TweenProperty(spout, "position:x", PipeX(place), .6f).SetTrans(Tween.TransitionType.Sine);
            if (place != stopped) { Sfx.Play("pipe_note", V(PipeX(place), 0, -37), -4f, .84f + .08f * place); return; }
            Mark("note");
            Music.Sting("treasure");
            Sfx.Play("pipe_note", V(PipeX(place), 0, -37), 3f, 1.26f);
            Overlay.Whisper("The stopped pipe gives its note, thin and clean. Below it a flap opens, and a very small ferry comes out, with somebody's bread.");
            ferry.Visible = true;
            ferry.CreateTween().TweenProperty(ferry, "position:z", -31.6f, 2.4f).SetTrans(Tween.TransitionType.Sine);
            Serve();
        }).When = () => !Did("note");
        if (!done) _m.Put(new Sight { Name = "NoteSight", Words = NoteWords, Near = 1.9f }, V(-66.6f, Balcony + .3f, -34.6f));
        Glimmer(V(-69, 1.4f, -31), Vector3.Right, Cold);
        Glimmer(V(-61, 1.6f, -36), Vector3.Left);
        Stalactites(-68, -62, -36, -29, 4.4f, 12, 1f);
        Jug(V(-68, Balcony, -29), true);
        Rest("NoteRest", V(-62.6f, Balcony, -33), Pi / 2f, V(3, 3, 3));
        _m.Close();
    }

    /// <summary>Puts something into a room that has long been closed.</summary>
    private void PutLate(string room, Node3D node, Vector3 at, float yaw)
    {
        (node.Position, node.Rotation) = (at, new Vector3(0, yaw, 0));
        GetNode(room).AddChild(node);
    }

    /// <summary>07: three wheels that stand in line as long as somebody keeps their brake off.</summary>
    private void ColdSpout()
    {
        _m.Open("ColdSpout");
        _m.Shell(-37, -21, Balcony, 8.4f, -38, -21, Stone, new Hole[] { new('W', -33, 3, Balcony, 4), new('E', -24, 3, 0, 4) }, floorTint: Flag, level: Balcony);
        _m.Frame(V(-37, Balcony, -33), Pi / 2f);
        _m.Frame(V(-21, 0, -24), -Pi / 2f, sign: Cold.SrgbToLinear());
        _m.Ledge(-23, -21, -26, -22, Balcony, 0f, tint: Flag);
        _m.Stair(V(-26.2f, Balcony, -24), V(-23f, 0, -24), 3.6f, tint: Rough);
        bool done = Did("cold");
        const float line = -30.4f, high = Balcony + 1.5f;
        var step = Wet("BrakeStep", V(-24.6f, Balcony, -34.4f), Cold, 4);
        var wheels = _m.Put(new StopWheels
        {
            Name = "StopWheels", Loose = () => step.Pressed, Locked = done, R = 2.6f, Gap = 2.9f,
            WheelMesh = _m.Loose(() =>
            {
                Paint.Ring3(Vector3.Zero, Vector3.Back, 1.5f, .09f, Mason.Iron * 1.2f, 24);
                Paint.Shaft(V(0, 0, -.34f), V(0, 0, .34f), .32f, .32f, Bronze, 14);
                for (int i = 0; i < 7; i++) { float a = Pi * 1.5f + (i + 1) * Tau / 8f; var d = V(Cos(a), Sin(a), 0); Paint.Beam(d * .25f, d * 2.3f, .12f, .1f, Mason.Oak * .8f, Vector3.Back); Paint.Block(d * 2.1f - Up(.3f), V(.12f, .6f, .9f), Mason.Pine * Paint.Range(.6f, .8f), 0f); }
                foreach (int s in new[] { -1, 1 }) Paint.Beam(V(s * .1f, -.2f, 0), V(s * .5f, -1.6f, 0), .1f, .1f, Mason.Iron, Vector3.Back);
            }),
        }, V(line, high + 2.6f, -29.6f));
        Paint.Shaft(V(line, high + 2.6f, -38), V(line, high + 2.6f, -28.4f), .16f, .16f, Mason.Iron * 1.3f, 10);
        foreach (float z in new[] { -28.2f, -37.4f }) { foreach (int s in new[] { -1, 1 }) Paint.Beam(V(line + s * 1.7f, 8.4f, z), V(line, high + 2.6f, z), .3f, .3f, Tar); }
        Paint.Block(V(line + 1.6f, Balcony, -36.9f), V(.7f, 2.4f, 1f), Dressed * .8f, rough: .02f);
        _m.Solid(V(line + 1.6f, Balcony, -36.9f), V(.7f, 2.4f, 1f));
        Mark_(V(line, Balcony, -24.9f), Vector3.Forward);
        Line(step, Cold, V(-26, Balcony, -34.4f), V(-28.6f, Balcony, -34.4f), V(-28.6f, Balcony, -37.9f));
        var row = _m.Put(new RingRow { Name = "WheelRow", Rings = wheels.Rings, Done = done, When = () => wheels.InLine, Advice = Lang.Key("Three rings in one line, while the wheels lie against their stop. Something has to keep the brake off, and it cannot be you.") }, Vector3.Zero);
        if (done) foreach (var ring in wheels.Rings) ring.Keep();
        row.Pierced += () =>
        {
            wheels.Locked = true;
            Solve("cold");
            Sfx.Play("stone_lock", V(line, 1, -33), 2f, .8f);
            Overlay.Whisper("A ratchet falls in. In the hall behind the wall, salt cracks, and then cold water runs.");
            Filled(false);
        };
        _m.Put(new Sight { Name = "SpoutSight", Words = SpoutWords, Near = 2.2f }, V(-33.4f, Balcony + .3f, -26.4f));
        // The race that runs under the wheels, behind a low kerb.
        foreach (int s in new[] { -1, 1 }) Paint.Block(V(line + s * 1.5f, Balcony, -33.2f), V(.24f, .16f, 9.4f), Dressed * .8f, rough: .01f);
        _m.Put(new MeshInstance3D { Mesh = new BoxMesh { Size = V(2.7f, .02f, 9.4f), Material = Mirrorlike }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V(line, Balcony + .05f, -33.2f));
        Stalactites(-36, -22, -37, -22, 8.4f, 16, 1.4f);
        Glimmers((V(-37, 1.6f, -27), Vector3.Right), (V(-21, 1.4f, -30), Vector3.Left), (V(-34, 1.6f, -21), Vector3.Forward), (V(-26, 2.4f, -21), Vector3.Forward));
        Glimmer(V(-30.4f, 1.6f, -38), Vector3.Back, Cold, 11f, 1.8f);
        Jug(V(-36, Balcony, -22), true);
        Jug(V(-22, Balcony, -37));
        Rest("SpoutRest", V(-35.4f, Balcony, -33), -Pi / 2f, V(3, 3, 4));
        _m.Close();
    }
}
