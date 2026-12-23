using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.World;

namespace HeroQuest.Wild;

/// <summary>
/// Everything that lives below the surface. Shoals keep together and scatter. The pike goes for swimmers. Dolphins
/// swim alongside them, leap, and do not let anybody drown.
/// </summary>
public partial class Fish : Animal
{
    public enum Mode { Cruise, Dart, Leap, Hunt, Strike, Escort, Dead }
    public Mode Current { get; private set; } = Mode.Cruise;
    public override string Doing => Current.ToString();
    public override bool Hostile => !Fallen && Current is Mode.Hunt or Mode.Strike && _prey == null;
    protected override bool Slippery => !Fallen && Kind.Loot.Length > 0 && Kind.Temper == Temper.Timid && Hero is { Presence: < .65f };
    protected override float Middle(float height) => 0f;
    public override Vector3 LockPoint => GlobalPosition;

    private Vector3 _way = Vector3.Forward, _offset;
    private float _turn, _deep = .6f, _pitch, _roll, _next, _cool, _patience;
    private bool _struck, _out;
    private Animal _prey;
    private Wet _water;

    private bool Is(Ways way) => Kind.Is(way);
    private void Enter(Mode mode) => (Current, StateTime, _struck) = (mode, 0f, false);

    public override void _Ready()
    {
        base._Ready();
        _way = Facing;
        _offset = Painter.Radial(Rng.Randf() * Mathf.Tau) * Rng.RandfRange(.4f, 1.5f) * (Kind.Radius / .13f) + Vector3.Up * Rng.RandfRange(-.25f, .25f);
        _deep = Rng.RandfRange(.35f, .8f);
        _next = Rng.RandfRange(4f, 20f);
    }

    protected override void Sense()
    {
        if (Current is Mode.Leap or Mode.Strike or Mode.Dead) return;
        if (Is(Ways.Friend)) { if (Hero is { InWater: true } && Far < Kind.Sight && Current != Mode.Escort) { Enter(Mode.Escort); Say(Kind.Voice); } return; }
        if (Kind.Temper == Temper.Fierce)
        {
            if (Current != Mode.Hunt && _cool <= 0f && Hero is { InWater: true } && Notices(Kind.Near * 2.2f)) { _prey = null; _patience = 10f; Enter(Mode.Hunt); }
            return;
        }
        // Fish do not mind who stands on the shore, only who comes into the water.
        bool close = Hero != null && Hero.Under > .1f && Notices(Kind.Near);
        if (close) Scatter(Hero.GlobalPosition);
        else if (Predator(4f) is { } foe) Scatter(foe.GlobalPosition);
    }

    private void Scatter(Vector3 from)
    {
        if (Current == Mode.Dart && StateTime < .6f) return;
        Fright = from;
        Warn(from);
        Bolt();
    }

    private void Bolt()
    {
        Enter(Mode.Dart);
        _turn = 0f;
    }

    public override void Alarm(Vector3 from)
    {
        if (Fallen || Is(Ways.Friend) || Current is Mode.Leap or Mode.Dart || Kind.Temper == Temper.Fierce) return;
        base.Alarm(from);
        Bolt();
    }

    protected override void Think(float dt)
    {
        _cool -= dt;
        if (Current != Mode.Leap && !Water.At(GlobalPosition, out _water)) { GlobalPosition = GlobalPosition.MoveToward(Home, 6f * dt); return; }
        switch (Current)
        {
            case Mode.Cruise: Cruise(dt); break;
            case Mode.Dart:
                if ((_turn -= dt) <= 0f) { _turn = .7f; var away = Flat(GlobalPosition - (Fright ?? Home)); _way = Open((away.LengthSquared() < .01f ? Facing : away).Normalized().Rotated(Vector3.Up, Rng.RandfRange(-.6f, .6f))); }
                Swim(_way, Kind.Run * Mathf.Lerp(1f, .5f, Mathf.Clamp(StateTime / 2.5f, 0f, 1f)), _deep + .5f, dt, 26f);
                Play("Dart", .1f);
                if (StateTime > 2.6f) { Fright = null; Enter(Mode.Cruise); }
                break;
            case Mode.Leap: Leap(dt); break;
            case Mode.Hunt: Hunt(dt); break;
            case Mode.Strike: Strike(dt); break;
            case Mode.Escort: Escort(dt); break;
        }
    }

    /// <summary>A way that stays in deep water.</summary>
    private Vector3 Open(Vector3 way)
    {
        float need = Mathf.Max(.5f, Kind.Radius * 3.2f), look = Mathf.Max(1.6f, Kind.Radius * 9f);
        foreach (float turn in new[] { 0f, .7f, -.7f, 1.4f, -1.4f, 2.2f, -2.2f, Mathf.Pi })
        {
            var dir = way.Rotated(Vector3.Up, turn);
            if (Water.At(GlobalPosition + dir * look, out var wet) && wet.Depth > need) return dir;
        }
        return Flat(Home - GlobalPosition).Normalized();
    }

    private void Cruise(float dt)
    {
        if ((_turn -= dt) <= 0f)
        {
            _turn = Rng.RandfRange(.8f, 2.4f);
            var home = Flat(Home - GlobalPosition);
            var way = Facing.Rotated(Vector3.Up, Rng.RandfRange(-.9f, .9f));
            if (home.Length() > Kind.Range) way = home.Normalized();
            _way = Open(way);
            _deep = Mathf.Clamp(_deep + Rng.RandfRange(-.25f, .25f), .3f, 1.3f);
        }
        if (Leader is Fish { Fallen: false } first)
        {
            var to = first.GlobalPosition + first.Facing * .3f + _offset - GlobalPosition;
            if (Flat(to).Length() > .35f) _way = Flat(to).Normalized();
            Swim(_way, Mathf.Clamp(Flat(to).Length() * 1.5f, Kind.Walk * .5f, Kind.Walk * 2f), first._deep - _offset.Y, dt, 6f);
        }
        else Swim(_way, Kind.Walk, _deep, dt, 4f);
        Play("Swim", .25f, false, Mathf.Clamp(Velocity.Length() / Kind.Walk, .6f, 1.8f));
        if (Kind.Prey.Length > 0 && StateTime > _next) { _next = Rng.RandfRange(12f, 30f); StateTime = 0f; Prowl(); return; }
        if (Is(Ways.Leaps) && StateTime > _next && Clear()) Spring();
    }

    private void Swim(Vector3 way, float speed, float deep, float dt, float grip)
    {
        float bottom = _water.Level - _water.Depth + Kind.Radius * 1.2f, height = Mathf.Clamp(_water.Level - deep - Kind.Radius, Mathf.Min(bottom, _water.Level - Kind.Radius), _water.Level - Kind.Radius * .8f);
        float diff = Mathf.AngleDifference(Yaw, Mathf.Atan2(-way.X, -way.Z)), turn = Mathf.Clamp(diff * 3.5f, -4.5f, 4.5f);
        Yaw += turn * dt;
        _roll = Mathf.Lerp(_roll, turn * .08f, dt * 5f);
        var v = Flat(Velocity).MoveToward(Facing * speed + _water.Flow * .3f, grip * dt);
        float up = Mathf.Clamp((height - GlobalPosition.Y) * 2f, -speed, speed);
        Velocity = new Vector3(v.X, Mathf.MoveToward(Velocity.Y, up, 6f * dt), v.Z);
        _pitch = Mathf.Lerp(_pitch, Mathf.Atan2(Velocity.Y, Mathf.Max(.3f, v.Length())) * .7f, dt * 5f);
        // Never against the bank. Whoever got into the shallows may still swim to where it is deeper.
        if (!Water.At(GlobalPosition + Velocity * .25f, out var next) || next.Depth < Kind.Radius * 2f && next.Depth <= _water.Depth) { Velocity = Velocity with { X = 0f, Z = 0f }; _turn = 0f; _way = Open(-way); }
    }

    // ---- out of the water ----------------------------------------------------------------------------------------
    /// <summary>Whether a leap would come down in deep water, and everything on the way there is deep too.</summary>
    private bool Clear()
    {
        float need = Is(Ways.Friend) ? 2.4f : .8f, far = Is(Ways.Friend) ? 10f : 2f;
        for (int i = 0; i <= 4; i++)
            if (!Water.At(GlobalPosition + Facing * (far * i / 4f), out var wet) || wet.Depth < need) return false;
        return true;
    }

    private void Spring()
    {
        _next = Is(Ways.Friend) ? Rng.RandfRange(3f, 9f) : Rng.RandfRange(18f, 50f);
        Enter(Mode.Leap);
        _out = false;
        float up = Is(Ways.Friend) ? Rng.RandfRange(5.6f, 7.4f) : Rng.RandfRange(3.2f, 4.2f);
        Velocity = Facing * (Is(Ways.Friend) ? 5.5f : 1.6f) + Vector3.Up * up;
        Play("Swim", .1f, false, 1.4f);
    }

    private void Leap(float dt)
    {
        float level = Water.LevelAt(GlobalPosition);
        bool above = level > Water.None && GlobalPosition.Y > level;
        if (above) Velocity += Vector3.Down * 11f * dt;
        _pitch = Mathf.LerpAngle(_pitch, Mathf.Atan2(Velocity.Y, Flat(Velocity).Length()), dt * 10f);
        if (above == _out && StateTime < 4f) return;
        if (level > Water.None)
        {
            bool big = Is(Ways.Friend);
            Player.WaterFx.Burst(GetParent(), GlobalPosition with { Y = level }, big ? 1.5f : .45f);
            if (big && above) Say("dolphin_blow");
            Sfx.Play(big ? "splash" : "fish_leap", GlobalPosition, big ? -5f : 0f);
        }
        _out = above;
        if (above) return;
        Velocity *= .5f;
        // Dolphins like to do it twice.
        Enter(Hero is { InWater: true } && Is(Ways.Friend) ? Mode.Escort : Mode.Cruise);
        if (Is(Ways.Friend) && Rng.Randf() < .45f) _next = .7f;
    }

    // ---- the pike ---------------------------------------------------------------------------------------------------
    private void Prowl()
    {
        foreach (var meal in All)
            if (!meal.Fallen && System.Array.IndexOf(Kind.Prey, meal.Kind.Id) >= 0 && meal.GlobalPosition.DistanceTo(GlobalPosition) < 16f) { _prey = meal; _patience = 7f; Enter(Mode.Hunt); return; }
    }

    private void Hunt(float dt)
    {
        bool forHero = _prey == null;
        _patience -= dt;
        if (forHero ? Hero is not { InWater: true, Hearts: > 0 } || Far > Kind.Give : !IsInstanceValid(_prey) || _prey.Fallen) { _cool = 5f; _prey = null; Enter(Mode.Cruise); return; }
        if (_patience < 0f) { _cool = 9f; _prey = null; Enter(Mode.Cruise); return; }
        var target = forHero ? Hero.GlobalPosition + Vector3.Up * .85f : _prey.GlobalPosition;
        var to = target - GlobalPosition;
        Swim(Flat(to).LengthSquared() > .01f ? Flat(to).Normalized() : Facing, to.Length() > 5f ? Kind.Run * .55f : Kind.Run, Mathf.Clamp(_water.Level - target.Y - Kind.Radius, .25f, 2f), dt, 12f);
        Play("Dart", .15f, false, .8f);
        if (forHero && to.Length() < Kind.Reach) { Enter(Mode.Strike); Play("Attack", .05f, true); }
        else if (!forHero && to.Length() < .7f) { _prey.Devoured(); _prey.Visible = false; Player.WaterFx.Burst(GetParent(), GlobalPosition with { Y = _water.Level }, .8f); Sfx.Play("fish_leap", GlobalPosition); _prey = null; _cool = 20f; Enter(Mode.Cruise); }
    }

    private void Strike(float dt)
    {
        Swim(Facing, 2.4f, .3f, dt, 20f);
        if (!_struck && StateTime >= Kind.Strike)
        {
            _struck = true;
            if (HeroAlive && Far < Kind.Reach + .6f)
            {
                Sfx.Play("wolf_bite", GlobalPosition, -3f, .8f);
                Player.WaterFx.Burst(GetParent(), Hero.GlobalPosition with { Y = _water.Level }, 1f);
                Hero.ReceiveHit(new HitInfo { Source = this, Origin = GlobalPosition, Direction = Facing, Damage = Kind.Damage, Knockback = Kind.Knock });
            }
        }
        if (StateTime < Kind.Swing) return;
        // One bite, and away with it for a while.
        _cool = Rng.RandfRange(6f, 10f);
        Fright = GlobalPosition + Facing;
        Bolt();
    }

    // ---- dolphins -------------------------------------------------------------------------------------------------------
    private void Escort(float dt)
    {
        if (Hero is not { InWater: true } || Far > Kind.Sight * 1.3f) { Enter(Mode.Cruise); return; }
        // Around the swimmer, each on its own side.
        float turn = Clock * (.55f + .06f * Rank) + Rank * 2.1f, wide = 3.6f + 1.1f * Rank;
        var place = Hero.GlobalPosition + Hero.Facing * Hero.HorizontalSpeed * 1.2f + Painter.Radial(turn) * wide;
        var to = Flat(place - GlobalPosition);
        Swim(to.LengthSquared() > .04f ? to.Normalized() : Facing, Mathf.Clamp(to.Length() * 1.6f, 2.4f, Kind.Run), .2f + .35f * Mathf.Sin(Clock * .8f + Rank), dt, 9f);
        Play("Swim", .2f, false, Mathf.Clamp(Velocity.Length() / Kind.Walk, .7f, 1.7f));
        if (StateTime > _next && Far > 3f && Clear()) Spring();
    }

    protected override void Struck(in HitInfo hit) { if (!Is(Ways.Friend)) Scatter(hit.Origin); else { Fright = hit.Origin; Bolt(); } }

    protected override void Drop(Vector3 push)
    {
        Enter(Mode.Dead);
        Velocity = push * .3f;
        Play("Death", .2f, true);
    }

    /// <summary>Belly up, to the surface and along with the water.</summary>
    protected override void Lie(float dt)
    {
        _pitch = Mathf.Lerp(_pitch, 0f, dt * 3f);
        if (!Water.At(GlobalPosition, out var wet)) { Velocity = Vector3.Down * 3f; return; }
        Velocity = new Vector3(wet.Flow.X * .7f, Mathf.Clamp((wet.Level - .03f - GlobalPosition.Y) * 1.6f, -1f, .9f), wet.Flow.Z * .7f);
    }

    protected override Basis Tilt() => new Basis(Vector3.Right, _pitch) * new Basis(Vector3.Back, _roll);
    protected override int Pace => Far > 45f && Current == Mode.Cruise ? 3 : 1;
    protected override void Move(float dt) => GlobalPosition += Velocity * dt;
}
