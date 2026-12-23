using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.World;

namespace HeroQuest.Wild;

/// <summary>
/// Everything with wings. On the ground, on a stump or on the water it goes about its business; when somebody comes,
/// the whole flock goes up and settles somewhere else. Some circle in the air for a long time first.
/// </summary>
public partial class Bird : Animal
{
    public enum Mode { Sit, Hop, Fly, Soar, Land, Paddle, Swoop, Tumble, Dead }
    public Mode Current { get; private set; } = Mode.Sit;
    public override string Doing => Current.ToString();
    public override bool Hostile => false;
    /// <summary>What the ravens fly around.</summary>
    public Node3D Watched;

    private Vector3 _goal, _center, _gaze;
    private float _next, _bank, _climb, _around, _ring, _turn, _beat, _side = 1f;
    private bool _onWater;
    private Animal _prey;

    private bool Is(Ways way) => Kind.Is(way);
    private void Enter(Mode mode) => (Current, StateTime) = (mode, 0f);
    private bool Airborne => Current is Mode.Fly or Mode.Soar or Mode.Land or Mode.Swoop;

    public override void _Ready()
    {
        base._Ready();
        _side = Rng.Randf() < .5f ? -1f : 1f;
        _gaze = Facing;
        _next = Rng.RandfRange(1f, 7f);
        _onWater = Is(Ways.Floats) && Water.At(GlobalPosition, out var wet) && wet.Depth > .3f;
        if (Is(Ways.Soars) && Rng.Randf() < (Kind.Id == "eagle" ? .92f : .5f))
        {
            GlobalPosition = Home + Painter.Radial(Rng.Randf() * Mathf.Tau) * 10f + Vector3.Up * Kind.Cruise * Rng.RandfRange(.7f, 1.2f);
            Rise(true);
        }
    }

    // ---- senses ----------------------------------------------------------------------------------------------
    protected override void Sense()
    {
        if (Airborne || Current == Mode.Tumble) return;
        if (Notices(Kind.Near)) { if (Young) Fright = Hero.GlobalPosition; else Startle(Hero.GlobalPosition); }
        else if (Predator(6f) is { } foe && !Young) Startle(foe.GlobalPosition);
        else if (Young && Far > Kind.Near * 1.4f) Fright = null;
    }

    private void Startle(Vector3 from)
    {
        Fright = from;
        if (Leader == null || Kind.Alarm != "flock_up") Say(Kind.Alarm);
        Warn(from);
        Go(from);
    }

    public override void Alarm(Vector3 from)
    {
        if (Fallen || Airborne || Current == Mode.Tumble) return;
        base.Alarm(from);
        if (!Young) Go(from);
    }

    /// <summary>Up, and somewhere else.</summary>
    private void Go(Vector3 from)
    {
        // A mother does not leave her young. She leads them away.
        if (Kind.Id == "duck" && Leader == null && Rank < 0) { Enter(Mode.Paddle); return; }
        if (Is(Ways.Soars) && Rng.Randf() < .75f) { Rise(false); return; }
        var away = Flat(GlobalPosition - from).Normalized();
        var around = Leader is Bird { Fallen: false, Airborne: true } first ? first._goal : GlobalPosition + away * Rng.RandfRange(26f, 44f);
        // Not too far from home, and not back into the arms of whoever scared it.
        if (Flat(around - Home).Length() > Kind.Range * 4f) around = Home + Flat(Home - from).Normalized().Rotated(Vector3.Up, _side * 1.1f) * Kind.Range * 2.2f;
        if (!Perch(around, Leader is Bird { Airborne: true } ? 4f : 14f, out _goal)) { Rise(false); return; }
        Enter(Mode.Fly);
        _climb = Rng.RandfRange(3.5f, 5f);
        Velocity = away * Kind.Run * .35f + Vector3.Up * 2f;
        _onWater = false;
    }

    private void Rise(bool already)
    {
        _center = Watched is { } thing && IsInstanceValid(thing) ? thing.GlobalPosition : Home;
        _ring = (Kind.Id == "eagle" ? Rng.RandfRange(16f, 30f) : Rng.RandfRange(7f, 14f)) * (Leader != null ? 1.15f : 1f);
        _next = Kind.Id == "eagle" ? Rng.RandfRange(40f, 90f) : Rng.RandfRange(14f, 40f);
        _climb = Kind.Cruise * Rng.RandfRange(.75f, 1.25f);
        _around = Mathf.Atan2(GlobalPosition.Z - _center.Z, GlobalPosition.X - _center.X);
        _onWater = false;
        Enter(Mode.Soar);
        if (!already) Velocity = Facing * Kind.Run * .4f + Vector3.Up * 2f;
        else Velocity = Facing * Kind.Run * .7f;
    }

    // ---- places to sit -------------------------------------------------------------------------------------------
    /// <summary>A place near here that suits this kind.</summary>
    private bool Perch(Vector3 around, float reach, out Vector3 spot)
    {
        for (int i = 0; i < 14; i++)
        {
            var at = around + Painter.Radial(Rng.Randf() * Mathf.Tau) * reach * Mathf.Sqrt(Rng.Randf());
            if (Wildlife.Suits(this, Kind, at, out spot)) return true;
        }
        spot = Home;
        return Wildlife.Suits(this, Kind, Home, out spot);
    }

    // ---- what it does -----------------------------------------------------------------------------------------------
    protected override void Think(float dt)
    {
        switch (Current)
        {
            case Mode.Sit: Sit(dt); break;
            case Mode.Hop: Hop(dt); break;
            case Mode.Paddle: Paddle(dt); break;
            case Mode.Fly: Fly(dt); break;
            case Mode.Soar: Soar(dt); break;
            case Mode.Land: Alight(dt); break;
            case Mode.Swoop: Swoop(dt); break;
        }
    }

    private void Sit(float dt)
    {
        Velocity = Vector3.Zero;
        if (_onWater || Young && Water.At(GlobalPosition, out _)) { Enter(Mode.Paddle); return; }
        if (Clip is not ("Idle" or "Peck")) Play("Idle", .2f);
        if (StateTime > 5f) Fright = null;
        if (Is(Ways.Perches)) Face(_gaze, dt, 2.5f);
        if (StateTime < _next) return;
        _next = Rng.RandfRange(1.5f, 7f);
        StateTime = 0f;
        float dice = Rng.Randf();
        // From a branch there is something to see on every side.
        if (dice < .6f) _gaze = Facing.Rotated(Vector3.Up, Rng.RandfRange(-1.3f, 1.3f));
        if (dice < .45f && !Is(Ways.Perches)) Play(Clip == "Peck" ? "Idle" : "Peck", .15f, false, Rng.RandfRange(.85f, 1.15f));
        else if (dice < .72f && Mathf.Abs(GlobalPosition.Y - Home.Y) < 2f && !Is(Ways.Perches))
        {
            _goal = GlobalPosition + Painter.Radial(Rng.Randf() * Mathf.Tau) * Rng.RandfRange(.4f, 2.2f);
            if (Flat(_goal - Home).Length() < Kind.Range && Wildlife.Suits(this, Kind, _goal, out _goal) && Mathf.Abs(_goal.Y - GlobalPosition.Y) < .6f) Enter(Mode.Hop);
        }
        else if (dice > .95f && Leader == null) { if (Is(Ways.Soars)) Rise(false); else if (Perch(Home, Kind.Range, out _goal)) { Enter(Mode.Fly); _climb = 3f; Velocity = Vector3.Up * 2f; } }
        else Play("Idle", .2f);
    }

    private void Hop(float dt)
    {
        var to = Flat(_goal - GlobalPosition);
        if (to.Length() < .12f || StateTime > 5f) { Enter(Mode.Sit); return; }
        Face(to, dt, 8f);
        Velocity = to.Normalized() * Kind.Walk + Vector3.Up * (Mathf.Lerp(GlobalPosition.Y, _goal.Y, .1f) - GlobalPosition.Y) * 20f;
        Play("Walk", .12f);
    }

    /// <summary>On the water. The young follow in a line.</summary>
    private void Paddle(float dt)
    {
        if (!Water.At(GlobalPosition, out var wet)) { _onWater = false; Enter(Mode.Sit); return; }
        _onWater = true;
        Vector3 want = Vector3.Zero;
        bool scared = Fright != null && StateTime < 9f;
        if (Leader is { Fallen: false } first && first.GlobalPosition.DistanceTo(GlobalPosition) < 60f)
        {
            var place = first.GlobalPosition - first.Facing * (.55f + .36f * Rank) * (Young ? 1f : 2.2f) + (Young ? Vector3.Zero : first.Facing.Cross(Vector3.Up) * (Rank % 2 == 0 ? .8f : -.8f));
            var to = Flat(place - GlobalPosition);
            want = to.Length() > .14f ? to.Normalized() * Mathf.Min(to.Length() * 1.6f, 3f) : Vector3.Zero;
        }
        else
        {
            if ((_turn -= dt) <= 0f)
            {
                _turn = Rng.RandfRange(2.5f, 6f);
                _goal = scared ? GlobalPosition + Flat(GlobalPosition - Fright.Value).Normalized() * 14f : Home + Painter.Radial(Rng.Randf() * Mathf.Tau) * Kind.Range * Rng.Randf();
            }
            var to = Flat(_goal - GlobalPosition);
            if (to.Length() > .6f) want = to.Normalized() * (scared ? 2.4f : .55f);
        }
        // Whoever follows does not take the short cut across the land either.
        if (want != Vector3.Zero && !(Water.At(GlobalPosition + want.Normalized() * (Young ? .6f : 1.6f), out var ahead) && ahead.Depth > (Young ? .1f : .3f))) { want = Vector3.Zero; _turn = Mathf.Min(_turn, .5f); }
        if (!scared && Fright != null && Far > Kind.Near * 1.3f) Fright = null;
        var v = Flat(Velocity).MoveToward(want + wet.Flow * .8f, 2.5f * dt);
        Velocity = new Vector3(v.X, (wet.Level - GlobalPosition.Y) * 8f, v.Z);
        if (want.Length() > .1f) Face(want, dt, 3f);
        Play("Float", .25f, false, .7f + v.Length() * .5f);
        if (Leader == null && StateTime > 60f && Rng.Randf() < .002f && Rank >= 0) Go(GlobalPosition - Facing);
    }

    // ---- in the air ---------------------------------------------------------------------------------------------------
    private float Below(Vector3 at)
    {
        float low = World.Island.Land.Current is { } land ? land.HeightAt(at.X, at.Z) : 0f;
        return Mathf.Max(low, Water.LevelAt(at));
    }

    /// <summary>Turn towards a direction and a height, and lean into the turn.</summary>
    private void Steer(Vector3 way, float height, float speed, float dt)
    {
        float agile = Mathf.Lerp(3.6f, 1.15f, Mathf.Clamp(Kind.Radius / .3f, 0f, 1f));
        float want = Mathf.Atan2(-way.X, -way.Z), diff = Mathf.AngleDifference(Yaw, want), turn = Mathf.Clamp(diff * 2.4f, -agile, agile);
        Yaw += turn * dt;
        _bank = Mathf.Lerp(_bank, turn * .42f, 1f - Mathf.Exp(-5f * dt));
        float now = Flat(Velocity).Length();
        now = Mathf.MoveToward(now, speed, 7f * dt);
        float up = Mathf.Clamp((height - GlobalPosition.Y) * 1.3f, -5.5f, 4.6f);
        // Rock ahead: nothing else matters.
        if (GlobalPosition.Y < Below(GlobalPosition + Facing * 6f) + 2f) up = 8f;
        Velocity = Facing * now + Vector3.Up * Mathf.MoveToward(Velocity.Y, up, (up > 7f ? 26f : 9f) * dt);
        // Up needs strength, down costs nothing.
        bool flaps = Velocity.Y > .35f || now < Kind.Run * .6f || Kind.Radius < .12f && Mathf.PosMod(Clock, 1.1f) < .7f || Mathf.PosMod(Clock + _side, 5f) < (Kind.Id is "eagle" or "gull" ? .9f : 2.6f);
        Play(flaps ? "Fly" : "Glide", .2f, false, flaps ? Mathf.Clamp(.8f + Velocity.Y * .12f, .8f, 1.5f) : 1f);
        if (flaps && (_beat -= dt) <= 0f) { _beat = LengthOf("Fly"); if (Far < 14f) Say("wing_flap", Kind.Radius < .12f ? -8f : -2f, Kind.Radius < .12f ? 1.5f : 1f); }
    }

    private void Fly(float dt)
    {
        var to = Flat(_goal - GlobalPosition);
        float left = to.Length(), high = GlobalPosition.Y - _goal.Y;
        if (left < 1.6f + high * .9f && StateTime > .8f) { Enter(Mode.Land); return; }
        // Over whatever lies in between.
        float floor = Mathf.Max(Below(GlobalPosition), Below(GlobalPosition + Facing * 9f));
        float height = left < 14f ? _goal.Y + left * .55f : Mathf.Max(floor, _goal.Y) + Kind.Cruise * .8f;
        Steer(to, Mathf.Max(height, floor + 1.6f), Kind.Run, dt);
        if (StateTime > 16f) { Fright = null; GlobalPosition = _goal; Settle(); }
    }

    private void Soar(float dt)
    {
        var watch = Watched is { } thing && IsInstanceValid(thing) ? thing.GlobalPosition : Home;
        _center = _center.Lerp(watch, dt * .2f);
        float ring = _ring * (1f + .22f * Mathf.Sin(Clock * .31f)), speed = Kind.Run * .82f;
        _around += _side * speed / ring * dt;
        var at = _center + Painter.Radial(_around + _side * .35f) * ring;
        float floor = Mathf.Max(Below(GlobalPosition), Below(GlobalPosition + Facing * 14f));
        Steer(Flat(at - GlobalPosition), Mathf.Max(_center.Y + _climb + 2f * Mathf.Sin(Clock * .4f), floor + Kind.Cruise * .5f), speed, dt);
        if (Kind.Id == "eagle" && Mathf.PosMod(Clock, 23f) < dt && Quarry()) { Enter(Mode.Swoop); Say(Kind.Voice); return; }
        if (StateTime < _next) return;
        Fright = null;
        if (HeroAlive && Flat(ToHero).Length() < Kind.Near * 1.5f || !Perch(watch, Kind.Range * .6f, out _goal)) { _next += 8f; return; }
        Enter(Mode.Fly);
        _climb = 0f;
    }

    /// <summary>An eagle sees a hare from two hundred metres.</summary>
    private bool Quarry()
    {
        _prey = null;
        foreach (var meal in All)
            if (!meal.Fallen && meal.Kind.Id is "hare" or "trout" or "bream" && meal.GlobalPosition.DistanceTo(GlobalPosition) < 75f && (Hero == null || meal.GlobalPosition.DistanceTo(Hero.GlobalPosition) > 12f)) { _prey = meal; return true; }
        return false;
    }

    private void Swoop(float dt)
    {
        if (!IsInstanceValid(_prey) || _prey.Fallen || StateTime > 7f) { Rise(true); return; }
        var to = _prey.GlobalPosition + Vector3.Up * .2f - GlobalPosition;
        if (to.Length() < 1f)
        {
            _prey.Devoured();
            _prey.Visible = false;
            Say(Kind.Voice, -4f);
            Rise(true);
            Velocity = Facing * Kind.Run * .6f + Vector3.Up * 3f;
            return;
        }
        Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(-to.X, -to.Z), 1f - Mathf.Exp(-3f * dt));
        Velocity = Velocity.MoveToward(to.Normalized() * Kind.Run * 1.9f, 22f * dt);
        Play("Dive", .3f);
    }

    /// <summary>The last metres: slow, upright, feet first.</summary>
    private void Alight(float dt)
    {
        var to = _goal - GlobalPosition;
        if (to.Length() < .16f || StateTime > 3.5f) { GlobalPosition = _goal; Settle(); return; }
        Face(Flat(to).Length() > .3f ? to : Facing, dt, 6f);
        _bank = Mathf.Lerp(_bank, 0f, dt * 6f);
        Velocity = Velocity.MoveToward(to.Normalized() * Mathf.Clamp(to.Length() * 1.7f, 1f, 6f), 16f * dt);
        Play("Land", .15f);
    }

    private void Settle()
    {
        _bank = 0f;
        _gaze = Facing;
        Velocity = Vector3.Zero;
        Fright = null;
        _next = Rng.RandfRange(1f, 5f);
        _onWater = Is(Ways.Floats) && Water.At(GlobalPosition, out var wet) && wet.Depth > .3f;
        Enter(_onWater ? Mode.Paddle : Mode.Sit);
        if (!_onWater) return;
        Player.WaterFx.Burst(GetParent(), GlobalPosition, .4f);
        Sfx.Play("fish_leap", GlobalPosition, -5f);
    }

    // ---- shot -----------------------------------------------------------------------------------------------------------
    protected override void Struck(in HitInfo hit) => Startle(hit.Origin);

    protected override void Drop(Vector3 push)
    {
        Velocity = Velocity * .5f + push * .5f;
        bool high = Airborne || GlobalPosition.Y - Below(GlobalPosition) > .4f;
        Enter(high ? Mode.Tumble : Mode.Dead);
        Play(high ? "Fall" : "Death", .06f, true);
    }

    protected override void Lie(float dt)
    {
        _bank = Mathf.Lerp(_bank, 0f, dt * 4f);
        if (Current != Mode.Tumble) { Velocity = Water.At(GlobalPosition, out var pool) && pool.Depth > .1f ? new Vector3(pool.Flow.X, (pool.Level - GlobalPosition.Y) * 4f, pool.Flow.Z) : Vector3.Zero; return; }
        Yaw += 5f * dt;
        Velocity = new Vector3(Velocity.X, Mathf.Max(-13f, Velocity.Y - 15f * dt), Velocity.Z);
        var space = GetWorld3D().DirectSpaceState;
        using var ray = PhysicsRayQueryParameters3D.Create(GlobalPosition + Vector3.Up * .3f, GlobalPosition + Velocity * dt * 1.2f + Vector3.Down * .1f, Layers.World);
        var hit = space.IntersectRay(ray);
        float level = Water.LevelAt(GlobalPosition);
        if (hit.Count == 0 && GlobalPosition.Y > level && GlobalPosition.Y > -90f) return;
        bool wet = hit.Count == 0;
        GlobalPosition = wet ? GlobalPosition with { Y = level } : (Vector3)hit["position"];
        if (wet) { Player.WaterFx.Burst(GetParent(), GlobalPosition, .7f); Sfx.Play("fish_leap", GlobalPosition); }
        else { Fx.Dust(GetParent(), GlobalPosition, .5f); Say("paw", 8f); }
        Velocity = Vector3.Zero;
        Enter(Mode.Dead);
        Play("Death", .05f, true);
    }

    protected override Basis Tilt()
    {
        if (!Airborne) return Basis.Identity;
        float speed = Mathf.Max(1f, Flat(Velocity).Length());
        float pitch = Current == Mode.Land ? 0f : Mathf.Clamp(Mathf.Atan2(Velocity.Y, speed) * (Current == Mode.Swoop ? .6f : .5f), -.9f, .6f);
        return new Basis(Vector3.Right, pitch) * new Basis(Vector3.Back, _bank);
    }

    protected override int Pace => Far < 62f || Current is Mode.Land or Mode.Swoop or Mode.Tumble ? 1 : Airborne || Far < 100f ? 3 : 6;
    /// <summary>Over the rock, not through it, even when nobody thinks about it for a moment.</summary>
    protected override void Coast(float dt) => Move(dt);

    protected override void Move(float dt)
    {
        var at = GlobalPosition + Velocity * dt;
        if (Current is Mode.Soar or Mode.Fly && World.Island.Land.Current is { } land) at.Y = Mathf.Max(at.Y, land.HeightAt(at.X, at.Z) + .7f);
        GlobalPosition = at;
    }
}
