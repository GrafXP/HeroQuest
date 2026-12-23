using System.Collections.Generic;
using Godot;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.UI;

/// <summary>
/// The satchel on the HUD: the provision at hand, what has just gone in, what a remedy still does, and the card
/// that belongs to a find.
/// </summary>
public partial class PouchHud : Control
{
    private static readonly Color Ink = new("172435"), Gold = new("ffe2a1"), Jade = new("60f5d2"), Pale = new(.93f, .98f, .95f);

    private sealed class Note { public string Id; public int Count; public float Age; public bool First; }

    private readonly List<Note> _notes = new();
    private PlayerController _player;
    private float _slot, _card, _time, _tireless = 1f, _unseen = 1f;
    private string _shown = "";

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
        Satchel.News.Clear();
    }

    public override void _Process(double delta)
    {
        _player ??= GetTree().GetFirstNodeInGroup(Core.Groups.Player) as PlayerController;
        if (_player == null) return;
        float dt = (float)(delta / Mathf.Max(Engine.TimeScale, .01));
        _time += dt;
        while (Satchel.News.Count > 0)
        {
            var (id, count) = Satchel.News.Dequeue();
            // Tools and keepsakes get a card of their own.
            if (!Items.Of(id).Edible) continue;
            bool first = Satchel.Known.Add(id);
            var same = _notes.Find(n => n.Id == id && n.Age < 2f);
            if (same != null) (same.Count, same.Age) = (same.Count + count, Mathf.Min(same.Age, .3f));
            else _notes.Add(new Note { Id = id, Count = count, First = first });
        }
        foreach (var note in _notes) note.Age += dt;
        _notes.RemoveAll(n => n.Age > (n.First ? 5f : 3f));
        _slot = Mathf.MoveToward(_slot, Satchel.Food.Count > 0 ? 1f : 0f, dt * 4f);
        if (_player.Beheld != "") _shown = _player.Beheld;
        _card = Mathf.MoveToward(_card, _player.BeheldFor > .55f ? 1f : 0f, dt * 5f);
        _tireless = _player.Tireless <= 0f ? 1f : Mathf.Max(_tireless, _player.Tireless);
        _unseen = _player.Unseen <= 0f ? 1f : Mathf.Max(_unseen, _player.Unseen);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_player == null || _player.Current == PlayerController.State.Viewer) return;
        var size = GetViewportRect().Size;
        var font = ThemeDB.FallbackFont;
        if (_slot > .01f && _player.Current != PlayerController.State.Aim) Hand(font, new Vector2(size.X - 158f, size.Y - 112f));
        Notes(font, new Vector2(34f, size.Y * .60f));
        Effects(font, new Vector2(56f, 100f));
        if (_card > .01f && _shown != "") Card(font, size, Items.Of(_shown));
    }

    private void Hand(Font font, Vector2 c)
    {
        float a = _slot;
        bool eating = _player.Eating != "";
        Diamond(c, 31f, new Color(Gold, .8f * a));
        Diamond(c, 28.5f, new Color(Ink, .94f * a));
        if (Satchel.Quick != "")
        {
            Glyphs.Draw(this, Satchel.Quick, c - new Vector2(0, 1), .52f, a);
            int n = Satchel.Count(Satchel.Quick);
            Shadowed(font, c + new Vector2(11f, 25f), n.ToString(), 15, new Color(Gold, a));
        }
        if (eating) DrawArc(c, 35f, -Mathf.Pi / 2f, -Mathf.Pi / 2f + Mathf.Tau * ((_time * .75f) % 1f), 28, Jade, 3f, true);
        string key = Keys.Of(GameInput.Eat);
        Shadowed(font, new Vector2(c.X - font.GetStringSize(key, HorizontalAlignment.Left, -1, 13).X / 2f, c.Y + 48f), key, 13, new Color(Gold, .75f * a));
    }

    private void Notes(Font font, Vector2 at)
    {
        for (int i = 0; i < _notes.Count; i++)
        {
            var note = _notes[^(i + 1)];
            var item = Items.Of(note.Id);
            float life = note.First ? 5f : 3f, a = Mathf.Min(1f, note.Age * 6f) * Mathf.Min(1f, (life - note.Age) * 2.5f);
            string line = note.Count > 1 ? $"{item.Name}  ×{note.Count}" : item.Name, more = note.First ? Up(item.Effect) : "";
            float w = 74f + Mathf.Max(font.GetStringSize(line, HorizontalAlignment.Left, -1, 18).X, more == "" ? 0f : font.GetStringSize(more, HorizontalAlignment.Left, -1, 14).X) + 18f;
            var r = new Rect2(at.X - 26f * (1f - Mathf.Min(1f, note.Age * 6f)), at.Y - i * 62f, w, 54f);
            DrawRect(r, new Color(Ink, .84f * a));
            var stamp = r.Position + new Vector2(36f, 27f);
            DrawLine(r.Position, r.Position + Vector2.Down * r.Size.Y, new Color(Gold, a), 2.5f);
            Diamond(r.Position + Vector2.Down * 27f, 6f, new Color(Gold, a));
            DrawCircle(stamp, 23f, new Color("0d1c2b", .82f * a));
            DrawArc(stamp, 23f, 0, Mathf.Tau, 32, new Color(Gold, .48f * a), 1.4f, true);
            Glyphs.Draw(this, note.Id, stamp, .62f, a);
            Shadowed(font, r.Position + new Vector2(72f, more == "" ? 33f : 24f), line, 18, new Color(Gold, a));
            if (more != "") Shadowed(font, r.Position + new Vector2(72f, 43f), more, 14, new Color(Jade, .9f * a));
        }
    }

    private static string Up(string s) => s == "" ? s : char.ToUpperInvariant(s[0]) + s[1..];

    /// <summary>Below the hearts: what still works, and for how long.</summary>
    private void Effects(Font font, Vector2 at)
    {
        int i = 0;
        void Chip(string glyph, float left, string text)
        {
            var c = at + Vector2.Right * i++ * 52f;
            DrawCircle(c, 19f, new Color(Ink, .84f), true, -1f, true);
            DrawArc(c, 19f, 0, Mathf.Tau, 40, new Color(Gold, .3f), 2.5f, true);
            DrawArc(c, 19f, -Mathf.Pi / 2f, -Mathf.Pi / 2f + Mathf.Tau * Mathf.Clamp(left, 0f, 1f), 40, left < .2f && _time % .5f < .25f ? new Color(Jade, .4f) : Jade, 2.5f, true);
            Glyphs.Draw(this, glyph, c, .40f);
            if (text != "") Shadowed(font, c + new Vector2(9f, 19f), text, 13, Gold);
        }
        if (_player.Mending > 0) Chip("sunwort", _player.Mending / 4f, _player.Mending.ToString());
        if (_player.Tireless > 0f) Chip("ringcap", _player.Tireless / _tireless, "");
        if (_player.Unseen > 0f) Chip("nightbulb", _player.Unseen / _unseen, "");
    }

    private void Card(Font font, Vector2 size, Item item)
    {
        float a = _card;
        // Keep the centre clear during Behold. On narrow screens use the lower edge.
        bool beside = size.X >= 980f;
        float width = beside ? Mathf.Clamp(size.X * .32f, 320, 465) : Mathf.Min(size.X - 32f, 720f);
        var lines = Wrap(font, item.Line, width - 48f, 18);
        string hint = Keys.Fill(item.Hint);
        var more = hint == "" ? new List<string>() : Wrap(font, hint, width - 48f, 17);
        float h = 78f + lines.Count * 25f + (more.Count > 0 ? 12f + more.Count * 24f : 0f) + 34f;
        var r = beside ? new Rect2(size.X - width - 36f + (1f - a) * 28f, (size.Y - h) * .54f, width, h)
            : new Rect2((size.X - width) / 2, size.Y - h - 14f, width, h);
        DrawRect(r.Grow(5), new Color("0d1725", .56f * a));
        DrawRect(r, new Color(Ink, .94f * a));
        foreach (var x in new[] { r.Position.X + 9, r.End.X - 9 })
            DrawDashedLine(new(x, r.Position.Y + 8), new(x, r.End.Y - 8), new Color(Gold, .34f * a), 1.5f, 6f);
        DrawLine(r.Position, r.Position + Vector2.Right * r.Size.X, new Color(Gold, a), 2f, true);
        DrawLine(r.End - Vector2.Right * r.Size.X, r.End, new Color(Gold, .35f * a), 1.5f, true);
        Diamond(r.Position + Vector2.Right * r.Size.X / 2f, 7f, new Color(Jade, a));
        Middle(font, r, 48f, item.Name, 30, new Color(Gold, a));
        float y = 82f;
        foreach (string line in lines) { Middle(font, r, y, line, 18, new Color(Pale, a)); y += 25f; }
        if (more.Count > 0) y += 10f;
        foreach (string line in more) { Middle(font, r, y, line, 17, new Color(Jade, a)); y += 24f; }
        if (_player.BeheldFor > 1.1f) Middle(font, r, h - 14f, $"{Keys.Of(GameInput.Use)}   go on", 14, new Color(Gold, a * (.55f + .35f * Mathf.Sin(_time * 4f))));
    }

    /// <summary>Breaks a text into lines of at most this width.</summary>
    public static List<string> Wrap(Font font, string text, float width, int size)
    {
        var lines = new List<string>();
        string line = "";
        foreach (string word in text.Split(' '))
        {
            string longer = line == "" ? word : line + " " + word;
            if (line != "" && font.GetStringSize(longer, HorizontalAlignment.Left, -1, size).X > width) (lines, line) = (Plus(lines, line), word);
            else line = longer;
        }
        return Plus(lines, line);
        static List<string> Plus(List<string> all, string one) { if (one != "") all.Add(one); return all; }
    }

    private void Middle(Font font, Rect2 r, float y, string text, int points, Color color)
    {
        var at = r.Position + new Vector2(0, y);
        DrawString(font, at + Vector2.One * 1.5f, text, HorizontalAlignment.Center, r.Size.X, points, new Color(0, 0, 0, .7f * color.A));
        DrawString(font, at, text, HorizontalAlignment.Center, r.Size.X, points, color);
    }

    private void Diamond(Vector2 c, float r, Color color) =>
        DrawColoredPolygon(new[] { c + Vector2.Up * r, c + Vector2.Right * r * .79f, c + Vector2.Down * r, c + Vector2.Left * r * .79f }, color);

    private void Shadowed(Font font, Vector2 at, string text, int points, Color color)
    {
        DrawString(font, at + Vector2.One * 1.5f, text, HorizontalAlignment.Left, -1, points, new Color(0, 0, 0, .7f * color.A));
        DrawString(font, at, text, HorizontalAlignment.Left, -1, points, color);
    }
}
