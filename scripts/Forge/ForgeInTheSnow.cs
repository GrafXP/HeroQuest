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

namespace HeroQuest.Forge;

/// <summary>
/// The Forge in the Snow, the fifth dungeon of the story: ice that warm air takes away, metal that cold air makes hard,
/// and a spear that goes through everything that stands in one line. This is its root; the rooms are built in
/// ForgeInTheSnow.*.cs, in the order of docs/dungeons/05-forge-in-the-snow.md. The hero comes in from the east. The hall
/// with the two chimneys lies in the middle, the cold side north of it, the hot side south, the trial in the west, and
/// below all of it the pattern shop, the foundry and the court of the warden. What has been done here is kept in GameState under
/// names that begin with "forge_lower_"; "forge_wall" belongs to the wall on the island.
/// </summary>
public partial class ForgeInTheSnow : House
{
    public const string Story = "dungeon_5_forge", Scene = "res://scenes/ForgeInTheSnow.tscn", Outside = "res://scenes/World.tscn", Prefix = "forge_lower_";
    /// <summary>Before the iron door in the tunnel. Whoever stops playing inside goes on from here.</summary>
    public static readonly Vector3 Threshold = new(527.6f, 76.05f, 186f);
    /// <summary>Heights: the hall and the trial, both banks of the snow engine, the ovens, the pattern shop, the foundry, and the way to the warden.</summary>
    private const float Hall = 1.4f, Bank = 6.4f, Far = 7.8f, Coke = -1.6f, Shop = -8f, Pour = -12.6f, Walk = -11.2f;

    public ForgeInTheSnow() => (Title, Subtitle) = (Lang.Key("The Forge in the Snow"), Lang.Key("What is left open gives the iron its shape."));

    public static bool Did(string what) => GameState.Done.Contains(Prefix + what);
    private static void Mark(string what) => GameState.Finish(Prefix + what);
    /// <summary>The fifth dungeon of the story is behind the hero.</summary>
    public static bool Over => GameState.Done.Contains(Story);

    /// <summary>
    /// The spear is only on loan until the trial is over. Whoever leaves the forge before that, or stops playing in it,
    /// has given it back, and it lies on the anvil again.
    /// </summary>
    public static void TakeBack()
    {
        if (!GameState.Journey || Over || !Did("spear") || Did("own")) return;
        GameState.Done.Remove(Prefix + "spear");
        Satchel.HandBack("spear");
    }

    protected override VaultHud MakeHud() => new ForgeHud();
    protected override string EntrySting => "forge_entered";
    protected override Gate.Make Doors => Gate.Make.Plates;
    protected override Color Rough => Paint("5f5a68");
    protected override Color Dressed => Paint("a79fa3");
    protected override Color Foot1 => Paint("3b3742");
    protected override Color Foot2 => Paint("4a4552");

    private static readonly Color Basalt = Paint("5d5867"), Coal = Paint("2c2830"), Cinder = Paint("5a525c"), Flag = Paint("77707a"), White = Paint("cfd3de"), Ember = Paint("ffb45e"), Brick = Paint("8d5446"), Cream = Paint("e4d8c0"), Night = Paint("121019"),
        Robe = TheSink.Signs[4].SrgbToLinear(), Snow = Paint("eef3fa"), Icy = Paint("b5dbe8"), Leather = Paint("7a5138");

    // For the tests.
    public bool Knows(string what) => Did(what);
    public bool Finished => Over;
    public string BedLetters => _bed.Letters;
    public string ShopLetters => _small.Letters;

    /// <summary>In the order in which the story passes through the house. The last four belong to side rooms.</summary>
    private static readonly string[] Steps =
    {
        "latch", "step", "quarry", "brake", "cold", "coke", "oven", "neartie", "hot", "spear", "loose", "wool", "ranks", "damper", "stack", "bent", "handle", "cast", "sleeves", "warden", "end",
        "blue", "quiver", "spiral", "rejects",
    };

    /// <summary>For pictures and tests, before the scene is opened: a journey that has come as far as this step, or "" for the door. Four dungeons lie behind it.</summary>
    /// <remarks>"hot+spear" is somebody who has owned a spear from before the dungeon existed.</remarks>
    public void Prepare(string step, bool full)
    {
        GameState.Begin(full);
        if (step.EndsWith("+spear")) { Satchel.Add("spear"); step = step[..^6]; }
        foreach (string id in new[] { HeroQuest.Monastery.Monastery.Story, HeroQuest.Lighthouse.Lighthouse.Story, HeroQuest.Mill.DrownedMill.Story, HeroQuest.Crypt.OvergrownCrypt.Story, Sluice.Id, "crypt_door", "forge_wall", "chain_1", "chain_2", "chain_3", "chain_4" }) GameState.Done.Add(id);
        foreach (string id in new[] { "torch", "glider", "bow", "axe", "greatsword" }) Satchel.Add(id);
        GameState.Arrows = 30;
        foreach (string what in Steps)
        {
            if (step == "") break;
            if (what == "spear") Satchel.Add("spear");
            GameState.Done.Add(what == "end" ? Story : Prefix + what);
            if (what == step) break;
        }
    }

    private Action _watch;
    private static readonly Vector3 Door01 = new(58.2f, .05f, 0);

    public override void _Ready()
    {
        base._Ready();
        WakeTarget = .5f;
        if (GameState.Journey)
        {
            (GameState.Resume, GameState.Place) = ((Threshold, Pi / 2f), World.Island.Island.NameOf(Land.Region.ForgePeaks));
            Journal.Soon();
            // Whoever brings a spear of his own keeps it, whatever is lent to him here.
            if (!Did("spear") && Satchel.Has("spear")) Mark("own");
        }
        _m = new Mason(this, "forgeinthesnow");
        BankedFire();
        FirstCasting();
        TwoChimneys();
        IceQuarry();
        SnowEngine();
        BlueRoom();
        CokeOvens();
        SplitFlue();
        AnvilAtTheRail();
        RingsInWool();
        CrookedRanks();
        Smokestack();
        OldQuiver();
        OldFlue();
        PatternShop();
        Foundry();
        CastingRejects();
        TemperWalk();
        WhiteLine();
        SecondCup();
        // Whoever starts the scene without a door stands at the entrance.
        if (GameState.Arrival == null && Hero(this) is { } hero)
        {
            hero.SetCheckpoint(Door01, Pi / 2f);
            hero.Teleport(Door01, Pi / 2f);
        }
    }

    private float _burnt;

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        _watch?.Invoke();
        // Whoever touches glowing metal stands on cold stone again, a heart poorer.
        _burnt -= (float)delta;
        if (_burnt > 0f || Hero(this) is not { } hero || hero.Current == PlayerController.State.Dead) return;
        var feet = hero.GlobalPosition + Up(.05f);
        if (!Casting.Burns(feet) && _bed?.Burns(feet) != true && _small?.Burns(feet) != true) return;
        _burnt = 1.5f;
        Overlay.Blink();
        Sfx.Play("metal_quench", feet, 0f, 1.5f);
        Callable.From(() => hero.FallBack(1)).CallDeferred();
    }

    // ---- small things that many rooms use --------------------------------------------------------------------
    private Feather Plume(string name, Vector3 at, float yaw, Action struck, float size = 1f, bool stays = false, bool down = false)
    {
        var plume = _m.Put(new Feather(down) { Name = name, Size = size, Stays = stays }, at, yaw);
        plume.Struck += struck;
        return plume;
    }

    private void Lamps(params (Vector3 At, Vector3 Out)[] all) { foreach (var (at, out_) in all) _m.Sconce(at, out_, 9f, 1.5f); }

    /// <summary>A cold lamp: a ball of blue ice in a cage.</summary>
    private void Frostlight(Vector3 at, Vector3 out_, float range = 9f, float energy = 1.3f)
    {
        var hook = at + out_ * .5f;
        Paint.Beam(at - Up(.3f), hook, .07f, .07f, Mason.Iron);
        for (int i = 0; i < 5; i++) { var d = Radial(i * Tau / 5f) * .2f; Paint.Shaft(hook + d * .3f + Up(.05f), hook + d - Up(.25f), .02f, .02f, Mason.Iron, 4); Paint.Shaft(hook + d - Up(.25f), hook - Up(.5f), .02f, .02f, Mason.Iron, 4); }
        _m.Put(new MeshInstance3D { Mesh = new SphereMesh { Radius = .14f, Height = .3f, RadialSegments = 8, Rings = 4, Material = VaultKit.Pigment(new Color("a9dcf5"), 1.7f) }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, hook - Up(.25f));
        VaultKit.Light(_m.Room, hook - Up(.3f) + out_ * .2f, new Color("a8cdf0"), range, energy);
    }

    /// <summary>Icicles below an edge.</summary>
    private void Drops(Vector3 a, Vector3 b, int count, float longest)
    {
        for (int i = 0; i < count; i++)
        {
            var p = a.Lerp(b, (i + Paint.Range(.1f, .9f)) / count);
            float d = longest * Paint.Range(.35f, 1f);
            Paint.Shaft(p, p - Up(d), .035f + d * .06f, 0f, Icy * Paint.Range(.9f, 1.1f), 5);
        }
    }

    /// <summary>Snow that has blown in.</summary>
    private void Drift(Vector3 at, float r) => Paint.Boulder(at - Up(r * .3f), r, Snow * Paint.Range(.92f, 1f), .5f, 0f, 2, 9);

    /// <summary>A pipe with collars, as thick as a leg.</summary>
    private void Pipe(Color col, float r, params Vector3[] p)
    {
        for (int i = 0; i + 1 < p.Length; i++)
        {
            Paint.Shaft(p[i], p[i + 1], r, r, col * Paint.Range(.86f, 1.05f), 10);
            var way = (p[i + 1] - p[i]).Normalized();
            float length = p[i].DistanceTo(p[i + 1]);
            for (float s = .3f; s < length; s += 2.2f) Paint.Shaft(p[i] + way * s, p[i] + way * (s + .16f), r * 1.24f, r * 1.24f, Mason.Iron, 10);
            Paint.Boulder(p[i], r * 1.18f, Mason.Iron, 1f, 0f, 3, 8, true);
        }
    }

    /// <summary>A round chimney of bricks through a room.</summary>
    private void Stack(Vector3 foot, float r, float high)
    {
        int around = Max(8, RoundToInt(r * 9f));
        for (int j = 0; j * .5f < high; j++)
            for (int i = 0; i < around; i++)
            {
                float a = (i + (j % 2) * .5f) * Tau / around;
                Paint.Block(foot + Radial(a) * (r - .14f) + Up(j * .5f), V(.3f, .5f, Tau * r / around * 1.04f), (Paint.Pick(9) == 0 ? Coal : Brick) * Paint.Range(.7f, 1.04f), -a, rough: .014f);
            }
        for (float y = 1f; y < high; y += 2.4f) Paint.Shaft(foot + Up(y), foot + Up(y + .16f), r + .05f, r + .05f, Mason.Iron, around);
        _m.Solid(foot, r, high);
    }

    /// <summary>Glowing coals in a tray.</summary>
    private void Embers(Vector3 at, float r, int count = 14)
    {
        for (int i = 0; i < count; i++) { var p = at + Radial(i * 2.4f) * r * Sqrt((i + .5f) / count); Paint.Boulder(p, Paint.Range(.13f, .24f), i % 3 == 0 ? Ember : i % 3 == 1 ? Paint("c4431c") : Coal, .7f, 0f, 2, 6, true); }
    }

    /// <summary>A leather apron of a banner: the sign of the house, a spear that points down into a drop.</summary>
    private void Pall(Vector3 top, float yaw, float wide, float length, Color tint)
    {
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), top);
        Paint.Shaft(V(-wide * .62f, 0, .1f), V(wide * .62f, 0, .1f), .045f, .045f, Mason.Iron, 6);
        Vector3 P(float x, float t) => V(x * wide, -length * t + .2f * t * Abs(x) * 2f, .12f + .04f * Sin(x * 7f + t * 4f));
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f, b = (i + 1) / 8f;
            foreach (var (x0, x1, col) in new[] { (-.5f, -.43f, Mason.Copper), (-.43f, 0f, tint), (0f, .43f, tint * .9f), (.43f, .5f, Mason.Copper) }) Paint.Quad(P(x0, a), P(x1, a), P(x1, b), P(x0, b), col, .1f * b);
        }
        Vector3 Q(float x, float t) => P(x, t) + Vector3.Back * .02f;
        Paint.Quad(Q(-.025f, .2f), Q(.025f, .2f), Q(.025f, .56f), Q(-.025f, .56f), Cream);
        Paint.Tri(Q(-.11f, .54f), Q(.11f, .54f), Q(0, .72f), Cream);
        for (int i = 0; i < 12; i++) { float a = i * Tau / 12f, b = (i + 1) * Tau / 12f; Paint.Quad(Q(Cos(a) * .3f, .44f + Sin(a) * .3f * wide / length), Q(Cos(b) * .3f, .44f + Sin(b) * .3f * wide / length), Q(Cos(b) * .26f, .44f + Sin(b) * .26f * wide / length), Q(Cos(a) * .26f, .44f + Sin(a) * .26f * wide / length), Mason.Copper); }
        Paint.At = Transform3D.Identity;
    }

    /// <summary>A long spear painted on the floor: here one stands, and that way one throws.</summary>
    private void Mark_(Vector3 at, Vector3 way, float length = 2.4f)
    {
        way = way.Normalized();
        var side = way.Cross(Vector3.Up);
        Vector3 P(float s, float w) => at + way * s + side * w + Up(.02f);
        Paint.Quad(P(-.5f, -.05f), P(-.5f, .05f), P(length, .05f), P(length, -.05f), Cream);
        Paint.Tri(P(length, -.24f), P(length, .24f), P(length + .7f, 0), Cream);
        foreach (int s in new[] { -1, 1 }) Paint.Quad(P(-.18f, s * .28f - .1f), P(-.18f, s * .28f + .1f), P(.2f, s * .28f + .1f), P(.2f, s * .28f - .1f), Robe);
    }

    /// <summary>A figure of the warden that only stands and works. It is there as long as when says so.</summary>
    private SmithFigure Keeper(string name, Vector3 at, float yaw, string clip, Func<bool> when) => _m.Put(new SmithFigure { Name = name, Clip = clip, When = when }, at, yaw);

    private static Shape3D Slope(Vector3 low, Vector3 high, float wide, float thick)
    {
        // A wedge between two edges that run along z.
        var hull = new List<Vector3>();
        foreach (int s in new[] { -1, 1 }) foreach (var p in new[] { low, high }) { hull.Add(p + Vector3.Back * s * wide / 2f); hull.Add(p + Vector3.Back * s * wide / 2f - Up(thick)); }
        return new ConvexPolygonShape3D { Points = hull.ToArray() };
    }
}

/// <summary>Two diamonds under the hearts for the two buckets, until the rail has gone down.</summary>
public partial class ForgeHud : VaultHud
{
    protected override int Sockets => 2;
    protected override void DrawEmblems(Vector2 origin)
    {
        if (!ForgeInTheSnow.Did("step") || ForgeInTheSnow.Did("spear") || ForgeInTheSnow.Over) return;
        Seeds = (ForgeInTheSnow.Did("cold") ? 1 : 0) + (ForgeInTheSnow.Did("hot") ? 1 : 0);
        base.DrawEmblems(origin);
    }
}
