using Godot;
using HeroQuest.Combat;
using HeroQuest.Player;

namespace HeroQuest.World;

/// <summary>
/// Column of rising air. While the hero glides inside it the glider climbs at Speed m/s.
/// Builds its own trigger volume and wind streaks.
/// </summary>
public partial class Updraft : Area3D
{
    [Export] public float Speed = 7f;
    [Export] public float Radius = 2.6f;
    [Export] public float Height = 30f;

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = Layers.Player;
        Monitorable = false;
        AddChild(new CollisionShape3D
        {
            Shape = new CylinderShape3D { Radius = Radius, Height = Height },
            Position = new Vector3(0, Height / 2, 0),
        });
        BodyEntered += body => (body as PlayerController)?.SetUpdraft(Speed);
        BodyExited += body => (body as PlayerController)?.SetUpdraft(0f);

        var wind = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            VertexColorUseAsAlbedo = true,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY,
        };
        var streak = new QuadMesh { Size = new Vector2(0.05f, 1.1f), Material = wind };
        var fade = new Gradient();
        fade.SetColor(0, new Color(1, 1, 1, 0));
        fade.SetColor(1, new Color(1, 1, 1, 0));
        fade.AddPoint(0.2f, new Color(0.9f, 0.97f, 1f, 0.7f));
        fade.AddPoint(0.8f, new Color(0.9f, 0.97f, 1f, 0.5f));
        AddChild(new CpuParticles3D
        {
            Amount = 70, Lifetime = 3.2f, Mesh = streak, Position = new Vector3(0, 0.3f, 0),
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring, EmissionRingAxis = Vector3.Up,
            EmissionRingRadius = Radius * 0.85f, EmissionRingInnerRadius = 0f, EmissionRingHeight = 1f,
            Direction = Vector3.Up, Spread = 3f, Gravity = Vector3.Zero,
            InitialVelocityMin = 6f, InitialVelocityMax = 9f, ColorRamp = fade,
        });
        AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh
            {
                TopRadius = Radius, BottomRadius = Radius, Height = 0.04f, RadialSegments = 32,
                Material = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    AlbedoColor = new Color(0.75f, 0.92f, 1f, 0.35f),
                },
            },
            Position = new Vector3(0, 0.03f, 0),
        });
    }
}
