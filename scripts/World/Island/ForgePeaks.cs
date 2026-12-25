using Godot;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// Section 6, squares D1 to H3: snow over cold chimneys. A road with bends leads up to the walled-up tunnel of the
/// forge, and behind the bricks somebody has a fire. From their hut the miners had their own way up the south face: a
/// row of ledges, and a hollow handrail that carried heat down to the camp. At its end begins the ropeway, which only
/// runs again once somebody has loosened its brake up there. The ground comes from tools/world_peaks.py. The forge is
/// in ForgePeaks.Forge.cs, what lies above in ForgePeaks.Heights.cs, the three secrets in ForgePeaks.Secrets.cs.
/// </summary>
public partial class ForgePeaks : Section
{
    /// <summary>The dungeon behind the wall, see ForgeInTheSnow.</summary>
    public const string Story = Forge.ForgeInTheSnow.Story;
    /// <summary>The forge burns again: the ice on the high pass is gone.</summary>
    public static bool Thawed => Core.GameState.Done.Contains(Story);

    private static readonly Color Basalt = Paint("625d6b"), Slate = Paint("47424f"), Pale = Paint("b3abae"), Brick = Paint("96594a"), Soot = Paint("352e33"), Copper = Paint("c9773f"), Verdigris = Paint("5f9a86"), Iron = Paint("45444d"),
        Pine = Paint("8d6443"), Old = Paint("5d4a3b"), Rope = Paint("c4ac7c"), Snow = Paint("eef3fa"), Icy = Paint("a9d6e6"), Ink = Paint("142133"), Night = Paint("17151c"), Red = Paint("b0402f"), Ember = Paint("ffb45e");
    private static Color Violet => TheSink.Signs[4].SrgbToLinear();

    // [texts]
    private const string Broom = "A broom, and a heap of snow on either side. The bristles are still wet.";
    private const string Bricks = "The joints are warm. This door was walled up from the inside, and whoever did it has a fire in there.";
    private const string Cups = "Two cups on a plank. One of them is full, and it still steams.";
    private const string IronDoor = "The iron is warm, and the door stands ajar. Whoever swept the steps has not locked it.";
    private const string Tied = "A cord with the sign of a sword is wound around the grille. It leads up through the rock, towards the wood. Somebody there has not let go yet.";
    private const string Painting = "The fifth warden pours light into the earth, and it takes the shape of a spear. The spear points down. Under its tip, something holds still.";
    private const string LowerStation = "The cable goes up into the snow, further than one can see. The car hangs at the other end, and something holds it there.";
    private const string Mitten = "A child's mitten, frozen to the wrong side of the pipe. It has three seams. The other one is not here.";
    private const string Pipe = "The handrail is hollow. It once carried heat down to the hut. Now it ticks, very seldom, as if it were counting.";
    private const string PipeNow = "The handrail is warm. Somebody has hung a pair of wet mittens over it, a big one and a middle one.";
    private const string Hole = "A hole in the ice, freshly cut, and a stool beside it. Whoever sat here has put the first fish back.";
    private const string Pass = "The high pass, buried in ice from the brink down to the forge. Nothing holds on it. In the depth of it one can make out steps.";
    private const string PassNow = "Steps, and between them wet rock. Of the ice nothing is left but the sound of dripping.";
    private const string Hatch = "An iron hatch, thick with soot. On this side it has no handle. High above, the wind hums over the mouth of the chimney.";
    private const string Marks = "Three drops in one line, scratched into the rock, and below them the soles of two boots. They point north.";
    private const string Bench = "Three names are cut into the beam, a big one, a middle one and a small one. Under the small one lies a helmet full of candle ends.";
    private const string Seat = "From here one sees all of it: the wood, the lake, the cliffs, and in the middle the hole, and the five who stand around it.";
    // [/texts]

    private Land.Massif Peaks => Land.Peaks;

    protected override void Raise()
    {
        Cover("Forge", 3.4f);
        Cover("Gallery", 3.4f);
        Road();
        Front();
        Tunnel();
        MinersWay();
        Shelter();
        Terrace();
        Ropeway();
        HighPass();
        FrozenLake();
        Summit();
        Falls();
        GreatChimney();
        Icicles();
        Gallery();
        AddChild(new Snowfall { Name = "Snowfall", Land = Land });
    }

    // ---- tools ----------------------------------------------------------------------------------
    private static ShaderMaterial _ice, _pond;
    private static ShaderMaterial Ice => _ice ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/ice.gdshader") };
    private static ShaderMaterial Pond
    {
        get
        {
            if (_pond != null) return _pond;
            _pond = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/ice.gdshader") };
            _pond.SetShaderParameter("falls", 0f);
            return _pond;
        }
    }

    /// <summary>Bakes what has been painted since the last call as ice. Nothing holds on it.</summary>
    private MeshInstance3D Freeze(string name, float sight, ShaderMaterial paint = null)
    {
        Paint.At = Transform3D.Identity;
        Paint.Firm = false;
        if (Paint.TakeBody() is { } shape)
        {
            var body = new StaticBody3D { Name = name + "Body", CollisionLayer = Combat.Layers.World, CollisionMask = 0 };
            body.AddChild(new CollisionShape3D { Shape = shape });
            body.AddToGroup("noclimb");
            AddChild(body);
        }
        var mesh = new MeshInstance3D { Name = name, Mesh = Paint.Bake(paint ?? Ice), VisibilityRangeEnd = sight };
        AddChild(mesh);
        return mesh;
    }

    /// <summary>The place so many metres along a line, and its direction. Only x and z count.</summary>
    private static (Vector3 At, Vector3 Way) Along(Vector3[] line, float metres)
    {
        for (int i = 0; i + 1 < line.Length; i++)
        {
            var step = (line[i + 1] - line[i]) with { Y = 0 };
            float d = step.Length();
            if (metres > d && i + 2 < line.Length) { metres -= d; continue; }
            return (line[i].Lerp(line[i + 1], Clamp(metres / d, 0f, 1f)), step / d);
        }
        return default;
    }

    private static float Length(Vector3[] line)
    {
        float sum = 0f;
        for (int i = 0; i + 1 < line.Length; i++) sum += ((line[i + 1] - line[i]) with { Y = 0 }).Length();
        return sum;
    }

    /// <summary>To the side of a way on which the ground falls away: 1 is to the right of whoever walks it, -1 to the left.</summary>
    private int Outside(Vector3[] line)
    {
        float sum = 0f, length = Length(line);
        for (float s = .5f; s < length; s += 1.5f)
        {
            var (p, way) = Along(line, s);
            var right = way.Cross(Vector3.Up);
            sum += Land.HeightAt(p.X - right.X * 3f, p.Z - right.Z * 3f) - Land.HeightAt(p.X + right.X * 3f, p.Z + right.Z * 3f);
        }
        return sum >= 0f ? 1 : -1;
    }

    /// <summary>The hollow handrail of the miners, on the side where one could fall. Both ends stay open: there one climbs.</summary>
    private void Rail(Vector3[] line, float off = 1.3f, float open = 1.5f, int gap = -1)
    {
        float length = Length(line);
        if (length < open * 2f + 1f) return;
        int side = Outside(line), n = Max(1, RoundToInt((length - open * 2f) / 2.1f));
        var top = new Vector3[n + 1];
        for (int i = 0; i <= n; i++)
        {
            var (p, way) = Along(line, Lerp(open, length - open, i / (float)n));
            var right = way.Cross(Vector3.Up) * side;
            var foot = On(p.X + right.X * off, p.Z + right.Z * off);
            foot.Y = Max(foot.Y, Land.HeightAt(p.X, p.Z) - .7f);
            top[i] = foot + Up(.98f);
            Paint.Shaft(foot - Up(.5f), top[i], .055f, .045f, Iron, 6);
            Paint.Shaft(top[i] - Up(.09f), top[i] + Up(.09f), .1f, .1f, Iron * .85f, 8);
        }
        for (int i = 0; i < n; i++)
        {
            if (i == gap)
            {
                // Here it has burst. Both stumps hang down.
                Paint.Shaft(top[i], top[i].Lerp(top[i + 1], .24f) - Up(.2f), .068f, .07f, Copper * .9f, 7);
                Paint.Shaft(top[i + 1], top[i + 1].Lerp(top[i], .2f) - Up(.3f), .068f, .075f, Copper * .8f, 7);
                continue;
            }
            Paint.Shaft(top[i], top[i + 1], .068f, .068f, Copper.Lerp(Verdigris, Paint.Range(0f, .5f)), 7);
            if (Paint.Range(0, 1) < .6f) Drops(top[i].Lerp(top[i + 1], .2f) - Up(.05f), top[i].Lerp(top[i + 1], .8f) - Up(.05f), 5, .34f);
        }
    }

    /// <summary>Icicles below an edge.</summary>
    private void Drops(Vector3 a, Vector3 b, int count, float longest)
    {
        for (int i = 0; i < count; i++)
        {
            var p = a.Lerp(b, (i + Paint.Range(.1f, .9f)) / count);
            float d = longest * Paint.Range(.35f, 1f);
            Paint.Shaft(p, p - Up(d), .035f + d * .06f, 0f, Icy * Paint.Range(.9f, 1.1f), 5);
        }
    }

    /// <summary>Where one climbs from one ledge to the next: iron stirrups in the rock, and beside them the pipe.</summary>
    private void Climb(Vector3 from, Vector3 to)
    {
        const int fine = 90;
        var rock = new Vector3[fine + 1];
        for (int i = 0; i <= fine; i++) { var p = from.Lerp(to, i / (float)fine); rock[i] = On(p.X, p.Z); }
        var into = ((to - from) with { Y = 0 }).Normalized();
        var side = into.Cross(Vector3.Up);
        float low = Land.HeightAt(from.X, from.Z), high = Land.HeightAt(to.X, to.Z);
        // The ledge may rise a little before the wall begins: the last place that lies lower counts.
        Vector3 At(float y) => rock[Min(fine, System.Array.FindLastIndex(rock, r => r.Y < y) + 1)] with { Y = y };
        for (float y = low + .9f; y < high - .3f; y += .95f)
        {
            if (Paint.Range(0, 1) < .16f) continue;
            var p = At(y);
            float tilt = Paint.Range(-.06f, .06f);
            foreach (int s in new[] { -1, 1 }) Paint.Shaft(p + side * s * .24f + into * .25f, p + side * s * .24f - into * .17f + Up(tilt * s), .026f, .026f, Iron, 5);
            Paint.Shaft(p - side * .27f - into * .17f - Up(tilt), p + side * .27f - into * .17f + Up(tilt), .03f, .03f, Iron * 1.2f, 6);
        }
        var last = At(low + .8f) - into * .1f + side * .85f - Up(.5f);
        for (float y = low + 2.2f; y < high + .9f; y += 1.8f)
        {
            var next = At(Min(y, high)) - into * .1f + side * .85f + Up(y > high ? .7f : 0f);
            Paint.Shaft(last, next, .068f, .068f, Copper.Lerp(Verdigris, Paint.Range(0f, .5f)), 7);
            Paint.Shaft(next - Up(.07f), next + Up(.07f), .1f, .1f, Iron * .85f, 7);
            last = next;
        }
    }

    /// <summary>
    /// A frozen fall over the ground along a line, from top to bottom. It fills up steps, stands out from the rock in the
    /// middle and disappears in it on both sides.
    /// </summary>
    private void FrozenFall(Vector2[] line, float half, float thick, float bridge = 1.8f)
    {
        var fine = new System.Collections.Generic.List<Vector2>();
        for (int i = 0; i + 1 < line.Length; i++)
        {
            int n = Max(1, RoundToInt(line[i].DistanceTo(line[i + 1]) / .2f));
            for (int k = 0; k < n; k++) fine.Add(line[i].Lerp(line[i + 1], k / (float)n));
        }
        fine.Add(line[^1]);
        // Over the edge of every step it hangs a little further out.
        int reach = RoundToInt(bridge / .2f);
        var ground = fine.ConvertAll(p => Land.HeightAt(p.X, p.Y));
        var level = new float[fine.Count];
        for (int i = 0; i < fine.Count; i++)
        {
            level[i] = ground[i];
            for (int k = Max(0, i - reach); k <= i; k++) level[i] = Max(level[i], Lerp(ground[k], ground[i], Pow((i - k) / (reach + 1f), 1.6f)));
        }
        // Rows at even distances over the ice, not over the map: it is steep.
        var rows = new System.Collections.Generic.List<(Vector3 At, Vector3 Side, Vector3 Out)>();
        float left = 0f;
        for (int i = 0; i + 1 < fine.Count; i++)
        {
            var (a, b) = (new Vector3(fine[i].X, level[i], fine[i].Y), new Vector3(fine[i + 1].X, level[i + 1], fine[i + 1].Y));
            float d = a.DistanceTo(b);
            var down = (b - a) / d;
            var side = down.Cross(Vector3.Up).Normalized();
            for (; left < d; left += .85f) rows.Add((a + down * left, side, side.Cross(down).Normalized()));
            left -= d;
        }
        const int across = 9;
        var grid = new Vector3[rows.Count, across + 1];
        for (int i = 0; i < rows.Count; i++)
            for (int j = 0; j <= across; j++)
            {
                float w = (j / (float)across * 2f - 1f) * (1f + .12f * Sin(i * .7f)), deep = Sqrt(Max(0f, 1f - w * w * .92f));
                var (at, side, face) = rows[i];
                // Folds that run down, and a rounded lip at the top.
                float fold = .16f * Sin(j * 2.3f + .12f * i) + .1f * Sin(j * 4.1f + i * .31f);
                float lip = Min(1f, .35f + i * .2f) * Min(1f, .4f + (rows.Count - 1 - i) * .25f);
                var p = at + side * w * half + face * (thick * deep * lip * (1f + fold) - .35f * Abs(w)) + new Vector3(Paint.Range(-.05f, .05f), 0, Paint.Range(-.05f, .05f));
                float floor = Land.HeightAt(p.X, p.Z);
                if (Abs(w) < .9f && p.Y < floor + .1f) p.Y = floor + .1f;
                // The last row goes into the ground.
                if (i == rows.Count - 1) p.Y = floor - .15f;
                grid[i, j] = p;
            }
        bool firm = Paint.Firm;
        Paint.Firm = true;
        for (int i = 0; i + 1 < rows.Count; i++)
            for (int j = 0; j < across; j++)
            {
                var inside = rows[i].At - rows[i].Out * 4f;
                var tint = Colors.White * Paint.Range(.9f, 1.06f);
                Paint.Face(grid[i, j], grid[i, j + 1], grid[i + 1, j + 1], inside, tint);
                Paint.Face(grid[i, j], grid[i + 1, j + 1], grid[i + 1, j], inside, tint);
            }
        Paint.Firm = firm;
    }

    /// <summary>
    /// A chimney of bricks, wide below and narrow above. gap(angle, height) leaves bricks out. Whoever gets in from above
    /// falls down on the inside, if there is a way out below. blind: the gap is black with soot, and nobody gets through.
    /// </summary>
    private void Chimney(Vector3 foot, float r0, float r1, float high, float wall, int around, System.Func<float, float, bool> gap = null, float course = .95f, float broken = 0f, bool blind = false)
    {
        float Wide(float y) => Lerp(r0, r1, Pow(Clamp(y / high, 0f, 1f), .8f));
        int rows = RoundToInt(high / course);
        float tall = high / rows;
        for (int j = 0; j < rows; j++)
        {
            float y = j * tall, r = Wide(y + tall / 2f) + (j >= rows - 3 ? .13f * (j - rows + 4) : 0f), t = y / high;
            for (int i = 0; i < around; i++)
            {
                float a = (i + (j % 2) * .5f) * Tau / around;
                if (gap?.Invoke(a, y + tall / 2f) == true) continue;
                // A ruin ends in a jagged edge.
                if (broken > 0f && y > high - broken * (1f + Sin(a * 2f + 1f) * .9f)) continue;
                var tint = Brick.Lerp(Soot, Clamp(t * t * .9f + (Paint.Range(0, 1) < .12f ? .3f : 0f), 0f, .9f)) * Paint.Range(.78f, 1.08f);
                Paint.Block(foot + Radial(a) * (r - wall / 2f) + Up(y), new Vector3(wall, tall + .02f, Tau * r / around * 1.05f), tint, -a, rough: .025f);
                // Snow lies on the side the weather comes from.
                if (j % 5 == 4 && Cos(a - 3.9f) > .45f) Paint.Block(foot + Radial(a) * (r + .02f) + Up(y + tall - .06f), new Vector3(.2f, .15f, Tau * r / around), Snow, -a, .3f, .02f);
            }
        }
        for (float y = 4.2f; y < high - 3f; y += 5.6f)
            for (int i = 0; i < around; i++)
            {
                float a = i * Tau / around, b = (i + 1) * Tau / around, r = Wide(y) + .05f;
                Paint.Beam(foot + Radial(a) * r + Up(y), foot + Radial(b) * r + Up(y), .1f, .24f, Iron * .9f, Radial((a + b) / 2f));
            }
        // How high the bricks still stand on one side. A ruin's rim goes up and down in steps.
        float Rim(float q) => broken > 0f ? Min(high, (Mathf.Floor((high - broken * (1f + Sin(q * 2f + 1f) * .9f)) / tall) + 1f) * tall) : high;
        // Without a door below, nobody would get out again: soot and fallen bricks have closed it a little under its rim.
        if (gap == null || blind)
        {
            float low = high;
            for (int i = 0; i < around; i++) low = Min(low, Rim((i + .5f) * Tau / around));
            low -= .55f;
            for (int i = 0; i < around; i++)
            {
                float a = i * Tau / around, b = (i + 1) * Tau / around, r = Wide(low) - wall * .5f;
                Vector3 middle = foot + Up(low + .12f), p = foot + Up(low) + Radial(a) * r, q = foot + Up(low) + Radial(b) * r;
                Paint.Face(middle, p, q, middle - Up(1f), Soot * (.62f + .1f * (i % 3)));
                Paint.Barrier(middle, p, q);
            }
        }
        // Smooth walls for whoever slides along them.
        for (int i = 0; i < around; i++)
        {
            float a = i * Tau / around, b = (i + 1) * Tau / around, top = Rim((a + b) / 2f);
            for (int k = 0; k < 5; k++)
            {
                float y0 = k == 0 ? -1.4f : k == 1 ? 2.4f : 2.4f + (top - 2.4f) * (k - 1) / 4f, y1 = k == 0 ? 2.4f : 2.4f + (top - 2.4f) * k / 4f;
                if (k == 0 && gap?.Invoke((a + b) / 2f, 1.2f) == true) continue;
                foreach (float inner in new[] { 0f, wall })
                {
                    Vector3 P(float q, float y) => foot + Radial(q) * (Wide(y) - inner) + Up(y);
                    Paint.Barrier(P(a, y0), P(b, y0), P(b, y1));
                    Paint.Barrier(P(a, y0), P(b, y1), P(a, y1));
                }
            }
            // Only a whole chimney has a rim that stands out.
            float over = broken > 0f ? 0f : .3f;
            Vector3 T(float q, float off) => foot + Radial(q) * (Wide(top) + off) + Up(top);
            Paint.Barrier(T(a, over), T(b, over), T(b, -wall));
            Paint.Barrier(T(a, over), T(b, -wall), T(a, -wall));
        }
    }

    /// <summary>A tub on four wheels, as it stood on its rails.</summary>
    private void Cart(Transform3D at, Color load, bool full = true)
    {
        Paint.At = at;
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Block(new Vector3(s * .5f, .42f, 0), new Vector3(.1f, .62f, 1.5f), Pine * Paint.Range(.8f, 1f), rough: .01f);
            Paint.Block(new Vector3(0, .42f, s * .72f), new Vector3(1.06f, .62f, .1f), Pine * Paint.Range(.8f, 1f), rough: .01f);
        }
        Paint.Block(new Vector3(0, .34f, 0), new Vector3(1.04f, .1f, 1.5f), Old, rough: .01f);
        Paint.Firm = false;
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Block(new Vector3(s * .5f, .58f, .8f), new Vector3(.14f, .1f, .05f), Iron, rough: 0f);
            Paint.Block(new Vector3(0, .92f, s * .74f), new Vector3(1.16f, .08f, .14f), Iron, rough: 0f);
            foreach (int e in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .5f, .2f, e * .46f), new Vector3(s * .6f, .2f, e * .46f), .21f, .21f, Iron * .9f, 12);
        }
        if (!full) return;
        for (int i = 0; i < 9; i++) Paint.Boulder(new Vector3(Paint.Range(-.3f, .3f), .95f + Paint.Range(0f, .14f), Paint.Range(-.5f, .5f)), Paint.Range(.16f, .26f), load * Paint.Range(.8f, 1.1f), .8f, 0f, 2, 6, true);
    }

    /// <summary>Two rails on sleepers between two places on the ground.</summary>
    private void Track(Vector3 from, Vector3 to, float lost = 0f)
    {
        var way = ((to - from) with { Y = 0 }).Normalized();
        var side = way.Cross(Vector3.Up);
        float length = ((to - from) with { Y = 0 }).Length();
        int n = Max(1, RoundToInt(length / .8f));
        Vector3 Rail(float s, float w) { var p = from + way * s + side * w; return new Vector3(p.X, Max(Land.HeightAt(p.X, p.Z), Min(from.Y, to.Y) - .2f) + .12f, p.Z); }
        for (int i = 0; i <= n; i++)
        {
            float s = length * i / n;
            if (Paint.Range(0, 1) < lost) continue;
            Paint.Beam(Rail(s, -.72f) - Up(.08f), Rail(s, .72f) - Up(.08f), .22f, .12f, Old * Paint.Range(.8f, 1.1f));
            if (i == n || Paint.Range(0, 1) < lost * .6f) continue;
            foreach (int e in new[] { -1, 1 }) Paint.Beam(Rail(s, e * .5f), Rail(length * (i + 1) / n, e * .5f), .07f, .1f, Iron * 1.1f);
        }
    }

    /// <summary>A heap of stones with a red rag, so that one finds the way in the snow.</summary>
    private void Cairn(float x, float z, float size = 1f)
    {
        Paint.At = Stand(x, z, x * 17f);
        for (int j = 0; j < 5; j++) Paint.Boulder(new Vector3(Paint.Range(-.06f, .06f), .1f + j * .27f * size, Paint.Range(-.06f, .06f)), (.42f - j * .065f) * size, j == 4 ? Snow : Basalt * Paint.Range(.9f, 1.2f), .6f, 0f, 2, 7, true);
        Paint.Shaft(Up(1f * size), Up(2.1f * size), .03f, .02f, Old, 5);
        Paint.Tri(Up(2.05f * size), Up(1.68f * size), new Vector3(.62f * size, 1.84f * size, .08f), Red, .5f);
        Paint.At = Transform3D.Identity;
    }

    /// <summary>The floor of a tunnel. The colours of the land belong to the rock above it, and so does its sound.</summary>
    private void Floor(Vector3 a, Vector3 b, Color col)
    {
        bool firm = Paint.Firm;
        Paint.Firm = true;
        for (float x = a.X; x < b.X - .01f; x += 1.2f)
            for (float z = a.Z; z < b.Z - .01f; z += 1.2f)
            {
                float u = Min(x + 1.2f, b.X), w = Min(z + 1.2f, b.Z);
                Paint.Quad(new Vector3(x, a.Y, z), new Vector3(u, a.Y, z), new Vector3(u, a.Y, w), new Vector3(x, a.Y, w), col * Paint.Range(.85f, 1.15f));
            }
        Paint.Firm = firm;
    }

    /// <summary>A thin column of smoke that can be seen from half the island.</summary>
    private void Smoke(string name, Vector3 at)
    {
        var haze = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BillboardKeepScale = true, AlbedoTexture = Campfire.Puff,
        };
        var fade = new Gradient();
        fade.SetColor(0, new Color(.36f, .33f, .36f, 0f));
        fade.SetColor(1, new Color(.72f, .72f, .78f, 0f));
        fade.AddPoint(.08f, new Color(.4f, .37f, .4f, .5f));
        fade.AddPoint(.5f, new Color(.62f, .6f, .66f, .26f));
        var grow = new Curve();
        grow.AddPoint(new Vector2(0, .18f));
        grow.AddPoint(new Vector2(1, 1f));
        var smoke = new CpuParticles3D
        {
            Name = name, Position = at, Amount = 34, Lifetime = 13f, Preprocess = 13f, ColorRamp = fade, ScaleAmountCurve = grow, Mesh = new QuadMesh { Size = Vector2.One * 5.4f, Material = haze },
            Direction = new Vector3(.2f, 1f, .1f), Spread = 4f, Gravity = new Vector3(.16f, .02f, .05f), InitialVelocityMin = 1.7f, InitialVelocityMax = 2.4f, ScaleAmountMin = .7f, ScaleAmountMax = 1.2f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 900f,
        };
        smoke.AddToGroup(DayNight.Pale);
        AddChild(smoke);
    }

    /// <summary>A frame of three beams, as the miners set them against the roof.</summary>
    private void Prop(Vector3 at, Vector3 side, float half, float high)
    {
        foreach (int s in new[] { -1, 1 }) Paint.Beam(at + side * s * half - Up(.1f), at + side * s * (half - .14f) + Up(high), .26f, .26f, Pine * Paint.Range(.75f, 1f), side);
        Paint.Beam(at - side * (half + .1f) + Up(high), at + side * (half + .1f) + Up(high), .3f, .3f, Pine * Paint.Range(.75f, 1f));
    }
}
