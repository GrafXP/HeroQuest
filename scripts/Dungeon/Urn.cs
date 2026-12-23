using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;

namespace HeroQuest.Dungeon;

/// <summary>
/// One hit breaks it. It gives up a heart or arrows when the hero needs some (always a heart, with Heart set). It can
/// be lifted as well: then a Cargo takes its place, and what is in it comes out where that breaks.
/// </summary>
public partial class Urn : StaticBody3D, IHittable, World.IUsable
{
    public string Prompt => "Lift";
    public Vector3 Spot => GlobalPosition;
    public float Range => 1.2f;
    public bool Minor => true;
    public bool CanUse(Player.PlayerController hero) => CollisionLayer != 0 && Mathf.Abs(GlobalPosition.Y - hero.GlobalPosition.Y) < 1f && Weights.Cargo.Before(hero, GlobalPosition);

    public void Use(Player.PlayerController hero)
    {
        CollisionLayer = 0;
        var jar = new Weights.Cargo { Kind = Weights.Load.Jar, Returns = false, Treat = Heart, Chance = Chance, Position = Position };
        GetParent().AddChild(jar);
        jar.GlobalPosition = GlobalPosition;
        QueueFree();
        hero.Lift(jar);
    }

    [Export] public bool Heart;
    [Export] public float Chance = .4f;

    public override void _Ready()
    {
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("hittable");
        AddToGroup(World.IUsable.Group);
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
        Spill(GetParent(), GlobalPosition, Heart, Chance);
        QueueFree();
        return true;
    }

    /// <summary>What was in it.</summary>
    public static void Spill(Node parent, Vector3 at, bool heart = false, float chance = .4f)
    {
        var player = DungeonDirector.Hero(parent);
        if (heart || player != null && player.Hearts < player.MaxHearts && GD.Randf() < chance)
            Pickup.Drop(parent, at);
        else if (player is { Arrows: < 15 } && GD.Randf() < .5f)
            Pickup.Drop(parent, at, Pickup.Treasure.Arrows);
        else if (GD.Randf() < .34f)
            World.Forage.Lay(parent, new[] { "apple", "berries", "bread", "ringcap" }[GD.Randi() % 4], at);
    }
}
