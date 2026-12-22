using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.World.Island;

/// <summary>
/// The sea, the lake and the rivers. The hero can wade. Until swimming exists, deep water carries them
/// back to the last dry ground they stood on.
/// </summary>
public partial class Waters : Node3D
{
    /// <summary>Water above the feet that the hero can still walk through.</summary>
    public const float Wade = 1.15f;
    public int Rescues { get; private set; }

    private Land _land;
    private ImageTexture _heights, _shore;
    private readonly Queue<(Vector3 At, float Yaw)> _dry = new();
    private float _tick, _splash;
    private bool _wet;
    private Vector3 _last;

    public void Build(Land land)
    {
        _land = land;
        _heights = land.HeightTexture();
        _shore = land.Texture(land.C);
        void Add(string name, Mesh mesh, Vector3 at = default) => AddChild(new MeshInstance3D { Name = name, Mesh = mesh, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });

        Add("Sea", new PlaneMesh { Size = new Vector2(7000, 7000), Material = Paint(0) }, new Vector3(600, 0, 500));
        Add("Lake", Lake(Paint(1)));
        var river = Paint(2);
        for (int i = 0; i < land.Rivers.Length; i++) Add($"River{i}", Ribbon(land.Rivers[i], river));
    }

    /// <summary>The paint of the sea (0), of still water (1) or of running water (2).</summary>
    public ShaderMaterial Paint(int kind)
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water.gdshader") };
        paint.SetShaderParameter("kind", kind);
        paint.SetShaderParameter("ground", _heights);
        paint.SetShaderParameter("land_c", _shore);
        paint.SetShaderParameter("land_size", new Vector2(_land.Width, _land.Depth));
        paint.SetShaderParameter("sink", new Vector3(_land.SinkCenter.X, _land.SinkCenter.Y, _land.SinkRadius + 25f));
        return paint;
    }

    /// <summary>Every square of 4 m that has lake water in it.</summary>
    private Mesh Lake(Material paint)
    {
        const int cell = 4;
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetNormal(Vector3.Up);
        for (int z = 440; z < 740; z += cell)
            for (int x = 660; x < 1040; x += cell)
            {
                bool any = false;
                for (int k = 0; k < 9 && !any; k++) any = Mathf.IsEqualApprox(_land.Water[(z + k / 3 * 2) * _land.Width + x + k % 3 * 2], 12f, .01f);
                if (!any) continue;
                Vector3 a = new(x, 12, z), b = new(x + cell, 12, z), c = new(x, 12, z + cell), d = new(x + cell, 12, z + cell);
                foreach (var p in new[] { a, b, c, b, d, c }) tool.AddVertex(p);
            }
        tool.SetMaterial(paint);
        return tool.Commit();
    }

    /// <summary>Running water along a line of points: x, height, z and half the width.</summary>
    public static Mesh Ribbon(Vector4[] line, Material paint)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.TriangleStrip);
        float along = 0f;
        for (int i = 0; i < line.Length; i++)
        {
            var here = new Vector3(line[i].X, line[i].Y, line[i].Z);
            var before = line[Mathf.Max(0, i - 1)];
            var after = line[Mathf.Min(line.Length - 1, i + 1)];
            var step = new Vector3(after.X - before.X, after.Y - before.Y, after.Z - before.Z);
            var flat = new Vector3(step.X, 0, step.Z);
            var side = flat.Normalized().Cross(Vector3.Up) * line[i].W;
            float fall = Mathf.Clamp(-step.Y / Mathf.Max(.1f, flat.Length()) * 2.2f - .12f, 0f, 1f);
            if (i > 0) along += new Vector3(here.X - before.X, here.Y - before.Y, here.Z - before.Z).Length();
            tool.SetNormal(step.Cross(side).Normalized() * (step.Cross(side).Y < 0 ? -1 : 1));
            tool.SetColor(new Color(fall, 0, 0));
            tool.SetUV(new Vector2(along, 0));
            tool.AddVertex(here - side + Vector3.Up * .03f);
            tool.SetUV(new Vector2(along, 1));
            tool.AddVertex(here + side + Vector3.Up * .03f);
        }
        tool.SetMaterial(paint);
        return tool.Commit();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_land == null || DungeonDirector.Hero(this) is not { } hero || hero.Current == PlayerController.State.Dead) return;
        float dt = (float)delta;
        var feet = hero.GlobalPosition;
        float level = _land.WaterAt(feet.X, feet.Z), under = level - feet.Y;
        _splash -= dt;
        bool wet = under > .06f;
        if (wet && _splash <= 0f && (!_wet || hero.HorizontalSpeed > 1f))
        {
            bool dive = !_wet && hero.Velocity.Y < -5f;
            _splash = dive ? .5f : Mathf.Lerp(.5f, .26f, Mathf.Clamp(hero.HorizontalSpeed / 7f, 0f, 1f));
            Sfx.Play(dive ? "splash" : "step_water", feet, dive ? 0f : Mathf.Lerp(-6f, 0f, Mathf.Clamp(hero.HorizontalSpeed / 6f, 0f, 1f)));
            Spray(new Vector3(feet.X, level + .05f, feet.Z), dive ? 1.4f : .5f);
        }
        _wet = wet;
        if (under > .8f) hero.DouseTorch();
        if (under > Wade)
        {
            Rescue(hero, new Vector3(feet.X, level, feet.Z));
            return;
        }
        if ((_tick -= dt) > 0f || !hero.IsOnFloor() || hero.Current != PlayerController.State.Move || under > -.05f) return;
        _tick = .25f;
        // After waking somewhere else, the steps before that no longer count.
        if (_dry.Count > 0 && _last.DistanceTo(feet) > 12f) _dry.Clear();
        _last = feet;
        // Not the very last step: that one may be on the edge the hero has just left.
        _dry.Enqueue((feet, Mathf.Atan2(-hero.Facing.X, -hero.Facing.Z)));
        while (_dry.Count > 4) _dry.Dequeue();
    }

    private void Rescue(PlayerController hero, Vector3 at)
    {
        Rescues++;
        Sfx.Play("splash", at);
        Spray(at, 1.6f);
        DungeonDirector.Hud(this)?.Blink();
        if (_dry.Count == 0) { hero.FallBack(0); return; }
        var (spot, yaw) = _dry.Peek();
        hero.Teleport(spot + Vector3.Up * .05f, yaw + Mathf.Pi);
        _wet = false;
    }

    private void Spray(Vector3 at, float scale)
    {
        var drop = new StandardMaterial3D { AlbedoColor = new Color(.85f, .97f, 1f, .85f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        var shrink = new Curve();
        shrink.AddPoint(new Vector2(0, 1f));
        shrink.AddPoint(new Vector2(1, 0f));
        var spray = new CpuParticles3D
        {
            TopLevel = true, OneShot = true, Emitting = false, Amount = (int)(22 * scale), Lifetime = .6f, Explosiveness = .95f,
            Mesh = new SphereMesh { Radius = .05f, Height = .1f, RadialSegments = 5, Rings = 3, Material = drop },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring, EmissionRingAxis = Vector3.Up, EmissionRingRadius = .32f * scale, EmissionRingInnerRadius = .1f, EmissionRingHeight = .02f,
            Direction = Vector3.Up, Spread = 48f, InitialVelocityMin = 1.4f * scale, InitialVelocityMax = 3.6f * scale, Gravity = Vector3.Down * 9f,
            ScaleAmountMin = .6f, ScaleAmountMax = 1.5f, ScaleAmountCurve = shrink, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(spray);
        spray.GlobalPosition = at;
        spray.Emitting = true;
        spray.Finished += spray.QueueFree;
    }
}
