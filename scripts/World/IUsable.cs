using Godot;
using HeroQuest.Player;

namespace HeroQuest.World;

/// <summary>Something the hero can use with a key while standing next to it. Nodes also join the group "usable".</summary>
public interface IUsable
{
    static readonly StringName Group = "usable";
    /// <summary>What the key does here, one or two words.</summary>
    string Prompt { get; }
    Vector3 Spot { get; }
    float Range { get; }
    bool CanUse(PlayerController hero);
    void Use(PlayerController hero);
    /// <summary>Can be reached by a swimmer too.</summary>
    bool Afloat => false;
    /// <summary>Gives way to everything else in reach. A jar must not come before the key that lies beside it.</summary>
    bool Minor => false;
    /// <summary>Gives way even to those: only something to read.</summary>
    bool Last => false;
    /// <summary>Comes before everything else in reach.</summary>
    bool Urgent => false;
    /// <summary>Hands have to get there: not through a wall, a floor or a grille. What is only looked at may lie behind one.</summary>
    bool NeedsHands => true;
}
