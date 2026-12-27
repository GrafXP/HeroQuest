using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.World.Island;
using HeroQuest.World.Island.Trails;
using static Godot.Mathf;

namespace HeroQuest.UI;

/// <summary>
/// The note of a puzzle, on the left of the picture: what has to be done, what is still missing for it, and a hint for whoever
/// asks. It stays while the hero is at work, so that nobody has to remember it.
/// </summary>
public partial class GuideCard : Control
{
    public static readonly StringName Group = "guide_card";
    private static readonly Color Ink = new("172435"), Gold = new("ffe2a1"), Jade = new("60f5d2"), Pale = new(.93f, .98f, .95f), Amber = new("ffa050");
    private const float Wide = 440f, Reach = 32f;

    /// <summary>The puzzle it is about.</summary>
    public string Id { get; private set; } = "";
    /// <summary>0: put away. 1: what has to be done. 2: with the hint.</summary>
    public int Stage { get; private set; }
    private float _shown, _solved;

    public static GuideCard Of(Node node) => node.IsInsideTree() ? node.GetTree().GetFirstNodeInGroup(Group) as GuideCard : null;

    public override void _Ready()
    {
        AddToGroup(Group);
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    /// <summary>What has to be done here.</summary>
    public void Open(string id)
    {
        if (Guide.Of(id) == null) return;
        if (Id != id || Stage == 0) Stage = 1;
        (Id, _solved) = (id, 0f);
        Guide.Remember(id, false);
        Sfx.Ui("tablet");
        QueueRedraw();
    }

    /// <summary>The key was pressed at the puzzle: open, hint, away.</summary>
    public void Next(string id)
    {
        if (Id != id || Stage == 0) { Open(id); return; }
        if (++Stage > 2) { Stage = 0; Sfx.Ui("satchel_put"); return; }
        Guide.Remember(id, true);
        Sfx.Ui("page_turn");
    }

    // For the tests, which cannot see the notes themselves.
    public string[] PageOf(string id) => Guide.Of(id) is { } page ? new[] { page.Mood, page.Task, page.Hint } : System.Array.Empty<string>();
    public string[] MissingOf(string id) => Guide.Missing(id).ToArray();
    public int ToolsMissing(string id) => Guide.Missing(id).Count - Guide.Parts(id).Count;

    public override void _Process(double delta)
    {
        float dt = (float)(delta / Max(Engine.TimeScale, .01));
        if (Stage > 0)
        {
            // It goes with the puzzle: a moment after it has been solved, and when the hero walks away.
            if (GameState.Done.Contains(Id) && (_solved += dt) > 1.2f) Stage = 0;
            if (DungeonDirector.Hero(this) is { } hero && Atlas.Posts.TryGetValue(Id, out var post) && post.DistanceTo(hero.GlobalPosition) > Reach) Stage = 0;
        }
        _shown = MoveToward(_shown, Stage > 0 && !Hud.Helping ? 1f : 0f, dt * 5f);
        if (_shown > 0f || Visible) QueueRedraw();
    }

    public override void _Draw()
    {
        if (_shown <= .01f || Atlas.Of(Id) is not { } place || Guide.Of(Id) is not { } page) return;
        var font = ThemeDB.FallbackFont;
        var lines = new List<(string Text, int Size, Color Tone, float Before, bool Mark)>();
        void Add(string text, int size, Color tone, float before, bool mark = false)
        {
            foreach (string line in PouchHud.Wrap(font, text, Wide - (mark ? 58f : 40f), size)) { lines.Add((line, size, tone, before, mark)); (before, mark) = (0f, false); }
        }
        Add(Lang.T(place.Name), 21, Gold, 0f);
        Add(Lang.T(page.Mood), 15, new Color(Gold, .72f), 3f);
        Add(Lang.K(page.Task), 17, Pale, 9f);
        var missing = Guide.Missing(Id);
        if (missing.Count > 0)
        {
            Add(Lang.T("You still need:"), 16, Amber, 9f);
            foreach (string what in missing) Add("•  " + what, 16, Amber, 2f);
        }
        if (Stage == 2)
        {
            Add(Lang.T("Hint"), 16, Jade, 11f);
            Add(Lang.K(page.Hint), 17, Jade.Lerp(Pale, .55f), 1f);
        }
        float h = 30f;
        foreach (var line in lines) h += line.Before + line.Size * 1.34f;
        // Never into the row of small notes further down.
        float scale = Min(1f, (GetViewportRect().Size.Y - 150f) / h), a = _shown;
        DrawSetTransform(new Vector2(30f - 26f * (1f - a), 122f), 0f, Vector2.One * scale);
        var r = new Rect2(0, 0, Wide, h);
        DrawRect(r, new Color(Ink, .86f * a));
        DrawLine(Vector2.Zero, Vector2.Down * h, new Color(Gold, a), 3f);
        MapSigns.Draw(this, place, new Vector2(Wide - 26f, 25f), 13f, a);
        float y = 12f;
        foreach (var (text, size, tone, before, _) in lines)
        {
            y += before + size * 1.34f;
            DrawString(font, new Vector2(20f, y - size * .22f), text, HorizontalAlignment.Left, -1, size, new Color(tone, tone.A * a));
        }
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }
}
