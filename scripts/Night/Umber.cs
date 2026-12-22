using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.World;

namespace HeroQuest.Night;

/// <summary>
/// A clod of earth that climbs out of the ground at night. It hunts on its fists, digs itself in and comes up
/// behind its prey. Fire is the only thing it fears: it stays outside of the light of every hearth and backs away
/// from a torch that is held towards it. The first light of the day turns it into earth again.
/// Clip timings come from art/blender/build_night_creatures.py.
/// </summary>
public partial class Umber : Creature
{
    public enum Mode { Rise, Hunt, Swipe, Slam, Dive, Under, Cower, Stagger, Crumble, Dead }

    [Export] public float WalkSpeed = 1.9f;
    [Export] public float RunSpeed = 4.7f;
    /// <summary>Metres per second under the ground.</summary>
    [Export] public float DigSpeed = 7.5f;

    private const float F = 1f / 30f, RiseLength = 50 * F, RiseFree = 26 * F, DiveLength = 22 * F, DiveGone = 16 * F, SwipeLength = 34 * F, SwipeFrom = 15 * F, SwipeTo = 21 * F,
        SlamLength = 44 * F, SlamAt = 23 * F, HitLength = 14 * F, DeathLength = 34 * F, WalkClip = 1.4f, RunClip = 4.6f;

    public Mode Current { get; private set; } = Mode.Rise;
    public override bool Hostile => !Fallen && Current is not (Mode.Crumble or Mode.Under) && !_leaving;
    public override bool CanLock => !Fallen && Current is not (Mode.Under or Mode.Crumble) && !(Current == Mode.Rise && StateTime < RiseFree);
    public override Vector3 LockPoint => GlobalPosition + Vector3.Up * 1f;
    public override Vector3 HealthBarPoint => GlobalPosition + Vector3.Up * 1.75f;
    protected override string[] LoopingClips => Loops;
    protected override float DropChance => .3f;

    private static readonly string[] Loops = { "Idle", "Walk", "Run", "Cower" };
    /// <summary>Physics frame of the last blow by any of them, so that a pack strikes one after the other.</summary>
    private static ulong _lastBlow;

    private CollisionShape3D _shape;
    private CpuParticles3D _furrow;
    private OmniLight3D _ember;
    private float _cooldown = .8f, _dig = 6f, _side = 1f, _stuck, _step, _patience = 24f, _sear, _dawn = -1f, _hum, _tremble = -1f;
    private Vector3 _goal;
    private bool _struck, _leaving, _fast;

    public override void _Ready()
    {
        base._Ready();
        AddToGroup("umbers");
        _shape = GetNode<CollisionShape3D>("Collision");
        AddChild(_ember = new OmniLight3D { Position = new Vector3(0, .95f, 0), LightColor = new Color("9a7bff"), OmniRange = 3.6f, LightEnergy = 0f, DistanceFadeEnabled = true, DistanceFadeBegin = 30f, DistanceFadeLength = 8f });
        AddChild(_furrow = Furrow());
        _side = Rng.Randf() < .5f ? -1f : 1f;
        _dig = Rng.RandfRange(4f, 9f);
        Come(false);
    }

    /// <summary>Loose earth over the place where it digs.</summary>
    private static CpuParticles3D Furrow()
    {
        var shrink = new Curve();
        shrink.AddPoint(new Vector2(0, 1f));
        shrink.AddPoint(new Vector2(1, .2f));
        var earth = new Painter(74);
        earth.Boulder(Vector3.Zero, .096f, Painter.Paint("755043"), .84f, 0, 2, 6, true);
        return new CpuParticles3D
        {
            Emitting = false, Amount = 58, Lifetime = .78f, LocalCoords = false, ScaleAmountCurve = shrink,
            Mesh = earth.Bake(new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 1f }),
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring, EmissionRingAxis = Vector3.Up, EmissionRingRadius = .5f, EmissionRingInnerRadius = .1f, EmissionRingHeight = .05f,
            Direction = Vector3.Up, Spread = 38f, InitialVelocityMin = 1.2f, InitialVelocityMax = 4.2f, Gravity = Vector3.Down * 11f, AngularVelocityMin = -400f, AngularVelocityMax = 400f, AngleMax = 360f,
            ScaleAmountMin = .5f, ScaleAmountMax = 1.5f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }

    private void Enter(Mode mode)
    {
        Current = mode;
        StateTime = 0f;
        _struck = false;
    }

    /// <summary>Up out of the ground, here.</summary>
    private void Come(bool fast)
    {
        _fast = fast;
        Enter(Mode.Rise);
        Solid(false);
        Visual.Visible = true;
        Play("Rise", 0f, true, fast ? 1.5f : 1f);
        Say("umber_rise", fast ? -3f : 0f, fast ? 1.12f : 1f);
        _furrow.Emitting = true;
        Fx.Dust(GetParent(), GlobalPosition + Vector3.Up * .1f, 1.3f);
        DungeonDirector.Rumble(this, .06f, 16f);
    }

    /// <summary>Under the ground nothing holds it and nothing can strike it.</summary>
    private void Solid(bool on)
    {
        _shape.Disabled = !on;
        CollisionLayer = on ? Layers.Enemy | Layers.Hittable : 0;
        Gravity = on ? 24f : 0f;
        if (!on) Velocity = Vector3.Zero;
    }

    public override void Provoke() { }

    /// <summary>Go back into the ground and stay there.</summary>
    public void Leave()
    {
        if (_leaving || Fallen) return;
        _leaving = true;
        if (Current == Mode.Under) { QueueFree(); return; }
        Dive();
    }

    private void Dive()
    {
        Enter(Mode.Dive);
        Play("Dive", .1f, true);
        Say("umber_dive");
    }

    protected override void Think(float dt)
    {
        _cooldown -= dt;
        _dig -= dt;
        _sear -= dt;
        bool lit = Current is not (Mode.Under or Mode.Dead) && !(Current == Mode.Rise && StateTime < .6f);
        _ember.LightEnergy = Mathf.MoveToward(_ember.LightEnergy, !lit ? 0f : Current is Mode.Swipe or Mode.Slam ? 2.4f : .9f, dt * 5f);
        if (Fallen) { Fall(dt); return; }
        // The sun is up. Each of them notices at its own moment.
        if (Current != Mode.Crumble && DayNight.Of(this) is { Night: false })
        {
            if (_dawn < 0f) _dawn = Rng.RandfRange(.1f, 2.2f);
            else if ((_dawn -= dt) <= 0f)
            {
                if (Current == Mode.Under) { QueueFree(); return; }
                Enter(Mode.Crumble);
                CollisionLayer = 0;
                Play("Death", .15f, true, .8f);
                Say("umber_death", -4f, .85f);
                return;
            }
        }
        switch (Current)
        {
            case Mode.Rise:
                Steer(Vector3.Zero, 0f, dt);
                float pace = _fast ? 1.5f : 1f;
                if (StateTime * pace >= RiseFree && _shape.Disabled)
                {
                    Solid(true);
                    VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * .27f, new Color("7e5840"), 26, 5.1f);
                }
                if (StateTime * pace > RiseFree + .15f) _furrow.Emitting = false;
                Face(ToHero, dt, 5f);
                if (StateTime * pace >= RiseLength)
                {
                    Enter(Mode.Hunt);
                    Say("umber_growl");
                }
                break;
            case Mode.Hunt: Hunt(dt); break;
            case Mode.Swipe: Swing(dt, SwipeFrom, SwipeTo, SwipeLength); break;
            case Mode.Slam: Pound(dt); break;
            case Mode.Dive:
                Steer(Vector3.Zero, 0f, dt);
                if (StateTime > 9 * F) _furrow.Emitting = true;
                if (StateTime >= DiveGone && !_shape.Disabled)
                {
                    Solid(false);
                    Fx.Dust(GetParent(), GlobalPosition + Vector3.Up * .1f, 1.2f);
                }
                if (StateTime >= DiveLength) Submerge();
                break;
            case Mode.Under: Tunnel(dt); break;
            case Mode.Cower: Fear(dt); break;
            case Mode.Stagger:
                Steer(Vector3.Zero, 0f, dt, 9f);
                if (StateTime > HitLength) Enter(Mode.Hunt);
                break;
            case Mode.Crumble:
                Steer(Vector3.Zero, 0f, dt, 7f);
                // The torso hits the ground on frame 20 of Death.
                if (!_struck && StateTime >= 20 * F / .8f)
                {
                    _struck = true;
                    VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * .38f, new Color("805743"), 32, 4.4f);
                    Fx.Dust(GetParent(), GlobalPosition + Vector3.Up * .18f, 1.3f);
                }
                if (StateTime > DeathLength / .8f) Scatter();
                break;
        }
    }

    // ---- hunting --------------------------------------------------------------------------------
    private void Hunt(float dt)
    {
        if (!HeroAlive || ToHero.Length() > 42f || Hero.Unseen > 0f) { Leave(); return; }
        if (Threatened()) { Quail(); return; }
        var to = ToHero;
        float dist = to.Length();
        var ahead = to.Normalized();
        // The hero sits in the light of a fire: go around it, stare, and give up in the end.
        var fire = Fires.Over(GlobalPosition, 1.1f);
        bool safe = Fires.Over(Hero.GlobalPosition) != null;
        if (fire != null || safe && Fires.Over(GlobalPosition + ahead * 1.6f, .6f) != null)
        {
            fire ??= Fires.Over(GlobalPosition + ahead * 1.6f, .6f);
            _patience -= dt;
            if (_patience < 0f) { Leave(); return; }
            var out_ = Flat(GlobalPosition - fire.Hearth).Normalized();
            float gap = Flat(GlobalPosition - fire.Hearth).Length() - fire.Reach;
            var round = out_.Cross(Vector3.Up) * _side;
            Steer(gap < .2f ? out_ : round + out_ * Mathf.Clamp(1.2f - gap, -.6f, .8f), gap < -.5f ? RunSpeed : WalkSpeed * .8f, dt);
            Face(gap < -.5f ? out_ : to, dt, 5f);
            Pace(dt);
            if (StateTime > 2.4f)
            {
                StateTime = 0f;
                float luck = Rng.Randf();
                if (luck < .3f) Quail();
                else if (luck < .5f) _side = -_side;
                else if (luck < .62f) Say("umber_growl", -3f);
            }
            return;
        }
        // The hero has gone into the water. It waits on the shore for a while. In deep water earth turns to mud.
        if (Hero.InWater && (_patience -= dt * 2.4f) < 0f || Water.LevelAt(GlobalPosition) - GlobalPosition.Y > 1.1f) { Leave(); return; }
        // Too far, stuck behind something, or simply in the mood: below the ground there are no obstacles.
        if (Flat(Velocity).Length() < .4f && dist > 3f) _stuck += dt;
        else _stuck = 0f;
        if ((_dig <= 0f && (dist > 5f || _cooldown > .4f && dist > 2.4f) || dist > 16f || _stuck > .8f) && !Hero.InWater && IsOnFloor() && NightWatch.Ground(this, Behind(), out _goal))
        {
            _stuck = 0f;
            _dig = Rng.RandfRange(8f, 14f);
            Dive();
            return;
        }
        // Whoever carries a burning torch is attacked less often.
        ulong now = Engine.GetPhysicsFrames();
        bool turn = now > _lastBlow + 40 || now < _lastBlow;
        if (_cooldown <= 0f && turn && dist < 2.35f && Mathf.Abs(Hero.GlobalPosition.Y - GlobalPosition.Y) < 1.4f)
        {
            _lastBlow = now;
            bool slam = Rng.Randf() < .34f;
            Enter(slam ? Mode.Slam : Mode.Swipe);
            Play(slam ? "Slam" : "Swipe", .1f, true);
            Say("umber_growl", 0f, slam ? .85f : 1.1f);
            return;
        }
        bool wait = _cooldown > .5f && dist < 4.6f;
        var side = ahead.Cross(Vector3.Up) * _side;
        if (StateTime > 2.6f) (StateTime, _side) = (0f, Rng.Randf() < .5f ? -1f : 1f);
        var way = wait ? side + ahead * Mathf.Clamp((dist - 3.4f) * .8f, -1f, 1f) : ahead;
        Steer(way, wait || dist < 2.6f ? WalkSpeed : dist > 6f ? RunSpeed : RunSpeed * .75f, dt, 12f);
        Face(to, dt, 6f);
        Pace(dt);
    }

    private void Pace(float dt)
    {
        float speed = Flat(Velocity).Length();
        if (speed < .25f) Play("Idle", .2f);
        else if (speed > 3f) Play("Run", .15f, false, Mathf.Clamp(speed / RunClip, .7f, 1.4f));
        else Play("Walk", .18f, false, Mathf.Clamp(speed / WalkClip, .5f, 1.7f));
        if ((_step += speed * dt) < 1.05f) return;
        _step = 0f;
        Say("umber_step", speed > 3f ? 0f : -4f);
    }

    /// <summary>A place at the hero's back, a leap away.</summary>
    private Vector3 Behind() => Hero.GlobalPosition + (-Hero.Facing).Rotated(Vector3.Up, Rng.RandfRange(-.8f, .8f)) * Rng.RandfRange(2.8f, 4f);

    private void Swing(float dt, float from, float to, float length)
    {
        Face(ToHero, dt, StateTime < from - .1f ? 8f : 0f);
        // One long step into the blow.
        Steer(StateTime > from - .12f && StateTime < to - .06f ? Facing : Vector3.Zero, 4.4f, dt, 30f);
        if (!_struck && StateTime >= from && StateTime <= to && HeroAlive)
        {
            var d = ToHero;
            if (d.Length() < 1.95f && Facing.Dot(d.Normalized()) > .15f && Mathf.Abs(Hero.GlobalPosition.Y - GlobalPosition.Y) < 1.3f)
            {
                _struck = true;
                bool guarded = Hero.Guards(GlobalPosition);
                Hero.ReceiveHit(new HitInfo { Source = this, Origin = GlobalPosition, Direction = Facing, Damage = 1, Knockback = 4.5f });
                if (guarded) _cooldown = 1.9f;
            }
        }
        if (StateTime >= from && StateTime - dt < from) Say("umber_swipe");
        if (StateTime > length) Rest(Rng.RandfRange(1.1f, 1.9f));
    }

    private void Pound(float dt)
    {
        Face(ToHero, dt, StateTime < SlamAt - .2f ? 6f : 0f);
        Steer(StateTime > SlamAt - .2f && StateTime < SlamAt ? Facing : Vector3.Zero, 3.2f, dt, 26f);
        if (!_struck && StateTime >= SlamAt)
        {
            _struck = true;
            var at = GlobalPosition + Facing * .95f;
            Sfx.Play("slam", at, -3f, .92f);
            Fx.Dust(GetParent(), at + Vector3.Up * .05f, 1.7f);
            VaultKit.Shatter(GetParent(), at + Vector3.Up * .1f, new Color("5a4236"), 20, 5f);
            DungeonDirector.Rumble(this, .14f, 12f);
            if (HeroAlive && Flat(Hero.GlobalPosition - at).Length() < 1.85f && Mathf.Abs(Hero.GlobalPosition.Y - at.Y) < 1f)
                Hero.ReceiveHit(new HitInfo { Source = this, Origin = GlobalPosition, Direction = Facing, Damage = 2, Knockback = 7f, Heavy = true });
        }
        if (StateTime > SlamLength) Rest(Rng.RandfRange(1.6f, 2.4f));
    }

    private void Rest(float seconds)
    {
        _cooldown = seconds * (Hero is { TorchLit: true } ? 1.6f : 1f);
        Enter(Mode.Hunt);
    }

    // ---- under the ground --------------------------------------------------------------------------
    private void Submerge()
    {
        if (_leaving) { QueueFree(); return; }
        Enter(Mode.Under);
        _tremble = -1f;
        Visual.Visible = false;
        if (!Hero.InWater && NightWatch.Ground(this, Behind(), out var spot)) _goal = spot;
    }

    private void Tunnel(float dt)
    {
        var way = Flat(_goal - GlobalPosition);
        float left = way.Length();
        if ((_hum -= dt) <= 0f)
        {
            _hum = .32f;
            Say("umber_dig");
        }
        if (_tremble < 0f && left > .3f && StateTime < 4f)
        {
            var next = GlobalPosition + way / left * Mathf.Min(left, DigSpeed * dt);
            // The furrow follows the ground wherever there is some.
            GlobalPosition = NightWatch.Surface(this, next, out var ground, out _) ? next with { Y = ground.Y } : next with { Y = Mathf.Lerp(GlobalPosition.Y, _goal.Y, .1f) };
            _furrow.Emitting = true;
            return;
        }
        // A moment of trembling earth, so that one can get away from it.
        if (_tremble < 0f)
        {
            _tremble = .45f;
            GlobalPosition = _goal;
        }
        if ((_tremble -= dt) > 0f) return;
        _tremble = 0f;
        if (Fires.Over(GlobalPosition, .5f) != null || !HeroAlive) { QueueFree(); return; }
        Yaw = Mathf.Atan2(-ToHero.X, -ToHero.Z);
        Come(true);
        _cooldown = .35f;
    }

    // ---- fire ------------------------------------------------------------------------------------
    /// <summary>A burning torch is held towards it.</summary>
    private bool Threatened()
    {
        if (Hero is not { Brandishing: true }) return false;
        var d = -ToHero;
        return d.Length() < 4.4f && Hero.Facing.Dot(d.Normalized()) > .3f;
    }

    private void Quail()
    {
        Enter(Mode.Cower);
        Play("Cower", .16f);
        Say("umber_fear");
    }

    private void Fear(float dt)
    {
        bool torch = Threatened();
        var fire = Fires.Over(GlobalPosition, .4f);
        var away = torch ? -ToHero : fire != null ? Flat(GlobalPosition - fire.Hearth) : Vector3.Zero;
        Steer(away, torch && ToHero.Length() < 2.6f ? 3.4f : 1.5f, dt, 16f);
        Face(ToHero, dt, 6f);
        // Cornered for too long, it tries from the other side.
        if (torch && StateTime > 1.3f && _dig < 4f && IsOnFloor() && NightWatch.Ground(this, Behind(), out _goal))
        {
            _dig = Rng.RandfRange(7f, 11f);
            Dive();
            return;
        }
        // The flame itself burns the dry earth.
        if (torch && _sear <= 0f && Hero.TorchFlame.DistanceTo(LockPoint) < 1.15f)
        {
            _sear = .8f;
            VaultKit.Shatter(GetParent(), Hero.TorchFlame, VaultKit.Flame, 14, 3.5f, true);
            Wound(1, false, ToHero.Normalized() * -4f);
            return;
        }
        if (StateTime > (torch ? 99f : 1.3f)) Enter(Mode.Hunt);
        else if (!torch && StateTime > .5f && fire == null) Enter(Mode.Hunt);
        _cooldown = Mathf.Max(_cooldown, .8f);
    }

    // ---- blows -----------------------------------------------------------------------------------
    public override bool TakeHit(in HitInfo hit)
    {
        if (Fallen || Current is Mode.Under or Mode.Crumble) return false;
        Wound(hit.Damage, hit.Heavy, hit.Direction * hit.Knockback * .8f);
        return true;
    }

    private void Wound(int damage, bool heavy, Vector3 push)
    {
        // Winding up for the big blow it does not even notice light ones.
        bool steady = Current == Mode.Slam && StateTime < SlamAt && !heavy;
        bool dead = Hurt(damage, heavy, 1.7f);
        VaultKit.Shatter(GetParent(), LockPoint, new Color("5a4236"), 9, 3.4f);
        if (!steady || dead) Velocity = push + Vector3.Up * (dead ? 2.5f : 1f);
        if (dead)
        {
            Enter(Mode.Dead);
            Play("Death", .06f, true);
            Say("umber_death");
            if (Rng.Randf() < .25f) Forage.Lay(GetParent(), "nightbulb", GlobalPosition);
            return;
        }
        Say("umber_hurt");
        if (steady) return;
        Enter(Mode.Stagger);
        _cooldown = Mathf.Max(_cooldown, .6f);
        Play("Hit", .05f, true);
        // Twice hurt, it prefers to try from another side.
        if (Health <= 2) _dig = Mathf.Min(_dig, 1.2f);
    }

    private void Fall(float dt)
    {
        Steer(Vector3.Zero, 0f, dt, 7f);
        if (StateTime > DeathLength) Scatter();
    }

    /// <summary>What is left is a heap of earth, and then not even that.</summary>
    private void Scatter()
    {
        for (int i = 0; i < 3; i++) VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * (.2f + .2f * i), new Color(i == 1 ? "6f8f38" : "5a4236"), 20, 3.2f);
        Fx.Dust(GetParent(), GlobalPosition + Vector3.Up * .15f, 1.8f);
        Sfx.Play("umber_dig", GlobalPosition, 3f, .8f);
        QueueFree();
    }
}
