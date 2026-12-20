using Godot;

namespace HeroQuest.Combat;

/// <summary>Everything a target needs to react to a hit.</summary>
public struct HitInfo
{
    public Node3D Source;
    /// <summary>World position of the attacker (used for knockback and block checks).</summary>
    public Vector3 Origin;
    /// <summary>Flat direction from attacker to target.</summary>
    public Vector3 Direction;
    public int Damage;
    public float Knockback;
    public bool Heavy;
}

/// <summary>Implemented by anything the hero's sword (or a hazard) can hit.</summary>
public interface IHittable
{
    /// <returns>true if the hit landed (false when the target is invulnerable or already down).</returns>
    bool TakeHit(in HitInfo hit);
}

public static class Layers
{
    public const uint World = 1 << 0;
    public const uint Player = 1 << 1;
    public const uint Hittable = 1 << 2;
    public const uint Hazard = 1 << 3;
}
