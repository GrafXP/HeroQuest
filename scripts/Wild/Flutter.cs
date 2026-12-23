using Godot;
using HeroQuest.Dungeon;
using HeroQuest.World;
using HeroQuest.World.Island;

namespace HeroQuest.Wild;

/// <summary>Butterflies over the grass by day, dragonflies at the water, fireflies in the dark. Always around the hero, never counted.</summary>
public partial class Flutter : Node3D
{
    private const int Many = 26;
    private const float Reach = 17f;
    private readonly Vector3[] _at = new Vector3[Many], _way = new Vector3[Many];
    private readonly float[] _turn = new float[Many], _show = new float[Many];
    private MultiMesh _wings, _sparks;
    private float _clock;

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetNormal(Vector3.Up);
        // Two pairs of wings. The distance from the body goes into UV.x, for the beat.
        foreach (int s in new[] { -1, 1 })
            foreach (var (a, b, c) in new[] { (new Vector2(0, -.012f), new Vector2(.055f, -.05f), new Vector2(.05f, .008f)), (new Vector2(0, -.012f), new Vector2(.05f, .008f), new Vector2(0, .012f)), (new Vector2(0, .004f), new Vector2(.04f, .012f), new Vector2(.03f, .05f)), (new Vector2(0, .004f), new Vector2(.03f, .05f), new Vector2(0, .02f)) })
                foreach (var p in new[] { a, b, c }) { tool.SetUV(new Vector2(p.X * 18f, 0)); tool.AddVertex(new Vector3(p.X * s, 0, p.Y)); }
        tool.SetMaterial(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/flutter.gdshader") });
        _wings = Swarm(tool.Commit());
        var glow = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, EmissionEnabled = true, Emission = new Color("d8ff7a"), EmissionEnergyMultiplier = 2.2f };
        _sparks = Swarm(new SphereMesh { Radius = .022f, Height = .044f, RadialSegments = 6, Rings = 3, Material = glow });
        for (int i = 0; i < Many; i++) _at[i] = Vector3.One * 9999f;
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
        for (int i = 0; i < Many; i++)
        {
            bool spark = light < .35f;
            if (_at[i].DistanceSquaredTo(middle) > Reach * Reach * 1.3f)
            {
                var at = middle + Painter.Radial(GD.Randf() * Mathf.Tau) * Reach * Mathf.Sqrt(.1f + .9f * GD.Randf());
                int kind = Lives(at, out float low);
                _at[i] = at with { Y = low + (spark ? .3f + 1.6f * GD.Randf() : .25f + .8f * GD.Randf()) };
                _show[i] = kind == 0 || i % 3 != 0 && !spark && kind == 1 && i > 15 ? 0f : kind;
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
            var flat = new Vector3(_way[i].X, 0, _way[i].Z).Normalized();
            float size = _show[i] <= 0f ? 0f : 1f;
            _wings.SetInstanceTransform(i, new Transform3D(Basis.LookingAt(flat.LengthSquared() > .5f ? flat : Vector3.Forward).Scaled(Vector3.One * (spark ? 0f : size * (_show[i] > 1.5f ? .8f : 1f + .5f * (i % 3 == 0 ? 1f : 0f)))), _at[i]));
            _wings.SetInstanceColor(i, _show[i] > 1.5f ? new Color("57c6d8") : (i % 5) switch { 0 => new Color("ffd75a"), 1 => new Color("fff5e0"), 2 => new Color("e8793a"), 3 => new Color("8fa8ff"), _ => new Color("f0a6c8") });
            float blink = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(_clock * (.9f + .05f * (i % 7)) + i * 2.3f)), 3f);
            _sparks.SetInstanceTransform(i, new Transform3D(Basis.FromScale(Vector3.One * (spark ? size * blink * 1.2f : 0f)), _at[i]));
            _sparks.SetInstanceColor(i, new Color("d8ff7a"));
        }
    }
}
