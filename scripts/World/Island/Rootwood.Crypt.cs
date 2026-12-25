using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// The entrance of the Overgrown Crypt: a stone front in the mound, a door bound shut with roots, a short passage, and
/// the round room in which a stair winds down around the taproot of the Elder Root. The dungeon begins behind the
/// pale roots at the bottom. On a journey the third warden has to let go of them before: until then a cord with the
/// sign of the axe holds the lamp beside them, and a torch alone only makes them shrink.
/// </summary>
public partial class Rootwood
{
    private const float Bore = 4.55f, Ceiling = 38.9f;

    private void Crypt()
    {
        Cover("Crypt", 3.5f);
        Front();
        Passage();
        RoundRoom();
        Court();
    }

    /// <summary>The front looks south. The frame stands on its threshold, +Z out of the mound.</summary>
    private Transform3D Threshold => new(Basis.Identity, new Vector3(Wood.Crypt.X, Wood.Crypt.Y, Wood.Door));

    private void Front()
    {
        Paint.At = Threshold;
        // The wall is as high as the mound behind it, and a little more.
        float Edge(float x) => Clamp(Top(Wood.Crypt.X + x, Wood.Door - 1.2f).Y - Wood.Crypt.Y + .75f, .9f, 6.4f);
        Paint.Firm = true;
        Masonry(new Vector3(-9.4f, -.7f, -.35f), new Vector3(9.4f, -.7f, -.35f), 7f, 1.3f, Grey, (s, y) => { float x = s - 9.4f; y -= .7f; return Abs(x) < 1.75f && y < 4.1f || y > Edge(x); });
        for (float x = -8.8f; x < 9f; x += 1.12f)
            if (Abs(x) > 2.4f) Paint.Block(new Vector3(x, Edge(x) - .18f, -.3f), new Vector3(1.1f, .32f, 1.6f), Pale * Paint.Range(.74f, .94f), Paint.Range(-.04f, .04f), rough: .05f);
        // Jambs, and a lintel on which five figures stand. The fourth is the only one that looks back.
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Block(new Vector3(s * 2.12f, -.4f, .22f), new Vector3(1.1f, 4.6f, 1.5f), Pale * .9f, s * .015f, .06f, .045f);
            Paint.Block(new Vector3(s * 2.12f, 0, 1.06f), new Vector3(1.36f, .5f, .5f), Pale * .8f, rough: .03f);
        }
        Paint.Block(new Vector3(0, 4.12f, .2f), new Vector3(6f, 1.15f, 1.75f), Pale * .94f, rough: .05f);
        Paint.Firm = false;
        for (int i = 0; i < 5; i++)
        {
            float x = (i - 2) * .92f;
            Paint.Block(new Vector3(x, 4.3f, 1.09f), new Vector3(.5f, .62f, .1f), Slate, taper: .45f, rough: .01f);
            Paint.Boulder(new Vector3(x, 5f, 1.1f), .13f, Slate, 1.1f, 0f, 2, 7, true);
            if (i == 3) Paint.Block(new Vector3(x, 4.36f, 1.15f), new Vector3(.09f, .5f, .04f), Red * .8f, rough: 0f);
            else Paint.Tri(new Vector3(x - .06f, 5.03f, 1.23f), new Vector3(x + .06f, 5.03f, 1.23f), new Vector3(x, 4.93f, 1.24f), Pale);
        }
        for (int i = 0; i < 15; i++)
        {
            // Ivy from the edge.
            float x = Paint.Range(-8.4f, 8.4f);
            if (Abs(x) < 2f) x += Sign(x) * 2f;
            float top = Edge(x);
            int n = 2 + Paint.Pick(5);
            for (int j = 0; j < n; j++) Paint.Clump(new Vector3(x + .12f * Sin(j * 1.7f), top - j * .42f, .42f), Paint.Range(.3f, .5f), Moss_ * Paint.Range(.7f, 1.2f), 5, .2f);
        }
        Flush("CryptFront", 620f);

        // Four roots across the door. Each one is painted in two halves around the points in which it is rooted.
        var lines = new[]
        {
            Curve(8, new Vector3(-2.2f, -.1f, 1.15f), new Vector3(-.7f, 1.2f, .95f), new Vector3(.8f, 1.5f, 1f), new Vector3(2.3f, 3f, 1.1f)),
            Curve(8, new Vector3(-2.35f, 3.7f, 1.1f), new Vector3(-.9f, 3.1f, .92f), new Vector3(.4f, 1.9f, 1.1f), new Vector3(2.2f, .5f, 1.2f)),
            Curve(8, new Vector3(-2.3f, 1.2f, 1.2f), new Vector3(-.8f, 1.75f, 1.18f), new Vector3(.9f, 1.95f, 1f), new Vector3(2.3f, 3.6f, 1.1f)),
            Curve(8, new Vector3(-1.5f, -.2f, 1.5f), new Vector3(-.5f, .8f, 1.2f), new Vector3(.6f, .55f, 1.2f), new Vector3(1.7f, -.2f, 1.5f)),
        };
        var halves = new (Mesh, Mesh)[lines.Length];
        for (int i = 0; i < lines.Length; i++)
        {
            Mesh Half(int from, int to)
            {
                int n = Abs(to - from), step = Sign(to - from) > 0 ? 1 : -1;
                var part = new Vector3[n + 1];
                for (int k = 0; k <= n; k++) part[k] = lines[i][from + k * step] - lines[i][from];
                Paint.At = Transform3D.Identity;
                Tube(part, t => Lerp(.36f, .25f, t), (i % 2 == 0 ? Bark : Old) * 1.15f, 8, .09f, 3, .25f);
                for (int k = 1; k < n; k++)
                {
                    var d = new Vector3(Paint.Range(-.5f, .5f), Paint.Range(-.5f, .5f), Paint.Range(.1f, .5f));
                    Paint.Shaft(part[k], part[k] + d, .06f, .01f, Bark, 5);
                }
                return Paint.Bake(Material);
            }
            halves[i] = (Half(0, 4), Half(8, 4));
        }
        Put(new BoundDoor { Name = "CryptDoor", Id = "crypt_door", Roots = lines, Halves = halves }, Threshold * new Transform3D(Basis.Identity, new Vector3(0, .02f, -.4f)));
    }

    private void Passage()
    {
        float z0 = Wood.Crypt.Z + Bore + .5f, z1 = Wood.Door - .9f, x = Wood.Crypt.X, y = Wood.Crypt.Y;
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) Masonry(new Vector3(x + s * 2.35f, y - .4f, z0), new Vector3(x + s * 2.35f, y - .4f, z1 + .4f), 4.1f, 1.3f, Grey * .85f);
        for (float z = z0 - .2f; z < z1; z += 1.1f) Paint.Beam(new Vector3(x - 3f, Ceiling - .1f, z + .5f), new Vector3(x + 3f, Ceiling - .1f, z + .5f), 1.08f, .5f, Grey * Paint.Range(.55f, .72f));
        Paint.Firm = false;
        for (float z = z0; z < z1 + 1f; z += .98f)
            for (int i = -1; i <= 1; i++) Paint.Block(new Vector3(x + i * 1.12f, y - .16f, z + .4f), new Vector3(1.08f, .2f, .94f), Pale * Paint.Range(.55f, .8f), rough: .02f);
        for (int i = 0; i < 7; i++)
        {
            // Rootlets that have found their way through the joints.
            var p = new Vector3(x + (i % 2 == 0 ? -1.6f : 1.6f), Ceiling - .4f, Lerp(z0, z1, i / 6f));
            Tube(Curve(5, p, p + new Vector3(i % 2 == 0 ? .3f : -.3f, -1f, .2f), p + new Vector3(i % 2 == 0 ? .1f : -.1f, -Paint.Range(1.4f, 2.6f), .1f)), t => Lerp(.09f, .02f, t), Bark, 5, 0f, 5, 0f);
        }
        Flush("CryptPassage", 120f, climbable: false);
    }

    private void RoundRoom()
    {
        var c = Wood.Crypt with { Y = 0f };
        float floor = Wood.Deep, door = Wood.Crypt.Y;
        const float south = Pi / 2f;
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        const int around = 30, rows = 12;
        float high = (Ceiling + .2f - floor + .4f) / rows;
        for (int j = 0; j < rows; j++)
            for (int i = 0; i < around; i++)
            {
                float a = (i + (j % 2) * .5f) * Tau / around, y = floor - .4f + j * high, off = Abs(AngleDifference(a, south));
                if (off < .34f && (y + high * .5f > door && y + high * .5f < door + 3.3f || y + high * .5f < floor + 2.9f)) continue;
                Paint.Block(c + Radial(a) * (Bore + .5f) + Up(y), new Vector3(1f, high + .02f, Tau * (Bore + .5f) / around * 1.03f), Grey * Paint.Range(.62f, .86f), -a, rough: .025f);
            }
        // The landing behind the passage, and the stair around the taproot.
        for (int i = 0; i < 5; i++)
        {
            float a = south + (i - 2) * .17f;
            Paint.Beam(c + Radial(a) * 1.5f + Up(door - .14f), c + Radial(a) * (Bore + 2.8f) + Up(door - .14f), 1.25f, .28f, Pale * Paint.Range(.62f, .8f), Radial(a).Cross(Vector3.Up));
        }
        Spiral(c, 1.45f, Bore + .1f, door, floor + .06f, south + .4f, south + 5.25f, _ => Pale * Paint.Range(.56f, .78f), .26f, false);
        Tube(Curve(9, c + Up(ElderFoot), c + new Vector3(.12f, 37f, -.1f), c + new Vector3(-.15f, 33.5f, .12f), c + Up(floor - 1f)), t => 1.5f - .5f * t, Bark * 1.05f, 12, .1f, 5, .1f);
        Paint.Shaft(c + Up(floor - .3f), c + Up(floor + .02f), Bore + .2f, Bore + .2f, Grey * .42f, 24);
        Paint.Firm = false;
        // A vault over it. From above, the mound covers everything.
        for (int i = 0; i < 24; i++)
        {
            float a = i * Tau / 24f, b = (i + 1) * Tau / 24f;
            for (int k = 0; k < 3; k++)
            {
                (float R, float Y)[] arch = { (Bore + .4f, Ceiling), (3.9f, 40f), (2.6f, 40.8f), (1.1f, 41.2f) };
                Vector3 P(float q, int n) => c + Radial(q) * arch[n].R + Up(arch[n].Y);
                var tint = Grey * Paint.Range(.44f, .6f);
                Paint.Face(P(a, k), P(b, k), P(b, k + 1), c + Up(46f), tint);
                Paint.Face(P(a, k), P(b, k + 1), P(a, k + 1), c + Up(46f), tint);
            }
        }
        // Smaller roots have followed the stair down.
        for (int i = 0; i < 8; i++)
        {
            float a = south + 1f + i * .72f;
            var line = new Vector3[8];
            for (int k = 0; k < 8; k++) line[k] = c + Radial(a + k * .11f + .1f * Sin(k * 2f + i)) * (Bore - .02f) + Up(Lerp(Ceiling + .2f, floor + (i % 3) * .8f, k / 7f));
            Tube(line, t => Lerp(.16f, .04f, t), Bark * Paint.Range(.9f, 1.15f), 5, 0f, 5, .1f);
        }
        for (int i = 0; i < 17; i++)
        {
            float a = i * 2.4f, r = Sqrt((i + .5f) / 17f) * (Bore - .4f);
            Paint.Block(c + Radial(a) * r + Up(floor - .13f), new Vector3(1.4f, .18f, 1.2f), Pale * Paint.Range(.42f, .64f), a, rough: .02f);
        }
        // The arch that leads on, below the passage.
        foreach (int s in new[] { -1, 1 }) Paint.Block(c + new Vector3(s * 1.62f, floor - .1f, Bore + .35f), new Vector3(.45f, 3f, .8f), Pale * .8f, rough: .02f);
        Paint.Block(c + new Vector3(0, floor + 2.75f, Bore + .35f), new Vector3(3.8f, .5f, .8f), Pale * .8f, rough: .02f);
        // Behind it the mound begins at once: the dark stands close behind the roots, and the door to the dungeon in it.
        Paint.Block(c + new Vector3(0, floor - .05f, Bore + .5f), new Vector3(3.3f, 3.1f, .06f), Night * .22f, rough: 0f);
        Paint.Firm = true;
        Paint.Block(c + new Vector3(0, floor - .3f, Bore + .35f), new Vector3(3.2f, .3f, 1f), Pale * .4f, rough: 0f);
        Paint.Firm = false;
        Flush("RoundRoom", 130f, climbable: false);
        Put(new LivingRoots { Name = "DeepRoots", Width = 2.9f, Height = 2.8f, Holds = () => DeepBound }, new Transform3D(new Basis(Vector3.Up, Pi), c + new Vector3(0, floor, Bore + .1f)));
        Put(new Sight { Name = "DeepSight", Words = DeepBound ? Below : BelowNow, Near = 1.9f }, new Transform3D(Basis.Identity, c + new Vector3(0, floor + .3f, Bore - .4f)));
        // Whoever has no torch turns up the lamp.
        var lamp = c + Radial(LampTurn) * 3.8f + Up(floor);
        Put(new HeroQuest.Crypt.WickLamp { Name = "DeepLamp", Seen = 80f, StartLit = HeroQuest.Crypt.OvergrownCrypt.Over, Held = () => DeepBound }, new Transform3D(new Basis(Vector3.Up, 2.6f), lamp));
        if (DeepBound) Cord(lamp);
        Put(new Portal { Name = "WayIn", Scene = HeroQuest.Crypt.OvergrownCrypt.Scene, Arrival = "Entrance", Size = new Vector3(3f, 2.6f, .6f) }, new Transform3D(Basis.Identity, c + new Vector3(0, floor, Bore + .35f)));
        Put(new ArrivalPoint { Name = "CryptStair" }, new Transform3D(Basis.Identity, HeroQuest.Crypt.OvergrownCrypt.Threshold));
        FourthWarden(c, floor);
        foreach (var (a, y, energy) in new[] { (south + .75f, door + 2f, 1.5f), (south + 3f, door - .6f, 1.3f), (.42f, floor + 3f, 1.7f) })
        {
            var p = c + Radial(a) * (Bore - .3f) + Up(y);
            VaultKit.Make("Lantern", this, p).Scale = Vector3.One * .7f;
            VaultKit.Light(this, p - Radial(a) * .4f - Up(.4f), VaultKit.Flame, 7f, energy);
        }
    }

    /// <summary>The third warden has not let go of the roots yet. Whoever is fully equipped may go wherever he likes.</summary>
    public static bool DeepBound => Core.GameState.Journey && !HeroQuest.Mill.DrownedMill.Over;

    /// <summary>Where the lamp stands in the round room: beside the arch.</summary>
    private const float LampTurn = 2.08f;

    /// <summary>A cord around the lamp, and from there up into the wall. On its knot hangs an axe, the sign of the third warden.</summary>
    private void Cord(Vector3 lamp)
    {
        Paint.At = Transform3D.Identity;
        for (int k = 0; k < 3; k++)
            for (int i = 0; i < 10; i++)
            {
                float a = i * Tau / 10f, b = (i + 1) * Tau / 10f;
                Paint.Shaft(lamp + Radial(a) * (.16f + .02f * k) + Up(1.3f + k * .075f + a * .012f), lamp + Radial(b) * (.16f + .02f * k) + Up(1.3f + k * .075f + b * .012f), .032f, .032f, Rope, 5);
            }
        var wall = lamp + Radial(LampTurn) * .95f + Up(3.6f);
        Vector3 from = lamp + Radial(LampTurn) * .17f + Up(1.42f);
        for (int i = 0; i < 6; i++) Paint.Shaft(from.Lerp(wall, i / 6f) - Up(.12f * Sin(i / 6f * Pi)), from.Lerp(wall, (i + 1) / 6f) - Up(.12f * Sin((i + 1) / 6f * Pi)), .032f, .032f, Rope, 5);
        // The sign hangs on the side that looks into the room.
        var out_ = Radial(LampTurn + Pi);
        var side = out_.Cross(Vector3.Up);
        var plate = lamp + out_ * .24f + Up(1.16f);
        Paint.Shaft(plate, plate + out_ * .03f, .16f, .16f, Ink, 14);
        var sign = TheSink.Signs[2].SrgbToLinear();
        var face = plate + out_ * .036f;
        Paint.Quad(face + side * .015f - Up(.11f), face - side * .015f - Up(.11f), face - side * .015f + Up(.11f), face + side * .015f + Up(.11f), sign);
        Paint.Tri(face + Up(.03f), face + side * .1f + Up(.115f), face + side * .1f - Up(.01f), sign);
        Paint.Tri(face + Up(.09f), face + side * .1f + Up(.115f), face + Up(.03f), sign);
        Flush("DeepCord", 60f, climbable: false);
        Put(new Sight { Name = "CordSight", Words = BelowCord, Near = 1.7f }, new Transform3D(Basis.Identity, lamp + out_ * .4f + Up(.6f)));
    }

    /// <summary>The painting at the bottom of the stair.</summary
    private void FourthWarden(Vector3 c, float floor)
    {
        const float a = .88f, small = .74f;
        var at = c + Radial(a) * (Bore - .3f) + Up(floor + 1.5f);
        // Its face looks to the middle of the room.
        var frame = new Transform3D(new Basis(Vector3.Up, -a - Pi / 2f), at);
        Paint.At = frame * new Transform3D(new Basis(Vector3.Right, Pi / 2f) * Basis.FromScale(Vector3.One * small), Vector3.Zero);
        Vector3 P(float x, float y, float lift) => new(x, lift, -y);
        void Band(float x, float y, float w, float h, float lift, Color col) => Paint.Quad(P(x - w, y - h, lift), P(x + w, y - h, lift), P(x + w, y + h, lift), P(x - w, y + h, lift), col);
        void Tri(float ax, float ay, float bx, float by, float cx, float cy, float lift, Color col) => Paint.Tri(P(ax, ay, lift), P(bx, by, lift), P(cx, cy, lift), col);
        void Line(float x0, float y0, float x1, float y1, float w, float lift, Color col)
        {
            var n = new Vector2(y0 - y1, x1 - x0).Normalized() * w;
            Paint.Quad(P(x0 - n.X, y0 - n.Y, lift), P(x0 + n.X, y0 + n.Y, lift), P(x1 + n.X * .6f, y1 + n.Y * .6f, lift), P(x1 - n.X * .6f, y1 - n.Y * .6f, lift), col);
        }
        Paint.Shaft(Up(-.5f), Up(-.01f), 1.9f, 1.9f, Grey * .6f, 4);
        Band(0, 0, 1.72f, 1.42f, 0, Ink);
        Band(0, 0, 1.6f, 1.3f, .006f, Indigo * .8f);
        foreach (int s in new[] { -1, 1 }) { Band(0, s * 1.36f, 1.68f, .025f, .012f, Bronze); Band(s * 1.66f, 0, .025f, 1.38f, .012f, Bronze); }
        // The earth, and in it a door between two hands.
        Band(0, -.86f, 1.6f, .44f, .01f, Bark * .55f);
        Band(0, -.86f, .36f, .34f, .02f, Night);
        foreach (int s in new[] { -1, 1 })
        {
            Band(s * .18f, -.86f, .16f, .32f, .024f, Pale * .55f);
            for (int k = 0; k < 4; k++) Line(s * (.09f + k * .055f), -.99f, s * (.09f + k * .055f), -.78f - (k is 1 or 2 ? .05f : 0f), .018f, .03f, Night);
        }
        // Robe, mask, and sleeves that turn into trees.
        var robe = Red * .75f;
        Tri(-.5f, -.42f, .5f, -.42f, 0, .72f, .034f, robe);
        Tri(-.28f, .44f, .28f, .44f, 0, 1.12f, .035f, robe * .8f);
        Paint.Ring(P(0, .66f, .04f), .17f, .045f, Gold, 18);
        Paint.Ring(P(0, .66f, .041f), .125f, .125f, Ink, 18);
        Tri(0, .58f, -.07f, .73f, .07f, .73f, .045f, Chalk);
        foreach (int s in new[] { -1, 1 })
        {
            Line(s * .15f, .32f, s * .74f, .2f, .09f, .036f, robe * 1.1f);
            Line(s * .7f, .2f, s * .92f, .62f, .055f, .037f, Bark * 1.1f);
            Line(s * .92f, .62f, s * 1.28f, .84f, .034f, .038f, Bark * 1.1f);
            foreach (var (x, y, r) in new[] { (.9f, .92f, .26f), (1.2f, 1.02f, .22f), (1.36f, .78f, .2f), (1.1f, .72f, .2f) }) Paint.Ring(P(s * x, y, .04f + r * .01f), r, r, (r > .21f ? LeafB : LeafC) * .9f, 8);
            // From the hem the roots go down and lie across the door.
            for (int k = 0; k < 4; k++)
            {
                float x0 = s * (.12f + k * .11f), y1 = -.62f - k * .13f;
                Line(x0, -.4f, s * (.62f - k * .05f), y1, .034f, .05f + k * .002f, Bark * 1.3f);
                Line(s * (.62f - k * .05f), y1, -s * .28f, y1 - .06f, .03f, .056f + k * .002f, Bark * 1.3f);
            }
        }
        for (int i = 0; i < 5; i++)
        {
            Paint.Ring(P(-.8f + i * .4f, 1.18f, .02f), .085f, .028f, i < 3 ? Bronze * .5f : Gold, 12);
            if (i >= 3) Paint.Ring(P(-.8f + i * .4f, 1.18f, .021f), .05f, .05f, Gold, 8);
        }
        Flush("FourthWarden", 60f, climbable: false);
        Put(new Sight { Name = "CryptPainting", Words = Painting, Near = 1.7f }, new Transform3D(Basis.Identity, c + Radial(a) * (Bore - 1.1f) + Up(floor + .1f)));
    }

    /// <summary>In front of the door: paving that the wood has lifted, benches, two cold braziers.</summary>
    private void Court()
    {
        Paint.At = Threshold;
        var laid = new System.Collections.Generic.HashSet<Vector2I>();
        for (int i = 0; i < 70; i++)
        {
            float x = Paint.Range(-7.6f, 7.6f), z = Paint.Range(1.8f, 11.4f);
            if (Paint.Range(0, 1) < Abs(x) / 13f) continue;
            // Where a slab lies already, this one goes beside it.
            var cell = new Vector2I(RoundToInt(x / 1.2f), RoundToInt(z / 1.2f));
            foreach (var step in new[] { Vector2I.Zero, Vector2I.Right, Vector2I.Left, Vector2I.Down, Vector2I.Up, Vector2I.One, -Vector2I.One })
                if (Abs(cell.X + step.X) <= 6 && cell.Y + step.Y is >= 2 and <= 9 && laid.Add(cell + step)) { cell += step; break; }
            var p = Threshold * new Vector3(cell.X * 1.2f, 0, cell.Y * 1.2f + 1f);
            Paint.At = new Transform3D(Basis.FromEuler(new Vector3(Paint.Range(-.05f, .05f), Paint.Range(-.08f, .08f), Paint.Range(-.05f, .05f))), On(p.X, p.Z));
            Paint.Block(Up(-.2f), new Vector3(1.14f, Paint.Range(.22f, .27f), 1.14f), Pale * Paint.Range(.55f, .85f), rough: .025f);
        }
        foreach (int s in new[] { -1, 1 })
        {
            Paint.At = Threshold * new Transform3D(new Basis(Vector3.Up, s * .2f), new Vector3(s * 6.4f, 0, 6f));
            Paint.Firm = true;
            Paint.Block(new Vector3(0, .38f, 0), new Vector3(.62f, .2f, 2.4f), Pale * .85f);
            foreach (int e in new[] { -1, 1 }) Paint.Block(new Vector3(0, -.2f, e * .8f), new Vector3(.5f, .6f, .36f), Grey * .9f);
            Paint.Firm = false;
        }
        Flush("CryptCourt", 260f);
        foreach (int s in new[] { -1, 1 }) Put(new VaultProp { Name = s < 0 ? "CryptBrazierWest" : "CryptBrazierEast", Prop = "Brazier", Cold = true }, Threshold * new Transform3D(Basis.Identity, new Vector3(s * 4.1f, 0, 2.6f)));
        foreach (var (x, z) in new[] { (-7f, 2.4f), (-7.6f, 3.1f), (7.2f, 2.6f) }) { var p = Threshold * new Vector3(x, 0, z); Put(new Urn(), Stand(p.X, p.Z)); }
        foreach (var (x, z, size) in new[] { (-8.6f, 6.4f, 1.3f), (-9.2f, 7.6f, .8f), (8.8f, 4.2f, 1.1f), (9.4f, 8.4f, 1.5f), (8.4f, 9.4f, .7f) }) { var p = Threshold * new Vector3(x, 0, z); Fungus(p.X, p.Z, size); }
        Flush("CryptFungi", 200f);
    }

    /// <summary>A mushroom that reaches to the hip, or higher.</summary>
    private void Fungus(float x, float z, float size, bool glows = false)
    {
        Paint.At = Stand(x, z, x * 31f);
        var lean = new Vector3(Paint.Range(-.12f, .12f), 1f, Paint.Range(-.12f, .12f)) * size;
        Paint.Firm = true;
        Paint.Shaft(Up(-.2f), lean, .19f * size, .13f * size, Bone * .92f, 8);
        Paint.Shaft(lean - Up(.04f * size), lean + Up(.17f * size), .72f * size, .6f * size, Red * .62f, 11);
        Paint.Shaft(lean + Up(.17f * size), lean + Up(.42f * size), .6f * size, .16f * size, Red * .8f, 11);
        Paint.Firm = false;
        for (int i = 0; i < 7; i++) { var d = Radial(i * Tau / 7f + size); Paint.Shaft(lean + d * .47f * size + Up(.2f * size), lean + d * .5f * size + Up(.27f * size), .075f * size, .05f * size, Bone, 6); }
        if (glows) VaultKit.Light(this, Paint.At * (lean + Up(-.1f)), new Color("9fe6c0"), 4f, .8f);
    }
}
