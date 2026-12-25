using Godot;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

// The Cliff Monastery from outside: forecourt, gatehouse with the broken door, the houses that hang
// on the wall above it, the lift, and the chapel with its bell on the crown.
public partial class HighCliffs
{
    private void Forecourt()
    {
        // Paving, laid around the gatehouse. x 244 to 262, z 620 to 652.
        Paint.Firm = true;
        for (int i = 0; i < 9; i++)
            for (int j = 0; j < 16; j++)
                Paint.Block(new Vector3(245f + i * 2f, Court - .3f, 621f + j * 2f), new Vector3(1.97f, .36f, 1.97f), (i + j) % 5 == 0 ? Slate : Grey * Paint.Range(.78f, 1.02f), rough: .008f);
        // The wall along the drop, and what holds it up.
        Masonry(new Vector3(262.3f, Court - 4.4f, 620f), new Vector3(262.3f, Court - 4.4f, 650.4f), 4.4f, 1.1f, Grey * .82f);
        for (int i = 0; i < 12; i++)
        {
            float z = 621.2f + i * 2.55f;
            Paint.Block(new Vector3(262.3f, Court, z), new Vector3(.7f, .62f, 2.6f), Pale * Paint.Range(.8f, 1f), rough: .02f);
            if (i % 2 == 0) Paint.Block(new Vector3(262.3f, Court + .6f, z), new Vector3(.7f, .55f, 1.3f), Pale * Paint.Range(.8f, 1f), rough: .02f);
            if (i % 3 == 1) Paint.Block(new Vector3(263.2f, Court - 7.6f, z), new Vector3(1.5f, 7.4f, 1.2f), Grey * .8f, taper: .28f);
        }
        foreach (float z in new[] { 620.6f, 650.3f })
        {
            Paint.Block(new Vector3(261.9f, Court - 5f, z), new Vector3(2.3f, 8.4f, 2.3f), Grey, taper: .07f);
            Paint.Block(new Vector3(261.9f, Court + 3.35f, z), new Vector3(2.6f, .4f, 2.6f), Slate);
            Paint.Shaft(new Vector3(261.9f, Court + 3.7f, z), new Vector3(261.9f, Court + 5.8f, z), 2f, 0f, Tile, 4);
        }
        // An old crane with a counterweight: the sign of the house.
        var foot = new Vector3(259.6f, Court, 643f);
        Paint.Shaft(foot, foot + Up(5.6f), .3f, .22f, Wood, 8);
        Paint.Beam(foot + new Vector3(-3.4f, 5.3f, 0), foot + new Vector3(6.6f, 6.5f, 0), .3f, .34f, Pine, Vector3.Back);
        Paint.Firm = false;
        Paint.Beam(foot + new Vector3(0, 2.6f, 0), foot + new Vector3(3.2f, 5.9f, 0), .2f, .22f, Wood, Vector3.Back);
        var load = foot + new Vector3(6.4f, -3.4f, 0);
        Paint.Shaft(load + Up(1.7f), foot + new Vector3(6.4f, 6.4f, 0), .05f, .05f, Rope, 5);
        Paint.Block(load, new Vector3(1.5f, 1.3f, 1.5f), Slate, taper: .16f);
        foreach (int side in new[] { -1, 1 }) Paint.Beam(load + new Vector3(side * .72f, .6f, 0), load + Up(1.75f), .1f, .1f, Iron);
        var counter = foot + new Vector3(-3.2f, 2.6f, 0);
        Paint.Shaft(counter + Up(.9f), foot + new Vector3(-3.2f, 5.3f, 0), .05f, .05f, Rope, 5);
        Paint.Shaft(counter - Up(.3f), counter + Up(.95f), .62f, .5f, Bronze, 10);
        Flags(new Vector3(261.9f, Court + 4.2f, 622f), new Vector3(253f, Court + 9.4f, 631f), 1.4f, 13);
        Flags(new Vector3(261.9f, Court + 4.2f, 649f), new Vector3(253f, Court + 9.4f, 641f), 1.4f, 13);
        Flush("Forecourt", 700f);

        foreach (float z in new[] { 629.4f, 642.6f }) Put(new VaultProp { Prop = "Brazier" }, new Transform3D(Basis.Identity, new Vector3(255.4f, Court + .06f, z)));
        Put(new Checkpoint { Name = "ForecourtRest", Size = new Vector3(8, 4, 8) }, new Transform3D(new Basis(Vector3.Up, Pi / 2f), new Vector3(258f, Court + .1f, 648f)));
        Put(new ArrowRack { Fills = 30 }, new Transform3D(Basis.Identity, new Vector3(246.4f, Court + .06f, 647.4f)));
        foreach (var (x, z) in new[] { (245.6f, 649.6f), (246.6f, 650.2f), (245.8f, 626.6f) }) Put(new Urn(), new Transform3D(Basis.Identity, new Vector3(x, Court + .06f, z)));
    }

    /// <summary>
    /// The gatehouse stands with its back against the rock. Local frame: +Z out of the door to the east,
    /// 12 m wide, 8.4 m deep. Its great door has been broken. Behind the hall one half of the stairs has fallen in, and
    /// beside it a gap leads into the dungeon, which is a scene of its own (Monastery).
    /// </summary>
    private void Gatehouse()
    {
        var at = East(252.4f, Court + .06f, 636f);
        Paint.At = at;
        Paint.Firm = true;
        // Walls with a round arch of 4.4 m in front.
        bool Arch(float s, float y) => Abs(s - 6f) < 2.35f && (y < 3.4f || new Vector2(s - 6f, y - 3.4f).Length() < 2.35f);
        Masonry(new Vector3(-6f, 0, -.5f), new Vector3(6f, 0, -.5f), 7.2f, 1.1f, Grey, Arch);
        foreach (int side in new[] { -1, 1 })
        {
            Masonry(new Vector3(side * 5.5f, 0, -8.6f), new Vector3(side * 5.5f, 0, -.9f), 7.2f, 1f, Grey * .94f);
            Paint.Block(new Vector3(side * 6.1f, -.2f, .1f), new Vector3(1.5f, 8f, 1.6f), Slate, taper: .14f);
            Paint.Block(new Vector3(side * 2.75f, 0, .16f), new Vector3(.9f, 3.4f, .7f), Pale, rough: .01f);
            Paint.Block(new Vector3(side * 2.75f, 3.3f, .2f), new Vector3(1.15f, .3f, .95f), Slate);
        }
        for (int i = 0; i < 11; i++)
        {
            float a = Pi * i / 11f, b = Pi * (i + 1) / 11f;
            Vector3 On(float k) => new(Cos(k) * 2.72f, 3.55f + Sin(k) * 2.72f, .16f);
            Paint.Beam(On(a), On(b), .72f, .82f, (i == 5 ? Bronze : Pale) * Paint.Range(.85f, 1.05f), Vector3.Back);
        }
        Masonry(new Vector3(-5f, 0, -8.5f), new Vector3(5f, 0, -8.5f), 7.2f, .9f, Slate, (s, y) => Abs(s - 5f) < 1.75f && y < 4.3f);
        Paint.Block(new Vector3(0, 7.1f, -4.4f), new Vector3(12.4f, .6f, 9.2f), Tar, rough: .01f);                 // the ceiling
        for (int i = -2; i <= 2; i++) Paint.Beam(new Vector3(i * 2.2f, 6.95f, -8.2f), new Vector3(i * 2.2f, 6.95f, -.9f), .34f, .4f, Wood);
        // The upper floor, whitewashed, with a loggia under a deep roof.
        Paint.Block(new Vector3(0, 7.6f, -4.6f), new Vector3(12.2f, 5f, 8.4f), Lime, rough: .01f);
        Paint.Block(new Vector3(0, 7.55f, .35f), new Vector3(13f, .26f, 1.9f), Pine, rough: .01f);
        for (int i = 0; i <= 8; i++)
        {
            float x = (i - 4) * 1.55f;
            Paint.Block(new Vector3(x, 7.7f, 1.15f), new Vector3(.18f, i % 2 == 0 ? 4.6f : 1f, .18f), Wood, rough: .005f);
            if (i % 2 == 0) Paint.Beam(new Vector3(x, 6f, -.1f), new Vector3(x, 7.5f, 1.1f), .22f, .24f, Wood);
        }
        Paint.Beam(new Vector3(-6.3f, 8.7f, 1.15f), new Vector3(6.3f, 8.7f, 1.15f), .16f, .14f, Pine);
        Paint.Firm = false;
        foreach (float x in new[] { -4.4f, -1.5f, 1.5f, 4.4f }) Window(new Vector3(x, 8.7f, -.4f), 1f, 1.9f, Teal);
        foreach (int side in new[] { -1, 1 })
            for (float y = 7.75f; y < 12.6f; y += 2.35f) Paint.Block(new Vector3(0, y, -4.6f), new Vector3(12.45f, .24f, 8.62f), Tar, rough: .005f);
        Paint.Firm = true;
        TileRoof(new Vector3(0, 12.5f, -3.9f), 6f, 14.4f, 4.6f, Tile);
        // A small tower over the ridge carries the wheel of the house.
        Paint.Block(new Vector3(0, 15.4f, -4.4f), new Vector3(3.2f, 4.6f, 3.2f), Lime, rough: .01f);
        Paint.Block(new Vector3(0, 19.9f, -4.4f), new Vector3(3.8f, .3f, 3.8f), Tar);
        Paint.Shaft(new Vector3(0, 20.1f, -4.4f), new Vector3(0, 23.6f, -4.4f), 3f, 0f, Tile, 4);
        Paint.Firm = false;
        Window(new Vector3(0, 17f, -2.75f), .9f, 1.5f, Red);
        Paint.Shaft(new Vector3(0, 23.3f, -4.4f), new Vector3(0, 24.9f, -4.4f), .12f, 0f, Gold, 6);

        BrokenDoor();
        Scales();
        // The way down: a frame of dressed stone, and the fallen stairs that fill it.
        Paint.Firm = true;
        foreach (int side in new[] { -1, 1 }) Paint.Block(new Vector3(side * 2f, 0, -7.9f), new Vector3(.6f, 4.3f, .5f), Pale, rough: .01f);
        Paint.Beam(new Vector3(-2.4f, 4.45f, -7.9f), new Vector3(2.4f, 4.45f, -7.9f), .5f, .5f, Pale);
        // The rubble lies in the south. Whoever wants to get in keeps to the right.
        for (int i = 0; i < 26; i++)
        {
            float y = Paint.Range(0f, 3.4f), reach = Lerp(1.5f, .2f, y / 3.4f);
            Paint.Boulder(new Vector3(Paint.Range(-1.6f, -.75f), y, -8.6f + Paint.Range(0f, reach)), Paint.Range(.45f, .8f), Slate * Paint.Range(.7f, 1f), .8f, 0f, 2, 7);
        }
        for (int i = 0; i < 4; i++) Paint.Beam(new Vector3(Paint.Range(-1.5f, -.7f), Paint.Range(.3f, 2.6f), -8.4f), new Vector3(Paint.Range(-1.6f, -.8f), Paint.Range(.1f, 1.6f), -6.6f), .3f, .26f, Pale * .9f);
        // The rock of the cliff begins right behind the frame. The dark stands in front of it.
        Paint.Block(new Vector3(0, 0, -8.48f), new Vector3(3.6f, 4.4f, .2f), Paint("08070b") * .4f, rough: 0f);
        Paint.Firm = false;
        // Two steps down, and then the dark.
        for (int i = 0; i < 2; i++) Paint.Block(new Vector3(.75f, .01f - i * .004f, -7.95f - i * .3f), new Vector3(2f, .05f, .29f), Pale * (.34f - .22f * i), rough: .01f);
        Flush("Gatehouse", 900f);

        foreach (int side in new[] { -1, 1 })
        {
            var hook = at * new Vector3(side * 3.6f, 5.4f, -4.3f);
            VaultKit.Make("Lantern", this, hook);
            VaultKit.Light(this, hook - Up(.7f), VaultKit.Flame, 8f, 1.7f);
            Put(new VaultProp { Prop = "Candles" }, at * new Transform3D(Basis.Identity, new Vector3(side * 3f, 0, -7.4f)));
        }
        VaultKit.Trigger(this, new BoxShape3D { Size = new Vector3(3f, 3f, 2.6f) }, at * new Vector3(0, 1.5f, -5.8f)).BodyEntered += _ =>
        {
            if (!_warned) DungeonDirector.Hud(this)?.Whisper("Half of the stairs has fallen in. Beside the rubble a gap is open, and warm air comes out of it.");
            _warned = true;
        };
        Put(new Portal { Name = "MonasteryGate", Scene = HeroQuest.Monastery.Monastery.Scene, Arrival = "Entrance", Size = new Vector3(1.9f, 4f, .9f) }, at * new Transform3D(Basis.Identity, new Vector3(.85f, 0, -8.2f)));
        Put(new ArrivalPoint { Name = "MonasteryDoor" }, new Transform3D(new Basis(Vector3.Up, -Pi / 2f), HeroQuest.Monastery.Monastery.Threshold));
        VaultKit.Light(this, at * new Vector3(.8f, .7f, -7.9f), VaultKit.Flame, 3.2f, 1.3f);
        ShaftHead();
    }

    private bool _warned;

    /// <summary>Where the cage from the last room of the dungeon comes up, beside the lift to the crown.</summary>
    private void ShaftHead()
    {
        var foot = new Vector3(249.2f, Court + .06f, 624.2f);
        Paint.At = new Transform3D(Basis.Identity, foot);
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Block(new Vector3(s * 1.5f, 0, 0), new Vector3(.4f, .5f, 3.4f), Pale * .9f, rough: .02f);
            Paint.Block(new Vector3(0, 0, s * 1.5f), new Vector3(3.4f, .5f, .4f), Pale * .84f, rough: .02f);
            foreach (int e in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * 1.4f, .4f, e * 1.4f), new Vector3(s * 1.4f, 3f, e * 1.4f), .12f, .1f, Wood, 7);
        }
        for (int i = 0; i < 6; i++) Paint.Block(new Vector3(-1.1f + i * .44f, .36f, 0), new Vector3(.42f, .1f, 2.7f), Pine * Paint.Range(.7f, .95f), rough: .008f);
        Paint.Firm = true;
        TileRoof(new Vector3(0, 2.95f, 0), 1.9f, 3.9f, 1.1f, Tile);
        Paint.Firm = false;
        Flush("ShaftHead", 420f);
        var body = Put(new StaticBody3D { Name = "ShaftHeadFoot", CollisionLayer = Combat.Layers.World, CollisionMask = 0 }, new Transform3D(Basis.Identity, foot));
        body.AddToGroup("noclimb");
        VaultKit.Box(body, new Vector3(3.4f, .5f, 3.4f), new Vector3(0, .25f, 0));
        Put(new ArrivalPoint { Name = "MonasteryCrown" }, new Transform3D(new Basis(Vector3.Up, -Pi / 2f), new Vector3(252.2f, Court + .1f, 624.6f)));
    }

    /// <summary>
    /// What the first dungeon gives back: wind that rises along the cliffs, from the meadow to the forecourt, up to
    /// the crown, off the ridge above the sea, and in the gorge before the lighthouse.
    /// </summary>
    private void Winds()
    {
        if (!HeroQuest.Monastery.Monastery.Over) return;
        foreach (var (name, x, z, high, speed) in new[] { ("WindMeadow", 370.5f, 709f, 36f, 7.5f), ("WindLedge", 268.5f, 641f, 44f, 8f), ("WindCourt", 259f, 634f, 66f, 8.5f), ("WindRidge", 171f, 584f, 104f, 8.5f), ("WindGorge", 132f, 506f, 88f, 8f) })
            Put(new Updraft { Name = name, Radius = 4.2f, Height = high, Speed = speed, Gather = 3.5f, RibbonWidth = .3f }, new Transform3D(Basis.Identity, new Vector3(x, Max(0f, Land.HeightAt(x, z)), z)));
    }

    /// <summary>One leaf hangs from its last hinge, the other lies in the hall in pieces.</summary>
    private void BrokenDoor()
    {
        var hall = Paint.At;
        void Leaf(Transform3D hinge, int planks, float torn)
        {
            Paint.At = hall * hinge;
            for (int i = 0; i < planks; i++)
            {
                // Rounded at the top like the arch, and split where something came through.
                float x = .22f + i * .4f, top = 3.4f + Sqrt(Max(0f, 4.9f - (2.2f - x) * (2.2f - x)));
                float foot = i >= planks - 2 ? torn * Paint.Range(.7f, 1.3f) : 0f;
                Paint.Beam(new Vector3(x, foot, 0), new Vector3(x + Paint.Range(-.02f, .02f), top * Paint.Range(.93f, .99f), 0), .37f, .17f, Pine * Paint.Range(.62f, .82f), Vector3.Right);
                Paint.Face(new Vector3(x - .18f, foot, .06f), new Vector3(x + .18f, foot, .06f), new Vector3(x + Paint.Range(-.1f, .1f), foot - .35f, 0), new Vector3(x, 1f, -1f), Pine * .8f);
            }
            foreach (float y in new[] { .7f, 2.4f, 4f }) Paint.Beam(new Vector3(0, y, .1f), new Vector3(planks * .4f - .3f, y, .1f), .07f, .24f, Iron, Vector3.Back);
        }
        Paint.Firm = true;
        Leaf(new Transform3D(new Basis(Vector3.Up, -1.25f) * new Basis(Vector3.Back, -.11f), new Vector3(-2.2f, .02f, -.6f)), 5, .4f);
        Leaf(new Transform3D(new Basis(Vector3.Up, 2.5f) * new Basis(Vector3.Right, -1.49f), new Vector3(2.1f, .14f, -1.6f)), 3, 1.1f);
        Paint.At = hall;
        for (int i = 0; i < 9; i++)
        {
            var p = new Vector3(Paint.Range(-1.9f, 2.4f), .07f, Paint.Range(-5.4f, 1.6f));
            var d = Radial(Paint.Range(0, Tau)) * Paint.Range(.3f, .8f);
            Paint.Beam(p - d, p + d + Up(Paint.Range(0, .12f)), .26f, .09f, Pine * Paint.Range(.6f, .85f));
        }
        Paint.Firm = false;
    }

    /// <summary>A great pair of scales in the hall. One pan carries a stone, the other waits for something as heavy as a person.</summary>
    private void Scales()
    {
        var foot = new Vector3(0, 0, -4.4f);
        Paint.Firm = true;
        Paint.Shaft(foot, foot + Up(.35f), 1.15f, 1f, Slate, 10);
        Paint.Shaft(foot + Up(.3f), foot + Up(4.3f), .28f, .2f, Bronze, 8);
        Paint.Firm = false;
        var left = foot + new Vector3(-2.5f, 3.6f, 0);
        var right = foot + new Vector3(2.5f, 4.6f, 0);
        Paint.Beam(left, right, .22f, .26f, Bronze, Vector3.Back);
        Paint.Shaft(foot + new Vector3(0, 4.1f, -.25f), foot + new Vector3(0, 4.1f, .25f), .34f, .34f, Gold, 10);
        foreach (var (end, drop) in new[] { (left, 2.6f), (right, 2.6f) })
        {
            var pan = end - Up(drop);
            for (int i = 0; i < 3; i++) Paint.Shaft(pan + Radial(i * Tau / 3f) * .82f, end, .03f, .03f, Iron, 4);
            Paint.Firm = true;
            Paint.Shaft(pan - Up(.12f), pan + Up(.06f), .7f, .95f, Bronze, 14);
            Paint.Firm = false;
        }
        Paint.Firm = true;
        Paint.Block(left - Up(2.55f), new Vector3(.95f, .85f, .95f), Slate, .3f, .14f);
        Paint.Firm = false;
        Detail("WeighingHall", 70f, () =>
        {
            Balance(foot, left, right);
            WeighingHall();
        });
    }

    private void Balance(Vector3 foot, Vector3 left, Vector3 right)
    {
        Paint.Ring(foot + Up(.36f), .94f, .053f, Gold, 32, .18f);
        Paint.Shaft(foot + Up(.34f), foot + Up(.68f), .68f, .34f, Iron, 12);
        Paint.Shaft(foot + Up(.65f), foot + Up(3.7f), .32f, .24f, Dark, 12);
        foreach (float y in new[] { .62f, .79f, 3.42f, 3.64f })
            Paint.Shaft(foot + Up(y), foot + Up(y + .09f), .42f, .4f, Bronze, 12);
        for (int i = 0; i < 8; i++)
        {
            var ray = Radial(i * Tau / 8f);
            Paint.Shaft(foot + ray * .31f + Up(.8f), foot + ray * .25f + Up(3.5f), .024f, .02f, Gold, 4);
        }
        var pivot = foot + Up(4.1f);
        Paint.Beam(left + Up(.24f), right + Up(.24f), .13f, .075f, Gold, Vector3.Back);
        for (int i = 0; i <= 8; i++)
        {
            var p = left.Lerp(right, i / 8f);
            Paint.Beam(p, p + Up(.25f), .12f, .1f, Bronze, Vector3.Back);
        }
        Paint.Shaft(pivot, pivot + Up(1.26f), .14f, 0f, Bronze, 6);
        var hall = Paint.At;
        Paint.At = hall * Panel(pivot + Vector3.Back * .28f);
        Paint.Ring(Vector3.Zero, .48f, .48f, Iron, 24);
        Paint.Ring(Up(.01f), .45f, .08f, Gold, 24);
        Paint.Ring(Up(.02f), .3f, .3f, Teal, 16);
        Paint.Tri(new Vector3(-.12f, .04f, 0), new Vector3(.12f, .04f, 0), new Vector3(.2f, .04f, -1.07f), Gold);
        Paint.Shaft(Up(.04f), Up(.16f), .17f, .11f, Gold, 10);
        Paint.At = hall;
        foreach (var end in new[] { left, right })
        {
            var pan = end - Up(2.6f);
            Paint.Shaft(end - Up(.14f), end + Up(.31f), .15f, .12f, Iron);
            Paint.Shaft(end + Up(.3f), end + Up(.54f), .17f, 0, Gold);
            Paint.Shaft(pan - Up(.31f), pan - Up(.07f), .34f, .78f, Dark, 14);
            Paint.Shaft(pan + Up(.03f), pan + Up(.09f), .97f, .97f, Gold, 14);
            Paint.Ring(pan + Up(.095f), .86f, .86f, Bronze, 14);
            Paint.Ring(pan + Up(.1f), .69f, .045f, Iron, 14, .16f);
            for (int i = 0; i < 3; i++)
            {
                var pin = pan + Radial(i * Tau / 3f) * .82f;
                Paint.Shaft(pin, pin + Up(.21f), .1f, .06f, Iron, 6);
                for (int j = 1; j <= 5; j++)
                {
                    var p = pin.Lerp(end, j / 6f);
                    Paint.Shaft(p - Up(.065f), p + Up(.065f), .054f, .054f, Bronze, 5);
                }
            }
        }
        foreach (float y in new[] { .2f, .73f })
            Paint.Block(left + Up(y - 2.6f), new Vector3(1f - y * .15f, .085f, 1f - y * .15f), Bronze, .3f, rough: .002f);
        Paint.At = hall * Panel(left - Up(1.68f));
        Paint.Ring(Vector3.Zero, .24f, .075f, Iron, 12);
        Paint.At = hall;
    }

    /// <summary>Two masked keepers tend the sun and moon. The long walls show what weighs them.</summary>
    private void WeighingHall()
    {
        var hall = Paint.At;
        foreach (int side in new[] { -1, 1 })
        {
            var crossbar = new Vector3(side * 4.37f, 6.46f, .32f);
            Paint.Beam(crossbar - Vector3.Right, crossbar + Vector3.Right, .15f, .13f, Bronze);
            foreach (int end in new[] { -1, 1 })
            {
                var hook = crossbar + Vector3.Right * (end * .88f);
                Paint.Shaft(hook - Vector3.Back * .4f, hook + Vector3.Back * .1f, .09f, .09f, Iron);
            }
            Drape(crossbar, 1.51f, 4.65f, Teal);
            FlowerBox(new Vector3(side * 5.18f, 8.31f, 1.38f), Gold);
        }
        Paint.Ring(new Vector3(0, .032f, -4.4f), 1.65f, .36f, Indigo, 32);
        Paint.Ring(new Vector3(0, .04f, -4.4f), 1.58f, .17f, Bronze, 32, .24f);
        Paint.Block(new Vector3(0, 6.54f, -4.3f), new Vector3(10f, .32f, .38f), Tar);
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * 3.6f;
            Paint.Shaft(new Vector3(x, 5.38f, -4.3f), new Vector3(x, 6.58f, -4.3f), .036f, .036f, Iron, 5);
            foreach (float z in new[] { -1.32f, -7.7f })
            {
                Paint.Block(new Vector3(side * 4.83f, 0, z), new Vector3(.57f, 6.9f, .56f), Slate);
                foreach (float y in new[] { .18f, 4.88f, 6.45f })
                    Paint.Block(new Vector3(side * 4.83f, y, z), new Vector3(.68f, .16f, .7f), Bronze, rough: .005f);
            }
            Paint.Block(new Vector3(x, 4.68f, -7.91f), new Vector3(2.5f, .24f, .4f), Pale);
            Paint.At = hall * Panel(new Vector3(x, 2.62f, -7.98f));
            SkyPanel(1.1f);
            // Robe, sash, mask and the cord that runs up through the keeper's hands.
            var robe = side < 0 ? Red : Jade;
            var disk = new Vector3(0, .04f, -1.21f);
            Paint.Ring(disk, .45f, .45f, Gold, 24);
            if (side > 0) Paint.Ring(disk + new Vector3(.14f, .038f, -.1f), .36f, .36f, Indigo, 20);
            Paint.Tri(new Vector3(0, .05f, -.48f), new Vector3(-.76f, .05f, 1.67f), new Vector3(.76f, .05f, 1.67f), robe);
            foreach (int hand in new[] { -1, 1 })
            {
                Paint.Quad(new Vector3(.16f * hand, .06f, .58f), new Vector3(.8f * hand, .06f, -.36f),
                    new Vector3(.2f * hand, .06f, -.08f), new Vector3(0, .06f, .34f), robe);
                Paint.Quad(new Vector3(.72f * hand, .07f, -.3f), new Vector3(.8f * hand, .07f, -.3f),
                    new Vector3(.18f * hand, .07f, -1.14f), new Vector3(.12f * hand, .07f, -1.14f), Gold);
            }
            Paint.Tri(new Vector3(0, .08f, .12f), new Vector3(-.18f, .08f, 1.62f), new Vector3(.18f, .08f, 1.62f), Gold);
            Paint.Ring(new Vector3(0, .085f, -.24f), .4f, .4f, Gold, 12);
            Paint.Ring(new Vector3(0, .09f, -.24f), .32f, .32f, Ink, 12);
            Paint.Tri(new Vector3(0, .1f, .12f), new Vector3(-.2f, .1f, -.37f), new Vector3(.2f, .1f, -.37f), Chalk);
            Paint.At = hall * new Transform3D(new Basis(Vector3.Up, -side * Pi / 2f), new Vector3(side * 4.94f, 2.62f, -4.5f)) * Panel(Vector3.Zero);
            SkyPanel(2.82f);
            Vector3 Bar(float t) => new(t * 1.85f, .056f, -.98f + t * .38f * side);
            Paint.Tri(new Vector3(-.46f, .04f, 1.72f), new Vector3(.46f, .04f, 1.72f), new Vector3(0, .04f, -1.45f), Jade);
            Paint.Quad(Bar(-1), Bar(1), Bar(1) + Vector3.Back * .13f, Bar(-1) + Vector3.Back * .13f, Gold);
            Paint.Ring(Bar(0) + Up(.02f), .29f, .29f, Gold, 16);
            Paint.Ring(Bar(0) + Up(.03f), .17f, .17f, Red, 12);
            foreach (int pan in new[] { -1, 1 })
            {
                var tip = Bar(pan);
                var basePoint = tip + Vector3.Back * 1.74f;
                Paint.Tri(tip, basePoint - Vector3.Right * .62f, basePoint + Vector3.Right * .62f, Gold);
                Paint.Tri(tip + new Vector3(0, .01f, .19f), basePoint + new Vector3(-.5f, .01f, -.08f), basePoint + new Vector3(.5f, .01f, -.08f), Ink);
                Paint.Ring(basePoint + new Vector3(0, .02f, -.42f), .29f, .29f, pan * side > 0 ? Red : Chalk, 16);
            }
            Paint.At = hall;
        }
    }

    private void SkyPanel(float w)
    {
        foreach (var (border, tint, y) in new[] { (0f, Ink, 0f), (.07f, Bronze, .006f), (.12f, Indigo, .012f) })
        {
            float x = w - border, z = 1.94f - border;
            Paint.Quad(new Vector3(-x, y, -z), new Vector3(x, y, -z), new Vector3(x, y, z), new Vector3(-x, y, z), tint);
        }
        for (float x = .28f - w; x < w - .17f; x += .36f)
        {
            Paint.Tri(new Vector3(Max(.12f - w, x - .46f), .018f, 1.81f), new Vector3(x, .018f, Paint.Range(.22f, 1.17f)),
                new Vector3(Min(w - .12f, x + .46f), .018f, 1.81f), Teal * .76f);
            Paint.Ring(new Vector3(x, .025f, Paint.Range(-1.69f, -.51f)), .043f, .043f, Chalk, 4);
        }
    }

    private enum House { Herbary, Dyers, Stores, Refectory, Gallery, Lookout }

    /// <summary>A house on beams driven into the wall. at is the middle of its front edge, floor height, +Z outwards.</summary>
    private void WallHouse(House house, float y, float z, float width, float height, float depth, Color tiles, Color shutters)
    {
        // How far out the wall is at this height decides where the house sits.
        float wall = OnWall(y + height * .5f, z, 262f, 226f).X;
        Paint.At = East(wall + depth * .62f, y, z);
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -.35f, -depth / 2f + .55f), new Vector3(width + .5f, .35f, depth + 1.1f), Pine, rough: .01f);
        var plaster = house switch { House.Dyers => Paint("e7ac72"), House.Stores => Paint("a2c0b5"), House.Lookout => Chalk, _ => Lime };
        Paint.Block(new Vector3(0, 0, -depth / 2f - .4f), new Vector3(width, height, depth), plaster * Paint.Range(.92f, 1.03f), rough: .012f);
        int struts = Max(2, RoundToInt(width / 2.2f));
        for (int i = 0; i <= struts; i++)
        {
            float x = (i / (float)struts - .5f) * (width - .3f);
            Paint.Beam(new Vector3(x, -.3f, .8f), new Vector3(x, -3.4f, -depth * .62f + .3f), .22f, .24f, Wood);
            Paint.Beam(new Vector3(x, -.45f, 1f), new Vector3(x, -.45f, -depth), .24f, .26f, Tar);
            Paint.Block(new Vector3(x, 0, .98f), new Vector3(.13f, 1f, .13f), Wood, rough: .004f);
        }
        TileRoof(new Vector3(0, height, -depth * .4f), depth * .74f, width + 1.3f, height * .52f, tiles);
        Paint.Firm = false;
        Paint.Beam(new Vector3(-width / 2f, 1f, .98f), new Vector3(width / 2f, 1f, .98f), .13f, .12f, Pine);
        foreach (int side in new[] { -1, 1 }) Paint.Block(new Vector3(side * (width / 2f - .08f), 0, -.34f), new Vector3(.24f, height, .26f), Tar, rough: .004f);
        foreach (float h in new[] { 0f, height - .24f }) Paint.Block(new Vector3(0, h, -.34f), new Vector3(width, .24f, .22f), Tar, rough: .004f);
        int panes = Max(1, FloorToInt(width / 2f));
        for (int i = 0; i < panes; i++) Window(new Vector3((i - (panes - 1) / 2f) * 1.95f, height * .3f, -.38f), .85f, height * .42f, shutters);
        Detail(house.ToString(), 210f, () => Balcony(house, width, height, depth, tiles, shutters));
    }

    private void Balcony(House house, float width, float height, float depth, Color tiles, Color shutters)
    {
        float edge = width / 2f - .12f;
        var frame = Paint.At;
        Paint.Block(new Vector3(0, -.36f, 1.1f), new Vector3(width + .65f, .28f, .14f), shutters, rough: .004f);
        foreach (int side in new[] { -1, 1 })
        {
            Paint.Beam(new Vector3(side * edge, .98f, -.39f), new Vector3(side * edge, .98f, 1f), .13f, .14f, Wood);
            Paint.Beam(new Vector3(side * edge, height - 1.13f, -.31f), new Vector3(side * edge, height, 1.35f), .16f, .19f, Pine);
            Paint.Beam(new Vector3(side * edge, -.48f, 1f), new Vector3(side * edge * .46f, -2.7f, -depth * .46f), .18f, .18f, Pine);
            Paint.Block(new Vector3(side * edge, -.5f, 1.12f), new Vector3(.34f, .42f, .22f), Bronze, rough: .004f);
        }
        if (house is House.Refectory or House.Lookout or House.Dyers)
        {
            var chimney = new Vector3(edge * (house == House.Lookout ? 1 : -.81f), height + .1f, -depth * .24f);
            Paint.Firm = true;
            Paint.Block(chimney, new Vector3(.77f, 2.53f, .81f), Slate, taper: .13f);
            Paint.Block(chimney + Up(2.51f), new Vector3(.95f, .21f, .95f), Pale, rough: .01f);
            Paint.Shaft(chimney + Up(2.68f), chimney + Up(3.25f), .34f, .25f, Tile);
            Paint.Shaft(chimney + Up(3.24f), chimney + Up(3.34f), .32f, .32f, Tar);
            Paint.Firm = false;
        }
        if (house is House.Gallery or House.Refectory)
        {
            // A colonnade, with a little cross gable over the refectory.
            for (int i = -2; i <= 2; i++)
            {
                var post = new Vector3(i * edge / 2, 0, .96f);
                Paint.Block(post, new Vector3(.17f, height, .18f), Red, rough: .003f);
                Paint.Block(post + Up(height - .58f), new Vector3(.29f, .24f, .33f), Gold, rough: .003f);
            }
            Paint.Block(new Vector3(0, height - .32f, 1f), new Vector3(width + .5f, .28f, .32f), Tar, rough: .004f);
            if (house == House.Refectory)
            {
                Paint.At = frame * new Transform3D(new Basis(Vector3.Up, Pi / 2f), Up(height - .16f));
                Paint.Firm = true;
                TileRoof(Vector3.Zero, 1.95f, 4.8f, 1.9f, tiles);
                Paint.Firm = false;
                Paint.At = frame * Panel(new Vector3(0, height + .56f, 2.14f));
                Paint.Ring(Vector3.Zero, .54f, .54f, Teal, 16);
                Paint.Seal(Up(.02f), .51f, true);
                Paint.At = frame;
                foreach (int side in new[] { -1, 1 }) Drape(new Vector3(side * edge * .78f, .99f, 1.23f), 1.06f, 5.4f, Red);
            }
            else
                for (int i = -4; i <= 4; i++) Paint.Block(new Vector3(i * .59f, 0, .97f), new Vector3(.23f, .98f, .12f), Teal, rough: .004f);
        }
        if (house is House.Herbary or House.Gallery)
        {
            for (int i = -1; i <= 1; i++) FlowerBox(new Vector3(i * 1.75f, .58f, 1.22f), i == 0 ? Chalk : Paint("ed7790"));
        }
        if (house is House.Dyers or House.Lookout)
        {
            // A scalloped awning, seen from below on the ascent.
            int n = house == House.Dyers ? 9 : 5;
            float w = (width + .42f) / n;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) * .5f) * w;
                var tint = i % 2 == 0 ? shutters : Lime;
                var eave = new Vector3(x, height - 1.03f, 1.77f);
                Paint.Beam(new Vector3(x, height - .23f, -.32f), eave, w, .055f, tint, Vector3.Right);
                Paint.Tri(eave - Vector3.Right * w * .5f, eave + Vector3.Right * w * .5f, eave - Up(.4f), tint, .22f);
            }
            if (house == House.Dyers)
                for (int i = -2; i <= 2; i++) Drape(new Vector3(i * 1.26f, 1f, 1.23f), 1.06f, Paint.Range(1.9f, 3.9f), i % 2 == 0 ? Red : Teal);
        }
        if (house is House.Dyers or House.Refectory)
        {
            Paint.Beam(new Vector3(-edge, 1f, 1.24f), new Vector3(edge, 1f, 1.24f), .13f, .12f, Bronze);
            foreach (int side in new[] { -1, 1 })
                Paint.Beam(new Vector3(side * edge, 1f, .91f), new Vector3(side * edge, 1f, 1.32f), .14f, .13f, Tar);
        }
        if (house == House.Stores)
        {
            var end = new Vector3(.27f, height + .15f, 3.22f);
            Paint.Beam(end - Vector3.Back * 4.25f, end, .25f, .24f, Pine);
            Paint.Beam(new Vector3(.27f, height - 1.6f, -.35f), end - Vector3.Back * .76f, .14f, .14f, Tar);
            Paint.Shaft(end - Vector3.Right * .19f, end + Vector3.Right * .19f, .34f, .34f, Bronze, 10);
            Paint.Shaft(end, end - Up(3.1f), .038f, .038f, Rope, 5);
            for (int i = -1; i <= 1; i++)
                Paint.Shaft(end - Up(3.64f) + Vector3.Right * i * .55f, end - Up(2.89f), .031f, .031f, Rope, 5);
            Paint.Block(end - Up(4.35f), new Vector3(1.14f, .78f, .84f), Pine, rough: .01f);
            foreach (int side in new[] { -1, 1 }) Paint.Block(end + new Vector3(side * .39f, -4.39f, 0), new Vector3(.1f, .86f, .9f), Iron);
        }
    }

    private void Drape(Vector3 top, float width, float length, Color tint)
    {
        // The inlay and the cloth share a fold, so the diamond moves with the weave.
        Vector3 P(float x, float t) => top + new Vector3(x * width, -length * t - .32f * t * Abs(x), .03f + .3f * t + .055f * Sin(x * 10 + t * 6));
        foreach (int side in new[] { -1, 1 })
        {
            float hem = side * .37f, edge = side * .5f;
            void Band(float a, float b, Color col)
            {
                Paint.Quad(P(0, a), P(hem, a), P(hem, b), P(0, b), col, .3f);
                Paint.Quad(P(hem, a), P(edge, a), P(edge, b), P(hem, b), Bronze, .3f);
            }
            Band(0, .07f, tint);
            Band(.07f, .14f, Bronze);
            Band(.14f, .24f, tint);
            foreach (float end in new[] { .24f, .68f })
            {
                var tip = P(0, end);
                var inner = P(0, Lerp(end, .46f, .32f));
                var corner = P(.25f * side, .46f);
                var center = P(.14f * side, .46f);
                Paint.Quad(P(hem, end), P(edge, end), P(edge, .46f), P(hem, .46f), Bronze, .3f);
                Paint.Quad(tip, P(hem, end), P(hem, .46f), corner, tint, .3f);
                Paint.Quad(tip, corner, center, inner, Chalk, .3f);
                Paint.Tri(inner, center, P(0, .46f), Gold, .3f);
            }
            Band(.68f, .86f, tint);
            Band(.86f, .93f, Bronze);
            Band(.93f, 1f, tint);
        }
    }

    private void FlowerBox(Vector3 foot, Color petals)
    {
        Paint.Firm = true;
        Paint.Block(foot, new Vector3(1.45f, .36f, .53f), Tile, taper: -.09f, rough: .008f);
        Paint.Block(foot + Up(.31f), new Vector3(1.68f, .09f, .63f), Pine, rough: .006f);
        Paint.Firm = false;
        for (int i = -2; i <= 2; i++)
        {
            var p = foot + new Vector3(i * .28f, .48f, Paint.Range(-.14f, .14f));
            Paint.Clump(p, .31f, Moss * Paint.Range(.75f, 1.2f), 5);
            Paint.Clump(p + Up(Paint.Range(.13f, .29f)), .16f, petals, 5);
        }
    }

    private void HangingHouses()
    {
        // Each roof is within one breath of the next: whoever does not trust the lift can climb.
        WallHouse(House.Herbary, 65.5f, 626.6f, 6.2f, 3.6f, 4.6f, Tile, Teal);
        WallHouse(House.Dyers, 67f, 646.6f, 7f, 3.8f, 4.8f, Tile * .9f, Red);
        WallHouse(House.Stores, 77.5f, 628.4f, 5.2f, 3.4f, 4.2f, Paint("536376"), Red);
        WallHouse(House.Refectory, 80f, 640.6f, 8.6f, 4.4f, 5.2f, Tile, Teal);
        WallHouse(House.Gallery, 90.5f, 632f, 5.8f, 3.6f, 4.4f, Tile * 1.06f, Teal);
        WallHouse(House.Lookout, 94f, 645.6f, 5f, 3.4f, 4.2f, Paint("536376"), Red);
        Paint.At = Transform3D.Identity;
        // Bridges of rope between them, and lines of flags down to the court.
        Flags(new Vector3(246.4f, 96f, 645f), new Vector3(261.9f, Court + 4.4f, 622f), 5f, 30);
        Flags(new Vector3(246f, 93f, 633f), new Vector3(261.9f, Court + 4.4f, 649f), 5f, 30);
        Flush("HangingHouses", 1100f);
        Detail("CliffGardens", 390f, CliffGardens);
    }

    /// <summary>Fractures in the steep limestone. Root each rib and each curtain of leaves in the sampled wall.</summary>
    private void CliffGardens()
    {
        var ash = Paint("969798");
        var sage = Paint("92af53");
        var juniper = Paint("3f7451");
        foreach (var (z, y, height) in new[] {
            (621.5f, 96f, 23f), (626f, 86f, 15f), (630f, 106f, 14f), (635f, 87f, 14f),
            (640f, 99f, 19f), (646f, 77f, 18f), (648f, 108f, 16f), (650f, 90f, 25f),
            (659f, 97f, 24f), (664f, 86f, 22f), (670f, 77f, 23f), (679f, 73f, 30f),
            (611f, 94f, 24f), (605f, 86f, 25f), (600f, 72f, 18f), (615f, 79f, 13f) })
        {
            Vector3 RockAt(float high, float along) => OnWall(high, along, z is > 620f and < 653f ? 251f : 281f, 222f);
            for (int i = -2; i <= 2; i++)
            {
                float along = z + i * 1.46f, top = y - Paint.Range(0, 3f) + i * .39f;
                float length = height * Paint.Range(.26f, .77f), lean = Paint.Range(-3.4f, 3.4f);
                var stone = ash.Lerp(Grey, Paint.Range(.16f, .81f)) * Paint.Range(.88f, 1.25f);
                var root = RockAt(top, along);
                // Stop a rib where the wall turns a corner or runs out under it.
                var last = new Vector3[3];
                for (int j = 0; j <= 5; j++)
                {
                    float t = j / 5f, w = Paint.Range(1.3f, 2.7f) * (1.2f - t);
                    float mid = along + t * lean + .48f * Sin(7 * t);
                    var row = new Vector3[3];
                    for (int k = 0; k < 3; k++)
                    {
                        float h = top - length * t + (k == 1 ? .2f : -.47f);
                        float depth = k == 1 && j is > 0 and < 5 ? Paint.Range(.29f, 1.04f) : -.46f;
                        row[k] = RockAt(h, mid + w * (k - 1)) + Vector3.Right * depth;
                    }
                    if (Abs(row[0].X - row[2].X) > 2.3f || Abs(row[1].X - (row[0].X + row[2].X) * .5f) > 2.6f) break;
                    if (j > 0)
                    {
                        if (Abs(row[1].X - last[1].X) > 2.7f) break;
                        var inside = row[1] - Vector3.Right * 3f;
                        for (int k = 0; k < 2; k++)
                        {
                            Paint.Face(last[k], row[k], row[k + 1], inside, stone * .91f);
                            Paint.Face(last[k], row[k + 1], last[k + 1], inside, stone);
                        }
                    }
                    last = row;
                }
                if (Abs(i) == 2 || (root.X >= 250.9f && z is > 620f and < 653f)) continue;
                float r = Paint.Range(.85f, 1.95f);
                Paint.Boulder(root - Vector3.Right * .37f, r, stone, .61f, .35f, 2, 7, true);
                Paint.Boulder(root + Up(r * .38f), r * 1.14f, stone, .23f, .65f, 2, 7, true);
                if (i == 0 && z is 621.5f or 640f or 659f or 670f or 605f or 646f)
                    WindPine(root + Up(.24f), Paint.Range(.75f, 1.3f));
                if (Paint.Pick(4) == 0) continue;
                Paint.Clump(root + Up(.58f * r), r * .97f, juniper, 6, .2f, .64f);
                Paint.Clump(root + Up(.79f * r) + Vector3.Right * .32f, r * .66f, sage, 6);
                int vines = Paint.Pick(3) + 1;
                for (int k = 0; k < vines; k++)
                {
                    float drop = Paint.Range(1.8f, 6.8f);
                    var stem = root + Up(.61f * r) + Vector3.Right * .44f;
                    for (float d = 0; d < drop; d += .41f)
                    {
                        var p = RockAt(top + .42f * r - d, along + (k - 1) * .63f + .3f * Sin(d + k));
                        p.X += .31f + Max(0, r - d);
                        if (Abs(stem.X - p.X) > 1.9f) break;
                        Paint.Shaft(stem, p, .056f, .042f, juniper, 3);
                        Paint.Clump(p, Paint.Range(.53f, .86f) * (1f - .79f * d / drop), k == 0 ? juniper : Moss, 5, .28f, 1.2f);
                        stem = p;
                    }
                }
            }
        }
        var shoulder = OnWall(65f, 618.5f, 281f, 254f);
        Paint.Boulder(shoulder, 1.85f, Grey, .59f, .65f, 3, 8, true);
        Paint.Shrubs(shoulder + Up(.84f), 1.26f);
        WindPine(shoulder + Up(.65f), 1.16f);
    }

    private void WindPine(Vector3 foot, float size)
    {
        var elbow = foot + new Vector3(1.6f, 1.1f, -.25f) * size;
        var crown = elbow + new Vector3(.1f, 2.4f, 1.25f) * size;
        Paint.Shaft(foot, elbow, .34f * size, .24f * size, Tar, 7);
        Paint.Shaft(elbow, crown, .26f * size, .12f * size, Wood, 6);
        for (int i = 0; i < 5; i++)
        {
            var joint = elbow.Lerp(crown, i * .25f);
            var tip = joint + (Radial(i * 2.4f) * (1.64f - i * .32f) + Up(.58f)) * size;
            Paint.Shaft(joint, tip, .15f * size, .05f * size, Wood, 5);
            Paint.Clump(tip, size * 1.62f, Paint("316551"), 7, .22f, .45f);
            Paint.Clump(tip + Up(.4f * size), size * 1.24f, Paint("709848"), 6, .28f, .43f);
        }
    }

    // ---- the lift ---------------------------------------------------------------------------------
    private void Lift()
    {
        const float x = 256f, z = 623.4f;
        // The gantry on the upper landing: posts, two long beams, and a walkway out to the platform.
        Paint.Firm = true;
        float walk = Land.HeightAt(x, 613f);
        for (int i = 0; i < 16; i++)
        {
            float from = 613.6f + i * .5f;
            Paint.Beam(new Vector3(x - 1.45f, Landing + .06f, from), new Vector3(x + 1.45f, Landing + .06f, from), .47f, .16f, Pine * Paint.Range(.76f, 1.05f));
        }
        foreach (int side in new[] { -1, 1 })
        {
            Paint.Beam(new Vector3(x + side * 1.3f, Landing - .2f, 612f), new Vector3(x + side * 1.3f, Landing - .2f, 621.6f), .3f, .34f, Wood);
            Paint.Beam(new Vector3(x + side * 1.3f, Landing - 7f, 617.4f), new Vector3(x + side * 1.3f, Landing - .4f, 621.2f), .3f, .3f, Wood);
            var post = new Vector3(x + side * 2.1f, walk - .5f, 612.4f);
            Paint.Shaft(post, post + Up(6.6f), .24f, .19f, Wood, 8);
            Paint.Beam(post + Up(6.2f), new Vector3(x + side * 2.1f, walk + 5.7f, 625.6f), .32f, .36f, Pine);
            Paint.Beam(post + Up(2.4f), new Vector3(x + side * 2.1f, walk + 5.6f, 617.6f), .22f, .24f, Wood);
            // Rails keep the hero on the walkway.
            for (float k = 614.4f; k < 621.6f; k += 1.7f) Paint.Shaft(new Vector3(x + side * 1.42f, Landing, k), new Vector3(x + side * 1.42f, Landing + 1.05f, k), .07f, .06f, Wood, 6);
            Paint.Beam(new Vector3(x + side * 1.42f, Landing + 1f, 614.2f), new Vector3(x + side * 1.42f, Landing + 1f, 621.3f), .1f, .1f, Pine);
        }
        foreach (float k in new[] { 612.4f, 619f, 625.4f }) Paint.Beam(new Vector3(x - 2.5f, walk + 6f, k), new Vector3(x + 2.5f, walk + 6f, k), .26f, .3f, Tar);
        TileRoof(new Vector3(x, walk + 6.2f, 624f), 2.1f, 6.4f, 1.3f, Tile);
        Paint.Firm = false;
        // Below, four posts show where the platform comes down.
        foreach (int a in new[] { -1, 1 })
            foreach (int b in new[] { -1, 1 })
                Paint.Shaft(new Vector3(x + a * 1.95f, Court, z + b * 1.95f), new Vector3(x + a * 1.95f, Court + 1.5f, z + b * 1.95f), .13f, .1f, b < 0 ? Bronze : Wood, 7);
        Flush("Gantry", 700f);

        // The platform: planks on a frame, with ropes that meet over the middle.
        for (int i = 0; i < 6; i++) Paint.Beam(new Vector3(-1.5f, -.06f, -1.25f + i * .5f), new Vector3(1.5f, -.06f, -1.25f + i * .5f), .48f, .12f, Pine * Paint.Range(.8f, 1.05f));
        foreach (int side in new[] { -1, 1 })
        {
            Paint.Beam(new Vector3(side * 1.4f, -.2f, -1.5f), new Vector3(side * 1.4f, -.2f, 1.5f), .2f, .2f, Wood);
            foreach (int end in new[] { -1, 1 })
            {
                Paint.Shaft(new Vector3(side * 1.42f, -.1f, end * 1.42f), new Vector3(side * 1.42f, 1f, end * 1.42f), .07f, .06f, Wood, 6);
                Paint.Shaft(new Vector3(side * 1.42f, 1f, end * 1.42f), Up(2.95f), .035f, .035f, Rope, 4);
            }
            Paint.Beam(new Vector3(side * 1.42f, .95f, -1.4f), new Vector3(side * 1.42f, .95f, 1.4f), .07f, .07f, Rope);
        }
        var deck = Paint.Bake(Material);
        Paint.Block(Vector3.Zero, new Vector3(1.5f, 1.4f, 1.5f), Slate, taper: .12f);
        foreach (float y in new[] { .2f, 1f }) Paint.Block(Up(y), new Vector3(1.56f, .16f, 1.56f), Bronze, rough: .004f);
        foreach (int side in new[] { -1, 1 }) Paint.Beam(new Vector3(side * .6f, 1.4f, 0), Up(2.05f), .09f, .09f, Iron);
        var stone = Paint.Bake(Material);
        Put(new Hoist
        {
            Name = "Lift", Rise = Landing - Court, Seconds = 15f, Wheel = 5f, Weight = new Vector3(-3.7f, .1f, 0), LowerStone = new Vector3(3.2f, 0, 2.6f), UpperStone = new Vector3(3f, Landing - Court - .05f, -10.6f), Deck = deck, Stone = stone,
        }, new Transform3D(Basis.Identity, new Vector3(x, Court + .12f, z)));
    }

    // ---- the crown --------------------------------------------------------------------------------
    private void CrownGarden((float X, float Z)[] beds)
    {
        var rest = new Vector3(4.4f, 0, -3.4f);
        Paint.Shaft(rest - Up(.12f), rest + Up(.045f), 2.83f, 2.76f, Pale, 32);
        Paint.Ring(rest + Up(.05f), 2.46f, 2.46f, Indigo, 32);
        // Worn flagstones from the lift to the chapel and the ridge.
        foreach (var target in new[] { new Vector3(10.5f, 0, -6f), new Vector3(2f, 0, -11.4f), new Vector3(-1.97f, 0, 2.5f) })
        {
            var dir = (target - rest).Normalized();
            float run = target.DistanceTo(rest) - 2.78f;
            int n = RoundToInt(run / .91f);
            for (int i = 0; i < n; i++)
            {
                var p = rest + dir * (2.78f + (i + .5f) * run / n);
                Paint.Block(p - Up(.12f), new Vector3(run / n - .07f, .16f, Paint.Range(1.47f, 1.91f)),
                    Pale * Paint.Range(.78f, 1.04f), Atan2(-dir.Z, dir.X), rough: .022f);
            }
        }
        // A shallow lily pool in the sheltered corner between the chapel and the bell.
        var pool = new Vector3(3.74f, 0, 2.6f);
        Paint.Shaft(pool - Up(.12f), pool + Up(.14f), 1.97f, 1.91f, Slate, 16);
        Paint.Ring(pool + Up(.15f), 1.73f, 1.73f, Teal, 16);
        Paint.Ring(pool + Up(.16f), 1.45f, .03f, Jade, 24, .18f);
        Paint.Ring(pool + Up(.16f), .71f, .03f, Jade, 24, .24f);
        var garden = Paint.At;
        Paint.At = garden * new Transform3D(Basis.Identity, pool);
        for (int i = 0; i < 16; i++)
        {
            float a = i * Tau / 16;
            Arc(a, a + .97f * Tau / 16, 1.7f, 1.98f, .1f, .27f, Pale * Paint.Range(.76f, 1f));
            if (i % 5 >= 3) continue;
            var pad = Radial(a) * Paint.Range(.72f, 1.33f) + Up(.18f + i * .002f);
            Paint.Ring(pad, .28f, .28f, Moss, 9);
            if (i % 2 == 0) Paint.Clump(pad + Up(.07f), .15f, Chalk, 6);
        }

        Paint.At = garden;
        foreach (var (x, z) in beds)
        {
            var foot = new Vector3(x, 0, z);
            foreach (int side in new[] { -1, 1 })
            {
                Paint.Block(foot + Vector3.Back * side * .78f, new Vector3(3.4f, .29f, .17f), Pale, rough: .015f);
                Paint.Block(foot + Vector3.Right * side * 1.56f, new Vector3(.16f, .29f, 1.46f), Pale, rough: .015f);
            }
            for (int i = 0; i < 26; i++)
            {
                var p = foot + new Vector3(Paint.Range(-1.36f, 1.36f), .23f, Paint.Range(-.57f, .57f));
                var tip = p + Up(Paint.Range(.38f, .84f));
                Paint.Shaft(p, tip, .031f, .015f, Moss, 4);
                Paint.Spray(p + Up(.12f), Radial(i * 2.4f), .34f, Moss);
                Paint.Clump(tip, .13f, i % 4 == 0 ? Chalk : z < 0 ? Paint("a184dd") : Gold, 5, .4f, 1.65f);
            }
        }

        // Small trees wind over the parapet, clear of both paths.
        foreach (var (x, z) in new[] { (-6.9f, -5.68f), (8.95f, .97f), (-.87f, 9.44f) })
        {
            var foot = new Vector3(x, 0, z);
            Paint.Shrubs(foot, 1.08f);
            var fork = foot + new Vector3(.26f, 1.76f, .04f);
            Paint.Shaft(foot - Up(.12f), fork, .25f, .17f, Tar, 7);
            for (int i = 0; i < 6; i++)
            {
                var tip = fork + Radial(i * 2.4f) * (1.22f - i * .13f) + Up(.44f + .33f * i);
                Paint.Shaft(fork, tip, .14f, .078f, Wood, 6);
                Paint.Crown(tip, 1.28f, i % 2 == 0 ? Paint("da827f") : Paint("f8b59c"), .93f);
                Paint.Clump(tip + Up(.57f), .78f, Paint("ffdbc2"), 6);
            }
        }
    }

    private void ChapelTrim()
    {
        var front = Paint.At;
        Paint.Block(new Vector3(0, 4.46f, 0), new Vector3(8.57f, .29f, .38f), Tar, rough: .01f);
        foreach (int side in new[] { -1, 1 })
        {
            Paint.Block(new Vector3(side * 1.29f, .56f, .06f), new Vector3(.35f, 1.82f, .35f), Pale, rough: .01f);
            Paint.Block(new Vector3(side * 1.29f, 2.18f, .06f), new Vector3(.54f, .23f, .55f), Slate);
            Paint.Shaft(new Vector3(side * .28f, 1.78f, .08f), new Vector3(side * .28f, 1.78f, .26f), .14f, .11f, Bronze);
            FlowerBox(new Vector3(side * 2.72f, 1.49f, .19f), Red);
            Paint.Beam(new Vector3(side * 3.88f, 3.33f, -.16f), new Vector3(side * 3.88f, 4.8f, .99f), .21f, .2f, Pine);
            // A round window in each gable and two smaller lancets below.
            Paint.At = front * new Transform3D(new Basis(Vector3.Up, side * Pi / 2f), new Vector3(side * 4.2f, 0, -3.6f));
            Paint.Block(new Vector3(0, 4.55f, 0), new Vector3(8.25f, .27f, .38f), Tar, rough: .01f);
            foreach (int bay in new[] { -1, 1 })
            {
                float x = bay * 1.67f;
                Paint.Block(new Vector3(x, 1.52f, 0), new Vector3(.93f, 2f, .14f), Ink, rough: 0);
                Paint.Shaft(new Vector3(x, 3.52f, -.1f), new Vector3(x, 3.52f, .07f), .47f, .47f, Ink, 16);
                Paint.Block(new Vector3(x, 1.4f, .04f), new Vector3(1.25f, .16f, .33f), Pale);
                Paint.Block(new Vector3(x, 1.54f, .08f), new Vector3(.09f, 2.39f, .07f), Bronze, rough: 0);
                Paint.Block(new Vector3(x, 3.06f, .08f), new Vector3(.95f, .08f, .07f), Bronze, rough: 0);
            }
            Paint.At *= Panel(new Vector3(0, 6.06f, .37f));
            Paint.Ring(Vector3.Zero, 1.04f, 1.04f, Tar, 24);
            Paint.Ring(Up(.01f), .92f, .92f, Teal, 24);
            Paint.Seal(Up(.025f), .92f, true);
            Paint.At = front;
        }
    }

    private void BelfryTrim()
    {
        var tower = Paint.At;
        for (int i = 0; i < 4; i++)
        {
            var turn = new Basis(Vector3.Up, i * Pi / 2f);
            Paint.At = tower * new Transform3D(turn, turn * Vector3.Back * 2f);
            Paint.Block(new Vector3(0, 9.94f, 0), new Vector3(4.15f, .28f, .36f), Tar, rough: .008f);
            Paint.Block(new Vector3(0, 10.21f, 0), new Vector3(4.22f, .12f, .36f), Bronze, rough: .008f);
            foreach (int side in new[] { -1, 1 })
                Paint.Beam(new Vector3(side * 1.67f, 13.19f, -.28f), new Vector3(side * .54f, 14.61f, -.28f), .26f, .21f, Pine);
            if (i is 0 or 3)
            {
                Window(new Vector3(0, 5.53f, 0), .86f, 2.67f, Teal);
                continue;
            }
            Paint.Beam(new Vector3(-1.27f, 9.68f, .13f), new Vector3(1.27f, 9.68f, .13f), .2f, .22f, Bronze);
            foreach (int side in new[] { -1, 1 })
                Paint.Shaft(new Vector3(side * 1.13f, 9.68f, -.17f), new Vector3(side * 1.13f, 9.68f, .3f), .13f, .13f, Tar);
            Drape(new Vector3(0, 9.68f, .2f), 1.88f, 6.56f, Red);
        }
    }

    /// <summary>Chapel, bell tower and a garden inside a low wall, 113 m above the sea.</summary>
    private void Cloister()
    {
        var middle = new Vector3(224f, Crown, 627f);
        Paint.Firm = true;
        // The wall leaves two ways open: east to the lift, north to the ridge.
        for (int i = 0; i < 34; i++)
        {
            float a = i * Tau / 34f, r = 11.4f;
            var p = middle + Radial(a) * r;
            if (new Vector2(p.X - 235f, p.Z - 621f).Length() < 3.4f || new Vector2(p.X - 226f, p.Z - 616f).Length() < 2.8f || new Vector2(p.X - 233f, p.Z - 634.6f).Length() < 2.8f) continue;
            Paint.Block(p - Up(.4f), new Vector3(.62f, 1.35f, 2.16f), Grey * Paint.Range(.76f, 1f), -a, rough: .04f);
            if (i % 3 == 0) Paint.Block(p + Up(.9f), new Vector3(.82f, .2f, .82f), Slate, -a);
        }
        // Chapel, its door to the east.
        Paint.At = East(220.4f, Crown, 629.5f);
        Paint.Block(new Vector3(0, -.5f, -3.4f), new Vector3(8.6f, 1.1f, 7.6f), Slate, rough: .02f);
        Masonry(new Vector3(-4f, .5f, -.4f), new Vector3(4f, .5f, -.4f), 4.4f, .7f, Grey);
        foreach (int side in new[] { -1, 1 }) Masonry(new Vector3(side * 3.8f, .5f, -6.6f), new Vector3(side * 3.8f, .5f, -.6f), 4.4f, .7f, Grey);
        Masonry(new Vector3(-4f, .5f, -6.8f), new Vector3(4f, .5f, -6.8f), 4.4f, .7f, Grey);
        TileRoof(new Vector3(0, 4.8f, -3.6f), 4.6f, 9.6f, 3.6f, Tile);
        Paint.Block(new Vector3(0, 0, .5f), new Vector3(2.8f, .5f, 1.2f), Pale);
        Paint.Block(new Vector3(0, 0, 1.3f), new Vector3(2.8f, .25f, .8f), Pale);
        Paint.Firm = false;
        for (int i = -2; i <= 2; i++) Paint.Block(new Vector3(i * .42f, .5f, .02f), new Vector3(.4f, 2.9f - .16f * Abs(i), .14f), Pine * Paint.Range(.7f, .9f), rough: .006f);
        foreach (float y in new[] { 1.1f, 2.6f }) Paint.Block(new Vector3(0, y, .1f), new Vector3(2.1f, .16f, .08f), Iron, rough: .004f);
        for (int i = 0; i < 9; i++)
        {
            float a = Pi * i / 9f, b = Pi * (i + 1) / 9f;
            Paint.Beam(new Vector3(Cos(a) * 1.3f, 2.3f + Sin(a) * 1.3f, .06f), new Vector3(Cos(b) * 1.3f, 2.3f + Sin(b) * 1.3f, .06f), .3f, .34f, Pale, Vector3.Back);
        }
        foreach (int side in new[] { -1, 1 }) Window(new Vector3(side * 2.7f, 2f, .0f), .7f, 1.7f, Teal);
        Detail("ChapelTrim", 160f, ChapelTrim);
        Paint.At = new Transform3D(Basis.Identity, middle);
        Paint.Seal(new Vector3(4.4f, .06f, -3.4f), 2.6f, false);
        // Beds of herbs behind low borders.
        var beds = new[] { (-1.6f, -7.6f), (2.4f, 7.2f), (-3f, 8.6f) };
        foreach (var (px, pz) in beds)
        {
            Paint.Block(new Vector3(px, -.06f, pz), new Vector3(3f, .3f, 1.5f), Tar, rough: .02f);
            for (int k = 0; k < 8; k++) Paint.Clump(new Vector3(px + Paint.Range(-1.2f, 1.2f), .35f, pz + Paint.Range(-.5f, .5f)), Paint.Range(.22f, .4f), k % 3 == 0 ? Paint("8f6bb0") : Moss * Paint.Range(.8f, 1.2f), 5);
        }
        Detail("CrownGarden", 145f, () => CrownGarden(beds));
        Flush("Cloister", 900f);
        Put(new Checkpoint { Name = "CrownRest", Size = new Vector3(7, 4, 7) }, new Transform3D(new Basis(Vector3.Up, Pi / 2f), middle + new Vector3(4.4f, .1f, -3.4f)));

        // The bell tower on the edge can be seen from the meadow.
        var foot = new Vector3(233f, Crown - 1.4f, 634.6f);
        Paint.At = new Transform3D(Basis.Identity, foot);
        Paint.Firm = true;
        foreach (int face in new[] { 0, 1, 2, 3 })
        {
            var turn = new Basis(Vector3.Up, face * Pi / 2f);
            Masonry(turn * new Vector3(-1.9f, 0, 1.6f), turn * new Vector3(1.9f, 0, 1.6f), 10.8f, .7f, face % 2 == 0 ? Grey : Grey * .92f, face == 3 ? (s, y) => Abs(s - 1.9f) < .7f && y < 3.7f && y > 1.4f : null);
            Paint.Block(turn * new Vector3(1.7f, 10.8f, 1.7f), new Vector3(.62f, 3.9f, .62f), Pale, rough: .01f);
        }
        Paint.Block(Up(10.7f), new Vector3(4.7f, .4f, 4.7f), Slate);
        Paint.Block(Up(14.6f), new Vector3(4.9f, .36f, 4.9f), Tar);
        Paint.Beam(new Vector3(-1.9f, 14.3f, 0), new Vector3(1.9f, 14.3f, 0), .3f, .3f, Wood);
        Paint.Shaft(Up(14.9f), Up(20.4f), 3.9f, 0f, Tile, 4);
        Paint.Firm = false;
        Paint.Shaft(Up(20f), Up(22.4f), .14f, 0f, Gold, 6);
        Paint.Shaft(Up(21f), Up(21.16f), .5f, .5f, Gold, 10);
        Detail("BelfryTrim", 330f, BelfryTrim);
        Flush("BellTower", 1200f);
        Put(new Chime { Name = "MonasteryBell", Rope = 1.7f, Size = 1.9f, Voice = "bell_dawn" }, new Transform3D(Basis.Identity, foot + Up(12.3f)));
    }
}
