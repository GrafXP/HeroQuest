using System.Collections.Generic;
using Godot;

namespace HeroQuest.World;

/// <summary>Water at one place: height of its surface, how deep it is there, and where it carries things, in m/s.</summary>
public readonly record struct Wet(float Level, float Depth, Vector3 Flow)
{
    /// <summary>Not water but moss with water under it: nobody swims in it, it holds or it lets go. See Bog.</summary>
    public bool Mire { get; init; }
}

/// <summary>A sea, a lake, a river or a pond.</summary>
public interface IWaterBody
{
    /// <summary>Whether there is water above or below this point.</summary>
    bool At(Vector3 at, out Wet wet);
}

/// <summary>All the water of the open scene.</summary>
public static class Water
{
    /// <summary>The level where there is none.</summary>
    public const float None = -999f;
    private static readonly List<IWaterBody> Bodies = new();

    public static void Add(IWaterBody body) => Bodies.Add(body);
    public static void Remove(IWaterBody body) => Bodies.Remove(body);

    public static bool At(Vector3 at, out Wet wet)
    {
        foreach (var body in Bodies)
            if (body.At(at, out wet)) return true;
        wet = new Wet(None, 0f, Vector3.Zero);
        return false;
    }

    public static float LevelAt(Vector3 at) => At(at, out var wet) ? wet.Level : None;

    /// <summary>
    /// The monsters do not swim. Takes the steps out of a velocity that lead into water deeper than their knees.
    /// Whoever is in too deep already may still walk out.
    /// </summary>
    public static Vector3 Ashore(CollisionObject3D who, Vector3 velocity, float deepest = .65f)
    {
        float speed = velocity.Length();
        if (Bodies.Count == 0 || speed < .05f) return velocity;
        var feet = who.GlobalPosition;
        var next = feet + velocity / speed * .8f;
        if (!At(next, out var ahead) || ahead.Depth < deepest) return velocity;
        if (feet.Y > ahead.Level + .1f)
        {
            // On a bridge, a pier or a bank: as long as there is ground ahead.
            using var ray = PhysicsRayQueryParameters3D.Create(next + Vector3.Up * .6f, next with { Y = ahead.Level - deepest }, Combat.Layers.World);
            ray.Exclude = new() { who.GetRid() };
            return who.GetWorld3D().DirectSpaceState.IntersectRay(ray).Count > 0 ? velocity : Vector3.Zero;
        }
        return At(feet, out var here) && here.Depth >= ahead.Depth ? velocity : Vector3.Zero;
    }
}
