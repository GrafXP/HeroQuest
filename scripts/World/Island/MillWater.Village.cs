using Godot;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>What the lake has covered: four houses, a well, the chapel whose tower still looks out, dead trees and a barge.</summary>
public partial class MillWater
{
    private void Village()
    {
        House(772f, 573f, 8f, 6.6f, 5.4f, 5.1f, 1);
        House(815f, 577f, -6f, 7.4f, 5.6f, 3.2f, 2);
        House(823f, 609f, 172f, 6.8f, 5.8f, 4.9f, 3);
        House(774f, 602f, 186f, 6f, 5f, 2.8f, 4);
        Flush("DrownedHouses", 480f);
        Chapel();
        Well();
        Barge();
        // An orchard, by the way the trunks stand in rows.
        foreach (var (x, z, size) in new[] { (757f, 557f, 1.25f), (799f, 566f, 1.05f), (829f, 566f, 1.3f), (806f, 627f, 1.2f), (786f, 624f, 1f), (846f, 632f, 1.15f), (838f, 624f, 1.28f), (756f, 602f, 1.1f), (798f, 552f, 1.22f), (814f, 556f, 1.12f) })
        {
            Paint.At = Stand(x, z, x * 7f) * new Transform3D(Basis.FromScale(Vector3.One * size), Vector3.Zero);
            Paint.Firm = true;
            Paint.Snag(0);
            Paint.Firm = false;
        }
        Flush("DrownedTrees", 420f);
        // Fences along the road, as far as they still stand.
        foreach (var (x0, z0, x1, z1) in new[] { (762f, 579f, 782f, 580.5f), (806f, 584.5f, 824f, 586f), (764f, 594f, 768f, 596.5f), (813f, 599f, 830f, 601f) })
        {
            Vector3? last = null;
            int n = (int)(new Vector2(x1 - x0, z1 - z0).Length() / 1.9f);
            for (int i = 0; i <= n; i++)
            {
                var p = On(Lerp(x0, x1, i / (float)n), Lerp(z0, z1, i / (float)n));
                bool gone = Paint.Range(0, 1) < .28f;
                var tip = p + Up(gone ? .4f : 1f) + new Vector3(Paint.Range(-.16f, .16f), 0, Paint.Range(-.16f, .16f));
                Paint.Beam(p - Up(.3f), tip, .13f, .13f, Wet(Tar * 1.3f, p.Y));
                if (last is { } q && !gone) Paint.Beam(q, tip - Up(.22f), .1f, .05f, Wet(Pine * .8f, p.Y));
                last = gone ? null : tip - Up(.22f);
            }
        }
        Flush("DrownedFences", 160f);

        // The name of the place, for whoever comes when the water has gone.
        VaultKit.Trigger(this, new BoxShape3D { Size = new Vector3(70f, 9f, 40f) }, new Vector3(796f, 10f, 591f)).BodyEntered += _ => Welcome();
    }

    private bool _welcomed;
    private void Welcome()
    {
        if (_welcomed || !Island.Waters.Low) return;
        _welcomed = true;
        DungeonDirector.Hud(this)?.Announce(Lane, LaneLine);
    }

    /// <summary>Four walls without a roof. The door looks along +Z. chimney: metres; some of them look out of the lake.</summary>
    private void House(float x, float z, float yaw, float wide, float deep, float chimney, int seed)
    {
        Paint.At = Stand(x, z, yaw) with { Origin = new Vector3(x, 7.8f, z) };
        float hw = wide / 2f, hd = deep / 2f;
        // The upper edge has crumbled. Nothing of it is higher than the surface was.
        float Top(float s, int wall) => 2.35f + .55f * Sin(s * 1.3f + seed * 2.1f + wall) + .3f * Sin(s * 3.7f + seed) - (wall == seed % 4 ? 1.1f : 0f);
        float Gable(float s) => 1.35f * (1f - Abs(2f * s / deep - 1f));
        Paint.Firm = true;
        Paint.Block(Up(-.5f), new Vector3(wide + .4f, .56f, deep + .4f), Wet(Slate, 6f));
        Wall(new Vector3(-hw, 0, hd), new Vector3(hw, 0, hd), 3.6f, .46f, Grey, (s, y) => y > Top(s, 0) || Abs(s - hw) < .68f && y < 2.1f || Abs(Abs(s - hw) - hw * .62f) < .42f && y is > .8f and < 1.7f);
        Wall(new Vector3(-hw, 0, -hd), new Vector3(hw, 0, -hd), 3.6f, .46f, Grey, (s, y) => y > Top(s, 1) || Abs(s - hw * 1.4f) < .45f && y is > .8f and < 1.7f);
        Wall(new Vector3(-hw, 0, -hd), new Vector3(-hw, 0, hd), 4.2f, .46f, Grey, (s, y) => y > Top(s, 2) + Gable(s));
        Wall(new Vector3(hw, 0, -hd), new Vector3(hw, 0, hd), 4.2f, .46f, Grey, (s, y) => y > Top(s, 3) + Gable(s));
        // The stove and its chimney lean against the back wall.
        float cx = seed % 2 == 0 ? hw - 1.1f : -hw + 1.1f;
        Paint.Block(new Vector3(cx, 0, -hd + .62f), new Vector3(1.5f, 1.5f, .9f), Wet(Slate, 8f));
        for (float y = 1.45f; y < chimney; y += .62f) Paint.Block(new Vector3(cx, y, -hd + .55f), new Vector3(.92f, .64f, .74f), Wet(Slate * Paint.Range(.9f, 1.2f), 7.8f + y), Paint.Range(-.03f, .03f), rough: .03f);
        Paint.Firm = false;
        Paint.Block(new Vector3(cx, .3f, -hd + 1.02f), new Vector3(.8f, .7f, .16f), Night, rough: 0f);
        Paint.Block(new Vector3(0, 2.02f, hd), new Vector3(1.8f, .22f, .56f), Wet(Tar * 1.3f, 9f));
        // Rafters that have come down, and what the lake has washed in.
        Paint.Firm = true;
        for (int i = 0; i < 4; i++)
        {
            float a = Paint.Range(-hw * .7f, hw * .7f);
            Paint.Beam(new Vector3(a, .1f, hd * Paint.Range(-.7f, .2f)), new Vector3(a + Paint.Range(-1.2f, 1.2f), Paint.Range(1.2f, 2.5f), -hd * .9f), .17f, .2f, Wet(Tar * 1.4f, 8f));
        }
        Paint.Firm = false;
        for (int i = 0; i < 5; i++) Paint.Boulder(new Vector3(Paint.Range(-hw, hw) * .8f, .02f, Paint.Range(-hd, hd) * .7f), Paint.Range(.4f, .9f), Silt, .26f, .3f, 2, 7);
        var bed = new Vector3(-cx * .8f, .06f, -hd + .95f);
        Paint.Firm = true;
        Paint.Block(bed, new Vector3(1.9f, .34f, .95f), Wet(Pine * .8f, 8f), .05f);
        Paint.Block(bed + new Vector3(-Sign(cx) * .9f, 0, 0), new Vector3(.1f, .9f, 1f), Wet(Pine * .7f, 8f), .05f);
        Paint.Firm = false;
        for (int i = 0; i < 4; i++) Strands(new Vector3(Paint.Range(-hw, hw), 1.9f, hd + .27f), 4, .4f, 1.1f);
        // It hangs on nothing: the frame of the door, with the number of the house.
        Paint.At *= new Transform3D(new Basis(Vector3.Right, Pi / 2f), new Vector3(.98f, 1.5f, hd + .25f));
        Paint.Shaft(Up(-.02f), Up(.03f), .17f, .16f, Bronze, 10);
        for (int i = 0; i < seed; i++) Paint.Beam(new Vector3((i - (seed - 1) / 2f) * .06f, .04f, -.08f), new Vector3((i - (seed - 1) / 2f) * .06f, .04f, .08f), .025f, .01f, Ink);
    }

    /// <summary>Its tower is the only thing of the village that still stands above the water: a place to rest for swimmers, with a view of the switch.</summary>
    private void Chapel()
    {
        const float wall = 1.85f, sill = 5.4f, bells = 3.3f;
        // The door looks to the road, which is north.
        var at = new Transform3D(new Basis(Vector3.Up, Pi), new Vector3(794f, 7.8f, 609f));
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(Up(-.6f), new Vector3(5f, .66f, 5f), Wet(Slate, 6f));
        Paint.Block(new Vector3(0, -.6f, -6.6f), new Vector3(7.6f, .64f, 9f), Wet(Slate, 6f));
        for (int k = 0; k < 4; k++)
        {
            var turn = new Basis(Vector3.Up, k * Pi / 2f);
            Paint.At = at * new Transform3D(turn, Vector3.Zero);
            // Door in front, a way into the nave behind, slits on the sides, and an arch to every side at the top.
            Wall(new Vector3(-2.2f, 0, wall), new Vector3(2.2f, 0, wall), sill, .7f, Pale, (s, y) => (k is 0 or 2) && Abs(s - 2.2f) < .8f && y < 2.5f || k is 1 or 3 && Abs(s - 2.2f) < .3f && y is > 1.8f and < 3f);
            // Four piers carry the roof, with an arch from each to the next.
            for (int j = 0; j < 4; j++) Paint.Block(new Vector3(1.72f, sill + j * .66f, 1.72f), new Vector3(1.02f, .67f, 1.02f), Pale * Paint.Range(.84f, 1.02f), rough: .025f);
            for (int j = 0; j < 7; j++)
            {
                float a0 = Pi * j / 7f, a1 = Pi * (j + 1) / 7f;
                Vector3 In(float a) => new(Cos(a) * 1.28f, sill + 1.75f + Sin(a) * .95f, wall);
                Paint.Beam(In(a0), In(a1), .66f, .26f, Grey * Paint.Range(.85f, 1.05f), Vector3.Back);
            }
            Paint.Block(new Vector3(0, sill + 2.62f, wall), new Vector3(2.6f, .68f, .66f), Pale * .9f, rough: .02f);
            Paint.Block(new Vector3(0, sill - .16f, wall), new Vector3(4.7f, .2f, .94f), Grey);
            Paint.Block(new Vector3(0, sill + bells - .05f, wall), new Vector3(4.9f, .34f, 1f), Grey);
        }
        Paint.At = at;
        Paint.Block(Up(sill - .28f), new Vector3(3.1f, .3f, 3.1f), Tar * 1.3f);
        // The timber on which the bell hangs, from wall to wall.
        Paint.Shaft(new Vector3(-1.75f, sill + 3.32f, 0), new Vector3(1.75f, sill + 3.32f, 0), .17f, .17f, Tar * 1.3f, 4);
        var peak = Up(sill + bells + 4.4f);
        for (int k = 0; k < 4; k++)
        {
            var (a, b) = (Radial((k + .5f) * Pi / 2f) * 3.7f + Up(sill + bells + .22f), Radial((k + 1.5f) * Pi / 2f) * 3.7f + Up(sill + bells + .22f));
            Paint.Face(a, b, peak, Up(sill + bells + 1f), Slate * .8f);
        }
        Paint.Firm = false;
        // Shingles on it, with a few gaps.
        for (int k = 0; k < 4; k++)
        {
            Vector3 a = Radial((k + .5f) * Pi / 2f) * 3.78f + Up(sill + bells + .2f), b = Radial((k + 1.5f) * Pi / 2f) * 3.78f + Up(sill + bells + .2f);
            const int rows = 11;
            for (int j = 0; j < rows; j++)
            {
                float t0 = j / (float)rows, t1 = (j + 1.1f) / rows;
                Vector3 l0 = a.Lerp(peak, t0), r0 = b.Lerp(peak, t0), l1 = a.Lerp(peak, Min(1f, t1)), r1 = b.Lerp(peak, Min(1f, t1));
                int n = Max(1, RoundToInt((1f - t0) * 9f));
                var side = (b - a).Normalized();
                for (int i = 0; i < n; i++)
                {
                    if (Paint.Range(0, 1) < .06f) continue;
                    float u = (i + .5f) / n;
                    Paint.Beam(l0.Lerp(r0, u) + Up(.05f), l1.Lerp(r1, u) + Up(.1f), (r0 - l0).Length() / n * .97f, .08f, Slate * Paint.Range(.8f, 1.15f), side);
                }
            }
        }
        Paint.Shaft(peak - Up(.3f), peak + Up(1.5f), .08f, .03f, Bronze, 6);
        Paint.Ring(peak + Up(.9f), .4f, .09f, Gold, 14);
        // Of the nave only the feet of the walls are left, and the altar.
        Paint.Firm = true;
        foreach (int side in new[] { -1, 1 })
            Wall(new Vector3(side * 3.4f, 0, -2.3f), new Vector3(side * 3.4f, 0, -10.8f), 3.1f, .5f, Grey, (s, y) => y > 1.5f + .8f * Sin(s * 1.1f + side) + .3f * Sin(s * 4f) || Abs(s % 3f - 1.5f) < .4f && y > .9f);
        Wall(new Vector3(-3.4f, 0, -10.9f), new Vector3(3.4f, 0, -10.9f), 3.6f, .5f, Grey, (s, y) => y > 2.7f - .3f * Abs(s - 3.4f) + .3f * Sin(s * 5f));
        foreach (int side in new[] { -1, 1 }) Wall(new Vector3(side * 2.1f, 0, -2.3f), new Vector3(side * 3.5f, 0, -2.3f), 1.9f, .5f, Grey, (s, y) => y > 1.6f - s * .5f);
        Paint.Block(new Vector3(0, 0, -9.6f), new Vector3(2.3f, 1.05f, .95f), Wet(Pale, 8f), rough: .02f);
        for (int i = 0; i < 6; i++)
        {
            if (i == 3) continue;
            var foot = new Vector3(i % 2 == 0 ? -1.6f : 1.6f, .04f, -4f - i / 2 * 1.7f);
            Paint.Beam(foot + new Vector3(-1f, .4f, 0), foot + new Vector3(1f, .4f, 0), .34f, .1f, Wet(Pine * .7f, 8f));
            foreach (int end in new[] { -1, 1 }) Paint.Block(foot + new Vector3(end * .8f, 0, 0), new Vector3(.14f, .38f, .3f), Wet(Tar, 8f));
        }
        Paint.Firm = false;
        for (int i = 0; i < 7; i++) Paint.Block(new Vector3(0, .24f + i * .11f, -9.11f), new Vector3(1.5f - i % 3 * .22f, .035f, .03f), Ink, rough: 0f);
        for (int i = 0; i < 9; i++) Paint.Boulder(new Vector3(Paint.Range(-2.8f, 2.8f), .02f, Paint.Range(-10f, -3f)), Paint.Range(.3f, .8f), Silt, .24f, .4f, 2, 7);
        for (int k = 0; k < 4; k++)
            for (int i = 0; i < 4; i++) Strands(new Basis(Vector3.Up, k * Pi / 2f) * new Vector3(Paint.Range(-1.9f, 1.9f), 4.1f, 2.3f), 5, .4f, 1.4f);
        Flush("Chapel", 700f);

        Put(new Chime { Name = "ChapelBell", Rope = .85f, Size = 1.05f, Voice = "bell_dusk" }, at * new Transform3D(Basis.Identity, Up(sill + 2.4f)));
        Put(new Sight { Name = "Altar", Words = Altar }, at * new Transform3D(Basis.Identity, new Vector3(0, .1f, -8.7f)));
        Put(new Coffer { Name = "ChapelCoffer", Id = "coffer_ChapelCoffer", Holds = new[] { "pocket" } }, at * new Transform3D(new Basis(Vector3.Up, -.5f), new Vector3(2.2f, .06f, -9.4f)));
        foreach (var (x, z) in new[] { (-2.6f, -9.1f), (-2.1f, -10.2f) }) Put(new Urn(), at * new Transform3D(Basis.Identity, new Vector3(x, .06f, z)));
    }

    private void Well()
    {
        Paint.At = Stand(804f, 600f, 20f);
        Paint.Firm = true;
        for (int i = 0; i < 11; i++)
        {
            float a = i * Tau / 11f;
            for (int j = 0; j < 2; j++) Paint.Block(Radial(a + j * .28f) * 1.05f + Up(j * .42f - .1f), new Vector3(.3f, .44f, .62f), Wet(Grey * Paint.Range(.8f, 1f), 8f), -a - j * .28f, rough: .025f);
        }
        foreach (int side in new[] { -1, 1 }) Paint.Beam(new Vector3(side * 1.2f, -.3f, 0), new Vector3(side * 1.2f, 2.3f, 0), .17f, .17f, Wet(Tar * 1.4f, 8f));
        Paint.Firm = false;
        Paint.Beam(new Vector3(-1.4f, 2.2f, 0), new Vector3(1.4f, 2.2f, 0), .15f, .15f, Wet(Tar * 1.4f, 8f));
        Paint.Ring(Up(.62f), .92f, .92f, Night, 16);
        // Its rope and its bucket belong to the trail that uses them, see LastBoatAcross.
        Strands(Up(2.15f), 7, 1.1f, 1f);
        Flush("Well", 200f);
    }

    /// <summary>It carried the last load, and nobody came back for it.</summary>
    private void Barge()
    {
        var at = On(824f, 637f);
        var lie = new Basis(Vector3.Up, 1.05f) * new Basis(Vector3.Back, .17f) * new Basis(Vector3.Right, -.05f);
        Paint.At = new Transform3D(lie, at - Up(.3f));
        Paint.Firm = true;
        // The bench in the middle is gone: the chest stands there, and its lid needs the room.
        Boat(11.5f, 2.3f, 1.55f, Wet(Tar * 1.5f, 7f), Wet(Pine * .8f, 7f), Wet(Teal, 7f), .3f, .8f);
        for (int i = 0; i < 4; i++) Paint.Range(0, 1);                 // its share of the numbers, so that nothing after it changes
        for (int i = 0; i < 9; i++) Paint.Beam(new Vector3(-1.45f, .42f, -3.1f + i * .7f), new Vector3(1.45f, .42f, -3.1f + i * .7f), .6f, .1f, Wet(Pine * Paint.Range(.6f, .9f), 7f));
        Paint.Shaft(new Vector3(0, .3f, -.8f), new Vector3(.3f, 4.6f, -.6f), .15f, .1f, Wet(Tar * 1.6f, 9f), 7);
        foreach (var (x, z, s) in new[] { (-.8f, 1.6f, .8f), (.6f, 2.1f, .7f), (-.7f, -2.2f, .75f) }) Paint.Block(new Vector3(x, .45f, z), Vector3.One * s, Wet(Pine * .7f, 7f), z, rough: .02f);
        Paint.Firm = false;
        Paint.Beam(new Vector3(-1.9f, 3.6f, -.7f), new Vector3(2.2f, 4f, -.6f), .1f, .1f, Wet(Tar * 1.6f, 9f));
        Strands(new Vector3(0, 3.7f, -.7f), 12, 1.6f, 1.5f);
        foreach (int side in new[] { -1, 1 }) for (int i = 0; i < 5; i++) Strands(new Vector3(side * 2.2f, 1.4f, i * 1.5f - 3f), 4, .3f, 1f);
        Flush("Barge", 420f);
        Put(new Coffer { Name = "BargeCoffer", Id = "coffer_BargeCoffer", Holds = new[] { "fish:2", "ringcap" }, Arrows = 10 }, new Transform3D(lie * new Basis(Vector3.Up, .3f), at - Up(.3f) + lie * new Vector3(.5f, .48f, .5f)));
    }
}
