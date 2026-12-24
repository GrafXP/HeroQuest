using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Weights;

namespace HeroQuest.Player;

/// <summary>
/// Both hands full: lifting something over the head, walking with it, putting it down and throwing it, and pushing or
/// pulling a heavy block. The weapons hang on the back meanwhile. A blow, deep water or a fall make the hero let go.
/// </summary>
public partial class PlayerController : IWeighs
{
    // Frames of build_hero.py: the hands close in Lift, open in SetDown, and let fly in Heave.
    private const float Grasp = 8f / 30f, LiftLength = 27f / 30f, OpenHands = 13f / 30f, DownLength = 26f / 30f, LetFly = 12f / 30f, HeaveLength = 27f / 30f;
    /// <summary>From the middle between the fists to the foot of the load: beside it on the ground, below it overhead.</summary>
    private const float BesideIt = -.2f, BelowIt = .07f;
    /// <summary>How high a load can be put up, and how far down.</summary>
    private const float ReachUp = 1.5f, ReachDown = 1.1f;
    private const float PushSpeed = 1.15f, PullSpeed = .95f;

    /// <summary>The hero without anything in the hands.</summary>
    public const int OwnWeight = 3;

    private enum Task { None, Lifting, Holding, Lowering, Heaving }

    /// <summary>What is carried, or null.</summary>
    public Cargo Burden { get; private set; }
    /// <summary>The block the hero has hold of, or null.</summary>
    public PushBlock Block { get; private set; }
    public int Weight => OwnWeight + (Burden?.Weight ?? 0);
    /// <summary>What the hands can do right now, for the HUD. In English, with the names of the buttons in braces.</summary>
    public string Hint => Current switch
    {
        State.Carry when _task == Task.Holding && Burden != null => Lang.Key("{use}   put it down          {throw_weapon}   throw it"),
        State.Push => Lang.Key("{use}   let go"),
        _ => "",
    };

    private Task _task;
    private float _taskTime, _pushed;
    private Vector3 _from, _put, _side;
    private bool _leapt;
    /// <summary>Seconds without ground. Every step of a stair takes the feet off it for a moment.</summary>
    private float _offGround;

    /// <summary>Slower for heavier things.</summary>
    private float Vigour => Burden?.Kind switch { Load.Jar => 1.15f, Load.Iron => .8f, _ => 1f };

    public override void _Process(double delta) => CarryAlong();

    // ---- lifting ----------------------------------------------------------------------------------------
    public void Lift(Cargo cargo)
    {
        if (Current != State.Move || !IsOnFloor() || Burden != null || !StandUp()) return;
        SetLock(null);
        SetState(State.Carry);
        Burden = cargo;
        Sprinting = false;
        Begin(Task.Lifting, "Lift");
    }

    private void Begin(Task task, string clip)
    {
        (_task, _taskTime, _offGround, _leapt) = (task, 0f, 0f, false);
        _animator.Hauling = task == Task.Holding;
        if (clip != "") _animator.Play(clip, .12f, Vigour, true);
    }

    private void TickCarry(float dt)
    {
        if (Burden == null || !IsInstanceValid(Burden))
        {
            Burden = null;
            Straighten(dt);
            return;
        }
        float before = _taskTime;
        _taskTime += dt * (_task == Task.Holding ? 1f : Vigour);
        bool Passed(float moment) => before < moment && _taskTime >= moment;
        switch (_task)
        {
            case Task.Lifting:
                Accelerate(Vector3.Zero, GroundDeceleration, dt);
                TurnToward((Burden.GlobalPosition - GlobalPosition) with { Y = 0f }, dt, _taskTime < Grasp ? 18f : 0f);
                if (Passed(Grasp))
                {
                    // Somebody else may have taken it away, or it has started to fall.
                    if (Burden.Held || Burden.GlobalPosition.DistanceTo(GlobalPosition) > 1.7f) { Burden = null; SetState(State.Move); return; }
                    Shoulder();
                }
                if (_taskTime >= LiftLength) Begin(Task.Holding, "");
                break;
            case Task.Holding:
                Walk(dt);
                break;
            case Task.Lowering:
                Accelerate(Vector3.Zero, GroundDeceleration, dt);
                if (Passed(OpenHands)) { Release(_put, Vector3.Zero, null); Say("climb_grab"); }
                break;
            case Task.Heaving:
                Accelerate(Vector3.Zero, GroundDeceleration, dt);
                if (HasLock) TurnToward(DirToLock(), dt, 16f);
                if (Passed(LetFly))
                {
                    var (ahead, up) = Burden.Kind switch { Load.Jar => (9f, 3.6f), Load.Stone => (7.4f, 3.5f), _ => (5f, 3.2f) };
                    var dir = Facing;
                    // At a target it flies as far as it has to, within its reach.
                    if (HasLock) ahead = Mathf.Clamp(DirToLockDistance() * 1.35f, 3.5f, ahead * 1.15f);
                    Sfx.Play("swing_heavy", GlobalPosition + Vector3.Up * 1.6f, -3f, 1.1f - .06f * Burden.Weight);
                    // With the nose at a wall it leaves from above the head, and not from inside the stone.
                    var head = GlobalPosition + Vector3.Up * 1.9f;
                    bool wall = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(head, head + dir * (.6f + Burden.Wide), Layers.World, new() { GetRid() })).Count > 0;
                    Release(wall ? head : GlobalPosition + dir * .55f + Vector3.Up * 1.72f, dir * ahead + Vector3.Up * up + Velocity with { Y = 0f }, this);
                }
                break;
        }
        if (_task != Task.Holding)
        {
            ApplyGravity(dt);
            MoveBody(dt, true);
        }
    }

    /// <summary>The hands are empty: the rest of the clip brings the hero upright, unless the player wants to go on.</summary>
    private void Straighten(float dt)
    {
        _taskTime += dt;
        float length = _task == Task.Heaving ? HeaveLength : DownLength;
        bool eager = _moveAmount > .1f || _jumpBuffer > 0f || _attackBuffer > 0f || _rollBuffer > 0f;
        if (_task is not (Task.Lowering or Task.Heaving) || _taskTime >= length || eager && _taskTime > length * .68f || !IsOnFloor())
        {
            SetState(State.Move);
            return;
        }
        Accelerate(Vector3.Zero, GroundDeceleration, dt);
        ApplyGravity(dt);
        MoveBody(dt, true);
    }

    private float DirToLockDistance() => LockTarget is Node3D target ? (target.GlobalPosition - GlobalPosition).Length() : 5f;

    private void Walk(float dt)
    {
        _offGround = IsOnFloor() ? 0f : _offGround + dt;
        bool grounded = !_leapt && _offGround < CoyoteTime;
        Burden.GlobalPosition = GlobalPosition + Vector3.Up * 1.85f;
        if (grounded)
        {
            if (Input.IsActionJustPressed(GameInput.Use)) { PutDown(); return; }
            if (_attackBuffer > 0f || Input.IsActionJustPressed(GameInput.Throw))
            {
                _attackBuffer = 0f;
                Begin(Task.Heaving, "Heave");
                return;
            }
            // With iron over the head nobody jumps.
            if (_jumpBuffer > 0f && Burden.Kind != Load.Iron)
            {
                _jumpBuffer = 0f;
                Velocity = Velocity with { Y = JumpVelocity * (Burden.Kind == Load.Jar ? .92f : .78f) };
                Say("jump");
                _animator.Play("JumpStart", .08f, 1f, true);
                (grounded, _leapt) = (false, true);
            }
        }
        float most = Burden.Kind switch { Load.Jar => 4.3f, Load.Stone => 3.4f, _ => 2.1f };
        float speed = _moveAmount <= .05f ? 0f : (Input.IsActionPressed(GameInput.Walk) || _moveAmount < .5f ? Mathf.Min(most, WalkSpeed) : most) * WadePace;
        if (grounded) Accelerate(_moveDir * speed, speed > HorizontalSpeed ? GroundAcceleration * .7f : GroundDeceleration, dt);
        else Accelerate(_moveDir * speed, AirAcceleration * .5f, dt);
        TurnToward(HasLock ? DirToLock() : _moveDir, dt, TurnSharpness * (Burden.Kind == Load.Iron ? .5f : .8f));
        ApplyGravity(dt);
        float falling = Velocity.Y;
        MoveBody(dt, true);

        if (!grounded && !IsOnFloor())
        {
            if (Velocity.Y < -1f && _animator.Current != "Fall") _animator.Play("Fall", .25f);
            return;
        }
        if (!grounded && falling < -2f)
        {
            Say(falling < -HardLandingSpeed ? "land_hard" : "land");
            if (falling < -HardLandingSpeed) _camera.Shake(.1f);
        }
        if (IsOnFloor()) _leapt = false;
        float hs = HorizontalSpeed;
        if (hs < .2f && speed == 0f) _animator.PlayLoco("Idle", 1f, .22f);
        else if (hs > 3f) _animator.PlayLoco("Run", hs / RunAnimSpeed);
        else _animator.PlayLoco("Walk", hs / WalkAnimSpeed);
    }

    private static readonly (float Far, float Aside)[] Places = { (.78f, 0f), (.62f, 0f), (.95f, 0f), (1.15f, 0f), (.5f, 0f), (.85f, .36f), (.85f, -.36f), (1.1f, .5f), (1.1f, -.5f), (.6f, .5f), (.6f, -.5f) };

    /// <summary>Looks for a place in front of the hero: the ground, a table, a scale, or another load.</summary>
    private void PutDown()
    {
        var space = GetWorld3D().DirectSpaceState;
        using var box = new BoxShape3D { Size = new Vector3(Burden.Wide * 1.7f, Burden.Tall * .8f, Burden.Wide * 1.7f) };
        var beside = Facing.Cross(Vector3.Up);
        // Straight ahead first. If something stands there already, a little to one side of it.
        foreach (var (far, aside) in Places)
        {
            var spot = GlobalPosition + Facing * far + beside * aside;
            var ray = PhysicsRayQueryParameters3D.Create(spot + Vector3.Up * (ReachUp + .1f), spot + Vector3.Down * ReachDown, Layers.World, new() { GetRid() });
            var hit = space.IntersectRay(ray);
            if (hit.Count == 0 || ((Vector3)hit["normal"]).Y < .7f) continue;
            var foot = (Vector3)hit["position"];
            // Something under three of its corners, or it would balance on a rim.
            int firm = 0;
            foreach (var corner in new[] { new Vector3(1, 0, 1), new Vector3(1, 0, -1), new Vector3(-1, 0, 1), new Vector3(-1, 0, -1) })
            {
                var under = foot + corner * Burden.Wide * .62f;
                if (space.IntersectRay(PhysicsRayQueryParameters3D.Create(under + Vector3.Up * .15f, under + Vector3.Down * .15f, Layers.World, new() { GetRid() })).Count > 0) firm++;
            }
            if (firm < 3) continue;
            var room = new PhysicsShapeQueryParameters3D { Shape = box, Transform = new Transform3D(Basis.Identity, foot + Vector3.Up * (Burden.Tall / 2f + .06f)), CollisionMask = Layers.World | Layers.Grille | Layers.Enemy, Exclude = new() { GetRid() } };
            if (space.IntersectShape(room, 1).Count > 0) continue;
            // Not through a wall either.
            var chest = GlobalPosition + Vector3.Up * 1.55f;
            if (space.IntersectRay(PhysicsRayQueryParameters3D.Create(chest, foot + Vector3.Up * (Burden.Tall + .15f), Layers.World, new() { GetRid() })).Count > 0) continue;
            _put = foot + Vector3.Up * .02f;
            Begin(Task.Lowering, "SetDown");
            return;
        }
        Remark("There is no room for it here.");
    }

    // ---- where the load is ------------------------------------------------------------------------------------
    /// <summary>The hands have it: from now on it hangs on the body of the hero.</summary>
    private void Shoulder()
    {
        var model = Burden.Model;
        var place = model.GlobalTransform;
        Burden.Take();
        model.Reparent(_visual, false);
        model.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        model.GlobalTransform = place;
        _from = model.Position;
        model.Rotation = Vector3.Zero;
        Sfx.Play(Burden.Kind == Load.Jar ? "climb_grab" : "stone_knock", place.Origin, -8f, Burden.Kind == Load.Iron ? .7f : 1f);
    }

    /// <summary>Keeps it between the palms in every picture.</summary>
    private void CarryAlong()
    {
        if (Burden is not { Held: true }) return;
        var palms = _visual.ToLocal(_animator.Palms);
        // Beside the load while the hands are low, under it when they are high.
        float high = Mathf.SmoothStep(.55f, 1.6f, palms.Y);
        var place = palms + Vector3.Up * Mathf.Lerp(BesideIt, BelowIt, high);
        if (_task == Task.Lifting) place = _from.Lerp(place, Mathf.SmoothStep(Grasp, Grasp + .22f, _taskTime));
        else if (_task == Task.Lowering) place = place.Lerp(_visual.ToLocal(_put), Mathf.SmoothStep(OpenHands - .26f, OpenHands, _taskTime));
        Burden.Model.Position = place;
    }

    private void Release(Vector3 at, Vector3 speed, Node3D thrower)
    {
        var cargo = Burden;
        Burden = null;
        if (cargo == null || !IsInstanceValid(cargo)) return;
        if (cargo.Model.GetParent() != cargo)
        {
            cargo.Model.Reparent(cargo, false);
            cargo.Model.Transform = Transform3D.Identity;
            cargo.Model.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Inherit;
        }
        if (cargo.Held) cargo.Let(at, speed, thrower);
    }

    /// <summary>Called whenever the state changes: nobody swims or falls over with a stone in the hands.</summary>
    private void FreeHands(State next)
    {
        if (Current == State.Carry && next != State.Carry)
        {
            _animator.Hauling = false;
            _task = Task.None;
            if (Burden != null)
            {
                bool held = Burden.Held;
                if (held) Release(Burden.GlobalPosition with { Y = Burden.GlobalPosition.Y - .1f }, Facing * .8f, null);
                Burden = null;
            }
        }
        if (Current == State.Push && next != State.Push && Block != null)
        {
            if (IsInstanceValid(Block)) { RemoveCollisionExceptionWith(Block); Block.RemoveCollisionExceptionWith(this); }
            Block = null;
        }
    }

    // ---- pushing ------------------------------------------------------------------------------------------------
    public void Grip(PushBlock block)
    {
        if (Current != State.Move || !IsOnFloor() || !StandUp()) return;
        var side = block.SideOf(this);
        if (side == Vector3.Zero) return;
        SetLock(null);
        SetState(State.Push);
        Block = block;
        (_side, _pushed) = (side, 0f);
        Sprinting = false;
        AddCollisionExceptionWith(block);
        block.AddCollisionExceptionWith(this);
        _animator.Play("PushIdle", .18f);
        Say("climb_grab");
    }

    private void TickPush(float dt)
    {
        bool lost = Block == null || !IsInstanceValid(Block) || Block.Falling;
        if (lost || _stateTime > .12f && Input.IsActionJustPressed(GameInput.Use) || _rollBuffer > 0f || _jumpBuffer > 0f || _attackBuffer > 0f)
        {
            _rollBuffer = _jumpBuffer = _attackBuffer = 0f;
            // Out of the block before it stops the hero again.
            SetState(State.Move);
            return;
        }
        TurnToward(-_side, dt, 16f);
        float ahead = _moveDir.Dot(-_side) * _moveAmount;
        float want = ahead > .35f ? PushSpeed : ahead < -.35f ? -PullSpeed : 0f;
        _pushed = Mathf.MoveToward(_pushed, want, dt * (want == 0f ? 6f : 2.4f));
        // Slide into place in front of the side.
        var stand = Block.GlobalPosition + _side * (Block.Size / 2f + .5f);
        var off = (stand - GlobalPosition) with { Y = 0f };
        bool moved = false;
        if (Mathf.Abs(_pushed) > .02f && off.Length() < .14f)
        {
            var step = -_side * _pushed * dt;
            moved = (_pushed > 0f || Room(step)) && Block.Shove(step);
            if (!moved) _pushed = 0f;
            else stand += step;
        }
        off = (stand - GlobalPosition) with { Y = 0f };
        Velocity = (off / dt).LimitLength(moved ? 3f : 1.6f) + Vector3.Up * Velocity.Y;
        ApplyGravity(dt);
        MoveBody(dt, true);
        if (!moved) { _animator.PlayLoco("PushIdle", 1f, .2f); return; }
        _animator.PlayLoco(_pushed > 0f ? "Push" : "Pull", Mathf.Abs(_pushed) / 1f, .2f);
    }

    /// <summary>Walking backwards one does not see where one goes: there has to be ground, and nothing in the way.</summary>
    private bool Room(Vector3 step)
    {
        if (TestMove(GlobalTransform.Translated(Vector3.Up * StepHeight), step * 2f)) return false;
        var back = GlobalPosition + step.Normalized() * .4f;
        return GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(back + Vector3.Up * .5f, back + Vector3.Down * .5f, Layers.World, new() { GetRid() })).Count > 0;
    }
}
