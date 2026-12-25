using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// Section 8, squares J7 to K9: white sand, white bones, white wood. A long spit has cut a lagoon off from the sea, and
/// somebody has walled up its gate. Since then the sea stands still, and nobody sees what lies at the bottom. This file
/// has the beach, the spit and the salt works; the wall, the bones and the rocks far out are in SaltCoast.Secrets.cs. The
/// ground comes from tools/world_salt.py, the water is moved by Tide.
/// </summary>
public partial class SaltCoast : Section
{
    private static readonly Color Bone = Paint("e6ddca"), White = Paint("cbc3b4"), Drift = Paint("a89d8c"), Salt = Paint("f2f1ec"), Stone_ = Paint("8f8a80"), Slate = Paint("5d6069"), Board = Paint("b09c80"), Old = Paint("7b6c5c"), Rope = Paint("c2af86"),
        Iron = Paint("4b4a50"), Rust = Paint("8a4c37"), Blue = Paint("3a6f86"), Red = Paint("a6443a"), Night = Paint("17171c"), Weed = Paint("4f5b34"), Brick = Paint("8d7a68"), Straw = Paint("cdb27c"), Shell = Paint("f0dccb");

    // [texts]
    private const string PostWords = "Pictures, one below the other. The sun low, and the water low. The sun high, and the water high. The sun low again, and the water low again. The lowest ones have been under water for a long time.";
    private const string Oars = "A board with names, and under every name an oar. None of them is missing. Nobody has left by water.";
    private const string Ledger = "Sacks, counted every evening. On the last one it says: one for the road, one for the door, and one for each of the five.";
    private const string Rail = "From up here one sees the whole lagoon. When it lies dry, the furrows down there look like a hand.";
    private const string Bunk = "Somebody has slept in the bow of this ship, and has scratched a line for every day. Then the lines stop, and a boat is drawn, with three in it and an empty place.";
    private const string Arch = "Two jaws, as high as a house. In between the wind hums a single note.";
    // [/texts]

    private Land.Strand Strand => Land.Salt;
    private Tide _tide;
    // For the tests.
    public Tide Sea => _tide;

    protected override void Raise()
    {
        AddChild(_tide = new Tide { Name = "Tide", Island = Island });
        Beach();
        Pier();
        Spit();
        SaltWorks();
        SeaWall();
        Bones();
        Rocks();
    }

    private Vector3 At(Vector2 p) => On(p.X, p.Y);

    // ---- the beach ----------------------------------------------------------------------------------------------------------------
    private void Beach()
    {
        // The way down from the huts leads between two jaws of a whale.
        var gate = Stand(Strand.Beach[^1].X, Strand.Beach[^1].Y, -118f);
        Paint.At = gate;
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 })
        {
            var line = new Vector3[9];
            for (int i = 0; i < 9; i++) { float t = i / 8f; line[i] = new Vector3(s * (2.1f + .75f * Sin(t * Pi) - 1.95f * t * t), -.5f + 5.4f * Sin(t * 1.45f), .25f * Sin(t * 5f)); }
            Limb(line, .34f, .11f, Bone, 8);
        }
        Paint.Firm = false;
        foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i++) Paint.Boulder(new Vector3(s * 2.1f, 0, 0) + Radial(i * 1.05f) * Paint.Range(.4f, .75f), Paint.Range(.16f, .3f), Stone_ * Paint.Range(.9f, 1.2f), .7f, 0f, 2, 6);
        Paint.Shaft(new Vector3(-.75f, 4.15f, 0), new Vector3(.75f, 4.15f, 0), .03f, .03f, Rope, 5);
        // Two short ends tie it to the bone.
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .75f, 4.15f, 0), new Vector3(s * 1.05f, 4.57f, -.2f), .025f, .025f, Rope, 5);
        for (int i = 0; i < 5; i++) { float x = -.6f + i * .3f; Paint.Shaft(new Vector3(x, 4.12f, 0), new Vector3(x, 3.6f - .1f * (i % 2), 0), .012f, .012f, Rope, 4); Paint.Boulder(new Vector3(x, 3.5f - .1f * (i % 2), 0), .07f, i % 2 == 0 ? Shell : Bone, 1.2f, 0f, 2, 6, true); }
        Flush("JawGate", 420f, climbable: false);
        Put(new Sight { Name = "JawSight", Words = Arch, Near = 1.9f }, gate * new Transform3D(Basis.Identity, new Vector3(0, .4f, .8f)));

        // A post with pictures: what the sea does when it is allowed to.
        var post = Stand(Strand.Post.X, Strand.Post.Y, -100f);
        Paint.At = post;
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -.6f, 0), new Vector3(.85f, 3.1f, .6f), Stone_, 0f, .06f, .025f);
        Paint.Block(new Vector3(0, -.2f, 0), new Vector3(1.5f, .4f, 1.2f), Slate, rough: .03f);
        Paint.Firm = false;
        for (int k = 0; k < 3; k++)
        {
            float y = 1.98f - k * .62f, sun = k == 1 ? .19f : .05f, sea = k == 1 ? .02f : -.13f;
            Paint.Block(new Vector3(0, y - .24f, -.3f), new Vector3(.66f, .5f, .03f), Night * 1.6f, rough: 0f);
            Disc(new Vector3(k == 0 ? -.2f : k == 1 ? 0 : .2f, y + sun - .03f, -.322f), .065f, Gold);
            Paint.Block(new Vector3(0, y - .22f, -.32f), new Vector3(.6f, .22f + sea, .02f), Blue, rough: 0f);
            for (int i = 0; i < 4; i++) Paint.Boulder(new Vector3(-.24f + i * .16f, y + sea, -.33f), .035f, Salt, .6f, 0f, 2, 5);
        }
        for (int i = 0; i < 13; i++) Paint.Boulder(new Vector3(Paint.Range(-.42f, .42f), Paint.Range(.1f, .95f), Paint.Range(-.33f, -.27f)), Paint.Range(.03f, .07f), Shell * Paint.Range(.8f, 1f), .8f, 0f, 2, 5);
        // Its bell hangs from an arm.
        Paint.Firm = true;
        Paint.Beam(new Vector3(.5f, 0, .1f), new Vector3(.5f, 3.6f, .1f), .16f, .16f, Drift);
        Paint.Firm = false;
        Paint.Beam(new Vector3(.4f, 3.5f, .1f), new Vector3(1.75f, 3.5f, .1f), .14f, .14f, Drift);
        Paint.Beam(new Vector3(.5f, 2.9f, .1f), new Vector3(1.05f, 3.44f, .1f), .09f, .09f, Drift);
        Flush("TidePost", 220f);
        Paint.Shaft(Up(-.12f), Up(-.3f), .05f, .14f, Bronze, 10);
        Paint.Shaft(Up(-.3f), Up(-.66f), .16f, .24f, Bronze, 12);
        Paint.Shaft(Up(-.66f), Up(-.72f), .27f, .28f, Bronze * .8f, 12);
        Paint.Boulder(Up(-.78f), .06f, Iron, 1f, 0f, 2, 6, true);
        var bell = Put(new Node3D { Name = "TideBell" }, post * new Transform3D(Basis.Identity, new Vector3(1.5f, 3.44f, .1f)));
        bell.AddChild(new MeshInstance3D { Mesh = Paint.Bake(Material), VisibilityRangeEnd = 180f });
        _tide.Bell = bell;
        Put(new Sight { Name = "PostSight", Words = PostWords, Near = 2f }, post * new Transform3D(Basis.Identity, new Vector3(0, .6f, -.9f)));

        // Vertebrae in the sand, big enough to sit on, and a fence of ribs along the way.
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        foreach (var (x, z, r) in new[] { (1009.6f, 741.4f, .5f), (1011.2f, 742.6f, .46f), (1013f, 743.4f, .42f), (1007f, 757.6f, .5f), (1012.8f, 779.6f, .44f), (1028f, 798.4f, .5f), (1030.2f, 799.4f, .46f) }) Vertebra(new Transform3D(new Basis(Vector3.Up, x), On(x, z) + Up(.1f)), r);
        Paint.Firm = false;
        for (int i = 0; i < Strand.Beach.Length - 1; i++)
        {
            var (a, b) = (Strand.Beach[i], Strand.Beach[i + 1]);
            var side = (b - a).Normalized().Orthogonal() * 1.9f;
            int n = RoundToInt(a.DistanceTo(b) / 2.3f);
            for (int k = 0; k < n; k++)
            {
                var p = a.Lerp(b, k / (float)n) + side * (k % 2 == 0 ? 1f : -1f);
                var foot = On(p.X, p.Y);
                Limb(new[] { foot - Up(.3f), foot + new Vector3(.08f, .5f, 0), foot + new Vector3(.02f, .95f, .1f), foot + new Vector3(-.18f, 1.3f, .16f) }, .075f, .03f, Bone * Paint.Range(.9f, 1.05f), 6);
            }
        }
        Flush("BeachBones", 260f);
    }

    /// <summary>A round plate that looks along -Z.</summary>
    private void Disc(Vector3 at, float r, Color col)
    {
        for (int i = 0; i < 14; i++) { float a = i * Tau / 14f, b = (i + 1) * Tau / 14f; Paint.Face(at, at + new Vector3(Cos(a) * r, Sin(a) * r, 0), at + new Vector3(Cos(b) * r, Sin(b) * r, 0), at + Vector3.Back, col); }
    }

    private void Vertebra(Transform3D at, float r)
    {
        Paint.At = at;
        Paint.Shaft(new Vector3(0, r * .5f, -r * .6f), new Vector3(0, r * .5f, r * .6f), r, r * .94f, Bone * Paint.Range(.9f, 1.05f), 10);
        Paint.Beam(new Vector3(0, r * 1.2f, 0), new Vector3(0, r * 2.5f, r * .3f), r * .24f, r * .7f, Bone);
        foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * r * .8f, r * .6f, 0), new Vector3(s * r * 2.1f, r * .8f, 0), r * .5f, r * .2f, Bone * .96f, Vector3.Back);
        Paint.At = Transform3D.Identity;
    }

    // ---- the pier on the western shore ------------------------------------------------------------------------------------------------
    private void Pier()
    {
        // It leads out into the lagoon and ends where the planks have rotted away.
        var from = new Vector3(1007.4f, 1.25f, 757.4f);
        var to = new Vector3(1022.4f, 1.05f, 750.6f);
        var way = (to - from).Normalized();
        var side = way.Cross(Vector3.Up).Normalized();
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        int n = 34;
        for (int i = 0; i < n; i++)
        {
            if (i is 19 or 27 or 30 or 31 or 33) continue;
            var p = from.Lerp(to, (i + .5f) / n);
            Paint.Beam(p - side * Paint.Range(1f, 1.18f), p + side * Paint.Range(1f, 1.18f), .43f, .09f, White * Paint.Range(.78f, 1.08f), way);
        }
        for (int i = 0; i <= 6; i++)
            foreach (int s in new[] { -1, 1 })
            {
                var p = from.Lerp(to, i / 6f) + side * s * .95f;
                Paint.Shaft(p with { Y = Land.HeightAt(p.X, p.Z) - .4f }, p + Up(i % 2 == 0 ? .75f : -.04f), .14f, .12f, Drift * Paint.Range(.7f, 1f), 7);
            }
        Paint.Firm = false;
        // Posts that have lost their pier, further out.
        for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) { var p = to + way * (2.6f + i * 2.8f) + side * s * .95f; Paint.Shaft(p with { Y = Land.HeightAt(p.X, p.Z) - .4f }, p + Up(Paint.Range(-1.4f, .5f)), .13f, .1f, Drift * .8f, 7); }
        Flush("OldPier", 300f, group: "wood");
        // The rack with the oars.
        var rack = Stand(1004.8f, 761.6f, 106f);
        Paint.At = rack;
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * 1.7f, -.4f, 0), new Vector3(s * 1.7f, 2f, 0), .14f, .14f, Drift);
        Paint.Firm = false;
        Paint.Beam(new Vector3(-1.9f, 1.9f, 0), new Vector3(1.9f, 1.9f, 0), .16f, .12f, Drift);
        Paint.Block(new Vector3(0, 1.55f, -.07f), new Vector3(3.2f, .26f, .05f), White, rough: .006f);
        for (int i = 0; i < 9; i++)
        {
            float x = -1.45f + i * .36f;
            for (int k = 0; k < 3; k++) Paint.Block(new Vector3(x - .07f + k * .07f, 1.62f, -.1f), new Vector3(.03f, .12f - .03f * (k % 2), .01f), Night, rough: 0f);
            Paint.Shaft(new Vector3(x, .02f, .1f), new Vector3(x, 1.95f, .06f), .032f, .028f, Board * Paint.Range(.8f, 1.1f), 6);
            Paint.Block(new Vector3(x, -.02f, .1f), new Vector3(.17f, .62f, .035f), i % 3 == 0 ? Red : i % 3 == 1 ? Blue : Board, rough: .004f);
        }
        Flush("OarRack", 160f);
        Put(new Sight { Name = "OarSight", Words = Oars, Near = 1.8f }, rack * new Transform3D(Basis.Identity, new Vector3(0, .5f, -.8f)));
        // One boat lies on the bottom, with a chest in it that only the ebb uncovers.
        var hull = new Transform3D(new Basis(Vector3.Up, 2.2f) * new Basis(Vector3.Back, .24f), On(1033.6f, 778f) + Up(.12f));
        Boat(hull, 1f, White);
        Flush("SunkenBoat", 200f, group: "wood");
        var spot = hull * new Vector3(0, .22f, .2f);
        Put(new Coffer { Name = "LagoonCoffer", Id = "coffer_LagoonCoffer", Holds = new[] { "pocket" } }, new Transform3D(new Basis(Vector3.Up, 2.2f + Pi / 2f), spot));
    }

    /// <summary>A rowing boat, five metres long. Its bow looks along -Z.</summary>
    private void Boat(Transform3D at, float k, Color wood)
    {
        Paint.At = at;
        Paint.Firm = true;
        const int parts = 9;
        for (int row = 0; row < 3; row++)
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < parts; i++)
                {
                    Vector3 P(float t, float h) { float w = .85f * Pow(Max(0f, Sin(Clamp(t * .86f + .14f, 0f, 1f) * Pi)), .62f); return new Vector3(s * w * (.45f + .55f * h), .02f + h * .62f + .22f * Pow(2f * t - 1f, 2f), (t - .5f) * 5f) * k; }
                    float a = i / (float)parts, b = (i + 1f) / parts;
                    Paint.Quad(P(a, row / 3f), P(b, row / 3f), P(b, (row + 1.06f) / 3f), P(a, (row + 1.06f) / 3f), wood * Paint.Range(.78f, 1.05f));
                    Paint.Quad(P(a, (row + 1.06f) / 3f), P(b, (row + 1.06f) / 3f), P(b, row / 3f), P(a, row / 3f), wood * Paint.Range(.6f, .8f));
                }
        for (int i = 0; i < 6; i++) Paint.Block(new Vector3(0, .02f, -1.7f + i * .68f) * k, new Vector3(.8f, .05f, .64f) * k, wood * Paint.Range(.7f, .95f), rough: .006f);
        Paint.Firm = false;
        foreach (float z in new[] { -1.3f, 1.3f }) Paint.Block(new Vector3(0, .42f, z) * k, new Vector3(1.4f, .06f, .3f) * k, wood * .9f, rough: .006f);
        Paint.At = Transform3D.Identity;
    }

    // ---- the spit -----------------------------------------------------------------------------------------------------------------------
    private void Spit()
    {
        // The bow of a ship stands upright in the sand. Its ribs are white, and one can climb up to the rail.
        var at = Stand(Strand.Bow.X, Strand.Bow.Y, 100f);
        Paint.At = at;
        Paint.Firm = true;
        const float high = 6.2f, half = 2.9f, deep = 4.6f;
        // Two sides that meet in a stem at -Z, planks from the keel to the rail; what lies behind has gone.
        for (int row = 0; row < 11; row++)
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 6; i++)
                {
                    if (row is > 2 and < 8 && (row * 7 + i * 5 + (s > 0 ? 3 : 0)) % 9 == 0) continue;       // holes
                    // Every plank lies over the upper edge of the one below it.
                    Vector3 P(float t, float h, float lap = 0f) { float y = h * high; return new Vector3(s * (half * Pow(t, .7f) * (.45f + .55f * h) + lap), y - .5f, -deep * (1f - t) * (1f + .22f * h) + .4f - lap * .5f); }
                    float a = i / 6f, b = (i + 1f) / 6f, u = row / 11f, v = (row + 1.1f) / 11f;
                    var col = (row % 4 == 2 ? Drift : White.Lerp(Straw, .18f)) * Paint.Range(.74f, 1.16f);
                    var inside = new Vector3(0, u * high, 1.6f);
                    Vector3 p0 = P(a, u, .13f), p1 = P(b, u, .13f), p2 = P(b, v), p3 = P(a, v), q0 = P(a, u, -.02f), q1 = P(b, u, -.02f);
                    Paint.Face(p0, p1, p2, inside, col);
                    Paint.Face(p0, p2, p3, inside, col);
                    // Its lower edge, and the side that looks into the ship.
                    Paint.Face(p0, p1, q1, (p2 + p3) / 2f, col * .5f);
                    Paint.Face(p0, q1, q0, (p2 + p3) / 2f, col * .5f);
                    var outside = (p0 + p1) / 2f * 2f - inside;
                    Paint.Face(q0, q1, p2, outside, col * .74f);
                    Paint.Face(q0, p2, p3, outside, col * .74f);
                }
        for (int i = 0; i < 7; i++) Paint.Beam(new Vector3(0, -.6f + i * .98f, -deep * (1f + .22f * i / 6.4f) + .3f), new Vector3(0, .42f + i * .98f, -deep * (1f + .22f * (i + 1) / 6.4f) + .3f), .3f, .34f, Drift, Vector3.Right);
        // The deck at its top, a floor below, and a ladder between them.
        for (int i = 0; i < 9; i++)
        {
            float z = -4.3f + i * .52f, w = half * Pow(Clamp((z + 4.9f) / 4.9f, 0f, 1f), .7f);
            if (i < 8) Paint.Block(new Vector3(0, high - 1.55f, z), new Vector3(w * 1.86f, .1f, .5f), White * Paint.Range(.85f, 1.05f), rough: .006f);
            if (i > 1) Paint.Block(new Vector3(0, .02f, z), new Vector3(w * 1.1f, .1f, .5f), Drift * Paint.Range(.8f, 1.05f), rough: .006f);
        }
        foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(.9f + s * .34f, -.3f, 1.5f), new Vector3(.9f + s * .34f, high - 1.2f, -.06f), .12f, .14f, Drift);
        for (int i = 0; i < 13; i++) { float t = (i + 1f) / 14f; Paint.Beam(new Vector3(.56f, Lerp(-.2f, high - 1.4f, t), Lerp(1.47f, .04f, t)), new Vector3(1.24f, Lerp(-.2f, high - 1.4f, t), Lerp(1.47f, .04f, t)), .1f, .16f, Board, Vector3.Up); }
        Paint.Barrier(new Vector3(.5f, -.3f, 1.62f), new Vector3(1.3f, -.3f, 1.62f), new Vector3(1.3f, high - 1.42f, .1f));
        Paint.Barrier(new Vector3(.5f, -.3f, 1.62f), new Vector3(1.3f, high - 1.42f, .1f), new Vector3(.5f, high - 1.42f, .1f));
        Paint.Firm = false;
        // What still hangs on it: a carved bird, a rope, weed.
        Paint.Beam(new Vector3(0, high - .5f, -deep * 1.22f + .2f), new Vector3(0, high + .5f, -deep * 1.22f - 1.3f), .34f, .3f, Drift);
        Paint.Boulder(new Vector3(0, high + .62f, -deep * 1.22f - 1.4f), .3f, Bone, .9f, 0f, 3, 8, true);
        Paint.Face(new Vector3(-.09f, high + .66f, -deep * 1.22f - 1.6f), new Vector3(.09f, high + .66f, -deep * 1.22f - 1.6f), new Vector3(0, high + .52f, -deep * 1.22f - 2.1f), new Vector3(0, high + .7f, -deep), Gold);
        for (int i = 0; i < 7; i++) Paint.Shaft(new Vector3(-2.3f + i * .42f, high - 1.52f, -.43f), new Vector3(-2.26f + i * .42f, high - 2.55f - (i % 3) * .5f, -.38f), .03f, .012f, Weed * Paint.Range(.8f, 1.2f), 4);
        Paint.Block(new Vector3(-.9f, .14f, -1.7f), new Vector3(.8f, .16f, 1.8f), Straw * .8f, rough: .02f);
        for (int i = 0; i < 17; i++) Paint.Block(new Vector3(-1.95f + i % 9 * .1f, 1.2f - i / 9 * .24f, -.62f + i % 9 * .02f), new Vector3(.018f, .16f, .02f), Night, rough: 0f);
        Flush("ShipBow", 760f, group: "wood");
        Put(new Coffer { Name = "BowCoffer", Id = "coffer_BowCoffer", Holds = new[] { "ringcap", "sunwort" }, Arrows = 15 }, at * new Transform3D(new Basis(Vector3.Up, 0f), new Vector3(.1f, high - 1.44f, -2.7f)));
        Put(new Sight { Name = "RailSight", Words = Rail, Near = 1.7f }, at * new Transform3D(Basis.Identity, new Vector3(-.9f, high - 1f, -1f)));
        Put(new Sight { Name = "BunkSight", Words = Bunk, Near = 1.5f }, at * new Transform3D(Basis.Identity, new Vector3(-.6f, .5f, -.6f)));

        // White trunks that the sea has brought, along the whole of it.
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        foreach (var (x, z, turn, size) in new[] { (1090.4f, 746.6f, .4f, 1f), (1096.6f, 772f, 1.2f, 1.15f), (1086.4f, 789.4f, 2.1f, .9f), (1076.4f, 803.4f, .2f, 1.1f), (1070.4f, 709.6f, 1.7f, .95f) })
        {
            var p = On(x, z) + Up(.18f);
            var d = Radial(turn);
            Limb(new[] { p - d * 2.4f * size, p - d * .8f * size + Up(.12f), p + d * .9f * size + Up(.2f), p + d * 2.3f * size + Up(.65f) }, .3f * size, .12f, White, 8);
            for (int i = 0; i < 4; i++) { var q = p + d * (.4f + i * .55f) * size; Limb(new[] { q, q + new Vector3(Cos(turn + 1.4f + i), .6f, Sin(turn + 1.4f + i)) * .5f, q + new Vector3(Cos(turn + 1.1f + i), 1.2f, Sin(turn + 1.1f + i)) * .85f }, .08f, .02f, White * .95f, 5); }
        }
        Paint.Firm = false;
        Flush("WhiteWood", 300f);
    }

    // ---- the salt works ------------------------------------------------------------------------------------------------------------------------
    /// <summary>Around the pans: heaps of salt, a shed, and a wind pump that still turns whenever the sea breathes.</summary>
    private void SaltWorks()
    {
        var pans = new Transform3D(new Basis(Vector3.Up, DegToRad(-13f)), Land.Landmark("Salt works"));
        Vector3 Ground(float x, float z) { var p = pans * new Vector3(x, 0, z); return On(p.X, p.Z); }
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        foreach (var (x, z, r) in new[] { (11.4f, -4.6f, 1.7f), (12.6f, -.6f, 1.35f), (11.2f, 3.6f, 1.55f), (-5.4f, 10.2f, 1.2f), (1.2f, 10.8f, 1.6f) })
        {
            var foot = Ground(x, z) - Up(.15f);
            Paint.Shaft(foot, foot + Up(r * 1.05f), r, r * .12f, Salt, 11);
        }
        Paint.Firm = false;
        for (int i = 0; i < 30; i++) { var p = Ground(Paint.Range(-9f, 13f), Paint.Range(-9f, 12f)); Paint.Boulder(p, Paint.Range(.06f, .2f), Salt * Paint.Range(.9f, 1f), .5f, 0f, 2, 5); }
        Flush("SaltHeaps", 420f);

        // The shed: a roof on posts, sacks in rows, rakes with wide wooden combs.
        var shed = new Transform3D(pans.Basis * new Basis(Vector3.Up, Pi / 2f), Ground(-13.4f, 1.4f));
        Paint.At = shed;
        Paint.Firm = true;
        foreach (int a in new[] { -1, 0, 1 }) foreach (int b in new[] { -1, 1 }) Paint.Beam(new Vector3(a * 2.6f, -.6f, b * 1.5f), new Vector3(a * 2.6f, b < 0 ? 2.9f : 2.3f, b * 1.5f), .18f, .18f, Drift);
        for (int i = 0; i < 12; i++) Paint.Block(new Vector3(-2.75f + i * .5f, -.1f, -1.56f), new Vector3(.47f, 2.7f, .08f), White * Paint.Range(.72f, 1f), rough: .008f);
        for (int i = 0; i < 12; i++) Paint.Beam(new Vector3(-2.95f + i * .54f, 3.14f, -1.95f), new Vector3(-2.95f + i * .54f, 2.34f, 2.05f), .53f, .09f, (i % 4 == 1 ? Drift : White) * Paint.Range(.72f, 1f), Vector3.Right);
        // A pole on either row of posts carries the boards.
        foreach (var (y, z) in new[] { (2.95f, -1.5f), (2.35f, 1.5f) }) Paint.Shaft(new Vector3(-3.1f, y, z), new Vector3(3.15f, y, z), .075f, .075f, Drift, 7);
        for (int j = 0; j < 2; j++) for (int i = 0; i < 5 - j; i++) Paint.Boulder(new Vector3(-2.2f + i * .62f + j * .3f, .3f + j * .42f, -1.05f), .37f, Paint(i % 2 == 0 ? "b7a684" : "a8977a"), .72f, 0f, 3, 8, true);
        Paint.Firm = false;
        for (int i = 0; i < 3; i++) { float x = 1.1f + i * .42f; Paint.Shaft(new Vector3(x, .05f, -1.2f), new Vector3(x + .1f, 2.2f, -1.48f), .03f, .03f, Board, 6); Paint.Block(new Vector3(x, .02f, -1.18f), new Vector3(.62f, .14f, .05f), Board * .9f, rough: .004f); }
        Paint.Block(new Vector3(.4f, .72f, -1.2f), new Vector3(.9f, .06f, .5f), Board, rough: .004f);
        Paint.Block(new Vector3(.4f, .78f, -1.2f), new Vector3(.42f, .05f, .32f), Salt * .9f, .15f, rough: .003f);
        foreach (float x in new[] { .05f, .75f }) Paint.Block(new Vector3(x, -.1f, -1.2f), new Vector3(.08f, .82f, .4f), Drift, rough: .004f);
        Flush("SaltShed", 300f, group: "wood");
        Put(new Coffer { Name = "SaltCoffer", Id = "coffer_SaltCoffer", Holds = new[] { "fish:2", "bread:2" }, Arrows = 10 }, Lies(shed * new Vector3(2f, 0, -.35f), shed.Basis * new Basis(Vector3.Up, -.3f)));
        // It lies the way the ground does.
        Transform3D Lies(Vector3 p, Basis turn) => new(new Basis(new Quaternion(Vector3.Up, Land.NormalAt(p.X, p.Z))) * turn, On(p.X, p.Z));
        Put(new Sight { Name = "SaltSight", Words = Ledger, Near = 1.6f }, shed * new Transform3D(Basis.Identity, new Vector3(.4f, .5f, -.4f)));

        // The pump: a tower of beams, four sails, and a rod that goes up and down in its well.
        var foot_ = Ground(-3.2f, -11.6f);
        var pump = new Transform3D(pans.Basis * new Basis(Vector3.Up, .5f), foot_);
        Paint.At = pump;
        Paint.Firm = true;
        const float tall = 7.4f;
        foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Paint.Beam(new Vector3(a * 1.6f, -.5f, b * 1.6f), new Vector3(a * .42f, tall, b * .42f), .24f, .24f, Drift);
        Paint.Block(new Vector3(0, tall - .1f, 0), new Vector3(1.4f, .3f, 1.7f), Drift * .8f, rough: .01f);
        Paint.Shaft(Up(-.5f), Up(.75f), 1.02f, .94f, Stone_, 12);
        Paint.Firm = false;
        for (int j = 1; j < 4; j++) { float t = j / 4f, w = Lerp(1.6f, .42f, t), y = Lerp(-.5f, tall, t); for (int k = 0; k < 4; k++) { var p = new Vector3(k is 0 or 3 ? -w : w, y, k < 2 ? -w : w); int m = (k + 1) % 4; var q = new Vector3(m is 0 or 3 ? -w : w, y, m < 2 ? -w : w); Paint.Beam(p, q, .13f, .13f, Drift * .9f); } }
        Paint.Ring(Up(.76f), .8f, .8f, Night, 18);
        Paint.Block(new Vector3(0, tall + .2f, .2f), new Vector3(.8f, .8f, 1.5f), White * .9f, rough: .01f);
        Paint.Beam(new Vector3(-2.6f, .62f, -.4f), new Vector3(-.9f, .9f, -.2f), .3f, .16f, Board);
        Flush("WindPump", 620f);
        for (int k = 0; k < 4; k++)
        {
            var d = new Vector3(Cos(k * Pi / 2f), Sin(k * Pi / 2f), 0);
            var w = d.Cross(Vector3.Back);
            Paint.Beam(Vector3.Zero, d * 3.9f, .12f, .12f, Drift, Vector3.Back);
            for (int i = 0; i < 6; i++) Paint.Quad(d * (.9f + i * .5f), d * (1.38f + i * .5f), d * (1.38f + i * .5f) + w * (.82f + .03f * i) + Vector3.Back * .12f, d * (.9f + i * .5f) + w * (.8f + .03f * i) + Vector3.Back * .12f, (i + k) % 3 == 0 ? Salt * .8f : Salt * .92f);
            for (int i = 0; i < 6; i++) Paint.Quad(d * (.9f + i * .5f) + w * (.8f + .03f * i) + Vector3.Back * .12f, d * (1.38f + i * .5f) + w * (.82f + .03f * i) + Vector3.Back * .12f, d * (1.38f + i * .5f), d * (.9f + i * .5f), Salt * .78f);
        }
        Paint.Shaft(new Vector3(0, 0, -.2f), new Vector3(0, 0, .5f), .2f, .16f, Iron, 9);
        var sails = Paint.Bake(Material);
        for (int i = 0; i < 1; i++) Paint.Shaft(Up(-6.4f), Up(0), .06f, .06f, Iron, 6);
        Paint.Boulder(Up(-6.5f), .3f, Iron, 1f, 0f, 2, 8, true);
        AddChild(new WindPump { Name = "Pump", Sails = sails, Rod = Paint.Bake(Material), Transform = pump * new Transform3D(Basis.Identity, new Vector3(0, tall + .6f, 1.1f)), Turns = () => _tide.Breathes });
    }
}

/// <summary>Four sails and a rod. They stand still as long as the sea does.</summary>
public partial class WindPump : Node3D
{
    public Mesh Sails, Rod;
    public System.Func<bool> Turns;
    private Node3D _sails, _rod;
    private float _speed, _turn;
    private HeroQuest.Audio.SoundLoop _creak;

    public override void _Ready()
    {
        AddChild(_sails = new Node3D());
        _sails.AddChild(new MeshInstance3D { Mesh = Sails, VisibilityRangeEnd = 620f });
        AddChild(_rod = new Node3D { Position = new Vector3(0, 0, -1.1f) });
        _rod.AddChild(new MeshInstance3D { Mesh = Rod, VisibilityRangeEnd = 260f });
        _creak = HeroQuest.Audio.SoundLoop.On(this, "pump_creak", 0f, Vector3.Down * 4f, 1f);
        _turn = .4f;
        if (Turns()) _speed = 1f;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _speed = MoveToward(_speed, Turns() ? 1f : 0f, dt * .2f);
        _creak.Level = _speed;
        _turn += dt * _speed * (.85f + .25f * Sin(Time.GetTicksMsec() * .0004f));
        _sails.Rotation = new Vector3(0, 0, _turn);
        _rod.Position = new Vector3(0, .38f * Sin(_turn * 2f), -1.1f);
    }
}
