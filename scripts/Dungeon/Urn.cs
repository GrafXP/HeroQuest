using Godot;
using HeroQuest.Combat;

namespace HeroQuest.Dungeon;

/// <summary>One hit breaks it. It gives up a heart when the hero needs one (or always, with Heart set).</summary>
public partial class Urn : StaticBody3D, IHittable
{
    [Export] public bool Heart;
    [Export] public float Chance = .4f;

    public override void _Ready()
    {
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("hittable");
        VaultKit.Make("Urn", this).Scale = Vector3.One * 1.15f;
        VaultKit.Cylinder(this, .36f, .85f);
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (CollisionLayer == 0) return false;
        CollisionLayer = 0;
        RemoveFromGroup("hittable");
        VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * .4f, new Color("b86a42"));
        var player = VaultDirector.Hero(this);
        if (Heart || player != null && player.Hearts < player.MaxHearts && GD.Randf() < Chance)
            Pickup.Drop(GetParent(), GlobalPosition);
        QueueFree();
        return true;
    }
}
