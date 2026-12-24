using Godot;
using HeroQuest.Audio;
using HeroQuest.Dungeon;
using HeroQuest.World;
using static HeroQuest.World.Painter;

namespace HeroQuest.Weights;

/// <summary>
/// A beam with a pan on each side. The heavier side goes down, further the greater the difference is. Balanced for a
/// moment, with something on both sides, it sets its target going.
/// </summary>
public partial class Scales : Node3D
{
    [Export] public NodePath Target;
    /// <summary>Metres from the post to a pan, height of the beam, and how far a pan goes up or down from the middle.</summary>
    [Export] public float Arm = 2.1f, High = 3.7f, Swing = .6f;
    /// <summary>The difference at which a pan reaches the ground.</summary>
    [Export] public int Full = 3;
    /// <summary>A loaf of stone is fixed to the left pan, with so many studs.</summary>
    [Export] public int Loaf;
    /// <summary>It was brought into balance on an earlier visit.</summary>
    public bool Settled;
    public event System.Action Even;

    public Deck Left { get; private set; }
    public Deck Right { get; private set; }
    /// <summary>-1 with the left pan on the ground, 1 with the right one.</summary>
    public float Tilt { get; private set; }
    public bool Balanced { get; private set; }

    private const float Rest = .78f, Pan = .85f;
    private Node3D _beam;
    private float _speed, _level;
    private SoundLoop _creak;

    public override void _Ready()
    {
        var paint = new Painter(62);
        Color wood = Paint("6b4630"), stone = Paint("8d8c86");
        paint.Shaft(Vector3.Zero, Up(.35f), .62f, .5f, stone, 10);
        paint.Shaft(Up(.35f), Up(High), .17f, .12f, wood, 10);
        paint.Shaft(Up(High - .12f), Up(High + .12f), .2f, .2f, Bronze, 12);
        var look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        AddChild(new MeshInstance3D { Name = "Post", Mesh = paint.Bake(look) });
        var post = new StaticBody3D { Name = "PostBody", CollisionLayer = Combat.Layers.World, CollisionMask = 0 };
        post.AddToGroup("noclimb");
        VaultKit.Cylinder(post, .5f, .35f);
        VaultKit.Cylinder(post, .17f, High);
        AddChild(post);

        paint.Beam(new Vector3(-Arm - .12f, 0, 0), new Vector3(Arm + .12f, 0, 0), .16f, .2f, wood);
        foreach (int side in new[] { -1, 1 }) paint.Shaft(new Vector3(side * Arm, -.02f, -.12f), new Vector3(side * Arm, -.02f, .12f), .13f, .13f, Bronze, 10);
        // The tongue in the middle shows the smallest difference.
        paint.Shaft(Up(.05f), Up(.62f), .05f, .012f, Gold, 6);
        AddChild(_beam = new Node3D { Name = "Beam", Position = Up(High) });
        _beam.AddChild(new MeshInstance3D { Mesh = paint.Bake(look) });

        paint.Shaft(Up(-.14f), Up(-.005f), Pan * .94f, Pan * 1.08f, Bronze, 16);
        paint.Ring(Up(.004f), Pan * .8f, .06f, Gold, 32);
        for (int i = 0; i < 4; i++)
        {
            var corner = Radial(Mathf.Pi / 4f + i * Mathf.Pi / 2f) * Pan * 1.02f;
            paint.Shaft(corner, Up(High - Rest), .018f, .018f, Paint("3d3a3a"), 5);
        }
        var pan = paint.Bake(look);
        foreach (int side in new[] { -1, 1 })
        {
            var deck = new Deck { Name = side < 0 ? "Left" : "Right", Half = Vector2.One * Pan, Position = new Vector3(side * Arm, Rest, 0) };
            AddChild(deck);
            deck.AddChild(new MeshInstance3D { Mesh = pan });
            if (side < 0) Left = deck;
            else Right = deck;
        }
        if (Loaf > 0)
        {
            Left.Built = Loaf;
            var crust = Paint("a8733f");
            paint.Boulder(Up(.2f), .52f, crust, .72f, 0f, 4, 12, true);
            for (int i = -1; i <= 1; i++) paint.Beam(new Vector3(i * .26f - .12f, .53f - Mathf.Abs(i) * .05f, -.2f), new Vector3(i * .26f + .12f, .53f - Mathf.Abs(i) * .05f, .2f), .07f, .05f, Paint("e6c58a"));
            for (int k = 0; k < 4; k++)
                for (int i = 0; i < Loaf; i++)
                {
                    var front = Radial(k * Mathf.Pi / 2f);
                    var at = front * .56f + Radial((k + 1) * Mathf.Pi / 2f) * (i - (Loaf - 1) / 2f) * .1f + Up(.16f);
                    paint.Shaft(at, at + front * .06f, .042f, .026f, Gold, 8);
                }
            Left.AddChild(new MeshInstance3D { Name = "Loaf", Mesh = paint.Bake(look) });
        }
        Balanced = Settled;
        _creak = SoundLoop.On(this, "clockwork", 0f, Up(High), .3f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        int left = Left.Weigh(dt), right = Right.Weigh(dt);
        float want = Balanced ? 0f : Mathf.Clamp((right - left) / (float)Full, -1f, 1f);
        // It swings a little past its place before it comes to rest.
        _speed += ((want - Tilt) * 14f - _speed * 4.6f) * dt;
        // Nobody gets crushed.
        if (_speed > 0f && Right.Blocked || _speed < 0f && Left.Blocked) _speed = 0f;
        float before = Tilt;
        Tilt = Mathf.Clamp(Tilt + _speed * dt, -1f, 1f);
        if (Mathf.Abs(Tilt) >= 1f)
        {
            if (Mathf.Abs(before) < 1f && Mathf.Abs(_speed) > .3f) Sfx.Play("stone_stop", (Tilt < 0f ? Left : Right).GlobalPosition, -8f, 1.2f);
            _speed = 0f;
        }
        Left.MoveTo(new Vector3(-Arm, Rest + Swing * Tilt, 0));
        Right.MoveTo(new Vector3(Arm, Rest - Swing * Tilt, 0));
        _beam.Rotation = new Vector3(0, 0, -Mathf.Asin(Swing * Tilt / Arm));
        _creak.Level = Mathf.Min(1f, Mathf.Abs(_speed) * 1.6f);
        if (Balanced) return;
        _level = left == right && left > 0 && Mathf.Abs(Tilt) < .06f ? _level + dt : 0f;
        if (_level < 1f) return;
        Balanced = true;
        Sfx.Play("stone_lock", _beam.GlobalPosition);
        Music.Sting("solved");
        if (Target != null) (GetNodeOrNull(Target) as IMechanism)?.Set(true);
        Even?.Invoke();
    }
}
