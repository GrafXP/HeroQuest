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
        var streak = new QuadMesh { Size = new Vector2(0.042f, .24f), Material = wind };
        var fade = new Gradient();
        fade.SetColor(0, new Color(1, 1, 1, 0));
        fade.SetColor(1, new Color(1, 1, 1, 0));
        fade.AddPoint(0.2f, new Color(0.9f, 0.97f, 1f, 0.7f));
        fade.AddPoint(0.8f, new Color(0.9f, 0.97f, 1f, 0.5f));
        AddChild(new CpuParticles3D
        {
            Amount = 105,
            Lifetime = 3.2f,
            Mesh = streak,
            Position = new Vector3(0, 0.3f, 0),
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring,
            EmissionRingAxis = Vector3.Up,
            EmissionRingRadius = Radius * 0.85f,
            EmissionRingInnerRadius = 0f,
            EmissionRingHeight = 1f,
            Direction = Vector3.Up,
            Spread = 3f,
            Gravity = Vector3.Zero,
            InitialVelocityMin = 6f,
            InitialVelocityMax = 9f,
            ColorRamp = fade,
        });
        var swirl = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            VertexColorUseAsAlbedo = true
        };
        var mesh = new ImmediateMesh();
        for (int i = 0; i < 12; i++)
        {
            mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip, swirl);
            for (int j = 0; j <= 48; j++)
            {
                float t = j / 48f;
                float extent = Mathf.Sin(t * Mathf.Pi);
                float angle = i * 2.4f - 4.85f * t;
                float r = Radius * (.77f + .15f * Mathf.Sin(i + t * 5));
                float y = i < 3 ? .06f + t * t * 1.2f : (i - 3) * Height * .088f + t * Height * .18f;
                var pos = new Vector3(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r);
                mesh.SurfaceSetColor(new Color(.53f, 1, 1, .48f * extent));
                mesh.SurfaceAddVertex(pos);
                mesh.SurfaceSetColor(new Color(.3f, .9f, .82f, .04f * extent));
                mesh.SurfaceAddVertex(pos + Vector3.Up * extent * (i < 3 ? .24f : .14f));
            }
            mesh.SurfaceEnd();
        }
        _air = new MeshInstance3D { Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_air);
    }

    private MeshInstance3D _air;
    public override void _Process(double delta) => _air.RotateY(-1.76f * (float)delta);
}
