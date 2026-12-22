using System.Collections.Generic;

namespace HeroQuest.Core;

/// <summary>What the hero carries from one scene to the next. Lives as long as the game runs; there are no save files yet.</summary>
public static class GameState
{
    public static int BonusHearts;
    public static float BonusStamina;
    /// <summary>Index of the weapon in hand (Arsenal.All) and arrows in the quiver.</summary>
    public static int Weapon;
    public static int Arrows = 30;
    /// <summary>Name of the ArrivalPoint to start from in the next scene, or null for its normal spawn.</summary>
    public static string Arrival;
    /// <summary>Time of day, 0 to 24. It stands still in dungeons.</summary>
    public static float Hour = 9f;
    /// <summary>Dungeons of the story that are finished. Every one of them makes the nights worse.</summary>
    public static int Dungeons
    {
        get
        {
            int n = 0;
            foreach (string done in Done) if (done.StartsWith("dungeon_")) n++;
            return n;
        }
    }
    /// <summary>One-time events: treasures taken, bosses beaten.</summary>
    public static readonly HashSet<string> Done = new();
}
