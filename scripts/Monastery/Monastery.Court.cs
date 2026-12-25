using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Weights;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Monastery;

// 15 Practice cloister, 16 Court of the first warden, 17 Table set for five.
public partial class Monastery
{
    // [texts]
    private const string HandWords = "Five hands, pressed into the clay before it dried. None of them is larger than a child's.";
    private const string TableWords = "Set for five. Four plates are covered. The fifth has been waiting the longest.";
    private const string ModelWords = "A model in plaster: five figures around a hole. The sand on it has slipped, and the hole is deeper than the figures are high.";
    // [/texts]

    /// <summary>The middle of the warden's floor and how far it reaches.</summary>
    private static readonly Vector3 Middle = new(34, Loft, 27);
    private const float Ring = 12.5f;

    /// <summary>What the fight asks for, without a fight: a bowl falls on a plate, the vent blows, and a plunge from the glider hits the pad.</summary>
    private void PracticeCloister()
    {
        _m.Open("Practice");
        _m.Shell(14, 40, Loft, 44, -11, 11, Lime, new Hole[] { new('N', 17, 3, 34, 4), new('S', 34, 3, Loft, 4) }, ground: false);
        _m.Slab(13.5f, 40.5f, -11.5f, 11.5f, Loft, 1f, Surface.Flags, Pale, new Pit(19, 30, 7.2f, 10.8f));
        _m.Frame(V(17, 34, -11), 0);
        _m.Frame(V(34, Loft, 11), Pi, sign: Teal);
        _m.Gallery(14, 20.5f, -11, -7, 34, Surface.PlanksX, "SE");
        _m.Rail(V(14.2f, 34, -7.1f), V(20.4f, 34, -7.1f));
        _m.Stair(V(31, Loft, -9), V(20.5f, 34, -9), 2.8f, open: true, wood: true);
        foreach (float x in new[] { 15f, 20f }) _m.Pillar(x, -7.4f, Loft, 33.5f, .4f);

        // A stair down to the rafters of the refectory, behind a door that the pad opens.
        _m.Shell(14, 30, Rafters, Loft - 1f, 7.2f, 10.8f, Grey, new Hole[] { new('W', 8.7f, 3, Rafters, 4) }, Surface.Stone, roof: false);
        _m.Box(14, 19, Loft - 1.02f, Loft - 1f, 7.2f, 10.8f, Surface.Boards, Tar, "", "B");
        _m.Stair(V(16.4f, Rafters, 9), V(30, Loft, 9), 3.6f);
        _m.Frame(V(14, Rafters, 8.7f), Pi / 2f);
        foreach (var (a, b) in new[] { (V(19.1f, Loft, 7.1f), V(29.8f, Loft, 7.1f)), (V(18.9f, Loft, 7.2f), V(18.9f, Loft, 10.8f)) }) _m.Rail(a, b);
        _m.Sconce(V(20, 25.4f, 7.2f), Vector3.Back, 6f, 1.2f);
        var back = Door("PracticeBack", V(13.5f, Rafters, 8.7f), true, Did("pad"));

        var plate = _m.Put(new WeighPlate { Name = "BowlPlate", Needs = 5, Size = 2.8f }, V(23.4f, Loft, 2.2f));
        var air = _m.Put(new PulseVent { Name = "BowlVent", Radius = 2.4f, Height = 11f, Speed = 8f, Gather = 5f, Asleep = true }, V(23.4f, Loft, -3));
        plate.Moved += air.Set;
        _m.Put(new FallingBowl { Name = "Bowl", Plate = plate, High = 9.5f, Rope = 15.4f }, V(23.4f, Loft + .1f, 2.2f));
        _m.Line(Copper, .12f, 0f, V(23.4f, Loft + .06f, .6f), V(23.4f, Loft + .06f, -.8f));
        _m.Wheel(V(23.4f, 43.3f, 2.2f), Vector3.Back, .6f);
        var door = Door("CourtDoor", V(34, Loft, 11.5f), false, Did("pad"));
        var pad = _m.Put(new StrikePad { Name = "Pad", Flat = Did("pad") }, V(33.4f, Loft, -1.6f));
        pad.Pressed += () => { Mark("pad"); door.Open(); back.Open(); Music.Sting("solved"); };
        _m.Line(Copper, .045f, 0f, V(33.4f, Loft + .05f, -.7f), V(33.4f, Loft + .05f, 8f), V(34, Loft + .05f, 10.8f));
        Rest("PracticeRest", V(35.6f, Loft, 5.4f), Pi, V(7, 3, 8));
        _m.Put(new Tablet { Name = "PadWord", Text = "The blow that counts comes out of the air. Fold the wing over the mark, and strike." }, V(37.6f, Loft, -4.6f), -.6f);

        // The cloister: pillars, benches, and the first warden painted on the wall.
        foreach (float x in new[] { 18f, 24f, 30f, 36f })
        {
            if (x > 30f) _m.Pillar(x, -8.6f, Loft, 36f, .56f, true);
            Paint.Beam(V(x, 43.6f, -11), V(x, 43.6f, 11), .4f, .55f, Tar);
        }
        foreach (float z in new[] { -4f, 1f }) { Paint.Block(V(39.4f, Loft + .36f, z), V(.7f, .14f, 2.6f), Pale, rough: .01f); foreach (int s in new[] { -1, 1 }) Paint.Block(V(39.4f, Loft, z + s), V(.5f, .38f, .3f), Grey, rough: .01f); _m.Solid(V(39.4f, Loft, z), V(.7f, .5f, 2.6f)); }
        Picture(V(39.96f, 33.6f, -1.4f), -Pi / 2f, 3.2f, 2.1f, FirstWarden);
        _m.Banner(V(39.95f, 37.6f, 6.6f), -Pi / 2f, 1.8f, 6f, Teal);
        _m.Banner(V(14.05f, 41f, 0), Pi / 2f, 2.4f, 8f, Teal);
        foreach (float x in new[] { 26f, 32f }) _m.Window(V(x, 35f, 10.98f), Pi, 1.8f, 6f);
        _m.Shine(V(26, 41, 10f), V(27, Loft, -4), 34f, 7f, fog: 2f);
        _m.Shine(V(32, 41, 10f), V(34, Loft, -2), 34f, 7f, fog: 2f);
        _m.Sconce(V(14, 31.4f, 3f), Vector3.Right, 8f, 1.4f);
        _m.Sconce(V(40, 31.6f, 8.6f), Vector3.Left, 8f, 1.4f);
        _m.Sconce(V(28, 31.4f, -11), Vector3.Back, 8f, 1.3f);
        foreach (var (at, heart) in new[] { (V(38.9f, Loft, 9.6f), true), (V(38f, Loft, 10f), true), (V(14.9f, 34, -8.4f), false), (V(39f, Loft, -9.8f), false) }) _m.Put(new Urn { Heart = heart }, at);
        _m.Close();
    }

    /// <summary>A masked figure under a yoke that is longer than the picture.</summary>
    private void FirstWarden(System.Func<float, float, float, Vector3> p)
    {
        var teal = TheSink.Signs[0].SrgbToLinear();
        for (int i = 0; i < 9; i++) { float a = Pi * (.08f + .84f * i / 8f); Stroke(p, Cos(a) * .7f, .5f + Sin(a) * .7f, Cos(a) * 1.5f, .5f + Sin(a) * 1.4f, .05f, .008f, Gold * .7f); }
        Paint.Tri(p(-.75f, -1.7f, .01f), p(.75f, -1.7f, .01f), p(0, .7f, .01f), teal * .7f);
        Paint.Tri(p(-.36f, -1.7f, .012f), p(.36f, -1.7f, .012f), p(0, .4f, .012f), teal);
        Stroke(p, -3f, .78f, 3f, .78f, .16f, .014f, Oak * 1.3f);
        foreach (int s in new[] { -1, 1 })
        {
            Stroke(p, s * .2f, .3f, s * .95f, .74f, .16f, .016f, teal * .85f);
            Stroke(p, s * 2.6f, .72f, s * 2.25f, -.7f, .025f, .012f, Gold);
            Stroke(p, s * 2.6f, .72f, s * 2.95f, -.7f, .025f, .012f, Gold);
            Paint.Quad(p(s * 2.6f - .46f, -.7f, .014f), p(s * 2.6f + .46f, -.7f, .014f), p(s * 2.6f + .24f, -1f, .014f), p(s * 2.6f - .24f, -1f, .014f), Copper);
            for (int i = 0; i < 5; i++) Disc(p, s * 2.6f + (i - 2) * .15f, -.84f, .045f, .018f, Gold, 7);
        }
        // Three clasps on the yoke, on its upper side.
        for (int i = -1; i <= 1; i++) { Disc(p, i * 1.1f, .92f, .15f, .02f, Red); Disc(p, i * 1.1f, .92f, .07f, .022f, Gold); }
        Disc(p, 0, .95f, .4f, .018f, Gold, 20);
        Disc(p, 0, .95f, .31f, .02f, Ink, 20);
        Paint.Tri(p(0, .7f, .024f), p(-.2f, 1.14f, .024f), p(.2f, 1.14f, .024f), Chalk);
    }

    // ---- the court --------------------------------------------------------------------------------------------
    private readonly WeighPlate[] _wings3 = new WeighPlate[3];
    private readonly PulseVent[] _vents = new PulseVent[3];
    private static readonly float[] WingTurns = { Pi / 2f, Pi / 2f + Tau / 3f, Pi / 2f + 2f * Tau / 3f };

    /// <summary>Middle of a wing plate, and of the vent behind it. Clockwise, seen from above.</summary>
    public static Vector3 WingAt(int i) => Middle + Radial(WingTurns[i]) * 6.8f;
    public static Vector3 VentAt(int i) => Middle + Radial(WingTurns[i]) * 10.3f;

    private void Court()
    {
        const float roof = 46f;
        _m.Open("Court");
        // A short passage from the cloister.
        _m.Shell(32.3f, 35.7f, Loft, Loft + 4.61f, 12, 14.4f, Grey, new Hole[] { new('N', 34, 3, Loft, 4), new('S', 34, 3.4f, Loft, 4.61f) }, Surface.Stone);
        _m.Shell(18, 21.4f, Loft, Loft + 4.61f, 25.3f, 28.7f, Grey, new Hole[] { new('W', 27, 3, Loft, 4), new('E', 27, 3.4f, Loft, 4.61f) }, Surface.Stone);
        // The round wall. Its two gaps are the passages.
        const int parts = 40;
        for (int i = 0; i < parts; i++)
        {
            float a = i * Tau / parts, wide = Tau * Ring / parts * 1.04f;
            var out_ = Radial(a);
            bool gap = Abs(AngleDifference(a, -Pi / 2f)) < .2f || Abs(AngleDifference(a, Pi)) < .2f;
            var foot = Middle + out_ * (Ring + .5f);
            float low = gap ? 4.6f : 0f;
            var body = new StaticBody3D { CollisionLayer = Combat.Layers.World, CollisionMask = 0, Transform = new Transform3D(new Basis(Vector3.Up, -a), foot + Up((low + roof - Loft) / 2f)) };
            body.AddToGroup("noclimb");
            VaultKit.Box(body, V(1f, roof - Loft - low, wide), Vector3.Zero);
            _m.Room.AddChild(body);
            for (float y = low; y < roof - Loft; y += .9f)
                Paint.Block(foot + Up(y), V(1f, .92f, wide), (y < 1.8f ? Grey : Lime) * Paint.Range(.8f, 1f), -a, rough: .012f);
            if (!gap)
            {
                // The band of the house runs around at the height of the eyes.
                foreach (var (y, high, col, out__) in new[] { (1.76f, .5f, Teal * .8f, 1.03f), (1.74f, .06f, Gold * .8f, 1.06f), (2.24f, .06f, Gold * .8f, 1.06f) }) Paint.Block(foot + Up(y), V(out__, high, wide * 1.01f), col, -a, rough: 0f);
                if (i % 2 == 0) Paint.Shaft(foot - out_ * .5f + Up(2.02f), foot - out_ * .56f + Up(2.02f), .13f, .1f, Gold, 4);
            }
            if (i % 10 is 0 or 5 && !gap)
            {
                float turn = Atan2(-out_.X, -out_.Z);
                _m.Banner(Middle + out_ * (Ring - .04f) + Up(10.4f), turn, 1.7f, 5.4f, i % 20 == 5 ? Red : Teal);
            }
            if (i % 5 == 2 && !gap)
            {
                // Half columns that carry the ribs of the dome.
                Paint.Shaft(Middle + out_ * (Ring - .05f), Middle + out_ * (Ring - .05f) + Up(11f), .5f, .42f, Pale, 10);
                _m.Solid(Middle + out_ * (Ring - .05f), .48f, 11f);
                Paint.Shaft(Middle + out_ * (Ring - .05f) + Up(11f), Middle + out_ * (Ring - .05f) + Up(11.6f), .44f, .8f, Copper, 10);
                Paint.Beam(Middle + out_ * (Ring - .2f) + Up(11.4f), Middle + out_ * 3.6f + Up(roof - Loft - .8f), .5f, .6f, Tar);
            }
        }
        _m.Slab(Middle.X - Ring - .9f, Middle.X + Ring + .9f, 14.4f, Middle.Z + Ring + .9f, Loft, 1f, Surface.Flags, Pale);
        _m.Box(Middle.X - Ring - 1f, Middle.X + Ring + 1f, roof, roof + 1f, 14f, Middle.Z + Ring + 1f, Surface.Stone, Grey, "Walls", "B");
        // Between a passage and the round wall stands a pier on either side.
        foreach (int s in new[] { -1, 1 })
            foreach (var (at, size) in new[] { (V(34 + s * 2.5f, Loft, 14.8f), V(1.6f, 4.7f, 1.3f)), (V(21.8f, Loft, 27 + s * 2.5f), V(1.3f, 4.7f, 1.6f)) })
            {
                for (int i = 0; i < 6; i++) Paint.Block(at + Up(i * .78f), new Vector3(size.X, .77f, size.Z), Pale * Paint.Range(.74f, .94f), rough: .014f);
                _m.Solid(at, size);
            }

        // The floor: rings of the weighers, a padded middle.
        foreach (var (r, w, col) in new[] { (12.3f, .24f, Copper), (9f, .1f, Teal), (4.2f, .16f, Gold), (3.9f, .5f, Teal) }) Paint.Ring(Middle + Up(.012f), r, w, col, 72);
        Paint.Ring(Middle + Up(.016f), 3.3f, 3.3f, Paint("7a3b34"), 40);
        for (int i = 0; i < 12; i++) Paint.Ring(Middle + Radial(i * Tau / 12f) * 2.4f + Up(.02f), .16f, .16f, Gold, 8);
        for (int i = 0; i < 3; i++)
        {
            float a = WingTurns[i];
            _wings3[i] = _m.Put(new WeighPlate { Name = $"Wing{i + 1}", Needs = 5, Size = 2.8f }, WingAt(i), 0);
            _vents[i] = _m.Put(new PulseVent { Name = $"Vent{i + 1}", Radius = 2f, Height = 12.5f, Speed = 8.5f, Gather = 5.5f, Asleep = true }, VentAt(i));
            // A pipe to its own vent, and one to the next: that one lies bare only when the floor has cracked.
            Paint.Beam(WingAt(i) + Radial(a) * 1.5f + Up(.03f), VentAt(i) - Radial(a) * 1.5f + Up(.03f), .34f, .1f, Copper);
            for (int k = 0; k < 9; k++)
            {
                float t0 = a + .24f + k * (Tau / 3f - .4f) / 9f, t1 = a + .24f + (k + 1) * (Tau / 3f - .4f) / 9f;
                Paint.Beam(Middle + Radial(t0) * 10.9f + Up(.02f), Middle + Radial(t1) * 10.9f + Up(.02f), .16f, .06f, Copper * .8f);
            }
        }
        Door("CourtGate", V(34, Loft, 13.4f), false, true);
        Door("CourtExit", V(20.6f, Loft, 27), true, false);
        _m.Put(new BossRoom { Name = "Lair", Scene = "res://scenes/Bearer.tscn", Size = V(17, 6, 17), BossAt = Vector3.Zero, BossYaw = 0f, Entrance = "../CourtGate", Exit = "../CourtExit", Id = "monastery_bearer" }, Middle);
        if (Did("bearer"))
        {
            // The warden still holds up the roof.
            var bearer = GD.Load<PackedScene>("res://scenes/Bearer.tscn").Instantiate<Bearer>();
            bearer.Relieved = true;
            _m.Put(bearer, Middle);
        }

        for (int i = 0; i < 6; i++) _m.Sconce(Middle + Radial(Pi / 6f + i * Tau / 6f) * (Ring - .1f) + Up(3.6f), -Radial(Pi / 6f + i * Tau / 6f), 9f, 1.5f);
        _m.Shine(Middle + V(5, 17f, 4), Middle, 40f, 9f, fog: 2f);
        _m.Shine(Middle + V(-6, 17f, 6), Middle + V(2, 0, -3), 36f, 6f, new Color(.86f, .95f, 1f), 1.6f);
        _m.Close();
    }

    /// <summary>For the warden: which wing plate is within reach of this place, or -1.</summary>
    public int WingNear(Vector3 at)
    {
        for (int i = 0; i < 3; i++) if (new Vector2(at.X - WingAt(i).X, at.Z - WingAt(i).Z).Length() < 2.1f) return i;
        return -1;
    }

    /// <summary>The bowl lies on a wing (or not), and air rises from a vent.</summary>
    public void Press(int wing, bool on, int vent)
    {
        _wings3[wing].Bears = on ? FallingBowl.Heavy : 0;
        _vents[vent].Set(on);
    }

    public void Ribbon(int vent) => VaultKit.Shatter(_m.Room, VentAt(vent) + Up(.4f), VaultKit.Breath, 14, 5f, true);

    // ---- the end ----------------------------------------------------------------------------------------------
    private void LastTable()
    {
        const float roof = 35f;
        _m.Open("LastTable");
        _m.Shell(2, 17, Loft, roof, 12, 29, Lime, new Hole[] { new('E', 27, 3, Loft, 4), new('N', 7.5f, 6, 29, 3) }, roofPits: new[] { new Pit(2.9f, 6.3f, 23.6f, 27f) });
        _m.Frame(V(17, Loft, 27), -Pi / 2f);
        // Five places. Four are covered, and the fifth is turned up.
        var middle = V(10.4f, Loft, 20f);
        Paint.Shaft(middle + Up(.72f), middle + Up(.86f), 2.5f, 2.5f, Oak * 1.1f, 30);
        Paint.Shaft(middle + Up(.68f), middle + Up(.73f), 2.4f, 2.56f, Copper, 30);
        Paint.Shaft(middle, middle + Up(.7f), .7f, .4f, Tar, 12);
        _m.Solid(middle, 2.4f, .86f);
        for (int i = 0; i < 5; i++)
        {
            float a = -Pi / 2f + i * Tau / 5f;
            var at = middle + Radial(a) * 1.8f + Up(.86f);
            var sign = TheSink.Signs[i].SrgbToLinear();
            Paint.Shaft(at, at + Up(.03f), .36f, .36f, Pale, 18);
            if (i == 0) { Paint.Shaft(at + Up(.03f), at + Up(.16f), .11f, .2f, Paint("c98a5a"), 14); Paint.Ring(at + Up(.032f), .33f, .05f, sign, 20); }
            else { Paint.Shaft(at + Up(.03f), at + Up(.22f), .29f, .16f, sign * .8f, 16); Paint.Shaft(at + Up(.22f), at + Up(.3f), .06f, .04f, Gold, 8); }
            var seat = middle + Radial(a) * 3.3f;
            Paint.Shaft(seat, seat + Up(.46f), .3f, .34f, Oak, 12);
            Paint.Shaft(seat + Up(.45f), seat + Up(.5f), .34f, .3f, sign * .9f, 12);
            _m.Solid(seat, .32f, .5f);
        }
        _m.Put(new Sight { Name = "TableSight", Words = TableWords, Near = 2f }, middle + V(2.2f, .3f, 2.2f));
        // The model of the Sink on a stand by the wall. A layer of sand has gone.
        var model = V(15.4f, Loft, 15f);
        Paint.Block(model, V(2.2f, .9f, 2.2f), Oak, rough: .01f);
        Paint.Block(model + Up(.9f), V(2.3f, .1f, 2.3f), Tar, rough: .006f);
        Paint.Shaft(model + Up(1f), model + Up(1.26f), 1.05f, .95f, Chalk, 24);
        Paint.Ring(model + Up(1.265f), .95f, .32f, Mason.Straw, 24);
        Paint.Ring(model + Up(1.268f), .62f, .62f, Ink, 24);
        for (int i = 0; i < 5; i++) { var at = model + Radial(-Pi / 2f + i * Tau / 5f) * .78f + Up(1.26f); Paint.Shaft(at, at + Up(.34f), .07f, .03f, i == 0 ? Slate : Pale, 7); Paint.Shaft(at + Up(.3f), at + Up(.42f), .05f, .05f, TheSink.Signs[i].SrgbToLinear(), 7); }
        for (int i = 0; i < 8; i++) Paint.Boulder(model + Radial(i * .8f) * Paint.Range(1.2f, 1.6f) + Up(.0f), Paint.Range(.1f, .2f), Mason.Straw, .4f, 0f, 2, 7);
        _m.Solid(model, V(2.3f, 1.2f, 2.3f));
        _m.Put(new Sight { Name = "ModelSight", Words = ModelWords, Near = 2.2f }, model + V(-1.5f, .3f, 1.2f));

        // The cage stands at the bottom of a shaft that ends in the daylight of the forecourt.
        var foot = V(4.6f, Loft, 25.3f);
        _m.Shell(2.9f, 6.3f, roof + 1f, 50, 23.6f, 27f, Grey, System.Array.Empty<Hole>(), Surface.Stone, ground: false, roof: false);
        _m.Put(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(3.6f, 3.6f), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, .95f, .82f) * 1.6f, CullMode = BaseMaterial3D.CullModeEnum.Disabled } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V(4.6f, 49.6f, 25.3f)).RotationDegrees = new Vector3(90, 0, 0);
        var deck = _m.Loose(() =>
        {
            for (int i = 0; i < 6; i++) Paint.Beam(V(-1.5f, -.06f, -1.25f + i * .5f), V(1.5f, -.06f, -1.25f + i * .5f), .48f, .12f, Pine * Paint.Range(.8f, 1.05f));
            foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) { Paint.Block(V(s * 1.4f, 0, e * 1.4f), V(.14f, 2.7f, .14f), Copper, rough: .004f); Paint.Shaft(V(s * 1.4f, 2.7f, e * 1.4f), Up(3.6f), .035f, .035f, Rope, 4); }
            foreach (int s in new[] { -1, 1 }) { Paint.Beam(V(s * 1.4f, 2.65f, -1.4f), V(s * 1.4f, 2.65f, 1.4f), .12f, .14f, Tar); Paint.Beam(V(-1.4f, 2.65f, s * 1.4f), V(1.4f, 2.65f, s * 1.4f), .12f, .14f, Tar); }
        });
        var none = _m.Loose(() => Paint.Block(Vector3.Zero, V(.1f, .1f, .1f), Slate));
        var cage = _m.Put(new Hoist { Name = "Cage", Rise = 13f, Seconds = 7f, Wheel = 6f, Weight = V(-.9f, 40f, 0), LowerStone = V(0, -60, 0), UpperStone = V(0, -60, 3), Deck = deck, Stone = none, Held = !Over }, foot + Up(.14f));
        _m.Put(new Portal { Name = "WayUp", Scene = Outside, Arrival = "MonasteryCrown", Size = V(3, 2, 3) }, foot + Up(8.4f));
        Bars(foot + V(0, 0, 1.9f), 3.2f, 3f, false);

        // The knot at the window. Whoever unties it lets the great hall down, and this cage goes up instead.
        var knot = _m.Put(new Brake { Name = "LastKnot", Does = Lang.Key("Untie the last knot"), Sign = Teal, Released = Over }, V(13.2f, Loft, 12.05f), 0);
        knot.Let += () =>
        {
            GameState.Finish(Story);
            cage.Held = false;
            _hall.Go(HallEnd, 7f);
            Music.Sting("breath_taken");
            Overlay.Announce("The Table Is Cleared", "The hall comes to rest, and the wind takes over what it carried.");
        };
        _m.Line(Copper, .06f, .4f, V(13.2f, Loft + 1.5f, 12.4f), V(8.6f, Loft + 4.3f, 12.4f), V(4.6f, roof - .4f, 24f));
        for (int i = 0; i < 3; i++) _m.Rail(V(4.7f + i * 1.9f, 29f, 11.5f), V(6.6f + i * 1.9f, 29f, 11.5f));
        _m.Lantern(middle + Up(4.4f), 2.6f, 11f, 2.2f);
        _m.Sconce(V(2, Loft + 3.2f, 18), Vector3.Right, 8f, 1.4f);
        _m.Sconce(V(17, Loft + 3.2f, 20), Vector3.Left, 8f, 1.3f);
        _m.Banner(V(10f, 34f, 28.95f), Pi, 2.2f, 4.6f, Teal);
        for (int i = 0; i < 4; i++) Paint.Beam(V(8f + i * 2.9f, 34.7f, 12), V(8f + i * 2.9f, 34.7f, 29), .3f, .4f, Tar);
        _m.Close();
    }
}
