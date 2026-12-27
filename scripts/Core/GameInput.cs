using Godot;

namespace HeroQuest.Core;

/// <summary>
/// Autoload that registers the input map in code, so bindings live in one readable place.
/// Actions that already exist (e.g. remapped in Project Settings) are left untouched.
/// </summary>
public partial class GameInput : Node
{
    // Names, not strings: a string would become a new object of the engine every time somebody asks for a key.
    public static readonly StringName MoveForward = "move_forward";
    public static readonly StringName MoveBack = "move_back";
    public static readonly StringName MoveLeft = "move_left";
    public static readonly StringName MoveRight = "move_right";
    public static readonly StringName LookLeft = "look_left";
    public static readonly StringName LookRight = "look_right";
    public static readonly StringName LookUp = "look_up";
    public static readonly StringName LookDown = "look_down";
    public static readonly StringName Jump = "jump";
    public static readonly StringName Sprint = "sprint";
    public static readonly StringName Walk = "walk";
    public static readonly StringName Roll = "roll";
    public static readonly StringName Attack = "attack";
    public static readonly StringName Block = "block";
    public static readonly StringName Crouch = "crouch";
    public static readonly StringName LockOn = "lock_on";
    public static readonly StringName Sheathe = "sheathe";
    public static readonly StringName Throw = "throw_weapon";
    public static readonly StringName WeaponNext = "weapon_next";
    public static readonly StringName WeaponPrev = "weapon_prev";
    /// <summary>Direct selection: weapon_1 to weapon_5.</summary>
    public const string WeaponSlot = "weapon_";
    public static readonly StringName[] WeaponSlots = { "weapon_1", "weapon_2", "weapon_3", "weapon_4", "weapon_5" };
    public static readonly StringName ZoomIn = "zoom_in";
    public static readonly StringName ZoomOut = "zoom_out";
    public static readonly StringName ToggleHelp = "debug_help";
    public static readonly StringName AnimViewer = "debug_anim_viewer";
    public static readonly StringName SlowMo = "debug_slow_mo";
    public static readonly StringName Respawn = "debug_respawn";
    public static readonly StringName DebugHit = "debug_hit";
    public static readonly StringName PrevAnim = "debug_prev_anim";
    public static readonly StringName NextAnim = "debug_next_anim";
    public static readonly StringName Pause = "pause";
    /// <summary>Save the journey at once. The pause has a card for it as well.</summary>
    public static readonly StringName Save = "save_journey";
    public static readonly StringName Torch = "torch";
    /// <summary>Rest at a fire, and later: take, read, talk.</summary>
    public static readonly StringName Use = "use";
    /// <summary>Eat what is at hand. Shares its gamepad button with Use, which comes first.</summary>
    public static readonly StringName Eat = "eat";
    public static readonly StringName Satchel = "satchel";
    /// <summary>The two pages of the travel book. A gamepad gets there from the satchel.</summary>
    public static readonly StringName Map = "map", Log = "quest_log";
    /// <summary>In the arena: choose the enemies, let the same ones in again, send them away.</summary>
    public static readonly StringName Muster = "muster", MusterAgain = "muster_again", MusterOut = "muster_out";

    public override void _EnterTree()
    {
        Lang.Load();
        // A new level follows an old one: see Settle. The old one has left the tree here, but is not taken apart yet.
        GetTree().Root.ChildEnteredTree += child => { if (child is Node3D) Settle(); };
        GetTree().Root.ChildExitingTree += child => { if (child is Node3D) Settle(); };
        Keys(MoveForward, Key.W, Key.Up); Axis(MoveForward, JoyAxis.LeftY, -1);
        Keys(MoveBack, Key.S, Key.Down); Axis(MoveBack, JoyAxis.LeftY, 1);
        Keys(MoveLeft, Key.A, Key.Left); Axis(MoveLeft, JoyAxis.LeftX, -1);
        Keys(MoveRight, Key.D, Key.Right); Axis(MoveRight, JoyAxis.LeftX, 1);
        Axis(LookLeft, JoyAxis.RightX, -1);
        Axis(LookRight, JoyAxis.RightX, 1);
        Axis(LookUp, JoyAxis.RightY, -1);
        Axis(LookDown, JoyAxis.RightY, 1);

        Keys(Jump, Key.Space); Button(Jump, JoyButton.A);
        Keys(Sprint, Key.Shift); Button(Sprint, JoyButton.RightShoulder);
        Keys(Walk, Key.Alt, Key.Capslock);
        Keys(Roll, Key.Ctrl); Button(Roll, JoyButton.B);
        Keys(Crouch, Key.C); Button(Crouch, JoyButton.LeftStick);
        Keys(LockOn, Key.E, Key.Tab); Mouse(LockOn, MouseButton.Middle); Button(LockOn, JoyButton.RightStick);
        Mouse(Attack, MouseButton.Left); Keys(Attack, Key.F); Button(Attack, JoyButton.X);
        Axis(Attack, JoyAxis.TriggerRight, 1);
        Keys(Sheathe, Key.V);
        Keys(Throw, Key.G); Button(Throw, JoyButton.DpadUp);
        Keys(WeaponNext, Key.T); Button(WeaponNext, JoyButton.DpadRight);
        Button(WeaponPrev, JoyButton.DpadLeft);
        for (int i = 0; i < 5; i++)
            Keys(WeaponSlot + (i + 1), Key.Key1 + i);
        Mouse(Block, MouseButton.Right); Keys(Block, Key.Q); Button(Block, JoyButton.LeftShoulder);
        Axis(Block, JoyAxis.TriggerLeft, 1);
        Mouse(ZoomIn, MouseButton.WheelUp);
        Mouse(ZoomOut, MouseButton.WheelDown);

        Keys(ToggleHelp, Key.F1);
        Keys(AnimViewer, Key.F2);
        Keys(SlowMo, Key.F3);
        Keys(Respawn, Key.F4);
        Keys(Save, Key.F5);
        // Holding it puts the weapon on the back or draws it.
        Keys(Torch, Key.B); Button(Torch, JoyButton.DpadDown);
        Keys(Use, Key.R); Button(Use, JoyButton.Y);
        Keys(Eat, Key.X); Button(Eat, JoyButton.Y);
        Keys(Satchel, Key.I); Button(Satchel, JoyButton.Back);
        // In the arena, which is on no map, the same key calls the enemies.
        Keys(Map, Key.M);
        Keys(Log, Key.J);
        Keys(Muster, Key.M);
        Keys(MusterAgain, Key.N);
        Keys(MusterOut, Key.K);
        Keys(DebugHit, Key.H);
        Keys(PrevAnim, Key.Z, Key.Bracketleft);
        Keys(NextAnim, Key.X, Key.Bracketright);
        Keys(Pause, Key.Escape); Button(Pause, JoyButton.Start);
        // The engine only knows keys for these two. The menus say A and B.
        foreach (var (action, button) in new[] { ("ui_accept", JoyButton.A), ("ui_cancel", JoyButton.B) })
            InputMap.ActionAddEvent(action, new InputEventJoypadButton { ButtonIndex = button, Device = -1 });
    }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventJoypadButton or InputEventJoypadMotion { AxisValue: > .5f or < -.5f }) Core.Keys.Pad = true;
        else if (e is InputEventKey or InputEventMouseButton or InputEventMouseMotion { Relative: { X: > 3f or < -3f } }) Core.Keys.Pad = false;
    }

    public override void _Notification(int what)
    {
        // This node is the first one in the tree and so the last one to go. When the game ends, .NET may still be
        // clearing away what the others held, and the engine crashes if it closes in the middle of that.
        if (what == NotificationPredelete) Settle();
    }

    /// <summary>
    /// Lets .NET finish clearing away what a level has left behind. It does that on its own thread, and levels share
    /// models: the engine logs errors when it takes one up again at the same moment, and may crash when it takes a level
    /// apart at the same moment. So this happens before and after. Tests that change levels themselves call it in between.
    /// </summary>
    public void Settle()
    {
        System.GC.Collect();
        System.GC.WaitForPendingFinalizers();
    }

    // Actions that existed before this autoload ran (defined in project settings) are not touched.
    private static readonly System.Collections.Generic.HashSet<string> _preexisting = new();
    private static bool _scanned;

    private static bool Writable(string action)
    {
        if (!_scanned)
        {
            foreach (var a in InputMap.GetActions())
                _preexisting.Add(a);
            _scanned = true;
        }
        if (_preexisting.Contains(action))
            return false;
        if (!InputMap.HasAction(action))
            InputMap.AddAction(action, 0.2f);
        return true;
    }

    private static void Keys(string action, params Key[] keys)
    {
        if (!Writable(action)) return;
        foreach (var k in keys)
            InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = k });
    }

    private static void Mouse(string action, MouseButton button)
    {
        if (!Writable(action)) return;
        InputMap.ActionAddEvent(action, new InputEventMouseButton { ButtonIndex = button });
    }

    private static void Button(string action, JoyButton button)
    {
        if (!Writable(action)) return;
        InputMap.ActionAddEvent(action, new InputEventJoypadButton { ButtonIndex = button, Device = -1 });
    }

    private static void Axis(string action, JoyAxis axis, float direction)
    {
        if (!Writable(action)) return;
        InputMap.ActionAddEvent(action, new InputEventJoypadMotion { Axis = axis, AxisValue = direction, Device = -1 });
    }
}
