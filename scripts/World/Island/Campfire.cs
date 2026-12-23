using Godot;
using HeroQuest.Audio;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.UI;

namespace HeroQuest.World.Island;

/// <summary>
/// Flames, light and crackle. The stones and logs around it belong to the section. At night it lights a wide
/// circle that no monster enters. The fire of a camp also lets the hero rest.
/// </summary>
public partial class Campfire : Node3D, IFire, IUsable
{
    public float Size = 1f;
    public bool Smoke = true;
    /// <summary>One can sit down here and let the hours pass.</summary>
    public bool Camp;
    /// <summary>True as long as it is somebody else's fire.</summary>
    public System.Func<bool> Guard;

    public bool Burning => IsInsideTree();
    public Vector3 Hearth => GlobalPosition;
    public float Reach => 10.5f * Size;
    public string Prompt => "Rest";
    public Vector3 Spot => GlobalPosition;
    public float Range => 3.1f;

    private OmniLight3D _light;
    private CpuParticles3D _smoke;
    private MeshInstance3D _halo;
    internal static readonly GradientTexture2D Puff = new()
    {
        Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(.5f, .5f), FillTo = new Vector2(.5f, 0f),
        Gradient = new Gradient { Offsets = new[] { 0f, .55f, 1f }, Colors = new[] { new Color(1, 1, 1, .9f), new Color(1, 1, 1, .45f), new Color(1, 1, 1, 0f) } },
    };
    /// <summary>Light that thins out evenly, without a rim.</summary>
    private static readonly GradientTexture2D Shine = new()
    {
        Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(.5f, .5f), FillTo = new Vector2(.5f, 0f),
        Gradient = new Gradient { Offsets = new[] { 0f, .12f, .3f, .55f, .8f, 1f }, Colors = new[] { new Color(1, 1, 1, 1f), new Color(1, 1, 1, .62f), new Color(1, 1, 1, .27f), new Color(1, 1, 1, .08f), new Color(1, 1, 1, .016f), new Color(1, 1, 1, 0f) } },
    };
    private float _time;

    public override void _EnterTree() => Fires.Add(this);
    public override void _ExitTree() => Fires.Remove(this);

    public override void _Ready()
    {
        if (Camp) AddToGroup(IUsable.Group);
        AddChild(Flames(Size));
        if (Smoke) Column();
        AddChild(new CpuParticles3D
        {
            Position = Vector3.Up * Size * .5f, Amount = 13, Lifetime = 1.12f,
            Mesh = Tongue(.062f * Size, new StandardMaterial3D { AlbedoColor = new Color("ffac36"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }),
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = .3f * Size,
            Direction = Vector3.Up, Spread = 22f, Gravity = Vector3.Right * .32f, InitialVelocityMin = 1f, InitialVelocityMax = 2.1f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 32f,
        });
        _light = VaultKit.Light(this, Vector3.Up * .8f, VaultKit.Flame, 9f * Size, 2f);
        AddChild(_halo = Halo(Size));
        SoundLoop.On(this, "fire", 1.3f, Vector3.Up * .3f);
        _time = GD.Randf() * 10f;
    }

    /// <summary>A folded tongue of fire. A slight twist carries the narrow tip off to one side.</summary>
    internal static Mesh Tongue(float size, Material material)
    {
        var shape = new Painter(1) { At = new Transform3D(Basis.Identity.Scaled(Vector3.One * size), Vector3.Zero) };
        var waist = Vector3.Up * .012f;
        var neck = new Vector3(-.048f, .194f, .044f);
        var tip = new Vector3(.094f, .55f, -.044f);
        for (int i = 0; i < 6; i++)
        {
            var a = Painter.Radial(i * Mathf.Tau / 6f);
            var b = Painter.Radial((i + 1) * Mathf.Tau / 6f);
            var lo = waist + a * .15f;
            var next = waist + b * .15f;
            var hi = neck + a * .086f;
            var other = neck + b * .086f;
            shape.Face(lo, next, Vector3.Down * .156f, waist, Colors.White);
            shape.Face(lo, next, hi, waist, Colors.White);
            shape.Face(next, hi, other, waist, Colors.White);
            shape.Face(hi, other, tip, neck, new Color(1f, .53f, .22f));
        }
        return shape.Bake(material);
    }

    /// <summary>Tongues of flame for a fire of this size.</summary>
    internal static CpuParticles3D Flames(float size)
    {
        var heat = new Gradient();
        heat.SetColor(0, new Color("ffbc28").SrgbToLinear());
        heat.SetColor(1, new Color("ad1806").SrgbToLinear());
        heat.AddPoint(.14f, new Color("ffdb4a").SrgbToLinear());
        heat.AddPoint(.40f, new Color("ff5e09").SrgbToLinear());
        heat.AddPoint(.7f, new Color("ed3104").SrgbToLinear());
        var shrink = new Curve();
        shrink.AddPoint(new Vector2(0, 1f));
        shrink.AddPoint(new Vector2(.32f, .9f));
        shrink.AddPoint(new Vector2(.73f, .22f));
        shrink.AddPoint(new Vector2(1, 0f));
        var ember = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        return new CpuParticles3D
        {
            Position = Vector3.Up * .22f * size, Amount = 34, Lifetime = .75f, ColorRamp = heat, ScaleAmountCurve = shrink,
            Mesh = Tongue(size, ember), ScaleAmountMin = .68f, ScaleAmountMax = 1.32f,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring, EmissionRingAxis = Vector3.Up,
            EmissionRingRadius = .285f * size, EmissionRingHeight = .09f * size, EmissionRingInnerRadius = 0f,
            Direction = Vector3.Up, Spread = 13f, Gravity = Vector3.Up * size, InitialVelocityMin = .66f * size, InitialVelocityMax = 1.62f * size,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 160f,
        };
    }

    /// <summary>The glow in the dark air around a fire. From far away it is what one sees first.</summary>
    internal static MeshInstance3D Halo(float size) => new()
    {
        Mesh = new QuadMesh
        {
            Size = Vector2.One * 7f * size,
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BillboardKeepScale = true, AlbedoTexture = Shine, AlbedoColor = new Color(1f, .47f, .12f, .5f), DisableFog = true, ProximityFadeEnabled = true, ProximityFadeDistance = 1.2f,
            },
        },
        Position = Vector3.Up * .8f * size, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false,
    };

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
        AddChild(_smoke = new CpuParticles3D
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
        float dark = 1f - DayNight.LightAt(this), flicker = 1f + .1f * Mathf.Sin(_time * 9f) + .08f * Mathf.Sin(_time * 14.3f + 1f);
        _light.LightEnergy = Mathf.Lerp(2f, 5.2f, dark) * flicker;
        _light.OmniRange = Mathf.Lerp(9f, 17f, dark) * Size;
        // By day nobody notices the light of a distant fire, at night everybody does.
        _light.DistanceFadeBegin = Mathf.Lerp(42f, 130f, dark);
        _halo.Visible = dark > .02f;
        _halo.Transparency = 1f - dark * (.86f + .14f * flicker);
        if (_smoke != null) _smoke.Transparency = .82f * dark;
    }

    public bool CanUse(PlayerController hero) => DayNight.Of(this) is { Skipping: false } && Guard?.Invoke() != true;

    public void Use(PlayerController hero)
    {
        if (Music.Fighting)
        {
            hero.Remark("Not while something is hunting you.");
            return;
        }
        GetTree().CurrentScene.AddChild(new RestMenu { Name = "RestMenu", Hero = hero, Fire = this });
    }
}
