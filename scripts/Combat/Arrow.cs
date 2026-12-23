using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.Combat;

/// <summary>
/// An arrow on a ballistic path. Trace predicts exactly the path it will fly, which is what the
/// bow's aiming marker shows. It sticks where it lands and can be picked up again.
/// </summary>
public partial class Arrow : Node3D
{
    public const float Gravity = 9f, MaxTime = 3.2f;
    private const float Length = .76f, Step = 1f / 30f;
    private const uint Mask = Layers.World | Layers.Hittable | Layers.Enemy;

    /// <summary>What a shot would hit. Target is null for plain walls and floors.</summary>
    public readonly record struct Impact(bool Hit, Vector3 Point, Vector3 Normal, IHittable Target, Node3D Collider, float Time);

    public Vector3 Origin, Launch;
    public int Damage = 1;
    private PlayerController _archer;
    private float _time, _rest, _quiver;
    private bool _stuck, _spare;
    private MeshInstance3D _mesh;
    private CpuParticles3D _wake;

    public static Vector3 At(Vector3 origin, Vector3 launch, float time) => origin + launch * time + Vector3.Down * (.5f * Gravity * time * time);

    public static Arrow Fire(PlayerController archer, Vector3 origin, Vector3 launch, int damage)
    {
        var arrow = new Arrow { _archer = archer, Origin = origin, Launch = launch, Damage = damage };
        archer.GetParent().AddChild(arrow);
        arrow.Place(origin, launch);
        arrow.ResetPhysicsInterpolation();
        return arrow;
    }

    /// <summary>First thing on the path between two moments of the flight.</summary>
    private static Impact Cast(PhysicsDirectSpaceState3D space, Vector3 from, Vector3 to, Rid self, float time)
    {
        var ray = PhysicsRayQueryParameters3D.Create(from, to, Mask, new() { self });
        ray.CollideWithAreas = true;   // wind orbs are areas
        var hit = space.IntersectRay(ray);
        if (hit.Count == 0) return default;
        var collider = hit["collider"].AsGodotObject() as Node3D;
        return new Impact(true, (Vector3)hit["position"], (Vector3)hit["normal"], Hittables.Find(collider), collider, time);
    }

    /// <summary>Follow a shot to its impact without firing it.</summary>
    public static Impact Trace(PlayerController archer, Vector3 origin, Vector3 launch)
    {
        var space = archer.GetWorld3D().DirectSpaceState;
        var from = origin;
        for (float t = Step; t < MaxTime; t += Step)
        {
            var to = At(origin, launch, t);
            var hit = Cast(space, from, to, archer.GetRid(), t);
            if (hit.Hit) return hit;
            from = to;
        }
        return new Impact(false, from, Vector3.Up, null, null, MaxTime);
    }

    public override void _Ready()
    {
        AddToGroup("arrows");
        _mesh = WeaponKit.Make("Arrow", this);
        _mesh.Position = new Vector3(0, 0, -Length);   // the node sits at the point
        var fade = new Gradient();
        fade.SetColor(0, new Color(.75f, 1f, .97f, .5f));
        fade.SetColor(1, new Color(.5f, .9f, 1f, 0f));
        var air = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true,
        };
        _wake = new CpuParticles3D
        {
            LocalCoords = false, Amount = 40, Lifetime = .28f, ColorRamp = fade, Gravity = Vector3.Zero, Position = new Vector3(0, 0, -Length),
            Mesh = new BoxMesh { Size = new Vector3(.011f, .011f, .26f), Material = air }, InitialVelocityMax = .1f, Emitting = false,
        };
        AddChild(_wake);
    }

    private void Place(Vector3 point, Vector3 velocity)
    {
        var z = velocity.Normalized();
        var x = Mathf.Abs(z.Y) > .98f ? Vector3.Right : Vector3.Up.Cross(z).Normalized();
        GlobalTransform = new Transform3D(new Basis(x, z.Cross(x), z), point);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (_stuck) { Rest(dt); return; }
        var from = At(Origin, Launch, _time);
        _time += dt;
        var to = At(Origin, Launch, _time);
        var velocity = Launch + Vector3.Down * Gravity * _time;
        var hit = Cast(GetWorld3D().DirectSpaceState, from, to, IsInstanceValid(_archer) ? _archer.GetRid() : default, _time);
        Place(hit.Hit ? hit.Point : to, velocity);
        if (_time > .09f) _wake.Emitting = true;   // not in the archer's face
        if (hit.Hit) Strike(hit, velocity);
        else if (_time > MaxTime * 2f) QueueFree();
    }

    private void Strike(in Impact hit, Vector3 velocity)
    {
        _wake.Emitting = false;
        if (hit.Target == null)
        {
            Fx.Dust(GetParent(), hit.Point, .35f);
            Wild.Animal.Noise(GetTree(), hit.Point, 9f);
            Sfx.Play("arrow_stone", hit.Point);
            Stick(null, velocity);
            _spare = true;
            return;
        }
        var way = velocity.Normalized();
        bool critical = Hittables.IsWeakSpot(hit.Target, hit.Point);
        int damage = critical ? Damage * 2 : Damage;
        var from = hit.Point - way * 1.5f;
        bool landed = hit.Target.TakeHit(new HitInfo
        {
            Source = _archer, Origin = from, Direction = (way with { Y = 0f }).Normalized(), Damage = damage, Knockback = 1.5f + damage, Heavy = damage > 2,
            Ranged = true, Point = hit.Point, Critical = critical, Weapon = WeaponId.Bow,
        });
        if (IsInstanceValid(_archer)) _archer.ArrowLanded(hit.Target, landed, critical);
        Fx.Sparks(GetParent(), hit.Point, critical && landed);
        if (landed && hit.Target is IHasHealth)
        {
            Sfx.Play("arrow_flesh", hit.Point);
            if (critical) Sfx.Play("hit_critical", hit.Point);
        }
        else if (hit.Target is not Dungeon.WindOrb) Sfx.Play("arrow_stone", hit.Point, -2f);
        // Armour and orbs shed it, bodies and wood hold it.
        if (!landed || hit.Target is not Node3D body || !IsInstanceValid(body) || body.IsQueuedForDeletion()) { QueueFree(); return; }
        Stick(body, velocity);
    }

    private void Stick(Node3D body, Vector3 velocity)
    {
        _stuck = true;
        _quiver = 1f;
        GlobalPosition += velocity.Normalized() * .11f;
        if (body != null) Callable.From(() => { if (IsInstanceValid(body)) Reparent(body); }).CallDeferred();
    }

    private void Rest(float dt)
    {
        _rest += dt;
        _quiver = Mathf.MoveToward(_quiver, 0f, dt * 2.6f);
        _mesh.Rotation = new Vector3(.05f * _quiver * _quiver * Mathf.Sin(_rest * 70f), 0, 0);
        if (_rest > (_spare ? 40f : 9f)) { QueueFree(); return; }
        if (_spare && _rest > .5f && IsInstanceValid(_archer) && _archer.GlobalPosition.DistanceTo(GlobalPosition) < 1.5f && _archer.TakeArrows(1))
        {
            Sfx.Ui("arrows", -5f, 1.1f);
            QueueFree();
        }
    }
}
