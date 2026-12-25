using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>On the ground of the wood: arches of roots over the road, the road itself where it can still be seen, the woodcutters' yard, the hollow giant, the three knots, the hunters' beach.</summary>
public partial class Rootwood
{
    private static readonly (float X, float Z)[] Road = { (846, 386), (866, 369), (884, 353), (900, 338), (918, 325), (936, 311), (950, 300), (963, 287), (975, 277), (986, 270) };

    /// <summary>The place so many metres along the road, and its direction.</summary>
    private (Vector3 At, Vector3 Way) OnRoad(float metres)
    {
        for (int i = 0; i + 1 < Road.Length; i++)
        {
            var (a, b) = (new Vector2(Road[i].X, Road[i].Z), new Vector2(Road[i + 1].X, Road[i + 1].Z));
            float d = a.DistanceTo(b);
            if (metres > d && i + 2 < Road.Length) { metres -= d; continue; }
            var p = a.Lerp(b, metres / d);
            return (On(p.X, p.Y), new Vector3(b.X - a.X, 0, b.Y - a.Y).Normalized());
        }
        return default;
    }

    /// <summary>Six pairs of roots that meet above the road, higher and closer together towards the crypt.</summary>
    private void Nave()
    {
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        for (int i = 0; i < 6; i++)
        {
            var (at, way) = OnRoad(136f + i * 7.4f);
            var side = Vector3.Up.Cross(way);
            float high = 4.8f + i * .42f, wide = 3.7f + .12f * i;
            foreach (int s in new[] { -1, 1 })
            {
                var foot = On(at.X + side.X * s * wide, at.Z + side.Z * s * wide);
                var back = On(foot.X + side.X * s * 2.6f, foot.Z + side.Z * s * 2.6f);
                Tube(Curve(11, back - Up(.4f), foot + Up(high * .32f) + side * s * .5f, at + side * s * wide * .72f + Up(high * .8f), at + side * s * .3f + Up(high) + way * s * .4f, at - side * s * wide * .5f + Up(high * .84f) + way * s * .6f),
                    t => Lerp(.52f, .09f, t), (i % 2 == 0 ? Old : Bark) * Paint.Range(.92f, 1.1f), 8, .08f, 3, .55f);
            }
        }
        Paint.Firm = false;
        for (int i = 0; i < 6; i++)
        {
            var (at, way) = OnRoad(136f + i * 7.4f);
            for (int k = 0; k < 6; k++)
            {
                var p = at + Up(4.6f + i * .42f) + Vector3.Up.Cross(way) * (k - 2.5f) * .8f;
                Tube(Curve(4, p, p + new Vector3(.1f, -.5f, 0), p - Up(Paint.Range(.6f, 1.5f))), t => Lerp(.05f, .012f, t), Moss_, 4, 0f, 5, 0f);
            }
        }
        Flush("RootNave", 420f);
    }

    /// <summary>
    /// It was paved once. The wood takes it back, a few slabs every year. Since nobody holds the roots any more they have
    /// drawn back from it, and all of it can be walked again.
    /// </summary>
    private void OldRoad()
    {
        bool clear = HeroQuest.Crypt.OvergrownCrypt.Over;
        RoadHatch(clear);
        for (float m = 58f; m < 178f; m += 1.25f)
        {
            // It comes and goes.
            float seen = Sin(m * .19f) + .5f * Sin(m * .43f + 2f);
            if (clear) seen = 1.6f;
            if (seen < .15f) continue;
            var (at, way) = OnRoad(m);
            var side = Vector3.Up.Cross(way);
            for (int k = -1; k <= 1; k++)
            {
                if (Paint.Range(0, 1) > .35f + seen * .5f) continue;
                var p = On(at.X + side.X * k * 1.1f, at.Z + side.Z * k * 1.1f);
                var lie = new Quaternion(Vector3.Up, Land.NormalAt(p.X, p.Z)) * new Quaternion(new Vector3(Paint.Range(-1, 1), 0, Paint.Range(-1, 1)).Normalized(), Paint.Range(0f, .09f));
                Paint.At = new Transform3D(new Basis(lie) * new Basis(Vector3.Up, Atan2(way.X, way.Z)), p);
                Paint.Block(Up(-.18f), new Vector3(1.04f, Paint.Range(.21f, .26f), 1.16f), Pale * Paint.Range(.5f, .8f), rough: .04f);
            }
            if (clear || (int)(m / 1.25f) % 9 != 0) continue;
            // A root lies across it.
            Paint.At = Transform3D.Identity;
            Vector3 L(float s) { var q = On(at.X + side.X * s, at.Z + side.Z * s); return q; }
            Tube(Curve(8, L(-4.4f) - Up(.4f), L(-2f) + Up(.12f), L(.2f) + Up(.05f) + way * .5f, L(2.2f) + Up(.13f), L(4.6f) - Up(.4f)), t => .1f + .17f * Sin(t * Pi), Bark, 6, 0f, 5, .5f);
        }
        Flush(clear ? "ClearRoad" : "SwallowedRoad", 200f);

        // Where the way to the camp turns off: a post whose arms the wood has bent its own way.
        Paint.At = Stand(903f, 331.4f, 20f);
        Paint.Firm = true;
        Paint.Shaft(Up(-.5f), Up(2.9f), .13f, .1f, Wood_, 7);
        Paint.Firm = false;
        foreach (var (y, turn, tip, tint) in new[] { (2.45f, -2.1f, .25f, Pine), (2.05f, .5f, -.2f, Pine * .8f), (1.65f, 2.3f, .35f, Pine * .9f) })
        {
            var d = new Basis(Vector3.Up, turn) * Vector3.Right;
            Paint.Beam(Up(y) - d * .2f, Up(y + tip) + d * 1.15f, .06f, .26f, tint);
            Paint.Beam(Up(y + tip) + d * 1.13f, Up(y + tip * 1.2f) + d * 1.42f, .05f, .13f, tint);
        }
        Tube(Curve(9, new Vector3(.5f, -.2f, .4f), new Vector3(.2f, .8f, .22f), new Vector3(-.2f, 1.5f, .1f), new Vector3(.1f, 2.2f, -.2f), new Vector3(.3f, 3.1f, .1f)), t => Lerp(.1f, .03f, t), Moss_, 5, 0f, 5, .5f);
        Flush("WoodPost", 160f);
    }

    /// <summary>
    /// A slab beside the road. From below it can be pushed aside: there the fourth dungeon ends. Nobody finds it before,
    /// for the wood has grown over it.
    /// </summary>
    private void RoadHatch(bool open)
    {
        var (road, way) = OnRoad(124f);
        var side = Vector3.Up.Cross(way);
        var at = On(road.X + side.X * 4.6f, road.Z + side.Z * 4.6f);
        Paint.At = new Transform3D(new Basis(Vector3.Up, Atan2(way.X, way.Z)), at);
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Block(new Vector3(s * 1.15f, -.3f, 0), new Vector3(.36f, .56f, 2.6f), Grey * Paint.Range(.8f, 1f), rough: .03f);
            Paint.Block(new Vector3(0, -.3f, s * 1.15f), new Vector3(2f, .54f, .36f), Grey * Paint.Range(.8f, 1f), rough: .03f);
        }
        if (open)
        {
            Paint.Block(new Vector3(0, -.1f, 0), new Vector3(1.96f, .12f, 1.96f), Night * .6f, rough: 0f);
            for (int i = 0; i < 3; i++) Paint.Block(new Vector3(0, .02f - i * .015f, .8f - i * .36f), new Vector3(1.9f, .02f, .32f), Pale * (.5f - .16f * i), rough: .005f);
            Paint.At *= new Transform3D(new Basis(Vector3.Up, .24f) * new Basis(Vector3.Back, -.12f), new Vector3(2.3f, .22f, .3f));
            Paint.Block(Vector3.Zero, new Vector3(2.2f, .26f, 2.3f), Pale * .8f, rough: .03f);
        }
        else
        {
            Paint.Block(new Vector3(0, .1f, 0), new Vector3(2.2f, .26f, 2.3f), Pale * .62f, .03f, rough: .03f);
            Paint.Firm = false;
            for (int i = 0; i < 7; i++) Paint.Clump(new Vector3(Paint.Range(-1f, 1f), .36f, Paint.Range(-1f, 1f)), Paint.Range(.3f, .55f), Moss_ * Paint.Range(.7f, 1.2f), 6, .2f);
        }
        Flush("RoadHatch", 180f);
        if (!open) return;
        Put(new Sight { Name = "HatchSight", Words = Hatch, Near = 2.4f }, new Transform3D(Basis.Identity, at + Up(.5f)));
        // Whoever comes up looks along the road, away from the crypt and towards the river.
        var out_ = On(road.X + side.X * 1.6f, road.Z + side.Z * 1.6f) + Up(.1f);
        Put(new ArrivalPoint { Name = "CryptRoad" }, new Transform3D(new Basis(Vector3.Up, Atan2(way.X, way.Z)), out_));
    }

    /// <summary>The yard of the woodcutters: a pit saw, the last tree, a tally of all the others, a slide for the timber.</summary>
    private void Clearing()
    {
        // The pit saw: a trunk on two trestles, half of it already boards.
        Paint.At = Stand(872.6f, 319.4f, 24f);
        Paint.Firm = true;
        foreach (int e in new[] { -1, 1 })
        {
            foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * .9f, -.3f, e * 1.7f), new Vector3(s * .25f, 1.75f, e * 1.7f), .17f, .17f, Tar);
            Paint.Beam(new Vector3(-.8f, 1.72f, e * 1.7f), new Vector3(.8f, 1.72f, e * 1.7f), .2f, .2f, Tar);
        }
        Paint.Shaft(new Vector3(0, 2.16f, -.4f), new Vector3(0, 2.2f, 3.3f), .4f, .37f, Bark, 10);
        for (int i = -1; i <= 1; i++) Paint.Beam(new Vector3(i * .24f, 2.16f, -3f), new Vector3(i * .24f, 2.16f, -.4f), .16f, .66f - Abs(i) * .16f, Pine * Paint.Range(.95f, 1.2f), Vector3.Right);
        Paint.Firm = false;
        Paint.Beam(new Vector3(.12f, .7f, -.45f), new Vector3(.12f, 3.5f, -.45f), .02f, .28f, Slate, Vector3.Right);
        foreach (float y in new[] { .65f, 3.55f }) Paint.Shaft(new Vector3(-.18f, y, -.45f), new Vector3(.42f, y, -.45f), .04f, .04f, Wood_, 6);
        for (int i = 0; i < 20; i++) Paint.Boulder(new Vector3(Paint.Range(-1f, 1f), .01f, Paint.Range(-1.4f, .8f)), Paint.Range(.12f, .4f), Paint("d8b377") * Paint.Range(.8f, 1f), .25f, 0f, 1, 6);

        // The last tree. The cut goes half way through, and they have left the axe-heads' wedges in it.
        Paint.At = Transform3D.Identity;
        var foot = On(871.4f, 332.6f);
        Paint.Firm = true;
        Tube(Curve(9, foot - Up(.6f), foot + new Vector3(.1f, 2f, 0), foot + new Vector3(-.2f, 6f, .3f), foot + new Vector3(.3f, 11.5f, 0)), t => 1f - .55f * t + .5f * Exp(-t * 16f), Bark * 1.05f, 12, .07f, 5, .3f);
        Paint.Firm = false;
        for (int i = 0; i < 5; i++) { float a = i * 2.4f; var p = foot + Up(9f + i * .6f); var tip = p + Radial(a) * 3.1f + Up(1.6f); Tube(Curve(4, p, p + Radial(a) * 1.2f, tip), t => Lerp(.26f, .08f, t), Bark, 6, 0f, 5, .3f); Foliage(tip, 2.1f, LeafC * Paint.Range(.85f, 1.1f), 5); }
        Foliage(foot + Up(12.4f), 2.5f, LeafB, 6);
        Paint.At = new Transform3D(new Basis(Vector3.Up, 2.5f), foot);
        Paint.Block(new Vector3(0, 1f, .74f), new Vector3(1.35f, .5f, .7f), Paint("e0b981"), taper: .35f, rough: .02f);
        for (int i = -1; i <= 1; i++) Paint.Block(new Vector3(i * .38f, 1.06f, 1f), new Vector3(.12f, .3f, .4f), Iron, taper: .5f, rough: .01f);

        // The tally.
        Paint.At = Stand(876.2f, 331.4f, 70f);
        Paint.Firm = true;
        Paint.Block(Up(-.4f), new Vector3(.34f, 2.5f, .34f), Pine * .85f, taper: .06f);
        Paint.Firm = false;
        for (int i = 0; i < 24; i++) Paint.Block(new Vector3(i % 2 == 0 ? -.08f : .08f, .35f + i / 2 * .13f, .165f), new Vector3(i == 23 ? .06f : .12f, .035f, .02f), i == 23 ? Bone : Night, rough: 0f);

        // Stacked trunks, a sledge.
        Paint.Firm = true;
        foreach (var (x, z, yaw, n) in new[] { (889.6f, 331.6f, 12f, 4), (885.6f, 336f, 96f, 3) })
        {
            Paint.At = Stand(x, z, yaw);
            for (int row = 0; row < n; row++)
                for (int i = 0; i < n - row; i++)
                {
                    var p = new Vector3((i - (n - row - 1) / 2f) * .72f, .32f + row * .62f, 0);
                    Paint.Shaft(p - Vector3.Back * Paint.Range(2f, 2.5f), p + Vector3.Back * Paint.Range(2f, 2.5f), .36f, .34f, Bark * Paint.Range(.85f, 1.1f), 9);
                }
            foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * n * .4f, -.3f, 1.4f), new Vector3(s * n * .4f, 1.1f, 1.4f), .12f, .12f, Tar);
        }
        Paint.At = Stand(878f, 337.2f, 130f);
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Beam(new Vector3(s * .62f, .1f, -1.5f), new Vector3(s * .62f, .1f, 1.2f), .13f, .15f, Pine);
            Paint.Beam(new Vector3(s * .62f, .1f, 1.18f), new Vector3(s * .62f, .62f, 1.8f), .12f, .14f, Pine);
        }
        for (int i = 0; i < 4; i++) Paint.Beam(new Vector3(-.78f, .32f, -1.2f + i * .7f), new Vector3(.78f, .32f, -1.2f + i * .7f), .32f, .09f, Pine * Paint.Range(.7f, 1f));

        // The slide: down the western slope to the road along the river.
        Paint.At = Transform3D.Identity;
        Vector3 a0 = On(866.4f, 327f) + Up(.25f), b0 = On(849.5f, 332.6f) + Up(.35f);
        var way = (b0 - a0).Normalized();
        var side = Vector3.Up.Cross(way with { Y = 0 }).Normalized();
        for (int k = -2; k <= 2; k++) Paint.Shaft(a0 + side * k * .42f - Up(.24f - Abs(k) * .11f), b0 + side * k * .42f - Up(.24f - Abs(k) * .11f), .23f, .23f, Pine * Paint.Range(.6f, .95f), 7);
        foreach (int s in new[] { -1, 1 }) Paint.Beam(a0 + side * s * 1.15f + Up(.1f), b0 + side * s * 1.15f + Up(.1f), .16f, .4f, Bark);
        for (float d = 2f; d < a0.DistanceTo(b0); d += 3.2f)
        {
            var p = a0 + way * d;
            float ground = Land.HeightAt(p.X, p.Z);
            if (p.Y - ground < .5f) continue;
            foreach (int s in new[] { -1, 1 }) Paint.Beam((p + side * s * 1.5f) with { Y = ground - .4f }, p + side * s * 1f - Up(.1f), .18f, .18f, Tar);
        }
        Paint.Firm = false;
        Flush("Clearing", 460f, group: "wood");
        Put(new Sight { Name = "Tally", Words = Tally }, Stand(876.6f, 331.9f));
    }

    // ---- the hollow giant ---------------------------------------------------------------------------
    /// <summary>
    /// A tree that was older than the wood has fallen against the cliff. Inside, a way leads up to the ridge. Pale roots
    /// close it a few steps behind the lower end, where the daylight stops.
    /// </summary>
    private void HollowGiant()
    {
        Vector3 a = On(Wood.Log[0].X, Wood.Log[0].Y) + Up(.12f), b = On(Wood.Log[1].X, Wood.Log[1].Y) + Up(.08f);
        var way = (b - a).Normalized();
        float length = a.DistanceTo(b);
        var side = Vector3.Up.Cross(way).Normalized();
        var up = way.Cross(side).Normalized();
        // In this frame -Z leads up through the trunk, and the floor lies at y = 0.
        var frame = new Transform3D(new Basis(way.Cross(up), up, -way), a);
        Paint.At = frame;
        const int sides = 18;
        int rings = CeilToInt(length / 1.6f);
        const float bore = 1.72f, axis = .98f;
        Vector3 Inner(int i, int j)
        {
            float t = j * Tau / sides, r = bore * (1f + .05f * Sin(j * 5f + i));
            var p = new Vector3(Cos(t) * r, axis + Sin(t) * r, -i * length / rings);
            return p with { Y = Max(0f, p.Y) };
        }
        Vector3 Outer(int i, int j)
        {
            float t = j * Tau / sides, k = i / (float)rings, r = (2.3f - .25f * k + .8f * Exp(-k * 12f)) * (1f + .07f * Cos(j * Tau / sides * 6f + k * 3f));
            return new Vector3(Cos(t) * r, axis + Sin(t) * r, -i * length / rings);
        }
        Paint.Firm = true;
        for (int i = 0; i < rings; i++)
        {
            var middle = new Vector3(0, axis, -(i + .5f) * length / rings);
            for (int j = 0; j < sides; j++)
            {
                int k = j + 1;
                var tint = Paint("8a6a4c") * Paint.Range(.55f, .78f);
                // Lit from within: the inside of these faces lies out in the wood.
                var beyond = (Inner(i, j) + Inner(i + 1, k)) / 2f * 2f - middle;
                Paint.Face(Inner(i, j), Inner(i, k), Inner(i + 1, k), beyond, tint);
                Paint.Face(Inner(i, j), Inner(i + 1, k), Inner(i + 1, j), beyond, tint);
                bool green = Sin(j * Tau / sides) > .2f && Paint.Range(0, 1) < .55f;
                var bark = green ? Moss_ * Paint.Range(.8f, 1.2f) : Old * Paint.Range(.85f, 1.15f);
                Paint.Face(Outer(i, j), Outer(i, k), Outer(i + 1, k), middle, bark);
                Paint.Face(Outer(i, j), Outer(i + 1, k), Outer(i + 1, j), middle, bark);
            }
        }
        foreach (int i in new[] { 0, rings })
            for (int j = 0; j < sides; j++) Paint.Quad(Inner(i, j), Inner(i, j + 1), Outer(i, j + 1), Outer(i, j), Paint("b98f62") * Paint.Range(.7f, .95f));
        // The plate of its roots, torn out of the ground.
        for (int i = 0; i < 17; i++)
        {
            float t = i * Tau / 17f + .1f;
            if (Sin(t) < -.55f) continue;
            var d = new Vector3(Cos(t), Sin(t), 0);
            float far = Paint.Range(1.7f, 3.4f);
            Tube(Curve(6, new Vector3(0, axis, 0) + d * 2.5f + new Vector3(0, 0, -1f), new Vector3(0, axis, .1f) + d * (2.7f + far * .4f), new Vector3(0, axis, Paint.Range(-.4f, .9f)) + d * (2.6f + far)), q => Lerp(.42f, .06f, q), Old * Paint.Range(.9f, 1.15f), 6, 0f, 5, .3f);
        }
        Paint.Firm = false;
        // Splinters at the upper end, and shelves of fungus on both sides.
        for (int i = 0; i < 13; i++)
        {
            float t = Lerp(.1f, Pi - .1f, i / 12f);
            var p = new Vector3(Cos(t) * 1.95f, axis + Sin(t) * 1.95f, -length);
            Paint.Shaft(p, p + new Vector3(0, .1f, -Paint.Range(.5f, 1.7f)), .22f, 0f, Paint("b98f62") * Paint.Range(.7f, 1f), 4);
        }
        for (int i = 0; i < 22; i++)
        {
            float t = i % 2 == 0 ? Paint.Range(.1f, .7f) : Paint.Range(Pi - .7f, Pi - .1f), z = -Paint.Range(1.5f, length - 1.5f);
            var p = new Vector3(Cos(t) * 2.15f, axis + Sin(t) * 2.15f, z);
            Paint.Shaft(p - Up(.05f), p + Up(.07f), Paint.Range(.3f, .6f), Paint.Range(.2f, .4f), Bone * Paint.Range(.75f, .95f), 8);
        }
        Flush("HollowGiant", 480f, climbable: false);
        Transform3D In(float metres, float x) => frame * new Transform3D(Basis.Identity, new Vector3(x, 0, -metres));
        Put(new LivingRoots { Name = "GiantRoots", Width = 3.2f, Height = 2.65f }, In(3f, 0));
        Put(new Coffer { Name = "GiantCoffer", Id = "coffer_GiantCoffer", Holds = new[] { "sunwort:2", "ringcap" } }, In(13.4f, -.95f) * new Transform3D(new Basis(Vector3.Up, Pi / 2f), Vector3.Zero));
        // Light that does not trouble the roots.
        foreach (var (d, x) in new[] { (6.4f, 1.2f), (10.6f, -1.25f), (15.6f, 1.2f), (20f, -1.2f) })
        {
            var at = In(d, x);
            Paint.At = at;
            for (int i = 0; i < 5; i++)
            {
                var p = Radial(i * 2.4f) * .16f * Sqrt(i);
                float h = Paint.Range(.16f, .42f);
                Paint.Shaft(p, p + Up(h), .025f, .02f, Bone, 5);
                Paint.Shaft(p + Up(h), p + Up(h + .1f), .11f, .03f, Paint("9fe6c0"), 7);
            }
            VaultKit.Light(this, at * Up(.6f), new Color("9fe6c0"), 4.5f, 1f);
        }
        Flush("GiantGlow", 60f);
        // A cold brazier before the opening: whoever lights it can leave the torch on the back.
        var pot = a - (way with { Y = 0 }).Normalized() * .4f + side * 1.55f;
        Put(new VaultProp { Name = "GiantBrazier", Prop = "Brazier", Cold = true }, Stand(pot.X, pot.Z));
    }

    // ---- the three knots ------------------------------------------------------------------------------
    private void Knots()
    {
        var spots = Wood.Knots;
        Vector3 stand = On(spots[0].X, spots[0].Y), last = On(spots[3].X, spots[3].Y);
        // The line of a throw that leaves the hand at the shoulder and drops a little on its way.
        var from = stand + Up(1.45f);
        var to = last + Up(2.1f);
        var knots = new Vector3[3];
        for (int i = 0; i < 3; i++)
        {
            float t = new Vector2(spots[i + 1].X - spots[0].X, spots[i + 1].Y - spots[0].Y).Length() / new Vector2(spots[3].X - spots[0].X, spots[3].Y - spots[0].Y).Length();
            knots[i] = from.Lerp(to, t) + Up(1.45f * t * (1f - t));
        }
        var along = ((to - from) with { Y = 0 }).Normalized();
        var across = Vector3.Up.Cross(along);
        Paint.At = Transform3D.Identity;
        for (int i = 0; i < 3; i++)
        {
            // Two roots rise on both sides and are tied up in the knot.
            Paint.Firm = true;
            var k = knots[i];
            foreach (int s in new[] { -1, 1 })
            {
                var turn = along * (i - 1) * s * 1.1f;
                var foot = On(k.X + (across.X * s) * 2.9f + turn.X, k.Z + (across.Z * s) * 2.9f + turn.Z);
                Tube(Curve(8, foot - Up(.6f), foot + Up(1.1f) - across * s * .1f, k + across * s * 1.75f + Up(.7f), k + across * s * .75f), t => Lerp(.36f, .16f, t), Bark * Paint.Range(.9f, 1.1f), 7, .06f, 3, .4f);
                Tube(Curve(6, k + across * s * .7f, k + across * s * .9f + Up(1.4f) + along * s * .3f, k + across * s * 1.7f + Up(2.6f + .4f * i)), t => Lerp(.17f, .03f, t), Bark, 5, 0f, 5, .2f);
            }
            Paint.Firm = false;
            for (int j = 0; j < 4; j++) Paint.Spray(k + across * (j - 1.5f) * .9f + Up(2.2f), Radial(j * 1.6f), .5f, LeafC);
        }
        // Where to stand: a flat stone with two hooves cut into it.
        Paint.At = new Transform3D(new Basis(Vector3.Up, Atan2(along.X, along.Z)), stand);
        Paint.Firm = true;
        Paint.Shaft(Up(-.4f), Up(.05f), 1.05f, .98f, Pale * .85f, 9);
        Paint.Firm = false;
        foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) Paint.Tri(new Vector3(s * .17f + e * .015f, .06f, -.12f), new Vector3(s * .17f + e * .1f, .06f, -.1f), new Vector3(s * .17f + e * .035f, .06f, .17f), Night);
        Flush("KnotRoots", 380f);

        // A knot: loops around something that glows.
        Paint.At = Transform3D.Identity;
        for (int i = 0; i < 8; i++)
        {
            var turn = new Basis(new Vector3(Paint.Range(-1, 1), Paint.Range(-1, 1), Paint.Range(-1, 1)).Normalized(), Paint.Range(0f, Pi));
            var loop = new Vector3[13];
            for (int j = 0; j <= 12; j++) loop[j] = turn * (Radial(j * Tau / 12f) * (.62f + .1f * Sin(j * 2f + i)) + Up(.12f * Sin(j * 1.1f)));
            Tube(loop, _ => .115f, (i % 2 == 0 ? Bark : Old) * Paint.Range(.95f, 1.2f), 6, 0f, 5, .2f);
        }
        var knot = Paint.Bake(Material);
        // One finger of the fist, bent inwards. +X points out of it.
        Tube(Curve(9, new Vector3(0, -.5f, 0), new Vector3(.38f, .9f, 0), new Vector3(.12f, 2f, .1f), new Vector3(-.75f, 2.75f, 0), new Vector3(-1.1f, 2.5f, -.1f)), t => Lerp(.4f, .07f, t), Old * 1.1f, 8, .08f, 3, .35f);
        var finger = Paint.Bake(Material);
        Put(new KnotRow { Name = "KnotRow", Id = "three_knots", Knots = knots, Fist = On(spots[4].X, spots[4].Y), Knot = knot, Finger = finger }, Transform3D.Identity);
        Put(new Sight { Name = "KnotStone", Words = Hoof }, new Transform3D(Basis.Identity, stand));
    }

    // ---- the hunters' beach ------------------------------------------------------------------------------
    /// <summary>By the hunting stones: a shelter of hides, frames for skins, a boat for one.</summary>
    private void Hunters()
    {
        Paint.At = Stand(1062.6f, 184.4f, 150f);
        Paint.Firm = true;
        var ridge = new Vector3(0, 2.2f, 0);
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Shaft(new Vector3(s * 1.7f, -.3f, 0), ridge + new Vector3(s * 1.7f, 0, 0), .08f, .07f, Tar, 6);
            Paint.Shaft(new Vector3(s * 1.7f, -.2f, -2f), ridge + new Vector3(s * 1.7f, .1f, .1f), .06f, .05f, Tar, 5);
        }
        Paint.Shaft(ridge - Vector3.Right * 2f, ridge + Vector3.Right * 2f, .07f, .07f, Tar, 6);
        for (int i = 0; i < 5; i++)
        {
            float x0 = -1.9f + i * .76f, x1 = x0 + .8f;
            Paint.Quad(ridge + new Vector3(x0, .06f, .1f), ridge + new Vector3(x1, .06f, .1f), new Vector3(x1, -.05f, -2.2f), new Vector3(x0, -.05f, -2.2f), Paint(i % 2 == 0 ? "7c5a40" : "93704d") * Paint.Range(.85f, 1.1f));
        }
        Paint.Firm = false;
        for (int i = 0; i < 3; i++) Paint.Block(new Vector3(-1f + i, .01f, -.9f), new Vector3(.9f, .12f, 1.4f), Paint("5f4335") * Paint.Range(.9f, 1.3f), i * .2f, rough: .03f);
        foreach (var (x, z, yaw) in new[] { (1057.4f, 178.8f, 60f), (1058.6f, 173.4f, 100f) })
        {
            Paint.At = Stand(x, z, yaw);
            foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .95f, -.3f, 0), new Vector3(s * .8f, 2.1f, -.4f), .06f, .05f, Tar, 5);
            foreach (float y in new[] { .35f, 1.95f }) Paint.Shaft(new Vector3(-1f, y, -.1f - y * .15f), new Vector3(1f, y, -.1f - y * .15f), .045f, .045f, Tar, 5);
            Paint.Quad(new Vector3(-.62f, 1.75f, -.34f), new Vector3(.62f, 1.75f, -.34f), new Vector3(.74f, .6f, -.18f), new Vector3(-.74f, .6f, -.18f), Paint("b08860"));
            for (int i = 0; i < 6; i++) Paint.Shaft(new Vector3(-.6f + i * .24f, 1.75f, -.34f), new Vector3(-.62f + i * .25f, 1.95f, -.39f), .012f, .012f, Rope, 3);
        }
        Paint.At = Stand(1076.4f, 181.6f, 200f);
        for (int i = 0; i < 6; i++) Paint.Boulder(Radial(i * Tau / 6f) * .5f, .16f, Grey, .8f, 0f, 2, 6);
        Paint.Ring(Up(.02f), .42f, .42f, Night, 10);
        Flush("HuntersCamp", 300f);
        Put(new Coffer { Name = "HunterCoffer", Id = "coffer_HunterCoffer", Holds = new[] { "jerky:2" }, Arrows = 15 }, Stand(1063.6f, 182.6f, 150f) * new Transform3D(Basis.Identity, new Vector3(.9f, .02f, -.9f)));
    }
}
