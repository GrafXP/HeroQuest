using System;
using System.Collections.Generic;
using System.Linq;
using HeroQuest.Core;

namespace HeroQuest.Foes;

/// <summary>What happens in the moment of a blow.</summary>
public enum Does { Nothing, Cut, Smash, Shot, Leap, Charge, Drum, Burst, Vanish, Shock }

/// <summary>How a kind moves when it is not in the middle of a verse.</summary>
public enum Way { Brawl, Swarm, Shoot, Drum, Guard, Root, Fly, Ghost, Pack, Titan }

/// <summary>What flies.</summary>
public enum Missile { None, Stone, Thorn, Web, Water, Light, Ember, Feather, Boulder }

/// <summary>
/// One blow: a clip and what it does on which frames (30 a second; the frames belong to art/blender/foes_*.py).
/// Before At it winds up, and that has to be seen. Open: from this frame to that one it can be hurt twice as badly.
/// </summary>
public sealed record Blow(string Clip, int Frames, Does Does = Does.Nothing)
{
    /// <summary>First and last frame of every hit, in pairs.</summary>
    public int[] At { get; init; } = Array.Empty<int>();
    /// <summary>For clips that go round: how long it stays in it.</summary>
    public float Seconds { get; init; }
    public int Damage { get; init; } = 1;
    /// <summary>Cut: metres from its middle, and the smallest cosine to its front. Smash: how far ahead, and how wide.</summary>
    public float Reach { get; init; } = 2f;
    public float Wide { get; init; } = .35f;
    public float Ahead { get; init; } = 1.2f;
    /// <summary>A ring that runs over the ground from a smash, metres.</summary>
    public float Ring { get; init; }
    /// <summary>Metres per second forward, between two frames.</summary>
    public (float Speed, int From, int To) Step { get; init; }
    /// <summary>It turns to the hero until this frame. Then the direction stands, and one can step aside.</summary>
    public int Track { get; init; } = -1;
    public float Knock { get; init; } = 5f;
    public bool Heavy { get; init; }
    /// <summary>Cannot be interrupted.</summary>
    public bool Firm { get; init; }
    public (int From, int To) Open { get; init; }
    public Missile Throws { get; init; }
    public int Count { get; init; } = 1;
    /// <summary>Degrees between missiles of one throw, and by how much the whole throw is turned.</summary>
    public float Fan { get; init; }
    public float Turn { get; init; }
    /// <summary>Degrees further to the side with every repetition in the same verse.</summary>
    public float Drift { get; init; }
    public float Speed { get; init; } = 14f;
    /// <summary>Whoever stands nearer than this is not hit by it.</summary>
    public float Inner { get; init; }
    /// <summary>What happens to it when a shield stops this blow.</summary>
    public string Stopped { get; init; } = "";
    /// <summary>What one hears at the start and in the moment of the hit.</summary>
    public (string Name, float Db, float Pitch) Tell { get; init; } = ("", 0f, 1f);
    public (string Name, float Db, float Pitch) Sound { get; init; } = ("", 0f, 1f);

    public const float F = 1f / 30f;
    public float Length => Seconds > 0f ? Seconds : Frames * F;
    public float First => At.Length > 0 ? At[0] * F : 0f;
}

/// <summary>
/// Blows in a fixed order, and the pause after them. A kind chooses by distance and by how much life it has left,
/// never by chance. A line is the name of a blow, or a number: so many seconds in which it only stands there.
/// </summary>
public sealed record Verse(float Near, float Far, float Rest, params string[] Lines)
{
    /// <summary>Only at this share of its life or below.</summary>
    public float Below { get; init; } = 1f;
}

/// <summary>Everything that makes one kind different from the next. Metres, seconds, metres per second.</summary>
public sealed record Kind(string Id, Way Way, int Health)
{
    /// <summary>In English. Name is what the player reads.</summary>
    public string Title => Horde.TitleOf(Id);
    public string Name => Lang.T(Title);
    public float Radius { get; init; } = .4f;
    public float Height { get; init; } = 1.6f;
    /// <summary>The speeds its clips were made for. It walks and runs like that.</summary>
    public float Walk { get; init; } = 1.3f;
    public float Run { get; init; } = 3.4f;
    public float Turn { get; init; } = 7f;
    /// <summary>How far it sees ahead, and from where on it notices the hero in any direction.</summary>
    public float Sight { get; init; } = 14f;
    public float Near { get; init; } = 5f;
    /// <summary>How far it goes from its home.</summary>
    public float Leash { get; init; } = 34f;
    public float Roam { get; init; } = 5f;
    /// <summary>Damage it takes to make it stagger. 1: every blow does.</summary>
    public int Poise { get; init; } = 1;
    public float Outline { get; init; } = .006f;
    /// <summary>From how far away it can be seen.</summary>
    public float Wake { get; init; } = 95f;
    /// <summary>Lies hidden until somebody is this near.</summary>
    public float Ambush { get; init; }
    /// <summary>A torch hurts it.</summary>
    public bool Burns { get; init; }
    /// <summary>No feet: it floats.</summary>
    public bool Floats { get; init; }
    public Blow[] Blows { get; init; } = Array.Empty<Blow>();
    public Verse[] Verses { get; init; } = Array.Empty<Verse>();
    public (string Name, float Db, float Pitch) Alarm { get; init; } = ("gnarl_roar", 0f, 1f);
    public (string Name, float Db, float Pitch) Pain { get; init; } = ("gnarl_hurt", 0f, 1f);
    public (string Name, float Db, float Pitch) Cry { get; init; } = ("gnarl_death", 0f, 1f);
    public (string Name, float Db, float Pitch) Step { get; init; } = ("", 0f, 1f);
    /// <summary>What it may leave behind, and how often.</summary>
    public (string Item, float Chance) Drop { get; init; } = ("", 0f);

    private Dictionary<string, Blow> _blows;
    public Blow Of(string clip) => (_blows ??= Blows.ToDictionary(b => b.Clip)).GetValueOrDefault(clip);
}

/// <summary>All enemies of the open land. docs/enemies.md tells them as patterns, this is the same in numbers.</summary>
public static class Horde
{
    private static (string, float, float) S(string name, float db = 0f, float pitch = 1f) => (name, db, pitch);

    // [texts]
    private static readonly Dictionary<string, string> Titles = new()
    {
        ["gnarling"] = "Gnarling",
        ["slinger"] = "Gnarl Slinger",
        ["drummer"] = "Gnarl Drummer",
        ["bulwark"] = "Gnarl Bulwark",
        ["chief"] = "Gnarl Warchief",
        ["bogling"] = "Bogling",
        ["lantern"] = "Bog Lantern",
        ["knight"] = "Barrow Knight",
        ["cinderling"] = "Cinderling",
        ["rimeback"] = "Rimeback",
        ["golem"] = "Slag Golem",
        ["shrike"] = "Shrike",
        ["thornling"] = "Thornling",
        ["gulper"] = "Gulper",
        ["spiderling"] = "Spiderling",
        ["weaver"] = "Weaver",
        ["mosshorn"] = "Mosshorn",
        ["jelly"] = "Brine Jelly",
        ["deckhand"] = "Drowned Deckhand",
        ["spouter"] = "Spouter",
        ["gloomhound"] = "Gloomhound",
        ["sentinel"] = "Hollow Sentinel",
        ["barrowback"] = "Old Barrowback",
        ["weft"] = "Mother Weft",
        ["harbour"] = "The Harbourmaster",
        ["ninth"] = "The Ninth Stone",
        ["skarn"] = "Skarn",
        ["galewing"] = "Galewing",
    };
    // [/texts]
    public static string TitleOf(string id) => Titles[id];

    public static readonly Kind[] All =
    {
        // ---- Gnarl folk
        new("gnarling", Way.Swarm, 2)
        {
            Radius = .28f, Height = 1f, Walk = 1.5f, Run = 4.2f, Sight = 12f, Turn = 9f, Alarm = S("gnarl_roar", -7f, 1.75f), Pain = S("gnarl_hurt", -5f, 1.7f), Cry = S("gnarl_death", -6f, 1.7f), Step = S("gnarl_step", -14f, 1.7f), Drop = ("jerky", .12f), Outline = .005f,
            Blows = new Blow[] { new("Hop", 16) { Tell = S("gnarl_hurt", -12f, 2.1f) }, new("Stab", 26, Does.Cut) { At = new[] { 12, 16 }, Reach = 1.75f, Wide = .72f, Step = (3.4f, 11, 15), Knock = 3f, Sound = S("swing_thrust", -6f, 1.3f) } },
            Verses = new Verse[] { new(0f, 2.7f, 1f, "Hop", "Hop", "Stab") },
        },
        new("slinger", Way.Shoot, 3)
        {
            Radius = .32f, Height = 1.3f, Walk = 1.4f, Run = 4f, Sight = 20f, Near = 7f, Turn = 9f, Alarm = S("gnarl_roar", -5f, 1.45f), Pain = S("gnarl_hurt", -4f, 1.4f), Cry = S("gnarl_death", -4f, 1.4f), Step = S("gnarl_step", -12f, 1.4f), Drop = ("bread", .1f),
            Blows = new Blow[]
            {
                new("Sling", 58, Does.Shot) { At = new[] { 43, 43 }, Track = 42, Throws = Missile.Stone, Speed = 17f, Tell = S("throw_whirl", -8f, 1.2f), Sound = S("swing_light", -3f, 1.2f) },
                new("Gather", 44) { Seconds = 2.6f, Open = (0, 78), Tell = S("stone_knock", -12f, 1.6f) },
            },
            Verses = new Verse[] { new(4f, 20f, .7f, "Sling", "Sling", "Gather") },
        },
        new("drummer", Way.Drum, 5)
        {
            Radius = .36f, Height = 1.45f, Walk = 1.2f, Run = 3.4f, Sight = 16f, Alarm = S("gnarl_roar", -4f, 1.25f), Pain = S("gnarl_hurt", -3f, 1.25f), Cry = S("gnarl_death", -3f, 1.25f), Step = S("gnarl_step", -10f, 1.2f), Drop = ("honey", .25f),
            Blows = new Blow[] { new("Drum", 66, Does.Drum) { At = new[] { 46, 46 }, Tell = S("gong_great", -20f, 2.2f), Sound = S("gong_great", -9f, 1.7f) } },
            Verses = new Verse[] { new(0f, 40f, 6.5f, "Drum") },
        },
        new("bulwark", Way.Guard, 9)
        {
            Radius = .5f, Height = 1.75f, Walk = 1.1f, Run = 2.6f, Turn = 3.4f, Poise = 3, Alarm = S("gnarl_roar", 0f, .95f), Pain = S("gnarl_hurt", 0f, .92f), Cry = S("gnarl_death", 0f, .9f), Step = S("gnarl_step", -4f, .9f), Drop = ("jerky", .4f),
            Blows = new Blow[]
            {
                new("Shove", 30, Does.Cut) { At = new[] { 13, 17 }, Reach = 2.1f, Wide = .5f, Step = (4.4f, 11, 17), Knock = 9f, Firm = true, Sound = S("block", 0f, .7f) },
                new("Swing", 52, Does.Cut) { At = new[] { 20, 25 }, Reach = 2.5f, Wide = -.1f, Damage = 2, Knock = 7f, Heavy = true, Step = (2f, 17, 24), Open = (20, 52), Tell = S("gnarl_swing", -2f, .9f), Sound = S("swing_heavy", 0f, .85f) },
            },
            Verses = new Verse[] { new(0f, 2.9f, 1.1f, "Shove", "Swing") },
        },
        new("chief", Way.Brawl, 30)
        {
            Radius = .75f, Height = 2.7f, Walk = 1.35f, Run = 3.4f, Turn = 5f, Poise = 7, Leash = 40f, Sight = 18f, Alarm = S("gnarl_roar", 4f, .68f), Pain = S("gnarl_hurt", 2f, .7f), Cry = S("gnarl_death", 4f, .65f), Step = S("gnarl_step", 0f, .7f), Drop = ("honey", 1f), Outline = .008f,
            Blows = new Blow[]
            {
                new("SwingR", 34, Does.Cut) { At = new[] { 16, 20 }, Reach = 3.5f, Wide = 0f, Knock = 7f, Step = (3f, 13, 20), Tell = S("gnarl_swing", 0f, .8f), Sound = S("swing_heavy", 2f, .8f) },
                new("SwingL", 34, Does.Cut) { At = new[] { 14, 18 }, Reach = 3.5f, Wide = 0f, Knock = 7f, Step = (3f, 11, 18), Sound = S("swing_heavy", 2f, .84f) },
                new("Smash", 60, Does.Smash) { At = new[] { 29, 29 }, Ahead = 2.6f, Reach = 1.7f, Damage = 2, Ring = 7f, Knock = 9f, Heavy = true, Firm = true, Track = 23, Open = (32, 60), Tell = S("gnarl_roar", -4f, .8f), Sound = S("slam", 3f, .8f) },
                new("Spin", 58, Does.Cut) { At = new[] { 20, 28, 30, 38 }, Reach = 3.7f, Wide = -1f, Knock = 8f, Heavy = true, Firm = true, Step = (3.6f, 18, 38), Open = (42, 58), Tell = S("throw_whirl", 2f, .7f), Sound = S("swing_spin", 3f, .75f) },
            },
            Verses = new Verse[] { new(0f, 3.8f, 1.9f, "SwingR", "SwingL", ".75", "Smash", "Spin") { Below = .5f }, new(0f, 3.8f, 1.7f, "SwingR", "SwingL", ".75", "Smash") },
        },

        // ---- Grey Moor
        new("bogling", Way.Swarm, 3)
        {
            Radius = .36f, Height = .62f, Walk = 1.1f, Run = 3.2f, Near = 6f, Alarm = S("frog_croak", 6f, .5f), Pain = S("umber_hurt", -6f, 1.5f), Cry = S("splash", -4f, .7f), Outline = .005f,
            Blows = new Blow[] { new("Leap", 76, Does.Leap) { At = new[] { 20, 32 }, Reach = 1f, Track = 17, Knock = 3f, Open = (33, 64), Tell = S("umber_growl", -8f, 1.7f), Sound = S("splash", -6f, .9f) } },
            Verses = new Verse[] { new(0f, 6.5f, .8f, "Leap") },
        },
        new("lantern", Way.Ghost, 2)
        {
            Radius = .3f, Height = 1.3f, Walk = 1.4f, Run = 2.2f, Sight = 17f, Near = 9f, Floats = true, Alarm = S("orb_hum", 4f, 1.4f), Pain = S("orb_burst", -8f, 1.5f), Cry = S("orb_burst", -2f, 1.2f), Drop = ("nightbulb", .25f),
            Blows = new Blow[]
            {
                new("Idle", 80, Does.Vanish) { Seconds = 1.1f, At = new[] { 14, 14 }, Tell = S("torch_out", -4f, 1.5f), Sound = S("torch_light", -6f, 1.6f) },
                new("Glow", 72, Does.Shot) { At = new[] { 52, 52 }, Throws = Missile.Light, Speed = 6.5f, Track = 52, Open = (6, 52), Tell = S("orb_hum", 0f, 1.8f), Sound = S("whistler_shoot", -4f, 1.3f) },
            },
            Verses = new Verse[] { new(0f, 22f, 1.6f, "Idle", "Glow") },
        },
        new("knight", Way.Guard, 11)
        {
            Radius = .4f, Height = 1.95f, Walk = 1.4f, Run = 3.6f, Turn = 6f, Poise = 4, Sight = 13f, Alarm = S("clang", -2f, .6f), Pain = S("verger_hurt", -4f, 1.3f), Cry = S("verger_hurt", 0f, .8f), Step = S("verger_step", -12f, 1.4f),
            Blows = new Blow[]
            {
                new("Riposte", 28, Does.Cut) { At = new[] { 9, 13 }, Reach = 2.5f, Wide = .8f, Step = (3.6f, 8, 12), Firm = true, Sound = S("swing_thrust", 0f, .95f) },
                new("CutR", 26, Does.Cut) { At = new[] { 12, 16 }, Reach = 2.5f, Wide = .1f, Step = (3f, 9, 15), Tell = S("draw_blade", -10f, .9f), Sound = S("swing_light", 0f, .8f) },
                new("CutL", 26, Does.Cut) { At = new[] { 10, 14 }, Reach = 2.5f, Wide = .1f, Step = (3f, 7, 13), Sound = S("swing_light", 0f, .85f) },
                new("Lunge", 54, Does.Cut) { At = new[] { 23, 28 }, Reach = 3.2f, Wide = .86f, Damage = 2, Heavy = true, Knock = 7f, Step = (8f, 21, 27), Track = 20, Firm = true, Stopped = "Reel", Open = (29, 54), Tell = S("verger_guard", -6f, 1.3f), Sound = S("swing_thrust", 2f, .8f) },
                new("Reel", 50) { Open = (0, 50), Tell = S("clang", 0f, .8f) },
            },
            Verses = new Verse[] { new(0f, 3.6f, 1.3f, "CutR", "CutL", "Lunge") },
        },

        // ---- Forge Peaks and High Cliffs
        new("cinderling", Way.Swarm, 1)
        {
            Radius = .24f, Height = .75f, Walk = 1.6f, Run = 4.8f, Sight = 15f, Near = 7f, Turn = 10f, Alarm = S("torch_light", 0f, 1.5f), Pain = S("torch_out", -4f, 1.3f), Cry = S("torch_out", 0f, 1f), Outline = .004f,
            Blows = new Blow[] { new("Burst", 40, Does.Burst) { At = new[] { 36, 36 }, Reach = 2.7f, Damage = 2, Knock = 9f, Heavy = true, Firm = true, Tell = S("plunge", -6f, 1.8f), Sound = S("orb_burst", 5f, .6f) } },
            Verses = new Verse[] { new(0f, 2.1f, 0f, "Burst") },
        },
        new("rimeback", Way.Brawl, 9)
        {
            Radius = .55f, Height = .95f, Walk = 1.1f, Run = 2.8f, Turn = 5f, Poise = 5, Alarm = S("crab_click", 8f, .6f), Pain = S("clinker_hurt", 0f, 1.1f), Cry = S("clinker_death", 0f, 1f), Step = S("crab_click", -8f, .9f),
            Blows = new Blow[]
            {
                new("Sweep", 58, Does.Cut) { At = new[] { 16, 19, 32, 35 }, Reach = 2.3f, Wide = 0f, Step = (2.2f, 14, 34), Track = 28, Tell = S("crab_click", 4f, .7f), Sound = S("swing_heavy", -2f, 1.2f) },
                new("Fold", 14) { Firm = true, Tell = S("clinker_coil", 0f, 1.2f) },
                new("Folded", 40) { Seconds = 3f, Firm = true },
                new("Bare", 40) { Seconds = 2.8f, Open = (0, 84), Tell = S("clinker_flip", 0f, 1.1f) },
            },
            Verses = new Verse[] { new(0f, 2.7f, .8f, "Sweep", "Fold", "Folded", "Bare") },
        },
        new("golem", Way.Brawl, 18)
        {
            Radius = .8f, Height = 2.4f, Walk = 1f, Run = 2.2f, Turn = 2.6f, Poise = 9, Alarm = S("borrun_roar", -6f, 1.35f), Pain = S("stone_stop", 0f, .8f), Cry = S("wall_break", 0f, .8f), Step = S("borrun_step", -8f, 1.2f), Outline = .008f,
            Blows = new Blow[]
            {
                new("Sweep", 50, Does.Cut) { At = new[] { 21, 27 }, Reach = 3.3f, Wide = 0f, Knock = 8f, Heavy = true, Firm = true, Tell = S("gnarl_swing", 0f, .6f), Sound = S("swing_heavy", 2f, .65f) },
                new("Smash", 96, Does.Smash) { At = new[] { 36, 36 }, Ahead = 2f, Reach = 1.8f, Damage = 2, Ring = 9f, Heavy = true, Firm = true, Track = 29, Open = (40, 80), Tell = S("borrun_inhale", -4f, 1.4f), Sound = S("borrun_stomp", 2f, 1.1f) },
            },
            Verses = new Verse[] { new(0f, 4f, 1.5f, "Sweep", "Smash"), new(4f, 8f, 1.2f, "Smash") },
        },
        new("shrike", Way.Fly, 4)
        {
            Radius = .4f, Height = 1.2f, Walk = 6f, Run = 9f, Sight = 30f, Near = 16f, Leash = 55f, Wake = 130f, Floats = true, Alarm = S("eagle_cry", 2f, .8f), Pain = S("gull_cry", 0f, .7f), Cry = S("eagle_cry", 0f, .6f), Drop = ("", 0f),
            Blows = new Blow[] { new("Dive", 20, Does.Cut) { Reach = 1.5f, Damage = 1, Knock = 7f, Speed = 19f, Tell = S("eagle_cry", 4f, 1.1f), Sound = S("vesper_dive", -4f, 1.4f) } },
        },

        // ---- Rootwood
        new("thornling", Way.Root, 5)
        {
            Radius = .42f, Height = .95f, Sight = 13f, Near = 8f, Ambush = 8f, Burns = true, Turn = 6f, Alarm = S("flock_up", -4f, 1.4f), Pain = S("wing_flap", 0f, 1.3f), Cry = S("flock_up", 0f, .8f), Drop = ("berries", .4f),
            Blows = new Blow[]
            {
                new("Spit", 44, Does.Shot) { At = new[] { 26, 26 }, Throws = Missile.Thorn, Count = 3, Fan = 15f, Speed = 15f, Track = 22, Tell = S("flock_up", -8f, 1.8f), Sound = S("bow_shoot", -4f, 1.4f) },
                new("Close", 16) { Firm = true },
                new("Hidden", 80) { Seconds = 2.2f, Firm = true },
            },
            Verses = new Verse[] { new(0f, 15f, .4f, "Spit", "Spit", "Close", "Hidden") },
        },
        new("gulper", Way.Root, 9)
        {
            Radius = .45f, Height = 1.5f, Sight = 8f, Near = 5f, Ambush = 3.4f, Burns = true, Turn = 5f, Poise = 4, Alarm = S("umber_rise", 0f, 1.3f), Pain = S("umber_hurt", 0f, 1.1f), Cry = S("umber_death", 0f, 1.1f), Drop = ("honey", .35f),
            Blows = new Blow[] { new("Snap", 120, Does.Cut) { At = new[] { 24, 28 }, Reach = 2.9f, Wide = .55f, Damage = 2, Knock = 5f, Track = 19, Firm = true, Open = (34, 104), Tell = S("umber_growl", 2f, .9f), Sound = S("wolf_bite", 4f, .6f) } },
            Verses = new Verse[] { new(0f, 3.1f, .7f, "Snap") },
        },
        new("spiderling", Way.Swarm, 1)
        {
            Radius = .24f, Height = .36f, Walk = .85f, Run = 4.6f, Near = 6f, Turn = 12f, Burns = true, Alarm = S("adder_hiss", -4f, 1.6f), Pain = S("small_squeak", 0f, 1.4f), Cry = S("small_squeak", 0f, .9f), Outline = .003f, Wake = 60f,
            Blows = new Blow[] { new("Bite", 17, Does.Cut) { At = new[] { 8, 11 }, Reach = 1.15f, Wide = .4f, Step = (3.4f, 7, 11), Knock = 1.5f, Tell = S("adder_hiss", -8f, 1.8f), Sound = S("wolf_bite", -8f, 1.8f) } },
            // It stops for a moment before it bites.
            Verses = new Verse[] { new(0f, 1.3f, 1.2f, ".25", "Bite") },
        },
        new("weaver", Way.Brawl, 9)
        {
            Radius = .6f, Height = 1.1f, Walk = 1.35f, Run = 4f, Poise = 3, Burns = true, Sight = 15f, Alarm = S("adder_hiss", 4f, .7f), Pain = S("clinker_hurt", -2f, 1.3f), Cry = S("clinker_death", -2f, 1.3f), Step = S("clinker_step", -12f, 1.3f),
            Blows = new Blow[]
            {
                new("Leap", 56, Does.Leap) { At = new[] { 22, 37 }, Reach = 1.5f, Track = 18, Knock = 6f, Open = (38, 56), Firm = true, Tell = S("adder_hiss", 2f, .8f), Sound = S("land_hard", 0f, 1f) },
                new("Spit", 48, Does.Shot) { At = new[] { 24, 24 }, Throws = Missile.Web, Speed = 12f, Track = 22, Tell = S("whistler_inhale", -6f, 1.4f), Sound = S("whistler_shoot", -6f, .8f) },
                new("Bite", 27, Does.Cut) { At = new[] { 13, 17 }, Reach = 1.9f, Wide = .4f, Step = (3f, 11, 16), Tell = S("adder_hiss", -2f, 1f), Sound = S("wolf_bite", 0f, .9f) },
            },
            Verses = new Verse[] { new(0f, 2.2f, .9f, "Bite", "Leap"), new(2.2f, 10f, 1.2f, "Leap", "Spit") },
        },
        new("mosshorn", Way.Brawl, 14)
        {
            Radius = .65f, Height = 1.2f, Walk = 1.1f, Run = 2.4f, Turn = 5f, Poise = 6, Sight = 18f, Leash = 45f, Alarm = S("boar_grunt", 4f, .6f), Pain = S("clinker_hurt", 0f, .8f), Cry = S("clinker_death", 0f, .7f), Step = S("hoof", -6f, .7f),
            Blows = new Blow[]
            {
                new("Scrape", 60) { Track = 54, Tell = S("boar_grunt", 2f, .7f) },
                new("Run", 9, Does.Charge) { Seconds = 1.9f, Reach = 1.45f, Damage = 2, Speed = 12.5f, Knock = 10f, Heavy = true, Firm = true, Track = 0, Sound = S("clinker_leap", 0f, .7f) },
                new("Upside", 30) { Seconds = 3.6f, Open = (0, 108), Tell = S("clinker_flip", 2f, .8f) },
                new("Toss", 32, Does.Cut) { At = new[] { 12, 16 }, Reach = 2.3f, Wide = .5f, Knock = 8f, Heavy = true, Tell = S("boar_grunt", 0f, .8f), Sound = S("swing_heavy", 0f, .9f) },
            },
            Verses = new Verse[] { new(0f, 2.6f, 1f, "Toss"), new(2.6f, 17f, 1.2f, "Scrape", "Run") },
        },

        // ---- Salt Coast and Mill Water
        new("jelly", Way.Swarm, 3)
        {
            Radius = .42f, Height = .95f, Walk = 1f, Run = 2.1f, Near = 6f, Floats = true, Alarm = S("splash", -6f, 1.4f), Pain = S("splash", -8f, 1.7f), Cry = S("splash", 0f, .8f), Outline = .004f,
            Blows = new Blow[] { new("Spark", 70, Does.Shock) { At = new[] { 32, 32 }, Reach = 2.4f, Knock = 5f, Open = (36, 62), Tell = S("orb_hum", 2f, 2.1f), Sound = S("orb_burst", 0f, 1.6f) } },
            Verses = new Verse[] { new(0f, 2f, 1.4f, "Spark") },
        },
        new("deckhand", Way.Brawl, 12)
        {
            Radius = .5f, Height = 2f, Walk = 1.1f, Run = 2.7f, Turn = 4.5f, Poise = 5, Sight = 15f, Alarm = S("seal_bark", 4f, .5f), Pain = S("gnarl_hurt", 0f, .8f), Cry = S("drown", 2f, .8f), Step = S("step_water", -2f, .8f), Drop = ("fish", .3f),
            Blows = new Blow[]
            {
                new("Whirl", 96, Does.Cut) { At = new[] { 50, 55 }, Reach = 7.4f, Inner = 2.3f, Wide = .955f, Damage = 2, Heavy = true, Knock = 8f, Track = 47, Firm = true, Open = (58, 92), Tell = S("throw_whirl", 2f, .7f), Sound = S("slam", 0f, 1.1f) },
                new("Kick", 30, Does.Cut) { At = new[] { 12, 16 }, Reach = 2f, Wide = .5f, Knock = 8f, Tell = S("gnarl_swing", -4f, 1f), Sound = S("swing_heavy", -4f, 1f) },
            },
            Verses = new Verse[] { new(0f, 2.3f, 1f, "Kick"), new(2.3f, 7f, 1.1f, "Whirl") },
        },
        new("spouter", Way.Root, 5)
        {
            Radius = .36f, Height = .85f, Sight = 16f, Near = 9f, Turn = 5f, Ambush = 14f, Alarm = S("crab_click", 0f, .8f), Pain = S("stone_knock", 0f, 1.5f), Cry = S("urn_break", 0f, .9f),
            Blows = new Blow[]
            {
                new("Spit", 24, Does.Shot) { At = new[] { 12, 12 }, Throws = Missile.Water, Speed = 15f, Drift = 13f, Track = 8, Tell = S("whistler_inhale", -8f, 1.6f), Sound = S("splash", -2f, 1.3f) },
                new("Close", 10) { Firm = true, Tell = S("stone_knock", -4f, 1.2f) },
                new("Shut", 40) { Seconds = 3.4f, Firm = true },
            },
            Verses = new Verse[] { new(0f, 18f, .5f, "Spit", "Spit", "Spit", "Close", "Shut") },
        },

        // ---- the Sink and the night
        new("gloomhound", Way.Pack, 5)
        {
            Radius = .36f, Height = 1.1f, Walk = 1.6f, Run = 7f, Turn = 9f, Sight = 22f, Near = 9f, Leash = 60f, Poise = 2, Alarm = S("wolf_howl", 2f, .7f), Pain = S("wolf_hurt", 0f, .8f), Cry = S("wolf_hurt", 2f, .6f), Step = S("paw", -6f, .9f),
            Blows = new Blow[]
            {
                new("Howl", 54) { Tell = S("wolf_howl", 2f, .7f) },
                new("Leap", 46, Does.Leap) { At = new[] { 18, 27 }, Reach = 1.35f, Track = 15, Knock = 5f, Open = (28, 46), Tell = S("wolf_growl", 4f, .7f), Sound = S("wolf_bite", 0f, .8f) },
            },
            Verses = new Verse[] { new(0f, 8f, 1.3f, "Leap") },
        },
        new("sentinel", Way.Ghost, 16)
        {
            Radius = .45f, Height = 2.6f, Walk = 1.6f, Run = 3.8f, Sight = 18f, Near = 8f, Poise = 99, Floats = true, Alarm = S("bell_dumb", 0f, .7f), Pain = S("clang", -4f, .7f), Cry = S("bell_dumb", 4f, .5f), Outline = .007f,
            Blows = new Blow[]
            {
                new("Walk", 40, Does.Vanish) { Seconds = .75f, At = new[] { 12, 12 }, Firm = true, Tell = S("throw_recall", -2f, .7f), Sound = S("vesper_flap", -4f, .8f) },
                // One second, always. That is what there is to learn.
                new("Cut", 54, Does.Smash) { At = new[] { 30, 30 }, Ahead = 2.1f, Reach = 1.5f, Damage = 2, Heavy = true, Knock = 8f, Track = 14, Firm = true, Tell = S("bell_small", -4f, .8f), Sound = S("swing_heavy", 3f, .7f) },
                new("Kneel", 90) { Seconds = 3f, Open = (6, 84), Tell = S("clang", -2f, .5f) },
            },
            Verses = new Verse[] { new(0f, 20f, .6f, "Walk", "Cut", "Walk", "Cut", "Walk", "Cut", "Kneel") },
        },

        // ---- the six giants. Their verses stand in Titans/*.cs, the blows here
        new("barrowback", Way.Titan, 70)
        {
            Radius = 3.4f, Height = 5.2f, Walk = 1.5f, Run = 1.5f, Turn = .9f, Leash = 46f, Poise = 999, Outline = .02f, Wake = 260f, Alarm = S("borrun_roar", 6f, .7f), Pain = S("stone_stop", 0f, .7f), Cry = S("borrun_death", 4f, .75f), Step = S("borrun_step", 4f, .7f),
            Blows = new Blow[]
            {
                new("StompL", 64, Does.Smash) { At = new[] { 40, 40 }, Ahead = 3.6f, Reach = 2.6f, Damage = 2, Ring = 17f, Heavy = true, Track = 24, Tell = S("borrun_inhale", 0f, .8f), Sound = S("borrun_stomp", 6f, .75f) },
                new("StompR", 64, Does.Smash) { At = new[] { 40, 40 }, Ahead = 3.6f, Reach = 2.6f, Damage = 2, Ring = 17f, Heavy = true, Track = 24, Tell = S("borrun_inhale", 0f, .85f), Sound = S("borrun_stomp", 6f, .8f) },
                new("Snap", 164, Does.Smash) { At = new[] { 34, 34 }, Ahead = 7.4f, Reach = 1.9f, Damage = 2, Heavy = true, Track = 24, Open = (40, 140), Tell = S("borrun_roar", -2f, 1f), Sound = S("wolf_bite", 8f, .4f) },
                new("Tuck", 34) { Tell = S("stone_slide", 4f, .7f) },
                new("Roll", 30) { Seconds = 4f },
                new("Over", 60) { Seconds = 6f, Open = (0, 180), Tell = S("borrun_crash", 4f, .8f) },
            },
        },
        new("weft", Way.Titan, 60)
        {
            Radius = 1.7f, Height = 3.4f, Walk = 2.7f, Run = 7.9f, Turn = 3f, Leash = 34f, Poise = 999, Burns = true, Outline = .014f, Wake = 200f, Alarm = S("vesper_screech", 4f, .6f), Pain = S("vesper_hurt", 0f, .7f), Cry = S("vesper_death", 4f, .65f), Step = S("clinker_step", 0f, .6f),
            Blows = new Blow[]
            {
                new("Leap", 112, Does.Leap) { At = new[] { 46, 75 }, Reach = 3.4f, Damage = 2, Knock = 9f, Heavy = true, Track = 40, Ring = 6f, Tell = S("adder_hiss", 8f, .45f), Sound = S("borrun_stomp", 2f, 1.1f) },
                new("Stuck", 40) { Seconds = 3.6f, Open = (0, 108), Tell = S("vesper_screech", -4f, .8f) },
                new("Spit", 95, Does.Shot) { At = new[] { 48, 48 }, Throws = Missile.Web, Count = 5, Fan = 17f, Speed = 15f, Track = 40, Tell = S("whistler_inhale", 2f, .7f), Sound = S("whistler_shoot", 2f, .6f) },
                new("Hammer", 120, Does.Cut) { At = new[] { 24, 27, 40, 43, 56, 59, 72, 75 }, Reach = 6f, Wide = .5f, Knock = 7f, Heavy = true, Step = (3.2f, 20, 76), Track = 18, Open = (90, 120), Tell = S("vesper_screech", 0f, .7f), Sound = S("clinker_leap", 4f, .6f) },
                new("Climb", 24) { Seconds = 1.6f, Tell = S("vesper_flap", 2f, .6f) },
                new("Hang", 90) { Seconds = 9f },
            },
        },
        new("harbour", Way.Titan, 72)
        {
            Radius = 2.4f, Height = 5f, Walk = 2f, Run = 2f, Turn = 1.3f, Leash = 38f, Poise = 999, Outline = .02f, Wake = 260f, Alarm = S("tocsin_wake", 4f, .7f), Pain = S("clinker_hurt", 4f, .55f), Cry = S("bridge_fall", 6f, .7f), Step = S("clinker_step", 4f, .5f),
            Blows = new Blow[]
            {
                new("ClawL", 66, Does.Smash) { At = new[] { 34, 34 }, Ahead = 6.2f, Reach = 2.6f, Damage = 2, Heavy = true, Track = 24, Tell = S("crab_click", 10f, .35f), Sound = S("slam", 6f, .6f) },
                new("ClawR", 66, Does.Smash) { At = new[] { 34, 34 }, Ahead = 6.2f, Reach = 2.6f, Damage = 2, Heavy = true, Track = 24, Tell = S("crab_click", 10f, .4f), Sound = S("slam", 6f, .65f) },
                new("Both", 176, Does.Smash) { At = new[] { 46, 46 }, Ahead = 6f, Reach = 3.6f, Damage = 2, Ring = 13f, Heavy = true, Track = 34, Open = (52, 152), Tell = S("tocsin_wake", 0f, .8f), Sound = S("borrun_stomp", 6f, .7f) },
                new("Hide", 30) { Tell = S("stone_slide", 2f, .8f) },
                new("Hidden", 60) { Seconds = 8.4f, Tell = S("borrun_inhale", 4f, .7f) },
            },
        },
        new("ninth", Way.Titan, 80)
        {
            Radius = 1.9f, Height = 9f, Walk = 1.9f, Run = 1.9f, Turn = 1.2f, Leash = 44f, Poise = 999, Outline = .024f, Wake = 260f, Alarm = S("curfew_wake", 4f, .7f), Pain = S("stone_knock", 2f, .6f), Cry = S("wall_break", 8f, .55f), Step = S("borrun_step", 6f, .6f),
            Blows = new Blow[]
            {
                new("FistR", 130, Does.Smash) { At = new[] { 46, 46 }, Ahead = 6f, Reach = 2.6f, Damage = 2, Heavy = true, Track = 34, Ring = 9f, Open = (50, 108), Tell = S("stone_slide", 6f, .6f), Sound = S("borrun_stomp", 8f, .65f) },
                new("FistL", 130, Does.Smash) { At = new[] { 46, 46 }, Ahead = 6f, Reach = 2.6f, Damage = 2, Heavy = true, Track = 34, Ring = 9f, Open = (50, 108), Tell = S("stone_slide", 6f, .65f), Sound = S("borrun_stomp", 8f, .7f) },
                new("Sweep", 100, Does.Cut) { At = new[] { 42, 58 }, Reach = 8.6f, Wide = -.1f, Damage = 2, Heavy = true, Knock = 11f, Track = 26, Tell = S("borrun_inhale", 2f, .6f), Sound = S("swing_heavy", 8f, .4f) },
                new("Hurl", 116, Does.Shot) { At = new[] { 78, 78 }, Throws = Missile.Boulder, Speed = 21f, Track = 74, Tell = S("stone_slide", 6f, .5f), Sound = S("swing_heavy", 6f, .5f) },
                new("Alert", 60) { Seconds = 5.2f, Track = 0, Open = (102, 156), Tell = S("curfew_wake", 2f, .6f) },
            },
        },
        new("skarn", Way.Titan, 64)
        {
            Radius = 1.35f, Height = 7f, Turn = 2.2f, Leash = 34f, Poise = 999, Outline = .022f, Wake = 240f, Floats = true, Alarm = S("borrun_roar", 8f, .55f), Pain = S("borrun_hurt", 2f, .8f), Cry = S("borrun_death", 8f, .6f),
            Blows = new Blow[]
            {
                new("Rise", 44, Does.Smash) { At = new[] { 10, 10 }, Ahead = 0f, Reach = 2.7f, Damage = 2, Heavy = true, Knock = 11f, Ring = 8f, Track = 0, Sound = S("wall_break", 6f, .7f) },
                new("BiteL", 62, Does.Smash) { At = new[] { 34, 34 }, Ahead = 6.4f, Reach = 2.2f, Damage = 2, Heavy = true, Track = 14, Turn = 34f, Tell = S("borrun_rake", 2f, .7f), Sound = S("borrun_crash", 0f, 1f) },
                new("BiteR", 62, Does.Smash) { At = new[] { 34, 34 }, Ahead = 6.4f, Reach = 2.2f, Damage = 2, Heavy = true, Track = 14, Turn = -34f, Tell = S("borrun_rake", 2f, .75f), Sound = S("borrun_crash", 0f, 1f) },
                new("BiteM", 170, Does.Smash) { At = new[] { 34, 34 }, Ahead = 6.6f, Reach = 2.3f, Damage = 2, Heavy = true, Track = 20, Open = (40, 150), Tell = S("borrun_rake", 4f, .6f), Sound = S("borrun_crash", 4f, .9f) },
                new("Breath", 110) { Track = 24, Tell = S("borrun_inhale", 4f, .8f) },
                new("Sink", 34) { Tell = S("umber_dive", 6f, .6f) },
                new("Gone", 30) { Seconds = 3.2f },
            },
        },
        new("galewing", Way.Titan, 54)
        {
            Radius = 1.6f, Height = 4.2f, Walk = 9f, Run = 13f, Turn = 2.4f, Leash = 60f, Poise = 999, Outline = .014f, Wake = 300f, Floats = true, Alarm = S("eagle_cry", 10f, .45f), Pain = S("vesper_hurt", 0f, .9f), Cry = S("vesper_death", 6f, .7f),
            Blows = new Blow[]
            {
                new("Gust", 130) { Track = 28, Open = (106, 130), Tell = S("vesper_flap", 8f, .5f) },
                new("Peck", 40, Does.Smash) { At = new[] { 20, 20 }, Ahead = 3.6f, Reach = 1.6f, Damage = 2, Heavy = true, Track = 14, Tell = S("eagle_cry", 2f, .7f), Sound = S("wolf_bite", 4f, .6f) },
                new("Down", 40) { Seconds = 4.6f, Open = (0, 138), Tell = S("borrun_crash", 0f, 1.2f) },
            },
        },
    };

    private static readonly Dictionary<string, Kind> ById = new();
    static Horde() { foreach (var kind in All) ById[kind.Id] = kind; }
    public static Kind Of(string id) => ById[id];

    /// <summary>
    /// What the table above promises: every line of a verse is there, a blow at the beginning of a verse can be seen
    /// coming for 0.4 seconds and any other for 0.3, and everybody can be hurt at some point. Empty if all is well.
    /// </summary>
    public static List<string> Check()
    {
        var wrong = new List<string>();
        foreach (var kind in All)
        {
            foreach (var verse in kind.Verses)
            {
                float before = 0f;
                for (int i = 0; i < verse.Lines.Length; i++)
                {
                    if (float.TryParse(verse.Lines[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float pause)) { before += pause; continue; }
                    if (kind.Of(verse.Lines[i]) is not { } blow) { wrong.Add($"{kind.Id}: {verse.Lines[i]} is no blow"); continue; }
                    bool hurts = blow.Does is not (Does.Nothing or Does.Drum or Does.Vanish);
                    float seen = before + (blow.Does == Does.Charge ? 0f : blow.First);
                    if (hurts && seen < (i == 0 ? .4f : .3f)) wrong.Add($"{kind.Id}: {blow.Clip} comes after {seen:0.00} s");
                    before = blow.Does == Does.Nothing ? blow.Length : 0f;
                }
            }
            foreach (var blow in kind.Blows)
            {
                if (blow.At.Length % 2 != 0 || blow.At.Length > 0 && blow.At[^1] > blow.Length * 30f + 1f) wrong.Add($"{kind.Id}: {blow.Clip} hits after its end");
                if (blow.Open.To > blow.Length * 30f + 1f) wrong.Add($"{kind.Id}: {blow.Clip} is open longer than it lasts");
                if (blow.Stopped != "" && kind.Of(blow.Stopped) == null) wrong.Add($"{kind.Id}: {blow.Stopped} is no blow");
            }
            if (kind.Health > 5 && kind.Way != Way.Fly && !kind.Blows.Any(b => b.Open.To > 0)) wrong.Add($"{kind.Id} has no opening");
        }
        return wrong;
    }
}
