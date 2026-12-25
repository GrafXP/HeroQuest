using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Foes;
using HeroQuest.Monastery;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Mill;

// 01 The last plug, 02 Boot rack, 03 Great race, 04 Strainer, 19 Eel ladder, 05 Two-storey wharf, 06 The boat upstairs.
public partial class DrownedMill
{
    // [texts]
    private const string BootWords = "Six pairs of boots, from large to very small. The largest pair is wet inside.";
    private const string MarkWords = "Two water marks on the wall, three metres apart. Beside the upper one somebody has painted a boat, and a tunnel behind it.";
    // [/texts]

    private static readonly Vector3 Door01 = new(0, 8.05f, -67f);

    /// <summary>The hole is full to the brim. Then the stair comes dry, from the top down.</summary>
    private void LastPlug()
    {
        _m.Open("LastPlug");
        _m.Shell(-6, 6, 0, 14, -70, -46, Lime, new Hole[] { new('N', 0, 3, 8, 4), new('S', 0, 3, 0, 4) });
        _m.Ledge(-6, 6, -70, -62, 0, 8, sides: "S");
        _m.Frame(V(0, 8, -70), 0, sign: Amber);
        _m.Frame(V(0, 0, -46), Pi);
        _m.Box(-2, 2, 7, 8, -72.5f, -70.5f, Surface.Flags, Flag, "Floors", "T");
        _m.Put(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(4.4f, 4.6f), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, .95f, .8f) * 1.3f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V(0, 10.1f, -72.2f));
        _m.Put(new Portal { Name = "WayOut", Scene = Outside, Arrival = "MillStair", Size = V(3, 4, 1) }, V(0, 8, -71.3f));
        _m.Put(new ArrivalPoint { Name = "Entrance" }, Door01, Pi);
        _m.Stair(V(0, 0, -48), V(0, 8, -62), 3.4f);
        foreach (int s in new[] { -1, 1 }) _m.Rail(V(s * 1.9f, 8, -62.1f), V(s * 5.8f, 8, -62.1f));
        var well = Bay("Well", -6, 6, -62, -46, 0, Did("stair") ? 0 : 7.5f, speed: 1.15f);
        if (!Did("stair"))
        {
            float wait = 2.2f;
            _watch += () =>
            {
                if (wait <= 0f || (wait -= 1f / Engine.PhysicsTicksPerSecond) > 0f) return;
                well.Go(0f);
                Sfx.Play("water_fall", V(0, 6, -56), 3f);
                Overlay.Whisper("Somewhere below a drain wheel has begun to turn. The water leaves the stair, step by step.");
            };
            well.Settled += () => Mark("stair");
        }
        // The wheel that drinks it, behind bars in the wall.
        var drain = _m.Put(new MillWheel { Name = "DrainWheel", R = 1.5f, Wide = 1f, Firm = true, Want = Did("stair") ? 0f : .4f }, V(-5.1f, 1.6f, -50f), Pi / 2f);
        well.Settled += () => drain.Want = 0f;
        for (int i = 0; i < 9; i++) Silt(V(Paint.Range(-5.6f, 5.6f), 0, Paint.Range(-61.4f, -47f)), Paint.Range(.4f, 1f));
        _m.Sconce(V(-6, 11, -65), Vector3.Right, 8f, 1.4f);
        _m.Sconce(V(6, 11, -65), Vector3.Left, 8f, 1.4f);
        _m.Sconce(V(6, 3.4f, -48.4f), Vector3.Left, 7f, 1.3f);
        Pennant(V(-5.95f, 12.6f, -57), Pi / 2f, 1.5f, 5f, Amber);
        Pennant(V(5.95f, 12.6f, -57), -Pi / 2f, 1.5f, 5f, Pond);
        Barrel(V(4.9f, 8, -68.8f));
        Coil(V(-4.6f, 8, -68.6f), .6f);
        Jug(V(4.9f, 8, -63.4f));
        _m.Close();
    }

    /// <summary>A stream lies between two banks. Struck on its vane it runs the other way, and into the wheel that lifts the door.</summary>
    private void BootRack()
    {
        _m.Open("BootRack");
        _m.Shell(-10, 10, -4, 8, -45, -23, Lime, new Hole[] { new('N', 0, 3, 0, 4), new('S', 0, 3, 0, 4) }, level: 0);
        _m.Ledge(-10, 10, -45, -39, -4, 0, sides: "S");
        _m.Ledge(-10, 10, -29, -23, -4, 0, sides: "N");
        _m.Frame(V(0, 0, -45), 0);
        _m.Frame(V(0, 0, -23), Pi, sign: Amber);
        var stream = Bay("Stream", -10, 10, -39, -29, -4, -.55f, V(Did("stream") ? -1.5f : 1.3f, 0, 0));
        var door = Door("RaceDoor", V(0, 0, -22.5f), false, Did("stream"));
        var wheel = _m.Put(new MillWheel { Name = "DoorWheel", R = 1.9f, Wide = 1.1f, Firm = true, Want = Did("stream") ? .22f : 0f }, V(5.2f, .5f, -29.8f));
        _m.Line(Mason.Iron, .05f, 0f, V(5.2f, .5f, -29.1f), V(5.2f, 5.6f, -28.6f), V(5.2f, 5.6f, -23.2f), V(1.2f, 5.6f, -23.2f), V(1.2f, 4.3f, -23.1f));
        Paddle("StreamVane", V(-9.1f, 2.5f, -31.4f), 1.05f, () =>
        {
            stream.Flow = V(-1.5f, 0, 0);
            wheel.Want = .22f;
            Mark("stream");
            Sfx.Play("water_rise", V(0, 0, -34), 0f);
            var lift = CreateTween();
            lift.TweenInterval(1.6f);
            lift.TweenCallback(Callable.From(() => { door.Open(); Music.Sting("solved"); }));
        }, stays: true, turned: Did("stream"));
        Paint.Beam(V(-10, 2.5f, -31.4f), V(-9.2f, 2.5f, -31.4f), .16f, .16f, Mason.Iron);
        // Grates where the water comes in and leaves.
        Bars(V(-9.8f, -4, -34), 9.4f, 3.7f, true);
        Bars(V(9.8f, -4, -34), 9.4f, 3.7f, true);
        // White paint shows where one gets out.
        foreach (float z in new[] { -39.05f, -28.95f }) for (int i = 0; i < 3; i++) Paint.Block(V(-6f + i * 6f, -.5f, z), V(1.3f, .46f, .1f), Cream, rough: .01f);

        // The boots, and one that has gone for a swim.
        Paint.Block(V(-4.6f, .5f, -44.5f), V(6f, .12f, .7f), Mason.Oak, rough: .006f);
        Paint.Block(V(-4.6f, 0, -44.5f), V(6f, .1f, .7f), Mason.Oak, rough: .006f);
        foreach (float x in new[] { -7.4f, -1.8f }) Paint.Block(V(x, 0, -44.5f), V(.14f, .62f, .7f), Tar_, rough: .004f);
        for (int i = 0; i < 6; i++)
            foreach (int s in new[] { -1, 1 })
            {
                float k = 1.15f - .13f * i;
                var at = V(-7f + i * .95f + s * .16f * k, .62f, -44.45f);
                Paint.Block(at, V(.17f, .12f, .4f) * k, Tar_ * 1.3f, rough: .012f);
                Paint.Shaft(at + V(0, .08f, -.1f * k), at + V(0, .46f * k, -.1f * k), .1f * k, .115f * k, i == 0 ? Paint("4d5a4a") : Mason.Oak * .8f, 9);
            }
        _m.Solid(V(-4.6f, 0, -44.5f), V(6f, .62f, .7f));
        _m.Put(new Sight { Name = "BootSight", Words = BootWords, Near = 2f }, V(-4.6f, .4f, -43.8f));
        var boot = _m.Put(new MeshInstance3D { Name = "Boot", Mesh = _m.Loose(() => { Paint.Block(V(0, -.05f, 0), V(.2f, .14f, .46f), Tar_ * 1.4f, rough: .01f); Paint.Shaft(V(0, .05f, -.12f), V(.05f, .5f, -.16f), .12f, .13f, Paint("4d5a4a"), 9); }) }, V(-3, -.5f, -34));
        float drift = 0f;
        _watch += () =>
        {
            // It turns in the eddies between the two grates.
            float dt = 1f / Engine.PhysicsTicksPerSecond;
            drift += dt * (Did("stream") ? -.9f : .8f);
            boot.Position = V(7.6f * Sin(drift * .35f), stream.Level + .04f * Sin(drift * 3f), -34f + 3f * Sin(drift * .52f));
            boot.Rotation = new Vector3(.2f * Sin(drift * 2f), drift * .7f, .3f + .1f * Sin(drift * 2.7f));
        };
        _m.Put(new ArrowRack { Fills = 30 }, V(6.6f, 0, -25.2f));
        _m.Put(new Tablet { Name = "VaneWord", Text = "A vane shows its blue side or its amber side. Strike it, and the water runs the other way." }, V(-3.4f, 0, -24.6f), Pi - .3f);
        foreach (var (at, out_) in new[] { (V(-10, 3.4f, -42), Vector3.Right), (V(10, 3.4f, -42), Vector3.Left), (V(10, 3.4f, -26), Vector3.Left), (V(-10, 3.4f, -26), Vector3.Right) }) _m.Sconce(at, out_, 8f, 1.4f);
        _m.Window(V(9.98f, 2.6f, -34), -Pi / 2f, 1.8f, 3.6f);
        _m.Shine(V(9, 6.6f, -34), V(-3, -1, -33), 36f, 5f, new Color(1f, .9f, .7f), 2f);
        for (int i = 0; i < 5; i++) Paint.Beam(V(-10, 7.7f, -43f + i * 4.6f), V(10, 7.7f, -43f + i * 4.6f), .34f, .5f, Tar_);
        Jug(V(9, 0, -44));
        Jug(V(-9, 0, -24.2f));
        Rest("StreamRest", V(2, 0, -26), Pi, V(8, 3, 4));
        _m.Close();
    }

    // ---- the middle of the house ------------------------------------------------------------------------------
    /// <summary>A long race with the great wheel in it. The bridge to the south hangs on a tarred line.</summary>
    private void GreatRace()
    {
        const float bed = -6f;
        _m.Open("GreatRace");
        _m.Shell(-30, 30, bed, 13, -22, 4, Lime, new Hole[] { new('N', 0, 3, 0, 4), new('W', -18, 3, 0, 4), new('E', -18, 3, 0, 4), new('S', -4, 3, Quay, 4) }, level: 0);
        _m.Ledge(-30, 30, -22, -14, bed, 0, sides: "S");
        _m.Ledge(-30, 30, -6, 4, bed, Quay, rim: false, sides: "N");
        _m.Frame(V(0, 0, -22), 0);
        _m.Frame(V(-30, 0, -18), Pi / 2f, sign: Pond);
        _m.Frame(V(30, 0, -18), -Pi / 2f);
        _m.Frame(V(-4, Quay, 4), Pi, sign: Amber);
        Bay("Race", -30, 30, -14, -6, bed, -1.7f, V(3.1f, 0, 0));
        foreach (float x in new[] { -24f, -10f, 6f, 26.4f }) _m.Holds(V(x, -3.2f, -14), Vector3.Back, 1.8f, 3.2f);
        foreach (float x in new[] { -29.8f, 29.8f }) Bars(V(x, bed, -10), 7.6f, 4.1f, true);
        // The wheel. Bars keep everybody out of its paddles.
        _m.Put(new MillWheel { Name = "GreatWheel", R = 6.4f, Wide = 5.4f, Want = .055f }, V(15, 3.2f, -10));
        var guard = _m.Put(new StaticBody3D { Name = "WheelGuard", CollisionLayer = Combat.Layers.Grille, CollisionMask = 0 }, V(15, 0, -10));
        guard.AddToGroup("noclimb");
        VaultKit.Box(guard, V(14, 16f, 6.6f), Up(2f));
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Block(V(15, bed, -10 + s * 3.6f), V(1.8f, 10.2f, .6f), Mason.Grey * .8f, taper: .2f, rough: .02f);
            for (int i = 0; i <= 12; i++) Paint.Shaft(V(8.4f + i * 1.1f, bed, -10 + s * 3.3f), V(8.4f + i * 1.1f, 0, -10 + s * 3.3f), .05f, .05f, Mason.Iron, 5);
            Paint.Beam(V(8.2f, -.05f, -10 + s * 3.3f), V(21.8f, -.05f, -10 + s * 3.3f), .14f, .14f, Mason.Iron);
        }

        // The bridge in the south, up in the air until an axe has been here.
        const float run = 8.3f;
        var planks = _m.Loose(() =>
        {
            for (int i = 0; i < 17; i++) { float x = (i + .5f) * run / 17f; Paint.Block(V(x, Quay * x / run - .15f, 0), V(run / 17f - .02f, .15f, 2.5f), Mason.Oak * Paint.Range(.84f, 1.1f), rough: .006f); }
            foreach (int s in new[] { -1, 1 })
            {
                Paint.Beam(V(0, -.24f, s * 1.1f), V(run, Quay - .24f, s * 1.1f), .22f, .3f, Tar_);
                Paint.Beam(V(run - .6f, Quay - .1f, s * 1.24f), V(run, Quay + .02f, s * 1.24f), .1f, .3f, Mason.Iron);
            }
        });
        var hull = new List<Vector3>();
        foreach (int s in new[] { -1, 1 }) hull.AddRange(new[] { V(0, 0, s * 1.25f), V(run, Quay, s * 1.25f), V(0, -.35f, s * 1.25f), V(run, Quay - .4f, s * 1.25f) });
        var bridge = _m.Put(new WeightBridge { Name = "RaceBridge", Model = planks, Hull = hull.ToArray(), Raised = 1f, Long = run, Wide = 2.5f, Climb = Quay, StartDown = Did("race") }, V(-4, 0, -14.1f), -Pi / 2f);
        Line("RaceLine", V(-7.2f, 0, -15.6f), Pi, "race", () => { bridge.Set(true); Music.Sting("solved"); }, high: 12.6f);
        _m.Line(Paint("8a6a42"), .07f, .3f, V(-7.2f, 12.6f, -15.6f), V(-4, 12.8f, -11), V(-4, 8.6f, -10.4f));
        // The gate of the winch opens from its own side.
        Door("WinchGate", V(30.5f, 0, -18), true, Did("runners"));

        foreach (float x in new[] { -22f, -8f, 8f, 22f })
        {
            _m.Sconce(V(x, 3.6f, -22), Vector3.Back, 9f, 1.5f);
            _m.Sconce(V(x, 4.6f, 4), Vector3.Forward, 9f, 1.4f);
            Paint.Beam(V(x + 3f, 12.6f, -22), V(x + 3f, 12.6f, 4), .5f, .7f, Tar_);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(V(x + 3f, 9.4f, s < 0 ? -22 : 4), V(x + 3f, 12.3f, s < 0 ? -18.4f : .4f), .34f, .4f, Tar_);
        }
        foreach (float x in new[] { -26f, -14f, 10f, 26f }) _m.Window(V(x, 5.4f, 3.98f), Pi, 1.8f, 4.6f);
        _m.Shine(V(-14, 11, 3), V(-10, -3, -12), 34f, 6f, new Color(1f, .9f, .7f), 2.2f);
        _m.Shine(V(10, 11, 3), V(14, -2, -12), 34f, 6f, new Color(1f, .9f, .7f), 2.2f);
        Pennant(V(-15, 11, -21.95f), 0, 2f, 7f, Amber);
        Pennant(V(15, 11, -21.95f), 0, 2f, 7f, Pond);
        foreach (var (x, z, k) in new[] { (-28.8f, -21f, 1f), (-27.8f, -21.2f, .85f), (28.8f, -21f, 1f), (12f, -21.2f, .9f) }) Barrel(V(x, 0, z), k);
        foreach (var (x, z) in new[] { (4.6f, -21f), (5.4f, -21.2f), (-12.6f, -21.1f) }) Sack(V(x, 0, z));
        Coil(V(20, 0, -20.6f), .7f);
        Jug(V(-20, 0, -21.2f));
        Jug(V(24, 0, -21.2f), true);
        Jug(V(-9, Quay, 3));
        Rest("RaceRest", V(1.4f, 0, -19), Pi, V(7, 3, 5));
        _m.Close();
    }

    /// <summary>Two Spouters behind a dry screen. Shut they can be lifted, and thrown at each other.</summary>
    private void Strainer()
    {
        _m.Open("Strainer");
        _m.Shell(-60, -44, 0, 9, -44, -27, Lime, new Hole[] { new('S', -50, 3, 0, 4), new('W', -32, 3, 0, 4) });
        _m.Frame(V(-50, 0, -27), Pi);
        _m.Frame(V(-60, 0, -32), Pi / 2f, sign: Pond);
        // They wake when somebody comes in, not when somebody walks past outside.
        var room = _m.Room;
        bool woken = Did("ferry");
        VaultKit.Trigger(room, new BoxShape3D { Size = V(15, 4, 15) }, V(-52, 2, -36)).BodyEntered += _ =>
        {
            if (woken) return;
            woken = true;
            Callable.From(() => { foreach (var (x, z) in new[] { (-57f, -40f), (-46.6f, -41f) }) Foe.Put(room, "spouter", V(x, .05f, z), Pi); }).CallDeferred();
        };
        // The screen: iron teeth over the mouth of a tunnel, and behind it the bow of a ferry.
        Paint.Block(V(-52, 0, -43.4f), V(8.4f, 4.4f, .5f), Night * .4f, rough: 0f);
        foreach (float x in new[] { -56.4f, -47.6f }) Paint.Block(V(x, 0, -43.2f), V(.7f, 4.9f, 1f), Dressed * .8f, rough: .02f);
        Paint.Block(V(-52, 4.4f, -43.2f), V(9.4f, .7f, 1f), Dressed * .85f, rough: .02f);
        var teeth = _m.Put(new MeshInstance3D { Name = "Screen", Mesh = _m.Loose(() =>
        {
            for (int i = 0; i < 15; i++) Paint.Shaft(V(-3.9f + i * .557f, 0, 0), V(-3.9f + i * .557f, 4.3f, 0), .07f, .07f, Mason.Iron, 6);
            foreach (float y in new[] { .3f, 2.1f, 4f }) Paint.Beam(V(-4f, y, 0), V(4f, y, 0), .16f, .14f, Mason.Iron);
        }) }, V(-52, Did("ferry") ? 3.9f : 0, -42.9f));
        _m.Solid(V(-52, 0, -43.2f), V(9.4f, 5f, 1f));
        if (!Did("ferry")) for (int i = 0; i < 12; i++) Paint.Boulder(V(Paint.Range(-55.4f, -48.6f), .1f, Paint.Range(-42.6f, -41.4f)), Paint.Range(.16f, .4f), i % 3 == 0 ? Moss_ : Mason.Oak * .7f, .5f, .2f, 2, 6);
        var crank = Crank("ScreenCrank", V(-46.8f, 0, -39.6f), Lang.Key("Lift the screen"), () =>
        {
            Mark("ferry");
            Sfx.Play("gate_open", teeth.GlobalPosition + Up(2f));
            CreateTween().TweenProperty(teeth, "position:y", 3.9f, 1.8f).SetTrans(Tween.TransitionType.Cubic);
            _ferry.Arrive();
            Music.Sting("solved");
            Overlay.Whisper("Something flat and heavy scrapes along the tunnel. In the lock next door a chain begins to rattle.");
        });
        crank.When = () => !Did("ferry");
        foreach (var (at, out_) in new[] { (V(-60, 3.4f, -38), Vector3.Right), (V(-44, 3.4f, -33), Vector3.Left), (V(-56, 3.4f, -27), Vector3.Forward) }) _m.Sconce(at, out_, 8f, 1.4f);
        for (int i = 0; i < 4; i++) Paint.Beam(V(-60, 8.7f, -42f + i * 4.4f), V(-44, 8.7f, -42f + i * 4.4f), .34f, .5f, Tar_);
        Silt(V(-58.6f, 0, -28.6f), 1f);
        Silt(V(-45f, 0, -28.4f), .8f);
        Load("StrainerStone", V(-45.4f, 0, -36f));
        Jug(V(-58.9f, 0, -35.4f), true);
        Jug(V(-45, 0, -30.4f));
        _m.Close();
    }

    private void Load(string name, Vector3 at) => _m.Put(new Weights.Cargo { Name = name, Kind = Weights.Load.Stone }, at + Up(.02f));

    /// <summary>The stream is too strong for every swimmer. Turned around it carries one to the creel.</summary>
    private void EelLadder()
    {
        _m.Open("EelLadder");
        _m.Shell(-82, -61, -4, 7, -44, -27, Lime, new Hole[] { new('E', -32, 3, 0, 4) }, level: 0);
        _m.Ledge(-66, -61, -44, -27, -4, 0, sides: "W");
        _m.Ledge(-82, -78, -44, -27, -4, 1.7f, sides: "E");
        _m.Frame(V(-61, 0, -32), -Pi / 2f);
        var stream = Bay("EelStream", -78, -66, -44, -27, -4, -.55f, V(3.3f, 0, 0));
        _m.Holds(V(-78, -2f, -35.5f), Vector3.Right, 2.2f, 3.7f);
        Paddle("EelVane", V(-68.6f, 3f, -43.4f), .3f, () => { stream.Flow = V(stream.Flow.X > 0f ? -1.6f : 3.3f, 0, 0); Sfx.Play("water_rise", V(-72, 0, -36), -2f); }, size: .9f);
        Paint.Beam(V(-68.6f, 3f, -44), V(-68.6f, 3f, -43.5f), .14f, .14f, Mason.Iron);
        var box = _m.Put(new Coffer { Name = "EelCoffer", Id = "coffer_mill_eel", Holds = new[] { "fish:3" } }, V(-80.6f, 1.7f, -31f), Pi / 2f);
        _watch += () => { if (box.Open && !Did("eel")) Mark("eel"); };
        // Creels and eel traps, woven.
        foreach (var (x, y, z) in new[] { (-80.8f, 1.7f, -41f), (-80.2f, 1.7f, -39.4f), (-62.4f, 0f, -42f) })
        {
            _m.Solid(V(x, y, z), .5f, 1.06f);
            for (int i = 0; i < 9; i++) { float r = .42f + .1f * Sin(Pi * i / 8f); Paint.Shaft(V(x, y + i * .12f, z), V(x, y + i * .12f + .1f, z), r, r, Mason.Straw * (i % 2 == 0 ? .8f : .62f), 12); }
        }
        _m.Sconce(V(-61, 3.2f, -40), Vector3.Left, 8f, 1.3f);
        _m.Sconce(V(-82, 4.6f, -36), Vector3.Right, 8f, 1.3f);
        _m.Window(V(-72, 2.4f, -27.02f), Pi, 1.8f, 3f);
        _m.Shine(V(-72, 5.8f, -28), V(-73, -1, -37), 36f, 5f, new Color(1f, .9f, .7f), 2f);
        Jug(V(-62, 0, -28.2f));
        _m.Close();
    }

    // ---- the lock -----------------------------------------------------------------------------------------------
    private LockFerry _ferry;

    /// <summary>
    /// Two berths in one lock. The ferry has to go east while the water is low, and to rise there: over the western
    /// berth lies a beam. Its deck is then the bridge to the southern quay.
    /// </summary>
    private void Wharf()
    {
        const float bed = -9f, low = -4f, high = -1f;
        _m.Open("Wharf");
        _m.Shell(-66, -31, bed, 15, -26, 4, Lime, new Hole[] { new('E', -18, 3, 0, 4), new('N', -50, 3, 0, 4), new('W', -1, 3, Quay, 4), new('S', -46, 3, Loft, 4) }, level: 0);
        _m.Ledge(-66, -31, -26, -16, bed, 0, sides: "S");
        _m.Ledge(-44, -31, -8, 4, bed, Quay, rim: false, sides: "NW");
        _m.Ledge(-66, -60, -7.6f, 4, bed, Quay, sides: "E");
        _m.Frame(V(-31, 0, -18), -Pi / 2f);
        _m.Frame(V(-50, 0, -26), 0, sign: Pond);
        _m.Frame(V(-66, Quay, -1), Pi / 2f, sign: Amber);
        _m.Frame(V(-46, Loft, 4), Pi);
        var bay = Bay("Lock", -66, -31, -16, -8, bed, low, speed: .75f);
        foreach (float x in new[] { -52f, -40.4f, -33f }) _m.Holds(V(x, -5.4f, -16), Vector3.Back, 1.8f, 5.4f);
        _ferry = _m.Put(new LockFerry { Name = "Ferry", Lock = bay, West = -60.5f, East = -36f, Middle = -12f, Low = low, High = high, Lid = -1.7f, Here = Did("ferry"), AtEast = Did("clutch"), Flooded = true }, Vector3.Zero);
        // The beam over the western berth is a part of the wall between the lock and the shaft of the wheel.
        _m.Box(-64f, -57f, -1.05f, 6.4f, -16, -8, Surface.Stone, Dressed * .8f, "Walls", "NSEWB");
        _m.Box(-64f, -57f, 6.4f, 15, -16, -8, Surface.Plaster, Lime, "Walls", "NSEW");
        for (int i = 0; i < 5; i++) Paint.Block(V(-57f, -1.02f, -15.2f + i * 1.6f), V(.3f, .5f, .9f), Mason.Red, rough: .01f);
        // The gate between the berths. At low water the hull fits under it.
        _m.Box(-48.4f, -47.6f, -1.15f, 1.6f, -16, -8, Surface.PlanksZ, Mason.Oak * .8f, "Walls", "EWTB");
        foreach (float z in new[] { -15.6f, -8.4f }) Paint.Block(V(-48, bed, z), V(1.1f, 16f, .8f), Dressed * .8f, rough: .02f);
        _m.Box(-66, -44.4f, bed, 2.6f, -8.4f, -7.6f, Surface.Stone, Dressed * .7f, "Walls", "NSET");
        _m.Box(-66, -44.4f, 7.4f, 15, -8.4f, -7.6f, Surface.Plaster, Lime, "Walls", "NSEB");
        foreach (float x in new[] { -66f, -45.2f }) _m.Box(x, x + .8f, 2.6f, 7.4f, -8.4f, -7.6f, Surface.Stone, Dressed * .7f, "Walls", "NSEW");
        Bars(V(-55.2f, 2.6f, -8), 20f, 4.8f, false);

        // Three vanes over the middle of the lock, each with its sign above it. Both quays can strike them.
        Paint.Beam(V(-57, 6.2f, -12), V(-31, 6.2f, -12), .3f, .36f, Tar_);
        void Sign(float x, int what)
        {
            Paint.Beam(V(x, 6.1f, -12), V(x, 4.8f, -12), .1f, .1f, Mason.Iron);
            foreach (int s in new[] { -1, 1 })
            {
                Paint.At = new Transform3D(new Basis(Vector3.Up, s > 0 ? 0f : Pi), V(x, 6.75f, -12));
                Paint.Block(V(0, -.5f, .1f), V(1.7f, 1f, .08f), Tar_, rough: 0f);
                var col = what == 2 ? Cream : what == 0 ? Pond * 1.5f : Amber;
                if (what == 2) { Paint.Quad(V(-.5f, -.06f, .16f), V(.5f, -.06f, .16f), V(.5f, .06f, .16f), V(-.5f, .06f, .16f), col); foreach (int e in new[] { -1, 1 }) Paint.Tri(V(e * .42f, .24f, .16f), V(e * .74f, 0, .16f), V(e * .42f, -.24f, .16f), col); }
                else
                {
                    float d = what == 0 ? 1f : -1f;
                    Paint.Quad(V(-.08f, -.2f * d, .16f), V(.08f, -.2f * d, .16f), V(.08f, .12f * d, .16f), V(-.08f, .12f * d, .16f), col);
                    Paint.Tri(V(-.3f, .08f * d, .16f), V(.3f, .08f * d, .16f), V(0, .42f * d, .16f), col);
                    for (int i = 0; i < 4; i++) Paint.Tri(V(-.72f + i * .36f, -.38f, .16f), V(-.36f + i * .36f, -.38f, .16f), V(-.5f + i * .36f, -.22f, .16f), col);
                }
                Paint.At = Transform3D.Identity;
            }
        }
        Sign(-54, 0); Sign(-48, 2); Sign(-42, 1);
        Paddle("FillVane", V(-54, 4, -12), 0, () => _ferry.Fill(true), springs: true);
        Paddle("HaulVane", V(-48, 4, -12), 0, () => _ferry.Haul(), springs: true);
        Paddle("DrainVane", V(-42, 4, -12), 0, () => _ferry.Fill(false), springs: true);
        // Water marks, and what they are for.
        foreach (var (y, col) in new[] { (low, Cream * .7f), (high, Cream) }) Paint.Beam(V(-31.1f, y, -15.8f), V(-31.1f, y, -8.2f), .06f, .12f, col);
        Paint.Tri(V(-31.12f, high + .3f, -13.4f), V(-31.12f, high + .3f, -10.6f), V(-31.12f, high - .3f, -12f), Mason.Oak * 1.3f);
        Paint.Tri(V(-31.12f, high + .4f, -11.9f), V(-31.12f, high + 1.5f, -11.9f), V(-31.12f, high + .5f, -10.9f), Cream);
        _m.Put(new Sight { Name = "MarkSight", Words = MarkWords, Near = 2.2f }, V(-32.4f, .3f, -17.4f));

        // 06: from the quay up to the loft, and down again to the clutch.
        _m.Stair(V(-32.4f, Quay, 2.6f), V(-44, Loft, 2.6f), 2.7f, open: true, wood: true);
        _m.Gallery(-48, -44, -7.5f, 4, Loft, Surface.PlanksX, "NEW");
        foreach (float z in new[] { -6.6f, 1f }) _m.Pillar(-44.4f, z, Quay, Loft - .5f, .4f);
        _m.Rail(V(-44.1f, Loft, -7.3f), V(-44.1f, Loft, 1f));
        Deep(V(-52, bed + 1.4f, -1.8f), V(15.6f, 2, 11.4f));
        Pool_(-60, -44.4f, -7.6f, 4, bed + .8f);
        // The wheel below the axe stands behind the wall. Its axle can be seen turning.
        var wheel = _m.Put(new MillWheel { Name = "ClutchWheel", R = 3.4f, Wide = 1.6f, Want = 0f }, V(-55, Quay + 1.4f, 2.6f));
        var door = Door("CoatDoor", V(-66.5f, Quay, -1), true, Did("clutch"));
        var clutch = Crank("ClutchCrank", V(-63.6f, Quay, -4.6f), Lang.Key("Throw the clutch"), () =>
        {
            Mark("clutch");
            wheel.Want = .08f;
            Sfx.Play("hour_turn", wheel.GlobalPosition);
            door.Open();
            Music.Sting("solved");
        });
        clutch.When = () => !Did("clutch");

        _m.Put(new ArrowRack { Fills = 30 }, V(-34, 0, -24.6f));
        _m.Put(new ArrowRack { Fills = 30 }, V(-32.4f, Quay, -4.6f));
        foreach (var (at, out_) in new[] { (V(-38, 3.6f, -26), Vector3.Back), (V(-62, 3.6f, -26), Vector3.Back), (V(-31, 4.6f, -4), Vector3.Left), (V(-38, Loft + 3f, 4), Vector3.Forward), (V(-63, Quay + 3.4f, 4), Vector3.Forward), (V(-66, Quay + 3.4f, -5.6f), Vector3.Right), (V(-44.3f, 1f, -8.4f), Vector3.Forward) }) _m.Sconce(at, out_, 9f, 1.5f);
        _m.Window(V(-36.4f, 7, -25.98f), 0, 1.8f, 5f);
        _m.Window(V(-44, 7, -25.98f), 0, 1.8f, 5f);
        _m.Shine(V(-40, 12.4f, -25), V(-42, -4, -11), 36f, 7f, new Color(1f, .9f, .7f), 2.2f);
        for (int i = 0; i < 6; i++) Paint.Beam(V(-63.5f + i * 6f, 14.6f, -26), V(-63.5f + i * 6f, 14.6f, 4), .44f, .6f, Tar_);
        Pennant(V(-57, 12.6f, -25.95f), 0, 2f, 7f, Pond);
        foreach (var (x, z, k) in new[] { (-64.6f, -25f, 1f), (-63.6f, -25.2f, .85f), (-32.2f, -22f, 1f) }) Barrel(V(x, 0, z), k);
        Coil(V(-58, 0, -24.4f), .7f);
        Jug(V(-64.8f, 0, -22.6f), true);
        Jug(V(-32, Quay, -7f));
        Rest("WharfRest", V(-34.4f, 0, -19), Pi / 2f, V(5, 3, 6));
        Rest("QuayRest", V(-36, Quay, -4), 0, V(6, 3, 6));
        _m.Close();
    }

    private void Pool_(float x0, float x1, float z0, float z1, float y) => Bay("Sump", x0, x1, z0, z1, y - .8f, y);
}
