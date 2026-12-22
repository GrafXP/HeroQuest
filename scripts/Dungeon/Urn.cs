using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;

namespace HeroQuest.Dungeon;

/// <summary>One hit breaks it. It gives up a heart or arrows when the hero needs some (always a heart, with Heart set).</summary>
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
        Sfx.Play("urn_break", GlobalPosition + Vector3.Up * .4f);
        VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * .4f, new Color("b86a42"));
        var player = DungeonDirector.Hero(this);
        if (Heart || player != null && player.Hearts < player.MaxHearts && GD.Randf() < Chance)
            Pickup.Drop(GetParent(), GlobalPosition);
        else if (player is { Arrows: < 15 } && GD.Randf() < .5f)
            Pickup.Drop(GetParent(), GlobalPosition, Pickup.Treasure.Arrows);
        else if (GD.Randf() < .34f)
            World.Forage.Lay(GetParent(), new[] { "apple", "berries", "bread", "ringcap" }[GD.Randi() % 4], GlobalPosition);
        QueueFree();
        return true;
    }
}
