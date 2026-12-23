using Godot;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>Where the hero appears when a Portal names this node. Its -Z is the view direction.</summary>
public partial class ArrivalPoint : Marker3D
{
    public override void _Ready()
    {
        if (GameState.Arrival != Name) return;
        GameState.Arrival = null;
        Callable.From(() =>
        {
            if (GetTree().GetFirstNodeInGroup(Core.Groups.Player) is not PlayerController player) return;
            player.SetCheckpoint(GlobalPosition, GlobalRotation.Y);
            player.Teleport(GlobalPosition, GlobalRotation.Y);
        }).CallDeferred();
    }
}
