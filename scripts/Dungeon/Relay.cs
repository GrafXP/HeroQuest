using System.Linq;
using Godot;

namespace HeroQuest.Dungeon;

/// <summary>Passes a signal on to every machine of a group.</summary>
public partial class Relay : Node3D, IMechanism
{
    [Export] public string Group = "";

    public void Set(bool on)
    {
        foreach (var machine in GetTree().GetNodesInGroup(Group).OfType<IMechanism>()) machine.Set(on);
    }
}
