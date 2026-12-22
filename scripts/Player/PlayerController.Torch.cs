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
    /// <summary>A short remark of the hero's own, for the HUD, and how long it still shows.</summary>
    public string Remarked { get; private set; } = "";
    public float RemarkTime { get; private set; }

    private TorchModel _torch;
    private float _torchWait, _sear;
    private bool _torchNext;
    private Node3D _restFire;
    private float _restHour;

    private void InitTorch() => _torch = _animator.Torch;

    public void Remark(string text) => (Remarked, RemarkTime) = (text, 3.2f);

    // ---- torch ----------------------------------------------------------------------------------
    private void TickTorch(float dt)
    {
        RemarkTime = Mathf.Max(0f, RemarkTime - dt);
        _torch.Forward = Facing;
        _torch.Reach = Mathf.MoveToward(_torch.Reach, Current == State.Block && TorchOut ? 1f : 0f, dt * 5f);
        if (Current is State.Dead or State.Viewer or State.Rest) return;
        if (Input.IsActionJustPressed(GameInput.Torch)) ToggleTorch();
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
        if (!HandsFree) return;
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
        if (Current != State.Move || !IsOnFloor() || AimingThrow) return;
        float best = float.MaxValue;
        foreach (var node in GetTree().GetNodesInGroup(IUsable.Group))
        {
            if (node is not IUsable thing) continue;
            float d = thing.Spot.DistanceTo(GlobalPosition);
            if (d < thing.Range && d < best && thing.CanUse(this)) (best, Offered) = (d, thing);
        }
        if (Offered != null && Input.IsActionJustPressed(GameInput.Use)) Offered.Use(this);
    }

    // ---- resting ----------------------------------------------------------------------------------
    /// <summary>Sit down at a fire until this hour. Heals, and makes the place one to return to.</summary>
    public void RestUntil(float hour, Node3D fire)
    {
        if (DayNight.Of(this) is not { } clock || Current is State.Dead or State.Viewer) return;
        SetLock(null);
        (_restFire, _restHour) = (fire, hour);
        SetState(State.Rest);
        _camera.SetSprint(false);
        float span = Mathf.PosMod(hour - clock.Hour, 24f);
        clock.SkipTo(hour, Mathf.Lerp(2.6f, 5.5f, Mathf.Min(1f, span / 12f)));
        Say("camp_rest");
    }

    private void TickRest(float dt)
    {
        _invulnerable = .5f;
        if (_restFire != null && IsInstanceValid(_restFire)) TurnToward((_restFire.GlobalPosition - GlobalPosition) with { Y = 0f }, dt, 6f);
        Accelerate(Vector3.Zero, GroundDeceleration, dt);
        ApplyGravity(dt);
        MoveBody(dt, true);
        _animator.PlayLoco("CrouchIdle", .8f, .4f);
        // The view wanders slowly while the shadows run.
        _camera.SetYaw(_camera.Yaw + dt * .11f);
        if (_stateTime < .3f || DayNight.Of(this) is { Skipping: true }) return;
        Hearts = MaxHearts;
        Stamina = MaxStamina;
        Exhausted = false;
        SetCheckpoint(GlobalPosition, _facingYaw + Mathf.Pi);
        SetState(State.Move);
        Remark(_restHour < 12f ? "A new day." : _restHour < 15f ? "The sun stands high." : "The light is going.");
    }
}
