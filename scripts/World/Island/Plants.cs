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
        var sorts = new (Land.Plant Kind, int Shapes, Action<Painter, int, int> Draw, float[] Reach)[]
        {
            (Land.Plant.Leaf, 10, (p, k, s) => p.Broadleaf(k, leaf, s), new[] { 46f, 170f, 1e9f }),
            (Land.Plant.Fir, 6, (p, k, s) => p.Fir(k, Paint("407956"), s), new[] { 46f, 170f, 1e9f }),
            (Land.Plant.Snag, 4, (p, k, _) => p.Snag(k), new[] { 60f, 500f }),
            (Land.Plant.Bush, 4, (p, k, _) => p.Bush(k, Paint("5f8f38")), new[] { 38f, 165f }),
            (Land.Plant.Rock, 8, (p, k, s) => p.Outcrop(k, s), new[] { 65f, 480f }),
            (Land.Plant.Fern, 3, (p, _, _) => p.Fern(), new[] { 47f }),
            (Land.Plant.Flowers, 4, (p, _, s) => p.Wildflowers(s), new[] { 54f }),
            (Land.Plant.Rushes, 3, (p, _, _) => p.Rushes(), new[] { 108f }),
            (Land.Plant.Gravel, 3, (p, _, _) => p.Gravel(), new[] { 38f }),
            (Land.Plant.Driftwood, 3, (p, _, _) => p.Driftwood(), new[] { 85f }),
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
                    draw(painter, k, s);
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
                        // The smallest tufts and the distant silhouettes use the shade baked into the ground.
                        CastShadow = k == 0 && kind is not (Land.Plant.Fern or Land.Plant.Flowers or Land.Plant.Gravel)
                            || k == 1 && kind is Land.Plant.Leaf or Land.Plant.Fir ? GeometryInstance3D.ShadowCastingSetting.DoubleSided : GeometryInstance3D.ShadowCastingSetting.Off,
                    };
                    AddChild(shape.Levels[k]);
                }
                _shapes.Add(shape);
                Collide(kind, some, hull, land);
            }
        }
        Sort(eye);
    }

    private static Transform3D Placement(Land.Sprout plant, Land land)
    {
        var at = plant.At;
        var basis = new Basis(Vector3.Up, plant.Yaw);
        if (plant.Kind is Land.Plant.Rock or Land.Plant.Fern or Land.Plant.Flowers or Land.Plant.Gravel or Land.Plant.Driftwood)
        {
            var normal = land.NormalAt(at.X, at.Z);
            if (plant.Kind == Land.Plant.Rock)
            {
                normal = Vector3.Up.Lerp(normal, .7f).Normalized();
                at.Y -= .16f * plant.Scale;
            }
            basis = new Basis(new Quaternion(Vector3.Up, normal)) * basis;
        }
        return new Transform3D(basis, at);
    }

    private static void Row(Shape shape, int i, Land.Sprout plant, Land land)
    {
        var rng = new System.Random(i * 31 + (int)(plant.At.X * 7) + (int)(plant.At.Z * 131));
        float Range(float a, float b) => Mathf.Lerp(a, b, rng.NextSingle());
        var frame = Placement(plant, land);
        var at = frame.Origin;
        var basis = frame.Basis.Scaled(Vector3.One * plant.Scale);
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
        else if (plant.Kind is Land.Plant.Rock or Land.Plant.Gravel)
        {
            tint = tint.Lerp(new Color(.72f, .82f, 1f) * .92f, Mathf.Max(peaks, moor * .5f));
            tint = tint.Lerp(new Color(.52f, .42f, .47f), dead);
        }
        else if (plant.Kind == Land.Plant.Bush) tint = tint.Lerp(new Color(1.5f, .95f, .9f), moor * .8f).Lerp(new Color(.7f, .85f, .8f), wood * .7f);
        else if (plant.Kind == Land.Plant.Flowers) tint = tint.Lerp(new Color(.96f, .54f, 2.6f), moor);
        else if (plant.Kind == Land.Plant.Fern) tint = tint.Lerp(new Color(.62f, .85f, .89f), wood);
        // The last channel carries snow cover on stone and enables camera clearing for tall crowns.
        float special = plant.Kind is Land.Plant.Rock or Land.Plant.Gravel ? land.Sample(land.B, 2, at.X, at.Z)
            : plant.Kind is Land.Plant.Leaf or Land.Plant.Fir ? 1f : 0f;
        shape.Spots[i] = at;
        var row = new[]
        {
            basis.X.X, basis.Y.X, basis.Z.X, at.X, basis.X.Y, basis.Y.Y, basis.Z.Y, at.Y, basis.X.Z, basis.Y.Z, basis.Z.Z, at.Z, tint.R, tint.G, tint.B, special,
        };
        row.CopyTo(shape.Rows, i * Stride);
    }

    /// <summary>Trunks and rocks stop the hero. Bushes do not.</summary>
    private void Collide(Land.Plant kind, List<Land.Sprout> plants, Vector3[] hull, Land land)
    {
        if (kind is not (Land.Plant.Leaf or Land.Plant.Fir or Land.Plant.Snag or Land.Plant.Rock)) return;
        foreach (var plant in plants)
        {
            var body = new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0 };
            if (hull != null)
            {
                body.Transform = Placement(plant, land);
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
