using Godot;

namespace HeroQuest.Core;

/// <summary>Small fire-and-forget effects shared by the hero, enemies and props.</summary>
public static class Fx
{
    private static StandardMaterial3D _dustMaterial;

    /// <summary>A ring of dust puffs on the ground, e.g. where a weapon hits the floor.</summary>
    public static void Dust(Node parent, Vector3 position, float scale = 1f)
    {
        _dustMaterial ??= new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            VertexColorUseAsAlbedo = true,
        };
        var mesh = new SphereMesh { Radius = 0.09f, Height = 0.18f, RadialSegments = 8, Rings = 4 };
        mesh.SurfaceSetMaterial(0, _dustMaterial);
        var ramp = new Gradient();
        // Dust has no light of its own.
        var tint = new Color(.17f, .20f, .29f).Lerp(new Color(0.93f, 0.86f, 0.7f), World.DayNight.LightAt(parent));
        ramp.SetColor(0, new Color(tint, 0.85f));
        ramp.SetColor(1, new Color(tint, 0f));
        var shrink = new Curve();
        shrink.AddPoint(new Vector2(0, 1f));
        shrink.AddPoint(new Vector2(1, 0.35f));
        var puff = new CpuParticles3D
        {
            TopLevel = true,
            OneShot = true,
            Emitting = false,
            Amount = (int)(28 * scale),
            Lifetime = 0.65f,
            Explosiveness = 0.95f,
            Mesh = mesh,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring,
            EmissionRingAxis = Vector3.Up,
            EmissionRingRadius = 0.25f * scale,
            EmissionRingInnerRadius = 0.1f,
            EmissionRingHeight = 0.02f,
            Direction = Vector3.Up,
            Spread = 75f,
            InitialVelocityMin = 1.5f * scale,
            InitialVelocityMax = 3.5f * scale,
            Gravity = new Vector3(0, -5f, 0),
            DampingMin = 2f,
            DampingMax = 3f,
            ScaleAmountMin = 0.8f * scale,
            ScaleAmountMax = 1.6f * scale,
            ScaleAmountCurve = shrink,
            ColorRamp = ramp,
        };
        parent.AddChild(puff);
        puff.GlobalPosition = position;
        puff.Emitting = true;
        puff.GetTree().CreateTimer(1.2).Timeout += puff.QueueFree;
    }

    /// <summary>Fine streaks radiating from contact, with a longer tail on heavy blows.</summary>
    public static void Sparks(Node parent, Vector3 position, bool heavy)
    {
        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            VertexColorUseAsAlbedo = true,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add
        };
        var heat = new Gradient();
        heat.SetColor(0, new Color(1, 1, .89f));
        heat.AddPoint(.36f, new Color(1, .71f, .18f));
        heat.SetColor(1, new Color(1, .26f, .07f, 0));
        var spark = new CpuParticles3D
        {
            TopLevel = true,
            Emitting = false,
            OneShot = true,
            Lifetime = .31f,
            Explosiveness = 1,
            Amount = heavy ? 24 : 14,
            Direction = Vector3.Up,
            Spread = 152,
            ColorRamp = heat,
            Mesh = new SphereMesh
            {
                Radius = .019f,
                Height = heavy ? .31f : .16f,
                RadialSegments = 5,
                Rings = 3,
                Material = material
            },
            ParticleFlagAlignY = true,
            Gravity = Vector3.Down * 8,
            InitialVelocityMin = 1.7f,
            InitialVelocityMax = heavy ? 6.9f : 4.3f,
            ScaleAmountMin = .41f,
            ScaleAmountMax = 1.1f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        parent.AddChild(spark);
        spark.GlobalPosition = position;
        spark.Emitting = true;
        spark.Finished += spark.QueueFree;
    }

    /// <summary>A number that floats up and fades, parented to the target.</summary>
    public static void DamageNumber(Node3D target, int damage, bool heavy, float height = 2f)
    {
        var label = new Label3D
        {
            Text = damage.ToString(),
            FontSize = heavy ? 72 : 59,
            PixelSize = 0.0045f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Modulate = heavy ? new Color(1f, 0.75f, 0.2f) : Colors.White,
            OutlineModulate = new Color(0.1f, 0.05f, 0.05f),
            OutlineSize = 13,
            Position = new Vector3(GD.Randf() * 0.4f - 0.2f, height, 0),
        };
        target.AddChild(label);
        var tween = label.CreateTween();
        tween.SetParallel();
        tween.TweenProperty(label, "position:y", height + 0.7f, 0.7f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.TweenProperty(label, "modulate:a", 0f, 0.7f).SetDelay(0.25f);
        tween.Chain().TweenCallback(Callable.From(label.QueueFree));
    }

    /// <summary>Briefly overlay a white flash on every mesh under the node.</summary>
    public static void Flash(Node root, float seconds = 0.08f)
    {
        var overlay = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = new Color(1f, 1f, 1f, 0.7f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        };
        var meshes = root.FindChildren("*", "MeshInstance3D", true, false);
        foreach (var node in meshes)
            ((MeshInstance3D)node).MaterialOverlay = overlay;
        root.GetTree().CreateTimer(seconds, false).Timeout += () =>
        {
            foreach (var node in meshes)
                if (GodotObject.IsInstanceValid(node))
                    ((MeshInstance3D)node).MaterialOverlay = null;
        };
    }
}
