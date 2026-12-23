using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.Wild;
using HeroQuest.World;

namespace HeroQuest.Foes;

/// <summary>
/// An enemy of the open land: its body, its senses, and what it does between its blows. The blows themselves are in
/// Foe.Blows.cs, the numbers of every kind in Horde. Hawk, Shell and the Titans have ways of their own.
/// </summary>
public partial class Foe : CharacterBody3D, IHittable, ILockable, IHasHealth, IProvokable, INamed, IBurns
{
    public enum Mode { Hidden, Idle, Roam, Alert, Hunt, Strike, Rest, Stagger, Flee, Return, Dead }

    /// <summary>Everybody who is there at the moment.</summary>
    public static readonly List<Foe> All = new();

    public Kind Kind { get; private set; }
    public Vector3 Home;
    /// <summary>Those of the same band help each other. 0: belongs to nobody.</summary>
    public int Band;
    public float Size = 1f;
    /// <summary>Stands guard and does not wander about.</summary>
    public bool Posted;
    /// <summary>
    /// In the arena: a circle that counts as its home. Inside of it, it never gives up. Null everywhere else.
    /// </summary>
    public (Vector3 Middle, float Reach)? Domain;
    /// <summary>For trying things out: nobody waits for a turn.</summary>
    public static bool Unruly;
    /// <summary>It has fallen, by whomever.</summary>
    public event Action<Foe> Fell;

    public Mode Current { get; private set; } = Mode.Idle;
    public int Health { get; protected set; }
    public int MaxHealth { get; private set; }
    public bool Fallen => Health <= 0;
    /// <summary>On its way out, without having been beaten.</summary>
    public bool Leaving => _leaving;
    public string Label => Kind.Name;
    public string KindId => Kind.Id;
    public string Clip => Look.Clip;
    public Vector3 Facing => new(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
    public virtual bool Hostile => !Fallen && Current is Mode.Alert or Mode.Hunt or Mode.Strike or Mode.Rest or Mode.Stagger;
    public virtual bool CanLock => !Fallen && Current != Mode.Hidden && Look.Shown > .4f;
    public virtual Vector3 LockPoint => GlobalPosition + Vector3.Up * Kind.Height * Size * .6f;
    public virtual Vector3 HealthBarPoint => GlobalPosition + Vector3.Up * (Kind.Height * Size + .35f);

    protected Guise Look { get; private set; }
    protected PlayerController Hero { get; private set; }
    protected float Yaw, StateTime, Clock;
    /// <summary>Seconds in which a drum still drives it on.</summary>
    public float Haste { get; private set; }
    /// <summary>Seconds in which its guard is broken, or it chokes.</summary>
    public float Dazed { get; protected set; }
    protected virtual float Gravity => 24f;
    protected readonly RandomNumberGenerator Rng = new();

    protected readonly Detour Bypass = new();
    private Vector3 _goal, _lean = Vector3.Up, _brinkWay;
    private float _wait, _rest, _sense, _rouse, _stuck, _lost, _shaken, _shakenFor, _burning, _sear, _drown, _turning;
    private bool _sees, _near, _brink, _leaving;
    private int _serial, _brinkWait;
    private static int _count;
    private Footfall _gait;

    // ---- into the world -------------------------------------------------------------------------------
    /// <summary>The right body for a kind. Set the rest and add it, or use Put.</summary>
    public static Foe Make(string id)
    {
        var kind = Horde.Of(id);
        Foe foe = kind.Way switch { Way.Fly => new Hawk(), Way.Titan => Titan.Of(id), _ => id == "spouter" ? new Shell() : new Foe() };
        foe.Kind = kind;
        return foe;
    }

    /// <summary>Puts one down here. That is where it belongs from now on.</summary>
    public static Foe Put(Node parent, string id, Vector3 at, float yaw, int band = 0, float size = 1f)
    {
        var foe = Make(id);
        (foe.Band, foe.Size) = (band, size);
        foe.Position = parent is Node3D place ? place.ToLocal(at) : at;
        foe.Rotation = new Vector3(0, yaw, 0);
        parent.AddChild(foe);
        return foe;
    }

    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree()
    {
        All.Remove(this);
        // The last cry may outlast the body, everything else may not.
        if (!Fallen) Hush();
    }

    public override void _Ready()
    {
        Rng.Randomize();
        _serial = _count++;
        Health = MaxHealth = Size < .8f ? 1 : Kind.Health;
        Home = GlobalPosition;
        Yaw = GlobalRotation.Y;
        GlobalRotation = Vector3.Zero;
        CollisionLayer = Layers.Enemy | Layers.Hittable;
        CollisionMask = Layers.World | Layers.Player | Layers.Enemy;
        FloorMaxAngle = .95f;
        FloorSnapLength = .35f;
        Body();
        AddChild((Look = new Guise(Kind, Size)).Root);
        AddToGroup(Groups.Enemies);
        if (Kind.Burns) AddToGroup(IBurns.Group);
        _wait = Rng.RandfRange(1f, 5f);
        if (Kind.Ambush > 0f)
        {
            Enter(Mode.Hidden);
            Look.Play(Lair, 0f);
        }
        else
        {
            // Space a group's idle poses by the golden ratio without using the AI's random stream.
            Look.StartIdle((_serial * .618034f) % 1f);
        }
        Turned();
    }

    protected virtual void Body()
    {
        float r = Kind.Radius * Size, h = Kind.Height * Size;
        AddChild(new CollisionShape3D { Shape = h > r * 2.1f ? new CapsuleShape3D { Radius = r, Height = h } : new SphereShape3D { Radius = Mathf.Max(r, h * .5f) }, Position = Vector3.Up * Mathf.Max(h * .5f, h > r * 2.1f ? 0f : r) });
    }

    /// <summary>There from the first picture on, because the picture itself is new.</summary>
    public void AtOnce() => Look.Show(1f);

    /// <summary>Fades, and is gone. Nobody has beaten it.</summary>
    public void Leave()
    {
        _leaving = true;
        Look.Want = 0f;
        CollisionLayer = 0;
        Hush();
    }

    /// <summary>The clip it lies in wait with.</summary>
    protected string Lair => Look.Has("Hidden") ? "Hidden" : Look.Has("Shut") ? "Shut" : "Idle";

    // ---- every step -------------------------------------------------------------------------------------
    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Hero ??= GetTree().GetFirstNodeInGroup(Groups.Player) as PlayerController;
        Eye.Open(this);
        Look.Tick(LockPoint, dt, _leaving || Vanishing ? 4f : 2.4f);
        if (_leaving && Look.Shown <= 0f) { QueueFree(); return; }
        Within();
        StateTime += dt;
        Clock += dt;
        _rest -= dt;
        _sear -= dt;
        Dazed = Mathf.Max(0f, Dazed - dt);
        if (Haste > 0f && (Haste -= dt) <= 0f) Look.Tint(Vector3.One);
        if (_shakenFor > 0f && (_shakenFor -= dt) <= 0f) _shaken = 0f;
        if (Fallen) Lie(dt);
        else
        {
            if (_burning > 0f) Burn(dt);
            if ((_sense -= dt) <= 0f)
            {
                _sense = .16f + .05f * Rng.Randf();
                _sees = SeesHero();
            }
            if (_rouse > 0f && (_rouse -= dt) <= 0f && Calm) Wake(false);
            if (!Fallen) Think(dt);
        }
        Move(dt);
        Yield(dt);
        Turned();
        if (Kind.Step.Name != "" && _gait.Lands(Look.Clip, Look.Phase) && Look.Clip is "Walk" or "Run" && Kind.Step.Name != "" && HeroFar < 30f)
            Say(Kind.Step, Look.Clip == "Run" ? 3f : 0f);
    }

    /// <summary>The layer on which its body stands in the way of the hero.</summary>
    protected virtual uint Bulk => Layers.Enemy;
    /// <summary>There is a body that one can run into.</summary>
    protected virtual bool Embodied => !Fallen && !_leaving && !Vanishing;
    /// <summary>Its body, as a pillar around it.</summary>
    protected virtual float Girth => Kind.Radius * Size;

    /// <summary>
    /// Whoever comes down on the hero, or runs into the hero, must not press the hero into the ground: as long as the two
    /// are in the same place its body gives way, and the hero is pushed aside instead.
    /// </summary>
    private void Yield(float dt)
    {
        if (!Embodied || Hero == null) return;
        var d = ToHeroFull;
        float flat = Flat(d).Length(), room = Girth + .32f;
        bool within = d.Y > -2.5f && d.Y < Mathf.Max(Kind.Height * Size, Girth * 2f) && flat < room - .06f;
        bool soft = Airborne || Now is { Does: Does.Charge } || within;
        CollisionLayer = soft ? CollisionLayer & ~Bulk : CollisionLayer | Bulk;
        if (!within || Airborne || !HeroAlive || Hero.IsOnFloor() == false && d.Y > .5f) return;
        var aside = flat > .05f ? Flat(d) / flat : Facing;
        var step = aside * Mathf.Min(room - flat, (4f + Girth) * dt);
        // A rock behind the hero: along it, and out on the side.
        if (Hero.MoveAndCollide(step) is not { } wall) return;
        var along = step.Slide(wall.GetNormal());
        if (along.Length() < step.Length() * .4f) along = Flat(wall.GetNormal().Cross(Vector3.Up)).Normalized() * step.Length() * (_serial % 2 == 0 ? 1f : -1f);
        Hero.MoveAndCollide(along + Vector3.Up * step.Length() * .3f);
    }

    private void Turned()
    {
        // Wide and low ones lie along the slope.
        var up = Kind.Height < Kind.Radius * 2.6f && IsOnFloor() ? GetFloorNormal() : Vector3.Up;
        _lean = _lean.Lerp(up, .12f).Normalized();
        Look.Root.Basis = new Basis(new Quaternion(Vector3.Up, _lean)) * new Basis(Vector3.Up, Yaw) * Tilt() * Basis.FromScale(Vector3.One * Size);
    }

    protected virtual Basis Tilt() => Basis.Identity;

    private static readonly StringName[] Reachable = { Groups.Hittable, Groups.Lockable };
    /// <summary>Whoever is far away is not in the lists that the hero and the HUD go through all the time.</summary>
    private void Within()
    {
        float reach = Kind.Way is Way.Titan or Way.Fly ? 80f : 44f;
        bool near = !Fallen && HeroFar < (_near ? reach + 8f : reach);
        if (near == _near) return;
        _near = near;
        foreach (var list in Reachable) if (near) AddToGroup(list); else RemoveFromGroup(list);
    }

    protected virtual void Move(float dt)
    {
        // Whoever only stands there does not have to be asked where it is.
        if (Current is Mode.Idle or Mode.Hidden && Velocity.LengthSquared() < .0004f && IsOnFloor() && Clock > 1f) return;
        Velocity = Velocity with { Y = IsOnFloor() && Velocity.Y <= 0f ? 0f : Velocity.Y - Gravity * dt };
        float level = Water.LevelAt(GlobalPosition);
        if (Kind.Floats && GlobalPosition.Y < level) Velocity = Velocity with { Y = Mathf.Max(Velocity.Y, (level - GlobalPosition.Y) * 6f) };
        MoveAndSlide();
        if (Fallen) return;
        // Thrown into deep water it is lost.
        bool under = !Kind.Floats && level - GlobalPosition.Y > Kind.Height * Size * .85f;
        _drown = under ? _drown + dt : 0f;
        if (_drown > 1.1f) { Sfx.Play("splash", GlobalPosition, 0f, .8f); Die(Vector3.Zero); }
        else if (GlobalPosition.Y < Home.Y - 90f) Die(Vector3.Zero);
    }

    // ---- what it does --------------------------------------------------------------------------------------
    protected virtual void Think(float dt)
    {
        switch (Current)
        {
            case Mode.Hidden: Lurk(dt); break;
            case Mode.Idle: Stand(dt); break;
            case Mode.Roam: Stroll(dt); break;
            case Mode.Alert:
                Steer(Vector3.Zero, 0f, dt);
                Face(ToHero, dt, Kind.Turn);
                if (StateTime >= (Look.Has("Alert") ? Look.LengthOf("Alert") : 0f)) Enter(Mode.Hunt);
                break;
            case Mode.Hunt: Hunt(dt); break;
            case Mode.Strike: Strike(dt); break;
            case Mode.Rest:
                Steer(Vector3.Zero, 0f, dt);
                Look.Play("Idle", .18f);
                if (HeroAlive) Face(ToHero, dt, Kind.Turn * .5f);
                if (_rest <= 0f) Enter(Mode.Hunt);
                break;
            case Mode.Stagger:
                Steer(Vector3.Zero, 0f, dt, 8f);
                if (StateTime > Look.LengthOf("Hit") && Dazed > 0f) Look.Play(Look.Has("Reel") ? "Reel" : "Idle", .1f);
                if (StateTime > Look.LengthOf("Hit") + .06f && Dazed <= 0f) { _rest = .2f; Enter(Kind.Ambush > 0f ? Mode.Rest : Mode.Hunt); }
                break;
            case Mode.Flee: Flee(dt); break;
            case Mode.Return: Retreat(dt); break;
        }
    }

    protected void Enter(Mode mode)
    {
        Current = mode;
        StateTime = 0f;
        _stuck = 0f;
        if (mode != Mode.Strike) PutAway();
    }

    /// <summary>Has not noticed anything yet, or has given up.</summary>
    public bool Calm => Current is Mode.Idle or Mode.Roam or Mode.Return or Mode.Hidden;

    protected virtual void Lurk(float dt)
    {
        Steer(Vector3.Zero, 0f, dt);
        Look.Play(Lair, .3f);
        if (HeroAlive && HeroFar < Kind.Ambush * Mathf.Min(1f, Hero.Presence + .25f) && Mathf.Abs(ToHeroFull.Y) < 5f && StateTime > .6f) Wake(true);
    }

    private void Stand(float dt)
    {
        Steer(Vector3.Zero, 0f, dt);
        Look.Play("Idle", .25f);
        if (Notices()) { Wake(true); return; }
        // The place where it belongs has moved on: after it.
        if (HomeFar > Kind.Roam + 4f)
        {
            _goal = Home;
            Enter(Mode.Roam);
            return;
        }
        if (Posted || Kind.Roam <= 0f || (_wait -= dt) > 0f) return;
        _goal = Home + new Vector3(Rng.RandfRange(-1f, 1f), 0, Rng.RandfRange(-1f, 1f)) * Kind.Roam;
        Enter(Mode.Roam);
    }

    private void Stroll(float dt)
    {
        var to = Flat(_goal - GlobalPosition);
        bool travels = to.Length() > Kind.Roam * 2f;
        var way = travels ? Bypass.Around(this, to.Normalized(), dt) : to;
        Steer(way, Kind.Walk * (travels ? 1.25f : 1f), dt);
        Face(way, dt, Kind.Turn * .5f);
        Pace();
        if (Notices()) { Wake(true); return; }
        if (travels)
        {
            _stuck = Flat(Velocity).Length() < Kind.Walk * .3f ? _stuck + dt : 0f;
            StateTime = _stuck > 6f ? 9f : Mathf.Min(StateTime, 1f);
        }
        if (to.Length() > .5f && StateTime < 7f) return;
        _wait = Rng.RandfRange(2.5f, 7f);
        Enter(Mode.Idle);
    }

    protected virtual void Retreat(float dt)
    {
        var to = Flat(Home - GlobalPosition);
        Steer(Bypass.Around(this, to.Normalized(), dt), Mathf.Lerp(Kind.Walk, Kind.Run, .35f), dt);
        Face(Flat(Velocity), dt, Kind.Turn * .6f);
        Pace();
        if (StateTime > 2f && HomeFar < Kind.Leash * .5f && Notices()) { Wake(true); return; }
        // Cannot find the way: nobody has to see how it gets there.
        if (StateTime > 25f && HeroFar > 40f) { GlobalPosition = Home; ResetPhysicsInterpolation(); to = Vector3.Zero; }
        if (to.Length() > 1f) return;
        Health = MaxHealth;
        Enter(Kind.Ambush > 0f ? Mode.Hidden : Mode.Idle);
    }

    /// <summary>The last one of a horde has had enough.</summary>
    private void Flee(float dt)
    {
        var away = -ToHero.Normalized();
        Steer(Bypass.Around(this, away, dt), Kind.Run * 1.1f, dt);
        Face(Flat(Velocity), dt, Kind.Turn);
        Pace();
        if (StateTime > 5f || !HeroAlive) Enter(Mode.Return);
    }

    // ---- after the hero ---------------------------------------------------------------------------------------
    protected virtual void Hunt(float dt)
    {
        var to = ToHero;
        float far = to.Length();
        _lost = !HeroAlive ? 99f : Domain == null && (far > Kind.Sight * 1.7f + 6f || HomeFar > Kind.Leash) ? _lost + dt : 0f;
        if (Domain != null) _stuck = 0f;
        if (_lost > (HomeFar > Kind.Leash * 1.25f ? .2f : 1.4f) || _stuck > 9f)
        {
            _lost = 0f;
            Enter(Kind.Ambush > 0f ? Mode.Hidden : Mode.Return);
            return;
        }
        // Boggarts and gnarlings are brave only together.
        if (Kind.Id == "gnarling" && Band != 0 && _hadMates && !All.Any(f => f != this && f.Band == Band && !f.Fallen)) { _hadMates = false; Say(Kind.Pain); Enter(Mode.Flee); return; }
        _turning = Facing.Dot(to.Normalized()) < .8f ? _turning + dt : 0f;
        if (Reads(to, far)) return;
        Approach(to, far, dt);
    }

    private bool _hadMates;

    /// <summary>The verse that fits this distance, if it is its turn.</summary>
    private bool Reads(Vector3 to, float far)
    {
        if (_rest > 0f || Fitting(far) is not { } verse || !MyTurn()) return false;
        bool shoots = Kind.Way is Way.Shoot or Way.Root or Way.Ghost;
        if (Mathf.Abs(ToHeroFull.Y) > (shoots ? 9f : 2.4f + Kind.Height * .3f)) return false;
        if (shoots && !_sees && Kind.Id != "sentinel") return false;
        if (Kind.Way is not (Way.Drum or Way.Ghost) && Facing.Dot(to.Normalized()) < .8f && _turning < 1.4f) return false;
        _turning = 0f;
        Recite(verse);
        return true;
    }

    private Verse Fitting(float far)
    {
        float share = (float)Health / MaxHealth;
        foreach (var verse in Kind.Verses)
            if (far >= verse.Near && far <= verse.Far * Mathf.Lerp(1f, Size, .7f) && share <= verse.Below) return verse;
        return null;
    }

    private static ulong _lastStart;
    /// <summary>Two strike at the same time, three of a horde, and never in the same moment.</summary>
    private bool MyTurn()
    {
        if (Unruly || Kind.Way is Way.Drum or Way.Root or Way.Ghost) return true;
        if (Kind.Way == Way.Pack && !Behind()) return false;
        int most = Kind.Way switch { Way.Swarm => 3, Way.Pack => 1, _ => 2 }, busy = 0;
        foreach (var other in All)
            if (other != this && other.Current == Mode.Strike && other.Kind.Way == Way.Shoot == (Kind.Way == Way.Shoot) && other.Kind.Way is not (Way.Drum or Way.Root or Way.Ghost)) busy++;
        if (busy >= most || Engine.GetPhysicsFrames() - _lastStart < 18 && busy > 0) return false;
        _lastStart = Engine.GetPhysicsFrames();
        return true;
    }

    /// <summary>How many are in the middle of a blow, for the old Gnarls, who wait for their turn as well.</summary>
    public static int Strikers => All.Count(f => f.Current == Mode.Strike && f.Kind.Way is not (Way.Drum or Way.Root or Way.Shoot or Way.Ghost));

    /// <summary>Of a pack only the one that is furthest behind the hero leaps. With the back to a wall it comes from the front.</summary>
    private bool Behind()
    {
        if (Torched(6f)) return false;
        float mine = Hero.Facing.Dot(-ToHero.Normalized());
        bool alone = true;
        foreach (var other in All)
        {
            if (other == this || other.Kind != Kind || other.Fallen || other.Band != Band || !other.Hostile) continue;
            alone = false;
            if (other.Current is Mode.Hunt or Mode.Rest && other.HeroFar < 9f && Hero.Facing.Dot(-other.ToHero.Normalized()) < mine - .02f) return false;
        }
        // They give each other the time to get around the hero, but not for ever.
        return alone || mine < .1f || StateTime > 4.5f;
    }

    /// <summary>The hero holds fire against it.</summary>
    private bool Torched(float reach) => Hero is { TorchLit: true } && HeroFar < reach && Hero.Facing.Dot(-ToHero.Normalized()) > (Hero.Brandishing ? -.2f : .2f);

    private void Approach(Vector3 to, float far, float dt)
    {
        var way = to / Mathf.Max(far, .01f);
        float side = _serial % 2 == 0 ? 1f : -1f, speed = Haste > 0f ? 1.4f : 1f;
        float ring = Kind.Verses.Length > 0 ? Kind.Verses.Min(v => v.Far) : 2f;
        Vector3 go;
        float pace = Kind.Run * speed;
        switch (Kind.Way)
        {
            case Way.Root:
                Steer(Vector3.Zero, 0f, dt);
                Face(to, dt, Kind.Turn);
                Look.Play("Idle", .2f);
                return;
            case Way.Shoot:
            case Way.Drum:
                float close = Kind.Way == Way.Drum ? 8f : 5.5f, wide = Kind.Way == Way.Drum ? 15f : 14f;
                if (far < close) { go = Bypass.Around(this, -way, dt); if (HomeFar > Kind.Leash * .8f) go = way.Rotated(Vector3.Up, side * 1.7f); }
                else if (far > wide || !_sees && Kind.Way == Way.Shoot) go = Bypass.Around(this, way, dt);
                else { Halt(to, dt); return; }
                break;
            case Way.Ghost:
                if (far > 13f) (go, pace) = (way, Kind.Run);
                else if (far < 4.5f && Kind.Id == "lantern") (go, pace) = (-way, Kind.Run);
                else (go, pace) = (way.Rotated(Vector3.Up, side * 1.5f), Kind.Walk * .5f);
                Steer(go, pace, dt, 4f);
                Face(to, dt, Kind.Turn);
                Look.Play(Look.Has("Walk") ? "Walk" : "Idle", .3f);
                return;
            case Way.Pack:
                // One stays in front and is seen. The others are on their way behind the hero.
                int rank = 0;
                foreach (var other in All) if (other != this && other.Kind == Kind && other.Hostile && other._serial < _serial) rank++;
                float want = rank == 0 ? .35f : rank % 2 == 1 ? 2.5f : -2.5f;
                float hold = Torched(8f) ? 7.5f : 5.2f;
                var spot = Hero.GlobalPosition + Hero.Facing.Rotated(Vector3.Up, want) * hold;
                var leg = Flat(spot - GlobalPosition);
                // Around, not through.
                if (far < hold + 1.5f && leg.Length() > 2f && leg.Normalized().Dot(way) > .2f) leg = way.Rotated(Vector3.Up, Mathf.Sign(way.Cross(leg).Y) * 1.45f);
                if (leg.Length() < .8f) { Halt(to, dt); return; }
                Steer(Bypass.Around(this, leg.Normalized(), dt), far > 9f ? pace : Kind.Run * .55f, dt);
                Face(far > 8f ? Flat(Velocity) : to, dt, Kind.Turn);
                Pace();
                return;
            default:
                if (_rest > 0f || Fitting(far) != null || far < ring + .4f && !MyTurn())
                {
                    // Waiting for its turn: around the hero, at a distance.
                    float space = Mathf.Max(ring + .9f, 3f) + _serial % 3 * .5f;
                    go = way.Rotated(Vector3.Up, side * (far > space ? 1.1f : 1.9f));
                    if (Fitting(far) != null && _rest <= 0f && Facing.Dot(way) < .8f) { Halt(to, dt); return; }
                    Steer(go, Kind.Walk * speed, dt);
                    Face(to, dt, Kind.Turn);
                    Pace();
                    return;
                }
                if (Kind.Way == Way.Guard && far < 6f) pace = Kind.Walk * 1.35f * speed;
                go = Bypass.Around(this, way, dt);
                if (Kind.Id == "spiderling" && far > 1.8f) go = go.Rotated(Vector3.Up, Mathf.Sin(Clock * 5.2f + _serial) * .75f);
                break;
        }
        Steer(go, pace, dt);
        Face(Kind.Way is Way.Guard or Way.Shoot or Way.Drum && go.Dot(way) > 0f ? to : go, dt, Kind.Turn);
        Pace();
        _stuck = Flat(Velocity).Length() < Kind.Walk * .3f || Mathf.Abs(ToHeroFull.Y) > 3f && far < 4f ? _stuck + dt : Mathf.Max(0f, _stuck - dt * 2f);
    }

    private void Halt(Vector3 to, float dt)
    {
        Steer(Vector3.Zero, 0f, dt);
        Face(to, dt, Kind.Turn);
        Look.Play("Idle", .2f);
    }

    protected void Rest(float seconds)
    {
        _rest = Haste > 0f ? seconds / 1.6f : seconds;
        // These do not stand still until it is their turn again.
        Enter(Kind.Way is Way.Swarm or Way.Shoot or Way.Drum or Way.Pack ? Mode.Hunt : Mode.Rest);
    }

    // ---- senses ---------------------------------------------------------------------------------------------------
    protected static Vector3 Flat(Vector3 v) => new(v.X, 0, v.Z);
    protected bool HeroAlive => Hero is { Hearts: > 0 };
    protected Vector3 ToHeroFull => Hero == null ? Facing * 999f : Hero.GlobalPosition - GlobalPosition;
    /// <summary>Over the ground.</summary>
    protected Vector3 ToHero => Flat(ToHeroFull);
    protected float HeroFar => ToHeroFull.Length();
    protected float HomeFar => Domain != null ? 0f : Flat(GlobalPosition - Home).Length();

    private bool SeesHero()
    {
        if (!HeroAlive || HeroFar > Kind.Sight * 1.8f) return false;
        if (HeroFar < 1.5f) return true;
        using var ray = PhysicsRayQueryParameters3D.Create(LockPoint, Hero.GlobalPosition + Vector3.Up * (Hero.Crouched ? .8f : 1.3f), Layers.World);
        using var hit = GetWorld3D().DirectSpaceState.IntersectRay(ray);
        return hit.Count == 0;
    }

    /// <summary>Whoever sneaks can come close from behind.</summary>
    private bool Notices()
    {
        if (!HeroAlive || HomeOfHeroFar > Kind.Leash + 4f) return false;
        float far = HeroFar;
        if (far < Kind.Near * Hero.Presence && (_sees || far < 2f)) return true;
        return _sees && far < Kind.Sight * Mathf.Min(1.15f, Hero.Presence + .1f) && Facing.Dot(ToHero.Normalized()) > .35f;
    }

    /// <summary>How far the hero is from where it belongs. Nobody starts what it would have to give up at once.</summary>
    protected float HomeOfHeroFar => Domain != null ? 0f : Hero == null ? 999f : Flat(Hero.GlobalPosition - Home).Length();

    /// <summary>It has seen the hero, and calls the others.</summary>
    protected virtual void Wake(bool calls)
    {
        if (!Calm) return;
        Enter(Mode.Alert);
        Look.Play(Look.Has("Alert") ? "Alert" : "Idle", .1f, 1f, true);
        Say(Kind.Alarm);
        _rest = 0f;
        foreach (var other in All)
        {
            if (other == this || other.Fallen || Band == 0 || other.Band != Band) continue;
            _hadMates = true;
            if (calls && other.Calm && other._rouse <= 0f && other.Kind.Ambush <= 0f) other._rouse = other.Rng.RandfRange(.2f, .8f);
        }
    }

    public virtual void Provoke() => Wake(true);

    /// <summary>Notices the hero after so many seconds, without calling the others.</summary>
    public virtual void Rouse(float seconds) => _rouse = Mathf.Max(.01f, seconds);

    // ---- walking ------------------------------------------------------------------------------------------------------
    protected void Steer(Vector3 direction, float speed, float dt, float accel = 14f)
    {
        var want = direction.LengthSquared() > 1e-4f ? direction.Normalized() * speed : Vector3.Zero;
        if (Current is not (Mode.Idle or Mode.Hidden) && Kind.Way != Way.Titan)
            foreach (var other in All)
            {
                if (other == this || other.Fallen || other.Kind.Way == Way.Fly) continue;
                var away = Flat(GlobalPosition - other.GlobalPosition);
                float space = Kind.Radius * Size + other.Kind.Radius * other.Size + .45f, d = away.Length();
                if (d > .01f && d < space) want += away / d * (space - d) * 2.4f;
            }
        if (want.LengthSquared() > .01f && !Airborne)
        {
            want = Water.Ashore(this, want, Kind.Floats ? 99f : Kind.Id == "deckhand" ? 1f : .65f);
            if (Brink(want)) want = Vector3.Zero;
        }
        var flat = Flat(Velocity).MoveToward(want, accel * dt);
        Velocity = new Vector3(flat.X, Velocity.Y, flat.Z);
    }

    /// <summary>A drop ahead that it would not survive. Looked at every few steps only.</summary>
    private bool Brink(Vector3 want)
    {
        if (_brinkWait-- > 0 && want.Dot(_brinkWay) > 0f) return _brink;
        _brinkWait = 5;
        _brinkWay = want;
        var ahead = GlobalPosition + want.Normalized() * (Kind.Radius * Size + .9f);
        using var ray = PhysicsRayQueryParameters3D.Create(ahead + Vector3.Up * 1.2f, ahead + Vector3.Down * 2.6f, Layers.World);
        using var hit = GetWorld3D().DirectSpaceState.IntersectRay(ray);
        return _brink = hit.Count == 0 && IsOnFloor();
    }

    protected void Face(Vector3 way, float dt, float sharp)
    {
        if (way.X * way.X + way.Z * way.Z < 1e-5f) return;
        Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(-way.X, -way.Z), 1f - Mathf.Exp(-sharp * dt));
    }

    /// <summary>The gait that fits its speed.</summary>
    protected void Pace()
    {
        float speed = Flat(Velocity).Length();
        if (speed < (Look.Clip == "Idle" ? .28f : .18f)) { Look.Play("Idle", .22f); return; }
        float threshold = Mathf.Lerp(Kind.Walk, Kind.Run, Look.Clip == "Run" ? .42f : .56f);
        bool run = Look.Has("Run") && speed > threshold;
        if (!run && !Look.Has("Walk")) { Look.Play("Idle", .22f); return; }
        Look.Play(run ? "Run" : "Walk", .15f, Mathf.Clamp(speed / (run ? Kind.Run : Kind.Walk), .4f, 1.8f));
    }

    /// <summary>seconds: how long a recording that loops is to last.</summary>
    protected Sfx.Voice Say((string Name, float Db, float Pitch) what, float louder = 0f, float seconds = 0f) =>
        what.Name == "" ? default : Keep(Sfx.Play(what.Name, LockPoint, what.Db + louder, what.Pitch / Mathf.Lerp(1f, Size, .6f), seconds: seconds));

    private readonly Sfx.Voice[] _voices = new Sfx.Voice[6];
    private int _voice;
    /// <summary>The warning before the blow that is on its way.</summary>
    private Sfx.Voice _tell;

    /// <summary>This sound belongs to it, and ends when it falls or leaves.</summary>
    protected Sfx.Voice Keep(Sfx.Voice voice) => _voices[_voice = (_voice + 1) % _voices.Length] = voice;

    private void Hush()
    {
        foreach (var voice in _voices) voice.End();
    }

    // ---- being hit -------------------------------------------------------------------------------------------------------
    /// <summary>In the middle of an opening: everything counts twice.</summary>
    public bool Bared => Dazed > 0f || Now is { } blow && blow.Open.To > 0 && Into >= blow.Open.From * Blow.F && Into <= blow.Open.To * Blow.F;

    /// <summary>Its shield is between it and whoever strikes.</summary>
    public bool Guarding => Kind.Way == Way.Guard && !Fallen && Dazed <= 0f && !Calm && Current is not Mode.Stagger
        && (Now == null || Now.Clip == "Shove" || Now.Open.To > 0 && Now.Clip != "Reel" && Into < Now.Open.From * Blow.F);

    public virtual bool TakeHit(in HitInfo hit)
    {
        if (Fallen || _leaving || Look.Shown < .3f && Vanishing) return false;
        bool front = Facing.Dot(-hit.Direction) > .25f && !hit.Through(this);
        // A jar, a stone or a cube of iron from the hands.
        bool cargo = hit.Ranged && hit.Weapon == null && !hit.Reflected;
        if (Guarding && front && Shields(hit, cargo)) return false;
        if (Kind.Id == "rimeback" && Now is { Clip: "Folded" or "Fold" } && Into > .15f) { Rebuff(hit); return false; }
        if (Kind.Id == "spouter" && Shut) { Ring(hit, "stone_knock"); return false; }
        if (Kind.Id == "jelly" && Now is { Clip: "Spark" } && Into < Now.First && !hit.Ranged) Smite(1, 5f, false, GlobalPosition);

        // A blade puts it out. Whatever hits it from afar only lights the fuse.
        if (Kind.Id == "cinderling" && hit.Ranged) { Fx.Flash(Look.Root); Kindle(); return true; }

        int damage = hit.Damage;
        bool twice = Bared || Calm && (hit.Ranged && !hit.Critical || !front);
        if (Kind.Id == "golem" && !Bared) { twice = !front; if (front) damage = Mathf.Max(1, damage / 2); }
        if (twice) damage *= 2;
        // It takes whatever flies into its mouth, and has to cough it up.
        if (Kind.Id == "gulper" && cargo && Current != Mode.Hidden) { damage += 4; Dazed = 5f; }
        Wound(damage, hit.Heavy || twice, hit.Direction * hit.Knockback, cargo && hit.Damage > 1 || hit.Reflected);
        return true;
    }

    /// <summary>Damage from anything. push throws it back, breaks makes it stagger in any case.</summary>
    protected void Wound(int damage, bool heavy, Vector3 push, bool breaks = false)
    {
        Health = Mathf.Max(0, Health - damage);
        Fx.Flash(Look.Root);
        Fx.DamageNumber(this, damage, heavy, Kind.Height * Size + .25f);
        if (Health == 0) { Die(push); return; }
        Say(Kind.Pain);
        _shaken += damage;
        _shakenFor = 3f;
        if (Calm) { Wake(true); Enter(Mode.Hunt); }
        bool firm = Now is { Firm: true } || Airborne;
        if (!breaks && (firm || _shaken < Kind.Poise)) { if (!Airborne && Kind.Poise < 9) Velocity += push * .12f; return; }
        _shaken = 0f;
        Tumble(push * .6f);
    }

    protected void Tumble(Vector3 push)
    {
        Enter(Mode.Stagger);
        Velocity = push with { Y = Mathf.Min(push.Y, 2f) };
        if (Kind.Way == Way.Root) Velocity = Vector3.Zero;
        Look.Play("Hit", .06f, 1f, true);
    }

    private bool Shields(in HitInfo hit, bool cargo)
    {
        bool breaks = cargo && hit.Damage > 1 || hit.Reflected || !hit.Ranged && hit.Weapon is WeaponId.Greatsword or WeaponId.Axe && hit.Damage > 1;
        if (breaks)
        {
            Ring(hit, "clang", 3f);
            Dazed = 2.2f;
            Tumble(hit.Direction * 3f);
            Sfx.Play("wall_break", LockPoint, -8f, 1.6f);
            return !cargo;   // a stone also hurts, a blade has done its work at the shield
        }
        Ring(hit, "block");
        if (Kind.Id == "knight" && Now == null && !hit.Ranged && HeroFar < 3.4f && Kind.Of("Riposte") is { } answer) Answer(answer);
        return true;
    }

    /// <summary>The blow glances off.</summary>
    protected void Ring(in HitInfo hit, string sound, float db = 0f)
    {
        var at = hit.Ranged ? hit.Point : LockPoint - hit.Direction * Kind.Radius * Size;
        Fx.Sparks(GetParent(), at, false);
        Sfx.Play(sound, at, db, 1f);
        if (Calm) Wake(true);
    }

    private void Rebuff(in HitInfo hit)
    {
        Ring(hit, "clang");
        VaultKit.Shatter(GetParent(), LockPoint, new Color("c8f1ff"), 16, 5f, true);
        if (!hit.Ranged && HeroAlive && HeroFar < 4f) Hero.ReceiveHit(new HitInfo { Source = this, Origin = GlobalPosition, Direction = ToHero.Normalized(), Damage = 0, Knockback = 9f, Heavy = true });
    }

    protected virtual bool Shut => false;

    /// <summary>A drum has reached it.</summary>
    internal void Drive(float seconds)
    {
        if (Fallen || Kind.Way is Way.Drum or Way.Titan or Way.Root) return;
        Haste = seconds;
        Look.Tint(new Vector3(1.32f, .93f, .8f));
        if (Calm) Wake(false);
    }

    // ---- fire ----------------------------------------------------------------------------------------------------------------
    public bool CanBurn => Kind.Burns && !Fallen && _burning <= 0f && Kind.Way != Way.Titan;
    public Vector3 Tinder => LockPoint;
    public float Touch => Kind.Radius * Size + .75f;

    public virtual void Ignite()
    {
        if (!CanBurn) return;
        _burning = 3.3f;
        _sear = 0f;
        Sfx.Play("torch_light", LockPoint);
        if (Calm) Wake(true);
    }

    private void Burn(float dt)
    {
        _burning -= dt;
        if (_sear > 0f) return;
        _sear = .8f;
        VaultKit.Shatter(GetParent(), LockPoint, VaultKit.Flame, 12, 3f, true);
        Wound(2, false, Vector3.Zero, true);
    }

    // ---- the end -----------------------------------------------------------------------------------------------------------------
    protected virtual void Die(Vector3 push)
    {
        Health = 0;
        Enter(Mode.Dead);
        CollisionLayer = 0;
        CollisionMask = Layers.World;
        Velocity = push * .5f;
        Look.Play("Death", .08f, 1f, true);
        Hush();
        Say(Kind.Cry);
        if (Kind.Burns) RemoveFromGroup(IBurns.Group);
        Fell?.Invoke(this);
        Spoils();
    }

    protected virtual void Spoils()
    {
        if (Size < .8f) return;
        if (Kind.Id == "bogling")
        {
            var side = Facing.Cross(Vector3.Up);
            foreach (float s in new[] { -1f, 1f })
            {
                var half = Put(GetParent(), Kind.Id, GlobalPosition + side * s * .6f + Vector3.Up * .25f, Yaw, Band, .62f);
                half.Home = Home;
                half.AtOnce();
                half.Velocity = side * s * 3f + Vector3.Up * 3.5f;
                half._rest = 1f + (s > 0f ? .5f : 0f);
                half.Enter(Mode.Rest);
            }
            VaultKit.Shatter(GetParent(), LockPoint, new Color("6f7f55"), 14, 3f);
        }
        if (Kind.Drop.Item != "" && Rng.Randf() < Kind.Drop.Chance) Forage.Lay(GetParent(), Kind.Drop.Item, GlobalPosition);
        else if (HeroAlive && Hero.Hearts < Hero.MaxHearts && Rng.Randf() < (Kind.Way == Way.Swarm ? .14f : .3f)) Pickup.Drop(GetParent(), GlobalPosition);
    }

    /// <summary>Lies there for a moment, sinks into the ground and is gone.</summary>
    protected virtual void Lie(float dt)
    {
        Steer(Vector3.Zero, 0f, dt, 7f);
        if (StateTime > 2.6f) { Look.Root.Position += Vector3.Down * dt * .45f * Mathf.Max(1f, Kind.Height * .5f); Look.Want = 0f; }
        if (StateTime > 4.6f) QueueFree();
    }

    // For the tests.
    public virtual void Bruise(int damage) => Wound(damage, false, Vector3.Zero);
    public string ModeName => Current.ToString();
    public string NowClip => Now?.Clip ?? "";
    public float IntoBlow => Into;
    public float Seen => Look.Shown;
}
