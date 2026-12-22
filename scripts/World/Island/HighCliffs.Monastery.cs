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
    /// 12 m wide, 8.4 m deep. Its great door has been broken; behind the hall the stairs have fallen in.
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
        for (int i = 0; i < 26; i++)
        {
            float y = Paint.Range(0f, 3.4f), reach = Lerp(1.5f, .2f, y / 3.4f);
            Paint.Boulder(new Vector3(Paint.Range(-1.5f, 1.5f), y, -8.6f + Paint.Range(0f, reach)), Paint.Range(.55f, 1.05f), Slate * Paint.Range(.7f, 1f), .8f, 0f, 2, 7);
        }
        for (int i = 0; i < 4; i++) Paint.Beam(new Vector3(Paint.Range(-1.4f, 1.2f), Paint.Range(.3f, 2.6f), -8.4f), new Vector3(Paint.Range(-1.4f, 1.4f), Paint.Range(.1f, 1.6f), -6.6f), .3f, .26f, Pale * .9f);
        Paint.Firm = false;
        Flush("Gatehouse", 900f);

        foreach (int side in new[] { -1, 1 })
        {
            var hook = at * new Vector3(side * 3.6f, 5.4f, -4.3f);
            VaultKit.Make("Lantern", this, hook);
            VaultKit.Light(this, hook - Up(.7f), VaultKit.Flame, 8f, 1.7f);
            Put(new VaultProp { Prop = "Candles" }, at * new Transform3D(Basis.Identity, new Vector3(side * 3f, 0, -7.4f)));
        }
        VaultKit.Trigger(this, new BoxShape3D { Size = new Vector3(3f, 3f, 4.4f) }, at * new Vector3(0, 1.5f, -6.6f)).BodyEntered += _ =>
            DungeonDirector.Hud(this)?.Whisper("The stairs behind the door have fallen in. Cold air comes up between the stones, but nobody gets through here now.");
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
        Paint.Block(left - Up(2.55f), new Vector3(.95f, .85f, .95f), Slate, .3f, .14f);
    }

    /// <summary>A house on beams driven into the wall. at is the middle of its front edge, floor height, +Z outwards.</summary>
    private void WallHouse(float y, float z, float width, float height, float depth, Color tiles, Color shutters)
    {
        // How far out the wall is at this height decides where the house sits.
        float wall = OnWall(y + height * .5f, z, 262f, 226f).X;
        Paint.At = East(wall + depth * .62f, y, z);
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -.35f, -depth / 2f + .55f), new Vector3(width + .5f, .35f, depth + 1.1f), Pine, rough: .01f);
        Paint.Block(new Vector3(0, 0, -depth / 2f - .4f), new Vector3(width, height, depth), Lime * Paint.Range(.92f, 1.03f), rough: .012f);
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
    }

    private void HangingHouses()
    {
        // Each roof is within one breath of the next: whoever does not trust the lift can climb.
        WallHouse(65.5f, 626.6f, 6.2f, 3.6f, 4.6f, Tile, Teal);
        WallHouse(67f, 646.6f, 7f, 3.8f, 4.8f, Tile * .9f, Red);
        WallHouse(77.5f, 628.4f, 5.2f, 3.4f, 4.2f, Paint("536376"), Red);
        WallHouse(80f, 640.6f, 8.6f, 4.4f, 5.2f, Tile, Teal);
        WallHouse(90.5f, 632f, 5.8f, 3.6f, 4.4f, Tile * 1.06f, Teal);
        WallHouse(94f, 645.6f, 5f, 3.4f, 4.2f, Paint("536376"), Red);
        Paint.At = Transform3D.Identity;
        // Bridges of rope between them, and lines of flags down to the court.
        Flags(new Vector3(246.4f, 96f, 645f), new Vector3(261.9f, Court + 4.4f, 622f), 5f, 30);
        Flags(new Vector3(246f, 93f, 633f), new Vector3(261.9f, Court + 4.4f, 649f), 5f, 30);
        Flush("HangingHouses", 1100f);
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
        Paint.Firm = false;
        TileRoof(new Vector3(x, walk + 6.2f, 624f), 2.1f, 6.4f, 1.3f, Tile);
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
        Paint.At = new Transform3D(Basis.Identity, middle);
        Paint.Seal(new Vector3(4.4f, .06f, -3.4f), 2.6f, false);
        // Beds of herbs behind low borders.
        foreach (var (px, pz) in new[] { (-1.6f, -7.6f), (2.4f, 7.2f), (-3f, 8.6f) })
        {
            Paint.Block(new Vector3(px, -.06f, pz), new Vector3(3f, .3f, 1.5f), Tar, rough: .02f);
            for (int k = 0; k < 8; k++) Paint.Clump(new Vector3(px + Paint.Range(-1.2f, 1.2f), .35f, pz + Paint.Range(-.5f, .5f)), Paint.Range(.22f, .4f), k % 3 == 0 ? Paint("8f6bb0") : Moss * Paint.Range(.8f, 1.2f), 5);
        }
        Paint.At = Transform3D.Identity;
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
        Flush("BellTower", 1200f);
        Put(new Chime { Name = "MonasteryBell", Rope = 1.7f, Size = 1.9f, Voice = "bell_dawn" }, new Transform3D(Basis.Identity, foot + Up(12.3f)));
    }
}
