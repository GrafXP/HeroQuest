using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.Combat;

/// <summary>
/// A weapon on its way. It turns through the air by its own style, sticks in what it hits and
/// rides the wind back to the hero's hand when called, striking what stands in between.
/// </summary>
public partial class ThrownWeapon : Node3D
{
    private enum Mode { Flying, Stuck, Returning }

    private const float ReturnSpeed = 30f, MaxDistance = 48f;

    public WeaponDef Weapon { get; private set; }
    public bool Returning => _mode == Mode.Returning;
    public bool Stuck => _mode == Mode.Stuck;

    private Mode _mode = Mode.Flying;
    private PlayerController _hero;
    private Vector3 _velocity, _axis;
    private float _time, _wobble, _speed;
    private bool _shed;
    private Node3D _model;
    private Basis _pose;
    private Node3D _host;
    private Vector3 _hostOffset;
    private readonly HashSet<ulong> _struck = new();
    private ulong _shedBy;
    private CpuParticles3D _wind;
    private SoundLoop _whirl;
    private SphereShape3D _ball;
    private PhysicsShapeQueryParameters3D _query;

    public static ThrownWeapon Launch(PlayerController hero, WeaponDef weapon, Node3D model, Vector3 from, Vector3 target)
    {
        var d = target - from;
        float flight = d.Length() / weapon.Throw.Speed;
        var thrown = new ThrownWeapon
        {
            _hero = hero, Weapon = weapon, _model = model,
            // Lift the throw by what gravity will take, so it arrives where the crosshair was.
            _velocity = d.Normalized() * weapon.Throw.Speed + Vector3.Up * (.5f * weapon.Throw.Gravity * flight),
        };
        hero.GetParent().AddChild(thrown);
        thrown.GlobalPosition = from;
        thrown.ResetPhysicsInterpolation();
        return thrown;
    }

    public override void _Ready()
    {
        AddToGroup("thrown");
        _ball = new SphereShape3D { Radius = Weapon.Id == WeaponId.Greatsword ? .8f : .32f };
        _query = new PhysicsShapeQueryParameters3D { Shape = _ball, CollisionMask = Layers.Hittable, CollideWithAreas = true };
        AddChild(_model);
        // Turn around the balance point instead of the grip.
        _model.Position = new Vector3(0, 0, -(Weapon.Id == WeaponId.Spear ? .3f : Weapon.BladeTo * .55f));
        var way = (_velocity with { Y = 0f }).Normalized();
        _axis = way.Cross(Vector3.Up).Normalized();   // end over end, forward
        _pose = Weapon.Id switch
        {
            WeaponId.Greatsword => WeaponKit.Frame(way.Cross(Vector3.Up), way),   // flat, like a rotor
            WeaponId.Spear => WeaponKit.Frame(_velocity, Vector3.Down),
            _ => WeaponKit.Frame(Vector3.Up, way),
        };
        Basis = _pose;
        _whirl = SoundLoop.On(this, "throw_whirl", Weapon.Id == WeaponId.Spear ? .35f : 1f, fade: .06f);
        _whirl.PitchScale = _whirl.Pitch = Weapon.Id == WeaponId.Greatsword ? .72f : Weapon.Id == WeaponId.Axe ? .9f : 1.1f;
        var fade = new Gradient();
        fade.SetColor(0, new Color(.4f, 1f, .92f, .55f));
        fade.SetColor(1, new Color(.2f, .8f, .9f, 0f));
        var air = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add, VertexColorUseAsAlbedo = true,
        };
        AddChild(_wind = new CpuParticles3D
        {
            LocalCoords = false, Amount = 46, Lifetime = .42f, ColorRamp = fade, Gravity = Vector3.Zero, Spread = 180f, InitialVelocityMax = .7f,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = .3f,
            Mesh = new SphereMesh { Radius = .045f, Height = .09f, RadialSegments = 6, Rings = 3, Material = air },
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _query?.Dispose();
            _ball?.Dispose();
        }
        base.Dispose(disposing);
    }

    /// <summary>Call the weapon home. The wind carries it through walls.</summary>
    public void Recall()
    {
        if (_mode == Mode.Returning) return;
        if (_mode == Mode.Stuck) Fx.Dust(GetParent(), GlobalPosition, .5f);
        _mode = Mode.Returning;
        _whirl.Level = 1f;
        Sfx.Play("throw_recall", _hero.GlobalPosition + Vector3.Up * 1.3f);
        _speed = 6f;
        // Everyone can be hit again on the way back, except whoever it was stuck in.
        _struck.Clear();
        if (_host != null && IsInstanceValid(_host)) _struck.Add(_host.GetInstanceId());
        if (_shed) _struck.Add(_shedBy);
        _host = null;
        _wind.Emitting = true;
        _axis = Vector3.Up.Cross(ToHand().Normalized()).Normalized();
    }

    private Vector3 ToHand() => _hero.GlobalPosition + Vector3.Up * 1.35f + _hero.Facing * .35f - GlobalPosition;

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (!IsInstanceValid(_hero)) { QueueFree(); return; }
        _time += dt;
        switch (_mode)
        {
            case Mode.Flying: Fly(dt); break;
            case Mode.Stuck: Hang(dt); break;
            case Mode.Returning: Return(dt); break;
        }
    }

    private void Fly(float dt)
    {
        _velocity += Vector3.Down * Weapon.Throw.Gravity * dt;
        var from = GlobalPosition;
        var to = from + _velocity * dt;
        var space = GetWorld3D().DirectSpaceState;
        var ray = PhysicsRayQueryParameters3D.Create(from, to + _velocity.Normalized() * .25f, Layers.World | Layers.Hittable | Layers.Enemy, new() { _hero.GetRid() });
        ray.CollideWithAreas = true;
        var hit = space.IntersectRay(ray);
        GlobalPosition = to;
        Spin(dt);
        // The blade is wide: a sphere catches what the centre line misses.
        if (Hittables.Find(hit.Count > 0 ? hit["collider"].AsGodotObject() : null) is { } direct) { if (Strike(direct)) return; }
        else if (Sweep(space, to) is { } near) { if (Strike(near)) return; }
        else if (hit.Count > 0) { Embed((Vector3)hit["position"], null); return; }
        if (_hero.GlobalPosition.DistanceTo(to) > MaxDistance || to.Y < _hero.GlobalPosition.Y - 30f) Recall();
    }

    private void Spin(float dt)
    {
        switch (Weapon.Id)
        {
            case WeaponId.Spear: Basis = WeaponKit.Frame(_velocity, Vector3.Down).Rotated(_velocity.Normalized(), _time * 9f); break;
            case WeaponId.Greatsword: Basis = _pose.Rotated(Vector3.Up, _time * 17f); break;
            default: Basis = _pose.Rotated(_axis, Mathf.DegToRad(Weapon.Throw.SpinPerSecond) * _time); break;
        }
    }

    private IHittable Sweep(PhysicsDirectSpaceState3D space, Vector3 at)
    {
        _query.Transform = new Transform3D(Basis.Identity, at);
        foreach (var found in space.IntersectShape(_query, 8))
            if (Hittables.Find(found["collider"].AsGodotObject()) is Node3D node && !_struck.Contains(node.GetInstanceId()))
                return (IHittable)node;
        return null;
    }

    /// <summary>Returns true when the flight ends here.</summary>
    private bool Strike(IHittable target)
    {
        var node = (Node3D)target;
        if (!_struck.Add(node.GetInstanceId())) return false;
        bool home = _mode == Mode.Returning;
        var way = (home ? ToHand() : _velocity) with { Y = 0f };
        int damage = home ? Mathf.Max(1, Weapon.Throw.Damage / 2) : Weapon.Throw.Damage;
        bool critical = !home && Hittables.IsWeakSpot(target, GlobalPosition);
        bool landed = target.TakeHit(new HitInfo
        {
            Source = _hero, Origin = GlobalPosition - way.Normalized() * 1.5f, Direction = way.Normalized(), Damage = critical ? damage + 2 : damage,
            Knockback = 5f, Heavy = true, Ranged = true, Point = GlobalPosition, Critical = critical,
            Weapon = Weapon.Id, Returning = home,
        });
        if (landed) Fx.Sparks(GetParent(), GlobalPosition, true);
        if (landed && target is IHasHealth) Sfx.Play(critical ? "hit_critical" : "hit_heavy", GlobalPosition);
        _hero.WeaponLanded(landed);
        if (home || Weapon.Throw.Pierces && landed) return false;
        // It bites, hangs for a moment and comes home by itself.
        Embed(GlobalPosition, landed && IsInstanceValid(node) ? node : null);
        // Armour that moves cannot hold it: it bounces off and turns around.
        if (!landed && target is ILockable) (_shed, _shedBy) = (true, node.GetInstanceId());
        return true;
    }

    private void Embed(Vector3 point, Node3D host)
    {
        _mode = Mode.Stuck;
        _wobble = 1f;
        _time = 0f;
        _wind.Emitting = false;
        _whirl.Level = 0f;
        GlobalPosition = point;
        _host = host;
        if (host != null) { _hostOffset = point - host.GlobalPosition; return; }
        // Point first into the stone.
        var into = _velocity.Normalized();
        _pose = WeaponKit.Frame(into, into.Cross(_axis));
        Basis = _pose;
        GlobalPosition = point - into * Weapon.BladeTo * (Weapon.Id == WeaponId.Spear ? .62f : .25f);
        Fx.Dust(GetParent(), point, .7f);
        Sfx.Play("throw_stick", point);
        _hero.Rumble(.08f);
    }

    private void Hang(float dt)
    {
        _wobble = Mathf.MoveToward(_wobble, 0f, dt * 2.2f);
        if (_host != null)
        {
            if (IsInstanceValid(_host)) GlobalPosition = _host.GlobalPosition + _hostOffset;
            if (_time > .28f || !IsInstanceValid(_host)) Recall();
            return;
        }
        Basis = _pose.Rotated(_axis, .16f * _wobble * _wobble * Mathf.Sin(_time * 48f));
        if (_shed && _time > .12f) { Recall(); return; }
        if (_time > .35f && _hero.GlobalPosition.DistanceTo(GlobalPosition) < 1.6f) _hero.CatchWeapon(this);
        else if (_time > 25f) Recall();
    }

    private void Return(float dt)
    {
        _speed = Mathf.MoveToward(_speed, ReturnSpeed, dt * 70f);
        var to = ToHand();
        if (to.Length() < _speed * dt + .35f) { _hero.CatchWeapon(this); return; }
        GlobalPosition += to.Normalized() * _speed * dt;
        Basis = WeaponKit.Frame(Vector3.Up, -to).Rotated(_axis, -_time * 24f);
        if (Sweep(GetWorld3D().DirectSpaceState, GlobalPosition) is { } hit) Strike(hit);
    }
}
