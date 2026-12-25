using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Monastery;
using HeroQuest.Player;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Beneath;

// 01 Inside of the eyelid, 02 Foot bath, 03 Rim of the hollow, and the gallery that brings both arms back to it.
public partial class BeneathTheLand
{
    // [texts]
    private const string LashWords = "Five narrow stones across the way, and behind the bars five more. Over there nobody walks. The dust on them has been trodden down all the same.";
    private const string BathWords = "Two footprints in a stone that does not dry. They are not yours. They fit.";
    private const string RimWords = "Two vessels hang from one beam, and between them a cage. Salt has grown over the spout in the west. From the one in the east hangs a single drop of iron, and it is cold.";
    private const string HollowWords = "A door, far below. It is the same one that you came through, seen from the other side. There the eye is open.";
    // [/texts]

    /// <summary>01: five narrow stones, and five others that answer a moment later.</summary>
    private void InsideOfTheEyelid()
    {
        _m.Open("InsideOfTheEyelid");
        _m.Shell(-8, 8, 0, 8.4f, 40, 54, Stone, new Hole[] { new('S', 0, 3, 0, 4), new('N', 0, 3, 0, 4), new('W', 44, 3, 0, 4) }, floorTint: Flag);
        _m.Frame(V(0, 0, 54), Pi, sign: Sign(4).SrgbToLinear());
        _m.Frame(V(0, 0, 40), 0);
        _m.Frame(V(-8, 0, 44), Pi / 2f);
        _m.Shell(-1.8f, 1.8f, 0, 4.4f, 55, 57.6f, Rough, new Hole[] { new('N', 0, 3, 0, 4) }, Surface.Stone);
        _m.Put(new Portal { Name = "WayOut", Scene = Outside, Arrival = "SealLanding", Size = V(3, 4, 1) }, V(0, 0, 56.8f));
        _m.Put(new ArrivalPoint { Name = "Entrance" }, Door01, 0f);
        _seatDoor = Door("SeatDoor", V(-8.5f, 0, 44), true, Did("borrower"));
        // The lashes: one row to walk on, and one behind bars in the dark.
        var here = new Node3D[5];
        var there = new Node3D[5];
        float[] wait = new float[5];
        for (int i = 0; i < 5; i++)
        {
            float z = 50.2f - i * 1.7f;
            foreach (var (row, x) in new[] { (here, 0f), (there, 5.9f) })
            {
                var stone = new AnimatableBody3D { Name = $"{(row == here ? "Lash" : "Answer")}{i + 1}", CollisionLayer = Combat.Layers.World, CollisionMask = 0, SyncToPhysics = true };
                VaultKit.Box(stone, V(2.6f, .3f, .8f), Vector3.Down * .05f);
                stone.AddChild(new MeshInstance3D { Mesh = _m.Loose(() =>
                {
                    Paint.Block(Vector3.Down * .2f, V(2.6f, .3f, .8f), (row == here ? Dressed : Dusk * 1.5f), rough: .012f);
                    foreach (int s in new[] { -1, 1 }) Paint.Block(V(s * 1.12f, .08f, 0), V(.16f, .03f, .74f), Sign(i).SrgbToLinear() * (row == here ? .9f : .5f), rough: 0f);
                }) });
                row[i] = _m.Put(stone, V(x, .06f, z));
            }
        }
        Bars(V(4.2f, 0, 46.6f), 11f, 3.4f, true);
        Paint.Block(V(4.2f, 3.4f, 46.6f), V(.5f, 1.1f, 12.4f), Rough, rough: .02f);
        _m.Solid(V(4.2f, 3.4f, 46.6f), V(.5f, 5f, 12.4f));
        bool told = false;
        _watch += () =>
        {
            if (Hero(this) is not { } hero || hero.GlobalPosition.Z < 38f || hero.GlobalPosition.DistanceTo(V(0, 0, 47)) > 14f) return;
            for (int i = 0; i < 5; i++)
            {
                var at = hero.GlobalPosition - here[i].GlobalPosition;
                bool on = Abs(at.X) < 1.4f && Abs(at.Z) < .5f && at.Y < .5f && hero.IsOnFloor();
                if (on && here[i].Position.Y > .05f) Sfx.Play("stone_knock", here[i].GlobalPosition, -9f, 1f + .06f * i);
                here[i].Position = here[i].Position with { Y = MoveToward(here[i].Position.Y, on ? 0f : .06f, Step_ * .5f) };
                if (on) wait[i] = Max(wait[i], .001f);
                // Over there it takes a whole beat longer.
                if (wait[i] <= 0f) { there[i].Position = there[i].Position with { Y = MoveToward(there[i].Position.Y, .06f, Step_ * .2f) }; continue; }
                wait[i] += Step_;
                if (wait[i] < 1.1f) continue;
                if (there[i].Position.Y > .055f) { Sfx.Play("wet_step", there[i].GlobalPosition, 0f, .9f); if (!told && i > 1) { told = true; Overlay.Whisper("Five steps. And behind the bars, a moment later, five steps."); } }
                there[i].Position = there[i].Position with { Y = MoveToward(there[i].Position.Y, 0f, Step_ * .5f) };
                if (wait[i] > 1.5f && !on) wait[i] = 0f;
            }
        };
        _m.Put(new Sight { Name = "LashSight", Words = LashWords, Near = 1.8f }, V(3.2f, .3f, 47.4f));
        foreach (var (x, z) in new[] { (-6.4f, 52.4f), (-6.4f, 41.6f), (6.6f, 52.6f) }) { Paint.Shaft(V(x, 0, z), V(x, 1.1f, z), .5f, .06f, Dusk * 1.4f, 9); _m.Solid(V(x, 0, z), .42f, 1f); Drips(V(x, 8f, z), .12f, 3, 7f); }
        Stalactites(-7, 7, 41, 53, 8.4f, 26, 1.7f);
        Tendril(.24f, V(-8, 6.4f, 49.6f), V(-7.4f, 4.6f, 49), V(-7.7f, 2.4f, 49.6f), V(-7.2f, .2f, 48.8f));
        Glimmers((V(-8, 3.6f, 50), Vector3.Right), (V(-8, 3.6f, 41.4f), Vector3.Right), (V(2.9f, 3.8f, 54), Vector3.Forward));
        Glimmer(V(8, 3f, 46.6f), Vector3.Left, new Color("6a5cc0"), 7f, .8f);
        Jug(V(-7, 0, 47.4f), true);
        Jug(V(3f, 0, 41));
        _m.Close();
    }

    private Gate _seatDoor;

    /// <summary>02: the first wet stone keeps a gate up, and the second one takes it away again.</summary>
    private void FootBath()
    {
        _m.Open("FootBath");
        _m.Shell(-7, 7, 0, 7.4f, 31, 39, Stone, new Hole[] { new('S', 0, 3, 0, 4), new('N', 0, 3, 0, 4) }, floorTint: Flag);
        _m.Shell(-7, 7, 0, 7.4f, 21, 30, Stone, new Hole[] { new('S', 0, 3, 0, 4), new('N', 0, 3, 0, 4) }, floorTint: Flag);
        _m.Frame(V(0, 0, 39), Pi);
        _m.Frame(V(0, 0, 31), 0, sign: Violet.SrgbToLinear());
        _m.Frame(V(0, 0, 30), Pi);
        _m.Frame(V(0, 0, 21), 0, sign: Violet.SrgbToLinear());
        bool done = Did("bath");
        var one = Wet("BathStep1", V(-3.4f, 0, 35.6f), Violet);
        var two = Wet("BathStep2", V(3.6f, 0, 25.4f), Violet);
        var near = Door("BathGate1", V(0, 0, 30.5f), false, done);
        var far = Door("BathGate2", V(0, 0, 20.5f), false, done);
        Line(one, Violet, V(-3.4f, 0, 34.2f), V(-3.4f, 0, 32), V(-1.9f, 0, 32), V(-1.9f, 0, 31.1f));
        Line(two, Violet, V(3.6f, 0, 24), V(3.6f, 0, 22), V(1.9f, 0, 22), V(1.9f, 0, 21.1f));
        void Follow(WetStone stone, Gate gate) => stone.Moved += down => { if (Did("bath")) return; if (down) gate.Open(); else gate.Close(); };
        Follow(one, near);
        Follow(two, far);
        bool told = false, dried = false;
        _watch += () =>
        {
            if (Did("bath") || Hero(this) is not { } hero) return;
            if (!told && one.Kept) { told = true; Overlay.Whisper("You have gone, and the stone stays down. A second pair of heels has settled into it."); }
            if (told && !dried && two.Stands) { dried = true; Overlay.Whisper("Behind you a gate falls. Whatever stood on the first stone stands on this one now."); }
            if (hero.GlobalPosition.Z > 19.4f || Abs(hero.GlobalPosition.X) > 2f) return;
            // Two pins of iron: from now on both stay open.
            Mark("bath");
            near.Open();
            far.Open();
            Sfx.Play("stone_lock", V(0, 3, 20.5f), 0f, .8f);
        };
        _m.Put(new Sight { Name = "BathSight", Words = BathWords, Near = 1.7f }, V(-3.4f, .3f, 37.6f));
        // Shallow baths along the walls, worn by a great many feet.
        foreach (var (x, z0, z1) in new[] { (5.4f, 32.2f, 38f), (-5.4f, 22.2f, 29f) })
        {
            float mid = (z0 + z1) / 2f, run = z1 - z0;
            foreach (int s in new[] { -1, 1 }) Paint.Block(V(x + s * 1.1f, 0, mid), V(.3f, .34f, run + .3f), Dressed * .8f, rough: .012f);
            foreach (float z in new[] { z0, z1 }) Paint.Block(V(x, 0, z), V(2.2f, .34f, .3f), Dressed * .8f, rough: .012f);
            _m.Solid(V(x, 0, mid), V(2.4f, .3f, run + .3f));
            _m.Put(new MeshInstance3D { Mesh = new BoxMesh { Size = V(2f, .02f, run - .2f), Material = Mirrorlike }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V(x, .315f, mid));
            Drips(V(x, 7f, mid), .7f, 5, 6.6f);
        }
        Picture(V(-6.94f, 2.9f, 35), Pi / 2f, 1.9f, 1.1f, p =>
        {
            // One pair of feet, and beside it the same pair again.
            foreach (var (x, col) in new[] { (-.9f, Bone), (.55f, Violet.SrgbToLinear()) })
                foreach (int s in new[] { -1, 1 }) { Disc(p, x + s * .2f, -.24f, .15f, .01f, col); Disc(p, x + s * .2f, .02f, .12f, .012f, col); Disc(p, x + s * .19f, .24f, .15f, .014f, col); }
            Stroke(p, -.28f, .1f, .0f, .1f, .05f, .02f, Bone);
        });
        Stalactites(-6, 6, 22, 38, 7.4f, 24, 1.3f);
        Glimmers((V(-7, 3.6f, 38f), Vector3.Right), (V(7, 3.6f, 35), Vector3.Left), (V(7, 3.6f, 28), Vector3.Left), (V(-7, 3.6f, 25), Vector3.Right));
        Jug(V(-6.2f, 0, 32), true);
        Jug(V(6.2f, 0, 22));
        Rest("BathRest", V(0, 0, 38), 0, V(4, 3, 2));
        Rest("BathRest2", V(0, 0, 29), 0, V(4, 3, 2));
        _m.Close();
    }

    private static StandardMaterial3D Mirrorlike => _mirrorlike ??= new StandardMaterial3D { AlbedoColor = new Color("2c4f66"), Metallic = .4f, Roughness = .06f, EmissionEnabled = true, Emission = new Color("1d3f58"), EmissionEnergyMultiplier = .5f };
    private static StandardMaterial3D _mirrorlike;

    private const float RimR = 16f, HoleR = 9f, Tall = 15f;
    private Eyelid _lid;
    private Hoist _cage;
    private Vessel _coldVessel, _hotVessel;
    private readonly Gate[] _lidDoors = new Gate[2];

    /// <summary>03: a round hall around a hollow. Two vessels, and a cage that only goes down with both of them full.</summary>
    private void RimOfTheHollow()
    {
        _m.Open("RimOfTheHollow");
        var c = Vector3.Zero;
        for (int side = 0; side < 4; side++) Neck(c, RimR, side, 4f, .15f);
        Drum(c, RimR, Tall, new[] { (0f, 3.4f, 0f, 4.6f), (Pi / 2f, 3.4f, 0f, 4.6f), (Pi, 3.4f, 0f, 4.6f), (-Pi / 2f, 3.4f, 0f, 4.6f) }, Stone, Stone * .82f, 48);
        Round(c, HoleR, RimR + .15f, .5f, Flag, parts: 48);
        // The rock under the rim, and the hollow down to the ladles.
        Drum(c + Up(Ladle), HoleR, -Ladle - .5f, new[] { (-Pi / 2f, 3.4f, 0f, 4.6f), (0f, 3.4f, 0f, 4.6f) }, Dusk * 1.2f, Dusk, 36, 2.6f);
        _m.Box(-RimR - 1, RimR + 1, Tall, Tall + 1f, -RimR - 1, RimR + 1, Surface.Boards, Night, "Walls", "B");
        for (int i = 0; i < 40; i++) { float a = i * Tau / 40f; Paint.Block(Radial(a) * (HoleR + .2f), V(.5f, .22f, 1.42f), Dressed * Paint.Range(.72f, .95f), -a, rough: .012f); }
        // A pier leads in to the cage, like a lash that has stayed up.
        _m.Ledge(-1.5f, 1.5f, 1.62f, HoleR + .3f, -.5f, 0f, tint: Dressed);
        foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) Paint.Shaft(V(s * 1.36f, 0, 2.2f + i * 2.1f), V(s * 1.36f, .9f, 2.2f + i * 2.1f), .06f, .04f, Bronze, 6);
        bool free = Did("cold") && Did("hot");
        _lid = _m.Put(new Eyelid { Name = "Lid", R = HoleR, Open = free }, c + Up(-1.1f));
        _cage = _m.Put(new Hoist
        {
            Name = "Cage", Rise = -Ladle, Seconds = 13f, Wheel = 11f, Weight = V(-3.2f, 0, -2.6f), LowerStone = V(2.2f, 0, 6.6f), UpperStone = V(2.4f, -Ladle, 9.8f), Half = 1.55f, Walls = 1f, Raised = !Did("link"), Held = !free, Even = .6f,
            Deck = _m.Loose(() =>
            {
                Paint.Block(Vector3.Down * .3f, V(3.1f, .28f, 3.1f), Mason.Iron * 1.2f, rough: .01f);
                for (int i = 0; i < 5; i++) Paint.Block(V(0, -.03f, (i - 2f) * .6f), V(2.9f, .04f, .52f), Ore * Paint.Range(.9f, 1.2f), rough: .004f);
                foreach (int s in new[] { -1, 1 })
                {
                    for (int i = 0; i < 6; i++) Paint.Shaft(V(s * 1.49f, 0, -1.4f + i * .56f), V(s * 1.49f, 1f, -1.4f + i * .56f), .035f, .035f, Bronze, 5);
                    Paint.Beam(V(s * 1.49f, 1f, -1.5f), V(s * 1.49f, 1f, 1.5f), .1f, .1f, Bronze);
                    foreach (int z in new[] { -1, 1 }) Paint.Shaft(V(s * 1.45f, 0, z * 1.45f), V(0, 2.9f, 0), .05f, .05f, Mason.Iron, 6);
                }
                Paint.Ring(Up(.02f), 1.1f, .08f, Gold, 32);
            }),
            Stone = _m.Loose(() => { Paint.Block(Vector3.Zero, V(1.1f, 1.8f, 1.1f), Dressed * .8f, rough: .02f); Paint.Ring3(Up(1.9f), Vector3.Back, .16f, .05f, Mason.Iron, 14); }),
        }, c + Up(Ladle));
        // One beam, two vessels, and what feeds them.
        Paint.Beam(V(-7f, 8.4f, 0), V(7f, 8.4f, 0), .6f, .7f, Mason.Iron * 1.1f);
        Paint.Beam(V(0, 8.7f, -RimR), V(0, 8.7f, RimR), .5f, .6f, Mason.Iron);
        foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Paint.Shaft(V(s * 5.6f + Cos(i * 2.1f) * .4f, 8.1f, Sin(i * 2.1f) * .4f), V(s * 5.6f, 6.2f, 0), .05f, .05f, Mason.Iron, 5);
        _coldVessel = _m.Put(new Vessel { Name = "ColdVessel", Full = Did("cold"), Spout = V(0, 7.4f, 0) }, V(-5.6f, 1.2f, 0));
        _hotVessel = _m.Put(new Vessel { Name = "HotVessel", Hot = true, Full = Did("hot"), Spout = V(0, 7.4f, 0) }, V(5.6f, 1.2f, 0));
        foreach (var (s, tint) in new[] { (-1, Cold), (1, Hot) })
        {
            // A gutter from the wall, as long as an arm of the house, with a mouth over the vessel.
            var from = V(s * RimR, 10.4f, 0);
            var to = V(s * 5.7f, 8.9f, 0);
            foreach (int k in new[] { -1, 1 }) Paint.Beam(from + V(0, .22f, k * .42f), to + V(0, .22f, k * .42f), .12f, .5f, s < 0 ? Dressed * .8f : Brickish);
            Paint.Beam(from, to, .9f, .14f, s < 0 ? Dressed * .7f : Brickish * .8f);
            Paint.Ring3(from + V(-s * .1f, .3f, 0), Vector3.Right, .8f, .14f, tint.SrgbToLinear() * .8f, 24);
        }
        for (int i = 0; i < 9; i++) Paint.Boulder(V(-5.6f - i * .3f, 9.0f + .1f * i, Paint.Range(-.3f, .3f)), Paint.Range(.12f, .3f), Paint("e9edf0"), .8f, 0f, 2, 7, true);
        Paint.Shaft(V(5.7f, 8.8f, 0), V(5.7f, 8.2f, 0), .12f, .02f, Paint("3d3338"), 8);
        // Five cuts in the roof. Light has come down through them since the lid was moved.
        for (int i = 0; i < 5; i++)
        {
            float a = -Pi / 2f + i * Tau / 5f;
            var at = Radial(a) * 11.4f + Up(Tall - .1f);
            Paint.At = new Transform3D(new Basis(Vector3.Up, -a), at);
            Paint.Block(V(0, -.06f, 0), V(3.4f, .1f, .5f), Sign(i).SrgbToLinear() * .9f, rough: 0f);
            Paint.At = Transform3D.Identity;
            _m.Put(new MeshInstance3D { Mesh = new BoxMesh { Size = V(3f, .04f, .26f), Material = VaultKit.Pigment(Sign(i).Lerp(Colors.White, .6f), 2.4f) }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, at - Up(.12f), -a);
            _m.Shine(at - Up(.3f), Radial(a) * 10.4f, 15f, 5f, Sign(i).Lerp(Colors.White, .55f), 2f);
            // And under each of them the sign, large, in the floor.
            Paint.At = new Transform3D(new Basis(Vector3.Up, -a - Pi / 2f), Radial(a) * 12.6f + Up(.022f));
            Paint.Ring(Vector3.Zero, 1.5f, .1f, Bronze, 36);
            TheSink.Badge(Paint, i, Up(.004f), 1.05f, Sign(i).SrgbToLinear() * .85f);
            Paint.At = Transform3D.Identity;
        }
        _m.Put(new Rinse { Name = "RimBasin" }, V(10.6f, 0, 8.6f));
        _m.Put(new Sight { Name = "RimSight", Words = RimWords, Near = 2f }, V(-2.6f, .3f, 10.4f));
        _m.Put(new Sight { Name = "HollowSight", Words = HollowWords, Near = 2.2f }, V(3f, -.8f, 5.6f));
        for (int i = 0; i < 8; i++) { float a = i * Tau / 8f + Tau / 16f; _m.Solid(Radial(a) * 15.2f, .55f, Tall); for (float y = 0; y < Tall; y += 1.5f) Paint.Shaft(Radial(a) * 15.2f + Up(y), Radial(a) * 15.2f + Up(y + 1.46f), .52f, .5f, Dressed * Paint.Range(.6f, .8f), 8); Glimmer(Radial(a) * 14.7f + Up(3.6f), -Radial(a), null, 10f, 1.3f); }
        Stalactites(-9, 9, -9, 9, Tall, 34, 3.4f);
        Jug(Radial(.5f) * 14.4f, true);
        Jug(Radial(2.4f) * 14.2f);
        Jug(Radial(-2.2f) * 14.4f, true);
        _m.Put(new ArrowRack { Fills = 30 }, Radial(1.1f) * 14.2f, -1.1f + Pi / 2f);
        Rest("RimRest", V(0, 0, 13f), 0, V(6, 3, 4));
        Rest("RimNorth", V(0, 0, -13f), 0, V(6, 3, 4));
        _m.Close();
    }

    private static readonly Color Brickish = Paint("6e4a48");

    /// <summary>One of the two feeds runs. With the second one the lid folds away, and the cage is free.</summary>
    private void Filled(bool hot)
    {
        (hot ? _hotVessel : _coldVessel).Full = true;
        _lidDoors[hot ? 1 : 0].Open();
        if (!Did("cold") || !Did("hot")) return;
        var later = CreateTween();
        later.TweenInterval(4f);
        later.TweenCallback(Callable.From(() => { _lid.Fold(); _cage.Held = false; Sfx.Play("chain_run", V(0, 4, 0), 4f, .8f); Rumble(this, .1f, 80f); }));
    }

    /// <summary>Where the ways back from water and heat meet, behind the rim.</summary>
    private void LidGallery()
    {
        _m.Open("LidGallery");
        _m.Shell(-20, 20, 0, 6, -27, -21, Stone, new Hole[] { new('S', 0, 3, 0, 4), new('W', -24, 3, 0, 4), new('E', -24, 3, 0, 4) }, floorTint: Flag);
        _m.Frame(V(0, 0, -21), Pi);
        _m.Frame(V(-20, 0, -24), Pi / 2f, sign: Cold.SrgbToLinear());
        _m.Frame(V(20, 0, -24), -Pi / 2f, sign: Hot.SrgbToLinear());
        _lidDoors[0] = Door("ColdDoor", V(-20.5f, 0, -24), true, Did("cold"));
        _lidDoors[1] = Door("HotDoor", V(20.5f, 0, -24), true, Did("hot"));
        for (int i = 0; i < 5; i++)
        {
            float x = -14.4f + i * 7.2f;
            Pall(i, V(x, 5.6f, -26.94f), 0, 1.9f, 3.6f);
            // One light in each gap. The fifth cloth only takes the numbers of a light, so that nothing after it changes.
            if (i < 4) Glimmer(V(x + 3.6f, 3.6f, -27), Vector3.Back, i % 2 == 0 ? null : Sign(i).Lerp(new Color("a99cf4"), .6f));
            else for (int k = 0; k < 28; k++) Paint.Range(0, 1);
        }
        for (int i = 0; i < 6; i++) Paint.Beam(V(-17.5f + i * 7f, 5.6f, -27), V(-17.5f + i * 7f, 5.6f, -21), .5f, .6f, Rough);
        foreach (var (x, tint) in new[] { (-1, Cold), (1, Hot) }) { var col = tint.SrgbToLinear(); Paint.Beam(V(x * 20f, 5f, -21.3f), V(x * 1.6f, 5f, -21.3f), .4f, .4f, x < 0 ? Dressed * .7f : Brickish); for (int i = 0; i < 6; i++) Paint.Ring3(V(x * (19f - i * 3.2f), 5f, -21.3f), Vector3.Right, .3f, .05f, col * .8f, 14); }
        Jug(V(-18.6f, 0, -26), true);
        Jug(V(18.6f, 0, -26), true);
        Rest("GalleryRest", V(0, 0, -23.6f), Pi, V(6, 3, 4));
        _m.Close();
    }
}
