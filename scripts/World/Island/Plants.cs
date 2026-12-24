using System;
using System.Collections.Generic;
using Godot;
using HeroQuest.Combat;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// Trees, bushes and rocks of the whole island. Every kind has a few shapes in up to three levels of
/// detail. When the camera has moved a few metres, each plant is given the level that suits its distance.
/// Between two levels there is a stretch where a plant has both of them: the next one grows out of the middle
/// of every branch and clump, then the old one folds up inside of it. The shader does that by distance. At the
/// end of the last level a plant shrinks into the ground. So nothing ever jumps.
/// </summary>
public partial class Plants : Node3D
{
    private const int Stride = 16;

    private sealed class Shape
    {
        public Patch[][] Levels;       // for each level the patch that each plant belongs to
        public Patch[] Patches;
        public (float From, float To)[] Reach;
        public byte[] Has;             // one bit for each level a plant is listed in
        public Vector3 Seen = Vector3.One * 1e6f;
        public float[] Rows;           // transform and tint of every plant of this shape
        public Vector3[] Spots;
    }

    /// <summary>
    /// The plants of one shape and level on one piece of land. The engine leaves out what is not in the picture, or not
    /// in one of the maps of the shadows, but only as a whole.
    /// </summary>
    private sealed class Patch
    {
        public MultiMeshInstance3D Node;
        public readonly List<int> Plants = new();
        public float[] Buffer;
        public int Level;
        public bool Stale;
    }

    /// <summary>A shape is sorted again after so many metres, and a few shapes at most in one picture.</summary>
    private const float Stale = 2f;
    private const int Turns = 4;
    /// <summary>How much longer than visible a plant stays listed. More than the camera gets ahead of the sorting.</summary>
    private const float Slack = 4.5f;
    private const float Endless = 1e9f;
    private static readonly StringName Eye = "eye";

    private readonly List<Shape> _shapes = new();
    private int _turn;
    private ShaderMaterial _paint;

    public void Build(Land land, Vector3 eye)
    {
        // Plants change places in their lists as the camera moves. The engine would blend every
        // place from its old owner to the new one: for one picture they would stand all over the land.
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        _paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/foliage.gdshader") };
        var leaf = Paint("7fa63a");
        var sorts = new (Land.Plant Kind, int Shapes, Action<Painter, int, int> Draw, (float From, float To)[] Reach)[]
        {
            // Every level blends into the next one between these two distances.
            (Land.Plant.Leaf, 10, (p, k, s) => p.Broadleaf(k, leaf, s), new[] { (28f, 42f), (108f, 150f), (Endless, Endless) }),
            (Land.Plant.Fir, 6, (p, k, s) => p.Fir(k, Paint("407956"), s), new[] { (28f, 42f), (108f, 150f), (Endless, Endless) }),
            (Land.Plant.Snag, 4, (p, k, _) => p.Snag(k), new[] { (42f, 62f), (350f, 500f) }),
            (Land.Plant.Bush, 4, (p, k, _) => p.Bush(k, Paint("5f8f38")), new[] { (26f, 40f), (115f, 175f) }),
            (Land.Plant.Rock, 8, (p, k, s) => p.Outcrop(k, s), new[] { (46f, 66f), (330f, 480f) }),
            (Land.Plant.Fern, 3, (p, _, _) => p.Fern(), new[] { (30f, 50f) }),
            (Land.Plant.Flowers, 4, (p, _, s) => p.Wildflowers(s), new[] { (34f, 56f) }),
            (Land.Plant.Rushes, 3, (p, _, _) => p.Rushes(), new[] { (68f, 110f) }),
            (Land.Plant.Gravel, 3, (p, _, _) => p.Gravel(), new[] { (24f, 40f) }),
            (Land.Plant.Driftwood, 3, (p, _, _) => p.Driftwood(), new[] { (56f, 88f) }),
        };
        foreach (var (kind, count, draw, reach) in sorts)
        {
            var mine = Array.FindAll(land.Plants, p => p.Kind == kind);
            for (int s = 0; s < count; s++)
            {
                var shape = new Shape { Reach = reach, Levels = new Patch[reach.Length][] };
                var patches = new List<Patch>();
                var some = new List<Land.Sprout>();
                // A plant without a size has made room for something. It keeps its number, or all the others would change.
                var numbers = new List<int>();
                for (int i = s; i < mine.Length; i += count)
                {
                    if (mine[i].Scale <= 0f) continue;
                    some.Add(mine[i]);
                    numbers.Add(i / count);
                }
                if (some.Count == 0) continue;
                shape.Has = new byte[some.Count];
                shape.Spots = new Vector3[some.Count];
                shape.Rows = new float[some.Count * Stride];
                for (int i = 0; i < some.Count; i++) Row(shape, i, some[i], land, numbers[i]);
                Vector3[] hull = null;
                for (int k = 0; k < reach.Length; k++)
                {
                    var painter = new Painter(911 + 31 * s + 7 * (int)kind) { Folds = true };
                    draw(painter, k, s);
                    if (kind == Land.Plant.Rock && k == 1) hull = painter.Points();
                    var mesh = painter.Bake(_paint);
                    var (from, to) = reach[k];
                    bool tree = kind is Land.Plant.Leaf or Land.Plant.Fir;
                    // Trees are worth the effort. The side of a piece is as long as they can be seen, so there are nine around the camera at most.
                    float side = !tree ? Endless : to < Endless ? to + Slack : 300f;
                    var pieces = new Dictionary<(int, int), Patch>();
                    shape.Levels[k] = new Patch[some.Count];
                    for (int i = 0; i < some.Count; i++)
                    {
                        var cell = ((int)(shape.Spots[i].X / side), (int)(shape.Spots[i].Z / side));
                        if (to < Endless) cell = (cell.Item1 % 3, cell.Item2 % 3);
                        if (!pieces.TryGetValue(cell, out var patch)) pieces[cell] = patch = new Patch { Level = k };
                        patch.Plants.Add(i);
                        shape.Levels[k][i] = patch;
                    }
                    foreach (var patch in pieces.Values)
                    {
                        patch.Buffer = new float[patch.Plants.Count * Stride];
                        patch.Node = new MultiMeshInstance3D
                        {
                            Name = $"{kind}{s}p{patches.Count}_{k}", Visible = false,
                            Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh, InstanceCount = patch.Plants.Count },
                            // The smallest tufts and the distant silhouettes use the shade baked into the ground.
                            CastShadow = k == 0 && kind is not (Land.Plant.Fern or Land.Plant.Flowers or Land.Plant.Gravel) || k == 1 && tree
                                ? GeometryInstance3D.ShadowCastingSetting.DoubleSided : GeometryInstance3D.ShadowCastingSetting.Off,
                        };
                        // Where it fades in and out, and what comes after it: 0 the next level, 1 nothing, 2 the next level, but without a shadow.
                        patch.Node.SetInstanceShaderParameter("span", new Vector4(k > 0 ? reach[k - 1].From : -1f, k > 0 ? reach[k - 1].To : -1f, from, to));
                        patch.Node.SetInstanceShaderParameter("last", k == reach.Length - 1 ? 1f : k == 0 && !tree ? 2f : 0f);
                        AddChild(patch.Node);
                        patches.Add(patch);
                    }
                }
                shape.Patches = patches.ToArray();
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

    private static void Row(Shape shape, int i, Land.Sprout plant, Land land, int number)
    {
        var rng = new System.Random(number * 31 + (int)(plant.At.X * 7) + (int)(plant.At.Z * 131));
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
        // On the sand of the coast dead wood is white, and the stiff grass is pale.
        else if (plant.Kind == Land.Plant.Snag) tint *= new Color(1f, 1f, 1f).Lerp(new Color(2.3f, 2.45f, 2.7f), Mathf.SmoothStep(.15f, .4f, land.Sample(land.B, 1, at.X, at.Z)));
        else if (plant.Kind == Land.Plant.Rushes) tint = tint.Lerp(new Color(1.7f, 1.35f, 1.5f), Mathf.SmoothStep(.15f, .4f, land.Sample(land.B, 1, at.X, at.Z)));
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
        if (GetViewport().GetCamera3D() is not { } camera) return;
        var eye = camera.GlobalPosition;
        _paint.SetShaderParameter(Eye, eye);
        // Somewhere else altogether: the whole picture is new.
        if (_shapes.Count > 0 && _shapes[_turn].Seen.DistanceSquaredTo(eye) > 900f) { Sort(eye); return; }
        for (int i = 0, left = Turns; i < _shapes.Count && left > 0; i++)
        {
            _turn = (_turn + 1) % _shapes.Count;
            if (_shapes[_turn].Seen.DistanceSquaredTo(eye) < Stale * Stale) continue;
            Sort(_shapes[_turn], eye);
            left--;
        }
    }

    private void Sort(Vector3 eye)
    {
        _paint.SetShaderParameter(Eye, eye);
        foreach (var shape in _shapes) Sort(shape, eye);
    }

    private static void Sort(Shape shape, Vector3 eye)
    {
        shape.Seen = eye;
        int levels = shape.Reach.Length;
        Span<float> near = stackalloc float[levels], far = stackalloc float[levels];
        for (int k = 0; k < levels; k++)
        {
            float a = k == 0 ? 0f : Mathf.Max(0f, shape.Reach[k - 1].From - Slack), b = shape.Reach[k].To + Slack;
            (near[k], far[k]) = (a * a, b * b);
        }
        for (int i = 0; i < shape.Spots.Length; i++)
        {
            float d = shape.Spots[i].DistanceSquaredTo(eye);
            int has = 0;
            for (int k = 0; k < levels; k++) if (d >= near[k] && d <= far[k]) has |= 1 << k;
            int changed = has ^ shape.Has[i];
            if (changed == 0) continue;
            shape.Has[i] = (byte)has;
            for (int k = 0; k < levels; k++) if ((changed & 1 << k) != 0) shape.Levels[k][i].Stale = true;
        }
        // Most lists are the same as before. Only the others go to the graphics card again.
        foreach (var patch in shape.Patches)
        {
            if (!patch.Stale) continue;
            patch.Stale = false;
            int filled = 0;
            Vector3 low = Vector3.Inf, high = -Vector3.Inf;
            foreach (int i in patch.Plants)
            {
                if ((shape.Has[i] & 1 << patch.Level) == 0) continue;
                Array.Copy(shape.Rows, i * Stride, patch.Buffer, filled++ * Stride, Stride);
                (low, high) = (low.Min(shape.Spots[i]), high.Max(shape.Spots[i]));
            }
            patch.Node.Visible = filled > 0;
            if (filled == 0) continue;
            // Room for the tallest crowns around the places where they stand.
            patch.Node.Multimesh.CustomAabb = new Aabb(low - new Vector3(10, 6, 10), high - low + new Vector3(20, 28, 20));
            patch.Node.Multimesh.Buffer = patch.Buffer;
            patch.Node.Multimesh.VisibleInstanceCount = filled;
        }
    }
}
