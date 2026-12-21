using System.Collections.Generic;

namespace HeroQuest.Core;

/// <summary>What the hero carries from one scene to the next. Lives as long as the game runs; there are no save files yet.</summary>
public static class GameState
{
    public static int BonusHearts;
    public static float BonusStamina;
    /// <summary>Name of the ArrivalPoint to start from in the next scene, or null for its normal spawn.</summary>
    public static string Arrival;
    /// <summary>One-time events: treasures taken, bosses beaten.</summary>
    public static readonly HashSet<string> Done = new();
}
