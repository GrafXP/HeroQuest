using Godot;
using HeroQuest.Audio;
using HeroQuest.Dungeon;

namespace HeroQuest.World.Island;

/// <summary>Flames, light and crackle. The stones and logs around it belong to the section.</summary>
public partial class Campfire : Node3D
{
    public float Size = 1f;
    public bool Smoke = true;
    private OmniLight3D _light;
    internal static readonly GradientTexture2D Puff = new()
    {
        Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(.5f, .5f), FillTo = new Vector2(.5f, 0f),
        Gradient = new Gradient { Offsets = new[] { 0f, .55f, 1f }, Colors = new[] { new Color(1, 1, 1, .9f), new Color(1, 1, 1, .45f), new Color(1, 1, 1, 0f) } },
    };
    private float _time;

    public override void _Ready()
    {
        var heat = new Gradient();
        heat.SetColor(0, new Color("ffe27a"));
        heat.SetColor(1, new Color("b3260c"));
        heat.AddPoint(.4f, new Color("ff8a24"));
        var shrink = new Curve();
        shrink.AddPoint(new Vector2(0, 1f));
        shrink.AddPoint(new Vector2(1, 0f));
        var ember = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true };
        AddChild(new CpuParticles3D
        {
            Position = Vector3.Up * .22f * Size, Amount = 34, Lifetime = .75f, ColorRamp = heat, ScaleAmountCurve = shrink,
            Mesh = new SphereMesh { Radius = .18f * Size, Height = .7f * Size, RadialSegments = 6, Rings = 4, Material = ember },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = .3f * Size,
            Direction = Vector3.Up, Spread = 15f, Gravity = Vector3.Up, InitialVelocityMin = .6f * Size, InitialVelocityMax = 1.4f * Size,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 160f,
        });
        if (Smoke) Column();
        _light = VaultKit.Light(this, Vector3.Up * .8f, VaultKit.Flame, 9f * Size, 2f);
        SoundLoop.On(this, "fire", 1.3f, Vector3.Up * .3f);
        _time = GD.Randf() * 10f;
    }

    /// <summary>A thin column of smoke shows the camp from far away.</summary>
    private void Column()
    {
        var haze = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BillboardKeepScale = true, AlbedoTexture = Puff,
        };
        var drift = new Gradient();
        drift.SetColor(0, new Color(.95f, .93f, .9f, 0f));
        drift.SetColor(1, new Color(.9f, .94f, .98f, 0f));
        drift.AddPoint(.15f, new Color(.95f, .93f, .9f, .26f));
        drift.AddPoint(.6f, new Color(.92f, .94f, .97f, .13f));
        var grow = new Curve();
        grow.AddPoint(new Vector2(0, .25f));
        grow.AddPoint(new Vector2(1, 1f));
        AddChild(new CpuParticles3D
        {
            Position = Vector3.Up * .9f * Size, Amount = 26, Lifetime = 9f, Preprocess = 9f, ColorRamp = drift, ScaleAmountCurve = grow,
            Mesh = new QuadMesh { Size = Vector2.One * 3.1f * Size, Material = haze },
            Direction = new Vector3(.24f, 1f, .06f), Spread = 4f, Gravity = new Vector3(.12f, .05f, .02f), InitialVelocityMin = 1.5f, InitialVelocityMax = 2.1f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 520f,
        });
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _light.LightEnergy = 2f * (1f + .1f * Mathf.Sin(_time * 9f) + .08f * Mathf.Sin(_time * 14.3f + 1f));
    }
}
