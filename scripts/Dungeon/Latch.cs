using Godot;
using HeroQuest.Audio;

namespace HeroQuest.Dungeon;

/// <summary>Passes the signal on once it has come in Needs times: several ropes, statues or bells for one gate.</summary>
public partial class Latch : Node3D, IMechanism
{
    [Export] public int Needs = 2;
    [Export] public NodePath Target;

    public int Count { get; private set; }
    public bool Done { get; private set; }

    public void Set(bool on)
    {
        if (Done) return;
        Count += on ? 1 : -1;
        if (Count < Needs) return;
        Done = true;
        Music.Sting("solved");
        (GetNodeOrNull(Target) as IMechanism)?.Set(true);
    }
}
