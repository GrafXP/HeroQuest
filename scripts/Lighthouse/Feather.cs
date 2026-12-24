using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Lighthouse;

/// <summary>A brass feather that an arrow can set. Some stay as they are then, others go back and forth with every shot. +Z looks towards the archer.</summary>
public partial class Feather : StaticBody3D, IHittable, INamed
{
    public string Label => "Feather";
    /// <summary>One shot is enough for good.</summary>
    public bool Stays;
    public bool Down { get; private set; }
    public float Size = 1f;
    /// <summary>Refuses to move while this is false.</summary>
    public Func<bool> When;
    public event Action Struck;
    private Node3D _vane;
    private float _tilt, _shake, _wait;
    private StandardMaterial3D _eye;
    private static Mesh _plume, _base;

    public Feather(bool down = false) => Down = down;
    public Feather() { }

    public override void _Ready()
    {
        // Only blades and arrows meet it. Light and feet pass.
        (CollisionLayer, CollisionMask) = (Layers.Hittable, 0);
        AddToGroup("hittable");
        if (_plume == null)
        {
            var paint = new Painter(49);
            // The quill stands on the hinge and bends a little.
            Vector3 Quill(float t) => new(.1f * Sin(t * 2.2f), -.42f + 1.02f * t, 0);
            for (int i = 0; i < 6; i++) paint.Shaft(Quill(i / 6f), Quill((i + 1) / 6f), .035f - .004f * i, .031f - .004f * i, Bronze, 6);
            for (int i = 0; i < 9; i++)
            {
                float t = .24f + i * .082f, wide = .34f * Sin(Pi * (.16f + .8f * i / 9f));
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 a = Quill(t), b = Quill(t + .1f), c = a + new Vector3(s * wide, .17f, .03f);
                    var tint = (s > 0 ? Gold : Bronze) * (i % 2 == 0 ? 1f : .86f);
                    paint.Face(a, b, c, new Vector3(0, 0, -2f), tint);
                    paint.Face(a, b, c, new Vector3(0, 0, 2f), tint * .7f);
                }
            }
            _plume = paint.Bake(Light.Paint);
            foreach (int s in new[] { -1, 1 }) paint.Block(new Vector3(s * .17f, -.62f, 0), new Vector3(.09f, .3f, .22f), Dark, rough: .004f);
            paint.Shaft(new Vector3(-.24f, -.42f, 0), new Vector3(.24f, -.42f, 0), .05f, .05f, Gold, 8);
            paint.Block(new Vector3(0, -.68f, -.04f), new Vector3(.6f, .1f, .34f), Dark, rough: .004f);
            _base = paint.Bake(Light.Paint);
        }
        var body = new Node3D { Scale = Vector3.One * Size };
        AddChild(body);
        body.AddChild(new MeshInstance3D { Mesh = _base });
        body.AddChild(_vane = new Node3D { Position = new Vector3(0, -.42f, 0) });
        _vane.AddChild(new MeshInstance3D { Mesh = _plume, Position = new Vector3(0, .42f, 0) });
        _eye = new StandardMaterial3D { AlbedoColor = new Color("6a4a2a"), EmissionEnabled = true, Emission = Light.Sea };
        _vane.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .075f, Height = .15f, RadialSegments = 12, Rings = 6, Material = _eye }, Position = new Vector3(.07f, .62f, .05f) });
        VaultKit.Box(this, new Vector3(1f, 1.35f, .3f) * Size, new Vector3(0, .02f, 0) * Size);
        VaultKit.Light(this, new Vector3(0, .2f, .7f), new Color("ffdf9a"), 3.2f, .9f);
        _tilt = Down ? 1f : 0f;
        Pose();
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (!hit.Ranged)
        {
            _shake = .5f;
            Sfx.Play("feather_ring", GlobalPosition, -8f, .8f);
            return true;
        }
        if (_wait > 0f) return true;
        _wait = .5f;
        _shake = 1f;
        if (Stays && Down || When?.Invoke() == false)
        {
            Sfx.Play("feather_ring", GlobalPosition, -6f, .8f);
            return true;
        }
        Down = !Down;
        Sfx.Play("feather_ring", GlobalPosition, 0f, Down ? 1f : 1.12f);
        VaultKit.Shatter(GetParent(), GlobalPosition, new Color("ffd572"), 8, 3f, true);
        Struck?.Invoke();
        return true;
    }

    /// <summary>Puts it back without telling anyone.</summary>
    public void Rest(bool down) => Down = down;

    private void Pose() => _vane.Rotation = new Vector3(-1.15f * _tilt + .16f * _shake * Sin(_shake * 40f), 0, 0);

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _wait -= dt;
        _eye.EmissionEnergyMultiplier = Down == Stays && Stays ? .2f : 1.3f + .5f * Sin(Time.GetTicksMsec() * .004f);
        if (_shake <= 0f && _tilt == (Down ? 1f : 0f)) return;
        _shake = MoveToward(_shake, 0f, dt * 1.6f);
        _tilt = MoveToward(_tilt, Down ? 1f : 0f, dt * 6f);
        Pose();
    }
}
