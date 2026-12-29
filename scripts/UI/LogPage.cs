using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.World.Island;
using HeroQuest.World.Island.Trails;
using static Godot.Mathf;

namespace HeroQuest.UI;

/// <summary>
/// The log: on the left every dungeon, every trail of puzzles and every region that has been found, on the right what has
/// been read there, word for word, and what is still open.
/// </summary>
public partial class LogPage : Control
{
    private sealed record Part(Atlas.Place Place, List<Chronicle.Word> Words);
    private sealed record Chapter(string Title, string Shelf, string State, bool Done, Atlas.Place Sign, int Missing, List<Part> Parts);

    private const float Wide = 430f, Row = 58f, Heading = 38f;
    private List<Chapter> _chapters;
    private Index _index;
    private Sheet _sheet;
    private static string _last = "";
    private int _chosen = -1;
    private float _repeat;
    private int _held;

    /// <summary>What has been read at a place, besides the note of a puzzle. Texts that have been put into other words since are left out.</summary>
    public static IEnumerable<Chronicle.Word> About(Atlas.Place place) => Shown(Chronicle.Words).Where(w => place.Kind == Atlas.Kind.Dungeon ? w.Chapter == place.Name : w.Spot == place.Id);
    private static IEnumerable<Chronicle.Word> Shown(IEnumerable<Chronicle.Word> words) => words.Where(w => !Guide.Holds(w) && Lang.Says(w.Text));

    /// <summary>Where the chapter leads to on the map: whatever is still open in it, or its first place.</summary>
    public Vector2? Place
    {
        get
        {
            if (_chosen < 0) return null;
            var parts = _chapters[_chosen].Parts.Where(p => p.Place != null && Chronicle.Knows(p.Place.Id)).ToList();
            var part = parts.Find(p => p.Place.Mark != "" && !p.Place.Finished) ?? parts.FirstOrDefault();
            return part != null && Chronicle.At(part.Place.Id) is { } at ? new Vector2(at.X, at.Z) : null;
        }
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _chapters = Collect();
        AddChild(_index = new Index { Page = this, ClipContents = true });
        AddChild(_sheet = new Sheet { Page = this, ClipContents = true });
        Resized += Lay;
        Lay();
        // It opens where something has been written last.
        string latest = Chronicle.Words.Count > 0 ? Chronicle.Words[^1].Chapter : "";
        int at = _chapters.FindIndex(c => c.Title == latest);
        if (at < 0) at = _chapters.FindIndex(c => c.Title == _last);
        if (_chapters.Count > 0) Choose(Max(0, at), false);
    }

    private void Lay()
    {
        (_index.Position, _index.Size) = (Vector2.Zero, new Vector2(Wide, Size.Y));
        (_sheet.Position, _sheet.Size) = (new Vector2(Wide + 34f, 0), new Vector2(Size.X - Wide - 54f, Size.Y));
        _sheet.Scroll(0f);
    }

    private static List<Chapter> Collect()
    {
        var all = new List<Chapter>();
        List<Chronicle.Word> Of(string chapter) => Shown(Chronicle.Words).Where(w => w.Chapter == chapter).ToList();
        foreach (var place in Atlas.All.Where(p => p.Kind == Atlas.Kind.Dungeon))
        {
            var words = Of(place.Name);
            if (words.Count == 0 && !Chronicle.Knows(place.Id)) continue;
            all.Add(new Chapter(place.Name, "Dungeons", TravelBook.State(place), place.Finished, place, 0, new() { new Part(place, words) }));
        }
        foreach (var (letter, title, puzzles) in Atlas.Trails)
        {
            var words = Of(title);
            var parts = Atlas.All.Where(p => p.Trail == letter && (Chronicle.Knows(p.Id) || words.Exists(w => w.Spot == p.Id))).Select(p => new Part(p, words.Where(w => w.Spot == p.Id).ToList())).ToList();
            if (parts.Count == 0) continue;
            int solved = Atlas.All.Count(p => p.Trail == letter && p.Finished);
            all.Add(new Chapter(title, "Trails", Lang.T("{0} of {1} solved", solved, puzzles.Length), solved == puzzles.Length, parts[0].Place, puzzles.Length - parts.Count, parts));
        }
        var rest = new List<Chapter>();
        foreach (string title in Shown(Chronicle.Words).Select(w => w.Chapter).Distinct().Where(t => !all.Exists(c => c.Title == t)))
        {
            var words = Of(title);
            // First what belongs to no place in particular.
            var parts = words.GroupBy(w => w.Spot).OrderBy(g => g.Key == "" ? 0 : 1).Select(g => new Part(Atlas.Of(g.Key), g.ToList())).ToList();
            rest.Add(new Chapter(title, "Places", Lang.N("One entry", "{0} entries", words.Count), false, null, 0, parts));
        }
        all.AddRange(rest.OrderBy(c => c.Title == GameState.Place ? 0 : 1));
        return all;
    }

    private void Choose(int i, bool aloud = true)
    {
        if (i < 0 || i >= _chapters.Count || i == _chosen) return;
        _chosen = i;
        _last = _chapters[i].Title;
        if (aloud) Sfx.Ui("lock_on");
        _index.Reveal();
        _sheet.Open();
    }

    /// <summary>The chapter in which this place stands, opened at that place.</summary>
    public void Choose(Atlas.Place place)
    {
        int i = _chapters.FindIndex(c => c.Parts.Exists(p => p.Place == place));
        if (i < 0) return;
        Choose(i, false);
        _sheet.Reveal(place);
    }

    public override void _Process(double delta)
    {
        float dt = Min((float)delta, .05f);
        int way = (Input.IsActionPressed(GameInput.MoveBack) || Input.IsActionPressed("ui_down") ? 1 : 0) - (Input.IsActionPressed(GameInput.MoveForward) || Input.IsActionPressed("ui_up") ? 1 : 0);
        // The first step at once, the others after a while.
        bool fresh = way != _held;
        _held = way;
        if (way != 0 && (fresh || (_repeat -= dt) <= 0f))
        {
            _repeat = fresh ? .38f : .1f;
            Choose(Clamp(_chosen + way, 0, _chapters.Count - 1));
        }
        float pull = Input.GetActionStrength(GameInput.LookDown) - Input.GetActionStrength(GameInput.LookUp);
        if (Input.IsPhysicalKeyPressed(Key.Pagedown)) pull = 1f;
        if (Input.IsPhysicalKeyPressed(Key.Pageup)) pull = -1f;
        if (Abs(pull) > .1f) _sheet.Scroll(pull * 900f * dt);
    }

    /// <summary>The list of the chapters.</summary>
    private sealed partial class Index : Control
    {
        public LogPage Page;
        private float _from;
        private int _under = -1;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Stop;
            MouseExited += () => { _under = -1; QueueRedraw(); };
        }

        /// <summary>Every row with its height above the list, headings included: chapter -1.</summary>
        private IEnumerable<(int Chapter, string Shelf, float Y)> Rows()
        {
            float y = 4f;
            string shelf = "";
            for (int i = 0; i < Page._chapters.Count; i++)
            {
                if (Page._chapters[i].Shelf != shelf)
                {
                    shelf = Page._chapters[i].Shelf;
                    yield return (-1, shelf, y);
                    y += Heading;
                }
                yield return (i, shelf, y);
                y += Row;
            }
        }

        private float Tall => Rows().Select(r => r.Y + Row).DefaultIfEmpty(0f).Last() + 8f;
        private int At(Vector2 p) => Rows().Where(r => r.Chapter >= 0 && p.Y + _from >= r.Y && p.Y + _from < r.Y + Row - 4f).Select(r => r.Chapter).DefaultIfEmpty(-1).First();

        private void Slide(float to)
        {
            _from = Clamp(to, 0f, Max(0f, Tall - Size.Y));
            QueueRedraw();
        }

        public void Reveal()
        {
            foreach (var (chapter, _, y) in Rows())
                if (chapter == Page._chosen) Slide(Clamp(_from, y + Row + 8f - Size.Y, Max(0f, y - Heading - 4f)));
            QueueRedraw();
        }

        public override void _GuiInput(InputEvent e)
        {
            switch (e)
            {
                case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true }: Slide(_from - Row); break;
                case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true }: Slide(_from + Row); break;
                case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click: Page.Choose(At(click.Position)); break;
                case InputEventMouseMotion move:
                    int under = At(move.Position);
                    if (under != _under) { _under = under; QueueRedraw(); }
                    break;
                default: return;
            }
            AcceptEvent();
        }

        public override void _Draw()
        {
            var font = ThemeDB.FallbackFont;
            if (Page._chapters.Count == 0) return;
            foreach (var (i, shelf, top) in Rows())
            {
                float y = top - _from;
                if (y < -Row || y > Size.Y) continue;
                if (i < 0)
                {
                    DrawString(font, new Vector2(8f, y + 27f), Lang.T(Shelves[shelf]), HorizontalAlignment.Left, -1, 16, new Color(MapSigns.Gold, .7f));
                    DrawLine(new Vector2(8f, y + 34f), new Vector2(Size.X - 8f, y + 34f), new Color(MapSigns.Gold, .22f), 1.5f, true);
                    continue;
                }
                var chapter = Page._chapters[i];
                bool on = i == Page._chosen;
                var r = new Rect2(4f, y + 2f, Size.X - 8f, Row - 6f);
                if (on || i == _under) DrawRect(r, new Color("2b4152", on ? 1f : .5f));
                if (on) DrawRect(new Rect2(r.Position, new Vector2(4f, r.Size.Y)), MapSigns.Gold);
                var sign = new Vector2(34f, y + Row / 2f - 1f);
                if (chapter.Sign != null && chapter.Shelf == "Dungeons") MapSigns.Draw(this, chapter.Sign, sign, 14f);
                else
                {
                    var tone = chapter.Sign != null ? MapSigns.Tone(chapter.Sign) : new Color("b9a888");
                    MapSigns.Rhomb(this, sign, 17f, chapter.Done ? MapSigns.Jade : MapSigns.Gold);
                    MapSigns.Rhomb(this, sign, 14.5f, MapSigns.Ink);
                    MapSigns.Rhomb(this, sign, 9f, tone);
                }
                string title = Lang.T(chapter.Title);
                int size = 19;
                while (size > 13 && font.GetStringSize(title, HorizontalAlignment.Left, -1, size).X > Size.X - 80f) size--;
                DrawString(font, new Vector2(64f, y + 25f), title, HorizontalAlignment.Left, -1, size, on ? MapSigns.Gold : new Color(MapSigns.Pale, .85f));
                DrawString(font, new Vector2(64f, y + 44f), chapter.State, HorizontalAlignment.Left, -1, 14, chapter.Done ? MapSigns.Jade : new Color(MapSigns.Pale, .55f));
            }
            Bar(this, _from, Tall);
        }

        // [texts]
        private static readonly Dictionary<string, string> Shelves = new() { ["Dungeons"] = "Dungeons", ["Trails"] = "Trails of puzzles", ["Places"] = "On the way" };
        // [/texts]
    }

    /// <summary>A thin bar that shows how much there is, above and below.</summary>
    private static void Bar(Control c, float from, float tall)
    {
        if (tall <= c.Size.Y + 1f) return;
        float h = c.Size.Y - 12f, part = c.Size.Y / tall;
        c.DrawRect(new Rect2(c.Size.X - 5f, 6f, 3f, h), new Color(MapSigns.Gold, .12f));
        c.DrawRect(new Rect2(c.Size.X - 5f, 6f + h * from / tall, 3f, h * part), new Color(MapSigns.Gold, .7f));
    }

    /// <summary>The chapter that is open.</summary>
    private sealed partial class Sheet : Control
    {
        private static readonly Color Amber = new("ffa050");
        public LogPage Page;
        private float _from, _tall;
        private readonly Dictionary<Atlas.Place, float> _tops = new();

        public override void _Ready() => MouseFilter = MouseFilterEnum.Stop;

        public void Open()
        {
            _from = 0f;
            Set(false);
            QueueRedraw();
        }

        public void Scroll(float by)
        {
            // The width may be another one, and with it the length.
            Set(false);
            _from = Clamp(_from + by, 0f, Max(0f, _tall - Size.Y));
            QueueRedraw();
        }

        public void Reveal(Atlas.Place place)
        {
            if (_tops.TryGetValue(place, out float top) && _tall > Size.Y) Scroll(top - 12f - _from);
        }

        public override void _GuiInput(InputEvent e)
        {
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel) return;
            Scroll(wheel.ButtonIndex == MouseButton.WheelUp ? -72f : 72f);
            AcceptEvent();
        }

        public override void _Draw()
        {
            if (Page._chosen < 0)
            {
                DrawString(ThemeDB.FallbackFont, new Vector2(0, Size.Y / 2f), Lang.T("Nothing has been written down yet. Whatever you read from now on can be read again here."), HorizontalAlignment.Center, Size.X, 18, new Color(MapSigns.Pale, .6f));
                return;
            }
            Set(true);
            Bar(this, _from, _tall);
        }

        /// <summary>Sets the page, line after line. draw: also put it on the screen; otherwise it is only measured.</summary>
        private void Set(bool draw)
        {
            if (Page._chosen < 0 || Size.X < 50f) return;
            var font = ThemeDB.FallbackFont;
            var chapter = Page._chapters[Page._chosen];
            float y = 8f, w = Size.X - 26f;
            void Text(string text, int points, Color color, float gap, float left = 0f)
            {
                foreach (string line in PouchHud.Wrap(font, text, w - left, points))
                {
                    y += points + gap;
                    if (draw && y - _from > -30f && y - _from < Size.Y + 30f) DrawString(font, new Vector2(left, y - _from), line, HorizontalAlignment.Left, -1, points, color);
                }
            }
            Text(Lang.T(chapter.Title), 30, MapSigns.Gold, 8f);
            Text(chapter.State, 16, chapter.Done ? MapSigns.Jade : new Color(MapSigns.Pale, .65f), 8f);
            y += 14f;
            _tops.Clear();
            foreach (var part in chapter.Parts)
            {
                bool own = part.Place != null && chapter.Shelf != "Dungeons";
                if (part.Place != null) _tops[part.Place] = y;
                if (own)
                {
                    y += 18f;
                    float middle = y + 17f;
                    if (draw && middle - _from > -40f && middle - _from < Size.Y + 40f)
                    {
                        MapSigns.Draw(this, part.Place, new Vector2(16f, middle - _from), 13f);
                        DrawLine(new Vector2(0, y - 6f - _from), new Vector2(w, y - 6f - _from), new Color(MapSigns.Gold, .2f), 1.5f, true);
                        string state = TravelBook.State(part.Place);
                        DrawString(font, new Vector2(0, middle + 6f - _from), state, HorizontalAlignment.Right, w, 15, part.Place.Finished ? MapSigns.Jade : new Color(MapSigns.Gold, .75f));
                    }
                    Text(Lang.T(part.Place.Name), 20, MapSigns.Gold, 6f, 44f);
                    y += 6f;
                }
                var page = part.Place?.Kind == Atlas.Kind.Puzzle ? Guide.Of(part.Place.Id) : null;
                if (page != null)
                {
                    if (Guide.Shows(part.Place.Id))
                    {
                        Text(Lang.T(page.Mood), 16, new Color(MapSigns.Gold, .7f), 7f, 44f);
                        y += 5f;
                        Text(Lang.K(page.Task), 18, new Color(MapSigns.Pale, .95f), 8f, 44f);
                    }
                    else Text(Lang.T(Guide.Unread), 16, new Color(MapSigns.Pale, .45f), 8f, 44f);
                    y += 6f;
                    var missing = Guide.Missing(part.Place.Id);
                    if (missing.Count > 0) Text(Lang.T("You still need:"), 17, Amber, 7f, 44f);
                    foreach (string what in missing) Text("•  " + what, 17, Amber, 6f, 58f);
                    if (missing.Count > 0) y += 8f;
                    if (Guide.Hinted(part.Place.Id))
                    {
                        Text(Lang.T(Guide.HintHead), 17, MapSigns.Jade, 7f, 44f);
                        Text(Lang.K(page.Hint), 18, MapSigns.Jade.Lerp(MapSigns.Pale, .55f), 8f, 44f);
                        y += 6f;
                    }
                }
                else if (part.Words.Count == 0)
                {
                    Text(Lang.T("Nothing read here yet."), 16, new Color(MapSigns.Pale, .45f), 8f, own ? 44f : 0f);
                    y += 8f;
                }
                foreach (var word in part.Words)
                {
                    float left = own ? 44f : 22f;
                    if (draw && y + 17f - _from > 0f && y - _from < Size.Y) MapSigns.Rhomb(this, new Vector2(left - 13f, y + 19f - _from), 4f, new Color(MapSigns.Gold, .6f));
                    if (word.Head != "") Text(Lang.T(word.Head), 17, new Color(MapSigns.Gold, .9f), 8f, left);
                    Text(Lang.T(word.Text), 18, new Color(MapSigns.Pale, .95f), 8f, left);
                    y += 12f;
                }
            }
            if (chapter.Missing > 0)
            {
                y += 14f;
                Text(Lang.N("One more puzzle of this trail is still to be found.", "{0} more puzzles of this trail are still to be found.", chapter.Missing), 16, new Color(MapSigns.Pale, .6f), 8f);
            }
            _tall = y + 24f;
        }
    }

    // For the tests.
    public string[] ChapterTitles => _chapters.Select(c => c.Title).ToArray();
    public string ChapterNow => _chosen < 0 ? "" : _chapters[_chosen].Title;
}
