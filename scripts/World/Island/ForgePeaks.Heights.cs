using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>What lies above the hut of the miners: their way up the south face with its hollow handrail, the shelter, the ropeway, the pass full of ice, the frozen lake, the way over the ridge.</summary>
public partial class ForgePeaks
{
    private void MinersWay()
    {
        Paint.At = Transform3D.Identity;
        var way = Peaks.Way;
        for (int i = 0; i < way.Length; i++)
        {
            // The terrace and the brink have their own furniture.
            if (i is not (0 or 4 or 7)) Rail(way[i], 1.3f, 1.5f, i == 3 ? 2 : -1);
            if (i + 1 < way.Length) Climb(way[i][^1], way[i + 1][0]);
        }
        Flush("MinersRail", 330f);
        Paint.At = Transform3D.Identity;
        for (int i = 1; i < 7; i++)
        {
            // Planks where the rock was too uneven, and icicles below the edge.
            float length = Length(way[i]);
            int side = Outside(way[i]);
            for (float s = 2f; s < length - 1.4f; s += .5f)
            {
                if (Sin(s * .9f + i) < .1f) continue;
                var (p, dir) = Along(way[i], s);
                var right = dir.Cross(Vector3.Up);
                var at = On(p.X, p.Z);
                Paint.Beam(at - right * 1.25f + Up(.04f), at + right * 1.25f + Up(.04f), .44f, .09f, Pine * Paint.Range(.62f, .92f));
            }
            if (Peaks.Way[i][0].Y < 70f) continue;
            for (float s = 1f; s < length - 1f; s += 1.6f)
            {
                var (p, dir) = Along(way[i], s);
                var edge = p + dir.Cross(Vector3.Up) * side * 1.75f;
                edge.Y = Land.HeightAt(p.X, p.Z) + .02f;
                Drops(edge - dir * .7f, edge + dir * .7f, 4, .8f);
            }
        }
        Flush("MinersPlanks", 200f);
        // At the foot: a ladder that ends after five rungs, and a red rag where one begins to climb.
        var foot = On(622.4f, 228.4f);
        Paint.At = new Transform3D(Basis.FromEuler(new Vector3(.24f, 0, .05f)), foot);
        foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * .34f, -.2f, 0), new Vector3(s * .34f, s < 0 ? 3.4f : 2.7f, 0), .1f, .1f, Pine);
        for (int i = 0; i < 5; i++) Paint.Beam(new Vector3(-.36f, .4f + i * .46f, 0), new Vector3(.36f, .4f + i * .46f, 0), .07f, .07f, Old);
        Paint.At = Transform3D.Identity;
        Paint.Standard(On(625.4f, 230.6f), 4.4f, true);
        // The pipe comes up from the hut.
        var hut = Land.Camp("Miners' hut");
        var last = On(hut.X + 4.2f, hut.Z - 9f) + Up(.5f);
        foreach (var (x, z) in new[] { (619.6f, 247f), (620.8f, 240.6f), (621.6f, 234.6f), (621.2f, 229.6f) })
        {
            var next = On(x, z) + Up(.5f);
            Paint.Shaft(last, next, .068f, .068f, Copper.Lerp(Verdigris, .35f), 7);
            Paint.Shaft(next - Up(.8f), next + Up(.08f), .06f, .06f, Iron, 6);
            last = next;
        }
        Flush("MinersFoot", 240f);
        Put(new Sight { Name = "PipeSight", Words = Thawed ? PipeNow : Pipe, Near = 1.5f }, new Transform3D(Basis.Identity, On(615f, 225.6f) + Up(.5f)));

        // On the fifth ledge something small is still frozen to the pipe.
        var (glove, along) = Along(way[5], 5.2f);
        var out_ = along.Cross(Vector3.Up) * Outside(way[5]);
        var mitten = On(glove.X + out_.X * 1.3f, glove.Z + out_.Z * 1.3f) + Up(.98f) - out_ * .06f;
        Paint.At = new Transform3D(new Basis(Vector3.Up, Atan2(-out_.X, -out_.Z)), mitten);
        Paint.Boulder(new Vector3(0, -.02f, .07f), .1f, Red, 1.3f, 0f, 2, 8, true);
        Paint.Boulder(new Vector3(.09f, .02f, .06f), .045f, Red, 1.4f, 0f, 2, 6, true);
        Paint.Shaft(new Vector3(0, -.2f, .06f), new Vector3(0, -.12f, .065f), .075f, .075f, Chalk, 8);
        for (int i = -1; i <= 1; i++) Paint.Beam(new Vector3(i * .035f, -.08f, .165f), new Vector3(i * .035f, .06f, .165f), .008f, .008f, Chalk);
        Flush("Mitten", 40f);
        Put(new Sight { Name = "MittenSight", Words = Mitten, Near = 1.4f }, new Transform3D(Basis.Identity, On(glove.X, glove.Z) + Up(.6f)));
    }

    /// <summary>On the second third of the way: a roof against the rock, a fire, a bench. Whoever rests here comes back here.</summary>
    private void Shelter()
    {
        var at = Stand(624.6f, 210.2f, 0f);
        Paint.At = at;
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Beam(new Vector3(s * 1.35f, -.3f, 1f), new Vector3(s * 1.35f, 2.25f, 1f), .2f, .2f, Pine);
            Paint.Beam(new Vector3(s * 1.35f, -.3f, -1.1f), new Vector3(s * 1.35f, 2.9f, -1.1f), .2f, .2f, Pine);
            Paint.Beam(new Vector3(s * 1.35f, 2.95f, -1.3f), new Vector3(s * 1.35f, 2.1f, 1.5f), .16f, .18f, Old);
        }
        for (int i = 0; i < 7; i++) Paint.Beam(new Vector3(-1.75f, 2.98f - i * .135f, -1.25f + i * .46f), new Vector3(1.75f, 2.98f - i * .135f, -1.25f + i * .46f), .48f, .09f, Slate * Paint.Range(.85f, 1.15f));
        for (int i = 0; i < 6; i++) Paint.Block(new Vector3(0, i * .46f - .1f, -1.2f), new Vector3(2.7f, .45f, .12f), Pine * Paint.Range(.66f, .9f), rough: .01f);
        Paint.Block(new Vector3(0, .36f, -.72f), new Vector3(2.2f, .12f, .62f), Pine * .9f, rough: .01f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * .85f, -.1f, -.72f), new Vector3(.18f, .48f, .5f), Old, rough: .01f);
        Paint.Firm = false;
        for (int i = 0; i < 5; i++) Paint.Block(new Vector3(-1.36f + i * .68f, 2.96f - .1f * (i % 2), -.55f + .3f * (i % 3)), new Vector3(.85f, .2f, 1.5f), Snow * Paint.Range(.95f, 1f), .1f * (i - 2), .3f, .05f);
        Drops(new Vector3(-1.7f, 2.12f, 1.66f), new Vector3(1.7f, 2.12f, 1.66f), 13, .6f);
        Paint.Block(new Vector3(-.5f, .48f, -.72f), new Vector3(.9f, .1f, .56f), Red * .9f, .1f, rough: .02f);
        // Picks against the wall, a coil of rope.
        for (int i = 0; i < 2; i++)
        {
            var foot = new Vector3(1.05f + i * .14f, .02f, -.36f + i * .1f);
            Paint.Shaft(foot, foot + new Vector3(.1f, 1.2f, -.5f), .032f, .026f, Pine, 6);
            Paint.Beam(foot + new Vector3(-.2f, 1.1f, -.47f), foot + new Vector3(.38f, 1.2f, -.5f), .05f, .06f, Iron);
        }
        Flush("Shelter", 320f);
        Hearth(Stand(621.4f, 212.4f), .74f);
        Flush("ShelterHearth", 160f);
        Put(new Checkpoint { Name = "ShelterRest", Size = new Vector3(6, 4, 6) }, Stand(622f, 211.6f, 0f, .1f));
        Put(new ArrowRack { Fills = 20 }, Stand(625.1f, 212.4f, -60f));
        var hook = at * new Vector3(-1.2f, 2.05f, 1.36f);
        VaultKit.Make("Lantern", this, hook).Scale = Vector3.One * .7f;
        VaultKit.Light(this, hook - Up(.4f), VaultKit.Flame, 5f, 1.2f);
    }

    /// <summary>The wide terrace two thirds up: a cold chimney, a cart, and a bench from which one sees the whole island.</summary>
    private void Terrace()
    {
        var foot = On(597.6f, 200.4f);
        Paint.At = Transform3D.Identity;
        Chimney(foot - Up(1.8f), 1.75f, 1.15f, 20.2f, .45f, 14, (a, y) => y < 3.5f && Abs(AngleDifference(a, 1.2f)) < .42f, .8f, blind: true);
        // Black with soot inside, and a lintel over the mouth.
        Paint.Shaft(foot - Up(1.8f), foot + Up(2.6f), 1.29f, 1.22f, Night * .6f, 14);
        Paint.Block(foot + Radial(1.2f) * 1.6f + Up(1.62f), new Vector3(.42f, .34f, 1.7f), Soot, -1.2f, rough: .03f);
        Flush("TerraceChimney", 900f, climbable: false);
        if (Thawed) Smoke("TerraceSmoke", foot + Up(18f));
        Cart(Stand(604.4f, 204.4f, 68f), Basalt);
        Paint.At = Transform3D.Identity;
        Track(new Vector3(599.6f, 106f, 203.4f), new Vector3(604.8f, 106f, 203.2f), .12f);
        Paint.At = Stand(601.6f, 206.4f, 180f);
        Paint.Firm = true;
        Paint.Block(new Vector3(0, .36f, 0), new Vector3(1.9f, .13f, .5f), Pine, rough: .01f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * .7f, -.15f, 0), new Vector3(.24f, .52f, .42f), Basalt, rough: .02f);
        Flush("TerraceBench", 200f);
        Put(new Sight { Name = "SeatSight", Words = Seat, Near = 1.4f }, Stand(601.6f, 206.2f, 0f, .4f));
        Put(new Checkpoint { Name = "TerraceRest", Size = new Vector3(5, 4, 5) }, Stand(601.4f, 203.6f, 180f, .1f));
    }

    // ---- the ropeway ------------------------------------------------------------------------------------------------
    private const float CableHigh = 3.5f, Beside = -3.5f;

    private void Ropeway()
    {
        Vector3 low = Peaks.Rope[0], high = Peaks.Rope[1] with { Z = Peaks.Rope[1].Z + 2.8f };
        var way = high - low;
        var dir = way.Normalized();
        low.Y = Land.HeightAt(low.X, low.Z) + .16f;
        way = high - low;
        // Two cables, a wheel above and a wheel below.
        Vector3 upper = high + Up(CableHigh) + dir * 7.4f, lower = low + Up(CableHigh) - dir * 3.9f;
        var middle = Vector3.Right * Beside / 2f;
        var side = Vector3.Right;
        var face = side.Cross(dir).Normalized();
        Paint.At = Transform3D.Identity;
        foreach (float x in new[] { 0f, Beside })
        {
            // It hangs through a little: whoever rides along it does not notice, whoever stands beside it does.
            Vector3 On_(float t) => lower.Lerp(upper, t) + side * x - Up(1.1f * 4f * t * (1f - t) * .2f);
            for (int i = 0; i < 14; i++) Paint.Shaft(On_(i / 14f), On_((i + 1) / 14f), .055f, .055f, Iron * 1.1f, 6);
        }
        Flush("RopewayCable", 900f, climbable: false);
        foreach (var hub in new[] { upper, lower })
        {
            Paint.At = Transform3D.Identity;
            var c = hub + middle;
            float r = Abs(Beside) / 2f;
            for (int i = 0; i < 24; i++)
            {
                float a = i * Tau / 24f, b = (i + 1) * Tau / 24f;
                Vector3 P(float q) => c + (side * Cos(q) + dir * Sin(q)) * r;
                Paint.Beam(P(a), P(b), .22f, .26f, Iron, face);
                if (i % 4 == 0) Paint.Beam(c, P(a), .16f, .16f, Pine, face);
            }
            Paint.Shaft(c - face * .5f, c + face * .5f, .3f, .3f, Iron * .8f, 10);
        }
        // The headframe: four legs on the platform, two struts back into the rock, a roof over the wheel.
        float floor = Peaks.Brink;
        var top = upper + middle;
        Paint.Firm = true;
        var feet = new[] { new Vector3(high.X + Beside - .9f, floor - 3f, 188.8f), new Vector3(high.X + 2.1f, floor, 188.8f), new Vector3(high.X + Beside - .9f, floor - 2f, 185f), new Vector3(high.X + 2.1f, floor, 185f) };
        var heads = new[] { top + new Vector3(-1.9f, .2f, 1.9f), top + new Vector3(1.9f, .2f, 1.9f), top + new Vector3(-1.9f, .2f, -1.5f), top + new Vector3(1.9f, .2f, -1.5f) };
        for (int i = 0; i < 4; i++) Paint.Beam(feet[i] - Up(.8f), heads[i], .4f, .4f, Pine * Paint.Range(.7f, .85f));
        Paint.Firm = false;
        foreach (var (a, b) in new[] { (0, 1), (2, 3), (0, 2), (1, 3) })
        {
            Paint.Beam(heads[a], heads[b], .34f, .34f, Old);
            for (int k = 1; k < 3; k++)
            {
                // The side on which one steps on the car stays open.
                if (k == 1 && a == 0 && b == 1) continue;
                Paint.Beam(feet[a].Lerp(heads[a], k * .34f), feet[b].Lerp(heads[b], k * .34f), .24f, .24f, Old * .95f);
                Paint.Beam(feet[a].Lerp(heads[a], k * .34f), feet[b].Lerp(heads[b], k * .34f + .32f), .16f, .16f, Pine * .7f);
            }
        }
        Paint.Firm = true;
        TileRoof(top + new Vector3(0, 2.3f, .2f), 2.7f, 5.2f, 1.5f, Slate);
        Paint.Firm = false;
        foreach (var head in heads) Paint.Beam(head, head + Up(2.4f), .24f, .24f, Old);
        for (int i = 0; i < 8; i++) Paint.Block(top + new Vector3(-2.3f + i * .62f, 3.35f - (i % 2) * .1f, -.9f + .2f * (i % 3)), new Vector3(.8f, .26f, 1.8f), Snow, .05f * i, .4f, .05f);
        Flush("Headframe", 900f);

        // Planks to the edge.
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        for (float z = 184.6f; z < 190.4f; z += .46f) Paint.Beam(new Vector3(high.X - 1.7f, floor + .04f, z), new Vector3(high.X + 2.4f, floor + .04f, z), .42f, .1f, Pine * Paint.Range(.62f, .9f));
        // Below: a wall of stone that holds the lower wheel, and a platform.
        var pier = lower + middle;
        Paint.Firm = true;
        float ground = Land.HeightAt(pier.X, pier.Z);
        Paint.Block(new Vector3(pier.X, ground - .7f, pier.Z + .5f), new Vector3(2.2f, Max(1.2f, pier.Y - ground + .3f), 1.9f), Basalt, 0f, .16f, .05f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(pier.X + s * 2.6f, ground - .6f, pier.Z + .7f), new Vector3(1.1f, 2.1f, 1.4f), Basalt * .9f, 0f, .2f, .05f);
        for (int i = 0; i < 9; i++) Paint.Beam(new Vector3(low.X - 2.1f, low.Y - .1f, low.Z - 1.9f + i * .47f), new Vector3(low.X + 2.6f, low.Y - .1f, low.Z - 1.9f + i * .47f), .44f, .1f, Pine * Paint.Range(.65f, .95f));
        Paint.Firm = false;
        Paint.Standard(new Vector3(low.X + 3.6f, ground, low.Z - 1.8f), 5.2f, true);
        Flush("RopewayFoot", 420f);

        // The car, painted around the middle of its floor.
        Paint.At = Transform3D.Identity;
        for (int i = 0; i < 6; i++) Paint.Beam(new Vector3(-1.5f, -.09f, -1.25f + i * .5f), new Vector3(1.5f, -.09f, -1.25f + i * .5f), .48f, .14f, Pine * Paint.Range(.75f, 1f));
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Beam(new Vector3(s * 1.3f, -.24f, -1.5f), new Vector3(s * 1.3f, -.24f, 1.5f), .2f, .2f, Old);
            foreach (int e in new[] { -1, 1 }) Paint.Beam(new Vector3(s * 1.44f, -.2f, e * 1.4f), new Vector3(s * 1.44f, 1.06f, e * 1.4f), .13f, .13f, Old);
            for (int k = 0; k < 3; k++) Paint.Beam(new Vector3(s * 1.45f, .22f + k * .38f, -1.45f), new Vector3(s * 1.45f, .22f + k * .38f, 1.45f), .07f, .3f, (k == 1 ? Red : Pine) * Paint.Range(.8f, 1f), Vector3.Right);
            Paint.Beam(new Vector3(s * 1.45f, -.1f, 0), new Vector3(s * 1.35f, 2.5f, 0), .12f, .16f, Iron);
            Paint.Beam(new Vector3(s * 1.35f, 2.45f, 0), new Vector3(0, 3.16f, 0), .12f, .14f, Iron);
        }
        Paint.Beam(Up(3.1f), Up(CableHigh), .16f, .2f, Iron);
        foreach (int s in new[] { -1, 1 }) { var p = Up(CableHigh) + new Vector3(0, dir.Y, dir.Z) * s * .34f; Paint.Shaft(p - side * .09f, p + side * .09f, .16f, .16f, Iron * 1.2f, 10); }
        var car = Paint.Bake(Material);
        // Its counterpart: an iron tub full of slag.
        Paint.Block(Up(.3f), new Vector3(1.3f, 1f, 1.5f), Iron * .85f, 0f, -.08f, .02f);
        for (int i = 0; i < 7; i++) Paint.Boulder(new Vector3(Paint.Range(-.35f, .35f), 1.34f, Paint.Range(-.45f, .45f)), .3f, Slate, .7f, 0f, 2, 6, true);
        foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * .66f, .5f, 0), new Vector3(0, 3.1f, 0), .1f, .12f, Iron);
        Paint.Beam(Up(3f), Up(CableHigh), .14f, .18f, Iron);
        var tub = Paint.Bake(Material);
        bool free = GameState.Done.Contains("ropeway");
        var hoist = Put(new Hoist
        {
            Name = "Ropeway", Rise = way.Y, Lean = way with { Y = 0 }, Seconds = 33f, Even = 1f, Walls = 1.1f, Weight = Vector3.Right * Beside, LowerStone = new Vector3(3f, -.16f, 1.6f), UpperStone = way + new Vector3(3.2f, 0, -4.6f),
            Deck = car, Stone = tub, Raised = true, Held = !free,
        }, new Transform3D(Basis.Identity, low));

        // The brake: a wheel on a post beside the headframe, and a block of wood on the cable.
        Vector3 brake = new(high.X + 1.5f, floor + .08f, 186.6f);
        var wheel = Put(new Handle { Name = "RopewayBrake", Does = Lang.Key("Loosen the brake"), When = () => !GameState.Done.Contains("ropeway") }, new Transform3D(Basis.Identity, brake));
        wheel.Turned += () =>
        {
            GameState.Finish("ropeway");
            hoist.Held = false;
            Audio.Sfx.Play("rope_brake", upper, 2f);
            DungeonDirector.Rumble(this, .1f, 60f);
            DungeonDirector.Hud(this)?.Whisper("The block lets go of the cable. Far below, something heavy answers.");
        };
        if (!free) Put(new Sight { Name = "RopewaySight", Words = LowerStation, Near = 2f }, new Transform3D(Basis.Identity, low + new Vector3(0, .4f, .6f)));
    }

    /// <summary>The short way from the forge to the frozen lake. Nobody gets up here as long as the forge is cold.</summary>
    private void HighPass()
    {
        var pass = Peaks.Pass;
        Paint.At = Transform3D.Identity;
        // Under the ice: the steps, and a hand rope.
        for (int i = 1; i + 1 < pass.Length; i += 2)
        {
            var (a, b) = (pass[i + 1], pass[Min(i + 2, pass.Length - 1)]);
            var at = On((a.X + b.X) / 2f, (a.Z + b.Z) / 2f);
            Paint.Block(at - Up(.2f), new Vector3(2f, .26f, 4f), Pale * Paint.Range(.6f, .8f), rough: .04f);
        }
        Flush("PassSteps", 240f);
        // Here the furnace door of the forge leads out into the open.
        Put(new ArrivalPoint { Name = "ForgePass" }, new Transform3D(new Basis(Vector3.Up, 1.9f), On(590.6f, 181.5f) + Up(.05f)));
        if (Thawed)
        {
            Put(new Sight { Name = "PassSight", Words = PassNow, Near = 2.2f }, new Transform3D(Basis.Identity, On(556.6f, 186.6f) + Up(.4f)));
            for (int i = 2; i + 1 < pass.Length; i += 2) Climb(pass[i - 1] with { Y = 0 }, pass[i] with { Y = 0 });
            Flush("PassHolds", 200f);
            return;
        }
        var line = System.Array.ConvertAll(pass, p => new Vector2(p.X, p.Z));
        System.Array.Reverse(line);
        // It ends in a tongue on the forecourt.
        line[0] = new Vector2(590.4f, 181.4f);
        line[^1] = new Vector2(554.8f, 187.6f);
        FrozenFall(line, 4.6f, 1.7f, 2.6f);
        Freeze("PassIce", 700f);
        Put(new Sight { Name = "PassSight", Words = Pass, Near = 2.4f }, new Transform3D(Basis.Identity, On(552.4f, 189f) + Up(.4f)));
    }

    private void FrozenLake()
    {
        var c = Peaks.Tarn + new Vector3(.8f, .06f, -.8f);
        const float r = 6.4f;
        Paint.At = Transform3D.Identity;
        for (int i = 0; i < 40; i++)
        {
            float a = i * Tau / 40f, b = (i + 1) * Tau / 40f;
            float Wide(float q) => r * (1f + .07f * Sin(q * 3f + 1f) + .04f * Sin(q * 7f));
            for (int k = 0; k < 4; k++)
            {
                Vector3 P(float q, int n) => c + Radial(q) * Wide(q) * n / 4f;
                Paint.Quad(P(a, k), P(b, k), P(b, k + 1), P(a, k + 1), Colors.White * Paint.Range(.95f, 1.03f));
            }
        }
        Freeze("FrozenLake", 420f, Pond);
        // The hole, a stool, and the line that still hangs in it.
        var hole = c + new Vector3(1.4f, .02f, -1.7f);
        Paint.Ring(hole, .52f, .52f, Night, 16);
        for (int i = 0; i < 11; i++) Paint.Boulder(hole + Radial(i * Tau / 11f) * .62f, Paint.Range(.09f, .17f), Icy * 1.1f, .7f, 0f, 2, 5, true);
        var stool = hole + new Vector3(-1.15f, 0, .5f);
        Paint.Firm = true;
        Paint.Block(stool + Up(.4f), new Vector3(.62f, .08f, .46f), Pine, .4f, rough: .01f);
        Paint.Firm = false;
        for (int i = 0; i < 4; i++) { var d = Radial(i * Tau / 4f + 1.18f); Paint.Shaft(stool + d * .3f, stool + d * .2f + Up(.42f), .03f, .03f, Old, 5); }
        Paint.Shaft(hole + new Vector3(-.62f, .05f, .2f), hole + new Vector3(-.1f, .72f, .02f), .022f, .014f, Pine, 5);
        Paint.Shaft(hole + new Vector3(-.1f, .72f, .02f), hole + Up(.02f), .006f, .006f, Chalk, 3);
        Flush("IceHole", 140f);
        Put(new Sight { Name = "HoleSight", Words = Hole, Near = 1.6f }, new Transform3D(Basis.Identity, hole + Up(.2f)));
        Island.Larder.Add("fish", hole + new Vector3(.95f, .04f, .5f), 1f);
        // A fire behind a wall of snow blocks.
        var fire = On(606.8f, 145.4f);
        Hearth(new Transform3D(Basis.Identity, fire), .74f);
        Flush("HighHearth", 160f);
        for (int j = 0; j < 3; j++)
            for (int i = 0; i < 7 - j; i++)
            {
                float a = 2.2f + (i + j * .5f) * .33f;
                Paint.At = Transform3D.Identity;
                Paint.Firm = true;
                Paint.Block(fire + Radial(a) * 2.5f + Up(j * .42f - .1f), new Vector3(.46f, .43f, .84f), Snow * Paint.Range(.86f, 1f), -a, rough: .03f);
            }
        Flush("SnowWall", 200f);
        Put(new Checkpoint { Name = "HighRest", Size = new Vector3(8, 4, 8) }, new Transform3D(Basis.Identity, On(609f, 143.6f) + Up(.1f)));
        // The pipe goes on, past the lake and out through the gap in the north.
        Paint.At = Transform3D.Identity;
        foreach (var way in Peaks.High) Rail(way, 1.5f, 1.2f, 3);
        Flush("HighRail", 260f);
        foreach (var (x, z) in new[] { (604.6f, 161.4f), (610f, 163.8f), (614.6f, 129.6f), (619.6f, 118.4f) }) Cairn(x, z, 1.15f);
        Flush("HighCairns", 300f);
    }

    /// <summary>From the lake up to the ridge in three stages, and along it to the lookout.</summary>
    private void Summit()
    {
        var up = Peaks.Summit;
        Paint.At = Transform3D.Identity;
        Climb(On(621.4f, 141.6f), up[0][0]);
        Climb(up[0][^1], up[1][0]);
        Climb(up[1][^1], new Vector3(637.2f, 0, 140f));
        Climb(new Vector3(637.4f, 0, 140f), up[2][0]);
        Flush("SummitHolds", 200f);
        foreach (var (x, z) in new[] { (620.2f, 144f), (642.6f, 143.4f), (652.6f, 134.6f), (661.6f, 131.8f), (675.6f, 129.6f), (697.6f, 134.6f), (707.6f, 134.6f) }) Cairn(x, z);
        Flush("RidgeCairns", 320f);
        // A hand rope over the narrow part.
        var ridge = up[2];
        int side = Outside(ridge);
        Vector3? last = null;
        for (float s = 11f; s < 34f; s += 3.4f)
        {
            var (p, dir) = Along(ridge, s);
            var right = dir.Cross(Vector3.Up) * side;
            var foot = On(p.X + right.X * 1.2f, p.Z + right.Z * 1.2f);
            foot.Y = Max(foot.Y, Land.HeightAt(p.X, p.Z) - .6f);
            Paint.Shaft(foot - Up(.4f), foot + Up(1.05f), .06f, .05f, Old, 6);
            var knot = foot + Up(.96f);
            if (last is { } from) for (int i = 0; i < 5; i++) Paint.Shaft(from.Lerp(knot, i / 5f) - Up(.26f * Sin(i / 5f * Pi)), from.Lerp(knot, (i + 1) / 5f) - Up(.26f * Sin((i + 1) / 5f * Pi)), .026f, .026f, Rope, 5);
            last = knot;
        }
        Flush("RidgeRope", 160f);
    }

    /// <summary>Where the two rivers begin the water stands still in the air.</summary>
    private void Falls()
    {
        Paint.At = Transform3D.Identity;
        FrozenFall(new Vector2[] { new(703, 162), new(702, 168), new(701, 172), new(700.6f, 177), new(700.4f, 183), new(700.2f, 188.6f) }, 4.4f, 1.8f, .6f);
        Freeze("EastFall", 900f);
        FrozenFall(new Vector2[] { new(428, 182), new(427.4f, 188), new(427.4f, 194), new(428.4f, 200), new(430, 205.6f) }, 4.2f, 1.7f, .6f);
        Freeze("WestFall", 900f);
    }
}
