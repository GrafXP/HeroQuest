using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>
/// The Wind-Eater. His hide turns the blade while the shell is shut. Three ways to open it, one
/// from each lesson of the vault:
///   - dodge his charge so he runs into the stonework,
///   - send a wind orb back into his maw, or shoot into it while he inhales,
///   - ride a vent that his stomp has cracked open and plunge onto the core on his back.
/// Timings come from art/blender/build_vault_creatures.py.
/// </summary>
public partial class Borrun : Creature
{
    public enum Mode { Asleep, Roar, Stalk, Stomp, Rake, Charge, Crash, Stunned, Recover, Inhale, Spit, Dead }

    [Export] public float WalkSpeed = 1.7f;
    [Export] public float ChargeSpeed = 10f;
    [Export] public float StunTime = 5.2f;
    /// <summary>How long a stomp keeps the arena vents blowing.</summary>
    [Export] public float VentTime = 8f;
    [Export] public float InhalePull = 3.4f;

    private const float RoarLength = 64f / 30f, BellowAt = 26f / 30f, StompHit = 27f / 30f, StompLength = 52f / 30f, RakeLength = 34f / 30f,
        CrashLength = 22f / 30f, RecoverLength = 28f / 30f, SpitAt = 6f / 30f, SpitLength = 22f / 30f, HurtLength = 14f / 30f,
        WalkAnimSpeed = 1.5f, ChargeAnimSpeed = 9f;
    /// <summary>A blow from above this height lands on the shell.</summary>
    private const float ShellHeight = 1.45f;

    public Mode Current { get; private set; } = Mode.Asleep;
    public bool Exposed => Current is Mode.Crash or Mode.Stunned;
    public bool Enraged => Health <= MaxHealth / 2;
    public override bool Hostile => !Fallen && Current != Mode.Asleep;
    public override bool CanLock => !Fallen && Current != Mode.Asleep;
    public override Vector3 LockPoint => GlobalPosition + Facing * 1.3f + Vector3.Up * (Exposed ? 1f : 1.35f);
    public override Vector3 HealthBarPoint => GlobalPosition + Vector3.Up * 3.2f;
    protected override string[] LoopingClips => Loops;
    protected override float DropChance => 0f;

    private static readonly string[] Loops = { "Idle", "Walk", "Charge", "Stunned", "Inhale" };
    private CollisionShape3D _shape;
    private CpuParticles3D _gale;
    private SoundLoop _gallop, _breath;
    private Footfall _gait;
    private Vector3 _chargeDir;
    private float _rest, _flinchUntil;
    private int _turn, _orbs;
    private bool _done, _chargeHit, _coughed, _hinted;

    public override void _Ready()
    {
        base._Ready();
        AddToGroup("boss");
        _shape = GetNode<CollisionShape3D>("Collision");
        _shape.Rotation = new Vector3(0, Yaw, 0);
        Play("Roar", 0f, true, 0f);   // curled up on the first frame
        BuildGale();
        _gallop = SoundLoop.On(this, "borrun_charge", 0f, Vector3.Up, .15f);
        _breath = SoundLoop.On(this, "borrun_inhale", 0f, Vector3.Up * 1.3f, .3f);
    }

    /// <summary>Streaks of air rushing into the maw.</summary>
    private void BuildGale()
    {
        var fade = new Gradient();
        fade.SetColor(0, new Color(.5f, 1f, .95f, 0f));
        fade.SetColor(1, new Color(.8f, 1f, 1f, .1f));
        fade.AddPoint(.3f, new Color(.6f, 1f, .95f, .6f));
        var streak = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add, VertexColorUseAsAlbedo = true,
        };
        _gale = new CpuParticles3D
        {
            Emitting = false, Amount = 70, Lifetime = .8f, ColorRamp = fade, ParticleFlagAlignY = true, Gravity = Vector3.Zero,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(2.6f, 1f, 1.5f), Position = new Vector3(0, 1.3f, -8f),
            Direction = Vector3.Back, Spread = 6f, InitialVelocityMin = 6f, InitialVelocityMax = 9f,
            Mesh = new BoxMesh { Size = new Vector3(.03f, .8f, .03f), Material = streak },
        };
        Visual.AddChild(_gale);
    }

    private void Enter(Mode mode)
    {
        Current = mode;
        StateTime = 0f;
        _done = false;
        _gale.Emitting = mode == Mode.Inhale;
        _breath.Level = mode == Mode.Inhale ? 1f : 0f;
        _gallop.Level = mode == Mode.Charge ? 1f : 0f;
    }

    public override void Provoke()
    {
        if (Current != Mode.Asleep) return;
        Enter(Mode.Roar);
        Play("Roar", 0f, true);
        Say("borrun_roar");
    }

    protected override void Think(float dt)
    {
        _shape.Rotation = new Vector3(0, Yaw, 0);
        if (_gait.Lands(Clip, ClipPhase) && Clip == "Walk") Sfx.Play("borrun_step", GlobalPosition);
        switch (Current)
        {
            case Mode.Asleep: Velocity = Vector3.Zero; break;
            case Mode.Roar:
                Velocity = Vector3.Zero;
                if (!_done && StateTime > BellowAt)
                {
                    _done = true;
                    Hero?.Rumble(.34f);
                }
                if (StateTime > RoarLength) Rest(.6f);
                break;
            case Mode.Stalk: Stalk(dt); break;
            case Mode.Stomp: Stomp(dt); break;
            case Mode.Rake:
                float haste = Enraged ? 1.25f : 1f;
                Steer(Vector3.Zero, 0f, dt);
                Play("Rake", .15f, false, haste);
                Face(ToHero, dt, StateTime < RakeLength * .72f / haste ? 4.5f : 0f);
                if (StateTime > RakeLength / haste)
                {
                    _chargeDir = Facing;
                    _chargeHit = false;
                    Enter(Mode.Charge);
                }
                break;
            case Mode.Charge: Charge(dt); break;
            case Mode.Crash:
                Steer(Vector3.Zero, 0f, dt, 20f);
                if (StateTime > CrashLength) Enter(Mode.Stunned);
                break;
            case Mode.Stunned:
                Steer(Vector3.Zero, 0f, dt, 20f);
                if (Clip != "Hurt" || StateTime > _flinchUntil) Play("Stunned", .12f);
                if (StateTime > StunTime) GetUp();
                break;
            case Mode.Recover:
                Steer(Vector3.Zero, 0f, dt);
                if (StateTime > RecoverLength) Rest(Enraged ? .3f : .7f);
                break;
            case Mode.Inhale: Inhale(dt); break;
            case Mode.Spit: Spit(dt); break;
            case Mode.Dead: Velocity = Vector3.Zero; break;
        }
    }

    private void Rest(float seconds)
    {
        _rest = seconds;
        Enter(Mode.Stalk);
    }

    private void Stalk(float dt)
    {
        var to = ToHero;
        float dist = to.Length();
        bool turned = Facing.AngleTo(to) < Mathf.DegToRad(24f);
        Face(to, dt, Enraged ? 2.6f : 2f);
        Steer(Facing, dist > 4.4f ? WalkSpeed * (Enraged ? 1.3f : 1f) : 0f, dt, 6f);
        float pace = Mathf.Max(Flat(Velocity).Length() / WalkAnimSpeed, turned ? 0f : .7f);
        if (pace > .15f) Play("Walk", .2f, false, pace);
        else Play("Idle", .25f);
        _rest -= dt;
        if (!HeroAlive || _rest > 0f || !turned) return;
        // Close: stomp, but not forever. Otherwise charge and breathe in turns, so every opening comes around.
        if (dist < 4.8f && _turn % 3 != 2)
        {
            Enter(Mode.Stomp);
            Play("Stomp", .12f, true);
        }
        else if (_turn % 2 == 0)
        {
            Enter(Mode.Rake);
            Play("Rake", .15f, true);
            Say("borrun_rake", 0f, Enraged ? 1.2f : 1f);
        }
        else
        {
            _orbs = Enraged ? 4 : 3;
            Enter(Mode.Inhale);
        }
        _turn++;
    }

    private void Stomp(float dt)
    {
        Steer(Vector3.Zero, 0f, dt);
        Face(ToHero, dt, StateTime < .6f ? 3f : 0f);
        if (!_done && StateTime > StompHit)
        {
            _done = true;
            var wave = new Shockwave();
            GetParent().AddChild(wave);
            wave.GlobalPosition = GlobalPosition + Facing * .9f + Vector3.Up * .02f;
            Fx.Dust(GetParent(), wave.GlobalPosition, 2.2f);
            Sfx.Play("borrun_stomp", wave.GlobalPosition);
            Hero?.Rumble(.26f);
            WakeVents(VentTime);
        }
        if (StateTime > StompLength) Rest(Enraged ? .5f : 1f);
    }

    private void WakeVents(float seconds)
    {
        foreach (var vent in GetTree().GetNodesInGroup("arena_vents").OfType<PulseVent>())
            vent.Breathe(seconds);
    }

    private void Charge(float dt)
    {
        Play("Charge", .1f, false, ChargeSpeed / ChargeAnimSpeed);
        float pace = ChargeSpeed * (Enraged ? 1.15f : 1f) * Mathf.SmoothStep(0f, .3f, StateTime);
        Velocity = new Vector3(_chargeDir.X * pace, Velocity.Y, _chargeDir.Z * pace);
        if (!_chargeHit && HeroAlive)
        {
            var local = Flat(Hero.GlobalPosition - GlobalPosition);
            float ahead = local.Dot(_chargeDir), side = Mathf.Abs(local.Cross(_chargeDir).Y);
            if (ahead is > -.5f and < 2.6f && side < 1.35f && Hero.GlobalPosition.Y - GlobalPosition.Y < 1.4f && !Hero.Evading)
            {
                _chargeHit = true;
                // Too heavy for a shield: throw the hero clear, off to the side.
                var away = (local - _chargeDir * ahead).Normalized();
                Hero.ReceiveHit(new HitInfo
                {
                    Source = this, Origin = Hero.GlobalPosition - (_chargeDir + away) * 1.2f, Direction = _chargeDir, Damage = 1, Knockback = 9f, Heavy = true,
                });
            }
        }
        if (StateTime <= .2f) return;
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            var hit = GetSlideCollision(i);
            if (hit.GetCollider() is Player.PlayerController || hit.GetNormal().Y > .5f || hit.GetNormal().Dot(_chargeDir) > -.45f) continue;
            Fx.Dust(GetParent(), hit.GetPosition(), 1.8f);
            Sfx.Play("borrun_crash", hit.GetPosition());
            VaultKit.Shatter(GetParent(), hit.GetPosition(), new Color("8d9696"), 26, 6f);
            Hero?.Rumble(.34f);
            Velocity = -_chargeDir * 3f;
            Open();
            return;
        }
        if (StateTime > 3.2f) Rest(.8f);
    }

    private void Inhale(float dt)
    {
        Steer(Vector3.Zero, 0f, dt);
        Face(ToHero, dt, 2.2f);
        Play("Inhale", .2f);
        if (HeroAlive)
        {
            var to = ToHero;
            float dist = to.Length();
            if (dist < 15f && Facing.AngleTo(to) < Mathf.DegToRad(52f))
                Hero.AddWind(-to.Normalized() * InhalePull * Mathf.Clamp(1.25f - dist / 20f, .4f, 1.1f));
            if (!_done && dist < 2.9f && Facing.AngleTo(to) < 1f && Hero.GlobalPosition.Y - GlobalPosition.Y < 1.5f && !Hero.Evading)
            {
                _done = true;   // too close: he snaps his jaws shut
                Hero.ReceiveHit(new HitInfo { Source = this, Origin = GlobalPosition, Direction = Facing, Damage = 1, Knockback = 9f, Heavy = true });
            }
        }
        if (StateTime > (Enraged ? 1.5f : 2f)) NextOrb();
    }

    private void NextOrb()
    {
        Enter(Mode.Spit);
        Play("Spit", .06f, true);
    }

    private void Spit(float dt)
    {
        Steer(Vector3.Zero, 0f, dt);
        Face(ToHero, dt, 3f);
        if (!_done && StateTime > SpitAt && HeroAlive)
        {
            _done = true;
            _orbs--;
            Say("borrun_spit");
            WindOrb.Fire(this, GlobalPosition + Facing * 2.3f + Vector3.Up * 1.2f, Hero.GlobalPosition + Vector3.Up * 1.05f, Enraged ? 11f : 9.5f);
        }
        if (StateTime < SpitLength) return;
        if (_orbs > 0 && HeroAlive) NextOrb();
        else Rest(Enraged ? .5f : .9f);
    }

    /// <summary>The jolt springs the shell open.</summary>
    private void Open()
    {
        Enter(Mode.Crash);
        Play("Crash", .06f, true);
        Say("borrun_shell");
    }

    private void GetUp()
    {
        Enter(Mode.Recover);
        Play("Recover", .12f, true);
        Say("borrun_shell", -3f, .85f);
        // Shake off a hero who is still standing on the shell.
        var off = Hero == null ? Vector3.Zero : Hero.GlobalPosition - GlobalPosition;
        if (Hero != null && Flat(off).Length() < 2.2f && off.Y > 1f)
            Hero.Launch((Flat(off) + Facing * .8f).Normalized() * 6f + Vector3.Up * 6f);
        if (!Enraged || _coughed) return;
        // Halfway: he coughs up two Clinkers.
        _coughed = true;
        var brood = GD.Load<PackedScene>("res://scenes/Clinker.tscn");
        foreach (float side in new[] { -1f, 1f })
        {
            var spawn = brood.Instantiate<Clinker>();
            var at = GlobalPosition + Facing * 2.8f + Facing.Cross(Vector3.Up) * side * 1.4f + Vector3.Up * .4f;
            spawn.Position = GetParent<Node3D>().ToLocal(at);   // before it enters the tree: it notes its home there
            GetParent().AddChild(spawn);
            spawn.Provoke();
        }
    }

    public override bool TakeHit(in HitInfo hit)
    {
        if (Fallen || Current is Mode.Asleep or Mode.Roar) return false;
        bool fromAbove = hit.Origin.Y > GlobalPosition.Y + ShellHeight && hit.Heavy && !hit.Reflected && !hit.Ranged;
        if (Exposed)
        {
            if (Hurt(fromAbove ? hit.Damage + 1 : hit.Damage, hit.Heavy, 3f))
            {
                Die();
            }
            else if (Current == Mode.Stunned)
            {
                _flinchUntil = StateTime + HurtLength;
                Say("borrun_hurt");
                Play("Hurt", .05f, true);
            }
            return true;
        }
        // An arrow or a thrown weapon down the gaping throat chokes him too.
        bool swallowed = hit.Ranged && Current is Mode.Inhale or Mode.Spit && Facing.Dot(-hit.Direction) > .6f;
        if (hit.Reflected || swallowed || fromAbove && Current != Mode.Recover)
        {
            bool last = Hurt(fromAbove ? 6 : 3, true, 3f);
            Hero?.Rumble(.3f);
            var burst = GlobalPosition + (fromAbove ? Vector3.Up * 2.4f : Vector3.Up * 1.3f + Facing * 2f);
            VaultKit.Shatter(GetParent(), burst, VaultKit.Breath, 34, 7f, true);
            if (last) Die();
            else
            {
                Say("borrun_hurt");
                Open();
            }
            return true;
        }
        // Sparks and a hint, no damage.
        Fx.Sparks(GetParent(), hit.Origin + hit.Direction * 1.1f + Vector3.Up, false);
        Sfx.Play("clang", hit.Origin + hit.Direction * 1.1f + Vector3.Up);
        if (!_hinted)
        {
            _hinted = true;
            VaultDirector.Hud(this)?.Whisper("His hide turns the blade. Something bright stirs under the shell on his back.");
        }
        return false;
    }

    private void Die()
    {
        Enter(Mode.Dead);
        Play("Death", .1f, true);
        Say("borrun_death");
        foreach (var orb in GetTree().GetNodesInGroup("orbs")) orb.QueueFree();
        var tween = CreateTween();
        tween.TweenInterval(40f / 30f);
        tween.TweenCallback(Callable.From(() =>
        {
            // The stolen wind escapes.
            Hero?.Rumble(.4f);
            for (int i = 0; i < 3; i++)
                VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * (2.6f + i * .5f), VaultKit.Breath, 40, 7f + 3f * i, true);
            WakeVents(9999f);
        }));
    }
}
