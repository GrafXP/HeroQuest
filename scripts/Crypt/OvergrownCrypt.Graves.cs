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
using HeroQuest.Weights;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Crypt;

// 07 Listening post, 08 Empty grave, 09 Mason's bench, 10 Ash chapel, 20 Mason's name, and the stair to 11.
public partial class OvergrownCrypt
{
    // [texts]
    private const string HandWords = "A hand of stone, as large as a cart, cupped around the roots. It is not holding them back. It is listening.";
    private const string GraveWords = "A grave for one, and five hollows around it, each as long as a sword. Nobody has ever lain here.";
    private const string BenchWords = "Chisels, sorted by width. Beside them a drawing: a wall, a sword, and two strokes of chalk.";
    private const string NameWords = "On the underside, where nobody was meant to look: I built it. They told me it was a tomb. I scored the walls, so that somebody can get out.";
    // [/texts]

    /// <summary>The trunk opens from here. Behind the roots something knocks.</summary>
    private void ListeningPost()
    {
        _m.Open("ListeningPost");
        _m.Shell(10, 30, Grave, -.4f, -8, 8, Lime, new Hole[] { new('E', -6, 3, Grave, 4), new('W', 0, 3, Grave, 4), new('S', 22, 3, Grave, 4) });
        _m.Frame(V(30, Grave, -6), -Pi / 2f);
        _m.Frame(V(10, Grave, 0), Pi / 2f, sign: Moss_);
        Crank("HollowCrank", V(13f, Grave, 3.4f), Lang.Key("Open the hollow trunk"), () =>
        {
            Mark("hollow");
            GetNode<Gate>("HollowTrunk/TrunkDoor7").Open();
            GetNode<Gate>("HollowTrunk/TrunkDoor3").Open();
            Music.Sting("solved");
            Overlay.Whisper("The trunk of the Elder Root is hollow. A stair winds up to the well, and down past two more doors.");
        }).When = () => !Did("hollow");
        // The hand: four fingers on one side of the arch, a thumb on the other.
        var stone = Paint("bdb39a");
        void Finger(float x, float lean, float high, float thick)
        {
            float y = Grave;
            for (int k = 0; k < 4; k++)
            {
                float h = high * (.32f - .04f * k), w = thick * (1f - .12f * k);
                Paint.Block(V(x + lean * k * k * .12f, y, 6.6f - .16f * k), V(w, h, w * 1.1f), stone * Paint.Range(.8f, .98f), lean * .1f, .06f, .02f);
                y += h * .98f;
            }
        }
        for (int i = 0; i < 4; i++) { Finger(16.4f + i * 1.12f, 1f, 4.6f + .5f * Sin(i * 1.1f + .4f), 1.02f); _m.Solid(V(16.6f + i * 1.12f, Grave, 6.7f), V(1.1f, 4f, 1.4f)); }
        Finger(25.4f, -1.3f, 3.6f, 1.25f);
        _m.Solid(V(25.4f, Grave, 6.7f), V(1.3f, 3.4f, 1.4f));
        // A sill between them, no higher than a step.
        Paint.Block(V(20.6f, Grave, 7.4f), V(11f, .33f, 1.1f), stone * .8f, rough: .02f);
        _m.Solid(V(20.6f, Grave, 7.4f), V(11f, .33f, 1.1f));
        Curtain("ListenCurtain", V(22, Grave, 7.65f), 0, V(0, 2.2f, -.6f), Vector3.Forward, true);
        _m.Put(new WickLamp { Name = "ListenLamp", StartLit = Did("greatsword") }, V(24.2f, Grave, 5.2f));
        _m.Put(new Sight { Name = "HandSight", Words = HandWords, Near = 2.2f }, V(18.4f, Grave + .3f, 4.8f));
        float wait = 4f;
        _watch += () =>
        {
            if (Did("greatsword") || (wait -= 1f / Engine.PhysicsTicksPerSecond) > 0f) return;
            wait = 6.4f;
            if (Hero(this) is { } hero && hero.GlobalPosition.DistanceTo(V(22, Grave, 8)) < 26f) Sfx.Play("grave_knock", V(24, Grave - 1f, 17));
        };
        Lamps((V(10, Grave + 3.4f, -5), Vector3.Right), (V(20, Grave + 3.4f, -8), Vector3.Back), (V(30, Grave + 3.4f, 2), Vector3.Left));
        Ribs(10, 30, -8, 8, -.4f, 5);
        for (int i = 0; i < 4; i++) Niche(V(14f + i * 3.4f, Grave + 1.1f, -7.96f), 0, (i + 1) % 3);
        Jug(V(29, Grave, 6.8f));
        Jug(V(11, Grave, -7), true);
        Rest("ListenRest", V(27, Grave, -5.4f), Pi / 2f, V(4, 3, 4));
        _m.Close();
    }

    /// <summary>08: the greatsword holds up a slab over a grave with nobody in it.</summary>
    private void EmptyGrave()
    {
        _m.Open("EmptyGrave");
        _m.Shell(14, 34, Grave, 1, 9, 27, Lime, new Hole[] { new('N', 22, 3, Grave, 4), new('E', 18, 3, Grave, 4) });
        _m.Frame(V(22, Grave, 9), 0);
        _m.Frame(V(34, Grave, 18), -Pi / 2f, sign: Robe);
        bool taken = Did("greatsword");
        var door = Door("GraveDoor", V(34.5f, Grave, 18), true, taken);
        var middle = V(24, Grave, 18.6f);
        // The grave, its slab, and what holds it: first a sword, later a block that has slid in.
        Paint.Block(middle, V(2.3f, .02f, 3.6f), Night * .6f, rough: 0f);
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Block(middle + V(s * 1.3f, 0, 0), V(.42f, .5f, 4.3f), Dressed * .9f, rough: .015f);
            Paint.Block(middle + V(0, 0, s * 2f), V(2.3f, .5f, .42f), Dressed * .84f, rough: .015f);
            _m.Solid(middle + V(s * 1.3f, 0, 0), V(.42f, .5f, 4.3f));
            _m.Solid(middle + V(0, 0, s * 2f), V(2.3f, .5f, .42f));
        }
        _m.Solid(middle, V(2.3f, .3f, 3.6f));
        var slab = _m.Put(new Node3D { Name = "GraveSlab" }, middle + V(0, .5f, 2.1f));
        slab.Rotation = new Vector3(.42f, 0, 0);
        slab.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { Paint.Block(V(0, 0, -2.1f), V(2.7f, .3f, 4.2f), Dressed, rough: .02f); Paint.Beam(V(0, .31f, -3.6f), V(0, .31f, -.8f), .12f, .03f, Slate); Paint.Beam(V(-.5f, .31f, -3f), V(.5f, .31f, -3f), .12f, .03f, Slate); }) });
        var lying = new StaticBody3D { Name = "SlabBody", CollisionLayer = Combat.Layers.World, CollisionMask = 0 };
        VaultKit.Box(lying, V(2.7f, .3f, 4.2f), V(0, .15f, -2.1f));
        slab.AddChild(lying);
        var prop = _m.Put(new AnimatableBody3D { Name = "GraveProp", CollisionLayer = Combat.Layers.World, CollisionMask = 0, SyncToPhysics = false }, middle + V(taken ? .7f : 2.4f, 0, -.9f));
        prop.AddToGroup("noclimb");
        VaultKit.Box(prop, V(.62f, 2.2f, .62f), Up(1.1f));
        prop.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { Paint.Block(Vector3.Zero, V(.6f, 2.1f, .6f), Slate, rough: .02f); Paint.Block(Up(2.1f), V(.8f, .16f, .8f), Dressed, rough: .01f); }) });
        // Five hollows in the floor, like the rays of a star.
        for (int i = 0; i < 5; i++)
        {
            float a = -Pi / 2f + i * Tau / 5f;
            Paint.At = new Transform3D(new Basis(Vector3.Up, -a), middle + Radial(a) * 4.9f + Up(.012f));
            Paint.Quad(V(-1.1f, 0, -.12f), V(1f, 0, -.16f), V(1f, 0, .16f), V(-1.1f, 0, .12f), Night);
            Paint.Quad(V(.7f, .002f, -.46f), V(.84f, .002f, -.46f), V(.84f, .002f, .46f), V(.7f, .002f, .46f), Night);
            Paint.Ring(V(1.5f, .002f, 0), .26f, .26f, Night, 14);
            Paint.Ring(V(1.5f, .006f, 0), .19f, .19f, TheSink.Signs[i].SrgbToLinear() * (i == 3 ? 1f : .55f), 12);
            Paint.At = Transform3D.Identity;
        }
        Paint.Ring(middle + Up(.01f), 6.9f, .16f, Brass, 60);
        _m.Put(new Keepsake { Name = "Greatsword", Id = "greatsword", Event = Prefix + "greatsword", Lift = .5f }, middle + V(-.7f, .5f, -2f));
        _m.Put(new Sight { Name = "GraveSight", Words = GraveWords, Near = 2f }, middle + V(-3f, .3f, .6f));
        if (!taken)
            _watch += () =>
            {
                if (door.IsOpen || !Did("greatsword") || Hero(this) is not { } hero || hero.Current == Player.PlayerController.State.Find) return;
                door.Open();
                CreateTween().TweenProperty(prop, "position:x", middle.X + .7f, .7f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                Sfx.Play("stone_slide", middle, 2f);
                Music.Sting("solved");
                Overlay.Whisper("The knocking has stopped.");
            };
        _m.Shine(V(24, .9f, 13), middle, 26f, 9f, new Color(1f, .97f, .84f), 2.2f);
        Lamps((V(14, Grave + 3.6f, 14), Vector3.Right), (V(14, Grave + 3.6f, 23), Vector3.Right), (V(28, Grave + 3.6f, 27), Vector3.Forward), (V(34, Grave + 3.6f, 13), Vector3.Left));
        Ribs(14, 34, 9, 27, 1, 5);
        for (int i = 0; i < 10; i++) Niche(V(i < 5 ? 14.04f : 33.96f, Grave + .9f + (i % 2) * 2.3f, new[] { 10.8f, 12.4f, i < 5 ? 18.4f : 15f, 22f, 25.4f }[i % 5]), i < 5 ? Pi / 2f : -Pi / 2f, i % 3);
        Pall(V(18, -.8f, 26.95f), Pi, 1.5f, 4.4f, Vermilion);
        foreach (var (x, z) in new[] { (15f, 26f), (16f, 26.2f) }) Jug(V(x, Grave, z));
        Jug(V(33, Grave, 26), true);
        Rest("GraveRest", V(22, Grave, 11.2f), Pi, V(5, 3, 3));
        _m.Close();
    }

    /// <summary>Two walls that somebody has scored with chalk. Behind the second one burns a lamp.</summary>
    private void MasonsBench()
    {
        _m.Open("MasonsBench");
        _m.Shell(35, 53, Grave, 1, 9, 27, Lime, new Hole[] { new('W', 18, 3, Grave, 4), new('S', 47, 3, Grave, 4), new('N', 47, 2.4f, Grave, 2.8f) });
        _m.Frame(V(35, Grave, 18), Pi / 2f);
        _m.Frame(V(47, Grave, 27), Pi, sign: Robe);
        foreach (var (z0, z1) in new[] { (9f, 16.5f), (19.5f, 27f) }) _m.Box(40.6f, 41.4f, Grave, 1, z0, z1, Surface.Stone, Rough, "Walls", "EW" + (z0 < 10f ? "S" : "N"));
        _m.Box(40.6f, 41.4f, Grave + 4, 1, 16.5f, 19.5f, Surface.Stone, Rough, "Walls", "EWB");
        _m.Frame(V(40.6f, Grave, 18), -Pi / 2f);
        Wall("BenchWall", V(41, Grave, 18), Pi / 2f, "panel1", null);
        // The alcove. As soon as it is open its light crosses the room.
        Ray("BenchLamp", V(47, Grave + 1.7f, 6.4f), Vector3.Back);
        Wall("LampWall", V(47, Grave, 8.7f), 0, "panel2", () => Music.Sting("solved"), new Vector2(2.4f, 2.8f));
        Curtain("BenchCurtain", V(47, Grave, 26.65f), 0, V(0, 1.7f, -.6f), Vector3.Forward);
        // The bench of a mason who could not get himself to build it well.
        var bench = V(37.6f, Grave, 24.6f);
        Paint.Block(bench + Up(.8f), V(1.5f, .14f, 3.6f), Mason.Oak, rough: .008f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(bench + V(0, 0, s * 1.5f), V(1.3f, .82f, .2f), Tar, rough: .006f);
        for (int i = 0; i < 6; i++) { var p = bench + V(-.3f, .95f, -1.4f + i * .3f); Paint.Beam(p, p + V(.4f, 0, 0), .03f + .012f * i, .03f, Mason.Iron); Paint.Shaft(p - V(.26f, 0, 0), p, .04f, .04f, Mason.Pine, 6); }
        Paint.Block(bench + V(.1f, .94f, 1f), V(.9f, .012f, .7f), Cream, .1f, rough: 0f);
        _m.Solid(bench, V(1.5f, .94f, 3.6f));
        _m.Put(new Sight { Name = "BenchSight", Words = BenchWords, Near = 2f }, bench + V(1f, .3f, .4f));
        foreach (var (x, z, k) in new[] { (51.4f, 11f, 1.2f), (50f, 10.4f, .9f), (51.8f, 24f, 1.3f), (43.2f, 25.6f, 1f) }) { Paint.Block(V(x, Grave, z), V(k, k * .8f, k), Dressed * Paint.Range(.7f, .95f), x, rough: .02f); _m.Solid(V(x, Grave, z), V(k, k * .8f, k)); }
        Lamps((V(35, Grave + 3.4f, 12.6f), Vector3.Right), (V(38, Grave + 3.4f, 27), Vector3.Forward), (V(53, Grave + 3.4f, 18), Vector3.Left), (V(42.4f, Grave + 3.4f, 9), Vector3.Back));
        Ribs(35, 53, 9, 27, 1, 5);
        Jug(V(36, Grave, 10), true);
        Jug(V(52, Grave, 26));
        _m.Close();
        _m.Open("LampAlcove");
        _m.Shell(45.8f, 48.2f, Grave, Grave + 3.4f, 5.4f, 8, Rough, new Hole[] { new('S', 47, 2.4f, Grave, 2.8f) }, Surface.Stone);
        _m.Close();
    }

    /// <summary>
    /// One lamp, and two roots that feel it: the curtain before a scored wall, and behind the wall the bud of a span. What
    /// opens the way in takes the bridge away. So the hood has to fall when the hero is through.
    /// </summary>
    private void AshChapel()
    {
        const float line = 41.2f;
        _m.Open("AshChapel");
        _m.Shell(35, 55, Grave, 3, 28, 50, Lime, new Hole[] { new('N', 47, 3, Grave, 4), new('W', 40, 3, Grave, 4), new('E', 36, 3, Grave, 4) });
        _m.Frame(V(47, Grave, 28), 0);
        _m.Frame(V(35, Grave, 40), Pi / 2f, sign: Robe);
        var lamp = _m.Put(new HoodLamp { Name = "AshLamp", Way = Vector3.Left, Foot = 1.6f, Fed = Did("ash") }, V(51.4f, Grave + 1.6f, line));
        var wick = Crank("AshWick", V(51.4f, Grave, 43.2f), Lang.Key("Turn up the wick"), () => { lamp.Fed = true; Sfx.Play("torch_light", lamp.GlobalPosition, 0f, 1.2f); });
        wick.When = () => !lamp.Fed;
        Plume("AshFeather", V(51.8f, Grave + 3.2f, 39.8f), -Pi / 2f, lamp.Toggle, foot: Grave);
        Paint.Shaft(V(51.8f, Grave + 2.6f, 39.8f), V(51.4f, Grave + 2.1f, line), .02f, .02f, Mason.Iron, 4);
        Curtain("AshCurtain", V(35.4f, Grave, 40), Pi / 2f, V(-(line - 40f), 1.6f, .6f), Vector3.Back);
        Wall("AshWall", V(34.8f, Grave, 40), Pi / 2f, "ash", () => Overlay.Whisper("The light goes on through the gap. Behind it, too, something draws back."));
        Wall("NameWall", V(55.4f, Grave, 36), Pi / 2f, "mason", null);
        // Benches of ash wood, a cold hearth, and soot on everything.
        foreach (float x in new[] { 39f, 42f }) { Paint.Block(V(x, Grave + .42f, 46.6f), V(.6f, .1f, 4.4f), Mason.Oak * .7f, rough: .01f); _m.Solid(V(x, Grave, 46.6f), V(.6f, .52f, 4.4f)); foreach (int s in new[] { -1, 1 }) Paint.Block(V(x, Grave, 46.6f + s * 1.9f), V(.5f, .42f, .14f), Tar, rough: .005f); }
        var hearth = V(40.6f, Grave, 32f);
        Paint.Shaft(hearth, hearth + Up(.5f), 1.7f, 1.6f, Slate, 18);
        Paint.Shaft(hearth + Up(.5f), hearth + Up(.56f), 1.3f, 1.2f, Night, 16);
        for (int i = 0; i < 7; i++) { float a = i * 2.4f; Paint.Shaft(hearth + Radial(a) * 1f + Up(.56f), hearth + Radial(a + 2.6f) * .8f + Up(.74f), .07f, .05f, Night * 1.6f, 6); }
        _m.Solid(hearth, 1.6f, .56f);
        for (int i = 0; i < 5; i++) Guard(V(38.4f + i * 3.4f, Grave, 48.9f), Pi, i, 2.8f, stone: Paint("7d766a"));
        Lamps((V(35, Grave + 3.6f, 31), Vector3.Right), (V(35, Grave + 3.6f, 47), Vector3.Right), (V(55, Grave + 3.6f, 47), Vector3.Left), (V(55, Grave + 3.6f, 31), Vector3.Left));
        _m.Shine(V(41, 2.8f, 38), V(44, Grave, 39), 40f, 6f, new Color(.95f, 1f, .84f), 2f);
        Ribs(35, 55, 28, 50, 3, 5);
        _m.Put(new ArrowRack { Name = "AshRack", Fills = 30 }, V(53.8f, Grave, 29.2f));
        Jug(V(36, Grave, 29), true);
        Jug(V(54, Grave, 49));
        Rest("AshRest", V(47, Grave, 30.4f), Pi, V(5, 3, 3));
        _m.Close();

        // The pit behind the wall.
        const float pit = -11f, edge = 29.5f, bank = 21f, high = Grave + 1.5f;
        _m.Open("AshPit");
        _m.Shell(14, 34, pit, 1, 33, 47, Lime, new Hole[] { new('E', 40, 3, Grave, 4), new('W', 40, 3, high, 4) }, floor: Surface.Straw, floorTint: Moss_, level: Grave);
        _m.Ledge(edge, 34, 33, 47, pit, Grave, sides: "W");
        _m.Ledge(14, bank, 33, 47, pit, high, rim: false, sides: "E");
        _m.Stair(V(22.2f, pit, 45.2f), V(edge, Grave, 45.2f), 2.8f);
        MossFloor(bank, edge, 34, 43, pit);
        var bud = V(30.6f, Grave + 1.6f, line);
        Paint.Shaft(bud with { Y = Grave } - V(.3f, 0, 0), bud - V(.36f, .2f, 0), .16f, .12f, RootPale, 8);
        _m.Put(new RootSpan { Name = "AshSpan", To = V(bank - edge - .3f, 1.5f, 0), BudAt = bud - V(edge + .1f, Grave, 39f), BudLooks = Vector3.Right }, V(edge + .1f, Grave, 39f));
        _m.Frame(V(14, high, 40), Pi / 2f);
        _m.Put(new ArrowRack { Name = "PitRack", Fills = 30 }, V(32.8f, Grave, 34.2f));
        Lamps((V(34, Grave + 3.4f, 36), Vector3.Left), (V(14, Grave + 4.6f, 36), Vector3.Right), (V(25, Grave + 2f, 33), Vector3.Back));
        Ribs(14, 34, 33, 47, 1, 5);
        _m.Shine(V(25, .8f, 38), V(25, pit, 39), 36f, 5f, new Color(.95f, 1f, .84f), 2f);
        Jug(V(15, high, 34), true);
        Rest("PitRest", V(32.4f, Grave, 38), Pi / 2f, V(3, 3, 5));
        Rest("PitEnd", V(17, high, 40), Pi / 2f, V(5, 3, 5));
        _m.Close();
    }

    private void ScribeStair()
    {
        const float high = Grave + 1.5f;
        _m.Open("ScribeStair");
        _m.Shell(-11, 13, Scribe, 1, 37, 43, Rough, new Hole[] { new('E', 40, 3, high, 4), new('N', -9, 3, Scribe, 4) }, Surface.Stone);
        _m.Ledge(10, 13, 37, 43, Scribe, high, sides: "W");
        _m.Stair(V(-6.6f, Scribe, 40), V(10, high, 40), 6f);
        Lamps((V(11.4f, high + 3.4f, 43), Vector3.Forward), (V(3, -6.4f, 37), Vector3.Back), (V(-4, -9.6f, 43), Vector3.Forward), (V(-11, Scribe + 3.4f, 42), Vector3.Right));
        for (int i = 0; i < 4; i++) Niche(V(-3f + i * 3.6f, -11f + i * 1.8f, 42.96f), Pi, (i + 1) % 3);
        Tuft(V(-10, Scribe, 42), .6f);
        _m.Close();
    }

    /// <summary>20: roots that lift a slab when a stone stands on the plate, and what is written below.</summary>
    private void MasonsName()
    {
        _m.Open("MasonsName");
        _m.Shell(56, 70, Grave, -.5f, 30, 44, Lime, new Hole[] { new('W', 36, 3, Grave, 4) });
        bool done = Did("name");
        var table = V(65.6f, Grave, 37);
        // The roots under the slab feel a ray from the ceiling, and a shutter on a rod can cross it.
        var bud = V(65.6f, Grave + .5f, 40.2f);
        var ray = Ray("NameLamp", V(bud.X, -.7f, bud.Z), Vector3.Down, true);
        _m.Shine(V(bud.X, -.7f, bud.Z), bud, 12f, 7f, new Color(1f, .97f, .84f), 2f);
        bool pressed = false;
        var roots = _m.Put(new RootWrap { Name = "NameRoots", R = 1.3f, High = 1.7f, BudAt = bud - table, BudLooks = Vector3.Up }, table);
        Paint.Shaft(bud - Up(.5f), bud - Up(.3f), .22f, .16f, RootPale, 8);
        var slab = _m.Put(new AnimatableBody3D { Name = "NameSlab", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = false }, table + Up(.2f));
        slab.AddToGroup("noclimb");
        VaultKit.Box(slab, V(3.4f, .36f, 2.6f), Up(.18f));
        slab.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { Paint.Block(Vector3.Zero, V(3.4f, .36f, 2.6f), Dressed, rough: .02f); Paint.Beam(V(-1f, .37f, 0), V(1f, .37f, 0), .14f, .03f, Slate); }) });
        Paint.Block(table, V(3f, .2f, 2.2f), Night, rough: 0f);
        var coffer = _m.Put(new Coffer { Name = "NameCoffer", Id = "coffer_crypt_name", Holds = new[] { "sunwort:2" } }, table + V(-2.9f, 0, -3.8f), Pi / 2f);
        var words = _m.Put(new Sight { Name = "NameSight", Words = NameWords, Near = 2.4f }, table + V(-1.4f, -4f, 0));
        var shutter = _m.Put(new AnimatableBody3D { Name = "NameShutter", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = false }, V(bud.X + 1.7f, Grave + 3.2f, bud.Z));
        VaultKit.Box(shutter, V(1.3f, .1f, 1.3f), Vector3.Zero);
        shutter.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { Paint.Block(-Up(.05f), V(1.3f, .1f, 1.3f), Vermilion, rough: .006f); Paint.Beam(V(0, 0, 0), V(2.6f, 0, 0), .06f, .06f, Mason.Iron); }) });
        var plate = _m.Put(new WeighPlate { Name = "NamePlate", Needs = 2, Size = 1.6f }, V(59.6f, Grave, 41.4f));
        plate.Moved += on => { pressed = on; Sfx.Play("lamp_hood", shutter.GlobalPosition); };
        _m.Line(Mason.Iron, .03f, 0f, V(59.6f, Grave + .02f, 42.6f), V(59.6f, Grave + 3.2f, 43.9f), V(67.4f, Grave + 3.2f, 43.9f));
        _m.Put(new Cargo { Name = "NameStone", Kind = Load.Stone }, V(58.2f, Grave + .02f, 32.4f));
        float lift = done ? 1f : 0f;
        _watch += () =>
        {
            float dt = 1f / Engine.PhysicsTicksPerSecond;
            shutter.Position = shutter.Position with { X = MoveToward(shutter.Position.X, bud.X + (pressed ? 0f : 1.7f), dt * 1.8f) };
            // The slab lies on them: they carry it up, and let it down again.
            float before = lift;
            lift = MoveToward(lift, Did("name") ? 1f : Clamp((roots.Place - .25f) * 1.5f, 0f, 1f), dt * .8f);
            if (lift == before && lift is not (0f or 1f)) return;
            slab.Position = table + Up(.2f + 1.5f * lift);
            slab.Rotation = new Vector3(.32f * lift, 0, 0);
            words.Position = table + V(-1.4f, lift > .9f ? .4f : -4f, 0);
            if (lift < 1f || Did("name")) return;
            Mark("name");
            Music.Sting("solved");
        };
        foreach (float x in new[] { 57.4f, 68.6f }) foreach (float z in new[] { 31.4f, 42.6f }) if (x > 60f || z < 35f) { if (x < 60f) continue; Paint.Block(V(x, Grave, z), V(1.1f, .9f, 1.1f), Dressed * .8f, x, rough: .02f); _m.Solid(V(x, Grave, z), V(1.1f, .9f, 1.1f)); }
        Lamps((V(62, Grave + 3.4f, 30), Vector3.Back), (V(70, Grave + 3.4f, 34), Vector3.Left), (V(62, Grave + 3.4f, 44), Vector3.Forward));
        Ribs(56, 70, 30, 44, -.5f, 4);
        Jug(V(57, Grave, 43), true);
        _m.Close();
    }
}
