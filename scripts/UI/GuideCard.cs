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
/// asks. It is only there while the hero stands at the question mark and reads. Afterwards it is in the log and on the map.
/// </summary>
public partial class GuideCard : Control
{
    public static readonly StringName Group = "guide_card";
    private static readonly Color Ink = new("172435"), Gold = new("ffe2a1"), Jade = new("60f5d2"), Pale = new(.93f, .98f, .95f), Amber = new("ffa050");
    private const float Wide = 440f, Reach = 2.6f;

    /// <summary>The puzzle it is about.</summary>
    public string Id { get; private set; } = "";
    /// <summary>0: put away. 1: what has to be done. 2: with the hint.</summary>
    public int Stage { get; private set; }
    private float _shown;
    private Vector3 _at;

    public static GuideCard Of(Node node) => node.IsInsideTree() ? node.GetTree().GetFirstNodeInGroup(Group) as GuideCard : null;

    public override void _Ready()
    {
        AddToGroup(Group);
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    private void Open(string id)
    {
        if (Guide.Of(id) == null) return;
        if (Id != id || Stage == 0) Stage = 1;
        Id = id;
        Guide.Remember(id, false);
        Sfx.Ui("tablet");
        QueueRedraw();
    }

    /// <summary>The key was pressed at the question mark, which stands there: open, hint, away.</summary>
    public void Next(string id, Vector3 at)
    {
        _at = at;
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
        // Whoever steps away from the question mark has finished reading.
        if (Stage > 0 && (GameState.Done.Contains(Id) || DungeonDirector.Hero(this) is { } hero && hero.GlobalPosition.DistanceTo(_at) > Reach)) Stage = 0;
        _shown = MoveToward(_shown, Stage > 0 && !Hud.Helping ? 1f : 0f, dt * 5f);
        if (_shown > 0f || Visible) QueueRedraw();
    }

    public override void _Draw()
    {
        if (_shown <= .01f || Atlas.Of(Id) is not { } place || Guide.Of(Id) is not { } page) return;
        Sheet(this, place.Name, page.Mood, page.Task, Guide.Missing(Id), Stage == 2 ? page.Hint : null, _shown, place);
    }

    /// <summary>A note with everything on it. missing is translated already, the rest is not. hint: null as long as nobody asks. place: its sign on the map, if it has one.</summary>
    internal static void Sheet(Control on, string title, string mood, string task, IReadOnlyList<string> missing, string hint, float a, Atlas.Place place = null)
    {
        var font = ThemeDB.FallbackFont;
        var lines = new List<(string Text, int Size, Color Tone, float Before, bool Mark)>();
        void Add(string text, int size, Color tone, float before, bool mark = false)
        {
            foreach (string line in PouchHud.Wrap(font, text, Wide - (mark ? 58f : 40f), size)) { lines.Add((line, size, tone, before, mark)); (before, mark) = (0f, false); }
        }
        Add(Lang.T(title), 21, Gold, 0f);
        Add(Lang.T(mood), 15, new Color(Gold, .72f), 3f);
        Add(Lang.K(task), 17, Pale, 9f);
        if (missing.Count > 0)
        {
            Add(Lang.T("You still need:"), 16, Amber, 9f);
            foreach (string what in missing) Add("•  " + what, 16, Amber, 2f);
        }
        if (hint != null)
        {
            Add(Lang.T("Hint"), 16, Jade, 11f);
            Add(Lang.K(hint), 17, Jade.Lerp(Pale, .55f), 1f);
        }
        float h = 30f;
        foreach (var line in lines) h += line.Before + line.Size * 1.34f;
        // Never into the row of small notes further down.
        float scale = Min(1f, (on.GetViewportRect().Size.Y - 150f) / h);
        on.DrawSetTransform(new Vector2(30f - 26f * (1f - a), 122f), 0f, Vector2.One * scale);
        var r = new Rect2(0, 0, Wide, h);
        on.DrawRect(r, new Color(Ink, .86f * a));
        on.DrawLine(Vector2.Zero, Vector2.Down * h, new Color(Gold, a), 3f);
        if (place != null) MapSigns.Draw(on, place, new Vector2(Wide - 26f, 25f), 13f, a);
        float y = 12f;
        foreach (var (text, size, tone, before, _) in lines)
        {
            y += before + size * 1.34f;
            on.DrawString(font, new Vector2(20f, y - size * .22f), text, HorizontalAlignment.Left, -1, size, new Color(tone, tone.A * a));
        }
        on.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }
}
