using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// Section 7, squares B3 to D5: stones that stand, and ground that does not. Between the step of rock and the hill lies a
/// bog that swallows whoever stands still. A road of logs led through it, until the last ones who used it let it down
/// behind them; four windlasses bring it up again. On its isle stands the hut of the man who kept the road. Around it: a
/// peat cut, a seat above the sea, and the two secrets, see GreyMoor.Secrets.cs. The ground comes from tools/world_moor.py.
/// </summary>
public partial class GreyMoor : Section
{
    private static readonly Color Peat = Paint("3a2a22"), Turf = Paint("55602f"), Board = Paint("7a6450"), Old = Paint("5b4c40"), Grey = Paint("8b867c"), Flint = Paint("636572"), Pale = Paint("b9b1a0"), Rope = Paint("b7a176"),
        Night = Paint("17151a"), Wool = Paint("a8573c"), Straw = Paint("b89f5e"), Iron = Paint("4a4a52"), Needle = Paint("2f5c44"), Earth = Paint("4a3a2c");
    private static Color Violet => TheSink.Signs[4].SrgbToLinear();

    // [texts]
    private const string Shore = "A stair of logs goes down into the moss and does not come up again. The last log is worn by feet that all went the same way.";
    private const string Ledger = "The book of the road. Every evening the same word: Lit. On the last page three names, a big one, a middle one and a small one, and below them: Let down behind us, so that nobody follows.";
    private const string Hooks = "Three hooks beside the door, a high one, a middle one and a low one. On the low one hangs a child's mitten with three seams.";
    private const string Bunk = "The blanket is folded. Whoever slept here last did not expect to come back, and did not want to leave a mess.";
    private const string PeatWords = "The steps in the peat are as high as a spade is long. The lowest one is a year, the next one a year, and so on, up to the grass.";
    private const string Tally = "Strokes on a plank, five to a bundle. In the last bundle the fifth is missing.";
    private const string PineWords = "Two worn places on the bench, and a third one that does not reach the ground. From here one sees the tower across the water. When it was lit, they lit theirs.";
    private const string RoadWhole = "The road stands again, from bank to bank. Four lamps burn along it, and the mist keeps away from them.";
    // [/texts]

    private Land.Fen Fen => Land.Moor;
    private Bog _bog;
    private readonly LogRoad[] _roads = new LogRoad[4];
    /// <summary>The road can be walked from one bank to the other.</summary>
    public bool RoadStands => System.Array.TrueForAll(_roads, r => r.Up);
    // For the tests.
    public Bog Moss => _bog;

    protected override void Raise()
    {
        Cover("Cellar", 2.5f);
        AddChild(_bog = new Bog { Name = "Bog", Land = Land });
        Road();
        Hut();
        PeatCut();
        Stair();
        Pine();
        Cellar();
        Row();
        AddChild(new MoorMist { Name = "MoorMist", Land = Land, Lit = () => RoadStands });
    }

    // ---- the road through the bog --------------------------------------------------------------------------------------------
    private void Road()
    {
        var p = Fen.Road;
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = p[i], b = p[i + 1], way = (b - a).Normalized();
            // From the rim of one dry place to the rim of the next.
            float Rim(int k) => k is 0 or 4 ? -.9f : Fen.Isles[k - 1].Z - .55f;
            Vector2 from = a + way * Rim(i), to = b - way * Rim(i + 1), middle = (from + to) / 2f;
            float length = from.DistanceTo(to);
            Paint.At = Transform3D.Identity;
            Paint.Firm = true;
            int logs = RoundToInt(length / .4f);
            for (int k = 0; k < logs; k++)
            {
                float z = (k + .5f) * length / logs - length / 2f, wide = Paint.Range(.86f, 1.04f), lift = Paint.Range(-.02f, .02f);
                Paint.Beam(new Vector3(-wide, .05f + lift, z), new Vector3(wide, .05f + lift, z + Paint.Range(-.04f, .04f)), length / logs * .97f, .2f, (k % 7 == 3 ? Board : Old) * Paint.Range(.78f, 1.15f), Vector3.Back);
            }
            Paint.Firm = false;
            foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .62f, -.16f, -length / 2f - .1f), new Vector3(s * .62f, -.16f, length / 2f + .1f), .13f, .13f, Old * .8f, 6);
            for (int k = 0; k < length / 1.7f; k++) Paint.Boulder(new Vector3(Paint.Range(-.9f, .9f), .16f, Paint.Range(-.5f, .5f) * length), Paint.Range(.1f, .22f), Turf * Paint.Range(.8f, 1.2f), .3f, 0f, 2, 6);
            var turn = new Basis(Vector3.Up, Atan2(way.X, way.Y));
            var body = Loose($"RoadLogs{i + 1}", new Transform3D(turn, new Vector3(middle.X, Fen.Level + .08f, middle.Y)), 420f, "wood");
            // The windlass stands at the far end, a step beside the road.
            var side = new Vector2(-way.Y, way.X) * (i % 2 == 0 ? 1f : -1f);
            var winch = i == 3 ? to + way * 1.9f + side * 1.7f : to + way * 1.1f + side * 1.55f;
            var foot = On(winch.X, winch.Y);
            var post = On(winch.X + side.X * .95f + way.X * .5f, winch.Y + side.Y * .95f + way.Y * .5f);
            Paint.At = Transform3D.Identity;
            Paint.Firm = true;
            Paint.Shaft(post - Up(.5f), post + Up(2.9f), .1f, .08f, Old, 7);
            Paint.Firm = false;
            if (i == 3)
            {
                // Here the bank is steep, and the windlass stands on a round stone.
                for (int k = 0; k < 8; k++) foot.Y = Max(foot.Y, On(foot.X + Cos(k * Pi / 4f) * .38f, foot.Z + Sin(k * Pi / 4f) * .38f).Y);
                Paint.Firm = true;
                Paint.Shaft(foot - Up(1.1f), foot, .62f, .52f, Flint, 12);
                Paint.Firm = false;
            }
            var arm = new Vector3(-side.X, 0, -side.Y);
            Paint.Beam(post + Up(2.78f) - arm * .2f, post + Up(2.78f) + arm * .75f, .1f, .12f, Old);
            Paint.Beam(post + Up(2.2f), post + Up(2.72f) + arm * .5f, .07f, .08f, Old * .9f);
            // Two ropes run from the drum into the moss.
            foreach (int s in new[] { -1, 1 }) Paint.Shaft(foot + Up(.34f), new Vector3(to.X + s * side.X * .5f, Fen.Level - .1f, to.Y + s * side.Y * .5f), .035f, .035f, Rope * .8f, 5);
            Flush($"RoadPost{i + 1}", 300f);
            int me = i;
            _roads[i] = new LogRoad { Name = $"Road{i + 1}", Id = $"moor_road_{i + 1}", Logs = body, Length = length, Winch = foot, Lamp = post + Up(2.68f) + arm * .68f, WinchYaw = Atan2(way.X, way.Y), Raised = () => Lie(me) };
            AddChild(_roads[i]);
        }
        // What is left of its beginning.
        var bank = On(p[0].X, p[0].Y);
        var down = new Vector3(p[1].X - p[0].X, 0, p[1].Y - p[0].Y).Normalized();
        for (int i = 0; i < 4; i++)
        {
            var at = bank - down * (2.2f - i * .62f);
            Paint.Beam(On(at.X, at.Z) + Up(.02f) - down.Cross(Vector3.Up) * .9f, On(at.X, at.Z) + Up(.02f) + down.Cross(Vector3.Up) * .9f, .34f, .2f, Old * Paint.Range(.85f, 1.1f), down);
        }
        foreach (int s in new[] { -1, 1 })
        {
            var stake = bank - down * 2.4f + down.Cross(Vector3.Up) * s * 1.35f;
            stake = On(stake.X, stake.Z);
            Paint.Shaft(stake - Up(.4f), stake + Up(1.5f), .09f, .06f, Old, 6);
            Paint.Ring3(stake + Up(1.3f), Vector3.Up, .1f, .03f, Rope, 8);
        }
        Flush("RoadStart", 200f);
        Put(new Sight { Name = "ShoreSight", Words = Shore, Near = 1.9f }, new Transform3D(Basis.Identity, bank - down * 1.2f + Up(.3f)));
        // A pine has fallen from the isle with the hut into the moss.
        var root = new Vector3(284.4f, Fen.Level + .06f, 339.6f);
        var tip = new Vector3(289.2f, Fen.Level - .12f, 331.4f);
        Paint.Firm = true;
        Paint.Shaft(root, tip, .52f, .38f, Grey * .85f, 10);
        Paint.Firm = false;
        for (int i = 0; i < 7; i++) { var q = root.Lerp(tip, .3f + i * .1f); var d = new Vector3(Paint.Range(-.8f, .8f), Paint.Range(.3f, .9f), Paint.Range(-.5f, .5f)); Paint.Shaft(q, q + d, .05f, .012f, Grey * .8f, 5); }
        for (int i = 0; i < 6; i++) { float a = i * 1.05f; Paint.Shaft(root, root + new Vector3(-.4f + .2f * Cos(a), Sin(a) * .9f, .5f + .2f * Sin(a)) + Radial(a) * .3f, .1f, .02f, Old * .8f, 5); }
        Flush("FallenPine", 260f, group: "wood");
    }

    private void Lie(int index)
    {
        Core.Journal.Soon();
        if (!RoadStands) return;
        Music.Sting("solved");
        DungeonDirector.Hud(this)?.Whisper(RoadWhole);
    }

    // ---- the hut on the isle ----------------------------------------------------------------------------------------------------
    /// <summary>Open to the south, with a roof of turf. Three people have lived in it.</summary>
    private void Hut()
    {
        var isle = Fen.Isles[1];
        var at = new Transform3D(new Basis(Vector3.Up, .18f), new Vector3(isle.X - 1.2f, Fen.Level + isle.W - .02f, isle.Y - 1.6f));
        Paint.At = at;
        Paint.Firm = true;
        const float w = 2.5f, d = 1.9f;
        // A floor of boards on short piles, a back wall and two sides of upright planks.
        for (int i = 0; i < 13; i++) Paint.Block(new Vector3(-w + .2f + i * .385f, -.5f, 0), new Vector3(.375f, .62f, d * 2f), Board * Paint.Range(.62f, .9f), rough: .006f);
        for (int i = 0; i < 13; i++) Paint.Block(new Vector3(-w + .2f + i * .385f, .1f, -d), new Vector3(.37f, 2.05f + .5f * (1f - Abs(i - 6f) / 6f), .1f), Old * Paint.Range(.8f, 1.15f), rough: .01f);
        foreach (int s in new[] { -1, 1 })
            for (int i = 0; i < 9; i++) if (s < 0 || i is not (4 or 5)) Paint.Block(new Vector3(s * w, .1f, -d + .22f + i * .4f), new Vector3(.1f, 2.05f, .385f), Old * Paint.Range(.8f, 1.15f), rough: .01f);
        Paint.Block(new Vector3(w, .1f, .02f), new Vector3(.1f, .9f, .8f), Old, rough: .01f);
        foreach (int s in new[] { -1, 1 }) { Paint.Beam(new Vector3(s * w, -.5f, d - .05f), new Vector3(s * w, 2.2f, d - .05f), .18f, .18f, Old * .8f); Paint.Beam(new Vector3(s * w, -.5f, -d), new Vector3(s * w, 2.2f, -d), .18f, .18f, Old * .8f); }
        Paint.Block(new Vector3(0, -.45f, d + .35f), new Vector3(2f, .34f, .5f), Grey, rough: .02f);
        // The roof: two slopes of turf that nearly reach the ground on the wind's side.
        foreach (int s in new[] { -1, 1 })
            for (int i = 0; i < 6; i++)
            {
                float z = -d - .3f + (i + .5f) * (d * 2f + .7f) / 6f;
                Paint.Beam(new Vector3(0, 2.86f, z), new Vector3(s * (w + (s < 0 ? .8f : .4f)), s < 0 ? 1.62f : 2.02f, z), (d * 2f + .7f) / 6f * 1.01f, .24f, Turf * Paint.Range(.78f, 1.12f), Vector3.Back);
            }
        Paint.Firm = false;
        for (int i = 0; i < 26; i++) { float x = Paint.Range(-w, w), z = Paint.Range(-d, d); Paint.Boulder(new Vector3(x, 2.94f - Abs(x) * (x < 0 ? .37f : .3f), z), Paint.Range(.14f, .32f), Turf * Paint.Range(.8f, 1.3f), .4f, 0f, 2, 6); }
        Paint.Shaft(new Vector3(1.5f, 2.2f, -1.2f), new Vector3(1.5f, 3.5f, -1.2f), .17f, .15f, Flint, 8);
        // Inside: a bunk for three, a shelf, a table with a book.
        Paint.Firm = true;
        for (int k = 0; k < 2; k++)
        {
            Paint.Block(new Vector3(-1.75f, .32f + k * .95f, -.75f), new Vector3(1.25f, .1f, 2.1f), Board * .85f, rough: .006f);
            Paint.Block(new Vector3(-1.75f, .42f + k * .95f, -.75f), new Vector3(1.12f, .12f, 1.96f), Straw * .8f, rough: .02f);
            Paint.Block(new Vector3(-1.75f, .54f + k * .95f, -1.3f), new Vector3(1f, .16f, .5f), k == 0 ? Wool : Turf, rough: .015f);
        }
        foreach (float z in new[] { .28f, -1.78f }) Paint.Beam(new Vector3(-1.12f, .1f, z), new Vector3(-1.12f, 1.9f, z), .09f, .09f, Old * .8f);
        Paint.Block(new Vector3(1.35f, .82f, -1.35f), new Vector3(1.5f, .08f, .8f), Board, rough: .005f);
        foreach (float x in new[] { .7f, 2f }) Paint.Block(new Vector3(x, .1f, -1.35f), new Vector3(.1f, .73f, .66f), Old * .8f, rough: .005f);
        Paint.Firm = false;
        Paint.Block(new Vector3(1.2f, .9f, -1.32f), new Vector3(.5f, .07f, .38f), Pale, .2f, rough: .004f);
        Paint.Block(new Vector3(1.2f, .97f, -1.32f), new Vector3(.03f, .012f, .37f), Iron, .2f, rough: 0f);
        Paint.Shaft(new Vector3(1.85f, .9f, -1.45f), new Vector3(1.85f, 1.12f, -1.45f), .07f, .06f, Pale * .9f, 8);
        // Three hooks at the post beside the door, and on the lowest a mitten.
        for (int i = 0; i < 3; i++) Paint.Beam(new Vector3(w - .09f, 1.86f - i * .42f, d - .3f), new Vector3(w - .24f, 1.92f - i * .42f, d - .3f), .035f, .035f, Iron);
        var mitten = new Vector3(w - .2f, .86f, d - .3f);
        Paint.Block(mitten, new Vector3(.06f, .17f, .1f), Wool, rough: .012f);
        Paint.Block(mitten + new Vector3(0, .05f, .07f), new Vector3(.05f, .08f, .05f), Wool * .9f, rough: .01f);
        for (int i = 0; i < 3; i++) Paint.Block(mitten + new Vector3(-.032f, .03f + i * .045f, 0), new Vector3(.006f, .012f, .09f), Pale, rough: 0f);
        Flush("RoadHut", 420f, climbable: false, group: "wood");
        Vector3 In(float x, float y, float z) => at * new Vector3(x, y, z);
        Put(new Coffer { Name = "RoadCoffer", Id = "coffer_RoadCoffer", Holds = new[] { "breath_vessel" } }, at * new Transform3D(new Basis(Vector3.Up, 0f), new Vector3(.1f, .12f, -1.25f)));
        Put(new Sight { Name = "LedgerSight", Words = Ledger, Near = 1.5f }, new Transform3D(Basis.Identity, In(1.4f, .5f, -.75f)));
        Put(new Sight { Name = "HookSight", Words = Hooks, Near = 1.3f }, new Transform3D(Basis.Identity, In(w - .5f, .5f, d - .3f)));
        Put(new Sight { Name = "BunkSight", Words = Bunk, Near = 1.3f }, new Transform3D(Basis.Identity, In(-.9f, .5f, .1f)));
        var hook = In(0, 2.45f, d - .2f);
        VaultKit.Make("Lantern", this, hook).Scale = Vector3.One * .55f;
        // A chopping block, a net, and moss that grows over all of it.
        Paint.At = at;
        Paint.Firm = true;
        Paint.Shaft(new Vector3(3.6f, -.4f, 1.2f), new Vector3(3.6f, .42f, 1.2f), .34f, .32f, Old, 9);
        Paint.Firm = false;
        for (int i = 0; i < 9; i++) Paint.Shaft(new Vector3(-3.4f + Paint.Range(-.1f, .1f), .02f + (i % 3) * .2f, -1.2f + i * .16f), new Vector3(-2.75f, .02f + (i % 3) * .2f, -1.2f + i * .16f), .1f, .09f, Board * Paint.Range(.7f, 1f), 7);
        Flush("HutYard", 160f);
    }

    // ---- the peat cut ---------------------------------------------------------------------------------------------------------------
    private void PeatCut()
    {
        // The steps are in the ground already. Here they get their dark faces, with the marks of the spade. They can be
        // climbed, and at both ends of the cut the slope leads up beside them.
        Paint.At = Transform3D.Identity;
        for (float z = 331.6f; z < 357f; z += 1.1f)
        {
            float last = Land.HeightAt(294f, z);
            int steps = 0;
            for (float x = 296f; x < 317f && steps < 5; x += .5f)
            {
                float low = Land.HeightAt(x - .75f, z), high = Land.HeightAt(x + .75f, z);
                if (high - low < 1.05f || high - last < .9f) continue;
                last = high;
                steps++;
                float tall = high - low - .04f;
                Paint.Firm = true;
                Paint.Block(new Vector3(x + .28f, low - .06f, z), new Vector3(.95f, tall + .06f, 1.12f), Peat * Paint.Range(.72f, 1.12f), Paint.Range(-.05f, .05f), 0f, .03f);
                Paint.Firm = false;
                Paint.Block(new Vector3(x - .22f, low + tall * .52f, z), new Vector3(.05f, tall * .42f, .9f), Peat * .55f, rough: .02f);
            }
        }
        Flush("PeatFaces", 420f);
        // What has been cut stands on the steps in small towers, so that the wind can go through.
        var dry = new[] { (301.6f, 334f), (302f, 340.4f), (301.4f, 349f), (305.2f, 336.6f), (305.4f, 346f), (305f, 354.6f), (308.6f, 333f), (308.8f, 342.6f), (308.4f, 351f), (312f, 338.4f), (312.2f, 347.6f) };
        foreach (var (x, z) in dry)
        {
            if (Land.NormalAt(x, z).Y < .85f) continue;
            // Clear of the next face.
            float off = 0f;
            while (off < 1.5f && Land.HeightAt(x - off + 1.4f, z) - Land.HeightAt(x - off, z) > .3f) off += .1f;
            var foot = On(x - off, z);
            float turn = Paint.Range(0f, Pi);
            for (int j = 0; j < 6; j++)
                for (int i = 0; i < 4 - j / 2; i++)
                {
                    float a = turn + i * Tau / (4 - j / 2) + j * .5f, r = .42f * (1f - j * .12f);
                    Paint.Block(foot + Radial(a) * r + Up(j * .15f - .02f), new Vector3(.42f, .15f, .2f), (j > 3 ? Earth : Peat) * Paint.Range(.9f, 1.5f), -a + Pi / 2f, rough: .02f);
                }
        }
        Flush("PeatStacks", 220f);
        // Somebody's tools: two spades, a barrow with a wheel of oak, and a bench out of the wind.
        var work = Stand(302.4f, 344.6f, 70f);
        Paint.At = work;
        foreach (float s in new[] { 0f, .5f })
        {
            Paint.Shaft(new Vector3(s, .15f, 0), new Vector3(s + .1f, 1.35f, .22f), .03f, .028f, Board, 6);
            Paint.Beam(new Vector3(s + .02f, 1.35f, .22f), new Vector3(s + .2f, 1.35f, .22f), .05f, .05f, Board);
            Paint.Block(new Vector3(s, -.12f, 0), new Vector3(.22f, .34f, .04f), Iron * 1.3f, rough: .003f);
        }
        Paint.At = Stand(304.9f, 341.2f, -20f);
        Paint.Firm = true;
        Paint.Block(new Vector3(0, .34f, 0), new Vector3(.85f, .4f, 1.3f), Board * .85f, 0f, -.1f, .01f);
        Paint.Firm = false;
        Paint.Ring3(new Vector3(0, .3f, -.95f), Vector3.Right, .28f, .05f, Old, 12);
        foreach (int s in new[] { -1, 1 }) { Paint.Beam(new Vector3(s * .36f, .36f, -.95f), new Vector3(s * .42f, .5f, 1.35f), .06f, .07f, Old); Paint.Beam(new Vector3(s * .4f, 0, .5f), new Vector3(s * .4f, .4f, .5f), .06f, .06f, Old); }
        for (int i = 0; i < 7; i++) Paint.Block(new Vector3(Paint.Range(-.26f, .26f), .72f + (i / 4) * .14f, Paint.Range(-.45f, .45f)), new Vector3(.4f, .15f, .2f), Peat * Paint.Range(1f, 1.5f), Paint.Range(0f, 3f), rough: .02f);
        // A wall of peat against the wind, a plank to sit on, and a coffer under a piece of sailcloth.
        var nook = Stand(310.9f, 351.6f, -90f);
        Paint.At = nook;
        Paint.Firm = true;
        for (int j = 0; j < 4; j++) for (int i = 0; i < 6; i++) Paint.Block(new Vector3(-1.4f + i * .56f + (j % 2) * .2f, j * .36f - .05f, -1.1f), new Vector3(.55f, .36f, .5f), Peat * Paint.Range(.85f, 1.35f), Paint.Range(-.06f, .06f), 0f, .03f);
        Paint.Block(new Vector3(-.6f, .4f, -.4f), new Vector3(1.6f, .09f, .42f), Board, rough: .006f);
        Paint.Firm = false;
        foreach (float x in new[] { -1.2f, 0f }) Paint.Block(new Vector3(x, 0, -.4f), new Vector3(.16f, .4f, .36f), Old, rough: .01f);
        Paint.Block(new Vector3(-1.62f, .5f, -.78f), new Vector3(.05f, .9f, .4f), Board * .9f, rough: .004f);
        for (int i = 0; i < 14; i++) Paint.Beam(new Vector3(-1.59f, 1.24f - i / 5 * .24f, -.92f + i % 5 * .055f + (i % 5 == 4 ? -.14f : 0f)), new Vector3(-1.59f, 1.08f - i / 5 * .24f, -.92f + i % 5 * .055f + (i % 5 == 4 ? .02f : 0f)), .012f, .012f, Pale);
        Flush("PeatWork", 180f);
        Put(new Coffer { Name = "PeatCoffer", Id = "coffer_PeatCoffer", Holds = new[] { "ringcap:2", "honey" }, Arrows = 10 }, nook * new Transform3D(new Basis(Vector3.Up, 0f), new Vector3(1.15f, 0, -.35f)));
        Put(new Sight { Name = "TallySight", Words = Tally, Near = 1.4f }, nook * new Transform3D(Basis.Identity, new Vector3(-1.3f, .5f, .1f)));
        Put(new Sight { Name = "PeatSight", Words = PeatWords, Near = 1.8f }, work * new Transform3D(Basis.Identity, new Vector3(.2f, .3f, .7f)));
    }

    // ---- up the step of rock, and the seat above the sea ------------------------------------------------------------------------------
    private void Stair()
    {
        var line = Fen.Stair;
        float length = 0f;
        for (int i = 0; i + 1 < line.Length; i++) length += new Vector2(line[i + 1].X - line[i].X, line[i + 1].Z - line[i].Z).Length();
        (Vector3, Vector3) Along(float s)
        {
            for (int i = 0; i + 1 < line.Length; i++)
            {
                var flat = (line[i + 1] - line[i]) with { Y = 0 };
                float l = flat.Length();
                if (s <= l || i == line.Length - 2) return (On(line[i].X + flat.X / l * s, line[i].Z + flat.Z / l * s), flat / l);
                s -= l;
            }
            return (line[^1], Vector3.Forward);
        }
        Paint.At = Transform3D.Identity;
        for (float s = .4f; s < length; s += .74f)
        {
            var (at, way) = Along(s);
            Paint.At = new Transform3D(new Basis(Vector3.Up, Atan2(way.X, way.Z) + Paint.Range(-.05f, .05f)), at);
            Paint.Block(Up(-.3f), new Vector3(Paint.Range(1.9f, 2.4f), .4f, .6f), Flint * Paint.Range(.85f, 1.2f), rough: .03f);
        }
        Paint.At = Transform3D.Identity;
        for (float s = 1f; s < length; s += 3.4f)
        {
            var (at, way) = Along(s);
            var post = at + way.Cross(Vector3.Up) * 1.42f;
            post = On(post.X, post.Z) with { Y = Max(On(post.X, post.Z).Y, at.Y - .6f) };
            Paint.Shaft(post - Up(.6f), at with { X = post.X, Z = post.Z } + Up(1f), .06f, .05f, Old, 6);
            if (s + 3.4f >= length) continue;
            var (next, on) = Along(s + 3.4f);
            var there = next + on.Cross(Vector3.Up) * 1.42f;
            Paint.Shaft(at with { X = post.X, Z = post.Z } + Up(.92f), next with { X = there.X, Z = there.Z } + Up(.92f), .03f, .03f, Rope, 5);
        }
        Flush("RockStair", 260f);
    }

    /// <summary>A pine that the wind has bent, and under it a bench that looks over the water to the tower.</summary>
    private void Pine()
    {
        var at = On(Fen.Pine.X, Fen.Pine.Z);
        var foot = On(Fen.Pine.X + 2.2f, Fen.Pine.Z - 2.4f);
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        Vector3 P(float t) => foot + new Vector3(3.4f * t * t, 6.4f * t - 1.3f * t * t, -1.2f * t * t);
        var trunk = new Vector3[9];
        for (int i = 0; i < 9; i++) trunk[i] = P(i / 8f) - (i == 0 ? Up(.5f) : Vector3.Zero);
        Limb(trunk, .46f, .15f, Old * 1.1f, 9);
        Paint.Firm = false;
        foreach (var (t, reach, r) in new[] { (.5f, 2.2f, 1.5f), (.66f, 3.1f, 1.9f), (.8f, 2.8f, 2f), (.92f, 2.4f, 2.1f), (1f, 1.3f, 1.9f) })
        {
            // All of it grows to the lee side.
            var tip = P(t) + new Vector3(reach, .35f, -.5f + Sin(t * 20f) * .8f);
            Paint.Shaft(P(t), tip, .11f, .05f, Old, 6);
            for (int k = 0; k < 7; k++) Paint.Clump(tip + new Vector3(-1.1f + k % 4 * .72f, .16f * (k % 3), (k / 4 - .5f) * 1.3f + Sin(k * 2f + t * 9f) * .35f), r * .52f * Paint.Range(.8f, 1.1f), Needle * Paint.Range(.75f, 1.35f), 7, .25f, .42f);
        }
        for (int i = 0; i < 5; i++) { float a = i * 1.3f; Paint.Shaft(foot + Up(.1f), foot + Radial(a) * 1.3f - Up(.25f), .16f, .03f, Old * .9f, 5); }
        Flush("BentPine", 700f);
        // The bench looks to the lighthouse.
        var far = Land.Landmark("Moor circle");
        var tower = new Vector2(72f, 505f);
        float yaw = Atan2(-(tower.X - at.X), -(tower.Y - at.Z));
        var seat = new Transform3D(new Basis(Vector3.Up, yaw), at);
        Paint.At = seat;
        Paint.Firm = true;
        Paint.Block(new Vector3(0, .38f, .5f), new Vector3(2.3f, .11f, .5f), Board, rough: .006f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * .9f, -.1f, .5f), new Vector3(.24f, .5f, .44f), Flint, rough: .02f);
        Paint.Firm = false;
        foreach (var (x, r) in new[] { (-.7f, .24f), (0f, .21f), (.62f, .13f) }) Paint.Ring(new Vector3(x, .495f, .46f), r, r, Board * .72f, 14);
        // In front of it a ring of stones, in which they had their own light.
        for (int i = 0; i < 9; i++) Paint.Boulder(new Vector3(0, .02f, -2f) + Radial(i * Tau / 9f) * .5f, .17f, Flint * Paint.Range(.8f, 1.1f), .8f, .1f, 2, 6);
        Paint.Ring(new Vector3(0, .015f, -2f), .46f, .46f, Night, 14);
        Flush("SeaBench", 200f);
        Put(new Sight { Name = "PineSight", Words = PineWords, Near = 2f }, seat * new Transform3D(Basis.Identity, new Vector3(0, .5f, -.3f)));
        Put(new Coffer { Name = "PineCoffer", Id = "coffer_PineCoffer", Holds = new[] { "sunwort:2" }, Arrows = 15 }, seat * new Transform3D(new Basis(Vector3.Up, .5f), new Vector3(2.4f, 0, .6f)));
    }
}
