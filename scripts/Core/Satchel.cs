using System.Collections.Generic;
using System.Linq;

namespace HeroQuest.Core;

/// <summary>
/// What the hero carries. Only provisions need room: a few kinds, five of each. Nothing else can be lost.
/// Journal keeps it on the disk during a journey, like GameState.
/// </summary>
public static class Satchel
{
    public sealed class Slot { public string Id; public int Count; }

    public const int Stack = 5, Pockets = 6;

    /// <summary>Kinds of provisions that fit in.</summary>
    public static int Room => Pockets + 2 * Count("pocket");
    public static readonly List<Slot> Food = new();
    /// <summary>Keepsakes and treasures, in the order in which they were found.</summary>
    public static readonly List<Slot> Kept = new();
    private static readonly HashSet<string> Gear = new();
    /// <summary>The provision at hand: one key eats it.</summary>
    public static string Quick = "";
    /// <summary>What has just gone in (or out, below zero), for the display. It takes them from here.</summary>
    public static readonly Queue<(string Id, int Count)> News = new();
    /// <summary>Provisions the hero has held in the hand before. The first of each kind is worth a word.</summary>
    public static readonly HashSet<string> Known = new();

    static Satchel() => Fill();

    /// <summary>All arms and tools. The test area and the tests work with these.</summary>
    public static void Fill()
    {
        Clear();
        foreach (var item in Items.All) if (item.Shelf == Shelf.Arms) Gear.Add(item.Id);
    }

    /// <summary>The beginning of a journey: sword and shield.</summary>
    public static void Empty()
    {
        Clear();
        Gear.Add("sword");
    }

    internal static void Pack(Journal.Page page) => (page.Gear, page.Known, page.Food, page.Kept, page.Quick) = (Gear.ToArray(), Known.ToArray(), Food, Kept, Quick);

    /// <summary>Things that no longer exist in the game are left out.</summary>
    internal static void Unpack(Journal.Page page)
    {
        Clear();
        Gear.UnionWith(page.Gear.Where(Items.Exists));
        Known.UnionWith(page.Known);
        Food.AddRange(page.Food.Where(s => Items.Exists(s.Id)));
        Kept.AddRange(page.Kept.Where(s => Items.Exists(s.Id)));
        Quick = Count(page.Quick) > 0 ? page.Quick : Food.Count > 0 ? Food[0].Id : "";
    }

    private static void Clear()
    {
        Food.Clear();
        Kept.Clear();
        Gear.Clear();
        News.Clear();
        Known.Clear();
        Quick = "";
    }

    public static bool Has(string id) => Gear.Contains(id) || Count(id) > 0;

    public static int Count(string id)
    {
        int n = 0;
        foreach (var slot in Food) if (slot.Id == id) n += slot.Count;
        foreach (var slot in Kept) if (slot.Id == id) n += slot.Count;
        return n;
    }

    public static bool Fits(string id) => !Items.Of(id).Edible || Food.Count < Room && Count(id) == 0 || Count(id) is > 0 and < Stack;

    /// <summary>Returns how many went in.</summary>
    public static int Add(string id, int count = 1)
    {
        var item = Items.Of(id);
        if (item.Shelf == Shelf.Arms)
        {
            if (!Gear.Add(id)) return 0;
            News.Enqueue((id, 1));
            return 1;
        }
        var shelf = item.Edible ? Food : Kept;
        if (!Fits(id)) return 0;
        var slot = shelf.Find(s => s.Id == id);
        if (slot == null) shelf.Add(slot = new Slot { Id = id });
        int added = item.Edible ? System.Math.Min(count, Stack - slot.Count) : count;
        slot.Count += added;
        if (item.Edible && Count(Quick) == 0) Quick = id;
        News.Enqueue((id, added));
        return added;
    }

    /// <summary>A tool that was only borrowed goes back to its owner.</summary>
    public static void HandBack(string id)
    {
        if (Gear.Remove(id) && Items.Of(id).Shelf == Shelf.Arms) GameState.Weapon = 0;
    }

    /// <summary>Takes one out. Returns false when there is none.</summary>
    public static bool Remove(string id)
    {
        foreach (var shelf in new[] { Food, Kept })
        {
            var slot = shelf.Find(s => s.Id == id);
            if (slot == null) continue;
            if (--slot.Count == 0) shelf.Remove(slot);
            // Reach for the next best thing when the last one is gone.
            if (Count(Quick) == 0) Quick = Food.Count > 0 ? Food[0].Id : "";
            return true;
        }
        return false;
    }
}
