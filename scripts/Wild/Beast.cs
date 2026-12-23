using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.World;

namespace HeroQuest.Wild;

/// <summary>
/// Everything that walks, hops or crawls. Calm animals graze, wander about their home and rest, and take no notice of
/// the hero in the distance. What happens when he comes too close depends on their temper, and on the ways of each kind.
/// </summary>
public partial class Beast : Animal
{
    public enum Mode { Calm, Roam, Rest, Watch, Flee, Warn, Hunt, Strike, Circle, Rush, Dazed, Leap, Ball, Bathe, Stagger, Dead }
    public Mode Current { get; private set; } = Mode.Calm;
    public override string Doing => Current.ToString();
    public override bool Hostile => !Fallen && Current is Mode.Hunt or Mode.Strike or Mode.Circle or Mode.Rush or Mode.Warn && Kind.Damage > 0 && _prey == null;
    protected override bool Slippery => !Fallen && Kind.Id is "frog" or "crab" && Hero is { Presence: < .6f };

    /// <summary>Ledges it may leap to, for those who live on cliffs.</summary>
    public Vector3[] Ledges = System.Array.Empty<Vector3>();

    private const float RearLength = 76f / 30f, LeapFrom = 6f / 30f, LeapTo = 20f / 30f;
    private Vector3 _goal, _way = Vector3.Forward, _leapFrom, _push;
    private float _next = 1f, _cool, _turn, _stuck, _patience, _dodge, _hunger, _leapTime, _leapRest, _wedged;
    private bool _struck, _roared, _wet;
    private Animal _prey;
    private static ulong _lastBite;

    private Vector3 Ground => new(GlobalPosition.X, 0, GlobalPosition.Z);
    private bool Is(Ways way) => Kind.Is(way);
    private void Enter(Mode mode) => (Current, StateTime, _struck) = (mode, 0f, false);

    public override void _Ready()
    {
        base._Ready();
        _next = Rng.RandfRange(.5f, 6f);
        _hunger = Rng.RandfRange(4f, 18f);
        _goal = Home;
        if (Rng.Randf() < .3f && !Is(Ways.Shore) || Kind.Hours == Hours.Night && DayNight.Of(this) is { Night: false }) Enter(Mode.Rest);
    }

    // ---- senses ------------------------------------------------------------------------------------------
    protected override void Sense()
    {
        if (Current is Mode.Leap or Mode.Ball or Mode.Stagger or Mode.Dazed or Mode.Strike or Mode.Rush) return;
        if (Kind.Temper != Temper.Fierce && Predator(Kind.Damage > 0 ? 5f : 9f) is { } foe)
        {
            Fright = foe.GlobalPosition;
            if (Is(Ways.Ball)) { Enter(Mode.Ball); return; }
            if (Current != Mode.Flee) Run();
            return;
        }
        if (Fright is { } noise && Current is Mode.Calm or Mode.Roam or Mode.Rest or Mode.Watch) { if (Is(Ways.Ball)) Enter(Mode.Ball); else Run(); return; }
        switch (Kind.Temper)
        {
            case Temper.Timid: Shy(); break;
            case Temper.Stubborn: Stand(); break;
            default: Prowl(); break;
        }
    }

    private void Shy()
    {
        if (Current == Mode.Flee || Current == Mode.Bathe && Far > Kind.Near * .8f) return;
        if (Notices(Kind.Near))
        {
            Fright = Hero.GlobalPosition;
            Say(Kind.Alarm);
            Warn(Hero.GlobalPosition);
            Run();
        }
    }

    /// <summary>Those who stand their ground look up shortly before it is too late. That is the only warning.</summary>
    private float Warning => Kind.Near * 1.8f;

    private void Stand()
    {
        if (Current is Mode.Flee or Mode.Hunt) return;
        bool close = Notices(Kind.Near);
        if (close && Is(Ways.Ball)) { Say(Kind.Alarm); Enter(Mode.Ball); return; }
        if (close && Kind.Damage > 0 && _cool <= 0f) { Hostilities(true); Enter(Mode.Hunt); return; }
        // Whoever comes running drives a goat up the wall.
        if (Is(Ways.Cliffs) && Ledges.Length > 0 && Hero is { Presence: > 1f } && Notices(Kind.Near * 3f)) { Fright = Hero.GlobalPosition; Say(Kind.Alarm); Run(); }
        else if (Current is Mode.Calm or Mode.Roam or Mode.Rest && !Is(Ways.Ball) && Notices(Warning))
        {
            Say(Kind.Alarm, -2f);
            Enter(Mode.Watch);
        }
    }

    private void Prowl()
    {
        if (Current is Mode.Hunt or Mode.Circle or Mode.Warn && _prey == null) return;
        if (_cool > 0f || Hero == null || Hero.InWater || Kind.Hours == Hours.Night && Current == Mode.Rest && Far > 6f) return;
        if (Notices(Kind.Near)) Rouse();
    }

    private void Rouse()
    {
        _prey = null;
        _patience = 7f;
        _roared = false;
        if (Is(Ways.Rears)) { Say(Kind.Alarm); Enter(Mode.Warn); Play("Rear", .2f, true); }
        else
        {
            Say(Kind.Alarm);
            Enter(Is(Ways.Charge) ? Mode.Warn : Mode.Hunt);
        }
        if (Is(Ways.Pack))
            foreach (var node in All)
                if (node is Beast mate && mate != this && mate.Kind == Kind && !mate.Fallen && mate.Current is Mode.Calm or Mode.Roam or Mode.Rest or Mode.Watch && mate.GlobalPosition.DistanceSquaredTo(GlobalPosition) < 900f) mate.Join();
    }

    private void Join() { _prey = null; _patience = 7f; Enter(Mode.Circle); _next = Rng.RandfRange(1f, 3f); }

    public override void Alarm(Vector3 from)
    {
        if (Fallen || Current is Mode.Flee or Mode.Strike or Mode.Rush or Mode.Leap or Mode.Hunt or Mode.Circle) return;
        base.Alarm(from);
        if (Kind.Temper == Temper.Fierce) { if (HeroAlive && Far < Kind.Give) Rouse(); }
        else if (Is(Ways.Ball)) Enter(Mode.Ball);
        else if (Kind.Damage > 0 && !Is(Ways.Cliffs)) Enter(Mode.Watch);
        else Run();
    }

    // ---- what it does -----------------------------------------------------------------------------------------
    protected override void Think(float dt)
    {
        _cool -= dt;
        _leapRest -= dt;
        switch (Current)
        {
            case Mode.Calm: Calm(dt); break;
            case Mode.Roam: Roam(dt); break;
            case Mode.Rest: Halt(dt); Play("Rest", .5f); if (StateTime > _next + 14f && !(Kind.Hours == Hours.Night && DayNight.Of(this) is { Night: false })) Settle(); break;
            case Mode.Watch: Watch(dt); break;
            case Mode.Flee: Flee(dt); break;
            case Mode.Warn: Threaten(dt); break;
            case Mode.Hunt: Hunt(dt); break;
            case Mode.Strike: Strike(dt); break;
            case Mode.Circle: Circle(dt); break;
            case Mode.Rush: Rush(dt); break;
            case Mode.Dazed: Halt(dt, 8f); Play("Hit", .1f, StateTime - dt <= 0f, .5f); if (StateTime > 2.2f) { _cool = 1f; Enter(Mode.Hunt); } break;
            case Mode.Leap: Leap(dt); break;
            case Mode.Ball: Halt(dt); Play("Curl", .1f); if (StateTime > 4f && Far > Kind.Near * 1.6f) { Fright = null; Settle(); } break;
            case Mode.Bathe: Bathe(dt); break;
            case Mode.Stagger: Halt(dt, 10f); if (StateTime > .42f) After(); break;
        }
    }

    private void Settle()
    {
        Enter(Mode.Calm);
        _next = Rng.RandfRange(2.5f, 9f);
        // Now and then one lifts its head, at nothing in particular.
        float dice = Rng.Randf();
        if (dice > .88f && Has("Look")) { _next = Rng.RandfRange(1.5f, 3.5f); Play("Look", .25f); }
        else Play(dice < .62f && Has("Graze") ? "Graze" : "Idle", .3f);
    }

    private void Calm(float dt)
    {
        Halt(dt);
        if (Clip is not ("Graze" or "Idle" or "Look")) Play("Idle", .3f);
        if (StateTime > 6f) Fright = null;
        if (Kind.Prey.Length > 0 && (_hunger -= dt) <= 0f) { _hunger = Rng.RandfRange(9f, 22f); if (Stalk()) return; }
        // Nobody stands alone far away from the others.
        bool astray = Leader is { Fallen: false } && Leader.GlobalPosition.DistanceTo(GlobalPosition) > (Leader.Young ? 1.5f : 7f);
        if (StateTime < _next && !astray) return;
        float dice = Rng.Randf();
        if (!astray && dice < .1f && Has("Rest") && !Is(Ways.Cliffs)) { Enter(Mode.Rest); _next = Rng.RandfRange(4f, 20f); return; }
        if (!astray && dice < .34f) { Settle(); return; }
        if (Is(Ways.Shore) && dice > .72f && Shore(out var pool)) { _goal = pool; Enter(Mode.Flee); Fright = null; _patience = 9f; return; }
        if (Is(Ways.Cliffs) && Ledges.Length > 1 && dice > .55f && Ledge(null) is { } next) { Jump(next); return; }
        var around = Leader is { Fallen: false } ? Leader.GlobalPosition : Home;
        float reach = Leader is { Fallen: false } ? 5.5f : Kind.Range;
        if (Ledges.Length > 0) (around, reach) = (GlobalPosition, 1.3f);
        for (int i = 0; i < 6; i++)
        {
            var spot = around + Painter.Radial(Rng.Randf() * Mathf.Tau) * reach * Mathf.Sqrt(Rng.Randf());
            // Not on its own accord into the arms of somebody it would run away from. It knows nothing of those who sneak.
            if (!Fits(spot) || Kind.Temper == Temper.Timid && Hero is { Hearts: > 0, Presence: > .5f } && Flat(spot - Hero.GlobalPosition).Length() < Kind.Near) continue;
            _goal = spot;
            Enter(Mode.Roam);
            _next = Rng.RandfRange(4f, 11f);
            return;
        }
        Settle();
    }

    /// <summary>Whether it would set foot there.</summary>
    private bool Fits(Vector3 spot)
    {
        if (Water.At(spot, out var wet) && wet.Depth > (Is(Ways.Shore) ? .25f : .45f)) return false;
        return World.Island.Land.Current is not { } land || land.NormalAt(spot.X, spot.Z).Y > .74f && Mathf.Abs(land.HeightAt(spot.X, spot.Z) - GlobalPosition.Y) < 9f;
    }

    private void Roam(float dt)
    {
        var to = Flat(_goal - GlobalPosition);
        if (to.Length() < .5f || StateTime > _next || _stuck > 1.2f) { _stuck = 0f; Settle(); return; }
        Go(to, Kind.Walk, dt, 4f);
        Gait();
    }

    private void Watch(float dt)
    {
        Halt(dt);
        Play(Has("Look") ? "Look" : "Idle", .2f);
        if (Hero != null && Far < Warning * 1.5f) Face(Flat(ToHero), dt, 5f);
        if (StateTime > 2.5f && !Notices(Warning)) Settle();
        // After a while the grass is more interesting again.
        else if (StateTime > 11f && Hero is { Presence: < .8f }) Settle();
    }

    // ---- running away -------------------------------------------------------------------------------------------
    private void Run()
    {
        _patience = Rng.RandfRange(4.5f, 7f);
        _turn = 0f;
        Hostilities(false);
        if (Is(Ways.Shore) && Shore(out var pool)) _goal = pool;
        else _goal = Vector3.Inf;
        if (Is(Ways.Cliffs) && Ledges.Length > 0 && Ledge(Fright) is { } next) { Jump(next); return; }
        Enter(Mode.Flee);
    }

    private void Flee(float dt)
    {
        var fear = Fright ?? GlobalPosition + Facing;
        if (HeroAlive && Far < Kind.Near * 1.8f && Fright != null) Fright = fear = Hero.GlobalPosition;
        if (_goal != Vector3.Inf)
        {
            // Into the water.
            if (Water.At(GlobalPosition, out var wet) && wet.Depth > (Kind.Id == "frog" ? .3f : .6f)) { Splash(wet.Level); Enter(Mode.Bathe); return; }
            var to = Flat(_goal - GlobalPosition);
            Go(to.Length() > .4f ? to : Facing, Fright == null ? Kind.Walk : Kind.Run, dt, 14f, true);
            Gait();
            if (StateTime > 9f) Settle();
            return;
        }
        if ((_turn -= dt) <= 0f)
        {
            _turn = Is(Ways.Zigzag) ? Rng.RandfRange(.35f, .6f) : .4f;
            _dodge = Is(Ways.Zigzag) ? (_dodge > 0f ? -1f : 1f) * Rng.RandfRange(.5f, 1.1f) : Rng.RandfRange(-.25f, .25f);
            var away = Flat(GlobalPosition - fear);
            if (away.LengthSquared() < .01f) away = Facing;
            away = away.Normalized();
            if (Leader is { Fallen: false } first && first.Fright != null) away = (away + Flat(first.GlobalPosition - GlobalPosition).Normalized() * .35f).Normalized();
            _way = Open(away.Rotated(Vector3.Up, _dodge));
        }
        Go(_way, Kind.Run * Mathf.Lerp(1f, .8f, Mathf.Clamp(StateTime / 6f, 0f, 1f)), dt, 22f);
        Gait();
        if (Is(Ways.Cliffs) && Ledges.Length > 0 && _leapRest <= 0f && Ledge(fear) is { } up) { Jump(up); return; }
        bool safe = Flat(GlobalPosition - fear).Length() > Kind.Sight * 1.15f || StateTime > _patience + 3f;
        if (StateTime > 1.2f && safe) { Fright = null; Settle(); }
    }

    /// <summary>The first way near this one that is not blocked by rock, water or an abyss.</summary>
    private Vector3 Open(Vector3 way)
    {
        var from = GlobalPosition + Vector3.Up * Mathf.Max(.25f, Kind.Height * .5f);
        var space = GetWorld3D().DirectSpaceState;
        foreach (float turn in new[] { 0f, .6f, -.6f, 1.2f, -1.2f, 1.9f, -1.9f })
        {
            var dir = way.Rotated(Vector3.Up, turn);
            using var ray = PhysicsRayQueryParameters3D.Create(from, from + dir * 3f, Layers.World);
            var hit = space.IntersectRay(ray);
            if (hit.Count > 0 && ((Vector3)hit["normal"]).Y < .7f) continue;
            if (Water.At(GlobalPosition + dir * 2.4f, out var wet) && wet.Depth > .5f) continue;
            if (World.Island.Land.Current is { } land)
            {
                var there = land.On(GlobalPosition.X + dir.X * 2.2f, GlobalPosition.Z + dir.Z * 2.2f);
                if (Mathf.Abs(there.Y - GlobalPosition.Y) > 2f) continue;
            }
            return dir;
        }
        return way.Rotated(Vector3.Up, Mathf.Pi);
    }

    /// <summary>The closest deep water.</summary>
    private bool Shore(out Vector3 pool)
    {
        for (float r = 2f; r < 22f; r += 2.5f)
            for (int i = 0; i < 10; i++)
            {
                pool = GlobalPosition + Painter.Radial(i * Mathf.Tau / 10f + r) * r;
                if (Water.At(pool, out var wet) && wet.Depth > .8f) return true;
            }
        pool = Vector3.Inf;
        return false;
    }

    private void Splash(float level)
    {
        _wet = true;
        Sfx.Play(Kind.Height > .5f ? "splash" : "fish_leap", GlobalPosition, Kind.Height > .5f ? -7f : -3f);
        Player.WaterFx.Burst(GetParent(), GlobalPosition with { Y = level }, Kind.Height > .5f ? 1f : .45f);
    }

    /// <summary>In the water, with the root at the surface.</summary>
    private void Bathe(float dt)
    {
        if (!Water.At(GlobalPosition, out var wet)) { Settle(); return; }
        bool scared = Fright != null && StateTime < 6f || Far < Kind.Near * .9f && HeroAlive;
        if (scared && HeroAlive) Fright = Hero.GlobalPosition;
        if ((_turn -= dt) <= 0f)
        {
            _turn = Rng.RandfRange(1.2f, 3.5f);
            _way = scared ? Flat(GlobalPosition - (Fright ?? Home)).Normalized() : Painter.Radial(Rng.Randf() * Mathf.Tau);
            for (int i = 0; i < 8 && !(Water.At(GlobalPosition + _way * 3f, out var next) && next.Depth > .55f); i++) _way = _way.Rotated(Vector3.Up, .8f);
        }
        bool idle = !scared && Mathf.PosMod(Clock, 17f) > 8f;
        var goal = _way * (idle ? 0f : scared ? Kind.Run * .8f : Kind.Walk) + wet.Flow * .6f;
        var flat = Flat(Velocity).MoveToward(goal, 5f * dt);
        float low = Kind.Id == "frog" ? .02f : 0f;
        Velocity = new Vector3(flat.X, (wet.Level - low - GlobalPosition.Y) * 5f, flat.Z);
        if (!idle) Face(_way, dt, 3f);
        Play(idle ? Has("Float") ? "Float" : Has("Bob") ? "Bob" : "Swim" : "Swim", .4f, false, idle ? .7f : scared ? 1.6f : 1f);
        if (scared || StateTime < 16f + _patience * 3f) return;
        // Time to dry.
        Fright = null;
        var home = Flat(Home - GlobalPosition);
        Velocity = Velocity.MoveToward(home.Normalized() * Kind.Walk * 1.6f, 6f * dt) with { Y = Velocity.Y };
        Face(home, dt, 4f);
        if (wet.Depth < .5f || home.Length() < 1f) { _wet = false; Settle(); _goal = Home; Enter(Mode.Roam); _next = 9f; }
    }

    // ---- ledges ----------------------------------------------------------------------------------------------------
    private Vector3? Ledge(Vector3? fear)
    {
        Vector3? best = null;
        float most = -99f;
        foreach (var spot in Ledges)
        {
            var to = spot - GlobalPosition;
            float flat = Flat(to).Length();
            if (flat is < 1.8f or > 8.5f || to.Y is > 5.2f or < -6f) continue;
            float worth = fear is { } from ? (spot.DistanceTo(from) - GlobalPosition.DistanceTo(from)) + to.Y * .5f : Rng.RandfRange(0f, 4f) - Flat(spot - Home).Length() * .12f;
            if (worth > most && (fear == null || worth > .8f)) (best, most) = (spot, worth);
        }
        return best;
    }

    private void Jump(Vector3 to)
    {
        (_leapFrom, _goal) = (GlobalPosition, to);
        _leapTime = .42f + Flat(to - GlobalPosition).Length() * .05f + Mathf.Max(0f, to.Y - GlobalPosition.Y) * .05f;
        _way = Flat(to - GlobalPosition).Normalized();
        Enter(Mode.Leap);
        Play("Leap", .08f, true, (LeapTo - LeapFrom) / _leapTime);
    }

    private void Leap(float dt)
    {
        float rate = (LeapTo - LeapFrom) / _leapTime, off = LeapFrom / rate;
        Face(_way, dt, 16f);
        Velocity = Vector3.Zero;
        float t = Mathf.Clamp((StateTime - off) / _leapTime, 0f, 1f);
        if (t > 0f)
        {
            float rise = _goal.Y - _leapFrom.Y, arc = .7f + Mathf.Max(0f, rise) * .35f + Mathf.Max(0f, -rise) * .1f;
            var at = _leapFrom.Lerp(_goal, t) + Vector3.Up * (4f * arc * t * (1f - t));
            // Over the edge of the rock, not through it.
            if (World.Island.Land.Current is { } land) at.Y = Mathf.Max(at.Y, land.HeightAt(at.X, at.Z));
            GlobalPosition = at;
        }
        if (t < 1f) return;
        GlobalPosition = _goal;
        Say(Kind.Step, 4f);
        Fx.Dust(GetParent(), _goal, .5f);
        if (Rng.Randf() < .3f) VaultKit.Shatter(GetParent(), _goal, new Color("8f8a82"), 5, 2f);
        _leapRest = Rng.RandfRange(.15f, .5f);
        if (Fright is { } fear && fear.DistanceTo(GlobalPosition) < Kind.Sight && Ledge(fear) is { } next) { Jump(next); return; }
        Fright = null;
        Settle();
    }

    // ---- attacking ---------------------------------------------------------------------------------------------------
    private void Threaten(float dt)
    {
        Halt(dt);
        Face(Flat(ToHero), dt, 6f);
        if (Is(Ways.Rears))
        {
            if (!_roared && StateTime > .75f) { _roared = true; Say("bear_roar", 2f); DungeonDirector.Rumble(this, .06f, 16f); }
            if (StateTime < RearLength) return;
            // It has given fair warning.
            if (HeroAlive && Far < Kind.Near * 1.25f) { _cool = 0f; Enter(Mode.Hunt); }
            else { _cool = 2f; Enter(Mode.Watch); }
            return;
        }
        Play("Look", .15f);
        if (StateTime > .7f) { _cool = 0f; Enter(Mode.Hunt); }
    }

    /// <summary>The light of a fire or a torch held against them stops the pack.</summary>
    private bool Dazzled => Is(Ways.Pack) && Hero != null && (Fires.Over(Hero.GlobalPosition) != null || Fires.Over(GlobalPosition + _way * 1.5f, .8f) != null || Hero.Brandishing && Far < 5f && Hero.Facing.Dot(Flat(-ToHero).Normalized()) > .2f);

    private void Hunt(float dt)
    {
        if (_prey != null) { Chase(dt); return; }
        var to = Flat(ToHero);
        float dist = to.Length(), up = ToHero.Y;
        bool lost = !HeroAlive || dist > Kind.Give || Flat(GlobalPosition - Home).Length() > Kind.Give * 1.6f;
        bool away = Hero is { InWater: true } || Mathf.Abs(up) > 2.6f || up > 1.5f && dist < 6f || _stuck > 1.5f;
        _patience = away || Dazzled ? _patience - dt : Mathf.Min(7f, _patience + dt);
        if (lost || _patience < 0f) { GiveUp(); return; }
        if (Kind.Temper == Temper.Stubborn && dist > Kind.Near * 1.7f) { GiveUp(); return; }
        if (Is(Ways.Pack) && (Dazzled || Health <= 1)) { if (Health <= 1) { Fright = Hero.GlobalPosition; Run(); } else Enter(Mode.Circle); return; }
        if (Is(Ways.Charge) && _cool <= 0f && dist is > 3.2f and < 13f && Mathf.Abs(up) < 1.6f)
        {
            Say("boar_squeal");
            _way = to.Normalized();
            Enter(Mode.Rush);
            return;
        }
        if (dist < Kind.Reach * .82f && Mathf.Abs(up) < 1.5f && _cool <= 0f)
        {
            ulong now = Engine.GetPhysicsFrames();
            if (Is(Ways.Pack) && now > _lastBite && now - _lastBite < 45) { Enter(Mode.Circle); _next = Rng.RandfRange(.8f, 1.8f); return; }
            _lastBite = now;
            Enter(Mode.Strike);
            Play("Attack", .08f, true);
            if (Kind.Id is "wolf") Say("wolf_bite");
            else if (Kind.Id is "bear") Say("bear_growl");
            return;
        }
        if (Kind.Walk * 2f > Kind.Run * 1.1f || dist < Kind.Reach * .75f || Kind.Id == "adder") { Halt(dt); Play("Look", .2f); }
        else
        {
            var ahead = to.Normalized();
            var way = _detour.Around(this, ahead, dt);
            Go(way, dist > 4f || Kind.Temper == Temper.Stubborn ? Kind.Run : Kind.Run * .7f, dt, 16f);
            Gait();
            if (way != ahead) return;
        }
        Face(to, dt, 8f);
    }

    private void Strike(float dt)
    {
        var to = Flat(ToHero);
        Face(to, dt, StateTime < Kind.Strike - .12f ? 9f : 0f);
        // One leap into the blow. Those who wait for their prey stay where they are.
        bool lunge = StateTime > Kind.Strike - .18f && StateTime < Kind.Strike + .02f && Kind.Solid;
        var flat = Flat(Velocity).MoveToward(lunge ? Facing * 6.5f : Vector3.Zero, (lunge ? 60f : 26f) * dt);
        Velocity = new Vector3(flat.X, Velocity.Y, flat.Z);
        if (!_struck && StateTime >= Kind.Strike)
        {
            _struck = true;
            if (HeroAlive && to.Length() < Kind.Reach && Mathf.Abs(ToHero.Y) < 1.5f && (to.Length() < .5f || Facing.Dot(to.Normalized()) > .2f)) Bite();
        }
        if (StateTime < Kind.Swing) return;
        _cool = Rng.RandfRange(.7f, 1.5f) + (Is(Ways.Pack) ? .8f : 0f);
        if (Is(Ways.Pack)) { Enter(Mode.Circle); _next = Rng.RandfRange(1f, 2.6f); }
        else if (Kind.Temper == Temper.Stubborn && Kind.Give < 5f) { Hostilities(false); Enter(Mode.Watch); }
        else Enter(Mode.Hunt);
    }

    private void Bite() => Hero.ReceiveHit(new HitInfo { Source = this, Origin = GlobalPosition, Direction = Facing, Damage = Kind.Damage, Knockback = Kind.Knock, Heavy = Kind.Damage > 1 });

    /// <summary>Wolves walk around the hero and wait for their turn.</summary>
    private void Circle(float dt)
    {
        var to = Flat(ToHero);
        float dist = to.Length();
        bool dazzled = Dazzled;
        _patience -= dazzled || Hero is { InWater: true } ? dt : -dt * .5f;
        if (!HeroAlive || dist > Kind.Give || _patience < 0f) { GiveUp(); return; }
        if (!dazzled && StateTime > _next && _cool <= 0f && Engine.GetPhysicsFrames() - _lastBite > 40) { Enter(Mode.Hunt); _patience = Mathf.Min(_patience, 7f); return; }
        float wide = dazzled ? 8f : 4.6f, side = (GetInstanceId() & 2) == 0 ? 1f : -1f;
        var ahead = to.Normalized();
        _way = Open(ahead.Cross(Vector3.Up) * side + ahead * Mathf.Clamp((dist - wide) * .7f, -1.2f, 1.2f));
        bool fast = dist > wide + 4f;
        Go(_way, fast ? Kind.Run : 2.1f, dt, 14f);
        if (fast) Gait();
        else { Play("Stalk", .2f, false, Mathf.Clamp(Flat(Velocity).Length() / 1.3f, .5f, 2f)); Face(to, dt, 7f); }
        if (Mathf.PosMod(Clock, 3.7f) < dt) Say("wolf_growl", -4f);
    }

    /// <summary>A boar at full speed cannot turn. It stops at rocks and trees, or when it is out of breath.</summary>
    private void Rush(float dt)
    {
        if (StateTime < .3f) { Halt(dt); Play("Graze", .1f); Face(Flat(ToHero), dt, 12f); _way = Flat(ToHero).Normalized(); return; }
        _way = _way.Slerp(Flat(ToHero).Normalized(), Mathf.Min(1f, dt * .7f)).Normalized();
        Go(_way, Kind.Run, dt, 40f);
        Face(_way, dt, 14f);
        Gait();
        if (Mathf.PosMod(StateTime, .12f) < dt) Fx.Dust(GetParent(), GlobalPosition, .4f);
        var to = Flat(ToHero);
        if (!_struck && HeroAlive && to.Length() < Kind.Reach * .85f && Mathf.Abs(ToHero.Y) < 1.3f && Facing.Dot(to.Normalized()) > .35f)
        {
            _struck = true;
            Play("Attack", .05f, true, 1.6f);
            bool guarded = Hero.Guards(GlobalPosition);
            Bite();
            if (guarded) { Dizzy(); return; }
        }
        if (StateTime > .5f && IsOnWall() && GetWallNormal().Dot(_way) < -.6f && Flat(GetRealVelocity()).Length() < Kind.Run * .5f) { Dizzy(); return; }
        if (StateTime > 1.9f || StateTime > .8f && Facing.Dot(to.Normalized()) < -.2f && to.Length() > 3f) { _cool = Rng.RandfRange(.9f, 1.8f); Enter(Mode.Hunt); }
    }

    private void Dizzy()
    {
        Sfx.Play("gnarl_club", GlobalPosition, -4f);
        DungeonDirector.Rumble(this, .1f, 12f);
        VaultKit.Shatter(GetParent(), GlobalPosition + _way * .7f + Vector3.Up * .5f, new Color("6b5a46"), 14, 3.5f);
        Velocity = -_way * 2.5f;
        Enter(Mode.Dazed);
        Play("Hit", .05f, true, .5f);
    }

    private void GiveUp()
    {
        Hostilities(false);
        _cool = 4f;
        _stuck = 0f;
        Fright = null;
        _prey = null;
        _goal = Home;
        Enter(Mode.Roam);
        _next = 14f;
    }

    // ---- hunting for itself --------------------------------------------------------------------------------------------
    /// <summary>When the creeping ended and the running began.</summary>
    private float _sprint;
    /// <summary>Past walls and rocks, on the way to whatever it hunts.</summary>
    private readonly Detour _detour = new();

    private bool Stalk()
    {
        if (Leader != null || Kind.Temper == Temper.Fierce && Kind.Hours == Hours.Night && DayNight.Of(this) is { Night: false }) return false;
        Animal best = null;
        float near = 26f * 26f;
        foreach (var meal in All)
        {
            if (meal.Fallen || System.Array.IndexOf(Kind.Prey, meal.Kind.Id) < 0 || Mathf.Abs(meal.GlobalPosition.Y - GlobalPosition.Y) > 3f) continue;
            float d = meal.GlobalPosition.DistanceSquaredTo(GlobalPosition);
            if (d < near) (best, near) = (meal, d);
        }
        if (best == null) return false;
        _prey = best;
        _sprint = 0f;
        Enter(Mode.Hunt);
        return true;
    }

    private void Chase(float dt)
    {
        // Patient while it creeps up, but it cannot run for long.
        if (!IsInstanceValid(_prey) || _prey.Fallen || StateTime > 26f || StateTime - _sprint > 9f || _prey.GlobalPosition.DistanceTo(GlobalPosition) > 42f) { _prey = null; Settle(); return; }
        var to = Flat(_prey.GlobalPosition - GlobalPosition);
        float dist = to.Length();
        bool creep = _prey.Fright == null && dist > 6f;
        if (creep) _sprint = StateTime;
        Go(_detour.Around(this, to.Normalized(), dt), creep ? Kind.Walk * 1.5f : Kind.Run, dt, 18f);
        if (creep && Has("Stalk")) Play("Stalk", .2f); else Gait();
        if (dist < 7f) _prey.Alarm(GlobalPosition);
        if (dist > Kind.Radius + _prey.Kind.Radius + .55f || Mathf.Abs(_prey.GlobalPosition.Y - GlobalPosition.Y) > 1f) return;
        _prey.Devoured();
        _prey = null;
        _hunger = 90f;
        Enter(Mode.Calm);
        _next = 9f;
        Play("Graze", .2f);
    }

    // ---- getting hurt -----------------------------------------------------------------------------------------------------
    public override bool TakeHit(in HitInfo hit)
    {
        // Steel slides off the spines.
        if (Current == Mode.Ball && !Fallen && !hit.Ranged)
        {
            Sfx.Play("crab_click", GlobalPosition, 4f, .7f);
            Fx.Sparks(GetParent(), GlobalPosition + Vector3.Up * .1f, false);
            _push = hit.Direction * 5f;
            return false;
        }
        return base.TakeHit(hit);
    }

    protected override void Struck(in HitInfo hit)
    {
        Fright = hit.Origin;
        bool heavy = Kind.MaxPoise() > hit.Damage;
        if (Current is Mode.Leap or Mode.Rush || heavy && Current == Mode.Strike) return;
        _push = hit.Direction * hit.Knockback * (Kind.Solid ? .5f : 1f) / Mathf.Max(1f, Kind.Radius * 3f);
        Velocity = _push + Vector3.Up * Velocity.Y;
        Enter(Mode.Stagger);
        Play("Hit", .05f, true);
    }

    private void After()
    {
        if (Kind.Temper == Temper.Fierce) { Fright = null; if (Current != Mode.Warn && HeroAlive && Far < Kind.Give) { _patience = 7f; _prey = null; Enter(Is(Ways.Pack) ? Mode.Circle : Mode.Hunt); Rally(); } else Settle(); }
        else if (Kind.Damage > 0 && Far < Kind.Reach * 3.5f && HeroAlive && Kind.Solid) { Hostilities(true); _cool = 0f; Enter(Mode.Hunt); }
        else Run();
    }

    private void Rally()
    {
        if (!Is(Ways.Pack)) return;
        foreach (var node in All)
            if (node is Beast mate && mate != this && mate.Kind == Kind && !mate.Fallen && mate.Current is Mode.Calm or Mode.Roam or Mode.Rest or Mode.Watch) mate.Join();
    }

    protected override void Drop(Vector3 push)
    {
        Enter(Mode.Dead);
        Velocity = push;
        Play("Death", .1f, true);
    }

    protected override void Lie(float dt)
    {
        Halt(dt, 7f);
        if (Water.At(GlobalPosition, out var wet) && wet.Level - GlobalPosition.Y > .2f) Velocity = Velocity with { Y = (wet.Level - .12f - GlobalPosition.Y) * 3f };
        if (StateTime is > .72f and < .76f && Kind.Solid) Fx.Dust(GetParent(), GlobalPosition, 1f);
    }

    // ---- moving -------------------------------------------------------------------------------------------------------------
    private void Halt(float dt, float grip = 14f) { var v = Flat(Velocity).MoveToward(Vector3.Zero, grip * dt); Velocity = new Vector3(v.X, Velocity.Y, v.Z); }

    private void Go(Vector3 way, float speed, float dt, float grip, bool swims = false)
    {
        var want = way.Normalized() * speed;
        // Room for the others.
        var here = GlobalPosition;
        if (!Distant) foreach (var node in All)
            if (node is Beast mate && mate != this && !mate.Fallen)
            {
                var off = Flat(here - mate.GlobalPosition);
                float room = (Kind.Radius + mate.Kind.Radius) * 1.5f + .25f, d = off.Length();
                if (d > .01f && d < room) want += off / d * (room - d) * 3f;
            }
        if (!swims) want = Water.Ashore(this, want, .5f);
        var v = Flat(Velocity).MoveToward(want, grip * dt);
        Velocity = new Vector3(v.X, Velocity.Y, v.Z);
        if (Is(Ways.Sideways)) Face(want.Cross(Vector3.Up), dt, 9f);
        else Face(want, dt, speed > Kind.Walk * 1.5f ? 9f : 4f);
        _stuck = Flat(GetRealVelocity()).Length() < speed * .2f ? _stuck + dt : Mathf.Max(0f, _stuck - dt * 2f);
        Tread(dt, speed > Kind.Walk * 1.5f ? Kind.Height * 1.1f + .3f : Kind.Height * .5f + .15f);
    }

    /// <summary>The clip that goes with the speed.</summary>
    private void Gait()
    {
        float v = Flat(Velocity).Length();
        if (v < .12f) { Play("Idle", .25f); return; }
        bool runs = v > Mathf.Lerp(Kind.Walk, Kind.Run, .3f);
        if (runs) Play("Run", .14f, false, Mathf.Clamp(v / Kind.Run, .55f, 1.35f));
        else Play("Walk", .2f, false, Mathf.Clamp(v / Kind.Walk, .4f, 2.2f));
    }

    /// <summary>
    /// Wedged between two rocks without a foothold, or on the way down a cliff, a goat leaps to the nearest ledge.
    /// Whoever got under the ground comes up again.
    /// </summary>
    private void Free(World.Island.Land land, float dt)
    {
        var at = GlobalPosition;
        bool under = at.Y < land.HeightAt(at.X, at.Z) - 1.5f;
        bool falls = Ledges.Length > 0 && !Fallen && Velocity.Y < -13f;
        _wedged = !under && (IsOnFloor() || GetRealVelocity().Length() > 1f) ? 0f : _wedged + dt;
        if (_wedged < .35f && !falls) return;
        (_wedged, Velocity) = (0f, Vector3.Zero);
        if (Fallen || Ledges.Length == 0) { if (under) GlobalPosition = land.On(at.X, at.Z) + Vector3.Up * .1f; return; }
        var near = Ledges.MinBy(l => l.DistanceSquaredTo(at));
        if (under || falls && Far > 62f) GlobalPosition = near + Vector3.Up * .05f;
        else Jump(near);
    }

    /// <summary>So far away that nobody sees whether it walks around a tree.</summary>
    private bool Distant => World.Island.Land.Current != null && Far > 62f && Current is Mode.Calm or Mode.Roam or Mode.Rest;
    protected override int Pace => !Distant || Ledges.Length > 0 && !IsOnFloor() ? 1 : Far < 100f ? 3 : 6;
    protected override void Coast(float dt) { if (Ledges.Length == 0) GlobalPosition += Flat(Velocity) * dt; }

    protected override void Move(float dt)
    {
        if (Current == Mode.Leap) return;
        if (Current == Mode.Bathe) { GlobalPosition += Velocity * dt; Lean = Lean.Lerp(Vector3.Up, dt * 5f); return; }
        // Those on ledges wait, as soon as they have a foothold: a step at the same height would lead into the rock.
        if (Distant && Ledges.Length > 0 && IsOnFloor()) return;
        if (Distant && Ledges.Length == 0 && World.Island.Land.Current is { } land)
        {
            var at = GlobalPosition + Flat(Velocity) * dt;
            at.Y = land.HeightAt(at.X, at.Z);
            GlobalPosition = at;
            return;
        }
        Velocity = Velocity with { Y = IsOnFloor() && Velocity.Y <= 0f ? 0f : Mathf.Max(-30f, Velocity.Y - 24f * dt) };
        MoveAndSlide();
        if (World.Island.Land.Current is { } ground) Free(ground, dt);
        var up = IsOnFloor() ? GetFloorNormal() : Vector3.Up;
        Lean = Lean.Lerp(Vector3.Up.Lerp(up, Kind.Height > 1f && !Is(Ways.Cliffs) ? .7f : .85f), 1f - Mathf.Exp(-7f * dt));
    }
}

internal static class Poise
{
    /// <summary>Blows weaker than this do not interrupt an attack.</summary>
    public static int MaxPoise(this Species kind) => kind.Health >= 12 ? 4 : kind.Health >= 8 ? 3 : 1;
}
