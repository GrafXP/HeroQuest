using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;

namespace HeroQuest.UI;

/// <summary>
/// A choice in a menu, drawn like the rest of the HUD. Mouse, keyboard and gamepad share one highlight. Title and Line
/// are English and get translated when the card is drawn, so it follows a change of language by itself.
/// </summary>
public partial class MenuCard : Button
{
    public string Title = "", Line = "";
    protected static readonly Color Ink = new("172435"), Gold = new("ffe2a1"), Jade = new("60f5d2");
    /// <summary>0 to 1 while the card is chosen.</summary>
    protected float Lit { get; private set; }
    /// <summary>One for all cards: hundreds of small ones could still be waiting for .NET when the game ends, and that crashed it.</summary>
    internal static readonly StyleBoxEmpty Bare = new();

    public MenuCard()
    {
        Flat = true;
        FocusMode = FocusModeEnum.All;
        foreach (string look in new[] { "normal", "hover", "pressed", "focus", "disabled", "hover_pressed" }) AddThemeStyleboxOverride(look, Bare);
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        CustomMinimumSize = new Vector2(470, Line == "" ? 54 : 88);
        MouseEntered += () => { if (!Disabled) GrabFocus(); };
        FocusEntered += () => Sfx.Ui("lock_on");
    }

    public override void _Process(double delta)
    {
        float before = Lit;
        Lit = Mathf.MoveToward(Lit, HasFocus() ? 1f : 0f, (float)delta * 7f);
        if (!Mathf.IsEqualApprox(before, Lit)) QueueRedraw();
    }

    /// <summary>Another line below the title. The card has to have one from the start.</summary>
    public void Say(string line)
    {
        Line = line;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var font = ThemeDB.FallbackFont;
        float shift = 10f * Lit;
        var r = new Rect2(shift, 0, Size.X - 10f, Size.Y);
        DrawRect(r, new Color(Ink, Mathf.Lerp(.62f, .9f, Lit)));
        DrawRect(new Rect2(r.Position, new Vector2(Mathf.Lerp(2f, 5f, Lit), r.Size.Y)), new Color(Gold, Mathf.Lerp(.5f, 1f, Lit)));
        DrawLine(r.Position, r.Position + Vector2.Right * r.Size.X * Mathf.Lerp(.35f, 1f, Lit), new Color(Gold, Mathf.Lerp(.4f, 1f, Lit)), 1.5f, true);
        string title = Lang.T(Title), line = Lang.T(Line);
        var c = r.Position + new Vector2(36, r.Size.Y / 2f);
        Diamond(c, 13, new Color(Gold, .5f + .5f * Lit));
        Diamond(c, 10.5f, Ink);
        if (Lit > .01f) Diamond(c, 7.5f * Lit, Jade);
        float y = Line == "" ? r.Size.Y / 2f + 8f : 38f;
        DrawString(font, r.Position + new Vector2(66, y), title, HorizontalAlignment.Left, -1, Fitting(font, title, 25, Room), new Color(Gold, .82f + .18f * Lit));
        if (Line != "") DrawString(font, r.Position + new Vector2(66, 64), line, HorizontalAlignment.Left, -1, Fitting(font, line, 15, r.Size.X - 78f), new Color(.86f, .95f, .95f, .72f + .28f * Lit));
    }

    /// <summary>Pixels for the title.</summary>
    protected virtual float Room => Size.X - 88f;

    /// <summary>The largest size, up to the one that is wanted, at which the text fits. Other languages need more room.</summary>
    private static int Fitting(Font font, string text, int size, float room)
    {
        while (size > 11 && font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X > room) size--;
        return size;
    }

    private void Diamond(Vector2 c, float r, Color color) =>
        DrawColoredPolygon(new[] { c + Vector2.Up * r, c + Vector2.Right * r * .79f, c + Vector2.Down * r, c + Vector2.Left * r * .79f }, color);
}
