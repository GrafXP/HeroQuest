using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.World.Island;
using HeroQuest.World.Island.Trails;

namespace HeroQuest.UI;

/// <summary>
/// The travel book: a map with everything that has been found, and a log with every text that has been read. The game waits
/// while it is open. M and J open its two pages; with a gamepad one gets here from the satchel.
/// </summary>
public partial class TravelBook : CanvasLayer
{
    public enum Leaf { Map, Log }
    // [texts]
    private static readonly string[] Titles = { "Map", "Log" };
    // [/texts]
    private const float Head = 82f, Foot = 58f, Side = 384f;

    public bool Open { get; private set; }
    public Leaf Page { get; private set; }

    private Control _screen;
    private Cover _cover;
    private MapView _map;
    private About _about;
    private LogPage _log;

    public override void _Ready()
    {
        Layer = 13;
        ProcessMode = ProcessModeEnum.Always;
    }

    /// <summary>Whether this page can be opened here. The arena uses the key of the map for something else, and is on no map.</summary>
    public bool Allowed(Leaf leaf) => leaf != Leaf.Map || GetTree().CurrentScene is not Foes.Arena;

    public override void _Input(InputEvent e)
    {
        Leaf? wanted = e.IsActionPressed(GameInput.Map) ? Leaf.Map : e.IsActionPressed(GameInput.Log) ? Leaf.Log : null;
        if (!Open)
        {
            if (wanted is not { } leaf || GetTree().Paused || !Allowed(leaf)) return;
            if (DungeonDirector.Hero(this) is not { } hero || hero.Current is PlayerController.State.Dead or PlayerController.State.Viewer or PlayerController.State.Aim or PlayerController.State.Rest or PlayerController.State.Find) return;
            Show(leaf);
        }
        else if (wanted == Page || e.IsActionPressed(GameInput.Satchel) || e.IsActionPressed(GameInput.Pause) || e.IsActionPressed("ui_cancel")) Close();
        else if (wanted is { } other) Turn(other);
        else if (e is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Q or Key.E } or InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.LeftShoulder or JoyButton.RightShoulder }) Turn(1 - Page);
        else if (Page == Leaf.Map && e.IsActionPressed(GameInput.Use)) _map.Home();
        else if (Page == Leaf.Map && e.IsActionPressed("ui_accept")) Look();
        else if (Page == Leaf.Log && e.IsActionPressed("ui_accept")) Find();
        else return;
        GetViewport().SetInputAsHandled();
    }

    // Change the players' pause mode while the tree is running, on both edges.
    private void PauseGame(bool open)
    {
        if (!open) GetTree().Paused = false;
        Sfx.InventoryMix(open);
        if (open) GetTree().Paused = true;
    }

    public void Show(Leaf leaf)
    {
        if (Open) { Turn(leaf); return; }
        Open = true;
        PauseGame(true);
        Sfx.Ui("satchel_open");
        if (DisplayServer.GetName() != "headless") Input.MouseMode = Input.MouseModeEnum.Visible;
        AddChild(_screen = new Control());
        _screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color("0d1622", .66f) };
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _screen.AddChild(shade);
        _screen.AddChild(_cover = new Cover { Book = this });
        for (int i = 0; i < Titles.Length; i++)
        {
            var one = (Leaf)i;
            var tab = new Tab { Name = Titles[i] + "Tab", Book = this, Leaf = one, Title = Titles[i], Position = new Vector2(300f + i * 170f, 24f), Size = new Vector2(160f, 50f) };
            tab.Pressed += () => { if (Page != one) Turn(one); };
            _cover.AddChild(tab);
        }
        _screen.Resized += Fit;
        Page = Allowed(leaf) ? leaf : Leaf.Log;
        Fill();
    }

    public void Close()
    {
        if (!Open) return;
        Open = false;
        PauseGame(false);
        Sfx.Ui("satchel_shut");
        if (DisplayServer.GetName() != "headless") Input.MouseMode = Input.MouseModeEnum.Captured;
        _screen.QueueFree();
        (_screen, _cover, _map, _about, _log) = (null, null, null, null, null);
    }

    private void Turn(Leaf leaf)
    {
        if (!Allowed(leaf)) return;
        Page = leaf;
        Sfx.Ui("page_turn");
        Fill();
    }

    private void Fill()
    {
        foreach (var old in new Control[] { _map, _about, _log }) if (old != null) { _cover.RemoveChild(old); old.QueueFree(); }
        (_map, _about, _log) = (null, null, null);
        // Before they join the tree, so that both are built in their right size.
        var size = Measure();
        if (Page == Leaf.Map)
        {
            _map = new MapView { Name = "MapView", Position = new Vector2(24f, Head + 8f), Size = new Vector2(size.X - Side - 48f, size.Y - Head - Foot - 16f) };
            _about = new About { Name = "About", Map = _map, Position = new Vector2(size.X - Side + 4f, Head + 20f), Size = new Vector2(Side - 34f, size.Y - Head - Foot - 40f) };
            _map.Changed = _about.QueueRedraw;
            _map.Picked = Look;
            _cover.AddChild(_map);
            _cover.AddChild(_about);
        }
        else _cover.AddChild(_log = new LogPage { Name = "LogPage", Position = new Vector2(24f, Head + 8f), Size = new Vector2(size.X - 48f, size.Y - Head - Foot - 16f) });
        Fit();
        foreach (var child in _cover.GetChildren()) (child as Tab)?.QueueRedraw();
    }

    /// <summary>As large as the window allows. In a very small one everything becomes smaller.</summary>
    private Vector2 Measure()
    {
        var room = GetViewport().GetVisibleRect().Size - new Vector2(56f, 44f);
        return new Vector2(Mathf.Clamp(room.X, 1160f, 2300f), Mathf.Clamp(room.Y, 640f, 1320f));
    }

    private void Fit()
    {
        if (_cover == null) return;
        var (size, room) = (Measure(), GetViewport().GetVisibleRect().Size);
        float scale = Mathf.Min(1f, Mathf.Min((room.X - 24f) / size.X, (room.Y - 24f) / size.Y));
        (_cover.Size, _cover.Scale, _cover.Position) = (size, Vector2.One * scale, ((room - size * scale) / 2f).Round());
        if (_map != null) _map.Size = new Vector2(size.X - Side - 48f, size.Y - Head - Foot - 16f);
        if (_about != null) (_about.Position, _about.Size) = (new Vector2(size.X - Side + 4f, Head + 20f), new Vector2(Side - 34f, size.Y - Head - Foot - 40f));
        if (_log != null) _log.Size = new Vector2(size.X - 48f, size.Y - Head - Foot - 16f);
        _cover.QueueRedraw();
    }

    /// <summary>From a place on the map to what has been read there.</summary>
    private void Look()
    {
        if (_map?.Chosen is not { } place) return;
        Turn(Leaf.Log);
        _log.Choose(place);
    }

    /// <summary>From a chapter to its place on the map.</summary>
    private void Find()
    {
        if (_log?.Place is not { } at || !Allowed(Leaf.Map)) return;
        Turn(Leaf.Map);
        _map.LookAt(at);
    }

    public override void _ExitTree()
    {
        if (Open) PauseGame(false);
    }

    // For the tests.
    public string PageName => Page.ToString();
    public string Chosen => _map?.ChosenId ?? "";

    // ---- parts of the screen --------------------------------------------------------------------------
    private sealed partial class Cover : Control
    {
        public TravelBook Book;

        public override void _Draw()
        {
            var font = ThemeDB.FallbackFont;
            var edge = new Rect2(Vector2.Zero, Size);
            DrawRect(edge.Grow(6f), new Color("090f19", .65f));
            DrawRect(edge, new Color("603e32"));
            DrawRect(edge.Grow(-2f), new Color("906043"), false, 3f);
            DrawRect(edge.Grow(-14f), new Color("342523"));
            DrawRect(edge.Grow(-17f), new Color("192d38"));
            DrawRect(new Rect2(20f, Head, Size.X - 40f, Size.Y - Head - Foot), MapSigns.Ink);
            foreach (float y in new[] { 9f, Size.Y - 9f }) DrawDashedLine(new Vector2(9f, y), new Vector2(Size.X - 9f, y), new Color(MapSigns.Gold, .5f), 1.4f, 6f);
            foreach (float x in new[] { 9f, Size.X - 9f })
            {
                DrawDashedLine(new Vector2(x, 9f), new Vector2(x, Size.Y - 9f), new Color(MapSigns.Gold, .5f), 1.4f, 6f);
                foreach (float y in new[] { 11f, Size.Y - 11f })
                {
                    MapSigns.Rhomb(this, new Vector2(x, y), 13f, new Color("bb8040"));
                    MapSigns.Rhomb(this, new Vector2(x, y), 8f, MapSigns.Gold);
                    MapSigns.Rhomb(this, new Vector2(x, y), 5f, new Color("278e83"));
                }
            }
            DrawString(font, new Vector2(30f, 61f), Lang.T("Travel book"), HorizontalAlignment.Left, -1, 32, MapSigns.Gold);
            string date = GameState.Date(GameState.Day, GameState.Hour);
            if (GameState.Place != "") date = GameState.Line(GameState.Day, GameState.Hour, GameState.Place);
            DrawString(font, new Vector2(Size.X - 630f, 58f), date, HorizontalAlignment.Right, 600f, 17, new Color(MapSigns.Gold, .85f));
            foreach (float y in new[] { Head - 1f, Size.Y - Foot + 1f }) DrawLine(new Vector2(24f, y), new Vector2(Size.X - 24f, y), new Color(MapSigns.Gold, .35f), 1.5f, true);
            string keys = Lang.K(Book.Page == Leaf.Map
                ? "{page}   turn the page        {zoom}   closer or further        {use}   where I am        {ui_accept}   what I have read there        {ui_cancel}   close"
                : "{page}   turn the page        {ui_accept}   show it on the map        {ui_cancel}   close");
            int size = 16;
            while (size > 11 && font.GetStringSize(keys, HorizontalAlignment.Left, -1, size).X > Size.X - 60f) size--;
            DrawString(font, new Vector2(30f, Size.Y - 24f), keys, HorizontalAlignment.Left, -1, size, new Color(MapSigns.Pale, .72f));
        }

        public override void _Input(InputEvent e)
        {
            if (e is InputEventKey or InputEventJoypadButton) QueueRedraw();
        }
    }

    private sealed partial class Tab : Button
    {
        public TravelBook Book;
        public Leaf Leaf;
        public string Title = "";

        public Tab()
        {
            (Flat, FocusMode) = (true, FocusModeEnum.None);
            foreach (string look in new[] { "normal", "hover", "pressed", "focus", "disabled", "hover_pressed" }) AddThemeStyleboxOverride(look, MenuCard.Bare);
        }
        public override void _Ready() { MouseEntered += QueueRedraw; MouseExited += QueueRedraw; }

        public override void _Draw()
        {
            var font = ThemeDB.FallbackFont;
            bool on = Book.Page == Leaf;
            string title = Lang.T(Title);
            float w = font.GetStringSize(title, HorizontalAlignment.Left, -1, 23).X, c = Size.X / 2f;
            DrawString(font, new Vector2(c - w / 2f, 35f), title, HorizontalAlignment.Left, -1, 23, on ? MapSigns.Gold : new Color(MapSigns.Pale, !Book.Allowed(Leaf) ? .2f : IsHovered() ? .85f : .5f));
            if (!on) return;
            DrawLine(new Vector2(c - w / 2f - 12f, 57f), new Vector2(c + w / 2f + 12f, 57f), MapSigns.Gold, 3f, true);
            MapSigns.Rhomb(this, new Vector2(c, 57f), 7f, MapSigns.Jade);
        }
    }

    /// <summary>Beside the map: what is known about the place one points at, or how much has been found.</summary>
    private sealed partial class About : Control
    {
        public MapView Map;

        public override void _Draw()
        {
            var font = ThemeDB.FallbackFont;
            float y = 0f, w = Size.X;
            void Text(string text, int points, Color color, float gap = 6f)
            {
                foreach (string line in PouchHud.Wrap(font, text, w, points))
                {
                    y += points + gap;
                    DrawString(font, new Vector2(0, y), line, HorizontalAlignment.Left, -1, points, color);
                }
            }
            if (Map.Chosen is { } place)
            {
                DrawRect(new Rect2(0, 0, w, 118f), new Color("223945"));
                DrawArc(new Vector2(w / 2f, 59f), 49f, 0, Mathf.Tau, 60, new Color(MapSigns.Gold, .2f), 1.5f, true);
                MapSigns.Draw(this, place, new Vector2(w / 2f, 59f), 27f);
                y = 126f;
                Text(Lang.T(place.Name), 24, MapSigns.Gold, 8f);
                y += 4f;
                Text(KindLine(place), 16, new Color(MapSigns.Pale, .75f));
                Text(State(place), 16, place.Finished ? MapSigns.Jade : MapSigns.Gold);
                y += 14f;
                DrawLine(new Vector2(0, y), new Vector2(w, y), new Color(MapSigns.Gold, .3f), 1.5f, true);
                y += 8f;
                var words = LogPage.About(place).ToList();
                if (place.Kind == Atlas.Kind.Puzzle && Guide.Of(place.Id) is { } page)
                {
                    if (Guide.Shows(place.Id))
                    {
                        Text(Lang.T(page.Mood), 15, new Color(MapSigns.Gold, .7f));
                        y += 6f;
                        Text(Lang.K(page.Task), 16, new Color(MapSigns.Pale, .93f));
                    }
                    else Text(Lang.T(Guide.Unread), 16, new Color(MapSigns.Pale, .5f));
                    y += 8f;
                    var missing = Guide.Missing(place.Id);
                    if (missing.Count > 0) Text(Lang.T("You still need:"), 16, new Color("ffa050"));
                    foreach (string what in missing) Text("•  " + what, 16, new Color("ffa050"));
                    if (missing.Count > 0) y += 8f;
                    if (Guide.Hinted(place.Id)) { Text(Lang.T(Guide.HintHead), 16, MapSigns.Jade); Text(Lang.K(page.Hint), 16, MapSigns.Jade.Lerp(MapSigns.Pale, .55f)); y += 8f; }
                }
                else if (words.Count == 0) { Text(Lang.T("Nothing read here yet."), 16, new Color(MapSigns.Pale, .5f)); return; }
                for (int i = 0; i < words.Count; i++)
                {
                    float need = PouchHud.Wrap(font, Lang.T(words[i].Text), w, 16).Count * 22f + 12f;
                    if (i > 0 && y + need > Size.Y - 26f) { Text(Lang.N("One more in the log.", "{0} more in the log.", words.Count - i), 15, new Color(MapSigns.Gold, .8f)); return; }
                    Text(Lang.T(words[i].Text), 16, new Color(MapSigns.Pale, .93f));
                    y += 12f;
                }
                return;
            }
            Text(Map.Here == null ? Lang.T("This place is on no map.") : Map.Inside != "" ? Lang.T("You are here:   {0}", Lang.T(Map.Inside)) : Lang.T("You are here:   {0}", Lang.T(GameState.Place)), 18, MapSigns.Gold);
            y += 16f;
            foreach (var kind in Shelves)
            {
                var found = Atlas.Found.Where(f => f.Place.Kind == kind.Kind).Select(f => f.Place).ToList();
                y += 14f;
                float middle = y + 9f;
                MapSigns.Draw(this, found.FirstOrDefault(p => !p.Finished) ?? Atlas.All.First(p => p.Kind == kind.Kind), new Vector2(17f, middle), 11f, found.Count > 0 ? 1f : .35f);
                DrawString(font, new Vector2(46f, middle + 6f), Lang.T(kind.Name), HorizontalAlignment.Left, -1, 17, new Color(MapSigns.Pale, found.Count > 0 ? .95f : .4f));
                string count = kind.Kind is Atlas.Kind.Fire or Atlas.Kind.Lookout or Atlas.Kind.Landmark ? found.Count.ToString() : Lang.T("{0}, done {1}", found.Count, found.Count(p => p.Finished));
                DrawString(font, new Vector2(0, middle + 6f), count, HorizontalAlignment.Right, w, 16, new Color(MapSigns.Gold, found.Count > 0 ? .95f : .4f));
                y += 20f;
            }
            y += 22f;
            Text(Lang.T("Whatever you come close to appears here by itself. Land you have not seen yet has no colours."), 15, new Color(MapSigns.Pale, .6f));
        }
    }

    // [texts]
    private static readonly (Atlas.Kind Kind, string Name)[] Shelves =
    {
        (Atlas.Kind.Dungeon, "Dungeons"), (Atlas.Kind.Puzzle, "Puzzles"), (Atlas.Kind.Secret, "Hidden treasures"), (Atlas.Kind.Fire, "Camp fires"),
        (Atlas.Kind.Lookout, "Lookouts"), (Atlas.Kind.Landmark, "Landmarks"), (Atlas.Kind.Hold, "Enemy camps"), (Atlas.Kind.Giant, "Giants"),
    };
    // [/texts]

    /// <summary>What kind of place it is, in the language of the player.</summary>
    public static string KindLine(Atlas.Place place) => place.Kind switch
    {
        Atlas.Kind.Dungeon => Lang.T("Dungeon"),
        Atlas.Kind.Puzzle => Lang.T("Puzzle {0} of {1}:   {2}", place.Number, Atlas.TrailOf(place.Trail).Puzzles.Length, Lang.T(Atlas.TrailOf(place.Trail).Title)),
        Atlas.Kind.Secret => Lang.T("Hidden treasure"),
        Atlas.Kind.Fire => Lang.T("Camp fire"),
        Atlas.Kind.Lookout => Lang.T("Lookout"),
        Atlas.Kind.Hold => Lang.T("Enemy camp"),
        Atlas.Kind.Giant => Lang.T("Giant"),
        _ => Lang.T("Landmark"),
    };

    /// <summary>How things stand there.</summary>
    public static string State(Atlas.Place place) => (place.Kind, place.Finished) switch
    {
        (Atlas.Kind.Dungeon, true) => Lang.T("Finished"),
        (Atlas.Kind.Dungeon, _) => Lang.T("Not finished yet"),
        (Atlas.Kind.Puzzle, true) => Lang.T("Solved"),
        (Atlas.Kind.Puzzle, _) => Lang.T("Not solved yet"),
        (Atlas.Kind.Secret, true) => Lang.T("You have its treasure"),
        (Atlas.Kind.Secret, _) => Lang.T("Its treasure is still there"),
        (Atlas.Kind.Hold, true) => Lang.T("Cleared once"),
        (Atlas.Kind.Hold, _) => Lang.T("Not cleared yet"),
        (Atlas.Kind.Giant, true) => Lang.T("Beaten"),
        (Atlas.Kind.Giant, _) => Lang.T("Not beaten yet"),
        (Atlas.Kind.Fire, _) => Lang.T("You can rest here."),
        _ => "",
    };
}
