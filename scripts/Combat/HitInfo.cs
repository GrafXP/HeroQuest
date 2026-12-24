using Godot;
using HeroQuest.Player;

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
    /// <summary>A wind orb thrown back at its owner.</summary>
    public bool Reflected;
    /// <summary>An arrow or a thrown weapon. Point is where it struck.</summary>
    public bool Ranged;
    public Vector3 Point;
    /// <summary>A shot into a weak spot. The damage already includes the bonus.</summary>
    public bool Critical;
    /// <summary>The hero's weapon behind the blow. Null for orbs, claws and hazards.</summary>
    public WeaponId? Weapon;
    /// <summary>A thrown weapon on its way back to the hand: it passes through walls and shields.</summary>
    public bool Returning;
    /// <summary>A plunge or the slam at the end of one.</summary>
    public bool Falling;

    /// <summary>A weapon on its way home that comes from beyond the target, seen from the thrower. Nobody guards that side.</summary>
    public readonly bool Through(Node3D target)
    {
        if (!Returning || Source == null) return false;
        Vector3 at = target.GlobalPosition, from = Point - at, home = Source.GlobalPosition - at;
        return from.X * home.X + from.Z * home.Z < 0f;
    }
}

/// <summary>Enemies a battle room can set on the hero straight away.</summary>
public interface IProvokable
{
    /// <summary>Is after the hero right now. Calls for battle music.</summary>
    bool Hostile { get; }
    void Provoke();
}

/// <summary>Has a health bar at the foot of the screen and music of its own.</summary>
public interface IGiant : IHasHealth, IProvokable
{
    /// <summary>Still in its opening act. The music starts when that ends.</summary>
    bool Waking { get; }
    /// <summary>0 at the start of the fight. Higher stages add layers to the music.</summary>
    int Stage { get; }
    /// <summary>Which music plays, see Music.</summary>
    string Theme { get; }
}

/// <summary>Something that a thrown spear flies on through, and that knows what stands behind it.</summary>
public interface ISkewered
{
    /// <summary>Where a spear from this hand should be thrown if the crosshair is at this point.</summary>
    Vector3 Through(Vector3 from, Vector3 at);
}

/// <summary>Implemented by anything the hero's sword (or a hazard) can hit.</summary>
public interface IHittable
{
    /// <returns>true if the hit landed (false when the target is invulnerable or already down).</returns>
    bool TakeHit(in HitInfo hit);
}

/// <summary>Has a name to show in the aiming marker. Other targets show their type.</summary>
public interface INamed
{
    string Label { get; }
}

/// <summary>Anything the hero can lock on to. Nodes also join the "lockable" group.</summary>
public interface ILockable
{
    /// <summary>World point the camera and reticle aim at (roughly chest height).</summary>
    Vector3 LockPoint { get; }
    bool CanLock { get; }
}

/// <summary>Shown as a health bar by the HUD while damaged or locked on.</summary>
public interface IHasHealth
{
    int Health { get; }
    int MaxHealth { get; }
    /// <summary>World point just above the head where the bar is drawn.</summary>
    Vector3 HealthBarPoint { get; }
}

public static class Hittables
{
    /// <summary>The hittable thing a collider belongs to, or null.</summary>
    public static IHittable Find(GodotObject collider)
    {
        for (var n = collider as Node; n != null; n = n.GetParent())
            if (n is IHittable h)
                return h;
        return null;
    }

    /// <summary>Shots above the chest of a living target count as critical.</summary>
    public static bool IsWeakSpot(IHittable target, Vector3 point) =>
        target is ILockable { CanLock: true } body && point.Y > body.LockPoint.Y + .16f;
}

public static class Layers
{
    public const uint World = 1 << 0;
    public const uint Player = 1 << 1;
    public const uint Hittable = 1 << 2;
    public const uint Hazard = 1 << 3;
    public const uint Enemy = 1 << 4;
    /// <summary>Bars: the hero cannot pass, but arrows, blades, orbs and the camera can.</summary>
    public const uint Grille = 1 << 5;
}
