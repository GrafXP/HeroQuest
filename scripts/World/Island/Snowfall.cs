using Godot;

namespace HeroQuest.World.Island;

/// <summary>It snows in the Forge Peaks, thinly at the snow line and more the higher one gets. The flakes fall around the camera and nowhere else.</summary>
public partial class Snowfall : Node3D
{
    private const float Lowest = 84f;
    public Land Land;
    /// <summary>0 no flake falls, 1 it snows as much as it ever does.</summary>
    public float Falls { get; private set; }
    private CpuParticles3D _flakes;
    private float _look;

    public override void _Ready()
    {
        var paint = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.95f, .97f, 1f, .85f), AlbedoTexture = Campfire.Puff,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BillboardKeepScale = true,
        };
        AddChild(_flakes = new CpuParticles3D
        {
            Name = "Flakes", Emitting = false, Amount = 460, Lifetime = 6.5f, Preprocess = 4f, LocalCoords = false, Mesh = new QuadMesh { Size = Vector2.One * .075f, Material = paint },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(17f, 6f, 17f), Direction = new Vector3(.75f, -1f, .3f), Spread = 16f, InitialVelocityMin = 1.3f, InitialVelocityMax = 2.5f,
            Gravity = new Vector3(.12f, -.1f, .05f), ScaleAmountMin = .45f, ScaleAmountMax = 1.35f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        _flakes.AddToGroup(DayNight.Pale);
    }

    public override void _Process(double delta)
    {
        if (GetViewport().GetCamera3D() is not { } eye) return;
        var at = eye.GlobalPosition;
        // The wind carries them along on their way down.
        _flakes.GlobalPosition = at + new Vector3(-3.5f, 6f, -1.5f);
        if ((_look -= (float)delta) > 0f) return;
        _look = .4f;
        bool here = Land.RegionAt(at.X, at.Z) == Land.Region.ForgePeaks || Land.Sample(Land.A, 2, at.X, at.Z) > .35f;
        // Not under a roof: the ground above the eye would lie higher than the eye itself.
        bool under = System.Array.Exists(Land.Roofs, r => at.X > r.X && at.X < r.X + r.Width - 1 && at.Z > r.Z && at.Z < r.Z + r.Depth - 1 && at.Y < r.Floor + 4f && at.Y > r.Floor - 1f && r.Heights[Mathf.RoundToInt(at.Z - r.Z) * r.Width + Mathf.RoundToInt(at.X - r.X)] > r.Floor + 3f);
        Falls = here && !under ? Mathf.SmoothStep(Lowest, Lowest + 45f, at.Y) : 0f;
        _flakes.Emitting = Falls > .02f;
        _flakes.SpeedScale = .8f + .35f * Falls;
        (_flakes.Mesh as QuadMesh).Size = Vector2.One * Mathf.Lerp(.05f, .085f, Falls);
    }
}
