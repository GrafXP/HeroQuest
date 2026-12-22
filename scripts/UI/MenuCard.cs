using Godot;
using HeroQuest.Audio;

namespace HeroQuest.UI;

/// <summary>A choice in a menu, drawn like the rest of the HUD. Mouse, keyboard and gamepad share one highlight.</summary>
public partial class MenuCard : Button
{
    public string Title = "", Line = "";
    private static readonly Color Ink = new("172435"), Gold = new("ffe2a1"), Jade = new("60f5d2");
    private float _lit;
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
        float before = _lit;
        _lit = Mathf.MoveToward(_lit, HasFocus() ? 1f : 0f, (float)delta * 7f);
        if (!Mathf.IsEqualApprox(before, _lit)) QueueRedraw();
    }

    public override void _Draw()
    {
        var font = ThemeDB.FallbackFont;
        float shift = 10f * _lit;
        var r = new Rect2(shift, 0, Size.X - 10f, Size.Y);
        DrawRect(r, new Color(Ink, Mathf.Lerp(.62f, .9f, _lit)));
        DrawRect(new Rect2(r.Position, new Vector2(Mathf.Lerp(2f, 5f, _lit), r.Size.Y)), new Color(Gold, Mathf.Lerp(.5f, 1f, _lit)));
        DrawLine(r.Position, r.Position + Vector2.Right * r.Size.X * Mathf.Lerp(.35f, 1f, _lit), new Color(Gold, Mathf.Lerp(.4f, 1f, _lit)), 1.5f, true);
        var c = r.Position + new Vector2(36, r.Size.Y / 2f);
        Diamond(c, 13, new Color(Gold, .5f + .5f * _lit));
        Diamond(c, 10.5f, Ink);
        if (_lit > .01f) Diamond(c, 7.5f * _lit, Jade);
        float y = Line == "" ? r.Size.Y / 2f + 8f : 38f;
        DrawString(font, r.Position + new Vector2(66, y), Title, HorizontalAlignment.Left, -1, 25, new Color(Gold, .82f + .18f * _lit));
        if (Line != "") DrawString(font, r.Position + new Vector2(66, 64), Line, HorizontalAlignment.Left, -1, 15, new Color(.86f, .95f, .95f, .72f + .28f * _lit));
    }

    private void Diamond(Vector2 c, float r, Color color) =>
        DrawColoredPolygon(new[] { c + Vector2.Up * r, c + Vector2.Right * r * .79f, c + Vector2.Down * r, c + Vector2.Left * r * .79f }, color);
}
