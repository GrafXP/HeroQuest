using System;
using System.Collections.Generic;
using Godot;
using HeroQuest.Combat;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// Trees, bushes and rocks of the whole island. Every kind has a few shapes in up to three levels of
/// detail. When the camera has moved a few metres, each plant is given the level that suits its distance.
/// </summary>
public partial class Plants : Node3D
{
    private const int Stride = 16;

    private sealed class Shape
    {
        public MultiMeshInstance3D[] Levels;
        public float[] Reach;
        public float[] Rows;           // transform and tint of every plant of this shape
        public Vector3[] Spots;
        public float[][] Buffers;
    }

    private readonly List<Shape> _shapes = new();
    private Vector3 _seen = Vector3.One * 1e6f;
    private ShaderMaterial _paint;

    public void Build(Land land, Vector3 eye)
    {
        // Plants change places in their lists as the camera moves. The engine would blend every
        // place from its old owner to the new one: for one picture they would stand all over the land.
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        _paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/foliage.gdshader") };
        var leaf = Paint("7fa63a");
        var sorts = new (Land.Plant Kind, int Shapes, Action<Painter, int> Draw, float[] Reach)[]
        {
            (Land.Plant.Leaf, 5, (p, k) => p.Broadleaf(k, leaf), new[] { 46f, 170f, 1e9f }),
            (Land.Plant.Fir, 3, (p, k) => p.Fir(k, Paint("3d6b4c")), new[] { 46f, 170f, 1e9f }),
            (Land.Plant.Snag, 2, (p, k) => p.Snag(k), new[] { 60f, 500f }),
            (Land.Plant.Bush, 3, (p, k) => p.Bush(k, Paint("5f8f38")), new[] { 38f, 190f }),
            (Land.Plant.Rock, 4, (p, k) => p.Boulder(Up(.25f), 1f, Paint("a7a395"), .72f, .45f, k == 0 ? 3 : 2, k == 0 ? 8 : 6), new[] { 90f, 420f }),
        };
        foreach (var (kind, count, draw, reach) in sorts)
        {
            var mine = Array.FindAll(land.Plants, p => p.Kind == kind);
            for (int s = 0; s < count; s++)
            {
                var shape = new Shape { Reach = reach, Levels = new MultiMeshInstance3D[reach.Length], Buffers = new float[reach.Length][] };
                var some = new List<Land.Sprout>();
                for (int i = s; i < mine.Length; i += count) some.Add(mine[i]);
                if (some.Count == 0) continue;
                shape.Spots = new Vector3[some.Count];
                shape.Rows = new float[some.Count * Stride];
                for (int i = 0; i < some.Count; i++) Row(shape, i, some[i], land);
                Vector3[] hull = null;
                for (int k = 0; k < reach.Length; k++)
                {
                    var painter = new Painter(911 + 31 * s + 7 * (int)kind);
                    draw(painter, k);
                    if (kind == Land.Plant.Rock && k == 1) hull = painter.Points();
                    shape.Buffers[k] = new float[shape.Rows.Length];
                    shape.Levels[k] = new MultiMeshInstance3D
                    {
                        Name = $"{kind}{s}_{k}",
                        Multimesh = new MultiMesh
                        {
                            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = painter.Bake(_paint), InstanceCount = some.Count,
                            CustomAabb = new Aabb(new Vector3(0, -60, 0), new Vector3(land.Width, 340, land.Depth)),
                        },
                        // Bushes and far trees throw no shadow; the ground below them is already painted darker.
                        CastShadow = k == 0 || k == 1 && kind is Land.Plant.Leaf or Land.Plant.Fir ? GeometryInstance3D.ShadowCastingSetting.DoubleSided : GeometryInstance3D.ShadowCastingSetting.Off,
                    };
                    AddChild(shape.Levels[k]);
                }
                _shapes.Add(shape);
                Collide(kind, some, hull);
            }
        }
        Sort(eye);
    }

    private static void Row(Shape shape, int i, Land.Sprout plant, Land land)
    {
        var rng = new System.Random(i * 31 + (int)(plant.At.X * 7) + (int)(plant.At.Z * 131));
        float Range(float a, float b) => Mathf.Lerp(a, b, rng.NextSingle());
        float s = plant.Scale;
        var at = plant.At;
        var basis = new Basis(Vector3.Up, plant.Yaw);
        if (plant.Kind == Land.Plant.Rock)
        {
            // Rocks follow the slope and sit in the ground.
            basis = new Basis(new Quaternion(Vector3.Up, Vector3.Up.Lerp(land.NormalAt(at.X, at.Z), .7f).Normalized())) * basis;
            at.Y -= .16f * s;
        }
        basis = basis.Scaled(Vector3.One * s);
        float wood = land.Sample(land.A, 1, at.X, at.Z), moor = land.Sample(land.A, 0, at.X, at.Z), peaks = land.Sample(land.A, 2, at.X, at.Z), dead = land.Sample(land.A, 3, at.X, at.Z);
        var tint = new Color(1, 1, 1) * Range(.86f, 1.12f);
        if (plant.Kind == Land.Plant.Leaf)
        {
            float dice = rng.NextSingle();
            // Open country keeps some of the gold and copper of the test meadow, the deep wood is green.
            var hue = dice < .07f * (1f - wood) ? new Color(3.1f, .62f, .5f) : dice < .19f * (1f - wood) ? new Color(3.9f, 1.25f, .4f) : dice < .42f ? new Color(1.75f, 1.32f, .62f) : new Color(1f, 1f, 1f);
            tint *= hue;
            tint = tint.Lerp(new Color(.52f, .74f, .62f) * Range(.8f, 1.15f), wood * .85f);
        }
        else if (plant.Kind == Land.Plant.Rock)
        {
            tint = tint.Lerp(new Color(.72f, .82f, 1f) * .92f, Mathf.Max(peaks, moor * .5f));
            tint = tint.Lerp(new Color(.52f, .42f, .47f), dead);
        }
        else if (plant.Kind == Land.Plant.Bush) tint = tint.Lerp(new Color(1.5f, .95f, .9f), moor * .8f).Lerp(new Color(.7f, .85f, .8f), wood * .7f);
        shape.Spots[i] = at;
        var row = new[]
        {
            basis.X.X, basis.Y.X, basis.Z.X, at.X, basis.X.Y, basis.Y.Y, basis.Z.Y, at.Y, basis.X.Z, basis.Y.Z, basis.Z.Z, at.Z, tint.R, tint.G, tint.B, 1f,
        };
        row.CopyTo(shape.Rows, i * Stride);
    }

    /// <summary>Trunks and rocks stop the hero. Bushes do not.</summary>
    private void Collide(Land.Plant kind, List<Land.Sprout> plants, Vector3[] hull)
    {
        if (kind == Land.Plant.Bush) return;
        var rock = kind == Land.Plant.Rock ? new ConvexPolygonShape3D { Points = hull } : null;
        foreach (var plant in plants)
        {
            var body = new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0 };
            if (rock != null)
            {
                body.Transform = new Transform3D(new Basis(Vector3.Up, plant.Yaw), plant.At + Vector3.Down * .16f * plant.Scale);
                var points = Array.ConvertAll(hull, p => p * plant.Scale);
                body.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = points } });
            }
            else
            {
                body.Position = plant.At;
                body.AddToGroup("noclimb");
                float high = 3.4f * plant.Scale;
                body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = .34f * plant.Scale, Height = high }, Position = Vector3.Up * high / 2f });
            }
            AddChild(body);
        }
    }

    public override void _Process(double delta)
    {
        if (GetViewport().GetCamera3D() is not { } camera || camera.GlobalPosition.DistanceSquaredTo(_seen) < 36f) return;
        Sort(camera.GlobalPosition);
    }

    private void Sort(Vector3 eye)
    {
        _seen = eye;
        Span<int> filled = stackalloc int[3];
        foreach (var shape in _shapes)
        {
            filled.Clear();
            for (int i = 0; i < shape.Spots.Length; i++)
            {
                float far = shape.Spots[i].DistanceSquaredTo(eye);
                int level = 0;
                while (level < shape.Reach.Length && far > shape.Reach[level] * shape.Reach[level]) level++;
                if (level == shape.Reach.Length) continue;
                Array.Copy(shape.Rows, i * Stride, shape.Buffers[level], filled[level]++ * Stride, Stride);
            }
            for (int k = 0; k < shape.Levels.Length; k++)
            {
                shape.Levels[k].Visible = filled[k] > 0;
                if (filled[k] == 0) continue;
                shape.Levels[k].Multimesh.Buffer = shape.Buffers[k];
                shape.Levels[k].Multimesh.VisibleInstanceCount = filled[k];
            }
        }
    }
}
