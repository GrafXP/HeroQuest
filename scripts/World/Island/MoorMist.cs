using Godot;
using static Godot.Mathf;

namespace HeroQuest.World.Island;

/// <summary>
/// Mist over the bog: thick from dusk until the morning, a few shreds at noon. Banks of it drift through the hollow, and
/// far away everything goes grey. When the road stands again, its lamps keep the most of it away.
/// </summary>
public partial class MoorMist : Node3D
{
    public Land Land;
    /// <summary>Whether the four lamps burn.</summary>
    public System.Func<bool> Lit = () => false;
    /// <summary>0 clear air, 1 as thick as it ever gets.</summary>
    public float Thick { get; private set; }

    private readonly System.Collections.Generic.List<(MeshInstance3D Bank, StandardMaterial3D Paint, Vector3 At, float Slow)> _banks = new();
    private WorldEnvironment _sky;
    private float _time, _near;

    public override void _Ready()
    {
        var dice = new RandomNumberGenerator { Seed = 5 };
        for (int i = 0; i < 20; i++)
        {
            float a = i * 2.4f, r = 7f + 6.2f * Sqrt(i * 1.9f);
            var at = new Vector3(276f + Cos(a) * r * .82f, 0, 345f + Sin(a) * r * 1.2f);
            float ground = Max(Land.HeightAt(at.X, at.Z), Land.Moor.Level);
            if (ground > Land.Moor.Level + 5f) continue;
            float wide = dice.RandfRange(13f, 21f);
            at.Y = ground + wide * .14f;
            var paint = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoTexture = Campfire.Puff, BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY, DisableFog = true,
                DistanceFadeMode = BaseMaterial3D.DistanceFadeModeEnum.PixelAlpha, DistanceFadeMinDistance = 3f, DistanceFadeMaxDistance = 17f, ProximityFadeEnabled = true, ProximityFadeDistance = 2.4f, AlbedoColor = Colors.Transparent,
            };
            var bank = new MeshInstance3D { Name = $"Bank{i}", Mesh = new QuadMesh { Size = new Vector2(wide, wide * .3f), Material = paint }, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 190f };
            AddChild(bank);
            _banks.Add((bank, paint, at, dice.RandfRange(.6f, 1.3f)));
        }
    }

    /// <summary>How thick it would be at this hour.</summary>
    public static float AtHour(float hour)
    {
        float dusk = SmoothStep(18.4f, 21.2f, hour), morning = 1f - SmoothStep(5.6f, 9.4f, hour);
        return Max(.16f, hour > 12f ? dusk : morning);
    }

    public override void _Process(double delta)
    {
        if (GetViewport().GetCamera3D() is not { } eye) return;
        float dt = (float)delta;
        _time += dt;
        var at = eye.GlobalPosition;
        Thick = AtHour(DayNight.Of(this)?.Hour ?? 12f) * (Lit() ? .38f : 1f);
        float off = new Vector2(at.X - 276f, (at.Z - 345f) * .8f).Length();
        Visible = off < 230f;
        if (Visible)
        {
            float day = DayNight.LightAt(this);
            var tint = new Color(.30f, .36f, .50f).Lerp(new Color(.80f, .84f, .86f), day);
            int index = 0;
            foreach (var (bank, paint, home, slow) in _banks)
            {
                // At noon a few shreds are enough.
                bank.Visible = Thick > .3f || index % 3 == 0;
                index++;
                if (!bank.Visible) continue;
                bank.Position = home + new Vector3(4.5f * Sin(_time * .05f * slow + home.Z), .25f * Sin(_time * .19f * slow + home.X), 3.4f * Cos(_time * .041f * slow + home.X));
                paint.AlbedoColor = tint with { A = .42f * Thick * (.8f + .2f * Sin(_time * .13f * slow + home.X)) };
            }
        }
        // Whoever is down there sees less far. The clock has painted this frame's air before.
        _near = Lerp(_near, (1f - SmoothStep(34f, 74f, off)) * (1f - SmoothStep(Land.Moor.Level + 5f, Land.Moor.Level + 13f, at.Y)), Min(1f, dt * 1.6f));
        float haze = _near * Thick;
        if (haze < .01f) return;
        _sky ??= GetNode<WorldEnvironment>("../../WorldEnvironment");
        var air = _sky.Environment;
        air.FogDensity = Lerp(air.FogDensity, .021f, haze * .8f);
        air.FogLightColor = air.FogLightColor.Lerp(new Color(.20f, .25f, .33f).Lerp(new Color(.66f, .70f, .70f), DayNight.LightAt(this)), haze * .7f);
    }
}
