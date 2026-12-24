using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// The entrance of the forge: a road with bends, a forecourt that somebody keeps free of snow, and an arch filled up
/// with bricks. Firelight shines through the joints and can be seen from the pass below. Only the greatsword breaks the
/// wall. Behind it the tunnel turns, and at its end stands an iron door that is ajar: there the dungeon begins. On a
/// journey a grille stays down in front of it until the fourth warden has let go.
/// </summary>
public partial class ForgePeaks
{
    private const float Roof = 79.7f;

    /// <summary>The fourth warden still holds the grille. Whoever is fully equipped may go wherever he likes.</summary>
    public static bool Shut => GameState.Journey && !HeroQuest.Crypt.OvergrownCrypt.Over;

    /// <summary>The front looks south. The frame stands on its threshold, +Z out of the mountain.</summary>
    private Transform3D Doorstep => new(Basis.Identity, Peaks.Forge);

    private void Road()
    {
        var road = Peaks.Road;
        int side = Outside(road);
        float length = Length(road);
        // A low wall where the road is steep, with gaps, and stones along the edge.
        for (float s = 34f; s < length - 16f; s += 1.15f)
        {
            if (Sin(s * .37f) < -.35f || Paint.Range(0, 1) < .14f) continue;
            var (p, way) = Along(road, s);
            var right = way.Cross(Vector3.Up);
            // On both sides of a bend the outer side is another one: the ground tells.
            float w = Land.HeightAt(p.X + right.X * 3f, p.Z + right.Z * 3f) < Land.HeightAt(p.X - right.X * 3f, p.Z - right.Z * 3f) ? 2f : -2f;
            var foot = On(p.X + right.X * w, p.Z + right.Z * w);
            if (Abs(foot.Y - p.Y) > 1f) continue;
            Paint.Firm = true;
            Paint.Block(foot - Up(.35f), new Vector3(1.1f, Paint.Range(.75f, 1f), .5f), Basalt * Paint.Range(.85f, 1.2f), Atan2(-way.Z, way.X), .08f, .05f);
            Paint.Firm = false;
            if (foot.Y > 58f) Paint.Block(foot + Up(.44f), new Vector3(1.06f, .16f, .48f), Snow, Atan2(-way.Z, way.X), .25f, .03f);
        }
        // Kerb stones that show the way in the dark: every one has a groove, and in the groove copper.
        for (int i = 1; i < 8; i++)
        {
            var (p, way) = Along(road, length * i / 8.4f);
            var right = way.Cross(Vector3.Up);
            var foot = On(p.X + right.X * 2.3f * side, p.Z + right.Z * 2.3f * side);
            Paint.Block(foot - Up(.4f), new Vector3(.46f, 1.7f, .46f), Pale * .8f, .4f, .2f, .04f);
            Paint.Block(foot + Up(.86f), new Vector3(.4f, .1f, .4f), Copper * .9f, .4f, 0f, .01f);
        }
        Flush("ForgeRoad", 420f);
        // A cart that never got there.
        var (at, dir) = Along(road, length * .52f);
        var out_ = dir.Cross(Vector3.Up);
        var place = On(at.X - out_.X * 1.7f, at.Z - out_.Z * 1.7f);
        Cart(new Transform3D(Basis.FromEuler(new Vector3(.1f, Atan2(dir.X, dir.Z) + .5f, .24f)), place + Up(.05f)), Slate, false);
        Flush("LostCart", 180f);
        foreach (float s in new[] { .3f, .72f })
        {
            var (p, way) = Along(road, length * s);
            var right = way.Cross(Vector3.Up) * side;
            var post = On(p.X + right.X * 2.2f, p.Z + right.Z * 2.2f);
            Paint.Shaft(post - Up(.4f), post + Up(2.5f), .09f, .07f, Old, 6);
            Paint.Beam(post + Up(2.4f), post + Up(2.4f) - right * .7f, .1f, .1f, Old);
            Flush("RoadPost", 200f);
            var hook = post + Up(2.32f) - right * .6f;
            VaultKit.Make("Lantern", this, hook).Scale = Vector3.One * .72f;
            VaultKit.Light(this, hook - Up(.45f), VaultKit.Flame, 5f, 1.3f);
        }
    }

    private void Front()
    {
        Paint.At = Doorstep;
        // As high as the rock behind it.
        float Edge(float x) => 8.7f - Abs(x) * .22f + .35f * Sin(x * 1.7f);
        Paint.Firm = true;
        Masonry(new Vector3(-6.8f, -.7f, -.35f), new Vector3(6.8f, -.7f, -.35f), 9.6f, 1.3f, Basalt, (s, y) => { float x = s - 6.8f; y -= .7f; return Abs(x) < 2.3f && y < 3.9f || y > Edge(x); });
        // Two pilasters, wide below, and an arch of wedges over the opening.
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Block(new Vector3(s * 2.42f, -.4f, .3f), new Vector3(1.1f, 3.4f, 1.6f), Pale * .82f, 0f, .05f, .04f);
            Paint.Block(new Vector3(s * 2.42f, 0f, 1.12f), new Vector3(1.4f, .55f, .55f), Pale * .74f, rough: .03f);
            Paint.Block(new Vector3(s * 5.4f, -.5f, .3f), new Vector3(1.5f, 7.6f, 1.5f), Basalt * .84f, 0f, .2f, .05f);
            Paint.Block(new Vector3(s * 5.4f, 7f, .3f), new Vector3(1.7f, .4f, 1.7f), Pale * .7f, rough: .04f);
        }
        const int wedges = 11;
        for (int i = 0; i < wedges; i++)
        {
            float a = Pi * (i + .5f) / wedges;
            var d = new Vector3(Cos(a), Sin(a), 0);
            bool key = i == wedges / 2;
            Paint.Beam(new Vector3(0, 2.35f, .38f) + d * 1.72f, new Vector3(0, 2.35f, .38f) + d * (key ? 3.1f : 2.75f), Pi * 2.25f / wedges * 1.03f, key ? 1.75f : 1.45f, (key ? Pale : Basalt * 1.15f) * Paint.Range(.86f, 1.02f), d.Cross(Vector3.Back));
        }
        Paint.Firm = false;
        // The sign of the forge on the keystone: a point that looks down.
        Paint.At = Doorstep * new Transform3D(new Basis(Vector3.Right, Pi / 2f), new Vector3(0, 4.8f, 1.265f));
        Paint.Ring(Vector3.Zero, .42f, .06f, Gold, 20);
        Paint.At = Doorstep;
        Paint.Block(new Vector3(0, 4.76f, 1.24f), new Vector3(.07f, .46f, .05f), Violet, rough: 0f);
        Paint.Face(new Vector3(-.15f, 4.8f, 1.27f), new Vector3(.15f, 4.8f, 1.27f), new Vector3(0, 4.55f, 1.27f), new Vector3(0, 4.8f, 1f), Violet);
        // Snow on every ledge, and what hangs down from it.
        for (float x = -6.2f; x < 6.4f; x += 1.02f) Paint.Block(new Vector3(x, Edge(x) - .1f, -.2f), new Vector3(1.1f, .5f, 1.7f), Snow * Paint.Range(.94f, 1f), Paint.Range(-.05f, .05f), .2f, .06f);
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Block(new Vector3(s * 5.4f, 7.38f, .3f), new Vector3(1.6f, .34f, 1.6f), Snow, 0f, .35f, .05f);
            Drops(new Vector3(s * 5.4f - .8f, 7.05f, 1.12f), new Vector3(s * 5.4f + .8f, 7.05f, 1.12f), 7, .9f);
            Paint.Block(new Vector3(s * 3.9f, -.3f, 1.6f), new Vector3(2.2f, .9f, 2f), Snow, s * .2f, .6f, .1f);
            Paint.Block(new Vector3(s * 4.6f, -.3f, 3.3f), new Vector3(1.7f, .6f, 1.9f), Snow, -s * .3f, .6f, .1f);
        }
        Flush("ForgeFront", 760f);

        // Around it the rock is too steep to be painted onto the ground alone.
        Paint.At = Doorstep;
        Paint.Firm = true;
        foreach (var (x, y, z, r) in new[] { (-8.6f, 1.2f, -.4f, 2.7f), (-10.8f, .4f, .6f, 2.2f), (-7.9f, 5.2f, -1.4f, 2.4f), (8.8f, 1.4f, -.5f, 2.8f), (11.4f, .2f, .4f, 2.5f), (8f, 5.6f, -1.5f, 2.3f), (13.6f, .6f, -.8f, 2.3f), (-13.4f, .2f, -.6f, 2.4f) })
        {
            Paint.Boulder(new Vector3(x, y, z), r, Basalt * Paint.Range(.85f, 1.05f), 1f, 0f, 3, 8, true);
            Paint.Boulder(new Vector3(x, y + r * .78f, z - .1f), r * .62f, Snow, .42f, 0f, 2, 8);
        }
        // Rubble and snow between the front and the rock behind it, or whoever slides down there would sit in a hole.
        for (float x = -6f; x < 6.4f; x += 1.2f)
        {
            float top = Edge(x) - .45f;
            Paint.Block(new Vector3(x, 4.3f, -2.6f), new Vector3(1.24f, top - 4.3f, 4.4f), Basalt * Paint.Range(.85f, 1.05f), rough: .03f);
            Paint.Block(new Vector3(x, top - .12f, -2.6f), new Vector3(1.26f, .4f, 4.6f), Snow * Paint.Range(.94f, 1f), Paint.Range(-.05f, .05f), .1f, .08f);
        }
        Flush("ForgeRocks", 520f);

        // The bricks, loosely set, and the light behind them.
        var bricks = new System.Collections.Generic.List<Mesh>();
        var where = new System.Collections.Generic.List<Vector3>();
        const int rows = 10;
        for (int j = 0; j < rows; j++)
        {
            float y = j * .405f, half = y < 2.3f ? 1.78f : Sqrt(Max(0f, 1.78f * 1.78f - (y - 2.25f) * (y - 2.25f)));
            if (half < .3f) continue;
            float from = -half + (j % 2) * -.34f;
            for (float x = from; x < half - .06f; x += .7f)
            {
                float a = Max(x, -half), b = Min(x + .7f, half);
                if (b - a < .12f) continue;
                // Three of them are missing: one can see that something moves in there.
                if (j == 5 && a is > -.2f and < .4f || j == 7 && a is > .1f and < .7f || j == 3 && a < -1.1f && a > -1.6f) continue;
                Paint.At = Transform3D.Identity;
                Paint.Block(Vector3.Zero, new Vector3(b - a - .055f, .35f, .42f), (Paint.Pick(5) == 0 ? Basalt : Brick) * Paint.Range(.72f, 1.06f), Paint.Range(-.05f, .05f), rough: .02f);
                bricks.Add(Paint.Bake(Material));
                where.Add(new Vector3((a + b) / 2f, y + .03f, Paint.Range(-.05f, .05f)));
            }
        }
        Put(new BrickWall { Name = "ForgeWall", Id = "forge_wall", Bricks = bricks.ToArray(), Where = where.ToArray(), Glow = VaultKit.Flame }, Doorstep * new Transform3D(Basis.Identity, new Vector3(0, .02f, -.15f)));
        if (!GameState.Done.Contains("forge_wall")) Put(new Sight { Name = "WallSight", Words = Bricks, Near = 1.8f }, Doorstep * new Transform3D(Basis.Identity, new Vector3(0, .4f, 1.1f)));

        // Swept steps, a broom, and the sill.
        for (int i = 0; i < 5; i++)
            for (int k = -2; k <= 2; k++)
            {
                var p = Doorstep * new Vector3(k * .86f + (i % 2) * .2f, 0, 1.5f + i * 1.05f);
                Paint.At = new Transform3D(Basis.FromEuler(new Vector3(Paint.Range(-.03f, .03f), Paint.Range(-.05f, .05f), Paint.Range(-.03f, .03f))), On(p.X, p.Z));
                Paint.Block(Up(-.2f), new Vector3(.82f, .25f, 1f), Pale * Paint.Range(.56f, .74f), rough: .02f);
            }
        Paint.At = Doorstep;
        Paint.Block(new Vector3(0, -.24f, .1f), new Vector3(3.6f, .3f, 1.6f), Pale * .62f, rough: .02f);
        Paint.Shaft(new Vector3(3.2f, .62f, 1.5f), new Vector3(3.02f, 2.1f, 1.12f), .035f, .03f, Pine, 6);
        for (int i = 0; i < 12; i++) Paint.Shaft(new Vector3(3.2f, .66f, 1.5f), new Vector3(3.24f + Paint.Range(-.2f, .2f), .02f, 1.58f + Paint.Range(-.14f, .14f)), .022f, .012f, Rope * Paint.Range(.7f, 1f), 4);
        Paint.Shaft(new Vector3(3.19f, .52f, 1.52f), new Vector3(3.2f, .64f, 1.5f), .09f, .07f, Red, 7);
        Flush("ForgeSteps", 240f);
        Put(new Sight { Name = "BroomSight", Words = Broom, Near = 1.5f }, Doorstep * new Transform3D(Basis.Identity, new Vector3(3.1f, .5f, 1.7f)));
        Put(new Checkpoint { Name = "ForgeRest", Size = new Vector3(9, 4, 5) }, Doorstep * new Transform3D(new Basis(Vector3.Up, 0f), new Vector3(0, .1f, 6f)));
        // Its chimneys. One of them smokes, very thinly.
        var one = Rocky(540.6f, 186.4f);
        Chimney(one - Up(1.4f), 1.25f, .85f, 12f, .34f, 12, course: .7f);
        var two = Rocky(531.4f, 180.6f);
        Chimney(two - Up(1.4f), 1.55f, 1.05f, 16.8f, .4f, 14, course: .8f);
        var three = Rocky(547.4f, 180.2f);
        Chimney(three - Up(1.4f), 1.5f, 1.1f, 9f, .4f, 13, course: .8f, broken: 1.6f);
        Flush("ForgeChimneys", 900f, climbable: false);
        Smoke("ForgeSmoke", one + Up(10.8f));
        if (Thawed) { Smoke("ForgeSmoke2", two + Up(15.6f)); Smoke("ForgeSmoke3", three + Up(7f)); }
    }

    /// <summary>The ground, or the rock over a tunnel.</summary>
    private Vector3 Rocky(float x, float z)
    {
        foreach (var roof in Land.Roofs)
        {
            int i = RoundToInt(x) - roof.X, j = RoundToInt(z) - roof.Z;
            if (roof.Name is "Forge" or "Gallery" && i >= 0 && j >= 0 && i < roof.Width && j < roof.Depth) return new Vector3(x, roof.Heights[j * roof.Width + i], z);
        }
        return On(x, z);
    }

    private void Tunnel()
    {
        var (x, y, front) = (Peaks.Forge.X, Peaks.Forge.Y, Peaks.Forge.Z);
        const float north = 182.7f, south = 189.35f, west = 524.7f;
        Vector3 V(float a, float up, float b) => new(a, y + up, b);
        var stone = Basalt * .82f;
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        Masonry(V(x - 2.35f, -.4f, south + .5f), V(x - 2.35f, -.4f, front - .7f), 4.4f, 1.3f, stone);
        Masonry(V(x + 2.35f, -.4f, north - .6f), V(x + 2.35f, -.4f, front - .7f), 4.4f, 1.3f, stone);
        Masonry(V(west - .6f, -.4f, north), V(x + 2.9f, -.4f, north), 4.4f, 1.3f, stone);
        Masonry(V(west - .6f, -.4f, south), V(x - 1.75f, -.4f, south), 4.4f, 1.3f, stone);
        Masonry(V(west, -.4f, north - .5f), V(west, -.4f, south + .5f), 4.4f, 1.2f, stone, (s, h) => Abs(s - 3.8f) < 1.5f && h < 3.3f);
        // A vault of flat stones on ribs.
        for (float z = south + .3f; z < front - .4f; z += .92f) Paint.Beam(V(x - 2.6f, 3.95f, z), V(x + 2.6f, 3.95f, z), .94f, .5f, stone * Paint.Range(.62f, .78f));
        for (float a = west; a < x + 2.6f; a += .96f) Paint.Beam(V(a, 3.95f, north - .3f), V(a, 3.95f, south + .4f), .98f, .5f, stone * Paint.Range(.62f, .78f));
        Paint.Firm = false;
        foreach (float z in new[] { 190.2f, 193.4f }) { Paint.Block(V(x - 1.62f, 0, z), new Vector3(.34f, 3.7f, .5f), Pale * .6f, rough: .02f); Paint.Block(V(x + 1.62f, 0, z), new Vector3(.34f, 3.7f, .5f), Pale * .6f, rough: .02f); Paint.Beam(V(x - 1.7f, 3.56f, z), V(x + 1.7f, 3.56f, z), .5f, .34f, Pale * .55f); }
        foreach (float a in new[] { 529f, 533.2f }) { foreach (float z in new[] { north + .75f, south - .75f }) Paint.Block(V(a, 0, z), new Vector3(.5f, 3.7f, .34f), Pale * .6f, rough: .02f); Paint.Beam(V(a, 3.56f, north + .6f), V(a, 3.56f, south - .6f), .5f, .34f, Pale * .55f); }
        Floor(V(x - 2.4f, .015f, 182.4f), V(x + 2.4f, .015f, front - .3f), Night);
        Floor(V(west, .015f, 182.4f), V(x - 1.9f, .015f, south + .3f), Night);
        // Dark slabs, and between them the joints.
        for (float z = 184f; z < front + .4f; z += .96f) for (int i = -1; i <= 1; i++) Paint.Block(V(x + i * 1.13f, -.16f, z), new Vector3(1.08f, .2f, .92f), Slate * Paint.Range(.85f, 1.15f), rough: .015f);
        for (float a = 525.6f; a < 534f; a += .96f) for (float z = 183.9f; z < 189f; z += 1.02f) Paint.Block(V(a, -.16f, z), new Vector3(.92f, .2f, .98f), Slate * Paint.Range(.85f, 1.15f), rough: .015f);
        // The door at the end.
        foreach (int s in new[] { -1, 1 }) Paint.Block(V(west + .42f, 0, 186f + s * 1.62f), new Vector3(.6f, 3.3f, .4f), Pale * .7f, rough: .02f);
        Paint.Block(V(west + .42f, 3.1f, 186f), new Vector3(.66f, .5f, 3.7f), Pale * .7f, rough: .02f);
        // The plank with the cups.
        Paint.Block(V(533.2f, .44f, 183.75f), new Vector3(1.7f, .09f, .5f), Pine, rough: .006f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(V(533.2f + s * .6f, 0, 183.75f), new Vector3(.16f, .45f, .4f), Slate, rough: .01f);
        foreach (int s in new[] { -1, 1 })
        {
            var cup = V(533.2f + s * .28f, .53f, 183.72f);
            Paint.Shaft(cup, cup + Up(.17f), .07f, .095f, s < 0 ? Violet * .8f : Pale, 10);
            Paint.Shaft(cup + Up(.171f), cup + Up(.175f), .08f, .08f, s < 0 ? Old * .6f : Night, 10);
        }
        Flush("ForgeTunnel", 110f, climbable: false);

        // It stands ajar, and warm light falls out of it. Its leaf turns around the northern post.
        Paint.At = new Transform3D(new Basis(Vector3.Up, 1.22f), V(west + .5f, 0, 184.44f));
        Paint.Firm = true;
        for (int i = 0; i < 5; i++) Paint.Block(new Vector3(0, .02f, .31f + i * .62f), new Vector3(.2f, 3.1f, .6f), Iron * Paint.Range(.85f, 1.05f), rough: .004f);
        Paint.Firm = false;
        foreach (float h in new[] { .5f, 1.6f, 2.7f })
            foreach (int s in new[] { -1, 1 })
            {
                Paint.Block(new Vector3(s * .13f, h, 1.55f), new Vector3(.08f, .2f, 3.06f), Iron * .75f, rough: .003f);
                for (int i = 0; i < 7; i++) Paint.Shaft(new Vector3(s * .16f, h + .1f, .35f + i * .4f), new Vector3(s * .23f, h + .1f, .35f + i * .4f), .055f, .04f, Copper * .8f, 7);
            }
        Flush("IronDoor", 90f, climbable: false);
        AddChild(new MeshInstance3D { Name = "DoorDeep", Mesh = new QuadMesh { Size = new Vector2(3.1f, 3.2f), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(.62f, .3f, .12f) } }, Transform = new Transform3D(new Basis(Vector3.Up, Pi / 2f), V(west + .02f, 1.6f, 186f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        Put(new Portal { Name = "WayIn", Scene = HeroQuest.Forge.ForgeInTheSnow.Scene, Arrival = "Entrance", Size = new Vector3(1f, 3f, 3f) }, new Transform3D(Basis.Identity, V(west + .3f, 0, 186f)));
        Put(new ArrivalPoint { Name = "ForgeThreshold" }, new Transform3D(new Basis(Vector3.Up, -Pi / 2f), HeroQuest.Forge.ForgeInTheSnow.Threshold));
        VaultKit.Light(this, V(west + 1.1f, 1.6f, 186.4f), VaultKit.Flame, 7f, 2f);
        Put(new Sight { Name = "IronDoorSight", Words = IronDoor, Near = 1.3f }, new Transform3D(Basis.Identity, V(west + 2.6f, .4f, 184.9f)));
        Put(new Sight { Name = "CupSight", Words = Cups, Near = 1.3f }, new Transform3D(Basis.Identity, V(533.2f, .5f, 184.4f)));
        Mist("CupSteam", V(532.92f, .72f, 183.72f), .03f, 5, .3f, 18f);
        Put(new VaultProp { Name = "ForgeFire", Prop = "Brazier", LightRange = 11f, LightEnergy = 2.4f }, new Transform3D(Basis.Identity, V(537.2f, 0, 184.2f)));
        FifthWarden(new Transform3D(Basis.Identity, V(535.5f, 1.75f, north + .7f)));

        // The grille of the fourth warden.
        Put(new Gate { Name = "ForgeGrille", Style = Gate.Make.Grille, StartOpen = !Shut }, new Transform3D(Basis.Identity, V(x, 0, 191.8f)));
        if (Shut) GrilleCord(V(x, 0, 191.8f));
    }

    /// <summary>A cord around the middle bars of the grille. On its knot hangs a sword, the sign of the fourth warden.</summary>
    private void GrilleCord(Vector3 at)
    {
        Paint.At = Transform3D.Identity;
        for (int k = 0; k < 4; k++)
        {
            Vector3 P(float t) => at + new Vector3(Lerp(-.55f, .55f, t), 1.25f + k * .1f + .12f * Sin(t * 9f + k), .13f + .05f * Cos(t * 12f + k));
            for (int i = 0; i < 9; i++) Paint.Shaft(P(i / 9f), P((i + 1) / 9f), .034f, .034f, Red * Paint.Range(.85f, 1.05f), 5);
        }
        Vector3 knot = at + new Vector3(.1f, 1.46f, .2f), roof = at + new Vector3(1.35f, 3.6f, .25f);
        for (int i = 0; i < 7; i++) Paint.Shaft(knot.Lerp(roof, i / 7f) - Up(.16f * Sin(i / 7f * Pi)), knot.Lerp(roof, (i + 1) / 7f) - Up(.16f * Sin((i + 1) / 7f * Pi)), .034f, .034f, Red, 5);
        var plate = knot + new Vector3(0, -.3f, .02f);
        Paint.Shaft(plate, plate + Vector3.Back * .035f, .2f, .2f, Ink, 16);
        var sign = TheSink.Signs[3].SrgbToLinear();
        var face = plate + Vector3.Back * .055f;
        Paint.Block(face + new Vector3(0, -.09f, 0), new Vector3(.05f, .2f, .02f), sign, rough: 0f);
        Paint.Face(face + new Vector3(-.026f, -.08f, .01f), face + new Vector3(.026f, -.08f, .01f), face + new Vector3(0, -.15f, .01f), face - Vector3.Back, sign);
        Paint.Block(face + new Vector3(0, .06f, 0), new Vector3(.17f, .03f, .025f), sign, rough: 0f);
        Paint.Block(face + new Vector3(0, .08f, 0), new Vector3(.024f, .06f, .02f), sign, rough: 0f);
        Flush("GrilleCord", 60f, climbable: false);
        Put(new Sight { Name = "GrilleSight", Words = Tied, Near = 1.8f }, new Transform3D(Basis.Identity, at + new Vector3(0, .5f, .8f)));
    }

    /// <summary>The painting that one sees first when the wall is down. at: its middle on the wall, +Z out of it.</summary>
    private void FifthWarden(Transform3D at)
    {
        const float small = .92f;
        Paint.At = at * new Transform3D(new Basis(Vector3.Right, Pi / 2f) * Basis.FromScale(Vector3.One * small), Vector3.Zero);
        Vector3 P(float x, float y, float lift) => new(x, lift, -y);
        void Band(float x, float y, float w, float h, float lift, Color col) => Paint.Quad(P(x - w, y - h, lift), P(x + w, y - h, lift), P(x + w, y + h, lift), P(x - w, y + h, lift), col);
        void Tri(float ax, float ay, float bx, float by, float cx, float cy, float lift, Color col) => Paint.Tri(P(ax, ay, lift), P(bx, by, lift), P(cx, cy, lift), col);
        void Line(float x0, float y0, float x1, float y1, float w, float lift, Color col, float thin = .6f)
        {
            var n = new Vector2(y0 - y1, x1 - x0).Normalized() * w;
            Paint.Quad(P(x0 - n.X, y0 - n.Y, lift), P(x0 + n.X, y0 + n.Y, lift), P(x1 + n.X * thin, y1 + n.Y * thin, lift), P(x1 - n.X * thin, y1 - n.Y * thin, lift), col);
        }
        Paint.Shaft(Up(-.5f), Up(-.01f), 1.95f, 1.95f, Basalt * .6f, 4);
        Band(0, 0, 1.72f, 1.42f, 0, Ink);
        Band(0, 0, 1.6f, 1.3f, .006f, Paint("2b2a4c"));
        foreach (int s in new[] { -1, 1 }) { Band(0, s * 1.36f, 1.68f, .025f, .012f, Bronze); Band(s * 1.66f, 0, .025f, 1.38f, .012f, Bronze); }
        // Peaks and four cold chimneys behind him.
        foreach (var (x, w, h) in new[] { (-1.1f, .62f, .9f), (1.14f, .6f, .74f), (-.5f, .5f, .5f), (.62f, .46f, .56f) })
        {
            Tri(x - w, -.36f, x + w, -.36f, x, -.36f + h, .01f, Basalt * .55f);
            Tri(x - w * .3f, -.36f + h * .7f, x + w * .3f, -.36f + h * .7f, x, -.36f + h, .014f, Snow * .85f);
        }
        foreach (float x in new[] { -1.4f, -.8f, .86f, 1.38f }) { Band(x, -.08f, .06f, .3f, .018f, Brick * .8f); Band(x, .2f, .085f, .03f, .02f, Brick); }
        // The earth, and the mould in it.
        Band(0, -.84f, 1.6f, .46f, .02f, Old * .5f);
        Line(0, -.42f, 0, -1.02f, .055f, .03f, Ember, 1f);
        Tri(-.16f, -.98f, .16f, -.98f, 0, -1.27f, .031f, Ember);
        // Under the point the dark is open.
        for (int i = 0; i < 9; i++) { float a = Pi + (i + .5f) * Pi / 9f; Line(Cos(a) * .5f, -1.16f + Sin(a) * -.02f, Cos(a) * .95f, -1.24f + .3f * Abs(Cos(a)), .03f, .026f, Night); }
        // Robe, hood and mask.
        var robe = Violet * .7f;
        Tri(-.56f, -.42f, .56f, -.42f, 0, .74f, .034f, robe);
        Tri(-.3f, .44f, .3f, .44f, 0, 1.14f, .035f, robe * .8f);
        Paint.Ring(P(0, .67f, .04f), .17f, .045f, Gold, 18);
        Paint.Ring(P(0, .67f, .041f), .125f, .125f, Ink, 18);
        Tri(0, .59f, -.07f, .74f, .07f, .74f, .045f, Chalk);
        // In one hand a ladle, and out of it runs the light.
        Line(-.15f, .34f, -.62f, .1f, .1f, .036f, robe * 1.1f);
        Line(.15f, .34f, .56f, .3f, .1f, .036f, robe * 1.1f);
        Line(.7f, .62f, .16f, .1f, .03f, .05f, Bronze, 1f);
        Paint.Ring(P(.1f, .03f, .052f), .13f, .13f, Bronze, 14);
        Paint.Ring(P(.1f, .05f, .056f), .09f, .09f, Ember, 12);
        Line(.03f, .02f, 0, -.42f, .035f, .054f, Ember, .8f);
        Line(-.62f, .1f, -.74f, -.3f, .035f, .05f, Bronze, 1f);
        Band(-.78f, -.36f, .17f, .09f, .052f, Iron * 1.4f);
        for (int i = 0; i < 5; i++)
        {
            Paint.Ring(P(-.8f + i * .4f, 1.18f, .02f), .085f, .028f, i < 4 ? Bronze * .5f : Gold, 12);
            if (i == 4) Paint.Ring(P(-.8f + i * .4f, 1.18f, .021f), .05f, .05f, Gold, 8);
        }
        Flush("FifthWarden", 60f, climbable: false);
        Put(new Sight { Name = "ForgePainting", Words = Painting, Near = 1.6f }, at * new Transform3D(Basis.Identity, new Vector3(0, -1.5f, 1.2f)));
    }
}
