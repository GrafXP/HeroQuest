using System.IO;
using Godot;
using HeroQuest.Core;

namespace HeroQuest.Audio;

/// <summary>How loud the player wants it, in steps from 0 to 10. Ten is the mix of default_bus_layout.tres.</summary>
public static class Loudness
{
    public const int Most = 10;
    /// <summary>The bus "World" is missing on purpose: the satchel turns that one down and up again.</summary>
    public static readonly (string Name, string[] Buses)[] Groups =
    {
        ("Everything", new[] { "Master" }), ("Music", new[] { "Music" }), ("Sounds", new[] { "Sfx", "Ambience", "Interface" }),
    };
    private static readonly int[] Steps = { Most, Most, Most };
    /// <summary>Decibels of every bus as the layout has them.</summary>
    private static float[] _mix;

    private static string File => Path.Combine(Journal.Folder, "settings.cfg");

    public static int Of(int group) => Steps[group];

    public static void Set(int group, int step)
    {
        Steps[group] = Mathf.Clamp(step, 0, Most);
        Apply(group);
    }

    /// <summary>Called once, before the first sound.</summary>
    public static void Load()
    {
        var file = new ConfigFile();
        if (file.Load(File) != Error.Ok) return;
        for (int i = 0; i < Groups.Length; i++) Set(i, file.GetValue("sound", Groups[i].Name, Most).AsInt32());
    }

    public static void Save()
    {
        var file = new ConfigFile();
        for (int i = 0; i < Groups.Length; i++) file.SetValue("sound", Groups[i].Name, Steps[i]);
        DirAccess.MakeDirRecursiveAbsolute(Journal.Folder);
        if (file.Save(File) is not Error.Ok and var error) GD.PushError($"The settings could not be saved: {error}");
    }

    private static void Apply(int group)
    {
        if (_mix == null)
        {
            _mix = new float[AudioServer.BusCount];
            for (int i = 0; i < _mix.Length; i++) _mix[i] = AudioServer.GetBusVolumeDb(i);
        }
        // Squared, so that every step sounds like one: half way is a quarter of the amplitude.
        float share = Steps[group] / (float)Most;
        foreach (string name in Groups[group].Buses)
        {
            int bus = AudioServer.GetBusIndex(name);
            if (bus < 0) continue;
            AudioServer.SetBusMute(bus, Steps[group] == 0);
            AudioServer.SetBusVolumeDb(bus, _mix[bus] + Mathf.LinearToDb(Mathf.Max(share * share, .0001f)));
        }
    }
}
