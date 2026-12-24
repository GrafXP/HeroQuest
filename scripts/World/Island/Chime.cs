using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;

namespace HeroQuest.World.Island;

/// <summary>A small bell that hangs out of reach. An arrow makes it sing, and it glows from then on.</summary>
public partial class Chime : StaticBody3D, IHittable, INamed
{
    public IMechanism Target;
    public float Pitch = 1f, Rope = 1.5f, Size = 1f;
    public string Voice = "bell_small";
    public bool Rung { get; private set; }
    /// <summary>It passes every stroke on, not only the first.</summary>
    public bool Repeats;
    /// <summary>Every stroke, also those nobody has to answer.</summary>
    public event System.Action Struck;
    public string Label => "Chime";
    private Node3D _pivot;
    private ShaderMaterial _glow;
    private float _swing, _time;

    public override void _Ready()
    {
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("noclimb");
        AddToGroup("hittable");
        _pivot = new Node3D { Position = Vector3.Up * Rope };
        AddChild(_pivot);
        for (float y = .4f; y < Rope; y += .5f) VaultKit.Make("Chain", _pivot, Vector3.Down * (Rope - y - .1f));
        var bell = VaultKit.Make("Bell", _pivot, Vector3.Down * (Rope - .4f));
        bell.Scale = Vector3.One * .85f * Size;
        _glow = Hours.Paint(bell, Hour.Dawn, .35f);
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = .55f * Size } });
    }

    public bool TakeHit(in HitInfo hit)
    {
        (_swing, _time) = (1f, 0f);
        Sfx.Play(Voice, GlobalPosition, 2f, Pitch);
        Struck?.Invoke();
        if (Rung && !Repeats) return true;
        Rung = true;
        Target?.Set(true);
        return true;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        _swing = Mathf.MoveToward(_swing, 0f, dt * .4f);
        // A little wind always moves them.
        _pivot.Rotation = new Vector3(.4f * _swing * Mathf.Sin(_time * 6f) + .03f * Mathf.Sin(_time * 1.3f + Pitch * 9f), 0, .03f * Mathf.Sin(_time * .9f + Pitch * 5f));
        _glow?.SetShaderParameter("glow", (Rung ? 1.3f : .35f) + 1.2f * _swing);
    }
}
