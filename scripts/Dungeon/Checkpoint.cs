using Godot;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>Walking through this box makes its origin the place to return to. The node's -Z is the view direction.</summary>
public partial class Checkpoint : Node3D
{
    [Export] public Vector3 Size = new(4, 4, 4);

    public override void _Ready() =>
        VaultKit.Trigger(this, new BoxShape3D { Size = Size }, Vector3.Up * Size.Y / 2f).BodyEntered += body =>
        {
            if (body is PlayerController player && player.Hearts > 0)
                player.SetCheckpoint(GlobalPosition, GlobalRotation.Y);
        };
}
