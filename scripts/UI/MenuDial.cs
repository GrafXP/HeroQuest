using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;

namespace HeroQuest.UI;

/// <summary>A card with a value on its right side. Left and right change it, and so does the mouse.</summary>
public abstract partial class MenuValue : MenuCard
{
    public int Value { get; set; }
    public System.Action<int> Changed;
    /// <summary>Where the value begins, in pixels from the left edge of the card.</summary>
    protected const float From = 246f;

    protected override float Room => From - 78f;

    /// <summary>The nearest value there is.</summary>
    protected abstract int Allowed(int value);

    public override void _GuiInput(InputEvent e)
    {
        foreach (var (action, by) in new[] { ("ui_left", -1), ("ui_right", 1) })
        {
            if (!e.IsAction(action)) continue;
            // A stick reports every small movement: only the first one past the middle counts.
            if (e is InputEventJoypadMotion ? Input.IsActionJustPressed(action) : e.IsActionPressed(action, true)) Turn(Value + by);
            AcceptEvent();
            return;
        }
    }

    protected void Turn(int value)
    {
        value = Allowed(value);
        if (value == Value) return;
        Value = value;
        QueueRedraw();
        Changed?.Invoke(value);
    }
}

/// <summary>Ten notches, from silent to loud.</summary>
public partial class MenuDial : MenuValue
{
    private const float Step = 20f;

    protected override int Allowed(int value) => Mathf.Clamp(value, 0, Loudness.Most);

    public override void _GuiInput(InputEvent e)
    {
        base._GuiInput(e);
        if (e is InputEventMouse mouse && (mouse.ButtonMask & MouseButtonMask.Left) != 0 && mouse.Position.X > From - Step)
            Turn(Mathf.RoundToInt((mouse.Position.X - From) / Step + .3f));
    }

    public override void _Draw()
    {
        base._Draw();
        for (int i = 0; i < Loudness.Most; i++)
        {
            bool on = i < Value;
            float tall = on ? 20f : 12f;
            DrawRect(new Rect2(From + 10f * Lit + i * Step, (Size.Y - tall) / 2f, 8f, tall), on ? new Color(Jade, .7f + .3f * Lit) : new Color(Gold, .28f));
        }
    }
}

/// <summary>One of several words. After the last comes the first again, and pressing the card goes on to the next.</summary>
public partial class MenuChoice : MenuValue
{
    public List<string> Options = new();

    public MenuChoice() => Pressed += () => Turn(Value + 1);

    protected override int Allowed(int value) => Mathf.PosMod(value, Options.Count);

    public override void _Draw()
    {
        base._Draw();
        float x = From + 10f * Lit, y = Size.Y / 2f;
        const float wide = 188f;
        var tone = new Color(Jade, .7f + .3f * Lit);
        foreach (int side in new[] { -1, 1 })
        {
            float at = side < 0 ? x : x + wide;
            DrawColoredPolygon(new[] { new Vector2(at, y - 7f), new Vector2(at + side * 8f, y), new Vector2(at, y + 7f) }, tone);
        }
        DrawString(ThemeDB.FallbackFont, new Vector2(x + 6f, y + 7f), Options[Value], HorizontalAlignment.Center, wide - 12f, 20, tone);
    }
}
