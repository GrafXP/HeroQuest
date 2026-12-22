using Godot;
using HeroQuest.Combat;

namespace HeroQuest.Dungeon;

/// <summary>One bell of a chord.</summary>
public partial class ChordBell : StaticBody3D, IHittable, INamed
{
    internal BellChord Row;
    internal int Index;
    internal Hour Hour;
    internal float Chain;
    public string Label => "Bell of a Chord";
    private Node3D _pivot;
    private ShaderMaterial _glow;
    private float _swing, _time, _shine;

    public override void _Ready()
    {
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("noclimb");
        AddToGroup("hittable");
        _pivot = new Node3D { Position = Vector3.Up * .4f };
        AddChild(_pivot);
        var mesh = VaultKit.Make("Bell", _pivot);
        mesh.Scale = Vector3.One * .8f;
        _glow = Hours.Paint(mesh, Hour, .4f);
        for (float y = 0f; y < Chain; y += .5f) VaultKit.Make("Chain", this, Vector3.Up * (y + .5f));
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = .46f } });
    }

    public void Shine() => _shine = 1f;

    public bool TakeHit(in HitInfo hit)
    {
        (_swing, _time) = (1f, 0f);
        Row.Struck(Index);
        return true;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        _swing = Mathf.MoveToward(_swing, 0f, dt * .5f);
        _shine = Mathf.MoveToward(_shine, 0f, dt * .4f);
        _pivot.Rotation = new Vector3(.6f * _swing * Mathf.Sin(_time * 8f), 0, 0);
        _glow?.SetShaderParameter("glow", .4f + 1.2f * _swing + 1.6f * _shine);
    }
}
