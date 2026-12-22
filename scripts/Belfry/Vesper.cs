using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>
/// The Evening's Ear: a bat that sleeps under the vault of the roost and fights from the air.
/// Arrows, thrown blades and her own breath bring her down for a while. From half health on she
/// hides behind her wings: ride a vent and fall on her, or call a weapon home through her back.
/// The node is the middle of her body. Timings come from art/blender/build_belfry_creatures.py.
/// </summary>
public partial class Vesper : Boss
{
    public enum Mode { Asleep, Wake, Circle, Aim, Dive, Climb, Spit, Screech, Fall, Grounded, Rise, Dead, Listen }

    [Export] public float Height = 5.4f;
    [Export] public float Ring = 8.5f;
    [Export] public float DiveSpeed = 15f;
    [Export] public float GroundTime = 5.2f;
    [Export] public float VentTime = 9f;
    /// <summary>From half health on she hangs still for this long after a howl, hidden behind her wings: the moment to fall on her.</summary>
    [Export] public float ListenTime = 8f;

    private const float WakeLength = 54f / 30f, DropAt = 14f / 30f, HowlAt = 34f / 30f, SpitAt = 7f / 30f, SpitLength = 20f / 30f, CryFrom = 16f / 30f, CryTo = 38f / 30f, ScreechLength = 48f / 30f,
        RiseAt = 14f / 30f, RiseLength = 28f / 30f, HurtLength = 12f / 30f, LieHeight = .8f;

    public Mode Current { get; private set; } = Mode.Asleep;
    public bool Exposed => Current is Mode.Fall or Mode.Grounded;
    /// <summary>Behind her wings: nothing from the front gets through.</summary>
    public bool Wrapped => Stage > 0 && Current is Mode.Circle or Mode.Climb or Mode.Listen;
    public override string Title => "Vesper";
    public override string Epithet => "The Evening's Ear";
    public override string Theme => "keeper";
    public override (string, string) Farewell => ("The Evening Listens No More", "What she guarded lies in the shrine beyond.");
    public override bool Asleep => Current == Mode.Asleep;
    public override bool Waking => Current == Mode.Wake;
    public override Vector3 LockPoint => GlobalPosition + Vector3.Up * .3f;
    public override Vector3 HealthBarPoint => GlobalPosition + Vector3.Up * 2f;
    protected override string[] LoopingClips => Loops;

    private static readonly string[] Loops = { "Idle", "Glide", "Wrap", "Perch", "Fall", "Dazed" };
    private float _rest, _side = 1f, _shaken, _flinchUntil, _sag, _wound;
    private int _turn, _orbs;
    private bool _done;
    private Vector3 _way;
    private Footfall _beat;
    private SphereShape3D _ball;

    public override void _Ready()
    {
        base._Ready();
        Gravity = 0f;
        MotionMode = MotionModeEnum.Floating;
        var body = GetNode<CollisionShape3D>("Collision");
        body.Shape = _ball = (SphereShape3D)body.Shape.Duplicate();
        Play("Perch", 0f);
    }

    private void Enter(Mode mode)
    {
        Current = mode;
        StateTime = 0f;
        _done = false;
        // Hanging still she is a big bundle of wings, hard to miss from above.
        _ball.Radius = mode == Mode.Listen ? 1.25f : .75f;
    }

    public override void Provoke()
    {
        if (Current != Mode.Asleep) return;
        Enter(Mode.Wake);
        Play("Wake", 0f, true);
    }

    protected override void Think(float dt)
    {
        _wound -= dt;
        _shaken = Mathf.Max(0f, _shaken - dt * .5f);
        _sag = Mathf.MoveToward(_sag, Current is Mode.Grounded or Mode.Dead && !Falling ? -.34f : 0f, dt * 3f);
        Visual.Position = Vector3.Up * _sag;
        if (Clip == "Idle" && _beat.Lands(Clip, ClipPhase, 1)) Sfx.Play("vesper_flap", GlobalPosition);
        switch (Current)
        {
            case Mode.Asleep: Velocity = Vector3.Zero; break;
            case Mode.Wake:
                var drop = Floor + Vector3.Up * Height;
                Velocity = StateTime < DropAt ? Vector3.Zero : ((drop - GlobalPosition) * 3.5f).LimitLength(16f);
                Face(ToHero, dt, StateTime > DropAt ? 5f : 0f);
                if (!_done && StateTime > HowlAt)
                {
                    _done = true;
                    Say("vesper_screech");
                    Hero?.Rumble(.24f);
                }
                if (StateTime > WakeLength) Circle(1f);
                break;
            case Mode.Circle: Orbit(dt); break;
            case Mode.Aim:
                Velocity = Velocity.MoveToward(Vector3.Up * 1.6f, 14f * dt);
                Face(ToHero, dt, 7f);
                Play("Glide", .3f);
                if (StateTime > (Stage > 0 ? .5f : .68f)) StartDive();
                break;
            case Mode.Dive: Dive(dt); break;
            case Mode.Climb:
                Fly(Floor + Flat(GlobalPosition - Floor).LimitLength(Ring) + Vector3.Up * Height, 8f, dt);
                Face(ToHero, dt, 4f);
                Play(Wrapped ? "Wrap" : "Idle", .2f);
                if (GlobalPosition.Y > Floor.Y + Height - .7f || StateTime > 2f) Circle(Stage > 0 ? .8f : 1.2f);
                break;
            case Mode.Spit: Spit(dt); break;
            case Mode.Screech: Screech(dt); break;
            case Mode.Listen:
                Fly(Floor + Vector3.Up * (Height + .3f * Mathf.Sin(StateTime * 2f)), 3f, dt);
                Face(ToHero, dt, 1.2f);
                Play("Wrap", .25f);
                if (StateTime > ListenTime) Circle(.6f);
                break;
            case Mode.Fall:
                Velocity = new Vector3(Mathf.MoveToward(Velocity.X, 0f, 8f * dt), Velocity.Y - 26f * dt, Mathf.MoveToward(Velocity.Z, 0f, 8f * dt));
                Play("Fall", .08f);
                if (!Falling) Land();
                break;
            case Mode.Grounded:
                Velocity = Vector3.Zero;
                if (Clip != "Hurt" || StateTime > _flinchUntil) Play("Dazed", .12f);
                if (StateTime > GroundTime)
                {
                    Enter(Mode.Rise);
                    Play("Rise", .1f, true);
                }
                break;
            case Mode.Rise:
                Velocity = StateTime < RiseAt ? Vector3.Zero : Vector3.Up * 7f;
                if (!_done && StateTime > RiseAt)
                {
                    _done = true;
                    Say("vesper_flap", 6f, .8f);
                    Fx.Dust(GetParent(), GlobalPosition with { Y = Floor.Y }, 2.4f);
                    // The first beat blows everyone off their feet.
                    if (HeroAlive && ToHero.Length() < 4f && !Hero.Evading) Hero.Launch(ToHero.Normalized() * 7f + Vector3.Up * 4.5f);
                }
                if (StateTime > RiseLength) Enter(Mode.Climb);
                break;
            case Mode.Dead:
                Velocity = Falling ? new Vector3(0, Velocity.Y - 26f * dt, 0) : Vector3.Zero;
                if (!Falling) GlobalPosition = GlobalPosition with { Y = Floor.Y + LieHeight };
                break;
        }
    }

    /// <summary>Her body is a ball of .75 m, so she comes to rest just below this height.</summary>
    private bool Falling => GlobalPosition.Y > Floor.Y + LieHeight + .05f;

    private void Land()
    {
        GlobalPosition = GlobalPosition with { Y = Floor.Y + LieHeight };
        Fx.Dust(GetParent(), GlobalPosition with { Y = Floor.Y }, 2f);
        Sfx.Play("land_hard", GlobalPosition, 4f, .7f);
        Hero?.Rumble(.2f);
        Enter(Mode.Grounded);
        Play("Dazed", .08f);
    }

    private void Circle(float rest)
    {
        _rest = rest;
        if (Rng.Randf() < .4f) _side = -_side;
        Enter(Mode.Circle);
    }

    private void Fly(Vector3 to, float speed, float dt) => Velocity = Velocity.MoveToward(((to - GlobalPosition) * 2.4f).LimitLength(speed), 16f * dt);

    private void Orbit(float dt)
    {
        var arm = Flat(GlobalPosition - Floor);
        if (arm.Length() < 1f) arm = -Facing;
        var next = arm.Normalized().Rotated(Vector3.Up, _side * .5f) * Ring;
        Fly(Floor + next + Vector3.Up * (Height + .5f * Mathf.Sin(StateTime * 1.7f)), Stage > 0 ? 5.4f : 4.6f, dt);
        Face(ToHero, dt, 5f);
        Play(Wrapped ? "Wrap" : "Idle", .25f);
        _rest -= dt;
        if (!HeroAlive || _rest > 0f) return;
        // Every third turn she howls and wakes the vents, so there is always a way up to her.
        switch (_turn++ % 3)
        {
            case 0:
                Enter(Mode.Aim);
                Say("vesper_dive", -3f, 1.2f);
                break;
            case 1:
                _orbs = Stage > 0 ? 4 : 3;
                NextOrb();
                break;
            default:
                Enter(Mode.Screech);
                Play("Screech", .12f, true);
                break;
        }
    }

    private void StartDive()
    {
        Enter(Mode.Dive);
        _wound = 0f;
        var target = HeroAlive ? Hero.GlobalPosition + Vector3.Up * 1.1f : Floor + Vector3.Up;
        _way = (target - GlobalPosition).Normalized();
        Say("vesper_dive");
    }

    private void Dive(float dt)
    {
        Play("Glide", .1f);
        float low = Floor.Y + 1.25f;
        // Straight at the hero, then along the floor and away.
        if (GlobalPosition.Y < low + .25f && _way.Y < 0f) _way = Flat(_way).Normalized();
        Velocity = _way * DiveSpeed * (Stage > 0 ? 1.15f : 1f) * Mathf.SmoothStep(-.1f, .18f, StateTime);
        Face(Flat(_way), dt, 14f);
        if (_wound <= 0f && Smite(GlobalPosition, 1.55f, 9f, Flat(_way).Normalized()) != Blow.Missed) _wound = 1f;
        bool wall = GetSlideCollisionCount() > 0 && StateTime > .1f;
        if (wall || StateTime > 1.5f || Flat(GlobalPosition - Floor).Length() > 12.5f && Flat(GlobalPosition - Floor).Dot(_way) > 0f) Enter(Mode.Climb);
    }

    private void NextOrb()
    {
        Enter(Mode.Spit);
        Play("Spit", .08f, true);
    }

    private void Spit(float dt)
    {
        Velocity = Velocity.MoveToward(Vector3.Zero, 10f * dt);
        Face(ToHero, dt, 8f);
        if (!_done && StateTime > SpitAt && HeroAlive)
        {
            _done = true;
            _orbs--;
            Say("vesper_spit");
            WindOrb.Fire(this, GlobalPosition + Facing * 1.1f + Vector3.Up * .5f, Hero.GlobalPosition + Vector3.Up * 1.05f, Stage > 0 ? 12f : 10f);
        }
        if (StateTime < SpitLength) return;
        if (_orbs > 0 && HeroAlive) NextOrb();
        else Circle(1.2f);
    }

    private void Screech(float dt)
    {
        Fly(Floor + Vector3.Up * (Height + 1f), 6f, dt);
        Face(ToHero, dt, 5f);
        if (!_done && StateTime > CryFrom)
        {
            _done = true;
            Say("vesper_screech");
            Hero?.Rumble(.26f);
            WakeVents(VentTime);
        }
        // The howl leans on the hero like a gale.
        if (StateTime is > CryFrom and < CryTo && HeroAlive) Hero.AddWind(ToHero.Normalized() * 3.6f);
        if (StateTime < ScreechLength) return;
        if (Stage > 0) Enter(Mode.Listen);
        else Circle(1.6f);
    }

    private void BringDown()
    {
        _shaken = 0f;
        Enter(Mode.Fall);
        Velocity = Flat(Velocity) * .4f;
        Say("vesper_hurt", 2f, .85f);
        VaultKit.Shatter(GetParent(), GlobalPosition, new Color("8a5a9a"), 26, 5f);
    }

    public override bool TakeHit(in HitInfo hit)
    {
        if (Fallen || Current is Mode.Asleep or Mode.Wake) return false;
        if (Exposed || Current == Mode.Rise)
        {
            if (Hurt(hit.Damage, hit.Heavy, 1.4f)) Die();
            else
            {
                Say("vesper_hurt", -2f);
                if (Current == Mode.Grounded)
                {
                    _flinchUntil = StateTime + HurtLength;
                    Play("Hurt", .05f, true);
                }
            }
            return true;
        }
        if (Wrapped && !hit.Falling && !hit.Through(this) && !hit.Reflected)
        {
            Glance(hit, "Her wings are folded like a shield. They do not cover what comes from above, or from behind.", "straw_hit");
            return false;
        }
        bool down = hit.Falling || hit.Reflected || hit.Critical || hit.Through(this);
        _shaken += hit.Damage;
        if (Hurt(hit.Falling ? hit.Damage + 2 : hit.Damage, hit.Heavy, 1.4f))
        {
            Die();
            return true;
        }
        if (down || _shaken >= 6f) BringDown();
        else Say("vesper_hurt", -3f, 1.1f);
        return true;
    }

    private void Die()
    {
        bool grounded = !Falling;
        Enter(Mode.Dead);
        Velocity = Vector3.Zero;
        Play("Death", grounded ? .1f : .2f, true);
        Say("vesper_death");
        foreach (var orb in GetTree().GetNodesInGroup("orbs")) orb.QueueFree();
        WakeVents(9999f);
    }
}
