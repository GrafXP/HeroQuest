using Godot;
using HeroQuest.Core;

namespace HeroQuest.Combat;

/// <summary>
/// Straw training dummy: wobbles on a spring when hit, flashes, pops damage numbers and
/// straw, falls over when out of HP and stands back up after a moment.
/// Expects a child "Pivot" node that holds the visual parts.
/// </summary>
public partial class TrainingDummy : StaticBody3D, IHittable
{
    [Export] public int MaxHealth = 8;
    [Export] public float Stiffness = 70f;
    [Export] public float Damping = 7f;
    [Export] public float RespawnDelay = 2.2f;

    private Node3D _pivot;
    private Vector2 _tilt, _tiltVelocity;   // x: around world X, y: around world Z
    private int _health;
    private float _flash;
    private float _downTimer;
    private float _fall;                     // 0 = standing, 1 = lying
    private Vector3 _fallAxis = Vector3.Right;
    private readonly StandardMaterial3D _flashMaterial = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = new Color(1f, 1f, 1f, 0.75f),
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
    };
    private CpuParticles3D _straw;

    public int Health => _health;

    public override void _Ready()
    {
        _pivot = GetNode<Node3D>("Pivot");
        _health = MaxHealth;
        AddToGroup("hittable");
        ToonMaterials.Apply(this, 0.012f, 0.2f);
        _straw = new CpuParticles3D
        {
            Emitting = false, OneShot = true, Amount = 26, Lifetime = 0.7f, Explosiveness = 0.95f,
            Direction = Vector3.Up, Spread = 70f, InitialVelocityMin = 2f, InitialVelocityMax = 4.5f,
            Gravity = new Vector3(0, -9f, 0), ScaleAmountMin = 0.5f, ScaleAmountMax = 1.2f,
            Mesh = new BoxMesh { Size = new Vector3(0.025f, 0.12f, 0.025f) },
            Position = new Vector3(0, 1.2f, 0),
        };
        _straw.Mesh.SurfaceSetMaterial(0, new StandardMaterial3D { AlbedoColor = new Color(0.93f, 0.8f, 0.45f) });
        AddChild(_straw);
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (_health <= 0)
            return false;
        _health -= hit.Damage;
        // Push the top away from the attacker: tilt around the axis perpendicular to the hit.
        var dir = hit.Direction.LengthSquared() > 1e-4f ? hit.Direction : Vector3.Forward;
        var axis = Vector3.Up.Cross(dir).Normalized();
        float impulse = (hit.Heavy ? 7.5f : 4.5f) + hit.Knockback * 0.4f;
        _tiltVelocity += new Vector2(axis.X, axis.Z) * impulse;
        _flash = 0.09f;
        _straw.Restart();
        _straw.Emitting = true;
        SpawnNumber(hit.Damage, hit.Heavy);
        if (_health <= 0)
        {
            _fallAxis = axis;
            _downTimer = RespawnDelay;
        }
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        // damped spring back to upright
        var accel = -_tilt * Stiffness - _tiltVelocity * Damping;
        _tiltVelocity += accel * dt;
        _tilt += _tiltVelocity * dt;
        _tilt = _tilt.LimitLength(0.6f);

        if (_health <= 0)
        {
            _fall = Mathf.MoveToward(_fall, 1f, dt * 2.8f);
            _downTimer -= dt;
            if (_downTimer <= 0f)
                _health = MaxHealth;
        }
        else
        {
            _fall = Mathf.MoveToward(_fall, 0f, dt * 1.6f);
        }

        float fallAngle = Mathf.DegToRad(84f) * EaseOutBounce(_fall);
        var basis = new Basis(_fallAxis, fallAngle) * new Basis(Vector3.Right, _tilt.X) * new Basis(Vector3.Back, _tilt.Y);
        _pivot.Basis = GlobalBasis.Inverse() * basis * GlobalBasis; // world-space tilt -> local

        if (_flash > 0f)
        {
            _flash -= dt;
            SetOverlay(_flash > 0f ? _flashMaterial : null);
        }
    }

    private void SetOverlay(Material m)
    {
        foreach (var node in _pivot.FindChildren("*", "MeshInstance3D", true, false))
            ((MeshInstance3D)node).MaterialOverlay = m;
    }

    private void SpawnNumber(int damage, bool heavy)
    {
        var label = new Label3D
        {
            Text = damage.ToString(),
            FontSize = heavy ? 96 : 72,
            PixelSize = 0.006f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Modulate = heavy ? new Color(1f, 0.75f, 0.2f) : Colors.White,
            OutlineModulate = new Color(0.1f, 0.05f, 0.05f),
            OutlineSize = 18,
            Position = new Vector3(GD.Randf() * 0.4f - 0.2f, 2.0f, 0),
        };
        AddChild(label);
        var tween = label.CreateTween();
        tween.SetParallel();
        tween.TweenProperty(label, "position:y", 2.7f, 0.7f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.TweenProperty(label, "modulate:a", 0f, 0.7f).SetDelay(0.25f);
        tween.Chain().TweenCallback(Callable.From(label.QueueFree));
    }

    private static float EaseOutBounce(float x)
    {
        const float n = 7.5625f, d = 2.75f;
        if (x < 1f / d) return n * x * x;
        if (x < 2f / d) { x -= 1.5f / d; return n * x * x + 0.75f; }
        if (x < 2.5f / d) { x -= 2.25f / d; return n * x * x + 0.9375f; }
        x -= 2.625f / d;
        return n * x * x + 0.984375f;
    }
}
