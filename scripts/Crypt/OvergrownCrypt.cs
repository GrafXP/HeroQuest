using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Lighthouse;
using HeroQuest.Monastery;
using HeroQuest.Player;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Crypt;

/// <summary>
/// The Overgrown Crypt, the fourth dungeon of the story: pale roots that draw back from light and grow in the shade, so
/// that a shadow can be a bridge. This is its root; the rooms are built in OvergrownCrypt.*.cs, in the order of
/// docs/dungeons/04-overgrown-crypt.md. A hollow trunk stands in the middle, and the way winds down around it: the upper
/// rooms at 0 m, the graves at -7, the scribes at -14, the theatre at -17.5, the burial at -21. What has been done here is
/// kept in GameState under names that begin with "crypt_lower_"; "crypt_door" belongs to the door on the island.
/// </summary>
public partial class OvergrownCrypt : House
{
    public const string Story = "dungeon_4_crypt", Scene = "res://scenes/OvergrownCrypt.tscn", Outside = "res://scenes/World.tscn", Prefix = "crypt_lower_";
    /// <summary>In the round room under the Elder Root, before the pale roots. The way back for entries that do not know where the hero stood.</summary>
    public static readonly Vector3 Threshold = new(988f, 30.68f, 252.7f);
    /// <summary>Heights: before the trunk well, the graves, the scribes, the theatre, the burial, and the ring of the warden.</summary>
    private const float Low = -1.5f, Grave = -7f, Scribe = -14f, Stage = -17.5f, Bed = -21f, Crown = -19.6f;
    /// <summary>How much higher the far side of every gap lies. A glider does not get there.</summary>
    private const float Step = 1.4f;

    public OvergrownCrypt() => (Title, Subtitle) = (Lang.Key("The Overgrown Crypt"), Lang.Key("What the light opens, the shadow carries."));

    public static bool Did(string what) => GameState.Done.Contains(Prefix + what);
    private static void Mark(string what) => GameState.Finish(Prefix + what);
    /// <summary>The fourth dungeon of the story is behind the hero.</summary>
    public static bool Over => GameState.Done.Contains(Story);
    /// <summary>How many of the three gaps of the theatre lie behind the hero.</summary>
    public static int Crossed => (Did("leaf1") ? 1 : 0) + (Did("leaf2") ? 1 : 0) + (Did("leaf3") ? 1 : 0);

    protected override VaultHud MakeHud() => new CryptHud();
    protected override string EntrySting => "crypt_entered";
    protected override Gate.Make Doors => Gate.Make.Tomb;
    protected override Color Rough => Paint("857f6c");
    protected override Color Dressed => Paint("c4b999");
    protected override Color Foot1 => Paint("545347");
    protected override Color Foot2 => Paint("666455");

    private static readonly Color Lime = Paint("d8cdb0"), Flag = Paint("a39b84"), Moss_ = Paint("5f7a3a"), Cream = Paint("eadfbe"), Night = Paint("171a20"), Bark = Paint("6d5140"), Old = Paint("574436"),
        Robe = TheSink.Signs[3].SrgbToLinear(), Vermilion = Paint("a93a2d"), RootPale = Paint("e4d9bd");

    // For the tests.
    public bool Knows(string what) => Did(what);
    public bool Finished => Over;
    public string Leaves => _leaves.Letters;
    public int RearFace => _leaves.R;
    public void SetLeaves(int front, int rear) => _leaves.Set(front, rear);

    /// <summary>In the order in which the story passes through the house. The last four belong to side rooms.</summary>
    private static readonly string[] Steps =
    {
        "taper", "well", "nest", "reflector", "far", "near", "hollow", "greatsword", "panel1", "panel2", "ash", "weaver", "window", "knock", "tie", "leaf1", "leaf2", "cap", "leaf3",
        "backing", "latch", "fist", "warden", "end", "garden", "mason", "name", "niche",
    };

    /// <summary>For pictures and tests, before the scene is opened: a journey that has come as far as this step, or "" for the door. Three dungeons lie behind it.</summary>
    public void Prepare(string step, bool full)
    {
        GameState.Begin(full);
        foreach (string id in new[] { HeroQuest.Monastery.Monastery.Story, HeroQuest.Lighthouse.Lighthouse.Story, HeroQuest.Mill.DrownedMill.Story, Sluice.Id, "crypt_door" }) GameState.Done.Add(id);
        foreach (string id in new[] { "torch", "glider", "bow", "axe" }) Satchel.Add(id);
        GameState.Arrows = 30;
        foreach (string what in Steps)
        {
            if (step == "") break;
            if (what == "greatsword") Satchel.Add("greatsword");
            GameState.Done.Add(what == "end" ? Story : Prefix + what);
            if (what == step) break;
        }
    }

    private Action _watch;
    private static readonly Vector3 Door01 = new(0, 5.05f, -63.4f);

    public override void _Ready()
    {
        base._Ready();
        WakeTarget = .5f;
        if (GameState.Journey)
        {
            (GameState.Resume, GameState.Place) = ((Threshold, Pi), Title);
            Journal.Soon();
        }
        _m = new Mason(this, "overgrowncrypt");
        CutEnds();
        TaperRoom();
        TrunkWell();
        HollowTrunk();
        NestAisle();
        FuneralTrain();
        GraveStair();
        ListeningPost();
        EmptyGrave();
        MasonsBench();
        AshChapel();
        ScribeStair();
        ScribesGallery();
        Theatre();
        BurialStair();
        BackOfTheCarving();
        GardenersRest();
        RootCrown();
        TheOtherSide();
        NightGarden();
        MasonsName();
        UnmarkedNiche();
        AddChild(new Beams { Name = "Beams" });
        Welcome(Door01, Pi);
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        _watch?.Invoke();
    }

    // ---- small things that many rooms use --------------------------------------------------------------------
    /// <summary>A curtain of roots before an opening, and a frame for it. yaw 0: it spans x.</summary>
    private RootCurtain Curtain(string name, Vector3 at, float yaw, Vector3 bud, Vector3 looks, bool palm = false, Func<bool> fed = null, Func<bool> bound = null, float wide = 3f, float high = 4f) =>
        _m.Put(new RootCurtain { Name = name, Width = wide, Height = high, BudAt = bud, BudLooks = looks, Palm = palm, Fed = fed, Bound = bound }, at, yaw);

    private Scored Wall(string name, Vector3 at, float yaw, string mark, Action broken, Vector2? size = null)
    {
        if (Did(mark)) return null;
        var wall = _m.Put(new Scored { Name = name, Size = size ?? new Vector2(3f, 4f) }, at, yaw);
        wall.Broken += () => { Mark(mark); broken?.Invoke(); };
        return wall;
    }

    /// <summary>A lamp in a wall or a ceiling that throws one ray.</summary>
    private PilotLamp Ray(string name, Vector3 at, Vector3 way, bool bare = false, bool lit = true) => _m.Put(new PilotLamp { Name = name, Way = way, Bare = bare, Lit = lit }, at);

    private Feather Plume(string name, Vector3 at, float yaw, Action struck, bool post = true, float foot = 0f, float size = 1f)
    {
        var plume = _m.Put(new Feather { Name = name, Size = size }, at, yaw);
        plume.Struck += struck;
        if (post) { Paint.Shaft(at with { Y = foot }, at - Up(.68f * size), .08f, .06f, Mason.Iron, 7); Paint.Shaft(at with { Y = foot }, at with { Y = foot + .1f }, .26f, .2f, Slate, 9); }
        return plume;
    }

    /// <summary>A thing that has grown: a dead brown root along a line.</summary>
    private void Root(Color col, float r0, float r1, params Vector3[] p)
    {
        int n = (p.Length - 1) * 4;
        Vector3 At(float t)
        {
            t *= p.Length - 1;
            int k = Min(p.Length - 2, (int)t);
            return p[k].CubicInterpolate(p[k + 1], k > 0 ? p[k - 1] : 2f * p[0] - p[1], k + 2 < p.Length ? p[k + 2] : 2f * p[^1] - p[^2], t - k);
        }
        for (int i = 0; i < n; i++) Paint.Shaft(At(i / (float)n), At((i + 1f) / n), Lerp(r0, r1, i / (float)n), Lerp(r0, r1, (i + 1f) / n), col * Paint.Range(.86f, 1.08f), 7);
    }

    /// <summary>A figure in a long robe, twice as high as a man or less. It looks along +Z of its frame. sign: 0 to 4, the thing on its breast; -1 none.</summary>
    private void Guard(Vector3 foot, float yaw, int sign, float high = 3f, bool solid = true, Color? stone = null)
    {
        var col = stone ?? Paint("bdb39a");
        float k = high / 3f;
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw).Scaled(Vector3.One * k), foot);
        Paint.Block(Vector3.Zero, V(1.5f, .3f, 1.2f), Slate, rough: .01f);
        for (int i = 0; i < 14; i++)
        {
            float a = i * Tau / 14f, b = (i + 1) * Tau / 14f, f = .86f + .14f * (i % 2);
            Vector3 P(float t, float y, float r, float fold) => V(Cos(t) * r * (1f + fold * Cos(t * 7f)), y, Sin(t) * r * .74f * (1f + fold * Cos(t * 7f)));
            foreach (var (y0, r0, y1, r1) in new[] { (.3f, .64f, 1.3f, .5f), (1.3f, .5f, 2f, .54f), (2f, .54f, 2.3f, .26f) }) Paint.Quad(P(a, y0, r0, .06f), P(b, y0, r0, .06f), P(b, y1, r1, .04f), P(a, y1, r1, .04f), col * f);
        }
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Shaft(V(s * .5f, 1.96f, 0), V(s * .56f, 1.4f, .26f), .17f, .16f, col * .9f, 8);
            Paint.Shaft(V(s * .56f, 1.4f, .26f), V(s * .14f, 1.3f, .5f), .16f, .12f, col * .96f, 8);
        }
        // Hood and mask.
        Paint.Boulder(V(0, 2.52f, 0), .34f, col, 1.15f, 0f, 4, 10, true);
        Paint.Face(V(-.2f, 2.68f, .3f), V(.2f, 2.68f, .3f), V(0, 2.26f, .38f), Vector3.Zero, Cream);
        for (int i = 0; i < 16; i++) Paint.Shaft(V(Cos(i * Tau / 16f) * .5f, 2.55f + Sin(i * Tau / 16f) * .5f, -.1f), V(Cos((i + 1) * Tau / 16f) * .5f, 2.55f + Sin((i + 1) * Tau / 16f) * .5f, -.1f), .035f, .035f, Gold, 5);
        if (sign >= 0)
        {
            Paint.At *= new Transform3D(new Basis(Vector3.Right, Pi / 2f), V(0, 1.72f, .5f));
            Paint.Ring(Vector3.Zero, .2f, .2f, Night, 14);
            Paint.Ring(Up(.01f), .14f, .14f, TheSink.Signs[sign].SrgbToLinear(), 12);
        }
        Paint.At = Transform3D.Identity;
        if (solid) _m.Solid(foot, .62f * k, high);
    }

    /// <summary>A long cloth with the sign of the house: a tree whose roots are as wide as its crown.</summary>
    private void Pall(Vector3 top, float yaw, float wide, float length, Color tint)
    {
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), top);
        Paint.Shaft(V(-wide * .62f, 0, .1f), V(wide * .62f, 0, .1f), .045f, .045f, Brass, 6);
        // Two pins hold the rod to the wall behind it.
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(V(s * wide * .5f, 0, .1f), V(s * wide * .5f, 0, -.1f), .03f, .03f, Mason.Iron, 5);
        Vector3 P(float x, float t) => V(x * wide, -length * t - .24f * t * (1f - Abs(x) * 2f), .12f + .05f * Sin(x * 8f + t * 5f));
        for (int i = 0; i < 9; i++)
        {
            float a = i / 9f, b = (i + 1) / 9f;
            foreach (var (x0, x1, col) in new[] { (-.5f, -.42f, Cream), (-.42f, 0f, tint), (0f, .42f, tint * .9f), (.42f, .5f, Cream) }) Paint.Quad(P(x0, a), P(x1, a), P(x1, b), P(x0, b), col, .1f * b);
        }
        Vector3 Q(float x, float t) => P(x, t) + Vector3.Back * .02f;
        void Bar(float x0, float t0, float x1, float t1, float w) => Paint.Quad(Q(x0 - w, t0), Q(x0 + w, t0), Q(x1 + w * .6f, t1), Q(x1 - w * .6f, t1), Cream);
        Bar(0, .24f, 0, .42f, .025f);
        foreach (int s in new[] { -1, 1 })
            foreach (var (x, t) in new[] { (.12f, .06f), (.24f, .035f), (.32f, -.01f) }) { Bar(0, .26f, s * x, .2f - t, .012f); Bar(0, .4f, s * x, .46f + t, .012f); }
        Paint.At = Transform3D.Identity;
    }

    /// <summary>A round niche with a skull, a jar or a candle: the walls of a crypt.</summary>
    private void Niche(Vector3 at, float yaw, int what)
    {
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), at);
        Paint.Block(V(0, 0, .01f), V(1.1f, .9f, .04f), Night * .8f, rough: 0f);
        Paint.Block(V(0, -.14f, .1f), V(1.4f, .14f, .34f), Dressed * .9f, rough: .01f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(V(s * .64f, 0, .05f), V(.18f, .92f, .16f), Dressed * .84f, rough: .01f);
        Paint.Block(V(0, .9f, .05f), V(1.46f, .2f, .2f), Dressed * .8f, rough: .01f);
        if (what == 0) { Paint.Boulder(V(0, .16f, .14f), .17f, Cream * .86f, 1f, 0f, 3, 9, true); foreach (int s in new[] { -1, 1 }) Paint.Shaft(V(s * .06f, .17f, .27f), V(s * .06f, .17f, .32f), .04f, .035f, Night, 6); }
        else if (what == 1) { Paint.Shaft(V(-.1f, 0, .12f), V(-.1f, .22f, .12f), .1f, .15f, Mason.Red, 10); Paint.Shaft(V(-.1f, .22f, .12f), V(-.1f, .36f, .12f), .15f, .07f, Mason.Red, 10); }
        else for (int i = 0; i < 3; i++) { Paint.Shaft(V(-.24f + i * .24f, 0, .14f), V(-.24f + i * .24f, .14f + .08f * (i % 2), .14f), .05f, .05f, Cream, 8); }
        Paint.At = Transform3D.Identity;
    }

    /// <summary>Moss and small ferns on a floor.</summary>
    private void Tuft(Vector3 at, float r = .5f)
    {
        Paint.Boulder(at - Up(r * .16f), r, Moss_ * Paint.Range(.8f, 1.15f), .3f, 0f, 2, 8);
        for (int i = 0; i < 5; i++)
        {
            float a = i * Tau / 5f + r * 9f;
            Vector3 p = at + Radial(a) * r * .3f, q = p + Radial(a) * r * .8f + Up(r * .7f), side = Radial(a + Pi / 2f) * r * .16f;
            Paint.Quad(p - side * .3f, p + side * .3f, q + side, q - side, Paint("6f9145") * Paint.Range(.8f, 1.1f), .1f);
            Paint.Tri(q - side, q + side, q + Radial(a) * r * .5f - Up(r * .1f), Paint("86a94f"), .16f);
        }
    }

    /// <summary>What lies below a gap: moss, and a stair back to the last stone.</summary>
    private void MossFloor(float x0, float x1, float z0, float z1, float y)
    {
        int n = Clamp((int)((x1 - x0) * (z1 - z0) / 9f), 4, 26);
        for (int i = 0; i < n; i++) Tuft(V(Paint.Range(x0 + .5f, x1 - .5f), y, Paint.Range(z0 + .5f, z1 - .5f)), Paint.Range(.3f, .75f));
    }

    private void Lamps(params (Vector3 At, Vector3 Out)[] all) { foreach (var (at, out_) in all) _m.Sconce(at, out_, 9f, 1.5f); }

    /// <summary>Beams under a white ceiling.</summary>
    private void Ribs(float x0, float x1, float z0, float z1, float y, int n, bool alongX = false)
    {
        for (int i = 0; i < n; i++)
        {
            float t = (i + .5f) / n;
            if (alongX) Paint.Beam(V(x0, y - .2f, Lerp(z0, z1, t)), V(x1, y - .2f, Lerp(z0, z1, t)), .44f, .42f, Dressed * Paint.Range(.7f, .85f));
            else Paint.Beam(V(Lerp(x0, x1, t), y - .2f, z0), V(Lerp(x0, x1, t), y - .2f, z1), .44f, .42f, Dressed * Paint.Range(.7f, .85f));
        }
    }

    // ---- the hollow trunk -------------------------------------------------------------------------------------------
    private const float Hollow = 7f;
    /// <summary>The four landings: which way they open, and how high they lie.</summary>
    private static readonly (int Side, float Y, string Step)[] Landings = { (3, 0f, "hollow"), (0, Grave, "hollow"), (1, Scribe, "knock"), (2, Bed, "latch") };

    /// <summary>
    /// The Elder Root goes on below the ground, and it is hollow. A stair winds down along its inner side, past four doors.
    /// They can only be opened from the rooms behind them, so it is a way back, never a way ahead.
    /// </summary>
    private void HollowTrunk()
    {
        _m.Open("HollowTrunk");
        const float top = 9f;
        foreach (var (side, y, step) in Landings)
        {
            // Only at the bottom there is a floor inside of the trunk.
            Neck(V(0, y, 0), Hollow, side, 2f, y == Bed ? 1f : 0f);
            var way = Radial(side * Pi / 2f).Round();
            Door($"TrunkDoor{new[] { 7, 11, 15, 3 }[side]}", way * 8f + Up(y), side % 2 == 0, Did(step), Gate.Make.Grille);
        }
        // Its inner side: long fibres, and rings of darker wood.
        const int parts = 44;
        float wide = Tau * Hollow / parts * 1.06f;
        for (int i = 0; i < parts; i++)
        {
            float a = i * Tau / parts, b = (i + 1) * Tau / parts, m = (a + b) / 2f;
            var cuts = new List<(float From, float To)> { (Bed, top) };
            foreach (var (side, y, _) in Landings)
                if (Abs(AngleDifference(m, side * Pi / 2f)) * Hollow < 1.7f + wide * .3f) cuts = cuts.SelectMany(c => new[] { (c.From, Min(c.To, y)), (Max(c.From, y + 4.4f), c.To) }).Where(c => c.Item2 - c.Item1 > .05f).ToList();
            foreach (var (from, to) in cuts)
            {
                var body = new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0, Transform = new Transform3D(new Basis(Vector3.Up, -m), Radial(m) * (Hollow + .5f) + Up((from + to) / 2f)) };
                body.AddToGroup("noclimb");
                VaultKit.Box(body, V(1f, to - from, wide), Vector3.Zero);
                _m.Room.AddChild(body);
                int rows = Max(1, RoundToInt((to - from) / 2.4f));
                Vector3 P(float t, float y, float d) => Radial(t) * (Hollow + d + .07f * Sin(y * 1.1f + t * 5f)) + Up(y);
                for (int k = 0; k < rows; k++)
                {
                    float y0 = Lerp(from, to, k / (float)rows), y1 = Lerp(from, to, (k + 1f) / rows);
                    var col = (i % 3 == 0 ? Old : Bark) * Paint.Range(.72f, 1.02f);
                    // Every fibre is a ridge.
                    Paint.Quad(P(a, y0, .06f), P(m, y0, -.12f), P(m, y1, -.12f), P(a, y1, .06f), col * 1.1f);
                    Paint.Quad(P(m, y0, -.12f), P(b, y0, .06f), P(b, y1, .06f), P(m, y1, -.12f), col * .82f);
                }
            }
        }
        _m.Box(-8, 8, Bed - 1f, Bed, -8, 8, Surface.Straw, Moss_, "Straw", "T");
        _m.Box(-8, 8, top, top + 1f, -8, 8, Surface.Stone, Night, "Walls", "B");
        // Three flights, each three quarters of a turn, and a landing before every door.
        const float r0 = 4.3f, r1 = 6.95f, rest = .3f;
        var stair = _m.Put(new StaticBody3D { Name = "TrunkStair", CollisionLayer = Layers.World, CollisionMask = 0 }, Vector3.Zero);
        stair.AddToGroup("noclimb");
        stair.AddToGroup("wood");
        void Tread(float a0, float a1, float y0, float y1, float thick)
        {
            var hull = new List<Vector3>();
            foreach (var (t, y) in new[] { (a0, y0), (a1, y1) }) foreach (float r in new[] { r0, r1 + .1f }) { hull.Add(Radial(t) * r + Up(y)); hull.Add(Radial(t) * r + Up(y - thick)); }
            stair.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = hull.ToArray() } });
        }
        float turn = -Pi / 2f;
        for (int k = 0; k < 3; k++)
        {
            float y0 = Landings[k].Y, y1 = Landings[k + 1].Y, from = turn - rest, to = turn - 1.5f * Pi + rest;
            const int n = 22;
            for (int i = 0; i < n; i++) Tread(Lerp(from, to, i / (float)n), Lerp(from, to, (i + 1f) / n), Lerp(y0, y1, i / (float)n), Lerp(y0, y1, (i + 1f) / n), .3f);
            int steps = RoundToInt((y0 - y1) / .2f);
            for (int i = 0; i < steps; i++)
            {
                float t = (i + .5f) / steps, a = Lerp(from, to, t), y = Lerp(y0, y1, t);
                Paint.Beam(Radial(a) * (r0 - .05f) + Up(y - .14f), Radial(a) * r1 + Up(y - .14f), Abs(to - from) / steps * 6.2f, .26f, Mason.Pine * Paint.Range(.6f, .85f), Radial(a).Cross(Vector3.Up));
                if (i % 6 != 0) continue;
                float b = Lerp(from, to, Min(1f, (i + 6.5f) / steps)), yb = Lerp(y0, y1, Min(1f, (i + 6.5f) / steps));
                Paint.Shaft(Radial(a) * (r0 + .06f) + Up(y - .2f), Radial(a) * (r0 + .06f) + Up(y + .95f), .05f, .045f, Mason.Oak, 6);
                Paint.Shaft(Radial(a) * (r0 + .06f) + Up(y + .9f), Radial(b) * (r0 + .06f) + Up(yb + .9f), .035f, .035f, Mason.Rope, 5);
            }
            turn -= 1.5f * Pi;
        }
        for (int k = 0; k < 3; k++)
        {
            float a = Landings[k].Side * Pi / 2f, y = Landings[k].Y;
            for (int i = -2; i < 2; i++) Tread(a + rest * i / 2f - .005f, a + rest * (i + 1) / 2f + .005f, y, y, .34f);
            for (int i = -3; i <= 3; i++) Paint.Beam(Radial(a + rest * i / 3.2f) * (r0 - .1f) + Up(y - .15f), Radial(a + rest * i / 3.2f) * (r1 + .1f) + Up(y - .15f), .62f, .28f, Mason.Oak * Paint.Range(.8f, 1f), Radial(a).Cross(Vector3.Up));
            foreach (int s in new[] { -1, 1 }) Paint.Shaft(Radial(a + s * rest * .9f) * (r0 + .05f) + Up(y), Radial(a + s * rest * .9f) * (r0 + .05f) + Up(y + 1.1f), .07f, .06f, Mason.Oak, 6);
            Paint.Shaft(Radial(a - rest * .9f) * (r0 + .05f) + Up(y + 1f), Radial(a + rest * .9f) * (r0 + .05f) + Up(y + 1f), .04f, .04f, Mason.Rope, 5);
        }
        // Thin roots hang down the middle, where the light falls.
        for (int i = 0; i < 13; i++)
        {
            float a = i * 2.4f, r = .5f + .21f * i;
            Root(Bark * 1.2f, Paint.Range(.06f, .12f), .015f, Radial(a) * r + Up(top), Radial(a + .3f) * r + Up(3f), Radial(a - .2f) * r * .9f - Up(Paint.Range(1f, 5f)), Radial(a) * r - Up(Paint.Range(6f, 16f)));
        }
        for (int i = 0; i < 9; i++) Tuft(Radial(i * 2.4f) * (1f + i * .35f) + Up(Bed), .5f);
        _m.Shine(V(0, 8.6f, 0), V(0, Bed, 0), 24f, 14f, new Color(.95f, 1f, .82f), 2.4f);
        foreach (var (a, y) in new[] { (.8f, -1.6f), (3.9f, -4.6f), (.6f, -9.4f), (3.4f, -11.6f), (5.4f, -16f), (1.2f, -18f) }) _m.Sconce(Radial(a) * Hollow + Up(y + 1.8f), -Radial(a), 9f, 1.5f);
        _m.Close();
    }
}

/// <summary>Diamonds under the hearts while the hero is in the theatre: one for every gap he has crossed.</summary>
public partial class CryptHud : VaultHud
{
    protected override int Sockets => 3;
    protected override void DrawEmblems(Vector2 origin)
    {
        if (!OvergrownCrypt.Did("tie") || OvergrownCrypt.Over) return;
        Seeds = OvergrownCrypt.Crossed;
        base.DrawEmblems(origin);
    }
}
