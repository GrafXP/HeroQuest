using System.Globalization;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;

namespace HeroQuest.Foes;

/// <summary>The reading of a verse, line by line, and what happens in the moment of each blow.</summary>
public partial class Foe
{
    /// <summary>The blow it is in the middle of, or null, and for how long.</summary>
    protected Blow Now { get; private set; }
    protected float Into { get; set; }
    /// <summary>It is in the air, or on its way through nowhere.</summary>
    protected bool Airborne { get; set; }
    public bool Vanishing { get; private set; }

    private Verse _verse;
    private int _line, _landed, _times;
    private float _pause;
    private bool _moved, _aside, _closed = true;
    /// <summary>Where the hero stood when it stopped turning, and the way it leaps or charges.</summary>
    protected Vector3 Aim;
    /// <summary>The way of a leap or a charge.</summary>
    public Vector3 Heading { get; protected set; }
    /// <summary>In the middle of a leap, or of a charge that does not stop at the hero.</summary>
    public bool Aloft => Airborne;
    public bool Charging => Current == Mode.Strike && Now is { Does: Does.Charge } && _moved;
    /// <summary>There is a body that needs room.</summary>
    public bool Solid => Embodied;

    protected enum Struck { Missed, Landed, Guarded }

    /// <summary>From the first line on.</summary>
    protected void Recite(Verse verse)
    {
        Enter(Mode.Strike);
        (_verse, _line, _times) = (verse, -1, 0);
        Next();
    }

    private void Next()
    {
        if (_verse == null) { Rest(.3f); return; }
        // Whoever has run away does not hear the end of it.
        bool gone = _line >= 0 && Kind.Way != Way.Titan && ToHero.Length() > Mathf.Max(_verse.Far * 1.9f, _verse.Far + 4f);
        if (++_line >= _verse.Lines.Length || gone || !HeroAlive) { Done(_verse); return; }
        string line = _verse.Lines[_line];
        if (float.TryParse(line, NumberStyles.Float, CultureInfo.InvariantCulture, out float pause))
        {
            (Now, Into, _pause) = (null, 0f, pause);
            Look.Play("Idle", .12f);
            return;
        }
        Do(Kind.Of(line));
    }

    /// <summary>The verse is over.</summary>
    protected virtual void Done(Verse verse) => Rest(verse.Rest);

    /// <summary>Starts one blow.</summary>
    protected void Do(Blow blow)
    {
        bool again = Now == blow;
        Close();
        _times = again ? _times + 1 : 0;
        (Now, Into, _landed, _moved, _aside, _closed) = (blow, 0f, 0, false, false, false);
        Aim = Allowed(Hero?.GlobalPosition ?? GlobalPosition + Facing);
        Look.Play(blow.Clip, .09f, 1f, true);
        // A humming, a whirling or a deep breath lasts until the first hit, and no longer.
        _tell.End();
        _tell = Say(blow.Tell, seconds: blow.At.Length > 0 ? blow.At[0] * Blow.F : 0f);
        Begins(blow);
    }

    /// <summary>A blow that is not in the verse. Afterwards it catches its breath.</summary>
    protected void Answer(Blow blow)
    {
        Enter(Mode.Strike);
        _verse = null;
        Do(blow);
    }

    /// <summary>Puts away whatever it was in the middle of.</summary>
    private void PutAway()
    {
        Close();
        _tell.End();
        (Now, _verse) = (null, null);
        if (Airborne) Land();
        if (Vanishing) Appear();
    }

    /// <summary>Where it may jump to: giants stay on their ground.</summary>
    protected virtual Vector3 Allowed(Vector3 at) => at;
    protected virtual void Begins(Blow blow) { }
    protected virtual void During(Blow blow, float t, float dt) { if (blow.Clip == "Whirl") Fling(blow, t); }

    /// <summary>The anchor of the drowned flies to the end of its chain, lies there for a moment and is hauled in again.</summary>
    private void Fling(Blow blow, float t)
    {
        float f = t * 30f, out_ = Mathf.SmoothStep(blow.At[0] - 3f, blow.At[0] + 2f, f) * (1f - Mathf.SmoothStep(64f, 86f, f));
        var end = GlobalPosition + Facing * (blow.Reach - .5f) * Size;
        Look.Fling("Anchor", end with { Y = (HeroQuest.World.Island.Land.Current is { } land ? land.HeightAt(end.X, end.Z) : GlobalPosition.Y) + .12f }, out_);
        if (Passes(blow.At[0] + 2, 1f / Engine.PhysicsTicksPerSecond)) Fx.Dust(GetParent(), end, .8f);
    }

    protected virtual void Ends(Blow blow) { if (blow.Clip == "Whirl") Look.Fling("Anchor", GlobalPosition, 0f); }
    /// <summary>One of its hits has been decided.</summary>
    protected virtual void Lands(Blow blow, Struck how) { }

    private void Strike(float dt)
    {
        Into += dt;
        if (Now == null)
        {
            Steer(Vector3.Zero, 0f, dt);
            Face(ToHero, dt, Kind.Turn * .6f);
            if (Into >= _pause) Next();
            return;
        }
        Perform(Now, Into, dt);
        if (Current != Mode.Strike || Now == null || Into < Now.Length) return;
        var over = Now;
        Close();
        if (Current == Mode.Strike && Now == over) Next();
    }

    private void Close()
    {
        if (_closed || Now == null) return;
        _closed = true;
        if (Now.Does == Does.Charge && !Fallen) CollisionMask = Layers.World | Layers.Player | Layers.Enemy;
        Ends(Now);
    }

    /// <summary>True in the one step in which this frame goes by.</summary>
    protected bool Passes(int frame, float dt) => Into >= frame * Blow.F && Into - dt < frame * Blow.F;

    private void Perform(Blow blow, float t, float dt)
    {
        float until = blow.Track >= 0 ? blow.Track * Blow.F : blow.At.Length > 0 ? blow.First - 4 * Blow.F : blow.Length;
        if (t < until && HeroAlive)
        {
            Face(ToHero, dt, Kind.Turn);
            Aim = Allowed(Hero.GlobalPosition);
        }
        if (!Airborne && blow.Does != Does.Charge)
        {
            bool steps = blow.Step.Speed != 0f && t >= blow.Step.From * Blow.F && t <= blow.Step.To * Blow.F;
            // It does not walk through the hero.
            if (steps && blow.Step.Speed > 0f && ToHero.Length() < Kind.Radius * Size + .8f) steps = false;
            Steer(Facing, steps ? blow.Step.Speed * Mathf.Lerp(1f, Size, .5f) : 0f, dt, steps ? 60f : 22f);
        }
        During(blow, t, dt);
        if (Now != blow) return;
        switch (blow.Does)
        {
            case Does.Cut: Cut(blow, t, dt); break;
            case Does.Smash: if (Passes(blow.At[0], dt)) Smash(blow); break;
            case Does.Shot: if (Passes(blow.At[0], dt)) Throw(blow); break;
            case Does.Leap: Leap(blow, t, dt); break;
            case Does.Charge: Charge(blow, t, dt); break;
            case Does.Drum: if (Passes(blow.At[0], dt)) Drum(blow); break;
            case Does.Burst: if (Passes(blow.At[0], dt)) Burst(blow); break;
            case Does.Shock: if (Passes(blow.At[0], dt)) Shock(blow); break;
            case Does.Vanish: Vanish(blow, t, dt); break;
        }
    }

    // ---- hitting -------------------------------------------------------------------------------------------
    /// <summary>The hero is struck, unless a shield or a roll is in time.</summary>
    protected Struck Smite(int damage, float knock, bool heavy, Vector3 origin)
    {
        if (!HeroAlive || Hero.Evading) return Struck.Missed;
        bool guarded = Hero.Guards(origin);
        var way = Flat(Hero.GlobalPosition - origin);
        Hero.ReceiveHit(new HitInfo { Source = this, Origin = origin, Direction = way.LengthSquared() > 1e-4f ? way.Normalized() : Facing, Damage = damage, Knockback = knock, Heavy = heavy });
        return guarded ? Struck.Guarded : Struck.Landed;
    }

    private bool Level => ToHeroFull.Y > -1.6f && ToHeroFull.Y < Mathf.Max(1.2f, Kind.Height * Size * .75f);

    private void Cut(Blow blow, float t, float dt)
    {
        for (int i = 0; i + 1 < blow.At.Length; i += 2)
        {
            if (Passes(blow.At[i], dt)) Say(blow.Sound);
            if ((_landed & 1 << i) != 0 || t < blow.At[i] * Blow.F || t - dt > blow.At[i + 1] * Blow.F || !HeroAlive || !Level) continue;
            var to = ToHero;
            float far = to.Length();
            if (far > blow.Reach * Size + .3f || far < blow.Inner || far > .4f && Facing.Dot(to / far) < blow.Wide) continue;
            var how = Smite(blow.Damage, blow.Knock, blow.Heavy, GlobalPosition);
            // Whoever rolls is not struck by this one any more.
            _landed |= 1 << i;
            Resolve(blow, how);
            if (Now != blow) return;
        }
    }

    private void Resolve(Blow blow, Struck how)
    {
        Lands(blow, how);
        if (how != Struck.Guarded) return;
        if (blow.Stopped != "" && Kind.Of(blow.Stopped) is { } answer) Answer(answer);
        else if (!blow.Heavy && Kind.Way == Way.Swarm) Velocity = -Facing * 5f;
    }

    /// <summary>Where a smash comes down.</summary>
    protected virtual Vector3 Target(Blow blow) => GlobalPosition + Facing.Rotated(Vector3.Up, Mathf.DegToRad(blow.Turn)) * blow.Ahead * Size;

    private void Smash(Blow blow)
    {
        var at = Target(blow);
        Say(blow.Sound);
        Boom(at, blow);
        if (HeroAlive && Flat(Hero.GlobalPosition - at).Length() < blow.Reach * Size + .3f && Hero.GlobalPosition.Y - at.Y is > -2f and < 1.5f) Resolve(blow, Smite(blow.Damage, blow.Knock, blow.Heavy, GlobalPosition));
        else Lands(blow, Struck.Missed);
    }

    private void Boom(Vector3 at, Blow blow)
    {
        if (Night.NightWatch.Surface(this, at + Vector3.Up * .5f, out var ground, out _)) at = ground;
        Fx.Dust(GetParent(), at + Vector3.Up * .04f, Mathf.Clamp(blow.Reach * .8f, .8f, 3f));
        DungeonDirector.Rumble(this, Mathf.Clamp(.05f + blow.Reach * .04f, .06f, .24f), 10f + Kind.Height * 4f);
        if (blow.Ring > 0f) Wave(at, blow.Ring);
    }

    /// <summary>A ring over the ground. One jumps over it.</summary>
    protected void Wave(Vector3 at, float reach, float speed = 9.5f)
    {
        var wave = new Shockwave { Reach = reach, Speed = speed };
        GetParent().AddChild(wave);
        wave.GlobalPosition = at + Vector3.Up * .03f;
        wave.ResetPhysicsInterpolation();
    }

    private void Throw(Blow blow)
    {
        Say(blow.Sound);
        if (Hero == null) return;
        var from = Muzzle(blow);
        var to = Aim + Vector3.Up * (blow.Throws is Missile.Web or Missile.Boulder ? .5f : 1f);
        // Without a hero in front of it, straight ahead.
        if (Facing.Dot(Flat(to - from).Normalized()) < .3f) to = from + Facing * 10f + Vector3.Down;
        for (int i = 0; i < blow.Count; i++)
            Shot.Fly(this, blow.Throws, from, to, blow.Speed, (i - (blow.Count - 1) / 2f) * blow.Fan + blow.Turn + _times * blow.Drift);
    }

    /// <summary>Where a missile leaves it.</summary>
    protected virtual Vector3 Muzzle(Blow blow) => GlobalPosition + Vector3.Up * Kind.Height * Size * (Kind.Way == Way.Shoot ? .95f : .62f) + Facing * (Kind.Radius * Size + .25f);

    // ---- leaps and charges ----------------------------------------------------------------------------------------
    /// <summary>How far one leap can carry it.</summary>
    protected virtual float Bound => Kind.Way == Way.Titan ? 20f : 9f;

    private void Leap(Blow blow, float t, float dt)
    {
        if (Passes(blow.At[0], dt))
        {
            var to = Aim - GlobalPosition;
            float time = (blow.At[1] - blow.At[0]) * Blow.F, far = Mathf.Min(Flat(to).Length(), Bound * Mathf.Lerp(1f, Size, .5f));
            Heading = Flat(to).LengthSquared() > .01f ? Flat(to).Normalized() : Facing;
            Airborne = true;
            CollisionMask = Layers.World;
            FloorSnapLength = 0f;
            Velocity = Heading * far / time + Vector3.Up * (Gravity * time / 2f + Mathf.Clamp(to.Y, -2f, 3f) / time);
        }
        if (!Airborne) return;
        bool down = t >= blow.At[1] * Blow.F;
        if (_landed == 0 && t > Mathf.Lerp(blow.At[0], blow.At[1], .55f) * Blow.F && HeroAlive && ToHeroFull.Length() < blow.Reach * Size + .25f)
        {
            _landed = 1;
            Resolve(blow, Smite(blow.Damage, blow.Knock, blow.Heavy, GlobalPosition - Heading * .6f));
            if (Now != blow) return;
        }
        if (!down) return;
        Say(blow.Sound);
        Land();
        if (Kind.Radius > .5f) Boom(GlobalPosition, blow);
        else Fx.Dust(GetParent(), GlobalPosition + Vector3.Up * .05f, .6f);
        if (_landed == 0) Lands(blow, Struck.Missed);
    }

    private void Land()
    {
        Airborne = false;
        CollisionMask = Kind.Way == Way.Titan ? Layers.World : Layers.World | Layers.Player | Layers.Enemy;
        FloorSnapLength = .35f;
        Velocity = new Vector3(Velocity.X * .12f, Mathf.Min(Velocity.Y, 0f), Velocity.Z * .12f);
    }

    private void Charge(Blow blow, float t, float dt)
    {
        if (!_moved)
        {
            _moved = true;
            Heading = Facing;
            Say(blow.Sound);
            // It does not stop at the hero.
            CollisionMask = Layers.World;
        }
        Look.Play(blow.Clip, .1f, Mathf.Clamp(blow.Speed / Kind.Run * .5f, 1f, 2.6f));
        var was = Velocity;
        Steer(Heading, blow.Speed, dt, 38f);
        if (_landed == 0 && HeroAlive && ToHeroFull.Length() < blow.Reach * Size + .4f && Heading.Dot(ToHero.Normalized()) > -.1f)
        {
            _landed = 1;
            Resolve(blow, Smite(blow.Damage, blow.Knock, blow.Heavy, GlobalPosition - Heading));
            if (Now != blow) return;
        }
        if (Mathf.PosMod(Clock, .16f) < dt) Fx.Dust(GetParent(), GlobalPosition + Vector3.Up * .05f, .45f);
        if (t < .2f) return;
        // Water or a drop ahead: it digs its feet in.
        if (Walled()) Bump(blow);
        else if (Flat(Velocity).Length() < blow.Speed * .3f && Flat(was).Length() < blow.Speed * .5f) Into = blow.Length;
    }

    /// <summary>Something that does not give way, right in front of it.</summary>
    protected bool Walled()
    {
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            var hit = GetSlideCollision(i);
            if (hit.GetCollider() is CharacterBody3D) continue;
            if (Flat(hit.GetNormal()).Dot(Heading) < -.55f) return true;
        }
        return false;
    }

    /// <summary>The charge has ended at something hard.</summary>
    protected virtual void Bump(Blow blow)
    {
        Velocity = -Heading * 3f + Vector3.Up * 2f;
        Sfx.Play("wall_break", GlobalPosition, 0f, 1.1f);
        Fx.Dust(GetParent(), GlobalPosition + Heading * Kind.Radius, 1.4f);
        DungeonDirector.Rumble(this, .12f, 18f);
        if (Kind.Of("Upside") is { } over) Do(over);
    }

    // ---- the rest ------------------------------------------------------------------------------------------------------
    private void Drum(Blow blow)
    {
        Say(blow.Sound);
        VaultKit.Shatter(GetParent(), LockPoint, new Color("ffb45a"), 14, 5f, true);
        foreach (var other in All)
            if (other != this && other.GlobalPosition.DistanceTo(GlobalPosition) < 22f) other.Drive(8f);
    }

    private void Shock(Blow blow)
    {
        Say(blow.Sound);
        float reach = blow.Reach * Size;
        for (int i = 0; i < 6; i++) VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * .6f + Vector3.Forward.Rotated(Vector3.Up, i * Mathf.Tau / 6f) * reach * .7f, new Color("bdf3ff"), 7, 4f, true);
        if (HeroAlive && ToHero.Length() < reach && Mathf.Abs(ToHeroFull.Y) < 1.8f) Resolve(blow, Smite(blow.Damage, blow.Knock, blow.Heavy, GlobalPosition));
    }

    private void Burst(Blow blow)
    {
        Say(blow.Sound);
        Blaze(GetParent(), LockPoint, blow.Reach);
        DungeonDirector.Rumble(this, .14f, 14f);
        var at = GlobalPosition;
        if (HeroAlive && HeroFar < blow.Reach && !Fallen) Smite(blow.Damage, blow.Knock, true, at);
        // Whoever stands next to it goes the same way.
        foreach (var other in All.ToArray())
        {
            if (other == this || other.Fallen || other.GlobalPosition.DistanceTo(at) > blow.Reach + .8f) continue;
            if (other.Kind == Kind) other.Kindle();
            else if (other.CanBurn) other.Ignite();
            else if (other.Kind.Way != Way.Titan) other.Wound(2, true, Flat(other.GlobalPosition - at).Normalized() * 5f);
        }
        Look.Show(0f);
        if (!Fallen) Die(Vector3.Zero);
    }

    private static Mesh _ball;
    /// <summary>A ball of fire that grows and is gone, with sparks out of it.</summary>
    private static void Blaze(Node where, Vector3 at, float reach)
    {
        _ball ??= new SphereMesh { Radius = 1f, Height = 2f, RadialSegments = 14, Rings = 7 };
        foreach (var (tone, size, time) in new[] { (new Color(1f, .42f, .1f, .75f), 1f, .42f), (new Color(1f, .86f, .42f, .9f), .62f, .28f) })
        {
            var paint = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = tone, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
            var ball = new MeshInstance3D { Mesh = _ball, MaterialOverride = paint, Scale = Vector3.One * .2f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            where.AddChild(ball);
            ball.GlobalPosition = at;
            var tween = ball.CreateTween().SetParallel();
            tween.TweenProperty(ball, "scale", Vector3.One * reach * size, time).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(paint, "albedo_color:a", 0f, time).SetEase(Tween.EaseType.In);
            tween.Chain().TweenCallback(Callable.From(ball.QueueFree));
        }
        VaultKit.Shatter(where, at, VaultKit.Flame, 34, 8f, true);
        var light = VaultKit.Light(where, Vector3.Zero, VaultKit.Flame, 9f, 4f);
        light.GlobalPosition = at;
        var fade = light.CreateTween();
        fade.TweenProperty(light, "light_energy", 0f, .45f);
        fade.TweenCallback(Callable.From(light.QueueFree));
    }

    /// <summary>A Cinderling that has caught fire bursts a moment later.</summary>
    internal void Kindle()
    {
        if (Fallen || Now is { Does: Does.Burst } || Kind.Of("Burst") is not { } blow) return;
        Answer(blow);
        Into = blow.First - .38f - .1f * Rng.Randf();
    }

    private float _turns;

    private void Vanish(Blow blow, float t, float dt)
    {
        if (Passes(blow.At[0], dt))
        {
            Vanishing = true;
            Look.Want = 0f;
            CollisionLayer = 0;
        }
        if (!Vanishing) return;
        Velocity = Velocity with { X = 0f, Z = 0f };
        float middle = Mathf.Lerp(blow.First, blow.Length, .55f);
        if (!_aside && t >= middle && Look.Shown <= .05f)
        {
            _aside = true;
            if (Elsewhere() is { } spot)
            {
                GlobalPosition = spot;
                Yaw = Mathf.Atan2(-ToHero.X, -ToHero.Z);
                ResetPhysicsInterpolation();
            }
            Say(blow.Sound);
            Appear();
        }
    }

    private void Appear()
    {
        Vanishing = false;
        Look.Want = 1f;
        CollisionLayer = Fallen ? 0 : Layers.Enemy | Layers.Hittable;
    }

    /// <summary>The Sentinel comes back behind the hero, the Lantern a third of a circle further on.</summary>
    private Vector3? Elsewhere()
    {
        if (!HeroAlive) return null;
        bool behind = Kind.Id == "sentinel";
        _turns += 2.2f;
        for (int i = 0; i < 9; i++)
        {
            float aside = (i + 1) / 2 * (i % 2 == 0 ? 1f : -1f) * .5f;
            var way = behind ? (-Hero.Facing).Rotated(Vector3.Up, aside) : Vector3.Forward.Rotated(Vector3.Up, _turns + aside * 1.6f);
            var at = Hero.GlobalPosition + way * (behind ? 2.2f : 8.5f);
            if (Flat(at - Home).Length() > Kind.Leash) continue;
            if (!Night.NightWatch.Surface(this, at + Vector3.Up * .4f, out var ground, out var normal) || normal.Y < .7f || Mathf.Abs(ground.Y - Hero.GlobalPosition.Y) > (behind ? 1.2f : 3.5f)) continue;
            if (HeroQuest.World.Water.LevelAt(ground) > ground.Y + .6f) continue;
            using var room = new SphereShape3D { Radius = Kind.Radius };
            using var query = new PhysicsShapeQueryParameters3D { Shape = room, CollisionMask = Layers.World, Transform = new Transform3D(Basis.Identity, ground + Vector3.Up * (Kind.Radius + .55f)) };
            if (GetWorld3D().DirectSpaceState.IntersectShape(query, 1).Count > 0) continue;
            return ground + Vector3.Up * .03f;
        }
        return null;
    }
}
