using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Lighthouse;
using HeroQuest.Monastery;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Beneath;

/// <summary>
/// Beneath the Land, the sixth and last dungeon. Something down here remembers the last step that anybody has taken: a
/// wet stone stays down when the hero has left it, but only one at a time. This is its root; the rooms are built in
/// BeneathTheLand.*.cs, in the order of docs/dungeons/06-beneath-the-land.md. The hero comes in from the south. The rim
/// with its hollow lies in the middle, the water west of it, the heat east. The cage goes down from there to the ladles,
/// the shaft of the hand, and the palm. Far below, the table with the five seats, and a lift back to the door. What has
/// been done here is kept in GameState under names that begin with "beneath_".
/// </summary>
public partial class BeneathTheLand : House
{
    public const string Story = "dungeon_6_land", Scene = "res://scenes/BeneathTheLand.tscn", Outside = "res://scenes/World.tscn", Prefix = "beneath_";
    /// <summary>In the recess behind the door at the bottom of the shaft. The way back for entries that do not know where the hero stood.</summary>
    public static Vector3 Threshold => TheSink.Landing;
    /// <summary>Heights: the wheel's gallery, the balcony of the organ, the way between the arms of fire, the ladles, the shaft, and the palm.</summary>
    private const float Loft = 6.5f, Balcony = -2f, Sunk = -3f, Ladle = -20f, Gantry = -10f, Pit = -32f, Palm = -36f;

    public BeneathTheLand() => (Title, Subtitle) = (Lang.Key("Beneath the Land"), Lang.Key("One step is always yours. The other one is not."));

    public static bool Did(string what) => GameState.Done.Contains(Prefix + what);
    private static void Mark(string what) => GameState.Finish(Prefix + what);
    /// <summary>The story is told.</summary>
    public static bool Over => GameState.Done.Contains(Story);

    protected override VaultHud MakeHud() => new BeneathHud();
    protected override string EntrySting => "beneath_entered";
    protected override Gate.Make Doors => Gate.Make.Eye;
    protected override Color Rough => Paint("5c5766");
    protected override Color Dressed => Paint("a39cab");
    protected override Color Foot1 => Paint("35313f");
    protected override Color Foot2 => Paint("443f4f");

    private static readonly Color Stone = Paint("7d7786"), Dusk = Paint("433f50"), Flag = Paint("716c7a"), Night = Paint("15132a"), Bone = Paint("cfc9d8"), Root = Paint("e4d9bd"), Ore = Paint("4a4756"), Moss = Paint("4d6a5c");
    private static readonly Color Cold = new("7fd6e8"), Hot = new("ff9a4a"), Violet = new("9a86ff");
    private static Color Sign(int i) => TheSink.Signs[i];

    // For the tests.
    public bool Knows(string what) => Did(what);
    public bool Finished => Over;
    public string KeptStep => Soles.Kept?.Name ?? "";

    /// <summary>In the order in which the story passes through the house. The last three belong to side rooms.</summary>
    private static readonly string[] Steps =
    {
        "bath", "wheel", "organ", "cold", "hounds", "orchard", "sun", "bellroot", "bell", "bellows", "hot", "link", "shell", "mirror", "ladder", "trough", "hand", "tipped", "five", "polish", "borrower", "end",
        "note", "root", "unheld",
    };

    /// <summary>For pictures and tests, before the scene is opened: a journey that has come as far as this step, or "" for the door. Five dungeons lie behind it.</summary>
    /// <remarks>"cold-" leaves the arm of fire alone; "+hot" takes the arm of fire without the water.</remarks>
    public void Prepare(string step, bool full)
    {
        GameState.Begin(full);
        foreach (string id in new[] { HeroQuest.Monastery.Monastery.Story, HeroQuest.Lighthouse.Lighthouse.Story, HeroQuest.Mill.DrownedMill.Story, HeroQuest.Crypt.OvergrownCrypt.Story, HeroQuest.Forge.ForgeInTheSnow.Story, Sluice.Id, "crypt_door", "forge_wall",
            "chain_1", "chain_2", "chain_3", "chain_4", "chain_5", SealRow.Id }) GameState.Done.Add(id);
        foreach (string id in new[] { "torch", "glider", "bow", "axe", "greatsword", "spear" }) Satchel.Add(id);
        GameState.Arrows = 30;
        bool east = step.StartsWith('+');
        foreach (string what in Steps)
        {
            if (step == "") break;
            if (!(east && what is "wheel" or "organ" or "cold")) GameState.Done.Add(what == "end" ? Story : Prefix + what);
            if (what == step.TrimStart('+')) break;
        }
    }

    private Action _watch;
    private static readonly Vector3 Door01 = new(0, .05f, 52.2f);

    public override void _Ready()
    {
        base._Ready();
        WakeTarget = .7f;
        Soles.Clear();
        if (GameState.Journey)
        {
            (GameState.Resume, GameState.Place) = ((Threshold, 0f), Title);
            Journal.Soon();
        }
        _m = new Mason(this, "beneath");
        InsideOfTheEyelid();
        FootBath();
        RimOfTheHollow();
        LidGallery();
        DrownedStair();
        ThePassenger();
        FloodOrgan();
        DryNote();
        ColdSpout();
        LastOrchard();
        SunkenSun();
        BellOfGlass();
        RootOfTheBell();
        HotSpout();
        TwoLadles();
        TheShaft();
        ServiceWay();
        UnheldEnd();
        NoReflection();
        ThePalm();
        FiveEmptySeats();
        AddChild(new Beams { Name = "Beams" });
        AddChild(new WetTrail { Name = "Trail" });
        if (Hero(this) is not { } hero) return;
        // Whoever falls has not left a step behind.
        hero.Respawned += Soles.Forget;
        Welcome(Door01, 0f);
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        if (Hero(this) is { } hero) hero.Respawned -= Soles.Forget;
        Soles.Clear();
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        _watch?.Invoke();
        Scorch((float)delta);
    }

    private float _burnt;

    /// <summary>Whoever touches glowing metal stands on cold stone again, a heart poorer.</summary>
    private void Scorch(float dt)
    {
        _burnt -= dt;
        if (_burnt > 0f || Hero(this) is not { } hero || hero.Current == Player.PlayerController.State.Dead) return;
        var feet = hero.GlobalPosition + Up(.05f);
        if (!Forge.Casting.Burns(feet)) return;
        _burnt = 1.5f;
        Overlay.Blink();
        Sfx.Play("metal_quench", feet, 0f, 1.5f);
        Callable.From(() => hero.FallBack(1)).CallDeferred();
    }

    private static float Step_ => 1f / Engine.PhysicsTicksPerSecond;

    // ---- small things that many rooms use --------------------------------------------------------------------
    private WetStone Wet(string name, Vector3 at, Color tint, int emblem = -1, float size = 2f) => _m.Put(new WetStone { Name = name, Tint = tint, Emblem = emblem, Size = size }, at);

    private Vein Line(WetStone stone, Color tint, params Vector3[] line) => _m.Put(new Vein { On = () => stone.Pressed, Tint = tint, Line = Array.ConvertAll(line, p => p + Up(.012f)) }, Vector3.Zero);

    private Feather Plume(string name, Vector3 at, float yaw, Action struck, float size = 1f, bool stays = false, bool down = false)
    {
        var plume = _m.Put(new Feather(down) { Name = name, Size = size, Stays = stays }, at, yaw);
        plume.Struck += struck;
        return plume;
    }

    /// <summary>A lamp of the deep: a shard of pale stone in a claw of iron.</summary>
    private void Glimmer(Vector3 at, Vector3 out_, Color? tint = null, float range = 10f, float energy = 1.6f)
    {
        // West of the hollow they burn like water, east of it like embers, and everywhere else like the light of an early morning.
        var col = tint ?? (at.Y < -12f || Abs(at.X) < 20.5f ? new Color("d3c8f0") : at.X < 0f ? new Color("a9e4e6") : new Color("ffcb92"));
        var hook = at + out_ * .42f;
        Paint.Block(at - Up(.5f) + out_ * .05f, V(.3f, .7f, .3f), Ore, rough: .01f);
        for (int i = 0; i < 3; i++) { float a = (i - 1) * .8f; var side = out_.Cross(Vector3.Up) * Sin(a) * .2f; Paint.Shaft(at - Up(.3f) + side, hook + side * .7f - Up(.05f), .035f, .03f, Mason.Iron, 5); }
        _m.Put(new MeshInstance3D { Mesh = _shard ??= Shard(), MaterialOverride = VaultKit.Pigment(col, 1.5f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, hook);
        VaultKit.Light(_m.Room, hook + out_ * .25f + Up(.25f), col, range, energy);
    }
    private static Mesh _shard;
    private static Mesh Shard()
    {
        var paint = new Painter(917);
        paint.Shaft(Up(-.24f), Up(.05f), .01f, .13f, Colors.White, 5);
        paint.Shaft(Up(.05f), Up(.46f), .13f, .01f, Colors.White, 5);
        return paint.Bake(House.Look);
    }

    private void Glimmers(params (Vector3 At, Vector3 Out)[] all) { foreach (var (at, out_) in all) Glimmer(at, out_); }

    /// <summary>Drops that hang from a ceiling, and what they have built below them.</summary>
    private void Stalactites(float x0, float x1, float z0, float z1, float y, int count, float longest)
    {
        for (int i = 0; i < count; i++)
        {
            var p = V(Paint.Range(x0, x1), y, Paint.Range(z0, z1));
            float d = longest * Paint.Range(.3f, 1f);
            Paint.Shaft(p, p - Up(d), .07f + d * .1f, 0f, Dusk * Paint.Range(.9f, 1.5f), 6);
        }
    }

    /// <summary>Roots as thick as an arm that have come through a wall.</summary>
    private void Tendril(float r, params Vector3[] p)
    {
        for (int i = 0; i + 1 < p.Length; i++)
            for (int k = 0; k < 4; k++)
            {
                Vector3 At(float t) => p[i].CubicInterpolate(p[i + 1], i > 0 ? p[i - 1] : p[i], i + 2 < p.Length ? p[i + 2] : p[i + 1], t);
                float s = (i + k / 4f) / (p.Length - 1f), u = (i + (k + 1) / 4f) / (p.Length - 1f);
                Paint.Shaft(At(k / 4f), At((k + 1) / 4f), r * (1f - .75f * s), r * (1f - .75f * u), Root * Paint.Range(.62f, .82f), 7);
            }
    }

    /// <summary>A cloth in the colour of one of the five, with his sign, torn at its foot.</summary>
    private void Pall(int i, Vector3 top, float yaw, float wide, float length)
    {
        var tint = i < 0 ? Dusk : Sign(i).SrgbToLinear() * .5f;
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), top);
        Paint.Shaft(V(-wide * .62f, 0, .1f), V(wide * .62f, 0, .1f), .045f, .045f, Mason.Iron, 6);
        // Two pins hold the rod to the wall behind it.
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(V(s * wide * .5f, 0, .1f), V(s * wide * .5f, 0, -.1f), .03f, .03f, Mason.Iron, 5);
        Vector3 P(float x, float t) => V(x * wide, -length * t - (t > .95f ? .34f * Abs(Sin(x * 17f)) : 0f), .12f + .05f * Sin(x * 7f + t * 4f));
        for (int k = 0; k < 8; k++)
        {
            float a = k / 8f, b = (k + 1) / 8f;
            for (int s = 0; s < 6; s++) { float x0 = -.5f + s / 6f, x1 = x0 + 1f / 6f; Paint.Quad(P(x0, a), P(x1, a), P(x1, b), P(x0, b), tint * (s is 0 or 5 ? .55f : s % 2 == 0 ? 1f : .92f), .1f * b); }
        }
        if (i >= 0)
        {
            Paint.At *= new Transform3D(new Basis(Vector3.Right, Pi / 2f), V(0, -length * .42f, .22f));
            TheSink.Badge(Paint, i, Vector3.Zero, wide * .3f, Bone);
        }
        Paint.At = Transform3D.Identity;
    }

    /// <summary>Two soles painted on the floor: from here one throws, and that way.</summary>
    private void Mark_(Vector3 at, Vector3 way, Color? tint = null)
    {
        way = way.Normalized();
        var side = way.Cross(Vector3.Up);
        var col = (tint ?? Sign(4)).SrgbToLinear();
        Vector3 P(float s, float w) => at + way * s + side * w + Up(.02f);
        Paint.Ring(at + Up(.012f), .62f, .08f, Bronze, 28);
        foreach (int s in new[] { -1, 1 }) Paint.Quad(P(-.24f, s * .2f - .09f), P(-.24f, s * .2f + .09f), P(.24f, s * .2f + .09f), P(.24f, s * .2f - .09f), col);
        Paint.Tri(P(.85f, -.2f), P(.85f, .2f), P(1.4f, 0), col);
    }

    private void Drips(Vector3 at, float r, int amount, float fall) => _m.Put(new CpuParticles3D
    {
        Amount = amount, Lifetime = Sqrt(2f * fall / 9f), Preprocess = 2f, EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = V(r, .05f, r), Direction = Vector3.Down, Spread = 0f, Gravity = Vector3.Down * 9f, InitialVelocityMax = .1f,
        Mesh = _drop ??= new SphereMesh { Radius = .018f, Height = .09f, RadialSegments = 5, Rings = 3, Material = new StandardMaterial3D { AlbedoColor = new Color(.6f, .8f, .95f), EmissionEnabled = true, Emission = new Color(.35f, .5f, .7f) } },
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 40f,
    }, at);
    private static SphereMesh _drop;

    private void Solve(string what, Gate gate = null)
    {
        Mark(what);
        gate?.Open();
        Music.Sting("solved");
    }
}

/// <summary>Two diamonds under the hearts for cold and hot, until the cage has gone down.</summary>
public partial class BeneathHud : VaultHud
{
    protected override int Sockets => 2;
    protected override void DrawEmblems(Vector2 origin)
    {
        if (!BeneathTheLand.Did("bath") || BeneathTheLand.Did("link") || BeneathTheLand.Over) return;
        Seeds = (BeneathTheLand.Did("cold") ? 1 : 0) + (BeneathTheLand.Did("hot") ? 1 : 0);
        base.DrawEmblems(origin);
    }
}
