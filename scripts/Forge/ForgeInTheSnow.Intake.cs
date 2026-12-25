using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Foes;
using HeroQuest.Monastery;
using HeroQuest.Weights;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Forge;

// The cold side: 04 Ice quarry, 05 Snow engine, 19 Blue room.
public partial class ForgeInTheSnow
{
    // [texts]
    private const string QuarryWords = "Rough rock, and good holds in it, but all of it lies under a skin of ice. The hood on the wall opposite looks straight at it. Its lever is a plate in the floor, eight studs wide.";
    private const string EngineWords = "A wheel with blades as long as a man. It would throw snow through half the mountain if its brake were not frozen fast.";
    private const string RungWords = "Water runs down this wall in thin threads. Where it is stopped by small brackets, it would leave something behind in the cold.";
    // [/texts]

    /// <summary>04: a Rimeback, a sled, and a wall that can only be climbed as long as warm air blows on it.</summary>
    private void IceQuarry()
    {
        _m.Open("IceQuarry");
        _m.Shell(2, 21, Hall, 13.5f, -36, -14, White, new Hole[] { new('S', 12, 3, Hall, 4), new('E', -30, 3, Bank, 4) }, floor: Surface.Straw, floorTint: Snow);
        _m.Frame(V(12, Hall, -14), Pi, sign: Icy);
        _m.Frame(V(21, Bank, -30), -Pi / 2f);
        // Blocks have been cut out of the wall in steps.
        _m.Ledge(16.5f, 21, -36, -24, Hall, Bank, tint: Flag);
        _m.Holds(V(16.4f, Hall, -29), Vector3.Left, 2.8f, Bank - Hall);
        foreach (var (x, z, w, h, d) in new[] { (3.4f, -34.4f, 2.6f, 2.4f, 2.8f), (5.6f, -35f, 1.8f, 1.2f, 1.8f), (3f, -31.4f, 1.8f, 1.3f, 2.2f), (19.6f, -16.6f, 2.4f, 1.5f, 2.6f), (19.8f, -19.4f, 2f, 2.6f, 2.4f), (3f, -16f, 1.8f, 1.8f, 2f) })
        {
            Paint.Block(V(x, Hall, z), V(w, h, d), Icy * Paint.Range(.86f, 1.06f), Paint.Range(-.06f, .06f), rough: .03f);
            _m.Solid(V(x, Hall, z), V(w, h, d));
        }
        if (!Did("quarry"))
        {
            var beast = Foe.Put(_m.Room, "rimeback", V(9.6f, Hall + .05f, -25), Pi);
            beast.Name = "QuarryBeast";
            _watch += () => { if (beast != null && (!IsInstanceValid(beast) || beast.Health <= 0)) { beast = null; Mark("quarry"); Music.Sting("fight_won"); } };
        }
        // The sled on its worn track, and the shoe that holds the vent open.
        _m.Put(new PushBlock { Name = "Sled", Size = 1.5f }, V(6f, Hall + .02f, -20.4f));
        var shoe = _m.Put(new WeighPlate { Name = "QuarryShoe", Needs = 8, Size = 2f }, V(6f, Hall, -30.6f));
        foreach (int s in new[] { -1, 1 }) Paint.Beam(V(6f + s * .62f, Hall + .015f, -19f), V(6f + s * .62f, Hall + .015f, -29.3f), .16f, .02f, Slate * .8f);
        Pipe(Mason.Copper, .2f, V(2.4f, Hall + .3f, -30.6f), V(2.4f, 8.4f, -30.6f), V(8.4f, 8.4f, -29));
        _m.Put(new Blast { Name = "QuarryVent", On = () => shoe.Down, Aims = new[] { V(7.8f, -3.6f, 0) }, Wide = 3.1f, Size = 1.3f }, V(8.6f, 7.6f, -29));
        Ice("QuarryIce", V(16.05f, Hall, -29), 0, false, false, 2.6f, () =>
        {
            for (int i = 0; i < 5; i++) for (int j = 0; j < 7; j++) Paint.Boulder(V(.1f, .3f + j * .78f, -1.5f + i * .75f), Paint.Range(.46f, .62f), Colors.White, 1f, 0f, 3, 8, true);
            for (int i = 0; i < 8; i++) Paint.Shaft(V(-.2f, 1f + (i * 1.7f) % 4.4f, -1.6f + i * .45f), V(-.26f, .2f + (i * 1.7f) % 4.4f, -1.6f + i * .45f), .14f, .01f, Colors.White, 6);
        }, new[] { V(0, 1.4f, 0), V(0, 3f, 0), V(0, 4.4f, 0) }, (new BoxShape3D { Size = V(.7f, Bank - Hall + .3f, 3.6f) }, V(0, (Bank - Hall + .3f) / 2f, 0))).Grow = 5f;
        _m.Put(new Sight { Name = "QuarrySight", Words = QuarryWords, Near = 2.2f }, V(14.6f, Hall + .3f, -26.6f));
        // Hooks, a saw as long as two men, and what is left of the cut.
        Paint.Block(V(11.6f, Hall + 1.6f, -35.8f), V(4.2f, .34f, .05f), Mason.Iron * 1.5f, rough: .002f);
        for (int i = 0; i < 16; i++) Paint.Face(V(9.6f + i * .26f, Hall + 1.6f, -35.76f), V(9.86f + i * .26f, Hall + 1.6f, -35.76f), V(9.73f + i * .26f, Hall + 1.42f, -35.76f), V(9.7f, Hall + 1.6f, -36f), Mason.Iron * 1.5f);
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(V(11.6f + s * 2.2f, Hall + 1.3f, -35.76f), V(11.6f + s * 2.2f, Hall + 2.2f, -35.76f), .06f, .06f, Mason.Pine, 7);
        for (int i = 0; i < 9; i++) Drift(V(Paint.Range(3f, 15f), Hall, Paint.Range(-35f, -16f)), Paint.Range(.3f, .8f));
        Drops(V(2.2f, 13.54f, -35.6f), V(20.8f, 13.54f, -35.6f), 34, 2.4f);
        Drops(V(2.2f, 13.54f, -14.4f), V(20.8f, 13.54f, -14.4f), 30, 1.8f);
        Frostlight(V(2, 5.4f, -24), Vector3.Right, 12f, 1.7f);
        Frostlight(V(12, 5.6f, -36), Vector3.Back, 12f, 1.6f);
        Frostlight(V(21, 5.4f, -20), Vector3.Left, 11f, 1.5f);
        _m.Shine(V(8, 13, -30), V(11, Hall, -24), 36f, 9f, new Color(.78f, .88f, 1f), 2.4f);
        Jug(V(19.4f, Hall, -22), true);
        Jug(V(3.2f, Hall, -28.6f));
        Rest("QuarryRest", V(12, Hall, -16.4f), 0, V(4, 3, 3.6f));
        Rest("QuarryTop", V(19, Bank, -30), -Pi / 2f, V(3, 3, 4));
        _m.Close();
    }

    /// <summary>
    /// 05: the way across is a bridge of ice, and the brake that has to thaw hangs behind it. One hood can look at either.
    /// It has to be turned before the air comes, not after.
    /// </summary>
    private void SnowEngine()
    {
        _m.Open("SnowEngine");
        const float low = 3.4f;
        _m.Shell(22, 44, Hall, 15, -38, -19, White, new Hole[] { new('W', -30, 3, Bank, 4), new('S', 26, 3, Hall, 4), new('E', -34, 3, Far, 4) }, floorTint: Flag, level: Bank);
        _m.Frame(V(22, Bank, -30), Pi / 2f);
        _m.Frame(V(44, Far, -34), -Pi / 2f, sign: Icy);
        _m.Shell(24.3f, 27.7f, Hall, 5.8f, -18, -14, Rough, new Hole[] { new('N', 26, 3, Hall, 4), new('S', 26, 3, Hall, 4) }, Surface.Stone);
        _m.Ledge(22, 29, -38, -23, Hall, Bank, tint: Flag);
        _m.Ledge(36, 44, -38, -23, Hall, Far, tint: Flag, rim: false);
        _m.Ledge(29, 36, -38, -23, Hall, low, Surface.Straw, Snow);
        // A wall between this and the stair on the south side.
        _m.Box(22, 36, Hall, 15, -23.3f, -22.8f, Surface.Plaster, White, "Walls", "NSE");
        // Out of the pit, back to where one jumped.
        _m.Stair(V(30, low, -25), V(30, Bank, -31), 2f, tint: Rough);
        _m.Ledge(29, 31, -33, -31, low, Bank, tint: Flag);
        // From the far bank down to the hall.
        _m.Ledge(42, 44, -23, -19, Hall, Far, tint: Flag);
        _m.Stair(V(28, Hall, -21), V(42, Far, -21), 3.4f, tint: Rough);
        for (int i = 0; i < 6; i++) Drift(V(31f + i * .9f, low, -36f + (i * 5.3f) % 11f), Paint.Range(.5f, 1.1f));

        float rise = Atan2(Far - Bank, 7f);
        var bridge = Ice("IceBridge", V(32.5f, (Bank + Far) / 2f - .08f, -28), 0, false, false, 2.4f, () =>
        {
            for (int i = 0; i < 15; i++) for (int j = 0; j < 4; j++) Paint.Block(V(-3.55f + i * .507f, -.22f - .05f * (j % 2), -.99f + j * .66f), V(.53f, .3f + .05f * (j % 2), .68f), Colors.White, rough: .03f);
            for (int i = 0; i < 22; i++) { var p = V(-3.5f + i * .33f, -.2f, (i % 2 == 0 ? -1f : 1f) * Paint.Range(.4f, 1.2f)); Paint.Shaft(p, p - Up(Paint.Range(.3f, 1.1f)), .12f, .01f, Colors.White, 6); }
        }, new[] { V(-2f, 0, 0), Vector3.Zero, V(2f, 0, 0) }, (new BoxShape3D { Size = V(7.5f, .34f, 2.7f) }, V(0, -.1f, 0)));
        bridge.Rotation = new Vector3(0, 0, rise);
        bridge.Grow = 3f;

        // The brake: a wheel on the north wall that is all ice.
        var wheel = V(39.6f, 10.2f, -37.2f);
        bool free = Did("brake"), runs = Did("cold");
        Paint.Ring3(wheel, Vector3.Back, 1f, .12f, Mason.Iron);
        for (int i = 0; i < 6; i++) { float a = i * Tau / 6f; Paint.Shaft(wheel, wheel + V(Cos(a), Sin(a), 0) * 1f, .06f, .06f, Mason.Iron, 6); }
        Paint.Shaft(wheel - Vector3.Back * .8f, wheel + Vector3.Back * .25f, .2f, .2f, Bronze, 10);
        var lump = Ice("BrakeIce", wheel, 0, free, true, 2.8f, () => { Paint.Boulder(Vector3.Zero, 1.25f, Colors.White, 1f, 0f, 5, 12, true); for (int i = 0; i < 7; i++) Paint.Shaft(V(-1f + i * .33f, -.6f, .3f), V(-1f + i * .33f, -1.5f - .5f * (i % 3), .3f), .2f, .01f, Colors.White, 6); }, new[] { Vector3.Zero, V(0, 0, .8f) });
        lump.Melted += () => { Mark("brake"); Music.Sting("solved"); Overlay.Whisper("The brake is free. Drops still fall from it when the air has long stopped."); };

        var nozzle = V(32.5f, 12.6f, -32f);
        var tread = _m.Put(new WeighPlate { Name = "EngineTread", Needs = 3, Size = 1.8f }, V(25f, Bank, -35.4f));
        var vent = _m.Put(new Blast { Name = "EngineVent", On = () => tread.Down, Aims = new[] { V(32.5f, 7f, -28) - nozzle, wheel - nozzle }, Aim = 0, Wide = 2.3f, Size = 1.4f }, nozzle);
        Paint.Shaft(nozzle + Up(1.2f), V(32.5f, 15, -32), .22f, .22f, Mason.Iron, 10);
        Pipe(Mason.Copper, .18f, V(25, Bank + .3f, -37.7f), V(25, 14.2f, -37.7f), V(32.5f, 14.2f, -37.7f), V(32.5f, 14.2f, -32));
        Plume("HoodFeather", V(32.5f, 10.4f, -37.5f), 0, () => vent.Point(1 - vent.Aim), 1.25f);

        // The engine itself, and its lever.
        var fan = _m.Put(new Node3D { Name = "Fan" }, V(43.2f, 11.4f, -28));
        fan.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { for (int i = 0; i < 7; i++) { float a = i * Tau / 7f; var d = V(0, Sin(a), Cos(a)); var e = V(0, Cos(a), -Sin(a)); Paint.Beam(d * .4f, d * 2.3f + V(.3f, 0, 0), .7f, .08f, Paint("9fb4c0") * (i % 2 == 0 ? 1f : .86f), e + V(.5f, 0, 0)); } Paint.Shaft(V(-.5f, 0, 0), V(.4f, 0, 0), .5f, .4f, Bronze, 14); }) });
        Paint.Ring3(V(43.4f, 11.4f, -28), Vector3.Right, 2.6f, .2f, Mason.Iron);
        _m.Solid(V(43.3f, 8.8f, -28), V(.9f, 5.2f, 3.8f));
        var gust = _m.Put(new Blast { Name = "EngineBreath", Cold = true, On = () => Did("cold"), Aims = new[] { V(-13f, .6f, 7f) }, Wide = .1f, Size = 1.6f }, V(42.2f, 11.4f, -28));
        float spin = runs ? 9f : 0f;
        _watch += () => { float dt = 1f / Engine.PhysicsTicksPerSecond; spin = MoveToward(spin, Did("cold") ? 9f : 0f, dt * 3f); if (spin > 0f) fan.RotateX(spin * dt); };
        Pipe(Paint("8fb2c4"), .34f, V(28.6f, 12f, -20.6f), V(24.4f, 12f, -20.6f), V(24.4f, 9.4f, -20.6f), V(24.4f, 9.4f, -19.4f));
        Crank("EngineCrank", V(40.4f, Far, -31.4f), Lang.Key("Start the snow engine"), () =>
        {
            Mark("cold");
            Sfx.Play("wheel_spin", V(43, 11, -28), 4f, .6f);
            Overlay.Whisper("The blades turn. Snow flies through the pipe, down to the hall, into a bucket.");
            Filled(true);
        }).When = () => Did("brake") && !Did("cold");
        if (!free) _m.Put(new Sight { Name = "EngineSight", Words = EngineWords, Near = 2f }, V(40.4f, Far + .3f, -30.4f));
        _m.Put(new ArrowRack { Fills = 30 }, V(22.9f, Bank, -24.4f), Pi / 2f);
        Drops(V(29, 15.04f, -37.6f), V(43.6f, 15.04f, -37.6f), 26, 2f);
        Frostlight(V(22, 9.8f, -34.6f), Vector3.Right, 11f, 1.6f);
        Frostlight(V(36, 11, -23.3f), Vector3.Forward, 11f, 1.5f);
        Frostlight(V(44, 11.4f, -36.4f), Vector3.Left, 10f, 1.4f);
        Lamps((V(33, 6.6f, -19), Vector3.Forward), (V(24, 5f, -22.8f), Vector3.Back));
        _m.Shine(V(33, 14.6f, -30), V(33, low, -29), 40f, 7f, new Color(.8f, .9f, 1f), 2.2f);
        Pall(V(22.06f, 12.4f, -26), Pi / 2f, 1.6f, 3.8f, Paint("4e6a86"));
        Jug(V(23, Bank, -37), true);
        Jug(V(43, Far, -24.2f));
        Rest("EngineRest", V(25.4f, Bank, -30), -Pi / 2f, V(5, 3, 6));
        Rest("EngineFar", V(38.6f, Far, -28), -Pi / 2f, V(3, 3, 6));
        _m.Close();
    }

    /// <summary>19: water runs down a blank wall. Whoever turns the cold breath on it gets a ladder.</summary>
    private void BlueRoom()
    {
        _m.Open("BlueRoom");
        const float top = Far + 6.6f;
        _m.Shell(45, 57, Far, 19.5f, -39, -27, White, new Hole[] { new('W', -34, 3, Far, 4) }, floorTint: Flag);
        _m.Frame(V(45, Far, -34), Pi / 2f);
        _m.Ledge(52.5f, 57, -39, -27, Far, top, tint: Flag);
        for (int i = 0; i < 11; i++) Paint.Beam(V(52.46f, top - .02f, -36f + i * .6f), V(52.46f, Far, -36f + i * .6f + .1f * Sin(i * 2f)), .03f, .05f, Icy * 1.1f, Vector3.Back);
        for (int j = 0; j < 9; j++) foreach (int s in new[] { -1, 1 }) Paint.Block(V(52.44f, Far + .55f + j * .68f, -33f + s * .62f), V(.12f, .05f, .14f), Mason.Copper, rough: .003f);
        var rungs = new IceSheet
        {
            Name = "Rungs", Natural = false, Holds = true, Thaw = 5f, Grow = 1.8f, Feels = new[] { V(-.2f, 2f, 0), V(-.2f, 4f, 0) },
            Shape = _m.Loose(() => { for (int j = 0; j < 9; j++) { Paint.Shaft(V(-.1f, .6f + j * .68f, -.8f), V(-.1f, .6f + j * .68f, .8f), .1f, .1f, Colors.White, 8); for (int i = 0; i < 6; i++) Paint.Shaft(V(-.1f, .58f + j * .68f, -.7f + i * .28f), V(-.12f, .3f + j * .68f - .1f * (i % 2), -.7f + i * .28f), .06f, .005f, Colors.White, 5); } foreach (int s in new[] { -1, 1 }) Paint.Block(V(.0f, 0, s * .8f), V(.14f, 6.5f, .16f), Colors.White, rough: .02f); }),
            Bodies = new (Shape3D, Transform3D)[] { (new BoxShape3D { Size = V(.24f, 6.56f, 1.9f) }, new Transform3D(Basis.Identity, V(.02f, 3.28f, 0))) },
        };
        _m.Put(rungs, V(52.44f, Far, -33));
        var breath = _m.Put(new Blast { Name = "BlueBreath", Cold = true, Aims = new[] { V(-.6f, -5.4f, 4f), V(5.4f, -1.6f, 0) }, Aim = Did("blue") ? 1 : 0, Wide = 3f, Size = 1.2f }, V(47, 12.6f, -33));
        Paint.Shaft(V(47, 13.6f, -33), V(47, 19.5f, -33), .2f, .2f, Mason.Iron, 10);
        Crank("BlueCrank", V(47.6f, Far, -29), Lang.Key("Turn the hood"), () => { breath.Point(1 - breath.Aim); if (!Did("blue")) Mark("blue"); });
        _m.Put(new Sight { Name = "RungSight", Words = RungWords, Near = 1.9f }, V(51.4f, Far + .3f, -34.8f));
        _m.Put(new Coffer { Name = "BlueCoffer", Id = Prefix + "coffer_blue", Arrows = 15, Holds = new[] { "sunwort:2", "honey" } }, V(55.6f, top, -33), -Pi / 2f);
        // A window of blue ice on the mountain.
        _m.Put(new MeshInstance3D { Name = "IceWindow", Mesh = new QuadMesh { Size = new Vector2(5f, 3.6f), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(.42f, .72f, .95f) * 1.1f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V(56.96f, top + 2.8f, -33), -Pi / 2f);
        for (int i = 0; i < 5; i++) Paint.Block(V(56.9f, top + 1f, -35.2f + i * 1.1f), V(.1f, 3.6f, .09f), Icy, rough: .01f);
        VaultKit.Light(_m.Room, V(55, top + 2.6f, -33), new Color("8fc8f5"), 11f, 2.2f);
        Frostlight(V(48, 11.4f, -39), Vector3.Back, 10f, 1.4f);
        Drops(V(45.4f, 19.54f, -38.6f), V(56.6f, 19.54f, -38.6f), 20, 1.8f);
        for (int i = 0; i < 4; i++) Drift(V(46f + i * 1.4f, Far, -38f), Paint.Range(.4f, .9f));
        Jug(V(46, Far, -28), true);
        _m.Close();
    }
}
