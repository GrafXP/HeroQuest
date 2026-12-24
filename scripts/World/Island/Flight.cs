using Godot;
using HeroQuest.Combat;
using HeroQuest.Player;

namespace HeroQuest.World.Island;

/// <summary>
/// Counts how many targets one and the same throw of the spear goes through. A second throw starts from the
/// beginning, and so does the way back into the hand.
/// </summary>
public sealed class Flight
{
    /// <summary>How many the last throw has gone through.</summary>
    public int Struck { get; private set; }
    /// <summary>Seconds the first target waits for the others.</summary>
    public float Patience = 1.2f;
    private ulong _throw;
    private int _mask;
    private float _wait;

    /// <summary>Returns whether this blow counts.</summary>
    public bool Hit(Node of, int index, in HitInfo hit)
    {
        if (hit.Weapon != WeaponId.Spear || !hit.Ranged || hit.Returning) return false;
        ulong flight = 0;
        foreach (var node in of.GetTree().GetNodesInGroup("thrown")) flight = node.GetInstanceId();
        if (flight != _throw || _wait <= 0f) (_throw, _mask) = (flight, 0);
        _mask |= 1 << index;
        Struck = System.Numerics.BitOperations.PopCount((uint)_mask);
        _wait = Patience;
        return true;
    }

    /// <summary>True once, when a throw has not reached all of them and the time is over.</summary>
    public bool Fades(float dt)
    {
        if (_wait <= 0f || (_wait -= dt) > 0f) return false;
        _mask = 0;
        return true;
    }
}
