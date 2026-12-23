using System.Collections.Generic;
using Godot;

namespace HeroQuest.World;

/// <summary>Something that burns and is seen from afar. The monsters of the night keep out of its light.</summary>
public interface IFire
{
    bool Burning { get; }
    Vector3 Hearth { get; }
    /// <summary>Metres around it that are safe ground.</summary>
    float Reach { get; }
}

/// <summary>Catches fire when a torch is held against it. Nodes also join the group "burns".</summary>
public interface IBurns
{
    static readonly StringName Group = "burns";
    bool CanBurn { get; }
    /// <summary>Where the torch has to touch it, and within how many metres.</summary>
    Vector3 Tinder { get; }
    float Touch { get; }
    void Ignite();
}

/// <summary>All fires of the open scene.</summary>
public static class Fires
{
    private static readonly List<IFire> All = new();
    public static void Add(IFire fire) { if (!All.Contains(fire)) All.Add(fire); }
    public static void Remove(IFire fire) => All.Remove(fire);

    /// <summary>The burning fire whose light reaches this place, or null. margin widens the circle.</summary>
    public static IFire Over(Vector3 at, float margin = 0f)
    {
        foreach (var fire in All)
        {
            if (!fire.Burning) continue;
            var d = at - fire.Hearth;
            if (Mathf.Abs(d.Y) < 7f && new Vector2(d.X, d.Z).Length() < fire.Reach + margin) return fire;
        }
        return null;
    }
}
