using Godot;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// Section 5, squares I1 to K4: the forest. In its middle stands the Elder Root, on the mound that hides the Overgrown
/// Crypt, and holds its door shut. A way of rope bridges leads to it above the crowns, from the camp of the woodcutters.
/// The ground comes from tools/world_wood.py. The crypt is in Rootwood.Crypt.cs, everything on the ground around it in
/// Rootwood.Trails.cs.
/// </summary>
public partial class Rootwood : Section
{
    private static readonly Color Grey = Paint("8f8d80"), Pale = Paint("c6bea4"), Slate = Paint("5f655f"), Bark = Paint("6d5140"), Old = Paint("574436"), Pine = Paint("996439"), Tar = Paint("4b3a2f"), Rope = Paint("c4ac7c"),
        Moss_ = Paint("5d7a37"), Leaf = Paint("3f7d57"), LeafB = Paint("4f9059"), LeafC = Paint("6aa355"), Ink = Paint("142133"), Indigo = Paint("214457"), Jade = Paint("38998b"), Teal = Paint("257475"), Night = Paint("17151c"), Iron = Paint("40414b"), Bone = Paint("e6dcc2");
    private static Color Red => TheSink.Signs[3].SrgbToLinear();

    // [texts]
    private const string Painting = "The fourth warden stands among trees that grow out of his sleeves. Their roots hold a door shut. The hands on it push from the other side.";
    private const string Below = "Pale roots, as thick as wrists. They shrink from the flame, but behind each of them waits the next.";
    private const string BelowNow = "Pale roots, as thick as wrists. They shrink from the flame, and nothing waits behind them any more. Cold air comes through the arch.";
    private const string BelowCord = "A cord with the sign of an axe is wound around the lamp and its wheel. It leads up through the wall, towards the lake. Somebody there has not let go yet.";
    private const string Hatch = "A stone slab beside the road, pushed aside from below. Under it a stair, and the smell of cold wax.";
    private const string Tally = "Notches in the post, one for every tree. The last one is only half cut, and somebody has filled it with wax.";
    private const string Hoof = "Two hooves are cut into the stone, close together. Whoever stood here stood still for a long time.";
    // [/texts]

    private Land.Grove Wood => Land.Wood;

    protected override void Raise()
    {
        Elder();
        CanopyWay();
        Crypt();
        Nave();
        OldRoad();
        Clearing();
        HollowGiant();
        Knots();
        Hunters();
    }

    // ---- tools ----------------------------------------------------------------------------------
    /// <summary>The ground, or the mound over the round room.</summary>
    private Vector3 Top(float x, float z)
    {
        var roof = System.Array.Find(Land.Roofs, r => r.Name == "Crypt");
        int i = FloorToInt(x) - roof.X, j = FloorToInt(z) - roof.Z;
        if (i < 0 || j < 0 || i >= roof.Width - 1 || j >= roof.Depth - 1) return On(x, z);
        float u = x - FloorToInt(x), v = z - FloorToInt(z);
        float H(int a, int b) => roof.Heights[b * roof.Width + a];
        return new Vector3(x, Lerp(Lerp(H(i, j), H(i + 1, j), u), Lerp(H(i, j + 1), H(i + 1, j + 1), u), v), z);
    }

    /// <summary>A smooth line through some points.</summary>
    private static Vector3[] Curve(int steps, params Vector3[] p)
    {
        var line = new Vector3[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps * (p.Length - 1);
            int k = Min(p.Length - 2, (int)t);
            line[i] = p[k].CubicInterpolate(p[k + 1], k > 0 ? p[k - 1] : 2f * p[0] - p[1], k + 2 < p.Length ? p[k + 2] : 2f * p[^1] - p[^2], t - k);
        }
        return line;
    }

    /// <summary>
    /// Something that has grown along a line: a trunk, a limb, a root. r: its radius from 0 to 1. ribs: how deep the
    /// folds in its bark are, as a share. moss: how much of it is green on the upper side.
    /// </summary>
    private void Tube(Vector3[] line, System.Func<float, float> r, Color col, int sides = 8, float ribs = 0f, int folds = 5, float moss = .3f)
    {
        var rings = new Vector3[line.Length, sides];
        var side = Vector3.Zero;
        for (int i = 0; i < line.Length; i++)
        {
            var way = (line[Min(i + 1, line.Length - 1)] - line[Max(i - 1, 0)]).Normalized();
            side = i == 0 ? way.Cross(Abs(way.Y) < .9f ? Vector3.Up : Vector3.Right).Normalized() : (side - way * side.Dot(way)).Normalized();
            var up = way.Cross(side);
            float t = i / (line.Length - 1f), wide = r(t);
            for (int j = 0; j < sides; j++)
            {
                float a = j * Tau / sides;
                rings[i, j] = line[i] + (side * Cos(a) + up * Sin(a)) * wide * (1f + ribs * Cos(a * folds + t * 2.6f));
            }
        }
        for (int i = 0; i + 1 < line.Length; i++)
        {
            var middle = (line[i] + line[i + 1]) / 2f;
            for (int j = 0; j < sides; j++)
            {
                int k = (j + 1) % sides;
                float valley = ribs > 0f ? .82f + .2f * Cos((j + .5f) * Tau / sides * folds + i / (line.Length - 1f) * 2.6f) : 1f;
                var tint = col * (valley * Paint.Range(.86f, 1.08f));
                float lie = ((rings[i, j] + rings[i + 1, k]) / 2f - middle).Normalized().Y;
                if (lie > .35f && Paint.Range(0, 1) < moss * (.4f + lie)) tint = tint.Lerp(Moss_ * Paint.Range(.8f, 1.25f), .7f);
                Paint.Face(rings[i, j], rings[i, k], rings[i + 1, k], middle, tint);
                Paint.Face(rings[i, j], rings[i + 1, k], rings[i + 1, j], middle, tint);
            }
        }
        if (r(1f) < .03f) return;
        for (int j = 0; j < sides; j++) Paint.Face(rings[line.Length - 1, j], rings[line.Length - 1, (j + 1) % sides], line[^1], line[^2], Pale * .8f);
    }

    /// <summary>Steps around a trunk or in a shaft, from r0 to r1 metres off its axis. What carries the hero is a smooth ramp.</summary>
    private void Spiral(Vector3 axis, float r0, float r1, float y0, float y1, float a0, float a1, System.Func<int, Color> col, float thick = .12f, bool rail = true)
    {
        Vector3 P(float t, float r) => axis with { Y = Lerp(y0, y1, t) } + Radial(Lerp(a0, a1, t)) * r;
        const int parts = 44;
        for (int i = 0; i < parts; i++)
        {
            float t = i / (float)parts, u = (i + 1f) / parts;
            Paint.Barrier(P(t, r0), P(t, r1), P(u, r1));
            Paint.Barrier(P(t, r0), P(u, r1), P(u, r0));
        }
        bool firm = Paint.Firm;
        Paint.Firm = false;
        int steps = CeilToInt(Abs(y1 - y0) / .27f);
        for (int i = 0; i < steps; i++)
        {
            float t = (i + .5f) / steps, wide = Abs(a1 - a0) / steps * (r0 + r1) / 2f * 1.12f;
            var across = Radial(Lerp(a0, a1, t)).Cross(Vector3.Up);
            Paint.Beam(P(t, r0 - .15f) - Up(thick / 2f), P(t, r1) - Up(thick / 2f), wide, thick, col(i), across);
        }
        if (rail)
        {
            int posts = Max(3, RoundToInt(Abs(a1 - a0) * r1 / 1.5f));
            for (int i = 0; i <= posts; i++)
            {
                float t = i / (float)posts;
                Paint.Shaft(P(t, r1 - .08f) - Up(.25f), P(t, r1 - .08f) + Up(1f), .05f, .045f, Wood_, 5);
                if (i > 0) Paint.Shaft(P((i - 1f) / posts, r1 - .08f) + Up(.95f), P(t, r1 - .08f) + Up(.95f), .035f, .035f, Rope, 5);
            }
        }
        Paint.Firm = firm;
    }

    private static readonly Color Wood_ = Painter.Wood;

    /// <summary>A hanging bridge between the edges of two decks.</summary>
    private void Span(Vector3 a, Vector3 b)
    {
        var along = ((b - a) with { Y = 0 }).Normalized();
        var side = Vector3.Up.Cross(along);
        float length = a.DistanceTo(b);
        Vector3 Deck(float t) => a.Lerp(b, t) - Up(length * .034f * 4f * t * (1f - t) + .06f);
        int planks = CeilToInt(length / .42f);
        Paint.Firm = true;
        for (int i = 0; i < planks; i++) Paint.Beam(Deck(i / (float)planks), Deck((i + .92f) / planks), Paint.Range(1.55f, 1.78f), .11f, Pine * Paint.Range(.62f, 1f), side);
        Paint.Firm = false;
        int posts = Max(3, RoundToInt(length / 2.6f));
        foreach (int k in new[] { -1, 1 })
            for (int i = 0; i <= posts; i++)
            {
                var foot = Deck(i / (float)posts) + side * k * .84f;
                float high = i == 0 || i == posts ? 1.15f : .92f;
                Paint.Shaft(foot - Up(.05f), foot + Up(high), .022f, .022f, Rope, 4);
                if (i == 0) continue;
                var last = Deck((i - 1f) / posts) + side * k * .84f;
                Paint.Shaft(last + Up(i == 1 ? 1.15f : .92f), foot + Up(high), .036f, .036f, Rope, 5);
                Paint.Shaft(last - Up(.06f), foot - Up(.06f), .045f, .045f, Rope * .8f, 5);
            }
    }

    /// <summary>A round deck with a trunk through its middle, and planks that grow narrower towards it. open: directions without a rail, gap: an arc without planks, for a stair.</summary>
    private void Platform(Vector3 at, float inner, float outer, float[] open, (float From, float To)? gap = null)
    {
        int planks = RoundToInt(Tau * outer / .82f);
        bool Gone(float a) => gap is { } g && PosMod(a - g.From, Tau) < g.To - g.From;
        Paint.Firm = true;
        for (int i = 0; i < planks; i++)
        {
            float a = (i + .5f) * Tau / planks;
            if (Gone(a)) continue;
            // Two neighbours meet at their edges, from the trunk to the rim.
            float far = outer + Paint.Range(-.08f, .08f);
            Paint.Beam(at + Radial(a) * inner - Up(.07f), at + Radial(a) * far - Up(.07f), 2f * far * Tan(Pi / planks), .14f, Pine * Paint.Range(.64f, 1f), Radial(a).Cross(Vector3.Up), inner / far);
        }
        Paint.Firm = false;
        for (int i = 0; i < 9; i++)
        {
            float a = i * Tau / 9f;
            if (!Gone(a)) Paint.Beam(at + Radial(a) * inner * .8f - Up(1.6f), at + Radial(a) * outer * .86f - Up(.2f), .2f, .22f, Tar);
        }
        int posts = RoundToInt(Tau * outer / 1.3f);
        bool Free(float a) => Gone(a) || System.Array.Exists(open, o => Abs(AngleDifference(a, o)) < 1.15f / outer);
        for (int i = 0; i < posts; i++)
        {
            float a = i * Tau / posts, b = (i + 1f) * Tau / posts;
            Vector3 p = at + Radial(a) * (outer - .12f), q = at + Radial(b) * (outer - .12f);
            if (!Free(a)) Paint.Shaft(p - Up(.2f), p + Up(1.05f), .06f, .05f, Wood_, 6);
            if (Free(a) || Free(b)) continue;
            foreach (float y in new[] { .52f, 1f }) Paint.Shaft(p + Up(y), q + Up(y), .035f, .035f, Rope, 5);
        }
    }

    /// <summary>A heap of leaves at the end of a limb.</summary>
    private void Foliage(Vector3 at, float size, Color col, int around = 6)
    {
        Paint.Crown(at, size, col, .72f);
        for (int j = 0; j < around; j++)
        {
            var d = Radial(j * Tau / around + size);
            Paint.Crown(at + d * size * Paint.Range(.72f, .95f) + Up(Paint.Range(-.35f, .42f) * size), size * Paint.Range(.4f, .58f), col * Paint.Range(.8f, 1.24f), .8f);
            Paint.Clump(at + d * size * 1.18f + Up(Paint.Range(-.3f, .3f) * size), size * Paint.Range(.2f, .34f), LeafC * Paint.Range(.8f, 1.1f), 6, .3f, .8f);
        }
    }

    // ---- the Elder Root ----------------------------------------------------------------------------
    private const float ElderFoot = 42f, ElderCrown = 72f;
    private const float StairEnd = 1.2f, StairTurn = 7.75f;

    private void Elder()
    {
        var c = Wood.Crypt with { Y = 0f };
        Paint.At = Transform3D.Identity;
        var trunk = Curve(18, c + Up(ElderFoot), c + new Vector3(-.3f, 49f, .2f), c + new Vector3(.4f, 57f, -.3f), c + new Vector3(-.1f, 65f, .4f), c + new Vector3(.7f, ElderCrown, 0));
        Paint.Firm = true;
        Tube(trunk, t => 2.5f - 1.1f * t + 2.3f * Exp(-t * 15f), Old, 21, .13f, 7, .16f);
        // Its roots lie over the mound like the fingers of a hand, and two of them come down on both sides of the door.
        for (int i = 0; i < 12; i++)
        {
            float a = i * Tau / 12f + .13f, far = Paint.Range(14f, 19f), turn = Paint.Range(-.3f, .3f);
            bool front = Abs(AngleDifference(a, Pi / 2f)) < .5f;
            if (front) (far, turn) = (13.4f, AngleDifference(Pi / 2f, a) > 0 ? .1f : -.1f);
            var line = new Vector3[11];
            for (int k = 0; k <= 10; k++)
            {
                float t = k / 10f, r = Lerp(2.2f, far, t), b = a + turn * t + .07f * Sin(k * 1.9f + i);
                var p = Top(c.X + Cos(b) * r, c.Z + Sin(b) * r);
                line[k] = k == 0 ? c + Radial(a) * 1.7f + Up(ElderFoot + 3.1f) : p + Up(Lerp(1f, -.1f, t) * (.75f + .3f * Sin(k * 2.3f + i)));
            }
            Tube(line, t => Lerp(1.15f, .16f, Pow(t, .7f)), Old * Paint.Range(.9f, 1.12f), 8, .06f, 3, .5f);
        }
        Paint.Firm = false;
        // Limbs, and what grows on them. Nothing hangs into the deck and its stair.
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2.4f + .5f, from = 61.5f + i * 1.15f, far = Lerp(13.5f, 6.5f, i / 8f);
            var start = c + Up(from);
            var tip = start + Radial(a) * far + Up(Lerp(5.4f, 7.6f, i / 8f));
            Tube(Curve(7, start, start + Radial(a + .16f) * far * .45f + Up(1.4f), tip), t => Lerp(1f - i * .06f, .2f, t), Old, 8, .05f, 3, .4f);
            Foliage(tip + Up(.8f), Lerp(5.6f, 4.2f, i / 8f), new[] { Leaf, LeafB, LeafC }[i % 3] * Paint.Range(.86f, 1.08f), 7);
            for (int k = 0; k < 3; k++)
            {
                // Aerial roots.
                var hang = start.Lerp(tip, .5f + k * .17f);
                float down = Paint.Range(3f, 7.5f);
                Tube(Curve(5, hang, hang + new Vector3(Paint.Range(-.4f, .4f), -down * .5f, Paint.Range(-.4f, .4f)), hang - Up(down)), t => Lerp(.09f, .015f, t), Bark, 4, 0f, 5, 0f);
            }
        }
        Foliage(c + Up(ElderCrown + 5f), 6f, LeafB, 9);
        Flush("ElderRoot", 2000f);

        // The deck and the stair that winds up to it.
        var deck = Wood.Canopy[0];
        var next = Wood.Canopy[1] - deck;
        Paint.Firm = true;
        float a0 = StairEnd - StairTurn;
        float low = Top(c.X + Cos(a0) * 4f, c.Z + Sin(a0) * 4f).Y + .05f;
        Spiral(c, 2.3f, 4.9f, low, deck.Y, a0, StairEnd, _ => Pine * Paint.Range(.62f, .98f));
        Platform(deck, 1.7f, 4.9f, new[] { Atan2(next.Z, next.X), StairEnd + .12f }, (StairEnd - 1.3f, StairEnd));
        var seat = deck + Radial(3.9f) * 3.9f;
        Paint.At = new Transform3D(new Basis(Vector3.Up, -3.9f + Pi / 2f), seat);
        Paint.Firm = true;
        Paint.Block(new Vector3(0, .36f, 0), new Vector3(1.8f, .12f, .5f), Pine, rough: .01f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * .7f, 0, 0), new Vector3(.16f, .38f, .42f), Tar);
        Paint.Firm = false;
        Flush("ElderDeck", 420f);
        var lamp = deck + Radial(2.2f) * 4.4f + Up(2.3f);
        VaultKit.Make("Lantern", this, lamp).Scale = Vector3.One * .8f;
        VaultKit.Light(this, lamp - Up(.4f), VaultKit.Flame, 8f, 1.5f);
        Paint.Shaft(lamp with { Y = deck.Y }, lamp + Up(.1f), .06f, .05f, Wood_, 6);
        Paint.Beam(lamp + Up(.08f) - Radial(2.2f) * .1f, lamp + Up(.08f) + Radial(2.2f) * .3f, .07f, .07f, Tar);
        Flush("ElderLamp", 200f);
    }

    // ---- the way above the crowns --------------------------------------------------------------------
    private void CanopyWay()
    {
        var decks = Wood.Canopy;
        float Radius(int i) => i == 0 ? 4.9f : i == 2 ? 4.3f : 3.1f;
        for (int i = 1; i < decks.Length; i++)
        {
            Paint.At = Transform3D.Identity;
            var deck = decks[i];
            var foot = deck with { Y = Wood.Feet[i - 1] - .8f };
            float top = deck.Y + 10f;
            var trunk = Curve(12, foot, deck with { Y = Lerp(foot.Y, deck.Y, .5f) } + Radial(i * 2f) * .35f, deck, (deck + Radial(i * 1.7f) * .6f) with { Y = top });
            Paint.Firm = true;
            Tube(trunk, t => 1.05f - .5f * t + .75f * Exp(-t * 13f), Bark * (.9f + .06f * i), 12, .08f, 5, .25f);
            for (int k = 0; k < 7; k++)
            {
                float a = k * Tau / 7f + i;
                var end = On(deck.X + Cos(a) * 3.9f, deck.Z + Sin(a) * 3.9f);
                Tube(Curve(5, foot + Radial(a) * .8f + Up(1.7f), (foot + end) / 2f + Up(.75f), end - Up(.3f)), t => Lerp(.44f, .1f, t), Bark, 6, 0f, 5, .5f);
            }
            Paint.Firm = false;
            for (int k = 0; k < 6; k++)
            {
                float a = k * 2.4f + i;
                var start = deck with { Y = deck.Y + 5.2f + k * .75f };
                var tip = start + Radial(a) * Lerp(5.6f, 2.8f, k / 5f) + Up(2.6f);
                Tube(Curve(4, start, start + Radial(a) * 2f + Up(.6f), tip), t => Lerp(.4f, .1f, t), Bark, 6, 0f, 5, .3f);
                Foliage(tip, Paint.Range(2.3f, 3f), new[] { LeafC, LeafB, Leaf }[(k + i) % 3] * Paint.Range(.86f, 1.12f), 5);
            }
            Foliage(trunk[^1] + Up(1f), 3f, LeafC, 6);
            var open = new System.Collections.Generic.List<float>();
            foreach (int k in new[] { i - 1, i + 1 }) if (k < decks.Length) open.Add(Atan2(decks[k].Z - deck.Z, decks[k].X - deck.X));
            if (i < decks.Length - 1) Platform(deck, .7f, Radius(i), open.ToArray());
            else
            {
                // The last tree stands at the camp. Its stair ends on the side away from the bridge.
                float end = open[0] + 3.5f;
                float a0 = end - 7.4f;
                var low = On(deck.X + Cos(a0) * 2.3f, deck.Z + Sin(a0) * 2.3f);
                open.Add(end + .16f);
                Platform(deck, .7f, Radius(i), open.ToArray(), (end - 2.7f, end));
                Paint.Firm = true;
                Spiral(deck, .95f, 3.1f, low.Y + .04f, deck.Y, a0, end, _ => Pine * Paint.Range(.66f, 1f));
            }
            Flush($"GreatTree{i}", 1100f);
        }
        for (int i = 0; i + 1 < decks.Length; i++)
        {
            Paint.At = Transform3D.Identity;
            var way = ((decks[i + 1] - decks[i]) with { Y = 0 }).Normalized();
            Span(decks[i] + way * (Radius(i) - .1f), decks[i + 1] - way * (Radius(i + 1) - .1f));
            Flush($"CanopyBridge{i + 1}", 460f, group: "wood");
        }
        Nest(decks[2]);
    }

    /// <summary>A hut on the middle deck: somebody has watched the deer from here, and paid for it with the cold.</summary>
    private void Nest(Vector3 deck)
    {
        const float a = .95f;
        // Its back leans over the edge, its open front looks to the trunk.
        var at = new Transform3D(new Basis(Vector3.Up, -a - Pi / 2f), deck + Radial(a) * 2.9f);
        Paint.At = at;
        Paint.Firm = true;
        for (int i = 0; i < 9; i++) Paint.Block(new Vector3(-1.4f + i * .35f, 0, -1.1f), new Vector3(.33f, 2.1f + Paint.Range(-.08f, .06f), .1f), Pine * Paint.Range(.6f, .92f), rough: .01f);
        foreach (int s in new[] { -1, 1 })
        {
            for (int i = 0; i < 5; i++) Paint.Block(new Vector3(s * 1.52f, i * .4f, -.35f), new Vector3(.1f, .37f, 1.5f), Pine * Paint.Range(.6f, .92f), rough: .01f);
            Paint.Beam(new Vector3(s * 1.52f, 0, .45f), new Vector3(s * 1.52f, 2.5f, .45f), .14f, .14f, Tar);
        }
        Paint.Quad(new Vector3(-1.9f, 2.7f, .75f), new Vector3(1.9f, 2.7f, .75f), new Vector3(1.9f, 2f, -1.4f), new Vector3(-1.9f, 2f, -1.4f), Tar);
        Paint.Firm = false;
        for (int i = 0; i < 12; i++) Paint.Beam(new Vector3(-1.85f + i * .336f, 2.78f, .8f), new Vector3(-1.85f + i * .336f, 2.06f, -1.45f), .33f, .07f, (i % 3 == 0 ? Moss_ : Bark) * Paint.Range(.8f, 1.15f));
        Paint.Block(new Vector3(-.85f, .02f, -.35f), new Vector3(1f, .16f, 1.3f), Paint("7c5a40"), rough: .02f);
        Paint.Block(new Vector3(-.85f, .16f, -.8f), new Vector3(.8f, .13f, .35f), Bone * .9f, rough: .02f);
        // A notch in the back wall, just wide enough for an eye and an arrow, and a line of small antlers.
        Paint.Block(new Vector3(.35f, 1.35f, -1.16f), new Vector3(.62f, .16f, .04f), Night, rough: 0f);
        for (int i = 0; i < 4; i++)
        {
            var p = new Vector3(-1.05f + i * .3f, 1.72f, -1.02f);
            foreach (int s in new[] { -1, 1 }) { Paint.Shaft(p, p + new Vector3(s * .1f, .16f, .05f), .016f, .01f, Bone, 4); Paint.Shaft(p + new Vector3(s * .1f, .16f, .05f), p + new Vector3(s * .07f, .28f, .04f), .01f, 0f, Bone, 4); }
        }
        Flush("Nest", 260f, group: "wood");
        Put(new Coffer { Name = "NestCoffer", Id = "coffer_NestCoffer", Holds = new[] { "jerky:2", "hide:1" }, Arrows = 10 }, at * new Transform3D(new Basis(Vector3.Up, .2f), new Vector3(.75f, .02f, -.55f)));
        var hook = at * new Vector3(1.3f, 2.35f, .5f);
        VaultKit.Make("Lantern", this, hook).Scale = Vector3.One * .6f;
        VaultKit.Light(this, hook - Up(.35f), VaultKit.Flame, 5f, 1.2f);
    }
}
