using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace HeroQuest.Core;

/// <summary>
/// The languages of the game. The English text in the code is the key, and locale/xx.po holds what it is in language
/// xx. Whatever has no translation stays English. A new file in that folder is a new language in the settings; nothing
/// has to be changed here. tools/texts.py collects the texts and checks the files. See "Languages" in the README.
/// </summary>
public static class Lang
{
    public const string English = "en", Folder = "res://locale";

    /// <summary>All there are, English first.</summary>
    public static readonly List<string> All = new() { English };
    public static string Now { get; private set; } = English;
    private static readonly Dictionary<string, string> Names = new() { [English] = "English" };
    /// <summary>Translations that were asked for. The HUD asks for the same ones in every frame.</summary>
    private static readonly Dictionary<string, string> Known = new();
    private static readonly List<Translation> Files = new();

    /// <summary>Called once, before the first text is shown.</summary>
    public static void Load()
    {
        foreach (string file in ResourceLoader.ListDirectory(Folder).Where(f => f.EndsWith(".po")).Order())
        {
            if (GD.Load<Translation>($"{Folder}/{file}") is not { } words) continue;
            words.Locale = file[..^3];
            TranslationServer.AddTranslation(words);
            All.Add(words.Locale);
            Files.Add(words);
            Names[words.Locale] = words.GetMessage(Key("English"));
        }
        string wanted = Settings.Flag("lang") ?? (Settings.Testing ? English : Settings.Get("game", "language", OS.GetLocaleLanguage()).AsString());
        Speak(wanted);
    }

    /// <summary>Changes the language at once. Everything that is drawn from now on is in the new one.</summary>
    public static void Speak(string language)
    {
        Now = All.Contains(language) ? language : English;
        Known.Clear();
        TranslationServer.SetLocale(Now);
    }

    /// <summary>
    /// The game still says this. Texts are written down in English, and a journey can hold some that have been put into other words
    /// since. The translations know every text of today.
    /// </summary>
    public static bool Says(string text) => Files.Count == 0 || Files.Exists(words => words.GetMessage(text) != "");

    /// <summary>What a language calls itself: every file translates the word "English" with its own name.</summary>
    public static string NameOf(string language) => Names[language];

    /// <summary>The text in the language of the player.</summary>
    public static string T(string text)
    {
        if (string.IsNullOrEmpty(text) || Now == English) return text;
        if (Known.TryGetValue(text, out string said)) return said;
        return Known[text] = TranslationServer.Translate(text);
    }

    /// <summary>A text with parts in it: T("Take   {0}", name). The parts are not translated here.</summary>
    public static string T(string text, params object[] parts)
    {
        try { return string.Format(T(text), parts); }
        catch (FormatException)
        {
            GD.PushWarning($"The {Now} translation of \"{text}\" has other parts than the text.");
            return string.Format(text, parts);
        }
    }

    /// <summary>One or many of something. {0} is the number.</summary>
    public static string N(string one, string many, int n) =>
        string.Format(Now == English ? n == 1 ? one : many : TranslationServer.TranslatePlural(one, many, n), n);

    /// <summary>The same as T, with the names of the buttons in it: "{use}   go on".</summary>
    public static string K(string text) => Keys.Fill(T(text));

    /// <summary>Marks a text that is translated later, where it is shown. tools/texts.py looks for it.</summary>
    public static string Key(string text) => text;
}
