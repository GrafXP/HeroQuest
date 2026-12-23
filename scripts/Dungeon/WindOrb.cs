using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>A ball of stolen wind. Shield it or strike it and it flies back at whoever threw it.</summary>
public partial class WindOrb : Node3D, IHittable
{
    public Vector3 Velocity;
    public bool Reflected { get; private set; }
    private Node3D _owner;
    private float _life = 5f;
    private Area3D _area;
    private MeshInstance3D _core, _ring;
    private SoundLoop _hum;

    public static WindOrb Fire(Node3D owner, Vector3 from, Vector3 at, float speed)
    {
        var orb = new WindOrb { _owner = owner, Velocity = (at - from).Normalized() * speed };
        owner.GetParent().AddChild(orb);
        orb.GlobalPosition = from;
        orb.ResetPhysicsInterpolation();
        return orb;
    }

    public override void _Ready()
    {
        AddToGroup("orbs");
        _area = new Area3D { CollisionLayer = Layers.Hittable, CollisionMask = 0, Monitoring = false };
        _area.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = .45f } });
        AddChild(_area);
        var glow = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(.75f, 1f, .97f),
            EmissionEnabled = true, Emission = VaultKit.Breath, EmissionEnergyMultiplier = 1.4f,
        };
        _core = new MeshInstance3D { Mesh = new SphereMesh { Radius = .19f, Height = .38f, RadialSegments = 12, Rings = 6, Material = glow } };
        AddChild(_core);
        var haze = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoColor = new Color(.3f, .95f, .85f, .55f), CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        _ring = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = .27f, OuterRadius = .34f, Rings = 20, RingSegments = 5, Material = haze } };
        AddChild(_ring);
        var fade = new Gradient();
        fade.SetColor(0, new Color(.5f, 1f, .93f, .7f));
        fade.SetColor(1, new Color(.2f, .7f, .8f, 0f));
        var puff = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true,
        };
        AddChild(new CpuParticles3D
        {
            LocalCoords = false, Amount = 22, Lifetime = .4f, ColorRamp = fade, Gravity = Vector3.Zero, Spread = 180f,
            InitialVelocityMax = .5f, EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = .14f,
            Mesh = new SphereMesh { Radius = .07f, Height = .14f, RadialSegments = 6, Rings = 3, Material = puff },
        });
        VaultKit.Light(this, Vector3.Zero, VaultKit.Breath, 4.5f, 1.3f);
        _hum = SoundLoop.On(this, "orb_hum", fade: .08f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _life -= dt;
        _ring.RotateX(dt * 9f);
        _ring.RotateY(dt * 7f);
        // A returned orb homes in: the skill was in the timing.
        if (Reflected && IsInstanceValid(_owner) && _owner is ILockable { CanLock: true } target)
            Velocity = (target.LockPoint - GlobalPosition).Normalized() * Velocity.Length();

        var from = GlobalPosition;
        var to = from + Velocity * dt;
        var ray = PhysicsRayQueryParameters3D.Create(from, to + Velocity.Normalized() * .15f, Layers.World);
        if (_life <= 0f || GetWorld3D().DirectSpaceState.IntersectRay(ray).Count > 0)
        {
            Burst();
            return;
        }
        GlobalPosition = to;
        if (Reflected) StrikeEnemies(from, to);
        else StrikeHero(from, to);
    }

    private void StrikeEnemies(Vector3 from, Vector3 to)
    {
        foreach (var node in GetTree().GetNodesInGroup(Core.Groups.Enemies))
        {
            if (node is not ILockable { CanLock: true } foe || node is not IHittable struck) continue;
            if (foe.LockPoint.DistanceTo(to) > (node.IsInGroup(Core.Groups.Boss) ? 1.7f : .75f)) continue;
            struck.TakeHit(new HitInfo
            {
                Source = DungeonDirector.Hero(this), Origin = from, Direction = (Velocity with { Y = 0 }).Normalized(),
                Damage = 3, Knockback = 5f, Heavy = true, Reflected = true,
            });
            Burst();
            return;
        }
    }

    private void StrikeHero(Vector3 from, Vector3 to)
    {
        if (DungeonDirector.Hero(this) is not { Hearts: > 0 } player) return;
        // Distance to the hero's upright axis.
        var feet = player.GlobalPosition;
        var near = new Vector3(feet.X, Mathf.Clamp(to.Y, feet.Y + .3f, feet.Y + (player.Crouched ? 1f : 1.5f)), feet.Z);
        if (near.DistanceTo(to) > .52f) return;
        var way = Velocity.Normalized();
        var hit = new HitInfo { Source = _owner, Origin = from - way, Direction = way, Damage = 1, Knockback = 5f };
        if (player.Guards(hit.Origin))
        {
            player.ReceiveHit(hit);
            Return();
        }
        else if (!player.Evading)
        {
            player.ReceiveHit(hit);
            Burst();
        }
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (Reflected) return false;
        Return();
        return true;
    }

    private void Return()
    {
        Reflected = true;
        _life = 5f;
        Velocity = -Velocity * 1.7f;
        _area.CollisionLayer = 0;
        _hum.Pitch = 1.35f;
        Sfx.Play("orb_return", GlobalPosition);
        CreateTween().TweenProperty(_core, "scale", Vector3.One * 1.35f, .12f);
        Fx.Sparks(GetParent(), GlobalPosition, true);
    }

    private void Burst()
    {
        Sfx.Play("orb_burst", GlobalPosition);
        VaultKit.Shatter(GetParent(), GlobalPosition, VaultKit.Breath, 14, 4f, true);
        QueueFree();
    }
}
