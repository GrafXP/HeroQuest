using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.World;

namespace HeroQuest.UI;

/// <summary>
/// The open satchel: arms, provisions, keepsakes and treasures. The game waits meanwhile. The hero himself stands on
/// the left, wearing his current gear. Mouse, keyboard and gamepad share one highlight.
/// </summary>
public partial class SatchelMenu : CanvasLayer
{
    private static readonly Color Ink = new("172435"), Gold = new("ffe2a1"), Jade = new("60f5d2"), Pale = new(.93f, .98f, .95f), Red = new("ff5d56");
    // [texts]
    private static readonly string[] Titles = { "Arms", "Provisions", "Keepsakes", "Treasures" };
    // [/texts]
    private const float Wide = 1240f, High = 700f;
    private const int Columns = 5;

    public bool Open { get; private set; }
    public Shelf Page { get; private set; } = Shelf.Arms;
    /// <summary>The thing under the highlight, or "".</summary>
    public string Chosen { get; private set; } = "";

    private PlayerController _player;
    private Control _screen, _board;
    private GridContainer _grid;
    private Leaf _leaf;
    private Ledger _ledger;
    private readonly List<Tab> _tabs = new();
    private SatchelPortrait _portrait;
    private string _note = "";
    private float _noteTime;

    public override void _Ready()
    {
        Layer = 13;
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Input(InputEvent e)
    {
        if (!Open)
        {
            if (!e.IsActionPressed(GameInput.Satchel) || GetTree().Paused) return;
            _player = DungeonDirector.Hero(this);
            if (_player == null || _player.Current is PlayerController.State.Dead or PlayerController.State.Viewer or PlayerController.State.Aim or PlayerController.State.Rest or PlayerController.State.Find) return;
            Show(true);
        }
        else if (e.IsActionPressed(GameInput.Satchel) || e.IsActionPressed(GameInput.Pause) || e.IsActionPressed("ui_cancel")) Show(false);
        else if (e is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Q } or InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.LeftShoulder }) Turn(-1);
        else if (e is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.E } or InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.RightShoulder }) Turn(1);
        // The map and the log are a book of their own, one key away.
        else if (e.IsActionPressed(GameInput.Map) || e is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.LeftStick }) Over(TravelBook.Leaf.Map);
        else if (e.IsActionPressed(GameInput.Log)) Over(TravelBook.Leaf.Log);
        else if (e.IsActionPressed(GameInput.Eat)) AtHand();
        else if (e is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.G } or InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.X }) Drop();
        else return;
        GetViewport().SetInputAsHandled();
    }

    private void Over(TravelBook.Leaf leaf)
    {
        if (GetParent().GetNodeOrNull<TravelBook>("TravelBook") is not { } book || !book.Allowed(leaf)) return;
        Show(false);
        book.Show(leaf);
    }

    // For the tests, which cannot see the satchel itself.
    public int Count(string id) => Satchel.Count(id);
    public bool Has(string id) => Satchel.Has(id);
    public int Put(string id, int count) => Satchel.Add(id, count);
    public int Room => Satchel.Room;
    public string AtHandNow => Satchel.Quick;
    public int Places => _grid?.GetChildCount() ?? 0;
    public string PageName => Page.ToString();
    public void Begin(bool full) => GameState.Begin(full);
    public bool Keep() => Journal.Write();
    public void KeepSoon() => Journal.Soon();
    public string Saves => Journal.Folder;

    // ---- opening and turning ----------------------------------------------------------------------
    // Change the players' pause mode while the tree is running, on both edges.
    private void PauseGame(bool open)
    {
        if (!open) GetTree().Paused = false;
        Sfx.InventoryMix(open);
        if (open) GetTree().Paused = true;
    }

    private void Show(bool open)
    {
        Open = open;
        PauseGame(open);
        Sfx.Ui(open ? "satchel_open" : "satchel_shut");
        if (DisplayServer.GetName() != "headless") Input.MouseMode = open ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
        if (!open)
        {
            _screen.QueueFree();
            (_screen, _portrait) = (null, null);
            return;
        }
        Build();
        Fill();
    }

    public void Turn(int by)
    {
        Page = (Shelf)Mathf.PosMod((int)Page + by, 4);
        Sfx.Ui("page_turn");
        Fill();
    }

    private void Build()
    {
        AddChild(_screen = new Control());
        _screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color("0d1622", .66f) };
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _screen.AddChild(shade);
        _screen.AddChild(_board = new Board { AnchorLeft = .5f, AnchorRight = .5f, AnchorTop = .5f, AnchorBottom = .5f, OffsetLeft = -Wide / 2f, OffsetRight = Wide / 2f, OffsetTop = -High / 2f, OffsetBottom = High / 2f });
        var board = _board;
        board.PivotOffset = new Vector2(Wide, High) * .5f;
        void Fit()
        {
            var size = GetViewport().GetVisibleRect().Size;
            board.Scale = Vector2.One * Mathf.Min(1f, Mathf.Min(size.X / (Wide + 36f), size.Y / (High + 36f)));
        }
        _screen.Resized += Fit;
        Fit();
        _tabs.Clear();
        for (int i = 0; i < 4; i++)
        {
            int page = i;
            var tab = new Tab { Name = Titles[i], Title = Titles[i], Position = new Vector2(392f + i * 196f, 26f), Size = new Vector2(190f, 50f) };
            tab.Pressed += () => { if ((int)Page != page) Turn(page - (int)Page); };
            _board.AddChild(tab);
            _tabs.Add(tab);
        }
        _board.AddChild(_portrait = new SatchelPortrait
        {
            Name = "Portrait", Hero = _player, Position = new Vector2(28f, 92f), Size = new Vector2(330f, 520f),
        });

        _grid = new GridContainer { Columns = Columns, Position = new Vector2(392f, 104f) };
        _grid.AddThemeConstantOverride("h_separation", 10);
        _grid.AddThemeConstantOverride("v_separation", 10);
        _board.AddChild(_grid);
        _board.AddChild(_ledger = new Ledger { Menu = this, Position = new Vector2(392f, 330f), Size = new Vector2(500f, 282f) });
        _board.AddChild(_leaf = new Leaf { Menu = this, Position = new Vector2(914f, 92f), Size = new Vector2(298f, 520f) });
    }

    /// <summary>Lays the things of the page out again. The highlight stays where it was, if it can.</summary>
    private void Fill()
    {
        int at = 0;
        foreach (var card in _grid.GetChildren())
        {
            if (card is Slot { } s && s.HasFocus()) at = s.GetIndex();
            _grid.RemoveChild(card);
            card.QueueFree();
        }
        foreach (var tab in _tabs) tab.On = tab.Title == Titles[(int)Page];
        var things = new List<(string Id, int Count, bool Have)>();
        switch (Page)
        {
            case Shelf.Arms:
                foreach (var item in Items.All.Where(i => i.Shelf == Shelf.Arms)) things.Add((item.Id, 1, Satchel.Has(item.Id)));
                break;
            case Shelf.Provisions:
                foreach (var slot in Satchel.Food) things.Add((slot.Id, slot.Count, true));
                while (things.Count < Satchel.Room) things.Add(("", 0, false));
                break;
            default:
                foreach (var slot in Satchel.Kept.Where(k => Items.Of(k.Id).Shelf == Page)) things.Add((slot.Id, slot.Count, true));
                while (things.Count < Columns) things.Add(("", 0, false));
                break;
        }
        foreach (var (id, count, have) in things)
        {
            var slot = new Slot { Menu = this, Id = id, Count = count, Have = have, Edible = Page == Shelf.Provisions };
            slot.FocusEntered += () => Choose(slot);
            slot.Pressed += Act;
            _grid.AddChild(slot);
        }
        var first = (Slot)_grid.GetChild(Mathf.Min(at, _grid.GetChildCount() - 1));
        first.GrabFocus();
        Choose(first);
        _ledger.QueueRedraw();
    }

    private void Choose(Slot slot)
    {
        Chosen = slot.Have ? slot.Id : "";
        _note = "";
        _leaf.QueueRedraw();
    }

    // ---- doing something with it --------------------------------------------------------------------
    private static int WeaponOf(string id) => System.Array.FindIndex(Arsenal.All, w => w.Id.ToString().ToLowerInvariant() == id);
    internal bool Worn(string id) => WeaponOf(id) is >= 0 and var i && _player.Weapon.Id == Arsenal.All[i].Id || id == "torch" && _player.TorchOut;

    private void Say(string text)
    {
        (_note, _noteTime) = (Lang.K(text), 6f);
        _leaf.QueueRedraw();
    }

    /// <summary>The main thing one does with what is chosen: carry it, or eat it.</summary>
    private void Act()
    {
        // A second press can arrive after the first one has closed the satchel.
        if (Chosen == "" || _portrait == null) return;
        if (WeaponOf(Chosen) is >= 0 and var weapon)
        {
            if (_player.WeaponAway) { Say("First call your weapon back."); return; }
            _player.Take(weapon);
            _portrait.Equip();
            Sfx.Ui("satchel_put");
            foreach (var card in _grid.GetChildren()) ((Slot)card).QueueRedraw();
            _leaf.QueueRedraw();
            return;
        }
        if (Page != Shelf.Provisions) return;
        if (Music.Fighting) { Say("Not in a fight. {eat} eats what is at hand, if there is time."); return; }
        if (!_player.Useful(Chosen)) { Say("It would do nothing for you now."); return; }
        string id = Chosen;
        if (!Satchel.Remove(id)) return;
        _player.Digest(id);
        Sfx.Ui("eat");
        Fill();
    }

    /// <summary>Puts a provision where one key reaches it.</summary>
    private void AtHand()
    {
        if (Page != Shelf.Provisions || Chosen == "") return;
        Satchel.Quick = Chosen;
        Sfx.Ui("satchel_put");
        foreach (var card in _grid.GetChildren()) ((Slot)card).QueueRedraw();
        _leaf.QueueRedraw();
    }

    /// <summary>Lays one of them on the ground.</summary>
    private void Drop()
    {
        if (Page != Shelf.Provisions || Chosen == "") return;
        string id = Chosen;
        if (!Satchel.Remove(id)) return;
        Forage.Lay(_player.GetParent(), id, _player.GlobalPosition + _player.Facing * .8f);
        Sfx.Ui("satchel_put");
        Fill();
    }

    public override void _Process(double delta)
    {
        if (!Open || _noteTime <= 0f) return;
        if ((_noteTime -= (float)delta) > 0f) return;
        _note = "";
        _leaf.QueueRedraw();
    }

    public override void _ExitTree()
    {
        if (Open) PauseGame(false);
    }

    // ---- parts of the screen --------------------------------------------------------------------------
    /// <summary>The leather of it all: panel, lines and the row of keys below.</summary>
    private sealed partial class Board : Control
    {
        public override void _Draw()
        {
            var font = ThemeDB.FallbackFont;
            var edge = new Rect2(Vector2.Zero, Size);
            DrawRect(edge.Grow(6f), new Color("090f19", .65f));
            DrawRect(edge, new Color("603e32"));
            DrawRect(edge.Grow(-2f), new Color("906043"), false, 3f);
            DrawRect(edge.Grow(-16f), new Color("342523"));
            DrawRect(edge.Grow(-19f), new Color("192d38"));
            DrawRect(new Rect2(20, 81, Size.X - 40, 546), Ink);
            DrawRect(new Rect2(903, 83, 318, 543), new Color("101e2d"));
            DrawRect(new Rect2(380, 93, 524, 520), new Color("263749"));
            foreach (int side in new[] { -1, 1 })
            {
                var a = new Vector2(side < 0 ? 9 : Size.X - 9, 9);
                var b = new Vector2(9, side < 0 ? 9 : Size.Y - 9);
                DrawDashedLine(a, a + Vector2.Down * (Size.Y - 18), new Color(Gold, .58f), 1.4f, 6);
                DrawDashedLine(b, b + Vector2.Right * (Size.X - 18), new Color(Gold, .58f), 1.4f, 6);
                foreach (var y in new[] { 11f, Size.Y - 11f })
                {
                    var c = new Vector2(a.X, y);
                    Rhomb(this, c, 13f, new Color("bb8040"));
                    Rhomb(this, c, 8f, Gold);
                    Rhomb(this, c, 5f, new Color("278e83"));
                }
            }
            foreach (var x in new[] { 369f, 902f })
            {
                DrawLine(new(x, 87), new(x, 620), new Color(Gold, .18f), 1.4f);
                foreach (var y in new[] { 104f, 596f })
                {
                    DrawRect(new Rect2(x - 9, y, 18, 12), new Color("82503a"));
                    DrawCircle(new(x, y + 6), 3f, Gold);
                }
            }
            DrawString(font, new Vector2(28f, 62f), Lang.T("Satchel"), HorizontalAlignment.Left, -1, 34, Gold);
            DrawLine(new Vector2(28f, 80f), new Vector2(Size.X - 28f, 80f), new Color(Gold, .35f), 1.5f, true);
            DrawRect(new Rect2(27f, 91f, 332f, 522f), new Color(Gold, .35f), false, 1.5f, true);
            DrawLine(new Vector2(28f, 628f), new Vector2(Size.X - 28f, 628f), new Color(Gold, .35f), 1.5f, true);
            DrawString(font, new Vector2(28f, 664f), GameState.Date(GameState.Day, GameState.Hour), HorizontalAlignment.Left, -1, 17, new Color(Gold, .85f));
            DrawString(font, new Vector2(392f, 664f), Lang.K("{page}   turn the page          {book}   map and log          {ui_cancel}   close"), HorizontalAlignment.Left, -1, 17, new Color(Pale, .7f));
        }

        public override void _Input(InputEvent e)
        {
            if (e is InputEventKey or InputEventJoypadButton) QueueRedraw();
        }
    }

    private static void Rhomb(CanvasItem c, Vector2 at, float r, Color color) =>
        c.DrawColoredPolygon(new[] { at + Vector2.Up * r, at + Vector2.Right * r * .79f, at + Vector2.Down * r, at + Vector2.Left * r * .79f }, color);

    private abstract partial class Bare : Button
    {
        protected Bare()
        {
            Flat = true;
            foreach (string look in new[] { "normal", "hover", "pressed", "focus", "disabled", "hover_pressed" }) AddThemeStyleboxOverride(look, MenuCard.Bare);
        }
    }

    private sealed partial class Tab : Bare
    {
        public string Title = "";
        private bool _on;
        public bool On { set { _on = value; QueueRedraw(); } }

        public Tab() => FocusMode = FocusModeEnum.None;
        public override void _Ready() { MouseEntered += QueueRedraw; MouseExited += QueueRedraw; }

        public override void _Draw()
        {
            var font = ThemeDB.FallbackFont;
            var tone = _on ? Gold : new Color(Pale, IsHovered() ? .85f : .5f);
            string title = Lang.T(Title);
            float w = font.GetStringSize(title, HorizontalAlignment.Left, -1, 21).X;
            DrawString(font, new Vector2(Size.X / 2f - w / 2f, 34f), title, HorizontalAlignment.Left, -1, 21, tone);
            if (!_on) return;
            DrawLine(new Vector2(Size.X / 2f - w / 2f - 12f, 54f), new Vector2(Size.X / 2f + w / 2f + 12f, 54f), Gold, 3f, true);
            Rhomb(this, new Vector2(Size.X / 2f, 54f), 7f, Jade);
        }
    }

    private sealed partial class Slot : Bare
    {
        public SatchelMenu Menu;
        public string Id = "";
        public int Count;
        public bool Have, Edible;
        private float _lit;

        public override void _Ready()
        {
            CustomMinimumSize = new Vector2(92f, 92f);
            MouseEntered += GrabFocus;
            FocusEntered += () => Sfx.Ui("lock_on");
            _lit = HasFocus() ? 1f : 0f;
        }

        public override void _Process(double delta)
        {
            float before = _lit;
            _lit = Mathf.MoveToward(_lit, HasFocus() ? 1f : 0f, (float)delta * 8f);
            if (!Mathf.IsEqualApprox(before, _lit)) QueueRedraw();
        }

        public override void _Draw()
        {
            var font = ThemeDB.FallbackFont;
            var r = new Rect2(Vector2.Zero, Size);
            DrawRect(r, new Color("0e1d2c"));
            DrawRect(r.Grow(-5f), new Color("1c303e"));
            foreach (var pt in new[] { new Vector2(7, 7), Size - new Vector2(7, 7), new Vector2(Size.X - 7, 7), new Vector2(7, Size.Y - 7) })
                Rhomb(this, pt, 2.7f, new Color(Gold, .35f + _lit * .6f));
            if (_lit > 0f) DrawRect(r, new Color(Gold, .13f * _lit));
            DrawRect(r.Grow(-1f), new Color(Gold, Mathf.Lerp(.22f, 1f, _lit)), false, Mathf.Lerp(1.2f, 2.5f, _lit), true);
            var c = Size / 2f;
            if (Id == "")
            {
                Rhomb(this, c, 5f, new Color(Gold, .16f));
                return;
            }
            if (!Have)
            {
                Glyphs.Draw(this, Id, c, 1.05f, .75f, tone: new Color("617584"));
                return;
            }
            Glyphs.Draw(this, Id, c - new Vector2(0, Edible ? 3f : 0f), 1.05f + .1f * _lit);
            if (Count > 1 || Edible)
            {
                string n = Count.ToString();
                float w = font.GetStringSize(n, HorizontalAlignment.Left, -1, 18).X;
                DrawString(font, new Vector2(Size.X - w - 7f, Size.Y - 8f) + Vector2.One * 1.5f, n, HorizontalAlignment.Left, -1, 18, new Color(0, 0, 0, .7f));
                DrawString(font, new Vector2(Size.X - w - 7f, Size.Y - 8f), n, HorizontalAlignment.Left, -1, 18, Gold);
            }
            // In the hand, or at hand.
            if (Edible ? Satchel.Quick == Id : Menu.Worn(Id)) { Rhomb(this, new Vector2(14f, 16f), 9f, Gold); Rhomb(this, new Vector2(14f, 16f), 6f, Jade); }
        }
    }

    /// <summary>How the hero is, and below the treasures how far the gifts of the wardens have come together.</summary>
    private sealed partial class Ledger : Control
    {
        public SatchelMenu Menu;

        public override void _Draw()
        {
            var font = ThemeDB.FallbackFont;
            var hero = Menu._player;
            float w = Size.X, y = Size.Y - 118f;
            if (Menu.Page == Shelf.Treasures) Gifts(font);
            else
            {
                // Below the last row of things.
                int things = Menu.Page switch { Shelf.Keepsakes => Satchel.Kept.Count(k => Items.Of(k.Id).Shelf == Shelf.Keepsakes), Shelf.Provisions => Satchel.Room, _ => 7 };
                Hills(things > 10 ? 86f : things > 5 ? -4f : -103f);
            }
            DrawLine(new Vector2(0, y - 26f), new Vector2(w, y - 26f), new Color(Gold, .22f), 1.5f, true);
            void Row(string name, float at) => DrawString(font, new Vector2(0, at + 6f), name, HorizontalAlignment.Left, -1, 17, new Color(Gold, .85f));
            if (Menu.Page == Shelf.Treasures) DrawString(font, new Vector2(0, Size.Y + 52f), Lang.T("Animals met   {0} of {1}", GameState.Met.Count, Wild.Bestiary.All.Length), HorizontalAlignment.Right, w, 17, new Color(Gold, .85f));
            if (Menu.Page == Shelf.Keepsakes && GameState.Beaten > 0) DrawString(font, new Vector2(0, Size.Y + 52f), Lang.T("Enemies beaten   {0}", GameState.Beaten), HorizontalAlignment.Right, w, 17, new Color(Gold, .85f));
            Row(Lang.T("Hearts"), y);
            float step = Mathf.Min(33f, (w - 104f) / Mathf.Max(1, hero.MaxHearts));
            for (int i = 0; i < hero.MaxHearts; i++) Glyphs.Draw(this, "heart", new Vector2(110f + i * step, y), .44f, 1f, shadow: i >= hero.Hearts);
            y += 42f;
            Row(Lang.T("Breath"), y);
            float full = Mathf.Min(w - 100f, hero.MaxStamina * 2.2f);
            DrawRect(new Rect2(96f, y - 6f, full, 12f), new Color(.045f, .085f, .13f, .95f));
            DrawRect(new Rect2(96f, y - 6f, full * hero.Stamina / hero.MaxStamina, 12f), Jade);
            DrawRect(new Rect2(96f, y - 6f, full, 12f), new Color(Gold, .5f), false, 1.2f, true);
            y += 42f;
            Row(Lang.T("Arrows"), y);
            for (int i = 0; i < hero.MaxArrows; i++)
            {
                var p = new Vector2(100f + i * 11.5f, y);
                var c = new Color(Gold, i < hero.Arrows ? .95f : .18f);
                DrawLine(p + Vector2.Down * 9f, p + Vector2.Up * 7f, c, 1.8f, true);
                DrawColoredPolygon(new[] { p + new Vector2(-3f, -6f), p + new Vector2(0, -12f), p + new Vector2(3f, -6f) }, c);
            }
        }

        // A thread of gold across the lining, behind the five hanging seals.
        private void Gifts(Font font)
        {
            string[] gifts = { "glider", "bow", "axe", "greatsword", "spear" };
            DrawString(font, new(0, -70), Lang.T("The five gifts"), HorizontalAlignment.Center, Size.X, 21, Gold);
            foreach (float x in new[] { 6f, 338f })
            {
                DrawLine(new(x, -76), new(x + 156, -76), new Color(Gold, .44f), 1.4f);
                Rhomb(this, new(x + 78, -76), 5f, Gold);
            }
            Vector2 Chain(float t) => new(46f + 102f * t, -25f + 40f * (1f - Mathf.Pow((t - 2) / 2f, 2)));
            for (int j = 0; j < 40; j++)
            {
                var a = Chain(j * .1f);
                var b = Chain((j + 1) * .1f);
                DrawLine(a, b, new Color("a97944"), 2.8f, true);
                if (j % 2 == 0) Rhomb(this, b, 4.5f, Gold);
            }
            for (int i = 0; i < gifts.Length; i++)
            {
                bool have = Satchel.Has(gifts[i]);
                var link = Chain(i);
                var c = link + Vector2.Down * 54;
                var hue = World.Island.TheSink.Signs[i];
                var trim = have ? Gold : new Color("71828c");
                DrawArc(link + Vector2.Down * 6, 9, 0, Mathf.Tau, 20, trim, 2.8f, true);
                DrawCircle(c, 45f, new Color("101d2a"), true, -1f, true);
                DrawArc(c, 42, 0, Mathf.Tau, 60, trim, 2f, true);
                DrawArc(c, 37, 0, Mathf.Tau, 60, new Color(hue, have ? .95f : .34f), have ? 4f : 1.5f, true);
                foreach (var d in new[] { Vector2.Down, Vector2.Up, Vector2.Left, Vector2.Right })
                    Rhomb(this, c + d * 42, 5f, trim);
                Glyphs.Draw(this, gifts[i], c, .95f, tone: have ? hue.Lightened(.36f) : trim.Darkened(.3f));
            }
        }

        // An embroidered view of the hills. Leave room for every provision slot.
        private void Hills(float top)
        {
            float h = 117f - top;
            var sun = new Vector2(335, top + h * .39f);
            DrawArc(sun, h * .24f, 0, Mathf.Tau, 48, new Color(Gold, .43f), 1.5f, true);
            for (int row = 0; row < 3; row++)
            {
                var ridge = new Vector2[19];
                for (int i = 0; i < ridge.Length; i++)
                {
                    float a = (.42f + .21f * row) + .13f * Mathf.Sin(i * 1.4f + row * 3f) + .09f * Mathf.Cos(i * 2.7f + row);
                    ridge[i] = new Vector2(Size.X * i / 18f, top + h * Mathf.Min(a, .98f));
                }
                DrawColoredPolygon(ridge.Append(new(Size.X, 123)).Append(new(0, 123)).ToArray(), new Color(new[] { "365363", "274153", "172e40" }[row]));
                DrawPolyline(ridge, new Color(row == 0 ? Gold : Jade, .26f), 1.4f, true);
            }
        }
    }

    /// <summary>What there is to say about the chosen thing.</summary>
    private sealed partial class Leaf : Control
    {
        public SatchelMenu Menu;

        public override void _Draw()
        {
            var font = ThemeDB.FallbackFont;
            float w = Size.X;
            void Text(ref float y, string text, int points, Color color, float gap = 6f)
            {
                foreach (string line in PouchHud.Wrap(font, text, w, points))
                {
                    DrawString(font, new Vector2(0, y), line, HorizontalAlignment.Left, -1, points, color);
                    y += points + gap;
                }
            }
            float at = 214f;
            if (Menu.Chosen == "")
            {
                string empty = Lang.T(Menu.Page switch
                {
                    Shelf.Arms => "Something is missing here. Others have carried it before you.",
                    Shelf.Provisions => "Room for more.",
                    Shelf.Keepsakes => "Things that belong somewhere else find their place here.",
                    _ => "What stays with you for good.",
                });
                Text(ref at, empty, 17, new Color(Pale, .55f));
                return;
            }
            var item = Items.Of(Menu.Chosen);
            DrawRect(new Rect2(0, 0, w, 168f), new Color("223945"));
            foreach (float x in new[] { 12f, w - 12 })
            {
                DrawDashedLine(new(x, 8), new(x, 160), new Color(Gold, .32f), 1.5f, 5f);
                Rhomb(this, new(x, 84), 7, Gold);
            }
            DrawArc(new Vector2(w / 2f, 84f), 72f, 0, Mathf.Tau, 60, new Color(Gold, .2f), 1.5f, true);
            Glyphs.Draw(this, item.Id, new Vector2(w / 2f, 84f), 2f);
            Text(ref at, item.Name, 25, Gold, 8f);
            at += 2f;
            string effect = item.Edible ? Lang.T("Restores {0}", item.Effect) : Blows(item.Id);
            if (item.Edible && item.Hearts + item.Mending == 0 && item.Breath <= 0f || item.Unseen > 0f) effect = char.ToUpperInvariant(item.Effect[0]) + item.Effect[1..];
            if (effect != "") { Text(ref at, effect + ".", 16, Jade); at += 6f; }
            Text(ref at, item.Line, 17, new Color(Pale, .92f), 7f);
            if (item.Hint != "") { at += 6f; Text(ref at, item.Hint, 15, new Color(Pale, .62f)); }

            // What can be done with it, at the bottom.
            float foot = Size.Y - 8f;
            var acts = new List<string>();
            if (Menu.Page == Shelf.Provisions)
            {
                acts.Add(Lang.K("{ui_accept}   eat it now"));
                acts.Add(Lang.K(Satchel.Quick == item.Id ? "at hand:  {eat}" : "{eat}   keep it at hand"));
                acts.Add(Lang.K("{drop}   put one down"));
            }
            else if (WeaponOf(item.Id) >= 0) acts.Add(Lang.K(Menu.Worn(item.Id) ? "in your hand" : "{ui_accept}   take it"));
            for (int i = 0; i < acts.Count; i++) DrawString(font, new Vector2(0, foot - (acts.Count - 1 - i) * 23f), acts[i], HorizontalAlignment.Left, -1, 16, new Color(Gold, .85f));
            if (Menu._note == "") return;
            float y = foot - acts.Count * 23f - 26f;
            foreach (string line in Enumerable.Reverse(PouchHud.Wrap(font, Menu._note, w, 16))) { DrawString(font, new Vector2(0, y), line, HorizontalAlignment.Left, -1, 16, Red); y -= 21f; }
        }

        /// <summary>The strength of a weapon in a few numbers.</summary>
        private static string Blows(string id)
        {
            if (WeaponOf(id) is not (>= 0 and var i)) return "";
            var weapon = Arsenal.All[i];
            if (weapon.Id == WeaponId.Bow) return Lang.T("Arrows do one to three, twice that in the head");
            string text = Lang.T("Blows of {0}", string.Join(", ", weapon.Combo.Select(a => a.Damage)));
            if (weapon.Throw != null && Satchel.Has("axe")) text += Lang.T(", thrown {0}", weapon.Throw.Damage);
            return text + (weapon.Shield ? "" : Lang.T(", both hands"));
        }
    }
}
