using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;

namespace HeroQuest.UI;

/// <summary>Volume and language. It takes the place of the menu it is opened from, and gives it back.</summary>
public partial class SettingsPage : VBoxContainer
{
    private Control _menu, _back;

    /// <param name="menu">The column of cards that makes room.</param>
    /// <param name="back">The card that is chosen again afterwards.</param>
    public static void Open(Control menu, Control back)
    {
        var page = new SettingsPage { Name = "SettingsPage", _menu = menu, _back = back };
        foreach (var side in new[] { Side.Left, Side.Top, Side.Right, Side.Bottom })
        {
            page.SetAnchor(side, menu.GetAnchor(side), true);
            page.SetOffset(side, menu.GetOffset(side));
        }
        menu.Visible = false;
        menu.AddSibling(page);
    }

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 12);
        var title = new Label { Text = "Settings", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 44);
        title.AddThemeColorOverride("font_color", new Color("ffe2a1"));
        AddChild(title);
        for (int i = 0; i < Loudness.Groups.Length; i++)
        {
            int group = i;
            var dial = new MenuDial { Name = Loudness.Groups[i].Name, Title = Loudness.Groups[i].Name, Value = Loudness.Of(i) };
            dial.Changed += step =>
            {
                Loudness.Set(group, step);
                // Something to judge it by.
                if (Loudness.Groups[group].Name == "Music") Music.Sample();
                else Sfx.Ui("item_take");
            };
            AddChild(dial);
            if (i == 0) Callable.From(dial.GrabFocus).CallDeferred();
        }
        var language = new MenuChoice { Name = "Language", Title = "Language", Options = Lang.All.ConvertAll(Lang.NameOf), Value = Lang.All.IndexOf(Lang.Now) };
        language.Changed += which =>
        {
            Lang.Speak(Lang.All[which]);
            Settings.Set("game", "language", Lang.Now);
            Sfx.Ui("page_turn");
        };
        AddChild(language);
        var back = new MenuCard { Name = "Back", Title = "Back" };
        back.Pressed += Close;
        AddChild(back);
        // The pause holds the music as well, and then nobody could hear what the dials do.
        Sfx.InventoryMix(true, 0f);
    }

    public override void _Input(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel") && !e.IsActionPressed(GameInput.Pause)) return;
        GetViewport().SetInputAsHandled();
        Close();
    }

    private void Close()
    {
        if (IsQueuedForDeletion()) return;
        _menu.Visible = true;
        _back.GrabFocus();
        QueueFree();
    }

    public override void _ExitTree()
    {
        Sfx.InventoryMix(false);
        Settings.Save();
    }
}
