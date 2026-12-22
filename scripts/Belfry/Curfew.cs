using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>
/// The Last Bell. It has tolled every evening for a thousand years and will not let one end.
/// Only its tongue can be hurt, and each act hides it in another way:
///   0  its hands: crack a resting hand with the greatsword, then cut the chain with an axe;
///      without hands the bell falls,
///   1  its ears: shut the three listening gongs with arrows or returned orbs, then the tongue
///      hangs low; the vents carry the hero up to plunge on it,
///   2  its rage: the bell spins over the roof like a top; a weapon called home from beyond it
///      goes through the bronze and brings it down.
/// The node is the middle of the bell's mouth. Timings: art/blender/build_belfry_creatures.py.
/// </summary>
public partial class Curfew : Boss
{
    public enum Mode { Asleep, Wake, Watch, Toll, Call, Crash, Fallen, Rise, Bare, Drop, Spin, Halt, Dead }

    /// <summary>The act ends when its health falls to this.</summary>
    private static readonly int[] ActEnds = { 40, 18, 0 };

    private const float WakeLength = 110f / 30f, HowlFrom = 62f / 30f, HowlTo = 92f / 30f, TollA = 22f / 30f, TollB = 42f / 30f, TollLength = 2f, CallFrom = 12f / 30f, CallTo = 34f / 30f, CallLength = 46f / 30f,
        CrashHit = 16f / 30f, CrashLength = 40f / 30f, RiseLength = 44f / 30f, HurtLength = 14f / 30f, DeathHit = 78f / 30f;

    public Mode Current { get; private set; } = Mode.Asleep;
    /// <summary>0 hands, 1 ears, 2 rage.</summary>
    public int Act { get; private set; }
    public override int Stage => Act;
    public override string Title => "Curfew";
    public override string Epithet => "The Last Bell";
    public override string Theme => "curfew";
    public override (string, string) Farewell => ("The Evening Ends", "Over the highlands the sun comes up, a thousand years late.");
    public override float DeathTime => 5.6f;
    public override bool Asleep => Current == Mode.Asleep;
    public override bool Waking => Current == Mode.Wake;
    public override bool CanLock => base.CanLock && !_heart.Bare;
    public override Vector3 LockPoint => GlobalPosition + Vector3.Up * 2.6f + Facing * 1.2f;
    public override Vector3 HealthBarPoint => GlobalPosition + Vector3.Up * 7f;
    protected override string[] LoopingClips => Loops;

    internal float Clock { get; private set; }
    internal float HeadYaw => Yaw;
    internal float Ground => base.Floor.Y;
    internal new Vector3 Floor => base.Floor;
    internal PlayerController Prey => HeroAlive ? Hero : null;
    internal bool Hurried => _hands.Any(h => h.Cut);
    /// <summary>Where the cord of the tongue is tied, in the bell's space.</summary>
    internal Vector3 Root => Lying ? new Vector3(0, 2.3f, 2.6f) : Vector3.Up * 3f;
    internal Vector3 Shoulder(float side) => GlobalPosition + Vector3.Up * 3.35f + Facing.Cross(Vector3.Up) * side * 1.95f;
    public IReadOnlyList<CurfewHand> Hands => _hands;
    public IReadOnlyList<CurfewEar> Ears => _ears;
    public CurfewHeart Heart => _heart;
    private bool Lying => Current is Mode.Crash or Mode.Fallen;

    private static readonly string[] Loops = { "Idle", "Fallen", "Spin" };
    private readonly CurfewHand[] _hands = new CurfewHand[2];
    private readonly CurfewEar[] _ears = new CurfewEar[3];
    private readonly HashSet<string> _told = new();
    private CurfewHeart _heart;
    private CollisionShape3D _shape;
    private Node3D _tether;
    private SoundLoop _whirl;
    private float _rest, _flinchUntil, _wound, _openFor, _spun, _orbIn;
    private int _turn, _next, _orbs, _beats;
    private Vector3 _way = Vector3.Back;

    public override void _Ready()
    {
        base._Ready();
        Gravity = 0f;
        MotionMode = MotionModeEnum.Floating;
        CollisionMask = Layers.World;
        _shape = GetNode<CollisionShape3D>("Collision");
        AddChild(_heart = new CurfewHeart { Bell = this });
        _heart.Rest = Vector3.Up * 1.4f;
        for (int i = 0; i < 2; i++) AddChild(_hands[i] = new CurfewHand { Bell = this, Side = i == 0 ? 1f : -1f, ProcessMode = ProcessModeEnum.Disabled, Visible = false });
        for (int i = 0; i < 3; i++) AddChild(_ears[i] = new CurfewEar { Bell = this, Index = i });
        // It hangs from a chain that goes up into the clouds.
        AddChild(_tether = new Node3D { Position = Vector3.Up * 5.9f });
        for (int i = 0; i < 40; i++) VaultKit.Make("Chain", _tether, Vector3.Up * i * .75f, i * Mathf.Pi / 2f).Scale = Vector3.One * 1.6f;
        _whirl = SoundLoop.On(this, "curfew_spin", 0f, Vector3.Up * 2f, .4f);
        Play("Wake", 0f, true, 0f);
    }

    private void Enter(Mode mode)
    {
        Current = mode;
        StateTime = 0f;
        _beats = 0;
        _whirl.Level = mode == Mode.Spin ? 1f : 0f;
        // Standing it is a bell, lying it is a barrel behind its own mouth.
        _shape.Rotation = new Vector3(Lying ? Mathf.Pi / 2f : 0f, 0, 0);
        _shape.Position = Lying ? new Basis(Vector3.Up, Yaw) * new Vector3(0, 2.42f, 2.6f) : Vector3.Up * 2.42f;
        if (mode is not (Mode.Spin or Mode.Halt)) CollisionLayer = Layers.Hittable;
    }

    /// <summary>On the floor it is a wall, but only once the hero is clear of it: he must not be squeezed through the roof.</summary>
    private void Harden()
    {
        if (Current is not (Mode.Fallen or Mode.Spin or Mode.Halt) || Hero == null) return;
        var at = ToHero.Rotated(Vector3.Up, -Yaw);
        bool clear = Lying ? Mathf.Abs(at.X) > 2.9f || at.Z < .5f || at.Z > 5.4f : at.Length() > 2.9f;
        if (clear) CollisionLayer = Layers.Hittable | Layers.Enemy;
    }

    internal void Tell(string text)
    {
        if (_told.Add(text)) DungeonDirector.Hud(this)?.Whisper(text);
    }

    public override void Provoke()
    {
        if (Current != Mode.Asleep) return;
        Enter(Mode.Wake);
        Play("Wake", 0f, true);
        Say("curfew_wake");
        var drop = CreateTween();
        drop.TweenInterval(1.3f);
        drop.TweenProperty(_tether, "position:y", 60f, 1.2f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        drop.TweenCallback(Callable.From(_tether.QueueFree));
    }

    protected override void Think(float dt)
    {
        Clock += dt;
        _wound -= dt;
        switch (Current)
        {
            case Mode.Asleep: Velocity = Vector3.Zero; break;
            case Mode.Wake: Wake(dt); break;
            case Mode.Watch: Watch(dt); break;
            case Mode.Toll: Toll(dt); break;
            case Mode.Call: Call(dt); break;
            case Mode.Crash: Crash(dt); break;
            case Mode.Fallen:
                Velocity = Vector3.Zero;
                if (Clip != "Hurt" || StateTime > _flinchUntil) Play("Fallen", .15f);
                if (StateTime > _openFor) GetUp();
                break;
            case Mode.Rise:
                Fly(Station, 7f, dt);
                if (StateTime < RiseLength) break;
                if (Act == 0) Listen();
                else if (Act == 2) Drop();
                else Rest(.5f);
                break;
            case Mode.Bare: Dangle(dt); break;
            case Mode.Drop:
                Velocity = Vector3.Down * Mathf.Min(24f, 6f + StateTime * 60f);
                if (GlobalPosition.Y > Ground + .12f) break;
                GlobalPosition = GlobalPosition with { Y = Ground + .1f };
                Velocity = Vector3.Zero;
                Pound(GlobalPosition, 16f);
                Enter(Mode.Spin);
                _spun = 0f;
                _way = ToHero.LengthSquared() > .01f ? ToHero.Normalized() : Vector3.Back;
                break;
            case Mode.Spin: Spin(dt); break;
            case Mode.Halt:
                Velocity = Vector3.Zero;
                Play("Toll", .2f, false, 1.25f);
                Beat(TollA / 1.25f, TollB / 1.25f);
                if (StateTime > TollLength / 1.25f)
                {
                    Enter(Mode.Spin);
                    _way = ToHero.LengthSquared() > .01f ? ToHero.Normalized() : _way;
                }
                break;
            case Mode.Dead: Die(dt); break;
        }
        _shape.Rotation = _shape.Rotation with { Y = Yaw };
        Harden();
    }

    // ---- moving ---------------------------------------------------------------------------
    private Vector3 Station => Act switch
    {
        0 => Floor + new Vector3(0, 3.6f + .3f * Mathf.Sin(Clock * .8f), -8.5f),
        _ => Floor + new Vector3(1.6f * Mathf.Sin(Clock * .31f), 5f + .4f * Mathf.Sin(Clock * .7f), 1.6f * Mathf.Cos(Clock * .31f)),
    };

    private void Fly(Vector3 to, float speed, float dt) => Velocity = Velocity.MoveToward(((to - GlobalPosition) * 1.8f).LimitLength(speed), 14f * dt);

    private void Rest(float seconds)
    {
        _rest = seconds;
        Enter(Mode.Watch);
    }

    private void Wake(float dt)
    {
        Velocity = Vector3.Zero;
        Face(ToHero, dt, StateTime > 1.2f ? 2f : 0f);
        if (_beats == 0 && StateTime > HowlFrom)
        {
            _beats = 1;
            Hero?.Rumble(.4f);
            foreach (var hand in _hands)
            {
                hand.ProcessMode = ProcessModeEnum.Inherit;
                hand.Visible = true;
                VaultKit.Shatter(GetParent(), hand.GlobalPosition, Hour.Midnight.Tint(), 30, 5f, true);
            }
        }
        if (StateTime is > HowlFrom and < HowlTo && HeroAlive) Hero.AddWind(ToHero.Normalized() * 2.6f);
        if (StateTime > WakeLength) Rest(.8f);
    }

    // ---- choosing -------------------------------------------------------------------------
    private void Watch(float dt)
    {
        Fly(Station, 5f, dt);
        Face(ToHero, dt, Act == 0 ? 1.3f : 2f);
        Play("Idle", .3f);
        _rest -= dt;
        if (!HeroAlive || _rest > 0f) return;
        _turn++;
        if (Act == 0)
        {
            var hand = _hands[_next = 1 - _next];
            if (hand.Cut) hand = _hands[_next = 1 - _next];
            if (_turn % 4 == 0) { Ring(); return; }
            // One at a time while it has two, without a break when only one is left.
            if (_hands.Any(h => !h.Cut && !h.Waiting)) { _turn--; return; }
            if (_turn % 4 == 3) hand.Sweep();
            else hand.Slam(Hurried);
            _rest = Hurried ? .6f : 1.2f;
            return;
        }
        if (_turn % 2 == 0) Ring();
        else
        {
            _orbs = 5;
            _orbIn = 0f;
            Enter(Mode.Call);
            Play("Call", .15f, true);
        }
    }

    private void Ring()
    {
        Enter(Mode.Toll);
        Play("Toll", .15f, true);
    }

    private void Toll(float dt)
    {
        Fly(Station, 4f, dt);
        Beat(TollA, TollB);
        if (StateTime > TollLength) Rest(Act == 0 ? .8f : 1.4f);
    }

    /// <summary>Both ends of the swing send a ring over the roof.</summary>
    private void Beat(float a, float b)
    {
        if (_beats >= 2 || StateTime < (_beats == 0 ? a : b)) return;
        _beats++;
        Wave(GlobalPosition with { Y = Ground }, 20f, Act == 0 ? 10f : 11.5f);
        Say("curfew_toll", 0f, _beats == 1 ? 1f : .94f);
        Hero?.Rumble(.24f);
    }

    private void Call(float dt)
    {
        Fly(Station, 3f, dt);
        Face(ToHero, dt, 3f);
        if (_beats == 0 && StateTime > CallFrom)
        {
            _beats = 1;
            Say("curfew_call");
        }
        // A fan of orbs, one after the other from left to right.
        _orbIn -= dt;
        if (StateTime is > CallFrom and < CallTo + .1f && _orbs > 0 && _orbIn <= 0f && HeroAlive)
        {
            _orbs--;
            _orbIn = .14f;
            var from = GlobalPosition + Facing * 2.2f + Vector3.Up * 1.4f;
            var aim = Hero.GlobalPosition + Vector3.Up * 1.05f - from;
            WindOrb.Fire(this, from, from + aim.Rotated(Vector3.Up, (_orbs - 2) * .2f), 10.5f);
        }
        if (StateTime > CallLength) Rest(1.5f);
    }

    // ---- act 0: hands ----------------------------------------------------------------------
    /// <summary>A fist lands.</summary>
    internal void Pound(Vector3 at, float reach = 7.5f)
    {
        Smite(at, 1.75f, 9f, Flat((Hero?.GlobalPosition ?? at) - at).Normalized());
        Wave(at with { Y = Ground }, reach, 9f);
        Fx.Dust(GetParent(), at with { Y = Ground + .05f }, 2.2f);
        Sfx.Play("curfew_fist", at);
        Hero?.Rumble(.26f);
    }

    /// <summary>A flat hand passes over the floor. Low enough to jump.</summary>
    internal void Brush(Vector3 at, Vector3 way)
    {
        if (_wound <= 0f && Smite(at, 1.02f, 10f, way) != Blow.Missed) _wound = 1f;
    }

    /// <summary>Three acts are long: a wounded hero finds a heart where the bell has lost something.</summary>
    internal void Comfort(Vector3 at)
    {
        if (Hero != null && Hero.Hearts < Hero.MaxHearts) Pickup.Drop(GetParent(), at with { Y = Ground });
    }

    internal void HandLost()
    {
        Hurt(5, true, 6f);
        Say("curfew_hurt");
        Hero?.Rumble(.3f);
        if (_hands.All(h => h.Cut)) Fall(9f);
    }

    // ---- lying ----------------------------------------------------------------------------
    private void Fall(float open)
    {
        _openFor = open;
        foreach (var ear in _ears) if (ear.Abroad) ear.Send(false);
        // The mouth has to face the hero, or there is nothing to hit.
        if (HeroAlive) Yaw = Mathf.Atan2(-ToHero.X, -ToHero.Z);
        Enter(Mode.Crash);
        Play("Crash", .1f, true);
        Say("curfew_hurt", 2f, .8f);
    }

    private void Crash(float dt)
    {
        float left = GlobalPosition.Y - Ground;
        Velocity = left > .02f ? Vector3.Down * Mathf.Min(left / dt, 4f + StateTime * 40f) : Vector3.Zero;
        if (_beats == 0 && StateTime > CrashHit && left < .1f)
        {
            _beats = 1;
            Say("curfew_crash");
            Hero?.Rumble(.45f);
            Fx.Dust(GetParent(), GlobalPosition with { Y = Ground }, 3f);
            Wave(GlobalPosition with { Y = Ground }, 9f, 9f);
        }
        _heart.Rest = new Vector3(0, 1.5f, -.9f);
        if (StateTime < CrashLength || left > .1f) return;
        Enter(Mode.Fallen);
        _heart.Show(true);
        Tell("Its tongue lies bare!");
    }

    private void GetUp()
    {
        _heart.Show(false);
        _heart.Rest = Vector3.Up * 1.4f;
        Enter(Mode.Rise);
        Play("Rise", .12f, true);
        Say("curfew_call", -2f, .8f);
        if (HeroAlive && ToHero.Length() < 4.5f && !Hero.Evading) Hero.Launch(ToHero.Normalized() * 8f + Vector3.Up * 5f);
    }

    // ---- act 1: ears ----------------------------------------------------------------------
    private void Listen()
    {
        Act = 1;
        foreach (var ear in _ears) ear.Send(true);
        Say("curfew_call");
        Tell("Three gongs circle the bell and listen. While one of them hears you, it keeps its tongue in.");
        Rest(1.6f);
    }

    internal void EarShut()
    {
        if (Act != 1 || Current is Mode.Bare or Mode.Dead || !_ears.All(e => e.Shut)) return;
        // Deaf: the tongue drops out of its mouth.
        Enter(Mode.Bare);
        Say("curfew_hurt", 0f, .9f);
        WakeVents(16f);
        Hero?.Rumble(.2f);
        Tell("The bell is deaf, and its tongue hangs low. The vents are awake: rise, and fall on it!");
    }

    private void Dangle(float dt)
    {
        const float open = 12f;
        Fly(Floor + Vector3.Up * 5f, 4f, dt);
        Face(ToHero, dt, .5f);
        Play("Idle", .3f, false, .6f);
        _heart.Rest = new Vector3(.8f * Mathf.Sin(StateTime * 1.3f), -2.2f, 0);
        if (!_heart.Bare && StateTime > .7f) _heart.Show(true);
        if (StateTime < open) return;
        Shy();
        foreach (var ear in _ears) ear.Send(true);
        Say("curfew_call");
        Rest(1f);
    }

    private void Shy()
    {
        _heart.Show(false);
        _heart.Rest = Vector3.Up * 1.4f;
    }

    // ---- act 2: rage ----------------------------------------------------------------------
    private void Drop()
    {
        Enter(Mode.Drop);
        Play("Spin", .3f);
        Tell("It comes down and spins. No blow gets through bronze that whirls like this, unless it comes from the far side.");
    }

    private void Spin(float dt)
    {
        Play("Spin", .2f, false, 1.35f);
        _spun += dt;
        float pace = 7.2f * Mathf.SmoothStep(0f, 1f, StateTime);
        if (HeroAlive) _way = _way.Slerp(ToHero.Normalized(), Mathf.Min(1f, dt * .55f)).Normalized();
        // The parapet, and the edge of the roof before it.
        var arm = Flat(GlobalPosition - Floor);
        if (Mathf.Abs(arm.X) > 14.5f && arm.X * _way.X > 0f) Turn(new Vector3(-Mathf.Sign(arm.X), 0, 0));
        if (Mathf.Abs(arm.Z) > 14.5f && arm.Z * _way.Z > 0f) Turn(new Vector3(0, 0, -Mathf.Sign(arm.Z)));
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            var normal = Flat(GetSlideCollision(i).GetNormal());
            if (normal.Length() > .7f && _way.Dot(normal.Normalized()) < -.1f) { Turn(normal.Normalized()); break; }
        }
        Velocity = _way * pace + Vector3.Down * (GlobalPosition.Y > Ground + .12f ? 3f : 0f);
        if (_wound <= 0f && Smite(GlobalPosition + Vector3.Up * .8f, 3.1f, 11f) is var blow && blow != Blow.Missed)
        {
            _wound = 1f;
            // A shield stops the blow, not the bell. It glances off to the other side.
            if (blow == Blow.Guarded) Turn(-ToHero.Normalized());
        }
        if (_spun < 7f) return;
        _spun = 0f;
        Enter(Mode.Halt);
        Play("Toll", .2f, true, 1.25f);
    }

    private void Turn(Vector3 normal)
    {
        _way = _way.Bounce(normal).Normalized();
        var at = GlobalPosition - normal * 2.6f + Vector3.Up;
        Say("curfew_fist", -4f, 1.3f);
        Fx.Sparks(GetParent(), at, true);
        Hero?.Rumble(.12f);
    }

    // ---- wounds ---------------------------------------------------------------------------
    /// <summary>A blow reaches the tongue.</summary>
    internal bool Wound(in HitInfo hit)
    {
        if (Fallen) return false;
        // No act can be skipped, however heavy the blow.
        int damage = hit.Falling ? hit.Damage + 2 : hit.Damage;
        if (Act < 2) damage = Mathf.Clamp(damage, 1, Mathf.Max(1, Health - ActEnds[Act]));
        if (Hurt(damage, hit.Heavy, Lying ? 3f : 0f))
        {
            StartDeath();
            return true;
        }
        Say("curfew_hurt", -2f, 1.1f);
        if (Current == Mode.Fallen)
        {
            _flinchUntil = StateTime + HurtLength;
            Play("Hurt", .05f, true);
        }
        if (Health > ActEnds[Act] || Act >= 2) return true;
        // Enough for this act.
        var side = Facing.Cross(Vector3.Up) * 4f;
        Comfort(GlobalPosition + Facing * 3f + side);
        Comfort(GlobalPosition + Facing * 3f - side);
        if (Act == 0) GetUp();
        else
        {
            Act = 2;
            Shy();
            foreach (var ear in _ears) ear.Send(false);
            Enter(Mode.Rise);
            Play("Rise", .3f, true);
            Say("curfew_call", 2f, 1.1f);
        }
        return true;
    }

    public override bool TakeHit(in HitInfo hit)
    {
        if (Fallen || Current is Mode.Asleep or Mode.Wake || Lying) return false;
        if (Current is Mode.Spin or Mode.Halt && hit.Through(this))
        {
            Hurt(2, true, 6f);
            if (Fallen) { StartDeath(); return true; }
            VaultKit.Shatter(GetParent(), hit.Point, Hour.Midnight.Tint(), 34, 7f, true);
            Fall(6.5f);
            return true;
        }
        if (hit.Reflected && Act == 1 && _ears.FirstOrDefault(e => e.Abroad && !e.Shut) is { } ear)
        {
            // Its own voice thrown back deafens it a little.
            ear.Wince();
            Say("curfew_hurt", -3f, 1.2f);
            return true;
        }
        Glance(hit, Act switch
        {
            0 => "The bell only hums. But its hands lie still after every blow.",
            1 => "The bell only hums. Its ears are not made of the same bronze.",
            _ => "No blow gets through bronze that whirls like this, unless it comes from the far side.",
        }, "tocsin_ring");
        return false;
    }

    private void StartDeath()
    {
        Shy();
        foreach (var hand in _hands) if (!hand.Cut) hand.Visible = false;
        foreach (var ear in _ears) ear.Send(false);
        foreach (var orb in GetTree().GetNodesInGroup("orbs")) orb.QueueFree();
        Enter(Mode.Dead);
        CollisionLayer = 0;
        Play("Death", .1f, true);
        Say("curfew_death");
    }

    private void Die(float dt)
    {
        Velocity = GlobalPosition.Y > Ground + .05f ? Vector3.Down * 2.5f : Vector3.Zero;
        if (_beats == 0 && StateTime > DeathHit)
        {
            _beats = 1;
            Say("curfew_crash", 2f, .85f);
            Hero?.Rumble(.5f);
            Fx.Dust(GetParent(), GlobalPosition with { Y = Ground }, 3f);
            for (int i = 0; i < 4; i++) VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * (1f + i * 1.2f), i % 2 == 0 ? Hour.Midnight.Tint() : Hour.Dawn.Tint(), 40, 8f + 2f * i, true);
            BelfryDirector.Of(this)?.Daybreak();
        }
    }
}
