using Godot;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>The tongue of the last bell. The only part of it that can be hurt, and only while it shows.</summary>
public partial class CurfewHeart : StaticBody3D, IHittable, ILockable, INamed
{
    internal Curfew Bell;
    /// <summary>Where it wants to hang, in the bell's own space.</summary>
    public Vector3 Rest;
    public bool Bare { get; private set; }
    public string Label => "Tongue of the Last Bell";
    public Vector3 LockPoint => GlobalPosition;
    public bool CanLock => Bare;
    private ShaderMaterial _glow;
    private MeshInstance3D _mesh, _cord;
    private OmniLight3D _light;
    private float _time, _jolt;

    public override void _Ready()
    {
        TopLevel = true;
        CollisionLayer = 0;
        CollisionMask = 0;
        AddToGroup("lockable");
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = .72f } });
        _mesh = VaultKit.Make("Tongue", this);
        _mesh.Scale = Vector3.One * 1.9f;
        _glow = Hours.Paint(_mesh, Hour.Midnight, 1.2f);
        _cord = new MeshInstance3D
        {
            TopLevel = true, Mesh = new CylinderMesh { TopRadius = .07f, BottomRadius = .07f, Height = 1f, RadialSegments = 8, Rings = 1, Material = VaultKit.Pigment(new Color("3a2a35")) },
        };
        AddChild(_cord);
        _light = VaultKit.Light(this, Vector3.Zero, Hour.Midnight.Tint(), 8f, .6f);
        GlobalPosition = Bell.GlobalPosition + Vector3.Up * 1.5f;
    }

    public void Show(bool bare)
    {
        Bare = bare;
        CollisionLayer = bare ? Layers.Hittable : 0;
        if (bare) AddToGroup("hittable");
        else RemoveFromGroup("hittable");
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        _jolt = Mathf.MoveToward(_jolt, 0f, dt * 2.5f);
        var yaw = new Basis(Vector3.Up, Bell.HeadYaw);
        GlobalPosition = GlobalPosition.Lerp(Bell.GlobalPosition + yaw * Rest, 1f - Mathf.Exp(-7f * dt));
        var root = Bell.GlobalPosition + yaw * Bell.Root;
        var up = root - GlobalPosition;
        float length = up.Length();
        if (length > .1f)
        {
            up /= length;
            var x = up.Cross(Mathf.Abs(up.Z) > .9f ? Vector3.Right : Vector3.Forward).Normalized();
            _cord.GlobalTransform = new Transform3D(new Basis(x, up * length, x.Cross(up)), GlobalPosition + up * length * .5f);
            _mesh.Basis = new Basis(x, up, x.Cross(up)).Scaled(Vector3.One * (1.9f + .12f * Mathf.Sin(_time * 7f) + .3f * _jolt));
        }
        _glow?.SetShaderParameter("glow", (Bare ? 1.6f + .7f * Mathf.Sin(_time * 7f) : .5f) + 2f * _jolt);
        _light.LightEnergy = Bare ? 2.4f + _jolt * 2f : .6f;
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (!Bare) return false;
        _jolt = 1f;
        return Bell.Wound(hit);
    }
}
