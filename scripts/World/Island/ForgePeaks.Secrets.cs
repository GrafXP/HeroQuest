using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// The three secrets of the peaks. The great chimney can only be entered from above, on the wind, and only be left at
/// the bottom. Three icicles hang one behind the other and want one throw of the spear. The old gallery in the west is
/// walled up like the forge, but nobody has a fire in it.
/// </summary>
public partial class ForgePeaks
{
    // ---- the great chimney: glider -----------------------------------------------------------------------------------
    private const float StackHigh = 45f, StackDoor = Pi;          // the hatch looks west, to the way from the lake

    private void GreatChimney()
    {
        var c = Peaks.Chimney;
        Paint.At = Transform3D.Identity;
        Chimney(c, 4.5f, 3.1f, StackHigh, .75f, 20, (a, y) => y < 2.4f && Abs(AngleDifference(a, StackDoor)) < .24f, 1f);
        // An iron collar at the mouth, and icicles all around it.
        for (int i = 0; i < 20; i++)
        {
            float a = i * Tau / 20f, b = (i + 1) * Tau / 20f, r = 3.5f, y = StackHigh - .5f;
            Paint.Beam(c + Radial(a) * r + Up(y), c + Radial(b) * r + Up(y), .16f, .5f, Copper.Lerp(Verdigris, .5f), Radial((a + b) / 2f));
            Drops(c + Radial(a) * (r + .06f) + Up(y - .2f), c + Radial(b) * (r + .06f) + Up(y - .2f), 2, 1.5f);
        }
        // A frame around the hatch, and a floor of ash.
        var door = Radial(StackDoor);
        var across = door.Cross(Vector3.Up);
        var sill = c + door * 4.1f;
        foreach (int s in new[] { -1, 1 }) Paint.Block(sill + across * s * 1.02f - Up(.2f), new Vector3(1.05f, 2.7f, .34f), Basalt, -StackDoor, 0f, .02f);
        Paint.Block(sill + Up(2.38f), new Vector3(1.1f, .44f, 2.5f), Basalt * 1.1f, -StackDoor, 0f, .02f);
        Paint.Shaft(c - Up(.3f), c + Up(.03f), 4f, 4f, Soot, 20);
        Paint.Block(sill - Up(.2f), new Vector3(1.4f, .24f, 1.9f), Soot * 1.3f, -StackDoor, 0f, .01f);
        for (int i = 0; i < 16; i++) { var p = c + Radial(i * 2.4f) * Paint.Range(1.7f, 3.4f); if (p.X > c.X - 2.4f || Abs(p.Z - c.Z) > 1.3f) Paint.Boulder(p, Paint.Range(.15f, .42f), i % 3 == 0 ? Brick * .7f : Soot * 1.2f, .55f, 0f, 2, 6, true); }
        Flush("GreatChimney", 0f, climbable: false);
        // Since the forge burns, warm air climbs through it: a way up, for whoever has a wing.
        if (Thawed) Put(new HeroQuest.World.Updraft { Name = "ChimneyWind", Radius = 2.3f, Height = StackHigh + 14f, Speed = 8.5f, Gather = 3f }, new Transform3D(Basis.Identity, c + Up(.3f)));
        // What lies on its floor: the last bit of warmth.
        Paint.At = new Transform3D(Basis.Identity, c + new Vector3(1.3f, 0, 0));
        Paint.Firm = true;
        Paint.Shaft(Up(-.2f), Up(.5f), .8f, .62f, Basalt, 10);
        Paint.Shaft(Up(.5f), Up(.62f), .74f, .7f, Pale * .8f, 10);
        Paint.Firm = false;
        for (int i = 0; i < 9; i++) Paint.Boulder(Radial(i * .7f) * .95f + Up(.02f), .15f, i % 2 == 0 ? Ember : Soot * 1.4f, .7f, 0f, 2, 5, true);
        Flush("ChimneyHearth", 60f, climbable: false);
        VaultKit.Light(this, c + new Vector3(1.3f, 1.7f, 0), VaultKit.Flame, 7f, 1.6f);
        VaultKit.Light(this, c + Up(9f), new Color("a9c4e8"), 12f, .9f);
        Put(new Pickup { Name = "ChimneyTreasure", Kind = Pickup.Treasure.BreathVessel, Id = "chimney_gift" }, new Transform3D(Basis.Identity, c + new Vector3(1.3f, .62f, 0)));

        // The hatch turns outwards, around its northern edge.
        Paint.At = Transform3D.Identity;
        for (int i = 0; i < 3; i++) Paint.Block(new Vector3(0, .03f, .3f + i * .58f), new Vector3(.12f, 2.28f, .57f), Iron * Paint.Range(.82f, 1f), rough: .003f);
        foreach (float y in new[] { .4f, 1.8f }) { Paint.Block(new Vector3(-.08f, y, .88f), new Vector3(.05f, .16f, 1.66f), Iron * .7f, rough: 0f); Paint.Block(new Vector3(.08f, y, .88f), new Vector3(.05f, .16f, 1.66f), Iron * .7f, rough: 0f); }
        Paint.Beam(new Vector3(.1f, 1.1f, 1.3f), new Vector3(.24f, 1.1f, 1.3f), .06f, .3f, Copper);
        Paint.Beam(new Vector3(.24f, 1.1f, 1.02f), new Vector3(.24f, 1.1f, 1.52f), .06f, .06f, Copper);
        Put(new SootHatch { Name = "ChimneyHatch", Leaf = Paint.Bake(Material), Outside_ = Hatch }, new Transform3D(Basis.Identity, c + new Vector3(-4.2f, 0, -.88f)));
        // Snow banks against the foot.
        for (int i = 0; i < 9; i++) { float a = i * Tau / 9f + .5f; if (Abs(AngleDifference(a, StackDoor)) < .5f) continue; var p = On(c.X + Cos(a) * 4.9f, c.Z + Sin(a) * 4.9f); Paint.Boulder(p, Paint.Range(.7f, 1.2f), Snow, .5f, 0f, 2, 8); }
        Flush("ChimneySnow", 200f);
    }

    // ---- three icicles in a row: spear -----------------------------------------------------------------------------------
    private void Icicles()
    {
        var p = Peaks.Icicles;
        var stand = On(p[0].X, p[0].Y);
        var way = new Vector3(p[^1].X - p[0].X, 0, p[^1].Y - p[0].Y).Normalized();
        var side = way.Cross(Vector3.Up);
        float eye = stand.Y + 1.42f;
        // A wooden channel once led water along here. It leaked in three places.
        Paint.At = Transform3D.Identity;
        var from = stand + way * 3.4f + Up(6.4f);
        var to = stand + way * 24f + Up(5.4f);
        Paint.Firm = true;
        for (int s = -1; s <= 1; s++) Paint.Beam(from + side * s * .34f + Up(s == 0 ? -.14f : .1f), to + side * s * .34f + Up(s == 0 ? -.14f : .1f), s == 0 ? .7f : .1f, s == 0 ? .1f : .46f, Pine * (.75f + .06f * s));
        Paint.Beam(from + Up(.08f), to + Up(.08f), .56f, .2f, Icy);
        for (int i = 0; i < 4; i++)
        {
            float s = 4.6f + i * 5.9f;
            var top = from.Lerp(to, (s - 3.4f) / 20.6f) - Up(.2f);
            foreach (int e in new[] { -1, 1 })
            {
                var foot = On(top.X + side.X * e * 2.3f, top.Z + side.Z * e * 2.3f);
                // On the open side the shelf is narrower than the frame is wide.
                foot.Y = Max(foot.Y, top.Y - 7.4f);
                Paint.Beam(foot - Up(.6f), top + side * e * .5f, .26f, .26f, Old * Paint.Range(.85f, 1.1f));
            }
            Paint.Beam(top - side * .9f, top + side * .9f, .24f, .24f, Old);
        }
        Paint.Firm = false;
        for (int i = 0; i < 6; i++) Paint.Block(from.Lerp(to, (i + .5f) / 6f) + Up(.24f), new Vector3(.8f, .18f, 2.7f), Snow, Atan2(way.X, way.Z), .3f, .04f);
        Drops(from + side * .36f - Up(.12f), to + side * .36f - Up(.12f), 26, .7f);
        Drops(from - side * .36f - Up(.12f), to - side * .36f - Up(.12f), 26, .7f);
        Flush("OldFlume", 500f);

        // The mark on the ground, where one has to stand.
        Paint.At = new Transform3D(new Basis(Vector3.Up, Atan2(-way.X, -way.Z)), stand + Up(.03f));
        Paint.Block(new Vector3(0, -.16f, .1f), new Vector3(1.7f, .2f, 1.3f), Pale * .8f, rough: .02f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * .19f, .03f, .24f), new Vector3(.19f, .03f, .44f), Slate, s * -.08f, .1f, .004f);
        for (int i = 0; i < 3; i++) Paint.Ring(new Vector3(0, .062f, -.12f - i * .17f), .06f, .06f, Violet, 10);
        Flush("SpearMark", 120f);
        Put(new Sight { Name = "MarkSight", Words = Marks, Near = 1.4f }, new Transform3D(Basis.Identity, stand + Up(.3f) + side * .9f));

        // Each one hangs from the channel, swells once around what is caught in it, and stands on a stump of ice.
        var hearts = new Vector3[3];
        var shapes = new Mesh[3];
        for (int i = 0; i < 3; i++)
        {
            var at = On(p[i + 1].X, p[i + 1].Y);
            // Its heart lies on the flight of a spear that is thrown level.
            hearts[i] = new Vector3(at.X, eye - .02f * i, at.Z);
            float above = from.Lerp(to, ((at - stand) with { Y = 0 }).Dot(way) / 24f).Y - .3f - hearts[i].Y, below = hearts[i].Y - at.Y;
            (float Y, float R)[] rings = { (above, .5f), (above * .72f, .36f), (above * .42f, .3f), (1.05f, .44f), (.5f, .82f), (0f, .93f), (-.5f, .74f), (-.95f, .42f), (-Lerp(.95f, below, .55f), .3f), (-below + .3f, .55f), (-below - .3f, .95f) };
            Paint.At = Transform3D.Identity;
            const int around = 11;
            for (int k = 0; k + 1 < rings.Length; k++)
                for (int j = 0; j < around; j++)
                {
                    Vector3 P(int n, int q) => Radial(q * Tau / around + n * .12f) * rings[n].R * (1f + .13f * Sin(q * 2.7f + i)) + Up(rings[n].Y);
                    var inside = Up((rings[k].Y + rings[k + 1].Y) / 2f);
                    Paint.Face(P(k, j), P(k, j + 1), P(k + 1, j + 1), inside, Colors.White);
                    Paint.Face(P(k, j), P(k + 1, j + 1), P(k + 1, j), inside, Colors.White);
                }
            shapes[i] = Paint.Bake(null);
        }
        // The hollow behind them: a bell of ice over a stone.
        var hollow = On(p[^1].X, p[^1].Y);
        for (int k = 0; k < 6; k++)
            for (int j = 0; j < 14; j++)
            {
                Vector3 P(int n, int q) { float t = n / 6f, r = 2.1f * Cos(t * 1.5f) * (1f + .09f * Sin(q * 1.9f + n)); return Radial(q * Tau / 14f) * r + Up(3.3f * Sin(t * 1.57f) - .4f); }
                Paint.Face(P(k, j), P(k, j + 1), P(k + 1, j + 1), Up(1f), Colors.White);
                Paint.Face(P(k, j), P(k + 1, j + 1), P(k + 1, j), Up(1f), Colors.White);
            }
        var bell = Paint.Bake(null);
        Paint.At = new Transform3D(Basis.Identity, hollow);
        Paint.Shaft(Up(-.3f), Up(.34f), .72f, .6f, Basalt, 9);
        Flush("HollowStone", 80f);
        Put(new IcicleRow { Name = "IcicleRow", Id = "icicles", Hearts = hearts, Shapes = shapes, Bell = bell, Hollow = hollow, Ice = Ice }, Transform3D.Identity);

        // The way there: down from the lookout in two drops.
        Paint.At = Transform3D.Identity;
        Climb(Peaks.Ice[1][0], Peaks.Ice[0][^1]);
        Climb(new Vector3(727.4f, 0, 121.8f), Peaks.Ice[1][^1]);
        Flush("IceHolds", 200f);
        Cairn(716.4f, 131.6f);
        Flush("IceCairn", 260f);
    }

    // ---- the old gallery: greatsword -----------------------------------------------------------------------------------------
    private void Gallery()
    {
        var (gx, y, gz) = (Peaks.Gallery.X, Peaks.Gallery.Y, Peaks.Gallery.Z);
        Vector3 V(float x, float up, float z) => new(gx + x, y + up, gz + z);
        Paint.At = Transform3D.Identity;
        // The mouth: heavy timber, rubble to both sides, a board that is nailed across.
        Paint.Firm = true;
        Masonry(V(-5.4f, -.6f, -.35f), V(5.4f, -.6f, -.35f), 6.6f, 1.3f, Basalt * .9f, (s, h) => { float x = s - 5.4f; h -= .6f; return Abs(x) < 1.75f && h < 3.3f || h > 5.9f - Abs(x) * .36f + .3f * Sin(x * 2.1f); });
        foreach (int s in new[] { -1, 1 }) Paint.Beam(V(s * 1.95f, -.3f, .35f), V(s * 1.8f, 3.4f, .35f), .5f, .55f, Pine * .8f, Vector3.Right);
        Paint.Beam(V(-2.6f, 3.55f, .35f), V(2.6f, 3.55f, .35f), .6f, .55f, Pine * .72f);
        foreach (var (x, z, r) in new[] { (-6.6f, .2f, 1.8f), (6.7f, .1f, 1.9f), (-4f, 1.4f, .8f), (4.4f, 1.5f, .95f), (-8.4f, .6f, 1.4f), (8.6f, .4f, 1.5f) }) Paint.Boulder(V(x, .3f, z), r, Basalt * Paint.Range(.85f, 1.1f), .95f, 0f, 3, 8, true);
        Paint.Firm = false;
        for (int i = 0; i < 6; i++) Paint.Block(V(-4.6f + i * 1.8f, 5.1f - Abs(-4.6f + i * 1.8f) * .32f, -.2f), new Vector3(1.9f, .3f, 1.5f), Moss * .8f, .04f * i, .3f, .05f);
        Track(V(0, 0, -16f), V(0, 0, 5.2f), .1f);
        Flush("GalleryMouth", 420f);
        Cart(new Transform3D(Basis.FromEuler(new Vector3(.04f, .9f, .1f)), On(gx + 2.7f, gz + 3.3f) + Up(.04f)), Slate);
        Flush("GalleryCart", 160f);
        // Slag below the mouth.
        Paint.At = Transform3D.Identity;
        for (int i = 0; i < 46; i++) { var p = On(gx + Paint.Range(-3f, 9f), gz + Paint.Range(6f, 13f)); if (Land.NormalAt(p.X, p.Z).Y > .72f) Paint.Boulder(p, Paint.Range(.12f, .42f), Slate * Paint.Range(.8f, 1.3f), .6f, 0f, 2, 6); }
        Flush("GallerySlag", 180f);

        // Inside: props, and a round room at the end of the vein.
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        var rock = Slate * 1.05f;
        foreach (int s in new[] { -1, 1 })
        {
            Masonry(V(s * 2.35f, -.4f, -11.6f), V(s * 2.35f, -.4f, -.7f), 4.2f, 1.3f, rock);
            Masonry(V(s * 4.35f, -.4f, -19.8f), V(s * 4.35f, -.4f, -11.2f), 4.2f, 1.3f, rock);
            Masonry(V(s * 4.6f, -.4f, -11.65f), V(s * 1.75f, -.4f, -11.65f), 4.2f, 1.2f, rock);
        }
        Masonry(V(-4.7f, -.4f, -19.35f), V(4.7f, -.4f, -19.35f), 4.2f, 1.3f, rock);
        for (float z = -.9f; z > -12f; z -= .94f) Paint.Beam(V(-2.6f, 3.72f, z), V(2.6f, 3.72f, z), .96f, .5f, rock * Paint.Range(.55f, .75f));
        for (float z = -11.6f; z > -19.6f; z -= .94f) Paint.Beam(V(-4.6f, 3.78f, z), V(4.6f, 3.78f, z), .96f, .5f, rock * Paint.Range(.55f, .75f));
        Paint.Firm = false;
        for (float z = -1.4f; z > -11.4f; z -= 2.4f) Prop(V(0, 0, z), Vector3.Right, 1.6f, 3.25f);
        foreach (float z in new[] { -13.4f, -17.2f }) Prop(V(0, 0, z), Vector3.Right, 3.5f, 3.3f);
        Floor(V(-2.4f, .02f, -11.9f), V(2.4f, .02f, .2f), Old * .75f);
        Floor(V(-4.5f, .02f, -19.4f), V(4.5f, .02f, -11.8f), Old * .75f);
        for (int i = 0; i < 40; i++) { bool deep = i > 14; var p = V(Paint.Range(deep ? -3.5f : -1.5f, deep ? 3.5f : 1.5f), 0f, deep ? Paint.Range(-18.6f, -12.2f) : Paint.Range(-11f, -1f)); Paint.Boulder(p, Paint.Range(.05f, .2f), rock * Paint.Range(.9f, 1.5f), .5f, 0f, 2, 5); }
        // The vein: copper that has gone green, and in its middle something violet that nobody dug for.
        for (int i = 0; i < 26; i++)
        {
            float t = i / 25f;
            var p = V(Lerp(-3.5f, 3.4f, t), 1.1f + 1.1f * Sin(t * 5f) + Paint.Range(-.2f, .2f), -18.55f);
            Paint.Boulder(p, Paint.Range(.12f, .3f), i % 4 == 0 ? Copper * 1.1f : Verdigris * Paint.Range(.9f, 1.3f), .8f, 0f, 2, 6, true);
        }
        Paint.Block(V(-2.7f, .4f, -13.4f), new Vector3(.62f, .1f, 1.7f), Pine, rough: .01f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(V(-2.7f, 0, -13.4f + s * .6f), new Vector3(.4f, .42f, .16f), Old, rough: .01f);
        Paint.Boulder(V(-2.7f, .56f, -13.1f), .2f, Iron * 1.3f, .8f, 0f, 2, 9);
        for (int i = 0; i < 5; i++) Paint.Shaft(V(-2.7f + Paint.Range(-.1f, .1f), .5f, -13.6f - i * .09f), V(-2.7f + Paint.Range(-.1f, .1f), .5f + Paint.Range(.05f, .16f), -13.6f - i * .09f), .026f, .022f, Chalk, 6);
        Paint.Shaft(V(1.2f, -.2f, -16.4f), V(1.2f, .5f, -16.4f), .8f, .64f, Basalt * 1.1f, 9);
        Flush("GalleryRoom", 90f, climbable: false);
        for (int i = 0; i < 4; i++)
        {
            Paint.At = Transform3D.Identity;
            var p = V(1.9f + i * .34f, 1.7f + .2f * Sin(i * 2f), -18.45f);
            Paint.Shaft(p, p + new Vector3(.1f - i * .07f, .1f, .5f - .06f * i), .12f, 0f, Colors.White, 5);
        }
        AddChild(new MeshInstance3D { Name = "VioletVein", Mesh = Paint.Bake(VaultKit.Pigment(TheSink.Signs[4], 1.4f)), VisibilityRangeEnd = 60f });
        VaultKit.Light(this, V(2.2f, 1.8f, -17.4f), TheSink.Signs[4], 5.5f, 1.5f);
        VaultKit.Make("Lantern", this, V(-2.4f, 3.1f, -13.4f)).Scale = Vector3.One * .7f;
        VaultKit.Light(this, V(-2.4f, 2.6f, -13.4f), VaultKit.Flame, 7f, 1.4f);
        Put(new Pickup { Name = "GalleryTreasure", Kind = Pickup.Treasure.HeartVessel, Id = "gallery_gift" }, new Transform3D(Basis.Identity, V(1.2f, .5f, -16.4f)));
        Put(new Sight { Name = "NamesSight", Words = Bench, Near = 1.6f }, new Transform3D(Basis.Identity, V(-2f, .4f, -13.4f)));

        var bricks = new System.Collections.Generic.List<Mesh>();
        var where = new System.Collections.Generic.List<Vector3>();
        for (int j = 0; j < 8; j++)
            for (float x = -1.74f - (j % 2) * .4f; x < 1.6f; x += .84f)
            {
                float a = Max(x, -1.74f), b = Min(x + .84f, 1.74f);
                if (b - a < .14f) continue;
                Paint.At = Transform3D.Identity;
                Paint.Block(Vector3.Zero, new Vector3(b - a - .03f, .43f, .5f), Slate * Paint.Range(1f, 1.5f), Paint.Range(-.06f, .06f), rough: .035f);
                bricks.Add(Paint.Bake(Material));
                where.Add(new Vector3((a + b) / 2f, j * .445f, Paint.Range(-.07f, .07f)));
            }
        Put(new BrickWall { Name = "GalleryWall", Id = "gallery_wall", Bricks = bricks.ToArray(), Where = where.ToArray(), Size = new Vector2(3.6f, 3.6f) }, new Transform3D(Basis.Identity, V(0, .02f, -2.6f)));
        // The road there: a few posts with a groove, as at the forge.
        Paint.At = Transform3D.Identity;
        float length = Length(Peaks.GalleryRoad);
        for (int i = 1; i < 6; i++)
        {
            var (p, dir) = Along(Peaks.GalleryRoad, length * i / 6.2f);
            var right = dir.Cross(Vector3.Up);
            float w = Land.HeightAt(p.X + right.X * 3f, p.Z + right.Z * 3f) < Land.HeightAt(p.X - right.X * 3f, p.Z - right.Z * 3f) ? 1.9f : -1.9f;
            var foot = On(p.X + right.X * w, p.Z + right.Z * w);
            Paint.Block(foot - Up(.4f), new Vector3(.42f, 1.5f, .42f), Pale * .75f, .3f, .2f, .04f);
            Paint.Block(foot + Up(.7f), new Vector3(.37f, .1f, .37f), Verdigris, .3f, 0f, .01f);
        }
        Flush("GalleryPosts", 260f);
    }
}
