using System;
using System.Collections.Generic;

namespace HeroQuest.Wild;

/// <summary>What an animal does when somebody comes: run, stand its ground, or attack.</summary>
public enum Temper { Timid, Stubborn, Fierce }
/// <summary>How it moves about: Beast.cs, Bird.cs or Fish.cs.</summary>
public enum Realm { Land, Air, Water }
[Flags] public enum Hours { Day = 1, Night = 2, Always = 3 }
/// <summary>What only some of them do.</summary>
[Flags]
public enum Ways
{
    None = 0,
    /// <summary>Flees in sharp turns.</summary>
    Zigzag = 1,
    /// <summary>Leaps from ledge to ledge.</summary>
    Cliffs = 2,
    /// <summary>Attacks one after the other and keeps out of the light of fires.</summary>
    Pack = 4,
    /// <summary>Runs straight at the hero and cannot turn: rocks and trees stop it.</summary>
    Charge = 8,
    /// <summary>Stands up and roars before it attacks.</summary>
    Rears = 16,
    /// <summary>Rolls up instead of running.</summary>
    Ball = 32,
    /// <summary>Lives at the water and escapes into it.</summary>
    Shore = 64,
    /// <summary>Walks sideways.</summary>
    Sideways = 128,
    /// <summary>Circles in the air for a long time.</summary>
    Soars = 256,
    /// <summary>Settles on the water.</summary>
    Floats = 512,
    /// <summary>Stands in shallow water.</summary>
    Wades = 1024,
    /// <summary>Sits on posts, stumps and branches.</summary>
    Perches = 2048,
    /// <summary>Jumps out of the water.</summary>
    Leaps = 4096,
    /// <summary>Likes swimmers.</summary>
    Friend = 8192,
}

/// <summary>
/// One kind of animal in numbers. Distances in metres, times in seconds. Models and clips come from
/// art/blender/build_wildlife.py; Strike and Swing follow the frames of its Attack clip.
/// </summary>
public sealed record Species(string Id, string Title, Realm Realm, Temper Temper, int Health)
{
    public string Name => Core.Lang.T(Title);
    public Ways Ways { get; init; }
    public Hours Hours { get; init; } = Hours.Always;
    /// <summary>Capsule of the body. Small ones do not stand in the hero's way.</summary>
    public float Radius { get; init; } = .3f;
    public float Height { get; init; } = .8f;
    public bool Solid { get; init; } = true;
    public float Walk { get; init; } = 1.2f;
    public float Run { get; init; } = 7f;
    /// <summary>
    /// Near: it takes no notice of the hero until he is this close, then it runs or attacks. PlayerController.Presence
    /// scales it. Sight: how far it gets away from what has scared it.
    /// </summary>
    public float Sight { get; init; } = 20f;
    public float Near { get; init; } = 10f;
    /// <summary>How far from its home it goes, and how far it follows.</summary>
    public float Range { get; init; } = 14f;
    public float Give { get; init; } = 30f;
    public int Damage { get; init; }
    public float Reach { get; init; } = 1.7f;
    public float Strike { get; init; } = .45f;
    public float Swing { get; init; } = 1f;
    public float Knock { get; init; } = 4.5f;
    /// <summary>What it leaves behind, and how many arrows its feathers are good for.</summary>
    public (string Id, int Count)[] Loot { get; init; } = Array.Empty<(string, int)>();
    public int Feathers { get; init; }
    /// <summary>Whom it hunts itself.</summary>
    public string[] Prey { get; init; } = Array.Empty<string>();
    public string Voice { get; init; } = "";
    public string Alarm { get; init; } = "";
    public string Pain { get; init; } = "";
    public string Step { get; init; } = "";
    /// <summary>From how far away it is there at all. It fades in between nine and six tenths of the way.</summary>
    public float Wake { get; init; } = 110f;
    public float Outline { get; init; } = .006f;
    /// <summary>Metres above the ground on the wing.</summary>
    public float Cruise { get; init; } = 9f;
    public bool Is(Ways way) => (Ways & way) != 0;
}

/// <summary>All animals of the island.</summary>
public static class Bestiary
{
    // [texts]
    public static readonly Species[] All =
    {
        // ---- on four legs
        new("deer", "Dapple Deer", Realm.Land, Temper.Timid, 4) { Radius = .34f, Height = 1.3f, Walk = 1.3f, Run = 10f, Sight = 27f, Near = 14f, Range = 20f, Voice = "deer_call", Alarm = "deer_call", Step = "hoof", Loot = new[] { ("game", 2), ("hide", 1) }, Wake = 165f },
        new("hare", "Long-eared Hare", Realm.Land, Temper.Timid, 1) { Ways = Ways.Zigzag, Radius = .14f, Height = .34f, Solid = false, Walk = .9f, Run = 8.6f, Sight = 17f, Near = 8.5f, Range = 9f, Alarm = "small_squeak", Pain = "small_squeak", Step = "paw", Loot = new[] { ("game", 1) }, Outline = .004f, Wake = 115f },
        new("fox", "Ember Fox", Realm.Land, Temper.Timid, 2) { Radius = .2f, Height = .55f, Solid = false, Walk = 1.3f, Run = 7.8f, Sight = 24f, Near = 11f, Range = 24f, Voice = "fox_bark", Alarm = "fox_bark", Pain = "fox_bark", Step = "paw", Loot = new[] { ("hide", 1) }, Prey = new[] { "hare", "finch", "duck" }, Outline = .005f, Wake = 120f },
        new("goat", "Ledge Goat", Realm.Land, Temper.Stubborn, 4) { Ways = Ways.Cliffs, Radius = .32f, Height = 1.1f, Walk = 1.1f, Run = 7f, Sight = 18f, Near = 3f, Range = 9f, Give = 9f, Damage = 1, Reach = 1.9f, Strike = .42f, Swing = .93f, Knock = 11f, Voice = "goat_bleat", Alarm = "goat_bleat", Pain = "goat_bleat", Step = "hoof", Loot = new[] { ("game", 2), ("hide", 1) }, Wake = 165f },
        new("wolf", "Moon Wolf", Realm.Land, Temper.Fierce, 5) { Ways = Ways.Pack, Hours = Hours.Night, Radius = .3f, Height = 1f, Walk = 1.4f, Run = 7.4f, Sight = 26f, Near = 22f, Range = 26f, Give = 42f, Damage = 1, Reach = 2.1f, Strike = .47f, Swing = 1f, Knock = 4f, Voice = "wolf_howl", Alarm = "wolf_growl", Pain = "wolf_hurt", Step = "paw", Loot = new[] { ("hide", 1) }, Prey = new[] { "deer", "hare", "goat" }, Wake = 160f },
        new("bear", "Root Bear", Realm.Land, Temper.Fierce, 18) { Ways = Ways.Rears, Radius = .6f, Height = 1.5f, Walk = 1.3f, Run = 6.6f, Sight = 22f, Near = 12f, Range = 20f, Give = 34f, Damage = 2, Reach = 2.6f, Strike = .56f, Swing = 1.27f, Knock = 8f, Voice = "bear_growl", Alarm = "bear_roar", Pain = "bear_growl", Step = "paw", Loot = new[] { ("game", 3), ("hide", 2) }, Wake = 170f, Outline = .008f },
        new("boar", "Moor Boar", Realm.Land, Temper.Fierce, 8) { Ways = Ways.Charge, Radius = .38f, Height = 1f, Walk = 1.2f, Run = 9.2f, Sight = 18f, Near = 11f, Range = 14f, Give = 30f, Damage = 2, Reach = 1.6f, Strike = .43f, Swing = .93f, Knock = 9f, Voice = "boar_grunt", Alarm = "boar_squeal", Pain = "boar_squeal", Step = "hoof", Loot = new[] { ("game", 2), ("hide", 1) }, Wake = 150f },
        new("otter", "River Otter", Realm.Land, Temper.Timid, 2) { Ways = Ways.Shore, Radius = .15f, Height = .34f, Solid = false, Walk = .9f, Run = 4.2f, Sight = 18f, Near = 9f, Range = 9f, Voice = "small_squeak", Alarm = "small_squeak", Pain = "small_squeak", Step = "paw", Loot = new[] { ("hide", 1) }, Outline = .004f, Wake = 100f },
        new("hedgehog", "Hedgehog", Realm.Land, Temper.Stubborn, 1) { Ways = Ways.Ball, Hours = Hours.Night, Radius = .1f, Height = .22f, Solid = false, Walk = .35f, Run = .9f, Sight = 6f, Near = 3.2f, Range = 7f, Voice = "snuffle", Alarm = "snuffle", Wake = 52f, Outline = .0025f },
        new("seal", "Bay Seal", Realm.Land, Temper.Timid, 4) { Ways = Ways.Shore, Radius = .34f, Height = .75f, Walk = .8f, Run = 3f, Sight = 22f, Near = 10f, Range = 7f, Voice = "seal_bark", Alarm = "seal_bark", Pain = "seal_bark", Loot = new[] { ("hide", 1) }, Wake = 150f },

        // ---- close to the ground
        new("adder", "Heath Adder", Realm.Land, Temper.Stubborn, 1) { Hours = Hours.Day, Radius = .16f, Height = .33f, Solid = false, Walk = .5f, Run = 1.6f, Sight = 5.5f, Near = 1.5f, Range = 6f, Give = 3f, Damage = 1, Reach = 1.45f, Strike = .22f, Swing = .67f, Knock = 2f, Alarm = "adder_hiss", Pain = "adder_hiss", Wake = 50f, Outline = .0025f },
        new("frog", "Bank Frog", Realm.Land, Temper.Timid, 1) { Ways = Ways.Shore, Radius = .08f, Height = .17f, Solid = false, Walk = .9f, Run = 2.2f, Sight = 6f, Near = 3.4f, Range = 5f, Voice = "frog_croak", Alarm = "frog_croak", Wake = 48f, Outline = .002f },
        new("crab", "Lantern Crab", Realm.Land, Temper.Stubborn, 2) { Ways = Ways.Sideways, Radius = .17f, Height = .35f, Solid = false, Walk = .7f, Run = 2.6f, Sight = 5.5f, Near = 1.3f, Range = 7f, Give = 3f, Damage = 1, Reach = 1.25f, Strike = .27f, Swing = .67f, Knock = 2f, Alarm = "crab_click", Voice = "crab_click", Pain = "crab_click", Loot = new[] { ("rawfish", 1) }, Wake = 62f, Outline = .003f },

        // ---- on the wing
        new("finch", "Gold Finch", Realm.Air, Temper.Timid, 1) { Hours = Hours.Day, Radius = .09f, Height = .19f, Solid = false, Walk = .7f, Run = 8.5f, Sight = 11f, Near = 7f, Range = 10f, Cruise = 5.5f, Feathers = 1, Voice = "bird", Alarm = "flock_up", Outline = .002f, Wake = 88f },
        new("duck", "Lake Duck", Realm.Air, Temper.Timid, 1) { Ways = Ways.Floats, Radius = .17f, Height = .36f, Solid = false, Walk = .5f, Run = 11f, Sight = 16f, Near = 9f, Range = 14f, Cruise = 9f, Feathers = 2, Loot = new[] { ("game", 1) }, Voice = "duck_quack", Alarm = "duck_quack", Outline = .003f, Wake = 115f },
        new("raven", "Watch Raven", Realm.Air, Temper.Timid, 1) { Ways = Ways.Soars | Ways.Perches, Hours = Hours.Day, Radius = .17f, Height = .36f, Solid = false, Walk = .6f, Run = 8.5f, Sight = 13f, Near = 7f, Range = 9f, Cruise = 13f, Feathers = 2, Voice = "raven_caw", Alarm = "raven_caw", Outline = .003f, Wake = 150f },
        new("gull", "Bay Gull", Realm.Air, Temper.Timid, 1) { Ways = Ways.Soars | Ways.Floats, Hours = Hours.Day, Radius = .17f, Height = .34f, Solid = false, Walk = .6f, Run = 9f, Sight = 13f, Near = 7f, Range = 14f, Cruise = 11f, Feathers = 2, Voice = "gull_cry", Alarm = "gull_cry", Outline = .003f, Wake = 155f },
        new("owl", "Lamp Owl", Realm.Air, Temper.Timid, 2) { Ways = Ways.Perches, Hours = Hours.Night, Radius = .18f, Height = .42f, Solid = false, Walk = .4f, Run = 8f, Sight = 16f, Near = 8f, Range = 26f, Cruise = 8f, Feathers = 3, Voice = "owl", Outline = .003f, Wake = 108f },
        new("heron", "Still Heron", Realm.Air, Temper.Timid, 2) { Ways = Ways.Wades, Radius = .2f, Height = 1.05f, Solid = false, Walk = .5f, Run = 9f, Sight = 24f, Near = 14f, Range = 16f, Cruise = 9f, Feathers = 3, Loot = new[] { ("game", 1) }, Voice = "heron_croak", Alarm = "heron_croak", Outline = .003f, Wake = 150f },
        new("eagle", "Crown Eagle", Realm.Air, Temper.Timid, 3) { Ways = Ways.Soars, Hours = Hours.Day, Radius = .3f, Height = .5f, Solid = false, Walk = .5f, Run = 12f, Sight = 22f, Near = 12f, Range = 34f, Cruise = 26f, Feathers = 5, Voice = "eagle_cry", Alarm = "eagle_cry", Outline = .004f, Wake = 240f },

        // ---- in the water
        new("trout", "Speckled Trout", Realm.Water, Temper.Timid, 1) { Ways = Ways.Leaps, Radius = .13f, Height = .3f, Solid = false, Walk = .5f, Run = 5.5f, Sight = 7f, Near = 3.4f, Range = 7f, Loot = new[] { ("rawfish", 1) }, Outline = .003f, Wake = 60f },
        new("bream", "Silver Bream", Realm.Water, Temper.Timid, 1) { Radius = .12f, Height = .3f, Solid = false, Walk = .75f, Run = 5f, Sight = 7f, Near = 3.4f, Range = 11f, Loot = new[] { ("rawfish", 1) }, Outline = .003f, Wake = 60f },
        new("pike", "Old Pike", Realm.Water, Temper.Fierce, 4) { Radius = .2f, Height = .5f, Solid = false, Walk = .7f, Run = 5.4f, Sight = 16f, Near = 13f, Range = 20f, Give = 24f, Damage = 1, Reach = 1.35f, Strike = .3f, Swing = .67f, Knock = 2f, Prey = new[] { "trout", "duck" }, Loot = new[] { ("rawfish", 2) }, Outline = .004f, Wake = 75f },
        new("dolphin", "Grey Dolphin", Realm.Water, Temper.Timid, 50) { Ways = Ways.Leaps | Ways.Friend, Radius = .34f, Height = .8f, Solid = false, Walk = 4.2f, Run = 8f, Sight = 60f, Near = 0f, Range = 26f, Voice = "dolphin_talk", Pain = "dolphin_talk", Outline = .006f, Wake = 190f },
    };
    // [/texts]

    private static readonly Dictionary<string, Species> ById = new();
    static Bestiary() { foreach (var kind in All) ById[kind.Id] = kind; }
    public static Species Of(string id) => ById[id];
}
