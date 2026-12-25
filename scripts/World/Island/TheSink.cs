using Godot;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// Section 3, squares E4 to G6: the hole in the middle of the island. On its rim stand the five wardens. They
/// look inwards, and each holds one end of a chain, until his dungeon lies behind the hero (see GreatSeal). The pier with the five seals reaches out from the north. The
/// ledge down, the cellar behind the river, the floor and the great seal are in TheSink.Depths.cs. The hole
/// itself comes from tools/world_sink.py.
/// </summary>
public partial class TheSink : Section
{
    private static readonly Color Grey = Paint("958d88"), Pale = Paint("c9bfae"), Basalt = Paint("514a56"), Night = Paint("241f30"), Ink = Paint("142133"), Tar = Paint("43352f"),
        Pine = Paint("8b6242"), Iron = Paint("3d3a44"), Rope = Paint("c4ac7c"), Lime = Paint("d8c6a4"), Tile = Paint("8f4a36");
    /// <summary>The colours of the wardens, from the first to the last: wind, light, river, wood, forge.</summary>
    public static readonly Color[] Signs = { new("35b5a6"), new("8fbf45"), new("e8953a"), new("d0483a"), new("8a72e8") };
    private static Color Sign(int i) => Signs[i].SrgbToLinear();
    // [texts]
    private static readonly string[] Words =
    {
        "With the wing you reach the light.",
        "With the bow you free the river.",
        "With the axe you wake the wood.",
        "With the greatsword you light the forge.",
        "With the spear you open the ground. We ask you not to.",
    };
    // [/texts]

    private Land.Hollow Hollow => Land.Sink;
    private Vector3 Middle => new(Land.SinkCenter.X, Hollow.Floor, Land.SinkCenter.Y);

    protected override void Raise()
    {
        for (int i = 0; i < 5; i++) Warden(i);
        Pier();
        OldRoad();
        EdgeHouse();
        Crossing();
        Descent();
        WaterFall();
        Cellar();
        Bottom();
        Shaft();
        Lid();
        Detail("RimDebris", 260f, RimDebris);
        Foes();
        FreshFall();
        AddChild(new Gloom { Name = "Gloom", Land = Land });
    }

    // ---- tools ----------------------------------------------------------------------------------
    /// <summary>A frame at this point whose +Z looks towards another one, level.</summary>
    private static Transform3D Facing(Vector3 at, Vector3 to)
    {
        var d = to - at;
        return new Transform3D(new Basis(Vector3.Up, Atan2(d.X, d.Z)), at);
    }

    /// <summary>Turns the painter's floor pictures so that they hang on a wall: their +Z points down, their +Y out of it.</summary>
    private static Transform3D Panel(Vector3 center) => new(new Basis(Vector3.Right, Pi / 2f), center);

    private Vector3 OnRim(float degrees, float out_) => On(Middle.X + Cos(DegToRad(degrees)) * (Hollow.RimAt(degrees) + out_), Middle.Z + Sin(DegToRad(degrees)) * (Hollow.RimAt(degrees) + out_));

    /// <summary>
    /// A shape of rings, one above the other: height, half width, half depth, how far forward, and how deep its folds are.
    /// </summary>
    private void Loft(Color col, int sides, int folds, params (float Y, float X, float Z, float Fore, float Fold)[] rings)
    {
        Vector3 P(int j, int i)
        {
            var r = rings[j];
            var d = Radial(i * Tau / sides) * (1f + r.Fold * Cos(folds * i * Tau / sides));
            return new Vector3(d.X * r.X, r.Y, d.Z * r.Z + r.Fore);
        }
        for (int j = 0; j + 1 < rings.Length; j++)
        {
            var inside = new Vector3(0, (rings[j].Y + rings[j + 1].Y) / 2f, (rings[j].Fore + rings[j + 1].Fore) / 2f);
            for (int i = 0; i < sides; i++)
            {
                // The valleys between the folds lie in shadow.
                float valley = rings[j].Fold > .001f ? .86f + .16f * Cos(folds * (i + .5f) * Tau / sides) : 1f;
                var tint = col * (valley * Paint.Range(.93f, 1.05f));
                Paint.Face(P(j, i), P(j, i + 1), P(j + 1, i + 1), inside, tint, .004f);
                Paint.Face(P(j, i), P(j + 1, i + 1), P(j + 1, i), inside, tint, .004f);
            }
        }
        int top = rings.Length - 1;
        var cap = new Vector3(0, rings[top].Y, rings[top].Fore);
        for (int i = 0; i < sides; i++) Paint.Face(P(top, i), P(top, i + 1), cap, cap - Up(1f), col * 1.06f, .004f);
    }

    /// <summary>The thing a warden gives away, as a flat sign of half height s. Up is -Z.</summary>
    private void Emblem(int i, float s, Color col, float lift = 0f) => Badge(Paint, i, Up(lift), s, col);

    /// <summary>The sign of one of the five, flat on the ground around a point. The dungeon below uses them too.</summary>
    public static void Badge(Painter Paint, int i, Vector3 at, float s, Color col)
    {
        Vector3 P(float x, float y) => at + new Vector3(x * s, 0, -y * s);
        void Bar(float x0, float y0, float x1, float y1, float w)
        {
            var n = new Vector2(y0 - y1, x1 - x0).Normalized() * w;
            Paint.Quad(P(x0 - n.X, y0 - n.Y), P(x0 + n.X, y0 + n.Y), P(x1 + n.X, y1 + n.Y), P(x1 - n.X, y1 - n.Y), col);
        }
        switch (i)
        {
            case 0:
                foreach (int side in new[] { -1, 1 })
                {
                    Paint.Tri(P(side * .05f, .62f), P(side * 1.12f, -.02f), P(side * .05f, .12f), col);
                    Paint.Tri(P(side * .05f, .0f), P(side * .8f, -.22f), P(side * .05f, -.5f), col);
                }
                break;
            case 1:
                for (int k = 0; k < 8; k++)
                {
                    float a = Lerp(-1.25f, 1.25f, k / 8f), b = Lerp(-1.25f, 1.25f, (k + 1) / 8f);
                    Bar(-.5f + Cos(a), Sin(a), -.5f + Cos(b), Sin(b), .085f);
                }
                Bar(-.18f, .95f, -.18f, -.95f, .03f);
                Bar(-.7f, 0, .7f, 0, .045f);
                Paint.Tri(P(.98f, 0), P(.62f, .2f), P(.62f, -.2f), col);
                break;
            case 2:
                Bar(0, -.98f, 0, .92f, .075f);
                foreach (int side in new[] { -1, 1 })
                    Paint.Quad(P(side * .1f, .62f), P(side * .72f, .92f), P(side * .72f, -.12f), P(side * .1f, .2f), col);
                break;
            case 3:
                Bar(0, .5f, 0, -.72f, .15f);
                Paint.Tri(P(-.15f, -.72f), P(.15f, -.72f), P(0, -1f), col);
                Bar(-.48f, .52f, .48f, .52f, .075f);
                Bar(0, .56f, 0, .98f, .06f);
                break;
            default:
                Bar(0, -1f, 0, .5f, .05f);
                Paint.Quad(P(0, 1.02f), P(.24f, .62f), P(0, .34f), P(-.24f, .62f), col);
                Bar(-.26f, .3f, .26f, .3f, .04f);
                break;
        }
    }

    /// <summary>One link of a great chain, lying along Z of the frame.</summary>
    private void Link(Transform3D at, float size, Color col)
    {
        var frame = Paint.At;
        Paint.At = frame * at;
        var p = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            float a = (i + .5f) * Tau / 8f;
            p[i] = new Vector3(Cos(a) * .46f, 0, Sin(a) * .5f + Sign(Sin(a)) * .42f) * size;
        }
        for (int i = 0; i < 8; i++) Paint.Beam(p[i], p[(i + 1) % 8], .3f * size, .27f * size, col, Vector3.Up);
        Paint.At = frame;
    }

    private static float Sign(float x) => x < 0f ? -1f : 1f;

    /// <summary>A chain along a line of points. Every second link stands upright.</summary>
    private void Chain(System.Collections.Generic.IReadOnlyList<Vector3> line, float size, Color col, int from = 0, int to = int.MaxValue)
    {
        float pitch = 1.42f * size, wait = 0f;
        int n = 0;
        for (int i = 0; i + 1 < line.Count; i++)
        {
            var step = line[i + 1] - line[i];
            float length = step.Length();
            var way = step / length;
            for (; wait < length; wait += pitch, n++)
            {
                if (n < from || n >= to) continue;
                var side = Abs(way.Y) > .97f ? Vector3.Right : Vector3.Up.Cross(way).Normalized();
                if (n % 2 == 1) side = way.Cross(side);
                Link(new Transform3D(new Basis(side, way.Cross(side), way), line[i] + way * wait), size, col * Paint.Range(.86f, 1.1f));
            }
            wait -= length;
        }
    }

    // ---- the wardens ----------------------------------------------------------------------------
    /// <summary>Where the chain of a warden lies over the edge.</summary>
    private Vector3 Lip(int i)
    {
        if (i == 0) return new Vector3(Middle.X, Hollow.Wardens[0].Y - .5f, PierEnd + 2.7f);
        var at = Hollow.Wardens[i];
        var way = ((Middle - at) with { Y = 0 }).Normalized();
        // The last spot before the wall drops.
        for (float d = 5f; d < 16f; d += .25f)
        {
            var (here, next) = (On(at.X + way.X * d, at.Z + way.Z * d), On(at.X + way.X * (d + 1f), at.Z + way.Z * (d + 1f)));
            if (here.Y - next.Y > 1.25f) return here + Up(.3f);
        }
        return at;
    }

    private void Warden(int i)
    {
        var at = Hollow.Wardens[i];
        var stand = Facing(at, Middle);
        // The ground has given way a little under some of them.
        var lean = new[] { Vector2.Zero, new(.03f, .035f), new(-.02f, .055f), new(.045f, 0f), new(.02f, -.03f) }[i];
        var frame = stand * new Transform3D(Basis.FromEuler(new Vector3(lean.Y, 0, lean.X)).Scaled(Vector3.One * 1.4f), Vector3.Zero);
        var stone = new[] { Paint("a89f97"), Paint("a59a8c"), Paint("9b928f"), Paint("a3948d"), Paint("918b96") }[i];
        var sign = Sign(i);
        Paint.At = frame;
        Paint.Firm = true;
        Paint.Shaft(Up(-1.2f), Up(.45f), 3.15f, 3.05f, Grey, 12);
        Paint.Shaft(Up(.4f), Up(1f), 2.5f, 2.38f, Pale, 12);
        // The robe, with its folds, up to the shoulders.
        Loft(stone, 28, 7, (1f, 1.95f, 1.62f, 0, .075f), (2.5f, 1.62f, 1.36f, 0, .085f), (4.6f, 1.3f, 1.1f, 0, .06f), (6.2f, 1.34f, 1.02f, .02f, .035f), (7.25f, 1.82f, 1.04f, .02f, .01f),
            (7.8f, 1.36f, .9f, .06f, 0), (8.15f, .7f, .62f, .12f, 0));
        // The hood falls back into a point.
        Loft(stone * .94f, 14, 7, (7.7f, .92f, .82f, .1f, 0), (8.35f, 1.04f, .98f, .16f, .02f), (9.2f, 1f, 1f, .16f, .02f), (9.95f, .7f, .78f, -.02f, 0), (10.5f, .28f, .36f, -.42f, 0), (10.75f, .05f, .08f, -.78f, 0));
        Paint.Block(new Vector3(0, 1.4f, -1.4f), new Vector3(1.9f, 5.8f, .3f), stone * .84f, taper: .1f, rough: .02f);
        Paint.Firm = false;
        // Sash and hem in the colour of the sign.
        Paint.At = frame * new Transform3D(new Basis(Vector3.Right, -.085f), new Vector3(0, 6.35f, 1.12f)) * Panel(Vector3.Zero);
        Paint.Quad(new Vector3(-.36f, .02f, 0), new Vector3(.36f, .02f, 0), new Vector3(.5f, .02f, 4.3f), new Vector3(-.5f, .02f, 4.3f), sign * .62f);
        Paint.Quad(new Vector3(-.27f, .03f, .1f), new Vector3(.27f, .03f, .1f), new Vector3(.38f, .03f, 4.15f), new Vector3(-.38f, .03f, 4.15f), sign * .85f);
        for (int k = 0; k < 4; k++)
        {
            float y = .55f + k * 1.02f;
            Paint.Quad(new Vector3(0, .04f, y - .32f), new Vector3(.22f, .04f, y), new Vector3(0, .04f, y + .32f), new Vector3(-.22f, .04f, y), Gold * .85f);
        }
        // The mask: a gold ring, the dark, and a triangle. The keepers of the monastery wear the same one.
        Paint.At = frame * new Transform3D(new Basis(Vector3.Right, .1f), new Vector3(0, 8.83f, 1.17f)) * Panel(Vector3.Zero);
        Paint.Shaft(Up(-.3f), Up(.02f), .82f, .78f, stone * .7f, 18);
        Paint.Ring(Up(.03f), .77f, .15f, Gold, 24);
        Paint.Ring(Up(.032f), .62f, .62f, Ink, 24);
        Paint.Tri(new Vector3(0, .05f, .5f), new Vector3(-.4f, .05f, -.36f), new Vector3(.4f, .05f, -.36f), Chalk);
        // On the back, which is all that anyone coming from the land gets to see: the sign.
        Paint.At = frame * new Transform3D(new Basis(Vector3.Up, Pi), new Vector3(0, 5.55f, -1.58f)) * Panel(Vector3.Zero);
        Paint.Shaft(Up(-.12f), Up(.04f), 1.02f, .98f, Grey * .8f, 24);
        Paint.Ring(Up(.05f), .95f, .95f, Ink, 24);
        Paint.Ring(Up(.055f), .93f, .07f, Gold, 32, .2f);
        Emblem(i, .66f, sign, .06f);

        Detail($"Mantle{i + 1}", 320f, () =>
        {
            Paint.At = frame;
            // Folded shoulder capes, clasp and a different crest for each order.
            float spread = new[] { 1.94f, 1.79f, 2.08f, 1.88f, 2.12f }[i];
            float drop = new[] { .42f, .16f, .67f, .31f, .56f }[i];
            Loft(stone * .78f, 32, 8, (7f - drop, spread, 1.17f, .03f, .055f), (7.4f, spread * .94f, 1.09f, .03f, .04f), (7.96f, .94f, .91f, .12f, .01f));
            Loft(sign * .58f, 32, 8, (6.86f - drop, spread, 1.18f, .03f, .055f), (7.03f - drop, spread + .03f, 1.19f, .03f, .055f));
            Paint.At = frame * Panel(new(0, 7.11f, 1.24f));
            Paint.Shaft(Up(-.17f), Up(.025f), .39f, .34f, Bronze, 12);
            Paint.Ring(Up(.03f), .3f, .3f, Ink, 16);
            Emblem(i, .22f, sign, .046f);
            Paint.At = frame * Panel(new(0, 8.83f, 1.13f));
            for (int k = -i - 1; k <= i + 1; k++)
            {
                var d = Radial(-Pi / 2f + k * 1.45f / (i + 1));
                var w = d.Cross(Vector3.Up) * Min(.19f, .47f / (i + 1));
                var root = d * .74f;
                var peak = d * (k % 2 == 0 ? 1.31f : 1.08f) - Up(.21f);
                Paint.Tri(root - w, peak, root + Up(.06f), stone * .83f);
                Paint.Tri(root + w, peak, root + Up(.06f), sign * .78f);
            }
        });

        Paint.At = frame;
        // Two hands at chest height; one of them may lie on the heart.
        bool both = i is 2 or 3;
        float hold = both ? 0f : 1.02f;
        void Arm(int side, Vector3 hand)
        {
            var shoulder = new Vector3(side * 1.42f, 7.05f, .15f);
            var elbow = new Vector3(side * (1.56f + .09f * (i % 3)), 5.24f + .14f * (i % 2), .79f);
            Paint.Shaft(shoulder, elbow, .57f, .48f, stone * .97f, 10);
            Paint.Shaft(elbow, elbow.Lerp(hand, .72f), .47f, .54f, stone * .9f, 10);
            Paint.Shaft(elbow.Lerp(hand, .68f), elbow.Lerp(hand, .76f), .56f, .57f, sign * .66f, 10);
            Paint.Shaft(elbow.Lerp(hand, .76f), elbow.Lerp(hand, .8f), .57f, .51f, Bronze, 10);
            Paint.Shaft(elbow.Lerp(hand, .78f), hand, .25f, .215f, stone * 1.08f, 8);
            // Bend four fingers around the haft. The thumb lies across the knuckles.
            Paint.Block(hand - Up(.22f), new(.39f, .43f, .35f), stone, taper: .14f, rough: .022f);
            Paint.Shaft(hand - Up(.2f), hand + Up(.21f), .244f, .25f, stone, 8);
            for (int k = 0; k < 4; k++)
            {
                var knuckle = hand + new Vector3(side * .124f, .158f - k * .105f, .188f);
                var curl = knuckle + new Vector3(-side * (.246f - .012f * k), -.017f, .052f);
                Paint.Shaft(knuckle, curl, .075f, .064f, stone * 1.12f, 6);
                Paint.Shaft(curl, curl + new Vector3(-side * .098f, -.03f, -.096f), .065f, .046f, stone * .92f, 6);
            }
            Paint.Shaft(hand + new Vector3(side * .18f, .17f, .115f), hand + new Vector3(-side * .05f, .065f, .292f), .106f, .078f, stone * 1.16f, 7);
        }
        var grip = new Vector3(hold, 5.35f, 1.86f);
        Paint.Firm = true;
        Arm(1, i == 0 ? new Vector3(.36f, 5.6f, 1.5f) : both ? grip + Vector3.Right * .2f + Up(.32f) : grip);
        Arm(-1, i == 0 ? new Vector3(-.36f, 5.6f, 1.5f) : both ? grip - Vector3.Right * .2f - Up(.26f) : new Vector3(-.3f, 6.1f, 1.32f));
        Paint.Firm = false;

        // What they carry has gone green like an old bell.
        var metal = VaultKit.Pigment(new Color("4f8a7c").Lerp(Signs[i], .38f), 0f, .5f);
        void Hold(string part, Vector3 at_, Vector3 haft, Vector3 fingers, float scale)
        {
            var thing = WeaponKit.Make(part, this);
            thing.Transform = frame * new Transform3D(WeaponKit.Frame(haft, fingers).Scaled(Vector3.One * scale), at_);
            thing.MaterialOverride = metal;
            thing.VisibilityRangeEnd = 700f;
        }
        switch (i)
        {
            case 0:
                var kite = GD.Load<PackedScene>("res://assets/props/glider.glb").Instantiate<Node3D>();
                foreach (MeshInstance3D wing in kite.FindChildren("*", "MeshInstance3D", true, false)) wing.MaterialOverride = metal;
                Put(kite, frame * new Transform3D(Basis.FromEuler(new Vector3(-1.18f, Pi, 0)).Scaled(Vector3.One * 2.15f), new Vector3(0, 7.7f, -1.75f)));
                break;
            case 1:
                Vector3 Limb(float a) => new Vector3(hold, 5.35f + Sin(a) * 3.5f, 1.86f - 2.1f + Cos(a) * 2.1f);
                for (int k = 0; k < 10; k++)
                {
                    float a = Lerp(-1.3f, 1.3f, k / 10f), b = Lerp(-1.3f, 1.3f, (k + 1) / 10f);
                    Paint.Beam(Limb(a), Limb(b), .24f - .012f * Abs(k - 4.5f), .34f, Paint("5f8f63"), Vector3.Right);
                }
                Paint.Shaft(Limb(-1.3f), Limb(1.3f), .035f, .035f, Gold, 4);
                break;
            case 2: Hold("Axe", grip, Vector3.Down, Vector3.Back, 5.6f); break;
            case 3: Hold("Greatsword", grip, Vector3.Down, Vector3.Right, 3.15f); break;
            default: Hold("Spear", grip, Vector3.Up, Vector3.Back, 4.3f); break;
        }
        Paint.At = stand;
        // Fragments and offerings at its feet.
        for (int k = 0; k < 7; k++)
        {
            float a = Paint.Range(0, Tau), r = Paint.Range(4.7f, 6.8f);
            var p = stand * (Radial(a) * r);
            if (Sin(a) > .4f && Abs(Cos(a)) < .5f) continue;
            Paint.Boulder(stand.AffineInverse() * On(p.X, p.Z), Paint.Range(.16f, .46f), stone * .9f, .7f, .1f, 2, 6);
        }
        Flush($"Warden{i + 1}", 1100f);

        // The eye in the mask burns as long as the warden holds.
        var eye = new MeshInstance3D
        {
            Name = $"Eye{i + 1}", Mesh = new SphereMesh { Radius = .15f, Height = .3f, RadialSegments = 10, Rings = 5, Material = VaultKit.Pigment(Signs[i], 3f) }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        Put(eye, frame * new Transform3D(Basis.Identity, new Vector3(0, 8.94f, 1.2f)));
        Put(new Tablet { Name = $"Word{i + 1}", Text = Words[i] }, Settled(stand * new Vector3(4.4f, 0, 2.6f), stand.Basis));

        // Its end of the chain: a ring in the pedestal, then links over the ground to the edge.
        var lip = Lip(i);
        Paint.At = Transform3D.Identity;
        if (i > 0)
        {
            var ring = frame * new Vector3(0, .85f, 2.75f);
            Paint.Firm = true;
            var line = new System.Collections.Generic.List<Vector3> { ring };
            for (int k = 1; k < 8; k++)
            {
                var p = ring.Lerp(lip, k / 8f);
                line.Add(new Vector3(p.X, Max(Land.HeightAt(p.X, p.Z) + .27f, k == 1 ? ring.Y - .5f : -99f), p.Z));
            }
            line.Add(lip);
            Chain(line, 1.12f, Iron);
            Paint.Firm = false;
            Flush($"ChainFoot{i + 1}", 260f);
            Paint.At = frame;
            Paint.Block(new Vector3(0, .3f, 2.45f), new Vector3(1.5f, 1.05f, .8f), Bronze * .8f, taper: .1f, rough: .02f);
            Flush($"ChainRing{i + 1}", 260f);
            // What it leaves behind: a groove that it has worn into the ground, wider towards the edge.
            for (int k = 1; k + 1 < line.Count; k++)
            {
                var (a, b) = (line[k], line[k + 1]);
                var side = (b - a).Cross(Vector3.Up).Normalized();
                for (int s = 0; s < 4; s++)
                {
                    Vector3 p = a.Lerp(b, s / 4f), q = a.Lerp(b, (s + 1) / 4f);
                    float w = .34f + .05f * k + Paint.Range(-.06f, .06f), v = .34f + .05f * k + Paint.Range(-.06f, .06f);
                    Vector3 G(Vector3 r, float o) => On(r.X + side.X * o, r.Z + side.Z * o) + Up(.045f);
                    Paint.Quad(G(p, -w), G(p, w), G(q, v), G(q, -v), Night * Paint.Range(.7f, 1.1f));
                    if (s % 2 == 0) Paint.Boulder(G(p, (k % 2 == 0 ? 1f : -1f) * (w + .2f)), Paint.Range(.08f, .2f), Pale * .8f, .7f, 0f, 2, 5);
                }
            }
            Flush($"ChainTrace{i + 1}", 220f).Visible = false;
        }
    }

    private Transform3D Settled(Vector3 p, Basis turn) => new(turn, On(p.X, p.Z));

    // ---- the pier and the row of seals ----------------------------------------------------------
    private const float PierStart = 414f, PierEnd = 450f, FirstSeal = 421.5f, SealStep = 5f;

    /// <summary>
    /// A stone pier straight out over the hole. Five arches stand on it, one behind the other, with a seal in each. One
    /// throw from its foot can pass through all of them, if it is the right weapon.
    /// </summary>
    private void Pier()
    {
        float deck = Hollow.Wardens[0].Y + .12f, x0 = Middle.X;
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        for (float z = PierStart; z < PierEnd; z += 1.5f)
            foreach (int side in new[] { -1, 1 })
                Paint.Block(new Vector3(x0 + side * 1.32f, deck - .95f, z + .75f), new Vector3(2.62f, .95f + Paint.Range(-.012f, .012f), 1.47f), Pale * Paint.Range(.72f, .92f), rough: .012f);
        // The round end, open to the south.
        Paint.Shaft(new Vector3(x0, deck - 1.6f, PierEnd), new Vector3(x0, deck, PierEnd), 3.6f, 3.5f, Pale * .84f, 24);
        for (int i = 0; i < 18; i++)
        {
            float a = i * Tau / 18f, south = Abs(AngleDifference(a, Pi / 2f)), north = Abs(AngleDifference(a, -Pi / 2f));
            if (south < .5f || north < .85f) continue;
            Paint.Block(new Vector3(x0, deck - .05f, PierEnd) + Radial(a) * 3.25f, new Vector3(.45f, Paint.Range(.7f, .9f), 1.1f), Grey * Paint.Range(.8f, 1f), -a);
        }
        foreach (int side in new[] { -1, 1 })
            for (float z = PierStart + .8f; z < PierEnd - 2.6f; z += 1.62f)
            {
                if (Paint.Pick(7) == 0) continue;      // some have fallen
                Paint.Block(new Vector3(x0 + side * 2.5f, deck - .1f, z), new Vector3(.36f, Paint.Range(.5f, .62f), 1.5f), Grey * Paint.Range(.78f, .98f), rough: .02f);
            }
        // Two pairs of pillars, and one wide arch between them. The ledge passes below.
        foreach (float z in new[] { 423f, 447f })
            foreach (int side in new[] { -1, 1 })
            {
                float foot = Hollow.Floor;
                for (int k = 0; k < 9; k++) foot = Max(foot, Min(deck, Land.HeightAt(x0 + side * 1.6f + (k % 3 - 1) * 1.1f, z + (k / 3 - 1) * 1.1f)));
                foot -= 2.5f;
                float high = deck - .9f - foot;
                int n = Max(1, RoundToInt(high / 4.2f));
                for (int k = 0; k < n; k++)
                {
                    float wide = Lerp(2.5f, 1.7f, (foot + (k + .5f) * high / n - Hollow.Floor) / (deck - Hollow.Floor));
                    Paint.Block(new Vector3(x0 + side * 1.6f, foot + k * high / n, z), new Vector3(wide, high / n + .03f, wide + .3f), Grey * Paint.Range(.7f, .86f), taper: .03f, rough: .04f);
                    Paint.Block(new Vector3(x0 + side * 1.6f, foot + (k + 1) * high / n - .28f, z), new Vector3(wide + .28f, .3f, wide + .6f), Pale * .8f, rough: .03f);
                }
            }
        const float half = 11f;
        for (int i = 0; i < 19; i++)
        {
            float a = Pi * (i + .5f) / 19f;
            var out_ = new Vector3(0, Sin(a) * .93f, Cos(a));
            var p = new Vector3(x0, deck - 2.1f - half * .93f, 435f) + out_ * half;
            var along = new Vector3(0, Cos(a), -Sin(a));
            Paint.Beam(p - along * .95f, p + along * .95f, 4.6f, 1.15f, Pale * Paint.Range(.66f, .86f), Vector3.Right);
            // The wall above the arch.
            float under = p.Y + .4f, room = deck - .95f - under;
            if (room > .5f) Paint.Block(new Vector3(x0, under, p.Z), new Vector3(4.2f, room, half * 2f * Sin(a) * Pi / 19f + .35f), Grey * Paint.Range(.68f, .8f), rough: .02f);
        }
        // The five arches.
        for (int i = 0; i < 5; i++)
        {
            float z = FirstSeal + i * SealStep;
            foreach (int side in new[] { -1, 1 })
            {
                Paint.Block(new Vector3(x0 + side * 2.32f, deck - .3f, z), new Vector3(.86f, .95f, 1.05f), Grey, rough: .02f);
                Paint.Block(new Vector3(x0 + side * 2.32f, deck + .6f, z), new Vector3(.62f, 4.55f, .72f), Pale * Paint.Range(.86f, 1f), taper: .1f, rough: .015f);
                Paint.Block(new Vector3(x0 + side * 2.32f, deck + 5.1f, z), new Vector3(.92f, .34f, 1f), Grey, rough: .015f);
                Paint.Beam(new Vector3(x0 + side * 2.62f, deck + 5.62f, z), new Vector3(x0, deck + 6.75f, z), .82f, .5f, Pale * .95f, Vector3.Back);
            }
            Paint.Firm = false;
            Paint.Beam(new Vector3(x0 - 2.5f, deck + 5.55f, z), new Vector3(x0 + 2.5f, deck + 5.55f, z), .3f, .24f, Bronze);
            foreach (int face in new[] { -1, 1 })
            {
                // The sign above each seal, on both sides.
                Paint.At = new Transform3D(new Basis(Vector3.Up, face > 0 ? 0 : Pi), new Vector3(x0, deck + 6.35f, z + face * .43f)) * Panel(Vector3.Zero);
                Paint.Ring(Vector3.Zero, .52f, .52f, Ink, 18);
                Paint.Ring(Up(.01f), .52f, .07f, Gold, 18);
                Emblem(i, .34f, Sign(i), .02f);
                Paint.At = Transform3D.Identity;
            }
            foreach (int side in new[] { -1, 1 })
                Paint.Block(new Vector3(x0 + side * 1.98f, deck + 1.2f, z), new Vector3(.03f, 3.2f, .3f), Sign(i) * .7f, rough: 0);
            Paint.Firm = true;
        }
        Paint.Firm = false;
        // Where to stand, and a line that shows where to aim.
        var stand = new Vector3(x0, deck, 411.6f);
        Paint.Shaft(stand - Up(.5f), stand + Up(.02f), 2.9f, 2.8f, Pale, 24);
        Paint.Seal(stand + Up(.035f), 2.5f, false);
        for (float z = PierStart + .4f; z < PierEnd - 1f; z += 1.5f) Paint.Block(new Vector3(x0, deck, z), new Vector3(.12f, .02f, .9f), Bronze, rough: 0);
        Paint.Ring(new Vector3(x0, deck + .02f, PierEnd), 2.3f, .16f, Bronze, 28, .2f);
        Paint.At = new Transform3D(Basis.Identity, new Vector3(x0, deck + .03f, PierEnd));
        Emblem(0, 1.3f, Sign(0));
        Paint.At = Transform3D.Identity;
        // The first warden's chain is fastened under the end of the pier.
        Paint.Block(new Vector3(x0, deck - 2.5f, PierEnd + 2.5f), new Vector3(1.6f, 1.2f, 1.3f), Bronze * .8f, rough: .02f);
        Flush("Pier", 1100f);

        var row = new SealRow { Name = "SealRow", Step = SealStep };
        for (int i = 0; i < 5; i++)
        {
            Paint.At = Panel(Vector3.Zero);
            SealFace(i);
            Paint.At = new Transform3D(new Basis(Vector3.Up, Pi), Vector3.Zero) * Panel(Vector3.Zero);
            SealFace(i);
            Paint.At = Transform3D.Identity;
            row.Faces[i] = Paint.Bake(Material);
        }
        Put(row, new Transform3D(Basis.Identity, new Vector3(x0, deck, FirstSeal)));
        Put(new Checkpoint { Name = "PierRest", Size = new Vector3(8, 4, 7) }, new Transform3D(new Basis(Vector3.Up, Pi), stand + Up(.06f)));
        Put(new Tablet { Name = "PierWord", Text = "Five hold the ground shut. All of them in one breath, or none." }, new Transform3D(new Basis(Vector3.Up, -2.5f), On(x0 + 3.9f, 410f)));
    }

    /// <summary>One side of a hanging seal, around the origin.</summary>
    private void SealFace(int i)
    {
        Paint.Shaft(Up(0), Up(.09f), SealRow.Radius, SealRow.Radius - .06f, Bronze * .82f, 28);
        Paint.Ring(Up(.1f), SealRow.Radius - .1f, .1f, Gold, 28);
        Paint.Ring(Up(.1f), SealRow.Radius - .2f, SealRow.Radius - .2f, Ink, 28);
        for (int k = 0; k < 12; k++)
        {
            var d = Radial(k * Tau / 12f);
            var w = d.Cross(Vector3.Up) * .055f;
            Paint.Tri(d * .82f - w + Up(.11f), d * .82f + w + Up(.11f), d * (k % 3 == 0 ? 1.02f : .94f) + Up(.11f), Gold);
        }
        Emblem(i, .66f, Sign(i), .115f);
    }

    // ---- what the hole has swallowed ------------------------------------------------------------
    /// <summary>The road from the toll house to the old farm once ran right across. Both ends still lead to the edge.</summary>
    private void OldRoad()
    {
        Paint.At = Transform3D.Identity;
        Vector2 from = new(420, 604), to = new(722, 372), way = (to - from).Normalized(), side = new(-way.Y, way.X);
        foreach (int end in new[] { 1, -1 })
        {
            // Outwards from the edge the stones get fewer.
            var edge = Vector2.Zero;
            for (float s = 0; s < 381f; s += .5f)
            {
                var p = from + way * s;
                var off = p - Land.SinkCenter;
                if ((off.Dot(way) > 0) != (end < 0) || off.Length() < Hollow.RimAt(RadToDeg(off.Angle())) + .8f) continue;
                edge = p;
                if (end < 0) break;
            }
            for (int i = 0; i < 38; i++)
                for (int k = -1; k <= 1; k++)
                {
                    if (Paint.Range(0, 1) < i / 44f + (Abs(k) - .4f) * .16f) continue;
                    var p = edge - way * end * (i * 1.22f + Paint.Range(-.12f, .12f)) + side * (k * 1.12f + Paint.Range(-.12f, .12f));
                    if (Land.Sample(Land.B, 0, p.X, p.Y) > .4f) continue;
                    var foot = On(p.X, p.Y);
                    var up = Land.NormalAt(p.X, p.Y);
                    if (up.Y < .8f) continue;
                    // The last ones already tip over the edge.
                    float sag = i < 2 ? .16f : .03f;
                    Paint.At = new Transform3D(new Basis(new Quaternion(Vector3.Up, up)) * Basis.FromEuler(new Vector3(Paint.Range(-sag, sag), Atan2(-way.Y, way.X) + Paint.Range(-.07f, .07f), Paint.Range(-sag, sag))), foot);
                    Paint.Block(Up(-.2f), new Vector3(1.1f, .27f, 1.02f), Pale * Paint.Range(.6f, .82f), rough: .035f);
                }
            Paint.At = Transform3D.Identity;
            // Milestones on both sides of the last piece.
            foreach (int k in new[] { -1, 1 })
            {
                var p = edge - way * end * 9f + side * k * 2.6f;
                Paint.Firm = true;
                Paint.Menhir(On(p.X, p.Y), new Vector3(.62f, k * end > 0 ? 1.7f : 1.05f, .5f), Paint.Range(0, 3), Grey, .07f, .1f);
                Paint.Firm = false;
            }
        }
        Flush("OldRoad", 300f);
    }

    /// <summary>Half a house. The other half went down with the ground it stood on.</summary>
    private void EdgeHouse()
    {
        var edge = OnRim(331f, 3.4f);
        Paint.At = Facing(edge - Up(.1f), Middle);
        // The edge runs across at z = 3.4. Everything beyond hangs in the air or is gone.
        const float x1 = 3.4f, back = -4.2f, high = 3f;
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -1.2f, back / 2f + .6f), new Vector3(7.4f, 1.3f, 6.1f), Grey * .8f);
        void Wall(Vector3 a, Vector3 b, System.Func<float, float> top)
        {
            var run = b - a;
            float length = run.Length(), yaw = Atan2(-run.Z, run.X);
            int n = RoundToInt(length / .8f);
            for (int i = 0; i < n; i++)
            {
                float t = (i + .5f) / n, h = top(t);
                if (h < .15f) continue;
                Paint.Block(a.Lerp(b, t), new Vector3(length / n + .02f, h, .34f), Lime * Paint.Range(.78f, .95f), yaw, rough: .03f);
            }
        }
        Wall(new Vector3(-x1, .05f, back), new Vector3(x1, .05f, back), t => Abs(t - .3f) < .1f ? .9f : high);
        Wall(new Vector3(-x1, .05f, back), new Vector3(-x1, .05f, 3.2f), t => Lerp(high, .5f, Clamp(t * 1.9f - .8f, 0, 1)));
        Wall(new Vector3(x1, .05f, back), new Vector3(x1, .05f, 3.4f), t => t is > .28f and < .42f ? 0 : Lerp(high, .3f, Clamp(t * 1.6f - .5f, 0, 1)));
        // The chimney is the last thing that stands.
        Paint.Block(new Vector3(-x1 + 1f, 0, back + .5f), new Vector3(1.5f, 2.2f, 1.1f), Grey);
        Paint.Block(new Vector3(-x1 + 1f, 2.1f, back + .4f), new Vector3(.95f, 4.1f, .8f), Grey * .9f, taper: .15f);
        Paint.Block(new Vector3(-x1 + 1f, 6.1f, back + .4f), new Vector3(1.05f, .22f, .9f), Pale);
        for (int i = 0; i < 11; i++)
        {
            // Floorboards. Some reach out over the edge.
            float x = -x1 + .5f + i * .64f, end = 1.4f + (i * 7 % 5) * .62f;
            Paint.Beam(new Vector3(x, .1f, back + .3f), new Vector3(x + Paint.Range(-.03f, .03f), .1f - Max(0, end - 2.4f) * .13f, end), .6f, .1f, Pine * Paint.Range(.7f, 1f), Vector3.Right);
        }
        Paint.Firm = false;
        // Timber frame and what is left of the roof.
        foreach (int side in new[] { -1, 1 })
        {
            Paint.Block(new Vector3(side * x1, 0, back), new Vector3(.4f, high + .1f, .4f), Tar);
            Paint.Beam(new Vector3(side * x1, high, back - .3f), new Vector3(side * x1, high - .1f, side < 0 ? .6f : -.6f), .3f, .28f, Tar);
        }
        Paint.Beam(new Vector3(-x1 - .3f, high, back), new Vector3(x1 + .3f, high, back), .3f, .28f, Tar);
        Paint.Beam(new Vector3(0, high + 2.5f, back - .5f), new Vector3(0, high + 2.1f, .5f), .26f, .28f, Tar);
        for (int k = 0; k < 4; k++)
            foreach (int side in new[] { -1, 1 })
            {
                float z = back - .2f + k * 1.25f;
                if (k == 3 && side > 0) continue;
                var ridge = new Vector3(0, high + 2.5f - k * .12f, z);
                var eave = new Vector3(side * (x1 + .45f), high - .15f, z + Paint.Range(-.1f, .1f));
                Paint.Beam(ridge, eave, .17f, .2f, Tar);
                if (k > 1) continue;
                // What is left of the tiles still bears.
                Paint.Firm = true;
                for (int j = 0; j < 7; j++)
                    if (Paint.Pick(9) > k * 3) Paint.Beam(ridge.Lerp(eave, j / 7f) + new Vector3(0, .16f, .64f), ridge.Lerp(eave, (j + 1.12f) / 7f) + new Vector3(0, .22f, .64f), 1.24f, .1f, Tile * Paint.Range(.75f, 1.05f), Vector3.Back);
                Paint.Firm = false;
            }
        // A table is still laid.
        Paint.Firm = true;
        Paint.Block(new Vector3(1.1f, .15f, -2.3f), new Vector3(.16f, .72f, .16f), Pine);
        Paint.Block(new Vector3(1.1f, .85f, -2.3f), new Vector3(1.7f, .1f, .95f), Pine * 1.1f, .12f);
        Paint.Firm = false;
        foreach (float x in new[] { .7f, 1.5f }) Paint.Shaft(new Vector3(x, .95f, -2.2f), new Vector3(x, 1.02f, -2.2f), .12f, .16f, Chalk, 8);
        Paint.Firm = true;
        Paint.Block(new Vector3(.2f, .15f, -2.9f), new Vector3(.5f, .48f, .5f), Pine * .8f, .5f);
        Paint.Firm = false;
        Detail("BrokenGable", 220f, () =>
        {
            // Lime plaster between the timbers and a shutter hanging from one hinge.
            Paint.Tri(new(-x1, high, back), new(x1, high, back), new(0, high + 2.44f, back), Lime * .78f);
            foreach (int side in new[] { -1, 1 })
            {
                Paint.Beam(new(side * x1, high, back - .22f), new(0, high + 2.52f, back - .22f), .18f, .2f, Tar);
                Paint.Beam(new(side * 1.68f, high, back - .22f), new(0, high + 1.84f, back - .22f), .11f, .12f, Pine);
                for (int j = 0; j < 5; j++)
                {
                    float z = back + j * .84f;
                    var foot = new Vector3(side * 3.58f, .02f, z);
                    float h = j == 4 ? (side > 0 ? 1.96f : 2.78f) : 3f;
                    if (j != 3 || side < 0) Paint.Beam(foot, foot + Up(h), .14f, .15f, Tar);
                    if ((side < 0 || j != 2 && j != 3) && j < 4) Paint.Beam(foot + Up(.44f), foot + new Vector3(0, h - .2f, .78f), .1f, .11f, Pine);
                }
                // Broken coping follows the crumbling plaster down to the edge.
                for (int j = 5; j < 9; j++)
                {
                    float z = back + (j + .5f) * (side < 0 ? 7.4f / 9 : .76f);
                    float t = (j + .5f) / (side < 0 ? 9 : 10);
                    float y = side < 0 ? Lerp(high, .5f, Clamp(t * 1.9f - .8f, 0, 1)) : Lerp(high, .3f, Clamp(t * 1.6f - .5f, 0, 1));
                    var start = new Vector3(side * x1, y + .05f, z - .32f);
                    Paint.Beam(start + Up(.24f), start + new Vector3(.03f, -.12f, .72f), .41f, .21f, Lime * .73f, Vector3.Right);
                    for (int n = 0; n < 4; n++)
                        Paint.Block(new(side * (x1 + .17f), Paint.Range(.16f, y - .07f), z + Paint.Range(-.3f, .3f)),
                            new(.075f, .11f, .26f), Tile * Paint.Range(.79f, 1.32f), rough: .02f);
                }
                for (int j = 0; j < 7; j++)
                {
                    float t = (j + .5f) / 7;
                    var a = new Vector3(side * t * 3.85f, high + 2.47f - t * 2.65f, back - .54f);
                    Paint.Beam(a, a + new Vector3(0, -.29f, Paint.Range(2.56f, 4.42f)), .65f, .064f, Pine * Paint.Range(.56f, .94f), new Vector3(side, -.69f, 0));
                }
                Paint.Beam(new(side * 3.42f, .86f, -.38f), new(side * 3.4f, 1.66f, 1.54f), .18f, .22f, Tar);
            }
            Paint.Beam(new(0, high, back - .22f), new(0, high + 2.41f, back - .22f), .18f, .18f, Tar);
            foreach (float x in new[] { -1.94f, -.35f })
                Paint.Block(new(x, .9f, back), new(.14f, 2.13f, .48f), Tar, rough: .008f);
            Paint.Block(new(-1.14f, .88f, back), new(1.83f, .13f, .59f), Pine, rough: .012f);
            for (int j = 0; j < 4; j++)
            {
                var foot = new Vector3(-1.88f + j * .19f, .93f - j * .022f, back - .29f);
                Paint.Beam(foot, foot + new Vector3(.13f, 1.65f, -.15f), .18f, .07f, Paint("38625a") * Paint.Range(.72f, 1.1f));
            }
            for (int k = 0; k < 7; k++)
                Paint.Block(new(-2.39f, 3.1f + k * .45f, back + .38f), new(1.02f - k * .02f, .08f, .89f - k * .02f), Basalt);
        });
        Flush("EdgeHouse", 480f);
        // The fence goes on where the garden no longer does.
        Paint.At = Transform3D.Identity;
        Vector3? last = null;
        for (int i = 0; i < 9; i++)
        {
            var p = OnRim(338f + i * 1.15f, 12.5f - i * 1.62f);
            if (i > 7) p = OnRim(338f + 7 * 1.15f, 1.2f) + (OnRim(347f, -2f) with { Y = 0 } - OnRim(346f, 1.2f) with { Y = 0 }) * .6f - Up(.9f);
            var lean = Vector3.Up * 1.15f + (Middle - p with { Y = Middle.Y }).Normalized() * i * .06f;
            Paint.Beam(p - Up(.3f), p + lean, .14f, .14f, Tar);
            if (last is { } q)
                foreach (float h in new[] { .45f, .9f }) Paint.Beam(q + Up(h), p + lean * (h / 1.15f), .1f, .05f, Pine * Paint.Range(.7f, 1f));
            last = p;
        }
        Flush("EdgeFence", 160f);
        var jar = Facing(edge, Middle) * new Vector3(2.5f, 0, -3.4f);
        Put(new Urn(), new Transform3D(Basis.Identity, On(jar.X, jar.Z)));
        Put(new Keepsake { Name = "Shard1", Id = "shard_1", Lift = .97f, Floats = false }, Facing(edge - Up(.1f), Middle) * new Transform3D(new Basis(Vector3.Up, .4f), new Vector3(1.1f, 0, -2.42f)));
    }

    /// <summary>Planks where a crack cuts through the road to the lake.</summary>
    private void Crossing()
    {
        Vector3 a = On(581.6f, 570.6f), b = On(591.8f, 573.6f);
        var way = (b - a) with { Y = 0 };
        var side = Vector3.Up.Cross(way).Normalized();
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        foreach (float k in new[] { -.86f, -.29f, .29f, .86f })
            Paint.Beam(a + side * k + Up(.05f) + way * Paint.Range(-.04f, .02f), b + side * k + Up(.05f) + way * Paint.Range(-.02f, .04f), .54f, .13f, Pine * Paint.Range(.78f, 1.05f), side);
        Paint.Firm = false;
        foreach (float t in new[] { .12f, .5f, .88f }) Paint.Beam(a.Lerp(b, t) - side * 1.2f - Up(.06f), a.Lerp(b, t) + side * 1.2f - Up(.06f), .2f, .12f, Tar);
        foreach (int k in new[] { -1, 1 })
            foreach (var p in new[] { a, b })
            {
                Paint.Shaft(p + side * k * 1.5f - Up(.5f), p + side * k * 1.5f + Up(1.5f), .09f, .07f, Tar, 6);
                Paint.Shaft(p + side * k * 1.5f + Up(1.45f), p + side * k * 1.5f + Up(1.62f), .12f, .1f, Paint("b83c2c"), 6);
            }
        Flush("Crossing", 220f);
    }

    private void RimDebris()
    {
        // Fallen boundary stones and roots exposed by the cracks, in clumps between the statues.
        for (int i = 0; i < 42; i++)
        {
            float angle = i * 360f / 42 + Paint.Range(-2f, 2f);
            var at = OnRim(angle, Paint.Range(5f, 23f));
            if (Abs(at.X - Middle.X) < 7 || at.DistanceTo(Hollow.Lip) < 12 || at.DistanceTo(Hollow.Ledges[0][0]) < 10 ||
                System.Array.Exists(Hollow.Wardens, w => w.DistanceTo(at) < 9)) continue;
            for (int k = 0; k < 9; k++)
            {
                var q = at + Radial(angle + k * 2.4f) * Paint.Range(.3f, 4.3f);
                var base_ = On(q.X, q.Z);
                if (Abs(base_.Y - at.Y) > 1.2f) continue;
                Paint.Boulder(base_, Paint.Range(.16f, .69f), Grey * Paint.Range(.49f, .86f), .48f, 0, 2, 6);
                if (k % 3 == 0)
                {
                    var rise = base_ + Up(Paint.Range(.25f, .7f));
                    Paint.Shaft(base_, rise, .11f, .075f, Tar, 5);
                    Paint.Shaft(rise, rise + Radial(k + angle) * .62f + Up(.21f), .08f, .008f, Tar, 5);
                }
            }
            // The stones that still stand are in the way. One steps over the rubble.
            Paint.Firm = true;
            if (i % 3 == 0) Paint.Menhir(at, new(1.16f, Paint.Range(1.1f, 2.36f), .62f), angle, Grey * .75f, .48f, 0f);
            Paint.Firm = false;
        }
    }

    private void Foes()
    {
        Vector3[] Around(params (float X, float Z)[] spots) => System.Array.ConvertAll(spots, p => On(p.X, p.Z));
        PackedScene Scene(string name) => GD.Load<PackedScene>($"res://scenes/{name}.tscn");
        Put(new Den { Name = "EdgeFoes", Foe = Scene("Clinker"), Spots = Around((637f, 417f), (644f, 425f)) }, new Transform3D(Basis.Identity, On(640f, 420f)));
        var low = Hollow.Ledges[1];
        Put(new Den { Name = "LedgeFoes", Foe = Scene("Whistler"), Spots = new[] { low[low.Length / 2] }, Wake = 44f, Sleep = 70f }, new Transform3D(Basis.Identity, low[low.Length / 2]));
        Put(new Den { Name = "FloorFoes", Foe = Scene("Clinker"), Spots = Around((573f, 498f), (556f, 462f)), Wake = 46f, Sleep = 74f }, new Transform3D(Basis.Identity, Middle));
    }
}
