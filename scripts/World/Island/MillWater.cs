using Godot;
using HeroQuest.Audio;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// Section 4, squares H5 to J7: the lake that lies over a village. A dam in the south holds it. The switch of its
/// gate stands far out on a pillar, so it takes an arrow to let the water go; then the road to the mill and its door
/// come out. Until then there is only the ferry. The ground comes from tools/world_mill.py. The village is in
/// MillWater.Village.cs, the mill in MillWater.Mill.cs, the two secrets by the rivers in MillWater.Secrets.cs.
/// </summary>
public partial class MillWater : Section
{
    private static readonly Color Grey = Paint("9a978d"), Pale = Paint("c9c2ab"), Slate = Paint("666c72"), White = Paint("e6dcc0"), Pine = Paint("996439"), Tar = Paint("4b3a2f"), Iron = Paint("40414b"),
        Tile = Paint("a5492f"), Rope = Paint("c4ac7c"), Weed = Paint("4d6a37"), Silt = Paint("5d4c3b"), Ink = Paint("142133"), Indigo = Paint("214457"), Jade = Paint("38998b"), Teal = Paint("257475"), Night = Paint("15161d");
    private static Color Amber => TheSink.Signs[2].SrgbToLinear();
    private const float Full = Land.LakeFull;

    // [texts]
    private const string Altar = "Names are cut into the altar, one below the other. Behind each of them stands the same word: moved.";
    private const string Painting = "The third warden shuts the gates. The people stand on the ferry with their beds and their goats. Nobody weeps. Somebody waves.";
    private const string Grate = "Below the grate the stairs go on, and so does the water. This part of it did not sink with the lake.";
    private const string Plate = "On the plate of the dam: \"Closed on the last day of the harvest. Open it only if you must know.\"";
    private const string Lane = "The Drowned Lane", LaneLine = "They all left on the same day.";
    // [/texts]

    private Land.Basin Basin => Land.Mill;
    private Ferry _ferry;
    private Sluice _sluice;

    protected override void Raise()
    {
        Dam();
        Switch();
        Causeway();
        Village();
        Mill();
        Yard();
        Crossing();
        Shore();
        EchoVault();
        RaisedBridge();
    }

    // ---- tools ----------------------------------------------------------------------------------
    /// <summary>What has stood in the lake is dark and green, with a pale line where the surface was.</summary>
    private Color Wet(Color col, float y) => y > Full + .3f ? col : y > Full - .35f ? (col * .9f).Lerp(Chalk, .3f) : (col * .74f).Lerp(Weed, Paint.Range(.1f, .5f));

    /// <summary>Coursed stone from a to b like Masonry, stained by the lake. open(s, y) tells what is missing, s metres along.</summary>
    private void Wall(Vector3 a, Vector3 b, float height, float thick, Color col, System.Func<float, float, bool> open = null, float course = .62f)
    {
        var run = b - a;
        float length = run.Length(), yaw = Atan2(-run.Z, run.X);
        int rows = Max(1, RoundToInt(height / course)), n = Max(1, RoundToInt(length / 1.15f));
        float high = height / rows, wide = length / n;
        var (below, here) = (new System.Collections.Generic.List<(float From, float To)>(), new System.Collections.Generic.List<(float From, float To)>());
        for (int j = 0; j < rows; j++, (below, here) = (here, below))
        {
            here.Clear();
            for (int i = 0; i <= n; i++)
            {
                float from = Max(0f, j % 2 == 0 ? i * wide : (i - .5f) * wide), to = Min(length, (j % 2 == 0 ? i + 1 : i + .5f) * wide);
                if (to - from < .1f || open != null && open((from + to) / 2f, (j + .5f) * high)) continue;
                // No stone hangs in the air: it lies on another one, at least with one end.
                if (j > 0 && !below.Exists(s => Min(s.To, to) - Max(s.From, from) > .16f)) continue;
                here.Add((from, to));
                var p = a + run / length * ((from + to) / 2f) + Up(j * high);
                Paint.Block(p, new Vector3(to - from + .02f, high + .02f, thick), Wet(col * Paint.Range(.76f, 1.06f), (Paint.At * p).Y + high / 2f), yaw, rough: .02f);
            }
        }
    }

    /// <summary>Strands of weed that hang from a point.</summary>
    private void Strands(Vector3 at, int count, float spread, float length)
    {
        for (int i = 0; i < count; i++)
        {
            var p = at + new Vector3(Paint.Range(-spread, spread), 0, Paint.Range(-spread, spread) * .3f);
            var w = Vector3.Right * Paint.Range(.03f, .08f);
            var end = p - Up(length * Paint.Range(.5f, 1.1f));
            Paint.Quad(p - w, p + w, end + w * .4f, end - w * .4f, Weed * Paint.Range(.7f, 1.3f), .15f);
        }
    }

    /// <summary>An open boat around the origin, its bow towards -Z. half: half its width, deep: height of its sides.</summary>
    private void Boat(float length, float half, float deep, Color a, Color b, Color rim, params float[] benches)
    {
        const int ribs = 14, rows = 4;
        Vector3 P(float t, int side, float h)
        {
            float wide = Pow(Max(0f, Sin(t * Pi)), .55f) * half * (.62f + .38f * h);
            return new Vector3(side * wide, h * deep + .16f * deep * Pow(2f * t - 1f, 4), (t - .5f) * length);
        }
        for (int i = 0; i < ribs; i++)
        {
            float u = i / (float)ribs, v = (i + 1f) / ribs;
            Paint.Quad(P(u, -1, 0), P(v, -1, 0), P(v, 1, 0), P(u, 1, 0), a * .8f);
            foreach (int side in new[] { -1, 1 })
            {
                for (int k = 0; k < rows; k++)
                    Paint.Quad(P(u, side, k / (float)rows), P(v, side, k / (float)rows), P(v, side, (k + 1f) / rows), P(u, side, (k + 1f) / rows), k == rows - 1 ? rim : k % 2 == 0 ? a : b);
                Paint.Beam(P(u, side, 1f), P(v, side, 1f), .12f, .09f, b);
            }
        }
        foreach (float t in benches) Paint.Beam(P(t, -1, .72f), P(t, 1, .72f), .34f, .08f, b);
    }

    // ---- the dam --------------------------------------------------------------------------------
    private void Dam()
    {
        const float half = 15.6f, crest = 12.95f, low = 3.4f, gate = 2.2f, arch = 8.7f;
        Paint.At = Basin.Dam;
        // The core gives the body, the stones on it only the look.
        Paint.Firm = true;
        foreach (int side in new[] { -1, 1 }) Paint.Block(new Vector3(side * (half + gate) / 2f, low, 0), new Vector3(half - gate, crest - low, 3.7f), Slate * .7f, rough: 0f);
        Paint.Block(new Vector3(0, arch, 0), new Vector3(gate * 2f + .1f, Full - .1f - arch, 3.7f), Slate * .6f, rough: 0f);
        Paint.Beam(new Vector3(-gate - .3f, crest - .08f, 0), new Vector3(gate + .3f, crest - .08f, 0), 2.7f, .3f, Pale, Vector3.Back);
        // A step at each end, down to the shore.
        foreach (int side in new[] { -1, 1 })
        {
            var end = Basin.Dam * new Vector3(side * (half + .9f), 0, 0);
            float ground = Land.HeightAt(end.X, end.Z);
            Paint.Block(new Vector3(side * (half + .6f), ground - .8f, 0), new Vector3(1.7f, Max(.9f, (crest + ground) / 2f - ground + .8f), 2.6f), Pale * .9f);
        }
        Paint.Firm = false;
        bool Missing(float s, float y) => Abs(s - half) < gate && (y + low < arch || y + low > Full - .1f);
        foreach (int face in new[] { -1, 1 })
        {
            Wall(new Vector3(-half, low, face * 1.86f), new Vector3(half, low, face * 1.86f), crest - low, .34f, Grey, Missing, .78f);
            // Wedge stones around the mouth of the gate.
            for (int i = 0; i <= 8; i++)
            {
                float a = Pi * i / 8f;
                Vector3 In(float r) => new(Cos(a) * r, arch - 1.1f + Sin(a) * r * .5f, face * 2.06f);
                Paint.Beam(In(gate - .05f), In(gate + .72f), .8f, .22f, Wet(Pale * Paint.Range(.8f, 1f), arch), new Vector3(-Sin(a), Cos(a), 0));
            }
        }
        Paint.Firm = true;
        foreach (float x in new[] { -11.4f, -6.6f, 6.6f, 11.4f })
            for (int k = 0; k < 6; k++)
                Paint.Block(new Vector3(x, low + k * 1.45f, 1.9f), new Vector3(1.5f, 1.47f, 2.9f - k * .46f), Grey * Paint.Range(.7f, .95f), rough: .03f);
        // Coping and a low wall on both edges. It leaves the way free where the towers stand.
        for (float x = -half + .5f; x < half; x += 1.06f)
        {
            if (Abs(x) < gate + .2f) continue;
            Paint.Block(new Vector3(x, crest - .02f, 0), new Vector3(1.03f, .1f, 3.5f), Pale * Paint.Range(.74f, .96f), rough: .012f);
            foreach (int face in new[] { -1, 1 })
                if (Abs(Abs(x) - 3.4f) > 1.2f && Abs(x) < half - 1f) Paint.Block(new Vector3(x, crest + .05f, face * 1.62f), new Vector3(1.02f, Paint.Range(.42f, .62f), .4f), Grey * Paint.Range(.8f, 1.05f), rough: .03f);
        }
        // Two towers on legs carry the wheel. One walks through between the legs.
        foreach (int side in new[] { -1, 1 })
        {
            foreach (int face in new[] { -1, 1 })
            {
                Paint.Block(new Vector3(side * 3.4f, crest, face * 1.6f), new Vector3(1.35f, 4.7f, .95f), Pale * .86f, taper: .08f);
                Paint.Block(new Vector3(side * 3.4f, crest + 4.6f, face * 1.6f), new Vector3(1.6f, .4f, 1.2f), Grey);
            }
            Paint.Beam(new Vector3(side * 3.4f, crest + 5.2f, -2.3f), new Vector3(side * 3.4f, crest + 5.2f, 2.3f), 1.1f, .5f, Tar);
        }
        foreach (int face in new[] { -1, 1 }) Paint.Beam(new Vector3(-4.6f, crest + 5.6f, face * 1.6f), new Vector3(4.6f, crest + 5.6f, face * 1.6f), .42f, .46f, Pine);
        Paint.Firm = false;
        foreach (int side in new[] { -1, 1 })
            foreach (int face in new[] { -1, 1 })
                Paint.Beam(new Vector3(side * 3.1f, crest + 3.5f, face * 1.6f), new Vector3(side * 1.7f, crest + 5.4f, face * 1.6f), .24f, .24f, Tar);
        Paint.Firm = true;
        TileRoof(new Vector3(0, crest + 5.8f, 0), 3.1f, 10.4f, 2.3f, Tile);
        Paint.Firm = false;
        foreach (int face in new[] { -1, 1 })
        {
            Paint.Beam(new Vector3(-2.7f, crest + .95f, face * 1.25f), new Vector3(2.7f, crest + .95f, face * 1.25f), .1f, .1f, Pine);
            foreach (float x in new[] { -2.1f, 0f, 2.1f }) Paint.Shaft(new Vector3(x, crest, face * 1.25f), new Vector3(x, crest + 1f, face * 1.25f), .06f, .05f, Tar, 5);
        }
        // The plate with the date, on the way to the first tower.
        Paint.At = Basin.Dam * new Transform3D(new Basis(Vector3.Up, -Pi / 2f), new Vector3(-4.12f, crest + 1.5f, -1.6f));
        Paint.Block(new Vector3(0, -.36f, 0), new Vector3(.74f, .8f, .08f), Bronze, rough: .004f);
        for (int i = 0; i < 4; i++) Paint.Block(new Vector3(0, .2f - i * .15f, .05f), new Vector3(.5f - i % 2 * .12f, .045f, .02f), Ink, rough: 0f);
        Flush("Dam", 900f);
        Put(new Sight { Name = "DamPlate", Words = Plate }, Basin.Dam * new Transform3D(Basis.Identity, new Vector3(-5f, crest + .1f, -.6f)));

        // The gate: oak in an iron frame, with the sign of its warden.
        Paint.At = Transform3D.Identity;
        for (int i = 0; i < 8; i++) Paint.Block(new Vector3(-2.02f + i * .577f, 0, 0), new Vector3(.56f, 4f, .22f), Wet(Tar * Paint.Range(1f, 1.5f), 6f), rough: .01f);
        foreach (float y in new[] { .1f, 1.75f, 3.5f }) Paint.Block(new Vector3(0, y, 0), new Vector3(4.7f, .36f, .36f), Iron, rough: .004f);
        foreach (int side in new[] { -1, 1 }) Paint.Block(new Vector3(side * 2.2f, 0, 0), new Vector3(.3f, 4f, .4f), Iron, rough: .004f);
        foreach (int face in new[] { -1, 1 })
            for (int i = 0; i < 6; i++)
            {
                var (a, b) = (Radial(i * Tau / 6f), Radial((i + 1) * Tau / 6f));
                Paint.Beam(new Vector3(a.X * .72f, 2.7f + a.Z * .72f, face * .2f), new Vector3(b.X * .72f, 2.7f + b.Z * .72f, face * .2f), .16f, .08f, Amber * .7f, Vector3.Back);
            }
        var slab = Paint.Bake(Material);

        // Over the crest and down, and later through the gate.
        MeshInstance3D Water(string name, float half_, float rush, params (float Y, float Z)[] line)
        {
            var points = System.Array.ConvertAll(line, p => { var at = Basin.Dam * new Vector3(0, p.Y, p.Z); return new Vector4(at.X, at.Y, at.Z, half_); });
            return Put(new MeshInstance3D { Name = name, Mesh = Waters.Ribbon(points, Island.Waters.Paint(2), rush), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, Transform3D.Identity);
        }
        var fall = Water("Spill", 2.1f, .5f, (Full + .04f, -3.2f), (Full + .02f, -1f), (Full, 1.8f), (11.72f, 2.25f), (11.1f, 2.7f), (10.1f, 3.12f), (8.9f, 3.5f), (7.7f, 3.8f), (Basin.Below - .05f, 4.05f));
        var race = Water("Race", 2.15f, .42f, (Basin.Low + .03f, -5f), (Basin.Low + .02f, -2f), (6.92f, 1.9f), (6.78f, 4f), (6.7f, 7f), (Basin.Below + .06f, 11f));
        var pool = Basin.Dam * new Vector3(0, Basin.Below + .5f, 4.6f);
        _sluice = Put(new Sluice
        {
            Name = "Sluice", Island = Island, Slab = slab, Fall = fall, Race = race, Wheel = new Vector3(0, 12.2f, 0),
            Spray = Mist("SpillMist", pool, 2.2f, 26, 4.4f, 200f), Churn = Mist("RaceMist", pool + Basin.Dam.Basis.Z * 4f, 3.4f, 34, 5.5f, 240f),
        }, Basin.Dam * new Transform3D(Basis.Identity, new Vector3(0, 4.9f, -2.32f)));
    }

    // ---- the switch -----------------------------------------------------------------------------
    /// <summary>A pillar without a hold, 57 m from the nearest shore, with a bronze disc in a fork on top.</summary>
    private void Switch()
    {
        var foot = On(Basin.Switch.X, Basin.Switch.Y);
        var pier = _ferryLanding;
        float yaw = Atan2(pier.X - foot.X, pier.Z - foot.Z);
        const float top = 18.9f, eye = 20.75f;
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), foot with { Y = 0 });
        Paint.Firm = true;
        Paint.Shaft(Up(foot.Y - 1f), Up(foot.Y + 1.1f), 2.5f, 2.2f, Wet(Grey, 6f), 8);
        const int parts = 9;
        for (int i = 0; i < parts; i++)
        {
            float y0 = Lerp(foot.Y + 1f, top, i / (float)parts), y1 = Lerp(foot.Y + 1f, top, (i + 1f) / parts), r = Lerp(1.55f, 1.02f, i / (float)parts);
            Paint.Shaft(Up(y0), Up(y1 - .07f), r, r - .05f, Wet((i % 3 == 2 ? Slate : Pale) * Paint.Range(.86f, 1f), (y0 + y1) / 2f), 8);
            Paint.Shaft(Up(y1 - .07f), Up(y1), r - .12f, r - .12f, Slate * .6f, 8);
        }
        Paint.Shaft(Up(top), Up(top + .35f), 1.25f, 1.4f, Grey, 8);
        Paint.Firm = false;
        // The fork. The disc turns on a pin between its prongs.
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 a = new(side * .5f, top + .3f, 0), b = new(side * 1.42f, top + .95f, 0), c = new(side * 1.52f, eye, 0), d = new(side * 1.2f, eye + 1.5f, 0);
            Paint.Shaft(a, b, .24f, .2f, Bronze, 7);
            Paint.Shaft(b, c, .2f, .17f, Bronze, 7);
            Paint.Shaft(c, d, .17f, .03f, Gold, 7);
        }
        Paint.Shaft(new Vector3(0, top + .3f, 0), new Vector3(0, eye - LakeSwitch.Radius, 0), .09f, .09f, Iron, 6);
        for (int i = 0; i < 6; i++) Strands(Radial(i * 1.05f) * 1.5f + Up(Full + .1f), 5, .4f, 1.3f);
        Flush("SwitchPillar", 700f, climbable: false);

        Paint.At = new Transform3D(new Basis(Vector3.Right, Pi / 2f), Vector3.Zero);
        Paint.Shaft(Up(-.1f), Up(.1f), LakeSwitch.Radius, LakeSwitch.Radius, Bronze, 20);
        foreach (int face in new[] { -1, 1 })
        {
            Paint.At = new Transform3D(new Basis(Vector3.Right, face * Pi / 2f), Vector3.Zero);
            Paint.Ring(Up(.105f), 1.08f, .1f, Gold, 28);
            Paint.Ring(Up(.108f), .86f, .3f, Ink, 28);
            Paint.Ring(Up(.112f), .8f, .16f, Amber, 12, .3f);
            Paint.Ring(Up(.112f), .5f, .08f, Gold, 20);
        }
        var disc = Paint.Bake(Material);
        Put(new LakeSwitch { Name = "LakeSwitch", Face = disc, Target = _sluice }, new Transform3D(new Basis(Vector3.Up, yaw), foot with { Y = eye }));
    }

    // ---- the drowned road -----------------------------------------------------------------------
    private void Causeway()
    {
        var road = Basin.Road;
        Paint.At = Transform3D.Identity;
        // Where the old river cuts through, a bridge of stone leads over it.
        bool Gap(Vector3 p) => p.X > 800f && Land.HeightAt(p.X, p.Z) < p.Y - .22f;
        int from = System.Array.FindIndex(road, Gap) - 1, to = System.Array.FindLastIndex(road, Gap) + 1;
        for (int i = 0; i + 1 < road.Length; i++)
        {
            if (i >= from && i < to) continue;
            var way = (road[i + 1] - road[i]).Normalized();
            var side = Vector3.Up.Cross(way).Normalized();
            float yaw = Atan2(-way.Z, way.X);
            for (int j = 0; j < 2; j++)
                for (int k = -1; k <= 1; k++)
                {
                    if (Paint.Range(0, 1) < (road[i].X < 742f ? .3f : .07f)) continue;
                    var p = road[i].Lerp(road[i + 1], (j + .5f) / 2f) + side * (k * 1.18f + Paint.Range(-.05f, .05f));
                    p.Y = Land.HeightAt(p.X, p.Z);
                    Paint.Block(p - Up(.2f), new Vector3(.72f, Paint.Range(.22f, .27f), 1.12f), Wet(Pale * Paint.Range(.7f, .95f), p.Y), yaw, rough: .03f);
                }
        }
        Flush("Causeway", 420f);

        Vector3 a = road[from], b = road[to];
        var along = b - a;
        float length = along.Length();
        var across = Vector3.Up.Cross(along).Normalized();
        Vector3 Deck(float t) => a.Lerp(b, t) + Up(.02f + 1.05f * 4f * t * (1f - t));
        const int parts = 18;
        Paint.Firm = true;
        for (int i = 0; i < parts; i++)
        {
            Vector3 u = Deck(i / (float)parts), v = Deck((i + 1f) / parts);
            Paint.Beam(u - Up(.27f), v - Up(.27f), 3.7f, .56f, Wet(Pale * Paint.Range(.72f, .92f), 8f), across);
            foreach (int side in new[] { -1, 1 })
                if (Paint.Range(0, 1) > .22f) Paint.Beam(u + across * side * 1.7f + Up(.26f), v + across * side * 1.7f + Up(.26f), .36f, .52f, Wet(Grey * Paint.Range(.8f, 1f), 8f), across);
        }
        foreach (float t in new[] { .02f, .34f, .66f, .98f })
        {
            var p = Deck(t);
            float low = Land.HeightAt(p.X, p.Z) - .6f;
            Paint.Block(p with { Y = low }, new Vector3(1.2f, p.Y - .4f - low, 4.3f), Wet(Grey, 7f), Atan2(-along.Z, along.X), taper: .06f);
        }
        Paint.Firm = false;
        for (int i = 2; i < parts - 1; i += 3) foreach (int side in new[] { -1, 1 }) Strands(Deck(i / (float)parts) + across * side * 1.9f, 4, .5f, .9f);
        Flush("OldBridge", 420f);

        // Lamp posts, just tall enough to look out of the lake. They say that there is a road.
        int n = 0;
        for (float at = 21f; at < 128f; at += 13.2f, n++)
        {
            int i = Min(road.Length - 2, (int)(at / 1.5f));
            var p = road[i];
            if (i > from - 2 && i < to + 2) continue;
            var side = Vector3.Up.Cross(road[i + 1] - road[i]).Normalized() * (n % 2 == 0 ? 2.75f : -2.75f);
            LampPost(p + side, n);
        }
        Flush("LampPosts", 520f);
    }

    private void LampPost(Vector3 at, int n)
    {
        at.Y = Land.HeightAt(at.X, at.Z);
        bool broken = n is 2 or 6;
        var lean = new Vector3(Paint.Range(-.022f, .022f), 0, Paint.Range(-.022f, .022f));
        Paint.At = new Transform3D(new Basis(new Quaternion(Vector3.Up, (Vector3.Up + lean).Normalized())), at with { Y = 0 });
        float low = at.Y, top = broken ? 10.6f : 13.1f;
        Paint.Firm = true;
        Paint.Block(Up(low - .4f), new Vector3(1f, .95f, 1f), Wet(Grey, 7f), .3f, .12f);
        const int parts = 5;
        for (int i = 0; i < parts; i++)
        {
            float y0 = Lerp(low + .5f, top, i / (float)parts), y1 = Lerp(low + .5f, top, (i + 1f) / parts);
            Paint.Shaft(Up(y0), Up(y1), .33f - i * .025f, .31f - i * .025f, Wet(Pale * .9f, (y0 + y1) / 2f), 6);
        }
        Paint.Firm = false;
        for (int i = 0; i < 4; i++) Strands(Radial(i * 1.6f) * .34f + Up(Min(top, Full) - .1f), 3, .12f, .9f);
        if (broken) return;
        // A little house for a light that has been out for a long time.
        Paint.Block(Up(top), new Vector3(.86f, .14f, .86f), Pale, rough: .008f);
        for (int i = 0; i < 4; i++) Paint.Block(new Vector3(i % 2 == 0 ? .3f : -.3f, top + .12f, i < 2 ? .3f : -.3f), new Vector3(.13f, .62f, .13f), Pale * .9f, rough: .006f);
        Paint.Block(Up(top + .14f), new Vector3(.4f, .4f, .4f), Night, taper: .2f, rough: 0f);
        Paint.Block(Up(top + .72f), new Vector3(1f, .1f, 1f), Pale, rough: .006f);
        Paint.Block(Up(top + .82f), new Vector3(.86f, .5f, .86f), Slate, taper: .85f, rough: .006f);
    }

    // ---- the ferry ------------------------------------------------------------------------------
    /// <summary>The end of the pier at the ferry house, see Camps.</summary>
    private readonly Vector3 _ferryLanding = new(744f, 12.5f, 597f);

    private void Crossing()
    {
        var (from, to) = (Basin.Ferry[0], Basin.Ferry[1]);
        // The raft: two beams that float, planks across, a rail and the windlass on the side of the rope.
        Paint.At = Transform3D.Identity;
        foreach (int side in new[] { -1, 1 })
        {
            Paint.Beam(new Vector3(side * 1.45f, -.05f, -3.1f), new Vector3(side * 1.45f, -.05f, 3.1f), .78f, .56f, Tar);
            foreach (int end in new[] { -1, 1 }) Paint.Beam(new Vector3(side * 1.45f, .02f, end * 3.05f), new Vector3(side * 1.45f, .3f, end * 3.5f), .7f, .4f, Tar * 1.2f);
        }
        for (int i = 0; i < 15; i++) Paint.Block(new Vector3(0, .28f, -2.72f + i * .389f), new Vector3(4.02f, .14f, .372f), Pine * Paint.Range(.7f, 1.05f), rough: .012f);
        for (int i = 0; i < 5; i++) Paint.Shaft(new Vector3(-1.9f, .3f, -2.7f + i * 1.35f), new Vector3(-1.9f, 1.42f, -2.7f + i * 1.35f), .075f, .065f, Wood, 6);
        foreach (float y in new[] { .85f, 1.36f }) Paint.Beam(new Vector3(-1.9f, y, -2.8f), new Vector3(-1.9f, y, 2.8f), .1f, .09f, Pine);
        foreach (int end in new[] { -1, 1 })
        {
            Paint.Shaft(new Vector3(-1.72f, .3f, end * 2.6f), new Vector3(-1.72f, 1.6f, end * 2.6f), .13f, .11f, Wood, 7);
            Paint.Shaft(new Vector3(1.86f, .3f, end * 2.7f), new Vector3(1.86f, 1.25f, end * 2.7f), .1f, .085f, Wood, 6);
            Paint.Shaft(new Vector3(1.86f, 1.2f, end * 2.7f), new Vector3(1.86f, 1.36f, end * 2.7f), .12f, .1f, Gold, 6);
            Paint.Block(new Vector3(-1.42f, .42f, end * .42f), new Vector3(.5f, 1f, .12f), Pine, taper: .2f, rough: .006f);
        }
        for (int i = -1; i <= 1; i++) Paint.Block(new Vector3(2.22f, .34f, i * .56f), new Vector3(.68f, .1f, .53f), Pine * Paint.Range(.85f, 1.1f), rough: .008f);
        Paint.Block(new Vector3(.9f, .42f, 1.95f), new Vector3(.7f, .55f, .6f), Pine * .8f, .2f);
        Paint.Shaft(new Vector3(1.0f, .42f, -2.1f), new Vector3(1.0f, .5f, -2.1f), .42f, .4f, Rope, 12);
        Paint.Shaft(new Vector3(1.0f, .5f, -2.1f), new Vector3(1.0f, .58f, -2.1f), .34f, .31f, Rope * .85f, 12);
        var hull = Paint.Bake(Material);
        // The drum, with a crank at each end.
        Paint.Shaft(new Vector3(0, 0, -.36f), new Vector3(0, 0, .36f), .2f, .2f, Rope, 10);
        foreach (int end in new[] { -1, 1 })
        {
            Paint.Shaft(new Vector3(0, 0, end * .3f), new Vector3(0, 0, end * .62f), .06f, .06f, Iron, 6);
            Paint.Beam(new Vector3(0, 0, end * .6f), new Vector3(0, end * .34f, end * .6f), .07f, .07f, Iron);
            Paint.Shaft(new Vector3(0, end * .32f, end * .6f), new Vector3(0, end * .32f, end * .86f), .045f, .045f, Pine, 6);
        }
        var crank = Paint.Bake(Material);
        _ferry = Put(new Ferry { Name = "Ferry", From = from, To = to, Hull = hull, Crank = crank }, Transform3D.Identity);

        // The stakes that hold the rope, and a short pier at the mill.
        var course = Basis.LookingAt(to - from, Vector3.Up);
        Paint.Firm = true;
        foreach (var (at, end) in new[] { (from, 1), (to, -1) })
        {
            var p = at + course * new Vector3(-1.72f, 0, end * 7.5f);
            float ground = Land.HeightAt(p.X, p.Z);
            Paint.At = new Transform3D(course, p with { Y = 0 });
            Paint.Shaft(Up(ground - .6f), Up(Full + 1.65f), .2f, .16f, Tar, 7);
            Paint.Shaft(Up(Full + 1.2f), Up(Full + 1.42f), .25f, .25f, Rope, 8);
        }
        Paint.At = Transform3D.Identity;
        for (float z = 577.4f; z > 569.7f; z -= .5f)
        {
            var p = new Vector3(880.2f, Full + .44f, z);
            var w = Vector3.Right * Paint.Range(1.2f, 1.32f);
            Paint.Beam(p - w, p + w, .49f, .13f, Pine * Paint.Range(.7f, 1.05f));
        }
        foreach (float z in new[] { 577f, 573.4f, 569.9f })
            foreach (int side in new[] { -1, 1 })
            {
                float x = 880.2f + side * 1.2f;
                Paint.Shaft(new Vector3(x, Land.HeightAt(x, z) - .5f, z), new Vector3(x, Full + 1.05f, z), .14f, .12f, Wood, 7);
                Paint.Shaft(new Vector3(x, Full + .98f, z), new Vector3(x, Full + 1.1f, z), .16f, .15f, Chalk, 7);
            }
        Paint.Firm = false;
        void BellPost(Vector3 at, float turn, bool mill)
        {
            var frame = new Transform3D(new Basis(Vector3.Up, turn), at);
            Paint.At = frame * new Transform3D(Basis.Identity, new Vector3(-.5f, 0, 0));
            Paint.Firm = true;
            Paint.Shaft(Up(-.5f), Up(2.5f), .11f, .09f, Wood, 7);
            Paint.Firm = false;
            Paint.Beam(new Vector3(-.12f, 2.32f, 0), new Vector3(.72f, 2.32f, 0), .11f, .12f, Pine);
            Paint.Beam(new Vector3(0, 1.8f, 0), new Vector3(.42f, 2.28f, 0), .08f, .09f, Pine);
            Put(new FerryBell { Name = mill ? "FerryBellMill" : "FerryBellHouse", Ferry = _ferry, Mill = mill }, frame * new Transform3D(Basis.Identity, Up(.2f)));
        }
        BellPost(new Vector3(743.3f, 12.55f, 600.6f), 0f, false);
        BellPost(On(879.2f, 578.6f), 0f, true);
        Flush("FerryLandings", 420f);
    }

    // ---- the shores -----------------------------------------------------------------------------
    private void Shore()
    {
        // Water lilies ride on the lake, and lie on the mud when it has gone.
        var petals = Paint("f3e9ef");
        foreach (var (x, z, seed) in new[] { (762f, 549f, 1), (758f, 612f, 2), (806f, 535f, 3), (812f, 634f, 4), (926f, 566f, 5), (930f, 640f, 6), (962f, 585f, 7), (948f, 630f, 8), (838f, 652f, 9), (786f, 640f, 10), (912f, 540f, 11), (752f, 566f, 12) })
        {
            var lilies = new Painter(seed * 77);
            for (int i = 0; i < 11; i++)
            {
                var p = Radial(i * 2.4f) * (.35f + .72f * Sqrt(i)) + Up(.025f + .004f * (i % 3));
                float r = lilies.Range(.3f, .56f), cut = lilies.Range(0, Tau);
                var leaf = Paint(i % 3 == 0 ? "5e8f3f" : i % 3 == 1 ? "7aa548" : "4b7c3f") * lilies.Range(.85f, 1.1f);
                for (int k = 0; k < 9; k++) lilies.Tri(p, p + Radial(cut + k * .62f) * r, p + Radial(cut + (k + 1) * .62f) * r, leaf);
                if (i % 4 != 1) continue;
                for (int k = 0; k < 8; k++)
                {
                    var d = Radial(k * Tau / 8f);
                    var w = d.Cross(Vector3.Up) * .06f;
                    lilies.Tri(p + d * .04f - w + Up(.03f), p + d * .04f + w + Up(.03f), p + d * .2f + Up(.16f), petals);
                }
                lilies.Shaft(p + Up(.02f), p + Up(.1f), .05f, .04f, Gold, 6);
            }
            var bed = Put(new MeshInstance3D { Name = $"Lilies{seed}", Mesh = lilies.Bake(Material), VisibilityRangeEnd = 170f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, new Transform3D(Basis.Identity, new Vector3(x, Full, z)));
            Island.Waters.Float(bed, 0f);
        }

        // Where the road goes into the water: a marker stone, a boat that nobody turned over again, and a pole for the level.
        Paint.At = Stand(726.6f, 577.2f, 100f);
        Paint.Firm = true;
        Paint.Menhir(Vector3.Zero, new Vector3(1.1f, 2.3f, .6f), 0, Pale, .04f, .4f);
        Paint.Firm = false;
        Paint.Block(new Vector3(0, .9f, .3f), new Vector3(.62f, .7f, .07f), Slate, rough: .006f);
        Paint.At *= new Transform3D(new Basis(Vector3.Right, Pi / 2f), new Vector3(0, 1.26f, .35f));
        Paint.Ring(Up(.01f), .26f, .06f, Amber, 14);
        for (int i = 0; i < 6; i++) Paint.Beam(Radial(i * Tau / 6f) * .06f + Up(.01f), Radial(i * Tau / 6f) * .22f + Up(.01f), .04f, .01f, Amber);
        Paint.At = Stand(721.5f, 594.5f, 62f, 1.02f) * new Transform3D(new Basis(Vector3.Back, Pi + .16f), Vector3.Zero);
        Paint.Firm = true;
        Boat(5.6f, 1.05f, .95f, Pine * .8f, Wood, Teal, .3f, .55f, .8f);
        Paint.At = Transform3D.Identity;
        var pole = On(734f, 590f);
        Paint.Shaft(pole - Up(.5f), pole + Up(4.2f), .1f, .08f, Wood, 6);
        Paint.Firm = false;
        for (int i = 0; i < 9; i++) Paint.Shaft(pole + Up(.5f + i * .4f), pole + Up(.7f + i * .4f), .115f, .115f, i % 2 == 0 ? Chalk : Tile, 6);
        Flush("RoadEnd", 240f);

        // Nets to dry and a stage for fishing on the northern shore.
        Stage(806f, 511.5f, 0f);
        Stage(951f, 676f, 160f);
        Flush("Stages", 300f);
        foreach (var (x, z) in new[] { (806.6f, 509.3f), (952.4f, 678.6f) }) Island.Larder.Add("fish", On(x, z), 2f);
    }

    /// <summary>A few planks on stilts out into the lake, with a rod and a net beside it. It looks along yaw.</summary>
    private void Stage(float x, float z, float yaw)
    {
        // Towards the lake is +Z here.
        var at = Stand(x, z, yaw);
        at.Origin.Y = Max(at.Origin.Y, Full + .35f);
        Paint.At = at;
        float Ground(Vector3 p) { var q = at * p; return Land.HeightAt(q.X, q.Z) - at.Origin.Y; }
        Paint.Firm = true;
        for (int i = 0; i < 17; i++) Paint.Beam(new Vector3(-.95f, .05f, i * .46f - .6f), new Vector3(.95f, .05f, i * .46f - .6f), .44f, .11f, Pine * Paint.Range(.68f, 1f));
        foreach (float d in new[] { .4f, 3.6f, 6.6f })
            foreach (int side in new[] { -1, 1 })
            {
                var p = new Vector3(side * .86f, 0, d);
                Paint.Shaft(p + Up(Ground(p) - .4f), p + Up(d > 6f ? 1f : .2f), .1f, .09f, Wood, 6);
            }
        Paint.Block(new Vector3(-.5f, .1f, 5.4f), new Vector3(.55f, .5f, .5f), Pine * .85f, .3f);
        Paint.Firm = false;
        Paint.Shaft(new Vector3(.8f, .7f, 6.5f), new Vector3(.5f, 2.6f, 9.4f), .03f, .012f, Rope, 5);
        Paint.Shaft(new Vector3(.5f, 2.6f, 9.4f), new Vector3(.48f, -.3f, 9.5f), .006f, .006f, Chalk, 3);
        // The net hangs between two poles on the bank.
        Vector3 a = new(3f, 0, -1.6f), b = new(6.4f, 0, -1f);
        foreach (var p in new[] { a, b }) Paint.Shaft(p + Up(Ground(p) - .4f), p + Up(Ground(p) + 2.3f), .08f, .065f, Wood, 6);
        Vector3 Knot(int i, int j)
        {
            float t = i / 9f;
            var p = a.Lerp(b, t);
            return p + Up(Ground(p) + 2.15f - j * .36f - .5f * Sin(t * Pi) * (1f + j * .12f)) + Vector3.Back * .06f * Sin(i * 1.7f + j);
        }
        for (int i = 0; i < 9; i++)
            for (int j = 0; j < 4; j++)
            {
                Paint.Shaft(Knot(i, j), Knot(i + 1, j + 1), .013f, .013f, Rope, 3);
                Paint.Shaft(Knot(i + 1, j), Knot(i, j + 1), .013f, .013f, Rope, 3);
            }
        for (int i = 0; i <= 9; i += 2) Paint.Shaft(Knot(i, 0) - Up(.06f), Knot(i, 0) + Up(.08f), .07f, .07f, Tile, 6);
    }
}
