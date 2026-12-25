using System;
using System.Linq;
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

// 12 Pattern shop, 13 to 15 the foundry with its casting bed, 16 Temper walk, 21 Casting rejects.
public partial class ForgeInTheSnow
{
    // [texts]
    private const string ShopWords = "Two bars of clay in a box of sand, and five studs of bronze. Whatever the clay leaves open, the metal fills. White dust shows how far it would run.";
    private const string BedWords = "Nine studs, from the furnace to the bell. The clay lies on some of them. It keeps the metal out: where there is none, there will be a bridge.";
    private const string CeilingWords = "In the vault over the bed somebody has left the print of a bridge with two corners. It has the size of the bed, field for field.";
    private const string PitWords = "The old bridge has melted away. Its two ends still stick in the stone, one far to the left, the other far to the right.";
    private const string MaskWords = "Five attempts at the same mask. The first one looks angry, the second one tired. The last has no mouth any more, only a triangle.";
    private const string SpiralWords = "A discarded spiral, still red. It would fit the thread of the winch behind you, if one could touch it.";
    // [/texts]

    private MouldBed _bed, _small;

    private static Mould BigMould() => new(5, new Mould.Bar[] { new('A', true, 0, 1), new('B', true, 1, 1), new('C', false, 3, 0), new('D', false, 4, 3), new('E', true, 2, 3), new('F', false, 0, 0), new('G', false, 1, 2), new('H', true, 3, 2) },
        new[] { (0, 0), (0, 1), (0, 2), (1, 2), (2, 2), (3, 2), (4, 2), (4, 3), (4, 4) });
    private static Mould SmallMould() => new(3, new Mould.Bar[] { new('F', false, 0, 0), new('D', false, 2, 1) }, new[] { (0, 0), (0, 1), (1, 1), (2, 1), (2, 2) });

    /// <summary>Where the bars stood when the hero left is part of the journey: one event that carries their places.</summary>
    private static string BedKey
    {
        get => GameState.Done.FirstOrDefault(id => id.StartsWith(Prefix + "bed="))?[(Prefix.Length + 4)..] ?? "";
        set { GameState.Done.RemoveWhere(id => id.StartsWith(Prefix + "bed=")); if (value != "") GameState.Finish(Prefix + "bed=" + value); }
    }

    /// <summary>12: the same work in small. Two bars, five studs, and a handle for the cage.</summary>
    private void PatternShop()
    {
        _m.Open("PatternShop");
        var c = V(21f, Shop, -5f);
        const float cell = 1.5f, half = 2.25f + .28f;
        _m.Shell(9, 29, Shop, -1, -15, 13, White, new Hole[] { new('N', 14, 3, Shop, 4), new('W', 0, 3, Shop, 4) }, ground: false, roofPits: new[] { new Pit(17, 20, 8, 11) });
        _m.Slab(8.5f, 29.5f, -15.5f, 13.5f, Shop, 1f, Surface.Stone, Flag, new Pit(c.X - half, c.X + half, c.Z - half, c.Z + half));
        _m.Box(c.X - half, c.X + half, Shop - 2f, Shop - .95f, c.Z - half, c.Z + half, Surface.Stone, Coal, "Walls", "T");
        _m.Frame(V(14, Shop, -15), 0);
        _m.Frame(V(9, Shop, 0), Pi / 2f, sign: Robe);
        bool bent = Did("bent"), fitted = Did("handle");
        var gate = Door("FoundryGate", V(8.5f, Shop, 0), true, fitted);
        _small = _m.Put(new MouldBed { Name = "SmallBed", Rules = SmallMould(), Cell = cell, Deep = .8f, Rim = .5f, Pace = .7f, Empty = bent }, c);
        // A small crucible at the inlet, a chute over the bed.
        var pot = c + V(-half - 1.1f, 0, -1.5f);
        Paint.Shaft(pot, pot + Up(1.1f), .5f, .62f, Mason.Iron, 14);
        Paint.Shaft(pot + Up(1.1f), pot + Up(1.2f), .68f, .68f, Mason.Copper, 14);
        Paint.Block(pot + V(.75f, .1f, 0), V(.8f, .14f, .4f), Mason.Iron, rough: .004f);
        _m.Solid(pot, .62f, 1.2f);
        _m.Put(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .54f, BottomRadius = .54f, Height = .04f, Material = VaultKit.Pigment(VaultKit.Flame, 2.4f) }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, pot + Up(1.14f));
        VaultKit.Light(_m.Room, pot + Up(2f), VaultKit.Flame, 7f, 1.6f);
        Paint.Block(c + Up(5.6f), V(3.6f, 1.4f, 3.6f), Mason.Iron, rough: .01f, taper: -.2f);
        var snow = Flurry("ShopSnow", c + Up(5.5f), V(1.7f, .1f, 1.7f), 6f);
        float left = 0f;
        _watch += () => { left -= 1f / Engine.PhysicsTicksPerSecond; snow.Emitting = left > .4f; };
        Crank("ShopPour", c + V(-half - 1.4f, 0, 1.2f), Lang.Key("Let the metal run"), () => { if (!_small.Pour()) Overlay.Whisper("The furnace stays shut. Every stud has to lie bare, from the inlet to the outlet."); }).When = () => !_small.Pouring && !_small.Empty;
        Crank("ShopChute", c + V(half + 1.7f, 0, 2.2f), Lang.Key("Open the snow chute"), () => { left = 2.4f; Sfx.Play("snow_fall", c + Up(3)); _small.Quench(); }).When = () => left <= 0f && !_small.Empty && !_small.Cooling;
        _small.Short += () => Overlay.Whisper("Too early. A casting that is too short runs back into the pot.");
        // What comes out of the bed: a crank with two corners. It lies on the bench until somebody takes it.
        var piece = _m.Loose(() => { Vector3[] line = { V(-.5f, 0, -.32f), V(0, 0, -.32f), V(0, 0, .32f), V(.5f, 0, .32f) }; for (int i = 0; i < 3; i++) Paint.Beam(line[i], line[i + 1], .16f, .14f, Mason.Iron * 1.5f); Paint.Shaft(V(.5f, -.05f, .32f), V(.5f, .3f, .32f), .06f, .06f, Mason.Oak, 8); });
        var lying = _m.Put(new MeshInstance3D { Name = "BentHandle", Mesh = piece, Visible = bent && !fitted }, c + V(0, .2f, half + .8f));
        _small.Cast += () =>
        {
            Mark("bent");
            Music.Sting("solved");
            lying.Visible = true;
            lying.Position = c - Up(.5f);
            var lift = CreateTween();
            lift.TweenProperty(lying, "position", c + V(0, 1.4f, 0), .9f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            lift.TweenProperty(lying, "position", c + V(0, .2f, half + .8f), .9f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
            Overlay.Whisper("A crank with two corners. The square hole of the cage has been waiting for it.");
        };
        var socket = V(16f, Shop, 7.4f);
        Paint.Block(socket, V(.5f, 1.2f, .4f), Mason.Iron, rough: .006f);
        Paint.Block(socket + V(0, .9f, -.21f), V(.2f, .2f, .04f), Night, rough: 0f);
        _m.Solid(socket, V(.5f, 1.2f, .4f));
        var set = _m.Put(new MeshInstance3D { Name = "FittedHandle", Mesh = piece, Visible = fitted, Rotation = new Vector3(Pi / 2f, 0, 0) }, socket + V(0, 1f, -.4f));
        set.Rotation = new Vector3(Pi / 2f, 0, 0);
        _m.Put(new Spot3 { Name = "Socket", Does = Lang.Key("Fit the handle"), When = () => Did("bent") && !Did("handle"), Done = () =>
        {
            Mark("handle");
            (lying.Visible, set.Visible) = (false, true);
            CreateTween().TweenProperty(set, "rotation:z", Tau, 1.4f).AsRelative();
            Sfx.Play("wheel_spin", socket, 4f, .8f);
            _cage.Held = false;
            gate.Open();
            Music.Sting("solved");
            Overlay.Whisper("The cage hangs free: it goes up to the hall and down again. Next door a shutter has gone up as well.");
        } }, socket + V(0, .4f, -.6f));
        _m.Put(new Sight { Name = "ShopSight", Words = ShopWords, Near = 1.8f }, c + V(-half - .6f, .3f, 3f));
        // Patterns on the walls: wheels, hooks, letters nobody reads.
        for (int i = 0; i < 6; i++)
        {
            var at = V(28.9f, Shop + 2.2f + 1.4f * (i % 2), -13f + i * 2.2f);
            Paint.Ring3(at, Vector3.Right, .5f, .07f, Mason.Pine * .9f, 14);
            for (int k = 0; k < 6; k++) { float a = k * Tau / 6f; Paint.Beam(at, at + V(0, Sin(a), Cos(a)) * .5f, .06f, .05f, Mason.Pine * .8f, Vector3.Right); }
        }
        Paint.Block(V(26.4f, Shop + .76f, 11.6f), V(4.4f, .14f, 1.4f), Mason.Oak, rough: .008f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(V(26.4f + s * 1.9f, Shop, 11.6f), V(.2f, .76f, 1.2f), Tar, rough: .006f);
        _m.Solid(V(26.4f, Shop, 11.6f), V(4.4f, .9f, 1.4f));
        for (int i = 0; i < 5; i++) Paint.Block(V(25f + i * .7f, Shop + .9f, 11.5f), V(.4f, .2f + .08f * (i % 3), .5f), Paint("b98d6a") * Paint.Range(.8f, 1.05f), .2f * i, rough: .01f);
        for (int i = 0; i < 3; i++) Paint.Beam(V(9, -1.4f, -11f + i * 7f), V(29, -1.4f, -11f + i * 7f), .5f, .5f, Tar);
        Lamps((V(29, -4.4f, 1), Vector3.Left), (V(20, -4.4f, -15), Vector3.Back), (V(9, -4.4f, -8), Vector3.Right), (V(12, -4.4f, 13), Vector3.Forward));
        Pall(V(9.06f, -2.2f, 6), Pi / 2f, 1.6f, 3.6f, Robe * .6f);
        Jug(V(28, Shop, -14), true);
        Jug(V(10, Shop, 12));
        Rest("ShopRest", V(14, Shop, -12.6f), Pi, V(4, 3, 4));
        Rest("ShopWest", V(12, Shop, 0), Pi / 2f, V(4, 3, 4));
        _m.Close();
    }

    private static readonly Vector3 Bed = new(-3.5f, Pour, -2f);
    /// <summary>From the bed to its place over the pit.</summary>
    private const float Travel = -16.5f;
    private AnimatableBody3D _bridge;
    private Gate _bridgeGate;

    /// <summary>13 to 15: the bed, the gallery above it, the row that opens the furnace, and the pit that needs a bridge.</summary>
    private void Foundry()
    {
        _m.Open("Foundry");
        const float bottom = -17f, x0 = -26f, x1 = 8f, z0 = -17f, z1 = 13.4f;
        _m.Shell(x0, x1, bottom, -1, z0, z1, White, new Hole[] { new('E', 0, 3, Shop, 4), new('W', -6.8f, 3, Walk, 4), new('S', -2, 3, Pour, 4) }, floor: Surface.Stone, floorTint: Cinder, level: Pour);
        _m.Frame(V(x1, Shop, 0), -Pi / 2f);
        _m.Frame(V(x0, Walk, -6.8f), Pi / 2f, sign: Robe);
        const float e = 6.28f;
        _m.Ledge(-14, Bed.X - e, z0, z1, bottom, Pour, Surface.Stone, Flag, rim: false);
        _m.Ledge(Bed.X + e, x1, z0, z1, bottom, Pour, Surface.Stone, Flag);
        _m.Ledge(Bed.X - e, Bed.X + e, z0, Bed.Z - e, bottom, Pour, Surface.Stone, Flag);
        _m.Ledge(Bed.X - e, Bed.X + e, Bed.Z + e, z1, bottom, Pour, Surface.Stone, Flag);
        _m.Box(Bed.X - e, Bed.X + e, bottom, Pour - 1.55f, Bed.Z - e, Bed.Z + e, Surface.Stone, Coal, "Walls", "T");
        bool cast = Did("cast");
        _bed = _m.Put(new MouldBed { Name = "Bed", Rules = BigMould(), Empty = cast }, Bed);
        if (BedKey is { Length: > 0 } key) _bed.Key = key;
        if (cast) _bed.Key = "30110333";
        _bed.Changed += () => BedKey = _bed.Key;
        // The furnace at the inlet, and the bell at the outlet.
        // It stands in the corner, so that all four sides of the bed can be walked, and its gutter runs along the floor.
        var pot = Bed + V(-8.4f, 0, -10.4f);
        Paint.Shaft(pot, pot + Up(2.4f), 1.05f, 1.3f, Mason.Iron, 18);
        Paint.Shaft(pot + Up(2.4f), pot + Up(2.6f), 1.4f, 1.4f, Mason.Copper, 18);
        for (int i = 0; i < 8; i++) Paint.Block(pot + Radial(i * Tau / 8f) * 1.24f, V(.24f, 2.3f, .24f), Mason.Copper * .8f, -i * Tau / 8f, rough: .006f);
        Vector3 spout = pot + V(.5f, .02f, 1.1f), lip = Bed + V(-6.2f, .02f, -5.5f);
        Paint.Beam(spout, lip, .7f, .06f, Mason.Iron);
        foreach (int s in new[] { -1, 1 }) { var side = (lip - spout).Cross(Vector3.Up).Normalized() * s * .34f; Paint.Beam(spout + side + Up(.06f), lip + side + Up(.06f), .1f, .1f, Mason.Copper * .8f); }
        _m.Solid(pot, 1.3f, 2.6f);
        _m.Put(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 1.18f, BottomRadius = 1.18f, Height = .05f, Material = VaultKit.Pigment(VaultKit.Flame, 2.6f) }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, pot + Up(2.52f));
        VaultKit.Light(_m.Room, pot + Up(4f), VaultKit.Flame, 13f, 2.4f);
        var bell = Bed + V(8f, 0, 4.8f);
        Paint.Shaft(bell, bell + Up(1.7f), .08f, .07f, Mason.Iron, 7);
        Paint.Beam(bell + Up(1.7f), bell + V(-.5f, 1.7f, 0), .1f, .1f, Mason.Iron);
        Paint.Shaft(bell + V(-.5f, 1.1f, 0), bell + V(-.5f, 1.6f, 0), .3f, .12f, Bronze, 12);

        // The print in the vault: the bridge as it was, over the whole bed.
        for (int i = 0; i < 9; i++)
        {
            var (r, c) = _bed.Rules.Path[i];
            var at = V(Bed.X, -1.04f, Bed.Z) + V(-6f + (c + .5f) * 2.4f, 0, -6f + (r + .5f) * 2.4f);
            Paint.Block(at - Up(.02f), V(2.4f, .04f, 2.4f), Night, rough: 0f);
            Paint.Ring(at - Up(.05f), .3f, .3f, Bronze, 12);
        }
        for (int i = 0; i <= 5; i++) { float t = -6f + i * 2.4f; Paint.Beam(V(Bed.X + t, -1.06f, Bed.Z - 6f), V(Bed.X + t, -1.06f, Bed.Z + 6f), .08f, .08f, Mason.Copper); Paint.Beam(V(Bed.X - 6f, -1.06f, Bed.Z + t), V(Bed.X + 6f, -1.06f, Bed.Z + t), .08f, .08f, Mason.Copper); }

        // The gallery.
        _m.Gallery(4, 8, z0, z1, Shop, Surface.PlanksZ);
        _m.Gallery(-14, 4, z0, -13, Shop);
        _m.Stair(V(-5.4f, Pour, 12.1f), V(4, Shop, 12.1f), 2.6f, true, wood: true);
        _m.Rail(V(4.1f, Shop, 10.8f), V(4.1f, Shop, -12.9f));
        _m.Rail(V(4.1f, Shop, -13.1f), V(-13.9f, Shop, -13.1f));
        foreach (float z in new[] { -13f, -3f, 7f }) _m.Pillar(4.2f, z, Pour, Shop - .34f, .36f);
        foreach (float x in new[] { -5f, -13.6f }) _m.Pillar(x, -13.2f, Pour, Shop - .34f, .36f);

        // The row over the northern gallery. The third ring only hangs in line while the way of the metal is clear.
        const float eye = Shop + 1.5f;
        Mark_(V(5.6f, Shop, -15), Vector3.Left);
        var third = Ring("Spill", V(-11f, eye, -15), Pi / 2f, 4.4f);
        var row = Row("PourRow", cast, "", Ring("Feed", V(-1f, eye, -15), Pi / 2f, 4.4f), Ring("Vent", V(-6f, eye, -15), Pi / 2f, 4.4f), third);
        row.When = () => _bed.Bared && !_bed.Pouring && !_bed.Empty;
        third.Position = V(-11f, eye + (cast ? 0f : 2.6f), -15);
        for (int i = 0; i < 3; i++) Paint.Beam(V(-1f - i * 5f, -2f, -17), V(-1f - i * 5f, -2f, -13), .26f, .3f, Mason.Iron);
        bool ready = false;
        _watch += () =>
        {
            float dt = 1f / Engine.PhysicsTicksPerSecond;
            bool now = _bed.Bared;
            if (now != ready && !_bed.Empty)
            {
                ready = now;
                Sfx.Play("chain_run", third.GlobalPosition, -8f, now ? 1.4f : 1.1f);
                if (now) Overlay.Whisper("Nine studs, and the dust runs all the way to the bell. Up on the gallery the third ring sinks into line with the others.");
            }
            third.Position = third.Position with { Y = MoveToward(third.Position.Y, eye + (now || _bed.Empty ? 0f : 2.6f), dt * 2.4f) };
        };
        row.Pierced += () => { Music.Sting("solved"); _bed.Pour(); };
        _bed.Ran += () => { Sfx.Play("bell_small", bell + Up(1.4f), 6f, .8f); Overlay.Whisper("The bell. The metal has arrived. Now it wants the cold."); };
        _bed.Short += () => { row.Again(); Overlay.Whisper("Too early. The metal had not reached the bell yet, and has run back. The furnace is shut again."); };
        var snow = Flurry("BedSnow", V(Bed.X, -1.6f, Bed.Z), V(6f, .1f, 6f), 11f);
        snow.Amount = 260;
        float left = 0f;
        _watch += () => { left -= 1f / Engine.PhysicsTicksPerSecond; snow.Emitting = left > .6f; };
        Crank("BedChute", V(6.6f, Shop, -11.4f), Lang.Key("Let in the snow"), () => { left = 4f; Sfx.Play("snow_fall", V(Bed.X, -4, Bed.Z), 4f, .8f); _bed.Quench(); }).When = () => _bed.Pouring && !_bed.Cooling;
        Crank("BedReset", V(5.6f, Pour, 4.9f), Lang.Key("Put the bars back"), () => _bed.Restore()).When = () => !_bed.Pouring && !_bed.Empty;
        // After a while a second look at the bed helps: which bar has to go first.
        bool told = false;
        _bed.Changed += () => { if (told || _bed.Stalls < 14) return; told = true; Overlay.Whisper("The bar with the snake has to make room before the one with the bird can climb."); };

        // The pit, and the bridge that is going to lie over it.
        _m.Put(new MeshInstance3D { Name = "Slag", Mesh = new BoxMesh { Size = V(12f, .2f, z1 - z0) }, MaterialOverride = Slag(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V(-20, bottom + .8f, (z0 + z1) / 2f));
        for (int i = 0; i < 4; i++) VaultKit.Light(_m.Room, V(-20, bottom + 2.6f, -13f + i * 8f), new Color("ff7a33"), 11f, 1.9f);
        Deep(V(-20, bottom + 1.1f, (z0 + z1) / 2f), V(12f, 1.6f, z1 - z0));
        _m.Ledge(-14, -11.6f, 1.5f, 4.1f, Pour, Walk, tint: Flag);
        _m.Stair(V(-12.8f, Pour, 7.4f), V(-12.8f, Walk, 4.1f), 2.2f, tint: Rough);
        Paint.Block(V(-14.3f, Walk - .5f, 2.8f), V(.8f, .5f, 2.5f), Mason.Iron, rough: .05f);
        Paint.Block(V(-25.8f, Walk - .5f, -6.8f), V(.6f, .5f, 2.5f), Mason.Iron, rough: .05f);
        _m.Put(new Sight { Name = "PitSight", Words = PitWords, Near = 2f }, V(-12.6f, Walk + .3f, 2.8f));
        _bridgeGate = Door("BridgeGate", V(-26.5f, Walk, -6.8f), true, cast);
        _bridge = _m.Put(new AnimatableBody3D { Name = "CastBridge", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = false }, V(Bed.X + (cast ? Travel : 0f), cast ? Walk : -40f, Bed.Z));
        _bridge.AddToGroup("noclimb");
        _bridge.AddChild(new MeshInstance3D
        {
            Mesh = _m.Loose(() =>
            {
                for (int i = 0; i < 9; i++)
                {
                    var (r, c) = BigMould().Path[i];
                    var at = V(-6f + (c + .5f) * 2.4f, -.5f, -6f + (r + .5f) * 2.4f);
                    Paint.Block(at, V(2.4f, .5f, 2.4f), Mason.Iron * Paint.Range(1.25f, 1.5f), rough: .012f);
                    Paint.Ring(at + Up(.512f), .24f, .24f, Bronze, 14);
                    Paint.Ring(at + Up(.51f), 1f, .05f, Mason.Iron * .9f, 22);
                }
            }),
        });
        foreach (var (r, c) in BigMould().Path) VaultKit.Box(_bridge, V(2.42f, .5f, 2.42f), V(-6f + (c + .5f) * 2.4f, -.25f, -6f + (r + .5f) * 2.4f));
        var chains = new Node3D { Name = "Chains", Visible = false };
        _bridge.AddChild(chains);
        foreach (var (x, z) in new[] { (-4.8f, -4.8f), (0f, -4.8f), (0f, 4.8f), (4.8f, 4.8f) }) chains.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .05f, BottomRadius = .05f, Height = 12f, Material = VaultKit.Pigment(new Color("4a4652")) }, Position = V(x, 6f, z) });
        _bed.Cast += () =>
        {
            Mark("cast");
            BedKey = "";
            chains.Visible = true;
            _bridge.Position = Bed - Up(.7f);
            var ride = CreateTween();
            ride.SetProcessMode(Tween.TweenProcessMode.Physics);
            ride.TweenProperty(_bridge, "position:y", Pour + 4.6f, 2.6f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
            ride.TweenProperty(_bridge, "position:x", Bed.X + Travel, 3.4f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
            ride.TweenProperty(_bridge, "position:y", Walk, 2.2f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
            ride.TweenCallback(Callable.From(() => { chains.Visible = false; Sfx.Play("slam", _bridge.GlobalPosition, 2f, .7f); Rumble(_bridge, .3f, 40f); _bridgeGate.Open(); Music.Sting("breath_taken"); Overlay.Whisper("What was empty in the sand lies over the pit now, and carries."); }));
            Sfx.Play("chain_run", Bed + Up(6), 0f, .8f);
        };
        _m.Put(new Sight { Name = "BedSight", Words = BedWords, Near = 2f }, V(Bed.X + e + 1.6f, Pour + .3f, -5f));
        _m.Put(new Sight { Name = "CeilingSight", Words = CeilingWords, Near = 2f }, V(5f, Shop + .3f, -3f));
        for (int i = 0; i < 4; i++) Paint.Beam(V(x0, -1.6f, -12f + i * 8f), V(-10.4f, -1.6f, -12f + i * 8f), .6f, .7f, Mason.Iron);
        foreach (int s in new[] { -1, 1 }) Paint.Beam(V(x0, -2.1f, Bed.Z + s * 6.6f), V(4f, -2.1f, Bed.Z + s * 6.6f), .3f, .3f, Mason.Iron * 1.2f);
        Lamps((V(x1, -4.6f, -8), Vector3.Left), (V(x1, -4.6f, 8), Vector3.Left), (V(-8, -9.6f, z1), Vector3.Forward), (V(3, -9.6f, z1), Vector3.Forward), (V(-2, -9.8f, z0), Vector3.Back), (V(-12, -9.8f, z0), Vector3.Back), (V(-18, -6f, z1), Vector3.Forward), (V(-18, -6f, z0), Vector3.Back));
        _m.Shine(V(Bed.X, -1.6f, Bed.Z), Bed, 48f, 5f, new Color(.95f, .9f, 1f), 1.4f);
        Keeper("FoundrySmith", V(-24.4f, Walk, 9.4f), Pi / 2f, "Work", () => !Did("warden") && !Did("cast"));
        _m.Ledge(-26, -22.6f, 7, 12, bottom, Walk, tint: Flag, rim: false);
        Paint.Block(V(-23.4f, Walk, 9.4f), V(.6f, .7f, 1.2f), Mason.Iron * 1.2f, rough: .01f);
        Jug(V(7, Shop, 12.6f), true);
        Jug(V(7, Pour, 12.6f));
        Jug(V(-13, Pour, 12.6f), true);
        Rest("FoundryRest", V(6.4f, Shop, 0), Pi / 2f, V(3, 3, 6));
        Rest("BedRest", V(-1f, Pour, 9f), 0, V(12, 3, 4));
        Rest("BridgeRest", V(-12.6f, Walk, 2.8f), Pi / 2f, V(2, 3, 2));
        _m.Close();
    }

    private static ShaderMaterial Slag()
    {
        var look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/molten.gdshader") };
        look.SetShaderParameter("heat", .7f);
        look.SetShaderParameter("fill", 2f);
        look.SetShaderParameter("way", new Vector3(.3f, 0, 1f));
        look.SetShaderParameter("start", -100f);
        look.SetShaderParameter("span", 200f);
        return look;
    }

    /// <summary>21: what did not turn out well. A red spiral, a winch without a thread, and behind a grate the first masks.</summary>
    private void CastingRejects()
    {
        _m.Open("CastingRejects");
        _m.Shell(-8, 4, Pour, -6.4f, 14.4f, 26, Rough, new Hole[] { new('N', -2, 3, Pour, 4) }, Surface.Stone, floor: Surface.Stone, floorTint: Cinder);
        _m.Frame(V(-2, Pour, 14.4f), 0);
        bool cold = Did("spiral"), open = Did("rejects");
        // The grate runs across the room.
        Bars(V(-5.85f, Pour, 21), 4.3f, 3.8f, false);
        Bars(V(1.85f, Pour, 21), 4.3f, 3.8f, false);
        Paint.Block(V(-2, Pour + 4f, 21), V(12, 2.2f, .3f), Basalt, rough: .012f);
        _m.Solid(V(-2, Pour + 4f, 21), V(12, 2.2f, .3f));
        var gate = Door("RejectGate", V(-2, Pour, 21), false, open, Gate.Make.Grille);
        var tray = V(-6.4f, Pour, 17.4f);
        Paint.Block(tray, V(1.8f, .8f, 1.8f), Basalt, rough: .02f);
        foreach (int s in new[] { -1, 1 }) { Paint.Block(tray + V(s * .84f, .8f, 0), V(.12f, .14f, 1.8f), Mason.Iron, rough: .004f); Paint.Block(tray + V(0, .8f, s * .84f), V(1.6f, .14f, .12f), Mason.Iron, rough: .004f); }
        _m.Solid(tray, V(1.8f, .85f, 1.8f));
        Mesh Coiled() => _m.Loose(() => { for (int i = 0; i < 40; i++) { float a = i * .5f, b = (i + 1) * .5f; Paint.Shaft(Radial(a) * .34f + Up(i * .014f), Radial(b) * .34f + Up((i + 1) * .014f), .055f, .055f, Colors.White, 6); } });
        var spiral = _m.Put(new Casting { Name = "Spiral", Shape = Coiled(), Now = cold ? Casting.State.Empty : Casting.State.Molten, Cools = 1.6f }, tray + Up(.86f));
        bool firm = false;
        spiral.Firmed += () => { firm = true; Overlay.Whisper("It pings, and pings again, and is black."); };
        var snow = Flurry("TraySnow", tray + Up(3.6f), V(.7f, .1f, .7f), 2.6f);
        float left = 0f;
        _watch += () => { left -= 1f / Engine.PhysicsTicksPerSecond; snow.Emitting = left > .4f; };
        Pipe(Paint("8fb2c4"), .14f, V(-7.8f, -7.2f, 17.4f), tray + V(0, 5.4f, 0), tray + V(0, 3.9f, 0));
        Crank("TrayTap", V(-4.4f, Pour, 16.4f), Lang.Key("Open the snow tap"), () => { left = 2f; Sfx.Play("snow_fall", tray + Up(2)); spiral.Quench(); }).When = () => spiral.Now == Casting.State.Molten && left <= 0f;
        var winch = V(2.2f, Pour, 18.6f);
        Paint.Block(winch + V(.6f, 0, 0), V(.5f, 1.4f, 1.6f), Mason.Oak, rough: .01f);
        _m.Solid(winch + V(.6f, 0, 0), V(.5f, 1.4f, 1.6f));
        Paint.Shaft(winch + V(.3f, 1f, -.7f), winch + V(.3f, 1f, .7f), .2f, .2f, Mason.Iron, 10);
        var thread = _m.Put(new MeshInstance3D { Name = "Thread", Mesh = Coiled(), MaterialOverride = VaultKit.Pigment(new Color("4d4a55"), 0f, .5f), Visible = cold }, winch + V(.3f, 1f, -.28f));
        thread.Rotation = new Vector3(Pi / 2f, 0, 0);
        _m.Put(new Spot3 { Name = "SpiralSpot", Does = Lang.Key("Take the spiral"), When = () => firm && !Did("spiral"), Done = () => { Mark("spiral"); spiral.Visible = false; thread.Visible = true; Sfx.Play("item_take", tray); Overlay.Whisper("It sits in the thread of the winch as if it had never been thrown away."); } }, tray + V(1.2f, .8f, 0));
        Crank("RejectWinch", winch + V(-.7f, 0, 0), Lang.Key("Wind up the grate"), () => { if (!Did("spiral")) { Sfx.Play("stone_knock", winch); Overlay.Whisper("The winch turns, and nothing turns with it. Its thread is missing."); return; } Mark("rejects"); gate.Open(); }).When = () => !Did("rejects");
        if (!cold) _m.Put(new Sight { Name = "SpiralSight", Words = SpiralWords, Near = 1.6f }, tray + V(.4f, .3f, 1.3f));
        // Five masks, from angry to calm.
        for (int i = 0; i < 5; i++)
        {
            Paint.At = new Transform3D(new Basis(Vector3.Up, Pi), V(-6f + i * 2f, Pour + 2.4f, 25.9f));
            Paint.Face(V(-.34f, .3f, .06f), V(.34f, .3f, .06f), V(0, -.5f, .14f), Vector3.Zero, Cream * (.7f + .07f * i));
            foreach (int s in new[] { -1, 1 }) Paint.Beam(V(s * .24f, .1f + .1f * (1f - i / 4f), .12f), V(s * .07f, .1f - .1f * (1f - i / 4f), .14f), .05f, .03f, Night, Vector3.Up);
            if (i < 4) Paint.Beam(V(-.1f + .02f * i, -.18f, .15f), V(.1f - .02f * i, -.18f, .15f), .03f, .03f, Night, Vector3.Up);
            Paint.Ring3(V(0, 0, 0), Vector3.Back, .62f, .05f, i == 4 ? Gold : Mason.Iron, 20);
            Paint.At = Transform3D.Identity;
        }
        _m.Put(new Sight { Name = "MaskSight", Words = MaskWords, Near = 2.4f }, V(-2, Pour + .3f, 24.4f));
        _m.Put(new Coffer { Name = "RejectCoffer", Id = Prefix + "coffer_rejects", Holds = new[] { "honey:2", "bread:2" } }, V(2.4f, Pour, 24.6f), Pi);
        for (int i = 0; i < 8; i++) Paint.Block(V(-7f + (i * 1.9f) % 9f, Pour + .02f, 22.4f + (i * 1.3f) % 2.6f), V(.5f, .3f, .4f), Mason.Iron * Paint.Range(.9f, 1.5f), i * 1.1f, rough: .06f);
        Lamps((V(-8, -9.4f, 19), Vector3.Right), (V(4, -9.4f, 23.4f), Vector3.Left));
        Jug(V(3, Pour, 16));
        _m.Close();
    }

    /// <summary>16: four sleeves in one line, and behind the last door a white stroke across the floor.</summary>
    private void TemperWalk()
    {
        _m.Open("TemperWalk");
        _m.Shell(-50, -27, Walk, -3.6f, -14, 6, White, new Hole[] { new('E', -6.8f, 3, Walk, 4), new('W', -2, 3, Walk, 4) }, floorTint: Flag);
        _m.Frame(V(-27, Walk, -6.8f), -Pi / 2f);
        _m.Frame(V(-50, Walk, -2), Pi / 2f, sign: Robe);
        const float eye = Walk + 1.5f;
        bool done = Did("sleeves");
        Mark_(V(-29.4f, Walk, -2), Vector3.Left);
        var gate = Door("CourtGate", V(-50.5f, Walk, -2), true, done, Gate.Make.Grille);
        var row = Row("Sleeves", done, Lang.Key("Four sleeves, and the light falls through all of them at once. So can a spear."), Ring("Sleeve1", V(-34f, eye, -2), Pi / 2f, 6f), Ring("Sleeve2", V(-38.4f, eye, -2), Pi / 2f, 6f), Ring("Sleeve3", V(-42.8f, eye, -2), Pi / 2f, 6f), Ring("Sleeve4", V(-47.2f, eye, -2), Pi / 2f, 6f));
        row.Pierced += () => { Mark("sleeves"); gate.Open(); Music.Sting("solved"); };
        // Racks with blades that hang in the draught to harden.
        foreach (int s in new[] { -1, 1 })
            for (int i = 0; i < 5; i++)
            {
                float x = -31f - i * 4f, z = s < 0 ? -13.4f : 5.4f;
                Paint.Beam(V(x - 1.4f, Walk + 3f, z), V(x + 1.4f, Walk + 3f, z), .1f, .12f, Mason.Iron);
                for (int k = 0; k < 4; k++) Paint.Face(V(x - 1.1f + k * .7f, Walk + 2.95f, z), V(x - .86f + k * .7f, Walk + 2.95f, z), V(x - .98f + k * .7f, Walk + 1.5f - .1f * k, z), V(x, Walk + 2f, z - s * 3f), Mason.Iron * 1.7f);
            }
        for (int i = 0; i < 5; i++) Paint.Beam(V(-29f - i * 4.6f, -4f, -14), V(-29f - i * 4.6f, -4f, 6), .5f, .6f, Tar);
        for (int i = 0; i < 4; i++) _m.Sconce(V(-30f - i * 6f, -7.4f, i % 2 == 0 ? 6 : -14), i % 2 == 0 ? Vector3.Forward : Vector3.Back, 10f, 1.6f);
        Pall(V(-49.94f, -4.6f, 3), Pi / 2f, 1.8f, 4.6f, Robe * .7f);
        Pall(V(-49.94f, -4.6f, -7), Pi / 2f, 1.8f, 4.6f, Robe * .7f);
        for (int i = 0; i < 3; i++) Jug(V(-28.2f, Walk, 2f + i * 1.3f), true);
        _m.Put(new ArrowRack { Fills = 30 }, V(-28f, Walk, -12.6f), -Pi / 4f);
        Rest("WalkRest", V(-29.4f, Walk, -4), Pi / 2f, V(4, 3, 7));
        Rest("CourtRest", V(-47.6f, Walk, -2), Pi / 2f, V(3, 3, 6));
        _m.Close();
    }
}

/// <summary>A place where one thing can be done, by hand.</summary>
public partial class Spot3 : Node3D, IUsable
{
    public string Does = "";
    public Func<bool> When = () => true;
    public Action Done;
    public string Prompt => Does;
    public Vector3 Spot => GlobalPosition;
    public float Range => 1.8f;
    public bool CanUse(Player.PlayerController hero) => When();
    public override void _Ready() => AddToGroup(IUsable.Group);
    public void Use(Player.PlayerController hero) => Done?.Invoke();
}
