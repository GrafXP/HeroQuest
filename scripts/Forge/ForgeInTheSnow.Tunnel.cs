using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Monastery;
using HeroQuest.Weights;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Forge;

// 01 Banked fire, 02 First casting, 03 Two chimneys.
public partial class ForgeInTheSnow
{
    // [texts]
    private const string CupWords = "Two cups on the table. One is empty and turned over, the other is full and still steams. Whoever lives here was not surprised.";
    private const string FrostWords = "Ice as thick as a hand over the whole door. Above it hangs a hood of copper, and a pipe leads from it to the coals.";
    private const string StepWords = "A form of clay in the shape of a stair, and nothing in it. Over it hangs a crucible, and over that a chute from which it snows a little.";
    private const string BalanceWords = "A balance with two empty buckets. One hangs under a pipe with frost on it, the other under a spout black with soot. Both of them together would pull the rail down.";
    // [/texts]

    /// <summary>01: the coals are banked, the door is frozen shut. A step on the bellows, and warm air finds its way.</summary>
    private void BankedFire()
    {
        _m.Open("BankedFire");
        _m.Shell(46, 60, 0, 6.5f, -6, 6, White, new Hole[] { new('E', 0, 3, 0, 4), new('W', 0, 3, 0, 4) });
        _m.Frame(V(60, 0, 0), -Pi / 2f, sign: Robe);
        _m.Frame(V(46, 0, 0), Pi / 2f);
        // Outside the tunnel of the mountain goes on.
        _m.Shell(61, 63.4f, 0, 4.4f, -1.8f, 1.8f, Rough, new Hole[] { new('W', 0, 3, 0, 4) }, Surface.Stone);
        _m.Put(new Portal { Name = "WayOut", Scene = Outside, Arrival = "ForgeThreshold", Size = V(1, 4, 3) }, V(62.4f, 0, 0));
        _m.Put(new ArrivalPoint { Name = "Entrance" }, Door01, Pi / 2f);
        // The hearth in the north wall: a tray of coals under a hood.
        var hearth = V(53, 0, -5);
        foreach (int s in new[] { -1, 1 }) { Paint.Block(hearth + V(s * 1.9f, 0, 0), V(.7f, 2.3f, 1.8f), Basalt, rough: .02f); _m.Solid(hearth + V(s * 1.9f, 0, 0), V(.7f, 2.3f, 1.8f)); }
        Paint.Block(hearth, V(3.2f, .8f, 1.7f), Coal, rough: .02f);
        _m.Solid(hearth, V(3.2f, .9f, 1.7f));
        Paint.Block(hearth + Up(2.3f), V(4.8f, .5f, 2f), Basalt * 1.15f, rough: .02f);
        for (int i = 0; i < 4; i++) Paint.Block(hearth + V(0, 2.8f + i * .92f, -.2f - .12f * i), V(3.8f - i * .66f, .92f, 1.6f - i * .18f), (i % 2 == 0 ? Brick : Brick * .86f), rough: .02f, taper: .1f);
        Embers(hearth + Up(.86f), 1.2f, 22);
        var fire = VaultKit.Light(_m.Room, hearth + V(0, 1.7f, 1f), VaultKit.Flame, 9f, 1.5f);
        // The bellows: a plate for a foot, two boards of leather, and the pipe that leads to the door.
        bool thawed = Did("latch");
        var tread = _m.Put(new WeighPlate { Name = "BellowsTread", Needs = 3, Size = 1.6f }, V(50.2f, 0, -2.6f));
        var bag = _m.Put(new Node3D { Name = "Bellows" }, V(51.8f, .5f, -3.6f));
        bag.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { Paint.Block(V(0, .34f, 0), V(1.3f, .09f, .8f), Mason.Oak, rough: .006f); for (int i = 0; i < 4; i++) Paint.Block(V(0, .03f + i * .08f, 0), V(1.24f - .1f * (i % 2), .07f, .76f - .1f * (i % 2)), Leather * (i % 2 == 0 ? 1f : .7f), rough: .01f); }) });
        Paint.Block(V(51.8f, 0, -3.6f), V(1.4f, .5f, .9f), Mason.Oak * .8f, rough: .01f);
        _m.Solid(V(51.8f, 0, -3.6f), V(1.4f, .9f, .9f));
        Pipe(Mason.Copper, .16f, V(51, 3.4f, -5.2f), V(48.6f, 3.4f, -5.2f), V(48.6f, 5.4f, -5.2f), V(48.6f, 5.4f, 0));
        _m.Put(new Blast { Name = "DoorVent", On = () => tread.Down, Aims = new[] { V(-2.4f, -2.8f, 0) }, Wide = 2.2f, Size = .9f }, V(48.6f, 4.7f, 0));
        _watch += () =>
        {
            float want = tread.Down ? .55f : 1f, dt = 1f / Engine.PhysicsTicksPerSecond;
            bag.Scale = V(1, MoveToward(bag.Scale.Y, want, dt * 1.8f), 1);
            fire.LightEnergy = MoveToward(fire.LightEnergy, tread.Down ? 4f : 1.5f, dt * 5f);
        };
        var door = Door("LatchGate", V(45.5f, 0, 0), true, thawed);
        var ice = Ice("LatchIce", V(46.15f, 0, 0), 0, thawed, true, 3f, () =>
        {
            for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) Paint.Boulder(V(0, .4f + j * .86f, -1.44f + i * .72f), Paint.Range(.5f, .66f), Colors.White, .92f, 0f, 3, 8, true);
        }, new[] { V(0, 2f, 0), V(0, 1f, 0) }, (new BoxShape3D { Size = V(.7f, 4.2f, 3.4f) }, V(0, 2.1f, 0)));
        ice.Melted += () => { Mark("latch"); door.Open(); Music.Sting("solved"); };
        // The table with the cups, a bed, shelves.
        Paint.Block(V(56.6f, .74f, 4.2f), V(2f, .12f, 1.1f), Mason.Oak, rough: .008f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(V(56.6f + s * .8f, 0, 4.2f), V(.14f, .75f, .9f), Tar, rough: .006f);
        _m.Solid(V(56.6f, 0, 4.2f), V(2f, .86f, 1.1f));
        Paint.Shaft(V(56.2f, .86f, 4.1f), V(56.2f, 1.04f, 4.1f), .075f, .1f, Robe * .9f, 10);
        Paint.Shaft(V(56.2f, 1.035f, 4.1f), V(56.2f, 1.04f, 4.1f), .085f, .085f, Leather * .6f, 10);
        Paint.Shaft(V(56.9f, .86f, 4.3f), V(56.9f, 1.04f, 4.3f), .1f, .075f, Dressed, 10);
        Mist_(V(56.2f, 1.1f, 4.1f), .04f, 6, .34f);
        _m.Put(new Sight { Name = "TableSight", Words = CupWords, Near = 1.7f }, V(56.6f, .4f, 3.2f));
        if (!thawed) _m.Put(new Sight { Name = "FrostSight", Words = FrostWords, Near = 1.8f }, V(47.6f, .3f, .9f));
        Paint.Block(V(48.4f, .3f, 4.9f), V(2.6f, .24f, 1.3f), Mason.Oak * .8f, rough: .01f);
        Paint.Block(V(48.4f, .54f, 4.9f), V(2.4f, .16f, 1.2f), Robe * .5f, rough: .03f);
        foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) Paint.Shaft(V(48.4f + s * 1.14f, 0, 4.9f + e * .5f), V(48.4f + s * 1.14f, .32f, 4.9f + e * .5f), .06f, .1f, Mason.Oak * .7f, 8);
        _m.Solid(V(48.4f, 0, 4.9f), V(2.6f, .7f, 1.3f));
        for (int i = 0; i < 6; i++) { Paint.Shaft(V(57.4f + i * .34f, 1.7f, -5.7f), V(57.4f + i * .34f, 2.9f + .2f * (i % 2), -5.8f), .03f, .025f, Mason.Pine, 5); Paint.Block(V(57.4f + i * .34f, 2.86f + .2f * (i % 2), -5.8f), V(.2f, .16f, .1f), Mason.Iron, rough: .004f); }
        Drift(V(59.4f, 0, 1.9f), .7f);
        Drift(V(59.5f, 0, -2f), .55f);
        Lamps((V(56, 3f, 6), Vector3.Forward), (V(50, 3f, 6), Vector3.Forward));
        Jug(V(47, 0, 3.2f), true);
        Jug(V(58.8f, 0, -4.6f));
        _m.Close();
    }

    /// <summary>A thing made of ice, painted around its own origin.</summary>
    private IceSheet Ice(string name, Vector3 at, float yaw, bool gone, bool lasting, float thaw, Action draw, Vector3[] feels, params (Shape3D Shape, Vector3 At)[] bodies)
    {
        // Its look comes from a shader of its own, so only its shape is painted.
        var ice = new IceSheet { Name = name, Shape = _m.Loose(draw), Gone = gone, Lasting = lasting, Thaw = thaw, Feels = feels, Bodies = Array.ConvertAll(bodies, b => (b.Shape, new Transform3D(Basis.Identity, b.At))) };
        return _m.Put(ice, at, yaw);
    }

    private void Mist_(Vector3 at, float radius, int amount, float size, Color? tint = null)
    {
        var ramp = Casting.Steam();
        _m.Put(new CpuParticles3D
        {
            Amount = amount, Lifetime = 2.6f, Preprocess = 2.6f, ColorRamp = ramp, EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = radius, Direction = Vector3.Up, Spread = 12f, Gravity = Vector3.Up * .05f,
            InitialVelocityMin = .18f, InitialVelocityMax = .4f, ScaleAmountMin = .5f, ScaleAmountMax = 1.2f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 40f, Color = tint ?? Colors.White,
            Mesh = new QuadMesh { Size = Vector2.One * size, Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BillboardKeepScale = true, AlbedoTexture = Campfire.Puff } },
        }, at);
    }

    /// <summary>Snow that falls for a moment out of a chute.</summary>
    private CpuParticles3D Flurry(string name, Vector3 at, Vector3 box, float fall)
    {
        return _m.Put(new CpuParticles3D
        {
            Name = name, Emitting = false, Amount = 90, Lifetime = Sqrt(2f * fall / 9f), EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = box, Direction = Vector3.Down, Spread = 8f, Gravity = Vector3.Down * 8f, InitialVelocityMin = .6f, InitialVelocityMax = 2f,
            ScaleAmountMin = .5f, ScaleAmountMax = 1.4f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh = new QuadMesh { Size = Vector2.One * .16f, Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.95f, .97f, 1f, .9f), BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BillboardKeepScale = true, AlbedoTexture = Campfire.Puff } },
        }, at);
    }

    /// <summary>02: a broken stair. Metal into the form, snow on the metal, and then up over it.</summary>
    private void FirstCasting()
    {
        _m.Open("FirstCasting");
        const float bottom = -2.2f;
        _m.Shell(31, 45, bottom, 8, -7, 7, White, new Hole[] { new('E', 0, 3, 0, 4), new('W', 0, 3, Hall, 4) }, floor: Surface.Stone, floorTint: Cinder, level: 0f);
        _m.Frame(V(45, 0, 0), -Pi / 2f);
        _m.Frame(V(31, Hall, 0), Pi / 2f, sign: Ember);
        _m.Ledge(38.5f, 45, -7, 7, bottom, 0, tint: Flag);
        _m.Ledge(31, 34.5f, -7, 7, bottom, Hall, tint: Flag, rim: false);
        _m.Ledge(36.4f, 38.5f, -7, -6, bottom, 0, tint: Flag);
        _m.Stair(V(37.4f, bottom, -1.9f), V(37.4f, 0, -6f), 2f, tint: Rough);
        bool done = Did("step");
        // The form of clay between both banks, and the crucible over it.
        foreach (int s in new[] { -1, 1 }) { Paint.Block(V(36.5f, bottom, s * 1.78f), V(4f, 1.7f, .3f), Paint("a5795a"), rough: .02f); _m.Solid(V(36.5f, bottom, s * 1.78f), V(4f, 1.7f, .3f)); }
        for (int i = 0; i < 4; i++) Paint.Block(V(38f - i, bottom, 0), V(1f, 1.75f + i * .35f, 3.3f), Paint("a5795a") * Paint.Range(.86f, 1f), rough: .014f);
        var stair = new Casting
        {
            Name = "FirstStep", Way = Vector3.Left, Seconds = 2.2f, Cools = 1.8f, Now = done ? Casting.State.Firm : Casting.State.Empty,
            Shape = _m.Loose(() => { for (int i = 0; i < 4; i++) Paint.Block(V(1.5f - i, -.5f + i * .35f, 0), V(1f, .85f, 3.26f), Colors.White, rough: .006f); }),
            Bodies = new[] { (Slope(V(2.05f, 0, 0), V(-2.02f, Hall, 0), 3.26f, .8f), Transform3D.Identity) },
            Hot = new[] { new Aabb(V(-2, -.6f, -1.66f), V(4, 2.6f, 3.32f)) },
        };
        _m.Put(stair, V(36.5f, 0, 0));
        var pot = _m.Put(new Node3D { Name = "FirstPot" }, V(38.4f, 3.6f, 2.9f));
        pot.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { Paint.Shaft(V(0, -.5f, 0), V(0, .6f, 0), .5f, .74f, Mason.Iron, 14); Paint.Shaft(V(0, .6f, 0), V(0, .7f, 0), .8f, .8f, Mason.Copper, 14); Paint.Block(V(0, .48f, -.8f), V(.4f, .16f, .5f), Mason.Copper, rough: .004f); foreach (int s in new[] { -1, 1 }) Paint.Shaft(V(s * .74f, .2f, 0), V(s * 1.05f, .2f, 0), .09f, .09f, Bronze, 8); }) });
        pot.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .68f, BottomRadius = .68f, Height = .04f, Material = VaultKit.Pigment(VaultKit.Flame, 2.6f) }, Position = Up(.56f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(V(38.4f + s * 1.02f, 3.8f, 2.9f), V(38.4f + s * 1.02f, 8f, 2.9f), .04f, .04f, Mason.Iron, 6);
        // The chute under the ceiling.
        Paint.Block(V(36.5f, 7f, 0), V(3.4f, 1f, 3f), Mason.Iron, rough: .01f, taper: -.2f);
        Drops(V(35, 7f, 1.4f), V(38, 7f, 1.4f), 9, .7f);
        var snow = Flurry("StepSnow", V(36.5f, 6.9f, 0), V(1.6f, .1f, 1.3f), 6.4f);
        float left = 0f;
        void Tilt(float to) => CreateTween().TweenProperty(pot, "rotation:x", to, .7f).SetTrans(Tween.TransitionType.Quad);
        Crank("StepTip", V(41, 0, 4.4f), Lang.Key("Tip the crucible"), () =>
        {
            Tilt(.95f);
            var back = CreateTween();
            back.TweenInterval(.5f);
            back.TweenCallback(Callable.From(stair.Pour));
            back.TweenInterval(2.4f);
            back.TweenCallback(Callable.From(() => Tilt(0f)));
        }).When = () => stair.Now == Casting.State.Empty;
        Crank("StepChute", V(41, 0, -4.4f), Lang.Key("Open the snow chute"), () =>
        {
            left = 2.2f;
            Sfx.Play("snow_fall", V(36.5f, 5, 0));
            if (stair.Now == Casting.State.Empty) Overlay.Whisper("Snow in an empty form. It melts and runs away.");
            else if (stair.Now == Casting.State.Molten && !stair.Full) Overlay.Whisper("Too early. What has not run to the end runs back.");
            stair.Quench();
        }).When = () => left <= 0f && stair.Now != Casting.State.Firm;
        stair.Firmed += () => { Mark("step"); Music.Sting("solved"); };
        _watch += () => { left -= 1f / Engine.PhysicsTicksPerSecond; snow.Emitting = left > .4f; };
        _m.Put(new Sight { Name = "StepSight", Words = StepWords, Near = 1.7f }, V(39.4f, .3f, 2.4f));
        for (int i = 0; i < 5; i++) Paint.Boulder(V(35.4f + i * .3f, bottom, 4f + i * .5f), Paint.Range(.2f, .5f), Coal * 1.4f, .7f, 0f, 2, 7);
        Lamps((V(45, 3.2f, 3.6f), Vector3.Left), (V(45, 3.2f, -3.6f), Vector3.Left));
        Frostlight(V(31, 4.6f, 4), Vector3.Right);
        Frostlight(V(31, 4.6f, -4), Vector3.Right);
        Pall(V(39.6f, 6.4f, -6.94f), 0, 1.5f, 3.6f, Robe * .6f);
        Jug(V(44, 0, 6));
        Jug(V(44, 0, -6), true);
        Jug(V(32, Hall, 5.6f));
        Rest("StepRest", V(42.6f, 0, 0), Pi / 2f, V(4, 3, 6));
        _m.Close();
    }

    private Node3D _arm, _frostBucket, _metalBucket;
    private Gate _railGate, _coldGate, _heatGate;
    private Hoist _cage;

    /// <summary>03: the hall in the middle. A cold stair and a hot one, a balance with two buckets, and behind the rail somebody at work.</summary>
    private void TwoChimneys()
    {
        _m.Open("TwoChimneys");
        _m.Shell(8, 30, Hall, 12, -13, 13, White, new Hole[] { new('E', 0, 3, Hall, 4), new('W', 0, 3, Hall, 4), new('N', 12, 3, Hall, 4), new('N', 26, 3, Hall, 4), new('S', 12, 3, Hall, 4), new('S', 26, 3, Hall, 4) }, ground: false);
        _m.Slab(7.5f, 30.5f, -13.5f, 13.5f, Hall, 1f, Surface.Flags, Flag, new Pit(17, 20, 8, 11));
        _m.Frame(V(30, Hall, 0), -Pi / 2f);
        _m.Frame(V(8, Hall, 0), Pi / 2f, sign: Robe);
        foreach (float x in new[] { 12f, 26f }) { _m.Frame(V(x, Hall, -13), 0, sign: Icy); _m.Frame(V(x, Hall, 13), Pi, sign: Ember); }
        _railGate = Door("RailGate", V(7.5f, Hall, 0), true, Did("cold") && Did("hot"), Gate.Make.Grille);
        _coldGate = Door("ColdGate", V(26, Hall, -13.5f), false, Did("cold"));
        _heatGate = Door("HeatGate", V(26, Hall, 13.5f), false, Did("hot"));
        // Two chimneys: one breathes snow, the other sparks.
        Stack(V(10.6f, Hall, -10.4f), 1.7f, 10.6f);
        Stack(V(10.6f, Hall, 10.4f), 1.7f, 10.6f);
        foreach (int s in new[] { -1, 1 })
        {
            // A pipe along the wall leads from the door of its side to the spout over the bucket.
            var tint = s < 0 ? Paint("8fb2c4") : Mason.Copper;
            Pipe(tint, .3f, V(18, 9.4f, s * 12.6f), V(18, 9.4f, s * 9f), V(9.4f, 9.4f, s * 6.2f), V(9.4f, 8.6f, s * 6.2f));
            if (s < 0) Drops(V(17.6f, 9.1f, -9.2f), V(9.8f, 9.1f, -6.4f), 26, .8f);
        }
        // The balance over the door.
        var hub = V(9.2f, 7.6f, 0);
        Paint.Block(V(8.4f, 6.4f, 0), V(.9f, 1.4f, 1.3f), Dressed * .8f, rough: .014f);
        Paint.Shaft(V(8.2f, 7.6f, 0), V(9.8f, 7.6f, 0), .16f, .16f, Mason.Iron, 10);
        _arm = _m.Put(new Node3D { Name = "Balance" }, hub);
        _arm.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { Paint.Beam(V(0, 0, -6.4f), V(0, 0, 6.4f), .3f, .4f, Mason.Oak, Vector3.Right); Paint.Shaft(V(-.2f, 0, 0), V(.24f, 0, 0), .5f, .5f, Bronze, 16); foreach (int s in new[] { -1, 1 }) Paint.Shaft(V(-.2f, 0, s * 6.2f), V(.2f, 0, s * 6.2f), .24f, .24f, Mason.Iron, 12); }) });
        Node3D Bucket(string name, int s, bool full)
        {
            var bucket = _m.Put(new Node3D { Name = name }, V(9.2f, full ? 3.6f : 5.6f, s * 6.2f));
            bucket.AddChild(new MeshInstance3D
            {
                Mesh = _m.Loose(() =>
                {
                    Paint.Shaft(Vector3.Zero, Up(1f), .52f, .7f, s < 0 ? Mason.Oak : Mason.Iron, 14);
                    foreach (float y in new[] { .16f, .8f }) Paint.Shaft(Up(y), Up(y + .1f), .58f + y * .16f, .6f + y * .16f, s < 0 ? Mason.Iron : Mason.Copper, 14);
                    foreach (int e in new[] { -1, 1 }) Paint.Shaft(V(0, .95f, e * .68f), V(0, 1.9f, 0), .035f, .035f, Mason.Iron, 5);
                    Paint.Shaft(Up(1.9f), Up(8f), .035f, .035f, Mason.Iron, 5);
                    if (s < 0) for (int i = 0; i < 7; i++) Paint.Boulder(V(.3f * Cos(i * 2.4f), .92f + .1f * (i % 2), .3f * Sin(i * 2.4f)), .26f, Snow, .7f, 0f, 2, 7);
                }),
                VisibilityRangeEnd = 60f,
            });
            var load = new MeshInstance3D { Name = "Load", Mesh = new CylinderMesh { TopRadius = .62f, BottomRadius = .6f, Height = .1f, Material = VaultKit.Pigment(s < 0 ? new Color("e8f1fa") : VaultKit.Flame, s < 0 ? .1f : 2.4f) }, Position = Up(.95f), Visible = full, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            bucket.AddChild(load);
            return bucket;
        }
        _frostBucket = Bucket("SnowBucket", -1, Did("cold"));
        _metalBucket = Bucket("MetalBucket", 1, Did("hot"));
        _arm.Rotation = new Vector3(Did("cold") == Did("hot") ? 0f : Did("cold") ? .16f : -.16f, 0, 0);
        _m.Put(new Sight { Name = "BalanceSight", Words = BalanceWords, Near = 2.4f }, V(10.4f, Hall + .3f, 2.6f));

        // The service cage. It stays up until somebody has cast a handle for it.
        _m.Box(16.5f, 17, -1, Hall - 1f, 7.5f, 11.5f, Surface.Stone, Rough, "Walls", "E");
        _m.Box(20, 20.5f, -1, Hall - 1f, 7.5f, 11.5f, Surface.Stone, Rough, "Walls", "W");
        _m.Box(17, 20, -1, Hall - 1f, 7.5f, 8, Surface.Stone, Rough, "Walls", "S");
        _m.Box(17, 20, -1, Hall - 1f, 11, 11.5f, Surface.Stone, Rough, "Walls", "N");
        var deck = _m.Loose(() =>
        {
            Paint.Block(V(0, -.3f, 0), V(2.9f, .3f, 2.9f), Mason.Iron * 1.2f, rough: .006f);
            for (int i = 0; i < 6; i++) Paint.Block(V(-1.2f + i * .48f, -.02f, 0), V(.4f, .03f, 2.7f), Mason.Oak * Paint.Range(.8f, 1f), rough: .004f);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { Paint.Shaft(V(a * 1.36f, 0, b * 1.36f), V(a * 1.36f, 2.7f, b * 1.36f), .05f, .05f, Mason.Iron, 6); Paint.Shaft(V(a * 1.36f, 2.7f, b * 1.36f), V(0, 3.3f, 0), .04f, .04f, Mason.Iron, 6); }
        });
        _cage = _m.Put(new Hoist { Name = "Cage", Rise = Hall - Shop, Seconds = 5.5f, Wheel = 6f, Weight = V(-.9f, 50f, 0), LowerStone = V(2.5f, 0, -2.4f), UpperStone = V(2.6f, Hall - Shop, -2.4f), Deck = deck, Stone = _m.Loose(() => Paint.Block(Vector3.Zero, V(.01f, .01f, .01f), Tar)), Held = !Did("handle"), Raised = true }, V(18.5f, Shop, 9.5f));
        VaultKit.Trigger(_m.Room, new BoxShape3D { Size = V(2.6f, 2, 2.6f) }, V(18.5f, Hall + 1f, 9.5f)).BodyEntered += _ => { if (_cage.Held) Overlay.Whisper("The cage does not move. Its crank has no handle, only a square hole where one belongs."); };

        // A round floor of iron and brass between the doors.
        Paint.Ring(V(19, Hall + .012f, 0), 5.4f, .18f, Bronze, 60);
        Paint.Ring(V(19, Hall + .012f, 0), 4.8f, .06f, Mason.Iron, 60);
        for (int i = 0; i < 5; i++) { float a = -Pi / 2f + i * Tau / 5f; Paint.At = new Transform3D(new Basis(Vector3.Up, -a), V(19, Hall + .014f, 0) + Radial(a) * 4f); Paint.Ring(Vector3.Zero, .5f, .5f, Night, 16); Paint.Ring(Up(.004f), .4f, .4f, TheSink.Signs[i].SrgbToLinear() * (i == 4 ? 1f : .45f), 14); Paint.At = Transform3D.Identity; }
        for (int i = 0; i < 4; i++) Paint.Beam(V(8, 11.6f, -9.6f + i * 6.4f), V(30, 11.6f, -9.6f + i * 6.4f), .5f, .6f, Tar);
        Frostlight(V(18, 4.6f, -13), Vector3.Back, 11f);
        Frostlight(V(30, 4.8f, -7), Vector3.Left, 11f);
        Lamps((V(18, 4.6f, 13), Vector3.Forward), (V(30, 4.8f, 7), Vector3.Left));
        _m.Window(V(29.98f, 7.2f, 0), -Pi / 2f, 3.2f, 3.4f);
        _m.Shine(V(28, 11, 0), V(17, Hall, 0), 34f, 6f, new Color(.86f, .92f, 1f), 2f);
        foreach (int s in new[] { -1, 1 }) Pall(V(20.6f, 8.6f, s * 12.94f), s < 0 ? 0 : Pi, 1.8f, 4.6f, s < 0 ? Paint("4e6a86") : Paint("8a3d24"));
        for (int i = 0; i < 6; i++) Drift(V(14f + i * 1.9f, Hall, -12.2f), Paint.Range(.3f, .7f));
        Jug(V(29, Hall, -11.6f), true);
        Jug(V(29, Hall, 11.6f));
        Jug(V(28.2f, Hall, 12.2f), true);
        _m.Put(new ArrowRack { Fills = 30 }, V(29.2f, Hall, 3.4f), -Pi / 2f);
        Rest("HallRest", V(23, Hall, 0), Pi / 2f, V(5, 3, 8));
        _m.Close();
    }

    /// <summary>One of the buckets has been filled: it goes down, a door opens, and with both of them the rail as well.</summary>
    private void Filled(bool cold)
    {
        var bucket = cold ? _frostBucket : _metalBucket;
        bucket.GetNode<Node3D>("Load").Visible = true;
        bool both = Did("cold") && Did("hot");
        var sink = CreateTween();
        sink.TweenProperty(bucket, "position:y", 3.6f, 2.4f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        sink.Parallel().TweenProperty(_arm, "rotation:x", both ? 0f : cold ? .16f : -.16f, 2.4f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        (cold ? _coldGate : _heatGate).Open();
        if (!both) { Music.Sting("solved"); return; }
        sink.TweenCallback(Callable.From(() => { _railGate.Open(); Music.Sting("solved"); Overlay.Whisper("Both buckets hang low. In the hall a rail has gone down into the floor."); }));
    }
}
