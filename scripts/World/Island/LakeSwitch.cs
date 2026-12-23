using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;

namespace HeroQuest.World.Island;

/// <summary>A bronze disc on a pillar in the lake. Only what flies gets there. It spins, shows its other face, and stays that way.</summary>
public partial class LakeSwitch : StaticBody3D, IHittable, INamed
{
    public const float Radius = 1.15f;
    public IMechanism Target;
    public Mesh Face;
    public bool Struck { get; private set; }
    public string Label => "Gate Switch";
    private Node3D _disc;
    private ShaderMaterial _eye;
    private float _spin, _glow;

    public override void _Ready()
    {
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("noclimb");
        AddToGroup("hittable");
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = Radius } });
        AddChild(_disc = new Node3D());
        _disc.AddChild(new MeshInstance3D { Mesh = Face });
        _eye = VaultKit.Pigment(TheSink.Signs[2], .4f);
        _disc.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .3f, Height = .6f, RadialSegments = 16, Rings = 8, Material = _eye }, Scale = new Vector3(1, 1, .7f) });
        Struck = GameState.Done.Contains(Sluice.Id);
        _glow = Struck ? 1f : 0f;
        if (Struck) _disc.Rotation = new Vector3(0, Mathf.Pi / 2f, 0);
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (!hit.Ranged) return false;
        Sfx.Play(Struck ? "bell_dumb" : "gong_great", GlobalPosition, 2f, 1.25f);
        VaultKit.Shatter(GetParent(), GlobalPosition, TheSink.Signs[2], 18, 5f, true);
        if (Struck) return true;
        Struck = true;
        // Two and a quarter turns, each slower than the one before.
        CreateTween().TweenProperty(_disc, "rotation:y", Mathf.Tau * 2.25f, 2.6f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        Target?.Set(true);
        return true;
    }

    public override void _Process(double delta)
    {
        _spin += (float)delta;
        _glow = Mathf.MoveToward(_glow, Struck ? 1f : 0f, (float)delta);
        _eye.SetShaderParameter("glow", .55f + .25f * Mathf.Sin(_spin * 1.9f) + 2f * _glow);
    }
}
