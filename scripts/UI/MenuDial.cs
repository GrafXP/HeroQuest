using Godot;
using HeroQuest.Audio;

namespace HeroQuest.UI;

/// <summary>A card with ten notches. Left and right, or the mouse, change how many of them are lit.</summary>
public partial class MenuDial : MenuCard
{
    public int Value { get; set; }
    public System.Action<int> Changed;
    private const float From = 246f, Step = 20f;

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
        if (e is InputEventMouse mouse && (mouse.ButtonMask & MouseButtonMask.Left) != 0 && mouse.Position.X > From - Step)
            Turn(Mathf.RoundToInt((mouse.Position.X - From) / Step + .3f));
    }

    private void Turn(int value)
    {
        value = Mathf.Clamp(value, 0, Loudness.Most);
        if (value == Value) return;
        Value = value;
        QueueRedraw();
        Changed?.Invoke(value);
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
