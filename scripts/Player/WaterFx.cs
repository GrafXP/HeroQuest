using Godot;
using HeroQuest.World;

namespace HeroQuest.Player;

/// <summary>Spray, rings on the surface and drops from wet clothes. It also tells the water where the hero is.</summary>
public partial class WaterFx : Node3D
{
    public PlayerController Hero;
    private static ShaderMaterial _paint;
    private static Mesh _ring, _drop;
    private CpuParticles3D _wake, _calm, _drip;
    private float _dripTime, _shown;

    /// <summary>White water that is not brighter than the night around it.</summary>
    private static ShaderMaterial Paint => _paint ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/ripple.gdshader") };

    public override void _Ready()
    {
        TopLevel = true;
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        Prepare();
        AddChild(_wake = Rings(8, 1.5f, .3f, 1.5f, .38f));
        AddChild(_calm = Rings(3, 2.7f, .4f, 1.6f, .42f));
        AddChild(_drip = new CpuParticles3D
        {
            Emitting = false, Amount = 26, Lifetime = .5f, Mesh = _drop, EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(.24f, .5f, .2f), Position = Vector3.Up * .9f,
            Direction = Vector3.Down, Spread = 12f, InitialVelocityMin = .1f, InitialVelocityMax = .6f, Gravity = Vector3.Down * 9f, ScaleAmountMin = .22f, ScaleAmountMax = .5f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    private static void Prepare()
    {
        _ring ??= Loop();
        _drop ??= new SphereMesh { Radius = .05f, Height = .1f, RadialSegments = 5, Rings = 3, Material = Paint };
    }

    /// <summary>A flat ring of one metre that is soft on both edges.</summary>
    private static ArrayMesh Loop()
    {
        const int n = 40;
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        void Corner(int i, int k)
        {
            tool.SetNormal(Vector3.Up);
            tool.SetColor(new Color(1, 1, 1, k == 1 ? 1f : 0f));
            tool.AddVertex(Painter.Radial(i * Mathf.Tau / n) * (.86f + .07f * k));
        }
        for (int i = 0; i < n; i++)
            for (int k = 0; k < 2; k++)
                foreach (var (a, b) in new[] { (i, k), (i + 1, k), (i, k + 1), (i + 1, k), (i + 1, k + 1), (i, k + 1) }) Corner(a, b);
        tool.SetMaterial(Paint);
        return tool.Commit();
    }

    public override void _ExitTree() => RenderingServer.GlobalShaderParameterSet("swimmer", Vector4.Zero);

    private static CpuParticles3D Rings(int amount, float life, float from, float to, float strength)
    {
        var grow = new Curve { MaxValue = to };
        grow.AddPoint(new Vector2(0, from));
        grow.AddPoint(new Vector2(1, to));
        var fade = new Gradient();
        fade.SetColor(0, new Color(1, 1, 1, 0));
        fade.SetColor(1, new Color(1, 1, 1, 0));
        fade.AddPoint(.16f, new Color(1, 1, 1, strength));
        return new CpuParticles3D
        {
            Emitting = false, Amount = amount, Lifetime = life, LocalCoords = false, Mesh = _ring, ScaleAmountCurve = grow, ColorRamp = fade,
            Gravity = Vector3.Zero, InitialVelocityMin = 0f, InitialVelocityMax = 0f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        var at = Hero.GetGlobalTransformInterpolated().Origin;
        GlobalPosition = at;
        bool wet = Hero.Under is > .1f and < 3f;
        float level = at.Y + Hero.Under;
        _shown = Mathf.MoveToward(_shown, wet ? 1f : 0f, dt * 3f);
        RenderingServer.GlobalShaderParameterSet("swimmer", new Vector4(at.X, at.Z, _shown, Hero.InWater ? .62f : .34f));
        bool moving = wet && Hero.HorizontalSpeed > .8f;
        // Swimmers push the rings from their chest, waders from their legs.
        var bow = Hero.InWater ? Hero.Facing * .42f : Vector3.Zero;
        foreach (var rings in new[] { _wake, _calm })
        {
            // Moss makes no rings.
            rings.Emitting = !Hero.InMire && (rings == _wake ? moving : wet && !moving);
            if (wet) rings.GlobalPosition = new Vector3(at.X, level + .035f, at.Z) + bow;
        }
        _dripTime -= dt;
        _drip.Emitting = _dripTime > 0f && !wet;
    }

    /// <summary>Clothes and hair drip for so many seconds.</summary>
    public void Drip(float seconds) => _dripTime = Mathf.Max(_dripTime, seconds);

    public void Splash(Vector3 at, float scale) => Burst(Hero.GetParent(), at, scale);

    /// <summary>Spray at the surface, for whoever jumps in or out.</summary>
    public static void Burst(Node parent, Vector3 at, float scale)
    {
        Prepare();
        var shrink = new Curve();
        shrink.AddPoint(new Vector2(0, 1f));
        shrink.AddPoint(new Vector2(1, 0f));
        var spray = new CpuParticles3D
        {
            TopLevel = true, OneShot = true, Emitting = false, Amount = Mathf.Max(4, (int)(22 * scale)), Lifetime = .45f + .16f * scale, Explosiveness = .95f, Mesh = _drop,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring, EmissionRingAxis = Vector3.Up, EmissionRingRadius = .3f * scale, EmissionRingInnerRadius = .1f, EmissionRingHeight = .02f,
            Direction = Vector3.Up, Spread = 46f, InitialVelocityMin = 1.4f * scale, InitialVelocityMax = 3.6f * scale, Gravity = Vector3.Down * 9f,
            ScaleAmountMin = .6f, ScaleAmountMax = 1.5f, ScaleAmountCurve = shrink, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        parent.AddChild(spray);
        spray.GlobalPosition = at + Vector3.Up * .05f;
        spray.Emitting = true;
        spray.Finished += spray.QueueFree;
        if (scale < .9f) return;
        // A wide ring runs away from a big splash.
        var ring = new MeshInstance3D { Mesh = _ring, TopLevel = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        parent.AddChild(ring);
        ring.GlobalPosition = at + Vector3.Up * .04f;
        ring.Scale = Vector3.One * .4f;
        var run = ring.CreateTween().SetParallel();
        run.TweenProperty(ring, "scale", new Vector3(2.4f, 1f, 2.4f) * scale, 1.5f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        run.TweenProperty(ring, "transparency", 1f, 1.5f);
        run.Chain().TweenCallback(Callable.From(ring.QueueFree));
    }
}
