using Godot;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>
/// Stone tick. Scuttles around the hero, coils and leaps. A raised shield knocks it onto its
/// back, where one light hit finishes it. Clip timings come from art/blender/build_vault_creatures.py.
/// </summary>
public partial class Clinker : Creature
{
    public enum Mode { Idle, Hunt, Coil, Leap, Land, Flipped, Righten, Stagger, Dead }

    [Export] public float SightRange = 11f;
    [Export] public float Speed = 3.6f;
    [Export] public float LeapTime = .52f;
    [Export] public float FlippedTime = 3.2f;

    private const float SkitterSpeed = 2.6f, CoilLength = 18f / 30f, LandLength = 12f / 30f, RightenLength = 16f / 30f, HitLength = 12f / 30f;

    public Mode Current { get; private set; } = Mode.Idle;
    public override bool Hostile => !Fallen && Current != Mode.Idle;
    public override Vector3 LockPoint => GlobalPosition + Vector3.Up * .45f;
    public override Vector3 HealthBarPoint => GlobalPosition + Vector3.Up * 1.05f;
    protected override string[] LoopingClips => Loops;

    private static readonly string[] Loops = { "Idle", "Skitter", "Flipped" };
    private float _cooldown = 1f, _circle = 1f;
    private bool _bitten;
    private float _patter;
    /// <summary>Physics frame of the last leap by any Clinker, so a pack attacks one after another.</summary>
    private static ulong _lastLeap;

    private void Enter(Mode mode)
    {
        Current = mode;
        StateTime = 0f;
    }

    public override void Provoke()
    {
        if (Current != Mode.Idle) return;
        _cooldown = Rng.RandfRange(.5f, 1.6f);
        Enter(Mode.Hunt);
    }

    protected override void Think(float dt)
    {
        _cooldown -= dt;
        switch (Current)
        {
            case Mode.Idle:
                Steer(Vector3.Zero, 0f, dt);
                Play("Idle", .2f);
                if (Sees(SightRange, 3f)) Provoke();
                break;
            case Mode.Hunt: Hunt(dt); break;
            case Mode.Coil:
                Steer(Vector3.Zero, 0f, dt);
                Play("Coil", .08f);
                Face(ToHero, dt, StateTime < CoilLength - .12f ? 10f : 0f);
                if (StateTime >= CoilLength) Leap();
                break;
            case Mode.Leap: InAir(); break;
            case Mode.Land:
                Steer(Vector3.Zero, 0f, dt, 20f);
                Play("Land", .05f);
                if (StateTime > LandLength + .25f) Enter(Mode.Hunt);
                break;
            case Mode.Flipped:
                Steer(Vector3.Zero, 0f, dt, 7f);
                Play("Flipped", .1f);
                if (StateTime > FlippedTime) Enter(Mode.Righten);
                break;
            case Mode.Righten:
                Play("Righten", .08f);
                if (StateTime > RightenLength) Enter(Mode.Hunt);
                break;
            case Mode.Stagger:
                Steer(Vector3.Zero, 0f, dt, 9f);
                if (StateTime > HitLength) Enter(Mode.Hunt);
                break;
            case Mode.Dead:
                Steer(Vector3.Zero, 0f, dt, 7f);
                Sink(1.6f);
                break;
        }
    }

    private void Hunt(float dt)
    {
        if (!HeroAlive) { Enter(Mode.Idle); return; }
        var to = ToHero;
        float dist = to.Length();
        if (StateTime > 2.2f)
        {
            StateTime = 0f;
            _circle = Rng.Randf() < .5f ? -1f : 1f;
        }
        // Close in, then orbit just outside sword reach until it is this one's turn.
        var side = to.Normalized().Cross(Vector3.Up) * _circle;
        var way = dist > 4.4f ? to.Normalized() : dist < 2.8f ? -to.Normalized() + side : side + to.Normalized() * .15f;
        Steer(way, Speed, dt);
        Face(to, dt);
        float pace = Mathf.Clamp(Flat(Velocity).Length() / SkitterSpeed, .3f, 1.9f);
        Play("Skitter", .12f, false, pace);
        // Six stone feet: a patter rather than steps.
        if ((_patter += pace * dt) > .075f)
        {
            _patter = 0f;
            Say("clinker_step");
        }
        ulong now = Engine.GetPhysicsFrames();
        bool turn = now > _lastLeap + 34 || now < _lastLeap;
        if (_cooldown <= 0f && turn && dist < 5.2f && Mathf.Abs(Hero.GlobalPosition.Y - GlobalPosition.Y) < 1.6f && Sees(6f, 1f))
        {
            _lastLeap = now;
            Enter(Mode.Coil);
            Say("clinker_coil");
        }
    }

    private void Leap()
    {
        Enter(Mode.Leap);
        Play("Leap", .04f, true);
        Say("clinker_leap");
        _bitten = false;
        // Aim at where the hero stands now. Moving aside or rolling through both work.
        var hop = Facing * Mathf.Clamp(ToHero.Length() + .5f, 1.6f, 5.6f) / LeapTime;
        Velocity = hop + Vector3.Up * Gravity * LeapTime * .5f;
        Fx.Dust(GetParent(), GlobalPosition + Vector3.Up * .03f, .6f);
    }

    private void InAir()
    {
        if (!_bitten && HeroAlive && Flat(Hero.GlobalPosition - GlobalPosition).Length() < .95f &&
            GlobalPosition.Y - Hero.GlobalPosition.Y is > -.6f and < 1.5f)
        {
            _bitten = true;
            bool guarded = Hero.Guards(GlobalPosition), dodged = Hero.Evading;
            Hero.ReceiveHit(new HitInfo { Source = this, Origin = GlobalPosition, Direction = Facing, Damage = 1, Knockback = 4.5f });
            if (guarded && !dodged)
            {
                Velocity = -Facing * 3.2f + Vector3.Up * 4f;
                _cooldown = 1.2f;
                Enter(Mode.Flipped);
                Play("Flipped", .08f, true);
                Say("clinker_flip");
                return;
            }
            if (!dodged) Velocity = -Facing * 2f + Vector3.Up * 2.5f;
        }
        if (StateTime > .12f && IsOnFloor())
        {
            _cooldown = Rng.RandfRange(1.3f, 2.4f);
            Fx.Dust(GetParent(), GlobalPosition + Vector3.Up * .03f, .6f);
            Say("clinker_step", 10f, .7f);
            Enter(Mode.Land);
        }
    }

    public override bool TakeHit(in HitInfo hit)
    {
        if (Fallen) return false;
        bool prone = Current is Mode.Flipped or Mode.Righten;
        bool dead = Hurt(prone ? hit.Damage + 2 : hit.Damage, hit.Heavy || prone, 1f);
        Velocity = hit.Direction * hit.Knockback * 1.1f + Vector3.Up * (dead ? 3.5f : 1.5f);
        if (dead)
        {
            Enter(Mode.Dead);
            Play("Death", .05f, true);
            Say("clinker_death");
            VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * .4f, new Color("ff9440"), 12, 3.5f, true);
            return true;
        }
        Say("clinker_hurt");
        if (prone) return true;
        Enter(Mode.Stagger);
        _cooldown = Mathf.Max(_cooldown, .7f);
        Play("Hit", .05f, true);
        return true;
    }
}
