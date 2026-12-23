using Godot;
using HeroQuest.Core;
using HeroQuest.Player;
using HeroQuest.World;

namespace HeroQuest.UI;

/// <summary>Sitting down at a fire: until when? The game waits for the answer.</summary>
public partial class RestMenu : CanvasLayer
{
    /// <summary>Hours to choose from.</summary>
    public const float Morning = 6.5f, Noon = 12f, Evening = 19.5f;

    /// <summary>Hides for one pocket. Two can be sewn altogether.</summary>
    public const int Hides = 4;

    public PlayerController Hero;
    public Node3D Fire;

    public override void _Ready()
    {
        Layer = 14;
        ProcessMode = ProcessModeEnum.Always;
        var screen = new Control();
        AddChild(screen);
        screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color("172435", .38f) };
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        screen.AddChild(shade);
        var column = new VBoxContainer { AnchorLeft = .5f, AnchorRight = .5f, AnchorTop = .5f, AnchorBottom = .5f, OffsetLeft = -235, OffsetRight = 235, OffsetTop = -170, OffsetBottom = 170 };
        column.AddThemeConstantOverride("separation", 12);
        screen.AddChild(column);
        var title = new Label { Text = "Rest at the fire", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 38);
        title.AddThemeColorOverride("font_color", new Color("ffe2a1"));
        column.AddChild(title);
        MenuCard Card(string name, string text, System.Action act)
        {
            var card = new MenuCard { Name = name, Title = text };
            card.Pressed += act;
            column.AddChild(card);
            return card;
        }
        var first = Card("Morning", "Until morning", () => Rest(Morning));
        var noon = Card("Noon", "Until noon", () => Rest(Noon));
        var evening = Card("Evening", "Until evening", () => Rest(Evening));
        // What else a fire is good for.
        int raw = Satchel.Count("game") + Satchel.Count("rawfish"), sewn = GameState.Done.Contains("sewn_2") ? 2 : GameState.Done.Contains("sewn_1") ? 1 : 0, more = 0;
        if (raw > 0) { Card("Roast", Lang.T("Roast the catch   ({0})", raw), Roast); more++; }
        if (Satchel.Count("hide") >= Hides && sewn < 2) { Card("Sew", Lang.T("Sew a pocket   ({0} hides)", Hides), () => Sew(sewn + 1)); more++; }
        column.OffsetTop -= 34f * more;
        Card("GetUp", "Get up", Close);
        GetTree().Paused = true;
        // The next change of light is what one usually waits for.
        (GameState.Hour is > 19f or < 6f ? first : GameState.Hour < 11.5f ? noon : evening).GrabFocus();
        if (DisplayServer.GetName() != "headless") Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    public override void _Input(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel") && !e.IsActionPressed(GameInput.Pause)) return;
        GetViewport().SetInputAsHandled();
        Close();
    }

    private void Rest(float hour)
    {
        Close();
        Hero.RestUntil(hour, Fire);
    }

    /// <summary>Everything raw becomes a meal. What does not fit any more is eaten on the spot.</summary>
    private void Roast()
    {
        foreach (var (raw, done) in new[] { ("game", "roast"), ("rawfish", "fish") })
        {
            int n = Satchel.Count(raw);
            for (int i = 0; i < n; i++) Satchel.Remove(raw);
            if (n > 0 && Satchel.Add(done, n) < n) Hero.Heal(2);
        }
        Close();
        Audio.Sfx.Play("roast", Fire.GlobalPosition);
        Hero.Remark("That smells good.");
    }

    private void Sew(int which)
    {
        for (int i = 0; i < Hides; i++) Satchel.Remove("hide");
        GameState.Finish($"sewn_{which}");
        Close();
        Audio.Sfx.Play("skin", Fire.GlobalPosition);
        Hero.Find("pocket");
    }

    private void Close()
    {
        GetTree().Paused = false;
        if (DisplayServer.GetName() != "headless") Input.MouseMode = Input.MouseModeEnum.Captured;
        QueueFree();
    }

    public override void _ExitTree() => GetTree().Paused = false;
}
