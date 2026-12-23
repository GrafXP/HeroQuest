using Godot;

namespace HeroQuest.Core;

/// <summary>
/// Groups that somebody asks for in every picture. As a string, the name would become a new object of the engine each
/// time, and thousands of those a second make the garbage collector stop the game for a moment.
/// </summary>
public static class Groups
{
    public static readonly StringName Player = "player";
    public static readonly StringName Lockable = "lockable";
    public static readonly StringName Hittable = "hittable";
    public static readonly StringName Enemies = "enemies";
    public static readonly StringName Boss = "boss";
}
