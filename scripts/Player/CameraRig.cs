using Godot;
using HeroQuest.Core;

namespace HeroQuest.Player;

/// <summary>
/// Third-person orbit camera. Expects children Pitch/SpringArm/Camera.
/// Follows the parent body (top-level, so it never inherits rotation), with a lazier
/// vertical follow so jumps feel airy. Mouse + right stick look, wheel zoom, shake and FOV kick.
/// </summary>
public partial class CameraRig : Node3D
{
    [Export] public float Distance = 4.8f;
    [Export] public float MinDistance = 2.0f;
    [Export] public float MaxDistance = 10f;
    [Export] public Vector3 TargetOffset = new(0, 1.45f, 0);
    [Export] public float MouseSensitivity = 0.0022f;
    [Export] public float StickSpeed = 3.2f;
    [Export] public float PitchMinDeg = -70f;
    [Export] public float PitchMaxDeg = 32f;
    [Export] public float FollowSharpness = 18f;
    [Export] public float VerticalSharpness = 6f;
    [Export] public float BaseFov = 62f;
    [Export] public float SprintFov = 69f;

    private Node3D _target;
    private Node3D _pitchNode;
    private SpringArm3D _arm;
    private Camera3D _camera;
    private float _yaw;
    private float _pitch = Mathf.DegToRad(-16f);
    private float _zoom;
    private Vector3 _follow;
    private bool _snap = true;
    private float _shake;
    private bool _sprint;
    private readonly RandomNumberGenerator _rng = new();

    public float Yaw => _yaw;
    /// <summary>Camera yaw only: use it to turn stick input into world directions.</summary>
    public Basis FlatBasis => new(Vector3.Up, _yaw);
    public Camera3D Camera => _camera;

    public override void _Ready()
    {
        TopLevel = true;
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        _target = GetParent<Node3D>();
        _pitchNode = GetNode<Node3D>("Pitch");
        _arm = GetNode<SpringArm3D>("Pitch/SpringArm");
        _camera = GetNode<Camera3D>("Pitch/SpringArm/Camera");
        if (_target is CollisionObject3D body)
            _arm.AddExcludedObject(body.GetRid());
        _zoom = Distance;
        _arm.SpringLength = Distance;
        _yaw = _target.GlobalRotation.Y;
        bool demo = System.Array.Exists(OS.GetCmdlineUserArgs(), a => a.StartsWith("--demo"));
        if (DisplayServer.GetName() != "headless" && !demo)
            Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public void SetYaw(float yaw) => _yaw = yaw;
    public void Snap() => _snap = true;
    public void Shake(float amount) => _shake = Mathf.Max(_shake, amount);
    public void SetSprint(bool sprint) => _sprint = sprint;

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseMotion motion && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            _yaw -= motion.Relative.X * MouseSensitivity;
            _pitch -= motion.Relative.Y * MouseSensitivity;
            ClampPitch();
        }
        else if (e.IsActionPressed(GameInput.ReleaseMouse))
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
        else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && Input.MouseMode != Input.MouseModeEnum.Captured)
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
            GetViewport().SetInputAsHandled();
        }

        if (e.IsActionPressed(GameInput.ZoomIn))
            _zoom = Mathf.Max(MinDistance, _zoom - 0.5f);
        else if (e.IsActionPressed(GameInput.ZoomOut))
            _zoom = Mathf.Min(MaxDistance, _zoom + 0.5f);
    }

    public override void _Process(double delta)
    {
        // Real time, so slow-motion debugging does not make the camera sluggish.
        float dt = (float)(delta / Mathf.Max(Engine.TimeScale, 0.01));
        var look = Input.GetVector(GameInput.LookLeft, GameInput.LookRight, GameInput.LookUp, GameInput.LookDown);
        _yaw -= look.X * StickSpeed * dt;
        _pitch -= look.Y * StickSpeed * 0.6f * dt;
        ClampPitch();

        var target = _target.GetGlobalTransformInterpolated().Origin;
        if (_snap)
        {
            _follow = target;
            _snap = false;
        }
        float h = 1f - Mathf.Exp(-FollowSharpness * dt);
        float v = 1f - Mathf.Exp(-VerticalSharpness * dt);
        _follow = new Vector3(Mathf.Lerp(_follow.X, target.X, h), Mathf.Lerp(_follow.Y, target.Y, v), Mathf.Lerp(_follow.Z, target.Z, h));
        // Never let the player drift too far out of frame vertically (long falls).
        _follow.Y = Mathf.Clamp(_follow.Y, target.Y - 1.2f, target.Y + 1.2f);

        GlobalPosition = _follow + TargetOffset;
        Rotation = new Vector3(0, _yaw, 0);
        _pitchNode.Rotation = new Vector3(_pitch, 0, 0);
        _arm.SpringLength = Mathf.Lerp(_arm.SpringLength, _zoom, 1f - Mathf.Exp(-10f * dt));

        _shake = Mathf.MoveToward(_shake, 0f, dt * 0.9f);
        float s = _shake * _shake * 2.5f;
        // SpringArm3D owns the camera transform, so shake through the lens offsets.
        _camera.HOffset = _rng.RandfRange(-s, s);
        _camera.VOffset = _rng.RandfRange(-s, s);
        _camera.Fov = Mathf.Lerp(_camera.Fov, _sprint ? SprintFov : BaseFov, 1f - Mathf.Exp(-4f * dt));
    }

    private void ClampPitch() => _pitch = Mathf.Clamp(_pitch, Mathf.DegToRad(PitchMinDeg), Mathf.DegToRad(PitchMaxDeg));
}
