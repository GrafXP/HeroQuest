using Godot;
using HeroQuest.Audio;
using HeroQuest.Dungeon;
using HeroQuest.Weights;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Monastery;

// 04 Bread ovens, 05 Last place at table, 18 Proofing room, 06 Washhouse, 07 Linen lift.
public partial class Monastery
{
    private void Oven(Vector3 at, float size, bool warm = true)
    {
        // A dome of brick with its mouth to the north.
        for (int j = 0; j < 5; j++)
        {
            float a = j * .32f, b = (j + 1) * .32f;
            Paint.Shaft(at + Up(.7f + Sin(a) * 1.5f * size), at + Up(.7f + Sin(b) * 1.5f * size), Cos(a) * 1.6f * size, Max(.05f, Cos(b)) * 1.6f * size, Tile * (j % 2 == 0 ? .92f : .8f), 14);
        }
        Paint.Block(at, V(3.5f * size, .72f, 3.3f * size), Grey * .9f, rough: .015f);
        var mouth = at + V(0, .75f, -1.55f * size);
        for (int i = 0; i < 7; i++)
        {
            float a = Pi * i / 7f, b = Pi * (i + 1) / 7f;
            Paint.Beam(mouth + V(Cos(a) * .62f, Sin(a) * .7f + .1f, 0), mouth + V(Cos(b) * .62f, Sin(b) * .7f + .1f, 0), .3f, .22f, Pale * Paint.Range(.7f, .9f), Vector3.Back);
        }
        Paint.Block(mouth + V(0, -.02f, .06f), V(1.1f, .82f, .1f), Ink, rough: 0f);
        Paint.Block(at + Up(.7f + 1.4f * size), V(.7f, 7f, .7f), Tile * .8f, rough: .02f);
        _m.Solid(at, V(3.3f * size, 2.4f, 3.1f * size));
        if (!warm) return;
        VaultKit.Light(_m.Room, mouth + V(0, .3f, -.5f), new Color("ff8a3a"), 6.5f, 2.2f);
        _m.Put(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(.9f, .5f), Material = VaultKit.Pigment(new Color("ff7a2a"), 2.4f) } }, mouth + V(0, .25f, -.01f), Pi);
        SoundLoop.On(_m.Room, "fire", .7f, mouth);
    }

    /// <summary>A block that weighs eight winds the oven door up. Then it stands in the way.</summary>
    private void BreadOvens()
    {
        _m.Open("Ovens");
        _m.Shell(-16, 1, 0, 7, 12, 27, Lime, new Hole[] { new('N', -9.5f, 3, 0, 4), new('E', 21, 3, 0, 4), new('W', 16, 3, 0, 4) });
        _m.Frame(V(-9.5f, 0, 12), 0);
        _m.Frame(V(-16, 0, 16), Pi / 2f);
        // The lane to the oven door is just wide enough for the block.
        foreach (int s in new[] { -1, 1 }) _m.Box(-5, 1, 0, 3.7f, 21 + s * 1.35f + (s < 0 ? -.6f : 0), 21 + s * 1.35f + (s > 0 ? .6f : 0), Surface.Stone, Grey);
        for (int i = 0; i < 5; i++) Paint.Beam(V(-4.8f + i * 1.3f, 3.85f, 18.9f), V(-4.8f + i * 1.3f, 3.85f, 23.1f), .3f, .3f, Tar);
        Paint.Block(V(-5.02f, 3.7f, 21), V(.3f, .5f, 3.9f), Copper, rough: .01f);
        var door = Door("OvenDoor", V(1.5f, 0, 21), true, Did("oven"));
        var hearth = _m.Put(new WeighPlate { Name = "Hearth", Needs = 8, Stays = true, Pressed = Did("oven") }, V(-2.9f, 0, 21));
        hearth.Moved += down => { if (!down) return; door.Open(); Mark("oven"); Music.Sting("solved"); };
        _m.Put(new PushBlock { Name = "FlourBlock" }, V(-10.6f, .02f, 21));
        // Worn grooves show where it has been pushed all those years.
        foreach (int s in new[] { -1, 1 }) Paint.Quad(V(-12.6f, .008f, 21 + s * .56f), V(-4.3f, .008f, 21 + s * .56f), V(-4.3f, .008f, 21 + s * .68f), V(-12.6f, .008f, 21 + s * .68f), Slate * .7f);
        _m.Line(Copper, .035f, 0f, V(-1.5f, .05f, 21), V(.9f, .05f, 21));

        Oven(V(-13.2f, 0, 25), 1f);
        Oven(V(-9f, 0, 25), 1f);
        Oven(V(-4.8f, 0, 25.4f), .86f, false);
        // A long table with dough under cloths.
        Paint.Block(V(-3.6f, .8f, 14.4f), V(5f, .12f, 1.5f), Oak * 1.1f, rough: .008f);
        foreach (float x in new[] { -5.7f, -1.5f }) foreach (float z in new[] { 13.9f, 14.9f }) Paint.Block(V(x, 0, z), V(.18f, .82f, .18f), Tar, rough: .006f);
        _m.Solid(V(-3.6f, 0, 14.4f), V(5f, .92f, 1.5f));
        for (int i = 0; i < 7; i++)
        {
            var at = V(-5.6f + i * .68f, .93f, 14.4f + Paint.Range(-.4f, .4f));
            Paint.Boulder(at + Up(.06f), .24f, Paint(i % 3 == 0 ? "b9793f" : "e6cf9f"), .6f, 0f, 2, 8);
        }
        foreach (var (x, z, k) in new[] { (-15.2f, 19f, 1f), (-15.3f, 20f, .9f), (-14.6f, 19.5f, .8f), (-.4f, 25.8f, 1f), (.1f, 25f, .8f), (-1.2f, 26.2f, .9f), (.2f, 13f, 1f) }) Sack(V(x, 0, z), k);
        Barrel(V(.2f, 0, 17.6f));
        Barrel(V(-.8f, 0, 17.8f), .8f);
        foreach (var (x, z) in new[] { (-15.3f, 13f), (-14.1f, 12.7f), (-15.2f, 21.6f) }) _m.Put(new Urn(), V(x, 0, z));
        // Shovels for the bread.
        for (int i = 0; i < 3; i++) { var foot = V(-6.7f + i * .45f, .05f, 23.9f); Paint.Shaft(foot, foot + V(.1f, 2.4f, .7f), .03f, .03f, Pine, 6); Paint.Block(foot + V(.1f, 2.3f, .72f), V(.38f, .5f, .05f), Pine, rough: .004f); }
        _m.Lantern(V(-8, 4.9f, 17.4f), 2.1f, 10f, 1.8f);
        _m.Lantern(V(-2.8f, 5.2f, 16.4f), 1.8f, 8f, 1.3f);
        _m.Sconce(V(-.4f, 2.8f, 22.35f), Vector3.Forward, 5f, 1f);
        for (int i = 0; i < 5; i++) Paint.Beam(V(-14.4f + i * 3.5f, 6.75f, 12), V(-14.4f + i * 3.5f, 6.75f, 27), .3f, .4f, Tar);
        _m.Close();
    }

    /// <summary>The abbot's loaf weighs seven. The hero and an iron do, too.</summary>
    private void LastPlace()
    {
        _m.Open("LastPlace");
        _m.Shell(2, 13, 0, 8, 12, 27, Lime, new Hole[] { new('W', 21, 3, 0, 4), new('N', 6, 3, 0, 4) });
        _m.Frame(V(2, 0, 21), Pi / 2f);
        _m.Frame(V(6, 0, 12), 0);
        var back = Door("KitchenBack", V(6, 0, 11.5f), false, Did("brake_kitchen"));
        var brake = _m.Put(new Brake { Name = "KitchenBrake", ByHand = false, Sign = Paint("d9a35a"), Released = Did("brake_kitchen") }, V(12.95f, 0, 14.6f), -Pi / 2f);
        _m.Line(Copper, .06f, 0f, V(12.4f, 1.5f, 14.6f), V(12.4f, 7.2f, 14.6f), V(11.8f, 7.2f, 12f));
        brake.Let += () => { Mark("brake_kitchen"); _hall.Release(true); back.Open(); Told(); };
        var scales = _m.Put(new Scales { Name = "Abbot", Loaf = 7, Settled = Did("brake_kitchen") }, V(7.5f, 0, 19.4f));
        scales.Even += () => brake.Set(true);
        // Steps up to the high pan.
        for (int i = 0; i < 4; i++) _m.Box(8.9f, 10.3f, 0, 1.2f - i * .3f, 20.4f + i * .4f, 20.8f + i * .4f, Surface.Stone, Pale, "Floors", "NSEWT");
        Paint.Ring(V(7.5f, .012f, 19.4f), 3.3f, .16f, Copper, 48, .15f);

        // The loose goods, on a low shelf.
        Paint.Block(V(5.4f, 0, 25.9f), V(6, .16f, 1.3f), Oak, rough: .008f);
        _m.Solid(V(5.4f, 0, 25.9f), V(6, .16f, 1.3f));
        Load("TableIron", Weights.Load.Iron, V(3.4f, .16f, 25.9f));
        Load("TableStone", Weights.Load.Stone, V(4.7f, .16f, 25.9f));
        Load("TableJar1", Weights.Load.Jar, V(6f, .16f, 25.9f));
        Load("TableJar2", Weights.Load.Jar, V(7.2f, .16f, 25.9f));
        Reset("TableReset", V(10.8f, 0, 25.8f), () => Return("TableIron", "TableStone", "TableJar1", "TableJar2"));

        // The frieze: an abbot as heavy as seven, and across from him a short monk who stands in the bowl himself.
        Picture(V(7.6f, 4.6f, 26.96f), Pi, 3.1f, 1.25f, p =>
        {
            Stroke(p, 0, -1f, 0, .72f, .09f, .008f, Gold);
            Stroke(p, -1.9f, .66f, 1.9f, .66f, .08f, .01f, Gold);
            foreach (int s in new[] { -1, 1 })
            {
                Stroke(p, s * 1.9f, .66f, s * 1.9f - .5f, -.42f, .02f, .009f, Gold);
                Stroke(p, s * 1.9f, .66f, s * 1.9f + .5f, -.42f, .02f, .009f, Gold);
                Stroke(p, s * 1.9f - .6f, -.46f, s * 1.9f + .6f, -.46f, .13f, .012f, Copper);
            }
            Monk(p, 1.9f, -.4f, 1.2f, Paint("8e3b35"));
            Monk(p, -1.95f, -.4f, .82f, Teal);
            Disc(p, -1.62f, -.28f, .13f, .016f, Slate * 1.2f, 8);
            for (int i = 0; i < 7; i++) Disc(p, 1.3f + i * .2f, -.72f, .06f, .014f, Gold, 8);
            for (int i = 0; i < 3; i++) Disc(p, -2.45f + i * .2f, -.72f, .06f, .014f, Gold, 8);
            for (int i = 0; i < 4; i++) Disc(p, -1.75f + i * .2f, -.72f, .06f, .014f, Slate * 1.6f, 8);
        });
        _m.Lantern(V(7.5f, 6.4f, 22.6f), 1.6f, 11f, 2f);
        _m.Sconce(V(2, 3.4f, 15), Vector3.Right, 7f, 1.3f);
        _m.Window(V(12.98f, 3.6f, 19.6f), -Pi / 2f, 1.5f, 3f);
        _m.Shine(V(12.4f, 6.4f, 19.6f), V(6.5f, 0, 20), 42f, 4f);
        // A place that was laid and never used.
        Paint.Block(V(4, .74f, 14.2f), V(2.6f, .1f, 1.2f), Oak * 1.1f, rough: .006f);
        foreach (float x in new[] { 2.95f, 5.05f }) Paint.Block(V(x, 0, 14.2f), V(.16f, .75f, .9f), Tar, rough: .006f);
        _m.Solid(V(4, 0, 14.2f), V(2.6f, .84f, 1.2f));
        Paint.Shaft(V(4, .84f, 14.2f), V(4, .86f, 14.2f), .26f, .26f, Pale, 16);
        Paint.Shaft(V(4, .86f, 14.2f), V(4, .98f, 14.2f), .1f, .18f, Paint("c98a5a"), 12);
        for (int i = 0; i < 3; i++) Paint.Beam(V(3.4f + i * 3.6f, 7.7f, 12), V(3.4f + i * 3.6f, 7.7f, 27), .3f, .4f, Tar);
        _m.Close();
    }

    private void Told()
    {
        if (Brakes == 1) Overlay.Whisper("A copper rope runs out over the drum. In the refectory something heavy sags to one side.");
        else Overlay.Whisper("The second rope has gone slack. Nothing holds the hall in the refectory now.");
    }

    /// <summary>Puts loads of the current room back to where they stood.</summary>
    private void Return(params string[] names)
    {
        foreach (string name in names) if (FindChild(name, true, false) is Cargo cargo) cargo.Return();
    }

    /// <summary>+ Two plates at once, and only two hands.</summary>
    private void ProofingRoom()
    {
        _m.Open("Proofing");
        _m.Shell(-27, -17, 0, 5.2f, 12, 22, Lime, new Hole[] { new('E', 16, 3, 0, 4) });
        _m.Frame(V(-17, 0, 16), -Pi / 2f);
        // A narrow store behind bars in the west.
        _m.Box(-25.2f, -24.8f, 0, 5.2f, 15.6f, 22, Surface.Plaster, Lime, "Walls", "EWN");
        _m.Box(-25.2f, -24.8f, 0, 5.2f, 12, 12.6f, Surface.Plaster, Lime, "Walls", "EWS");
        _m.Box(-25.2f, -24.8f, 4, 5.2f, 12.6f, 15.6f, Surface.Plaster, Lime, "Walls", "EWB");
        var bars = Door("LoafBars", V(-25, 0, 14.1f), true, Did("loaf"), Gate.Make.Grille);
        var one = _m.Put(new WeighPlate { Name = "ProofPlate1", Needs = 2, Size = 1.5f, Pressed = Did("loaf") }, V(-19.6f, 0, 19.6f));
        var two = _m.Put(new WeighPlate { Name = "ProofPlate2", Needs = 2, Size = 1.5f, Pressed = Did("loaf") }, V(-22.8f, 0, 19.6f));
        void Both(bool _)
        {
            if (!one.Down || !two.Down || Did("loaf")) return;
            Mark("loaf");
            (one.Stays, two.Stays) = (true, true);
            bars.Open();
            Music.Sting("solved");
        }
        one.Moved += Both;
        two.Moved += Both;
        _m.Line(Copper, .035f, 0f, V(-19.6f, .05f, 20.6f), V(-19.6f, .05f, 21.7f), V(-24.6f, .05f, 21.7f), V(-24.6f, .05f, 15.8f));
        _m.Line(Copper, .035f, 0f, V(-22.8f, .05f, 20.6f), V(-22.8f, .05f, 21.7f));
        Load("ProofJar1", Weights.Load.Jar, V(-18.2f, 0, 12.9f));
        Load("ProofJar2", Weights.Load.Jar, V(-19.2f, 0, 12.8f));
        Load("ProofStone", Weights.Load.Stone, V(-20.6f, 0, 13f));
        _m.Put(new Coffer { Name = "LoafCoffer", Id = "monastery_loaf_coffer", Holds = new[] { "bread:3", "honey" } }, V(-26.2f, 0, 14.1f), Pi / 2f);
        // Shelves of loaves that have turned to stone.
        foreach (float y in new[] { .9f, 1.9f, 2.9f })
        {
            Paint.Block(V(-26.5f, y, 19), V(.8f, .08f, 5.6f), Oak, rough: .006f);
            Paint.Block(V(-17.4f, y, 20.2f), V(.7f, .08f, 3.2f), Oak, rough: .006f);
            for (int i = 0; i < 5; i++) Paint.Boulder(V(-26.5f, y + .14f, 16.8f + i * 1.05f), Paint.Range(.24f, .32f), y > 2f && i == 2 ? Slate : Paint("a8733f") * Paint.Range(.7f, 1f), .62f, 0f, 2, 8);
            for (int i = 0; i < 3; i++) Paint.Boulder(V(-17.4f, y + .14f, 19.2f + i), Paint.Range(.22f, .3f), Slate * Paint.Range(.8f, 1.2f), .62f, 0f, 2, 8);
        }
        // Uprights against the wall, with an arm under every board.
        foreach (var (wall, into, from, to) in new[] { (-27f, 1f, 16.6f, 21.4f), (-17f, -1f, 18.9f, 21.5f) })
            for (int i = 0; i < 3; i++)
            {
                float z = Lerp(from, to, i / 2f), x = wall + into * .07f;
                Paint.Shaft(V(x, 0, z), V(x, 3.2f, z), .075f, .075f, Oak * .8f, 4);
                foreach (float y in new[] { .9f, 1.9f, 2.9f }) Paint.Shaft(V(x, y - .36f, z), V(x + into * .5f, y - .01f, z), .035f, .035f, Oak * .8f, 5);
            }
        _m.Solid(V(-17.4f, 0, 20.2f), V(.7f, 3f, 3.2f));
        _m.Lantern(V(-21, 3.7f, 16.8f), 1.5f, 9f, 1.7f);
        _m.Sconce(V(-27, 2.6f, 14.1f), Vector3.Right, 5f, 1.2f);
        Sack(V(-23.9f, 0, 12.7f));
        for (int i = 0; i < 3; i++) Paint.Beam(V(-24f + i * 3f, 5f, 12), V(-24f + i * 3f, 5f, 22), .26f, .34f, Tar);
        _m.Close();
    }

    /// <summary>Two Clinkers have moved into a dry vat. A loose stone is a good first throw.</summary>
    private void Washhouse()
    {
        _m.Open("Washhouse");
        _m.Shell(-16, -1, 0, 7, -27, -12, Paint("d3d3c4"), new Hole[] { new('S', -9, 3, 0, 4), new('E', -20, 3, 0, 4) });
        _m.Frame(V(-9, 0, -12), Pi);
        _m.Frame(V(-1, 0, -20), -Pi / 2f, sign: Paint("cfd9dc"));
        Door("WashGate", V(-9, 0, -11.5f), false, true, Gate.Make.Grille);
        var fight = new BattleRoom { Name = "WashFight", Size = V(13, 4, 11), Entrance = "../WashGate", Id = "monastery_wash" };
        foreach (var (x, z) in new[] { (-3.2f, -3.4f), (2.8f, -3.8f) })
        {
            var foe = GD.Load<PackedScene>("res://scenes/Clinker.tscn").Instantiate<Node3D>();
            foe.Position = V(x, .1f, z);
            fight.AddChild(foe);
        }
        _m.Put(fight, V(-8.5f, 0, -20.4f));
        var chute = Door("Chute", V(-.5f, 0, -20), true, Did("chute"));
        var prop = _m.Put(new Wedge { Name = "Prop", Gone = Did("chute") }, V(-1.9f, 0, -17f), Pi / 2f);
        prop.Struck += () => { chute.Open(); Mark("chute"); };
        _m.Line(Copper, .05f, 0f, V(-1.3f, 2.2f, -17f), V(-1.15f, 5.2f, -17.6f), V(-1.15f, 5.2f, -20));
        Load("WashStone", Weights.Load.Stone, V(-12.4f, 0, -14.4f));
        // Vats, one of them on its side.
        foreach (var (x, z, r) in new[] { (-12.6f, -24.2f, 1.7f), (-4.2f, -24.4f, 1.6f) })
        {
            Paint.Shaft(V(x, 0, z), V(x, 1.25f, z), r * .92f, r, Pine * .9f, 18);
            Paint.Shaft(V(x, 1.22f, z), V(x, 1.28f, z), r * .9f, r * .9f, Ink, 18);
            foreach (float y in new[] { .25f, .95f }) Paint.Shaft(V(x, y, z), V(x, y + .1f, z), r * 1.01f, r * 1.02f, Copper, 18);
            _m.Solid(V(x, 0, z), r, 1.28f);
        }
        Paint.Shaft(V(-8.6f, 1.25f, -25.9f), V(-8.2f, 1.25f, -24.3f), 1.25f, 1.32f, Pine * .8f, 16);
        _m.Solid(V(-8.4f, 0, -25.4f), V(2.4f, 2.4f, 2f));
        // Linen on lines.
        for (int k = 0; k < 2; k++)
        {
            float z = -15.6f - k * 2.6f, y = 4.6f + k * .5f;
            Vector3 P(float t) => V(Lerp(-15.8f, -4f, t), y - .5f * 4f * t * (1f - t), z);
            for (int i = 0; i < 12; i++) Paint.Shaft(P(i / 12f), P((i + 1) / 12f), .025f, .025f, Rope, 5);
            // On to a hook in either wall.
            foreach (var (end, wall) in new[] { (P(0), V(-16, y + .03f, z)), (P(1), V(-1, y + .5f, z)) })
            {
                var into = V(Sign(wall.X - end.X), 0, 0);
                Paint.Shaft(end, wall - into * .12f, .025f, .025f, Rope, 5);
                Paint.Shaft(wall - into * .16f, wall, .03f, .03f, Mason.Iron, 6);
                Paint.Shaft(wall - into * .04f, wall, .1f, .1f, Mason.Iron, 8);
            }
            for (int i = 0; i < 6; i++)
            {
                float t = .1f + i * .15f;
                Vector3 a = P(t), b = P(t + .1f);
                float drop = Paint.Range(1.1f, 1.9f);
                Paint.Quad(a, b, b - Up(drop) + Vector3.Back * .1f, a - Up(drop * .92f) + Vector3.Back * .06f, (i + k) % 4 == 0 ? Teal * 1.4f : Chalk * Paint.Range(.86f, 1f), .5f);
            }
        }
        // A gutter across the floor.
        Paint.Quad(V(-15.8f, .006f, -21.9f), V(-1.2f, .006f, -21.9f), V(-1.2f, .006f, -21.3f), V(-15.8f, .006f, -21.3f), Slate * .6f);
        Barrel(V(-15.2f, 0, -13), .9f);
        Barrel(V(-2f, 0, -13), 1f);
        foreach (var (x, z) in new[] { (-15.2f, -14.4f), (-2.2f, -14.3f) }) _m.Put(new Urn { Heart = x < -10f }, V(x, 0, z));
        _m.Window(V(-15.98f, 2.8f, -19.6f), Pi / 2f, 1.6f, 3f);
        _m.Shine(V(-15.4f, 5.6f, -19.6f), V(-6, 0, -19), 40f, 4.4f, new Color(.86f, .95f, 1f));
        _m.Lantern(V(-6.4f, 5f, -19.4f), 2f, 9f, 1.5f);
        for (int i = 0; i < 5; i++) Paint.Beam(V(-14.4f + i * 3f, 6.75f, -27), V(-14.4f + i * 3f, 6.75f, -12), .28f, .4f, Tar);
        _m.Close();
    }

    /// <summary>A lift needs more than a tie. The hero is part of the load on one side.</summary>
    private void LinenLift()
    {
        const float travel = 7.8f;
        _m.Open("Linen");
        _m.Shell(0, 13, 0, 15, -27, -12, Paint("d3d3c4"), new Hole[] { new('W', -20, 3, 0, 4), new('S', 6.5f, 3, Sill, 4) }, ground: false);
        _m.Slab(-.5f, 13.5f, -27.5f, -11.5f, 0, 1f, Surface.Flags, Pale, new Pit(.75f, 3.05f, -17.4f, -15.1f));
        _m.Frame(V(0, 0, -20), Pi / 2f);
        _m.Frame(V(6.5f, Sill, -12), Pi);
        // The ledge above, and the well for the basket.
        _m.Gallery(0, 13, -15.2f, -12, Sill, Surface.PlanksX, "N");
        _m.Rail(V(8, Sill, -15.1f), V(12.8f, Sill, -15.1f));
        _m.Rail(V(.2f, Sill, -15.1f), V(5.1f, Sill, -15.1f));
        foreach (float x in new[] { .5f, 4.4f, 8.8f, 12.5f }) _m.Pillar(x, -14.7f, 0, Sill - .5f, .4f);
        _m.Shell(.75f, 3.05f, -9.5f, -1f, -17.4f, -15.1f, Slate, System.Array.Empty<Hole>(), Surface.Stone, roof: false);
        var pit = _m.Put(new Abyss { Name = "Well", Size = V(2.3f, 1, 2.3f), Price = 0 }, V(1.9f, -5.4f, -16.25f));
        Rest("LinenRest", V(3, 0, -20), -Pi / 2f, V(3, 3, 3));

        var lift = _m.Put(new CounterLift { Name = "LinenLift", Low = V(6.5f, .18f, -16.3f), High = V(1.9f, .02f, -16.25f), Roomy = 1.02f, Travel = travel, Wheels = 13.4f, Pawl = true, Docked = Did("brake_laundry") }, Vector3.Zero);
        Paint.Beam(V(-.2f, 14.2f, -16.25f), V(13.2f, 14.2f, -16.25f), .4f, .45f, Tar);
        foreach (float x in new[] { 1.9f, 6.5f }) foreach (int s in new[] { -1, 1 }) Paint.Beam(V(x, 14.1f, -16.25f + s * .3f), V(x, 13.2f, -16.25f + s * .3f), .16f, .1f, Copper, Vector3.Right);
        Load("LinenIron", Weights.Load.Iron, V(4.4f, 0, -25.4f));
        Load("LinenStone", Weights.Load.Stone, V(6f, 0, -25.6f));
        Reset("LinenReset", V(11.4f, 0, -24.8f), () => { Return("LinenIron", "LinenStone"); if (!Did("brake_laundry")) lift.Return(); });
        // Bundles of cloth around the basket, as if somebody had started already.
        foreach (var (x, z, k) in new[] { (.5f, -18.4f, .9f), (.6f, -14.4f, .8f), (3.7f, -14f, .9f) }) Sack(V(x, 0, z), k);
        Paint.Ring(V(1.9f, .012f, -16.2f), 1.9f, .1f, Copper, 32, .2f);
        Paint.Ring(V(6.5f, .012f, -16.3f), 1.6f, .1f, Copper, 32, .2f);

        var south = Door("LaundryBack", V(6.5f, Sill, -11.5f), false, Did("brake_laundry"));
        var brake = _m.Put(new Brake { Name = "LaundryBrake", Does = Core.Lang.Key("Loosen the knot"), Sign = Paint("cfd9dc"), Released = Did("brake_laundry") }, V(11, Sill, -12.05f), Pi);
        _m.Line(Copper, .06f, 0f, V(11, Sill + 1.5f, -12.55f), V(11.8f, 12.4f, -12.1f));
        brake.Let += () => { Mark("brake_laundry"); _hall.Release(false); south.Open(); Told(); };
        // The frieze: what the wash weighs, and who rides on the other side.
        Picture(V(12.96f, 4f, -20.5f), -Pi / 2f, 2.2f, 1.5f, p =>
        {
            Stroke(p, -1.5f, 1.1f, 1.5f, 1.1f, .1f, .008f, Gold);
            Stroke(p, -1.2f, 1.1f, -1.2f, .3f, .04f, .009f, Rope);
            Stroke(p, 1.2f, 1.1f, 1.2f, -.8f, .04f, .009f, Rope);
            Stroke(p, -1.8f, .3f, -.6f, .3f, .1f, .01f, Copper);
            Monk(p, -1.2f, .35f, .8f, Teal, .012f);
            Paint.Quad(p(.75f, -.8f, .01f), p(1.65f, -.8f, .01f), p(1.75f, -.3f, .01f), p(.65f, -.3f, .01f), Pine);
            for (int i = 0; i < 6; i++) Disc(p, .82f + (i % 3) * .38f, -1.05f - i / 3 * .2f, .07f, .012f, Gold, 8);
            for (int i = 0; i < 4; i++) Disc(p, -1.5f + i * .2f, .12f, .06f, .012f, i == 0 ? Slate * 1.6f : Gold, 8);
        });
        _m.Lantern(V(9, 5.6f, -21.5f), 9.4f, 11f, 1.9f);
        _m.Sconce(V(13, Sill + 3f, -14), Vector3.Left, 8f, 1.4f);
        _m.Window(V(12.98f, 9.6f, -21), -Pi / 2f, 1.6f, 4f);
        _m.Shine(V(12.4f, 13.2f, -21), V(3, 0, -19), 36f, 5f, new Color(.9f, .96f, 1f));
        foreach (var (x, z) in new[] { (12.3f, -13.2f), (1f, -26.2f) }) _m.Put(new Urn(), V(x, 0, z));
        _m.Close();
    }
}
