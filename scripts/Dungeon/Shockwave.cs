using Godot;
using HeroQuest.Combat;

namespace HeroQuest.Dungeon;

/// <summary>A ring of force racing over the floor. Jump it, roll through it, or be above it.</summary>
public partial class Shockwave : Node3D
{
    public float Reach = 13f, Speed = 10f;
    private float _radius = 1.4f;
    private bool _hit;
    private MeshInstance3D _wave;
    private StandardMaterial3D _paint;

    public override void _Ready()
    {
        _paint = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add, CullMode = BaseMaterial3D.CullModeEnum.Disabled, AlbedoColor = new Color(1f, .7f, .3f, .85f),
        };
        // An open band around a unit circle: scaled out in the plane, constant height.
        _wave = new MeshInstance3D
        {
            Mesh = new CylinderMesh
            {
                TopRadius = 1.02f, BottomRadius = .97f, Height = .42f, RadialSegments = 56, Rings = 1, CapTop = false, CapBottom = false, Material = _paint,
            },
            Position = Vector3.Up * .2f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_wave);
    }

    public override void _PhysicsProcess(double delta)
    {
        _radius += Speed * (float)delta;
        _wave.Scale = new Vector3(_radius, 1f, _radius);
        _paint.AlbedoColor = _paint.AlbedoColor with { A = .85f * (1f - _radius / Reach) };
        if (_radius >= Reach)
        {
            QueueFree();
            return;
        }
        if (_hit || DungeonDirector.Hero(this) is not { Hearts: > 0 } player) return;
        var d = player.GlobalPosition - GlobalPosition;
        float flat = new Vector2(d.X, d.Z).Length();
        if (d.Y is < -1f or > .42f || Mathf.Abs(flat - _radius) > .45f || player.Evading) return;
        _hit = true;
        player.ReceiveHit(new HitInfo { Source = this, Origin = GlobalPosition, Direction = d.Normalized(), Damage = 1, Knockback = 6f, Heavy = true });
    }
}
