using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// The mill, seen from its middle on the floor of the hall: x to the east, z to the south. The hall lies below the
/// lake. Its door looks west, to the road. The miller's rooms above it open onto the garden on the rock, so a swimmer
/// gets in there, and sees through the hole in the floor what waits in the water below.
/// </summary>
public partial class MillWater
{
    private const float Floor = 5.4f, Eaves = 10.2f, AxleY = 4.6f, WheelR = 5.2f, WheelX = -1f, WheelZ = 7.8f;
    private Transform3D MillAt => new(Basis.Identity, Basin.Mill);

    private void Mill()
    {
        Hall();
        Upstairs();
        Works();
        Wheel();
        Door();
        // One can see it from most of the lake.
        VaultKit.Light(this, Basin.Mill + new Vector3(4.2f, 2.6f, -1.2f), new Color("ffcf94"), 8f, 1.7f);
        VaultKit.Light(this, Basin.Mill + new Vector3(3.6f, 8.2f, 2.6f), VaultKit.Flame, 7f, 1.2f);
        VaultKit.Light(this, Basin.Mill + new Vector3(-4f, 3.2f, 1.5f), new Color("8cc7d8"), 7f, .8f);
    }

    /// <summary>The walls of the hall, its floor, the stairs, the grate, the painting.</summary>
    private void Hall()
    {
        Paint.At = MillAt;
        Paint.Firm = true;
        // It stands on a block of its own that goes down to the bed of the river.
        const float pit = MillPlug.Half, sill = -MillPlug.Deep - .1f;
        Paint.Block(new Vector3(0, -3.2f, 0), new Vector3(14.5f, 3.2f + sill, 12.4f), Slate * .55f, rough: .01f);
        foreach (var (x0, x1, z0, z1) in new[] { (-7.25f, MillPlug.Place.X - pit, -6.2f, 6.2f), (MillPlug.Place.X + pit, 7.25f, -6.2f, 6.2f), (MillPlug.Place.X - pit, MillPlug.Place.X + pit, -6.2f, MillPlug.Place.Z - pit), (MillPlug.Place.X - pit, MillPlug.Place.X + pit, MillPlug.Place.Z + pit, 6.2f) })
            Paint.Block(new Vector3((x0 + x1) / 2f, sill, (z0 + z1) / 2f), new Vector3(x1 - x0, .04f - sill, z1 - z0), Slate * .55f, rough: 0f);
        Wall(new Vector3(-6.55f, 0, -6f), new Vector3(-6.55f, 0, 6f), Floor, .9f, Grey, (s, y) => Abs(s - 6f) < 1.45f && y < 3.2f || Abs(Abs(s - 6f) - 3.8f) < .35f && y is > 1.9f and < 3.2f);
        Wall(new Vector3(6.55f, 0, -6f), new Vector3(6.55f, 0, 6f), Floor, .9f, Grey);
        Wall(new Vector3(-6.1f, 0, -5.55f), new Vector3(6.1f, 0, -5.55f), Floor, .9f, Grey, (s, y) => Abs(s - 2.4f) < .35f && y is > 1.9f and < 3.2f);
        Wall(new Vector3(-6.1f, 0, 5.55f), new Vector3(6.1f, 0, 5.55f), Floor, .9f, Grey, (s, y) => Abs(s - 5.1f) < .45f && Abs(y - AxleY) < .5f || Abs(s - 10f) < .35f && y is > 1.9f and < 3.2f);
        // The frame of the door.
        foreach (int side in new[] { -1, 1 }) Paint.Block(new Vector3(-6.7f, 0, side * 1.55f), new Vector3(1.1f, 3.3f, .5f), Wet(Pale, 9f), rough: .015f);
        Paint.Block(new Vector3(-6.7f, 3.15f, 0), new Vector3(1.2f, .55f, 3.9f), Wet(Pale, 9f), rough: .015f);
        // Stairs along the northern wall. The body is a ramp, the steps are only seen.
        Vector3 low = new(-4.7f, .02f, -4.4f), high = new(3.55f, Floor, -4.4f), across = Vector3.Back * .72f;
        Paint.Barrier(low - across, high - across, high + across);
        Paint.Barrier(low - across, high + across, low + across);
        Paint.Firm = false;
        const int steps = 18;
        for (int i = 0; i < steps; i++)
        {
            var p = low.Lerp(high, (i + .5f) / steps);
            Paint.Beam(p + across * 1.02f - Up(.09f), p - across * 1.02f - Up(.09f), .5f, .1f, Wet(Pine * Paint.Range(.7f, 1f), 7.8f + p.Y));
        }
        foreach (int side in new[] { -1, 1 })
        {
            Paint.Beam(low + across * side * 1.02f - Up(.2f), high + across * side * 1.02f - Up(.2f), .1f, .34f, Tar);
            if (side < 0) continue;
            for (int i = 0; i <= 5; i++) { var p = low.Lerp(high, i / 5f) + across; Paint.Shaft(p, p + Up(1f), .05f, .045f, Tar, 5); }
            Paint.Beam(low + across + Up(1f), high + across + Up(1f), .08f, .08f, Wet(Pine, 10f));
        }
        // Flagstones, silt in the corners, and the tide mark all around.
        for (int i = 0; i < 11; i++)
            for (int j = 0; j < 9; j++)
            {
                var p = new Vector3(-5.6f + i * 1.12f, -.12f, -4.7f + j * 1.17f);
                if (Abs(p.X - MillPlug.Place.X) < 1.6f && Abs(p.Z - MillPlug.Place.Z) < 1.6f) continue;
                Paint.Block(p, new Vector3(1.08f, Paint.Range(.15f, .18f), 1.13f), Wet(Pale * Paint.Range(.55f, .85f), 7f), rough: .012f);
            }
        foreach (var (x, z, r) in new[] { (-5.3f, 4.5f, 1.1f), (5.4f, -3.3f, .7f), (-5.4f, -2.8f, .8f), (.4f, 4.8f, .9f), (5.5f, 4.7f, .8f) }) Paint.Boulder(new Vector3(x, 0, z), r, Silt, .25f, 0f, 2, 8);
        for (int i = 0; i < 12; i++) Strands(new Vector3(Paint.Range(-5.5f, 5.5f), Paint.Range(2.6f, 4.3f), i % 2 == 0 ? -5.05f : 5.05f), 5, .5f, 1.2f);

        // The frame of the grate over the stairs that go on. In the west it is open: there the stairs begin. See MillPlug.
        Paint.At = MillAt * new Transform3D(Basis.Identity, MillPlug.Place);
        Paint.Firm = true;
        Paint.Block(new Vector3(1.45f, -.05f, 0), new Vector3(.42f, .42f, 3.3f), Wet(Pale, 8f), rough: .015f);
        foreach (int side in new[] { -1, 1 }) Paint.Block(new Vector3(0, -.05f, side * 1.45f), new Vector3(3.3f, .42f, .42f), Wet(Pale, 8f), rough: .015f);
        Paint.Firm = false;
        for (int i = 0; i < 3; i++) Paint.Block(new Vector3(-1.44f, -.12f, -.83f + i * .83f), new Vector3(.42f, .17f, .81f), Wet(Pale * Paint.Range(.7f, .85f), 7f), rough: .012f);
        // Whatever lay on the rest has been lowered through the bars: its rope still hangs there. See Finds.
        Paint.At = MillAt;
        var rope = new[] { new Vector3(4.86f, .5f, -.72f), new Vector3(4.8f, .1f, -.42f), new Vector3(4.52f, .07f, .1f), new Vector3(4.62f, .07f, .55f), new Vector3(4.4f, .12f, .92f), new Vector3(4.36f, .4f, 1.16f), new Vector3(4.34f, .37f, 1.5f), new Vector3(4.33f, -.6f, 1.56f) };
        for (int i = 0; i < rope.Length - 1; i++) Paint.Shaft(rope[i], rope[i + 1], .035f, .035f, Rope * .8f, 5);
        // The hatch of the grain lift, and its rope up to a wheel under the ceiling.
        Paint.At = MillAt * new Transform3D(Basis.Identity, new Vector3(2.7f, 0, -2.5f));
        for (int i = 0; i < 4; i++) Paint.Block(new Vector3(-.54f + i * .36f, .04f, 0), new Vector3(.34f, .05f, 1.44f), Wet(Pine * Paint.Range(.7f, .95f), 7.9f), rough: .006f);
        foreach (int side in new[] { -1, 1 }) Paint.Block(new Vector3(0, .085f, side * .52f), new Vector3(1.4f, .03f, .12f), Iron, rough: .002f);
        Paint.Shaft(new Vector3(0, .08f, 0), new Vector3(0, Floor - .55f, 0), .03f, .03f, Rope, 4);
        Paint.Shaft(new Vector3(-.1f, Floor - .5f, 0), new Vector3(.1f, Floor - .5f, 0), .2f, .2f, Iron, 10);

        ThirdWarden();
        Flush("MillHall", 260f, climbable: false);
        Put(new Sight { Name = "MillPainting", Words = Painting, Near = 2.6f }, MillAt * new Transform3D(Basis.Identity, new Vector3(5.2f, .1f, -2.7f)));
        if (!GameState.Done.Contains(MillPlug.Id)) Put(new Sight { Name = "MillGrate", Words = Grate, Near = 2.4f }, MillAt * new Transform3D(Basis.Identity, MillPlug.Place + Up(.3f)));
        Put(new MillPlug { Name = "MillPlug" }, MillAt * new Transform3D(Basis.Identity, MillPlug.Place));
        Put(new ArrivalPoint { Name = "MillStair" }, new Transform3D(new Basis(Vector3.Up, Pi / 2f), HeroQuest.Mill.DrownedMill.Threshold));
        Put(new ArrivalPoint { Name = "MillLift" }, new Transform3D(new Basis(Vector3.Up, Pi), Basin.Mill + new Vector3(2.7f, .15f, -2.5f)));
    }

    /// <summary>The painting on the eastern wall: the third warden between the gates, houses under waves, and a ferry full of people.</summary>
    private void ThirdWarden()
    {
        Paint.At = MillAt * new Transform3D(new Basis(Vector3.Up, -Pi / 2f), new Vector3(6.04f, 2.5f, -1.2f)) * new Transform3D(new Basis(Vector3.Right, Pi / 2f), Vector3.Zero);
        Vector3 P(float x, float y, float lift) => new(x, lift, -y);
        void Band(float x, float y, float w, float h, float lift, Color col) => Paint.Quad(P(x - w, y - h, lift), P(x + w, y - h, lift), P(x + w, y + h, lift), P(x - w, y + h, lift), col);
        void Tri(float ax, float ay, float bx, float by, float cx, float cy, float lift, Color col) => Paint.Tri(P(ax, ay, lift), P(bx, by, lift), P(cx, cy, lift), col);
        Band(0, 0, 2.75f, 1.75f, 0, Ink);
        Band(0, 0, 2.6f, 1.6f, .006f, Indigo);
        foreach (int side in new[] { -1, 1 })
        {
            Band(0, side * 1.66f, 2.7f, .03f, .012f, Bronze);
            Band(side * 2.66f, 0, .03f, 1.68f, .012f, Bronze);
        }
        // The lake: three rows of waves, highest between the gates.
        for (int row = 0; row < 3; row++)
            for (int i = 0; i < 13; i++)
            {
                float x = -2.4f + i * .4f, y = -.28f - row * .34f;
                Tri(x - .22f, y - .3f, x + .22f, y - .3f, x + (row % 2 == 0 ? .1f : -.1f), y + .1f, .014f + row * .002f, Jade * (.95f - row * .22f));
            }
        // Houses on the ground, small and with lit windows.
        for (int i = 0; i < 5; i++)
        {
            float x = -2.1f + i * .52f, y = -1.36f + .05f * (i % 2);
            Band(x, y, .15f, .13f, .024f, Chalk * .7f);
            Tri(x - .21f, y + .12f, x + .21f, y + .12f, x, y + .34f, .025f, Tile);
            Band(x, y - .02f, .045f, .05f, .027f, Gold);
        }
        // The warden, robe and mask, arms on both leaves of the gate.
        var robe = Amber * .72f;
        Tri(.4f, -.95f, 1.5f, -.95f, .95f, .86f, .034f, robe);
        Tri(.62f, .5f, 1.28f, .5f, .95f, 1.3f, .035f, robe * .8f);
        Paint.Ring(P(.95f, .78f, .04f), .2f, .05f, Gold, 18);
        Paint.Ring(P(.95f, .78f, .041f), .15f, .15f, Ink, 18);
        Tri(.95f, .69f, .87f, .87f, 1.03f, .87f, .045f, Chalk);
        foreach (int side in new[] { -1, 1 })
        {
            Tri(.95f + side * .2f, .42f, .95f + side * .2f, .16f, .95f + side * .86f, .12f, .036f, robe * 1.1f);
            Band(.95f + side * 1.06f, -.24f, .22f, .72f, .03f, Tar * 1.5f);
            for (int k = 0; k < 3; k++) Band(.95f + side * 1.06f, -.76f + k * .5f, .24f, .04f, .033f, Bronze);
        }
        // The ferry, high on the waves: six people, a bed, two goats, and one arm in the air.
        Tri(-2.3f, .02f, -.35f, .02f, -1.32f, -.34f, .03f, Pine * .7f);
        Band(-1.32f, .05f, 1f, .05f, .032f, Pine);
        for (int i = 0; i < 6; i++)
        {
            float x = -2.08f + i * .3f, h = i is 2 or 5 ? .22f : .34f;
            Tri(x - .11f, .1f, x + .11f, .1f, x, .1f + h, .036f + i * .001f, new[] { Tile, Teal, Chalk, Jade, Bronze, Tile }[i]);
            Paint.Ring(P(x, .14f + h, .044f), .062f, .062f, Chalk, 10);
        }
        Tri(-1.18f, .36f, -1.12f, .32f, -.98f, .68f, .045f, Chalk);
        foreach (float x in new[] { -.46f, -.68f })
        {
            Band(x, .2f, .09f, .05f, .04f, Chalk);
            Tri(x + .05f, .2f, x + .16f, .24f, x + .08f, .36f, .041f, Chalk);
        }
        // Five lights in the sky. Two of them have gone out.
        for (int i = 0; i < 5; i++)
        {
            Paint.Ring(P(-2f + i * .52f, 1.3f, .02f), .12f, .035f, i < 2 ? Bronze * .5f : Gold, 14);
            if (i >= 2) Paint.Ring(P(-2f + i * .52f, 1.3f, .021f), .07f, .07f, Gold, 10);
        }
        // Damp has got behind the plaster.
        foreach (var (x, y, r) in new[] { (-2.35f, -1.4f, .42f), (2.45f, 1.35f, .4f), (.05f, 1.5f, .2f), (2.2f, -1.5f, .3f), (-2.5f, .5f, .22f) })
        {
            Vector3 Edge(int k) => P(Clamp(x + Cos(k * Tau / 11f) * r * (.55f + .45f * Abs(Sin(k * 2.7f + x))), -2.6f, 2.6f), Clamp(y + Sin(k * Tau / 11f) * r * (.5f + .5f * Abs(Cos(k * 1.9f + y))), -1.6f, 1.6f), .05f);
            for (int k = 0; k < 11; k++) Paint.Tri(P(Clamp(x, -2.6f, 2.6f), Clamp(y, -1.6f, 1.6f), .05f), Edge(k), Edge((k + 1) % 11), Pale * .62f);
        }
    }

    /// <summary>The floor of the miller's rooms with the hole for the works, their walls, and the roof.</summary>
    private void Upstairs()
    {
        Paint.At = MillAt;
        Paint.Firm = true;
        void Slab(float x0, float x1, float z0, float z1) => Paint.Block(new Vector3((x0 + x1) / 2f, Floor - .3f, (z0 + z1) / 2f), new Vector3(x1 - x0, .3f, z1 - z0), Tar * 1.2f, rough: 0f);
        Slab(-6.1f, -3.6f, -5.2f, 5.2f);
        Slab(-3.6f, 1.6f, 2.4f, 5.2f);
        Slab(1.6f, 6.1f, -3.65f, 5.2f);
        Slab(3.6f, 6.1f, -5.2f, -3.65f);
        Slab(-3.6f, 1.6f, -3.65f, -2.4f);
        Slab(-3.6f, -.9f, -5.2f, -3.65f);
        // Railings around the hole and above the stairs.
        void Rail(Vector3 a, Vector3 b)
        {
            Paint.Beam(a + Up(.95f), b + Up(.95f), .09f, .1f, Pine);
            Paint.Beam(a + Up(.5f), b + Up(.5f), .06f, .08f, Pine);
            int n = Max(1, RoundToInt(a.DistanceTo(b) / 1.3f));
            for (int i = 0; i <= n; i++) Paint.Shaft(a.Lerp(b, i / (float)n), a.Lerp(b, i / (float)n) + Up(1.02f), .055f, .05f, Tar, 5);
        }
        Vector3 F(float x, float z) => new(x, Floor, z);
        Rail(F(-3.6f, 2.45f), F(-3.6f, -2.45f));
        Rail(F(-3.6f, -2.45f), F(1.6f, -2.45f));
        Rail(F(1.6f, -2.45f), F(1.6f, 2.45f));
        Rail(F(-3.6f, 2.45f), F(1.6f, 2.45f));
        Rail(F(-.9f, -3.62f), F(3.4f, -3.62f));
        Rail(F(-.92f, -5.1f), F(-.92f, -3.62f));
        // Limewashed walls between dark timber. The back door opens onto the garden.
        float high = Eaves - Floor + .1f;
        foreach (int side in new[] { -1, 1 }) Paint.Block(new Vector3(0, Floor, side * 5.68f), new Vector3(13.7f, high, .5f), White * .93f, rough: 0f);
        Paint.Block(new Vector3(-6.63f, Floor, 0), new Vector3(.5f, high, 11.2f), White * .9f, rough: 0f);
        foreach (int side in new[] { -1, 1 }) Paint.Block(new Vector3(6.63f, Floor, side * 3.3f), new Vector3(.5f, high, 4.8f), White * .9f, rough: 0f);
        Paint.Block(new Vector3(6.63f, Floor + 2.45f, 0), new Vector3(.5f, high - 2.45f, 2f), White * .9f, rough: 0f);
        Paint.Block(new Vector3(8.6f, Floor - .5f, 0), new Vector3(4f, .5f, 2.6f), Pale * .9f);
        Paint.Block(new Vector3(8.6f, Floor - 5.5f, 0), new Vector3(3.6f, 5.1f, 2.2f), Grey * .8f);
        // Under the tiles two planes that carry whoever climbs up there.
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 a = new(-7.9f, Eaves - .1f, side * 7.1f), b = new(7.9f, Eaves - .1f, side * 7.1f), c = new(7.9f, Eaves + 6.1f, 0), d = new(-7.9f, Eaves + 6.1f, 0);
            Paint.Barrier(a, b, c);
            Paint.Barrier(a, c, d);
        }
        Paint.Block(new Vector3(3.6f, Eaves + 1.6f, -2.9f), new Vector3(1.1f, 5f, 1.1f), Slate, rough: .04f);
        Paint.Firm = false;
        Paint.Block(new Vector3(3.6f, Eaves + 6.5f, -2.9f), new Vector3(1.4f, .24f, 1.4f), Grey);
        for (int i = 0; i < 24; i++)
        {
            float z = -4.95f + i * .43f;
            foreach (var (x0, x1) in Abs(z) < 2.4f ? new[] { (-6.1f, -3.62f), (1.62f, 6.1f) } : z < -3.6f ? new[] { (-6.1f, -.95f), (3.62f, 6.1f) } : new[] { (-6.1f, 6.1f) })
                Paint.Block(new Vector3((x0 + x1) / 2f, Floor - .02f, z), new Vector3(x1 - x0, .05f, .41f), Pine * Paint.Range(.62f, .92f), rough: .004f);
        }
        TileRoof(new Vector3(0, Eaves, 0), 7.1f, 15.8f, 6f, Tile);
        // Beams outside.
        for (int k = 0; k < 4; k++)
        {
            float half = k % 2 == 0 ? 6.95f : 5.98f, off = k % 2 == 0 ? 5.98f : 6.92f;
            var side = MillAt * new Transform3D(new Basis(Vector3.Up, k * Pi / 2f), Vector3.Zero);
            Paint.At = side;
            foreach (float y in new[] { Floor + .05f, Floor + 2.5f, Eaves - .1f }) Paint.Beam(new Vector3(-half, y, off), new Vector3(half, y, off), .2f, .26f, Tar);
            int n = k % 2 == 0 ? 6 : 5;
            for (int i = 0; i <= n; i++)
            {
                float x = Lerp(-half + .1f, half - .1f, i / (float)n);
                if (k == 1 && Abs(x) < .9f) continue;
                Paint.Beam(new Vector3(x, Floor, off), new Vector3(x, Eaves, off), .2f, .22f, Tar);
                if (i is 0 || i == n) Paint.Beam(new Vector3(x, Floor + .2f, off), new Vector3(x + (i == 0 ? 1.9f : -1.9f), Floor + 2.4f, off), .16f, .2f, Tar);
            }
            foreach (float x in k switch { 0 => new[] { -4.6f, 2.3f, 4.6f }, 1 => new[] { -3.5f, 3.5f }, 2 => new[] { -4.6f, 0f, 4.6f }, _ => new[] { -2.4f, 2.4f } })
                Window(new Vector3(x, Floor + .95f, off - .04f), .95f, 1.25f, k is 1 or 3 ? Teal : Paint("8c6a3a"));
        }
        // On the gable that looks down the road: the hoist for the sacks, the sign, a round window.
        Paint.At = MillAt * new Transform3D(new Basis(Vector3.Up, -Pi / 2f), Vector3.Zero);
        Paint.Beam(new Vector3(0, Eaves + 4f, 7f), new Vector3(0, Eaves + 4f, 9.7f), .26f, .3f, Tar);
        Paint.Beam(new Vector3(0, Eaves + 2.8f, 7.6f), new Vector3(0, Eaves + 3.9f, 8.9f), .16f, .18f, Tar);
        Paint.Shaft(new Vector3(-.12f, Eaves + 3.7f, 9.4f), new Vector3(.12f, Eaves + 3.7f, 9.4f), .2f, .2f, Iron, 10);
        Paint.Shaft(new Vector3(0, Eaves - 1.9f, 9.42f), new Vector3(0, Eaves + 3.6f, 9.42f), .03f, .03f, Rope, 4);
        Paint.Shaft(new Vector3(0, Eaves - 2.2f, 9.42f), new Vector3(0, Eaves - 1.85f, 9.42f), .1f, .05f, Iron, 6);
        Paint.Block(new Vector3(0, Eaves + .5f, 7.72f), new Vector3(1.5f, 2f, .12f), Pine, rough: .01f);
        foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * .68f, Eaves + .55f, 7.82f), new Vector3(-s * .68f, Eaves + 2.45f, 7.82f), .12f, .06f, Tar);
        Paint.At *= new Transform3D(new Basis(Vector3.Right, Pi / 2f), new Vector3(0, Eaves + 4.75f, 7.75f));
        Paint.Shaft(Up(-.05f), Up(.06f), .5f, .46f, Pale, 16);
        Paint.Ring(Up(.07f), .36f, .36f, Night, 16);

        // Inside: whoever lived here took the bed, and left the table laid.
        Paint.At = MillAt * new Transform3D(Basis.Identity, Up(Floor + .02f));
        Paint.Firm = true;
        Paint.Block(new Vector3(-4.95f, .72f, -.6f), new Vector3(1.1f, .1f, 2.1f), Pine, rough: .006f);
        foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Paint.Block(new Vector3(-4.95f + a * .42f, 0, -.6f + b * .9f), new Vector3(.12f, .74f, .12f), Tar);
        foreach (var (x, z, s) in new[] { (3.1f, 4.6f, .62f), (3.8f, 4.7f, .55f), (3.4f, 4.3f, .5f) }) Paint.Boulder(new Vector3(x, .32f, z), s, White * .8f, .85f, 0f, 3, 8, true);
        Paint.Block(new Vector3(5.6f, 0, -4.6f), new Vector3(1f, 1.9f, .9f), Pine * .7f, rough: .01f);
        Paint.Firm = false;
        foreach (float z in new[] { -1.2f, -.1f })
        {
            Paint.Shaft(new Vector3(-4.9f, .82f, z), new Vector3(-4.9f, .85f, z), .2f, .23f, Pale, 12);
            Paint.Shaft(new Vector3(-4.65f, .82f, z + .3f), new Vector3(-4.65f, 1f, z + .3f), .07f, .08f, Teal, 8);
            Paint.Block(new Vector3(-3.95f, 0, z), new Vector3(.42f, .44f, .42f), Pine * .8f);
        }
        Paint.Shaft(new Vector3(-5.1f, .82f, -.65f), new Vector3(-5.1f, 1.02f, -.65f), .045f, .04f, Chalk, 6);
        Paint.Block(new Vector3(-5.9f, 0, 3.7f), new Vector3(.7f, 1.2f, 2.4f), Pine * .75f, rough: .01f);
        for (int i = 0; i < 6; i++) Paint.Shaft(new Vector3(-5.8f, 1.22f, 2.8f + i * .36f), new Vector3(-5.8f, 1.22f + Paint.Range(.22f, .44f), 2.8f + i * .36f), .09f, .06f, new[] { Teal, Pale, Tile }[i % 3], 8);
        // A lighter patch on the floor, where the bed used to be.
        Paint.Block(new Vector3(5f, .015f, 1.2f), new Vector3(1.3f, .012f, 2.2f), White * .7f, rough: 0f);
        var hook = MillAt * new Vector3(3.6f, Floor + 3.2f, 2.6f);
        Paint.Shaft(new Vector3(3.6f, 3.3f, 2.6f), new Vector3(3.6f, 5f, 2.6f), .02f, .02f, Iron, 4);
        VaultKit.Make("Lantern", this, hook).Scale = Vector3.One * .7f;
        Flush("MillHouse", 1100f);
    }

    /// <summary>What the wheel used to drive: a gear on its axle, the upright shaft, and the stones on the upper floor.</summary>
    private void Works()
    {
        Paint.At = MillAt;
        void Gear(Vector3 at, Basis lie, float r, int teeth, float thick, Color col)
        {
            var frame = Paint.At;
            Paint.At = frame * new Transform3D(lie, at);
            for (int i = 0; i < teeth; i++)
            {
                var (a, b) = (Radial(i * Tau / teeth) * r, Radial((i + 1) * Tau / teeth) * r);
                Paint.Beam(a, b, thick, .34f, col * Paint.Range(.8f, 1.05f), Vector3.Up);
                Paint.Beam(a * .98f, a * (1f + .22f / r), .16f, .16f, Tar);
            }
            for (int i = 0; i < 6; i++) Paint.Beam(Vector3.Zero, Radial(i * Tau / 6f) * r, .2f, .16f, col * .85f);
            Paint.Shaft(Up(-thick * .7f), Up(thick * .7f), .34f, .34f, Iron, 10);
            Paint.At = frame;
        }
        Paint.Firm = true;
        Paint.Shaft(new Vector3(WheelX, .05f, 0), new Vector3(WheelX, Eaves + 1f, 0), .26f, .22f, Wet(Tar * 1.4f, 9f), 8);
        Paint.Block(new Vector3(WheelX, 0, 0), new Vector3(.9f, .3f, .9f), Wet(Slate, 8f));
        // The stones in their tub, on legs above the hole.
        Paint.Shaft(new Vector3(WheelX, Floor + .55f, 0), new Vector3(WheelX, Floor + .95f, 0), 1.35f, 1.35f, Grey, 16);
        Paint.Shaft(new Vector3(WheelX, Floor + .97f, 0), new Vector3(WheelX, Floor + 1.35f, 0), 1.3f, 1.28f, Pale * .9f, 16);
        foreach (float a in new[] { -1.55f, 1.55f }) Paint.Beam(new Vector3(WheelX - 2.7f, Floor + .4f, a * .7f), new Vector3(WheelX + 2.7f, Floor + .4f, a * .7f), .24f, .3f, Tar);
        Paint.Firm = false;
        Paint.Shaft(new Vector3(WheelX, AxleY, 1f), new Vector3(WheelX, AxleY, 10.3f), .27f, .27f, Wet(Tar * 1.4f, 9f), 9);
        // The hopper. It is full to the brim for whoever falls into it: its slopes would hold him fast.
        Paint.Firm = true;
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = Radial((i + .5f) * Pi / 2f), b = Radial((i + 1.5f) * Pi / 2f), at = new(WheelX, 0, 0);
            Paint.Quad(at + a * .28f + Up(Floor + 1.4f), at + b * .28f + Up(Floor + 1.4f), at + b * .9f + Up(Floor + 2.3f), at + a * .9f + Up(Floor + 2.3f), Pine * Paint.Range(.75f, .95f));
            Paint.Barrier(at + a * .8f + Up(Floor + 2.15f), at + b * .8f + Up(Floor + 2.15f), at + Up(Floor + 2.15f));
        }
        Paint.Firm = false;
        Flush("MillWorks", 120f, climbable: false);
        // The gears are meshes of their own, so that they can turn once the house below lets the wheel go.
        void Own(string name, Vector3 at, Basis lie, float r, int teeth, float thick, Color col, Vector3 axis, float speed)
        {
            Paint.At = MillAt;
            Gear(at, lie, r, teeth, thick, col);
            var mesh = Flush(name, 120f, climbable: false);
            if (HeroQuest.Mill.DrownedMill.Over) mesh.AddChild(new Turns { Middle = MillAt * at, Axis = axis, Speed = speed });
        }
        Own("MillGear1", new Vector3(WheelX, AxleY, 1.35f), new Basis(Vector3.Right, Pi / 2f), 1.75f, 20, .24f, Wet(Pine * .8f, 9f), Vector3.Back, Spin);
        Own("MillGear2", new Vector3(WheelX, 3.55f, 0), Basis.Identity, .95f, 12, .24f, Wet(Pine * .8f, 9f), Vector3.Up, Spin * 1.75f / .95f);
        Own("MillGear3", new Vector3(WheelX, Floor + 3.4f, 0), Basis.Identity, 1.5f, 18, .22f, Pine * .8f, Vector3.Up, Spin * 1.75f / .95f);
        // Whoever jumps up from the stones hits his head on the great one. It is round: its body need not turn with it.
        var gear = Put(new StaticBody3D { Name = "MillGearBody", CollisionLayer = Combat.Layers.World, CollisionMask = 0 }, MillAt * new Transform3D(Basis.Identity, new Vector3(WheelX, Floor + 3.4f, 0)));
        gear.AddToGroup("noclimb");
        VaultKit.Cylinder(gear, 1.58f, .24f, -.12f);
    }

    /// <summary>Radians per second at which the wheel turns, once the third dungeon has let it go.</summary>
    private const float Spin = .42f;

    /// <summary>It stands still until the last ferry has left the house below, so it is a mesh of its own.</summary>
    private void Wheel()
    {
        Paint.At = MillAt * new Transform3D(new Basis(Vector3.Right, Pi / 2f), new Vector3(WheelX, AxleY, WheelZ));
        // Local Y is the axle here, X and Z span the wheel.
        const int parts = 28;
        const float half = .82f;
        Color Tint(Vector3 p, float dry) => Wet(Pine * (dry * Paint.Range(.7f, 1f)), (Paint.At * p).Y);
        for (int i = 0; i < parts; i++)
        {
            var (a, b) = (Radial(i * Tau / parts), Radial((i + 1) * Tau / parts));
            foreach (int side in new[] { -1, 1 })
                foreach (float r in new[] { WheelR - .1f, WheelR - 1.05f })
                    Paint.Beam(a * r + Up(side * half), b * r + Up(side * half), .3f, .17f, Tint(a * r, .9f), (a + b).Normalized());
            // Every paddle is a board across, a little inclined. Some are missing.
            if (i % 11 == 7) continue;
            Paint.Beam(a * (WheelR - 1.15f) + b * .05f, a * (WheelR + .18f), half * 2f, .08f, Tint(a * WheelR, 1.05f), Vector3.Up);
        }
        for (int i = 0; i < 8; i++)
        {
            var d = Radial((i + .5f) * Tau / 8f);
            foreach (int side in new[] { -1, 1 }) Paint.Beam(d * .3f + Up(side * half * .92f), d * (WheelR - .1f) + Up(side * half * .92f), .22f, .16f, Tint(d * WheelR * .5f, .8f), d.Cross(Vector3.Up));
        }
        Paint.Shaft(Up(-half - .2f), Up(half + .2f), .55f, .55f, Iron, 12);
        Paint.At = MillAt;
        for (int i = 0; i < 16 && !HeroQuest.Mill.DrownedMill.Over; i++)
        {
            float a = i * Tau / 16f;
            var p = new Vector3(WheelX + Cos(a) * (WheelR - .4f), AxleY + Sin(a) * (WheelR - .4f), WheelZ + Paint.Range(-.7f, .7f));
            if (p.Y < Full - 7.6f) Strands(p, 6, .4f, 1.2f);
        }
        var wheel = Flush("MillWheel", 900f, climbable: false);
        if (HeroQuest.Mill.DrownedMill.Over) wheel.AddChild(new Turns { Middle = MillAt * new Vector3(WheelX, AxleY, WheelZ), Axis = Vector3.Back, Speed = Spin });
        // A box that keeps the hero out of it, and the pier that carries its outer end.
        var body = new StaticBody3D { Name = "MillWheelBody", CollisionLayer = Combat.Layers.World, CollisionMask = 0, Position = Basin.Mill + new Vector3(WheelX, AxleY, WheelZ), Rotation = new Vector3(Pi / 2f, 0, 0) };
        body.AddToGroup("noclimb");
        VaultKit.Cylinder(body, WheelR + .1f, half * 2f, -half);
        AddChild(body);
        Paint.At = MillAt;
        Paint.Firm = true;
        Paint.Block(new Vector3(WheelX, -3.3f, 10.3f), new Vector3(2.2f, 3.4f + AxleY - .4f, 1.3f), Wet(Grey, 8f), taper: .12f);
        Paint.Block(new Vector3(WheelX, AxleY - .34f, 10.3f), new Vector3(1.5f, .8f, 1f), Tar, rough: .01f);
        Paint.Firm = false;
        for (int i = 0; i < 4; i++) Strands(new Vector3(WheelX + Paint.Range(-.9f, .9f), 3.6f, 10.98f), 5, .3f, 1.6f);
        Flush("WheelPier", 420f);
    }

    private void Door()
    {
        var leaves = new Mesh[2];
        for (int i = 0; i < 2; i++)
        {
            // From the hinge towards the middle of the door.
            int side = i == 0 ? 1 : -1;
            Paint.At = Transform3D.Identity;
            for (int k = 0; k < 4; k++) Paint.Block(new Vector3(side * (.17f + k * .32f), 0, 0), new Vector3(.31f, 3.08f, .14f), Wet(Pine * Paint.Range(.7f, 1f), 9f), rough: .006f);
            foreach (float y in new[] { .35f, 1.5f, 2.6f }) Paint.Block(new Vector3(side * .64f, y, 0), new Vector3(1.24f, .16f, .2f), Iron, rough: .003f);
            foreach (int face in new[] { -1, 1 })
            {
                Paint.Shaft(new Vector3(side * 1.12f, 1.22f, face * .08f), new Vector3(side * 1.12f, 1.22f, face * .17f), .1f, .13f, Bronze, 10);
                // Half of the sign of the third warden on each leaf.
                for (int k = 0; k < 3; k++)
                {
                    var (a, b) = (Radial((k + .5f) * Tau / 6f + side * Pi / 2f - Pi / 2f - Pi / 3f + (side > 0 ? Pi : 0f)), Radial((k + 1.5f) * Tau / 6f + side * Pi / 2f - Pi / 2f - Pi / 3f + (side > 0 ? Pi : 0f)));
                    Paint.Beam(new Vector3(side * 1.3f + a.X * .5f, 2.05f + a.Z * .5f, face * .09f), new Vector3(side * 1.3f + b.X * .5f, 2.05f + b.Z * .5f, face * .09f), .1f, .05f, Amber * .8f, Vector3.Back);
                }
            }
            leaves[i] = Paint.Bake(Material);
        }
        // Its front is +Z, which looks west here.
        Put(new MillDoor { Name = "MillDoor", Left = leaves[0], Right = leaves[1] }, MillAt * new Transform3D(new Basis(Vector3.Up, -Pi / 2f), new Vector3(-6.75f, .04f, 0)));
    }

    /// <summary>The garden behind the mill: a fire, three trees, bees, and whoever stayed.</summary>
    private void Yard()
    {
        var fire = On(886.4f, 596.4f);
        Hearth(new Transform3D(Basis.Identity, fire), .9f);
        Put(new Checkpoint { Name = "MillRest", Size = new Vector3(7f, 4f, 7f) }, new Transform3D(Basis.Identity, On(886.4f, 598.2f)));
        Put(new ArrowRack { Fills = 30 }, Stand(881.8f, 600.2f, 90f));
        foreach (var (x, z) in new[] { (880.9f, 592.2f), (881.8f, 591.7f) }) Put(new Urn(), Stand(x, z));
        foreach (var (x, z, turn) in new[] { (884f, 594.4f, .5f), (888.9f, 595f, -.6f) })
        {
            Paint.At = Stand(x, z, turn * 57f);
            Paint.Firm = true;
            Paint.Shaft(new Vector3(-.9f, .24f, 0), new Vector3(.9f, .24f, 0), .27f, .25f, Pine * .8f, 8);
            Paint.Firm = false;
        }
        // Stepping stones from the back door to the fire, and on to the ferry.
        Paint.At = Transform3D.Identity;
        foreach (var (x, z) in new[] { (881.2f, 596f), (882.4f, 596.2f), (883.6f, 596f), (881f, 594.3f), (880.7f, 592.6f), (880.5f, 590.9f), (880.7f, 589.2f), (880.4f, 587.5f), (880.5f, 585.8f), (880.2f, 584.1f), (880.4f, 582.4f), (880.1f, 580.7f) })
            Paint.Shaft(On(x, z) - Up(.15f), On(x, z) + Up(.04f), .48f, .44f, Pale * Paint.Range(.7f, .95f), 7);
        Flush("YardFire", 260f);
        foreach (var (x, z, size) in new[] { (893.5f, 586.5f, .82f), (897f, 594.5f, .95f), (893f, 603f, .78f) })
        {
            Paint.At = Stand(x, z, x * 11f);
            Paint.Firm = true;
            Paint.Shaft(Up(-.2f), Up(3.1f * size), .36f * size, .22f * size, Wood, 6);
            Paint.Firm = false;
            Paint.Tree(Vector3.Zero, size);
        }
        Flush("YardTrees", 520f);
        Paint.At = Transform3D.Identity;
        foreach (var (x, z) in new[] { (896.2f, 590.6f), (891.4f, 604.2f) }) Island.Larder.Add("apple", On(x, z), 2f);
        // Two hives, the old millstone as a table, and two graves with room for a third.
        foreach (var (x, z) in new[] { (888.2f, 584.6f), (889.6f, 584.1f) })
        {
            Paint.At = Stand(x, z);
            Paint.Firm = true;
            Paint.Block(Up(-.1f), new Vector3(.8f, .5f, .8f), Pine * .8f);
            for (int k = 0; k < 5; k++) Paint.Shaft(Up(.4f + k * .16f), Up(.57f + k * .16f), .4f - k * k * .018f, .38f - k * k * .02f, Rope * Paint.Range(.86f, 1.05f), 10);
            Paint.Firm = false;
            Paint.Block(new Vector3(0, .46f, .38f), new Vector3(.16f, .1f, .06f), Night);
        }
        Island.Larder.Add("honey", On(888.9f, 585.6f), 3f);
        Paint.At = Stand(890.4f, 590.6f);
        Paint.Firm = true;
        Paint.Shaft(Up(-.1f), Up(.6f), .4f, .34f, Slate, 8);
        Paint.Shaft(Up(.58f), Up(.84f), 1.12f, 1.1f, Pale, 18);
        Paint.Firm = false;
        Paint.Ring(Up(.85f), .17f, .17f, Night, 10);
        for (int i = 0; i < 9; i++) Paint.Beam(Radial(i * Tau / 9f) * .24f + Up(.85f), Radial(i * Tau / 9f + .3f) * 1.02f + Up(.85f), .04f, .012f, Slate);
        foreach (var (x, z, h) in new[] { (900.6f, 599.4f, 1.15f), (902f, 598.2f, .95f) })
        {
            Paint.At = Stand(x, z, -60f);
            Paint.Firm = true;
            Paint.Menhir(Vector3.Zero, new Vector3(.8f, h, .3f), 0f, Pale, .05f, .5f);
            Paint.Firm = false;
            Paint.Boulder(new Vector3(0, -.04f, .9f), .85f, Moss * .7f, .3f, .9f, 2, 8);
        }
        // A low wall on the side of the open lake.
        for (int i = 0; i < 26; i++)
        {
            float a = -.75f + i * .083f;
            if (i is 12 or 13) continue;
            var p = On(890f + Cos(a) * 17.6f, 594f + Sin(a) * 17.6f);
            Paint.At = new Transform3D(Basis.Identity, p);
            Paint.Firm = true;
            Paint.Block(Up(-.25f), new Vector3(.6f, .8f, 1.5f), Grey * Paint.Range(.8f, 1.02f), -a, .1f, .05f);
            Paint.Firm = false;
        }
        Flush("Yard", 300f);
    }
}
