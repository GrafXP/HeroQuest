using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using System.Collections.Generic;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World;

/// <summary>Seeded scenery and the climbable stonework around the course.</summary>
public partial class Valley : Node3D
{
    private readonly Painter _paint = new(437, wound: false);
    private ShaderMaterial _material;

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
                _paint.Tree(new Vector3(p.X, 0, p.Z), p.Y * .79f);
            else
                _paint.Shrubs(new Vector3(p.X, 0, p.Z), 1.5f);
        }
        // Leave sight lines through the centre of each station.
        foreach (var p in new Vector3[] { new(-10,0,5),new(9,0,-17),new(-5,0,-28),new(-11,0,30),
            new(10,0,32),new(26,0,0),new(16,0,22),new(-21,0,12),new(-31,0,-3),new(51,11.9f,-9) })
            _paint.Tree(p, _paint.Range(.85f, 1.18f));
        Flush("Orchard");
        Temple();
        Flush("Sanctuary");
        Meadow();
        Hearth();
    }

    private void Flush(string name, bool shadows = true) => AddChild(new MeshInstance3D
    {
        Name = name,
        Mesh = _paint.Bake(_material),
        CastShadow = shadows ?
            GeometryInstance3D.ShadowCastingSetting.DoubleSided : GeometryInstance3D.ShadowCastingSetting.Off
    });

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
                float h = (9 + layer * 11) * (.89f + .3f * Sin(a * 7 + layer * 5) + .19f * Sin(a * 17) + .078f * Sin(a * 44) + _paint.Range(-.046f, .046f));
                float lean = _paint.Range(-.004f, .004f);
                for (int j = 0; j < 5; j++)
                {
                    float k = j / 4f;
                    ridge[i, j] = Radial(a + lean * k) * (r - 23 + 38 * k + _paint.Range(-3, 3))
                                + Up(j == 0 ? -6 : h * k * _paint.Range(.946f, 1.054f));
                }
            }
            for (int i = 0; i < steps; i++)
                for (int j = 0; j < 4; j++)
                {
                    int b = (i + 1) % steps;
                    Color col = layer == 0 ? Paint("356959") : Paint("54758c");
                    if (layer > 0 && ridge[i, j + 1].Y > 12 + layer * 5 && j >= 2)
                        col = Paint("e1eff3");
                    _paint.Quad(ridge[i, j], ridge[i, j + 1], ridge[b, j + 1], ridge[b, j], col * _paint.Range(.77f, 1.12f));
                }
        }
        // Firs on the lower slopes.
        for (int i = 0; i < 1080; i++)
        {
            float a = _paint.Range(0, Tau), r = _paint.Range(50, 81);
            var p = Radial(a) * r;
            if (p.X > 31 && Abs(p.Z) < 24 && p.X < 64) continue;
            float h = _paint.Range(3.8f, 12) * (r / 78);
            _paint.Shaft(p - Up(.4f), p + Up(h * .56f), h * .028f, .08f, Wood, 5);
            Color needles = Paint(i % 3 == 0 ? "23605a" : "386955") * _paint.Range(.76f, 1.35f);
            for (int j = 0; j < 4; j++)
            {
                var basePos = p + Up(h * (.19f + j * .153f));
                _paint.Shaft(basePos, basePos + Up(h * .39f), h * (.238f - .04f * j), 0, needles * (.72f + .2f * j), 7);
            }
        }
        // Spired bastions on the far ridge.
        for (int i = 0; i < 10; i++)
        {
            var p = new Vector3(-19 + _paint.Range(-12, 12), -2, -68 + _paint.Range(-6, 6));
            float h = i == 0 ? 36 : _paint.Range(11, 28);
            _paint.Shaft(p, p + Up(h), 3.1f, 2.2f, Stone);
            _paint.Shaft(p + Up(h - .9f), p + Up(h), 2.6f, 2.9f, Chalk);
            _paint.Shaft(p + Up(h), p + Up(h + 10), 3.1f, 0, Dark);
            _paint.Shaft(p + Up(h + 8), p + Up(h + 12), .39f, 0, Gold);
        }
    }

    private void Temple()
    {
        _paint.Seal(new(0, .031f, 0), 1.38f, true);
        _paint.Seal(new(0, .033f, 15), 7.42f, false);
        _paint.Seal(new(11, .033f, 15), 4.13f, false);
        _paint.Ring(new(0, .035f, 34), 6.75f, .26f, Bronze, 48, .15f);
        foreach (float side in new[] { -1f, 1f })
        {
            _paint.Standard(new(side * 4.75f, 0, -9.5f), 4.4f, false);
            _paint.Standard(new(side * 5.9f, 0, 10.3f), 4.15f, true);
            _paint.Standard(new(side * 4.9f, 0, 38), 3.6f, true);
            _paint.Standard(new(45, 11.85f, -8 + side * 2.3f), 4.15f, false);
            for (int i = 0; i < 7; i++)
            {
                var basePos = new Vector3(side * (i < 3 ? 4 : 5.4f), 0, -18 - i * 5);
                float height = i % 3 == 0 ? 7.4f : _paint.Range(2, 5.6f);
                Pillar(basePos, height);
                if (i % 3 == 0 && side == 1)
                {
                    var top = basePos + Up(height);
                    _paint.Shaft(top, top - Vector3.Right * basePos.X * 2, .51f, .51f, Stone);
                    _paint.Shaft(top + Up(.55f), top + Up(.55f) - Vector3.Right * basePos.X * 2, .17f, .17f, Dark);
                    // Keep the coping walkable across the full span of the lintel.
                    var lintel = StoneBody("Lintel", top - Vector3.Right * basePos.X);
                    lintel.AddChild(new CollisionShape3D
                    {
                        Position = Up(.105f),
                        Shape = new BoxShape3D { Size = new(basePos.X * 2, 1.23f, .94f) }
                    });
                    _paint.Standard(lintel.Position + Vector3.Forward * .46f, 3.2f, false);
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
                        _paint.Shaft(q - Up(2 * h), q, .145f, .145f, Dark);
                        _paint.Shaft(q - Up(Min(.16f, h)), q + Up(.009f), .172f, .174f, Bronze);
                    }
                if (name == "Heights" || name == "JumpGaps")
                    _paint.Ring(p + Up(h + .006f), .51f, .068f, Dark, 8);
                if (h > .38f)
                    _paint.Shrubs(new(p.X - box.Size.X * .5f, 0, p.Z - box.Size.Z * .5f), .64f);
            }
        Pillar(new(20.66f, 4.7f, 16.8f), 3.8f);
        _paint.Standard(new(23, 4.7f, 16.8f), 5.4f, false);
        for (int i = 0; i < 46; i++)
        {
            var q = Radial(i * 2.4f) * _paint.Range(7, 8.4f) + new Vector3(0, 0, 34);
            if (q.Z > 29 && i % 2 == 0) _paint.Shrubs(q, .53f);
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
        _paint.Shaft(p, p + Up(h), .56f, .46f, Stone, 12);
        _paint.Shaft(p, p + Up(.67f), .83f, .65f, Dark);
        _paint.Shaft(p + Up(.61f), p + Up(.72f), .66f, .66f, Bronze);
        _paint.Shaft(p + Up(h - .86f), p + Up(h - .5f), .51f, .64f, Dark);
        _paint.Shaft(p + Up(h - .55f), p + Up(h - .45f), .66f, .66f, Gold);
        _paint.Shaft(p + Up(h - .44f), p + Up(h + .15f), .67f, .78f, Chalk);
        if (p.Y < 1) _paint.Shrubs(p, .89f);
        for (int i = 0; i < 7; i++)
            _paint.Crown(p + Up(h + .12f) + Radial(i * 1.1f) * .52f, _paint.Range(.24f, .46f), Moss);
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

    private void Meadow()
    {
        var paint = (ShaderMaterial)_material.Duplicate();
        paint.SetShaderParameter("meadow", true);
        var tufts = new[] { _paint.Tuft(paint, false), _paint.Tuft(paint, true) };
        for (int i = -4; i < 4; i++)
            for (int j = -4; j < 4; j++)
                for (int type = 0; type < 2; type++)
                {
                    var positions = new List<Vector3>();
                    for (int k = 0; k < (type == 0 ? 2180 : 132); k++)
                    {
                        float x = 16 * i + _paint.Range(0, 16), z = 16 * j + _paint.Range(0, 16);
                        float patch = Sin(x * .81f + z * .58f) + Cos(z * 1.29f) + Sin(x * 2 - z * .43f);
                        if (Clearing(x, z) || patch < _paint.Range(-3, type == 1 ? 7 : .6f)) continue;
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
                        float s = _paint.Range(.55f, 1.18f);
                        mm.SetInstanceTransform(k, new Transform3D(new Basis(Vector3.Up, _paint.Range(0, Tau)).Scaled(Vector3.One * s), positions[k]));
                        mm.SetInstanceCustomData(k, new Color(_paint.Range(.78f, 1.33f), _paint.Range(.81f, 1.13f), _paint.Range(.7f, 1.22f)));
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
