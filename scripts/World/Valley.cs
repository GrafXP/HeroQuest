using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using System.Collections.Generic;
using static Godot.Mathf;

namespace HeroQuest.World;

/// <summary>Seeded scenery and the climbable stonework around the course.</summary>
public partial class Valley : Node3D
{
    private readonly System.Random _rng = new(437);
    private float Range(float low, float high) => Lerp(low, high, _rng.NextSingle());
    private static Vector3 Radial(float a) => new(Cos(a), 0, Sin(a));
    private static Vector3 Up(float h) => new(0, h, 0);
    private static Color Paint(string hex) => new Color(hex).SrgbToLinear();
    private static readonly Color Bronze = Paint("c78438"), Gold = Paint("ffd572"), Dark = Paint("27484a"),
        Stone = Paint("bcb598"), Chalk = Paint("f2e2b7"), Wood = Paint("644032"), Moss = Paint("70933a");
    private readonly Batch _batch = new();
    private ShaderMaterial _material;

    // One surface per batch. Keep vertex alpha for wind flex.
    private sealed class Batch
    {
        private readonly List<Vector3> _v = new(), _n = new();
        private readonly List<Color> _c = new();
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color paint, float wind = 0, bool blade = false)
        {
            var normal = (c - a).Cross(b - a).Normalized();
            if (normal.Y < 0) normal = -normal;
            Vertex(a); Vertex(b); Vertex(c);
            void Vertex(Vector3 p)
            {
                _v.Add(p);
                _n.Add(normal);
                _c.Add(blade ? new Color(paint * (.53f + p.Y * 2.6f), p.Y * 3.2f) : new Color(paint, wind));
            }
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, float flex = 0)
        {
            Tri(a, b, c, col, flex);
            Tri(a, c, d, col, flex);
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
    }

    public override void _Ready()
    {
        AddToGroup("highland");
        _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        Skyline();
        Flush("Divide", false);
        foreach (Node3D tree in GetNode("../Scenery").GetChildren())
        {
            var p = tree.Position;
            if (tree is CsgCylinder3D)
                Tree(new Vector3(p.X, 0, p.Z), p.Y * .79f);
            else
                Shrubs(new Vector3(p.X, 0, p.Z), 1.5f);
        }
        // Leave sight lines through the centre of each station.
        foreach (var p in new Vector3[] { new(-10,0,5),new(9,0,-17),new(-5,0,-28),new(-11,0,30),
            new(10,0,32),new(26,0,0),new(16,0,22),new(-21,0,12),new(-31,0,-3),new(51,11.9f,-9) })
            Tree(p, Range(.85f, 1.18f));
        Flush("Orchard");
        Temple();
        Flush("Sanctuary");
        Meadow();
        Hearth();
    }

    private void Flush(string name, bool shadows = true) => AddChild(new MeshInstance3D
    {
        Name = name,
        Mesh = _batch.Bake(_material),
        CastShadow = shadows ?
            GeometryInstance3D.ShadowCastingSetting.DoubleSided : GeometryInstance3D.ShadowCastingSetting.Off
    });

    private void Shaft(Vector3 p, Vector3 q, float r, float tip, Color col, int sides = 8)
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
            _batch.Tri(p + r * u, p + r * v, q + tip * v, tint);
            if (tip > 0)
            {
                _batch.Tri(p + r * u, q + tip * v, q + tip * u, tint);
                _batch.Tri(q, q + tip * u, q + tip * v, col);
            }
        }
    }

    private void Skyline()
    {
        // Offset ridges break up the horizon. Shared rows produce unbroken snow lines.
        for (int layer = 0; layer < 3; layer++)
        {
            int steps = 420;
            var ridge = new Vector3[steps, 5];
            for (int i = 0; i < steps; i++)
            {
                float a = Tau * i / steps;
                float r = 81 + layer * 38 + 6 * Sin(a * 8 + layer);
                float h = (9 + layer * 11) * (.89f + .3f * Sin(a * 7 + layer * 5) + .19f * Sin(a * 17) + .078f * Sin(a * 44) + Range(-.046f, .046f));
                float lean = Range(-.004f, .004f);
                for (int j = 0; j < 5; j++)
                {
                    float k = j / 4f;
                    ridge[i, j] = Radial(a + lean * k) * (r - 23 + 38 * k + Range(-3, 3))
                                + Up(j == 0 ? -6 : h * k * Range(.946f, 1.054f));
                }
            }
            for (int i = 0; i < steps; i++)
                for (int j = 0; j < 4; j++)
                {
                    int b = (i + 1) % steps;
                    Color col = layer == 0 ? Paint("356959") : Paint("54758c");
                    if (layer > 0 && ridge[i, j + 1].Y > 12 + layer * 5 && j >= 2)
                        col = Paint("e1eff3");
                    _batch.Quad(ridge[i, j], ridge[i, j + 1], ridge[b, j + 1], ridge[b, j], col * Range(.77f, 1.12f));
                }
        }
        // Firs on the lower slopes.
        for (int i = 0; i < 1080; i++)
        {
            float a = Range(0, Tau), r = Range(50, 81);
            var p = Radial(a) * r;
            if (p.X > 31 && Abs(p.Z) < 24 && p.X < 64) continue;
            float h = Range(3.8f, 12) * (r / 78);
            Shaft(p - Up(.4f), p + Up(h * .56f), h * .028f, .08f, Wood, 5);
            Color needles = Paint(i % 3 == 0 ? "23605a" : "386955") * Range(.76f, 1.35f);
            for (int j = 0; j < 4; j++)
            {
                var basePos = p + Up(h * (.19f + j * .153f));
                Shaft(basePos, basePos + Up(h * .39f), h * (.238f - .04f * j), 0, needles * (.72f + .2f * j), 7);
            }
        }
        // Spired bastions on the far ridge.
        for (int i = 0; i < 10; i++)
        {
            var p = new Vector3(-19 + Range(-12, 12), -2, -68 + Range(-6, 6));
            float h = i == 0 ? 36 : Range(11, 28);
            Shaft(p, p + Up(h), 3.1f, 2.2f, Stone);
            Shaft(p + Up(h - .9f), p + Up(h), 2.6f, 2.9f, Chalk);
            Shaft(p + Up(h), p + Up(h + 10), 3.1f, 0, Dark);
            Shaft(p + Up(h + 8), p + Up(h + 12), .39f, 0, Gold);
        }
    }

    private void Crown(Vector3 p, float size, Color col, float flatten = 1)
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
            _batch.Tri(p - Up(size * .62f * flatten), ring[k, 0], ring[i, 0], col * .39f, .3f);
            for (int j = 0; j < 2; j++)
                _batch.Quad(ring[i, j], ring[i, j + 1], ring[k, j + 1], ring[k, j], col * (.54f + .36f * j) * Range(.81f, 1.2f), .3f);
            _batch.Tri(ring[i, 2], ring[k, 2], p + Up(size * .69f * flatten), col * 1.15f, .3f);
        }
    }

    private void Shrubs(Vector3 p, float radius)
    {
        for (int i = 0; i < 9; i++)
        {
            var b = p + Radial(i * 2.4f) * radius * Range(.74f, 1.24f);
            float s = Range(.26f, .66f);
            Crown(b + Up(s * .19f), s, i % 2 == 0 ? Moss : Paint("437242"));
        }
    }

    private void Tree(Vector3 p, float scale)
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

    private void Ring(Vector3 p, float r, float width, Color col, int count = 64, float gap = 0)
    {
        for (int i = 0; i < count; i++)
        {
            var a = Radial(i * Tau / count);
            var b = Radial((i + 1 - gap) * Tau / count);
            _batch.Quad(p + a * r, p + b * r, p + b * (r - width), p + a * (r - width), col);
        }
    }
    private void Seal(Vector3 p, float r, bool spawn)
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
            _batch.Tri(root - b * .078f, tip, root, spawn ? Gold : Bronze);
            _batch.Tri(root, tip, root + b * .078f, Chalk);
            _batch.Quad(p + .81f * a, p + .85f * a - .026f * b, p + .9f * a, p + .85f * a + .026f * b, Dark);
        }
    }

    private void Standard(Vector3 p, float h, bool red)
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
                _batch.Quad(Pt(i, j), Pt(i + 1, j), Pt(i + 1, j + 1), Pt(i, j + 1), c, j / 20f);
            }
    }

    private void Temple()
    {
        Seal(new(0, .031f, 0), 1.38f, true);
        Seal(new(0, .033f, 15), 7.42f, false);
        Seal(new(11, .033f, 15), 4.13f, false);
        Ring(new(0, .035f, 34), 6.75f, .26f, Bronze, 48, .15f);
        foreach (float side in new[] { -1f, 1f })
        {
            Standard(new(side * 4.75f, 0, -9.5f), 4.4f, false);
            Standard(new(side * 5.9f, 0, 10.3f), 4.15f, true);
            Standard(new(side * 4.9f, 0, 38), 3.6f, true);
            Standard(new(45, 11.85f, -8 + side * 2.3f), 4.15f, false);
            for (int i = 0; i < 7; i++)
            {
                var basePos = new Vector3(side * (i < 3 ? 4 : 5.4f), 0, -18 - i * 5);
                float height = i % 3 == 0 ? 7.4f : Range(2, 5.6f);
                Pillar(basePos, height);
                if (i % 3 == 0 && side == 1)
                {
                    var top = basePos + Up(height);
                    Shaft(top, top - Vector3.Right * basePos.X * 2, .51f, .51f, Stone);
                    Shaft(top + Up(.55f), top + Up(.55f) - Vector3.Right * basePos.X * 2, .17f, .17f, Dark);
                    // Keep the coping walkable across the full span of the lintel.
                    var lintel = StoneBody("Lintel", top - Vector3.Right * basePos.X);
                    lintel.AddChild(new CollisionShape3D
                    {
                        Position = Up(.105f),
                        Shape = new BoxShape3D { Size = new(basePos.X * 2, 1.23f, .94f) }
                    });
                    Standard(lintel.Position + Vector3.Forward * .46f, 3.2f, false);
                }
            }
        }
        // Break long seams with corner blocks and caps on the existing CSG.
        foreach (var name in new[] { "Heights", "CameraCorridor", "CrouchTunnel", "Tower", "Stairs", "Slopes", "JumpGaps", "MovingPlatforms" })
            foreach (Node item in GetNode("../" + name).GetChildren())
            {
                if (item is not CsgBox3D box || box.Rotation != Vector3.Zero || box.Size.Z < .6f) continue;
                var p = box.Position;
                float h = box.Size.Y * .5f;
                foreach (int i in new[] { -1, 1 })
                    foreach (int j in new[] { -1, 1 })
                    {
                        var q = p + new Vector3(i * (box.Size.X * .5f - .087f), h, j * (box.Size.Z * .5f - .087f));
                        Shaft(q - Up(2 * h), q, .145f, .145f, Dark);
                        Shaft(q - Up(Min(.16f, h)), q + Up(.009f), .172f, .174f, Bronze);
                    }
                if (name == "Heights" || name == "JumpGaps")
                    Ring(p + Up(h + .006f), .51f, .068f, Dark, 8);
                if (h > .38f)
                    Shrubs(new(p.X - box.Size.X * .5f, 0, p.Z - box.Size.Z * .5f), .64f);
            }
        Pillar(new(20.66f, 4.7f, 16.8f), 3.8f);
        Standard(new(23, 4.7f, 16.8f), 5.4f, false);
        for (int i = 0; i < 46; i++)
        {
            var q = Radial(i * 2.4f) * Range(7, 8.4f) + new Vector3(0, 0, 34);
            if (q.Z > 29 && i % 2 == 0) Shrubs(q, .53f);
        }
    }
    private StaticBody3D StoneBody(string name, Vector3 position)
    {
        var body = new StaticBody3D { Name = name, Position = position, CollisionLayer = Layers.World };
        AddChild(body, true);
        return body;
    }

    private void Pillar(Vector3 p, float h)
    {
        // The visual mesh is batched with foliage. Give the stone its own
        // continuous climbing surface, bridging the small decorative rings.
        var column = StoneBody("TemplePillar", p);
        void Section(float bottom, float top, float r0, float r1, int sides)
        {
            var points = new Vector3[2 * sides];
            for (int i = 0; i < sides; i++)
            {
                var dir = Radial(i * Tau / sides);
                points[i] = Up(bottom) + dir * r0;
                points[i + sides] = Up(top) + dir * r1;
            }
            column.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = points } });
        }
        Section(0, .72f, .83f, .66f, 8);
        Section(0, h, .56f, .46f, 12);
        Section(h - .86f, h + .15f, .51f, .78f, 8);
        Shaft(p, p + Up(h), .56f, .46f, Stone, 12);
        Shaft(p, p + Up(.67f), .83f, .65f, Dark);
        Shaft(p + Up(.61f), p + Up(.72f), .66f, .66f, Bronze);
        Shaft(p + Up(h - .86f), p + Up(h - .5f), .51f, .64f, Dark);
        Shaft(p + Up(h - .55f), p + Up(h - .45f), .66f, .66f, Gold);
        Shaft(p + Up(h - .44f), p + Up(h + .15f), .67f, .78f, Chalk);
        if (p.Y < 1) Shrubs(p, .89f);
        for (int i = 0; i < 7; i++)
            Crown(p + Up(h + .12f) + Radial(i * 1.1f) * .52f, Range(.24f, .46f), Moss);
    }

    private static bool Clearing(float x, float z)
    {
        if (x * x + z * z < 2.1f || x * x + (z - 15) * (z - 15) < 56.5f || (x - 11) * (x - 11) + (z - 15) * (z - 15) < 17.9f ||
            x * x + (z - 34) * (z - 34) < 49 || (x - 30) * (x - 30) + (z + 8) * (z + 8) < 6.76f ||
            (x + 21.5f) * (x + 21.5f) + (z + 33.2f) * (z + 33.2f) < 14.4f ||   // the vault's doorstep
            x > -55 && x < -40.5f && Abs(z - 5) < 7 || (x + 40) * (x + 40) + (z - 5) * (z - 5) < 15) return true;   // the belfry
        float a = Abs(x - 1.32f * Sin(.21f * z)) + Max(0, Abs(z) - 40);
        float b = Abs(z + 3.2f * Sin(.18f * x) + .13f * x) + Max(0, x > 0 ? x - 32 : -x - 38);
        return Min(a, b) < 1.08f + .26f * Sin(z * 1.8f + x) || (z > -7 && z < -3 && x > -6.8f && x < -3.2f);
    }

    private ArrayMesh Tuft(Material paint, bool flower)
    {
        for (int i = 0; i < 10; i++)
        {
            var u = Radial(i * 2.4f);
            var p = u * Range(0, .164f);
            var w = u.Cross(Vector3.Up) * Range(.018f, .041f);
            var top = p + Up(Range(.12f, .32f)) + u * .089f;
            _batch.Tri(p - w, p + w, top, Paint(i % 2 == 0 ? "9cc447" : "77a143"), blade: true);
        }
        if (flower)
        {
            for (int i = 0; i < 3; i++)
            {
                var p = Radial(i * 2.4f) * .12f;
                var t = p + Up(.25f + .048f * i);
                _batch.Tri(p - Vector3.Right * .014f, p + Vector3.Right * .014f, t, Moss, blade: true);
                for (int j = 0; j < 5; j++)
                {
                    var a = Radial(j * Tau / 5) * .061f;
                    var b = a.Cross(Vector3.Up) * .4f;
                    var q = t + a + Up(.026f);
                    _batch.Tri(t, q + b, q - b, i == 1 ? Gold : Chalk, blade: true);
                }
            }
        }
        return _batch.Bake(paint);
    }
    private void Meadow()
    {
        var paint = (ShaderMaterial)_material.Duplicate();
        paint.SetShaderParameter("meadow", true);
        var tufts = new[] { Tuft(paint, false), Tuft(paint, true) };
        for (int i = -4; i < 4; i++)
            for (int j = -4; j < 4; j++)
                for (int type = 0; type < 2; type++)
                {
                    var positions = new List<Vector3>();
                    for (int k = 0; k < (type == 0 ? 2180 : 132); k++)
                    {
                        float x = 16 * i + Range(0, 16), z = 16 * j + Range(0, 16);
                        float patch = Sin(x * .81f + z * .58f) + Cos(z * 1.29f) + Sin(x * 2 - z * .43f);
                        if (Clearing(x, z) || patch < Range(-3, type == 1 ? 7 : .6f)) continue;
                        positions.Add(new(x, .002f, z));
                    }
                    if (positions.Count == 0) continue;
                    var mm = new MultiMesh
                    {
                        TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                        UseCustomData = true,
                        Mesh = tufts[type],
                        InstanceCount = positions.Count
                    };
                    for (int k = 0; k < positions.Count; k++)
                    {
                        float s = Range(.55f, 1.18f);
                        mm.SetInstanceTransform(k, new Transform3D(new Basis(Vector3.Up, Range(0, Tau)).Scaled(Vector3.One * s), positions[k]));
                        mm.SetInstanceCustomData(k, new Color(Range(.78f, 1.33f), Range(.81f, 1.13f), Range(.7f, 1.22f)));
                    }
                    AddChild(new MultiMeshInstance3D
                    {
                        Multimesh = mm,
                        VisibilityRangeEnd = 38,
                        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
                    });
                }
    }

    private void Hearth()
    {
        var fire = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            EmissionEnabled = true,
            Emission = new Color(1, .15f, .005f)
        };
        var ramp = new Gradient();
        ramp.SetColor(0, new Color(1, .94f, .34f));
        ramp.SetColor(1, new Color(.9f, .14f, .02f));
        var scale = new Curve();
        scale.AddPoint(new(0, 1)); scale.AddPoint(new(1, 0));
        var center = new Vector3(0, .21f, 37);
        AddChild(new CpuParticles3D
        {
            Amount = 36,
            Lifetime = .7f,
            Position = center,
            ColorRamp = ramp,
            ScaleAmountCurve = scale,
            Mesh = new SphereMesh { Radius = .19f, Height = .69f, RadialSegments = 6, Rings = 4, Material = fire },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = .31f,
            Direction = Vector3.Up,
            Spread = 16,
            Gravity = Vector3.Up,
            InitialVelocityMin = .62f,
            InitialVelocityMax = 1.32f
        });
        SoundLoop.On(this, "fire", 1.4f, center);
        AddChild(new OmniLight3D { Position = center + Up(.51f), LightColor = new Color("ff883b"), LightEnergy = 3, OmniRange = 3 });
    }
}
