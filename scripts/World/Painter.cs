using System.Collections.Generic;
using Godot;
using static Godot.Mathf;

namespace HeroQuest.World;

/// <summary>
/// Builds the painted scenery: triangles with a colour each, collected and baked into one mesh.
/// Used by the test meadow and the island. The alpha of a colour stores how far the wind bends it.
/// </summary>
public sealed class Painter
{
    public static readonly Color Bronze = Paint("c78438"), Gold = Paint("ffd572"), Dark = Paint("27484a"),
        Stone = Paint("bcb598"), Chalk = Paint("f2e2b7"), Wood = Paint("644032"), Moss = Paint("70933a");

    private readonly System.Random _rng;
    private readonly List<Vector3> _v = new(), _n = new(), _hard = new();
    private readonly List<Color> _c = new();

    /// <summary>Where the next shapes go. They are built around the origin of this frame.</summary>
    public Transform3D At = Transform3D.Identity;
    /// <summary>While this is on, the shapes also become part of the body that TakeBody returns.</summary>
    public bool Firm;

    /// <summary>
    /// Winds every Tri to match its light. Without it, sides seen from below or behind turn dark. The test
    /// meadow was painted without it and keeps its look.
    /// </summary>
    private readonly bool _wound;

    public Painter(int seed, bool wound = true) => (_rng, _wound) = (new System.Random(seed), wound);

    public float Range(float low, float high) => Lerp(low, high, _rng.NextSingle());
    public int Pick(int count) => _rng.Next(count);
    public static Vector3 Radial(float a) => new(Cos(a), 0, Sin(a));
    public static Vector3 Up(float h) => new(0, h, 0);
    public static Color Paint(string hex) => new Color(hex).SrgbToLinear();

    /// <summary>One triangle that is always lit from above.</summary>
    public void Tri(Vector3 a, Vector3 b, Vector3 c, Color paint, float wind = 0, bool blade = false)
    {
        var normal = (c - a).Cross(b - a).Normalized();
        if (normal.Y < 0)
        {
            normal = -normal;
            if (_wound) (b, c) = (c, b);
        }
        normal = At.Basis * normal;
        Vertex(a); Vertex(b); Vertex(c);
        if (Firm) { _hard.Add(At * a); _hard.Add(At * b); _hard.Add(At * c); }
        void Vertex(Vector3 p)
        {
            _v.Add(At * p);
            _n.Add(normal);
            _c.Add(blade ? new Color(paint * (.53f + p.Y * 2.6f), p.Y * 3.2f) : new Color(paint, wind));
        }
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, float flex = 0)
    {
        Tri(a, b, c, col, flex);
        Tri(a, c, d, col, flex);
    }

    /// <summary>One triangle of a closed shape, lit from the side that faces away from inside.</summary>
    public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 inside, Color paint, float wind = 0)
    {
        var normal = (c - a).Cross(b - a);
        if (normal.LengthSquared() < 1e-10f) return;
        if (normal.Dot((a + b + c) / 3f - inside) < 0f) (b, c, normal) = (c, b, -normal);
        normal = (At.Basis * normal).Normalized();
        foreach (var p in new[] { a, b, c })
        {
            _v.Add(At * p);
            _n.Add(normal);
            _c.Add(new Color(paint, wind));
            if (Firm) _hard.Add(At * p);
        }
    }

    public ArrayMesh Bake(Material material)
    {
        var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex] = _v.ToArray();
        data[(int)Mesh.ArrayType.Normal] = _n.ToArray();
        data[(int)Mesh.ArrayType.Color] = _c.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data);
        mesh.SurfaceSetMaterial(0, material);
        _v.Clear(); _n.Clear(); _c.Clear();
        return mesh;
    }

    /// <summary>All corners painted since the last Bake, for a convex hull.</summary>
    public Vector3[] Points() => _v.ToArray();

    /// <summary>The firm shapes since the last call as one collision shape, or null.</summary>
    public ConcavePolygonShape3D TakeBody()
    {
        if (_hard.Count == 0) return null;
        var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
        shape.SetFaces(_hard.ToArray());
        _hard.Clear();
        return shape;
    }

    /// <summary>A round post or cone from p to q.</summary>
    public void Shaft(Vector3 p, Vector3 q, float r, float tip, Color col, int sides = 8)
    {
        var h = (q - p).Normalized();
        var right = h.Cross(Abs(h.Z) < .95f ? Vector3.Back : Vector3.Up).Normalized();
        var front = right.Cross(h);
        Vector3 Edge(float a) => right * Cos(a) + front * Sin(a);
        for (int i = 0; i < sides; i++)
        {
            var u = Edge(Tau * i / sides);
            var v = Edge(Tau * (i + 1) / sides);
            var tint = col * (i % 2 == 0 ? 1 : .93f);
            Tri(p + r * u, p + r * v, q + tip * v, tint);
            if (tip > 0)
            {
                Tri(p + r * u, q + tip * v, q + tip * u, tint);
                Tri(q, q + tip * u, q + tip * v, col);
            }
        }
    }

    /// <summary>A ball of leaves.</summary>
    public void Crown(Vector3 p, float size, Color col, float flatten = 1)
    {
        var ring = new Vector3[9, 3];
        for (int i = 0; i < 9; i++)
        {
            float a = i * Tau / 9;
            for (int j = 0; j < 3; j++)
                ring[i, j] = p + size * (Radial(a + j * .29f) * Range(.81f, 1.13f) * (j == 1 ? 1 : .74f)
                  + Up((.42f * (j - 1) + Range(-.13f, .13f)) * flatten));
        }
        for (int i = 0; i < 9; i++)
        {
            int k = (i + 1) % 9;
            Tri(p - Up(size * .62f * flatten), ring[k, 0], ring[i, 0], col * .39f, .3f);
            for (int j = 0; j < 2; j++)
                Quad(ring[i, j], ring[i, j + 1], ring[k, j + 1], ring[k, j], col * (.54f + .36f * j) * Range(.81f, 1.2f), .3f);
            Tri(ring[i, 2], ring[k, 2], p + Up(size * .69f * flatten), col * 1.15f, .3f);
        }
    }

    public void Shrubs(Vector3 p, float radius)
    {
        for (int i = 0; i < 9; i++)
        {
            var b = p + Radial(i * 2.4f) * radius * Range(.74f, 1.24f);
            float s = Range(.26f, .66f);
            Crown(b + Up(s * .19f), s, i % 2 == 0 ? Moss : Paint("437242"));
        }
    }

    public void Tree(Vector3 p, float scale)
    {
        var fork = p + Up(3.2f * scale);
        Shaft(p - Up(.16f), fork, .38f * scale, .23f * scale, Wood);
        Shrubs(p, 1.2f);
        var hue = _rng.Next(4) switch { 0 => "cc602b", 1 => "f3ad23", 2 => "a8bd28", _ => "759c32" };
        for (int i = 0; i < 10; i++)
        {
            var u = Radial(i * 2.4f);
            var q = fork + scale * (u * (2.12f - .2f * i) + Up(1 + .31f * i + Range(-.28f, .28f)));
            var elbow = fork + scale * (u * 1.2f + Up(.16f + i * .16f));
            Shaft(fork - Up(.6f * scale), elbow, .17f * scale, .11f * scale, Wood, 6);
            Shaft(elbow, q, .115f * scale, .048f * scale, Wood, 6);
            Shaft(p + Up(.8f), p + u * 1.09f - Up(.05f), .18f, .08f, Wood, 5);
            var col = Paint(hue) * (.72f + i * .053f);
            Crown(q, scale * Range(1.29f, 2.07f), col);
            for (int j = 0; j < 6; j++)
            {
                var outer = q + scale * (Radial(j * 1.04f) * 1.53f + Up(Range(-.42f, .52f)));
                Crown(outer, Range(.4f, .81f) * scale, col * Range(.82f, 1.32f));
            }
        }
    }

    public void Ring(Vector3 p, float r, float width, Color col, int count = 64, float gap = 0)
    {
        for (int i = 0; i < count; i++)
        {
            var a = Radial(i * Tau / count);
            var b = Radial((i + 1 - gap) * Tau / count);
            Quad(p + a * r, p + b * r, p + b * (r - width), p + a * (r - width), col);
        }
    }

    /// <summary>A round pavement with an eight-pointed star.</summary>
    public void Seal(Vector3 p, float r, bool spawn)
    {
        Ring(p, r, .08f * r, Dark);
        Ring(p + Up(.002f), r * .98f, r * .013f, Gold);
        Ring(p + Up(.004f), r * .948f, r * .012f, Bronze, 48, .14f);
        Ring(p, r * .907f, r * .012f, Chalk);
        Ring(p, r * .78f, r * .008f, spawn ? Gold : Bronze);
        Ring(p, r * .33f, r * .016f, Bronze);
        Ring(p, r * .29f, r * .025f, Chalk);
        for (int i = 0; i < 8; i++)
        {
            var a = Radial(i * Tau / 8) * r;
            var b = a.Cross(Vector3.Up);
            var tip = p + a * (i % 2 == 0 ? .763f : .57f);
            var root = p + a * .35f;
            Tri(root - b * .078f, tip, root, spawn ? Gold : Bronze);
            Tri(root, tip, root + b * .078f, Chalk);
            Quad(p + .81f * a, p + .85f * a - .026f * b, p + .9f * a, p + .85f * a + .026f * b, Dark);
        }
    }

    /// <summary>A banner on a pole.</summary>
    public void Standard(Vector3 p, float h, bool red)
    {
        var foot = p + Up(h);
        var accent = Paint(red ? "bc3930" : "118781");
        Shaft(p, foot, .07f, .05f, Wood);
        Shaft(p, p + Up(.54f), .29f, .18f, Dark);
        Shaft(foot, foot + Up(.43f), .14f, 0, Gold);
        Shaft(foot - Vector3.Right * .72f, foot + Vector3.Right * .72f, .045f, .045f, Bronze);
        Vector3 Pt(int i, int j)
        {
            float x = i * .1f;
            return foot + new Vector3(x + (j * j * .00065f), -j * .11f - Abs(x) * Max(0, j - 15) * .19f,
                .025f * Sin(x * 11) + .085f * Sin(j * .46f + x * 2));
        }
        for (int j = 0; j < 20; j++)
            for (int i = -6; i < 6; i++)
            {
                float gem = Abs(i + .5f) + Abs(j - 8.5f);
                Color c = i is -6 or 5 || j is 1 or 17 || gem == 4 ? Gold : gem <= 2 || j == 18 ? Chalk : accent;
                Quad(Pt(i, j), Pt(i + 1, j), Pt(i + 1, j + 1), Pt(i, j + 1), c, j / 20f);
            }
    }

    public ArrayMesh Tuft(Material paint, bool flower)
    {
        for (int i = 0; i < 10; i++)
        {
            var u = Radial(i * 2.4f);
            var p = u * Range(0, .164f);
            var w = u.Cross(Vector3.Up) * Range(.018f, .041f);
            var top = p + Up(Range(.12f, .32f)) + u * .089f;
            Tri(p - w, p + w, top, Paint(i % 2 == 0 ? "9cc447" : "77a143"), blade: true);
        }
        if (flower)
        {
            for (int i = 0; i < 3; i++)
            {
                var p = Radial(i * 2.4f) * .12f;
                var t = p + Up(.25f + .048f * i);
                Tri(p - Vector3.Right * .014f, p + Vector3.Right * .014f, t, Moss, blade: true);
                for (int j = 0; j < 5; j++)
                {
                    var a = Radial(j * Tau / 5) * .061f;
                    var b = a.Cross(Vector3.Up) * .4f;
                    var q = t + a + Up(.026f);
                    Tri(t, q + b, q - b, i == 1 ? Gold : Chalk, blade: true);
                }
            }
        }
        return Bake(paint);
    }

    // ---- shapes of the island -----------------------------------------------------------------

    private static Color Shade(Color c, float k) => new(c.R * k, c.G * k, c.B * k);

    /// <summary>A squared beam or slab from p to q. side points across its width.</summary>
    public void Beam(Vector3 p, Vector3 q, float width, float height, Color col, Vector3? side = null)
    {
        var along = (q - p).Normalized();
        var across = side ?? (Abs(along.Y) > .95f ? Vector3.Right : Vector3.Up.Cross(along));
        across = (across - along * across.Dot(along)).Normalized() * width / 2f;
        var up = along.Cross(across).Normalized() * height / 2f;
        var ends = new Vector3[8];
        for (int i = 0; i < 8; i++)
            ends[i] = (i < 4 ? p : q) + across * (i % 4 is 0 or 3 ? -1 : 1) + up * (i % 4 < 2 ? -1 : 1);
        var inside = (p + q) / 2f;
        for (int i = 0; i < 4; i++)
        {
            int k = (i + 1) % 4;
            var tint = Shade(col, Range(.88f, 1.08f));
            Face(ends[i], ends[k], ends[k + 4], inside, tint);
            Face(ends[i], ends[k + 4], ends[i + 4], inside, tint);
        }
        foreach (int i in new[] { 0, 4 })
        {
            Face(ends[i], ends[i + 1], ends[i + 2], inside, Shade(col, 1.08f));
            Face(ends[i], ends[i + 2], ends[i + 3], inside, Shade(col, 1.08f));
        }
    }

    /// <summary>A block standing on foot, slightly uneven. size is width, height, depth; taper narrows the top.</summary>
    public void Block(Vector3 foot, Vector3 size, Color col, float yaw = 0f, float taper = 0f, float rough = .03f)
    {
        var turn = new Basis(Vector3.Up, yaw);
        var corner = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            bool top = i >= 4;
            float x = i % 4 is 0 or 3 ? -.5f : .5f, z = i % 4 < 2 ? -.5f : .5f, k = top ? 1f - taper : 1f;
            corner[i] = foot + turn * new Vector3(x * size.X * k + Range(-rough, rough), top ? size.Y + Range(-rough, rough) : 0, z * size.Z * k + Range(-rough, rough));
        }
        var inside = foot + Up(size.Y / 2f);
        for (int i = 0; i < 4; i++)
        {
            int k = (i + 1) % 4;
            var tint = Shade(col, Range(.86f, 1.06f));
            Face(corner[i], corner[k], corner[k + 4], inside, tint);
            Face(corner[i], corner[k + 4], corner[i + 4], inside, tint);
        }
        Face(corner[4], corner[5], corner[6], inside, Shade(col, 1.12f));
        Face(corner[4], corner[6], corner[7], inside, Shade(col, 1.12f));
        Face(corner[0], corner[1], corner[2], inside, Shade(col, .6f));
        Face(corner[0], corner[2], corner[3], inside, Shade(col, .6f));
    }

    /// <summary>A weathered standing stone. size is width, height, depth.</summary>
    public void Menhir(Vector3 foot, Vector3 size, float yaw, Color col, float lean = .05f, float moss = .6f)
    {
        const int sides = 7;
        var turn = new Basis(Vector3.Up, yaw);
        var tilt = new Vector3(Range(-lean, lean), 0, Range(-lean, lean));
        var ring = new Vector3[4, sides];
        var heights = new[] { -.35f, size.Y * .45f, size.Y * .86f, size.Y };
        var widths = new[] { 1.06f, 1f, .82f, .46f };
        for (int j = 0; j < 4; j++)
            for (int i = 0; i < sides; i++)
            {
                var d = Radial(i * Tau / sides);
                ring[j, i] = foot + turn * new Vector3(d.X * size.X * .5f * widths[j] * Range(.86f, 1.12f), heights[j] + (j == 2 ? Range(-.12f, .06f) * size.Y : 0f),
                    d.Z * size.Z * .5f * widths[j] * Range(.86f, 1.12f)) + tilt * heights[j];
            }
        var inside = foot + Up(size.Y * .5f) + tilt * size.Y * .5f;
        var peak = foot + Up(size.Y * 1.03f) + tilt * size.Y;
        for (int i = 0; i < sides; i++)
        {
            int k = (i + 1) % sides;
            for (int j = 0; j < 3; j++)
            {
                var tint = Shade(col, Range(.8f, 1.08f) * (j == 0 ? .92f : 1f));
                if (j == 0 && Range(0, 1) < moss * .5f || j == 2 && Range(0, 1) < moss) tint = tint.Lerp(Moss, .55f);
                Face(ring[j, i], ring[j, k], ring[j + 1, k], inside, tint);
                Face(ring[j, i], ring[j + 1, k], ring[j + 1, i], inside, tint);
            }
            Face(ring[3, i], ring[3, k], peak, inside, Shade(col, 1.1f).Lerp(Moss, moss * .5f));
        }
    }

    /// <summary>A boulder: a bent ball, pale above and mossy where it is flat.</summary>
    public void Boulder(Vector3 p, float r, Color col, float flat = .72f, float moss = .5f, int rings = 3, int sides = 8)
    {
        var bend = new Vector3(Range(.8f, 1.25f), 1f, Range(.8f, 1.25f));
        var grid = new Vector3[rings + 1, sides];
        for (int j = 0; j <= rings; j++)
            for (int i = 0; i < sides; i++)
            {
                float a = Lerp(-.65f, 1.05f, j / (float)rings);
                var d = Radial((i + j * .4f) * Tau / sides) * Cos(a) + Up(Sin(a) * flat);
                grid[j, i] = p + d * bend * r * Range(.84f, 1.13f);
            }
        var top = p + Up(r * flat * Range(.9f, 1.04f));
        for (int i = 0; i < sides; i++)
        {
            int k = (i + 1) % sides;
            for (int j = 0; j < rings; j++)
            {
                var tint = Shade(col, Range(.8f, 1.05f) * (.82f + .1f * j));
                if (j == rings - 1 && Range(0, 1) < moss) tint = tint.Lerp(Moss, .6f);
                Face(grid[j, i], grid[j, k], grid[j + 1, k], p, tint, .004f);
                Face(grid[j, i], grid[j + 1, k], grid[j + 1, i], p, tint, .004f);
            }
            Face(grid[rings, i], grid[rings, k], top, p, Shade(col, 1.1f).Lerp(Moss, moss * .7f), .004f);
        }
    }

    /// <summary>A few leaves seen from far away: a rounded cap over a pointed underside.</summary>
    public void Clump(Vector3 p, float r, Color col, int sides = 6, float wind = .3f, float flat = .8f)
    {
        var ring = new Vector3[2, sides];
        for (int i = 0; i < sides; i++)
        {
            ring[0, i] = p + Radial(i * Tau / sides) * r * Range(.9f, 1.08f) + Up(Range(-.2f, .02f) * r * flat);
            ring[1, i] = p + Radial((i + .5f) * Tau / sides) * r * Range(.6f, .74f) + Up(Range(.5f, .66f) * r * flat);
        }
        for (int i = 0; i < sides; i++)
        {
            int k = (i + 1) % sides;
            float tint = Range(.8f, .98f);
            Face(ring[0, i], ring[0, k], ring[1, i], p, Shade(col, tint), wind);
            Face(ring[0, k], ring[1, i], ring[1, k], p, Shade(col, tint * 1.06f), wind);
            Face(ring[1, i], ring[1, k], p + Up(r * flat * .86f), p, Shade(col, Range(1.05f, 1.16f)), wind);
            Face(ring[0, i], ring[0, k], p - Up(r * flat * .6f), p, Shade(col, Range(.42f, .52f)), wind);
        }
    }

    /// <summary>A leaf tree of the island at the origin, about 8 m high. detail 0 is close, 2 is far. The same seed gives the same outline.</summary>
    public void Broadleaf(int detail, Color leaves)
    {
        var fork = Up(Range(2.9f, 3.7f));
        float girth = Range(.3f, .4f);
        Shaft(Up(-.4f), fork, girth * 1.25f, girth * .68f, Wood, detail == 0 ? 8 : detail == 1 ? 5 : 3);
        if (detail == 0)
            for (int i = 0; i < 5; i++) Shaft(Up(.7f), Radial(i * 1.257f) * girth * 3f - Up(.2f), girth * .46f, girth * .16f, Wood, 5);
        int limbs = 6 + Pick(2);
        var tips = new Vector3[limbs];
        var sizes = new float[limbs];
        for (int i = 0; i < limbs; i++)
        {
            float high = i / (limbs - 1f);
            tips[i] = fork + Radial(i * 2.4f) * Lerp(2.3f, .5f, high) * Range(.85f, 1.15f) + Up(Lerp(.7f, 3.4f, high) + Range(-.25f, .25f));
            sizes[i] = Lerp(1.75f, 1.45f, high) * Range(.88f, 1.12f);
        }
        if (detail == 1) Shaft(fork - Up(.1f), fork + Up(2.2f), girth * .68f, girth * .2f, Wood, 4);
        if (detail == 2)
        {
            Clump(fork + Up(1.35f), 3.2f, leaves, 6, .3f, .5f);
            Clump(fork + Up(3.1f) + tips[0] * .06f, 2.15f, Shade(leaves, 1.1f), 5, .3f, .85f);
            return;
        }
        for (int i = 0; i < limbs; i++)
        {
            var col = Shade(leaves, .92f + .3f * i / limbs);
            if (detail == 1) { Shaft(fork - Up(.3f), tips[i], girth * .4f, girth * .16f, Wood, 3); Clump(tips[i], sizes[i] * 1.2f, col, 6, .3f, .74f); continue; }
            var elbow = fork.Lerp(tips[i], .42f) + Up(.12f);
            Shaft(fork - Up(.5f), elbow, girth * .42f, girth * .28f, Wood, 5);
            Shaft(elbow, tips[i] + Up(sizes[i] * .3f), girth * .28f, girth * .12f, Wood, 5);
            col = Shade(col, 1.14f);
            Crown(tips[i], sizes[i], col);
            for (int j = 0; j < 3; j++)
                Crown(tips[i] + (Radial(j * 2.1f + i) * 1.05f + Up(Range(-.35f, .45f))) * sizes[i], sizes[i] * Range(.36f, .52f), Shade(col, Range(.86f, 1.22f)));
        }
    }

    /// <summary>A fir at the origin, about 9 m high.</summary>
    public void Fir(int detail, Color needles)
    {
        float h = Range(8f, 10.5f);
        int tiers = detail == 0 ? 6 : detail == 1 ? 4 : 2, sides = detail == 0 ? 9 : detail == 1 ? 6 : 4;
        Shaft(Up(-.4f), Up(h * .6f), .24f, .08f, Wood, detail == 0 ? 7 : 4);
        for (int j = 0; j < tiers; j++)
        {
            float k = j / (float)tiers, foot = h * Lerp(.14f, .92f, k), wide = h * Lerp(.26f, .07f, k) * (detail == 2 ? 1.05f : 1f), tall = h * Lerp(.34f, .16f, k) * (6f / tiers * .5f + .5f);
            var col = Shade(needles, .74f + .5f * k);
            var tip = Up(Min(foot + tall, h * 1.02f));
            for (int i = 0; i < sides; i++)
            {
                Vector3 Hem(int n) => Up(foot - (n % 2 == 0 ? .1f : -.06f) * wide) + Radial((n + j * .37f) * Tau / sides) * wide * (n % 2 == 0 ? 1.08f : .86f);
                var tint = Shade(col, i % 2 == 0 ? 1.06f : .9f);
                Face(Hem(i), Hem((i + 1) % sides), tip, Up(foot), tint, .12f);
                if (detail < 2) Face(Hem(i), Hem((i + 1) % sides), Up(foot + tall * .2f), Up(foot + tall), Shade(col, .4f), .12f);
            }
        }
    }

    /// <summary>A dead tree at the origin.</summary>
    public void Snag(int detail)
    {
        var bark = Paint("8a7f70");
        var top = new Vector3(Range(-.6f, .6f), Range(4f, 5.6f), Range(-.6f, .6f));
        int sides = detail == 0 ? 7 : 4;
        Shaft(Up(-.4f), top * .55f, .34f, .2f, bark, sides);
        Shaft(top * .55f, top, .2f, .04f, bark, sides);
        for (int i = 0; i < (detail == 0 ? 6 : 3); i++)
        {
            var from = top * (.42f + .09f * i);
            var to = from + Radial(i * 2.4f) * Range(1f, 1.9f) + Up(Range(.5f, 1.1f));
            Shaft(from, to, .1f, .02f, bark, detail == 0 ? 5 : 3);
        }
    }

    /// <summary>A bush at the origin, about 1 m high.</summary>
    public void Bush(int detail, Color leaves)
    {
        for (int i = 0; i < (detail == 0 ? 5 : 2); i++)
        {
            var p = Radial(i * 2.4f) * (i == 0 ? 0f : detail == 0 ? .62f : .4f) + Up(i == 0 ? .52f : .3f);
            float r = i == 0 ? .74f : Range(.42f, .6f);
            if (detail == 0) Crown(p, r, Shade(leaves, Range(.85f, 1.12f)), .9f);
            else Clump(p, r * 1.25f, leaves, 5, .3f, .8f);
        }
    }
}
