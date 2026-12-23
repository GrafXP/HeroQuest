using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;

namespace HeroQuest.Core;

/// <summary>
/// The saved journey. There is one, and it is kept without being asked: at every fire, with every find, now and then
/// on the way, and when the hero leaves. It holds GameState and the satchel. Visits to the test area and to the fully
/// equipped island are never written down.
/// </summary>
public static class Journal
{
    /// <summary>Everything that is written down. A field that is missing in an older file keeps its value from here.</summary>
    public sealed class Page
    {
        public int Version = Current;
        public int Day;
        public float Hour = 9f;
        /// <summary>The last fire: the region it lies in, the spot in metres, and the view.</summary>
        public string Place = "";
        public float X, Y, Z, Yaw;
        public int BonusHearts, Weapon, Arrows;
        public float BonusStamina;
        public string[] Gear = { "sword" }, Known = { }, Done = { }, Met = { };
        public List<Satchel.Slot> Food = new(), Kept = new();
        public string Quick = "";
        public Dictionary<string, float> Taken = new();

        /// <summary>For the menu.</summary>
        public string Line => $"{GameState.Date(Day, Hour)}.   {Place}";
    }

    /// <summary>Raise it when old files can no longer be read.</summary>
    private const int Current = 1;
    private static readonly JsonSerializerOptions Form = new() { IncludeFields = true, IgnoreReadOnlyProperties = true, WriteIndented = true };
    private static string _folder;
    private static bool _due;
    /// <summary>The entry that is on its way to the disk. They go there one after the other.</summary>
    private static Task<bool> _last = Task.FromResult(true);

    private static string Latest => Path.Combine(Folder, "journey.json");
    /// <summary>The one before it, in case the latest cannot be read.</summary>
    private static string Former => Path.Combine(Folder, "journey.old.json");

    /// <summary>
    /// Where journey and settings are kept: the user folder of the game, or the one named by "-- --saves=folder".
    /// Tests run as scripts and get an empty folder of their own, so they never touch the journey of the player.
    /// </summary>
    public static string Folder
    {
        get
        {
            if (_folder != null) return _folder;
            const string flag = "--saves=";
            if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(flag)) is { } named) return _folder = named[flag.Length..];
            if (Engine.GetMainLoop().GetScript().VariantType == Variant.Type.Nil) return _folder = ProjectSettings.GlobalizePath("user://");
            _folder = Path.Combine(Path.GetTempPath(), "HeroQuest", $"test_{System.Environment.ProcessId}");
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            return _folder;
        }
    }

    /// <summary>
    /// Saves at the end of this frame, when everything that belongs to an event has happened. The disk may take longer
    /// than a frame, so nobody waits for it here.
    /// </summary>
    public static void Soon()
    {
        if (_due || !GameState.Journey) return;
        _due = true;
        Callable.From(Send).CallDeferred();
    }

    /// <summary>Saves and waits until it is done. Returns false when there is nothing to save or it did not work.</summary>
    public static bool Write()
    {
        Send();
        return GameState.Journey && GameState.Resume != null && _last.Result;
    }

    private static void Send()
    {
        _due = false;
        if (!GameState.Journey || GameState.Resume is not { } fire) return;
        var page = new Page
        {
            Day = GameState.Day, Hour = GameState.Hour, Place = GameState.Place, X = fire.At.X, Y = fire.At.Y, Z = fire.At.Z, Yaw = fire.Yaw,
            BonusHearts = GameState.BonusHearts, BonusStamina = GameState.BonusStamina, Weapon = GameState.Weapon, Arrows = GameState.Arrows,
            Done = GameState.Done.ToArray(), Met = GameState.Met.ToArray(), Taken = GameState.Taken,
        };
        Satchel.Pack(page);
        // Everything the game goes on changing is read here, before the other thread takes over.
        byte[] text = JsonSerializer.SerializeToUtf8Bytes(page, Form);
        string folder = Folder;
        _last = _last.ContinueWith(_ => Store(text, folder), TaskScheduler.Default);
    }

    private static bool Store(byte[] text, string folder)
    {
        try
        {
            // First beside the old file and all the way onto the disk. Whenever the machine stops, one of them is whole.
            Directory.CreateDirectory(folder);
            string fresh = Path.Combine(folder, "journey.new.json");
            using (var file = new FileStream(fresh, FileMode.Create))
            {
                file.Write(text);
                file.Flush(true);
            }
            if (File.Exists(Latest)) File.Replace(fresh, Latest, Former);
            else File.Move(fresh, Latest);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushError($"The journey could not be saved: {e.Message}");
            return false;
        }
    }

    /// <summary>The saved journey, or null.</summary>
    public static Page Read()
    {
        _last.Wait();
        foreach (string file in new[] { Latest, Former })
        {
            if (!File.Exists(file)) continue;
            try
            {
                if (JsonSerializer.Deserialize<Page>(File.ReadAllText(file), Form) is { Version: Current } page) return page;
                GD.PushWarning($"{file} comes from another version of the game.");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
                GD.PushWarning($"{file} cannot be read: {e.Message}");
            }
        }
        return null;
    }

    /// <summary>The next visit to the island goes on from this page.</summary>
    public static void Open(Page page)
    {
        GameState.Begin(false);
        (GameState.Day, GameState.Hour, GameState.Place) = (page.Day, page.Hour, page.Place);
        (GameState.Resume, GameState.Return) = ((new Vector3(page.X, page.Y, page.Z), page.Yaw), true);
        (GameState.BonusHearts, GameState.BonusStamina, GameState.Weapon, GameState.Arrows) = (page.BonusHearts, page.BonusStamina, page.Weapon, page.Arrows);
        GameState.Done.UnionWith(page.Done);
        GameState.Met.UnionWith(page.Met);
        foreach (var (key, when) in page.Taken) GameState.Taken[key] = when;
        Satchel.Unpack(page);
    }
}
