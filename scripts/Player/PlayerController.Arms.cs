using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Player;

/// <summary>
/// Weapons of the hero: switching, sheathing, throwing and the bow. Sheathing, drawing, throwing
/// and catching run on the upper body, so they work while walking, running and in the air.
/// </summary>
public partial class PlayerController
{
    private enum Handling { None, Draw, Sheathe, Throw, Catch, Eat }

    [ExportGroup("Bow")]
    [Export] public float AimMoveSpeed = 2f;
    /// <summary>Seconds to a full draw.</summary>
    [Export] public float BowDrawTime = .8f;
    [Export] public float ArrowMinSpeed = 20f;
    [Export] public float ArrowMaxSpeed = 54f;
    [Export] public int MaxArrows = 30;

    public WeaponDef Weapon => Arsenal.All[_weapon];
    /// <summary>In hand rather than on the back.</summary>
    public bool Drawn => _drawn;
    /// <summary>The weapon is flying or stuck somewhere.</summary>
    public bool WeaponAway => _thrown != null;
    public int Arrows { get; private set; }
    /// <summary>0..1 while the bow is drawn.</summary>
    public float DrawAmount { get; private set; }
    public bool AimingThrow { get; private set; }
    /// <summary>Counts up with every hit of an arrow or a thrown weapon, for the hit marker.</summary>
    public int RangedHits { get; private set; }
    public bool LastHitCritical { get; private set; }
    /// <summary>Changes whenever another weapon is chosen.</summary>
    public int WeaponChanges { get; private set; }
    public Vector3 EyePosition => _camera.Camera.GlobalPosition;
    public float AimZoom => _camera.Scope;
    public float FirstPersonAmount => _camera.FirstPerson;

    private int _weapon, _wanted = -1;
    private bool _drawn = true, _bodyHidden;
    private Handling _handling;
    private float _handlingTime, _wantedFor, _aimTime, _aimLinger, _nock;
    private bool _strikeNext, _loosed, _snapShot, _pulled;
    private ThrownWeapon _thrown;

    private bool Armed => _drawn && _thrown == null && _handling != Handling.Throw;
    private bool HasBow => Weapon.Id == WeaponId.Bow;
    private bool HandsFree => Current is State.Move or State.Air or State.Land or State.Block or State.Aim;
    /// <summary>Raise the guard: with the shield, or with the shaft or blade of a two-handed weapon.</summary>
    private bool BlockHeld => Input.IsActionPressed(GameInput.Block) && (TorchOut || _drawn && !HasBow && _handling != Handling.Throw && (_thrown == null || Weapon.Shield));

    private void InitArms()
    {
        _weapon = Mathf.Clamp(GameState.Weapon, 0, Arsenal.All.Length - 1);
        if (!Owns(_weapon)) _weapon = 0;
        Arrows = GameState.Arrows;
        ShowWeapon();
    }

    private void ShowWeapon() => _animator.SetWeapon(Weapon, _drawn, _thrown != null);

    private void TickArms(float dt)
    {
        bool hide = _camera.FirstPerson > .55f || _camera.Veil > .97f;
        _animator.SetVeil(_camera.Veil);
        if (hide != _bodyHidden) _animator.SetBodyVisible(!(_bodyHidden = hide));
        if (Current is State.Dead or State.Viewer) return;
        ReadArms(dt);
        if (_handling != Handling.None) TickHandling(dt);
        _camera.SetShoulder(AimingThrow);
    }

    private void ReadArms(float dt)
    {
        for (int i = 0; i < Arsenal.All.Length; i++)
            if (Input.IsActionJustPressed(GameInput.WeaponSlots[i]) && Owns(i)) Want(i);
        int step = (Input.IsActionJustPressed(GameInput.WeaponNext) ? 1 : 0) - (Input.IsActionJustPressed(GameInput.WeaponPrev) ? 1 : 0);
        if (step != 0)
        {
            int next = _wanted >= 0 ? _wanted : _weapon;
            do next = Mathf.PosMod(next + step, Arsenal.All.Length);
            while (!Owns(next));
            Want(next);
        }
        // A choice made in the middle of a swing or a roll waits for the hands.
        if (_wanted >= 0 && HandsFree) { Equip(_wanted); _wanted = -1; }
        else if ((_wantedFor -= dt) < 0f) _wanted = -1;

        if (Input.IsActionJustPressed(GameInput.Sheathe) && HandsFree)
        {
            if (_thrown != null) _thrown.Recall();
            else if (_drawn && _handling != Handling.Draw) BeginSheathe();
            else BeginDraw();
        }
        if (Input.IsActionJustPressed(GameInput.Throw)) BeginThrow();
        if (Input.IsActionJustPressed(GameInput.Block) && !_drawn && !TorchOut && HandsFree) BeginDraw();
        if (Input.IsActionJustPressed(GameInput.Attack)) StrikeUnarmed();
    }

    private void Want(int weapon) => (_wanted, _wantedFor) = (weapon, 1.2f);

    /// <summary>Attack was pressed without a weapon in hand: draw it, or call it back.</summary>
    private void StrikeUnarmed()
    {
        if (_thrown != null)
        {
            _attackBuffer = 0f;
            _thrown.Recall();
        }
        else if (_handling == Handling.Throw) _attackBuffer = 0f;
        else if (!_drawn && Current is State.Air or State.Glide && Weapon.Plunge != null)
        {
            _drawn = true;   // no time for ceremony in the air
            if (!Weapon.Shield) StowTorch();
            EndHandling();
        }
        else if (!_drawn)
        {
            _attackBuffer = 0f;
            if (HandsFree) BeginDraw(strike: true);
        }
        else if (_handling != Handling.None) EndHandling();
    }

    public void Equip(int weapon)
    {
        if (weapon == _weapon)
        {
            if (!_drawn && _thrown == null) BeginDraw();
            return;
        }
        ReclaimWeapon();
        if (Current is State.Block or State.Aim) SetState(State.Move);
        _weapon = GameState.Weapon = weapon;
        WeaponChanges++;
        _drawn = false;
        _handling = Handling.None;
        BeginDraw();
    }

    // ---- hands -----------------------------------------------------------------------------
    private void BeginDraw(bool strike = false)
    {
        _strikeNext |= strike;
        _torchNext = false;
        if (!Weapon.Shield) StowTorch();      // both hands are needed
        if (_drawn && _handling != Handling.Sheathe || _handling == Handling.Draw) return;
        if (_drawn) { EndHandling(); return; }   // still in hand: just stop putting it away
        Handle(Handling.Draw, Weapon.DrawClip);
    }

    private void BeginSheathe()
    {
        if (!_drawn || _handling is Handling.Throw or Handling.Sheathe) return;
        if (Current is State.Block or State.Aim) SetState(State.Move);
        Handle(Handling.Sheathe, Weapon.SheatheClip);
    }

    private void Handle(Handling what, string clip, float blend = .1f)
    {
        _handling = what;
        _handlingTime = 0f;
        _loosed = false;
        _animator.PlayUpper(clip, 1f, blend);
        ShowWeapon();
        if (what == Handling.Draw) Say(Bladed ? "draw_blade" : "draw_haft");
    }

    /// <summary>Stop where it stands. The weapon stays wherever the hand-over left it.</summary>
    private void EndHandling()
    {
        _handling = Handling.None;
        StopEating();
        _strikeNext = false;
        AimingThrow = false;
        _animator.PinUpper(null);
        _animator.EndUpper();
        ShowWeapon();
    }

    /// <summary>Rolls, hits, climbs and attacks take the hands away.</summary>
    private void InterruptHandling(State next)
    {
        if (next is not (State.Move or State.Air or State.Land or State.Block)) CutHandling();
    }

    /// <summary>End an action early. A weapon that was being drawn ends up in the hand.</summary>
    private void CutHandling()
    {
        if (_handling == Handling.None) return;
        if (_handling == Handling.Draw) _drawn = true;
        EndHandling();
    }

    private void TickHandling(float dt)
    {
        // The scrape ends as the guard meets the scabbard, a little after the hand-over.
        float put = Arsenal.SheatheAt - (Bladed ? .24f : .1f);
        if (_handling == Handling.Sheathe && _handlingTime < put && _handlingTime + dt >= put) Say(Bladed ? "sheathe_blade" : "sheathe_haft");
        _handlingTime += dt;
        float t = _handlingTime;
        switch (_handling)
        {
            case Handling.Draw:
                if (!_drawn && t >= Arsenal.DrawAt)
                {
                    _drawn = true;
                    ShowWeapon();
                }
                if (_drawn && _strikeNext && t >= Arsenal.DrawAt + .1f)
                {
                    EndHandling();
                    _attackBuffer = .2f;
                }
                else if (t >= Arsenal.DrawLength) EndHandling();
                break;
            case Handling.Sheathe:
                if (_drawn && t >= Arsenal.SheatheAt)
                {
                    _drawn = false;
                    ShowWeapon();
                }
                if (t >= Arsenal.SheatheLength) EndHandling();
                break;
            case Handling.Throw: TickThrow(); break;
            case Handling.Eat: TickEating(t, dt); break;
            case Handling.Catch:
                if (t >= Arsenal.CatchLength) EndHandling();
                break;
        }
    }

    // ---- throwing --------------------------------------------------------------------------
    private void BeginThrow()
    {
        if (_thrown != null) { _thrown.Recall(); return; }
        // The axe brings the art of throwing with it.
        if (!Armed || Weapon.Throw == null || !HandsFree || Current == State.Aim || !Satchel.Has("axe")) return;
        if (_handling != Handling.None) EndHandling();
        if (Current == State.Block) SetState(State.Move);
        Handle(Handling.Throw, Weapon.Throw.Clip);
    }

    private void TickThrow()
    {
        var style = Weapon.Throw;
        if (!_loosed && _handlingTime >= style.Hold && Input.IsActionPressed(GameInput.Throw))
        {
            // Wound up: hold to aim, let go to throw.
            _handlingTime = style.Hold;
            _animator.PinUpper(style.Hold);
            AimingThrow = true;
            return;
        }
        _animator.PinUpper(null);
        if (!_loosed && _handlingTime >= style.Release)
        {
            _loosed = true;
            AimingThrow = false;
            _thrown = ThrownWeapon.Launch(this, Weapon, _animator.CloneWeapon(), _animator.Fist, ThrowTarget());
            ShowWeapon();
            _camera.Shake(.07f);
            Say(Weapon.Id == WeaponId.Spear ? "swing_thrust" : "swing_heavy");
        }
        if (_handlingTime >= style.Release + .4f) EndHandling();
    }

    /// <summary>Where a throw would go: the locked enemy, or whatever is under the crosshair.</summary>
    public Vector3 ThrowTarget()
    {
        if (HasLock) return ((ILockable)_lock).LockPoint;
        var eye = _camera.Camera.GlobalPosition;
        var way = _camera.Forward;
        // Start level with the hero, so nothing between the camera and the hero is hit.
        float skip = Mathf.Max(.5f, (GlobalPosition + Vector3.Up * 1.4f - eye).Dot(way) + .4f);
        var ray = PhysicsRayQueryParameters3D.Create(eye + way * skip, eye + way * 46f, Layers.World | Layers.Hittable | Layers.Enemy, new() { GetRid() });
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(ray);
        if (hit.Count == 0) return eye + way * 32f;
        var at = (Vector3)hit["position"];
        return Weapon.Id == WeaponId.Spear && (GodotObject)hit["collider"] is ISkewered first ? first.Through(_animator.Fist, at) : at;
    }

    /// <summary>The weapon is back within reach.</summary>
    public void CatchWeapon(ThrownWeapon weapon)
    {
        weapon.QueueFree();
        if (weapon != _thrown) return;
        _thrown = null;
        _drawn = true;
        Say("catch");
        Fx.Sparks(GetParent(), _animator.Fist, false);
        _camera.Shake(.06f);
        if (HandsFree && _handling == Handling.None && Current != State.Aim)
        {
            Handle(Handling.Catch, "Catch", .06f);
            _handlingTime = 4f / 30f;
            _animator.SkipUpper(_handlingTime);   // the hand is already up when it lands
        }
        else ShowWeapon();
    }

    /// <summary>Take the weapon back without the flight: after a respawn or when switching.</summary>
    private void ReclaimWeapon()
    {
        if (_thrown == null) return;
        _thrown.QueueFree();
        _thrown = null;
        ShowWeapon();
    }

    public void WeaponLanded(bool hurt)
    {
        if (!hurt) return;
        RangedHits++;
        HitsLanded++;
        LastHitCritical = false;
        _camera.Shake(.08f);
    }

    // ---- bow -------------------------------------------------------------------------------
    /// <summary>Start of an arrow's path and its velocity for the current draw. The aiming marker uses the same numbers.</summary>
    public (Vector3 Origin, Vector3 Velocity) ArrowLaunch(float draw)
    {
        var way = _camera.Forward;
        var right = way.Cross(Vector3.Up).Normalized();
        return (_camera.Camera.GlobalPosition + way * .35f - right.Cross(way) * .05f, way * Mathf.Lerp(ArrowMinSpeed, ArrowMaxSpeed, draw));
    }

    /// <summary>Damage of an arrow before any critical bonus.</summary>
    public static int ArrowDamage(float draw) => draw >= .98f ? 3 : draw >= .5f ? 2 : 1;

    public bool TakeArrows(int count)
    {
        if (Arrows >= MaxArrows) return false;
        Arrows = GameState.Arrows = Mathf.Min(MaxArrows, Arrows + count);
        return true;
    }

    public void ArrowLanded(IHittable target, bool hurt, bool critical)
    {
        if (!hurt) return;
        RangedHits++;
        HitsLanded++;
        LastHitCritical = critical;
        _camera.Shake(critical ? .09f : .04f);
    }

    private void StartAim()
    {
        // Look at the locked enemy first, then let the player take over.
        if (HasLock)
        {
            var to = ((ILockable)_lock).LockPoint - (GlobalPosition + Vector3.Up * _camera.EyeHeight);
            _camera.SetYaw(YawOf(to));
            _camera.SetPitch(Mathf.Atan2(to.Y, new Vector2(to.X, to.Z).Length()));
            SetLock(null);
        }
        if (_handling != Handling.None) EndHandling();
        SetState(State.Aim);
        Sprinting = false;
        DrawAmount = 0f;
        (_aimTime, _nock, _snapShot, _pulled, _aimLinger) = (0f, .22f, false, false, .3f);
        _camera.SetFirstPerson(true);
        _animator.PlayUpper("BowDraw", 1f, .14f);
    }

    private void StopAim()
    {
        Sfx.Hush("bow_draw");
        DrawAmount = 0f;
        _camera.SetFirstPerson(false);
        _camera.SetTension(0f);
        _animator.Bow.Draw = 0f;
        _animator.Bow.Nocked = _camera.View.Nocked = false;
        _animator.PinUpper(null);
        _animator.EndUpper();
    }

    private void TickAim(float dt)
    {
        _aimTime += dt;
        _nock = Mathf.Max(0f, _nock - dt);
        bool pull = Input.IsActionPressed(GameInput.Attack), ready = _nock <= 0f && Arrows > 0;
        // A quick tap still looses a short shot, even if it ends before the arrow is nocked.
        if ((_attackBuffer > 0f || _pulled && DrawAmount <= 0f) && !pull && Arrows > 0) _snapShot = true;
        _pulled = pull;
        _attackBuffer = 0f;
        _facingYaw = _camera.Yaw;

        float speed = AimMoveSpeed * (_crouched ? .7f : 1f) * _moveAmount;
        Accelerate(_moveDir * speed, GroundAcceleration, dt);
        ApplyGravity(dt);
        MoveBody(dt, true);
        if (_crouched) PlayDirectional("CrouchIdle", "CrouchWalk", "CrouchBack", "CrouchLeft", "CrouchRight", CrouchAnimSpeed, CrouchAnimSpeed);
        else PlayDirectional("LockIdle", "StrafeForward", "StrafeBack", "StrafeLeft", "StrafeRight", StrafeAnimSpeed, StrafeSideAnimSpeed);

        if (ready && (pull || _snapShot))
        {
            if (DrawAmount <= 0f) Say("bow_draw");
            DrawAmount = Mathf.Min(1f, DrawAmount + dt / BowDrawTime);
            if (_snapShot && DrawAmount >= .22f) Loose();
        }
        else if (DrawAmount > 0f && !pull)
        {
            if (DrawAmount >= .22f) Loose();
            else _snapShot = true;
        }
        if (pull || _snapShot || DrawAmount > 0f || _nock > 0f) _aimLinger = .4f;
        _aimLinger -= dt;

        // The body behind the camera: raise, then follow the string.
        float pose = Mathf.Min(_aimTime / .26f, 1f) * Arsenal.BowRaised + DrawAmount * (Arsenal.BowFull - Arsenal.BowRaised);
        if (_nock <= .22f) { _animator.PlayUpper("BowDraw", 1f, .12f, restart: false); _animator.PinUpper(pose); }
        bool nocked = ready;
        _animator.Bow.Draw = _camera.View.Draw = DrawAmount;
        _animator.Bow.Nocked = _camera.View.Nocked = nocked;
        _camera.SetTension(DrawAmount);

        if (!IsOnFloor() && _stateTime > .1f) { EnterAir(false); return; }
        if (_rollBuffer > 0f) { StartRoll(); return; }
        if (_jumpBuffer > 0f && StandUp()) { DoJump(); return; }
        if (!Input.IsActionPressed(GameInput.Block) && _aimLinger <= 0f) SetState(State.Move);
    }

    private void Loose()
    {
        var (origin, velocity) = ArrowLaunch(DrawAmount);
        Arrow.Fire(this, origin, velocity, ArrowDamage(DrawAmount));
        Arrows--;
        GameState.Arrows = Arrows;
        _camera.Shake(.05f + .05f * DrawAmount);
        _camera.View.Loose();
        _animator.Bow.Twang();
        Sfx.Hush("bow_draw");
        Say("bow_shoot", -5f * (1f - DrawAmount), Mathf.Lerp(.92f, 1.04f, DrawAmount));
        _animator.PlayUpper("BowShoot", 1f, .03f);
        _animator.PinUpper(null);
        DrawAmount = 0f;
        _snapShot = false;
        _nock = .5f;
    }
}
