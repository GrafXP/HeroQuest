using System.IO;
using System.Linq;
using Godot;

namespace HeroQuest.Core;

/// <summary>What the player has chosen for all journeys: the volume and the language. Kept in settings.cfg beside the journey.</summary>
public static class Settings
{
    private static ConfigFile _file;
    private static string File => Path.Combine(Journal.Folder, "settings.cfg");

    /// <summary>The game runs as a script: a test. Tests start in English and with files of their own.</summary>
    public static bool Testing => Engine.GetMainLoop().GetScript().VariantType != Variant.Type.Nil;

    /// <summary>The value of "-- --name=value" on the command line, or null.</summary>
    public static string Flag(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];

    private static ConfigFile Loaded
    {
        get
        {
            // A missing or broken file leaves everything at its default.
            if (_file == null) (_file = new ConfigFile()).Load(File);
            return _file;
        }
    }

    public static Variant Get(string section, string key, Variant otherwise) => Loaded.GetValue(section, key, otherwise);
    public static void Set(string section, string key, Variant value) => Loaded.SetValue(section, key, value);

    public static void Save()
    {
        DirAccess.MakeDirRecursiveAbsolute(Journal.Folder);
        if (Loaded.Save(File) is not Error.Ok and var error) GD.PushError($"The settings could not be saved: {error}");
    }
}
