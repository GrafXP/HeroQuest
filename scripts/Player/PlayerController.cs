using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Player;

/// <summary>
/// Third-person hero controller: camera-relative movement, walk/run/sprint with stamina,
/// jump with coyote time and buffering, step-up for stairs, crouch/sneak, dodge roll
/// (chainable, and as a landing roll), climbing with climb jumps and ledge mantles, gliding,
/// swimming, lock-on targeting with strafing, 3-hit combo,
/// charge + spin attack, plunging jump attack with a ground slam, shield block and hit reactions.
/// The body never rotates; only Visual turns to face the movement direction or the target.
/// </summary>
public partial class PlayerController : CharacterBody3D
{
    public enum State { Move, Air, Land, Roll, Attack, Charge, Spin, JumpAttack, Block, Hit, Viewer, Climb, ClimbJump, Mantle, Glide, Dead, Aim, Rest, Find, Swim, Drown, Wash, Carry, Push }

    [ExportGroup("Speeds")]
    [Export] public float WalkSpeed = 1.8f;
    [Export] public float RunSpeed = 5.0f;
    [Export] public float SprintSpeed = 7.6f;
    [Export] public float BlockMoveSpeed = 1.6f;
    [Export] public float CrouchSpeed = 1.5f;
    [Export] public float GroundAcceleration = 30f;
    [Export] public float GroundDeceleration = 38f;
    [Export] public float AirAcceleration = 9f;
    [Export] public float TurnSharpness = 13f;

    [ExportGroup("Jump & Fall")]
    [Export] public float JumpVelocity = 8.3f;
    [Export] public float Gravity = 24f;
    [Export] public float FallGravityMultiplier = 1.35f;
    [Export] public float JumpCutGravityMultiplier = 1.8f;
    [Export] public float MaxFallSpeed = 45f;
    [Export] public float CoyoteTime = 0.12f;
    [Export] public float BufferTime = 0.16f;
    [Export] public float HardLandingSpeed = 11f;
    [Export] public float StepHeight = 0.36f;
    [Export] public float KillHeight = -30f;

    [ExportGroup("Crouch")]
    [Export] public float StandHeight = 1.7f;
    [Export] public float CrouchHeight = 1.15f;

    [ExportGroup("Roll")]
    [Export] public float RollSpeed = 7.2f;
    [Export] public float RollMoveTime = 0.6f;
    [Export] public float RollCancelTime = 0.6f;
    [Export] public float RollInvulnerability = 0.45f;
    /// <summary>Roll presses after this point in a roll are remembered for a chained roll.</summary>
    [Export] public float RollQueueOpen = 0.12f;
    /// <summary>A queued roll starts here, at the crouched catch of the previous one.</summary>
    [Export] public float RollChainAt = 0.5f;
    /// <summary>Roll presses this long before touchdown turn the landing into a roll.</summary>
    [Export] public float AirRollWindow = 0.45f;

    [ExportGroup("Lock-on")]
    [Export] public float LockRange = 16f;
    [Export] public float LockBreakRange = 22f;
    [Export] public float LockSightGrace = 1.5f;

    [ExportGroup("Jump attack")]
    [Export] public float PlungeSpeed = 16f;
    /// <summary>A plunge from high above falls towards an enemy within this many metres of the spot below.</summary>
    [Export] public float PlungeReach = 3.4f;

    [ExportGroup("Climbing")]
    [Export] public float ClimbSpeed = 0.8f;
    [Export] public float ClimbSideSpeed = 0.7f;
    /// <summary>Gap kept between the capsule axis and the wall (build_hero.py WALL).</summary>
    [Export] public float ClimbDistance = 0.36f;
    [Export] public float ClimbReach = 0.75f;
    /// <summary>Surfaces whose normal.Y is below this (steeper than about 50 degrees) can be climbed.</summary>
    [Export] public float ClimbMaxNormalY = 0.64f;
    [Export] public float ClimbStaminaPerSecond = 5.5f;
    [Export] public float ClimbJumpStamina = 20f;
    [Export] public float ClimbJumpSpeed = 5.5f;
    [Export] public float ClimbJumpTime = 0.38f;
    [Export] public float ClimbRegrabDelay = 0.45f;
    /// <summary>Duration and nominal reach of ClimbTop in build_hero.py.</summary>
    [Export] public float MantleTime = 0.8f;
    [Export] public float MantleForward = 0.7f;

    [ExportGroup("Gliding")]
    [Export] public float GlideSpeed = 6.5f;
    [Export] public float GlideSlowSpeed = 3.5f;
    [Export] public float GlideSink = 1.7f;
    [Export] public float GlideTurnRate = 2.2f;
    [Export] public float GlideStaminaPerSecond = 5f;

    [ExportGroup("Stamina & Health")]
    [Export] public float MaxStamina = 100f;
    [Export] public float SprintStaminaPerSecond = 20f;
    [Export] public float StaminaRegenPerSecond = 40f;
    [Export] public float StaminaRegenDelay = 0.6f;
    [Export] public float SpinStaminaCost = 25f;
    [Export] public int MaxHearts = 5;
    /// <summary>Seconds on the ground after the last heart before respawning.</summary>
    [Export] public float DeathTime = 3.0f;

    [ExportGroup("Animation speed matching (m/s each cycle was authored for)")]
    [Export] public float WalkAnimSpeed = 1.35f;
    [Export] public float RunAnimSpeed = 4.4f;
    [Export] public float SprintAnimSpeed = 6.8f;
    [Export] public float BlockWalkAnimSpeed = 1.35f;
    [Export] public float BlockSideAnimSpeed = 0.9f;
    [Export] public float StrafeAnimSpeed = 2.0f;
    [Export] public float StrafeSideAnimSpeed = 1.6f;
    [Export] public float CrouchAnimSpeed = 1.5f;
    [Export] public float ClimbAnimSpeed = 0.8f;
    [Export] public float ClimbSideAnimSpeed = 0.7f;

    /// <summary>Timings in seconds from the start of the clip.</summary>
    public record AttackDef(string Clip, float HitStart, float HitEnd, float ComboOpen, float ChainAt, float Recover,
        float LungeStart, float LungeEnd, float LungeDistance, int Damage, float Reach, float Radius, float Height,
        float ArcDegrees, float Knockback,
        // Length > 0: a thrust, a capsule of this length and Radius straight ahead.
        // Quake > 0: the moment the weapon strikes the floor and shakes it.
        float Length = 0f, float Quake = 0f);

    public static readonly AttackDef[] Combo =
    {
        // Foot plants and travel match opener(), attack2() and attack3() in build_hero.py.
        new("Attack1", 7f/30, 11f/30, .18f, 12f/30, .54f, 2f/30, 9f/30, .44f, 1, 1.0f, 1.25f, 1.0f, 160f, 2.5f),
        new("Attack2", 8f/30, 12f/30, .22f, 14f/30, .58f, 2f/30, 11f/30, .58f, 1, 1.0f, 1.25f, 1.0f, 160f, 2.5f),
        new("Attack3", 12f/30, 16f/30, 0f, 0f, .77f, 4f/30, 14f/30, .72f, 2, 1.15f, 1.2f, 0.9f, 110f, 6f),
    };
    public static readonly AttackDef SpinAttack = new("SpinAttack", 0.08f, 0.66f, 0, 0, 0.95f, 0, 0, 0, 2, 0f, 2.3f, 1.0f, 360f, 7f);
    /// <summary>The aerial swing. The clip holds on JumpHoldTime while falling (see build_hero.py JUMP_HOLD).</summary>
    public static readonly AttackDef JumpAttack = new("JumpAttack", 0.17f, 0.34f, 0, 0, 0, 0, 0, 0, 2, 0.9f, 1.35f, 0.6f, 140f, 5f);
    /// <summary>Shockwave where the blade strikes the floor after a jump attack.</summary>
    public static readonly AttackDef GroundSlam = new("JumpAttack", 0, 0, 0, 0, 0.8f, 0, 0, 0, 2, 1.0f, 1.7f, 0.3f, 360f, 7f);
    public const float JumpHoldTime = 10f / 30f;
    public const float JumpImpactTime = 13f / 30f;

    // ---- runtime state -------------------------------------------------------------------
    public State Current { get; private set; } = State.Move;
    public float Stamina { get; private set; }
    public bool Exhausted { get; private set; }
    public int Hearts { get; private set; }
    public float ChargeAmount { get; private set; }
    public int HitsLanded { get; private set; }
    public int ComboIndex { get; private set; }
    public bool Sprinting { get; private set; }
    public bool Crouched => _crouched;
    public Node3D LockTarget => HasLock ? _lock : null;
    public string ViewerClip => _viewerIndex >= 0 && _viewerIndex < _animator.Clips.Length ? _animator.Clips[_viewerIndex] : "";
    public int ViewerIndex => _viewerIndex;
    public PlayerAnimator Animator => _animator;
    public float HorizontalSpeed => new Vector2(Velocity.X, Velocity.Z).Length();
    public Vector3 Facing => new(-Mathf.Sin(_facingYaw), 0, -Mathf.Cos(_facingYaw));

    private Node3D _visual;
    private PlayerAnimator _animator;
    private CameraRig _camera;
    private SwordTrail _trail;
    private CollisionShape3D _collider;
    private CapsuleShape3D _capsule;

    private Vector3 _moveDir;
    private float _moveAmount;
    private float _facingYaw;
    private float _stateTime;
    private float _coyote;
    private float _jumpBuffer, _rollBuffer, _attackBuffer;
    private bool _rollPressed;
    private bool _jumpHeld;
    private bool _attackHeldSinceStart;
    private float _regenDelay;
    private float _invulnerable;
    private float _airTime, _peakFallSpeed, _airMaxSpeed;
    private float _airRoll;
    private bool _jumpAttackUsed;
    private bool _slamLanded, _slamDone;
    private float _landLock;
    private Vector3 _rollDir;
    private float _rollSpeed;
    private bool _rollQueued;
    private bool _crouched;
    private Node3D _lock;
    private float _lockHidden;
    private Vector3 _wallNormal = Vector3.Back;
    private float _regrabTimer;
    private Vector3 _releasedInput;
    private Vector3 _climbJumpDir;
    private Vector3 _mantleFrom, _mantleTravel;
    private Vector3 _climbOffset, _climbOffsetTarget;
    private float _mantleHeight, _mantleSettle;
    private float _glideSpeed;
    private float _updraft;
    private float _visualPitch, _visualRoll, _pitchTarget, _rollTarget;
    private float _deathTimer;
    private float _contactWeight;
    private AttackDef _attack;
    private Vector3 _entryVelocity;
    private float _turnFrom, _turnTo, _lungeTravel;
    private bool _resumeStride;
    private bool _queuedCombo;
    private float _blockImpactTimer;
    private float _visualYOffset;
    private Vector3 _spawnPosition;
    private float _spawnYaw;
    private Vector3 _wind;
    private int _viewerIndex = -1;
    private float _viewerPause;
    private readonly HashSet<IHittable> _hitTargets = new();
    private readonly SphereShape3D _queryShape = new();
    private readonly CapsuleShape3D _thrustShape = new();
    private bool _quaked;
    private PhysicsShapeQueryParameters3D _query;

    public override void _Ready()
    {
        _visual = GetNode<Node3D>("Visual");
        _animator = GetNode<PlayerAnimator>("Animator");
        _camera = GetNode<CameraRig>("CameraRig");
        _collider = GetNode<CollisionShape3D>("Collision");
        _capsule = (CapsuleShape3D)_collider.Shape.Duplicate();
        _collider.Shape = _capsule;
        SetCapsule(StandHeight);
        _facingYaw = Rotation.Y;
        Rotation = Vector3.Zero;
        _visual.Rotation = new Vector3(0, _facingYaw, 0);
        _camera.SetYaw(_facingYaw);
        _spawnPosition = GlobalPosition;
        _spawnYaw = _facingYaw;
        MaxHearts += GameState.BonusHearts;
        MaxStamina += GameState.BonusStamina;
        Stamina = MaxStamina;
        Hearts = MaxHearts;
        AddToGroup("player");

        _query = new PhysicsShapeQueryParameters3D
        {
            Shape = _queryShape,
            CollisionMask = Layers.Hittable,
            CollideWithAreas = true,
            CollideWithBodies = true,
        };

        _trail = new SwordTrail { Name = "SwordTrail" };
        AddChild(_trail);
        CallDeferred(MethodName.InitTrail);
        InitArms();
        InitTorch();
        AddChild(_elbows = new Elbowroom { Name = "Elbowroom" });
        InitSound();
        InitSwim();

        foreach (var arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--demo"))
                AddChild(new DemoPilot { Name = "DemoPilot" });
    }

    private void InitTrail() => _trail.Init(_animator.BladeBase, _animator.BladeTip);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _query?.Dispose();
            _queryShape.Dispose();
            _thrustShape.Dispose();
            _capsule?.Dispose();
        }
        base.Dispose(disposing);
    }

    // =======================================================================================
    // Main loop
    // =======================================================================================
    private bool _awakes;
    public override void _Notification(int what)
    {
        if (what == NotificationUnpaused) _awakes = true;
    }

    public override void _PhysicsProcess(double delta)
    {
        // The key that has closed a menu means nothing in the game: B would roll, A would jump.
        if (_awakes) { _awakes = false; return; }
        float dt = (float)delta;
        if (_landing is { } here) Arrive(here);
        _breathBefore = Stamina;
        ReadInput(dt);
        TickArms(dt);
        TickTorch(dt);
        TickUse();
        TickSatchel(dt);
        TickSound(dt);
        TickWater(dt);
        if (Current is not (State.Aim or State.Viewer or State.Climb or State.ClimbJump or State.Mantle or State.Swim or State.Drown or State.Wash))
            UpdateLock(dt);
        _stateTime += dt;
        _invulnerable = Mathf.Max(0f, _invulnerable - dt);
        Snared = Current is State.Roll or State.Dead ? 0f : Mathf.Max(0f, Snared - dt);
        _blockImpactTimer = Mathf.Max(0f, _blockImpactTimer - dt);

        switch (Current)
        {
            case State.Move: TickMove(dt); break;
            case State.Air: TickAir(dt); break;
            case State.Land: TickLand(dt); break;
            case State.Roll: TickRoll(dt); break;
            case State.Attack: TickAttack(dt); break;
            case State.Charge: TickCharge(dt); break;
            case State.Spin: TickSpin(dt); break;
            case State.JumpAttack: TickJumpAttack(dt); break;
            case State.Block: TickBlock(dt); break;
            case State.Hit: TickHit(dt); break;
            case State.Viewer: TickViewer(dt); break;
            case State.Climb: TickClimb(dt); break;
            case State.ClimbJump: TickClimbJump(dt); break;
            case State.Mantle: TickMantle(dt); break;
            case State.Glide: TickGlide(dt); break;
            case State.Dead: TickDead(dt); break;
            case State.Aim: TickAim(dt); break;
            case State.Rest: TickRest(dt); break;
            case State.Find: TickFind(dt); break;
            case State.Swim: TickSwim(dt); break;
            case State.Drown: TickDrown(dt); break;
            case State.Wash: TickWash(dt); break;
            case State.Carry: TickCarry(dt); break;
            case State.Push: TickPush(dt); break;
        }

        // Hands and boots follow the real rock while climbing.
        bool climbing = Current is State.Climb or State.ClimbJump;
        _contactWeight = Mathf.MoveToward(_contactWeight, climbing ? 1f : 0f, dt * 5f);
        WallAxes(out _, out var wallRight);
        _animator.SetClimbContact(_contactWeight, _wallNormal, wallRight);
        if (!climbing) _climbOffsetTarget = Vector3.Zero;
        _climbOffset = _climbOffset.Lerp(_climbOffsetTarget, 1f - Mathf.Exp(-14f * dt));

        _regrabTimer = Mathf.Max(0f, _regrabTimer - dt);
        if (_deathTimer > 0f && (_deathTimer -= dt) <= 0f)
            Respawn();
        // No stamina recovery while hanging on a wall, in the air under the glider, or in deep water.
        if (Current is not (State.Move or State.Climb or State.ClimbJump or State.Mantle or State.Glide or State.Swim or State.Drown))
            UpdateStamina(dt, false);
        if (Tireless > 0f) (Stamina, Exhausted) = (Mathf.Max(Stamina, _breathBefore), false);
        if (Current is not (State.Move or State.Air))
            _camera.SetSprint(false);

        if (Current is not (State.Climb or State.ClimbJump))
            _pitchTarget = 0f;
        if (Current != State.Glide)
            _rollTarget = 0f;
        _visualPitch = Mathf.Lerp(_visualPitch, _pitchTarget, 1f - Mathf.Exp(-10f * dt));
        _visualRoll = Mathf.Lerp(_visualRoll, _rollTarget, 1f - Mathf.Exp(-6f * dt));
        var rotation = new Vector3(_visualPitch, _facingYaw, _visualRoll);
        _visual.Rotation = rotation;
        _visualYOffset = Mathf.Lerp(_visualYOffset, 0f, 1f - Mathf.Exp(-14f * dt));
        // Lean around the chest on walls (so it keeps its gap to the rock) and swing under the bar when gliding.
        var pivot = Vector3.Up * (Current == State.Glide ? 1.8f : 1.0f);
        var offset = Current == State.Mantle ? MantlePoseOffset() : Vector3.Zero;
        _visual.Position = _climbOffset + offset + Vector3.Up * _visualYOffset + pivot - Basis.FromEuler(rotation) * pivot;

        if (GlobalPosition.Y < KillHeight)
            Respawn();
        RememberPlace(dt);
    }

    private void ReadInput(float dt)
    {
        var raw = Input.GetVector(GameInput.MoveLeft, GameInput.MoveRight, GameInput.MoveForward, GameInput.MoveBack);
        _moveAmount = Mathf.Min(raw.Length(), 1f);
        _moveDir = _moveAmount > 0.01f ? (_camera.FlatBasis * new Vector3(raw.X, 0, raw.Y)).Normalized() : Vector3.Zero;

        if (_moveDir.Dot(_releasedInput) < .5f || Input.IsActionJustPressed(GameInput.Jump))
            _releasedInput = Vector3.Zero;
        _rollPressed = Input.IsActionJustPressed(GameInput.Roll);
        _jumpBuffer = Input.IsActionJustPressed(GameInput.Jump) ? BufferTime : Mathf.Max(0f, _jumpBuffer - dt);
        _rollBuffer = _rollPressed ? BufferTime : Mathf.Max(0f, _rollBuffer - dt);
        _attackBuffer = Input.IsActionJustPressed(GameInput.Attack) ? 0.25f : Mathf.Max(0f, _attackBuffer - dt);
        _jumpHeld = Input.IsActionPressed(GameInput.Jump);
        if (!Input.IsActionPressed(GameInput.Attack))
            _attackHeldSinceStart = false;

        if (Input.IsActionJustPressed(GameInput.AnimViewer))
            ToggleViewer();
        if (Input.IsActionJustPressed(GameInput.Respawn))
            Respawn();
        if (Input.IsActionJustPressed(GameInput.DebugHit))
            ReceiveHit(new HitInfo { Origin = GlobalPosition + Facing * 1.5f, Damage = 1, Knockback = 5f, Source = this });
    }

    private void SetState(State next)
    {
        FreeHands(next);
        _resumeStride = next == State.Move && Current is (State.Attack or State.Spin or State.JumpAttack or State.Charge);
        if (Current is State.Attack or State.Spin or State.JumpAttack or State.Viewer)
            _trail.Emitting = false;
        if (Current == State.Roll && next != State.Roll)
            RestoreCapsuleAfterRoll();
        if (Current == State.Aim && next != State.Aim)
            StopAim();
        InterruptHandling(next);
        bool handsBusy = next is State.Climb or State.ClimbJump or State.Mantle or State.Glide or State.Rest or State.Find or State.Swim or State.Drown or State.Wash or State.Carry or State.Push;
        // Floating motion slides evenly over bumpy rock in any direction; walking needs floor logic.
        MotionMode = next is State.Climb or State.ClimbJump or State.Swim or State.Drown ? MotionModeEnum.Floating : MotionModeEnum.Grounded;
        if (InWater && next is not (State.Swim or State.Drown)) SetCapsule(StandHeight);
        _animator.SetGearStowed(handsBusy);
        if (next == State.Glide && Current != State.Glide)
        {
            _animator.OpenGlider();
            Say("glide_open");
        }
        else if (next != State.Glide && Current is State.Glide or State.Viewer)
        {
            _animator.CloseGlider();
            if (Current == State.Glide) Say("glide_close");
        }
        if (Current == State.Charge) Sfx.Hush("charge");
        Current = next;
        _stateTime = 0f;
    }

    // =======================================================================================
    // States
    // =======================================================================================
    private float MoveSpeed(bool crouched, bool canStand, out bool sprinting)
    {
        bool walk = Input.IsActionPressed(GameInput.Walk) || _moveAmount < .5f;
        sprinting = !walk && canStand && !Exhausted && Input.IsActionPressed(GameInput.Sprint);
        if (sprinting) return SprintSpeed * WadePace;
        if (_moveAmount <= .05f) return 0f;
        if (crouched) return CrouchSpeed * (walk ? .6f : 1f);
        return (walk ? WalkSpeed : RunSpeed) * WadePace;
    }

    private void TickMove(float dt)
    {
        bool grounded = IsOnFloor();
        _coyote = grounded ? CoyoteTime : _coyote - dt;
        if (!grounded && _coyote <= 0f) { EnterAir(false); return; }
        if (Input.IsActionJustPressed(GameInput.Crouch))
            SetCrouched(!_crouched);
        if (_jumpBuffer > 0f && (grounded || _coyote > 0f) && StandUp()) { DoJump(); return; }
        if (_rollBuffer > 0f && grounded && Under < .7f) { StartRoll(); TickRoll(dt); return; }
        if (HasBow && Armed && grounded && (_attackBuffer > 0f || Input.IsActionPressed(GameInput.Block))) { StartAim(); return; }
        if (_attackBuffer > 0f && CanStand()) { StartAttack(0); TickAttack(dt); return; }
        if (BlockHeld && grounded && StandUp()) { SetState(State.Block); TickBlock(dt); return; }
        if (!_crouched && _moveAmount > 0.3f && TryStartClimb(_moveDir)) return;

        float speed = SelectGroundSpeed();
        bool throwing = _handling == Handling.Throw;
        if (throwing || _handling == Handling.Eat)
        {
            speed = Mathf.Min(speed, throwing ? 3f : 2.2f);
            Sprinting = false;
        }
        UpdateStamina(dt, Sprinting);

        float accel = speed > HorizontalSpeed ? GroundAcceleration : GroundDeceleration;
        Accelerate(_moveDir * speed, accel, dt);
        if (throwing)
            TurnToward((ThrowTarget() - GlobalPosition) with { Y = 0f }, dt, 16f);
        else if (HasLock && !Sprinting)
            TurnToward(DirToLock(), dt, 16f);
        else
            TurnToward(_moveDir, dt, TurnSharpness);
        ApplyGravity(dt);
        MoveBody(dt, true);

        PlayGroundMotion(speed);
        _camera.SetSprint(Sprinting);
    }

    private float SelectGroundSpeed()
    {
        float speed = MoveSpeed(_crouched, !_crouched || CanStand(), out bool sprinting);
        Sprinting = sprinting;
        if (sprinting && _crouched) StandUp();
        return speed;
    }

    private void PlayGroundMotion(float speed)
    {
        bool locked = HasLock || _handling == Handling.Throw;
        float hs = HorizontalSpeed;
        // On push-off, blend straight into the requested cycle. Playback
        // still follows real velocity while the capsule accelerates.
        if (hs >= speed || _stateTime > .25f) _resumeStride = false;
        float gait = _resumeStride ? speed : hs;
        if (_crouched)
        {
            if (locked)
                PlayDirectional("CrouchIdle", "CrouchWalk", "CrouchBack", "CrouchLeft", "CrouchRight", CrouchAnimSpeed, CrouchAnimSpeed);
            else if (hs < 0.2f && speed == 0f)
                _animator.PlayLoco("CrouchIdle", 1f, 0.25f);
            else
                _animator.PlayLoco("CrouchWalk", hs / CrouchAnimSpeed);
        }
        else if (locked && !Sprinting && gait > (WalkSpeed + RunSpeed) * 0.5f)
            PlayDirectional("LockIdle", "StrafeRunForward", "StrafeRunBack", "StrafeRunLeft", "StrafeRunRight", RunAnimSpeed, RunAnimSpeed);
        else if (locked && !Sprinting)
            PlayDirectional("LockIdle", "StrafeForward", "StrafeBack", "StrafeLeft", "StrafeRight", StrafeAnimSpeed, StrafeSideAnimSpeed);
        else if (hs < 0.2f && speed == 0f)
            _animator.PlayLoco("Idle", 1f, 0.22f);
        else if (Sprinting && gait > RunSpeed * 0.9f)
            _animator.PlayLoco("Sprint", hs / SprintAnimSpeed);
        else if (gait > (WalkSpeed + RunSpeed) * 0.5f)
            _animator.PlayLoco("Run", hs / RunAnimSpeed);
        else
            _animator.PlayLoco("Walk", hs / WalkAnimSpeed);
    }

    /// <summary>Pick the idle / forward / back / side clip from velocity relative to the facing.</summary>
    private void PlayDirectional(string idle, string forward, string back, string left, string right,
        float forwardSpeed, float sideSpeed)
    {
        float hs = HorizontalSpeed;
        if (hs <= 0.3f)
        {
            _animator.PlayLoco(idle, 1f, 0.15f);
            return;
        }
        float ahead = Velocity.Dot(Facing);
        float side = Velocity.Dot(Facing.Cross(Vector3.Up));
        // Eight sectors with hysteresis. Keep the same supporting foot during a turn.
        string prefix = forward switch
        {
            "BlockWalk" => "Block",
            "CrouchWalk" => "Crouch",
            "StrafeRunForward" => "StrafeRun",
            _ => "Strafe"
        };
        string diagonal = prefix + (ahead > 0 ? "Forward" : "Back") + (side > 0 ? "Right" : "Left");
        float angle = Mathf.Atan2(Mathf.Abs(side), Mathf.Abs(ahead));
        float margin = _animator.Current == diagonal ? .065f : -.045f;
        if (angle > Mathf.Pi * .375f + margin)
            _animator.PlayLoco(side > 0 ? right : left, hs / sideSpeed, 0.135f);
        else if (angle < Mathf.Pi * .125f - margin)
            _animator.PlayLoco(ahead > 0 ? forward : back, hs / forwardSpeed, 0.135f);
        else
            _animator.PlayLoco(diagonal, hs / forwardSpeed, 0.135f);
    }

    private void DoJump()
    {
        _jumpBuffer = 0f;
        _coyote = 0f;
        var v = Velocity;
        // Whoever is in the moss to the thighs has nothing to jump off from.
        v.Y = JumpVelocity * (_water.Mire ? Mathf.Lerp(1f, .45f, Mathf.Clamp((Under - .3f) / .5f, 0f, 1f)) : 1f);
        Velocity = v;
        Contact(-3f, 1.06f);
        Say("jump");
        EnterAir(true);
    }

    private void EnterAir(bool jumped)
    {
        SetState(State.Air);
        _airTime = 0f;
        _airRoll = 0f;
        _peakFallSpeed = 0f;
        _jumpAttackUsed = false;
        _airMaxSpeed = Mathf.Max(HorizontalSpeed, RunSpeed);
        if (jumped)
            _animator.Play("JumpStart", 0.08f, 1f, true);
        else
            _animator.Play("Fall", 0.3f);
    }

    private void TickAir(float dt)
    {
        _airTime += dt;
        _coyote -= dt;
        _airRoll = _rollPressed ? AirRollWindow : Mathf.Max(0f, _airRoll - dt);
        if (_jumpBuffer > 0f && _coyote > 0f) { DoJump(); return; }
        if (_jumpBuffer > 0f && _airTime > 0.12f && Stamina > 0f && Satchel.Has("glider")) { StartGlide(); return; }
        if (_attackBuffer > 0f && !_jumpAttackUsed && Weapon.Plunge != null) { StartJumpAttack(); return; }
        if (_moveAmount > 0.3f && TryStartClimb(_moveDir)) return;

        AirControl(dt, 1f);
        TurnToward(HasLock ? DirToLock() : _moveDir, dt, TurnSharpness * 0.5f);
        ApplyGravity(dt, Velocity.Y > 0f && !_jumpHeld ? JumpCutGravityMultiplier : 1f);
        MoveBody(dt, false);
        if (Unhang(dt)) return;
        _peakFallSpeed = Mathf.Max(_peakFallSpeed, -Velocity.Y);

        if (_animator.Current == "JumpStart" && _animator.IsDone)
            _animator.Play(Velocity.Y > 0f ? "JumpAir" : "Fall", 0.15f);
        else if (_animator.Current == "JumpAir" && Velocity.Y < -2f)
            _animator.Play("Fall", 0.35f);

        if (IsOnFloor())
            Landed(0.08f);
    }

    private Vector3 _hungAt;
    private float _hung;

    /// <summary>
    /// Between the rim of a jar and two walls a body can get caught: nothing it touches counts as a floor, so it neither
    /// stands nor falls, and no key helps. Whoever has hung like that for a moment hops off towards the freest side.
    /// </summary>
    private bool Unhang(float dt)
    {
        // Slower than a quarter of a metre in a second: between stone and brick one creeps along.
        bool still = GlobalPosition.DistanceSquaredTo(_hungAt) < 1.6e-5f;
        _hungAt = GlobalPosition;
        bool caught = false;
        if (still && !IsOnFloor())
            for (int i = 0; i < GetSlideCollisionCount(); i++) caught |= GetSlideCollision(i).GetNormal().Y > .05f;
        if (!caught) { _hung = 0f; return false; }
        if ((_hung += dt) < .3f) return false;
        _hung = 0f;
        var lifted = GlobalTransform.Translated(Vector3.Up * .5f);
        var (way, far) = (Vector3.Zero, -1f);
        var hit = new KinematicCollision3D();
        for (int i = 0; i < 12; i++)
        {
            var to = Vector3.Forward.Rotated(Vector3.Up, i * Mathf.Tau / 12f);
            float free = TestMove(lifted, to * 1.2f, hit) ? hit.GetTravel().Length() : 1.2f;
            if (free > far + .01f) (way, far) = (to, free);
        }
        EnterAir(false);
        Velocity = way * 3.4f + Vector3.Up * JumpVelocity * .8f;
        return true;
    }

    private void Landed(float minLock)
    {
        if (_jumpBuffer > 0f && StandUp()) { DoJump(); return; }
        // Roll pressed late in the fall: roll out of the landing (also skips the hard landing).
        if (_airRoll > 0f || _rollBuffer > 0f)
        {
            _airRoll = 0f;
            StartRoll(carry: true);
            return;
        }
        LandingSound();
        if (_peakFallSpeed > HardLandingSpeed)
        {
            SetState(State.Land);
            _landLock = 0.32f;
            _animator.Play("Land", 0.05f, 1f, true);
            _camera.Shake(0.12f);
        }
        else if (_peakFallSpeed > 5f || minLock > 0.1f)
        {
            SetState(State.Land);
            _landLock = minLock;
            _animator.Play("Land", 0.06f, 1.5f, true);
        }
        else
        {
            SetState(State.Move);
        }
    }

    private void TickLand(float dt)
    {
        Accelerate(Vector3.Zero, GroundDeceleration * 0.6f, dt);
        ApplyGravity(dt);
        MoveBody(dt, true);
        if (!IsOnFloor()) { EnterAir(false); return; }
        if (_rollBuffer > 0f) { StartRoll(carry: true); return; }   // rolling out works through the landing lock
        if (_stateTime < _landLock) return;
        if (_jumpBuffer > 0f) { DoJump(); return; }
        if (_attackBuffer > 0f) { StartAttack(0); return; }
        if (_moveAmount > 0.1f || _animator.IsDone)
            SetState(State.Move);
    }

    private void StartRoll(bool chained = false, bool carry = false)
    {
        _rollBuffer = 0f;
        _rollQueued = false;
        var flat = new Vector3(Velocity.X, 0, Velocity.Z);
        _rollDir = _moveAmount > 0.1f ? _moveDir : carry && flat.Length() > 1f ? flat.Normalized() : Facing;
        _rollSpeed = carry ? Mathf.Max(RollSpeed, flat.Length()) : RollSpeed;
        _turnFrom = _facingYaw;
        _invulnerable = Mathf.Max(_invulnerable, RollInvulnerability);
        SetCapsule(CrouchHeight);  // a rolling body fits under low ceilings
        SetState(State.Roll);
        Say("roll");
        if (chained)
        {
            // Alternate clips so the chained roll can crossfade, and skip the standing anticipation.
            bool useChain = _animator.Current != "RollChain";
            _animator.Play(useChain ? "RollChain" : "Roll", 0.12f, 1f, true);
            if (!useChain)
                _animator.Seek(2f / 30f);
        }
        else
        {
            _animator.Play("Roll", carry ? 0.04f : 0.05f, 1f, true);
            if (carry)
                _animator.Seek(2f / 30f);   // landing rolls start already crouched
        }
    }

    private void TickRoll(float dt)
    {
        float t = _stateTime;
        if (_rollPressed && t > RollQueueOpen)
            _rollQueued = true;
        if (_moveAmount > 0.1f && t < RollMoveTime * 0.5f)
            _rollDir = _rollDir.Slerp(_moveDir, Mathf.Min(1f, dt * 3f)).Normalized();
        _facingYaw = Mathf.LerpAngle(_turnFrom, YawOf(_rollDir), Mathf.SmoothStep(0, .13f, t));
        float k = t < RollMoveTime ? 1f - Mathf.Pow(t / RollMoveTime, 2f) : 0f;
        // Hand momentum to the requested gait as the lead boot comes down.
        // Keep the short capsule and the chain/cancel windows until the catch.
        float takeOver = Mathf.SmoothStep(RollMoveTime * .69f, RollMoveTime, t);
        var target = _rollDir * _rollSpeed * k;
        if (takeOver > 0f && _moveAmount > .05f && !_rollQueued)
        {
            bool clear = CanStand();
            float nextSpeed = MoveSpeed(_crouched || !clear, clear, out _);
            target = target.Lerp(_moveDir * nextSpeed, takeOver);
        }
        _rollSpeed = Mathf.MoveToward(_rollSpeed, RollSpeed, dt * 6f);
        Velocity = new Vector3(target.X, Velocity.Y, target.Z);
        ApplyGravity(dt);
        MoveBody(dt, true);

        if (!IsOnFloor() && t > 0.15f) { EnterAir(false); return; }
        if (_rollQueued && t >= RollChainAt) { StartRoll(chained: true); return; }
        if (t >= RollCancelTime)
        {
            if (_attackBuffer > 0f && CanStand()) { StartAttack(0); return; }
            if (_jumpBuffer > 0f && CanStand()) { StandUp(); DoJump(); return; }
            if (BlockHeld && CanStand())
            {
                StandUp();
                SetState(State.Block);
                _animator.Play("BlockIdle", .14f);
                return;
            }
            // A stationary tunnel exit also blends at the low catch, before
            // the natural end of the roll would lift the head into the roof.
            if (_moveAmount > .05f || _crouched || !CanStand())
            {
                SetState(State.Move);
                PlayGroundMotion(SelectGroundSpeed());
                _camera.SetSprint(Sprinting);
                return;
            }
        }
        if (_animator.IsDone)
            SetState(State.Move);
    }

    private void StartAttack(int index)
    {
        if (HasBow)
        {
            if (IsOnFloor()) StartAim();
            return;
        }
        bool low = _crouched || Current == State.Roll;
        bool lateChain = index > 0 && _animator.Position > _attack.ChainAt + .07f;
        if (_crouched) StandUp();
        _attackBuffer = 0f;
        _queuedCombo = false;
        ComboIndex = index;
        _attack = Weapon.Combo[index];
        _quaked = _swung = false;
        _hitTargets.Clear();
        _attackHeldSinceStart = Input.IsActionPressed(GameInput.Attack);
        var aim = HasLock ? DirToLock() : _moveAmount > 0.2f ? _moveDir : SoftTarget() ?? Facing;
        _turnFrom = _facingYaw;
        _turnTo = YawOf(aim);
        _lungeTravel = 0;
        _entryVelocity = index == 0 ? new Vector3(Velocity.X, 0, Velocity.Z) : Vector3.Zero;
        bool running = _entryVelocity.Dot(aim) > (WalkSpeed + RunSpeed) * .5f;
        string clip = _attack.Clip;
        float fade = lateChain ? .14f : .055f;
        if (index == 0)
        {
            if (Weapon.Id == WeaponId.Sword && low) clip = "CrouchAttack";
            else if (Weapon.Id == WeaponId.Sword && running) clip = "RunAttack";
            fade = low ? .12f : HorizontalSpeed > .25f ? .15f : .095f;
        }
        Sprinting = false;
        SetState(State.Attack);
        _animator.Play(clip, fade, 1f, true);
    }

    private void TickAttack(float dt)
    {
        // Hit-stop slows the pose, so contacts, lunges and chains use clip time too.
        float t = _animator.Position;
        var a = _attack;
        _facingYaw = Mathf.LerpAngle(_turnFrom, _turnTo, Mathf.SmoothStep(0, .19f, t));
        float travel = a.LungeDistance * Mathf.SmoothStep(a.LungeStart, a.LungeEnd, t);
        var motion = Facing * ((travel - _lungeTravel) / dt) + _entryVelocity * Mathf.Max(0f, 1f - t / .21f);
        _lungeTravel = travel;
        if (t > a.Recover - .09f && !_queuedCombo)
            Accelerate(_moveDir * MoveSpeed(false, true, out _), GroundAcceleration, dt);
        else
            Velocity = new Vector3(motion.X, Velocity.Y, motion.Z);
        ApplyGravity(dt);
        MoveBody(dt, true);
        SwingWindow(a, t);
        if (a.Quake > 0f && t >= a.Quake && !_quaked)
        {
            _quaked = true;
            StrikeFloor(a.Damage > 4 ? .24f : .18f);
            HitQuery(Weapon.Slam with { Damage = a.Damage - 1 });   // whoever the blade itself missed
        }

        // Holding the button through the first slash turns it into a charge (spin attack).
        if (ComboIndex == 0 && _attackHeldSinceStart && t >= a.ChainAt && !Exhausted) { StartCharge(); return; }
        if (_attackBuffer > 0f && t >= a.ComboOpen && a.ChainAt > 0f)
            _queuedCombo = true;
        if (_queuedCombo && t >= a.ChainAt) { StartAttack(ComboIndex + 1); return; }

        if (t > a.HitEnd)
        {
            if (_rollBuffer > 0f) { StartRoll(); return; }
            if (_jumpBuffer > 0f && IsOnFloor()) { DoJump(); return; }
            if (BlockHeld && t > a.HitEnd + 0.1f) { SetState(State.Block); return; }
        }
        if (!IsOnFloor() && t > 0.25f) { EnterAir(false); return; }
        if ((t >= a.Recover && _moveAmount > 0.2f) || _animator.IsDone)
            SetState(State.Move);
    }

    private void StartCharge()
    {
        SetState(State.Charge);
        Say("charge");
        ChargeAmount = 0f;
        _animator.Play("ChargeStart", Weapon.Id == WeaponId.Sword ? .055f : .16f);
    }

    private void TickCharge(float dt)
    {
        if (ChargeAmount < 1f && ChargeAmount + dt / .6f >= 1f) Say("charge_ready");
        ChargeAmount = Mathf.Min(1f, ChargeAmount + dt / 0.6f);
        if (_animator.Current == "ChargeStart" && _animator.IsDone)
            _animator.Play("ChargeLoop", .04f);
        Accelerate(Vector3.Zero, GroundDeceleration, dt);
        TurnToward(HasLock ? DirToLock() : _moveDir, dt, 5f);
        ApplyGravity(dt);
        MoveBody(dt, true);
        if (_rollBuffer > 0f) { ChargeAmount = 0f; StartRoll(); return; }
        if (!Input.IsActionPressed(GameInput.Attack))
        {
            if (ChargeAmount >= 1f && Stamina > 0f)
                StartSpin();
            else
                SetState(State.Move);
            ChargeAmount = 0f;
        }
    }

    private void StartSpin()
    {
        Stamina = Mathf.Max(0f, Stamina - SpinStaminaCost);
        _regenDelay = StaminaRegenDelay;
        _attack = Weapon.Spin;
        _swung = false;
        _hitTargets.Clear();
        SetState(State.Spin);
        _animator.Play(_attack.Clip, 0.05f, 1f, true);
        _camera.Shake(0.06f);
    }

    private void TickSpin(float dt)
    {
        float t = _animator.Position;
        Accelerate(Vector3.Zero, GroundDeceleration, dt);
        ApplyGravity(dt);
        MoveBody(dt, true);
        SwingWindow(_attack, t);
        if ((t >= _attack.Recover && _moveAmount > 0.2f) || _animator.IsDone)
            SetState(State.Move);
    }

    private void StartJumpAttack()
    {
        _attackBuffer = 0f;
        _jumpAttackUsed = true;
        _slamLanded = false;
        _slamDone = false;
        _attack = Weapon.Plunge;
        _swung = false;
        _hitTargets.Clear();
        _turnFrom = _facingYaw;
        _turnTo = HasLock ? YawOf(DirToLock()) : _facingYaw;
        var v = Velocity;
        v.Y = Mathf.Max(v.Y, 3f);
        Velocity = v;
        SetState(State.JumpAttack);
        _animator.Play(_attack.Clip, .11f, 1f, true);
    }

    private void TickJumpAttack(float dt)
    {
        float at = _animator.Position;
        if (!_slamLanded)
        {
            bool leaning = LeanIntoPlunge(dt);
            _facingYaw = Mathf.LerpAngle(_turnFrom, _turnTo, Mathf.SmoothStep(0, .17f, at));
            if (!leaning) AirControl(dt, 0.3f);
            if (at >= JumpHoldTime - 0.005f)
            {
                // Freeze on the pre-impact pose and plunge until the boots touch down.
                _animator.SetSpeed(0f);
                if (!leaning) Accelerate(Vector3.Zero, 10f, dt);
                Velocity = new Vector3(Velocity.X, Mathf.Min(Velocity.Y, -PlungeSpeed), Velocity.Z);
            }
            ApplyGravity(dt);
            MoveBody(dt, false);
            if (Unhang(dt)) return;
            SwingWindow(_attack, at);
            if (IsOnFloor() && _stateTime > 0.04f)
            {
                _slamLanded = true;
                // A short hop can land before the swing finishes: hurry it to the strike.
                _animator.SetSpeed(at < JumpHoldTime ? 2.5f : 1f);
            }
            return;
        }

        if (at >= JumpHoldTime)
            _animator.SetSpeed(1f);
        Accelerate(Vector3.Zero, GroundDeceleration, dt);
        ApplyGravity(dt);
        MoveBody(dt, true);
        _trail.Emitting = at >= JumpHoldTime - 0.04f && at <= JumpImpactTime + 0.05f;
        if (!_slamDone && at >= JumpImpactTime)
        {
            _slamDone = true;
            Slam();
        }
        if (!IsOnFloor()) { EnterAir(false); return; }
        if (_slamDone && at > JumpImpactTime + 0.3f)
        {
            if (_rollBuffer > 0f) { StartRoll(); return; }
            if (_jumpBuffer > 0f) { DoJump(); return; }
            if (_attackBuffer > 0f) { StartAttack(0); return; }
        }
        if ((at >= Weapon.Slam.Recover && _moveAmount > 0.2f) || _animator.IsDone)
            SetState(State.Move);
    }

    /// <summary>
    /// Falling out of a glide carries the hero metres past whatever he aimed at. From well above an
    /// enemy, the plunge leans towards it. Ordinary jump attacks are too low for this.
    /// </summary>
    private bool LeanIntoPlunge(float dt)
    {
        ILockable below = null;
        float nearest = PlungeReach;
        foreach (var node in GetTree().GetNodesInGroup(Core.Groups.Lockable))
        {
            if (node is not ILockable { CanLock: true } foe || GlobalPosition.Y - foe.LockPoint.Y < 1f) continue;
            float away = new Vector2(foe.LockPoint.X - GlobalPosition.X, foe.LockPoint.Z - GlobalPosition.Z).Length();
            if (away < nearest) (below, nearest) = (foe, away);
        }
        if (below == null) return false;
        var to = (below.LockPoint - GlobalPosition) with { Y = 0f };
        if (to.Length() > .5f) _turnTo = YawOf(to);
        Accelerate((to * 7f).LimitLength(8f), 60f, dt);
        return true;
    }

    /// <summary>The blade hits the floor: dust, shake and a shockwave around the impact.</summary>
    private void Slam()
    {
        StrikeFloor(.2f);
        _hitTargets.Clear();
        HitQuery(Weapon.Slam);
    }

    private void StrikeFloor(float force)
    {
        var tip = _animator.BladeTip != null ? _animator.BladeTip.GlobalPosition : GlobalPosition + Facing;
        Fx.Dust(GetParent(), new Vector3(tip.X, GlobalPosition.Y + 0.03f, tip.Z), 1.2f);
        Fx.Sparks(GetParent(), new Vector3(tip.X, GlobalPosition.Y + .11f, tip.Z), true);
        Sfx.Play("slam", tip, force > .2f ? 0f : -2.5f, force > .2f ? .92f : 1f);
        _camera.Shake(force);
        _animator.HitStop(0.06f);
    }

    private void TickBlock(float dt)
    {
        if (!BlockHeld && _blockImpactTimer <= 0f) { SetState(State.Move); return; }
        if (_rollBuffer > 0f) { StartRoll(); TickRoll(dt); return; }
        if (_attackBuffer > 0f) { StartAttack(0); TickAttack(dt); return; }
        if (!IsOnFloor()) { EnterAir(false); return; }

        TurnToward(HasLock ? DirToLock() : -_camera.FlatBasis.Z, dt, 14f);
        Accelerate(_moveDir * BlockMoveSpeed * _moveAmount, GroundAcceleration, dt);
        ApplyGravity(dt);
        MoveBody(dt, true);
        if (_blockImpactTimer > 0f)
            return;
        PlayDirectional("BlockIdle", "BlockWalk", "BlockBack", "BlockLeft", "BlockRight", BlockWalkAnimSpeed, BlockSideAnimSpeed);
    }

    private void TickHit(float dt)
    {
        _facingYaw = Mathf.LerpAngle(_turnFrom, _turnTo, Mathf.SmoothStep(0, .22f, _stateTime));
        Accelerate(Vector3.Zero, 9f, dt);
        ApplyGravity(dt);
        MoveBody(dt, false);
        if (_stateTime > 0.5f && Hearts > 0)
        {
            if (IsOnFloor())
                SetState(State.Move);
            else
                EnterAir(false);
        }
    }

    // =======================================================================================
    // Climbing
    // =======================================================================================
    private static readonly (float Height, float Side)[] WallProbes =
        { (1.0f, 0f), (0.55f, 0f), (1.45f, 0f), (1.0f, -0.25f), (1.0f, 0.25f) };
    private static readonly float[] MantleOffsets = { 0f, -.18f, .18f, .36f };

    private Godot.Collections.Dictionary Ray(Vector3 from, Vector3 to) =>
        GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, to, Layers.World, new() { GetRid() }));

    private static bool NotClimbable(Godot.Collections.Dictionary hit)
    {
        for (var n = hit["collider"].AsGodotObject() as Node; n != null; n = n.GetParent())
            if (n.IsInGroup(Core.Groups.Hittable) || n.IsInGroup("noclimb") || World.Island.Land.Current is { } land && n.IsInGroup(World.Island.Ground.Group) && land.IsSmooth((Vector3)hit["position"]))
                return true;
        return false;
    }

    /// <summary>
    /// A block one can push. Whoever walks up to it wants to take hold of it, so he only climbs it out of a jump.
    /// </summary>
    private bool KeepsOff(Godot.Collections.Dictionary hit) => Current == State.Move && hit["collider"].AsGodotObject() is Weights.PushBlock;

    private Vector3 FlatNormal
    {
        get
        {
            var flat = new Vector3(_wallNormal.X, 0, _wallNormal.Z);
            return flat.LengthSquared() > 1e-4f ? flat.Normalized() : -Facing;
        }
    }

    /// <summary>Grab a steep surface in front of the chest when moving into it.</summary>
    private bool TryStartClimb(Vector3 direction, bool fromMantle = false)
    {
        if (_regrabTimer > 0f || !_releasedInput.IsZeroApprox() || Exhausted || Stamina <= 1f)
            return false;
        // Reversing away from a wall can back the player into another one.
        // Don't immediately interpret the same stick position as "climb down".
        if (ClimbInput().Y < -.3f && (IsOnFloor() || FloorBelow(.25f))) return false;
        var dir = new Vector3(direction.X, 0, direction.Z);
        if (dir.LengthSquared() < 1e-4f)
            return false;
        dir = dir.Normalized();
        var chest = GlobalPosition + Vector3.Up * 1.0f;
        var hit = Ray(chest, chest + dir * ClimbReach);
        // A sloping apron can stop the capsule before the chest reaches the
        // steeper face. Extend the upper probe only when there is rock at shin level.
        if (hit.Count == 0 && (IsOnWall() || fromMantle))
        {
            var shin = GlobalPosition + Vector3.Up * (StepHeight + .02f);
            var baseHit = Ray(shin, shin + dir * ClimbReach);
            if (baseHit.Count == 0 || NotClimbable(baseHit) || KeepsOff(baseHit)) return false;
            hit = Ray(chest, chest + dir * (ClimbReach + .42f));
            // A low shelf can block walking but end below the chest. Keep
            // stairs on the ordinary step-up path and require a safe landing.
            if (!fromMantle && hit.Count == 0 && IsOnFloor() && ClimbInput().Y > .3f &&
                dir.Dot(-(Vector3)baseHit["normal"]) > .45f && TryMantle(dir, StepHeight))
            {
                _wallNormal = -dir;
                _facingYaw = YawOf(dir);
                SetLock(null);
                Sprinting = false;
                _coyote = 0f;
                return true;
            }
        }
        if (hit.Count == 0 || NotClimbable(hit) || KeepsOff(hit))
            return false;
        var normal = (Vector3)hit["normal"];
        if (normal.Y >= ClimbMaxNormalY || normal.Y < -0.6f || dir.Dot(-normal) < 0.55f)
            return false;
        if (!StandUp()) return false;
        _wallNormal = normal;
        SetLock(null);
        _coyote = _rollBuffer = _attackBuffer = 0f;
        Sprinting = false;
        Velocity = Vector3.Zero;
        SetState(State.Climb);
        Say("climb_grab", 3f);
        _facingYaw = YawOf(-FlatNormal);
        _animator.Play("ClimbIdle", 0.18f);
        return true;
    }

    [System.Flags]
    private enum WallSupport { None = 0, Left = 1, Right = 2, Chest = 4 }

    /// <summary>Average the wall normal under the body and measure the gap at chest height.</summary>
    private bool ProbeWall(out Vector3 normal, out float distance, out WallSupport support)
    {
        WallAxes(out _, out var right);
        var into = -FlatNormal;
        normal = Vector3.Zero;
        support = WallSupport.None;
        distance = -1f;
        int hits = 0;
        foreach (var (height, side) in WallProbes)
        {
            var from = GlobalPosition + Vector3.Up * height + right * side;
            var hit = Ray(from, from + into * (ClimbReach + .47f));
            if (hit.Count == 0 || NotClimbable(hit))
                continue;
            var n = (Vector3)hit["normal"];
            if (n.Y >= ClimbMaxNormalY + .12f || n.Y < -.6f || n.Dot(into) > -.25f)
                continue;
            normal += n;
            hits++;
            if (side <= 0f) support |= WallSupport.Left;
            if (side >= 0f) support |= WallSupport.Right;
            if (height >= 1f) support |= WallSupport.Chest;
            if (distance < 0f && side == 0f)
                distance = from.DistanceTo((Vector3)hit["position"]) + (1f - height) * n.Y / -n.Dot(into);
        }
        if (hits == 0 || normal.IsZeroApprox())
            return false;
        normal = normal.Normalized();
        if (distance < 0f)
            distance = ClimbDistance;
        return true;
    }

    private void WallAxes(out Vector3 up, out Vector3 right)
    {
        up = Vector3.Up - _wallNormal * _wallNormal.Dot(Vector3.Up);
        up = up.LengthSquared() > 1e-4f ? up.Normalized() : -FlatNormal;
        right = (-_wallNormal).Cross(up).Normalized();
    }

    private static Vector2 ClimbInput()
    {
        var raw = Input.GetVector(GameInput.MoveLeft, GameInput.MoveRight, GameInput.MoveForward, GameInput.MoveBack);
        return new Vector2(raw.X, -raw.Y);   // x = right, y = up the wall
    }

    /// <summary>Travel tangent to the face, then correct the gap separately.
    /// Floating MoveAndSlide preserves the full speed on collision. Feeding it
    /// the wall attraction too can turn a small step into a surge or a dead stop.</summary>
    private float StickToWall(Vector3 move, float distance, float dt)
    {
        var origin = GlobalPosition;
        Velocity = move;
        MoveAndSlide();
        float progress = (GlobalPosition - origin).Dot(move.Normalized()) / dt;

        // The standing capsule touches a slope at its lower end. Its chest is
        // farther from the rock than the leaning model's chest.
        float flat = Mathf.Max(.6f, _wallNormal.Dot(FlatNormal));
        float gap = ClimbDistance / flat;
        float error = distance - gap;
        var correction = -FlatNormal * Mathf.Clamp(error * 10f, -2f, 2f) * dt;
        if (!correction.IsZeroApprox())
            MoveAndCollide(correction);
        float residual = error + (GlobalPosition - origin - move * dt).Dot(FlatNormal);
        _climbOffsetTarget = -FlatNormal * Mathf.Clamp(residual, 0f, .52f);
        _facingYaw = YawOf(-FlatNormal);
        _pitchTarget = -Mathf.Asin(Mathf.Clamp(_wallNormal.Y, -.35f, .69f));
        return Mathf.Max(0f, progress);
    }

    private void TickClimb(float dt)
    {
        if (_rollPressed || Stamina <= 0f) { LetGo(requireNewInput: true); return; }
        var input = ClimbInput();
        if (!ProbeWall(out var normal, out float distance, out var support))
        {
            if (!(input.Y > 0.3f && TryMantle(-FlatNormal)))
                LetGo();
            return;
        }
        _wallNormal = _wallNormal.Slerp(normal, Mathf.Min(1f, dt * 8f)).Normalized();
        WallAxes(out var up, out var right);
        // Hold at an exposed end or under a blocked lip. The player can
        // reverse, traverse, kick off or drop without losing the last grip.
        if (input.X < 0 && (support & WallSupport.Left) == 0 ||
            input.X > 0 && (support & WallSupport.Right) == 0)
            input.X = 0f;
        if ((support & WallSupport.Chest) == 0 && input.Y >= 0)
        {
            if (input.Y > .3f && TryMantle(-FlatNormal)) return;
            input.Y = 0f;
            if (input.X == 0f) _jumpBuffer = 0f;
        }
        if (_jumpBuffer > 0f) { StartClimbJump(input, up, right); return; }

        bool moving = input.LengthSquared() > .04f;
        var move = moving ? right * input.X * ClimbSideSpeed + up * input.Y * ClimbSpeed : Vector3.Zero;
        float speed = StickToWall(move, distance, dt);
        if (speed > .045f) Drain(ClimbStaminaPerSecond * dt);
        if (input.Y > .3f && TryMantle(-FlatNormal)) return;
        if (input.Y < -.3f && FloorBelow(.25f))
        {
            _regrabTimer = ClimbRegrabDelay;
            FinishClimb(dt, .29f);
            return;
        }

        if (speed <= .045f)
            _animator.PlayLoco("ClimbIdle", 1f, 0.2f);
        else if (Mathf.Min(Mathf.Abs(input.X), Mathf.Abs(input.Y)) > .38f * input.Length())
        {
            string clip = (input.Y > 0 ? "ClimbUp" : "ClimbDown") + (input.X > 0 ? "Right" : "Left");
            _animator.PlayLoco(clip, new Vector2(ClimbSideSpeed * input.X / ClimbSideAnimSpeed,
                ClimbSpeed * input.Y / ClimbAnimSpeed).Length(), .16f);
        }
        else if (Mathf.Abs(input.X) > Mathf.Abs(input.Y))
            _animator.PlayLoco(input.X > 0 ? "ClimbRight" : "ClimbLeft", ClimbSideSpeed * Mathf.Abs(input.X) / ClimbSideAnimSpeed, 0.15f);
        else
            _animator.PlayLoco(input.Y > 0 ? "ClimbUp" : "ClimbDown", ClimbSpeed * Mathf.Abs(input.Y) / ClimbAnimSpeed, 0.15f);
    }

    private void StartClimbJump(Vector2 input, Vector3 up, Vector3 right)
    {
        _jumpBuffer = 0f;
        if (input.Y < -0.5f)
        {
            // Kick away from the wall.
            var away = FlatNormal;
            LetGo();
            Velocity = away * 3.5f + Vector3.Up * 4f;
            return;
        }
        if (Stamina < ClimbJumpStamina) return;
        Drain(ClimbJumpStamina);
        _climbJumpDir = input.LengthSquared() > 0.04f ? (right * input.X + up * input.Y).Normalized() : up;
        SetState(State.ClimbJump);
        Say("climb_leap");
        _animator.Play("ClimbJump", 0.08f, 1f, true);
    }

    private void TickClimbJump(float dt)
    {
        float t = _stateTime;
        float k = Mathf.Max(0f, 1f - Mathf.Pow(t / ClimbJumpTime, 2f));
        bool wall = ProbeWall(out var normal, out float distance, out var support);
        if (wall)
            _wallNormal = _wallNormal.Slerp(normal, Mathf.Min(1f, dt * 8f)).Normalized();
        if (_rollPressed) { LetGo(requireNewInput: true); return; }
        bool atLip = wall && (support & WallSupport.Chest) == 0 && _climbJumpDir.Y > .3f;
        var leap = wall ? _climbJumpDir.Slide(_wallNormal).Normalized() : _climbJumpDir;
        if (atLip) leap = Vector3.Zero;
        StickToWall(leap * ClimbJumpSpeed * k, wall ? distance : ClimbDistance, dt);
        if (_climbJumpDir.Y > 0.3f && TryMantle(-FlatNormal)) return;
        if (!atLip && t < ClimbJumpTime)
            return;
        if (wall)
        {
            SetState(State.Climb);
            Say("climb_grab", 3f);
            _animator.Play("ClimbIdle", 0.2f);
        }
        else if (!TryMantle(-FlatNormal))
            LetGo();
    }

    /// <summary>Pull up onto the top when the face is clear above the hands and there is floor beyond the edge.
    /// lift: how much further up than usual, for whoever pushes off in the water.</summary>
    private bool TryMantle(Vector3 into, float minHeight = .2f, float lift = 0f)
    {
        var head = GlobalPosition + Vector3.Up * (1.65f + lift);
        if (Ray(head, head + into * (ClimbDistance + 0.35f)).Count > 0)
            return false;
        // Sample a landing for the whole capsule. A single downward ray can
        // hit a thin lip, a surface under a ceiling, or a step backed by a wall.
        foreach (var offset in MantleOffsets)
        {
            var travel = into * (MantleForward + offset);
            var probe = GlobalPosition + Vector3.Up * (1.85f + lift) + travel;
            var down = Ray(probe, probe - Vector3.Up * (1.68f + lift));
            if (down.Count == 0 || NotClimbable(down)) continue;
            // The ray only estimates the height. A steep triangle on a
            // rounded rim can lie under the centre of a stable footing.
            float height = ((Vector3)down["position"]).Y - GlobalPosition.Y;
            if (height < minHeight || height > 1.75f + lift) continue;

            var rise = Vector3.Up * (height + .12f);
            var high = GlobalTransform.Translated(rise);
            if (TestMove(GlobalTransform, rise) || TestMove(high, travel)) continue;
            var landing = new KinematicCollision3D();
            if (!TestMove(high.Translated(travel), Vector3.Down * .23f, landing) ||
                landing.GetNormal().Y < Mathf.Cos(FloorMaxAngle)) continue;
            _mantleFrom = GlobalPosition;
            _mantleHeight = rise.Y;
            _mantleSettle = Mathf.Max(0f, -landing.GetTravel().Y - .015f);
            _mantleTravel = travel;
            Velocity = Vector3.Zero;
            SetState(State.Mantle);
            Say("mantle");
            _animator.Play("ClimbTop", .1f, .8f / MantleTime, true);
            return true;
        }
        return false;
    }

    private Vector3 MantlePoseOffset()
    {
        // Keep the hands on the lip using the overlapping rise and reach
        // from mantle_path() in build_hero.py, scaled to this landing.
        float t = Mathf.Min(1f, _stateTime / MantleTime);
        var pose = _mantleFrom + Vector3.Up * ((_mantleHeight - _mantleSettle) * Mathf.SmoothStep(0, .62f, t))
                   + _mantleTravel * Mathf.SmoothStep(.4f, 1f, t);
        return pose - GlobalPosition;
    }

    private void TickMantle(float dt)
    {
        // Keep the capsule outside the lip until it clears the top. Sweep
        // through the actual path too, in case something moves into the way.
        float t = Mathf.Min(1f, _stateTime / MantleTime);
        var target = _mantleFrom + Vector3.Up * (_mantleHeight * Mathf.SmoothStep(0, .56f, t))
                     + _mantleTravel * Mathf.SmoothStep(.56f, .91f, t)
                     - Vector3.Up * (_mantleSettle * Mathf.SmoothStep(.91f, 1f, t));
        var hit = MoveAndCollide(target - GlobalPosition);
        if (hit != null && hit.GetRemainder().Length() > .002f)
        {
            LetGo();
            return;
        }
        if (t >= 1f) FinishClimb(dt, .065f);
    }

    private void FinishClimb(float dt, float snap)
    {
        // The floating controller doesn't retain floor contact. Re-establish
        // it before switching to locomotion to avoid an extra airborne frame.
        MotionMode = MotionModeEnum.Grounded;
        Velocity = Vector3.Down * (snap / dt);
        MoveAndSlide();
        Velocity = Vector3.Zero;
        if (!IsOnFloor()) { EnterAir(false); return; }
        // On a narrow shelf, continued upward input should catch the next
        // face before returning to camera-relative running along the edge.
        if (Current == State.Mantle && ClimbInput().Y > .3f && _moveDir.Dot(Facing) > .7f &&
            TryStartClimb(Facing, fromMantle: true)) return;
        SetState(State.Move);
    }

    private bool FloorBelow(float distance)
    {
        var from = GlobalPosition + Vector3.Up * 0.1f;
        var hit = Ray(from, from + Vector3.Down * (distance + 0.1f));
        return hit.Count > 0 && ((Vector3)hit["normal"]).Y > 0.7f;
    }

    private void LetGo(bool requireNewInput = false)
    {
        if (requireNewInput) _releasedInput = _moveDir;
        _rollBuffer = _jumpBuffer = _attackBuffer = _coyote = 0f;
        _regrabTimer = ClimbRegrabDelay;
        Velocity = FlatNormal * 1.5f;
        EnterAir(false);
    }

    private void Drain(float amount)
    {
        Stamina = Mathf.Max(0f, Stamina - amount);
        _regenDelay = StaminaRegenDelay;
        if (Stamina <= 0f)
            Exhausted = true;
    }

    // =======================================================================================
    // Gliding
    // =======================================================================================
    /// <summary>Called by Updraft areas: upward speed while gliding inside them (0 = none).</summary>
    public void SetUpdraft(float speed) => _updraft = speed;

    private void StartGlide()
    {
        _jumpBuffer = 0f;
        var v = Velocity;
        v.Y = Mathf.Max(v.Y, -1.5f);   // the canopy catches the air
        Velocity = v;
        _glideSpeed = Mathf.Max(new Vector2(v.X, v.Z).Length(), GlideSpeed * 0.6f);
        SetLock(null);
        SetState(State.Glide);
        _animator.Play("GlideOpen", 0.08f, 1f, true);
    }

    private void TickGlide(float dt)
    {
        if (_jumpBuffer > 0f || _rollPressed || Stamina <= 0f)
        {
            _jumpBuffer = 0f;
            EnterAir(false);
            return;
        }
        // Striking out of a glide drops the canopy and plunges.
        if (_attackBuffer > 0f && Weapon.Plunge != null)
        {
            EnterAir(false);
            StartJumpAttack();
            return;
        }
        Drain(GlideStaminaPerSecond * dt);
        float turn = 0f;
        if (_moveAmount > 0.1f)
        {
            float diff = Mathf.AngleDifference(_facingYaw, YawOf(_moveDir));
            if (Mathf.Abs(diff) > 2.5f)   // pulling back brakes instead of turning around
                _glideSpeed = Mathf.MoveToward(_glideSpeed, GlideSlowSpeed, dt * 4f);
            else
            {
                turn = Mathf.Clamp(diff, -GlideTurnRate * dt, GlideTurnRate * dt);
                _glideSpeed = Mathf.MoveToward(_glideSpeed, GlideSpeed, dt * 3f);
            }
        }
        else
        {
            _glideSpeed = Mathf.MoveToward(_glideSpeed, GlideSpeed * 0.85f, dt * 2f);
        }
        _facingYaw += turn;
        _rollTarget = Mathf.Clamp(turn / Mathf.Max(dt, 1e-4f) * 0.25f, -0.45f, 0.45f);

        var v = Velocity;
        var flat = new Vector3(v.X, 0, v.Z).MoveToward(Facing * _glideSpeed, 8f * dt);
        float vy = _updraft > 0f
            ? Mathf.MoveToward(v.Y, _updraft, 14f * dt)
            : Mathf.MoveToward(v.Y, -GlideSink, (v.Y > -GlideSink ? Gravity * 0.6f : 25f) * dt);
        Velocity = new Vector3(flat.X, vy, flat.Z);
        SlideWithWind();
        if (Unhang(dt)) return;

        if (_animator.Current == "GlideOpen" && _animator.IsDone)
            _animator.Play("Glide", 0.25f);
        if (IsOnFloor())
        {
            _peakFallSpeed = 0f;
            Landed(0.08f);
            return;
        }
        if (_moveAmount > 0.3f && IsOnWall())
            TryStartClimb(Facing);
    }

    // =======================================================================================
    // Crouch
    // =======================================================================================
    private void SetCapsule(float height)
    {
        _capsule.Height = height;
        _collider.Position = new Vector3(0, height * 0.5f, 0);
    }

    private bool CanStand() =>
        _capsule.Height >= StandHeight - 0.01f || !TestMove(GlobalTransform, Vector3.Up * (StandHeight - _capsule.Height));

    private void SetCrouched(bool crouched)
    {
        if (crouched == _crouched || (!crouched && !CanStand()))
            return;
        _crouched = crouched;
        SetCapsule(crouched ? CrouchHeight : StandHeight);
        _camera.SetCrouch(crouched);
    }

    /// <summary>Leave the crouch if there is headroom. Returns false when stuck under something.</summary>
    private bool StandUp()
    {
        SetCrouched(false);
        return !_crouched;
    }

    private void RestoreCapsuleAfterRoll()
    {
        if (!_crouched && CanStand())
        {
            SetCapsule(StandHeight);
            return;
        }
        // Rolled under something low (or was sneaking): come up crouched.
        _crouched = true;
        SetCapsule(CrouchHeight);
        _camera.SetCrouch(true);
    }

    // =======================================================================================
    // Lock-on
    // =======================================================================================
    private bool HasLock => _lock != null && IsInstanceValid(_lock);

    private Vector3 DirToLock()
    {
        var d = ((ILockable)_lock).LockPoint - GlobalPosition;
        d.Y = 0f;
        return d.LengthSquared() > 1e-4f ? d.Normalized() : Facing;
    }

    private void UpdateLock(float dt)
    {
        if (Input.IsActionJustPressed(GameInput.LockOn))
        {
            if (HasLock)
                SetLock(null);
            else if (FindLockTarget(null, 0) is { } target)
                SetLock(target);
            else
                _camera.Recenter(_facingYaw);
        }
        if (!HasLock)
        {
            if (_lock != null)
                SetLock(null);
            return;
        }
        var lockable = (ILockable)_lock;
        bool visible = CanSee(_lock, lockable.LockPoint);
        _lockHidden = visible ? 0f : _lockHidden + dt;
        bool tooFar = lockable.LockPoint.DistanceTo(GlobalPosition) > LockBreakRange;
        if (!lockable.CanLock || tooFar || _lockHidden > LockSightGrace)
        {
            SetLock(null);   // the next target is only picked on a button press
            return;
        }
        int flick = _camera.ConsumeFlick();
        if (flick != 0 && FindLockTarget(_lock, flick) is { } next)
            SetLock(next);
    }

    private void SetLock(Node3D target)
    {
        if (target != _lock) Sfx.Ui(target != null ? "lock_on" : "lock_off");
        _lock = target;
        _lockHidden = 0f;
        _camera.SetLock(target);
    }

    /// <summary>side 0: best target in front of the camera; -1 / +1: nearest to the left / right of the current one.</summary>
    private Node3D FindLockTarget(Node3D exclude, int side)
    {
        var eye = GlobalPosition + Vector3.Up * 1.4f;
        var reference = side != 0 && HasLock ? DirToLock() : -_camera.FlatBasis.Z;
        Node3D best = null;
        float bestScore = float.MaxValue;
        foreach (var node in GetTree().GetNodesInGroup(Core.Groups.Lockable))
        {
            if (node is not Node3D candidate || candidate == exclude || node is not ILockable lockable || !lockable.CanLock)
                continue;
            var to = lockable.LockPoint - eye;
            float dist = to.Length();
            if (dist > LockRange || dist < 0.3f)
                continue;
            var flat = new Vector3(to.X, 0, to.Z).Normalized();
            float angle = reference.AngleTo(flat);
            if (side == 0 && angle > Mathf.DegToRad(75f))
                continue;
            // cross.Y < 0 means the candidate lies clockwise (to the right) of the reference.
            float cross = reference.Cross(flat).Y;
            if (side > 0 ? cross >= 0f : side < 0 && cross <= 0f)
                continue;
            if (!CanSee(candidate, lockable.LockPoint))
                continue;
            float score = side == 0 ? angle * 3f + dist * 0.12f : angle;
            if (score < bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }
        return best;
    }

    private bool CanSee(Node3D target, Vector3 point)
    {
        var ray = PhysicsRayQueryParameters3D.Create(GlobalPosition + Vector3.Up * 1.4f, point, Layers.World, new() { GetRid() });
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(ray);
        if (hit.Count == 0)
            return true;
        // Props like the dummies are on the World layer themselves.
        for (var n = hit["collider"].AsGodotObject() as Node; n != null; n = n.GetParent())
            if (n == target)
                return true;
        return false;
    }

    // =======================================================================================
    // Hits
    // =======================================================================================
    public void ReceiveHit(in HitInfo hit)
    {
        if (_invulnerable > 0f || Current is State.Viewer or State.Dead)
            return;
        var toSource = hit.Origin - GlobalPosition;
        toSource.Y = 0f;
        toSource = toSource.LengthSquared() > 1e-4f ? toSource.Normalized() : Facing;

        if (Guards(hit.Origin))
        {
            _blockImpactTimer = 0.38f;
            _animator.Play("BlockImpact", 0.04f, 1f, true);
            Say("block", hit.Heavy ? 0f : -2.5f, hit.Heavy ? .94f : 1f);
            Velocity = -toSource * hit.Knockback * 0.5f;
            _camera.Shake(0.07f);
            Fx.Sparks(GetParent(), GlobalPosition + Vector3.Up * 1.17f + Facing * .56f, true);
            _animator.HitStop(0.05f);
            return;
        }

        Hearts = Mathf.Max(0, Hearts - hit.Damage);
        Say("hurt", hit.Heavy ? 1.5f : 0f);
        _invulnerable = 1.0f;
        _turnFrom = _facingYaw;
        _turnTo = YawOf(toSource);
        if (Hearts == 0)
        {
            StartDeath(-toSource * hit.Knockback * 0.5f);
            return;
        }
        SetState(State.Hit);
        _animator.Play("Hit", 0.05f, 1f, true);
        Velocity = -toSource * hit.Knockback + Vector3.Up * 2.5f;
        _camera.Shake(0.16f);
        _animator.HitStop(0.08f);
    }

    /// <summary>True when the raised shield covers an attack coming from this point.</summary>
    public bool Guards(Vector3 origin)
    {
        var to = origin - GlobalPosition;
        to.Y = 0f;
        return Current == State.Block && !TorchOut && (to.LengthSquared() < 1e-4f || Facing.Dot(to.Normalized()) > 0.25f);
    }

    /// <summary>Invulnerable right now (mid-roll or just hit).</summary>
    public bool Evading => _invulnerable > 0f;

    public void Heal(int hearts) => Hearts = Current == State.Dead ? Hearts : Mathf.Min(MaxHearts, Hearts + hearts);

    /// <summary>Throw the hero, for example off a beast's back.</summary>
    public void Launch(Vector3 velocity)
    {
        if (Current is State.Dead or State.Viewer)
            return;
        EnterAir(false);
        Velocity = velocity;
    }

    /// <summary>Moving air for this physics tick, in m/s. Zones call it every tick they apply.</summary>
    public void AddWind(Vector3 velocity) => _wind += velocity;

    /// <summary>0..1 fade to black at the end of the death sequence (drawn by the HUD).</summary>
    public float DeathFade => Current == State.Dead ? Mathf.Clamp((_stateTime - (DeathTime - 0.9f)) / 0.8f, 0f, 1f) : WaterFade;

    private void StartDeath(Vector3 push)
    {
        SetLock(null);
        SetState(State.Dead);
        _deathTimer = DeathTime;   // respawn even if something else moves the hero meanwhile
        _animator.Play("Death", 0.08f, 1f, true);
        Velocity = push + Vector3.Up * 2f;
        _camera.Shake(0.2f);
        _animator.HitStop(0.1f);
    }

    private void TickDead(float dt)
    {
        _facingYaw = Mathf.LerpAngle(_turnFrom, _turnTo, Mathf.SmoothStep(0, .22f, _stateTime));
        Accelerate(Vector3.Zero, 6f, dt);
        // In the water the body comes up and drifts.
        if (Under > .3f) Velocity = Velocity with { Y = Mathf.MoveToward(Velocity.Y, Mathf.Min(1.5f, (Under - .3f) * 2f), 24f * dt) };
        else ApplyGravity(dt);
        MoveBody(dt, false);
    }

    /// <summary>Lets enemies shake the camera for nearby impacts.</summary>
    public void Rumble(float amount) => _camera.Shake(amount);

    private static bool ShowTrail(AttackDef a, float t) =>
        a != null && t >= a.HitStart - 0.04f && t <= a.HitEnd + 0.04f;

    private void SwingWindow(AttackDef a, float t)
    {
        bool active = t >= a.HitStart && t <= a.HitEnd;
        _trail.Emitting = ShowTrail(a, _animator.Position);
        SwingSound(a, t);
        if (active)
            HitQuery(a);
    }

    private void HitQuery(AttackDef a)
    {
        var center = GlobalPosition + Vector3.Up * a.Height + Facing * a.Reach;
        if (a.Length > 0f)
        {
            _thrustShape.Radius = a.Radius;
            _thrustShape.Height = a.Length;
            center = GlobalPosition + Vector3.Up * a.Height + Facing * (a.Length * .5f + .2f);
            _query.Shape = _thrustShape;
            _query.Transform = new Transform3D(new Basis(Facing.Cross(Vector3.Up), Facing, Vector3.Up), center);
        }
        else
        {
            _queryShape.Radius = a.Radius;
            _query.Shape = _queryShape;
            _query.Transform = new Transform3D(Basis.Identity, center);
        }
        var results = GetWorld3D().DirectSpaceState.IntersectShape(_query, 16);
        foreach (var result in results)
        {
            var target = Hittables.Find(result["collider"].AsGodotObject());
            if (target is not Node3D node || _hitTargets.Contains(target))
                continue;
            var dir = node.GlobalPosition - GlobalPosition;
            dir.Y = 0f;
            if (a.ArcDegrees < 359f && dir.LengthSquared() > 0.04f &&
                Mathf.RadToDeg(Facing.AngleTo(dir.Normalized())) > a.ArcDegrees * 0.5f)
            {
                continue;
            }
            // A spin sweeps past each opponent in turn. Don't hit someone
            // behind the player while the sword is still in front.
            if (Current == State.Spin && _animator.BladeTip != null && dir.LengthSquared() > .04f)
            {
                var blade = _animator.BladeTip.GlobalPosition - GlobalPosition;
                blade.Y = 0;
                if (blade.Normalized().Dot(dir.Normalized()) < .65f) continue;
            }
            _hitTargets.Add(target);
            var info = new HitInfo
            {
                Source = this,
                Origin = GlobalPosition,
                Direction = dir.LengthSquared() > 1e-4f ? dir.Normalized() : Facing,
                Damage = a.Damage,
                Knockback = a.Knockback,
                Heavy = a.Damage > 1,
                Weapon = Weapon.Id,
                Falling = Current == State.JumpAttack,
            };
            if (target.TakeHit(info))
            {
                HitsLanded++;
                StruckSound(node, a.Damage);
                Fx.Sparks(GetParent(), node.GlobalPosition + Vector3.Up * .96f - info.Direction * .28f, info.Heavy);
                _animator.HitStop(a.Damage > 2 ? 0.12f : a.Damage > 1 ? 0.09f : 0.055f);
                _camera.Shake(a.Damage > 2 ? 0.18f : a.Damage > 1 ? 0.13f : 0.07f);
            }
        }
    }

    /// <summary>Nearest hittable roughly in front of the hero, used to aim attacks without lock-on.</summary>
    private Vector3? SoftTarget()
    {
        Vector3? best = null;
        float bestScore = float.MaxValue;
        foreach (var node in GetTree().GetNodesInGroup(Core.Groups.Hittable))
        {
            if (node is not Node3D t)
                continue;
            var d = t.GlobalPosition - GlobalPosition;
            d.Y = 0f;
            float dist = d.Length();
            if (dist < 0.05f || dist > 3.2f)
                continue;
            float angle = Facing.AngleTo(d / dist);
            if (angle > 1.4f)
                continue;
            float score = dist + angle * 1.5f;
            if (score < bestScore)
            {
                bestScore = score;
                best = d / dist;
            }
        }
        return best;
    }

    // =======================================================================================
    // Debug: animation viewer & respawn
    // =======================================================================================
    private void ToggleViewer()
    {
        if (Current == State.Viewer)
        {
            SetState(State.Move);
            ShowWeapon();
            return;
        }
        SetLock(null);
        SetState(State.Viewer);
        Velocity = Vector3.Zero;
        if (_viewerIndex < 0)
            _viewerIndex = System.Array.IndexOf(_animator.Clips, "Idle");
        PlayPreview();
    }

    private void PlayPreview()
    {
        _animator.EndUpper();
        _animator.SetWeapon(Arsenal.All[(int)Arsenal.WeaponFor(ViewerClip)], !ViewerClip.StartsWith("Free"), false);
        _animator.SetGearStowed(ViewerClip.StartsWith("Climb") || ViewerClip.StartsWith("Glide"));
        if (ViewerClip.StartsWith("Glide")) _animator.OpenGlider();
        else _animator.CloseGlider();
        _animator.Play(ViewerClip, 0.1f, 1f, true);
    }

    private void TickViewer(float dt)
    {
        var preview = Arsenal.FindAttack(ViewerClip);
        _trail.Emitting = ShowTrail(preview, _animator.Position);
        Velocity = new Vector3(0, Velocity.Y, 0);
        ApplyGravity(dt);
        MoveBody(dt, false);
        int step = (Input.IsActionJustPressed(GameInput.NextAnim) ? 1 : 0) - (Input.IsActionJustPressed(GameInput.PrevAnim) ? 1 : 0);
        if (step != 0 && _animator.Clips.Length > 0)
        {
            _viewerIndex = (_viewerIndex + step + _animator.Clips.Length) % _animator.Clips.Length;
            PlayPreview();
            _viewerPause = 0f;
        }
        else if (_animator.IsDone)
        {
            _viewerPause += dt;
            if (_viewerPause > 0.5f)
            {
                _viewerPause = 0f;
                PlayPreview();
            }
        }
    }

    /// <summary>Raised after every full respawn, so rooms can reset their fights.</summary>
    public event System.Action Respawned;

    /// <summary>Where the hero returns after a fall or a defeat.</summary>
    public void SetCheckpoint(Vector3 position, float yaw)
    {
        if (_settling > 0) return;
        _spawnPosition = position;
        _spawnYaw = yaw;
        if (World.Island.Land.Current is not { } land) return;
        GameState.Resume = (position, yaw);
        GameState.Place = World.Island.Island.NameOf(land.RegionAt(position.X, position.Z));
        Journal.Soon();
    }

    /// <summary>Climb out of a pit at the last checkpoint, at the price of some hearts.</summary>
    public void FallBack(int damage)
    {
        if (Current is State.Dead or State.Viewer)
            return;
        Teleport(_spawnPosition, _spawnYaw);
        Hearts = Mathf.Max(0, Hearts - damage);
        Say("hurt");
        _invulnerable = 1.5f;
        if (Hearts == 0)
        {
            StartDeath(Vector3.Zero);
            return;
        }
        SetState(State.Land);
        _landLock = 0.32f;
        _animator.Play("Land", 0f, 1f, true);
    }

    public void Respawn()
    {
        Teleport(_spawnPosition, _spawnYaw);
        _deathTimer = 0f;
        Hearts = MaxHearts;
        Stamina = MaxStamina;
        Exhausted = false;
        TakeArrows(MaxArrows);
        _animator.Play("Idle", 0f, 1f, true);
        Respawned?.Invoke();
    }

    /// <summary>Move instantly (yaw in radians, 0 = facing -Z) and reset camera + state.</summary>
    public void Teleport(Vector3 position, float yaw)
    {
        GlobalPosition = position;
        Velocity = Vector3.Zero;
        _facingYaw = yaw;
        _camera.SetYaw(yaw);
        _camera.Snap();
        _contactWeight = _regrabTimer = _visualPitch = _visualRoll = _visualYOffset = 0f;
        _releasedInput = _climbOffset = _climbOffsetTarget = Vector3.Zero;
        _animator.SetClimbContact(0, _wallNormal, Vector3.Right);
        SetLock(null);
        CutHandling();
        ReclaimWeapon();
        _crouched = false;
        SetCapsule(StandHeight);
        _camera.SetCrouch(false);
        SetState(State.Move);
        ResetPhysicsInterpolation();
    }

    // =======================================================================================
    // Movement helpers
    // =======================================================================================
    private void Accelerate(Vector3 target, float accel, float dt)
    {
        var v = Velocity;
        var h = new Vector3(v.X, 0, v.Z).MoveToward(new Vector3(target.X, 0, target.Z), accel * dt);
        Velocity = new Vector3(h.X, v.Y, h.Z);
    }

    private void AirControl(float dt, float strength)
    {
        float max = Mathf.Max(_airMaxSpeed, RunSpeed);
        var target = _moveDir * max * _moveAmount;
        if (_moveAmount < 0.05f)
            Accelerate(Vector3.Zero, AirAcceleration * 0.25f * strength, dt);
        else
            Accelerate(target, AirAcceleration * strength, dt);
    }

    private void ApplyGravity(float dt, float multiplier = 1f)
    {
        if (IsOnFloor() && Velocity.Y <= 0f)
            return;
        var v = Velocity;
        float g = Gravity * multiplier * (v.Y < 0f ? FallGravityMultiplier : 1f);
        v.Y = Mathf.Max(v.Y - g * dt, -MaxFallSpeed);
        Velocity = v;
    }

    private Elbowroom _elbows;

    /// <summary>Stands on his own feet, where a body needs its room. On a wall, in the water or out of a plunge he may touch others.</summary>
    public bool TakesRoom => Current is State.Move or State.Land or State.Roll or State.Attack or State.Charge or State.Spin or State.Block or State.Hit or State.Aim or State.Carry or State.Air || Current == State.JumpAttack && IsOnFloor();

    /// <summary>A step towards an enemy ends where its body begins. See Elbowroom.</summary>
    private void KeepOff(float dt)
    {
        if (!TakesRoom) return;
        foreach (var (out_, gap) in _elbows.Crowd)
        {
            float into = -Velocity.Dot(out_), most = Mathf.Max(0f, gap) / dt;
            if (into > most) Velocity += out_ * (into - most);
        }
    }

    private void MoveBody(float dt, bool allowStep)
    {
        KeepOff(dt);
        if (allowStep)
            TryStepUp(dt);
        SlideWithWind();
    }

    /// <summary>Wind carries the body like a conveyor: it moves the hero without becoming momentum.</summary>
    private void SlideWithWind()
    {
        var wind = _wind;
        _wind = Vector3.Zero;
        if (wind.IsZeroApprox())
        {
            MoveAndSlide();
            return;
        }
        var pushed = Velocity += wind;
        MoveAndSlide();
        // An obstacle may have absorbed part of the push. Only take back what is left of it.
        var along = wind.Normalized();
        float absorbed = Mathf.Clamp((pushed - Velocity).Dot(along), 0f, wind.Length());
        Velocity -= along * (wind.Length() - absorbed);
    }

    /// <summary>Climb small ledges (stairs) instead of being blocked by them.</summary>
    private void TryStepUp(float dt)
    {
        if (!IsOnFloor())
            return;
        var horizontal = new Vector3(Velocity.X, 0, Velocity.Z);
        if (horizontal.LengthSquared() < 0.04f)
            return;
        var from = GlobalTransform;
        var motion = horizontal * dt;
        var hit = new KinematicCollision3D();
        if (!TestMove(from, motion, hit))
            return;
        if (hit.GetNormal().Y > 0.7f)
        {
            // On a slope the ground itself is met first. The edge of a step may come right behind it.
            from = from.Translated(hit.GetTravel());
            var rest = hit.GetRemainder().Slide(hit.GetNormal());
            if (rest.LengthSquared() < 1e-8f || !TestMove(from, rest, hit) || hit.GetNormal().Y > 0.7f)
                return;
        }
        // Nobody walks up an enemy as if it were a stair.
        if (hit.GetCollider() is CollisionObject3D other && (other.CollisionLayer & Layers.Enemy) != 0)
            return;
        var up = Vector3.Up * StepHeight;
        if (TestMove(from, up))
            return;
        var raised = from.Translated(up);
        // Probe about a capsule radius ahead so the rounded bottom lands flat on the step top
        // instead of grazing its edge. Only the vertical rise is applied, so this never teleports forward.
        var forward = motion.Normalized() * Mathf.Max(motion.Length(), 0.32f);
        if (TestMove(raised, forward))
            return;
        var ahead = raised.Translated(forward);
        if (!TestMove(ahead, -up, hit) || hit.GetNormal().Y < 0.7f)
            return;
        float rise = (ahead.Origin + hit.GetTravel()).Y - from.Origin.Y;
        if (rise < 0.02f || rise > StepHeight)
            return;
        GlobalPosition += Vector3.Up * (rise + 0.01f);
        _visualYOffset -= rise;
    }

    private void TurnToward(Vector3 dir, float dt, float sharpness)
    {
        if (dir.LengthSquared() < 1e-4f)
            return;
        _facingYaw = Mathf.LerpAngle(_facingYaw, YawOf(dir), 1f - Mathf.Exp(-sharpness * dt));
    }

    private static float YawOf(Vector3 dir) => Mathf.Atan2(-dir.X, -dir.Z);

    private void UpdateStamina(float dt, bool draining)
    {
        if (draining)
        {
            Stamina -= SprintStaminaPerSecond * dt;
            _regenDelay = StaminaRegenDelay;
            if (Stamina <= 0f)
            {
                Stamina = 0f;
                Exhausted = true;
            }
            return;
        }
        if (_regenDelay > 0f)
        {
            _regenDelay -= dt;
            return;
        }
        Stamina = Mathf.Min(MaxStamina, Stamina + StaminaRegenPerSecond * (Exhausted ? 0.6f : 1f) * dt);
        if (Exhausted && Stamina >= MaxStamina)
            Exhausted = false;
    }
}
