using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.World;

namespace HeroQuest.Player;

/// <summary>
/// Wading, swimming, and what happens when the strength runs out. Whoever swims keeps the shoulders at the surface:
/// there is no diving, and both hands are busy. Holding still costs nothing, and nothing comes back either.
/// </summary>
public partial class PlayerController
{
    [ExportGroup("Swimming")]
    [Export] public float SwimSpeed = 2.1f;
    [Export] public float SwimFastSpeed = 3.9f;
    [Export] public float SwimStaminaPerSecond = 3f;
    [Export] public float SwimFastStaminaPerSecond = 11f;
    [Export] public float HopStamina = 6f;
    [Export] public float HopVelocity = 5.2f;
    /// <summary>Seconds of swimming that are left after the last bit of stamina.</summary>
    [Export] public float LastBreath = 2f;

    /// <summary>The surface stands this far above the root while swimming (build_hero.py SURFACE).</summary>
    public const float FloatDepth = 1.25f;
    /// <summary>Feet deeper than this lose the ground. In water shallower than StandDepth they find it again.</summary>
    public const float SwimDepth = 1.32f, StandDepth = 1.14f;
    /// <summary>Ledges up to this high above the water can be reached from it.</summary>
    private const float HaulOut = .75f;
    private const float WetFeet = .06f;
    private const float DrownTime = 2.5f, WashTime = 66f / 30f;

    /// <summary>Water above the feet, or a large negative number.</summary>
    public float Under { get; private set; } = Water.None;
    public bool InWater => Current is State.Swim or State.Drown;
    /// <summary>The feet are in the moss of a bog.</summary>
    public bool InMire => _water.Mire && Under > 0f;
    /// <summary>How often the hero has lost the ground under the feet, and how often the strength was not enough.</summary>
    public int Swims { get; private set; }
    public int Drowned { get; private set; }

    private Wet _water;
    private float _line, _splashWait, _drySince, _gasp, _strokeAt;
    private bool _wasWet;
    private WaterFx _spray;
    private Vector3 _lastDry;
    private readonly Queue<(Vector3 At, float Yaw)> _dry = new();

    private void InitSwim() => AddChild(_spray = new WaterFx { Name = "WaterFx", Hero = this });

    /// <summary>Water at the hips slows the steps down.</summary>
    private float WadePace => (1f - .52f * Mathf.Clamp((Under - .35f) / .85f, 0f, 1f)) * (Snared > 0f ? .42f : 1f);

    /// <summary>Seconds for which a web still holds the feet. A roll tears it.</summary>
    public float Snared { get; private set; }

    public void Snare(float seconds)
    {
        if (Current is State.Dead or State.Viewer) return;
        Snared = Mathf.Max(Snared, seconds);
        Remark("My feet!");
    }

    // ---- every tick ---------------------------------------------------------------------------------
    private void TickWater(float dt)
    {
        var feet = GlobalPosition;
        bool water = Water.At(feet, out _water);
        Under = water ? _water.Level - feet.Y : Water.None;
        _splashWait -= dt;
        bool wet = Under > WetFeet && Current is not (State.Viewer or State.Find);
        if (wet && !_wasWet && !InWater && !IsOnFloor()) Wade(_water, -2f, 1f, -Velocity.Y);
        if (!wet && _wasWet) _spray.Drip(2.6f);
        _wasWet = wet;
        if (Under > .8f) DouseTorch();
        // Running water pushes, the more of the body it gets hold of.
        if (Under > .3f && !_water.Flow.IsZeroApprox() && Current is not (State.Climb or State.ClimbJump or State.Mantle or State.Viewer))
            AddWind(_water.Flow * Mathf.Clamp((Under - .3f) / .8f, 0f, 1f));
        RememberShore(dt, feet);

        bool sinks = Under > SwimDepth && Current switch
        {
            State.Move or State.Land or State.Roll or State.Attack or State.Charge or State.Spin or State.JumpAttack or State.Block or State.Aim or State.Glide => true,
            State.Air => Velocity.Y <= 0f || Under > FloatDepth + .6f,
            State.Hit => _stateTime > .3f,
            State.Climb => Under > SwimDepth + .12f && (ClimbInput().Y < -.3f || Under > 1.8f),
            _ => false,
        };
        if (sinks) StartSwim();
    }

    /// <summary>Foot contacts drive both sound and spray. Allow a fall to splash before the feet find the bottom.</summary>
    private void Wade(Wet water, float db, float pitch, float fallSpeed = 0f)
    {
        if (_splashWait > 0f) return;
        bool dive = fallSpeed > 5f;
        _splashWait = dive ? .4f : .12f;
        var at = GlobalPosition with { Y = water.Level };
        if (dive) Sfx.Play(fallSpeed > 13f && water.Depth > SwimDepth ? "plunge_water" : "splash", at);
        else Sfx.Play(water.Mire ? "step_moss" : "step_water", at, db, pitch);
        if (!water.Mire || dive) _spray.Splash(at, dive ? Mathf.Clamp(fallSpeed / 7f, 1.2f, 2.6f) : .5f);
    }

    /// <summary>The last firm, dry ground. Whoever drowns wakes there.</summary>
    private void RememberShore(float dt, Vector3 feet)
    {
        if ((_drySince -= dt) > 0f || Current != State.Move || !IsOnFloor() || Under > -.05f || GetPlatformVelocity().LengthSquared() > .001f) return;
        _drySince = .25f;
        // After waking somewhere else, the steps before that no longer count.
        if (_dry.Count > 0 && _lastDry.DistanceTo(feet) > 12f) _dry.Clear();
        _lastDry = feet;
        // Not the very last step: that one may be on the edge the hero has just left.
        _dry.Enqueue((feet, _facingYaw));
        while (_dry.Count > 4) _dry.Dequeue();
    }

    // ---- swimming -----------------------------------------------------------------------------------
    private void StartSwim()
    {
        if (_crouched)
        {
            _crouched = false;
            _camera.SetCrouch(false);
        }
        SetLock(null);
        Sprinting = false;
        Swims++;
        _line = _water.Level;
        _gasp = 0f;
        _strokeAt = -1f;
        _jumpBuffer = _attackBuffer = _rollBuffer = _coyote = 0f;
        // The water takes most of a fall. What is left carries the head under for a moment.
        var v = Velocity;
        SetState(State.Swim);
        FloatCapsule();
        Velocity = new Vector3(v.X * .7f, Mathf.Max(v.Y, -6.5f), v.Z * .7f);
        _animator.Play("SwimIdle", .22f);
    }

    /// <summary>Only the upper half of the body: over a beach it glides on until there is ground to stand on.</summary>
    private void FloatCapsule()
    {
        _capsule.Height = 1.1f;
        _collider.Position = new Vector3(0, .9f, 0);
    }

    private void TickSwim(float dt)
    {
        if (Under < .4f) { EnterAir(false); return; }   // the water has gone
        if (_stateTime > .12f && FindGround()) return;
        if (_jumpBuffer > 0f && _stateTime > .2f && Under < FloatDepth + .25f && Stamina > 0f) { Hop(); return; }
        if (_moveAmount > .3f && _stateTime > .2f && (TryStartClimb(_moveDir) || TryHaulOut())) return;

        bool moving = _moveAmount > .1f;
        bool fast = moving && _moveAmount > .5f && !Exhausted && Input.IsActionPressed(GameInput.Sprint);
        float speed = !moving ? 0f : fast ? SwimFastSpeed : SwimSpeed * Mathf.Lerp(.55f, 1f, Mathf.Clamp(_moveAmount * 1.4f - .4f, 0f, 1f));
        if (Exhausted) speed *= .7f;
        Accelerate(_moveDir * speed, moving ? 5.5f : 2.6f, dt);
        TurnToward(_moveDir, dt, fast ? 4.5f : 5.5f);

        // Up to the surface like a cork, and with it when a river goes down.
        _line = Mathf.Lerp(_line, _water.Level, 1f - Mathf.Exp(-9f * dt));
        float lift = (_line - FloatDepth - GlobalPosition.Y) * 16f - Velocity.Y * 6.4f;
        Velocity = Velocity with { Y = Mathf.Clamp(Velocity.Y + lift * dt, -8f, 4f) };

        if (moving) Drain((fast ? SwimFastStaminaPerSecond : SwimStaminaPerSecond) * dt);
        _gasp = Stamina <= 0f && moving ? _gasp + dt : Mathf.Max(0f, _gasp - dt * .5f);
        SlideWithWind();
        if (_gasp > LastBreath && Tireless <= 0f) { StartDrowning(); return; }

        float hs = HorizontalSpeed;
        if (hs > SwimSpeed * 1.25f && fast) _animator.PlayLoco("SwimFast", Mathf.Clamp(hs / SwimFastSpeed, .75f, 1.2f), .24f);
        else if (hs > .55f && moving) _animator.PlayLoco("Swim", Mathf.Clamp(hs / SwimSpeed, .6f, 1.25f), .28f);
        else _animator.PlayLoco("SwimIdle", 1f, .34f);
        Strokes();
    }

    /// <summary>What an arm sounds and looks like that pulls through the water: twice in a crawl, once in a breaststroke.</summary>
    private void Strokes()
    {
        float at = _animator.Position * 30f;
        bool crawl = _animator.Current == "SwimFast";
        foreach (float pull in crawl ? new[] { 1f, 14f } : _animator.Current == "Swim" ? new[] { 12f } : new[] { 5f, 35f })
        {
            bool now = _strokeAt >= 0f && (_strokeAt < pull && at >= pull || at < _strokeAt && (pull <= at || pull > _strokeAt));
            if (!now) continue;
            var side = Facing.Cross(Vector3.Up) * (pull < 10f ? -.22f : .22f);
            if (crawl)
            {
                Say("swim_kick", -1f);
                _spray.Splash(Surface(Facing * .75f + side), .42f);
            }
            else Say("swim_stroke", _animator.Current == "Swim" ? 0f : -8f);
        }
        _strokeAt = at;
    }

    private Vector3 Surface(Vector3 off = default) => (GlobalPosition + off) with { Y = _water.Level };

    /// <summary>Feet down, as soon as the head stays above the water.</summary>
    private bool FindGround()
    {
        var from = GlobalPosition with { Y = _water.Level - .3f };
        var hit = Ray(from, from + Vector3.Down * (StandDepth - .3f));
        if (hit.Count == 0 || ((Vector3)hit["normal"]).Y < .72f) return false;
        float ground = ((Vector3)hit["position"]).Y, rise = ground + .02f - GlobalPosition.Y;
        // Higher places are for the arms, and nobody stands while sinking after a jump.
        if (ground > _water.Level - .7f || Velocity.Y < -2.5f) return false;
        SetCapsule(StandHeight);
        if (TestMove(GlobalTransform.Translated(Vector3.Up * (rise + .04f)), Vector3.Up * .01f))
        {
            FloatCapsule();
            return false;
        }
        GlobalPosition += Vector3.Up * rise;
        _visualYOffset -= rise;
        Velocity = Velocity with { Y = 0f };
        SetState(State.Move);
        _coyote = CoyoteTime;
        _drySince = .5f;
        return true;
    }

    /// <summary>Pull up onto a pier, a boat or a low bank: anything flat ahead that is higher than the legs can step.</summary>
    private bool TryHaulOut()
    {
        SetCapsule(StandHeight);
        if (TryMantle(_moveDir, .5f) || TryMantle(_moveDir, .5f, HaulOut))
        {
            _facingYaw = YawOf(_moveDir);
            _wallNormal = -_moveDir;
            Sfx.Play("water_out", Surface());
            _spray.Splash(Surface(), .8f);
            return true;
        }
        FloatCapsule();
        return false;
    }

    /// <summary>A leap out of the water, to catch hold of something higher.</summary>
    private void Hop()
    {
        Drain(HopStamina);
        Sfx.Play("water_out", Surface());
        _spray.Splash(Surface(), 1f);
        Velocity = new Vector3(Velocity.X, HopVelocity, Velocity.Z) + _moveDir * .8f;
        EnterAir(true);
        _jumpBuffer = _coyote = 0f;
    }

    // ---- going under ----------------------------------------------------------------------------------
    /// <summary>The bog lets go: no swimming, straight down, and back to the last dry place.</summary>
    public void Engulf()
    {
        if (Current is State.Dead or State.Viewer or State.Drown or State.Wash or State.Find) return;
        SetLock(null);
        Sprinting = false;
        StartDrowning();
        Sfx.Play("bog_swallow", GlobalPosition with { Y = _water.Level });
    }

    private void StartDrowning()
    {
        SetState(State.Drown);
        FloatCapsule();
        Velocity = Vector3.Zero;
        _animator.Play("Drown", .2f, 1f, true);
        Say("drown");
    }

    private void TickDrown(float dt)
    {
        float t = _stateTime;
        // Two more times to the surface, then down.
        float dip = t < 1f ? .12f * Mathf.Sin(t * 9f) + .16f * t : .16f + (t - 1f) * .8f;
        float want = (_water.Level - FloatDepth - dip - GlobalPosition.Y) * 6f;
        Accelerate(Vector3.Zero, 3f, dt);
        Velocity = Velocity with { Y = Mathf.Clamp(want, -1.4f, 1.4f) };
        SlideWithWind();
        if (t >= DrownTime) WashAshore();
    }

    /// <summary>Black for a moment, then sand between the teeth. It costs a heart, but never the last one.</summary>
    private void WashAshore()
    {
        Drowned++;
        // Something smooth and strong pushes from below.
        bool carried = Wild.Wildlife.Rescues(this);
        var (spot, yaw) = _dry.Count > 0 ? _dry.Peek() : (_spawnPosition, _spawnYaw + Mathf.Pi);
        Teleport(spot + Vector3.Up * .05f, yaw + Mathf.Pi);
        if (carried) Remark("Something smooth has carried me here.");
        else Hearts = Mathf.Max(1, Hearts - 1);
        Stamina = MaxStamina * .35f;
        Exhausted = false;
        _invulnerable = WashTime + 1f;
        _wasWet = false;
        SetState(State.Wash);
        _animator.Play("WashUp", 0f, 1f, true);
        Sfx.Play("water_out", GlobalPosition);
        _spray.Drip(6f);
    }

    private void TickWash(float dt)
    {
        Accelerate(Vector3.Zero, GroundDeceleration, dt);
        ApplyGravity(dt);
        MoveBody(dt, false);
        if (_stateTime >= WashTime || _stateTime > 1.65f && _moveAmount > .4f) SetState(State.Move);
    }

    /// <summary>The picture goes black while the hero goes under, and comes back on the shore.</summary>
    private float WaterFade => Current == State.Drown ? Mathf.SmoothStep(DrownTime - .9f, DrownTime - .1f, _stateTime) : 0f;
}
