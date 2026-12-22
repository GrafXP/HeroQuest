using Godot;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// Section 2, squares A6 to D8: the climb in stages, the Cliff Monastery from outside, the lift to its
/// crown, the ridge path, the terrace, and the lighthouse across the gorge. The shelves it stands on are
/// cut by tools/gen_world.py. The buildings are in HighCliffs.Monastery.cs and HighCliffs.Lighthouse.cs.
/// </summary>
public partial class HighCliffs : Section
{
    private static readonly Color Grey = Paint("a49f90"), Pale = Paint("cfc7ae"), Slate = Paint("6b6e76"), Lime = Paint("e6d3a8"), Pine = Paint("996439"), Tar = Paint("4b3a2f"),
        Iron = Paint("463b3f"), Tile = Paint("a5492f"), Red = Paint("b83c2c"), Teal = Paint("257475"), Rope = Paint("c4ac7c"),
        Ink = Paint("142133"), Indigo = Paint("214457"), Jade = Paint("38998b");

    private const float Court = 55f, Crown = 113f, Landing = 106f, Terrace = 66f;

    protected override void Raise()
    {
        Ascent();
        Forecourt();
        Gatehouse();
        HangingHouses();
        Lift();
        Cloister();
        Ridge();
        Outlook();
        Lighthouse();
        LampShrine();
        Basket();
        Skerry();
        Whistlers();
    }

    // ---- tools ----------------------------------------------------------------------------------
    /// <summary>The first point of the wall at height y, looking from x0 towards x1.</summary>
    private Vector3 OnWall(float y, float z, float x0, float x1)
    {
        float step = Sign(x1 - x0) * .1f;
        for (float x = x0; (x1 - x) * step > 0f; x += step)
            if (Land.HeightAt(x, z) >= y) return new Vector3(x, y, z);
        return new Vector3(x1, y, z);
    }

    /// <summary>A frame whose +Z looks east, out of the wall. Local +X points north.</summary>
    private static Transform3D East(float x, float y, float z) => new(new Basis(Vector3.Up, Pi / 2f), new Vector3(x, y, z));

    // Turn the painter's horizontal rings and seals to face out from a wall.
    private static Transform3D Panel(Vector3 center) => new(new Basis(Vector3.Right, Pi / 2f), center);

    /// <summary>Coursed stone from a to b. open(s, y) tells where a window or a door is, s metres along the wall.</summary>
    private void Masonry(Vector3 a, Vector3 b, float height, float thick, Color col, System.Func<float, float, bool> open = null)
    {
        var run = b - a;
        float length = run.Length(), yaw = Atan2(-run.Z, run.X);
        int rows = Max(1, RoundToInt(height / .72f)), n = Max(1, RoundToInt(length / 1.3f));
        float high = height / rows, wide = length / n;
        for (int j = 0; j < rows; j++)
            for (int i = 0; i <= n; i++)
            {
                // Every second course starts with half a stone.
                float from = j % 2 == 0 ? i * wide : (i - .5f) * wide, to = Min(length, from + wide);
                from = Max(0f, from);
                if (to - from < .1f || open != null && open((from + to) / 2f, (j + .5f) * high)) continue;
                Paint.Block(a + run / length * ((from + to) / 2f) + Up(j * high), new Vector3(to - from + .02f, high + .02f, thick), col * Paint.Range(.78f, 1.06f), yaw, rough: .018f);
            }
    }

    /// <summary>A tiled gable roof. at is the middle of the eaves, the ridge runs along local X.</summary>
    private void TileRoof(Vector3 at, float half, float length, float rise, Color tiles)
    {
        int rows = CeilToInt(new Vector2(half, rise).Length() / .5f), n = CeilToInt(length / .62f);
        float wide = length / n;
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 Slope(float t, float x) => at + new Vector3(x, rise * (1f - t) - .18f * Sin(t * Pi), side * half * t);
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = (i + .5f) * wide - length / 2f;
                    Paint.Beam(Slope(j / (float)rows, x) + Up(.04f), Slope((j + 1.14f) / rows, x) + Up(.1f), wide * .985f, .1f, tiles * Paint.Range(.8f, 1.14f), Vector3.Right);
                }
            foreach (int end in new[] { -1, 1 })
            {
                float x = end * (length / 2f - .3f);
                Paint.Face(at + new Vector3(x, 0, 0), at + new Vector3(x, 0, side * half * .94f), at + new Vector3(x, rise * .96f, 0), at, Lime * .9f);
                Paint.Beam(Slope(0, end * length / 2f) + Up(.16f), Slope(1.12f, end * length / 2f) + Up(.12f), .16f, .24f, Tar, Vector3.Right);
            }
        }
        Paint.Beam(at + new Vector3(-length / 2f - .2f, rise + .14f, 0), at + new Vector3(length / 2f + .2f, rise + .14f, 0), .34f, .24f, tiles * .72f);
        foreach (int end in new[] { -1, 1 }) Paint.Shaft(at + new Vector3(end * (length / 2f + .1f), rise + .1f, 0), at + new Vector3(end * (length / 2f + .1f), rise + .95f, 0), .13f, 0f, Bronze, 6);
    }

    private void Window(Vector3 at, float w, float h, Color shutter)
    {
        Paint.Block(at + new Vector3(0, 0, .02f), new Vector3(w, h, .1f), Paint("221d2a"), rough: 0f);
        Paint.Block(at + new Vector3(0, -.16f, .1f), new Vector3(w + .3f, .16f, .3f), Pine, rough: .005f);
        Paint.Block(at + new Vector3(0, h, .08f), new Vector3(w + .3f, .16f, .24f), Tar, rough: .005f);
        Paint.Block(at + new Vector3(0, 0, .08f), new Vector3(.07f, h, .06f), Tar, rough: 0f);
        Paint.Block(at + new Vector3(0, h * .52f, .08f), new Vector3(w, .07f, .06f), Tar, rough: 0f);
        foreach (int side in new[] { -1, 1 }) Paint.Block(at + new Vector3(side * (w * .77f + .06f), .02f, .06f), new Vector3(w * .5f, h * .96f, .09f), shutter * Paint.Range(.85f, 1.05f), rough: .006f);
    }

    /// <summary>A line of small flags from a to b that sags in the middle.</summary>
    private void Flags(Vector3 a, Vector3 b, float sag, int count)
    {
        var colours = new[] { Red, Lime, Teal, Gold, Paint("7a9a46") };
        Vector3 On(float t) => a.Lerp(b, t) - Up(sag * 4f * t * (1f - t));
        var along = ((b - a) with { Y = 0 }).Normalized();
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count, e = (i + 1f) / count;
            Paint.Shaft(On(t), On(e), .025f, .025f, Rope, 4);
            var p = On(t + .5f / count);
            float w = Min(.32f, a.DistanceTo(b) / count * .4f);
            Paint.Quad(p - along * w, p + along * w, p + along * w - Up(.62f), p - along * w - Up(.55f), colours[i % 5] * Paint.Range(.85f, 1.08f), .5f);
        }
    }

    /// <summary>Pegs with strips of red cloth show where others have climbed.</summary>
    private void Marks(float z, float low, float high, float x0, float x1)
    {
        int i = 0;
        for (float y = low; y < high; y += 1.15f, i++)
        {
            float side = i % 2 == 0 ? .75f : -.75f;
            var p = OnWall(y, z + side, x0, x1);
            Paint.Shaft(p - Vector3.Right * Sign(x0 - x1) * .5f, p + Vector3.Right * Sign(x0 - x1) * .32f + Up(.06f), .07f, .055f, Pine, 6);
            if (i % 2 != 0) continue;
            var tip = p + Vector3.Right * Sign(x0 - x1) * .26f;
            Paint.Quad(tip + Vector3.Back * .09f, tip - Vector3.Back * .09f, tip - Vector3.Back * .07f - Up(.62f), tip + Vector3.Back * .11f - Up(.74f), Red, .45f);
        }
    }

    // ---- the climb ------------------------------------------------------------------------------
    /// <summary>Four climbs of 8 to 12 m from the meadow to the forecourt, with a rest after each.</summary>
    private void Ascent()
    {
        Marks(701f, 24.5f, 30f, 368f, 352f);
        Marks(699f, 31.5f, 38.5f, 357.5f, 344f);
        Marks(654f, 35f, 43f, 278f, 262f);
        Marks(655f, 44.5f, 54.6f, 265.5f, 252f);
        // The meadow's end: two posts with flags, and a cairn that points upwards.
        var gate = new[] { On(367.5f, 706.5f), On(367.5f, 696.5f) };
        foreach (var p in gate)
        {
            Paint.Shaft(p - Up(.4f), p + Up(3.9f), .13f, .1f, Wood, 7);
            Paint.Shaft(p + Up(3.8f), p + Up(4.15f), .16f, 0f, Gold, 6);
        }
        Flags(gate[0] + Up(3.7f), gate[1] + Up(3.7f), .5f, 14);
        // A bench and a jar on each ledge.
        foreach (var (x, z, turn) in new[] { (357.6f, 704.4f, 90f), (266f, 658.2f, 90f) })
        {
            Paint.At = Stand(x, z, turn);
            Paint.Firm = true;
            foreach (int side in new[] { -1, 1 }) Paint.Block(new Vector3(side * .6f, -.1f, 0), new Vector3(.3f, .5f, .42f), Grey);
            Paint.Block(Up(.38f), new Vector3(1.8f, .14f, .52f), Pale);
            Paint.Firm = false;
            Paint.At = Transform3D.Identity;
        }
        // On the upper ledge a small roof keeps the rain off the resting.
        Paint.At = East(265.2f, Land.HeightAt(266f, 650.5f), 650.6f);
        foreach (int side in new[] { -1, 1 })
            foreach (float z in new[] { 0f, 2.2f }) Paint.Shaft(new Vector3(side * 1.1f, -.2f, z), new Vector3(side * 1.1f, 2.3f, z), .09f, .08f, Wood, 6);
        TileRoof(new Vector3(0, 2.25f, 1.1f), 1.6f, 3f, .8f, Tile);
        Flush("Ascent", 420f);
        Put(new Urn(), Stand(357.4f, 698.2f));
        Put(new Urn(), Stand(266.4f, 652.6f));
    }

    // ---- ridge and terrace ----------------------------------------------------------------------
    private void Ridge()
    {
        // Way posts with a lantern at the bends of the path down to the bridge.
        foreach (var (x, z) in new[] { (212.4f, 604.2f), (200.6f, 591f), (212.2f, 580.6f), (212.4f, 566f), (206.6f, 551f) })
        {
            var p = On(x, z);
            Paint.At = new Transform3D(new Basis(Vector3.Up, x * 1.7f), p);
            Paint.Firm = true;
            Paint.Block(Up(-.4f), new Vector3(.62f, 1.5f, .62f), Grey, taper: .2f);
            Paint.Firm = false;
            Paint.Block(Up(1.1f), new Vector3(.8f, .14f, .8f), Slate);
            foreach (int a in new[] { -1, 1 })
                foreach (int b in new[] { -1, 1 }) Paint.Block(new Vector3(a * .26f, 1.22f, b * .26f), new Vector3(.12f, .5f, .12f), Pale, rough: .004f);
            Paint.Shaft(Up(1.7f), Up(2.25f), .62f, 0f, Slate, 4);
            Paint.Shaft(Up(1.3f), Up(1.62f), .13f, .1f, Gold, 6);
        }
        Paint.At = Transform3D.Identity;
        var a0 = On(206.4f, 541.5f);
        var b0 = On(201.4f, 541.8f);
        foreach (var p in new[] { a0, b0 }) Paint.Shaft(p - Up(.4f), p + Up(3.6f), .12f, .09f, Wood, 7);
        Flags(a0 + Up(3.5f), b0 + Up(3.5f), .3f, 7);
        Flush("RidgePath", 300f);
    }

    /// <summary>The terrace over the gorge. The gap in its wall looks straight at the lighthouse.</summary>
    private void Outlook()
    {
        var at = new Vector3(188f, Terrace, 505f);
        Paint.At = new Transform3D(Basis.Identity, at);
        Paint.Firm = true;
        Paint.Shaft(Up(-1.2f), Up(.12f), 6.9f, 6.8f, Grey, 28);
        for (int i = 0; i < 26; i++)
        {
            // West is at angle Pi. The bridge arrives in the south-east.
            float a = i * Tau / 26f, west = Abs(AngleDifference(a, Pi)), bridge = Abs(AngleDifference(a, 1.0f));
            if (west < .42f || bridge < .5f) continue;
            float high = west < .75f || bridge < .75f ? .62f : Paint.Range(.86f, 1f);
            Paint.Block(Radial(a) * 6.45f, new Vector3(.6f, high, 1.62f), Pale * Paint.Range(.78f, .98f), -a, rough: .03f);
        }
        // The stone tongue from which one leaps.
        Paint.Beam(new Vector3(-5.6f, .02f, 0), new Vector3(-9.2f, .16f, 0), 2.3f, .36f, Pale, Vector3.Back);
        Paint.Beam(new Vector3(-6f, -2.6f, 0), new Vector3(-8.6f, -.1f, 0), 1.1f, .7f, Grey, Vector3.Back);
        Paint.Firm = false;
        Paint.Seal(Up(.135f), 4.6f, false);
        // Wings are cut into the tongue: the sign of the glider.
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 P(float x, float z) => new(x, .205f + (-x - 5.6f) * .039f, z * side);
            Paint.Tri(P(-8.7f, 0), P(-7.3f, .95f), P(-7.6f, 0), Teal);
            Paint.Tri(P(-7.6f, .1f), P(-7.3f, .95f), P(-6.9f, .3f), Gold);
        }
        foreach (int side in new[] { -1, 1 })
        {
            Paint.At = new Transform3D(new Basis(Vector3.Up, Pi / 2f), at + new Vector3(2.4f, 0, side * 5.3f));
            Paint.Standard(Vector3.Zero, 6.4f, side > 0);
        }
        Flush("Terrace", 620f);
        foreach (int side in new[] { -1, 1 }) Put(new VaultProp { Name = side < 0 ? "GuardianNorth" : "GuardianSouth", Prop = "Guardian" }, new Transform3D(new Basis(Vector3.Up, -Pi / 2f), at + new Vector3(-5f, .1f, side * 3.7f)));
        Put(new Checkpoint { Name = "TerraceRest", Size = new Vector3(8, 4, 8) }, new Transform3D(new Basis(Vector3.Up, Pi / 2f), at + Up(.15f)));
        Put(new Urn(), new Transform3D(Basis.Identity, at + new Vector3(3.6f, .12f, 3.9f)));
    }

    // ---- secrets --------------------------------------------------------------------------------
    /// <summary>Two cold lamps high in the wall. When both burn, the slab between them rises.</summary>
    private void LampShrine()
    {
        float floor = System.Array.Find(Land.Roofs, r => r.Name == "Lamps").Floor;
        Cover("Lamps", 4.75f);
        Paint.At = East(275.2f, floor, 572f);
        Paint.Firm = true;
        // Portal: pillars, lintel and gable in front of the rock.
        foreach (int side in new[] { -1, 1 })
        {
            Paint.Block(new Vector3(side * 2.15f, -.5f, .1f), new Vector3(1.25f, 5f, 1.5f), Grey, taper: .06f);
            Paint.Block(new Vector3(side * 2.15f, 4.4f, .1f), new Vector3(1.6f, .4f, 1.8f), Pale);
            Paint.Beam(new Vector3(side * 3.5f, 5.35f, .1f), new Vector3(0, 7.1f, .1f), 1.6f, .5f, Slate, Vector3.Back);
            Masonry(new Vector3(side * 2.75f, 0, -1.4f), new Vector3(side * 5.4f, 0, -1.9f), 5f, .9f, Grey);
        }
        Paint.Block(Up(4f), new Vector3(3.2f, .8f, 1.3f), Pale);
        Paint.Beam(new Vector3(-3.1f, 5.05f, .1f), new Vector3(3.1f, 5.05f, .1f), 1.6f, .5f, Slate, Vector3.Back);
        Paint.Block(new Vector3(0, 5.2f, -.2f), new Vector3(4.6f, 1.5f, .7f), Lime);
        // The room behind it.
        foreach (int side in new[] { -1, 1 })
            for (int i = 0; i < 6; i++) Paint.Block(new Vector3(side * 2.05f, -.2f, -1.6f - i * 1.45f), new Vector3(.62f, 4.6f + Paint.Range(0, .1f), 1.5f), Slate * Paint.Range(.7f, .95f), rough: .03f);
        Paint.Block(new Vector3(0, -.2f, -10.1f), new Vector3(4.8f, 4.8f, .7f), Slate * .8f);
        for (int i = 0; i < 7; i++) Paint.Beam(new Vector3(-2.6f, 4.55f, -1.3f - i * 1.42f), new Vector3(2.6f, 4.55f, -1.3f - i * 1.42f), 1.46f, .42f, Slate * Paint.Range(.55f, .7f));
        Paint.Block(new Vector3(0, -.2f, -4.6f), new Vector3(4.1f, .25f, 11.6f), Grey * .7f, rough: .004f);
        Paint.Block(new Vector3(0, .04f, -8.3f), new Vector3(2f, .5f, 1.3f), Pale);
        Paint.Firm = false;
        // The sign on the gable: two flames and an eye between them.
        foreach (int side in new[] { -1, 1 })
        {
            var f = new Vector3(side * 1.05f, 5.55f, .22f);
            Paint.Face(f + new Vector3(-.24f, 0, 0), f + new Vector3(.24f, 0, 0), f + new Vector3(0, .85f, 0), f - Vector3.Back, Gold);
            Paint.Face(f + new Vector3(-.12f, .02f, .02f), f + new Vector3(.12f, .02f, .02f), f + new Vector3(0, .42f, .02f), f - Vector3.Back, Red);
        }
        Paint.Shaft(new Vector3(0, 6.02f, .12f), new Vector3(0, 6.02f, .24f), .3f, .27f, Bronze, 12);
        Paint.Shaft(new Vector3(0, 6.02f, .24f), new Vector3(0, 6.02f, .28f), .14f, .12f, Dark, 8);
        Detail("VotiveChamber", 48f, VotiveChamber);

        bool taken = Core.GameState.Done.Contains("two_lamps");
        var gate = new Gate { Name = "LampGate", StartOpen = taken };
        var latch = new Latch { Name = "LampLatch", Needs = 2, Target = "../LampGate" };
        Put(gate, East(275.1f, floor, 572f));
        AddChild(latch);
        for (int i = 0; i < 2; i++)
        {
            // On brackets, one on each side, too far up for any blade.
            float z = i == 0 ? 566.2f : 578.4f;
            var wall = OnWall(floor + 11.5f + i * 1.8f, z, 286f, 255f);
            var tip = wall + Vector3.Right * 1.5f;
            Paint.At = Transform3D.Identity;
            Paint.Beam(wall - Vector3.Right * .7f + Up(.9f), tip + Up(.9f), .2f, .24f, Iron);
            Paint.Beam(wall - Vector3.Right * .5f - Up(.6f), tip + Up(.8f) - Vector3.Right * .4f, .14f, .16f, Iron);
            Put(new WallLamp { Name = $"Lamp{i + 1}", Target = taken ? null : latch }, new Transform3D(Basis.Identity, tip - Up(.35f)));
        }
        Flush("LampShrine", 320f);
        Put(new Pickup { Name = "LampTreasure", Kind = Pickup.Treasure.HeartVessel, Id = "two_lamps" }, East(275.2f, floor + .06f, 572f) * new Transform3D(Basis.Identity, new Vector3(0, 0, -6.2f)));
        VaultKit.Light(this, East(275.2f, floor, 572f) * new Vector3(0, 3.4f, -4f), VaultKit.Flame, 7f, 1.3f);
    }

    /// <summary>The two lines in the pavement end at the two flames painted below the watching eye.</summary>
    private void VotiveChamber()
    {
        var room = Paint.At;
        for (int i = -1; i <= 1; i++)
            for (int j = 0; j < 9; j++)
                Paint.Block(new Vector3(i * 1.12f, .045f, -1.2f - j), new Vector3(1.1f, .03f, .98f), Slate * Paint.Range(.77f, 1.2f), rough: .003f);
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * 1.62f;
            foreach (float y in new[] { .16f, 3.35f })
            {
                Paint.Block(new Vector3(x, y, -5.2f), new Vector3(.26f, .26f, 9f), Ink, rough: .004f);
                Paint.Block(new Vector3(x, y + .1f, -5.2f), new Vector3(.28f, .04f, 9f), Bronze, rough: 0);
            }
            foreach (float z in new[] { -1.35f, -4.65f, -7.95f })
            {
                Paint.Block(new Vector3(x, .08f, z), new Vector3(.38f, 3.4f, .44f), Indigo, rough: .006f);
                foreach (float y in new[] { .16f, 3.08f })
                {
                    Paint.Block(new Vector3(x, y, z), new Vector3(.55f, .32f, .64f), Pale, rough: .006f);
                    Paint.Block(new Vector3(x, y + .13f, z), new Vector3(.58f, .065f, .66f), Bronze, rough: 0);
                }
                Paint.Beam(new Vector3(x, 3.38f, z), new Vector3(side * .72f, 4.13f, z), .4f, .25f, Pale, Vector3.Back);
                if (side > 0) Paint.Block(new Vector3(0, 4.04f, z), new Vector3(1.65f, .32f, .44f), Dark);
            }
            foreach (float z in new[] { -3f, -6.3f })
            {
                // A pair of suspended oil lamps in each bay.
                var hook = new Vector3(side * 1.35f, 3.18f, z);
                Paint.Beam(hook, new Vector3(x, 3.46f, z), .09f, .1f, Bronze);
                VaultKit.Make("Lantern", this, room * hook).Scale = Vector3.One * .72f;
                Paint.Block(new Vector3(x, .45f, z), new Vector3(.18f, 2.86f, 1.7f), Teal, rough: .004f);
                for (int i = -2; i <= 2; i++)
                {
                    var p = new Vector3(side * 1.51f, .98f, z + i * .32f);
                    Paint.Tri(p - Vector3.Back * .13f, p + Vector3.Back * .13f, p + Up(1.2f - Abs(i) * .31f), Gold);
                }
            }
            Paint.Block(new Vector3(side * .65f, .08f, -4.2f), new Vector3(.18f, .009f, 6.8f), Teal, rough: 0);
            Paint.Block(new Vector3(side * .65f, .09f, -4.2f), new Vector3(.032f, .006f, 6.8f), Gold, rough: 0);
            Put(new VaultProp { Prop = "Candles", Size = .7f, LightRange = 3f, LightEnergy = .85f },
                room * new Transform3D(Basis.Identity, new Vector3(side * .72f, .56f, -8.2f)));
        }
        Paint.Block(new Vector3(0, .12f, -8.3f), new Vector3(2.15f, .15f, 1.44f), Indigo, rough: .004f);
        Paint.Block(new Vector3(0, .48f, -8.3f), new Vector3(2.18f, .08f, 1.46f), Bronze, rough: .004f);
        Paint.Block(new Vector3(0, .1f, -8.26f), new Vector3(.67f, .47f, 1.58f), Teal, rough: 0);
        Paint.Ring(new Vector3(0, .099f, -6.2f), 1.13f, 1.13f, Indigo, 48);
        Paint.Seal(new Vector3(0, .105f, -6.2f), 1.13f, false);

        Paint.Block(new Vector3(0, .2f, -9.66f), new Vector3(3.49f, 4f, .2f), Ink, rough: 0);
        Paint.At = room * Panel(new Vector3(0, 2.62f, -9.54f));
        Paint.Ring(Vector3.Zero, 1.45f, 1.45f, Indigo, 36);
        Paint.Ring(Up(.01f), 1.44f, .06f, Bronze, 36, .17f);
        Paint.Ring(Up(.01f), .94f, .9f, Teal, 36);
        for (int i = 0; i < 24; i++)
        {
            var d = Radial(i * Tau / 24f);
            var w = d.Cross(Vector3.Up) * .095f;
            Paint.Tri(d * .98f - w + Up(.02f), d * .98f + w + Up(.02f), d * (i % 2 == 0 ? 1.35f : 1.2f) + Up(.02f), Gold);
        }
        foreach (int side in new[] { -1, 1 })
        {
            var corner = Vector3.Right * side * .99f;
            Paint.Tri(corner + Up(.03f), new Vector3(0, .03f, -.55f), new Vector3(0, .03f, .55f), Chalk);
            var flame = new Vector3(side * 1.13f, .04f, 1.78f);
            Paint.Tri(flame - Vector3.Right * .31f, flame + Vector3.Right * .31f, flame + new Vector3(side * .16f, 0, -1.02f), Gold);
            Paint.Tri(flame + new Vector3(-.16f, .01f, 0), flame + new Vector3(.16f, .01f, 0), flame + new Vector3(0, .01f, -.58f), Red);
        }
        Paint.Ring(Up(.04f), .44f, .44f, Ink, 24);
        Paint.Ring(Up(.05f), .36f, .11f, Gold, 24);
    }

    /// <summary>A crane on the southern edge. Its rope is tied up on the plateau; only an axe parts it.</summary>
    private void Basket()
    {
        var edge = On(208f, 698.6f);
        var tip = new Vector3(208f, edge.Y + 5.2f, 713f);
        Paint.Firm = true;
        foreach (int side in new[] { -1, 1 })
        {
            var foot = On(208f + side * 1.5f, 697.6f);
            Paint.Beam(foot - Up(.6f), edge + new Vector3(0, 4.6f, .8f), .3f, .3f, Wood);
            Paint.Beam(On(208f + side * 1.2f, 694f) - Up(.4f), edge + new Vector3(0, 4.4f, .4f), .22f, .22f, Pine);
        }
        Paint.Beam(edge + new Vector3(0, 3.9f, -3.4f), tip + new Vector3(0, .1f, .7f), .34f, .36f, Pine, Vector3.Right);
        Paint.Firm = false;
        Paint.Beam(edge + new Vector3(0, 1.2f, 1.2f), edge.Lerp(tip, .62f) + Up(1.1f), .2f, .2f, Wood, Vector3.Right);
        Paint.At = new Transform3D(new Basis(Vector3.Forward, Pi / 2f), tip - Up(.35f));
        Paint.Shaft(Up(-.13f), Up(.13f), .42f, .42f, Tar, 12);
        Paint.Shaft(Up(-.2f), Up(.2f), .12f, .12f, Bronze, 8);
        Flush("Crane", 420f);

        // The basket: a woven tub with a lid, four straps, and something heavy inside.
        for (int j = 0; j < 5; j++)
            for (int i = 0; i < 12; i++)
            {
                float a = i * Tau / 12f + j * .13f, r0 = .74f + .06f * j, y = j * .24f;
                Paint.Beam(Radial(a) * r0 + Up(y + .12f), Radial(a + Tau / 12f) * r0 + Up(y + .12f), .1f, .25f, (i + j) % 2 == 0 ? Paint("b58a52") : Paint("8f6437"));
            }
        Paint.Shaft(Up(-.05f), Up(.08f), .7f, .78f, Tar, 12);
        Paint.Shaft(Up(1.2f), Up(1.42f), 1.06f, .7f, Tile, 12);
        for (int i = 0; i < 4; i++) Paint.Shaft(Radial(i * Pi / 2f) * 1f + Up(1.18f), Up(1.95f), .04f, .04f, Rope, 4);
        var basket = Paint.Bake(Material);
        float ground = Land.HeightAt(208f, 713f), high = ground + 21f;
        var hanging = new HangingBasket { Name = "Basket", Basket = basket, Ground = ground, Tip = tip.Y - .3f, Id = "hanging_basket" };
        Put(hanging, new Transform3D(Basis.Identity, new Vector3(208f, high, 713f)));
        if (Core.GameState.Done.Contains("hanging_basket")) return;
        var tie = On(213.5f, 695.5f);
        Put(new RopeTie { Name = "BasketTie", Reach = tip - Up(.2f) - tie, Target = "../Basket" }, new Transform3D(Basis.Identity, tie));
    }

    /// <summary>A rock in the sea below the cliffs. The sea breathes through a hole in it and carries a glider up again.</summary>
    private void Skerry()
    {
        var top = On(112f, 706f);
        Paint.At = new Transform3D(Basis.Identity, top);
        Paint.Firm = true;
        for (int i = 0; i < 7; i++)
        {
            float a = i * Tau / 7f + .3f;
            if (i == 3) continue;
            Paint.Menhir(Radial(a) * 5.3f, new Vector3(1.4f, Paint.Range(1.2f, 3.4f), 1f), -a, Slate, .12f, .3f);
        }
        Paint.Firm = false;
        for (int i = 0; i < 16; i++)
        {
            float a = i * Tau / 16f;
            Paint.Boulder(new Vector3(-2.6f, 0, 0) + Radial(a) * 1.55f, Paint.Range(.3f, .5f), Slate, .6f, .1f, 2, 6);
        }
        Paint.Ring(new Vector3(-2.6f, .05f, 0), 1.4f, 1.4f, Paint("0c1a24"), 18);
        Paint.Ring(new Vector3(-2.6f, .055f, 0), 1.22f, .18f, Indigo, 18);
        Paint.Ring(new Vector3(-2.6f, .06f, 0), 1.08f, .045f, Jade, 18, .2f);
        Paint.Shaft(new Vector3(2.4f, -.08f, 0), new Vector3(2.4f, .045f, 0), 1.86f, 1.78f, Slate, 24);
        Paint.Ring(new Vector3(2.4f, .05f, 0), 1.57f, 1.57f, Indigo, 24);
        Paint.Seal(new Vector3(2.4f, .06f, 0), 1.7f, false);
        Flush("SkerryStones", 420f);
        // Basalt stands all around it in the surf, taller than anybody can reach from the water, and too smooth to
        // climb. So the skerry belongs to whoever comes through the air.
        Detail("SkerryTeeth", 620f, () =>
        {
            Paint.Firm = true;
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 46; i++)
                {
                    float a = (i + row * .5f) * Tau / 46f, r = 10.5f + row * 1.3f + Paint.Range(-.12f, .12f);
                    float high = row == 0 ? Paint.Range(3.1f, 5.4f) : Paint.Range(2.3f, 3.8f);
                    var foot = new Vector3(top.X, -4.5f, top.Z) + Radial(a) * r;
                    Paint.Shaft(foot, foot + Up(4.5f + high) + Radial(a) * Paint.Range(-.12f, .1f), .92f, .86f, Slate * Paint.Range(.66f, 1.06f), 6);
                }
        }, false);
        Put(new Pickup { Name = "SkerryTreasure", Kind = Pickup.Treasure.HeartVessel, Id = "skerry" }, new Transform3D(Basis.Identity, top + new Vector3(2.4f, .05f, 0)));
        Put(new Updraft { Name = "Blowhole", Radius = 2.8f, Height = 34f, Speed = 7.5f, Gather = 5f }, new Transform3D(Basis.Identity, top + new Vector3(-2.6f, 0, 0)));
    }

    private void Whistlers()
    {
        var at = Stand(292f, 470f, 20f);
        Paint.At = at;
        Paint.Firm = true;
        for (int i = 0; i < 6; i++) Paint.Menhir(Radial(i * Tau / 6f + .4f) * 5.4f, new Vector3(1.2f, i % 3 == 1 ? .9f : Paint.Range(2f, 3.6f), .8f), i * 1.1f, Slate, .16f, .3f);
        Paint.Firm = false;
        // The heath slopes down to the north-west. Bed the disc into the slope.
        Paint.At = new Transform3D(new Basis(new Quaternion(Vector3.Up, Land.NormalAt(at.Origin.X, at.Origin.Z))) * at.Basis, at.Origin);
        Paint.Shaft(Up(-.08f), Up(.06f), 1.8f, 1.7f, Slate, 20);
        Paint.Ring(Up(.07f), 1.6f, .5f, Dark, 20, .2f);
        Paint.Ring(Up(.075f), 1.54f, .04f, Chalk, 20, .2f);
        Paint.Ring(Up(.075f), .33f, .12f, Bronze, 16);
        for (int i = 0; i < 6; i++)
        {
            var ray = Radial(i * Tau / 6f + .4f);
            var cross = ray.Cross(Vector3.Up);
            Paint.Tri(Up(.08f) + ray * .36f, Up(.08f) + ray * 1.04f, Up(.08f) + ray * .75f + cross * .36f, Jade);
            Paint.Tri(Up(.08f) + ray * .36f, Up(.08f) + ray * .75f + cross * .36f, Up(.08f) + ray * .5f + cross * .36f, Chalk);
        }
        Flush("WhistlerRing", 260f);
        Put(new Urn(), at * new Transform3D(Basis.Identity, new Vector3(1.2f, 0, 2.6f)));
        Put(new Den { Name = "WhistlerFoes", Foe = GD.Load<PackedScene>("res://scenes/Whistler.tscn"), Spots = new[] { On(289.5f, 468.5f), On(294.6f, 471.8f) } }, new Transform3D(Basis.Identity, at.Origin));
    }
}
