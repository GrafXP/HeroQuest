using Godot;
using HeroQuest.Combat;

namespace HeroQuest.Dungeon;

/// <summary>
/// Floating mask that keeps its distance and spits wind orbs. A shield or a sword stroke sends
/// the orb back, which knocks the Whistler out of the air. Timings from build_vault_creatures.py.
/// </summary>
public partial class Whistler : Creature
{
    public enum Mode { Idle, Drift, Aim, Shoot, Stagger, Dazed, Dead }

    [Export] public float SightRange = 15f;
    [Export] public float Speed = 2.6f;
    [Export] public float HoverHeight = 1.65f;
    [Export] public float OrbSpeed = 8.5f;
    [Export] public float DazedTime = 3.4f;
    /// <summary>How far it strays from its post. Keep it short on ledges.</summary>
    [Export] public float Leash = 7f;

    private const float AimLength = 1f, ShotAt = 3f / 30f, ShootLength = 18f / 30f, HitLength = 14f / 30f;

    public Mode Current { get; private set; } = Mode.Idle;
    public override bool Hostile => !Fallen && Current != Mode.Idle;
    public override Vector3 LockPoint => GlobalPosition + Vector3.Up * _hover;
    public override Vector3 HealthBarPoint => GlobalPosition + Vector3.Up * (_hover + .75f);
    protected override string[] LoopingClips => Loops;

    private static readonly string[] Loops = { "Idle", "Dazed" };
    private float _hover, _cooldown = 1f, _circle = 1f, _circleLeft;
    private bool _shot;
    private float _song = 1.5f;
    private CollisionShape3D _shape;
    /// <summary>Physics frame of the last shot by any Whistler, so volleys stay readable.</summary>
    private static ulong _lastShot;

    public override void _Ready()
    {
        base._Ready();
        Gravity = 0f;
        MotionMode = MotionModeEnum.Floating;
        _hover = HoverHeight;
        _shape = GetNode<CollisionShape3D>("Collision");
        Settle();
    }

    private void Settle()
    {
        _shape.Position = Vector3.Up * _hover;
        Visual.Position = Vector3.Up * _hover;
    }

    private void Enter(Mode mode)
    {
        Current = mode;
        StateTime = 0f;
    }

    public override void Provoke()
    {
        if (Current != Mode.Idle) return;
        _cooldown = Rng.RandfRange(.6f, 1.6f);
        Enter(Mode.Drift);
    }

    protected override void Think(float dt)
    {
        _cooldown -= dt;
        Velocity = Velocity with { Y = 0f };
        if (Current == Mode.Dead)
        {
            _hover = Mathf.MoveToward(_hover, .25f, dt * 3.5f);
            if (StateTime < 1.8f) Settle();
            Steer(Vector3.Zero, 0f, dt, 5f);
            Sink(1.8f);
            return;
        }
        bool down = Current == Mode.Dazed;
        if (Current is Mode.Idle or Mode.Drift && (_song -= dt) <= 0f)
        {
            _song = Rng.RandfRange(3.5f, 7.5f);
            Say("whistler_call");
        }
        _hover = Mathf.MoveToward(_hover, down ? .42f : HoverHeight, dt * (down ? 5f : 2.2f));
        Settle();
        switch (Current)
        {
            case Mode.Idle:
                Steer(Vector3.Zero, 0f, dt);
                Play("Idle", .2f);
                if (Sees(SightRange, 4f)) Provoke();
                break;
            case Mode.Drift: Drift(dt); break;
            case Mode.Aim:
                Steer(Vector3.Zero, 0f, dt, 6f);
                Face(ToHero, dt, 9f);
                Play("Aim", .15f);
                if (!HeroAlive) Enter(Mode.Idle);
                else if (StateTime >= AimLength)
                {
                    _shot = false;
                    Enter(Mode.Shoot);
                    Play("Shoot", .04f, true);
                }
                break;
            case Mode.Shoot:
                Steer(-Facing, StateTime < .25f ? 1.6f : 0f, dt);
                if (!_shot && StateTime >= ShotAt)
                {
                    _shot = true;
                    Say("whistler_shoot");
                    WindOrb.Fire(this, LockPoint + Facing * .7f + Vector3.Down * .1f, Hero.GlobalPosition + Vector3.Up * 1.05f, OrbSpeed);
                }
                if (StateTime > ShootLength)
                {
                    _cooldown = Rng.RandfRange(1.4f, 2.6f);
                    Enter(Mode.Drift);
                }
                break;
            case Mode.Stagger:
                Steer(Vector3.Zero, 0f, dt, 7f);
                if (StateTime > HitLength) Enter(Mode.Drift);
                break;
            case Mode.Dazed:
                Steer(Vector3.Zero, 0f, dt, 6f);
                Play("Dazed", .12f);
                if (StateTime > DazedTime)
                {
                    _cooldown = 1f;
                    Enter(Mode.Drift);
                }
                break;
        }
    }

    private void Drift(float dt)
    {
        if (!HeroAlive) { Enter(Mode.Idle); return; }
        var to = ToHero;
        float dist = to.Length();
        _circleLeft -= dt;
        if (_circleLeft <= 0f || IsOnWall() && _circleLeft < 1.2f)
        {
            _circle = -_circle;
            _circleLeft = Rng.RandfRange(1.6f, 3.2f);
        }
        var side = to.Normalized().Cross(Vector3.Up) * _circle;
        var way = dist < 4.6f ? side * .5f - to.Normalized() : dist > 9f ? to.Normalized() + side * .4f : side;
        var home = Flat(Home - GlobalPosition);
        if (home.Length() > Leash) way = home.Normalized() + side * .3f;
        Steer(way, Speed, dt, 7f);
        Face(to, dt, 6f);
        Play("Idle", .2f);
        ulong now = Engine.GetPhysicsFrames();
        bool turn = now > _lastShot + 70 || now < _lastShot;
        if (_cooldown <= 0f && turn && Sees(SightRange, 1f))
        {
            _lastShot = now;
            Enter(Mode.Aim);
            Say("whistler_inhale");
        }
    }

    public override bool TakeHit(in HitInfo hit)
    {
        if (Fallen) return false;
        bool dead = Hurt(hit.Damage, hit.Heavy, _hover + .6f);
        Velocity = hit.Direction * hit.Knockback * .9f;
        if (dead)
        {
            Enter(Mode.Dead);
            Play("Death", .05f, true);
            Say("whistler_death");
            VaultKit.Shatter(GetParent(), LockPoint, VaultKit.Breath, 20, 4f, true);
            return true;
        }
        Say("whistler_hurt");
        if (hit.Reflected || hit.Heavy) Enter(Mode.Dazed);
        else if (Current != Mode.Dazed)
        {
            Enter(Mode.Stagger);
            Play("Hit", .05f, true);
        }
        return true;
    }
}
