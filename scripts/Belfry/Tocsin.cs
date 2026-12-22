using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>
/// The Alarm: a hermit crab that wears a church bell. The bronze turns every blade, but a
/// greatsword makes it ring. Two such blows (one while the bell stands on the floor) and he
/// loses his balance; the bell tips over and lays him bare.
/// Timings come from art/blender/build_belfry_creatures.py.
/// </summary>
public partial class Tocsin : Boss
{
    public enum Mode { Asleep, Roar, Stalk, Snap, Toll, Shut, Spin, Unshut, Topple, Dizzy, Recover, Dead }

    [Export] public float DizzyTime = 5.5f;
    [Export] public float SpinSpeed = 6.8f;

    private const float RoarLength = 66f / 30f, RiseAt = 24f / 30f, ClapA = 40f / 30f, ClapB = 48f / 30f, SnapFrom = 14f / 30f, SnapTo = 19f / 30f, SnapLength = 34f / 30f,
        TollHit = 26f / 30f, TollLength = 46f / 30f, UnshutLength = 22f / 30f, ToppleLength = 26f / 30f, RecoverLength = 28f / 30f, HurtLength = 12f / 30f,
        ScuttleAnimSpeed = 3.4f, WalkAnimSpeed = 2f;

    public Mode Current { get; private set; } = Mode.Asleep;
    public bool Exposed => Current is Mode.Topple or Mode.Dizzy;
    public bool Closed => Current is Mode.Shut or Mode.Spin;
    /// <summary>How loud the bell rings by now. At 2 he goes over.</summary>
    public int Rung { get; private set; }
    public bool Enraged => Stage > 0;
    public override string Title => "Tocsin";
    public override string Epithet => "The Alarm";
    public override string Theme => "keeper";
    public override (string, string) Farewell => ("The Alarm Is Silent", "What he guarded lies in the shrine behind him.");
    public override bool Asleep => Current == Mode.Asleep;
    public override bool Waking => Current == Mode.Roar;
    public override Vector3 LockPoint => GlobalPosition + Facing * .6f + Vector3.Up * (Exposed ? .8f : 1.3f);
    public override Vector3 HealthBarPoint => GlobalPosition + Vector3.Up * 3.9f;
    protected override string[] LoopingClips => Loops;

    private static readonly string[] Loops = { "Idle", "Walk", "Scuttle", "Shut", "Spin", "Dizzy" };
    private CylinderShape3D _shell;
    private CollisionShape3D _collision;
    private SoundLoop _whirl;
    private Footfall _gait;
    private Vector3 _way;
    private float _rest, _side = 1f, _sideLeft, _flinchUntil, _ringFades, _shutFor, _wound;
    private int _turn, _claps;
    private bool _done, _called;

    public override void _Ready()
    {
        base._Ready();
        _collision = GetNode<CollisionShape3D>("Collision");
        _collision.Shape = _shell = (CylinderShape3D)_collision.Shape.Duplicate();
        Play("Shut", 0f);
        _whirl = SoundLoop.On(this, "tocsin_spin", 0f, Vector3.Up, .2f);
    }

    private void Enter(Mode mode)
    {
        Current = mode;
        StateTime = 0f;
        _done = false;
        _claps = 0;
        _whirl.Level = mode == Mode.Spin ? 1f : 0f;
        // The bell lies behind him while he is down. A hero who stands on him then is not inside the shell when it closes.
        _shell.Height = Exposed || mode == Mode.Recover ? 1.7f : 3f;
        _collision.Position = Vector3.Up * _shell.Height / 2f;
        if (mode == Mode.Recover && Hero != null && Hero.GlobalPosition.Y > GlobalPosition.Y + 1.2f && ToHero.Length() < 2f)
            Hero.Launch((ToHero + Facing * .5f).Normalized() * 6f + Vector3.Up * 5f);
    }

    public override void Provoke()
    {
        if (Current != Mode.Asleep) return;
        Enter(Mode.Roar);
        Play("Roar", 0f, true);
        Say("tocsin_wake");
    }

    protected override void Think(float dt)
    {
        _wound -= dt;
        if ((_ringFades -= dt) <= 0f) Rung = 0;
        if (Clip is "Walk" or "Scuttle" && _gait.Lands(Clip, ClipPhase, 4)) Sfx.Play("tocsin_step", GlobalPosition);
        switch (Current)
        {
            case Mode.Asleep: Velocity = Vector3.Zero; break;
            case Mode.Roar:
                Velocity = Vector3.Zero;
                Face(ToHero, dt, StateTime > RiseAt ? 4f : 0f);
                if (_claps < 2 && StateTime > (_claps == 0 ? ClapA : ClapB))
                {
                    _claps++;
                    Say("tocsin_snap");
                    Hero?.Rumble(.12f);
                }
                if (StateTime > RoarLength) Rest(.4f);
                break;
            case Mode.Stalk: Stalk(dt); break;
            case Mode.Snap: Snap(dt); break;
            case Mode.Toll: Toll(dt); break;
            case Mode.Shut:
                Steer(Vector3.Zero, 0f, dt);
                Play("Shut", .1f);
                if (Enraged && !_done && StateTime > .55f)
                {
                    _done = true;   // the echo
                    Strike();
                }
                if (StateTime < _shutFor) break;
                if (_turn % 2 == 0 && HeroAlive) StartSpin();
                else Open();
                break;
            case Mode.Spin: Spin(dt); break;
            case Mode.Unshut:
                Steer(Vector3.Zero, 0f, dt);
                if (StateTime > UnshutLength) Rest(Enraged ? .4f : .9f);
                break;
            case Mode.Topple:
                Steer(Vector3.Zero, 0f, dt, 20f);
                if (StateTime > ToppleLength) Enter(Mode.Dizzy);
                break;
            case Mode.Dizzy:
                Steer(Vector3.Zero, 0f, dt, 20f);
                if (Clip != "Hurt" || StateTime > _flinchUntil) Play("Dizzy", .12f);
                if (StateTime > DizzyTime)
                {
                    Enter(Mode.Recover);
                    Play("Recover", .1f, true);
                    Say("tocsin_step", 6f, .7f);
                }
                break;
            case Mode.Recover:
                Steer(Vector3.Zero, 0f, dt);
                if (StateTime < RecoverLength) break;
                if (Enraged && !_called)
                {
                    _called = true;
                    Summon("res://scenes/Clinker.tscn", 2.6f);
                }
                Rest(Enraged ? .3f : .7f);
                break;
            case Mode.Dead: Steer(Vector3.Zero, 0f, dt); break;
        }
    }

    private void Rest(float seconds)
    {
        _rest = seconds;
        Enter(Mode.Stalk);
    }

    /// <summary>Crabs come sideways: he circles, always facing the hero, and closes in on a spiral.</summary>
    private void Stalk(float dt)
    {
        var to = ToHero;
        float dist = to.Length();
        if ((_sideLeft -= dt) <= 0f || IsOnWall() && _sideLeft < 1f)
        {
            _side = -_side;
            _sideLeft = Rng.RandfRange(1.4f, 2.6f);
        }
        Face(to, dt, 4.5f);
        var left = Vector3.Up.Cross(Facing);
        float want = Enraged ? 4.4f : 3.6f;
        bool far = dist > 8f;
        Steer(far ? to : left * _side + to.Normalized() * Mathf.Clamp((dist - 4f) * .35f, -.5f, .8f), HeroAlive ? want : 0f, dt, 12f);
        float pace = Flat(Velocity).Length();
        if (pace < .4f) Play("Idle", .2f);
        else if (far) Play("Walk", .15f, false, pace / WalkAnimSpeed);
        else Play("Scuttle", .15f, false, _side * pace / ScuttleAnimSpeed);
        _rest -= dt;
        if (!HeroAlive || _rest > 0f || Facing.AngleTo(to) > .5f) return;
        if (dist < 4.3f && _turn % 3 != 2)
        {
            Enter(Mode.Snap);
            Play("Snap", .1f, true, Enraged ? 1.2f : 1f);
            Say("tocsin_step", 4f, 1.3f);
        }
        else
        {
            Enter(Mode.Toll);
            Play("Toll", .12f, true);
        }
        _turn++;
    }

    private void Snap(float dt)
    {
        float haste = Enraged ? 1.2f : 1f, t = StateTime * haste;
        Face(ToHero, dt, t < .4f ? 6f : 0f);
        // The lunge.
        Steer(Facing, t is > .38f and < .56f ? 7.5f : 0f, dt, 60f);
        if (_claps == 0 && t > SnapFrom)
        {
            _claps++;
            Say("tocsin_snap");
        }
        if (!_done && t is > SnapFrom and < SnapTo)
            _done = Smite(GlobalPosition + Facing * 2.5f + Vector3.Up * .9f, 1.45f, 7f, Facing) != Blow.Missed;
        if (t > SnapLength) Rest(Enraged ? .35f : .8f);
    }

    private void Toll(float dt)
    {
        Steer(Vector3.Zero, 0f, dt);
        Face(ToHero, dt, StateTime < .6f ? 3f : 0f);
        if (!_done && StateTime > TollHit)
        {
            _done = true;
            Strike();
            if (Smite(GlobalPosition + Vector3.Up * .5f, 2.2f, 9f) == Blow.Landed) Hero?.Rumble(.1f);
        }
        if (StateTime < TollLength) return;
        _shutFor = Enraged ? 1.6f : 2.1f;
        Enter(Mode.Shut);
    }

    /// <summary>The rim meets the floor.</summary>
    private void Strike()
    {
        Wave(GlobalPosition, 14f, Enraged ? 11f : 9.5f);
        Fx.Dust(GetParent(), GlobalPosition, 2.4f);
        Say("tocsin_toll");
        Hero?.Rumble(.24f);
    }

    private void StartSpin()
    {
        _way = ToHero.LengthSquared() > .01f ? ToHero.Normalized() : Facing;
        _wound = 0f;
        Enter(Mode.Spin);
    }

    private void Spin(float dt)
    {
        const float wind = .5f;
        float length = Enraged ? 5f : 3.8f;
        Play("Spin", .15f, false, Mathf.Clamp(StateTime / wind, .3f, 1f) * (StateTime > length - .8f ? .6f : 1f));
        float pace = SpinSpeed * (Enraged ? 1.25f : 1f) * Mathf.SmoothStep(0f, wind, StateTime) * (1f - Mathf.SmoothStep(length - .8f, length, StateTime));
        // It leans after the hero, a little.
        if (HeroAlive) _way = _way.Slerp(ToHero.Normalized(), Mathf.Min(1f, dt * .7f)).Normalized();
        Velocity = new Vector3(_way.X * pace, Velocity.Y, _way.Z * pace);
        if (_wound <= 0f && StateTime > wind && Smite(GlobalPosition + Vector3.Up * .7f, 2.05f, 9f) is var blow && blow != Blow.Missed)
        {
            _wound = .8f;
            if (blow == Blow.Guarded) _way = -ToHero.Normalized();
        }
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            var hit = GetSlideCollision(i);
            var normal = Flat(hit.GetNormal());
            if (hit.GetCollider() is PlayerController || normal.Length() < .7f || _way.Dot(normal.Normalized()) > -.1f) continue;
            _way = _way.Bounce(normal.Normalized()).Normalized();
            Sfx.Play("tocsin_ring", hit.GetPosition(), -6f, 1.2f);
            Fx.Sparks(GetParent(), hit.GetPosition(), true);
            break;
        }
        if (StateTime < length) return;
        _shutFor = 1.3f;
        _done = true;
        Enter(Mode.Shut);
        _done = true;   // no echo after a spin
        _turn++;
    }

    private void Open()
    {
        Enter(Mode.Unshut);
        Play("Unshut", .08f, true);
    }

    private void Topple()
    {
        Rung = 0;
        Enter(Mode.Topple);
        Play("Topple", .05f, true);
        Say("tocsin_hurt");
        Hero?.Rumble(.3f);
        VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * 2f, new Color("ffb45e"), 30, 6f, true);
    }

    public override bool TakeHit(in HitInfo hit)
    {
        if (Fallen || Current is Mode.Asleep or Mode.Roar) return false;
        if (Exposed)
        {
            if (Hurt(hit.Falling ? hit.Damage + 1 : hit.Damage, hit.Heavy, 2f)) Die();
            else if (Current == Mode.Dizzy)
            {
                _flinchUntil = StateTime + HurtLength;
                Say("tocsin_hurt", -3f, 1.15f);
                Play("Hurt", .05f, true);
            }
            return true;
        }
        if (Current == Mode.Recover) return false;
        if (hit.Weapon != WeaponId.Greatsword)
        {
            Glance(hit, "The bell turns the edge. It would take a great weight of steel to make this bronze ring.");
            return false;
        }
        // It rings, and whoever sits inside a ringing bell does not sit there for long.
        var at = GlobalPosition + Vector3.Up * 1.8f;
        Rung += Closed || hit.Damage >= 5 ? 2 : 1;
        _ringFades = 7f;
        Sfx.Play("tocsin_ring", at, 0f, .9f + .12f * Rung);
        Fx.Flash(Visual);
        VaultKit.Shatter(GetParent(), at - hit.Direction * 1.4f, new Color("ffb45e"), 12, 4f, true);
        if (Rung >= 2) Topple();
        else DungeonDirector.Hud(this)?.Whisper("The bell shivers from crown to rim. Once more, before it goes quiet!");
        return true;
    }

    private void Die()
    {
        Enter(Mode.Dead);
        Play("Death", .1f, true);
        Say("tocsin_death");
        var tween = CreateTween();
        tween.TweenInterval(50f / 30f);
        tween.TweenCallback(Callable.From(() =>
        {
            Say("tocsin_toll", 0f, .8f);
            Hero?.Rumble(.3f);
            Fx.Dust(GetParent(), GlobalPosition - Facing * 2f, 2.4f);
        }));
    }
}
