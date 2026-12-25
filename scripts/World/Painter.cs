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

    /// <summary>
    /// While this is on, every corner also remembers where it goes when its shape folds up: posts into their axis,
    /// clumps of leaves into their middle. The plants change their level of detail that way (foliage.gdshader).
    /// </summary>
    public bool Folds;
    private readonly List<float> _fold = new();
    private (Vector3 A, Vector3 B)? _core;

    private void Fold(Vector3 p)
    {
        if (!Folds) return;
        var way = _core is { } core ? At.Basis * (Geometry3D.GetClosestPointToSegment(p, core.A, core.B) - p) : Vector3.Zero;
        _fold.Add(way.X); _fold.Add(way.Y); _fold.Add(way.Z);
    }

    public Painter(int seed, bool wound = true) => (_rng, _wound) = (new System.Random(seed), wound);

    public float Range(float low, float high) => Lerp(low, high, _rng.NextSingle());
    public int Pick(int count) => _rng.Next(count);
    public static Vector3 Radial(float a) => new(Cos(a), 0, Sin(a));
    public static Vector3 Up(float h) => new(0, h, 0);
    public static Color Paint(string hex) => new Color(hex).SrgbToLinear();

    /// <summary>Invisible collision for a recess whose mouth must stay flush with the wall.</summary>
    public void Barrier(Vector3 a, Vector3 b, Vector3 c)
    {
        _hard.Add(At * a);
        _hard.Add(At * b);
        _hard.Add(At * c);
    }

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
        if (Firm) Barrier(a, b, c);
        void Vertex(Vector3 p)
        {
            _v.Add(At * p);
            Fold(p);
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
            Fold(p);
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
        Mesh.ArrayFormat extra = 0;
        if (Folds)
        {
            data[(int)Mesh.ArrayType.Custom0] = _fold.ToArray();
            extra = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
        }
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data, flags: extra);
        mesh.SurfaceSetMaterial(0, material);
        _v.Clear(); _n.Clear(); _c.Clear(); _fold.Clear();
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
        var outer = _core;
        _core = (p, q);
        for (int i = 0; i < sides; i++)
        {
            var u = Edge(Tau * i / sides);
            var v = Edge(Tau * (i + 1) / sides);
            var tint = col * (i % 2 == 0 ? 1 : .93f);
            Tri(p + r * u, p + r * v, q + tip * v, tint);
            // A post stands on its lower end. That of a lying log can be seen.
            if (Abs(h.Y) < .8f) Tri(p, p + r * v, p + r * u, col);
            if (tip > 0)
            {
                Tri(p + r * u, q + tip * v, q + tip * u, tint);
                Tri(q, q + tip * u, q + tip * v, col);
            }
        }
        _core = outer;
    }

    /// <summary>A ball of leaves.</summary>
    public void Crown(Vector3 p, float size, Color col, float flatten = 1)
    {
        var outer = _core;
        _core ??= (p, p);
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
        _core = outer;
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

    /// <summary>A hoop of round iron. axis points through its middle.</summary>
    public void Ring3(Vector3 middle, Vector3 axis, float r, float thick, Color col, int count = 26)
    {
        var side = axis.Cross(Abs(axis.Y) < .9f ? Vector3.Up : Vector3.Right).Normalized();
        var up = axis.Normalized().Cross(side);
        Vector3 P(int i) => middle + (side * Cos(i * Tau / count) + up * Sin(i * Tau / count)) * r;
        for (int i = 0; i < count; i++) Shaft(P(i), P(i + 1), thick, thick, col, 7);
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
        var bar = foot + Vector3.Back * .15f;
        Shaft(bar - Vector3.Right * .72f, bar + Vector3.Right * .72f, .045f, .045f, Bronze);
        Shaft(foot, bar, .066f, .055f, Wood);
        Vector3 Pt(int i, int j)
        {
            float x = i * .1f;
            return bar + new Vector3(x + (j * j * .00065f), -j * .11f - Abs(x) * Max(0, j - 15) * .19f,
                .025f * Sin(x * 11) + j * .009f + .065f * Sin(j * .46f + x * 2));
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

    /// <summary>A squared beam or slab from p to q. side points across its width. narrow: its width at p, as a part of that at q.</summary>
    public void Beam(Vector3 p, Vector3 q, float width, float height, Color col, Vector3? side = null, float narrow = 1f)
    {
        var along = (q - p).Normalized();
        var across = side ?? (Abs(along.Y) > .95f ? Vector3.Right : Vector3.Up.Cross(along));
        across = (across - along * across.Dot(along)).Normalized() * width / 2f;
        var up = along.Cross(across).Normalized() * height / 2f;
        var ends = new Vector3[8];
        for (int i = 0; i < 8; i++)
            ends[i] = (i < 4 ? p : q) + across * (i % 4 is 0 or 3 ? -1 : 1) * (i < 4 ? narrow : 1f) + up * (i % 4 < 2 ? -1 : 1);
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
    public void Boulder(Vector3 p, float r, Color col, float flat = .72f, float moss = .5f, int rings = 3, int sides = 8, bool closed = false)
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
            if (closed) Face(grid[0, i], grid[0, k], p - Up(r * flat * .93f), p, Shade(col, .68f));
        }
    }

    /// <summary>Broken slabs, squat blocks and tall tilted crags. The same corners form the collision hull.</summary>
    public void Outcrop(int detail, int shape)
    {
        var (width, high, depth, taper) = (shape % 4) switch
        {
            0 => (1.28f, .64f, .83f, .82f),
            1 => (.85f, 1.42f, .66f, .47f),
            2 => (1.08f, .93f, .92f, .69f),
            _ => (.76f, 1.13f, 1.12f, .35f),
        };
        var stone = Paint(shape < 4 ? "9e9b90" : "898788");
        int n = 6 + Pick(3);
        var foot = new Vector3[n];
        var rim = new Vector3[n];
        var cap = new Vector3[n];
        var offset = Radial(Range(0, Tau)) * Range(.13f, .32f);
        var top = Up(high) + offset;
        for (int i = 0; i < n; i++)
        {
            var d = Radial((i + Range(-.16f, .16f)) * Tau / n) * new Vector3(width, 0, depth) * Range(.88f, 1.07f);
            foot[i] = d * .93f - Up(.53f);
            rim[i] = d + Up(high * Range(.31f, .56f));
            cap[i] = top + d * taper - Up(high * (.16f + d.X * .14f + Range(-.07f, .07f)));
        }
        var inside = top * .38f;
        for (int i = 0; i < n; i++)
        {
            int k = (i + 1) % n;
            var tint = Shade(stone, Range(.77f, 1.06f));
            // The very low alpha tags stone for the foliage shader, with a separate tag for the cap.
            Face(foot[i], foot[k], rim[k], inside, Shade(tint, .68f), .004f);
            Face(foot[i], rim[i], rim[k], inside, Shade(tint, .76f), .004f);
            Face(cap[i], cap[k], top, inside, Shade(tint, 1.24f), .008f);
            Face(rim[i], rim[k], cap[k], inside, tint, .004f);
            Face(rim[i], cap[k], cap[i], inside, Shade(tint, 1.08f), .004f);
            if (detail != 0) continue;
            // A narrow mineral vein crosses the triangular facets without changing the outline.
            var a = rim[i].Lerp(cap[i], .31f);
            var b = rim[i].Lerp(cap[k], .31f);
            var c = rim[k].Lerp(cap[k], .31f);
            var lift = (a - inside).Normalized() * .004f;
            var seam = tint.Lerp(Chalk, .34f);
            _core = (a, c);
            Face(a + lift, b + lift, b.Lerp(cap[k], .072f) + lift, inside, seam, .004f);
            Face(b + lift, c + lift, b.Lerp(cap[k], .072f) + lift, inside, seam, .004f);
            _core = null;
        }
    }

    /// <summary>A few leaves seen from far away: a rounded cap over a pointed underside.</summary>
    public void Clump(Vector3 p, float r, Color col, int sides = 6, float wind = .3f, float flat = .8f)
    {
        var outer = _core;
        _core ??= (p, p);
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
        _core = outer;
    }

    /// <summary>Choose the habit and all branch tips before drawing so the same tree survives a change of detail.</summary>
    public void Broadleaf(int detail, Color leaves, int shape)
    {
        // Spread, crown height, height of the first fork, windward lean and depth of each lobe.
        var (spread, rise, baseY, lean, depth) = (shape % 5) switch
        {
            0 => (2.95f, 2.05f, 2.65f, .42f, .79f),    // low spreading oak
            1 => (1.18f, 4.84f, 3.2f, .16f, 1.47f),    // spire
            2 => (2.35f, 2.72f, 2.94f, 1.65f, .85f),   // wind swept
            3 => (2.83f, 1.45f, 4.08f, .66f, .7f),     // high, flat crown
            _ => (2.03f, 3.27f, 2.7f, .25f, 1.19f),
        };
        var fork = Up(baseY + Range(-.3f, .3f)) + new Vector3(lean * .36f, 0, Range(-.29f, .29f));
        float girth = Range(.31f, .42f), phase = Range(0, Tau);
        int limbs = 7 + Pick(3);
        var tips = new Vector3[limbs];
        var sizes = new float[limbs];
        for (int i = 0; i < limbs; i++)
        {
            float t = i / (limbs - 1f);
            tips[i] = fork + Radial(phase + i * 2.4f) * spread * Lerp(1f, .14f, t) * Range(.81f, 1.09f)
                + new Vector3(lean * (.3f + t), .9f + t * rise + Range(-.38f, .38f), 0);
            sizes[i] = (1.19f + .21f * spread) * Range(.86f, 1.14f) * (1f - t * .13f);
        }

        var bark = Paint(shape >= 5 ? "77503b" : "543939");
        if (detail == 2)
        {
            Shaft(Up(-.5f), fork + Up(1f), girth * 1.2f, .16f, bark, 3);
            Clump(fork + new Vector3(lean * .5f, 1f + rise * .21f, 0), spread + .98f, leaves, 6, .3f, .76f * depth);
            Clump(tips[^1] - Up(rise * .24f), sizes[^1] * 1.53f, Shade(leaves, 1.19f), 5, .3f, depth);
            return;
        }
        var knee = fork * .46f + Radial(phase) * .13f;
        int sides = detail == 0 ? 8 : 4;
        Shaft(Up(-.6f), knee, girth * 1.39f, girth, bark, sides);
        Shaft(knee - Up(.16f), fork + Up(.22f), girth, girth * .69f, Shade(bark, 1.13f), sides);
        if (detail == 0)
        {
            for (int i = 0; i < 7; i++)
            {
                var dir = Radial(phase + i * Tau / 7);
                var root = dir * Range(.5f, .84f) + Up(.19f);
                Shaft(knee * Range(.5f, .9f), root, .2f, .125f, bark, 5);
                Shaft(root + Up(.045f), root + dir * Range(.36f, .83f) - Up(.5f), .135f, .045f, bark, 5);
            }
        }
        for (int i = 0; i < limbs; i++)
        {
            var tip = tips[i];
            var col = Shade(leaves, .88f + .52f * i / limbs);
            float size = sizes[i];
            var joint = fork.Lerp(tip, .52f) + Radial(i * 2.4f) * .27f - Up(.14f);
            if (detail == 1)
            {
                Shaft(fork - Up(.28f), tip, girth * .45f, .06f, bark, 3);
                Clump(tip, size * 1.18f, col, 6, .3f, .81f * depth);
                continue;
            }
            Shaft(fork - Up(.43f), joint, girth * .53f, .113f, bark, 6);
            Shaft(joint - Up(.08f), tip + Up(size * .22f), .128f, .046f, bark, 5);
            _core = (tip, tip);
            Crown(tip, size, col, depth);
            for (int j = 0; j < 4; j++)
            {
                var dir = Radial(j * 1.57f + i);
                var bud = tip + (dir * .9f + Up(Range(-.29f, .41f) * depth)) * size;
                if (j == 0) Shaft(joint, bud, .08f, .026f, bark, 4);
                Clump(bud, size * Range(.37f, .58f), Shade(col, Range(.89f, 1.35f)), 6, .32f, depth);
                Spray(bud + dir * size * .34f, dir, size * .23f, col);
            }
            _core = null;
        }
    }

    /// <summary>Folded pairs of leaves break the outline of a crown.</summary>
    public void Spray(Vector3 p, Vector3 dir, float length, Color col)
    {
        var side = dir.Cross(Vector3.Up);
        for (int i = -2; i <= 2; i++)
        {
            var end = p + (dir * Range(.64f, 1.14f) + side * (i * .36f) + Up(Range(-.55f, .37f))) * length;
            var fold = (p + end) * .5f + Up(length * .18f);
            var w = side * length * .23f;
            Tri(p, fold - w, end, Shade(col, 1.46f), .38f);
            Tri(p, fold + w, end, col, .38f);
        }
    }

    /// <summary>Fir boughs sweep down and turn up at the tips. The broken hem repeats at each level.</summary>
    public void Fir(int detail, Color needles, int shape)
    {
        float h = Range(8.9f, 12.4f), r = h * (.16f + .047f * (shape % 3));
        float baseY = shape >= 3 ? .28f : .13f, lean = Range(-.62f, .62f);
        Vector3 Axis(float t) => new(lean * t * t, t * h, 0);
        Shaft(Up(-.6f), Axis(.76f), .34f, .072f, Wood, detail == 0 ? 7 : 4);
        int tiers = detail == 2 ? 3 : 7, count = detail == 0 ? 18 : detail == 1 ? 10 : 5;
        for (int j = 0; j < tiers; j++)
        {
            float k = j / (float)tiers, t = Lerp(baseY, .94f, k);
            float wide = r * (1f - k * .89f);
            var col = Shade(needles, .76f + .85f * k);
            var tip = Axis(j == tiers - 1 ? 1 : t + (detail == 2 ? .46f : .27f) * (1f - k * .42f));
            var center = Axis(t);
            var rim = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float a = (i + j * .62f) * Tau / count;
                rim[i] = center + (Radial(a) * (i % 2 == 0 ? 1.06f : .71f) + Up(i % 2 == 0 ? -.13f : .09f)) * wide * Range(.86f, 1.12f);
            }
            _core = (center, center);
            for (int i = 0; i < count; i++)
            {
                var a = rim[i];
                var b = rim[(i + 1) % count];
                Face(a, b, tip, center, Shade(col, i % 2 == 0 ? 1.15f : .91f), .14f);
                if (detail < 2) Face(a, b, center + Up(.14f), tip, Shade(col, .48f), .14f);
                if (detail == 0 && i % 2 == 0)
                {
                    var outwards = (a - center).Normalized();
                    Shaft(center + Up(wide * .21f), a, wide * .039f, .018f, Wood, 4);
                    Spray(a - outwards * wide * .08f, outwards, wide * .25f, col);
                }
            }
            _core = null;
        }
    }

    /// <summary>A dead tree at the origin.</summary>
    public void Snag(int detail)
    {
        var bark = Paint("8a7f70");
        var top = new Vector3(Range(-.6f, .6f), Range(4f, 5.6f), Range(-.6f, .6f));
        int sides = detail == 0 ? 7 : 4;
        var bend = top * .55f + Radial(Range(0, Tau)) * .29f;
        Shaft(Up(-.52f), bend, .39f, .21f, bark, sides);
        Shaft(bend - Up(.15f), top, .22f, .095f, bark, sides);
        for (int i = 0; i < (detail == 0 ? 6 : 3); i++)
        {
            var from = bend.Lerp(top, i * .15f);
            var dir = Radial(i * 2.4f);
            var joint = from + dir * Range(.52f, 1.22f) + Up(Range(.08f, .48f));
            Shaft(from, joint, .132f, .073f, bark, sides);
            Shaft(joint - Up(.045f), joint + dir * .35f + Up(Range(.48f, 1.46f)), .08f, .025f, bark, 4);
            if (detail == 0)
            {
                Shaft(joint, joint + dir * .74f + dir.Cross(Vector3.Up) * .3f + Up(.22f), .065f, .017f, bark, 4);
                Shaft(Up(.7f), dir * Range(.73f, 1.38f) - Up(.33f), .18f, .035f, bark, 5);
            }
        }
    }

    /// <summary>A bush at the origin, about 1 m high.</summary>
    public void Bush(int detail, Color leaves)
    {
        for (int i = 0; i < (detail == 0 ? 5 : 2); i++)
        {
            var p = Radial(i * 2.4f) * (i == 0 ? 0f : detail == 0 ? .62f : .4f) + Up(i == 0 ? .52f : .3f);
            float r = i == 0 ? .74f : Range(.42f, .6f);
            _core = (p, p);
            if (detail == 0)
            {
                Crown(p, r, Shade(leaves, Range(.85f, 1.12f)), .9f);
                for (int j = 0; j < 4; j++)
                {
                    var dir = Radial(i + j * 1.57f);
                    Spray(p + (dir * .6f + Up(.29f)) * r, dir, r * .65f, Shade(leaves, 1.34f));
                }
            }
            else Clump(p, r * 1.25f, leaves, 5, .3f, .8f);
            _core = null;
        }
    }

    public void Fern()
    {
        for (int i = 0; i < 10; i++)
        {
            var dir = Radial(i * 2.4f);
            var width = dir.Cross(Vector3.Up);
            float r = Range(.37f, .86f);
            Vector3 Spine(float t) => dir * t * r + Up((1.96f - 1.65f * t) * t * r - .035f);
            var col = Paint(i % 2 == 0 ? "73a444" : "458448");
            for (int j = 0; j < 5; j++)
            {
                float t = j * .2f;
                var a = Spine(t);
                var b = Spine(t + .28f);
                var wing = width * r * (.19f - .13f * t);
                Tri(a, b + wing, b, col, .18f);
                Tri(a, b - wing, b, Shade(col, 1.26f), .18f);
            }
        }
    }

    public void Wildflowers(int shape)
    {
        var petals = Paint(shape switch { 0 => "ffdf62", 1 => "ff7550", 2 => "b999ff", _ => "fff7da" });
        for (int i = 0; i < 13; i++)
        {
            var at = Radial(i * 2.4f) * Range(.08f, .68f);
            var head = at + Up(Range(.29f, .56f));
            var half = Radial(i * 2.4f) * .019f;
            Tri(at - Up(.14f) - half, at - Up(.14f) + half, head, Moss, .26f);
            var leaf = at + Up(.13f);
            Tri(leaf, leaf + half * 6f + Up(.084f), leaf + Up(.075f), Moss, .22f);
            for (int k = 0; k < 5; k++)
            {
                var d = Radial(k * Tau / 5) * .081f;
                var w = d.Cross(Vector3.Up) * .51f;
                var tip = head + d + Up(.038f);
                Tri(head, tip - w, tip + w, petals, .26f);
                Tri(head + Up(.021f), head + d * .41f, head + Radial((k + 1) * Tau / 5) * .033f, Gold, .26f);
            }
        }
    }

    public void Rushes()
    {
        for (int i = 0; i < 23; i++)
        {
            var d = Radial(i * 2.4f);
            var p = d * Range(.06f, .48f);
            var tip = p + Up(Range(.56f, 1.31f)) + d * Range(.04f, .32f);
            var w = d.Cross(Vector3.Up) * .045f;
            Tri(p - w - Up(.27f), p + w - Up(.27f), tip, i % 2 == 0 ? Paint("a5b450") : Moss, i % 6 == 0 ? 0 : .26f);
            if (i % 6 == 0)
            {
                Shaft(p - Up(.24f), tip, .019f, .013f, Moss, 4);
                Shaft(tip - Up(.08f), tip + Up(.15f), .042f, .026f, Paint("964e28"), 5);
            }
        }
    }

    public void Gravel()
    {
        for (int i = 0; i < 8; i++)
        {
            float r = Range(.08f, .26f);
            Boulder(Radial(i * 2.4f) * Range(.08f, .85f), r, Shade(Stone, Range(.54f, 1.1f)), .59f, 0f, 1, 5);
        }
    }

    public void Driftwood()
    {
        var bone = Paint("b69a73");
        var end = new Vector3(1.28f, .09f, .14f);
        Shaft(-end, end, .17f, .089f, bone, 7);
        for (int i = 0; i < 4; i++)
        {
            var p = end * Range(-.74f, .78f);
            Shaft(p, p + new Vector3(.35f, Range(.12f, .33f), i % 2 == 0 ? .45f : -.34f), .084f, .03f, bone, 5);
        }
    }
}
