using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// The two secrets of the moor. An old thorn has grown over the door of a root cellar, and only an axe parts its roots.
/// On top of the step of rock stand three stones with a hole in each: in the evening the sun shows how a spear has to fly.
/// </summary>
public partial class GreyMoor
{
    // [texts]
    private const string Marks = "Notches in the door post, one above the other, each with a line beside it. The highest one is as high as a table, and fresh.";
    private const string Shelves = "Jars, wiped and in a row, every one with the same knot in its string. Three are missing.";
    private const string Sunstone = "A low stone, burnt pale in one round spot as large as a plate. The spot looks to the west, at three stones with holes.";
    // [/texts]

    // ---- the root cellar: axe ------------------------------------------------------------------------------------------------------
    private void Cellar()
    {
        var sill = Fen.Cellar;
        // Local -Z leads into the hill, that is to the east.
        var door = new Transform3D(new Basis(Vector3.Up, -Pi / 2f), sill);
        Paint.At = door;
        Paint.Firm = true;
        // A front of field stones with a low door, and a lintel of oak.
        const float half = 1.02f, high = 2.2f;
        var mound = System.Array.Find(Land.Roofs, r => r.Name == "Cellar");
        // The turf over the door, x metres to its right. Local +X is south.
        float Turf_(float x) { float j = Clamp(sill.Z + x - mound.Z, 0f, mound.Depth - 1.01f); int k = (int)j; float at = Lerp(mound.Heights[k * mound.Width + 1], mound.Heights[(k + 1) * mound.Width + 1], j - k); return at - sill.Y; }
        for (float x = -4.9f; x < 4.9f; x += .7f)
        {
            float top_ = Turf_(x + .35f) - .1f;
            for (int j = 0; j * .44f - .3f < top_; j++)
            {
                float y = j * .44f - .3f, shift = (j % 2) * .33f, from = x + shift, to = from + .7f;
                if (y < high && y > -.29f && to > -half && from < half) { if (from < -half && to > -half) to = -half; else if (to > half && from < half) from = half; else continue; }
                if (to - from < .12f) continue;
                Paint.Block(new Vector3((from + to) / 2f, y, -.12f + Paint.Range(-.05f, .05f)), new Vector3(to - from - .02f, Min(.43f, top_ - y + .1f), .62f), Grey * Paint.Range(.66f, 1.05f), Paint.Range(-.05f, .05f), .05f, .035f);
            }
        }
        for (float x = -5f; x < 5.1f; x += .62f) Paint.Boulder(new Vector3(x, Turf_(x) - .02f, -.3f), Paint.Range(.42f, .56f), Turf * Paint.Range(.85f, 1.2f), .5f, 0f, 2, 7, true);
        Paint.Block(new Vector3(0, high, -.02f), new Vector3(2.9f, .34f, .7f), Old, rough: .012f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * (half + .08f), -.2f, .02f), new Vector3(.24f, high + .2f, .5f), Old * 1.1f, rough: .01f);
        Paint.Block(new Vector3(0, -.16f, .1f), new Vector3(2.2f, .2f, .8f), Flint, rough: .02f);
        // The way in, lined with stones, and the room: three metres deep under the turf.
        foreach (int s in new[] { -1, 1 }) for (int j = 0; j < 5; j++) for (int i = 0; i < 4; i++) Paint.Block(new Vector3(s * 1.16f, j * .48f - .1f, -.7f - i * .74f), new Vector3(.42f, .5f, .76f), Grey * Paint.Range(.55f, .8f), rough: .025f);
        const float back = -9.4f, front = -2.9f, side = 3.2f, top = 2.5f;
        for (int j = 0; j < 6; j++)
        {
            float y = j * .48f - .1f;
            for (int i = 0; i < 9; i++) foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * side, y, front - .37f - i * .74f), new Vector3(.4f, .5f, .76f), Grey * Paint.Range(.55f, .82f), rough: .025f);
            for (int i = 0; i < 9; i++) Paint.Block(new Vector3(-side + .3f + i * .73f, y, back), new Vector3(.75f, .5f, .4f), Grey * Paint.Range(.55f, .82f), rough: .025f);
            for (int i = 0; i < 9; i++) { float x = -side + .3f + i * .73f; if (Abs(x) > 1.2f) Paint.Block(new Vector3(x, y, front + .1f), new Vector3(.75f, .5f, .4f), Grey * Paint.Range(.55f, .82f), rough: .025f); }
        }
        for (int i = 0; i < 10; i++) Paint.Beam(new Vector3(-side - .1f, top, front - .3f - i * .7f), new Vector3(side + .1f, top, front - .3f - i * .7f), .7f, .2f, Old * Paint.Range(.55f, .8f), Vector3.Back);
        for (int i = 0; i < 5; i++) Paint.Beam(new Vector3(-1.3f, 2.3f, -.5f - i * .62f), new Vector3(1.3f, 2.3f, -.5f - i * .62f), .62f, .18f, Old * Paint.Range(.6f, .85f), Vector3.Back);
        foreach (float x in new[] { -1.3f, 1.3f }) Paint.Beam(new Vector3(x, 0, -6.2f), new Vector3(x, top, -6.2f), .22f, .22f, Old);
        for (int i = 0; i < 7; i++) for (int k = 0; k < 7; k++) Paint.Block(new Vector3(-2.75f + k * .92f, -.19f, front - .45f - i * .92f), new Vector3(.88f, .2f, .88f), Flint * Paint.Range(.6f, .85f), rough: .02f);
        Paint.Firm = false;
        for (int i = 0; i < 4; i++) Paint.Block(new Vector3(0, -.19f, -.6f - i * .7f), new Vector3(1.9f, .2f, .66f), Flint * Paint.Range(.6f, .85f), rough: .02f);
        Flush("CellarWalls", 0f, climbable: false);

        // Shelves with jars, a box of sand with roots in it, onions in a plait, and three rows of them on the floor.
        Paint.At = door;
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Firm = true;
            for (int j = 0; j < 3; j++) Paint.Block(new Vector3(s * 2.72f, .4f + j * .62f, -6.6f), new Vector3(.52f, .07f, 4.2f), Board * .8f, rough: .006f);
            Paint.Firm = false;
            foreach (float z in new[] { -4.6f, -6.6f, -8.6f }) Paint.Beam(new Vector3(s * 2.5f, 0, z), new Vector3(s * 2.5f, 2.1f, z), .08f, .08f, Old);
            for (int i = 0; i < 26; i++)
            {
                if (s > 0 && i is 11 or 12 or 13) continue;
                var p = new Vector3(s * 2.72f, .47f + i % 3 * .62f, -4.7f - i / 3 * .46f);
                Paint.Shaft(p, p + Up(.27f), .13f, .15f, new[] { Wool, Pale, Straw, Grey }[(i * 7 + (s > 0 ? 2 : 0)) % 4] * Paint.Range(.7f, 1f), 9);
                Paint.Shaft(p + Up(.27f), p + Up(.33f), .11f, .11f, Rope, 8);
            }
        }
        for (int i = 0; i < 3; i++)
            for (int k = 0; k < (i == 1 ? 7 : 5); k++) Paint.Boulder(new Vector3(-.75f + i * .75f, .06f, -4.3f - k * .5f), .13f, Straw * Paint.Range(.8f, 1.15f), .9f, 0f, 2, 7, true);
        for (int k = 0; k < 3; k++)
        {
            var hang = new Vector3(-.9f + k * .9f, 2.35f, -6.3f);
            Paint.Shaft(hang, hang - Up(1.1f), .025f, .02f, Rope, 5);
            for (int i = 0; i < 8; i++) Paint.Boulder(hang - Up(.25f + i * .11f) + Radial(i * 2.1f) * .08f, .085f, (k == 1 ? Wool : Straw) * Paint.Range(.8f, 1.1f), .9f, 0f, 2, 6, true);
        }
        // The thorn has found its way in here as well.
        for (int i = 0; i < 6; i++)
        {
            var from = new Vector3(-1.2f + i * .5f, 2.42f, -3.6f - i * .8f);
            Limb(new[] { from, from + new Vector3(.2f, -.4f, -.2f), from + new Vector3(.05f, -.8f - .1f * (i % 3), -.35f) }, .06f, .012f, Old * .9f, 5);
        }
        // Notches in the post beside the way in: somebody has grown.
        for (int i = 0; i < 7; i++) Paint.Block(new Vector3(-1.19f, .38f + i * .075f, -6.08f), new Vector3(.1f + .05f * (i % 2), .012f, .02f), Pale, rough: 0f);
        Flush("CellarStore", 60f, climbable: false);
        VaultKit.Make("Lantern", this, door * new Vector3(0, 2.32f, -5.1f)).Scale = Vector3.One * .55f;
        VaultKit.Light(this, door * new Vector3(0, 1.7f, -5.1f), VaultKit.Flame, 7.5f, 1.5f);
        Put(new Pickup { Name = "CellarTreasure", Kind = Pickup.Treasure.BreathVessel, Id = "root_cellar_gift" }, new Transform3D(Basis.Identity, door * new Vector3(0, .1f, -8.3f)));
        Put(new Coffer { Name = "CellarCoffer", Id = "coffer_CellarCoffer", Holds = new[] { "bread:2", "berries:2", "honey" } }, door * new Transform3D(new Basis(Vector3.Up, 0f), new Vector3(1.6f, .02f, -8.7f)));
        Put(new Sight { Name = "NotchSight", Words = Marks, Near = 1.3f }, new Transform3D(Basis.Identity, door * new Vector3(-1.2f, .5f, -5.7f)));
        Put(new Sight { Name = "ShelfSight", Words = Shelves, Near = 1.4f }, new Transform3D(Basis.Identity, door * new Vector3(2.1f, .5f, -6.4f)));

        // The thorn on the roof. Three of its roots have grown across the door.
        Paint.At = Transform3D.Identity;
        var crown = On(sill.X + 1.7f, sill.Z - 1.4f);
        // The ground there is the floor of the way in, so it is the turf above it that counts.
        crown.Y = sill.Y + 3.35f;
        Paint.Firm = true;
        Limb(new[] { crown - Up(.6f), crown + new Vector3(-.2f, .9f, .1f), crown + new Vector3(.25f, 1.7f, -.3f), crown + new Vector3(1.2f, 2.5f, -.2f) }, .36f, .16f, Old, 8);
        Paint.Firm = false;
        foreach (var (x, y, z) in new[] { (1.9f, 3f, .3f), (2.4f, 2.7f, -1.1f), (.6f, 2.8f, -1.2f), (1.3f, 3.3f, -.4f) }) { Limb(new[] { crown + new Vector3(.3f, 1.7f, -.3f), crown + new Vector3(x * .7f, y * .9f, z * .6f), crown + new Vector3(x, y, z) }, .13f, .04f, Old, 6); Paint.Clump(crown + new Vector3(x, y + .1f, z), 1.05f, Turf * Paint.Range(.7f, 1f), 7, .25f, .5f); }
        Flush("CellarThorn", 420f);
        var lines = new[]
        {
            new[] { new Vector3(-1.5f, 3f, .3f), new Vector3(-1f, 2.3f, .62f), new Vector3(-.2f, 1.5f, .56f), new Vector3(.7f, .8f, .6f), new Vector3(1.45f, -.1f, .7f) },
            new[] { new Vector3(1.4f, 3.1f, .3f), new Vector3(1f, 2.2f, .6f), new Vector3(.5f, 1.3f, .72f), new Vector3(-.4f, .6f, .6f), new Vector3(-1.3f, -.1f, .75f) },
            new[] { new Vector3(-1.55f, 1.2f, .35f), new Vector3(-.8f, 1.05f, .6f), new Vector3(0f, .95f, .66f), new Vector3(.8f, 1.1f, .6f), new Vector3(1.6f, 1.4f, .35f) },
        };
        var halves = new (Mesh, Mesh)[lines.Length];
        for (int i = 0; i < lines.Length; i++)
        {
            Mesh Half(int from, int to)
            {
                int n = Abs(to - from), step = to > from ? 1 : -1;
                var part = new Vector3[n + 1];
                for (int k = 0; k <= n; k++) part[k] = lines[i][from + k * step] - lines[i][from];
                Paint.At = Transform3D.Identity;
                Limb(part, .2f, .14f, Old * (1.2f + .15f * i), 8);
                for (int k = 1; k < n; k++) Paint.Shaft(part[k], part[k] + new Vector3(Paint.Range(-.35f, .35f), Paint.Range(-.3f, .4f), Paint.Range(.1f, .35f)), .04f, .008f, Old, 5);
                return Paint.Bake(Material);
            }
            halves[i] = (Half(0, 2), Half(4, 2));
        }
        for (int i = 0; i < 5; i++) Paint.Block(new Vector3(.19f + i * .39f, .02f, 0), new Vector3(.38f, high - .06f, .1f), Board * Paint.Range(.7f, .95f), rough: .008f);
        foreach (float y in new[] { .4f, 1.6f }) Paint.Block(new Vector3(.98f, y, .07f), new Vector3(1.86f, .16f, .06f), Iron, rough: .004f);
        Paint.Ring3(new Vector3(1.68f, 1.05f, .13f), Vector3.Back, .1f, .02f, Iron, 10);
        Put(new BoundDoor { Name = "CellarDoor", Id = "root_cellar", Roots = lines, Halves = halves, Leaf = Paint.Bake(Material), LeafSize = new Vector2(half * 2f - .06f, high - .04f) }, door * new Transform3D(Basis.Identity, new Vector3(0, .02f, -.12f)));
    }

    // ---- the row of stones: spear --------------------------------------------------------------------------------------------------------
    private void Row()
    {
        var stand = On(Fen.Row.X, Fen.Row.Z);
        var flat = new Vector3(Fen.Sun.X, 0, Fen.Sun.Z).Normalized();
        var sun = (flat + Up(Fen.Sun.Y)).Normalized();
        var side = flat.Cross(Vector3.Up);
        var eye = stand + Up(1.46f);
        var holes = new Vector3[3];
        float yaw = Atan2(-flat.X, -flat.Z);
        for (int i = 0; i < 3; i++)
        {
            float away = 6f + i * 5f;
            holes[i] = eye + flat * away + Up(Fen.Sun.Y * away);
            var foot = On(holes[i].X, holes[i].Z);
            Holed(new Transform3D(new Basis(Vector3.Up, yaw), foot), holes[i].Y - foot.Y, .95f + .14f * i, i);
        }
        Flush("HoledStones", 620f, climbable: false);
        // The low stone on which the light falls, and before it the soles of two boots.
        var low = eye - flat * 3.6f - Up(Fen.Sun.Y * 3.6f);
        var rest = On(low.X, low.Z);
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), rest);
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -.4f, .34f), new Vector3(1.9f, low.Y - rest.Y + 1.0f, .55f), Grey * .9f, 0f, .12f, .05f);
        Paint.Firm = false;
        Paint.Shaft(new Vector3(0, low.Y - rest.Y, .09f), new Vector3(0, low.Y - rest.Y, .045f), .56f, .56f, Pale * 1.15f, 18);
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), stand);
        foreach (int s in new[] { -1, 1 }) { Paint.Ring(new Vector3(s * .17f, .02f, -.08f), .11f, .11f, Flint * .55f, 10); Paint.Ring(new Vector3(s * .16f, .02f, .16f), .08f, .08f, Flint * .55f, 10); }
        for (int i = 0; i < 3; i++) Paint.Ring(new Vector3(0, .02f, -.9f - i * .55f), .13f, .035f, Violet, 14);
        // A grave with a slab on it, off to the side.
        var grave = On(stand.X + flat.X * 8.4f + side.X * 3.1f, stand.Z + flat.Z * 8.4f + side.Z * 3.1f);
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), grave);
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) { Paint.Block(new Vector3(s * 1.05f, -.3f, 0), new Vector3(.24f, .5f, 1.5f), Grey * .85f, rough: .03f); Paint.Block(new Vector3(0, -.3f, s * .72f), new Vector3(2.3f, .5f, .22f), Grey * .8f, rough: .03f); }
        Paint.Firm = false;
        Paint.Block(new Vector3(0, -.02f, 0), new Vector3(1.9f, .03f, 1.3f), Night, rough: 0f);
        Flush("RowGrave", 240f);
        Paint.Block(new Vector3(1.1f, 0, 0), new Vector3(2.3f, .2f, 1.6f), Pale * .9f, rough: .03f);
        Paint.Ring3(new Vector3(1.1f, .22f, 0), Vector3.Up, .36f, .03f, Flint, 18);
        var slab = Paint.Bake(Material);
        Put(new Sight { Name = "SunstoneSight", Words = Sunstone, Near = 1.8f }, new Transform3D(Basis.Identity, rest + flat * .7f + Up(.4f)));
        AddChild(new StoneRow { Name = "StoneRow", Id = "moor_row", Holes = holes, Grave = grave, Spot = low + flat * .02f, Sun = sun, Hour = Fen.Hour, Slab = slab, Hinge = grave + new Basis(Vector3.Up, yaw) * new Vector3(-1.1f, .2f, 0), Turn = yaw });
    }

    /// <summary>A standing stone with a round hole. high: the middle of the hole above the ground.</summary>
    private void Holed(Transform3D at, float high, float wide, int which)
    {
        const float r = StoneRow.Radius, thick = .84f;
        float w = r + .62f * wide;
        Paint.At = at;
        Paint.Firm = true;
        var stone = Grey * new[] { .95f, .86f, .78f }[which];
        // One slab: around the hole an outline that is wide at the foot and leans to one side at the top.
        const int parts = 24;
        var ring = new Vector3[parts, 2];
        var edge = new Vector3[parts, 2];
        float cap = high + r + .95f, lean = .22f * (which == 1 ? -1f : 1f);
        for (int i = 0; i < parts; i++)
        {
            float a = (i + .5f) * Tau / parts;
            var d = new Vector2(Cos(a), Sin(a));
            // From the hole outwards until the outline is reached: straight sides, a round top, a flat foot in the ground.
            float reach = d.Y > .02f ? 1f / Sqrt(d.X * d.X / (w * w) + d.Y * d.Y / ((cap - high) * (cap - high))) : Min(Abs(d.X) > .02f ? w * (1f + .16f * Clamp(-d.Y * 2f, 0f, 1f)) / Abs(d.X) : 99f, d.Y < -.02f ? (high + .7f) / -d.Y : 99f);
            reach += .09f * Sin(i * 2.3f + which * 2f);
            for (int k = 0; k < 2; k++)
            {
                float z = (k == 0 ? -.5f : .5f) * thick;
                ring[i, k] = new Vector3(d.X * r, high + d.Y * r, z * Paint.Range(.92f, 1f));
                edge[i, k] = new Vector3(d.X * reach + (d.Y > 0f ? lean * d.Y : 0f), high + d.Y * reach, z * Paint.Range(.62f, .86f));
            }
        }
        for (int i = 0; i < parts; i++)
        {
            int n = (i + 1) % parts;
            var inner = (ring[i, 0] + ring[i, 1] + edge[i, 0] + edge[i, 1] + ring[n, 0] + ring[n, 1] + edge[n, 0] + edge[n, 1]) / 8f;
            void Slab_(Vector3 p, Vector3 q, Vector3 u, Vector3 v, float shade) { var c = stone * (shade * Paint.Range(.9f, 1.08f)); Paint.Face(p, q, u, inner, c); Paint.Face(p, u, v, inner, c); }
            for (int k = 0; k < 2; k++)
            {
                // A row of points between the hole and the edge keeps the face from being a fan.
                Vector3 Mid(int at_) => ring[at_, k].Lerp(edge[at_, k], .42f) + new Vector3(0, 0, (k == 0 ? -1f : 1f) * .07f * (1f + Sin(at_ * 1.7f + which)));
                Slab_(ring[i, k], ring[n, k], Mid(n), Mid(i), 1.04f);
                Slab_(Mid(i), Mid(n), edge[n, k], edge[i, k], .95f);
            }
            Slab_(edge[i, 0], edge[n, 0], edge[n, 1], edge[i, 1], .84f);
            Slab_(ring[i, 0], ring[n, 0], ring[n, 1], ring[i, 1], .72f);
        }
        Paint.Firm = false;
        for (int i = 0; i < 6; i++) Paint.Boulder(new Vector3(Paint.Range(-w, w), .02f, Paint.Range(-.8f, .8f)), Paint.Range(.14f, .3f), i % 2 == 0 ? Turf : stone, .5f, .2f, 2, 6);
        Paint.Boulder(new Vector3(lean, cap - .06f, 0), .46f, Turf * .9f, .34f, 0f, 2, 7);
    }
}
