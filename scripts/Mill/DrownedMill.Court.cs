using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Monastery;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Mill;

// 16 Towpath, 17 Flood court, 18 Last ferry.
public partial class DrownedMill
{
    // [texts]
    private const string GougeWords = "Every gouge is on the side that faced the dark. Nothing has ever tried to get in from the lake.";
    private const string LastBoatWords = "The empty boat. Six places, and a lantern that still burns.";
    // [/texts]

    /// <summary>A disc with one gap turns before the timber. Through it, and home by another way.</summary>
    private void Towpath()
    {
        const float roof = 15f, x0 = -17.6f;
        _m.Open("Towpath");
        _m.Shell(-36, -15, 0, roof, 72, 88, Lime, new Hole[] { new('E', 84, 3, Cross, 4), new('W', 84, 3, Cross, 4) }, level: Cross);
        _m.Ledge(-24.6f, -15, 72, 88, 0, Cross, Surface.PlanksX, Mason.Oak * 1.1f, sides: "W");
        _m.Ledge(-36, -32, 72, 88, 0, Cross, Surface.PlanksX, Mason.Oak * 1.1f, rim: false, sides: "E");
        _m.Frame(V(-15, Cross, 84), -Pi / 2f);
        _m.Frame(V(-36, Cross, 84), Pi / 2f, sign: TheSink.Signs[2].SrgbToLinear());
        Deep(V(-28.3f, 1.4f, 80), V(7.4f, 2, 16));
        Pool_(-32, -24.6f, 72, 88, .9f);
        Bars(V(-19.8f, Cross, 80.6f), 9.6f, 7f, false);
        // One throws over the hub of the disc.
        Timber(V(x0, Cross + 2.7f, 72.04f), 0, 2.6f, 2.2f);
        _m.Put(new GapWheel { Name = "GapWheel" }, V(x0, Cross + 1.75f, 75.4f));
        foreach (int s in new[] { -1, 1 }) Paint.Block(V(x0 + s * 1.9f, Cross, 75.4f), V(.3f, 4.2f, .5f), Tar_, rough: .006f);
        Paint.Beam(V(x0 - 2f, Cross + 4.1f, 75.4f), V(x0 + 2f, Cross + 4.1f, 75.4f), .3f, .3f, Tar_);
        Boots(V(x0, Cross, 86f), Pi, 1);
        Boots(V(-23.4f, Cross, 86f), Pi + .5f, 2);
        // The arm: a bridge that has stood upright since the horses left.
        const float run = 7.5f;
        var planks = _m.Loose(() =>
        {
            for (int i = 0; i < 15; i++) Paint.Block(V((i + .5f) * run / 15f, -.15f, 0), V(run / 15f - .02f, .15f, 2.5f), Mason.Oak * Paint.Range(.84f, 1.1f), rough: .006f);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(V(0, -.26f, s * 1.1f), V(run, -.26f, s * 1.1f), .2f, .28f, Tar_);
        });
        var hull = new List<Vector3>();
        foreach (int s in new[] { -1, 1 }) hull.AddRange(new[] { V(0, 0, s * 1.25f), V(run, 0, s * 1.25f), V(0, -.35f, s * 1.25f), V(run, -.35f, s * 1.25f) });
        var arm = _m.Put(new WeightBridge { Name = "TowArm", Model = planks, Hull = hull.ToArray(), Raised = 1.2f, Long = run, Wide = 2.5f, StartDown = Did("arm") }, V(-24.55f, Cross, 84), Pi);
        Line("TowLine", V((x0 - 23.4f) / 2f, Cross, 79.1f), 0, "arm", () => { arm.Set(true); Music.Sting("solved"); }, true, roof - Cross - .4f);
        _m.Put(new ArrowRack { Fills = 30 }, V(-34.6f, Cross, 87f));
        foreach (var (at, out_) in new[] { (V(-15, Cross + 3.4f, 87), Vector3.Left), (V(-36, Cross + 3.4f, 78), Vector3.Right), (V(-20.4f, Cross + 3.4f, 88), Vector3.Forward), (V(-22.6f, Cross + 3.8f, 72), Vector3.Back) }) _m.Sconce(at, out_, 9f, 1.5f);
        _m.Window(V(-28.3f, Cross + 2f, 87.98f), Pi, 1.8f, 4f);
        _m.Shine(V(-28.3f, 13.6f, 87), V(-20, Cross, 78), 34f, 5f, new Color(1f, .9f, .7f), 2f);
        for (int i = 0; i < 4; i++) Paint.Beam(V(-36, roof - .3f, 74f + i * 4.2f), V(-15, roof - .3f, 74f + i * 4.2f), .4f, .55f, Tar_);
        Pennant(V(-34f, 13f, 87.95f), Pi, 1.4f, 4.6f, Amber);
        Jug(V(-16.2f, Cross, 87f), true);
        Jug(V(-35f, Cross, 80f), true);
        Jug(V(-35f, Cross, 79f), true);
        Rest("TowRest", V(-20, Cross, 84), -Pi / 2f, V(6, 3, 5));
        Rest("CourtRest", V(-34, Cross, 84), Pi / 2f, V(3.4f, 3, 5));
        _m.Close();
    }

    // ---- the court -------------------------------------------------------------------------------------------------
    /// <summary>The middle of the warden's floor and how far it reaches.</summary>
    public static readonly Vector3 Court = new(-55, Cross, 84);
    public const float Ring = 16f, Shore = 7.6f, Isle = 4.2f, PierHigh = .95f;
    public const int Piers = 3;
    private readonly Vane[] _vanes = new Vane[Piers];
    private Basin _moat;

    /// <summary>The direction of a pier, seen from the middle.</summary>
    public static float PierTurn(int i) => Pi / 6f + i * Tau / Piers;
    public Vane VaneOf(int i) => _vanes[i];

    /// <summary>Whether a place is on one of the three raised piers.</summary>
    public static bool OnPier(Vector3 at)
    {
        if (at.Y < Court.Y + PierHigh - .25f) return false;
        for (int i = 0; i < Piers; i++)
        {
            var p = (at - Court).Rotated(Vector3.Up, PierTurn(i));
            if (p.X is > 9.6f and < 14.9f && Abs(p.Z) < 2.6f) return true;
        }
        return false;
    }

    private void FloodCourt()
    {
        _m.Open("FloodCourt");
        Neck(Court, Ring, 0, 2f, .5f);
        Neck(Court, Ring, 2, 2f, .5f);
        Drum(Court, Ring, 15f, new[] { (0f, 3.4f, 0f, 4.6f), (Pi, 3.4f, 0f, 4.6f) }, Paint("8d8468"), Paint("7a7259"), 48, 1.7f);
        // A ring of stone, a moat, and an island on which the warden stands between his gates.
        Round(Court, Shore, Ring + .5f, 1f, Flag, parts: 48);
        for (int i = 0; i < 36; i++) Paint.Block(Court + Radial(i * Tau / 36f) * (Shore + .1f) - Up(3f), V(.4f, 2.96f, 1.42f), Foot1 * Paint.Range(.8f, 1.1f), -i * Tau / 36f, rough: .015f);
        // Paint holds nobody back, and behind these stones lies a hollow under the whole floor, open to the void. Up to the
        // underside of the floor they are solid. Its edge above them can still be held.
        var dam = _m.Put(new StaticBody3D { Name = "MoatWall", CollisionLayer = Combat.Layers.World, CollisionMask = 0 }, Court);
        dam.AddToGroup("noclimb");
        for (int i = 0; i < 36; i++)
        {
            float a = i * Tau / 36f;
            dam.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = V(.6f, 2.1f, 1.46f) }, Transform = new Transform3D(new Basis(Vector3.Up, -a), Radial(a) * (Shore + .2f) - Up(1.95f)) });
        }
        Paint.Shaft(Court - Up(3f), Court, Isle + .1f, Isle, Dressed, 26);
        Paint.Ring(Court + Up(.012f), Isle, .3f, Brass, 40);
        Paint.Ring(Court + Up(.013f), 3f, 3f, Night, 36);
        for (int i = 0; i < 5; i++) Paint.Ring(Court + Up(.016f), 2.7f - i * .5f, .07f, i % 2 == 0 ? Pond * 1.4f : Cream, 36);
        _m.Solid(Court - Up(3f), Isle, 3f);
        _m.Slab(Court.X - Ring, Court.X + Ring, Court.Z - Ring, Court.Z + Ring, Cross - 3f, 1f, Surface.Stone, Slate);
        // The basin is a square under a round floor. It never comes above it.
        _moat = Bay("Moat", Court.X - Shore, Court.X + Shore, Court.Z - Shore, Court.Z + Shore, Cross - 3f, Cross - .5f);
        foreach (var (r, w, col) in new[] { (15.4f, .24f, Brass), (Shore + .5f, .16f, Cream), (12f, .07f, Pond) }) Paint.Ring(Court + Up(.012f), r, w, col, 72);
        for (int i = 0; i < Piers; i++)
        {
            float a = PierTurn(i);
            var way = Radial(a);
            var middle = Court + way * 12.2f;
            // The pier: planks on stone, as high as a jump.
            var body = _m.Put(new StaticBody3D { Name = $"Pier{i + 1}", CollisionLayer = Combat.Layers.World, CollisionMask = 0 }, middle, -a);
            body.AddToGroup("wood");
            VaultKit.Box(body, V(5f, PierHigh, 5f), Up(PierHigh / 2f));
            Paint.At = new Transform3D(new Basis(Vector3.Up, -a), middle);
            Paint.Block(V(0, 0, 0), V(5f, PierHigh - .14f, 5f), Dressed * .86f, rough: .015f);
            for (int k = 0; k < 9; k++) Paint.Block(V(-2.24f + k * .56f, PierHigh - .15f, 0), V(.54f, .15f, 5.1f), Mason.Oak * Paint.Range(.9f, 1.2f), rough: .006f);
            foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) Paint.Shaft(V(s * 2.3f, 0, e * 2.3f), V(s * 2.3f, PierHigh + .35f, e * 2.3f), .16f, .13f, Mason.Iron, 8);
            for (int k = 0; k <= i; k++) Paint.Shaft(V(-2.52f, PierHigh * .5f, -.3f * i / 2f + k * .3f), V(-2.6f, PierHigh * .5f, -.3f * i / 2f + k * .3f), .1f, .07f, Gold, 8);
            Paint.At = Transform3D.Identity;
            // Its vane hangs on the wall behind.
            _vanes[i] = _m.Put(new Vane { Name = $"CourtVane{i + 1}", Springs = true, Size = 1.3f }, Court + way * 15.6f + Up(3.4f), -a - Pi / 2f);
            Paint.Beam(Court + way * 16.1f + Up(3.4f), Court + way * 15.7f + Up(3.4f), .2f, .2f, Mason.Iron);
            int me = i;
            _vanes[i].Struck += () => (GetNodeOrNull<BossRoom>("FloodCourt/Lair")?.Boss as Ferryman)?.Brace(me);
            _vanes[i].When = () => GetNodeOrNull<BossRoom>("FloodCourt/Lair")?.Boss is Ferryman boss && boss.Takes(me);
            foreach (int s in new[] { -1, 1 }) { float b = a + s * .36f; _m.Put(new Urn { Heart = i == 1 && s > 0 }, Court + Radial(b) * 15f); }
        }
        foreach (float a in new[] { PierTurn(0) + Pi / 3f, PierTurn(1) + Pi / 3f }) _m.Put(new ArrowRack { Fills = 30 }, Court + Radial(a) * 14.8f);
        // Two leaves of a gate rise from the island, left and right of the warden, and turn with him: they belong to his model.
        for (int i = 0; i < 12; i++)
        {
            float a = (i + .5f) * Tau / 12f;
            if (Abs(AngleDifference(a, 0f)) < .3f || Abs(AngleDifference(a, Pi)) < .3f) continue;
            var foot = Court + Radial(a) * (Ring - .05f);
            Paint.Shaft(foot, foot + Up(10.6f), .44f, .36f, Dressed, 10);
            _m.Solid(foot, .42f, 10.6f);
            Paint.Shaft(foot + Up(10.6f), foot + Up(11.3f), .38f, .75f, Tar_, 10);
            Paint.Beam(foot + Up(11f), Court + Radial(a) * 3f + Up(14.4f), .5f, .6f, Tar_);
        }
        _m.Box(Court.X - Ring - 1f, Court.X + Ring + 1f, Cross + 15f, Cross + 16f, Court.Z - Ring - 1f, Court.Z + Ring + 1f, Surface.Stone, Slate, "Walls", "B");
        Door("CourtGate", Court + V(Ring + 1f, 0, 0), true, true);
        Door("CourtExit", Court + V(-Ring - 1f, 0, 0), true, false);
        _m.Put(new BossRoom { Name = "Lair", Scene = "res://scenes/Ferryman.tscn", Size = V(24, 7, 24), BossAt = Vector3.Zero, BossYaw = -90f, Entrance = "../CourtGate", Exit = "../CourtExit", Id = Prefix + "warden" }, Court);
        if (Did("warden"))
        {
            // The warden stays with the wheel.
            var keeper = GD.Load<PackedScene>("res://scenes/Ferryman.tscn").Instantiate<Ferryman>();
            keeper.Relieved = true;
            _m.Put(keeper, Court, -Pi / 2f);
        }
        for (int i = 0; i < 6; i++) { float a = .52f + i * Tau / 6f; _m.Sconce(Court + Radial(a + .26f) * (Ring - .1f) + Up(4f), -Radial(a + .26f), 10f, 1.6f); }
        _m.Shine(Court + V(5, 14f, 4), Court, 42f, 9f, new Color(1f, .92f, .76f), 2f);
        _m.Shine(Court + V(-6, 14f, -5), Court + V(2, 0, 3), 38f, 6f, new Color(.8f, .95f, .95f), 1.7f);
        for (int i = 0; i < 4; i++) { float a = Pi / 6f + Pi / 3f + i * Pi / 2f; Pennant(Court + Radial(a) * (Ring - .06f) + Up(10f), Atan2(-Cos(a), -Sin(a)), 1.7f, 5f, i % 2 == 0 ? Amber : Pond); }
        _m.Close();
    }

    /// <summary>The boat nobody came back for, and the lift for the grain.</summary>
    private void LastFerry()
    {
        const float roof = Cross + 8f;
        var foot = V(-83f, Cross, 80f);
        _m.Open("LastFerry");
        _m.Shell(-90, -74, Cross, roof, 74, 94, Lime, new Hole[] { new('E', 84, 3, Cross, 4) }, roofPits: new[] { new Pit(foot.X - 1.8f, foot.X + 1.8f, foot.Z - 1.8f, foot.Z + 1.8f) });
        _m.Frame(V(-74, Cross, 84), -Pi / 2f);
        _m.Shell(foot.X - 1.8f, foot.X + 1.8f, roof + 1f, Cross + 24f, foot.Z - 1.8f, foot.Z + 1.8f, Rough, Array.Empty<Hole>(), Surface.Stone, ground: false, roof: false);
        _m.Put(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(4f, 4f), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, .94f, .78f) * 1.5f, CullMode = BaseMaterial3D.CullModeEnum.Disabled } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, foot + Up(23.4f)).RotationDegrees = new Vector3(90, 0, 0);
        var deck = _m.Loose(() =>
        {
            for (int i = 0; i < 6; i++) Paint.Beam(V(-1.5f, -.06f, -1.25f + i * .5f), V(1.5f, -.06f, -1.25f + i * .5f), .48f, .12f, Mason.Pine * Paint.Range(.8f, 1.05f));
            foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) { Paint.Block(V(s * 1.4f, 0, e * 1.4f), V(.14f, 2.7f, .14f), Tar_, rough: .004f); Paint.Shaft(V(s * 1.4f, 2.7f, e * 1.4f), Up(3.6f), .035f, .035f, Mason.Rope, 4); }
            foreach (var (x, z) in new[] { (-.8f, -.9f), (-.1f, -1f) }) Paint.Boulder(V(x, .3f, z), .4f, Paint("cdbb93"), .9f, 0f, 3, 8, true);
        });
        var none = _m.Loose(() => Paint.Block(Vector3.Zero, V(.1f, .1f, .1f), Slate));
        var lift = _m.Put(new Hoist { Name = "GrainLift", Rise = 13f, Seconds = 7f, Wheel = 6f, Weight = V(-.9f, 40f, 0), LowerStone = V(0, -60, 0), UpperStone = V(0, -60, 3), Deck = deck, Stone = none, Held = !Over }, foot + Up(.14f));
        _m.Put(new Portal { Name = "WayUp", Scene = Outside, Arrival = "MillLift", Size = V(3, 2, 3) }, foot + Up(8.6f));

        // A wheel behind a slot in the wall, and the lever that joins it to the stones above.
        var wheel = _m.Put(new MillWheel { Name = "LastWheel", R = 3f, Wide = 1.4f, Want = Over ? .09f : 0f }, V(-89.4f, Cross + 2.4f, 88.4f), Pi / 2f);
        _m.Solid(V(-89.4f, Cross, 88.4f), V(1.6f, 6f, 6.4f));
        var lever = Crank("LastLever", V(-86.4f, Cross, 85.4f), Lang.Key("Join the wheel to the stones"), () =>
        {
            GameState.Finish(Story);
            lift.Held = false;
            wheel.Want = .09f;
            Music.Sting("breath_taken");
            Sfx.Play("hour_turn", wheel.GlobalPosition);
            Overlay.Announce("The Wheel Turns", "Above, two millstones begin to sing. Somebody will have to bring grain.");
        });
        lever.When = () => !Over;
        // The boat in its dry berth.
        var boat = V(-79f, Cross, 90.4f);
        Paint.Firm = true;
        for (int i = 0; i < 9; i++)
        {
            float a = (i / 8f - .5f) * 2f, w = 1.15f * Sqrt(Max(0f, 1f - a * a * .8f));
            foreach (int s in new[] { -1, 1 }) Paint.Beam(boat + V(a * 3f, .1f, 0), boat + V(a * 3f, .95f + .25f * a * a, s * w), .7f, .08f, Mason.Pine * Paint.Range(.7f, .95f), Vector3.Right);
        }
        for (int i = 0; i < 3; i++) Paint.Block(boat + V(-1.6f + i * 1.6f, .55f, 0), V(.4f, .08f, 1.9f), Mason.Oak, rough: .005f);
        Paint.Firm = false;
        VaultKit.Make("Lantern", _m.Room, boat + V(2.9f, 1.9f, 0)).Scale = Vector3.One * .7f;
        VaultKit.Light(_m.Room, boat + V(2.7f, 1.6f, 0), VaultKit.Flame, 6f, 1.6f);
        _m.Put(new Sight { Name = "BoatSight", Words = LastBoatWords, Near = 2.4f }, boat + V(0, .4f, -1.8f));
        // The leaf of the gate that the water has given back.
        Paint.Block(V(-75.2f, Cross, 77.4f), V(.4f, 4.6f, 3.4f), Mason.Oak * .7f, rough: .01f);
        for (int i = 0; i < 16; i++) { var p = V(-75.42f, Cross + Paint.Range(.6f, 4f), 77.4f + Paint.Range(-1.3f, 1.3f)); Paint.Quad(p, p + V(0, .05f, .07f), p + V(0, -.6f, .3f), p + V(0, -.66f, .22f), Cream * .8f); }
        _m.Solid(V(-75.2f, Cross, 77.4f), V(.5f, 4.6f, 3.4f));
        _m.Put(new Sight { Name = "GougeSight", Words = GougeWords, Near = 2.2f }, V(-76.4f, Cross + .3f, 77.4f));
        foreach (var (at, out_) in new[] { (V(-90, Cross + 3.4f, 78), Vector3.Right), (V(-74, Cross + 3.4f, 88), Vector3.Left), (V(-84, Cross + 3.4f, 94), Vector3.Forward), (V(-79, Cross + 3.4f, 74), Vector3.Back) }) _m.Sconce(at, out_, 8.5f, 1.4f);
        Pennant(V(-86.6f, roof - .8f, 74.05f), 0, 1.6f, 5f, Pond);
        Jug(V(-75.2f, Cross, 81.4f));
        Rest("BoatRest", V(-76.6f, Cross, 84), Pi / 2f, V(4, 3, 4));
        _m.Close();
    }
}

/// <summary>A disc of boards before a target, with one gap that comes around. Axes and arrows stick in it.</summary>
public partial class GapWheel : AnimatableBody3D
{
    private const float R = 1.6f, Seconds = 4.4f;
    private const int Parts = 12, Gap = 4;
    private float _time;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask, SyncToPhysics) = (Combat.Layers.World, 0, false);
        AddToGroup("noclimb");
        var paint = new Painter(580);
        for (int i = 0; i < Parts; i++)
        {
            float a = i * Tau / Parts, b = (i + 1) * Tau / Parts, m = (a + b) / 2f;
            Vector3 P(float t, float r, float z) => new(Cos(t) * r, Sin(t) * r, z);
            foreach (float z in new[] { -.06f, .06f }) paint.Shaft(P(a, R, z), P(b, R, z), .05f, .05f, Mason.Iron, 6);
            if (i < Gap) continue;
            var col = Mason.Pine * (i % 2 == 0 ? 1f : .84f);
            foreach (int s in new[] { -1, 1 }) paint.Face(new Vector3(0, 0, s * .07f), P(a, R, s * .07f), P(b, R, s * .07f), new Vector3(0, 0, -s), col);
            AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = new[] { P(a, .05f, -.1f), P(a, R, -.1f), P(b, R, -.1f), P(b, .05f, -.1f), P(a, .05f, .1f), P(a, R, .1f), P(b, R, .1f), P(b, .05f, .1f) } } });
        }
        paint.Shaft(new Vector3(0, 0, -.2f), new Vector3(0, 0, .2f), .16f, .16f, Gold, 12);
        AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
    }

    /// <summary>The gap stands where one throws, a little above the middle, now and for a moment.</summary>
    public bool Open => PosMod(Rotation.Z + (Gap / 2f) * Tau / Parts - Pi / 2f + Pi, Tau) - Pi is var off && Abs(off) < .5f;

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        Rotation = new Vector3(0, 0, Tau * _time / Seconds);
    }
}
