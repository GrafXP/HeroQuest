using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Foes;

namespace HeroQuest.UI;

/// <summary>
/// The menu of the arena: a card for every kind of enemy with the number that shall come, and a few rules of the fight.
/// The game waits meanwhile. A click adds one, a right click takes one away, a number sets the number.
/// </summary>
public partial class MusterMenu : CanvasLayer
{
    public Arena Arena;
    private const float Wide = 1410f, High = 768f, Left = 34f, Top = 92f;
    private const int Columns = 6;
    private static readonly Color Ink = new("172435"), Gold = new("ffe2a1"), Jade = new("60f5d2"), Red = new("e2574c");
    private Board _board;
    private readonly List<Card> _cards = new();

    public override void _Ready()
    {
        Layer = 14;
        ProcessMode = ProcessModeEnum.Always;
        var screen = new Control();
        AddChild(screen);
        screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color("0d1622", .66f) };
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        screen.AddChild(shade);
        screen.AddChild(_board = new Board { AnchorLeft = .5f, AnchorRight = .5f, AnchorTop = .5f, AnchorBottom = .5f, OffsetLeft = -Wide / 2f, OffsetRight = Wide / 2f, OffsetTop = -High / 2f, OffsetBottom = High / 2f, PivotOffset = new Vector2(Wide, High) / 2f });
        void Fit()
        {
            var size = GetViewport().GetVisibleRect().Size;
            _board.Scale = Vector2.One * Mathf.Min(1.15f, Mathf.Min(size.X / (Wide + 30f), size.Y / (High + 24f)));
        }
        screen.Resized += Fit;
        Fit();

        // The giants get a row of their own.
        int at = 0;
        foreach (string id in Arena.Roster)
        {
            if (Arena.Giant(id) && at % Columns != 0 && _cards.Count > 0 && !Arena.Giant(_cards[^1].Id)) at += Columns - at % Columns;
            var card = new Card { Name = id, Menu = this, Id = id, Position = new Vector2(Left + at % Columns * 184f, Top + at / Columns * 102f + (Arena.Giant(id) ? 14f : 0f)), Size = new Vector2(176f, 94f) };
            _board.AddChild(card);
            _cards.Add(card);
            at++;
        }
        float x = Left + Columns * 184f + 14f, y = Top;
        for (int i = 0; i < Arena.Picks.Length; i++)
        {
            int which = i;
            var pick = new Choice { Name = ((Arena.Pick)i).ToString(), Title = Arena.Picks[i].Title, Options = Arena.Picks[i].Options, Value = Arena.Chosen[i], Position = new Vector2(x, y), Size = new Vector2(236f, 54f) };
            pick.Changed += value => Arena.Chosen[which] = value;
            _board.AddChild(pick);
            y += 60f;
        }
        y += 12f;
        void Do(string name, string text, System.Action act, bool main = false)
        {
            var button = new Push { Name = name, Title = text, Main = main, Position = new Vector2(x, y), Size = new Vector2(236f, main ? 50f : 40f) };
            button.Pressed += act;
            _board.AddChild(button);
            y += main ? 56f : 46f;
        }
        Do("Send", Lang.Key("Let them in"), () => { Close(); Arena.Send(false); }, true);
        Do("Only", Lang.Key("Only these"), () => { Close(); Arena.Send(true); });
        Do("Empty", Lang.Key("Empty the list"), () => { Arena.Wish.Clear(); Redraw(); Sfx.Ui("page_turn"); });
        Do("Away", Lang.Key("Send everybody away"), () => { Close(); Arena.Clear(); });
        Do("Back", Lang.Key("Back"), Close);

        GetTree().Paused = true;
        Sfx.InventoryMix(true);
        Sfx.Ui("satchel_open");
        if (DisplayServer.GetName() != "headless") Input.MouseMode = Input.MouseModeEnum.Visible;
        _cards[0].GrabFocus();
    }

    private void Redraw()
    {
        foreach (var card in _cards) card.QueueRedraw();
        _board.QueueRedraw();
    }

    public override void _Input(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel") && !e.IsActionPressed(GameInput.Pause) && !e.IsActionPressed(GameInput.Muster)) return;
        GetViewport().SetInputAsHandled();
        Close();
    }

    private void Close()
    {
        if (IsQueuedForDeletion()) return;
        GetTree().Paused = false;
        Arena.Keep();
        Arena.Apply();
        Sfx.Ui("satchel_shut");
        if (DisplayServer.GetName() != "headless") Input.MouseMode = Input.MouseModeEnum.Captured;
        QueueFree();
    }

    public override void _ExitTree()
    {
        Sfx.InventoryMix(false);
        GetTree().Paused = false;
    }

    // ---- drawing --------------------------------------------------------------------------------------------
    /// <summary>The largest size, up to the one that is wanted, at which a line fits.</summary>
    private static int Fitting(string text, int size, float room)
    {
        while (size > 9 && ThemeDB.FallbackFont.GetStringSize(text, HorizontalAlignment.Left, -1, size).X > room) size--;
        return size;
    }

    private static void Rhomb(CanvasItem on, Vector2 c, float r, Color color) =>
        on.DrawColoredPolygon(new[] { c + Vector2.Up * r, c + Vector2.Right * r * .79f, c + Vector2.Down * r, c + Vector2.Left * r * .79f }, color);

    private sealed partial class Board : Control
    {
        public override void _Draw()
        {
            var font = ThemeDB.FallbackFont;
            var edge = new Rect2(Vector2.Zero, Size);
            DrawRect(edge.Grow(6f), new Color("090f19", .65f));
            DrawRect(edge, new Color("603e32"));
            DrawRect(edge.Grow(-2f), new Color("906043"), false, 3f);
            DrawRect(edge.Grow(-13f), new Color("192d38"));
            foreach (var c in new[] { new Vector2(8, 8), new Vector2(Size.X - 8, 8), new Vector2(8, Size.Y - 8), new Vector2(Size.X - 8, Size.Y - 8) })
            {
                Rhomb(this, c, 13f, new Color("bb8040"));
                Rhomb(this, c, 8f, Gold);
            }
            DrawString(font, new Vector2(Left, 62f), Lang.T("Who shall come?"), HorizontalAlignment.Left, -1, 34, Gold);
            string sum = Arena.Total == 0 ? Lang.T("Nobody yet") : Lang.N("One enemy", "{0} enemies", Arena.Total);
            DrawString(font, new Vector2(Left, 60f), sum, HorizontalAlignment.Right, Columns * 184f - 8f, 24, Arena.Total == 0 ? new Color(Gold, .5f) : Jade);
            DrawLine(new Vector2(Left, 77f), new Vector2(Size.X - Left, 77f), new Color(Gold, .4f), 1.5f, true);
            DrawLine(new Vector2(Left + Columns * 184f + 2f, 90f), new Vector2(Left + Columns * 184f + 2f, Size.Y - 58f), new Color(Gold, .2f), 1.5f, true);
            string hint = Keys.Pad ? Lang.T("A   one more          X   one less") : Lang.T("Click   one more          Right click   one less          0 to 9   as many as that");
            DrawString(font, new Vector2(Left, Size.Y - 26f), hint, HorizontalAlignment.Left, -1, 16, new Color(.86f, .95f, .95f, .75f));
        }
    }

    /// <summary>Whatever can be chosen lights up in the same way.</summary>
    private abstract partial class Lit : Button
    {
        protected float Glow { get; private set; }

        protected Lit()
        {
            Flat = true;
            FocusMode = FocusModeEnum.All;
            foreach (string look in new[] { "normal", "hover", "pressed", "focus", "disabled", "hover_pressed" }) AddThemeStyleboxOverride(look, MenuCard.Bare);
        }

        public override void _Ready()
        {
            MouseEntered += GrabFocus;
            FocusEntered += () => Sfx.Ui("lock_on");
        }

        public override void _Process(double delta)
        {
            float before = Glow;
            Glow = Mathf.MoveToward(Glow, HasFocus() ? 1f : 0f, (float)delta * 8f);
            if (!Mathf.IsEqualApprox(before, Glow)) QueueRedraw();
        }
    }

    /// <summary>One kind: its picture, its name, and how many of it.</summary>
    private sealed partial class Card : Lit
    {
        public MusterMenu Menu;
        public string Id;
        private Texture2D _picture;
        private ulong _typed;
        private int Count => Arena.Wish.GetValueOrDefault(Id);

        public override void _Ready()
        {
            base._Ready();
            _picture = GD.Load<Texture2D>($"res://assets/ui/foes/{Id}.png");
        }

        private void Set(int count)
        {
            Arena.Set(Id, count);
            Sfx.Ui("item_take");
            QueueRedraw();
            Menu._board.QueueRedraw();
        }

        public override void _GuiInput(InputEvent e)
        {
            int step = Input.IsKeyPressed(Key.Shift) ? 5 : 1;
            switch (e)
            {
                case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click:
                    Set(Count + (click.Position.X is > 82f and < 108f && click.Position.Y > 56f ? -step : step));
                    break;
                case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }: Set(Count - step); break;
                case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp }: Set(Count + step); break;
                case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown }: Set(Count - step); break;
                case InputEventMouseButton: break;
                case InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.X }: Set(Count - 1); break;
                case InputEventKey { Pressed: true } key when key.PhysicalKeycode is Key.Backspace or Key.Delete or Key.Minus or Key.KpSubtract: Set(Count - step); break;
                case InputEventKey { Pressed: true } key when key.PhysicalKeycode is Key.KpAdd or Key.Equal: Set(Count + step); break;
                case InputEventKey { Pressed: true, Echo: false } key when key.Unicode is >= '0' and <= '9':
                    // Two digits soon after each other are one number.
                    int digit = (int)key.Unicode - '0';
                    ulong now = Time.GetTicksMsec();
                    Set(now - _typed < 900 && Count is > 0 and < 10 ? Count * 10 + digit : digit);
                    _typed = now;
                    break;
                default:
                    if (!e.IsActionPressed("ui_accept", true)) return;
                    Set(Count + step);
                    break;
            }
            AcceptEvent();
        }

        public override void _Draw()
        {
            var font = ThemeDB.FallbackFont;
            var r = new Rect2(Vector2.Zero, Size);
            bool giant = Arena.Giant(Id), on = Count > 0;
            var rim = on ? Jade : giant ? new Color("d98a4a") : Gold;
            DrawRect(r, new Color("0e1d2c"));
            DrawRect(r.Grow(-3f), new Color(giant ? "33272c" : "1c303e"));
            if (on) DrawRect(r.Grow(-3f), new Color(Jade, .1f));
            if (Glow > 0f) DrawRect(r, new Color(Gold, .12f * Glow));
            DrawRect(r.Grow(-1f), new Color(rim, Mathf.Lerp(on ? .75f : .26f, 1f, Glow)), false, Mathf.Lerp(1.2f, 2.5f, Glow), true);
            DrawTextureRect(_picture, new Rect2(4f, 9f, 76f, 76f), false, new Color(1, 1, 1, on || Glow > .5f ? 1f : .82f));
            // The name in one line or two.
            string name = Arena.NameOf(Id);
            var tone = new Color(.93f, .98f, .95f, on ? 1f : .86f);
            const float room = 87f;
            float Long(string text) => font.GetStringSize(text, HorizontalAlignment.Left, -1, 15).X;
            // Cut where both halves come out shortest.
            var (one, two, wide) = (name, "", Long(name));
            for (int i = 1; i < name.Length - 1 && Long(name) > room; i++)
            {
                if (name[i] is not (' ' or '-')) continue;
                string a = name[..(name[i] == '-' ? i + 1 : i)], b = name[(i + 1)..];
                if (Mathf.Max(Long(a), Long(b)) < wide) (one, two, wide) = (a, b, Mathf.Max(Long(a), Long(b)));
            }
            if (two != "")
            {
                int size = Mathf.Min(Fitting(one, 15, room), Fitting(two, 15, room));
                DrawString(font, new Vector2(82f, 24f), one, HorizontalAlignment.Left, -1, size, tone);
                DrawString(font, new Vector2(82f, 42f), two, HorizontalAlignment.Left, -1, size, tone);
            }
            else DrawString(font, new Vector2(82f, 32f), name, HorizontalAlignment.Left, -1, Fitting(name, 15, room), tone);
            float y = 72f;
            DrawLine(new Vector2(90f, y), new Vector2(101f, y), new Color(Gold, on ? .95f : .3f), 2.4f, true);
            DrawLine(new Vector2(152f, y), new Vector2(163f, y), new Color(Gold, .95f), 2.4f, true);
            DrawLine(new Vector2(157.5f, y - 5.5f), new Vector2(157.5f, y + 5.5f), new Color(Gold, .95f), 2.4f, true);
            DrawString(font, new Vector2(104f, y + 9f), Count.ToString(), HorizontalAlignment.Center, 45f, 25, on ? Jade : new Color(Gold, .3f));
        }
    }

    /// <summary>One of several words for one question.</summary>
    private sealed partial class Choice : Lit
    {
        public string Title;
        public string[] Options;
        public int Value;
        public System.Action<int> Changed;

        public override void _Ready()
        {
            base._Ready();
            Pressed += () => Turn(1);
        }

        private void Turn(int by)
        {
            Value = Mathf.PosMod(Value + by, Options.Length);
            Changed?.Invoke(Value);
            Sfx.Ui("item_take");
            QueueRedraw();
        }

        public override void _GuiInput(InputEvent e)
        {
            // Left leads back to the cards. Right goes on to the next word, like pressing it.
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) Turn(-1);
            else if (e.IsActionPressed("ui_right")) Turn(1);
            else return;
            AcceptEvent();
        }

        public override void _Draw()
        {
            var font = ThemeDB.FallbackFont;
            var r = new Rect2(Vector2.Zero, Size);
            DrawRect(r, new Color(Ink, Mathf.Lerp(.6f, .95f, Glow)));
            DrawRect(new Rect2(0, 0, Mathf.Lerp(2f, 4f, Glow), Size.Y), new Color(Gold, Mathf.Lerp(.5f, 1f, Glow)));
            DrawString(font, new Vector2(14f, 20f), Lang.T(Title), HorizontalAlignment.Left, -1, 14, new Color(Gold, .75f));
            string text = Lang.T(Options[Value]);
            DrawString(font, new Vector2(14f, 42f), text, HorizontalAlignment.Left, -1, Fitting(text, 19, Size.X - 44f), Jade);
            var c = new Vector2(Size.X - 16f, Size.Y / 2f + 8f);
            DrawColoredPolygon(new[] { c + new Vector2(-4f, -6f), c + new Vector2(4f, 0f), c + new Vector2(-4f, 6f) }, new Color(Jade, .5f + .5f * Glow));
        }
    }

    private sealed partial class Push : Lit
    {
        public string Title;
        public bool Main;

        public override void _Draw()
        {
            var r = new Rect2(Vector2.Zero, Size);
            DrawRect(r, Main ? new Color("1f6f68", Mathf.Lerp(.8f, 1f, Glow)) : new Color(Ink, Mathf.Lerp(.6f, .95f, Glow)));
            DrawRect(r.Grow(-1f), new Color(Main ? Jade : Gold, Mathf.Lerp(.3f, 1f, Glow)), false, Mathf.Lerp(1.2f, 2.4f, Glow), true);
            string text = Lang.T(Title);
            int size = Fitting(text, Main ? 22 : 17, Size.X - 24f);
            DrawString(ThemeDB.FallbackFont, new Vector2(0, Size.Y / 2f + size * .36f), text, HorizontalAlignment.Center, Size.X, size, new Color(Gold, .85f + .15f * Glow));
        }
    }

    // For the tests.
    public Vector2 CardAt(string id) => _cards.First(c => c.Id == id).GetGlobalTransformWithCanvas() * new Vector2(30f, 30f);
}
