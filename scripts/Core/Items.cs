using System.Collections.Generic;

namespace HeroQuest.Core;

/// <summary>Where a thing is kept in the satchel. Every shelf is a page of it.</summary>
public enum Shelf { Arms, Provisions, Keepsakes, Treasures }

/// <summary>
/// One kind of thing. Hearts and Breath work at once; Mending brings a heart back every three seconds, that many
/// times; Tireless and Unseen last so many seconds. Tip tells how a new tool is used. Title, Text and Tip are the English
/// texts; Name, Line and Hint are what the player reads.
/// </summary>
public sealed record Item(string Id, string Title, Shelf Shelf, string Text, int Hearts = 0, float Breath = 0f, int Mending = 0, float Tireless = 0f, float Unseen = 0f, string Tip = "")
{
    public string Name => Lang.T(Title);
    public string Line => Lang.T(Text);
    public string Hint => Lang.K(Tip);
    public bool Edible => Shelf == Shelf.Provisions;
    /// <summary>What it does, in a few words.</summary>
    public string Effect
    {
        get
        {
            var parts = new List<string>();
            if (Hearts > 0) parts.Add(Lang.N("one heart", "{0} hearts", Hearts));
            if (Breath >= 100f) parts.Add(Lang.T("all of your breath"));
            else if (Breath > 0f) parts.Add(Lang.T("some breath"));
            if (Mending > 0) parts.Add(Lang.T("{0} hearts, one after the other", Mending));
            if (Tireless > 0f) parts.Add(Lang.T("no fatigue for {0:0} seconds", Tireless));
            if (Unseen > 0f) parts.Add(Lang.T("Umbers do not notice you for {0:0} minutes", Unseen / 60f));
            return string.Join(", ", parts);
        }
    }
}

/// <summary>Everything that can be carried.</summary>
public static class Items
{
    // [texts]
    public static readonly Item[] All =
    {
        // Arms and tools. The first two are there from the beginning.
        new("sword", "Sword & Shield", Shelf.Arms, "The shield is older than the sword. Both have been in the family longer than the house."),
        new("greatsword", "Greatsword", Shelf.Arms, "Too heavy for haste. Breaks old walls and shells of stone.", Tip: "Takes both hands. Its blows break cracked walls."),
        new("spear", "Spear", Shelf.Arms, "Keeps things at a distance. Thrown, it does not stop at the first thing it meets.", Tip: "It strikes far ahead. Thrown, it flies through everything in its line."),
        new("axe", "Axe & Shield", Shelf.Arms, "Parts ropes and roots, and always finds the way back to the hand.", Tip: "{throw_weapon} throws it, and {throw_weapon} again calls it back. That works with every blade now."),
        new("bow", "Bow", Shelf.Arms, "For all that is out of reach.", Tip: "Hold {block} to aim and {attack} to draw."),
        new("torch", "Torch", Shelf.Arms, "Pitch, cloth and ash wood. What comes at night does not like it.", Tip: "{torch} takes it out in place of the shield. Holding {block} stretches it out."),
        new("glider", "Glider", Shelf.Arms, "Sailcloth of the first warden. It remembers the wind.", Tip: "{jump} in the air opens it. Pull back to slow down."),

        // Food.
        new("apple", "Meadow Apple", Shelf.Provisions, "They fall when nobody is looking.", Hearts: 1),
        new("berries", "Thornberries", Shelf.Provisions, "Sour enough to wake the dead. One takes them for the road.", Hearts: 1, Breath: 40),
        new("bread", "Camp Bread", Shelf.Provisions, "Baked in the ashes. Keeps for weeks and tastes of smoke.", Hearts: 2),
        new("jerky", "Gnarl Jerky", Shelf.Provisions, "They hang it over their fires. Better not to ask what it was.", Hearts: 2),
        new("fish", "Smoked Fish", Shelf.Provisions, "From the lake, back when the ferry still ran on time.", Hearts: 3),
        new("honey", "Honeycomb", Shelf.Provisions, "Somebody paid for it with a swollen hand.", Hearts: 2, Breath: 100),
        // From the hunt. Raw it is only a makeshift: at a camp fire it becomes a meal.
        new("game", "Raw Game", Shelf.Provisions, "It keeps you alive. A fire would make it a meal.", Hearts: 1),
        new("rawfish", "Raw Fish", Shelf.Provisions, "It looks at you. Over a fire it would not.", Hearts: 1),
        new("roast", "Roast", Shelf.Provisions, "Crisp outside, and everybody within a mile knows where you are.", Hearts: 4, Breath: 50),
        // Remedies.
        new("sunwort", "Sunwort", Shelf.Provisions, "Grows where the first light falls. Chewed slowly, it closes wounds.", Mending: 4),
        new("ringcap", "Ring Cap", Shelf.Provisions, "The ring round its hat is a warning, or a promise.", Breath: 100, Tireless: 30),
        new("nightbulb", "Night Bulb", Shelf.Provisions, "It was growing inside an Umber. For a while the ground takes you for one of its own.", Unseen: 120),

        // Things with a purpose.
        new("den_key", "Bent Key", Shelf.Keepsakes, "The Gnarls had no use for it. The tag says: Pilgrims' rest."),
        new("yard_key", "Yard Key", Shelf.Keepsakes, "It belongs to the coffer in the yard."),
        new("shard_1", "Piece of Plaster", Shelf.Keepsakes, "Painted on one side: three lights, and something dark between them. It was struck off a wall behind falling water."),
        new("shard_2", "Piece of Plaster", Shelf.Keepsakes, "Painted on one side: two lights. The dark between them is larger. It was struck off a wall behind falling water."),
        new("shard_3", "Piece of Plaster", Shelf.Keepsakes, "Painted on one side: one light, and hardly any wall left around the dark. It was struck off a wall behind falling water."),

        new("hide", "Good Hide", Shelf.Keepsakes, "Four of them make a pocket for the satchel, given a camp fire and some patience."),

        // From the giants of the open land.
        new("barrow_twig", "Twig from a Hill", Shelf.Keepsakes, "It grew on Old Barrowback. It is still green, and leans to where he went."),
        new("weft_silk", "Spool of Silk", Shelf.Keepsakes, "Mother Weft's last thread. It holds more than a rope, and it is never quite still."),
        new("harbour_lamp", "Harbour Lamp", Shelf.Keepsakes, "It hung in the wreck on the Harbourmaster's back. Somebody had kept it filled."),
        new("ninth_chip", "Chip of the Ninth Stone", Shelf.Keepsakes, "Whoever counts the splinters of it gets a different number every time."),
        new("skarn_tooth", "Tooth of Skarn", Shelf.Keepsakes, "Warm in the hand, even in the snow. Especially there."),
        new("gale_feather", "Galewing's Feather", Shelf.Keepsakes, "Longer than an arm. When it stirs, there will be wind."),

        // For good.
        new("heart_vessel", "Heart Vessel", Shelf.Treasures, "You can bear one more wound."),
        new("breath_vessel", "Breath Vessel", Shelf.Treasures, "Your stamina runs deeper."),
        new("pocket", "Sewn-on Pocket", Shelf.Treasures, "Two more kinds of provisions fit into the satchel."),
    };
    // [/texts]

    private static readonly Dictionary<string, Item> ById = new();
    static Items() { foreach (var item in All) ById[item.Id] = item; }
    public static Item Of(string id) => ById[id];
    public static bool Exists(string id) => ById.ContainsKey(id);
}
