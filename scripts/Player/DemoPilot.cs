using System.Collections.Generic;
using System.Globalization;
using Godot;
using HeroQuest.Core;

namespace HeroQuest.Player;

/// <summary>
/// Scripted input for smoke tests and showcase runs. Drives the real input actions, so the
/// whole controller path is exercised. Enabled with the user arg "--demo"; add
/// "--shots=&lt;dir&gt;" to save screenshots at the "shot" steps. Quits when the script ends.
///   Godot --path . -- --demo --shots=movie
/// </summary>
public partial class DemoPilot : Node
{
    private record Step(float At, string Kind, string Arg);

    private static readonly string[] Held =
    {
        GameInput.MoveForward, GameInput.MoveBack, GameInput.MoveLeft, GameInput.MoveRight,
        GameInput.Sprint, GameInput.Block, GameInput.Attack, GameInput.Walk,
    };

    private readonly List<Step> _steps = new();
    private PlayerController _player;
    private CameraRig _camera;
    private string _shotDir;
    private float _t;
    private int _next;
    private float _logTimer;
    private string _lastState = "";

    public override void _Ready()
    {
        _player = GetParent<PlayerController>();
        _camera = _player.GetNode<CameraRig>("CameraRig");
        foreach (var arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--shots="))
                _shotDir = arg["--shots=".Length..];
        if (_shotDir != null)
            DirAccess.MakeDirRecursiveAbsolute(_shotDir);
        BuildScript();
    }

    private float _cursor;
    private void At(float dt, string kind, string arg = "") => _steps.Add(new Step(_cursor += dt, kind, arg));
    private void Tap(float dt, string action) { At(dt, "press", action); At(0.05f, "release", action); }

    private void BuildScript()
    {
        // Locomotion on the open lane north of the stairs, heading west.
        At(0.1f, "teleport", "24,0,-14.5,90");
        At(0.8f, "shot", "01_idle");
        At(0.1f, "press", GameInput.MoveForward);
        At(1.2f, "shot", "02_run");
        At(0.1f, "press", GameInput.Jump);
        At(0.3f, "release", GameInput.Jump);
        Tap(0.15f, GameInput.Roll);               // late in the fall: landing roll
        At(0.25f, "shot", "03_landing_roll");
        At(0.6f, "release", GameInput.MoveForward);
        Tap(0.3f, GameInput.Roll);
        Tap(0.25f, GameInput.Roll);               // queued: chains at the catch
        At(0.35f, "shot", "04_roll_chain");
        Tap(0.05f, GameInput.Roll);
        At(1.4f, "teleport", "-5,0,0.5,0");

        // Crouch through the 1.3 m tunnel; standing up inside must fail.
        Tap(0.3f, GameInput.Crouch);
        At(0.6f, "shot", "05_crouch");
        At(0.1f, "press", GameInput.MoveForward);
        At(3.6f, "release", GameInput.MoveForward);
        Tap(0.1f, GameInput.Crouch);              // blocked by the roof
        At(0.3f, "shot", "06_tunnel");
        At(0.1f, "press", GameInput.MoveForward);
        At(2.2f, "release", GameInput.MoveForward);
        Tap(0.2f, GameInput.Crouch);              // out in the open: stands
        At(0.4f, "teleport", "0,0,9.3,180");

        // Lock on to the dummies and strafe around.
        Tap(0.6f, GameInput.LockOn);
        At(0.5f, "shot", "07_lock_on");
        At(0.1f, "press", GameInput.MoveRight);
        At(1.0f, "shot", "08_strafe_right");
        At(0.4f, "release", GameInput.MoveRight);
        At(0.05f, "press", GameInput.MoveBack);
        At(0.6f, "shot", "09_strafe_back");
        At(0.2f, "release", GameInput.MoveBack);
        At(0.3f, "flick", "-1");
        At(0.5f, "shot", "10_switch_target");
        Tap(0.1f, GameInput.Attack);
        Tap(0.35f, GameInput.Attack);
        At(0.15f, "shot", "11_locked_combo");
        Tap(1.0f, GameInput.Jump);
        Tap(0.3f, GameInput.Attack);
        At(0.32f, "shot", "12_jump_attack_hold");
        At(0.2f, "shot", "13_slam");
        Tap(1.6f, GameInput.LockOn);              // release

        // Gnarl camp: block a smash, then fight.
        At(0.4f, "teleport", "0,0,26,180");
        At(0.9f, "shot", "14_gnarl_alert");
        Tap(0.3f, GameInput.LockOn);
        At(0.1f, "press", GameInput.Block);
        At(1.3f, "shot", "15_gnarl_windup");
        At(1.4f, "shot", "16_blocking");
        At(1.6f, "release", GameInput.Block);
        for (int i = 0; i < 14; i++)
            Tap(i == 0 ? 0.1f : 0.32f, GameInput.Attack);
        At(0.2f, "shot", "17_fight");
        for (int i = 0; i < 12; i++)
            Tap(0.32f, GameInput.Attack);
        At(0.6f, "shot", "18_after_fight");
        At(2.0f, "shot", "19_end");
        At(0.5f, "quit");
    }

    public override void _PhysicsProcess(double delta)
    {
        _t += (float)delta;
        while (_next < _steps.Count && _steps[_next].At <= _t)
            Run(_steps[_next++]);

        _logTimer -= (float)delta;
        string state = $"{_player.Current}/{_player.Animator.Current}/{_player.Crouched}/{_player.LockTarget?.Name}";
        if (_logTimer <= 0f || state != _lastState)
        {
            _logTimer = 0.5f;
            _lastState = state;
            var p = _player.GlobalPosition;
            GD.Print($"[demo] t={_t:0.00} state={_player.Current} anim={_player.Animator.Current} " +
                     $"pos=({p.X:0.00},{p.Y:0.00},{p.Z:0.00}) speed={_player.HorizontalSpeed:0.00} vy={_player.Velocity.Y:0.00} " +
                     $"floor={_player.IsOnFloor()} crouch={_player.Crouched} lock={_player.LockTarget?.Name} " +
                     $"stamina={_player.Stamina:0} hearts={_player.Hearts} hits={_player.HitsLanded}{EnemyStatus()}");
        }
    }

    private string EnemyStatus()
    {
        var s = "";
        foreach (var node in GetTree().GetNodesInGroup("enemies"))
            if (node is Combat.Gnarl g && g.GlobalPosition.DistanceTo(_player.GlobalPosition) < 14f)
                s += $" {g.Name}={g.Current}:{g.Health}";
        return s;
    }

    private void Run(Step s)
    {
        switch (s.Kind)
        {
            case "press": Input.ActionPress(s.Arg); break;
            case "release": Input.ActionRelease(s.Arg); break;
            case "yaw": _camera.SetYaw(Mathf.DegToRad(float.Parse(s.Arg, CultureInfo.InvariantCulture))); break;
            case "flick": _camera.Flick(int.Parse(s.Arg, CultureInfo.InvariantCulture)); break;
            case "teleport":
                foreach (var action in Held)
                    Input.ActionRelease(action);
                var v = s.Arg.Split(',');
                float F(int i) => float.Parse(v[i], CultureInfo.InvariantCulture);
                _player.Teleport(new Vector3(F(0), F(1), F(2)), Mathf.DegToRad(F(3)));
                break;
            case "shot":
                if (_shotDir != null)
                {
                    var img = GetViewport().GetTexture().GetImage();
                    img.SavePng($"{_shotDir}/{s.Arg}.png");
                }
                GD.Print($"[demo] shot {s.Arg} state={_player.Current} anim={_player.Animator.Current} " +
                         $"crouch={_player.Crouched} lock={_player.LockTarget?.Name}{EnemyStatus()}");
                break;
            case "quit":
                GD.Print($"[demo] done, hits landed={_player.HitsLanded}");
                GetTree().Quit();
                break;
        }
    }
}
