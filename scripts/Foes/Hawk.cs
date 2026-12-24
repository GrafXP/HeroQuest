using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.World;

namespace HeroQuest.Foes;

/// <summary>
/// The Shrike. It circles, cries, and dives in a straight line to where the hero stands in that moment. If it misses,
/// it hits the ground and lies there for two seconds. An arrow brings it down at any time.
/// </summary>
public partial class Hawk : Foe
{
    public enum Phase { Circle, Cry, Dive, Down, Rise }
    public Phase Flight { get; private set; } = Phase.Circle;

    /// <summary>How high above the hero it circles, and how far away. Less under a roof.</summary>
    public float High = 8.5f, Wide = 9f;
    /// <summary>In a room: how far the middle of its circle may leave its home, in x and z. It must never fly through a wall.</summary>
    public Vector2? Cage;
    private const float Rounds = 3.2f, Warn = .85f, Speed = 19f;
    private float _time, _angle;
    private Vector3 _aim, _way;
    private bool _hit;

    protected override float Gravity => Fallen || Flight == Phase.Down ? 24f : 0f;
    public override bool CanLock => !Fallen && Look.Shown > .4f && Hostile;

    public override void _Ready()
    {
        base._Ready();
        _angle = Rng.Randf() * Mathf.Tau;
        GlobalPosition += Vector3.Up * High;
        CollisionMask = 0;
    }

    private void Go(Phase phase, string clip, float speed = 1f)
    {
        (Flight, _time, _hit) = (phase, 0f, false);
        // It goes through leaves and branches, but not into the ground.
        CollisionMask = phase is Phase.Down or Phase.Dive ? Layers.World : 0;
        Look.Play(clip, .16f, speed, true);
    }

    private float Floor(Vector3 at) => World.Island.Land.Current is { } land ? Mathf.Max(land.HeightAt(at.X, at.Z), Water.LevelAt(at)) : Home.Y;

    /// <summary>Round and round, above a place.</summary>
    private void Round(Vector3 middle, float wide, float high, float speed, float dt)
    {
        _angle += speed / wide * dt;
        if (Cage is { } room)
        {
            var off = middle - Home;
            middle = new Vector3(Home.X + Mathf.Clamp(off.X, -room.X, room.X), middle.Y, Home.Z + Mathf.Clamp(off.Z, -room.Y, room.Y));
        }
        var at = middle + new Vector3(Mathf.Cos(_angle), 0, Mathf.Sin(_angle)) * wide;
        at.Y = (World.Island.Land.Current != null ? Mathf.Max(Floor(at), middle.Y) : middle.Y) + high;
        var to = at - GlobalPosition;
        // The further away from its ring, the more it hurries.
        Velocity = Velocity.Lerp(to.LimitLength(1f) * Mathf.Clamp(to.Length() * 2.5f, speed, 14f), 1f - Mathf.Exp(-4f * dt));
        Face(Flat(Velocity), dt, 5f);
    }

    protected override void Think(float dt)
    {
        _time += dt;
        if (Current is Mode.Idle or Mode.Roam or Mode.Return)
        {
            if (Current == Mode.Return && HomeFar < 14f) { Health = MaxHealth; Enter(Mode.Idle); }
            if (Flight != Phase.Circle) Go(Phase.Circle, "Glide");
            Round(Home, Wide + 3f, High + 4f, 6f, dt);
            Look.Play(_time % 9f < 3f ? "Fly" : "Glide", .4f);
            if (HeroAlive && HomeOfHeroFar < Kind.Leash * .8f && ToHero.Length() < Kind.Sight * Mathf.Min(1f, Hero.Presence)) Wake(true);
            return;
        }
        if (Current == Mode.Alert) { Enter(Mode.Hunt); Go(Phase.Circle, "Fly"); }
        if (Current == Mode.Stagger) { Enter(Mode.Hunt); Go(Phase.Down, "Down"); }
        if (Flight is Phase.Circle or Phase.Rise && (!HeroAlive || HomeOfHeroFar > Kind.Leash)) { Enter(Mode.Return); return; }
        switch (Flight)
        {
            case Phase.Circle:
                Round(Hero.GlobalPosition, Wide, High, 9f, dt);
                Look.Play("Fly", .3f);
                // Always the same time. One at a time comes down.
                if (_time > Rounds && !Diving())
                {
                    Say(Kind.Of("Dive").Tell);
                    Go(Phase.Cry, "Cry");
                }
                break;
            case Phase.Cry:
                Velocity = Velocity.Lerp(Vector3.Up * .4f, 1f - Mathf.Exp(-6f * dt));
                Face(ToHero, dt, 14f);
                _aim = Hero.GlobalPosition + Vector3.Up * .7f;
                if (_time < Warn) break;
                _way = (_aim - LockPoint).Normalized();
                Say(Kind.Of("Dive").Sound);
                Go(Phase.Dive, "Dive");
                break;
            case Phase.Dive:
                var blow = Kind.Of("Dive");
                Velocity = _way * Speed;
                Face(Flat(_way), dt, 30f);
                if (!_hit && Hero.GlobalPosition.DistanceTo(GlobalPosition + _way * .3f) is var far && far < blow.Reach + .2f)
                {
                    _hit = true;
                    if (Smite(blow.Damage, blow.Knock, false, GlobalPosition - _way * 2f) != Struck.Missed) { Go(Phase.Rise, "Fly", 1.4f); break; }
                }
                if (IsOnFloor() || GetSlideCollisionCount() > 0 && _time > .1f || GlobalPosition.Y < Floor(GlobalPosition) + .1f || _time > 1.6f) Crash();
                break;
            case Phase.Down:
                Velocity = Flat(Velocity) * Mathf.Exp(-5f * dt) + Vector3.Up * Velocity.Y;
                if (_time > 2f) Go(Phase.Rise, "Fly", 1.4f);
                break;
            case Phase.Rise:
                Velocity = Velocity.Lerp(Facing * 5f + Vector3.Up * 7f, 1f - Mathf.Exp(-3f * dt));
                if (_time > 1.2f) Go(Phase.Circle, "Fly");
                break;
        }
    }

    private void Crash()
    {
        Sfx.Play("land_hard", GlobalPosition);
        Fx.Dust(GetParent(), GlobalPosition, .9f);
        Go(Phase.Down, "Down");
        Velocity = Flat(_way) * 4f;
    }

    private bool Diving()
    {
        foreach (var other in All) if (other is Hawk { Fallen: false } hawk && hawk != this && hawk.Flight is Phase.Cry or Phase.Dive) return true;
        return false;
    }

    protected override Basis Tilt() => Flight == Phase.Dive && !Fallen ? new Basis(Vector3.Right, Mathf.Asin(Mathf.Clamp(_way.Y, -1f, 1f)) * .8f) : Basis.Identity;

    protected override void Move(float dt)
    {
        if (Gravity > 0f) Velocity += Vector3.Down * Gravity * dt;
        if (Gravity > 0f && IsOnFloor()) Velocity = Velocity with { Y = Mathf.Max(Velocity.Y, -1f) };
        MoveAndSlide();
    }

    public override bool TakeHit(in HitInfo hit)
    {
        bool flying = !Fallen && Flight != Phase.Down;
        if (!base.TakeHit(hit)) return false;
        if (Fallen || !flying) return true;
        // Whatever strikes it in the air takes it out of the air.
        Enter(Mode.Hunt);
        Go(Phase.Down, "Down");
        Velocity = hit.Direction * 2f;
        return true;
    }

    protected override void Die(Vector3 push)
    {
        base.Die(push);
        CollisionMask = Layers.World;
    }

    protected override void Spoils()
    {
        if (HeroAlive && Core.Satchel.Has("bow")) Dungeon.Pickup.Drop(GetParent(), GlobalPosition with { Y = Floor(GlobalPosition) }, Dungeon.Pickup.Treasure.Arrows);
        base.Spoils();
    }
}
