using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.Combat;

/// <summary>
/// First enemy: a slow, heavy bark-and-moss brute with a stone club.
/// Idles and wanders near home, notices the hero by sight cone or proximity, roars,
/// chases and attacks with a long telegraphed overhead smash (super armor during the swing).
/// Clip timings come from art/blender/build_enemy.py.
/// </summary>
public partial class Gnarl : CharacterBody3D, IHittable, ILockable, IHasHealth, IProvokable
{
    public enum Mode { Idle, Wander, Alert, Chase, Attack, Recover, Stagger, Return, Dead }

    [Export] public int MaxHealth { get; set; } = 8;
    [Export] public float SightRange = 11f;
    [Export] public float SightAngleDegrees = 130f;
    [Export] public float NoticeRange = 4.5f;
    [Export] public float LoseRange = 20f;
    [Export] public float LeashRange = 24f;
    [Export] public float AttackRange = 2.3f;
    [Export] public float WalkSpeed = 1.2f;
    [Export] public float RunSpeed = 3.4f;
    [Export] public float TurnSharpness = 6f;
    [Export] public float Gravity = 24f;
    [Export] public float AttackCooldown = 1.3f;
    [Export] public float WanderRadius = 4f;
    /// <summary>Seconds until it returns after dying. Zero or less: it stays dead and is removed.</summary>
    [Export] public float RespawnDelay = 8f;
    [Export] public int Damage = 1;
    [Export] public float Knockback = 7f;

    // Clip timings (seconds) from build_enemy.py.
    private const float AlertLength = 30f / 30f;
    private const float AttackTrackUntil = 14f / 30f;   // keeps turning to the hero during the wind-up
    private const float AttackHitStart = 20f / 30f;
    private const float AttackHitEnd = 23f / 30f;
    private const float AttackImpact = 22f / 30f;       // club head hits the ground
    private const float AttackLength = 42f / 30f;
    private const float SwingSoundAt = 13f / 30f;       // its loudest moment falls on the smash
    private const float HitLength = 16f / 30f;
    private const float WalkAnimSpeed = 1.2f;
    private const float RunAnimSpeed = 3.4f;

    public Mode Current { get; private set; } = Mode.Idle;
    public int Health { get; private set; }
    public Vector3 LockPoint => GlobalPosition + Vector3.Up * 1.05f;
    public bool CanLock => Current != Mode.Dead;
    public bool Hostile => Current is Mode.Alert or Mode.Chase or Mode.Attack or Mode.Recover or Mode.Stagger;
    public Vector3 HealthBarPoint => GlobalPosition + Vector3.Up * 1.95f;
    public Vector3 Facing => new(-Mathf.Sin(_yaw), 0, -Mathf.Cos(_yaw));

    private Node3D _visual;
    private AnimationPlayer _anim;
    private string _clip = "";
    private PlayerController _player;
    private Vector3 _home;
    private float _yaw;
    private float _modeTime;
    private float _cooldown;
    private float _idleWait;
    private bool _hitPlayer, _impactDone;
    private Vector3 _wanderTarget;
    private uint _layer, _mask;
    private Footfall _gait;
    private readonly RandomNumberGenerator _rng = new();

    /// <summary>Only one Gnarl swings at a time; the others circle and wait their turn.</summary>
    private static Gnarl _attacker;

    public override void _Ready()
    {
        _visual = GetNode<Node3D>("Visual");
        _anim = _visual.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        foreach (var name in _anim.GetAnimationList())
            _anim.GetAnimation(name).LoopMode = name == "Idle" || name == "Guard" || name == "Walk" || name == "Run"
                ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None;
        ToonMaterials.ApplyCreature(_visual, 0.006f, "Glow");

        _home = GlobalPosition;
        _yaw = Rotation.Y;
        Rotation = Vector3.Zero;
        Health = MaxHealth;
        _layer = CollisionLayer;
        _mask = CollisionMask;
        if (OS.GetCmdlineUserArgs().Contains("--demo"))
            _rng.Seed = Name.ToString().EndsWith("1") ? 36UL : 38UL;
        else
            _rng.Randomize();
        _idleWait = _rng.RandfRange(1f, 3f);
        AddToGroup("enemies");
        AddToGroup("lockable");
        AddToGroup("hittable");
        Play("Idle", 0f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _player ??= GetTree().GetFirstNodeInGroup("player") as PlayerController;
        _modeTime += dt;
        _cooldown -= dt;

        switch (Current)
        {
            case Mode.Idle: TickIdle(dt); break;
            case Mode.Wander: TickWander(dt); break;
            case Mode.Alert: TickAlert(dt); break;
            case Mode.Chase: TickChase(dt); break;
            case Mode.Attack: TickAttack(dt); break;
            case Mode.Recover: TickRecover(dt); break;
            case Mode.Stagger: TickStagger(dt); break;
            case Mode.Return: TickReturn(dt); break;
            case Mode.Dead: TickDead(dt); break;
        }

        var v = Velocity;
        v.Y = IsOnFloor() && v.Y <= 0f ? 0f : v.Y - Gravity * dt;
        Velocity = v;
        MoveAndSlide();
        _visual.Rotation = new Vector3(0, _yaw, 0);
        if (_gait.Lands(_clip, (float)(_anim.CurrentAnimationPosition / _anim.CurrentAnimationLength)) && _clip is "Walk" or "Run")
            Sfx.Play("gnarl_step", GlobalPosition, _clip == "Run" ? 0f : -6f);
    }

    // ---- modes ---------------------------------------------------------------------------
    private void TickIdle(float dt)
    {
        Steer(Vector3.Zero, 0f, dt);
        Play("Idle");
        if (Notices()) { BeginAlert(); return; }
        _idleWait -= dt;
        if (_idleWait <= 0f)
        {
            float a = _rng.RandfRange(0, Mathf.Tau);
            _wanderTarget = _home + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * _rng.RandfRange(1f, WanderRadius);
            SetMode(Mode.Wander);
        }
    }

    private void TickWander(float dt)
    {
        var to = Flat(_wanderTarget - GlobalPosition);
        Steer(to, WalkSpeed, dt);
        Face(to, dt, TurnSharpness * 0.6f);
        PlayMove(WalkSpeed);
        if (Notices()) { BeginAlert(); return; }
        if (to.Length() < 0.4f || _modeTime > 6f)
            GoIdle();
    }

    private void BeginAlert()
    {
        SetMode(Mode.Alert);
        Play("Alert", 0.15f, true);
        Sfx.Play("gnarl_roar", LockPoint);
    }

    private void TickAlert(float dt)
    {
        Steer(Vector3.Zero, 0f, dt);
        Face(ToPlayer(), dt, TurnSharpness);
        if (_modeTime >= AlertLength)
            SetMode(Mode.Chase);
    }

    private void TickChase(float dt)
    {
        if (!PlayerAlive()) { SetMode(Mode.Return); return; }
        var to = ToPlayer();
        float dist = to.Length();
        if (dist > LoseRange || Flat(GlobalPosition - _home).Length() > LeashRange) { SetMode(Mode.Return); return; }
        if (dist <= AttackRange)
        {
            Steer(Vector3.Zero, 0f, dt);
            Face(to, dt, TurnSharpness);
            bool turnFree = _attacker == null || _attacker == this || !IsInstanceValid(_attacker)
                            || _attacker.Current != Mode.Attack;
            if (_cooldown <= 0f && turnFree && Facing.AngleTo(to.Normalized()) < Mathf.DegToRad(30f))
                StartAttack();
            else
                Play("Guard", .18f);
            return;
        }
        var way = Around(to / dist, dt);
        Steer(way, RunSpeed, dt);
        Face(way, dt, TurnSharpness);
        PlayMove(RunSpeed);
    }

    private float _detour, _side = 1f, _sideFor, _watch;
    private Vector3 _mark;

    /// <summary>
    /// Past a tree, a rock or a tent in the way: along it for a moment, and on the same side until it is
    /// behind. Whoever gets nowhere like that, in a corner between two things, tries the other side.
    /// </summary>
    private Vector3 Around(Vector3 way, float dt)
    {
        _detour -= dt;
        _sideFor -= dt;
        if ((_watch -= dt) <= 0f)
        {
            if (_sideFor > 0f && Flat(GlobalPosition - _mark).Length() < .7f) (_side, _detour, _sideFor) = (-_side, 1.5f, 4f);
            (_watch, _mark) = (.9f, GlobalPosition);
        }
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            var hit = GetSlideCollision(i);
            var normal = Flat(hit.GetNormal());
            if (hit.GetCollider() is CharacterBody3D || normal.Length() < .7f || way.Dot(normal.Normalized()) > -.35f) continue;
            if (_sideFor <= 0f)
            {
                // Whichever side leads more towards the hero.
                float lean = way.Dot(normal.Cross(Vector3.Up));
                _side = Mathf.Abs(lean) > .15f ? Mathf.Sign(lean) : _rng.Randf() < .5f ? -1f : 1f;
                (_watch, _mark) = (.9f, GlobalPosition);
            }
            _sideFor = 3f;
            _detour = Mathf.Max(_detour, .45f);
            break;
        }
        return _detour > 0f ? way.Rotated(Vector3.Up, -_side * 1.35f) : way;
    }

    private void StartAttack()
    {
        SetMode(Mode.Attack);
        _attacker = this;
        _hitPlayer = false;
        _impactDone = false;
        Play("Attack", 0.12f, true);
    }

    private void TickAttack(float dt)
    {
        float t = _modeTime;
        // Match the .39 m weight transfer under the stamping foot.
        float lunge = .39f * (Mathf.SmoothStep(AttackTrackUntil, AttackImpact, t)
                            - Mathf.SmoothStep(AttackTrackUntil, AttackImpact, t - dt)) / dt;
        Steer(Facing, lunge, dt, 36f);
        if (t < AttackTrackUntil && PlayerAlive())
            Face(ToPlayer(), dt, TurnSharpness * 0.8f);

        if (!_hitPlayer && t >= AttackHitStart && t <= AttackHitEnd && PlayerAlive())
        {
            var center = GlobalPosition + Facing * 1.35f;
            var d = Flat(_player.GlobalPosition - center);
            if (d.Length() < 1.25f + 0.3f && Mathf.Abs(_player.GlobalPosition.Y - GlobalPosition.Y) < 1.3f)
            {
                _hitPlayer = true;
                _player.ReceiveHit(new HitInfo
                {
                    Source = this, Origin = GlobalPosition, Direction = Facing, Damage = Damage,
                    Knockback = Knockback, Heavy = true,
                });
            }
        }
        if (t >= SwingSoundAt && t - dt < SwingSoundAt) Sfx.Play("gnarl_swing", LockPoint);
        if (!_impactDone && t >= AttackImpact)
        {
            _impactDone = true;
            var head = GlobalPosition + Facing * 1.35f;
            Sfx.Play("gnarl_club", head);
            Fx.Dust(GetParent(), new Vector3(head.X, GlobalPosition.Y + 0.03f, head.Z), 1.1f);
            if (_player != null)
            {
                float near = _player.GlobalPosition.DistanceTo(head);
                if (near < 7f)
                    _player.Rumble(0.12f * (1f - near / 7f) + 0.03f);
            }
        }
        if (t >= AttackLength)
        {
            _cooldown = AttackCooldown;
            SetMode(Mode.Recover);
        }
    }

    private void TickRecover(float dt)
    {
        Steer(Vector3.Zero, 0f, dt);
        Play("Guard", .15f);
        if (PlayerAlive())
            Face(ToPlayer(), dt, TurnSharpness * 0.5f);
        if (_modeTime > 0.45f)
            SetMode(Mode.Chase);
    }

    private void TickStagger(float dt)
    {
        Steer(Vector3.Zero, 0f, dt, 8f);
        if (_modeTime > .12f && PlayerAlive())
            Face(ToPlayer(), dt, TurnSharpness);
        if (_modeTime > HitLength + 0.08f)
            SetMode(Mode.Chase);
    }

    private void TickReturn(float dt)
    {
        var to = Flat(_home - GlobalPosition);
        Steer(to, WalkSpeed, dt);
        Face(to, dt, TurnSharpness * 0.6f);
        PlayMove(WalkSpeed);
        if (Notices() && _modeTime > 1.5f) { BeginAlert(); return; }
        if (to.Length() < 0.5f)
            GoIdle();
    }

    private void TickDead(float dt)
    {
        Steer(Vector3.Zero, 0f, dt, 6f);
        if (_modeTime > 3.5f)
            _visual.Position = new Vector3(0, Mathf.Max(-0.9f, _visual.Position.Y - dt * 0.45f), 0);
        if (_modeTime > 6f)
            _visual.Visible = false;
        if (RespawnDelay <= 0f && _modeTime > 6f)
            QueueFree();
        else if (RespawnDelay > 0f && _modeTime > RespawnDelay)
            Respawn();
    }

    /// <summary>Skip noticing the hero: roar and give chase.</summary>
    public void Provoke()
    {
        if (Current is Mode.Idle or Mode.Wander or Mode.Return)
            BeginAlert();
    }

    private void GoIdle()
    {
        _idleWait = _rng.RandfRange(2f, 4f);
        SetMode(Mode.Idle);
    }

    private void SetMode(Mode mode)
    {
        Current = mode;
        _modeTime = 0f;
    }

    // ---- hits ----------------------------------------------------------------------------
    public bool TakeHit(in HitInfo hit)
    {
        if (Current == Mode.Dead)
            return false;
        Health -= hit.Damage;
        Fx.Flash(_visual);
        Fx.DamageNumber(this, hit.Damage, hit.Heavy, 1.9f);
        if (Health <= 0)
        {
            Die();
            return true;
        }
        Sfx.Play("gnarl_hurt", LockPoint);
        // The committed smash shrugs off light hits.
        bool armored = Current == Mode.Attack && _modeTime >= AttackTrackUntil - .02f && _modeTime < AttackImpact + 0.05f;
        if (!armored || hit.Heavy)
        {
            SetMode(Mode.Stagger);
            Velocity = hit.Direction * hit.Knockback * 0.6f;
            Play("Hit", .075f, true);
        }
        return true;
    }

    private void Die()
    {
        SetMode(Mode.Dead);
        Health = 0;
        CollisionLayer = 0;
        CollisionMask = Layers.World;
        Play("Death", 0.08f, true);
        Sfx.Play("gnarl_death", LockPoint);
        if (GD.Randf() < .4f) World.Forage.Lay(GetParent().GetParent() ?? GetParent(), "jerky", GlobalPosition);
    }

    private void Respawn()
    {
        GlobalPosition = _home;
        Velocity = Vector3.Zero;
        Health = MaxHealth;
        CollisionLayer = _layer;
        CollisionMask = _mask;
        _visual.Position = Vector3.Zero;
        _visual.Visible = true;
        _visual.Scale = Vector3.One * 0.05f;
        CreateTween().TweenProperty(_visual, "scale", Vector3.One, 0.45f)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        ResetPhysicsInterpolation();
        GoIdle();
        Play("Idle", 0f, true);
    }

    // ---- perception and steering ---------------------------------------------------------
    private bool PlayerAlive() => _player != null && _player.Hearts > 0;

    private Vector3 ToPlayer() => _player == null ? Vector3.Zero : Flat(_player.GlobalPosition - GlobalPosition);

    private bool Notices()
    {
        if (!PlayerAlive())
            return false;
        var to = ToPlayer();
        float dist = to.Length();
        if (dist < NoticeRange)
            return true;
        if (dist > SightRange || Facing.AngleTo(to / dist) > Mathf.DegToRad(SightAngleDegrees * 0.5f))
            return false;
        var ray = PhysicsRayQueryParameters3D.Create(GlobalPosition + Vector3.Up * 1.3f,
            _player.GlobalPosition + Vector3.Up * 1.2f, Layers.World, new() { GetRid() });
        return GetWorld3D().DirectSpaceState.IntersectRay(ray).Count == 0;
    }

    private void Steer(Vector3 direction, float speed, float dt, float accel = 12f)
    {
        var want = direction.LengthSquared() > 1e-4f ? direction.Normalized() * speed : Vector3.Zero;
        // Keep a little space between Gnarls so they do not stack up on the hero.
        foreach (var node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node == this || node is not Node3D other)
                continue;
            var away = Flat(GlobalPosition - other.GlobalPosition);
            float d = away.Length();
            if (d > 0.01f && d < 1.6f)
                want += away / d * (1.6f - d) * 2f;
        }
        want = World.Water.Ashore(this, want);
        var flat = new Vector3(Velocity.X, 0, Velocity.Z).MoveToward(want, accel * dt);
        Velocity = new Vector3(flat.X, Velocity.Y, flat.Z);
    }

    private void Face(Vector3 direction, float dt, float sharpness)
    {
        if (direction.LengthSquared() < 1e-4f)
            return;
        _yaw = Mathf.LerpAngle(_yaw, Mathf.Atan2(-direction.X, -direction.Z), 1f - Mathf.Exp(-sharpness * dt));
    }

    private static Vector3 Flat(Vector3 v) => new(v.X, 0, v.Z);

    // ---- animation -----------------------------------------------------------------------
    private void Play(string clip, float blend = 0.2f, bool restart = false, float speed = 1f)
    {
        _anim.SpeedScale = speed;
        if (_clip == clip && _anim.IsPlaying() && !restart)
            return;
        bool same = _clip == clip;
        bool moving = (_clip is "Walk" or "Run") && (clip is "Walk" or "Run");
        double phase = moving && _anim.CurrentAnimationLength > 0
            ? _anim.CurrentAnimationPosition / _anim.CurrentAnimationLength : 0;
        _clip = clip;
        _anim.Play(clip, blend);
        if (same || restart || moving)
            _anim.Seek(phase * _anim.GetAnimation(clip).Length, true);
    }

    private void PlayMove(float authoredSpeed)
    {
        float hs = Flat(Velocity).Length();
        if (hs < 0.25f)
        {
            Play("Idle", 0.25f);
            return;
        }
        bool run = hs > (WalkSpeed + RunSpeed) * 0.5f;
        Play(run ? "Run" : "Walk", 0.145f, false, Mathf.Clamp(hs / (run ? RunAnimSpeed : WalkAnimSpeed), 0.2f, 1.9f));
    }
}
