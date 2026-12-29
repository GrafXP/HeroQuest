using System.Collections.Generic;
using Godot;

namespace HeroQuest.Core;

/// <summary>
/// Where the hero stands: the scene, the spot and the view, the last ground that does not move, and the place to return
/// to after a fall.
/// </summary>
public readonly record struct Whereabouts(string Scene, Vector3 At, float Yaw, Vector3 Firm, Vector3 Back, float BackYaw);

/// <summary>What the hero carries from one scene to the next. Journal keeps it on the disk during a journey.</summary>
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
    /// <summary>One-time events: treasures taken, bosses beaten. Finish adds to them.</summary>
    public static readonly HashSet<string> Done = new();
    /// <summary>Kinds of animals the hero has seen from close by.</summary>
    public static readonly HashSet<string> Met = new();
    /// <summary>Enemies of the open land that have fallen.</summary>
    public static int Beaten;
    /// <summary>Things that grow again: when they were taken, in days since the beginning.</summary>
    public static readonly Dictionary<string, float> Taken = new();
    /// <summary>How a machine was left in the middle of a puzzle: its name, and whatever it needs to go on from there.</summary>
    public static readonly Dictionary<string, string> Left = new();
    /// <summary>Where the hero last rested on the island. A journey without Here goes on from there.</summary>
    public static (Vector3 At, float Yaw)? Resume;
    /// <summary>Where the hero stands right now. The journey goes on at this place.</summary>
    public static Whereabouts? Here;
    /// <summary>The region or the dungeon in which that is.</summary>
    public static string Place = "";
    /// <summary>The next scene goes on where the journey stopped.</summary>
    public static bool Return;
    /// <summary>A journey from the beginning is on its way. Only journeys are saved.</summary>
    public static bool Journey;
    /// <summary>Whole days since the beginning.</summary>
    public static int Day;
    /// <summary>Days and hours as one number.</summary>
    public static float Now => Day + Hour / 24f;

    /// <summary>A day and an hour in words, down to ten minutes.</summary>
    public static string Date(int day, float hour) => Lang.T("Day {0},  {1}:{2:00}", day + 1, (int)hour, (int)(hour % 1f * 6f) * 10);

    /// <summary>When and where, for the menus.</summary>
    public static string Line(int day, float hour, string place) => $"{Date(day, hour)}.   {Lang.T(place)}";

    /// <summary>
    /// A one-time event has happened. What it gives has to be handed over in the same call: the journey is saved at the
    /// end of the frame, and whoever stops playing between the two would never get it.
    /// </summary>
    public static void Finish(string id)
    {
        Done.Add(id);
        Journal.Soon();
    }

    /// <summary>A new beginning. full: with every weapon and tool in the satchel.</summary>
    public static void Begin(bool full)
    {
        (BonusHearts, BonusStamina, Weapon, Arrows, Arrival, Hour, Day) = (0, 0f, 0, full ? 30 : 0, null, 9f, 0);
        (Resume, Here, Place, Return, Journey, Beaten) = (null, null, "", false, !full, 0);
        Done.Clear();
        Taken.Clear();
        Left.Clear();
        Met.Clear();
        Chronicle.Clear();
        if (full) Satchel.Fill();
        else Satchel.Empty();
    }
}
