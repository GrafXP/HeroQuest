using System;
using System.Collections.Generic;
using Godot;

namespace HeroQuest.Core;

/// <summary>
/// What the hero has found out: places that have been seen, land that has been walked, and every text that has been read.
/// The map and the log show it (scripts/UI/TravelBook.cs). Journal keeps it on the disk during a journey, like GameState.
/// </summary>
public static class Chronicle
{
    /// <summary>A place that has been seen. Its name and kind stand in World.Island.Atlas under the same id.</summary>
    public sealed class Find { public string Id = ""; public float X, Y, Z; }

    /// <summary>
    /// A text that has been read, in English, so that it follows the language. Chapter is the title of the dungeon, the
    /// trail or the region where that was, Spot the id of the place beside it, or "". Head is the title of a card.
    /// </summary>
    public sealed class Word { public string Chapter = "", Spot = "", Head = "", Text = ""; }

    /// <summary>The walked land is kept in squares of this many metres. They reach as far out to sea as the picture of the map.</summary>
    public const int Cell = 20, Columns = 66, Rows = 56, Margin = 60;

    public static readonly List<Find> Found = new();
    public static readonly List<Word> Words = new();
    public static readonly bool[] Walked = new bool[Columns * Rows];
    /// <summary>Places that have just been found, for the display. It takes them from here.</summary>
    public static readonly Queue<string> News = new();

    public static Find At(string id) => Found.Find(f => f.Id == id);
    public static bool Knows(string id) => At(id) != null;

    /// <summary>A place has been seen. aloud: tell the player. Returns false when it was known already.</summary>
    public static bool Discover(string id, Vector3 at, bool aloud = true)
    {
        // The ground may have been changed since: the newest position counts.
        if (At(id) is { } known)
        {
            (known.X, known.Y, known.Z) = (at.X, at.Y, at.Z);
            return false;
        }
        Found.Add(new Find { Id = id, X = at.X, Y = at.Y, Z = at.Z });
        Walk(at, 45f);
        if (aloud) News.Enqueue(id);
        Journal.Soon();
        return true;
    }

    /// <summary>The hero has been here, and has seen the land around.</summary>
    public static void Walk(Vector3 at, float reach = 75f)
    {
        float x = (at.X + Margin) / Cell - .5f, z = (at.Z + Margin) / Cell - .5f, r = reach / Cell;
        for (int j = Math.Max(0, Mathf.CeilToInt(z - r)); j <= Math.Min(Rows - 1, Mathf.FloorToInt(z + r)); j++)
            for (int i = Math.Max(0, Mathf.CeilToInt(x - r)); i <= Math.Min(Columns - 1, Mathf.FloorToInt(x + r)); i++)
                if ((i - x) * (i - x) + (j - z) * (j - z) <= r * r) Walked[j * Columns + i] = true;
    }

    /// <summary>Something has been read. The same text at the same place is only written down once.</summary>
    public static void Write(string chapter, string spot, string text, string head = "")
    {
        if (string.IsNullOrEmpty(chapter) || string.IsNullOrEmpty(text) || Words.Exists(w => w.Text == text && w.Chapter == chapter && w.Head == head)) return;
        Words.Add(new Word { Chapter = chapter, Spot = spot, Head = head, Text = text });
    }

    public static void Clear()
    {
        Found.Clear();
        Words.Clear();
        News.Clear();
        Array.Clear(Walked);
    }

    internal static void Pack(Journal.Page page)
    {
        var bits = new byte[(Walked.Length + 7) / 8];
        for (int i = 0; i < Walked.Length; i++) if (Walked[i]) bits[i / 8] |= (byte)(1 << i % 8);
        (page.Found, page.Words, page.Walked) = (Found, Words, Convert.ToBase64String(bits));
    }

    internal static void Unpack(Journal.Page page)
    {
        Clear();
        Found.AddRange(page.Found);
        Words.AddRange(page.Words);
        var bits = new byte[(Walked.Length + 7) / 8];
        // A map of another size, or none at all, begins anew.
        if (!Convert.TryFromBase64String(page.Walked, bits, out int n) || n != bits.Length) return;
        for (int i = 0; i < Walked.Length; i++) Walked[i] = (bits[i / 8] & 1 << i % 8) != 0;
    }
}
