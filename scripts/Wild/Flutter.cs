using Godot;
using HeroQuest.Dungeon;
using HeroQuest.World;
using HeroQuest.World.Island;

namespace HeroQuest.Wild;

/// <summary>Butterflies over the grass by day, dragonflies at the water, fireflies in the dark. Always around the hero, never counted.</summary>
public partial class Flutter : Node3D
{
    private const int Many = 40;
    private const float Reach = 13.5f;
    private readonly Vector3[] _at = new Vector3[Many], _way = new Vector3[Many];
    private readonly float[] _turn = new float[Many], _show = new float[Many], _grown = new float[Many];
    private static readonly Color Teal = new("57c6d800"), Glow = new("c8f04a");
    private static readonly Color[] Hues = { new("ffc21f"), new("fff5e0"), new("f0601c"), new("4f7dff"), new("f06aa8") };
    private MultiMesh _wings, _sparks;
    private float _clock;
    private bool _night;

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetNormal(Vector3.Up);
        // One mesh for both daylight insects. UV2 holds the dragonfly outline in
        // millimetres, and instance alpha selects the shape. UV measures from the
        // centre of a wing to its rim and counts the veins around it.
        void Point(int side, Vector2 butterfly, Vector2 dragonfly, float radius, float vein)
        {
            tool.SetUV(new Vector2(radius, vein));
            tool.SetUV2(new Vector2(dragonfly.X * side, dragonfly.Y));
            tool.AddVertex(new Vector3(butterfly.X * side, 0, butterfly.Y) * .001f);
        }

        void Wing(int side, Vector2 center, Vector2 dart, Vector2[] rim, Vector2[] narrow)
        {
            for (int j = 0; j < rim.Length; j++)
            {
                int next = (j + 1) % rim.Length;
                Point(side, center, dart, 0, 0);
                Point(side, rim[j], narrow[j], 1, j);
                Point(side, rim[next], narrow[next], 1, j + 1);
            }
        }

        foreach (int side in new[] { -1, 1 })
        {
            Wing(side, new(26, -14), new(38, -10),
                new Vector2[] { new(1, -9), new(18, -28), new(37, -44), new(51, -48), new(57, -39), new(55, -24), new(52, -10), new(45, 1), new(30, 6), new(2, 5) },
                new Vector2[] { new(1, -8), new(20, -14), new(47, -20), new(66, -21), new(74, -17), new(74, -13), new(66, -9), new(48, -5), new(27, -4), new(1, -3) });
            Wing(side, new(21, 20), new(34, 8),
                new Vector2[] { new(2, 4), new(30, 6), new(45, 1), new(46, 18), new(41, 29), new(31, 38), new(20, 47), new(10, 40), new(4, 27) },
                new Vector2[] { new(1, -2), new(27, 0), new(52, 3), new(69, 9), new(72, 15), new(65, 19), new(41, 19), new(20, 14), new(1, 4) });
            // Thorax, tapering abdomen and feelers stay still as the wings beat.
            Point(side, new(0, -19), new(0, -22), -1, 0);
            Point(side, new(5, -6), new(5, -5), -1, 0);
            Point(side, new(0, 30), new(0, 69), -1, 1);
            Point(side, new(0, -14), new(0, -9), -1, 0);
            Point(side, new(2, -13), new(5, -14), -1, 0);
            Point(side, new(13, -32), new(0, -23), -1, 0);
        }
        tool.SetMaterial(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/flutter.gdshader") });
        _wings = Swarm(tool.Commit());
        _sparks = Swarm(new QuadMesh { Size = Vector2.One * .42f, Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/spark.gdshader") } });
        _sparks.VisibleInstanceCount = 0;
        for (int i = 0; i < Many; i++)
        {
            _at[i] = Vector3.One * 9999f;
            _sparks.SetInstanceColor(i, Glow);
        }
    }

    private MultiMesh Swarm(Mesh mesh)
    {
        var swarm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = Many };
        AddChild(new MultiMeshInstance3D { Multimesh = swarm, TopLevel = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(Vector3.One * -9000f, Vector3.One * 18000f) });
        return swarm;
    }

    /// <summary>0 nothing, 1 butterflies, 2 dragonflies.</summary>
    private static int Lives(Vector3 at, out float ground)
    {
        ground = at.Y;
        if (Water.At(at, out var wet) && wet.Depth > .1f) { ground = wet.Level; return wet.Level > 1f || Land.Current == null ? 2 : 0; }
        if (Land.Current is not { } land) { ground = 0f; return 1; }
        ground = land.HeightAt(at.X, at.Z);
        return land.NormalAt(at.X, at.Z).Y > .8f && land.Sample(land.B, 3, at.X, at.Z) > .3f && land.Sample(land.B, 2, at.X, at.Z) < .2f ? 1 : 0;
    }

    public override void _Process(double delta)
    {
        if (DungeonDirector.Hero(this) is not { } hero) return;
        float dt = Mathf.Min(.05f, (float)delta), light = DayNight.LightAt(this);
        _clock += dt;
        var middle = hero.GlobalPosition;
        bool spark = light < .35f;
        if (spark != _night)
        {
            _night = spark;
            _wings.VisibleInstanceCount = spark ? 0 : Many;
            _sparks.VisibleInstanceCount = spark ? Many : 0;
        }
        for (int i = 0; i < Many; i++)
        {
            if (_at[i].DistanceSquaredTo(middle) > Reach * Reach * 1.3f)
            {
                // The first ones are everywhere. Later ones come from the edge, where they are still too small to be seen.
                bool first = _at[i].Y > 9000f || _at[i].DistanceSquaredTo(middle) > 900f;
                var at = middle + Painter.Radial(GD.Randf() * Mathf.Tau) * Reach * (first ? Mathf.Sqrt(.1f + .9f * GD.Randf()) : .9f + .2f * GD.Randf());
                _grown[i] = 0f;
                int kind = Lives(at, out float low);
                _at[i] = at with { Y = low + (spark ? .3f + 1.6f * GD.Randf() : .25f + .8f * GD.Randf()) };
                _show[i] = kind;
                _wings.SetInstanceColor(i, kind == 2 ? Teal : Hues[i % Hues.Length]);
                _way[i] = Painter.Radial(GD.Randf() * Mathf.Tau);
            }
            if ((_turn[i] -= dt) <= 0f)
            {
                _turn[i] = .25f + .9f * GD.Randf();
                Lives(_at[i], out float low);
                float want = low + (spark ? .9f : .55f) + .35f * Mathf.Sin(i * 1.7f + _clock);
                _way[i] = _way[i].Rotated(Vector3.Up, (GD.Randf() - .5f) * 2.6f) with { Y = Mathf.Clamp((want - _at[i].Y) * 1.6f, -.8f, .8f) };
            }
            float pace = spark ? .28f : _show[i] > 1.5f ? 2.6f * Mathf.Max(0f, Mathf.Sin(_clock * 1.3f + i)) : .75f;
            _at[i] += _way[i] * pace * dt + Vector3.Up * (spark ? 0f : .35f * Mathf.Sin(_clock * 9f + i * 2f) * dt);
            _grown[i] = Mathf.Min(1f, _grown[i] + dt * 1.2f);
            float size = _show[i] <= 0f ? 0f : _grown[i] * (1f - Mathf.SmoothStep(Reach * .78f, Reach * 1.1f, _at[i].DistanceTo(middle)));
            if (spark)
            {
                float blink = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(_clock * (.9f + .05f * (i % 7)) + i * 2.3f)), 3f);
                _sparks.SetInstanceTransform(i, new Transform3D(Basis.FromScale(Vector3.One * (size * blink)), _at[i]));
            }
            else
            {
                var flat = new Vector3(_way[i].X, 0, _way[i].Z).Normalized();
                var facing = Basis.LookingAt(flat.LengthSquared() > .5f ? flat : Vector3.Forward);
                float scale = size * (_show[i] > 1.5f ? 1.3f : i % 3 == 0 ? 2.1f : 1.5f);
                _wings.SetInstanceTransform(i, new Transform3D(facing.Scaled(Vector3.One * scale), _at[i]));
            }
        }
    }
}
