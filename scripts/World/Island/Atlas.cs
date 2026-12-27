using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Foes;
using HeroQuest.World.Island.Trails;
using static HeroQuest.Core.Lang;

namespace HeroQuest.World.Island;

/// <summary>
/// Every place that can stand on the map: what it is called, where it is, and how one sees that it is done. Which of them
/// the hero has found stands in Core.Chronicle. The small puzzles are where their posts are, the camps of the enemies
/// where Threats has them; Scout tells both.
/// </summary>
public static class Atlas
{
    public enum Kind { Dungeon, Puzzle, Secret, Fire, Lookout, Landmark, Hold, Giant }

    /// <summary>Near: from how far away it is found, in metres. Rise: how far above or below. Y: only for what does not stand on the ground.</summary>
    public sealed record Place(string Id, Kind Kind, string Name, float X = 0f, float Z = 0f, float Near = 30f, float Rise = 30f, float? Y = null, string Done = null)
    {
        /// <summary>The event in GameState.Done that belongs to it, or "".</summary>
        public string Mark => Done ?? (Kind is Kind.Fire or Kind.Lookout or Kind.Landmark ? "" : Id);
        public bool Finished => Mark != "" && GameState.Done.Contains(Mark);
        /// <summary>For the puzzles: the letter of the trail and the number on it.</summary>
        public char Trail => Kind == Kind.Puzzle ? Id[6] : ' ';
        public int Number => Kind == Kind.Puzzle ? Id[7] - '0' : 0;
    }

    // [texts]
    /// <summary>The trails, by their letters, with the titles that their cards show.</summary>
    public static readonly (char Letter, string Title, string[] Puzzles)[] Trails =
    {
        ('a', "Bread for the Road", new[] { "The Upside-Down Loaf", "The Sign That Travelled", "The Oak Kept Count", "Shelter for Three", "A Cart That Climbs", "The Last Toll" }),
        ('b', "Letters on the Wind", new[] { "Reading Upside Down", "A Stone That Ought to Be Missing", "Two Lights and One Shadow", "The Letter That Came Back", "The Postman's False Bottom", "The Bag With No Address" }),
        ('c', "The Missing Hour", new[] { "Three Breakfasts", "The Broken Circle", "A Day Pressed Flat", "A Garden Under the Floor", "The Late Stone", "The Hour With No Sun" }),
        ('d', "Last Boat Across", new[] { "Tickets Against the Current", "The Bell That Floated", "The Well Went Sideways", "A Gate for Minnows", "Under the Drawbridge", "The Boat That Runs Uphill" }),
        ('e', "Where the Deer Went", new[] { "The Little Hoof", "The Moving Tree", "A Reply Too Small for the Bell", "Five Hunters, One Trail", "Knots That Remember the Wind", "The Fence That Lets the Small Ones Through" }),
        ('f', "Fire Under the Snow", new[] { "The Mine Breathed First", "The Gallery That Should Stay Shut", "The Horizon in a Cup", "Water That Falls Upwards", "Three Silent Icicles", "Hot Enough to Carry" }),
        ('g', "A Coast on Two Charts", new[] { "The Boat on the Ceiling", "When the Horizon Breaks", "The Wet Side of a Wall", "A Gull With Four Wings", "The Sea Has a Back Door", "The Pilot Saw It Twice" }),
        ('h', "Both Halves of a House", new[] { "The Toll Without a Booth", "The Room With No Floor", "The Dry Waterfall", "The Window in the Ground", "The Echo That Goes Up", "Speaking Against the Water" }),
        ('j', "The Long Way Home", new[] { "A Parcel for the Other Side", "The Last to Cross", "A Message in the Salt", "The Warm End of the Wire", "The Extra Place" }),
    };
    // [/texts]

    public static readonly Place[] All = Dungeons().Concat(Puzzles()).Concat(Others()).ToArray();
    private static readonly Dictionary<string, Place> _byId = All.ToDictionary(p => p.Id);
    /// <summary>Where the posts of the puzzles stand, while the island is open.</summary>
    internal static readonly Dictionary<string, Vector3> Posts = new();

    // The titles are those of the dungeons themselves: a text that is read in one of them goes under its title.
    private static IEnumerable<Place> Dungeons() => new Place[]
    {
        new(Monastery.Monastery.Story, Kind.Dungeon, Key("The Cliff Monastery"), 249, 636, 34),
        new(Lighthouse.Lighthouse.Story, Kind.Dungeon, Key("The Lighthouse"), 72, 505, 34, 60),
        new(Mill.DrownedMill.Story, Kind.Dungeon, Key("The Drowned Mill"), 862, 596, 34),
        new(Crypt.OvergrownCrypt.Story, Kind.Dungeon, Key("The Overgrown Crypt"), 988, 262, 30),
        new(Forge.ForgeInTheSnow.Story, Kind.Dungeon, Key("The Forge in the Snow"), 536, 200, 34),
        new(HeroQuest.Beneath.BeneathTheLand.Story, Kind.Dungeon, Key("Beneath the Land"), 572, 466, 16, 8, -62.3f),
    };

    private static IEnumerable<Place> Puzzles()
    {
        foreach (var (letter, _, puzzles) in Trails)
            for (int i = 0; i < puzzles.Length; i++) yield return new Place($"trail_{letter}{i + 1}", Kind.Puzzle, puzzles[i], Near: 26f, Rise: 12f);
    }

    private static IEnumerable<Place> Others()
    {
        // The fifteen that keep a vessel.
        yield return new("secret_barrow", Kind.Secret, Key("The Barrow"), 474, 706, Done: "home_barrow");
        yield return new("secret_oak", Kind.Secret, Key("The Old Oak"), 668, 768, Done: "old_oak");
        yield return new("secret_lamps", Kind.Secret, Key("Two Lamps"), 280, 572, 26, 24, Done: "two_lamps");
        yield return new("secret_basket", Kind.Secret, Key("The Hanging Basket"), 210, 702, 26, 50, Done: "hanging_basket");
        yield return new("secret_skerry", Kind.Secret, Key("The Skerry"), 112, 706, Done: "skerry");
        yield return new("secret_bell", Kind.Secret, Key("The Bell Across the River"), 762, 344, 34, Done: "echo_vault_heart");
        yield return new("secret_bridge", Kind.Secret, Key("The Raised Bridge"), 871, 806, 34, 40, Done: "stack");
        yield return new("secret_knots", Kind.Secret, Key("Three Knots"), 1041, 298, 24, Done: "three_knots_gift");
        yield return new("secret_stack", Kind.Secret, Key("The White Rock"), 1180, 520, Done: "sea_stack");
        yield return new("secret_chimney", Kind.Secret, Key("The Great Chimney"), 640, 116, 26, 60, Done: "chimney_gift");
        yield return new("secret_cellar", Kind.Secret, Key("The Root Cellar"), 293, 292, 22, Done: "root_cellar_gift");
        yield return new("secret_wall", Kind.Secret, Key("The Cracked Sea Wall"), 1086, 726, Done: "sea_wall_gift");
        yield return new("secret_gallery", Kind.Secret, Key("The Old Gallery"), 392, 210, 26, Done: "gallery_gift");
        yield return new("secret_row", Kind.Secret, Key("The Row of Moor Stones"), 252, 272, 22, Done: "moor_row_gift");
        yield return new("secret_icicles", Kind.Secret, Key("Three Icicles"), 727, 121, 24, Done: "icicles_gift");

        yield return new("fire_home", Kind.Fire, Key("Home Fire"), 506, 820);
        yield return new("fire_pilgrims", Kind.Fire, Key("Pilgrims' Rest"), 344, 692);
        yield return new("fire_moor", Kind.Fire, Key("Moor Fire"), 246, 392);
        yield return new("fire_edge", Kind.Fire, Key("Edge Camp"), 478, 556);
        yield return new("fire_ferry", Kind.Fire, Key("Ferry House"), 738, 622);
        yield return new("fire_wood", Kind.Fire, Key("Woodcutters' Camp"), 880, 326);
        yield return new("fire_miners", Kind.Fire, Key("Miners' Hut"), 614, 262);
        yield return new("fire_salt", Kind.Fire, Key("Salt Huts"), 984, 726);

        yield return new("view_west", Kind.Lookout, Key("Western Lookout"), 204, 598, 22);
        yield return new("view_summit", Kind.Lookout, Key("The Summit"), 690, 132, 22);
        yield return new("view_east", Kind.Lookout, Key("Eastern Lookout"), 1096, 262, 22);
        yield return new("view_south", Kind.Lookout, Key("Southern Lookout"), 742, 872, 22);
        yield return new("view_head", Kind.Lookout, Key("The Headland"), 1040, 846, 22);

        yield return new("mark_stones", Kind.Landmark, Key("Five Stones"), 540, 790, 26);
        yield return new("mark_circle", Kind.Landmark, Key("Moor Circle"), 330, 382);
        yield return new("mark_toll", Kind.Landmark, Key("Toll House"), 420, 604);
        yield return new("mark_tower", Kind.Landmark, Key("The Watchtower"), 936, 392);
        yield return new("mark_arch", Kind.Landmark, Key("The Sea Arch"), 1092, 446, 60, 60);
        yield return new("mark_hunters", Kind.Landmark, Key("Hunting Stones"), 1070, 176);
        yield return new("mark_farm", Kind.Landmark, Key("The Old Farm"), 722, 372);
        yield return new("mark_beacon", Kind.Landmark, Key("The Beacon"), 786, 194);
        yield return new("mark_salt", Kind.Landmark, Key("Salt Works"), 926, 802);
        yield return new("mark_wreck", Kind.Landmark, Key("The Wreck"), 608, 862);
        yield return new("mark_house", Kind.Landmark, Key("Half a House"), 623, 455, 24, 14);
        yield return new("mark_pier", Kind.Landmark, Key("The Pier of Five Seals"), 572, 412, 20, 14);
        yield return new("mark_seal", Kind.Landmark, Key("The Great Seal"), 572, 478, 26, 10, -45.6f);
        yield return new("mark_dam", Kind.Landmark, Key("The Dam"), 880, 680);
        yield return new("mark_switch", Kind.Landmark, Key("The Bronze Disc in the Lake"), 785, 566, 45);
        yield return new("mark_lane", Kind.Landmark, Key("Drowned Lane"), 796, 592, 34);
        yield return new("mark_root", Kind.Landmark, Key("The Elder Root"), 988, 246, 22, 60);
        yield return new("mark_hollow", Kind.Landmark, Key("The Hollow Giant"), 1002, 297, 20);
        yield return new("mark_ropeway", Kind.Landmark, Key("The Ropeway"), 597, 268, 18);
        yield return new("mark_tarn", Kind.Landmark, Key("The Frozen Lake"), 612, 141, 30);
        yield return new("mark_isle", Kind.Landmark, Key("The Hut in the Bog"), 279, 343, 20);
        yield return new("mark_pine", Kind.Landmark, Key("The Bench Under the Pine"), 200, 352, 18);
        yield return new("mark_bow", Kind.Landmark, Key("The Ship's Bow"), 1094, 760, 24);
        yield return new("mark_pilot", Kind.Landmark, Key("The Pilot's Rock"), 1160, 598);

        foreach (string id in new[] { "smoke", "drum", "hall", "graves", "pools", "wood", "boats", "slag", "rock", "watch" }) yield return new("camp_" + id, Kind.Hold, Strongholds.NameOf(id), Near: 42f);
        // Nobody can tell them from a hill. They come onto the map when they wake up.
        foreach (string id in new[] { "barrowback", "weft", "harbour", "ninth", "skarn", "galewing" }) yield return new(Titan.Mark(id), Kind.Giant, Horde.TitleOf(id), Near: 0f);
    }

    public static Place Of(string id) => _byId.GetValueOrDefault(id);
    public static (char Letter, string Title, string[] Puzzles) TrailOf(char letter) => Trails.First(t => t.Letter == letter);
    /// <summary>The dungeon with this title, or null.</summary>
    public static Place Titled(string title) => All.FirstOrDefault(p => p.Kind == Kind.Dungeon && p.Name == title);
    /// <summary>What has been found, in the order of the table. Things that no longer exist are left out.</summary>
    public static IEnumerable<(Place Place, Chronicle.Find At)> Found => All.Select(p => (p, Chronicle.At(p.Id))).Where(p => p.Item2 != null);

    /// <summary>Where a place of the table stands in the land.</summary>
    internal static Vector3 Ground(Place place, Land land) => new(place.X, place.Y ?? Mathf.Max(land.HeightAt(place.X, place.Z), 0f), place.Z);

    // ---- what is read ----------------------------------------------------------------------------------------
    /// <summary>
    /// The hero has read something. from: who has said it. What a trail says belongs to its nearest puzzle, everything
    /// else to the dungeon, or to the region and the nearest place in it.
    /// </summary>
    public static void Note(Node from, string text, string head = "")
    {
        if (string.IsNullOrEmpty(text) || from == null || !from.IsInsideTree()) return;
        if (DungeonDirector.Any(from) is { } dungeon)
        {
            Chronicle.Write(dungeon.Title, "", text, head == dungeon.Title ? "" : head);
            return;
        }
        if (Land.Current is not { } land || DungeonDirector.Hero(from) is not { } hero) return;
        var at = hero.GlobalPosition;
        Trail trail = null;
        for (var node = from; node != null && trail == null; node = node.GetParent()) trail = node as Trail;
        if (trail?.Nearest(at) is { } puzzle && Of(puzzle) is { } step)
        {
            // Whoever reads what belongs to a puzzle has found it.
            if (Posts.TryGetValue(puzzle, out var post)) Chronicle.Discover(puzzle, post);
            Chronicle.Write(TrailOf(step.Trail).Title, puzzle, text, head);
            return;
        }
        string region = Island.NameOf(land.RegionAt(at.X, at.Z)), spot = "";
        if (region == "") region = GameState.Place;
        float best = 36f;
        foreach (var (place, find) in Found)
        {
            if (place.Kind is Kind.Puzzle) continue;
            float far = new Vector3(find.X, find.Y, find.Z).DistanceTo(at);
            if (far < best) (best, spot) = (far, place.Id);
        }
        // The card of a place bears its name already.
        if (spot != "" && Of(spot).Name == head || head == region) head = "";
        Chronicle.Write(region, spot, text, head);
    }
}
