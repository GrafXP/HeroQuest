using Godot;
using HeroQuest.Core;

namespace HeroQuest.UI;

/// <summary>Esc or Start stops the game. From here the way leads back to the main menu. Whoever leaves takes the journey along.</summary>
public partial class PauseMenu : CanvasLayer
{
    public bool Open { get; private set; }
    private Control _screen;
    private MenuCard _first;

    public override void _Ready()
    {
        Layer = 15;
        ProcessMode = ProcessModeEnum.Always;
        AddChild(_screen = new Control { Visible = false });
        _screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color("172435", .62f) };
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _screen.AddChild(shade);
        var column = new VBoxContainer { AnchorLeft = .5f, AnchorRight = .5f, AnchorTop = .5f, AnchorBottom = .5f, OffsetLeft = -235, OffsetRight = 235, OffsetTop = -200, OffsetBottom = 200 };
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
        MenuCard settings = null;
        settings = Card("Settings", "Settings", () => SettingsPage.Open(column, settings));
        string kept = GameState.Journey ? Lang.Key("Your journey is saved") : "";
        Card("Menu", "Back to the main menu", Leave, kept);
        Card("Quit", "Quit", () => { Journal.Write(); GetTree().Quit(); }, kept);
    }

    public override void _Input(InputEvent e)
    {
        if (!e.IsActionPressed(GameInput.Pause) && !(Open && e.IsActionPressed("ui_cancel"))) return;
        Set(!Open);
        GetViewport().SetInputAsHandled();
    }

    private void Set(bool open)
    {
        Open = open;
        GetTree().Paused = open;
        _screen.Visible = open;
        if (open) _first.GrabFocus();
        if (DisplayServer.GetName() != "headless") Input.MouseMode = open ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
    }

    public override void _Notification(int what)
    {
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
