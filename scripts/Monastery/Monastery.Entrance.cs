using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Dungeon;
using HeroQuest.Weights;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Monastery;

// 01 Broken stair, 02 Bare feet, 03 Hanging refectory.
public partial class Monastery
{
    /// <summary>A stone can stand in for a person: it holds down the plate that lets the stair come down.</summary>
    private void BrokenStair()
    {
        _m.Open("Stair");
        _m.Shell(28, 52, 4, 19, -4, 4, Lime, new Hole[] { new('W', 0, 3, 8, 4), new('E', 0, 3, 12, 4) }, level: 8);
        _m.Ledge(43, 52, -4, 4, 4, 12, sides: "W");
        _m.Ledge(28, 34, -4, 4, 4, 8, sides: "E");
        _m.Holds(V(43, 4, 2.4f), Vector3.Left, 2f, 8f);
        _m.Frame(V(52, 12, 0), -Pi / 2f, sign: Teal);
        _m.Frame(V(28, 8, 0), Pi / 2f);
        // Outside is daylight. The step into it leads back to the island.
        _m.Box(52.5f, 54.5f, 11, 12, -2, 2, Surface.Flags, Pale, "Floors", "T");
        _m.Put(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(4.4f, 4.6f), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, .95f, .82f) * 1.5f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V(54.2f, 14.1f, 0), -Pi / 2f);
        _m.Put(new Portal { Name = "WayOut", Scene = Outside, Arrival = "MonasteryDoor", Size = new Vector3(1, 4, 3) }, V(53.3f, 12, 0));
        _m.Put(new ArrivalPoint { Name = "Entrance" }, V(49.6f, 12.05f, 0), Pi / 2f);
        _m.Shine(V(51.4f, 16.6f, 0), V(38, 8, 0), 34f, 5f, fog: 2f);
        _m.Sconce(V(31, 11, -4), Vector3.Back);
        _m.Sconce(V(31, 11, 4), Vector3.Forward);
        _m.Sconce(V(45, 14.6f, -4), Vector3.Back, 7f, 1.1f);

        // The stair hangs on a hinge at its foot. It is painted as it lies.
        const float run = 9f, rise = 4f;
        var steps = _m.Loose(() =>
        {
            for (int i = 0; i < 20; i++)
            {
                float x = (i + .5f) * run / 20f, y = (i + 1) * rise / 20f;
                Paint.Block(V(x, y - .16f, 0), V(run / 20f + .04f, .15f, 2.3f), Oak * Paint.Range(.86f, 1.08f), rough: .006f);
            }
            foreach (int s in new[] { -1, 1 })
            {
                Paint.Beam(V(-.1f, -.16f, s * 1.05f), V(run, rise - .2f, s * 1.05f), .22f, .36f, Tar);
                Paint.Beam(V(run - .5f, rise - .35f, s * 1.2f), V(run + .1f, rise - .1f, s * 1.2f), .14f, .4f, Copper);
            }
        });
        float step = .1f;
        var hull = new List<Vector3>();
        foreach (int s in new[] { -1, 1 }) hull.AddRange(new[] { V(0, step * .4f, s * 1.15f), V(run, rise, s * 1.15f), V(0, -.35f, s * 1.15f), V(run, rise - .4f, s * 1.15f) });
        var stair = _m.Put(new WeightBridge { Name = "HangingStair", Model = steps, Hull = hull.ToArray(), Raised = .92f, Long = run, Wide = 2.3f, Climb = rise, StartDown = Did("stair") }, V(34, 8, 0));
        // Ropes from the ceiling lead to a wheel, and from there to the plate.
        foreach (int s in new[] { -1, 1 })
        {
            _m.Wheel(V(41.4f, 18.4f, s * 1.3f), Vector3.Back, .42f);
            _m.Line(Copper, .035f, 0f, V(41.4f, 18.8f, s * 1.3f), V(45, 18.8f, -3.4f), V(45, 12.1f, -3.4f));
        }
        Paint.Beam(V(41.4f, 18.6f, -4), V(41.4f, 18.6f, 4), .3f, .34f, Tar);

        var plate = _m.Put(new WeighPlate { Name = "StairPlate", Needs = 2, Pressed = Did("stair") }, V(45.6f, 12, -2.1f));
        plate.Moved += stair.Set;
        stair.Landed += () =>
        {
            RollingBowl();
        };
        // The stair counts as mended once somebody has come down while nobody stood on the plate.
        VaultKit.Trigger(_m.Room, new BoxShape3D { Size = V(4, 3, 6) }, V(30, 9.5f, 0)).BodyEntered += _ =>
        {
            if (!Did("stair") && stair.Down) Mark("stair");
        };
        Load("StairStone", Weights.Load.Stone, V(47.4f, 12, 2.7f));
        _m.Put(new Tablet { Name = "StairWord", Text = "The studs say how heavy a thing is, and how much a plate asks for. You weigh three." }, V(50.2f, 12, -3.2f), .4f);
        foreach (var (x, z) in new[] { (50.8f, 3.2f), (51.2f, 2.5f) }) _m.Put(new Urn(), V(x, 12, z));
        Barrel(V(29, 8, 3.2f));
        Barrel(V(29.7f, 8, -3.3f), .8f);
        Sack(V(30.4f, 8, 3.3f));
        // What came down with the old steps lies in the pit.
        for (int i = 0; i < 16; i++) Paint.Boulder(V(Paint.Range(35, 41.5f), 4.1f, Paint.Range(-3.4f, 1.4f)), Paint.Range(.25f, .6f), Slate * Paint.Range(.8f, 1.1f), .7f, 0f, 2, 7);
        for (int i = 0; i < 5; i++) Paint.Beam(V(Paint.Range(35, 41), 4.2f, Paint.Range(-3, 1)), V(Paint.Range(35, 41), Paint.Range(4.3f, 5f), Paint.Range(-3, 1)), .24f, .14f, Oak * .8f);
        _m.Close();
    }

    private bool _rolled;
    /// <summary>A bowl that somebody left on the stair rolls ahead, down to the door.</summary>
    private void RollingBowl()
    {
        if (_rolled) return;
        _rolled = true;
        var paint = new Painter(5);
        paint.Shaft(Up(-.07f), Up(.07f), .1f, .2f, Paint("c98a5a"), 14);
        paint.Ring(Up(.072f), .17f, .17f, Ink, 14);
        var bowl = new Node3D { Position = V(42.8f, 12.25f, .4f), Rotation = new Vector3(Pi / 2f, 0, 0) };
        bowl.AddChild(new MeshInstance3D { Mesh = paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") }) });
        GetNode("Stair").AddChild(bowl);
        var tween = CreateTween();
        var spin = CreateTween();
        spin.TweenProperty(bowl, "rotation:z", 34f, 4.6f).SetTrans(Tween.TransitionType.Quad);
        tween.TweenProperty(bowl, "position", V(34, 8.24f, .2f), 1.9f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.Parallel().TweenCallback(Callable.From(() => { Sfx.Play("stone_knock", V(40, 11, 0), -8f, 1.8f); })).SetDelay(.5f);
        tween.Parallel().TweenCallback(Callable.From(() => { Sfx.Play("stone_knock", V(36, 9, 0), -7f, 1.9f); })).SetDelay(1.3f);
        tween.TweenProperty(bowl, "position", V(27.2f, 8.2f, -.9f), 2.6f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(bowl, "rotation:x", 0f, .5f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(bowl, "position:y", 8.08f, .5f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
    }

    /// <summary>Three and two make five: what the hero carries counts as well.</summary>
    private void BareFeet()
    {
        _m.Open("BareFeet");
        _m.Shell(14, 27, 8, 14, -5, 5, Lime, new Hole[] { new('E', 0, 3, 8, 4), new('W', 0, 3, 8, 4) });
        _m.Frame(V(27, 8, 0), -Pi / 2f);
        _m.Frame(V(14, 8, 0), Pi / 2f, sign: Gold);
        var door = Door("FeetDoor", V(13.5f, 8, 0), true, Did("door"));
        var plate = _m.Put(new WeighPlate { Name = "FeetPlate", Needs = 5, Stays = true, Pressed = Did("door") }, V(19.6f, 8, 0));
        plate.Moved += down => { if (!down) return; door.Open(); Mark("door"); Music.Sting("solved"); };
        _m.Line(Copper, .035f, 0f, V(18.2f, 8.05f, 0), V(14.3f, 8.05f, 0));
        Load("FeetStone", Weights.Load.Stone, V(24.4f, 8, 3.4f));
        // Footprints in the dust, and shoes in a row: guests went in barefoot.
        for (int i = 0; i < 9; i++)
        {
            float x = 26.2f - i * .78f, z = (i % 2 == 0 ? .17f : -.17f);
            Paint.Ring(V(x, 8.008f, z), .1f, .1f, Slate * .8f, 9);
            Paint.Ring(V(x - .16f, 8.009f, z), .075f, .075f, Slate * .8f, 8);
            for (int k = 0; k < 4; k++) Paint.Ring(V(x - .27f + Abs(k - 1.5f) * .02f, 8.009f, z + (k - 1.5f) * .045f), .02f, .02f, Slate * .8f, 6);
        }
        foreach (int s in new[] { -1, 1 })
        {
            float z = s * 4.6f;
            Paint.Block(V(20.5f, 8.36f, z), V(9.4f, .12f, .5f), Oak, rough: .006f);
            for (int i = 0; i < 6; i++) Paint.Block(V(16.2f + i * 1.72f, 8, z), V(.14f, .38f, .42f), Tar, rough: .004f);
            _m.Solid(V(20.5f, 8, z), V(9.4f, .48f, .5f));
            for (int i = 0; i < 8; i++)
            {
                if (Paint.Range(0, 1) < .2f) continue;
                var at = V(16.8f + i * 1.05f, 8.02f, z - s * .1f);
                var hide = Paint(i % 3 == 0 ? "6b4a34" : i % 3 == 1 ? "8a6242" : "4c4340");
                foreach (int k in new[] { -1, 1 })
                {
                    Paint.Block(at + V(k * .1f, 0, -s * .1f), V(.13f, .1f, .32f), hide, rough: .01f);
                    Paint.Block(at + V(k * .1f, .08f, s * .02f), V(.13f, .16f, .15f), hide * .9f, rough: .01f);
                }
            }
            Paint.Beam(V(15.4f, 10.7f, s * 4.93f), V(25.6f, 10.7f, s * 4.93f), .1f, .08f, Copper);
            for (int i = 0; i < 7; i++) Paint.Shaft(V(16f + i * 1.5f, 10.7f, s * 4.9f), V(16f + i * 1.5f, 10.76f, s * 4.72f), .03f, .025f, Iron, 5);
        }
        _m.Banner(V(16, 13.2f, -4.95f), 0, 1.2f, 2.3f, Teal);
        _m.Banner(V(25, 13.2f, -4.95f), 0, 1.2f, 2.3f, Red);
        _m.Banner(V(16, 13.2f, 4.95f), Pi, 1.2f, 2.3f, Red);
        _m.Banner(V(25, 13.2f, 4.95f), Pi, 1.2f, 2.3f, Teal);
        _m.Lantern(V(20.5f, 11.9f, 0), 2.1f, 11f, 2.1f);
        for (int i = 0; i < 4; i++) Paint.Beam(V(15.6f + i * 3.3f, 13.75f, -5), V(15.6f + i * 3.3f, 13.75f, 5), .3f, .4f, Tar);
        _m.Put(new Tablet { Name = "FeetWord", Text = "Guests leave their shoes. Whoever carries something may bring it in." }, V(22.6f, 8, -3.4f), 0);
        _m.Close();
    }

    private Hoist _hoist;

    /// <summary>The middle of the house. Three floors of galleries around a hall that hangs from one rope.</summary>
    private void Refectory()
    {
        _m.Open("Refectory");
        _m.Shell(-13, 13, 0, 33, -11, 11, Lime, new Hole[]
        {
            new('E', 0, 3, Sill, 4), new('E', 8.7f, 3, Rafters, 4), new('S', -9.5f, 3, 0, 4), new('S', 6, 3, 0, 4), new('N', -9, 3, 0, 4), new('N', 6.5f, 3, Sill, 4), new('N', -9, 3, Rafters, 4),
            new('W', 0, 3, 0, 4), new('W', 0, 6, 7.2f, 4), new('W', 0, 5, Rafters, 6), new('S', 7.5f, 6, 29f, 3f),
        });
        foreach (var (at, yaw, sign) in new (Vector3, float, Color?)[]
        {
            (V(13, Sill, 0), -Pi / 2f, null), (V(13, Rafters, 8.7f), -Pi / 2f, null), (V(-9.5f, 0, 11), Pi, Paint("d9a35a")), (V(6, 0, 11), Pi, null), (V(-9, 0, -11), 0, Paint("cfd9dc")),
            (V(6.5f, Sill, -11), 0, null), (V(-9, Rafters, -11), 0, null), (V(-13, 0, 0), Pi / 2f, Teal),
        }) _m.Frame(at, yaw, sign: sign);

        // The gallery at the door: along the east wall, and an arm to the west in the north.
        _m.Gallery(9, 13, -11, 11, Sill, Surface.PlanksZ, "NSW");
        _m.Gallery(4, 9, -11, -7.2f, Sill, Surface.PlanksX, "SW");
        _m.Rail(V(9.1f, Sill, -7.2f), V(9.1f, Sill, 8.2f));
        _m.Rail(V(4.2f, Sill, -7.3f), V(9.1f, Sill, -7.3f));
        _m.Stair(V(-5, 0, 9.7f), V(9, Sill, 9.7f), 2.5f, open: true, wood: true);
        _m.Rail(V(9.1f, Sill, 8.2f), V(9.1f, Sill, 8.3f));
        // Under the rafters: west, north, and a strip in the east. A gap in the north lets the hoist and its stone through.
        _m.Gallery(-13, -9, -7, 11, Rafters, Surface.PlanksZ, "SE");
        _m.Gallery(-13, -2.4f, -11, -7, Rafters, Surface.PlanksX, "SE");
        _m.Gallery(-2.4f, 3.95f, -11, -9.85f, Rafters, Surface.PlanksX, "S");
        _m.Gallery(3.95f, 13, -11, -7, Rafters, Surface.PlanksX, "SW");
        _m.Gallery(9.5f, 13, -7, 11, Rafters, Surface.PlanksZ, "SW");
        _m.Rail(V(-9.1f, Rafters, 10.8f), V(-9.1f, Rafters, -7.1f));
        _m.Rail(V(-9.1f, Rafters, -7.1f), V(-2.5f, Rafters, -7.1f));
        _m.Rail(V(4.1f, Rafters, -7.1f), V(9.6f, Rafters, -7.1f));
        _m.Rail(V(9.6f, Rafters, -7.1f), V(9.6f, Rafters, 10.8f));
        // Pillars carry both galleries.
        foreach (float z in new[] { -7.4f, 2.6f, 8f })
        {
            _m.Pillar(9.4f, z, 0, Sill - .5f);
            Paint.Beam(V(9.4f, Sill - 1.6f, z), V(11.4f, Sill - .5f, z), .2f, .22f, Tar);
        }
        _m.Pillar(4.4f, -7.5f, 0, Sill - .5f);
        foreach (float z in new[] { -7.3f, -1f, 5f, 10.6f }) Paint.Beam(V(-13, Rafters - 2.8f, z), V(-9.2f, Rafters - .5f, z), .26f, .3f, Tar);
        foreach (float x in new[] { -9f, -3f, 4.6f, 9.4f }) Paint.Beam(V(x, Rafters - 2.8f, -11), V(x, Rafters - .5f, -7.2f), .26f, .3f, Tar);
        foreach (float z in new[] { -4f, 2f, 8f }) Paint.Beam(V(13, Rafters - 2.8f, z), V(9.7f, Rafters - .5f, z), .26f, .3f, Tar);

        // The roof: great beams, and the wheel over the hall.
        for (int i = 0; i < 7; i++)
        {
            float x = -11.4f + i * 3.8f;
            Paint.Beam(V(x, 32.4f, -11), V(x, 32.4f, 11), .55f, .7f, Tar);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(V(x, 28.6f, s * 11), V(x, 32.2f, s * 7f), .4f, .45f, Tar);
        }
        const float middle = -1.25f;
        Paint.Beam(V(-13, 31.6f, 0), V(13, 31.6f, 0), .8f, .8f, Oak);
        _m.Wheel(V(middle, 30.6f, 0), Vector3.Back, 1.15f);
        foreach (int s in new[] { -1, 1 }) Paint.Beam(V(middle, 32, s * .4f), V(middle, 30.4f, s * .4f), .3f, .14f, Copper, Vector3.Right);

        // Two brake cables come out of the kitchen and the laundry, run up the walls and hold the wheel. Their signs are at both ends.
        foreach (int s in new[] { -1, 1 })
        {
            float z = s * 10.7f;
            var sign = s > 0 ? Paint("d9a35a") : Paint("cfd9dc");
            _m.Line(Copper, .06f, 0f, V(s > 0 ? 11.8f : 11.8f, s > 0 ? 3f : 12.4f, s * 11), V(11.8f, 27.2f, z));
            _m.Wheel(V(11.8f, 27.2f, z - s * .3f), Vector3.Right, .45f);
            _m.Line(Copper, .06f, .8f, V(11.5f, 27.6f, z - s * .3f), V(middle + .9f, 30.9f, s * .25f));
            Paint.At = new Transform3D(new Basis(Vector3.Right, s > 0 ? -Pi / 2f : Pi / 2f), V(11.8f, 24.6f, z));
            Paint.Ring(Up(.05f), .5f, .5f, Ink, 18);
            Paint.Ring(Up(.06f), .46f, .06f, Gold, 20);
            Paint.Ring(Up(.065f), .3f, .3f, sign, 10);
            Paint.At = Transform3D.Identity;
        }
        // The same rope holds the door in the west.
        _m.Line(Copper, .06f, 0f, V(-12.7f, 4.4f, 0), V(-12.7f, 6.4f, 0));
        foreach (int s in new[] { -1, 1 }) _m.Line(Copper, .045f, 0f, V(-12.7f, 6.4f, 0), V(-12.6f, 7.4f, s * 3.3f), V(-12.6f, 28f, s * 3.3f), V(middle - 1f, 31f, s * .3f));
        _west = Door("WestDoor", V(-13.5f, 0, 0), true, Did("hall"));
        // Bars in the window over the door. Behind them hangs a wing.
        Bars(V(-13.5f, 7.2f, 0), 6f, 4f, true);

        _hall = _m.Put(new HangingHall { Name = "Hall", Wheel = V(middle, 30.6f, 0), South = !Did("brake_kitchen") && !Did("hall"), North = !Did("brake_laundry") && !Did("hall") }, V(middle, Over ? HallEnd : Did("hall") ? HallLow : HallHigh, 0));

        // The hoist between the gallery at the door and the rafters. It hangs above until somebody lets it down.
        var deck = _m.Loose(() =>
        {
            for (int i = 0; i < 6; i++) Paint.Beam(V(-1.5f, -.06f, -1.25f + i * .5f), V(1.5f, -.06f, -1.25f + i * .5f), .48f, .12f, Pine * Paint.Range(.8f, 1.05f));
            foreach (int s in new[] { -1, 1 })
            {
                Paint.Beam(V(s * 1.4f, -.2f, -1.5f), V(s * 1.4f, -.2f, 1.5f), .2f, .2f, Tar);
                foreach (int e in new[] { -1, 1 }) Paint.Shaft(V(s * 1.42f, -.1f, e * 1.42f), Up(2.95f), .035f, .035f, Rope, 4);
            }
        });
        var weight = _m.Loose(() =>
        {
            Paint.Block(Vector3.Zero, V(1.4f, 1.3f, 1.4f), Slate, taper: .12f);
            foreach (float y in new[] { .2f, .95f }) Paint.Block(Up(y), V(1.46f, .16f, 1.46f), Copper, rough: .004f);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(V(s * .6f, 1.3f, 0), Up(2.05f), .09f, .09f, Iron);
        });
        _hoist = _m.Put(new Hoist { Name = "Hoist", Rise = Rafters - Sill, Seconds = 6f, Wheel = 5f, Weight = V(-3.7f, .1f, 0), LowerStone = V(2.5f, 0, -2.1f), UpperStone = V(2.6f, Rafters - Sill, -2.1f), Deck = deck, Stone = weight, Held = !Did("hoist"), Raised = true }, V(2.3f, Sill, -8.3f));
        var pin = _m.Put(new Brake { Name = "HoistPin", Does = Core.Lang.Key("Let the hoist down"), Sign = Teal, Released = Did("hoist") }, V(-4.6f, Rafters, -11), 0);
        pin.Let += () => { Mark("hoist"); _hoist.Held = false; _hoist.Go(false); };

        foreach (float z in new[] { -6f, 0f, 6f }) _m.Window(V(12.98f, 24.4f, z), -Pi / 2f, 1.7f, 5f);
        foreach (float z in new[] { -6.5f, 6.5f }) _m.Window(V(-12.98f, 25f, z), Pi / 2f, 1.5f, 4.4f);
        _m.Shine(V(12.2f, 30f, -5.4f), V(-6, 6, -1), 30f, 7f, fog: 2.4f);
        _m.Shine(V(12.2f, 30f, 5.4f), V(-5, 2, 5), 30f, 7f, fog: 2.4f);
        foreach (var at in new[] { V(13, 11.2f, -4.6f), V(13, 11.2f, 4.6f) }) _m.Sconce(at, Vector3.Left, 9f, 1.6f);
        _m.Sconce(V(-13, 3.4f, 4.4f), Vector3.Right, 9f, 1.6f);
        _m.Sconce(V(-13, 3.4f, -4.4f), Vector3.Right, 9f, 1.6f);
        _m.Sconce(V(1.4f, 3.6f, 11), Vector3.Forward, 8f, 1.3f);
        _m.Sconce(V(1.4f, 3.6f, -11), Vector3.Back, 8f, 1.3f);
        _m.Sconce(V(-13, 23.4f, 5f), Vector3.Right, 8f, 1.4f);
        _m.Sconce(V(-5.4f, 23.4f, -11), Vector3.Back, 8f, 1.4f);
        _m.Sconce(V(13, 23.4f, 4.4f), Vector3.Left, 8f, 1.4f);
        foreach (int s in new[] { -1, 1 })
        {
            _m.Banner(V(-4.4f, 18.6f, s * 10.95f), s < 0 ? 0 : Pi, 2.2f, 8.6f, s < 0 ? Teal : Red);
            _m.Banner(V(12.95f, 18.6f, s * 7.2f), -Pi / 2f, 1.6f, 6.4f, s < 0 ? Red : Teal);
        }
        // What a kitchen and a laundry leave standing about.
        foreach (var (x, z, k) in new[] { (12.2f, -10f, 1f), (11.2f, -10.3f, .85f), (12.3f, -8.8f, .8f), (-12.3f, 7.6f, 1f), (-12.2f, 9.8f, .9f) }) Barrel(V(x, 0, z), k);
        foreach (var (x, z, k) in new[] { (-6.4f, 10.4f, 1f), (-7.1f, 10.2f, .8f), (11.8f, 10f, 1f), (12.2f, 9f, .9f), (-5.9f, -10.3f, 1f) }) Sack(V(x, 0, z), k);
        Crate(V(-12.1f, 0, -8.8f), 1.1f, .1f);
        Crate(V(12.2f, 0, 1.6f), 1f, -.1f);
        foreach (var (x, y, z) in new[] { (12.4f, Sill, -10.4f), (12.4f, Sill, 5.4f), (-12.3f, 0f, -5.6f), (10.4f, 0f, 5.2f), (-12.4f, Rafters, 9.9f) }) _m.Put(new Urn(), V(x, y, z));
        Paint.Seal(V(middle, .012f, 0), 3.4f, false);
        Rest("RefectoryRest", V(11.2f, Sill, 0), Pi / 2f);
        if (Over) Rest("RaftersRest", V(-11, Rafters, 0), -Pi / 2f);
        _m.Close();
    }

    /// <summary>Iron bars in an opening. Hands and boots stop there, eyes and arrows do not.</summary>
    private void Bars(Vector3 foot, float wide, float high, bool across)
    {
        var body = new StaticBody3D { Name = "Bars", CollisionLayer = Combat.Layers.Grille, CollisionMask = 0 };
        body.AddToGroup("noclimb");
        _m.Put(body, foot);
        VaultKit.Box(body, across ? V(.2f, high, wide) : V(wide, high, .2f), Up(high / 2f));
        var along = across ? Vector3.Back : Vector3.Right;
        int n = RoundToInt(wide / .5f);
        for (int i = 0; i <= n; i++)
        {
            var at = foot + along * (wide * (i / (float)n - .5f));
            Paint.Shaft(at, at + Up(high), .04f, .04f, Iron, 6);
        }
        foreach (float y in new[] { .02f, .5f, .98f }) Paint.Beam(foot - along * wide / 2f + Up(y * high), foot + along * wide / 2f + Up(y * high), .1f, .08f, Iron);
    }
}
