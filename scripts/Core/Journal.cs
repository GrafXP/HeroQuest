using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Godot;

namespace HeroQuest.Core;

/// <summary>
/// The saved journeys. There is room for several, side by side, each in files of its own. The one that is being played is
/// kept without being asked: at every fire, with every find, every few seconds on the way, and when the hero leaves; the
/// others are never touched. It holds GameState and the satchel. Visits to the test area and to the fully equipped island are
/// never written down.
/// </summary>
public static class Journal
{
    /// <summary>Everything that is written down. A field that is missing in an older file keeps its value from here.</summary>
    public sealed class Page
    {
        public int Version = Current;
        /// <summary>Where it has been read from. The place of the file says it, not the file.</summary>
        [JsonIgnore] public int Slot;
        public int Day;
        public float Hour = 9f;
        /// <summary>The region or the dungeon where the hero is.</summary>
        public string Place = "";
        /// <summary>The last fire on the island, in metres, and the view. Used when Scene does not help.</summary>
        public float X, Y, Z, Yaw;
        /// <summary>Where the hero stands (see Whereabouts): the scene, and x, y, z in metres. At and Back also have the view.</summary>
        public string Scene = "";
        public float[] At = { }, Firm = { }, Back = { };
        public int BonusHearts, Weapon, Arrows, Beaten;
        public float BonusStamina;
        public string[] Gear = { "sword" }, Known = { }, Done = { }, Met = { };
        public List<Satchel.Slot> Food = new(), Kept = new();
        public string Quick = "";
        public Dictionary<string, float> Taken = new();
        /// <summary>Machines that were left in the middle of a puzzle.</summary>
        public Dictionary<string, string> Left = new();
        /// <summary>The map and the log, see Chronicle.</summary>
        public List<Chronicle.Find> Found = new();
        public List<Chronicle.Word> Words = new();
        public string Walked = "";

        /// <summary>For the menu.</summary>
        public string Line => GameState.Line(Day, Hour, Place);
    }

    /// <summary>Raise it when old files can no longer be read.</summary>
    private const int Current = 1;
    private static readonly JsonSerializerOptions Form = new() { IncludeFields = true, IgnoreReadOnlyProperties = true, WriteIndented = true };
    private static string _folder;
    private static bool _due;
    /// <summary>The entry that is on its way to the disk. They go there one after the other.</summary>
    private static Task<bool> _last = Task.FromResult(true);

    /// <summary>How many journeys there is room for.</summary>
    public const int Slots = 6;
    /// <summary>The journey that is being played, from 1 on. Only its files are ever written.</summary>
    public static int Slot { get; private set; } = 1;

    /// <summary>The first journey keeps the name from the time when there was only one.</summary>
    private static string Name(int slot) => slot == 1 ? "journey" : $"journey_{slot}";
    private static string Latest(int slot) => Path.Combine(Folder, Name(slot) + ".json");
    /// <summary>The one before it, in case the latest cannot be read.</summary>
    private static string Former(int slot) => Path.Combine(Folder, Name(slot) + ".old.json");

    /// <summary>
    /// Where journey and settings are kept: the user folder of the game, or the one named by "-- --saves=folder".
    /// Tests run as scripts and get an empty folder of their own, so they never touch the journey of the player.
    /// </summary>
    public static string Folder
    {
        get
        {
            if (_folder != null) return _folder;
            if (Settings.Flag("saves") is { } named) return _folder = named;
            if (!Settings.Testing) return _folder = ProjectSettings.GlobalizePath("user://");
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
            BonusHearts = GameState.BonusHearts, BonusStamina = GameState.BonusStamina, Weapon = GameState.Weapon, Arrows = GameState.Arrows, Beaten = GameState.Beaten,
            Done = GameState.Done.ToArray(), Met = GameState.Met.ToArray(), Taken = GameState.Taken, Left = GameState.Left,
        };
        if (GameState.Here is { } here)
            (page.Scene, page.At, page.Firm, page.Back) = (here.Scene, Row(here.At, here.Yaw), Row(here.Firm), Row(here.Back, here.BackYaw));
        Satchel.Pack(page);
        Chronicle.Pack(page);
        // Everything the game goes on changing is read here, before the other thread takes over.
        byte[] text = JsonSerializer.SerializeToUtf8Bytes(page, Form);
        // The files as well: by the time they are written, another journey may have been opened.
        var (latest, former) = (Latest(Slot), Former(Slot));
        _last = _last.ContinueWith(_ => Store(text, latest, former), TaskScheduler.Default);
    }

    private static float[] Row(Vector3 at, float yaw = 0f) => new[] { at.X, at.Y, at.Z, yaw };
    private static Vector3 Spot(float[] row) => new(row[0], row[1], row[2]);

    private static bool Store(byte[] text, string latest, string former)
    {
        try
        {
            // First beside the old file and all the way onto the disk. Whenever the machine stops, one of them is whole.
            Directory.CreateDirectory(Path.GetDirectoryName(latest));
            string fresh = Path.ChangeExtension(latest, ".new.json");
            using (var file = new FileStream(fresh, FileMode.Create))
            {
                file.Write(text);
                file.Flush(true);
            }
            if (File.Exists(latest)) File.Replace(fresh, latest, former);
            else File.Move(fresh, latest);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushError($"The journey could not be saved: {e.Message}");
            return false;
        }
    }

    /// <summary>Nothing is kept here. A file that cannot be read still takes its place, so nobody writes over it.</summary>
    public static bool Free(int slot)
    {
        _last.Wait();
        return !File.Exists(Latest(slot)) && !File.Exists(Former(slot));
    }

    /// <summary>The first place where nothing is kept, or 0.</summary>
    public static int FirstFree()
    {
        for (int slot = 1; slot <= Slots; slot++) if (Free(slot)) return slot;
        return 0;
    }

    /// <summary>When this journey was played last.</summary>
    public static DateTime Played(int slot) => File.GetLastWriteTime(File.Exists(Latest(slot)) ? Latest(slot) : Former(slot));

    /// <summary>A new beginning in a free place.</summary>
    public static bool Begin(int slot)
    {
        if (!Free(slot)) return false;
        Slot = slot;
        GameState.Begin(false);
        return true;
    }

    /// <summary>The same journey once more, in a free place. The first one is only read. Returns false when it did not work.</summary>
    public static bool Copy(int from, int to)
    {
        if (!Free(to) || Read(from, out string file) == null) return false;
        return Try(() => File.Copy(file, Latest(to), false));
    }

    /// <summary>
    /// Makes the place free. The files are not lost: they go into the folder "removed", with the hour in their names.
    /// </summary>
    public static bool Remove(int slot)
    {
        _last.Wait();
        string bin = Path.Combine(Folder, "removed"), when = DateTime.Now.ToString("yyyy-MM-dd_HHmmss_fff", System.Globalization.CultureInfo.InvariantCulture);
        return Try(() =>
        {
            Directory.CreateDirectory(bin);
            foreach (string file in new[] { Former(slot), Latest(slot) })
                if (File.Exists(file)) File.Move(file, Path.Combine(bin, $"{when}_{Path.GetFileName(file)}"));
        });
    }

    private static bool Try(Action work)
    {
        try
        {
            work();
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushError($"The files of the journey: {e.Message}");
            return false;
        }
    }

    /// <summary>The journey that is saved here, or null.</summary>
    public static Page Read(int slot) => Read(slot, out _);

    private static Page Read(int slot, out string source)
    {
        _last.Wait();
        source = null;
        foreach (string file in new[] { Latest(slot), Former(slot) })
        {
            if (!File.Exists(file)) continue;
            try
            {
                if (JsonSerializer.Deserialize<Page>(File.ReadAllText(file), Form) is { Version: Current } page)
                {
                    (page.Slot, source) = (slot, file);
                    return page;
                }
                GD.PushWarning($"{file} comes from another version of the game.");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
                GD.PushWarning($"{file} cannot be read: {e.Message}");
            }
        }
        return null;
    }

    /// <summary>Goes on from this page. Returns the scene to open, or null: the last fire on the island.</summary>
    public static string Open(Page page)
    {
        Slot = page.Slot;
        GameState.Begin(false);
        (GameState.Day, GameState.Hour, GameState.Place) = (page.Day, page.Hour, page.Place);
        (GameState.Resume, GameState.Return) = ((new Vector3(page.X, page.Y, page.Z), page.Yaw), true);
        (GameState.BonusHearts, GameState.BonusStamina, GameState.Weapon, GameState.Arrows) = (page.BonusHearts, page.BonusStamina, page.Weapon, page.Arrows);
        GameState.Beaten = page.Beaten;
        GameState.Done.UnionWith(page.Done);
        GameState.Met.UnionWith(page.Met);
        foreach (var (key, when) in page.Taken) GameState.Taken[key] = when;
        foreach (var (key, how) in page.Left) GameState.Left[key] = how;
        Satchel.Unpack(page);
        Chronicle.Unpack(page);
        // Entries from before this was kept, and scenes that no longer exist, lead to the fire.
        bool known = page is { At.Length: 4, Firm.Length: 4, Back.Length: 4 } && page.Scene != "" && ResourceLoader.Exists(page.Scene);
        GameState.Here = known ? new Whereabouts(page.Scene, Spot(page.At), page.At[3], Spot(page.Firm), Spot(page.Back), page.Back[3]) : null;
        return GameState.Here?.Scene;
    }
}
