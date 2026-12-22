using Godot;

namespace HeroQuest.Core;

/// <summary>
/// Autoload that registers the input map in code, so bindings live in one readable place.
/// Actions that already exist (e.g. remapped in Project Settings) are left untouched.
/// </summary>
public partial class GameInput : Node
{
    public const string MoveForward = "move_forward";
    public const string MoveBack = "move_back";
    public const string MoveLeft = "move_left";
    public const string MoveRight = "move_right";
    public const string LookLeft = "look_left";
    public const string LookRight = "look_right";
    public const string LookUp = "look_up";
    public const string LookDown = "look_down";
    public const string Jump = "jump";
    public const string Sprint = "sprint";
    public const string Walk = "walk";
    public const string Roll = "roll";
    public const string Attack = "attack";
    public const string Block = "block";
    public const string Crouch = "crouch";
    public const string LockOn = "lock_on";
    public const string Sheathe = "sheathe";
    public const string Throw = "throw_weapon";
    public const string WeaponNext = "weapon_next";
    public const string WeaponPrev = "weapon_prev";
    /// <summary>Direct selection: weapon_1 to weapon_5.</summary>
    public const string WeaponSlot = "weapon_";
    public const string ZoomIn = "zoom_in";
    public const string ZoomOut = "zoom_out";
    public const string ToggleHelp = "debug_help";
    public const string AnimViewer = "debug_anim_viewer";
    public const string SlowMo = "debug_slow_mo";
    public const string Respawn = "debug_respawn";
    public const string DebugHit = "debug_hit";
    public const string PrevAnim = "debug_prev_anim";
    public const string NextAnim = "debug_next_anim";
    public const string Pause = "pause";
    public const string Torch = "torch";
    /// <summary>Rest at a fire, and later: take, read, talk.</summary>
    public const string Use = "use";
    /// <summary>Eat what is at hand. Shares its gamepad button with Use, which comes first.</summary>
    public const string Eat = "eat";
    public const string Satchel = "satchel";

    public override void _EnterTree()
    {
        // A new level follows an old one: see Settle.
        GetTree().Root.ChildEnteredTree += child => { if (child is Node3D) Settle(); };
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
        // Holding it puts the weapon on the back or draws it.
        Keys(Torch, Key.B); Button(Torch, JoyButton.DpadDown);
        Keys(Use, Key.R); Button(Use, JoyButton.Y);
        Keys(Eat, Key.X); Button(Eat, JoyButton.Y);
        Keys(Satchel, Key.I); Button(Satchel, JoyButton.Back);
        Keys(DebugHit, Key.H);
        Keys(PrevAnim, Key.Z, Key.Bracketleft);
        Keys(NextAnim, Key.X, Key.Bracketright);
        Keys(Pause, Key.Escape); Button(Pause, JoyButton.Start);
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
    /// models: the engine logs errors when it takes one up again at the same moment. Tests that change levels
    /// themselves call this in between.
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
