using System.Collections.Generic;

namespace HeroQuest.Core;

/// <summary>What the buttons are called, for the device that was used last. Texts name them as {action}.</summary>
public static class Keys
{
    /// <summary>The gamepad was touched last.</summary>
    public static bool Pad;

    // [texts]
    private static readonly Dictionary<string, (string Board, string Pad)> Names = new()
    {
        [GameInput.Use] = ("R", "Y"), [GameInput.Eat] = ("X", "Y"), [GameInput.Satchel] = ("I", "Back button"), [GameInput.Torch] = ("B", "D-pad down"), [GameInput.Throw] = ("G", "D-pad up"),
        [GameInput.Block] = ("the right mouse button", "LB"), [GameInput.Attack] = ("the left mouse button", "X"), [GameInput.Jump] = ("Space", "A"),
        ["page"] = ("Q  E", "LB  RB"), [GameInput.Map] = ("M", "Back, L3"), [GameInput.Log] = ("J", "Back, L3"), ["book"] = ("M", "L3"), ["zoom"] = ("Wheel, + and -", "LT  RT"), ["ui_accept"] = ("Enter", "A"), ["drop"] = ("G", "X"), ["ui_cancel"] = ("Esc", "B"),
        // The arena has a gong for whoever plays with a gamepad.
        [GameInput.Muster] = ("M", "Gong"), [GameInput.MusterAgain] = ("N", "Gong"), [GameInput.MusterOut] = ("K", "Gong"),
    };
    // [/texts]

    public static string Of(string action) => Names.TryGetValue(action, out var name) ? Lang.T(Pad ? name.Pad : name.Board) : action;

    /// <summary>Puts the names of the buttons into a text.</summary>
    public static string Fill(string text)
    {
        foreach (var action in Names.Keys) text = text.Replace("{" + action + "}", Of(action));
        return text;
    }
}
