using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>A bronze bob sweeping through a passage (along local X). Hangs still while the hour Still rules.</summary>
public partial class Pendulum : Node3D
{
    [Export] public float Length = 6f;
    [Export] public float Swing = 58f;
    [Export] public float Period = 3.2f;
    [Export] public float Phase;
    [Export] public int Still = -1;
    [Export] public int Damage = 1;
    /// <summary>Metres from its pivot up to the ceiling. Without it something else holds the pivot.</summary>
    [Export] public float Hang;

    public float Angle { get; private set; }
    private Node3D _arm;
    private Area3D _blade;
    private float _time, _reach = 1f, _wait;

    public override void _Ready()
    {
        _arm = new Node3D();
        AddChild(_arm);
        _arm.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = .07f, BottomRadius = .07f, Height = Length - .8f, RadialSegments = 8, Rings = 1, Material = VaultKit.Pigment(new Color("4a4b59"), polish: .5f) },
            Position = Vector3.Down * (Length - .8f) / 2f,
        });
        VaultKit.Make("Bob", _arm, Vector3.Down * Length);
        _blade = new Area3D { CollisionLayer = 0, CollisionMask = Layers.Player, Monitorable = false, Position = Vector3.Down * Length };
        _blade.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.9f, 1.7f, .5f) } });
        _arm.AddChild(_blade);
        _time = Phase * Period;
        if (Hang <= 0f) return;
        // Two beams come down from the ceiling and hold the axle between them.
        Material wood = VaultKit.Pigment(new Color("5a4236")), iron = VaultKit.Pigment(new Color("4a4b59"));
        void Part(Mesh mesh, Material look, Vector3 at, Vector3 turn = default) => AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = look, Position = at, Rotation = turn });
        foreach (int s in new[] { -1, 1 }) Part(new BoxMesh { Size = new Vector3(.2f, Hang + .16f, .14f) }, wood, new Vector3(0, Hang / 2f - .08f, s * .46f));
        Part(new BoxMesh { Size = new Vector3(.12f, .14f, .8f) }, wood, Vector3.Up * .7f);
        Part(new BoxMesh { Size = new Vector3(.5f, .12f, 1.3f) }, iron, Vector3.Up * (Hang - .06f));
        Part(new CylinderMesh { TopRadius = .06f, BottomRadius = .06f, Height = 1.2f, RadialSegments = 10, Rings = 1 }, iron, Vector3.Zero, new Vector3(Mathf.Pi / 2f, 0, 0));
        _arm.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .15f, BottomRadius = .15f, Height = .3f, RadialSegments = 12, Rings = 1 }, MaterialOverride = iron, Rotation = new Vector3(Mathf.Pi / 2f, 0, 0) });
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        bool still = Still >= 0 && BelfryDirector.Of(this)?.Now == (Hour)Still;
        _reach = Mathf.MoveToward(_reach, still ? 0f : 1f, dt * .8f);
        float before = Angle;
        _time += dt;
        Angle = Mathf.DegToRad(Swing) * _reach * Mathf.Sin(_time * Mathf.Tau / Period);
        _arm.Rotation = new Vector3(0, 0, Angle);
        if (_reach > .4f && Mathf.Sign(before) != Mathf.Sign(Angle)) Sfx.Play("swing_heavy", _blade.GlobalPosition, 0f, .5f);
        _wait -= dt;
        if (_wait > 0f || _reach < .15f) return;
        foreach (var body in _blade.GetOverlappingBodies())
        {
            if (body is not PlayerController player) continue;
            _wait = .8f;
            var way = GlobalBasis.X * Mathf.Sign(Angle - before);
            player.ReceiveHit(new HitInfo { Source = this, Origin = player.GlobalPosition - way, Direction = way, Damage = Damage, Knockback = 8f, Heavy = true });
        }
    }
}
