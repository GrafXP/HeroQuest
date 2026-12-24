using Godot;
using HeroQuest.Audio;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>The bottom of a pit: returns the hero to the last checkpoint, usually at the price of a heart.</summary>
public partial class Abyss : Node3D
{
    [Export] public Vector3 Size = new(20, 2, 20);
    [Export] public int Price = 1;

    public override void _Ready() =>
        VaultKit.Trigger(this, new BoxShape3D { Size = Size }, Vector3.Zero).BodyEntered += body =>
        {
            if (body is not PlayerController player || player.Current == PlayerController.State.Dead) return;
            DungeonDirector.Hud(this)?.Blink();
            Sfx.Ui("fall");
            // Moving a body out of an area from its own signal is only safe after the physics step.
            Callable.From(() => player.FallBack(Price)).CallDeferred();
        };
}
