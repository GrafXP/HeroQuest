using Godot;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// Section 1, squares D8 to H9: where the hero wakes, the Home fire, the barrow, the old oak, the wreck
/// in the Quiet Bay, and the two Gnarl dens on the way north.
/// </summary>
public partial class HomeMeadows : Section
{
    private static readonly Color Grey = Paint("a49f90"), Pale = Paint("cfc7ae"), Slate = Paint("77797a"), Plank = Paint("8d6a45"), Tar = Paint("4b3a2f"),
        Weathered = Paint("9a8a72"), Cloth = Paint("d8c9a2"), Bone = Paint("e9e0c4"), Rag = Paint("a8402f");

    protected override void Raise()
    {
        Awakening();
        HomeFire();
        Barrow();
        OldOak();
        Wreck();
        GnarlDen("Toll den", 446, 660, 35);
        GnarlDen("Ferry den", 690, 690, -60);
        Wayside();
    }

    // ---- the start ------------------------------------------------------------------------------
    /// <summary>
    /// Five stones around a pavement, one for each warden, their signs turned inwards. The first is broken:
    /// it stands towards the Cliff Monastery, whose door is broken too.
    /// </summary>
    private void Awakening()
    {
        var center = Land.Start;
        Paint.At = new Transform3D(Basis.Identity, center);
        Paint.Firm = true;
        Paint.Shaft(Up(-.5f), Up(.1f), 3.3f, 3.2f, Grey, 20);
        Paint.Shaft(Up(-.5f), Up(.22f), 2.7f, 2.6f, Pale, 20);
        Paint.Firm = false;
        Paint.Seal(Up(.235f), 2.45f, true);
        for (int i = 0; i < 5; i++)
        {
            // Turned so that both paths and the view to the north pass between the stones.
            float a = DegToRad(-137f + 72f * i);
            var foot = Radial(a) * 6.2f;
            float yaw = -a + Pi / 2f;
            Paint.At = new Transform3D(Basis.Identity, On(center.X + foot.X, center.Z + foot.Z));
            Paint.Firm = true;
            if (i == 0)
            {
                Paint.Menhir(Vector3.Zero, new Vector3(1.35f, 1.15f, .8f), yaw, Grey, .04f, .5f);
                // Its upper half lies in the grass beside it.
                Paint.Beam(new Vector3(.8f, .3f, -1.3f), new Vector3(1.9f, .2f, -2.7f), 1.1f, .62f, Grey);
            }
            else Paint.Menhir(Vector3.Zero, new Vector3(1.4f, 3.1f + .35f * ((i * 3) % 4), .82f), yaw, Grey, .03f, .6f);
            Paint.Firm = false;
            if (i > 0)
            {
                // A small inlaid sign on the side towards the middle.
                Paint.At *= new Transform3D(new Basis(Vector3.Up, -a - Pi / 2f) * new Basis(Vector3.Right, Pi / 2f), -Radial(a) * .57f + Up(1.95f));
                Paint.Shaft(Up(-.45f), Vector3.Zero, .36f, .3f, Pale, 12);
                Paint.Ring(Up(.006f), .3f, .3f, Dark, 12);
                Paint.Ring(Up(.015f), .3f, .045f, Gold, 12);
                for (int k = 0; k < i + 1; k++)
                {
                    // As many rays as the number of the warden.
                    var ray = Radial(k * Tau / (i + 1f) - Pi / 2f);
                    var wide = ray.Cross(Vector3.Up) * .035f;
                    Paint.Tri(ray * .05f + Up(.02f), ray * .22f + wide + Up(.02f), ray * .22f - wide + Up(.02f), Gold);
                }
                Paint.At = new Transform3D(Basis.Identity, On(center.X + foot.X, center.Z + foot.Z));
            }
            Paint.Shrubs(Radial(a + 1.2f) * .9f, .5f);
        }
        Flush("Awakening", 500f);
    }

    // ---- camp -----------------------------------------------------------------------------------
    private void HomeFire()
    {
        var p = Land.Camp("Home fire");
        var at = new Transform3D(new Basis(Vector3.Up, .5f), p);
        Hearth(at, 1.1f);
        // A lean-to with its back to the sea wind.
        Paint.At = at * new Transform3D(new Basis(Vector3.Up, 0f), new Vector3(0, 0, 4.4f));
        Paint.Firm = true;
        foreach (float x in new[] { -1.9f, 1.9f })
        {
            Paint.Shaft(new Vector3(x, -.3f, -1.1f), new Vector3(x, 2.35f, -1.1f), .09f, .07f, Wood, 6);
            Paint.Shaft(new Vector3(x, 2.25f, -1.2f), new Vector3(x * 1.05f, -.1f, 1.9f), .06f, .06f, Wood, 5);
        }
        Paint.Shaft(new Vector3(-2.1f, 2.3f, -1.1f), new Vector3(2.1f, 2.3f, -1.1f), .07f, .07f, Wood, 6);
        const int folds = 8;
        for (int i = 0; i < folds; i++)
            for (int j = 0; j < 5; j++)
            {
                Vector3 Sheet(int a, int b)
                {
                    float x = Lerp(-2f, 2f, a / (float)folds), t = b / 5f;
                    return new Vector3(x, Lerp(2.36f, .02f, t) - .16f * Sin(t * Pi) - .03f * Sin(a * 2.1f), Lerp(-1.25f, 1.95f, t));
                }
                var stripe = i % 4 == 1 ? Rag : Cloth;
                Paint.Quad(Sheet(i, j), Sheet(i + 1, j), Sheet(i + 1, j + 1), Sheet(i, j + 1), stripe * Paint.Range(.9f, 1.05f));
            }
        Paint.Firm = false;
        Paint.Block(new Vector3(-.75f, 0, -.1f), new Vector3(.95f, .16f, 1.9f), Paint("7b5a3a"), .05f, .04f);     // bed roll
        Paint.Block(new Vector3(-.75f, .14f, .62f), new Vector3(.8f, .16f, .4f), Cloth, .05f, .1f);
        // Wood pile and seats around the fire.
        Paint.At = at * new Transform3D(new Basis(Vector3.Up, .35f), new Vector3(4.3f, 0, 1.9f));
        Paint.Firm = true;
        for (int row = 0; row < 3; row++)
            for (int i = 0; i < 5 - row; i++)
                Paint.Shaft(new Vector3(-.85f, .16f + row * .27f, (i - (4 - row) / 2f) * .31f), new Vector3(.85f, .16f + row * .27f, (i - (4 - row) / 2f) * .31f), .15f, .15f, i % 2 == 0 ? Wood : Plank, 6);
        foreach (var (x, z, yaw) in new[] { (-2.7f, .3f, 1.45f), (.4f, -2.7f, .1f), (2.7f, -.7f, 1.8f) })
        {
            Paint.At = at * new Transform3D(new Basis(Vector3.Up, yaw), new Vector3(x, 0, z));
            Paint.Shaft(new Vector3(-1.1f, .2f, 0), new Vector3(1.1f, .22f, 0), .25f, .22f, Wood, 8);
        }
        Paint.Firm = false;
        // The banner can be seen from the hills.
        Paint.At = at;
        Paint.Standard(new Vector3(-4.2f, 0, 2.6f), 5.2f, true);
        Flush("HomeFire", 420f);
        Put(new ArrowRack { Fills = 30 }, at * new Transform3D(Basis.Identity, new Vector3(-3.5f, 0, 4.1f)));
        foreach (var (x, z) in new[] { (3.1f, 4.4f), (3.8f, 3.9f) }) Put(new Urn(), at * new Transform3D(Basis.Identity, new Vector3(x, 0, z)));
        Put(new Checkpoint { Name = "HomeFireRest", Size = new Vector3(11, 4, 11) }, at * new Transform3D(Basis.Identity, new Vector3(1.6f, 0, -1.7f)));
    }

    /// <summary>A ring of stones with crossed logs and a fire.</summary>
    private void Hearth(Transform3D at, float size)
    {
        Paint.At = at;
        for (int i = 0; i < 9; i++) Paint.Boulder(Radial(i * Tau / 9f) * .82f * size + Up(.04f), .22f * size, Slate, .8f, .1f, 2, 6);
        for (int i = 0; i < 3; i++)
        {
            var d = Radial(i * Pi / 3f + .3f) * .62f * size;
            Paint.Shaft(-d + Up(.08f), d + Up(.24f), .09f, .08f, Tar, 6);
        }
        Paint.Ring(Up(.02f), .8f * size, .8f * size, Paint("3a322d"), 14);
        Put(new Campfire { Size = size }, at);
    }

    // ---- barrow ---------------------------------------------------------------------------------
    /// <summary>
    /// A passage grave. The mound is ground, the hollow in it comes from tools/gen_world.py: 6 x 6 m of
    /// chamber around the middle and a passage 2 m wide to the south. A cracked wall shuts it.
    /// </summary>
    private void Barrow()
    {
        var spot = Land.Landmark("Barrow");
        float floor = System.Array.Find(Land.Roofs, r => r.Name == "Barrow").Floor;
        var middle = new Vector3(spot.X, floor, spot.Z);
        Cover("Barrow", 2.72f);

        Paint.At = new Transform3D(Basis.Identity, middle);
        Paint.Firm = true;
        void Wall(Vector3 from, Vector3 to, float height, float thick)
        {
            // Upright slabs side by side, none like its neighbour.
            var run = to - from;
            int n = Max(1, RoundToInt(run.Length() / 1.15f));
            float yaw = Atan2(-run.Z, run.X);
            for (int i = 0; i < n; i++)
            {
                var foot = from + run * ((i + .5f) / n);
                Paint.Block(foot - Up(.2f), new Vector3(run.Length() / n * 1.05f, height + .2f + Paint.Range(-.05f, .12f), thick), Grey * Paint.Range(.72f, .95f), yaw, .03f, .035f);
            }
        }
        Wall(new Vector3(-3.6f, 0, -3.27f), new Vector3(3.6f, 0, -3.27f), 2.8f, .8f);
        foreach (int side in new[] { -1, 1 })
        {
            Wall(new Vector3(side * 3.27f, 0, -3.6f), new Vector3(side * 3.27f, 0, 3.6f), 2.8f, .8f);
            Wall(new Vector3(side * 1f, 0, 3.4f), new Vector3(side * 3.6f, 0, 3.4f), 2.8f, .8f);
            Wall(new Vector3(side * 1.4f, 0, 3.8f), new Vector3(side * 1.4f, 0, 9f), 2.8f, .8f);
            // Outside the mouth the walls sink with the mound.
            for (int i = 0; i < 5; i++)
            {
                float z = 10.6f + i * 1.15f, d = z / 15.5f, high = 5.4f * Pow(Max(0f, 1f - d * d), 1.3f);
                Paint.Block(new Vector3(side * (1.42f + i * .1f), -.3f, z), new Vector3(.8f, high + .62f, 1.18f), Grey * Paint.Range(.78f, 1f), Paint.Range(-.05f, .05f), .08f, .05f);
            }
            Paint.Menhir(new Vector3(side * 1.85f, 0, 9.6f), new Vector3(1.35f, 3.55f, 1.05f), .2f * side, Pale, .02f, .4f);
        }
        for (int i = 0; i < 6; i++) Paint.Beam(new Vector3(-3.9f, 2.96f, -3.2f + i * 1.28f), new Vector3(3.9f, 2.96f, -3.2f + i * 1.28f), 1.32f, .42f, Grey * Paint.Range(.6f, .75f));
        for (int i = 0; i < 5; i++) Paint.Beam(new Vector3(-2f, 2.94f, 4.35f + i * 1.12f), new Vector3(2f, 2.94f, 4.35f + i * 1.12f), 1.16f, .4f, Grey * Paint.Range(.62f, .8f));
        Paint.Beam(new Vector3(-2.7f, 3.42f, 9.55f), new Vector3(2.7f, 3.5f, 9.5f), 1.3f, .74f, Pale);            // the great lintel
        Paint.Block(new Vector3(0, -.24f, 2.6f), new Vector3(6.6f, .27f, 13.4f), Slate * .8f, 0f, 0f, .01f);      // paving
        Paint.Block(new Vector3(0, 0, -1.4f), new Vector3(1.7f, .62f, .95f), Pale, 0f, .05f);                     // the bier
        Paint.Firm = false;
        // The first picture of the story: five figures around a dark ring. They look inwards.
        Paint.At = new Transform3D(new Basis(Vector3.Right, Pi / 2f), middle + new Vector3(0, 1.72f, -2.8f));
        Paint.Ring(Vector3.Zero, .98f, .98f, Pale, 28);
        Paint.Ring(Up(.012f), .34f, .34f, Paint("231b2b"), 20);
        for (int i = 0; i < 5; i++)
        {
            var dir = Radial(-Pi / 2f + i * Tau / 5f);
            var wide = dir.Cross(Vector3.Up) * .13f;
            var ink = i == 0 ? Rag : Paint("5b4636");
            Paint.Tri(dir * .86f + wide + Up(.012f), dir * .86f - wide + Up(.012f), dir * .47f + Up(.012f), ink);
            Paint.Ring(dir * .55f + Up(.02f), .075f, .075f, ink, 8);
        }
        Flush("Barrow", 260f);
        Put(new CrackedWall { Name = "BarrowSeal", Size = new Vector2(2.15f, 2.8f) }, new Transform3D(Basis.Identity, middle + new Vector3(0, .02f, 8.3f)));
        Put(new Pickup { Name = "BarrowTreasure", Kind = Pickup.Treasure.HeartVessel, Id = "home_barrow" }, new Transform3D(Basis.Identity, middle + new Vector3(0, .1f, .5f)));
        foreach (var (x, z) in new[] { (-2.4f, -2.3f), (2.4f, -2.2f), (2.3f, 2f) }) Put(new Urn(), new Transform3D(Basis.Identity, middle + new Vector3(x, .03f, z)));
    }

    // ---- old oak --------------------------------------------------------------------------------
    /// <summary>The largest tree of the island. Three chimes hang in it; when all have sung, it gives up its treasure.</summary>
    private void OldOak()
    {
        var root = Land.Landmark("Old oak");
        Paint.At = new Transform3D(Basis.Identity, root);
        var bark = Paint("6a4b36");
        var fork = new Vector3(.3f, 7.2f, -.2f);
        Paint.Firm = true;
        Paint.Shaft(Up(-.8f), new Vector3(.1f, 2.4f, 0), 2.1f, 1.45f, bark, 12);
        Paint.Shaft(new Vector3(.1f, 2.3f, 0), fork, 1.47f, 1.15f, bark, 12);
        for (int i = 0; i < 9; i++)
        {
            float a = i * Tau / 9f + .2f;
            var bow = Radial(a) * Paint.Range(1.8f, 2.2f) + Up(.55f);
            Paint.Shaft(Radial(a) * .9f + Up(1.7f), bow, .5f, .38f, bark, 6);
            Paint.Shaft(bow, Radial(a + .2f) * Paint.Range(3.6f, 4.8f) - Up(.5f), .38f, .12f, bark, 6);
        }
        var limbs = new Vector3[8];
        for (int i = 0; i < limbs.Length; i++)
        {
            float a = i * 2.4f + .4f, low = i < 5 ? 1f : 0f;
            var elbow = fork + Radial(a) * (low > 0 ? 3.4f : 1.9f) + Up(low > 0 ? 1.1f + .3f * i : 3.6f);
            limbs[i] = fork + Radial(a + .18f) * (low > 0 ? 7.2f : 3.6f) + Up(low > 0 ? 2.2f + .7f * i : 7f + .5f * (i - 5));
            Paint.Shaft(fork - Up(.9f), elbow, .72f, .46f, bark, 8);
            Paint.Shaft(elbow, limbs[i], .46f, .2f, bark, 7);
        }
        Paint.Firm = false;
        var leaves = new[] { Paint("85ad4c"), Paint("9dbf52"), Paint("749f4a") };
        for (int i = 0; i < limbs.Length; i++)
        {
            var col = leaves[i % 3] * Paint.Range(.9f, 1.1f);
            Paint.Crown(limbs[i] + Up(.9f), 3.3f, col, .8f);
            for (int j = 0; j < 7; j++) Paint.Crown(limbs[i] + Up(.9f) + Radial(j * .9f + i) * Paint.Range(2.2f, 3.2f) + Up(Paint.Range(-.8f, 1.4f)), Paint.Range(1f, 1.8f), col * Paint.Range(.84f, 1.2f), .85f);
        }
        Paint.Crown(fork + Up(7.2f), 3.9f, leaves[1], .8f);
        for (int i = 0; i < 9; i++) Paint.Shrubs(Radial(i * .7f + .3f) * Paint.Range(2.6f, 3.4f), .6f);
        // Mushrooms in a ring, where the treasure will stand.
        for (int i = 0; i < 11; i++)
        {
            var m = new Vector3(0, 0, 6.2f) + Radial(i * Tau / 11f) * 1.7f;
            m.Y = Land.HeightAt(root.X + m.X, root.Z + m.Z) - root.Y;
            float h = Paint.Range(.12f, .24f);
            Paint.Shaft(m - Up(.05f), m + Up(h), .035f, .03f, Bone, 5);
            Paint.Shaft(m + Up(h * .8f), m + Up(h * 1.45f), h * .62f, 0f, Rag, 7);
        }
        Flush("OldOak", 700f);

        var gift = new Reveal { Name = "OakGift" };
        gift.AddChild(new Pickup { Name = "OakTreasure", Kind = Pickup.Treasure.BreathVessel, Id = "old_oak" });
        var latch = new Latch { Name = "OakLatch", Needs = 3, Target = "../OakGift" };
        bool taken = Core.GameState.Done.Contains("old_oak");
        Put(gift, new Transform3D(Basis.Identity, On(root.X, root.Z + 6.2f)));
        AddChild(latch);
        for (int i = 0; i < 3; i++)
        {
            // Under the three widest limbs, out of reach of any blade.
            var hang = limbs[i].Lerp(fork, .22f);
            float rope = 2.1f - .3f * i;
            var chime = new Chime { Name = $"Chime{i + 1}", Pitch = 1f + .125f * i + (i == 2 ? .25f : 0f), Rope = rope, Target = taken ? null : latch };
            Put(chime, new Transform3D(Basis.Identity, root + hang - Up(rope + .3f)));
        }
    }

    // ---- wreck ----------------------------------------------------------------------------------
    private void Wreck()
    {
        var spot = Land.Landmark("Wreck");
        // She ran aground bow first and lies on her side.
        var frame = new Transform3D(new Basis(Vector3.Up, 2.35f) * new Basis(Vector3.Right, .24f) * new Basis(Vector3.Back, -.06f), new Vector3(spot.X, -1.0f, spot.Z));
        Paint.At = frame;
        const float length = 17f;
        const int frames = 14, strakes = 7;
        Vector3 Hull(float s, float t, int side)
        {
            float wide = 2.7f * Pow(Sin(Pi * Clamp(.10f + .82f * s, 0f, 1f)), .62f), rise = 1.9f * Pow(Abs(2f * s - 1f), 3.2f);
            return new Vector3((s - .5f) * length, rise * (1f - .3f * t) + 3.3f * Pow(t, 1.7f), side * wide * Pow(t, .52f));
        }
        Paint.Firm = true;
        for (int i = 0; i < frames; i++)
        {
            float s = i / (float)frames, e = (i + 1f) / frames;
            Paint.Beam(Hull(s, 0, 1) - Up(.12f), Hull(e, 0, 1) - Up(.12f), .34f, .34f, Tar);
            foreach (int side in new[] { -1, 1 })
            {
                // The sea has opened the side that faces it.
                int torn = side > 0 ? (int)(2.2f + 2.3f * Abs(Sin(i * 1.7f))) : 0;
                for (int j = 0; j < strakes - torn; j++)
                {
                    if (Paint.Range(0, 1) < (side > 0 ? .16f : .05f)) continue;
                    float a = j / (float)strakes + .012f, b = (j + 1f) / strakes - .012f;
                    Paint.Quad(Hull(s, a, side), Hull(e, a, side), Hull(e, b, side), Hull(s, b, side), (j == strakes - 1 ? Rag * .75f : j % 3 == 1 ? Weathered : Plank) * Paint.Range(.72f, 1.05f));
                }
                for (int j = 0; j < 5; j++)
                {
                    float limit = side > 0 && i % 3 != 0 ? .8f : 1.08f;
                    float a = j / 5f * limit, b = (j + 1) / 5f * limit;
                    var inward = new Vector3(0, .1f, -side * .1f);
                    Paint.Beam(Hull(s, a, side) + inward, Hull(s, b, side) + inward, .2f, .17f, Tar);
                }
            }
        }
        // What is left of the deck, and the stern above it.
        for (int i = 0; i < 9; i++)
        {
            float s = .60f + i * .036f;
            var l = Hull(s, .66f, -1);
            var r = Hull(s, i is 3 or 4 ? .30f : .62f, 1) with { Y = l.Y };
            Paint.Beam(l, r, .56f, .12f, Weathered * Paint.Range(.8f, 1.1f));
        }
        for (int i = 0; i < 4; i++)
        {
            float t = .7f + i * .11f;
            Paint.Beam(Hull(.985f, t, -1) + Up(.1f), Hull(.985f, t, 1) + Up(.1f), .16f, .42f, Plank * Paint.Range(.8f, 1f));
        }
        Paint.Shaft(new Vector3(-.4f, .3f, 0), new Vector3(1.3f, 8.8f, .7f), .27f, .19f, Tar, 8);                   // the mast
        Paint.Shaft(new Vector3(.2f, 6.6f, -2.7f), new Vector3(1.7f, 5.7f, 3.4f), .13f, .1f, Tar, 6);
        Paint.Shaft(Hull(.02f, .9f, 1) with { Z = 0 }, new Vector3(-11.6f, 4.9f, 0), .2f, .09f, Tar, 7);          // bowsprit
        Paint.Firm = false;
        for (int i = 0; i < 9; i++)
            for (int j = 0; j < 6; j++)
            {
                Vector3 Sail(int a, int b)
                {
                    float x = a / 9f, y = b / 6f;
                    var top = new Vector3(.2f, 6.6f, -2.7f).Lerp(new Vector3(1.7f, 5.7f, 3.4f), x);
                    return top + new Vector3(.55f * Sin(y * Pi) + .1f * Sin(a * 1.9f), -y * (2.9f - 1.3f * x + .5f * Sin(a * 2.7f)), 0);
                }
                if (j > 2 && (i * 7 + j * 3) % 5 == 0) continue;
                Paint.Quad(Sail(i, j), Sail(i + 1, j), Sail(i + 1, j + 1), Sail(i, j + 1), Cloth * Paint.Range(.82f, 1f), .25f);
            }
        Flush("Wreck", 600f);

        // Flotsam on the beach, and a jetty nobody has used for years.
        foreach (var (x, z, yaw, size) in new[] { (590f, 846f, .4f, .8f), (586.5f, 851f, 1.2f, .62f), (618f, 834f, .2f, .7f) })
        {
            Paint.At = Stand(x, z, RadToDeg(yaw));
            Paint.Firm = true;
            Paint.Block(Up(-.12f), new Vector3(size, size, size), Plank, 0f, 0f, .02f);
            Paint.Firm = false;
            foreach (float k in new[] { .12f, .78f }) Paint.Block(Up(-.12f + size * k), new Vector3(size * 1.05f, size * .12f, size * 1.05f), Tar, 0f, 0f, .01f);
        }
        var shore = new Vector3(634f, 0, 824f);
        var sea = new Vector3(622f, 0, 846f);
        for (int i = 0; i < 26; i++)
        {
            var a = shore.Lerp(sea, i / 26f);
            var side = (sea - shore).Normalized().Cross(Vector3.Up);
            float y = Max(1.05f, Land.HeightAt(shore.X, shore.Z) + .12f - i * .1f);
            Paint.At = Transform3D.Identity;
            if (i % 5 == 0)
                foreach (int k in new[] { -1, 1 })
                    Paint.Shaft(a + side * k * 1.05f + Up(-3f), a + side * k * 1.05f + Up(y + (i % 10 == 0 ? .75f : .1f)), .14f, .12f, Tar, 6);
            if (i is 9 or 17 or 18) continue;
            Paint.Firm = true;
            Paint.Beam(a - side * Paint.Range(1.15f, 1.3f) + Up(y), a + side * Paint.Range(1.15f, 1.3f) + Up(y), .82f, .1f, Weathered * Paint.Range(.8f, 1.1f));
            Paint.Firm = false;
        }
        Flush("Beach", 320f);
        foreach (var (x, z) in new[] { (592.5f, 848f), (588f, 847f) }) Put(new Urn(), Stand(x, z));
    }

    // ---- dens -----------------------------------------------------------------------------------
    private void GnarlDen(string name, float x, float z, float yaw)
    {
        var at = Stand(x, z, yaw);
        Hearth(at, .85f);
        // Hides over crooked poles, bones, and a rag on a stick.
        foreach (var (px, pz, turn) in new[] { (-3.6f, 2.6f, .7f), (3.9f, 1.9f, -.8f) })
        {
            Paint.At = at * new Transform3D(new Basis(Vector3.Up, turn), new Vector3(px, 0, pz));
            Paint.Firm = true;
            var tip = Up(2.5f);
            for (int i = 0; i < 6; i++)
            {
                var foot = Radial(i * Tau / 6f) * 1.55f - Up(.25f);
                Paint.Shaft(foot, tip + (tip - foot).Normalized() * .5f, .06f, .04f, Tar, 5);
                if (i == 4) continue;                                  // the way in
                var next = Radial((i + 1) * Tau / 6f) * 1.55f - Up(.25f);
                Paint.Tri(foot, next, tip, (i % 2 == 0 ? Paint("7c5a40") : Paint("6a4c37")) * Paint.Range(.85f, 1.1f));
            }
            Paint.Firm = false;
        }
        Paint.At = at * new Transform3D(Basis.Identity, new Vector3(.4f, 0, 4.6f));
        Paint.Shaft(Up(-.3f), new Vector3(.2f, 3.6f, 0), .09f, .05f, Tar, 6);
        for (int j = 0; j < 7; j++)
        {
            Vector3 Edge(int k, float side) => new(.2f + side * (.85f - k * .08f) + .4f, 3.5f - k * .24f, .06f * Sin(k * 1.2f));
            Paint.Quad(new Vector3(.2f, 3.5f - j * .24f, 0), Edge(j, 1f), Edge(j + 1, 1f), new Vector3(.2f, 3.5f - (j + 1) * .24f, 0), Rag * Paint.Range(.7f, 1f), .35f);
        }
        for (int i = 0; i < 7; i++)
        {
            var b = Radial(i * 2.4f) * Paint.Range(1.7f, 3.4f) + Up(.06f);
            var d = Radial(i * 1.3f) * .28f;
            Paint.Shaft(b - d, b + d, .035f, .035f, Bone, 5);
            Paint.Crown(b + d, .07f, Bone, .8f);
            Paint.Crown(b - d, .07f, Bone, .8f);
        }
        Flush(name.Replace(" ", ""), 260f);
        Put(new Urn(), at * new Transform3D(Basis.Identity, new Vector3(-1.9f, 0, 3.9f)));
        var foes = new Vector3[2];
        for (int i = 0; i < 2; i++)
        {
            var p = at * new Vector3(i == 0 ? -2.4f : 2.6f, 0, -1.6f);
            foes[i] = On(p.X, p.Z);
        }
        Put(new Den { Name = name.Replace(" ", "") + "Foes", Foe = GD.Load<PackedScene>("res://scenes/Gnarl.tscn"), Spots = foes }, new Transform3D(Basis.Identity, at.Origin));
    }

    // ---- along the way --------------------------------------------------------------------------
    /// <summary>Field walls, fences and cairns: somebody once lived from this meadow.</summary>
    private void Wayside()
    {
        void DryWall(Vector2 from, Vector2 to, float gapAt)
        {
            float run = from.DistanceTo(to);
            int n = RoundToInt(run / .95f);
            float yaw = Atan2(-(to.Y - from.Y), to.X - from.X);
            Paint.Firm = true;
            for (int i = 0; i < n; i++)
            {
                float t = (i + .5f) / n, gap = Abs(t - gapAt) * run;
                if (gap < 2f) continue;
                var p = from.Lerp(to, t);
                // The wall crumbles towards the gap and towards its ends.
                float high = 1.05f * Min(1f, Min((gap - 1.6f) * .35f + .3f, Min(i, n - 1 - i) * .3f + .35f)) * Paint.Range(.82f, 1.05f);
                Paint.At = new Transform3D(Basis.Identity, On(p.X, p.Y));
                Paint.Block(Up(-.35f), new Vector3(1.02f, high * .62f + .35f, .66f), Grey * Paint.Range(.78f, 1f), yaw + Paint.Range(-.06f, .06f), .04f, .06f);
                Paint.Block(Up(high * .6f), new Vector3(Paint.Range(.7f, .98f), high * .42f, .56f), Pale * Paint.Range(.74f, .95f), yaw + Paint.Range(-.12f, .12f), .08f, .06f);
            }
            Paint.Firm = false;
        }
        DryWall(new(498, 742), new(556, 722), .55f);
        DryWall(new(556, 722), new(566, 678), .3f);
        DryWall(new(498, 742), new(488, 772), .8f);
        DryWall(new(620, 742), new(646, 802), .35f);
        DryWall(new(400, 800), new(452, 786), .62f);
        DryWall(new(400, 800), new(392, 836), .5f);
        Flush("FieldWalls", 260f);

        // Fence posts along the western path. Most rails are gone.
        var way = new Vector2[] { new(522, 779), new(505, 774), new(488, 768), new(470, 761), new(452, 754), new(434, 747) };
        for (int i = 0; i < way.Length - 1; i++)
            for (int k = 0; k < 6; k++)
            {
                var p = way[i].Lerp(way[i + 1], k / 6f) + new Vector2(1.3f, -3.6f);
                var q = way[i].Lerp(way[i + 1], (k + 1) / 6f) + new Vector2(1.3f, -3.6f);
                var a = On(p.X, p.Y);
                var b = On(q.X, q.Y);
                var lean = new Vector3(Paint.Range(-.12f, .12f), 0, Paint.Range(-.12f, .12f));
                Paint.At = Transform3D.Identity;
                Paint.Shaft(a - Up(.3f), a + Up(1.1f) + lean, .08f, .065f, Wood, 5);
                foreach (float h in new[] { .5f, .9f })
                    if (Paint.Range(0, 1) < .52f) Paint.Beam(a + Up(h), b + Up(h + Paint.Range(-.08f, .05f)), .05f, .1f, Weathered);
            }
        Flush("Fence", 200f);

        // Cairns where paths part, and one with a seat on the headland above the southern sea.
        foreach (var (x, z, high) in new[] { (536.5f, 776f, 1.5f), (605.5f, 697f, 1.6f), (380f, 703f, 1.5f), (742f, 872f, 2.7f) })
        {
            Paint.At = Stand(x, z);
            Paint.Firm = true;
            float y = 0f;
            for (int i = 0; y < high; i++)
            {
                float r = Lerp(.62f, .2f, y / high) * (high > 2f ? 1.35f : 1f);
                Paint.Boulder(new Vector3(Paint.Range(-.06f, .06f), y + r * .3f, Paint.Range(-.06f, .06f)), r, i % 2 == 0 ? Grey : Pale, .5f, .15f, 2, 7);
                y += r * .72f;
            }
            Paint.Firm = false;
        }
        Paint.At = Stand(745.5f, 869.5f, 35f);
        Paint.Firm = true;
        Paint.Block(new Vector3(-.7f, -.2f, 0), new Vector3(.35f, .6f, .5f), Grey);
        Paint.Block(new Vector3(.7f, -.2f, 0), new Vector3(.35f, .6f, .5f), Grey);
        Paint.Block(new Vector3(0, .38f, 0), new Vector3(2.1f, .16f, .62f), Pale);
        Flush("Cairns", 300f);
    }
}
