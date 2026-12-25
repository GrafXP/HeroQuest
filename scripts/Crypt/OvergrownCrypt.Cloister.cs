using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Foes;
using HeroQuest.Lighthouse;
using HeroQuest.Monastery;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Crypt;

// 01 Cut ends, 02 Taper room, 03 Trunk well, 19 Night garden, 04 Nest aisle, 05 and 06 Pallbearers and the borrowed shadow, and the stair to 07.
public partial class OvergrownCrypt
{
    // [texts]
    private const string StumpWords = "On this side the roots of the door are dry. They have been dead for as long as anybody held them.";
    private const string BacksWords = "Five guards, and one only ever sees their backs. All of them look down into the trunk.";
    private const string BedWords = "Night bulbs, planted in a row. Somebody came here to sleep without being found.";
    // [/texts]

    /// <summary>Below the round room of the island. A lamp swings over the stair, and what it lights makes way.</summary>
    private void CutEnds()
    {
        _m.Open("CutEnds");
        _m.Shell(-3.5f, 3.5f, Low, 10, -66, -40, Lime, new Hole[] { new('N', 0, 3, 5, 4), new('S', 0, 3, Low, 4) });
        _m.Ledge(-3.5f, 3.5f, -66, -60, Low, 5, sides: "S");
        _m.Frame(V(0, 5, -66), 0, sign: Robe);
        _m.Box(-2, 2, 4, 5, -68.5f, -66.5f, Surface.Flags, Flag, "Floors", "T");
        _m.Put(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(4.4f, 4.6f), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(.86f, .78f, .6f) * .6f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V(0, 7.2f, -68.4f));
        _m.Put(new Portal { Name = "WayOut", Scene = Outside, Arrival = "CryptStair", Size = V(3, 4, 1) }, V(0, 5, -67.3f));
        _m.Put(new ArrivalPoint { Name = "Entrance" }, Door01, Pi);
        _m.Stair(V(0, Low, -47), V(0, 5, -60), 7f, tint: Dressed * .8f);
        // What has been cut on the other side hangs dead from the frame, and lies on the steps.
        for (int i = 0; i < 9; i++)
        {
            float a = Pi * (i + .5f) / 9f;
            var p = V(Cos(a) * 1.9f, 5f + Sin(a) * 4f, -65.6f);
            Root(Old * 1.1f, .17f, .05f, p, p + V(-Cos(a) * .3f, -.5f, .5f), p + V(Cos(a) * .2f, -1.2f - .16f * (i % 4), .8f));
        }
        foreach (var (x, y, z, k) in new[] { (-2.6f, 5f, -62.4f, 1f), (2.5f, 2.6f, -55f, -1f), (-2.8f, 1f, -52f, 1f) }) Root(Old, .2f, .07f, V(x, y + .1f, z), V(x + .5f * k, y + .24f, z + .5f), V(x + 1.1f * k, y + .1f, z + .3f));
        _m.Put(new Sight { Name = "StumpSight", Words = StumpWords, Near = 1.8f }, V(-2.2f, 5.3f, -63.6f));

        // A wall with an arch at the foot of the stair.
        foreach (int s in new[] { -1, 1 }) _m.Box(s < 0 ? -3.5f : 1.5f, s < 0 ? -1.5f : 3.5f, Low, 10, -44, -43, Surface.Stone, Rough, "Walls", "NSEW");
        _m.Box(-1.5f, 1.5f, Low + 4, 10, -44, -43, Surface.Stone, Rough, "Walls", "NSB");
        _m.Frame(V(0, Low, -44), Pi);
        var lamp = _m.Put(new SwingLamp { Name = "SwingLamp" }, V(0, 7.3f, -47.6f));
        Curtain("Sucker", V(0, Low, -43.6f), 0, V(0, 2.2f, -.5f), Vector3.Forward, true, () => lamp.Flame.DistanceTo(V(0, Low + 2.2f, -44.1f)) < 3.1f);
        Lamps((V(-3.5f, 8f, -62.6f), Vector3.Right), (V(3.5f, .8f, -41.4f), Vector3.Left));
        for (int i = 0; i < 6; i++) Niche(V(i % 2 == 0 ? -3.46f : 3.46f, 6.4f - (i / 2) * 2.2f, -58.4f + (i / 2) * 4.2f), i % 2 == 0 ? Pi / 2f : -Pi / 2f, i % 3);
        Ribs(-3.5f, 3.5f, -66, -40, 10, 7, true);
        Rest("StairRest", V(0, 5, -63.4f), Pi);
        _m.Close();
    }

    /// <summary>A bud like an open hand. Whoever has no torch swings the taper on the wall to the brazier.</summary>
    private void TaperRoom()
    {
        _m.Open("TaperRoom");
        _m.Shell(-8, 8, Low, 6, -39, -30, Lime, new Hole[] { new('N', 0, 3, Low, 4), new('S', 0, 3, Low, 4) });
        _m.Frame(V(0, Low, -39), 0);
        _m.Frame(V(0, Low, -30), Pi, sign: Robe);
        Curtain("TaperCurtain", V(0, Low, -30.35f), 0, V(0, 2.2f, -.6f), Vector3.Forward, true);
        var brazier = _m.Put(new VaultProp { Name = "TaperBrazier", Prop = "Brazier", Cold = !Did("taper") }, V(2.7f, Low, -32.8f));
        brazier.Lit += () => { Mark("taper"); Overlay.Whisper("The bud is shaped like an open hand. Close to a fire the roots draw back, and they stay away as long as it burns."); };
        // The taper: a long arm on a hinge with a flame at its end.
        var arm = _m.Put(new Node3D { Name = "Taper" }, V(-2.6f, Low, -32.9f), Did("taper") ? 0f : 1.35f);
        arm.AddChild(new MeshInstance3D { Mesh = _m.Loose(() =>
        {
            Paint.Shaft(Vector3.Zero, Up(1.7f), .09f, .07f, Mason.Iron, 8);
            Paint.Beam(Up(1.62f), V(4.9f, 1.62f, 0), .07f, .07f, Mason.Iron);
            Paint.Shaft(V(4.9f, 1.5f, 0), V(4.9f, 1.95f, 0), .05f, .04f, Cream, 7);
            Paint.Shaft(V(-.5f, 1.62f, 0), V(0, 1.62f, 0), .06f, .06f, Mason.Oak, 7);
        }) });
        arm.AddChild(new MeshInstance3D { Position = V(4.9f, 2.1f, 0), Mesh = new SphereMesh { Radius = .09f, Height = .34f, Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = VaultKit.Flame * 1.6f } } });
        VaultKit.Light(arm, V(4.8f, 2.4f, 0), VaultKit.Flame, 5f, 1.1f);
        var crank = Crank("TaperCrank", V(-4.2f, Low, -34.6f), Lang.Key("Swing the taper"), () =>
        {
            var turn = CreateTween();
            turn.TweenProperty(arm, "rotation:y", 0f, 1.1f).SetTrans(Tween.TransitionType.Sine);
            turn.TweenCallback(Callable.From(brazier.Ignite));
        });
        crank.When = () => brazier.Cold;
        for (int i = 0; i < 8; i++) Niche(V(i < 4 ? -7.96f : 7.96f, Low + .9f + (i % 2) * 1.9f, -37.2f + (i / 2 % 2) * 4.4f), i < 4 ? Pi / 2f : -Pi / 2f, (i * 2 + i / 4) % 3);
        Lamps((V(-5, Low + 3.4f, -39), Vector3.Back), (V(5, Low + 3.4f, -39), Vector3.Back));
        Ribs(-8, 8, -39, -30, 6, 4);
        Jug(V(-7.2f, Low, -31f));
        Jug(V(7.2f, Low, -38.2f), true);
        Tuft(V(6.6f, Low, -31f), .6f);
        Tuft(V(-6.4f, Low, -38f), .5f);
        _m.Close();
    }

    /// <summary>A shaft of light falls on a bud. Take away the light, and there is a bridge.</summary>
    private void TrunkWell()
    {
        const float pit = -4.6f, bank = -23.5f, far = -16f;
        _m.Open("TrunkWell");
        _m.Shell(-11, 11, pit, 9, -29, -10, Lime, new Hole[] { new('N', 0, 3, Low, 4), new('S', 0, 3, 0, 4), new('E', -13, 3, 0, 4), new('W', -13, 3, 0, 4) }, floor: Surface.Straw, floorTint: Moss_, level: Low);
        _m.Ledge(-11, 11, -29, bank, pit, Low, sides: "S");
        _m.Ledge(-11, 11, far, -10, pit, 0, rim: false, sides: "N");
        _m.Stair(V(9.4f, pit, -18f), V(9.4f, Low, bank), 2.6f);
        MossFloor(-10, 7.6f, bank, far, pit);
        _m.Frame(V(0, Low, -29), 0);
        _m.Frame(V(0, 0, -10), Pi, sign: Robe);
        _m.Frame(V(11, 0, -13), -Pi / 2f);
        _m.Frame(V(-11, 0, -13), Pi / 2f, sign: Moss_);
        // The light, its shade, and the span that wants the dark.
        var bud = V(2.6f, Low + .9f, -24.1f);
        Ray("WellLight", V(bud.X, 8.9f, bud.Z), Vector3.Down, true);
        _m.Shine(V(bud.X, 8.9f, bud.Z), bud, 15f, 9f, new Color(1f, .97f, .84f), 2.4f);
        Paint.Shaft(bud - Up(.86f), bud - Up(.3f), .2f, .14f, RootPale, 8);
        _m.Put(new RootSpan { Name = "WellSpan", To = V(0, -Low, far - bank - .3f), BudAt = bud - V(0, Low, bank + .15f), BudLooks = Vector3.Up }, V(0, Low, bank + .15f));
        var shade = _m.Put(new ShadeArm { Name = "WellShade", Out = Pi / 2f, In = Pi, High = 4.4f, Shut = Did("well") }, V(5.6f, Low, bud.Z));
        Crank("WellCrank", V(4.6f, Low, -26.4f), Lang.Key("Turn the shade"), () => { shade.Shut = !shade.Shut; Sfx.Play("vane_turn", shade.GlobalPosition + Up(4f), 0f, .8f); if (shade.Shut) Mark("well"); });
        // Five guards with their backs to whoever comes.
        for (int i = 0; i < 5; i++) Guard(V(new[] { -9.2f, -6.4f, -3.6f, 3.6f, 6.4f }[i], 0, -11.2f), 0, i, 3.2f);
        _m.Put(new Sight { Name = "BacksSight", Words = BacksWords, Near = 2f }, V(-5, .3f, -12.8f));
        Lamps((V(-11, 2.4f, -26), Vector3.Right), (V(11, 2.4f, -26), Vector3.Left), (V(-11, 3.6f, -17), Vector3.Right), (V(11, 3.6f, -17.4f), Vector3.Left));
        Ribs(-11, 11, -29, -10, 9, 5);
        Pall(V(-7.4f, 6.6f, -28.95f), 0, 1.5f, 4.4f, Vermilion);
        Pall(V(7.4f, 6.6f, -28.95f), 0, 1.5f, 4.4f, Vermilion);
        for (int i = 0; i < 6; i++) Root(Bark, .22f, .06f, V(-10.9f + i * 4.3f, 9f, -10.2f), V(-10.4f + i * 4.2f, 6.4f, -10.3f), V(-10.7f + i * 4.3f, 4.6f, -10.2f));
        Jug(V(-10, Low, -28));
        Jug(V(10, 0, -10.9f), true);
        Rest("WellRest", V(0, 0, -13), Pi, V(6, 3, 4));
        Rest("WellFirst", V(0, Low, -27.4f), Pi, V(6, 3, 3));
        _m.Close();
    }

    /// <summary>19: a garden that only grows with the lid on.</summary>
    private void NightGarden()
    {
        _m.Open("NightGarden");
        _m.Shell(-33, -12, 0, 9, -24, -10, Lime, new Hole[] { new('E', -13, 3, 0, 4) }, floor: Surface.Straw, floorTint: Moss_ * .9f);
        _m.Frame(V(-12, 0, -13), -Pi / 2f);
        bool shut = Did("garden");
        var sky = _m.Shine(V(-22, 8.9f, -17), V(-22, 0, -17), 44f, 9f, new Color(.95f, 1f, .82f), 2.4f);
        // A lid of slats over the skylight.
        var lid = _m.Put(new Node3D { Name = "GardenLid" }, V(shut ? -22 : -29.4f, 8.6f, -17));
        lid.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { for (int i = 0; i < 9; i++) Paint.Beam(V(-3.4f + i * .85f, 0, -3.2f), V(-3.4f + i * .85f, 0, 3.2f), .82f, .12f, Mason.Pine * Paint.Range(.7f, 1f)); foreach (int s in new[] { -1, 1 }) Paint.Beam(V(-3.8f, .1f, s * 2.8f), V(3.8f, .1f, s * 2.8f), .16f, .14f, Mason.Iron); }) });
        _m.Put(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(6.4f, 5.6f), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(.95f, 1f, .84f) * 1.4f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V(-22, 8.96f, -17)).RotationDegrees = new Vector3(90, 0, 0);
        float light = shut ? 0f : 1f;
        _watch += () =>
        {
            light = MoveToward(light, shut ? 0f : 1f, .6f / Engine.PhysicsTicksPerSecond);
            if (Abs(sky.LightEnergy - (1.4f + 13.9f * light)) > .01f) sky.LightEnergy = 1.4f + 13.9f * light;
            lid.Position = lid.Position with { X = Lerp(-22f, -29.4f, light) };
        };
        Crank("GardenCrank", V(-14.4f, 0, -16.6f), Lang.Key("Close the lid"), () => { shut = !shut; Sfx.Play("stone_slide", V(-22, 8, -17), 2f, 1.2f); if (shut) Mark("garden"); });
        // Two stones, higher than anybody jumps, and three fans between them.
        foreach (var (x, y) in new[] { (-20.4f, 1.7f), (-25f, 3.2f) }) _m.Ledge(x - 1f, x + 1f, -18f, -16f, 0, y, rim: false);
        _m.Ledge(-33, -28.6f, -24, -10, 0, 4.4f, rim: false, sides: "E");
        Vector3[] from = { V(-16.4f, .02f, -17), V(-21.4f, 1.7f, -17), V(-26f, 3.2f, -17) }, to = { V(-19.4f, 1.7f, -17), V(-24f, 3.2f, -17), V(-28.6f, 4.4f, -17) };
        for (int i = 0; i < 3; i++) _m.Put(new RootSpan { Name = $"GardenFan{i + 1}", To = to[i] - from[i], Wide = 1.8f, BudAt = V(.2f, .7f, 1.5f), BudLooks = Vector3.Up, Fed = () => light > .4f }, from[i]);
        var bulb = new Color("9a86ff");
        for (int i = 0; i < 5; i++)
        {
            var p = V(-31.6f, 4.4f, -21.4f + i * 1.5f);
            Tuft(p, .42f);
            Paint.Shaft(p, p + Up(.5f), .04f, .03f, Moss_, 5);
            Paint.Boulder(p + Up(.62f), .17f, bulb.SrgbToLinear(), 1.2f, 0f, 3, 8, true);
        }
        VaultKit.Light(_m.Room, V(-31, 5.6f, -18.4f), bulb, 5f, 1.4f);
        _m.Put(new Coffer { Name = "GardenCoffer", Id = "coffer_crypt_garden", Holds = new[] { "nightbulb:2" } }, V(-31.4f, 4.4f, -12.6f), Pi / 2f);
        _m.Put(new Sight { Name = "BedSight", Words = BedWords, Near = 1.9f }, V(-30.6f, 4.7f, -18.4f));
        for (int i = 0; i < 18; i++) Tuft(V(Paint.Range(-28f, -13f), 0, i % 2 == 0 ? Paint.Range(-23.6f, -19.6f) : Paint.Range(-14.4f, -10.6f)), Paint.Range(.35f, .8f));
        Lamps((V(-20, 3.6f, -10), Vector3.Forward), (V(-20, 3.6f, -24), Vector3.Back));
        Jug(V(-13, 0, -23), true);
        _m.Close();
    }

    /// <summary>Pews, two who nest among them, and a mirror that hangs a little too high.</summary>
    private void NestAisle()
    {
        _m.Open("NestAisle");
        _m.Shell(12, 34, 0, 9, -25, -10, Lime, new Hole[] { new('W', -13, 3, 0, 4), new('E', -17, 3, 0, 4) });
        _m.Frame(V(12, 0, -13), Pi / 2f);
        _m.Frame(V(34, 0, -17), -Pi / 2f, sign: Robe);
        var room = _m.Room;
        for (int i = 0; i < 5; i++)
            foreach (float z in new[] { -21.6f, -12.4f })
            {
                float x = 17.4f + i * 2.5f;
                if (i == 3 && z > -15f || i == 4 && z < -15f) continue;
                Paint.Block(V(x, .42f, z), V(.7f, .1f, 4.4f), Mason.Oak * Paint.Range(.8f, 1f), rough: .008f);
                Paint.Block(V(x - .36f, .1f, z), V(.1f, 1.1f, 4.4f), Mason.Oak * Paint.Range(.7f, .9f), rough: .008f);
                foreach (int s in new[] { -1, 1 }) Paint.Block(V(x - .05f, 0, z + s * 2f), V(.8f, .5f, .12f), Tar, rough: .006f);
                _m.Solid(V(x, 0, z), V(.7f, .52f, 4.4f));
                _m.Solid(V(x - .36f, 0, z), V(.12f, 1.2f, 4.4f));
            }
        if (!Did("nest"))
        {
            var nest = new[] { Foe.Put(room, "thornling", V(28.6f, .05f, -20.6f), -Pi / 2f), Foe.Put(room, "gulper", V(30.8f, .05f, -16.4f), -Pi / 2f) };
            (nest[0].Name, nest[1].Name) = ("NestThornling", "NestGulper");
            _watch += () => { if (nest != null && nest.All(f => !IsInstanceValid(f) || f.Health <= 0)) { nest = null; Mark("nest"); } };
        }
        // A ray runs along under the ceiling. The reflector would send it to the bud, if it hung two metres lower.
        var bud = V(33.3f, 2.4f, -17);
        Ray("NestLamp", V(12.6f, 5.4f, -21.4f), Vector3.Right);
        var drop = V(29.4f, 5.4f, -21.4f);
        bool down = Did("reflector");
        var mirror = _m.Put(new Mirror { Name = "NestMirror", Faces = new[] { Light.Between(Vector3.Right, bud - drop) }, Size = .9f }, drop + Up(down ? 0f : 2.1f));
        Paint.Shaft(V(29.4f, 7.9f, -21.4f), V(29.4f, 9f, -21.4f), .04f, .04f, Mason.Iron, 5);
        _m.Wheel(V(29.4f, 8.2f, -21.4f), Vector3.Back, .34f);
        Curtain("NestCurtain", V(33.7f, 0, -17), Pi / 2f, V(0, 2.4f, -.4f), V(-1f, .5f, -.9f).Rotated(Vector3.Up, -Pi / 2f));
        if (!down)
        {
            var tie = _m.Put(new RopeTie { Name = "NestTie", Reach = V(4.7f, 8f, 2.4f), Called = Lang.Key("Old Rope") }, V(24.6f, 0, -23.8f));
            bool done = false;
            _watch += () =>
            {
                if (done || !tie.Cut) return;
                done = true;
                Mark("reflector");
                var fall = CreateTween();
                fall.TweenInterval(.3f);
                fall.TweenProperty(mirror, "position:y", drop.Y, .9f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
                fall.TweenCallback(Callable.From(() => Music.Sting("solved")));
            };
        }
        Lamps((V(12, 3.6f, -17), Vector3.Right), (V(23, 3.6f, -10), Vector3.Forward), (V(18, 3.4f, -25), Vector3.Back), (V(34, 3.6f, -12), Vector3.Left));
        Ribs(12, 34, -25, -10, 9, 5);
        for (int i = 0; i < 4; i++) Niche(V(14.6f + i * 3f, 1.1f, -10.04f), Pi, i % 3);
        for (int i = 0; i < 5; i++) Root(Bark, .2f, .05f, V(13f + i * 4.6f, 9f, -24.8f), V(13.6f + i * 4.6f, 6f, -24.7f), V(13.2f + i * 4.6f, 3.2f, -24.8f));
        foreach (var (x, z) in new[] { (13f, -24f), (14.2f, -24.2f), (13f, -10.8f) }) Jug(V(x, 0, z));
        Jug(V(32.8f, 0, -11), true);
        _m.Close();
    }

    // ---- the funeral train -------------------------------------------------------------------------------------------
    /// <summary>
    /// Two caskets hang over a pit. One mirror lights the roots that carry the first or those that carry the second. The far
    /// one brings a mirror of its own down in front of the exit; the near one stands in the light that keeps the bridge away.
    /// </summary>
    private void FuneralTrain()
    {
        const float pit = -5f, bank = 41.2f, far = 52.8f, high = 1.2f, z = -18f;
        _m.Open("FuneralTrain");
        _m.Shell(35, 59, pit, 10, -35, -10, Lime, new Hole[] { new('W', -17, 3, 0, 4), new('S', 55, 3, high, 4) }, floor: Surface.Straw, floorTint: Moss_, level: 0);
        _m.Ledge(35, bank, -35, -10, pit, 0, sides: "E");
        _m.Ledge(bank, 43.8f, -35, -33, pit, 0, sides: "ES");
        _m.Ledge(far, 59, -35, -10, pit, high, rim: false, sides: "W");
        _m.Stair(V(42.5f, pit, -23), V(42.5f, 0, -33), 2.6f);
        MossFloor(45, 52, -34, -10, pit);
        _m.Frame(V(35, 0, -17), Pi / 2f);
        _m.Frame(V(55, high, -10), Pi, sign: Robe);
        // Two stops of stone, and the caskets above them.
        _m.Box(41.6f, 44.4f, pit, -2.2f, z - 1f, z + 1f, Surface.Stone, Rough);
        _m.Box(49.6f, 52.4f, pit, high - 2.2f, z - 1f, z + 1f, Surface.Stone, Rough);
        RootBearer Bearer(string name, Vector3 lid, Vector3 bud, string mark) => _m.Put(new RootBearer { Name = name, High = 10f - lid.Y - 5.5f, BudAt = bud - lid - Up(5.5f), BudLooks = Pivot - bud, Bound = () => Did(mark) }, lid + Up(5.5f));
        Vector3 near = V(43, 0, z), last = V(51, high, z), nearBud = V(43, 6.6f, -26.6f), farBud = V(51, 6.6f, -26.6f);
        var first = _m.Put(new Casket { Name = "NearCasket", Bearer = Bearer("NearBearer", near, nearBud, "near"), StartDown = Did("near") }, near);
        var second = _m.Put(new Casket { Name = "FarCasket", Bearer = Bearer("FarBearer", last, farBud, "far"), StartDown = Did("far") }, last);
        first.Fallen += () => { Mark("near"); Overlay.Whisper("The casket stands in the light. Behind it, in its shadow, something begins to grow."); };
        second.Fallen += () => Mark("far");
        // The turning mirror stands on a pier in the pit. Its first stop only lights the ceiling.
        _m.Box(46.4f, 47.6f, pit, .6f, -31.6f, -30.4f, Surface.Stone, Rough);
        Paint.Shaft(V(47, .6f, -31), Pivot - Up(.8f), .12f, .1f, Mason.Iron, 8);
        Ray("TrainLamp", V(36.4f, Pivot.Y, -31), Vector3.Right);
        Paint.Shaft(V(36.2f, 0, -31), V(36.2f, 1.9f, -31), .12f, .1f, Mason.Iron, 8);
        var pivot = _m.Put(new Mirror { Name = "TrainMirror", Faces = new[] { Vector3.Up * 4f, nearBud - Pivot, farBud - Pivot }.Select(way => Light.Between(Vector3.Right, way)).ToArray(), Size = .9f }, Pivot);
        foreach (var (name, at) in new[] { ("TrainCrankWest", V(39.4f, 0, -25)), ("TrainCrankEast", V(55, high, -25)) }) Crank(name, at, Lang.Key("Turn the mirror"), pivot.Turn);
        // Along the pit runs a second ray, to the bud of the span. The near casket comes down in the middle of it.
        var bud = V(43, -1f, -21.7f);
        Ray("SpanLamp", V(43, -1f, -10.6f), Vector3.Forward);
        Paint.Shaft(V(43, pit, bud.Z - .35f), bud - V(0, .3f, .35f), .16f, .12f, RootPale, 8);
        _m.Put(new RootSpan { Name = "TrainSpan", To = V(4.6f, high, 0), Wide = 2.4f, BudAt = bud - V(44.7f, 0, z), BudLooks = Vector3.Back }, V(44.7f, 0, z));
        // And a third one falls from the ceiling: the mirror on the far casket meets it, up there or down here.
        var door = V(55, 3.2f, -11.1f);
        var plate = V(51, 3.2f, -15.6f);
        Ray("DoorLamp", plate with { Y = 9.9f }, Vector3.Down);
        var glass = new Mirror { Name = "CasketMirror", Faces = new[] { Light.Between(Vector3.Down, door - plate) }, Size = .8f, Position = plate - last };
        second.AddChild(glass);
        second.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { Paint.Shaft(V(0, -.6f, 1.1f), V(0, -.6f, 2.2f), .07f, .07f, Mason.Iron, 7); Paint.Shaft(V(0, -.6f, 2.2f), V(0, 1.3f, 2.3f), .06f, .05f, Mason.Iron, 7); }) });
        Curtain("TrainCurtain", V(55, high, -10.35f), 0, V(0, 2f, -.75f), plate - door);
        // Whatever hangs from the ceiling belongs to the roots.
        for (int i = 0; i < 9; i++) { float x = 37f + i * 2.6f; Root(Bark, .16f, .03f, V(x, 10, -34.4f + (i % 3)), V(x + .3f, 7.6f, -34f + (i % 3)), V(x - .1f, 5.4f - (i % 2), -34.2f + (i % 3))); }
        Lamps((V(35, 3.6f, -13), Vector3.Right), (V(35, 3.6f, -22), Vector3.Right), (V(59, 4.6f, -14), Vector3.Left), (V(59, 4.6f, -29), Vector3.Left), (V(47, 5f, -10), Vector3.Forward));
        Ribs(35, 59, -35, -10, 10, 6);
        _m.Shine(V(47, 9.8f, -14), V(47, pit, -16), 40f, 5f, new Color(.95f, 1f, .84f), 2f);
        Pall(V(38, 7f, -34.95f), 0, 1.6f, 4.8f, Vermilion);
        Pall(V(56, 7.4f, -34.95f), 0, 1.6f, 4.8f, Vermilion);
        foreach (var (x, zz) in new[] { (36f, -11f), (36f, -33.8f) }) Jug(V(x, 0, zz));
        Jug(V(58, high, -34), true);
        Rest("TrainRest", V(37.4f, 0, -17), -Pi / 2f, V(4, 3, 5));
        Rest("TrainEnd", V(55, high, -13.4f), Pi, V(6, 3, 5));
        _m.Close();
    }

    private static readonly Vector3 Pivot = new(47, 2.3f, -31);

    private void GraveStair()
    {
        _m.Open("GraveStair");
        _m.Shell(31, 59, Grave, 7.4f, -9, -3, Rough, new Hole[] { new('N', 55, 3, 1.2f, 4), new('W', -6, 3, Grave, 4) }, Surface.Stone);
        _m.Ledge(52, 59, -9, -3, Grave, 1.2f, sides: "W");
        _m.Stair(V(35.6f, Grave, -6), V(52, 1.2f, -6), 6f);
        Lamps((V(57, 4.6f, -3), Vector3.Forward), (V(46, 1.6f, -9), Vector3.Back), (V(38, -2.6f, -3), Vector3.Forward));
        for (int i = 0; i < 4; i++) Niche(V(38f + i * 4f, -4f + i * 1.9f, -8.96f), 0, i % 3);
        _m.Close();
    }
}
