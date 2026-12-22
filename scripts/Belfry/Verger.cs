using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>
/// The last warden of the belfry, a robed giant behind a tower shield. Nothing gets past the
/// shield from the front. What opens his guard: a weapon called home through his back, a plunge
/// from the stones that his own bell raises, a thrust caught on the hero's shield, or striking
/// while his staff is stuck in the floor. His bell turns the hour, and with it the arena.
/// Timings come from art/blender/build_belfry_creatures.py.
/// </summary>
public partial class Verger : Boss
{
    public enum Mode { Asleep, Rise, Stalk, Thrust, Sweep, Slam, Bash, Toll, Stagger, Reeling, Recover, Dead }

    [Export] public float WalkSpeed = 1.9f;
    [Export] public float ReelTime = 5f;

    private const float RiseLength = 70f / 30f, RiseToll = 48f / 30f, ThrustFrom = 16f / 30f, ThrustTo = 21f / 30f, ThrustLength = 40f / 30f, SweepFrom = 18f / 30f, SweepTo = 26f / 30f, SweepLength = 46f / 30f,
        SlamHit = 26f / 30f, SlamFree = 50f / 30f, SlamLength = 66f / 30f, BashFrom = 9f / 30f, BashTo = 14f / 30f, BashLength = 1f, TollHit = 24f / 30f, TollLength = 54f / 30f,
        StaggerLength = 20f / 30f, RecoverLength = 26f / 30f, HurtLength = 12f / 30f, WalkAnimSpeed = 1.7f;

    public Mode Current { get; private set; } = Mode.Asleep;
    public bool Exposed => Current is Mode.Stagger or Mode.Reeling;
    /// <summary>The bell of the staff sits in the floor and the shield hangs aside.</summary>
    public bool Stuck => Current == Mode.Slam && StateTime * Haste is > SlamHit and < SlamFree;
    public bool Enraged => Stage > 0;
    private float Haste => Enraged ? 1.2f : 1f;
    public override string Title => "The Verger";
    public override string Epithet => "Last of the Wardens";
    public override string Theme => "keeper";
    public override (string, string) Farewell => ("The Warden Is Relieved", "What he guarded lies in the shrine beyond.");
    public override bool Asleep => Current == Mode.Asleep;
    public override bool Waking => Current == Mode.Rise;
    public override Vector3 LockPoint => GlobalPosition + Vector3.Up * (Exposed ? 1.3f : 1.8f);
    public override Vector3 HealthBarPoint => GlobalPosition + Vector3.Up * 3.5f;
    public override float DeathTime => 4f;
    protected override string[] LoopingClips => Loops;

    private static readonly string[] Loops = { "Idle", "Walk", "Pray", "Reeling" };
    private float _rest, _reel, _flinchUntil, _bruised, _far;
    private int _turn;
    private bool _done, _sounded;
    private Footfall _gait;

    public override void _Ready()
    {
        base._Ready();
        Play("Pray", 0f);
    }

    private void Enter(Mode mode)
    {
        Current = mode;
        StateTime = 0f;
        _done = _sounded = false;
    }

    private void Act(Mode mode, string clip)
    {
        Enter(mode);
        Play(clip, .12f, true, Haste);
    }

    public override void Provoke()
    {
        if (Current != Mode.Asleep) return;
        Enter(Mode.Rise);
        Play("Rise", 0f, true);
        Say("verger_wake");
    }

    protected override void Think(float dt)
    {
        _bruised = Mathf.Max(0f, _bruised - dt * .6f);
        if (Clip == "Walk" && _gait.Lands(Clip, ClipPhase)) Sfx.Play("verger_step", GlobalPosition);
        float t = StateTime * Haste;
        switch (Current)
        {
            case Mode.Asleep: Velocity = Vector3.Zero; break;
            case Mode.Rise:
                Velocity = Vector3.Zero;
                Face(ToHero, dt, StateTime > .5f ? 2.5f : 0f);
                if (!_done && StateTime > RiseToll)
                {
                    _done = true;
                    Sfx.Play("bell_midnight", GlobalPosition + Vector3.Up * 2f);
                    Hero?.Rumble(.2f);
                }
                if (StateTime > RiseLength) Rest(.5f);
                break;
            case Mode.Stalk: Stalk(dt); break;
            case Mode.Thrust:
                Face(ToHero, dt, t < .46f ? 5f : 0f);
                Lunge(t, .44f, .62f, 9f, dt);
                Swing(t, ThrustFrom);
                if (!_done && t is > ThrustFrom and < ThrustTo) Contact(Bone("Bob"), 1.05f, 8f, true);
                if (t > ThrustLength) Rest(Enraged ? .35f : .8f);
                break;
            case Mode.Sweep:
                Face(ToHero, dt, t < .5f ? 4f : 0f);
                Lunge(t, .5f, .8f, 2.6f, dt);
                Swing(t, SweepFrom);
                if (!_done && t is > SweepFrom and < SweepTo) Contact(Bone("Bob"), 1.35f, 9f, false);
                if (t > SweepLength) Rest(Enraged ? .35f : .8f);
                break;
            case Mode.Slam: Slam(t, dt); break;
            case Mode.Bash:
                Face(ToHero, dt, t < .26f ? 6f : 0f);
                Lunge(t, .24f, .42f, 6f, dt);
                Swing(t, BashFrom);
                if (!_done && t is > BashFrom and < BashTo) Contact(GlobalPosition + Facing * 1.5f + Vector3.Up * 1.2f, 1.2f, 11f, false);
                if (t > BashLength) Rest(.3f);
                break;
            case Mode.Toll: Toll(t, dt); break;
            case Mode.Stagger:
                Steer(Vector3.Zero, 0f, dt);
                if (StateTime > StaggerLength) Enter(Mode.Reeling);
                break;
            case Mode.Reeling:
                Steer(Vector3.Zero, 0f, dt);
                if (Clip != "Hurt" || StateTime > _flinchUntil) Play("Reeling", .12f);
                if (StateTime > _reel)
                {
                    Enter(Mode.Recover);
                    Play("Recover", .1f, true);
                }
                break;
            case Mode.Recover:
                Steer(Vector3.Zero, 0f, dt);
                if (StateTime > RecoverLength) Rest(.2f);
                break;
            case Mode.Dead: Steer(Vector3.Zero, 0f, dt); break;
        }
    }

    private void Rest(float seconds)
    {
        _rest = seconds;
        Enter(Mode.Stalk);
    }

    private void Lunge(float t, float from, float to, float speed, float dt) => Steer(Facing, t > from && t < to ? speed : 0f, dt, 70f);

    private void Swing(float t, float at)
    {
        if (_sounded || t < at - .08f) return;
        _sounded = true;
        Say("verger_swing");
    }

    private void Contact(Vector3 at, float radius, float push, bool turnable)
    {
        var blow = Smite(at, radius, push, Facing);
        if (blow == Blow.Missed) return;
        _done = true;
        if (blow != Blow.Guarded || !turnable) return;
        // The thrust skids off the hero's shield and pulls him along.
        Stagger(2.4f);
    }

    private void Stalk(float dt)
    {
        var to = ToHero;
        float dist = to.Length();
        _far = dist > 7.5f ? _far + dt : 0f;
        Face(to, dt, Enraged ? 3f : 2.3f);
        Steer(Facing, HeroAlive && dist > 2.9f ? WalkSpeed * (Enraged ? 1.35f : 1f) * (dist > 6f ? 1.4f : 1f) : 0f, dt, 8f);
        float pace = Flat(Velocity).Length() / WalkAnimSpeed;
        if (pace > .15f) Play("Walk", .2f, false, pace);
        else Play("Idle", .25f);
        _rest -= dt;
        if (!HeroAlive || _rest > 0f || Facing.AngleTo(to) > .45f) return;
        if (_far > 2.6f || _turn % 5 == 4) Act(Mode.Toll, "Toll");
        else if (dist < 2.3f) Act(Mode.Bash, "Bash");
        else if (dist < 5.4f)
            switch (_turn % 3)
            {
                case 0: Act(Mode.Thrust, "Thrust"); break;
                case 1: Act(Mode.Slam, "Slam"); break;
                default: Act(Mode.Sweep, "Sweep"); break;
            }
        else return;
        _turn++;
    }

    private void Slam(float t, float dt)
    {
        Face(ToHero, dt, t < .7f ? 4f : 0f);
        Lunge(t, .6f, .84f, 3.4f, dt);
        Swing(t, SlamHit);
        if (!_done && t > SlamHit)
        {
            _done = true;
            var at = Bone("Bob") with { Y = Floor.Y };
            Smite(at + Vector3.Up * .4f, 1.5f, 9f);
            Wave(at, 6.5f, 9f);
            Fx.Dust(GetParent(), at, 1.8f);
            Sfx.Play("verger_slam", at);
            Hero?.Rumble(.22f);
        }
        if (t > SlamLength) Rest(Enraged ? .3f : .7f);
    }

    /// <summary>His bell turns the hour: the stones of the cloister change places.</summary>
    private void Toll(float t, float dt)
    {
        Steer(Vector3.Zero, 0f, dt);
        Face(ToHero, dt, 2f);
        if (!_done && t > TollHit)
        {
            _done = true;
            Wave(GlobalPosition + Facing * .8f, 15f, Enraged ? 11f : 9.5f);
            Hero?.Rumble(.22f);
            var tower = BelfryDirector.Of(this);
            var next = tower?.Now == Hour.Dusk ? Hour.Dawn : Hour.Dusk;
            Sfx.Play("bell_" + next.ToString().ToLowerInvariant(), GlobalPosition + Vector3.Up * 2f, 2f, .85f);
            tower?.Ring(next);
        }
        if (t > TollLength) Rest(.4f);
    }

    private void Stagger(float reel)
    {
        _reel = reel;
        _bruised = 0f;
        Enter(Mode.Stagger);
        Play("Stagger", .06f, true);
        Say("verger_hurt");
        Hero?.Rumble(.2f);
    }

    public override bool TakeHit(in HitInfo hit)
    {
        if (Fallen || Current is Mode.Asleep or Mode.Rise) return false;
        if (Exposed)
        {
            if (Hurt(hit.Damage, hit.Heavy, 2.6f)) Die();
            else if (Current == Mode.Reeling)
            {
                _flinchUntil = StateTime + HurtLength;
                Say("verger_hurt", -4f, 1.1f);
                Play("Hurt", .05f, true);
            }
            return true;
        }
        bool through = hit.Through(this), above = hit.Falling;
        bool front = !hit.Returning && Facing.Dot(-hit.Direction) > -.1f;
        if (!through && !above && !Stuck && (front || hit.Returning))
        {
            Glance(hit, "The shield is a church door, and he never lowers it. His back has no door.", "verger_guard");
            return false;
        }
        if (Hurt(through || above ? hit.Damage + 2 : hit.Damage, hit.Heavy, 2.6f))
        {
            Die();
            return true;
        }
        _bruised += hit.Damage;
        if (through || above) Stagger(ReelTime);
        else if (_bruised >= 8f) Stagger(ReelTime * .7f);
        else Say("verger_hurt", -4f, 1.15f);
        return true;
    }

    private void Die()
    {
        Enter(Mode.Dead);
        Play("Death", .1f, true);
        Say("verger_death");
        var tween = CreateTween();
        tween.TweenInterval(40f / 30f);
        tween.TweenCallback(Callable.From(() =>
        {
            for (int i = 0; i < 2; i++) VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * (1.6f + .6f * i), Hour.Midnight.Tint(), 34, 6f, true);
            Hero?.Rumble(.25f);
        }));
    }
}
