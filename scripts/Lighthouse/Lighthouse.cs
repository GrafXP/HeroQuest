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

namespace HeroQuest.Lighthouse;

/// <summary>
/// The Lighthouse, the second dungeon of the story: a tower that goes on below the sea, upside down, and whose lamp
/// shines into the dark. This is its root; the rooms are built in Lighthouse.*.cs, in the order of
/// docs/dungeons/02-lighthouse.md. The hero comes in from the north at 7 m. The ring of the glass well lies at 0 m, the
/// magazine at -22 m, the chart hall between -32 and -44 m, the lens chamber at -44 m. All light is followed by Beams.
/// What has been done here is kept in GameState under names that begin with "lighthouse_".
/// </summary>
public partial class Lighthouse : House
{
    public const string Story = "dungeon_2_lighthouse", Scene = "res://scenes/Lighthouse.tscn", Outside = "res://scenes/World.tscn";
    /// <summary>In the tower on the island, beside the open lid. Whoever stops playing inside goes on from here.</summary>
    public static readonly Vector3 Threshold = new(75.3f, 22.7f, 506.4f);
    private const float Stores = -22f, Chart = -32f, Low = -44f;

    private Beams _beams;

    public Lighthouse() => (Title, Subtitle) = (Lang.Key("The Lighthouse"), Lang.Key("Somebody has turned the light around."));

    public static bool Did(string what) => GameState.Done.Contains("lighthouse_" + what);
    private static void Mark(string what) => GameState.Finish("lighthouse_" + what);
    /// <summary>The second dungeon of the story is behind the hero.</summary>
    public static bool Over => GameState.Done.Contains(Story);
    /// <summary>How far the great light has come on its way back up: the sleeve is drained, the lens is turned.</summary>
    public static int Turns => (Did("drain") ? 1 : 0) + (Did("lens") ? 1 : 0);

    protected override VaultHud MakeHud() => new LighthouseHud();
    protected override string EntrySting => "lighthouse_entered";

    // For the tests.
    public bool Knows(string what) => Did(what);
    public bool Finished => Over;

    /// <summary>In the order in which the story passes through the house. The last three belong to side rooms.</summary>
    private static readonly string[] Steps = { "stair", "fork", "horn", "lift", "bow", "butts", "corner", "landing", "pilot", "shrike", "way", "drain", "lens", "wick", "warden", "end", "choir", "bunk", "horizon" };

    /// <summary>For pictures and tests, before the scene is opened: a journey that has come as far as this step, or "" for the lid. The first dungeon lies behind it.</summary>
    public void Prepare(string step, bool full)
    {
        GameState.Begin(full);
        GameState.Done.Add(HeroQuest.Monastery.Monastery.Story);
        Satchel.Add("glider");
        foreach (string what in Steps)
        {
            if (step == "") break;
            if (what == "bow") { Satchel.Add("bow"); GameState.Arrows = 30; }
            GameState.Done.Add(what == "end" ? Story : "lighthouse_" + what);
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
        _m = new Mason(this, "lighthouse");
        SplitLid();
        SaltStair();
        GlassWell();
        PrismShop();
        Foghorn();
        ShellChoir();
        KeepersWalk();
        DryMagazine();
        CorkButts();
        BlindCorner();
        PilotsGallery();
        BlindPilotsBunk();
        NetLoft();
        ChartHall();
        ReturnBeam();
        FalseHorizon();
        WickRoom();
        LensChamber();
        UpwardBoat();
        AddChild(_beams = new Beams { Name = "Beams" });
        // Whoever starts the scene without a door stands at the entrance.
        if (GameState.Arrival == null && Hero(this) is { } hero)
        {
            hero.SetCheckpoint(Door01, Pi);
            hero.Teleport(Door01, Pi);
        }
    }

    // ---- small things that many rooms use --------------------------------------------------------------------
    private static readonly Color Lime = Paint("e4e0d0"), Wet = Paint("5d6c74"), Deck = Paint("8d9a9c"), Cork = Paint("9a6b42"), Night = Paint("142c3f"), Coral = Paint("c9614c"), Foam = Paint("cfe3df"), Sea = Paint("2c7f8c");

    protected override Gate.Make Doors => Gate.Make.Shutter;
    protected override Color Rough => Wet;
    protected override Color Dressed => Deck;
    protected override Color Foot1 => Sea * .5f;
    protected override Color Foot2 => Night * 1.5f;

    private PilotLamp Lamp(string name, Vector3 at, Vector3 way, bool lit = true, bool bare = false) => _m.Put(new PilotLamp { Name = name, Way = way, Lit = lit, Bare = bare }, at);

    /// <summary>A mirror that sends light from one direction into each of the others in turn.</summary>
    private Mirror Glass(string name, Vector3 at, Vector3 from, params Vector3[] to) => Glass(name, .8f, at, from, to);
    private Mirror Glass(string name, float size, Vector3 at, Vector3 from, params Vector3[] to) => _m.Put(new Mirror { Name = name, Size = size, Faces = to.Select(t => Light.Between(from, t)).ToArray() }, at);

    /// <summary>A shell on a wall or a post. looks: where the light comes from.</summary>
    private Scallop Shell(string name, Vector3 at, Vector3 looks, bool toothed = false, bool on = false, float size = 1f, float needs = 1f)
    {
        var shell = new Scallop { Name = name, Toothed = toothed, StartOn = on, Size = size, Needs = needs };
        _m.Put(shell, at);
        shell.Basis = Light.Toward(looks);
        return shell;
    }

    private Feather Quill(string name, Vector3 at, float yaw, bool stays = false, bool down = false, float size = 1f) => _m.Put(new Feather(down) { Name = name, Stays = stays, Size = size }, at, yaw);

    /// <summary>Where unused light ends: a crust of salt on a wall, that glitters in it.</summary>
    private void Salt(Vector3 at, Vector3 out_, float size = .8f)
    {
        var turn = Light.Toward(out_);
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2.4f, r = size * Sqrt(i / 9f);
            var p = at + turn.X * Cos(a) * r + turn.Y * Sin(a) * r;
            Paint.Shaft(p - out_ * .06f, p + out_ * Paint.Range(.12f, .34f) * size + turn.X * Paint.Range(-.08f, .08f), Paint.Range(.1f, .2f) * size, .01f, Foam * Paint.Range(.85f, 1.1f), 5);
        }
    }

    /// <summary>A pipe of brass, with a collar at each end.</summary>
    private void Pipe(Vector3 a, Vector3 b, float r = .42f, bool mouthA = true, bool mouthB = true)
    {
        var way = (b - a).Normalized();
        var turn = Light.Toward(way);
        const int sides = 14;
        // Open at both ends, so that light can be seen in it.
        for (int i = 0; i < sides; i++)
        {
            Vector3 D(int k) => turn.X * Cos(k * Tau / sides) * r + turn.Y * Sin(k * Tau / sides) * r;
            foreach (var (inside, k) in new[] { ((a + b) / 2f, 1f), ((a + b) / 2f + (D(i) + D(i + 1)) * 4f, .55f) })
            {
                Paint.Face(a + D(i), a + D(i + 1), b + D(i + 1), inside, Brass * k);
                Paint.Face(a + D(i), b + D(i + 1), b + D(i), inside, Brass * k);
            }
        }
        foreach (var (end, on) in new[] { (a, mouthA), (b, mouthB) })
            if (on)
                for (int i = 0; i < sides; i++)
                {
                    Vector3 D(int k) => turn.X * Cos(k * Tau / sides) * (r + .03f) + turn.Y * Sin(k * Tau / sides) * (r + .03f);
                    Paint.Shaft(end + D(i), end + D(i + 1), .08f, .08f, Gold, 6);
                }
    }

    /// <summary>A groove of brass in a floor or on a wall that shows what belongs together.</summary>
    private void Groove(params Vector3[] points) => _m.Line(Gold * .9f, .035f, 0f, points);

    /// <summary>A long pennant with the sign of the house: a ray that comes out of a wave. +Z of the frame looks into the room.</summary>
    private void Pennant(Vector3 top, float yaw, float wide, float length, Color tint)
    {
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), top);
        Paint.Shaft(V(-wide * .62f, 0, .1f), V(wide * .62f, 0, .1f), .045f, .045f, Brass, 6);
        Vector3 P(float x, float t) => new(x * wide * (1f - .35f * t * t), -length * t, .12f + .05f * Sin(x * 7f + t * 6f));
        for (int i = 0; i < 9; i++)
        {
            float a = i / 9f, b = (i + 1) / 9f;
            foreach (var (x0, x1, col) in new[] { (-.5f, -.42f, Foam), (-.42f, 0f, tint), (0f, .42f, tint * .92f), (.42f, .5f, Foam) }) Paint.Quad(P(x0, a), P(x1, a), P(x1, b), P(x0, b), col, .1f * b);
        }
        Vector3 Q(float x, float t) => P(x, t) + Vector3.Back * .02f;
        for (int i = -2; i <= 2; i++) Paint.Tri(Q(-.03f + i * .02f, .34f), Q(.03f + i * .02f, .34f), Q(i * .15f, .14f + .015f * i * i), Gold);
        for (int i = 0; i < 4; i++) Paint.Tri(Q(-.34f + i * .17f, .42f), Q(-.17f + i * .17f, .42f), Q(-.2f + i * .17f, .355f), Foam);
        Paint.At = Transform3D.Identity;
    }

    /// <summary>A pane of thick glass that bears a hero, and through which everything can be seen. Arrows go through its lattice.</summary>
    private StaticBody3D Pane(string name, float x0, float x1, float z0, float z1, float top)
    {
        var body = new StaticBody3D { Name = name, CollisionLayer = Combat.Layers.Grille, CollisionMask = 0 };
        body.AddToGroup("noclimb");
        _m.Put(body, V((x0 + x1) / 2f, top, (z0 + z1) / 2f));
        VaultKit.Box(body, V(x1 - x0, .3f, z1 - z0), Up(-.15f));
        body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = V(x1 - x0, .08f, z1 - z0), Material = _pane ??= new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.45f, .78f, .82f, .2f), Roughness = .08f, Metallic = .2f, RimEnabled = true, Rim = .4f } }, Position = Up(-.05f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        return body;
    }

    private static StandardMaterial3D _pane;

    /// <summary>A stretch of still, dark water.</summary>
    private void Pool(float x0, float x1, float z0, float z1, float y)
    {
        _m.Put(new MeshInstance3D { Name = "Water", Mesh = new PlaneMesh { Size = new Vector2(x1 - x0, z1 - z0), Material = _water ??= new StandardMaterial3D { AlbedoColor = new Color("0b2a36"), Metallic = .35f, Roughness = .12f, EmissionEnabled = true, Emission = new Color("0c4351"), EmissionEnergyMultiplier = .35f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V((x0 + x1) / 2f, y, (z0 + z1) / 2f));
    }

    private static StandardMaterial3D _water;
}

/// <summary>Two diamonds under the hearts, once the way to the chart is open: the sleeve and the lens.</summary>
public partial class LighthouseHud : VaultHud
{
    protected override void DrawEmblems(Vector2 origin)
    {
        if (!Lighthouse.Did("shrike") || Lighthouse.Over) return;
        Seeds = Lighthouse.Turns;
        base.DrawEmblems(origin);
    }
}
