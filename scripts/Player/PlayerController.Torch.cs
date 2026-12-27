using System;
using Godot;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.World;

namespace HeroQuest.Player;

/// <summary>
/// The torch, resting at a fire, and using things. The torch takes the place of the shield: whoever carries
/// it cannot block. Holding the guard stretches it out instead. That sets things on fire and keeps the
/// monsters of the night away.
/// </summary>
public partial class PlayerController
{
    /// <summary>The torch is in the left hand (or on the back while both hands climb).</summary>
    public bool TorchOut { get; private set; }
    public bool TorchLit => TorchOut && _torch.Lit;
    /// <summary>Holding the burning torch towards something.</summary>
    public bool Brandishing => TorchLit && Current == State.Block;
    public Vector3 TorchFlame => _torch.Flame;
    /// <summary>What the use key does here and now, or null.</summary>
    public IUsable Offered { get; private set; }
    public string OfferedPrompt => Offered?.Prompt ?? "";
    /// <summary>For the tests: the thing itself.</summary>
    public Node OfferedNode => Offered as Node;
    /// <summary>A short remark of the hero's own, for the HUD, and how long it still shows.</summary>
    public string Remarked { get; private set; } = "";
    public float RemarkTime { get; private set; }

    private TorchModel _torch;
    private float _torchWait, _torchHeld = -1f;
    private bool _torchNext;
    private Node3D _restFire;
    private float _restHour;

    private void InitTorch() => _torch = _animator.Torch;

    /// <summary>The hero says something. It is translated here. keep: it helps later as well, and goes into the log.</summary>
    public void Remark(string text, bool keep = false)
    {
        (Remarked, RemarkTime) = (Lang.T(text), 6.4f);
        if (keep) World.Island.Atlas.Note(this, text);
    }

    // ---- torch ----------------------------------------------------------------------------------
    private void TickTorch(float dt)
    {
        RemarkTime = Mathf.Max(0f, RemarkTime - dt);
        _torch.Forward = Facing;
        _torch.Reach = Mathf.MoveToward(_torch.Reach, Current == State.Block && TorchOut ? 1f : 0f, dt * 5f);
        if (Current is State.Dead or State.Viewer or State.Rest or State.Find) return;
        // A tap for the torch. Held down, it is the weapon that comes or goes: the gamepad has no button left for that.
        if (Input.IsActionJustPressed(GameInput.Torch)) _torchHeld = 0f;
        else if (Input.IsActionPressed(GameInput.Torch) && _torchHeld >= 0f && (_torchHeld += dt) > .42f)
        {
            _torchHeld = -1f;
            if (HandsFree && _thrown == null) { if (_drawn) BeginSheathe(); else BeginDraw(); }
        }
        if (Input.IsActionJustReleased(GameInput.Torch) && _torchHeld >= 0f)
        {
            _torchHeld = -1f;
            ToggleTorch();
        }
        // A weapon for two hands has to go on the back first.
        if (_torchNext && !_drawn && _handling == Handling.None) TakeTorch();
        if (_torchWait > 0f && (_torchWait -= dt) <= 0f && TorchOut) _torch.Light(true);
        if (!Brandishing) return;
        foreach (var node in GetTree().GetNodesInGroup(IBurns.Group))
            if (node is IBurns { CanBurn: true } thing && thing.Tinder.DistanceTo(_torch.Flame) < thing.Touch)
            {
                thing.Ignite();
                Rumble(.05f);
            }
    }

    private void ToggleTorch()
    {
        if (TorchOut && !_torch.Lit && _torchWait <= 0f)
        {
            _torchWait = .35f;
            return;
        }
        if (TorchOut) { StowTorch(); return; }
        if (!HandsFree || !Satchel.Has("torch")) return;
        if (_drawn && !Weapon.Shield)
        {
            _torchNext = true;
            BeginSheathe();
            return;
        }
        TakeTorch();
    }

    private void TakeTorch()
    {
        _torchNext = false;
        TorchOut = true;
        _torchWait = .35f;
        _animator.SetTorch(true);
        Say("draw_haft");
    }

    /// <summary>Put it out and away.</summary>
    public void StowTorch()
    {
        _torchNext = false;
        _torchWait = 0f;
        if (!TorchOut) return;
        TorchOut = false;
        _torch.Light(false);
        _animator.SetTorch(false);
        if (Current == State.Block && !BlockHeld) SetState(State.Move);
    }

    /// <summary>Water puts it out. It stays in the hand.</summary>
    public void DouseTorch()
    {
        _torchWait = 0f;
        if (TorchLit) _torch.Light(false);
    }

    // ---- using things -----------------------------------------------------------------------------
    private void TickUse()
    {
        Offered = null;
        bool swims = Current == State.Swim;
        if (!swims && (Current != State.Move || !IsOnFloor() || AimingThrow)) return;
        float best = float.MaxValue;
        foreach (var node in GetTree().GetNodesInGroup(IUsable.Group))
        {
            if (node is not IUsable thing || swims && !thing.Afloat) continue;
            float d = thing.Spot.DistanceTo(GlobalPosition);
            float rank = thing.Urgent ? d - 100f : thing.Last ? d + 200f : thing.Minor ? d + 100f : d;
            if (d < thing.Range && rank < best && thing.CanUse(this) && InReach(node, thing)) (best, Offered) = (rank, thing);
        }
        if (Offered != null && Input.IsActionJustPressed(GameInput.Use)) Offered.Use(this);
    }

    private PhysicsRayQueryParameters3D _arm;

    /// <summary>
    /// A free line from the body to the thing. Nearness alone would open a chest through the floor under which it waits, or
    /// pull a pin on the far side of a wall. The body of the thing itself does not stand in the way.
    /// </summary>
    private bool InReach(Node node, IUsable thing)
    {
        if (!thing.NeedsHands) return true;
        _arm ??= new() { CollisionMask = Layers.World | Layers.Grille, Exclude = new() { GetRid() } };
        var space = GetWorld3D().DirectSpaceState;
        // Hip, chest and head, or less if the hero ducks.
        foreach (float part in new[] { .6f, .9f, .3f })
            foreach (float high in new[] { .5f, .9f, .15f })
            {
                (_arm.From, _arm.To) = (GlobalPosition + Vector3.Up * _capsule.Height * part, thing.Spot + Vector3.Up * high);
                var hit = space.IntersectRay(_arm);
                if (hit.Count == 0 || hit["position"].AsVector3().DistanceTo(_arm.To) < .15f) return true;
                if (hit["collider"].AsGodotObject() is Node body && (body == node || node.IsAncestorOf(body))) return true;
            }
        return false;
    }

    // ---- resting ----------------------------------------------------------------------------------
    /// <summary>Sit down at a fire until this hour. Heals, and makes the place one to return to.</summary>
    public void RestUntil(float hour, Node3D fire)
    {
        if (DayNight.Of(this) == null || Current is State.Dead or State.Viewer) return;
        SetLock(null);
        (_restFire, _restHour, _seat) = (fire, hour, null);
        CutHandling();
        SetState(State.Rest);
        _camera.SetSprint(false);
        _animator.Play("SitDown", .15f, 1.15f, true);
        Say("camp_rest");
    }

    private Vector3? _seat;
    private float _seatYaw, _seatTime;
    private Action _seatThen;

    /// <summary>
    /// Sit down here, facing along yaw (0 = towards +Z). After this many seconds something happens, and from then on the
    /// hero gets up as soon as the player wants to go on.
    /// </summary>
    public void SitAt(Vector3 seat, float yaw, float time, Action then)
    {
        if (Current != State.Move || !IsOnFloor() || !StandUp()) return;
        SetLock(null);
        CutHandling();
        SetState(State.Rest);
        (_seat, _seatYaw, _seatTime, _seatThen, _restFire) = (seat, yaw, time, then, null);
        _camera.SetSprint(false);
        _animator.Play("SitDown", .15f, 1.15f, true);
        Say("camp_rest");
    }

    public bool Seated => Current == State.Rest && _seat != null;

    private void TickSeat(Vector3 seat, float dt)
    {
        _invulnerable = .3f;
        Velocity = Vector3.Zero;
        var ahead = new Vector3(Mathf.Sin(_seatYaw), 0, Mathf.Cos(_seatYaw));
        TurnToward(ahead, dt, 9f);
        GlobalPosition = GlobalPosition.Lerp(seat, 1f - Mathf.Exp(-7f * dt));
        if (_stateTime < .95f) return;
        _animator.PlayLoco("Sit", 1f, .2f);
        if (_seatThen != null && _stateTime > _seatTime)
        {
            var then = _seatThen;
            _seatThen = null;
            then();
        }
        bool up = _moveAmount > .3f || _jumpBuffer > 0f || Input.IsActionJustPressed(GameInput.Use);
        if (_seatThen != null || !up) return;
        _seat = null;
        _jumpBuffer = 0f;
        GlobalPosition = seat + ahead * .7f + Vector3.Up * .05f;
        SetState(State.Move);
    }

    private void TickRest(float dt)
    {
        if (_seat is { } seat) { TickSeat(seat, dt); return; }
        _invulnerable = .5f;
        if (_restFire != null && IsInstanceValid(_restFire)) TurnToward((_restFire.GlobalPosition - GlobalPosition) with { Y = 0f }, dt, 6f);
        Accelerate(Vector3.Zero, GroundDeceleration, dt);
        ApplyGravity(dt);
        MoveBody(dt, true);
        // The view wanders slowly while the shadows run.
        _camera.SetYaw(_camera.Yaw + dt * .11f);
        if (_stateTime < .95f) return;
        _animator.PlayLoco("Sit", 1f, .2f);
        if (DayNight.Of(this) is not { } clock) return;
        if (_stateTime - dt < .95f)
        {
            float span = Mathf.PosMod(_restHour - clock.Hour, 24f);
            clock.SkipTo(_restHour, Mathf.Lerp(2.6f, 5.5f, Mathf.Min(1f, span / 12f)));
            return;
        }
        if (clock.Skipping) return;
        Hearts = MaxHearts;
        Stamina = MaxStamina;
        Exhausted = false;
        SetCheckpoint(GlobalPosition, _facingYaw + Mathf.Pi);
        SetState(State.Move);
        Remark(_restHour < 12f ? "A new day." : _restHour < 15f ? "The sun stands high." : "The light is going.");
    }
}
