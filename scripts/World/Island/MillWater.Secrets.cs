using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// The two secrets of Mill Water. A vault by the northern river whose door listens to a bell on the other bank, and
/// closes again when the echo is over; and a rock in the gorge whose bridge has been drawn up.
/// </summary>
public partial class MillWater
{
    // ---- the bell across the river ----------------------------------------------------------------
    private void EchoVault()
    {
        // The door looks west, away from the bell. So whoever shoots has to run around the vault.
        var at = new Transform3D(new Basis(Vector3.Up, -Pi / 2f), Basin.Vault);
        Paint.At = at;
        Paint.Firm = true;
        foreach (int side in new[] { -1, 1 })
        {
            for (int k = 0; k < 3; k++) Paint.Block(new Vector3(side * 2.3f, -.7f, 1.35f - k * 1.95f), new Vector3(1.15f, 4.85f, 1.9f), Grey * Paint.Range(.78f, .98f), side * .02f, .04f, .05f);
            Paint.Block(new Vector3(side * 2.15f, -.7f, 2.55f), new Vector3(1.25f, 5f, 1.1f), Pale * .92f, taper: .05f, rough: .04f);
        }
        Paint.Block(new Vector3(0, -.7f, -3.75f), new Vector3(5.6f, 4.85f, 1.1f), Grey * .9f, rough: .05f);
        Paint.Block(new Vector3(0, 4.02f, 2.55f), new Vector3(5.7f, .85f, 1.4f), Pale, rough: .05f);
        foreach (float z in new[] { .75f, -1.25f, -3.2f }) Paint.Block(new Vector3(0, 4.02f, z), new Vector3(5.9f, .75f, 2f), Slate * Paint.Range(.9f, 1.1f), rough: .06f);
        // Earth has been heaped against it.
        for (int i = 0; i < 15; i++)
        {
            float a = Lerp(-.55f, Pi + .55f, i / 14f);
            Paint.Boulder(new Vector3(Cos(a) * 3.3f, .3f, -.9f - Sin(a) * 3.4f), Paint.Range(1.5f, 2f), Paint("6c7a45"), .95f, .9f, 3, 8);
        }
        Paint.Firm = false;
        for (int i = 0; i < 9; i++) Paint.Boulder(new Vector3(Paint.Range(-2f, 2f), 4.7f, Paint.Range(-3.4f, 1.6f)), Paint.Range(.9f, 1.4f), Paint("6f8145"), .34f, 1f, 2, 8);
        for (int i = 0; i < 12; i++) Paint.Spray(new Vector3(Paint.Range(-2.2f, 2.2f), 5f, Paint.Range(-3.4f, 1.8f)), Radial(i * 2.4f), .5f, Moss);
        // A floor, and over the door the picture of a bell with rings around it.
        for (int i = -1; i <= 1; i++) for (int j = 0; j < 5; j++) Paint.Block(new Vector3(i * 1.08f, -.14f, 2.7f - j * 1.18f), new Vector3(1.04f, .18f, 1.14f), Pale * Paint.Range(.62f, .85f), rough: .02f);
        Paint.At = at * new Transform3D(new Basis(Vector3.Right, Pi / 2f), new Vector3(0, 4.45f, 3.27f));
        Paint.Tri(new Vector3(0, .02f, -.26f), new Vector3(-.2f, .02f, .16f), new Vector3(.2f, .02f, .16f), Gold);
        Paint.Ring(new Vector3(0, .02f, .22f), .06f, .06f, Gold, 10);
        foreach (float r in new[] { .42f, .62f, .85f })
            foreach (int side in new[] { -1, 1 })
                for (int k = -2; k < 2; k++)
                {
                    Vector3 P(float a) => new(side * Cos(a) * r, .02f, Sin(a) * r * .8f);
                    Paint.Beam(P(k * .22f), P((k + 1) * .22f), .05f, .02f, Amber, Vector3.Right);
                }
        Paint.At = at;
        Flush("EchoVault", 420f);

        const string id = "echo_vault";
        var gate = Put(new EchoGate { Name = "EchoGate", Id = id, Room = new Vector3(0, 1.5f, -2.9f), RoomSize = new Vector3(3.1f, 3f, 3.4f) }, at * new Transform3D(Basis.Identity, new Vector3(0, 0, 2.5f)));
        Put(new Pickup { Name = "EchoTreasure", Kind = Pickup.Treasure.HeartVessel, Id = id + "_heart" }, at * new Transform3D(Basis.Identity, new Vector3(0, .05f, -1.6f)));
        VaultKit.Light(this, at * new Vector3(0, 3.2f, -1.2f), new Color("ffcf94"), 6f, 1.2f);

        // The bell: too high for a blade, between two pillars of the bridge that once stood here.
        var foot = On(799f, 314f);
        var toward = Basin.Vault - foot;
        var arch = new Transform3D(new Basis(Vector3.Up, Atan2(toward.X, toward.Z)), foot);
        Paint.At = arch;
        Paint.Firm = true;
        foreach (int side in new[] { -1, 1 })
            for (int k = 0; k < 6; k++)
                Paint.Block(new Vector3(side * (2.1f - k * .05f), -.8f + k * 1.42f, 0), new Vector3(1.35f - k * .07f, 1.44f, 1.5f - k * .07f), (k % 3 == 2 ? Slate : Grey) * Paint.Range(.84f, 1.04f), side * .02f * k, rough: .045f);
        Paint.Block(new Vector3(0, 7.7f, 0), new Vector3(5.7f, .8f, 1.5f), Pale, rough: .05f);
        Paint.Block(new Vector3(-.4f, 8.45f, 0), new Vector3(3.2f, .55f, 1.2f), Grey, .05f, rough: .06f);
        Paint.Firm = false;
        for (int i = 0; i < 7; i++) Paint.Clump(new Vector3(-2.4f + i * .1f, 7.9f - i * .55f, .72f), .42f, Moss * Paint.Range(.6f, 1f), 5);
        Paint.Shrubs(new Vector3(2.4f, 0, .6f), .9f);
        Paint.At = Transform3D.Identity;
        // The same picture on a stone where one has a clear view of it.
        var hint = Stand(778f, 332.6f, 0f);
        Paint.At = hint * new Transform3D(new Basis(Vector3.Up, Atan2(foot.X - 778f, foot.Z - 332.6f) + Pi), Vector3.Zero);
        Paint.Firm = true;
        Paint.Menhir(Vector3.Zero, new Vector3(1.2f, 1.7f, .5f), 0f, Pale, .04f, .3f);
        Paint.Firm = false;
        Paint.At *= new Transform3D(new Basis(Vector3.Right, Pi / 2f), new Vector3(0, .95f, .31f));
        Paint.Shaft(Up(-.12f), Up(.01f), .4f, .38f, Slate, 14);
        Paint.Tri(new Vector3(0, .02f, -.24f), new Vector3(-.18f, .02f, .12f), new Vector3(.18f, .02f, .12f), Gold);
        Paint.Ring(new Vector3(0, .02f, .17f), .05f, .05f, Gold, 8);
        Paint.Ring(Up(.02f), .36f, .05f, Amber, 14, .25f);
        Flush("EchoBellArch", 520f, climbable: false);
        Put(new Chime { Name = "EchoBell", Rope = 1.3f, Size = 1.6f, Voice = "bell_dawn", Repeats = true, Target = gate }, arch * new Transform3D(Basis.Identity, Up(6.15f)));
    }

    // ---- the raised bridge ------------------------------------------------------------------------
    private void RaisedBridge()
    {
        const string id = "raised_bridge";
        const float length = 8.3f;
        var top = Basin.Stack;
        var hinge = new Vector3(top.X - 4f, top.Y + .06f, top.Z);
        const float deck = 20.2f;
        // A block of masonry on the western edge, with stairs, so that the bridge has something to land on.
        float ground = Land.HeightAt(856.2f, top.Z);
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        Paint.Block(new Vector3(856.3f, ground - 1.2f, top.Z), new Vector3(5.2f, deck - ground + 1.2f, 3.7f), Slate * .8f, rough: 0f);
        var low = On(849.4f, top.Z);
        Vector3 high = new(853.75f, deck, top.Z), across = Vector3.Back * 1.1f;
        Paint.Barrier(low - across, high - across, high + across);
        Paint.Barrier(low - across, high + across, low + across);
        for (int i = 0; i < 2; i++) foreach (int side in new[] { -1, 1 }) Paint.Block(new Vector3(854.4f + i * 3.8f, deck, top.Z + side * 1.55f), new Vector3(.6f, 1.25f, .5f), Pale, taper: .15f, rough: .03f);
        // The sill on the rock.
        Paint.Block(new Vector3(hinge.X + .3f, top.Y - 1.6f, top.Z), new Vector3(1.5f, 1.62f, 2.6f), Grey, rough: .02f);
        foreach (int side in new[] { -1, 1 }) Paint.Beam(new Vector3(hinge.X + .2f, top.Y - .3f, top.Z + side * 1.15f), new Vector3(hinge.X + .2f, top.Y + 1.7f, top.Z + side * 1.15f), .24f, .24f, Tar);
        Paint.Firm = false;
        for (int i = 0; i < 5; i++) for (int j = 0; j < 4; j++) Paint.Block(new Vector3(854.25f + i * 1.04f, deck - .16f, top.Z - 1.4f + j * .93f), new Vector3(1.01f, .2f, .9f), Pale * Paint.Range(.72f, .96f), rough: .015f);
        for (int i = 0; i < 9; i++) Paint.Block(low.Lerp(high, (i + .5f) / 9f) - Up(.4f), new Vector3(.52f, .42f, 2.3f), Pale * Paint.Range(.75f, .98f), rough: .02f);
        foreach (int face in new[] { -1, 1 }) Masonry(new Vector3(853.7f, ground - .4f, top.Z + face * 1.88f), new Vector3(858.9f, ground - .4f, top.Z + face * 1.88f), deck - ground + .4f, .3f, Grey);
        Masonry(new Vector3(858.95f, ground - .4f, top.Z - 1.9f), new Vector3(858.95f, ground - .4f, top.Z + 1.9f), deck - ground + .4f, .3f, Grey);
        // On the rock: a pine that has given in to the wind, a seat, and the box that somebody guards by staying away.
        Paint.At = new Transform3D(Basis.Identity, top + new Vector3(1.6f, 0, 2.5f));
        Paint.Firm = true;
        Paint.Shaft(Up(-.4f), new Vector3(.4f, 1.7f, .1f), .24f, .18f, Wood, 7);
        Paint.Firm = false;
        Paint.Shaft(new Vector3(.4f, 1.6f, .1f), new Vector3(1.6f, 2.9f, .4f), .18f, .1f, Wood, 6);
        Paint.Shaft(new Vector3(1.5f, 2.8f, .4f), new Vector3(3f, 3.3f, .6f), .1f, .04f, Wood, 5);
        foreach (var (x, y, r) in new[] { (1.2f, 3f, .8f), (2.1f, 3.4f, .95f), (3f, 3.5f, .8f), (.6f, 2.5f, .5f) }) Paint.Crown(new Vector3(x, y, .4f), r, Paint("4f7a45"), .5f);
        Paint.At = new Transform3D(new Basis(Vector3.Up, 1.2f), top + new Vector3(1.9f, 0, -2.3f));
        Paint.Firm = true;
        Paint.Block(new Vector3(0, .36f, 0), new Vector3(1.6f, .14f, .5f), Pale);
        foreach (int side in new[] { -1, 1 }) Paint.Block(new Vector3(side * .55f, -.1f, 0), new Vector3(.3f, .48f, .42f), Grey);
        Paint.Firm = false;
        Flush("RaisedBridgeStones", 460f, climbable: false);

        // The bridge, along -Z from its hinge.
        Paint.At = Transform3D.Identity;
        int planks = RoundToInt(length / .4f);
        for (int i = 0; i < planks; i++) Paint.Block(new Vector3(0, -.12f, -(i + .5f) * length / planks), new Vector3(Paint.Range(1.62f, 1.78f), .11f, length / planks - .05f), Pine * Paint.Range(.66f, 1f), rough: .012f);
        foreach (int side in new[] { -1, 1 })
        {
            Paint.Beam(new Vector3(side * .72f, -.18f, 0), new Vector3(side * .72f, -.18f, -length), .13f, .16f, Tar, Vector3.Right);
            for (int i = 0; i <= 5; i++)
            {
                float z = -.2f - i * (length - .4f) / 5f;
                Paint.Shaft(new Vector3(side * .84f, -.1f, z), new Vector3(side * .84f, .92f, z), .045f, .04f, Wood, 5);
                if (i > 0) Paint.Shaft(new Vector3(side * .84f, .88f, z + (length - .4f) / 5f), new Vector3(side * .84f, .88f, z), .03f, .03f, Rope, 5);
            }
        }
        var bridge = Paint.Bake(Material);
        float slope = Asin((hinge.Y - deck - .08f) / length);
        // -Z of the bridge looks west.
        var frame = new Transform3D(new Basis(Vector3.Up, Pi / 2f), hinge);
        var falling = Put(new FallingBridge { Name = "RaisedBridge", Id = id, Deck = bridge, Length = length, Slope = slope }, frame);
        Put(new Pickup { Name = "StackTreasure", Kind = Pickup.Treasure.BreathVessel, Id = "stack" }, new Transform3D(Basis.Identity, top + new Vector3(1.4f, .04f, -.2f)));
        if (GameState.Done.Contains(id)) return;
        var tie = top + new Vector3(-1.5f, 0, 2.7f);
        var tip = frame * new Vector3(.8f, Sin(falling.Up) * length, -Cos(falling.Up) * length);
        Put(new RopeTie { Name = "RaisedTie", Reach = tip - tie, Target = "../RaisedBridge" }, new Transform3D(Basis.Identity, tie));
    }
}
