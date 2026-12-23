using Godot;
using AttackDef = HeroQuest.Player.PlayerController.AttackDef;

namespace HeroQuest.Player;

public enum WeaponId { Sword, Greatsword, Spear, Axe, Bow }

/// <summary>How a weapon travels when it is thrown. Hold and Release are clip seconds.</summary>
public record ThrowDef(string Clip, float Hold, float Release, float Speed, float Gravity, int Damage, float SpinPerSecond, bool Pierces);

public record WeaponDef(WeaponId Id, string Title, AttackDef[] Combo, AttackDef Spin, AttackDef Plunge, AttackDef Slam, bool Shield,
    string SheatheClip, string DrawClip, ThrowDef Throw, float BladeFrom, float BladeTo)
{
    /// <summary>The title in the language of the player. It is the same as in Items.</summary>
    public string Name => Core.Lang.T(Title);
}

/// <summary>
/// Every weapon the hero carries. Timings are clip seconds and match the arsenal section of
/// art/blender/build_hero.py; blade distances match art/blender/arsenal.py.
/// </summary>
public static class Arsenal
{
    private const float F = 1f / 30f;

    /// <summary>Hand-over frames of all Sheathe and Draw clips.</summary>
    public const float SheatheAt = 16 * F, SheatheLength = 26 * F, DrawAt = 6 * F, DrawLength = 18 * F;
    public const float CatchLength = 16 * F, BowRaised = 10 * F, BowFull = 26 * F, BowShootLength = 16 * F;

    private static readonly AttackDef Slam = PlayerController.GroundSlam;

    public static readonly WeaponDef[] All =
    {
        new(WeaponId.Sword, "Sword & Shield", PlayerController.Combo, PlayerController.SpinAttack, PlayerController.JumpAttack, Slam, true,
            "Sheathe", "Draw", new("ThrowSpin", 9 * F, 13 * F, 24f, 7f, 3, -1500f, false), .16f, .832f),

        new(WeaponId.Greatsword, "Greatsword", new AttackDef[]
            {
                new("Great1", 13 * F, 18 * F, .32f, 22 * F, .98f, 9 * F, 18 * F, .6f, 3, 1.15f, 1.75f, 1f, 200f, 7f),
                new("Great2", 12 * F, 17 * F, .32f, 20 * F, .95f, 5 * F, 15 * F, .6f, 3, 1.15f, 1.75f, 1f, 200f, 7f),
                new("Great3", 21 * F, 24 * F, 0f, 0f, 1.38f, 10 * F, 23 * F, .8f, 5, 1.7f, 1.35f, .7f, 140f, 10f, Quake: 23 * F),
            },
            PlayerController.SpinAttack with { Damage = 4, Radius = 2.9f, Knockback = 10f },
            PlayerController.JumpAttack with { Clip = "GreatPlunge", Damage = 3, Reach = 1.2f, Radius = 1.6f },
            Slam with { Clip = "GreatPlunge", Damage = 4, Radius = 2.4f, Reach = 1.3f, Knockback = 10f }, false,
            "SheatheGreat", "DrawGreat", new("ThrowGreat", 12 * F, 17 * F, 17f, 10f, 5, 0f, false), .3f, 1.36f),

        new(WeaponId.Spear, "Spear", new AttackDef[]
            {
                new("Spear1", 6 * F, 9 * F, .17f, 11 * F, .5f, 3 * F, 8 * F, .5f, 1, 0f, .42f, 1f, 50f, 2.5f, Length: 2.35f),
                new("Spear2", 9 * F, 14 * F, .3f, 17 * F, .7f, 6 * F, 13 * F, .2f, 2, .5f, 2.05f, .55f, 200f, 4f),
                new("Spear3", 24 * F, 28 * F, 0f, 0f, 1.12f, 19 * F, 26 * F, 1.15f, 4, 0f, .5f, .95f, 50f, 9f, Length: 2.6f),
            },
            PlayerController.SpinAttack with { Radius = 2.8f },
            PlayerController.JumpAttack with { Clip = "SpearPlunge", Damage = 3, Reach = .9f, Radius = .9f },
            Slam with { Clip = "SpearPlunge", Damage = 4, Radius = 1.3f, Reach = .9f }, false,
            "SheatheSpear", "DrawSpear", new("ThrowSpear", 10 * F, 14 * F, 34f, 7f, 4, 0f, true), .95f, 1.34f),

        new(WeaponId.Axe, "Axe & Shield", new AttackDef[]
            {
                new("Axe1", 10 * F, 14 * F, .24f, 17 * F, .72f, 4 * F, 12 * F, .5f, 2, 1f, 1.2f, 1f, 130f, 5f),
                new("Axe2", 10 * F, 14 * F, .24f, 17 * F, .72f, 4 * F, 13 * F, .5f, 2, 1f, 1.3f, 1f, 190f, 6f),
                new("Axe3", 20 * F, 23 * F, 0f, 0f, 1.12f, 7 * F, 21 * F, .9f, 4, 1.05f, 1.3f, .7f, 140f, 9f, Quake: 22 * F),
            },
            PlayerController.SpinAttack with { Damage = 3 },
            PlayerController.JumpAttack with { Clip = "AxePlunge", Damage = 3 },
            Slam with { Clip = "AxePlunge", Damage = 3, Radius = 1.8f }, true,
            "Sheathe", "Draw", new("ThrowSpin", 9 * F, 13 * F, 22f, 8f, 4, -1300f, false), .36f, .64f),

        new(WeaponId.Bow, "Bow", System.Array.Empty<AttackDef>(), null, null, null, false, "SheatheBow", "DrawBow", null, 0f, 0f),
    };

    /// <summary>The attack a clip belongs to, for the animation viewer.</summary>
    public static AttackDef FindAttack(string clip)
    {
        if (clip is "RunAttack" or "CrouchAttack") return PlayerController.Combo[0];
        foreach (var weapon in All)
        {
            foreach (var attack in weapon.Combo)
                if (attack.Clip == clip) return attack;
            if (weapon.Spin?.Clip == clip) return weapon.Spin;
            if (weapon.Plunge?.Clip == clip) return weapon.Plunge;
        }
        return null;
    }

    /// <summary>The weapon a clip was authored for, for the animation viewer.</summary>
    public static WeaponId WeaponFor(string clip) =>
        clip.Contains("Great") ? WeaponId.Greatsword : clip.Contains("Spear") ? WeaponId.Spear : clip.Contains("Bow") ? WeaponId.Bow
        : clip.StartsWith("Axe") || clip is "ThrowSpin" or "Catch" ? WeaponId.Axe : WeaponId.Sword;
}
