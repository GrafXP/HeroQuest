using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;

namespace HeroQuest.UI;

/// <summary>
/// Esc or Start stops the game. Here a journey can be saved, which F5 does as well without the pause, and from here the
/// way leads back to the main menu. Whoever leaves takes the journey along.
/// </summary>
public partial class PauseMenu : CanvasLayer
{
    public bool Open { get; private set; }
    private Control _screen;
    private MenuCard _first, _save;
    /// <summary>Which of the journeys this is, so that nobody plays on in the wrong one.</summary>
    private static string BySelf => Lang.T("Journey {0}.   It also saves itself as you play", Journal.Slot);

    public override void _Ready()
    {
        Layer = 15;
        ProcessMode = ProcessModeEnum.Always;
        AddChild(_screen = new Control { Visible = false });
        _screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color("172435", .62f) };
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _screen.AddChild(shade);
        var column = new VBoxContainer { AnchorLeft = .5f, AnchorRight = .5f, AnchorTop = .5f, AnchorBottom = .5f, OffsetLeft = -235, OffsetRight = 235, OffsetTop = -200, OffsetBottom = 200, GrowVertical = Control.GrowDirection.Both };
        column.AddThemeConstantOverride("separation", 12);
        _screen.AddChild(column);
        var title = new Label { Text = "Pause", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 44);
        title.AddThemeColorOverride("font_color", new Color("ffe2a1"));
        column.AddChild(title);
        MenuCard Card(string name, string text, System.Action act, string line = "")
        {
            var card = new MenuCard { Name = name, Title = text, Line = line };
            card.Pressed += act;
            column.AddChild(card);
            return card;
        }
        _first = Card("Continue", "Continue", () => Set(false));
        if (GameState.Journey)
        {
            _save = Card("Save", "Save", () => _save.Say(Save()), BySelf);
            // The journey goes on wherever it stopped, so there has to be a way out for whoever is stuck.
            if (DungeonDirector.Any(this) != null) Card("Entrance", "Back to the entrance", Return, Lang.Key("What you have solved stays solved"));
        }
        MenuCard settings = null;
        settings = Card("Settings", "Settings", () => SettingsPage.Open(column, settings));
        string kept = GameState.Journey ? Lang.Key("Your journey is saved") : "";
        Card("Menu", "Back to the main menu", Leave, kept);
        Card("Quit", "Quit", () => { Journal.Write(); GetTree().Quit(); }, kept);
    }

    public override void _Input(InputEvent e)
    {
        if (e.IsActionPressed(GameInput.Save))
        {
            string said = GameState.Journey ? Save() : Lang.T("Only a journey can be saved.");
            if (Open) _save?.Say(said);
            else DungeonDirector.Hero(this)?.Remark(said);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (!e.IsActionPressed(GameInput.Pause) && !(Open && e.IsActionPressed("ui_cancel"))) return;
        // Something else has stopped the game already: the satchel, the travel book. The key closes that, and does not open this over it.
        if (!Open && GetTree().Paused) return;
        Set(!Open);
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Saves at once and tells how it went.</summary>
    private static string Save() => Journal.Write()
        ? Lang.T("Saved:   {0}", GameState.Line(GameState.Day, GameState.Hour, GameState.Place))
        : Lang.T("That did not work. Is the disk full?");

    /// <summary>The dungeon once more from its door, with everything that has been done in it.</summary>
    private void Return()
    {
        Set(false);
        Engine.TimeScale = 1;
        (GameState.Here, GameState.Arrival, GameState.Return) = (null, null, false);
        GetTree().ReloadCurrentScene();
    }

    private void Set(bool open)
    {
        if (open) _save?.Say(BySelf);
        Open = open;
        GetTree().Paused = open;
        _screen.Visible = open;
        if (open) _first.GrabFocus();
        if (DisplayServer.GetName() != "headless") Input.MouseMode = open ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
    }

    public override void _Notification(int what)
    {
        // The language has been changed on the page with the settings.
        if (what == NotificationTranslationChanged) _save?.Say(BySelf);
        // The cross of the window, or Alt and F4.
        if (what == NotificationWMCloseRequest) Journal.Write();
    }

    private void Leave()
    {
        Journal.Write();
        Set(false);
        Engine.TimeScale = 1;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        GetTree().ChangeSceneToFile(MainMenu.Scene);
    }

    public override void _ExitTree()
    {
        if (Open) GetTree().Paused = false;
    }
}
