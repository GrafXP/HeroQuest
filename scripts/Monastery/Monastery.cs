using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Monastery;

/// <summary>
/// The Cliff Monastery, the first dungeon of the story: a house in which everything hangs on something else. This is
/// its root; the rooms are built in Monastery.*.cs, in the order of docs/dungeons/01-cliff-monastery.md. The hero comes
/// in from the east. Kitchen and laundry lie at 0 m, the door at 8 m, the rafters at 20 m, the court of the warden at 28 m.
/// What has been done here is kept in GameState under names that begin with "monastery_".
/// </summary>
public partial class Monastery : DungeonDirector
{
    public const string Story = "dungeon_1_monastery", Scene = "res://scenes/CliffMonastery.tscn", Outside = "res://scenes/World.tscn";
    /// <summary>In the hall of the gatehouse on the island, looking out. Whoever stops playing inside goes on from here.</summary>
    public static readonly Vector3 Threshold = new(246.1f, 55.1f, 634.3f);
    private const float Sill = 8f, Rafters = 20f, Loft = 28f;
    private const float HallHigh = 8.6f, HallLow = 3.4f, HallEnd = .8f;

    private Mason _m;
    private Painter Paint => _m.Paint;
    private HangingHall _hall;
    private Gate _west;
    private float _inside;

    public Monastery() => (Title, Subtitle) = (Lang.Key("The Cliff Monastery"), Lang.Key("In this house everything hangs on something else."));

    public static bool Did(string what) => GameState.Done.Contains("monastery_" + what);
    private static void Mark(string what) => GameState.Finish("monastery_" + what);
    /// <summary>The first dungeon of the story is behind the hero.</summary>
    public static bool Over => GameState.Done.Contains(Story);

    /// <summary>How many of the two brakes are off, for the overlay.</summary>
    public static int Brakes => (Did("brake_kitchen") ? 1 : 0) + (Did("brake_laundry") ? 1 : 0);
    protected override VaultHud MakeHud() => new MonasteryHud();
    protected override string EntrySting => "monastery_entered";

    // For the tests.
    public bool Knows(string what) => Did(what);
    public bool Finished => Over;

    /// <summary>In the order in which the story passes through the house. The last three belong to side rooms.</summary>
    private static readonly string[] Steps = { "stair", "door", "oven", "brake_kitchen", "wash", "chute", "brake_laundry", "hall", "glider", "chaff", "hoist", "cage", "scale", "tread", "pad", "bearer", "end", "loaf", "bell" };

    /// <summary>For pictures and tests, before the scene is opened: a new journey that has come as far as this step, or "" for the door.</summary>
    public void Prepare(string step, bool full)
    {
        GameState.Begin(full);
        foreach (string what in Steps)
        {
            if (step == "") break;
            if (what == "glider") Satchel.Add("glider");
            GameState.Done.Add(what == "end" ? Story : "monastery_" + what);
            if (what == step) break;
        }
    }

    public override void _Ready()
    {
        base._Ready();
        WakeTarget = .55f;
        if (GameState.Journey)
        {
            (GameState.Resume, GameState.Place) = ((Threshold, -Pi / 2f), World.Island.Island.NameOf(World.Island.Land.Region.HighCliffs));
            Journal.Soon();
        }
        _m = new Mason(this);
        BrokenStair();
        BareFeet();
        Refectory();
        BreadOvens();
        LastPlace();
        ProofingRoom();
        Washhouse();
        LinenLift();
        UnderTheTable();
        StrawCourt();
        SwiftsAttic();
        WindowOfBells();
        Bellows();
        Treasury();
        FoundersCell();
        PracticeCloister();
        Court();
        LastTable();
        // Whoever starts the scene without a door stands at the entrance.
        if (GameState.Arrival == null && Hero(this) is { } hero)
        {
            hero.SetCheckpoint(new Vector3(49.6f, 12.05f, 0), Pi / 2f);
            hero.Teleport(new Vector3(49.6f, 12.05f, 0), Pi / 2f);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        Catch((float)delta);
        _cell?.Invoke();
        if (Did("hall") || Brakes < 2 || Hero(this) is not { } hero) return;
        // The hall waits until somebody is there to see it.
        var at = hero.GlobalPosition;
        bool here = Abs(at.X) < 12.6f && Abs(at.Z) < 10.8f && at.Y is > -1f and < 19f;
        _inside = here ? _inside + (float)delta : 0f;
        if (_inside < 1.1f) return;
        Mark("hall");
        _hall.Go(HallLow, 6.5f);
        _west.Open();
        Music.Sting("solved");
        Overlay.Whisper("Nothing holds the hall any more. What goes down here pulls something up there.");
    }

    // ---- small things that many rooms use ----------------------------------------------------------------
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <summary>A gate of timber or bars in an opening of the usual size. across: it stands in a wall that runs along z.</summary>
    private Gate Door(string name, Vector3 at, bool across, bool open, Gate.Make style = Gate.Make.Timber) => _m.Put(new Gate { Name = name, Style = style, StartOpen = open }, at, across ? Pi / 2f : 0f);

    private Checkpoint Rest(string name, Vector3 at, float yaw, Vector3? size = null) => _m.Put(new Checkpoint { Name = name, Size = size ?? new Vector3(4, 4, 4) }, at + Up(.05f), yaw);

    private Weights.Cargo Load(string name, Weights.Load kind, Vector3 at, bool crowned = false) => _m.Put(new Weights.Cargo { Name = name, Kind = kind, Crowned = crowned }, at + Up(.02f));

    /// <summary>A red stone that puts things back.</summary>
    private StrikeStone Reset(string name, Vector3 at, System.Action back)
    {
        var stone = _m.Put(new StrikeStone { Name = name }, at);
        stone.Struck += back;
        Paint.Ring(at + Up(.012f), .8f, .1f, Mason.Red, 28, .25f);
        return stone;
    }

    private void Barrel(Vector3 at, float size = 1f, Color? tint = null)
    {
        var wood = tint ?? Mason.Pine;
        float r = .42f * size, h = 1.05f * size;
        Paint.Shaft(at, at + Up(h / 2f), r * .86f, r, wood * Paint.Range(.86f, 1.05f), 11);
        Paint.Shaft(at + Up(h / 2f), at + Up(h), r, r * .86f, wood * Paint.Range(.86f, 1.05f), 11);
        foreach (float y in new[] { .14f, .5f, .84f }) Paint.Shaft(at + Up(h * y), at + Up(h * y + .06f), r * 1.03f, r * 1.03f, Mason.Iron, 11);
        _m.Solid(at, r, h);
    }

    private void Sack(Vector3 at, float size = 1f)
    {
        var cloth = Paint("cdb68b") * Paint.Range(.85f, 1.05f);
        Paint.Boulder(at + Up(.26f * size), .42f * size, cloth, .95f, 0f, 3, 8, true);
        Paint.Shaft(at + Up(.55f * size), at + Up(.74f * size), .1f * size, .2f * size, cloth * .9f, 8);
        Paint.Shaft(at + Up(.56f * size), at + Up(.6f * size), .12f * size, .12f * size, Mason.Red, 8);
    }

    private void Crate(Vector3 at, float size, float yaw)
    {
        Paint.Block(at, Vector3.One * size, Mason.Pine * Paint.Range(.8f, 1f), yaw, rough: .01f);
        foreach (float y in new[] { .06f, .86f }) Paint.Block(at + Up(y * size), new Vector3(size + .05f, .09f * size, size + .05f), Mason.Oak * .8f, yaw, rough: .005f);
        _m.Solid(at, new Vector3(size, size, size));
    }

    /// <summary>A picture in a dark frame on a wall. +Z of the frame looks into the room. draw paints on a plane of 2 w by 2 h.</summary>
    private void Picture(Vector3 middle, float yaw, float w, float h, System.Action<System.Func<float, float, float, Vector3>> draw)
    {
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), middle);
        Vector3 P(float x, float y, float lift) => new(x, y, .03f + lift);
        Paint.Block(new Vector3(0, -h - .1f, 0), new Vector3(2f * w + .2f, 2f * h + .2f, .05f), Mason.Tar, rough: 0f);
        void Panel(float k, float lift, Color col) => Paint.Quad(P(-w * k, -h * k, lift), P(w * k, -h * k, lift), P(w * k, h * k, lift), P(-w * k, h * k, lift), col);
        Panel(1f, 0f, Mason.Copper);
        Panel(.955f, .004f, Paint("22495a"));
        draw(P);
        Paint.At = Transform3D.Identity;
    }

    private void Stroke(System.Func<float, float, float, Vector3> p, float x0, float y0, float x1, float y1, float wide, float lift, Color col)
    {
        var n = new Vector2(y0 - y1, x1 - x0).Normalized() * wide / 2f;
        Paint.Quad(p(x0 - n.X, y0 - n.Y, lift), p(x0 + n.X, y0 + n.Y, lift), p(x1 + n.X, y1 + n.Y, lift), p(x1 - n.X, y1 - n.Y, lift), col);
    }

    private void Disc(System.Func<float, float, float, Vector3> p, float x, float y, float r, float lift, Color col, int sides = 14)
    {
        for (int i = 0; i < sides; i++)
        {
            float a = i * Tau / sides, b = (i + 1) * Tau / sides;
            Paint.Tri(p(x, y, lift), p(x + Cos(a) * r, y + Sin(a) * r, lift), p(x + Cos(b) * r, y + Sin(b) * r, lift), col);
        }
    }

    /// <summary>A little monk, or a tall one: robe and hood.</summary>
    private void Monk(System.Func<float, float, float, Vector3> p, float x, float y, float size, Color robe, float lift = .01f)
    {
        Paint.Tri(p(x - .22f * size, y, lift), p(x + .22f * size, y, lift), p(x, y + .72f * size, lift), robe);
        Disc(p, x, y + .7f * size, .14f * size, lift + .002f, robe * .8f);
        Disc(p, x, y + .68f * size, .09f * size, lift + .004f, Paint("f0d6a8"));
    }
}
