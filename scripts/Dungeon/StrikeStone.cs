using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;

namespace HeroQuest.Dungeon;

/// <summary>A red switch stone that reacts to the sword.</summary>
public partial class StrikeStone : StaticBody3D, IHittable
{
    public event System.Action Struck;
    private MeshInstance3D _mesh;

    public override void _Ready()
    {
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("hittable");
        _mesh = VaultKit.Make("ResetStone", this);
        VaultKit.Cylinder(this, .32f, 1.25f);
    }

    public bool TakeHit(in HitInfo hit)
    {
        var tween = CreateTween();
        tween.TweenProperty(_mesh, "scale", new Vector3(1.15f, .8f, 1.15f), .06f);
        tween.TweenProperty(_mesh, "scale", Vector3.One, .35f).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
        Sfx.Play("switch_strike", GlobalPosition + Vector3.Up);
        Struck?.Invoke();
        return true;
    }
}
