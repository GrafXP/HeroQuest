using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;

namespace HeroQuest.UI;

/// <summary>
/// All journeys, one below the other: go on with one, begin a new one in a free place, copy one, or delete it. Like the page
/// with the settings it takes the place of the menu it is opened from, and gives it back.
/// </summary>
public partial class SlotsPage : VBoxContainer
{
    private Control _menu, _back;
    private Action<string> _go;
    private Action _changed;
    private VBoxContainer _rows;
    private MenuCard _leave;
    /// <summary>The place that was asked about, and when. Nothing is deleted by one press, nor by a double click.</summary>
    private int _asked;
    private float _askedAt, _time;

    /// <param name="menu">The column of cards that makes room.</param>
    /// <param name="back">The card that is chosen again afterwards.</param>
    /// <param name="go">Opens a scene.</param>
    /// <param name="changed">Journeys have come or gone.</param>
    public static void Open(Control menu, Control back, Action<string> go, Action changed)
    {
        var page = new SlotsPage { Name = "SlotsPage", _menu = menu, _back = back, _go = go, _changed = changed };
        foreach (var side in new[] { Side.Left, Side.Top, Side.Right, Side.Bottom })
        {
            page.SetAnchor(side, menu.GetAnchor(side), true);
            page.SetOffset(side, menu.GetOffset(side));
        }
        menu.Visible = false;
        menu.AddSibling(page);
        // Below the curtain, which darkens everything when a journey opens.
        menu.GetParent().MoveChild(page, menu.GetIndex() + 1);
    }

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 9);
        var title = new Label { Text = "Journeys" };
        title.AddThemeFontSizeOverride("font_size", 44);
        title.AddThemeColorOverride("font_color", new Color("ffe2a1"));
        AddChild(title);
        AddChild(_rows = new VBoxContainer());
        _rows.AddThemeConstantOverride("separation", 9);
        AddChild(_leave = new MenuCard { Name = "Back", Title = "Back" });
        _leave.CustomMinimumSize = new Vector2(470, 50);
        _leave.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _leave.Pressed += Close;
        Fill();
        // The one that was played last.
        int last = 1;
        for (int slot = 1; slot <= Journal.Slots; slot++)
            if (!Journal.Free(slot) && (Journal.Free(last) || Journal.Played(slot) > Journal.Played(last))) last = slot;
        Callable.From(() => Focus($"Slot{last}")).CallDeferred();
    }

    private void Focus(string name) => (_rows.FindChild(name, true, false) as Control ?? _leave).GrabFocus();

    private void Fill()
    {
        _asked = 0;
        foreach (var row in _rows.GetChildren())
        {
            _rows.RemoveChild(row);
            row.QueueFree();
        }
        for (int i = 1; i <= Journal.Slots; i++)
        {
            int slot = i;
            var row = new HBoxContainer { Name = $"Row{slot}" };
            row.AddThemeConstantOverride("separation", 9);
            _rows.AddChild(row);
            bool free = Journal.Free(slot);
            var saved = free ? null : Journal.Read(slot);
            var card = new MenuCard { Name = $"Slot{slot}", Title = Lang.T("Journey {0}", slot), Line = Line(slot, free, saved) };
            row.AddChild(card);
            card.CustomMinimumSize = new Vector2(470, 74);
            card.Pressed += () =>
            {
                if (free) { if (Journal.Begin(slot)) _go(MainMenu.WorldScene); }
                else if (saved != null) _go(Journal.Open(saved) ?? MainMenu.WorldScene);
            };
            if (free) continue;
            if (saved != null) Small(row, $"Copy{slot}", Lang.Key("Copy"), () => Copy(slot));
            Small(row, $"Delete{slot}", Lang.Key("Delete"), () => Delete(slot, card, Line(slot, false, saved)));
        }
    }

    private static string Line(int slot, bool free, Journal.Page saved)
    {
        if (free) return Lang.T("Free. Begin a new journey here");
        if (saved == null) return Lang.T("It cannot be read");
        var when = Journal.Played(slot);
        return Lang.T("{0}     played {1:00}/{2:00}, {3}", saved.Line, when.Day, when.Month, when.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture));
    }

    private static SmallCard Small(Control row, string name, string text, Action act)
    {
        var card = new SmallCard { Name = name, Title = text };
        row.AddChild(card);
        card.CustomMinimumSize = new Vector2(118, 74);
        card.Pressed += act;
        return card;
    }

    private void Copy(int slot)
    {
        int free = Journal.FirstFree();
        if (free == 0 || !Journal.Copy(slot, free))
        {
            Say(slot, free == 0 ? Lang.T("All {0} places are taken. Delete a journey first", Journal.Slots) : Lang.T("That did not work. Is the disk full?"));
            return;
        }
        Sfx.Ui("item_take");
        Fill();
        _changed();
        Focus($"Slot{free}");
    }

    private void Delete(int slot, MenuCard card, string line)
    {
        if (_asked != slot)
        {
            (_asked, _askedAt) = (slot, _time);
            card.Say(Lang.T("This journey will be deleted. Press Delete again"));
            ((Control)_rows.FindChild($"Delete{slot}", true, false)).Connect(Control.SignalName.FocusExited, Callable.From(() =>
            {
                _asked = 0;
                if (IsInstanceValid(card)) card.Say(line);
            }), (uint)ConnectFlags.OneShot);
            return;
        }
        if (_time < _askedAt + .6f) return;
        if (!Journal.Remove(slot)) { Say(slot, Lang.T("That did not work. Is the disk full?")); return; }
        Sfx.Ui("satchel_put");
        Fill();
        _changed();
        Focus($"Slot{slot}");
    }

    private void Say(int slot, string text) => (_rows.FindChild($"Slot{slot}", true, false) as MenuCard)?.Say(text);

    public override void _Process(double delta) => _time += (float)delta;

    public override void _Input(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel") && !e.IsActionPressed(GameInput.Pause)) return;
        GetViewport().SetInputAsHandled();
        Close();
    }

    private void Close()
    {
        if (IsQueuedForDeletion() || _leave.Disabled) return;
        _menu.Visible = true;
        // The last journey may have been deleted, and with it the card to go on.
        (_back.Visible ? _back : _menu.FindChild("Journey", true, false) as Control ?? _back).GrabFocus();
        QueueFree();
    }

    /// <summary>A narrow card beside another one: a word in its middle.</summary>
    private sealed partial class SmallCard : MenuCard
    {
        public override void _Draw()
        {
            var font = ThemeDB.FallbackFont;
            string title = Lang.T(Title);
            int size = 18;
            while (size > 11 && font.GetStringSize(title, HorizontalAlignment.Left, -1, size).X > Size.X - 16f) size--;
            DrawRect(new Rect2(Vector2.Zero, Size), new Color(Ink, Mathf.Lerp(.5f, .9f, Lit)));
            DrawLine(Vector2.Zero, Vector2.Right * Size.X * Mathf.Lerp(.35f, 1f, Lit), new Color(Gold, Mathf.Lerp(.3f, 1f, Lit)), 1.5f, true);
            DrawString(font, new Vector2(0, Size.Y / 2f + size * .36f), title, HorizontalAlignment.Center, Size.X, size, new Color(Gold, .62f + .38f * Lit));
        }
    }
}
