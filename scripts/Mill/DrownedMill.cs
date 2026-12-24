using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Monastery;
using HeroQuest.Player;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Mill;

/// <summary>
/// The Drowned Mill, the third dungeon of the story: locks, races and tanks below the lake, and an axe that comes home.
/// This is its root; the rooms are built in DrownedMill.*.cs, in the order of docs/dungeons/03-drowned-mill.md. They
/// all lie side by side, none above another. The hero comes in from the north at 8 m; the great race lies at 0 m, the
/// lofts at 9 m, the last rooms at 6.2 m. What has been done here is kept in GameState under names that begin with
/// "mill_lower_"; "mill_door" belongs to the mill above.
/// </summary>
public partial class DrownedMill : House
{
    public const string Story = "dungeon_3_mill", Scene = "res://scenes/DrownedMill.tscn", Outside = "res://scenes/World.tscn", Prefix = "mill_lower_";
    /// <summary>In the hall of the mill on the island, beside the hole. Whoever stops playing inside goes on from here.</summary>
    public static readonly Vector3 Threshold = new(871.2f, 7.9f, 599.2f);
    /// <summary>Heights: the quays in the south, the lofts, and the way over the tanks.</summary>
    private const float Quay = 1.2f, Loft = 9f, Cross = 6.2f;

    public DrownedMill() => (Title, Subtitle) = (Lang.Key("The Drowned Mill"), Lang.Key("Six coats hung here once."));

    public static bool Did(string what) => GameState.Done.Contains(Prefix + what);
    private static void Mark(string what) => GameState.Finish(Prefix + what);
    /// <summary>The third dungeon of the story is behind the hero.</summary>
    public static bool Over => GameState.Done.Contains(Story);
    /// <summary>How far the water has been divided: the outlet is free, both boats lie level.</summary>
    public static int Parts => (Did("outlet") ? 1 : 0) + (Did("split") ? 1 : 0);

    protected override VaultHud MakeHud() => new MillHud();
    protected override string EntrySting => "mill_entered";
    protected override Gate.Make Doors => Gate.Make.Sluice;
    protected override Color Rough => Paint("6f6a5c");
    protected override Color Dressed => Paint("a89c80");
    protected override Color Foot1 => Paint("4c4a40");
    protected override Color Foot2 => Paint("5f5a49");

    private static readonly Color Lime = Paint("d9c9a2"), Flag = Paint("948d79"), Amber = Paint("c8822e"), Pond = Paint("2f7f95"), Moss_ = Paint("55663a"), Cream = Paint("eadfbe"), Night = Paint("142a30");

    // For the tests.
    public bool Knows(string what) => Did(what);
    public bool Finished => Over;

    /// <summary>In the order in which the story passes through the house. The last three belong to side rooms.</summary>
    private static readonly string[] Steps = { "stair", "stream", "ferry", "clutch", "axe", "mooring", "span", "sleeve", "rigger", "lashing", "race", "brake", "demo", "outlet", "float", "split", "runners", "arm", "warden", "end", "eel", "cubby", "ghost" };

    /// <summary>For pictures and tests, before the scene is opened: a journey that has come as far as this step, or "" for the grate. Two dungeons lie behind it.</summary>
    public void Prepare(string step, bool full)
    {
        GameState.Begin(full);
        GameState.Done.Add(HeroQuest.Monastery.Monastery.Story);
        GameState.Done.Add(HeroQuest.Lighthouse.Lighthouse.Story);
        // Nobody gets here before the lake over the mill has fallen.
        GameState.Done.Add(World.Island.Sluice.Id);
        Satchel.Add("glider");
        Satchel.Add("bow");
        GameState.Arrows = 30;
        foreach (string what in Steps)
        {
            if (step == "") break;
            if (what == "axe") Satchel.Add("axe");
            GameState.Done.Add(what == "end" ? Story : Prefix + what);
            if (what == step) break;
        }
    }

    private Action _watch;

    public override void _Ready()
    {
        base._Ready();
        WakeTarget = .55f;
        if (GameState.Journey)
        {
            (GameState.Resume, GameState.Place) = ((Threshold, Pi / 2f), World.Island.Island.NameOf(World.Island.Land.Region.MillWater));
            Journal.Soon();
        }
        _m = new Mason(this, "drownedmill");
        LastPlug();
        BootRack();
        GreatRace();
        Strainer();
        EelLadder();
        Wharf();
        SixthCoat();
        Ropewalk();
        RiggersBlind();
        SailmakersCubby();
        DoubleLashing();
        WindingHouse();
        MeasuringLoft();
        EightMeasures();
        PairedRunners();
        WinchShaft();
        Towpath();
        FloodCourt();
        LastFerry();
        // Whoever starts the scene without a door stands at the entrance.
        if (GameState.Arrival == null && Hero(this) is { } hero)
        {
            hero.SetCheckpoint(Door01, Pi);
            hero.Teleport(Door01, Pi);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        _watch?.Invoke();
    }

    // ---- small things that many rooms use --------------------------------------------------------------------
    private Vane Paddle(string name, Vector3 at, float yaw, Action struck, bool springs = false, bool stays = false, bool turned = false, float size = 1f)
    {
        var vane = _m.Put(new Vane { Name = name, Springs = springs, Stays = stays, Turned = turned, Size = size }, at, yaw);
        vane.Struck += struck;
        return vane;
    }

    private Lashing Line(string name, Vector3 at, float yaw, string mark, Action parted, bool sleeved = false, float high = 7f)
    {
        var line = _m.Put(new Lashing { Name = name, Sleeved = sleeved, High = high, Cut = Did(mark) }, at, yaw);
        line.Parted += () => { Mark(mark); parted(); };
        return line;
    }

    /// <summary>Plain timber to throw at, with rings that say so. +Z of the frame looks at the thrower.</summary>
    private void Timber(Vector3 middle, float yaw, float wide = 2.4f, float high = 2.8f)
    {
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), middle);
        for (int i = 0; i < 6; i++) Paint.Block(V((i - 2.5f) * wide / 6f, -high / 2f, .06f), V(wide / 6f - .02f, high, .16f), Mason.Pine * Paint.Range(.78f, 1.08f), rough: .008f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(V(0, s * high * .42f - .09f, .1f), V(wide + .16f, .18f, .18f), Tar_, rough: .005f);
        Paint.At *= new Transform3D(new Basis(Vector3.Right, Pi / 2f), V(0, 0, .19f));
        Paint.Ring(Vector3.Zero, .8f, .1f, Cream, 26);
        Paint.Ring(Up(.004f), .44f, .1f, Cream, 20);
        Paint.Ring(Up(.004f), .13f, .13f, Mason.Red, 12);
        // Cuts of many throws.
        for (int i = 0; i < 7; i++) { var p = Radial(Paint.Range(0, Tau)) * Paint.Range(.1f, .9f) + Up(.008f); var d = V(Paint.Range(-.04f, .04f), 0, .14f); Paint.Quad(p - d - V(.02f, 0, 0), p - d + V(.02f, 0, 0), p + d + V(.02f, 0, 0), p + d - V(.02f, 0, 0), Tar_); }
        Paint.At = Transform3D.Identity;
    }

    private static readonly Color Tar_ = Paint("382a21");

    /// <summary>Two prints of boots in white paint. n says which mark it is: one stroke or two.</summary>
    private void Boots(Vector3 at, float yaw, int n)
    {
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), at + Up(.013f));
        foreach (int s in new[] { -1, 1 })
        {
            for (int i = 0; i < 9; i++) { float a = i * Tau / 9f, b = (i + 1) * Tau / 9f; Paint.Tri(V(s * .17f, 0, -.1f), V(s * .17f + Cos(a) * .1f, 0, -.1f + Sin(a) * .19f), V(s * .17f + Cos(b) * .1f, 0, -.1f + Sin(b) * .19f), Cream); }
            Paint.Quad(V(s * .17f - .075f, 0, .16f), V(s * .17f + .075f, 0, .16f), V(s * .17f + .075f, 0, .32f), V(s * .17f - .075f, 0, .32f), Cream);
        }
        Paint.Ring(Vector3.Zero, .72f, .06f, n == 1 ? Amber : Pond, 26, .2f);
        for (int i = 0; i < n; i++) Paint.Quad(V((i - (n - 1) / 2f) * .14f - .03f, 0, .5f), V((i - (n - 1) / 2f) * .14f + .03f, 0, .5f), V((i - (n - 1) / 2f) * .14f + .03f, 0, .66f), V((i - (n - 1) / 2f) * .14f - .03f, 0, .66f), n == 1 ? Amber : Pond);
        Paint.At = Transform3D.Identity;
    }

    private Basin Bay(string name, float x0, float x1, float z0, float z1, float bed, float level, Vector3 flow = default, float speed = .8f) => _m.Put(new Basin { Name = name, X0 = x0, X1 = x1, Z0 = z0, Z1 = z1, Bed = bed, Level = level, Flow = flow, Speed = speed }, Vector3.Zero);

    /// <summary>A long pennant with the sign of the house: a wave between two leaves of a gate.</summary>
    private void Pennant(Vector3 top, float yaw, float wide, float length, Color tint)
    {
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), top);
        Paint.Shaft(V(-wide * .62f, 0, .1f), V(wide * .62f, 0, .1f), .045f, .045f, Brass, 6);
        Vector3 P(float x, float t) => new(x * wide, -length * t * (1f - .1f * Abs(Sin(x * 6f))), .12f + .05f * Sin(x * 7f + t * 6f));
        for (int i = 0; i < 9; i++)
        {
            float a = i / 9f, b = (i + 1) / 9f;
            foreach (var (x0, x1, col) in new[] { (-.5f, -.42f, Cream), (-.42f, 0f, tint), (0f, .42f, tint * .92f), (.42f, .5f, Cream) }) Paint.Quad(P(x0, a), P(x1, a), P(x1, b), P(x0, b), col, .1f * b);
        }
        Vector3 Q(float x, float t) => P(x, t) + Vector3.Back * .02f;
        foreach (int s in new[] { -1, 1 }) Paint.Quad(Q(s * .32f, .16f), Q(s * .16f, .16f), Q(s * .16f, .4f), Q(s * .32f, .4f), Tar_);
        for (int i = 0; i < 3; i++) Paint.Tri(Q(-.13f, .24f + i * .06f), Q(.13f, .24f + i * .06f), Q(.02f, .185f + i * .06f), Cream);
        Paint.At = Transform3D.Identity;
    }

    private void Sack(Vector3 at, float size = 1f)
    {
        var cloth = Paint("cdbb93") * Paint.Range(.85f, 1.05f);
        Paint.Boulder(at + Up(.26f * size), .42f * size, cloth, .95f, 0f, 3, 8, true);
        Paint.Shaft(at + Up(.55f * size), at + Up(.74f * size), .1f * size, .2f * size, cloth * .9f, 8);
        Paint.Shaft(at + Up(.56f * size), at + Up(.6f * size), .12f * size, .12f * size, Mason.Red, 8);
    }

    /// <summary>Mud that the water has left in a corner.</summary>
    private void Silt(Vector3 at, float r) => Paint.Boulder(at - Up(r * .12f), r, Paint("6a5f49") * Paint.Range(.85f, 1.05f), .24f, 0f, 2, 9);
}

/// <summary>Two diamonds under the hearts, once the pump runs: the outlet and the split.</summary>
public partial class MillHud : VaultHud
{
    protected override void DrawEmblems(Vector2 origin)
    {
        if (!DrownedMill.Did("brake") || DrownedMill.Over) return;
        Seeds = DrownedMill.Parts;
        base.DrawEmblems(origin);
    }
}
