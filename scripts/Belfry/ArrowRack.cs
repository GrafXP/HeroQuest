using Godot;
using HeroQuest.Audio;

namespace HeroQuest.Dungeon;

/// <summary>A barrel of arrows that is never quite empty, so a room that needs the bow cannot run dry.</summary>
public partial class ArrowRack : StaticBody3D
{
    [Export] public int Fills = 20;
    private float _wait;

    public override void _Ready()
    {
        CollisionLayer = Combat.Layers.World;
        CollisionMask = 0;
        AddToGroup("noclimb");
        AddToGroup("arrow_racks");
        VaultKit.Make("ArrowRack", this);
        VaultKit.Cylinder(this, .42f, .95f);
    }

    public override void _PhysicsProcess(double delta)
    {
        _wait -= (float)delta;
        if (_wait > 0f || DungeonDirector.Hero(this) is not { Hearts: > 0 } hero || hero.Arrows >= Fills || hero.GlobalPosition.DistanceTo(GlobalPosition) > 1.7f) return;
        _wait = 2f;
        hero.TakeArrows(Fills - hero.Arrows);
        Sfx.Ui("arrows");
    }
}
