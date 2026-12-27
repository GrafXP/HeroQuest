using System.Collections.Generic;
using Godot;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>Dungeon overlay in the style of the main HUD: title cards, tablet text, the two breaths and the boss bar.</summary>
public partial class VaultHud : Control
{
    protected static readonly Color Ink = new("172435"), Gold = new("ffe2a1"), Jade = new("60f5d2"), Red = new("ef4245");
    public static readonly StringName Group = "overlay";
    private const float CardTime = 8.4f, WhisperTime = 10f;

    public int Seeds;
    private string _title = "", _subtitle = "", _text = "", _bossName = "";
    private readonly Queue<(string, string)> _cards = new();
    private Node _reading;
    private bool _open;
    private float _card, _whisper, _panel, _blink, _bossShown, _bossTrail = 1f;
    protected float Clock;
    private Combat.IGiant _boss;

    public override void _Ready()
    {
        AddToGroup(Group);
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    /// <summary>A title card can be read. Under a menu, or beside the list of the keys, it waits until they are closed.</summary>
    public bool Announcing => _card > .01f && !GetTree().Paused && !UI.Hud.Helping;

    public override void _Notification(int what)
    {
        if (what == NotificationPaused) QueueRedraw();
    }

    // Everything that is said here is translated here: write plain English where it is called.
    /// <summary>Show a title card. A new card cuts the current one short instead of covering it. keep: it goes into the log.</summary>
    public void Announce(string title, string subtitle, bool keep = true)
    {
        if (keep) World.Island.Atlas.Note(this, subtitle, title);
        _cards.Enqueue((Lang.T(title), Lang.T(subtitle)));
        _card = Mathf.Min(_card, .7f);
    }

    /// <summary>Tablet text: pass null when the hero steps away.</summary>
    public void Read(Node source, string text)
    {
        if (text != null)
        {
            (_reading, _text, _open) = (source, Lang.T(text), true);
            _whisper = 0f;
            World.Island.Atlas.Note(source, text);
        }
        else if (_reading == source) _open = false;
    }

    /// <summary>A short line in the text panel that leaves by itself. Longer ones stay a little longer. by: who says it, for the log. keep: it goes there.</summary>
    public void Whisper(string text, Node by = null, bool keep = true)
    {
        (_reading, _text, _open, _whisper) = (null, Lang.T(text), true, Mathf.Max(WhisperTime, .09f * text.Length));
        if (keep) World.Island.Atlas.Note(by ?? this, text);
    }

    /// <summary>Cut to black and fade back in.</summary>
    public void Blink() => _blink = 1f;

    public void ShowBoss(Combat.IGiant boss, string name)
    {
        _boss = boss;
        if (boss != null) (_bossName, _bossTrail) = (name, 1f);
    }

    public override void _Process(double delta)
    {
        float dt = (float)(delta / Mathf.Max(Engine.TimeScale, .01));
        Clock += dt;
        if (!UI.Hud.Helping) _card = Mathf.Max(0f, _card - dt);
        if (_card <= 0f && _cards.Count > 0)
        {
            (_title, _subtitle) = _cards.Dequeue();
            _card = CardTime;
        }
        if (_whisper > 0f && (_whisper -= dt) <= 0f) _open = false;
        _panel = Mathf.MoveToward(_panel, _open ? 1f : 0f, dt * 5f);
        _blink = Mathf.MoveToward(_blink, 0f, dt * 1.4f);
        bool boss = _boss is GodotObject one && IsInstanceValid(one);
        _bossShown = Mathf.MoveToward(_bossShown, boss ? 1f : 0f, dt * 1.6f);
        if (boss) _bossTrail = Mathf.MoveToward(_bossTrail, (float)_boss.Health / _boss.MaxHealth, dt * .35f);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var size = GetViewportRect().Size;
        var font = ThemeDB.FallbackFont;
        DrawEmblems(new Vector2(48, 100));
        if (_bossShown > .01f) DrawBoss(font, size);
        if (_panel > .01f) DrawText(font, size);
        if (Announcing) DrawCard(font, size);
        if (_blink > .001f) DrawRect(new Rect2(Vector2.Zero, size), new Color(.01f, .03f, .05f, Mathf.Min(1f, _blink * 1.6f)));
    }

    protected void Diamond(Vector2 c, float r, Color color) =>
        DrawColoredPolygon(new[] { c + Vector2.Up * r, c + Vector2.Right * r * .79f, c + Vector2.Down * r, c + Vector2.Left * r * .79f }, color);

    /// <summary>What the hero has gathered here, under the hearts.</summary>
    /// <summary>How many diamonds there are to fill.</summary>
    protected virtual int Sockets => 2;
    protected virtual void DrawEmblems(Vector2 origin)
    {
        for (int i = 0; i < Sockets; i++)
        {
            var c = origin + Vector2.Right * i * 38f;
            Diamond(c, 20, new Color(Gold, .9f));
            Diamond(c, 17.5f, Ink);
            if (i >= Seeds)
            {
                DrawArc(c, 6f, 0, Mathf.Tau, 20, new Color(Gold, .35f), 1.5f, true);
                continue;
            }
            Diamond(c, 12.5f, new Color(Jade, .26f + .09f * Mathf.Sin(Clock * 3f + i)));
            Diamond(c, 9f, Jade);
            Diamond(c + Vector2.Up * 2.5f, 4f, Colors.White);
        }
    }

    private void Centered(Font font, float y, string text, int size, Color color, float width)
    {
        DrawString(font, new Vector2(2, y + 2), text, HorizontalAlignment.Center, width, size, new Color(0, 0, 0, color.A * .75f));
        DrawString(font, new Vector2(0, y), text, HorizontalAlignment.Center, width, size, color);
    }

    private void DrawCard(Font font, Vector2 size)
    {
        float alpha = Mathf.Min(Mathf.SmoothStep(0f, .7f, _card), Mathf.SmoothStep(0f, .6f, CardTime - _card));
        float y = size.Y * .25f, half = 210f * (.6f + .4f * alpha);
        DrawRect(new Rect2(0, y - 58, size.X, 112), new Color(Ink, .34f * alpha));
        Centered(font, y, _title, 44, new Color(Gold, alpha), size.X);
        Centered(font, y + 34, _subtitle, 19, new Color(.86f, .97f, .95f, alpha), size.X);
        var c = new Vector2(size.X / 2f, y - 50);
        DrawLine(c - Vector2.Right * half, c + Vector2.Right * half, new Color(Gold, .8f * alpha), 1.5f, true);
        Diamond(c, 8, new Color(Gold, alpha));
        Diamond(c, 5, new Color(Jade, alpha));
    }

    private void DrawText(Font font, Vector2 size)
    {
        const float width = 660f;
        const int points = 19;
        float text = font.GetMultilineStringSize(_text, HorizontalAlignment.Left, width - 48, points).Y;
        var r = new Rect2(size.X / 2f - width / 2f, size.Y - text - 78 + 16 * (1f - _panel), width, text + 32);
        DrawRect(r, new Color(Ink, .88f * _panel));
        DrawLine(r.Position, r.Position + Vector2.Right * width, new Color(Gold, _panel), 2);
        Diamond(r.Position + new Vector2(width / 2f, 0), 6, new Color(Gold, _panel));
        DrawMultilineString(font, r.Position + new Vector2(24, 16 + font.GetAscent(points)), _text, HorizontalAlignment.Center, width - 48, points, -1,
            new Color(.93f, .98f, .95f, _panel));
    }

    private void DrawBoss(Font font, Vector2 size)
    {
        // The text panel uses the same corner of the screen: move above it.
        float w = Mathf.Min(640f, size.X * .5f), x = size.X / 2f - w / 2f, y = size.Y - 46 - 96f * _panel;
        float part = _boss is GodotObject one && IsInstanceValid(one) ? (float)_boss.Health / _boss.MaxHealth : 0f;
        Centered(font, y - 12, _bossName, 20, new Color(Gold, _bossShown), size.X);
        var bar = new Rect2(x, y, w, 9);
        DrawRect(bar.Grow(4f), new Color(Ink, .88f * _bossShown));
        DrawRect(new Rect2(x, y, w * _bossTrail, 9), new Color(Gold, .8f * _bossShown));
        DrawRect(new Rect2(x, y, w * part, 9), new Color(Red, _bossShown));
        DrawLine(bar.Position - new Vector2(4, 4), bar.Position + new Vector2(w + 4, -4), new Color(Gold, _bossShown), 1.5f);
        foreach (float end in new[] { x - 6, x + w + 6 })
        {
            Diamond(new Vector2(end, y + 4.5f), 10, new Color(Gold, _bossShown));
            Diamond(new Vector2(end, y + 4.5f), 6.5f, new Color(Jade, _bossShown));
        }
    }
}
