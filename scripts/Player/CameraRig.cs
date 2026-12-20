using Godot;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Player;

/// <summary>
/// Third-person orbit camera. Expects children Pitch/SpringArm/Camera.
/// Follows the parent body (top-level, so it never inherits rotation), with a lazier
/// vertical follow so jumps feel airy. Mouse + right stick look, wheel zoom, shake and FOV kick.
/// While locked on it turns to face the target and frames both; mouse or stick flicks are
/// reported to the controller (ConsumeFlick) to switch targets instead of orbiting.
/// </summary>
public partial class CameraRig : Node3D
{
    [Export] public float Distance = 4.25f;
    [Export] public float MinDistance = 2.0f;
    [Export] public float MaxDistance = 10f;
    [Export] public Vector3 TargetOffset = new(0, 1.45f, 0);
    [Export] public float CrouchDrop = 0.45f;
    [Export] public float MouseSensitivity = 0.0022f;
    [Export] public float StickSpeed = 3.2f;
    [Export] public float PitchMinDeg = -70f;
    [Export] public float PitchMaxDeg = 32f;
    [Export] public float FollowSharpness = 18f;
    [Export] public float VerticalSharpness = 6f;
    [Export] public float BaseFov = 62f;
    [Export] public float SprintFov = 69f;

    [ExportGroup("Lock-on")]
    [Export] public float LockTurnSharpness = 9f;
    [Export] public float LockPitchDeg = -17f;
    [Export] public float LockFraming = 0.16f;     // share of the distance the pivot slides toward the target
    [Export] public float LockFramingMax = 1.2f;
    [Export] public float FlickPixels = 110f;

    private Node3D _target;
    private Node3D _pitchNode;
    private SpringArm3D _arm;
    private Camera3D _camera;
    private float _yaw;
    private const float HomePitch = -10f;
    private float _pitch = Mathf.DegToRad(HomePitch);
    private float _duelAngle;
    private float _zoom;
    private Vector3 _follow;
    private bool _snap = true;
    private float _shake;
    private bool _sprint;
    private bool _crouch;
    private float _crouchOffset;
    private float _ceiling;
    private Node3D _lock;
    private float _lockBlend;
    private Vector3 _framing;
    private float _recenterYaw;
    private float _recenterTime;
    private float _flickX;
    private int _flick;
    private bool _stickArmed = true;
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
    public void Snap()
    {
        _snap = true;
        _pitch = Mathf.DegToRad(HomePitch);
        _duelAngle = 0;
        _framing = Vector3.Zero;
    }
    public void Shake(float amount) => _shake = Mathf.Max(_shake, amount);
    public void SetSprint(bool sprint) => _sprint = sprint;
    public void SetCrouch(bool crouch) => _crouch = crouch;

    /// <summary>Target to frame (must implement ILockable), or null to release.</summary>
    public void SetLock(Node3D target)
    {
        _lock = target;
        _flickX = 0f;
        _flick = 0;
    }

    /// <summary>Swing the camera behind the hero (lock pressed with nothing to lock on to).</summary>
    public void Recenter(float yaw)
    {
        _recenterYaw = yaw;
        _recenterTime = 0.3f;
    }

    /// <summary>Report a target-switch flick (used by the demo pilot).</summary>
    public void Flick(int direction) => _flick = direction;

    /// <summary>-1 / +1 when the player flicked left / right while locked, then resets.</summary>
    public int ConsumeFlick()
    {
        int f = _flick;
        _flick = 0;
        return f;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseMotion motion && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            if (_lock != null)
            {
                _flickX += motion.Relative.X;
                if (Mathf.Abs(_flickX) > FlickPixels)
                {
                    _flick = Mathf.Sign(_flickX);
                    _flickX = 0f;
                }
            }
            else
            {
                _yaw -= motion.Relative.X * MouseSensitivity;
                _pitch -= motion.Relative.Y * MouseSensitivity;
                ClampPitch();
            }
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
        bool locked = _lock is ILockable && GodotObject.IsInstanceValid(_lock);
        if (locked)
        {
            // A stick flick switches targets; it re-arms once the stick returns to centre.
            if (_stickArmed && Mathf.Abs(look.X) > 0.75f)
            {
                _flick = Mathf.Sign(look.X);
                _stickArmed = false;
            }
            else if (Mathf.Abs(look.X) < 0.3f)
            {
                _stickArmed = true;
            }
            _flickX = Mathf.MoveToward(_flickX, 0f, dt * 400f);
        }
        else
        {
            _yaw -= look.X * StickSpeed * dt;
            _pitch -= look.Y * StickSpeed * 0.6f * dt;
            ClampPitch();
        }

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
        _crouchOffset = Mathf.Lerp(_crouchOffset, _crouch ? CrouchDrop : 0f, 1f - Mathf.Exp(-8f * dt));
        var pivot = _follow + TargetOffset - new Vector3(0, _crouchOffset, 0);

        _lockBlend = Mathf.MoveToward(_lockBlend, locked ? 1f : 0f, dt * 4f);
        var framing = Vector3.Zero;
        float duelAngle = 0;
        if (locked)
        {
            var to = ((ILockable)_lock).LockPoint - pivot;
            var flat = new Vector3(to.X, 0, to.Z);
            float dist = flat.Length();
            if (dist > 0.3f)
            {
                _yaw = Mathf.LerpAngle(_yaw, Mathf.Atan2(-to.X, -to.Z), 1f - Mathf.Exp(-LockTurnSharpness * dt));
                // Look a little down on the pair, more when the target is below us.
                float wanted = Mathf.DegToRad(LockPitchDeg) + Mathf.Atan2(to.Y, dist) * 0.5f;
                _pitch = Mathf.Lerp(_pitch, wanted, 1f - Mathf.Exp(-5f * dt));
                ClampPitch();
                // Separate the silhouettes in close combat. Keep the input basis
                // aligned with the lock target so strafing keeps its original direction.
                float close = 1f - Mathf.SmoothStep(1.8f, 5f, dist);
                duelAngle = close * Mathf.DegToRad(31f);
                framing = flat / dist * Mathf.Min(dist * Mathf.Lerp(LockFraming, .43f, close), LockFramingMax);
            }
        }
        else if (_recenterTime > 0f)
        {
            _recenterTime -= dt;
            _yaw = Mathf.LerpAngle(_yaw, _recenterYaw, 1f - Mathf.Exp(-14f * dt));
            _pitch = Mathf.Lerp(_pitch, Mathf.DegToRad(HomePitch), 1f - Mathf.Exp(-10f * dt));
        }
        _framing = _framing.Lerp(framing, 1f - Mathf.Exp(-6f * dt));

        GlobalPosition = pivot + _framing * _lockBlend;
        _duelAngle = Mathf.Lerp(_duelAngle, duelAngle, 1f - Mathf.Exp(-6f * dt));
        Rotation = new Vector3(0, _yaw + _duelAngle, 0);
        // Under a low ceiling (crawl spaces) swing the arm level and pull in, instead of letting
        // the spring arm collapse onto the hero's back.
        _ceiling = Mathf.MoveToward(_ceiling, UnderCeiling(GlobalPosition) ? 1f : 0f, dt * 3f);
        _pitchNode.Rotation = new Vector3(Mathf.Lerp(_pitch, Mathf.DegToRad(4f), _ceiling), 0, 0);
        _arm.SpringLength = Mathf.Lerp(_arm.SpringLength, Mathf.Lerp(_zoom, Mathf.Min(_zoom, 3.4f), _ceiling),
            1f - Mathf.Exp(-10f * dt));

        _shake = Mathf.MoveToward(_shake, 0f, dt * 0.9f);
        float s = _shake * _shake * 2.5f;
        // SpringArm3D owns the camera transform, so shake through the lens offsets.
        _camera.HOffset = _rng.RandfRange(-s, s);
        _camera.VOffset = _rng.RandfRange(-s, s);
        _camera.Fov = Mathf.Lerp(_camera.Fov, _sprint ? SprintFov : BaseFov, 1f - Mathf.Exp(-4f * dt));
    }

    private bool UnderCeiling(Vector3 pivot)
    {
        var ray = PhysicsRayQueryParameters3D.Create(pivot, pivot + Vector3.Up * 1.1f, _arm.CollisionMask);
        if (_target is CollisionObject3D body)
            ray.Exclude = new() { body.GetRid() };
        return GetWorld3D().DirectSpaceState.IntersectRay(ray).Count > 0;
    }

    private void ClampPitch() => _pitch = Mathf.Clamp(_pitch, Mathf.DegToRad(PitchMinDeg), Mathf.DegToRad(PitchMaxDeg));
}
