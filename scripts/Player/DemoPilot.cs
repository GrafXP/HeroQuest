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
        At(0.35f, "shot", "02_walk_accel");
        At(0.9f, "shot", "03_run");
        At(0.1f, "press", GameInput.Sprint);
        At(1.0f, "shot", "04_sprint");
        At(0.1f, "release", GameInput.Sprint);
        Tap(0.3f, GameInput.Jump);
        At(0.2f, "shot", "05_jump");
        At(0.3f, "shot", "06_air");
        Tap(0.5f, GameInput.Roll);
        At(0.25f, "shot", "07_roll");
        At(0.2f, "release", GameInput.MoveForward);
        At(1.0f, "teleport", "0,0,10.8,180");
        At(0.8f, "shot", "08_arena");
        Tap(0.1f, GameInput.Attack);
        At(0.2f, "shot", "09_attack1");
        Tap(0.2f, GameInput.Attack);
        At(0.2f, "shot", "10_attack2");
        Tap(0.2f, GameInput.Attack);
        At(0.38f, "shot", "11_attack3");
        At(1.0f, "press", GameInput.Attack);
        At(0.9f, "shot", "12_charge");
        At(0.1f, "release", GameInput.Attack);
        At(0.3f, "shot", "13_spin");
        Tap(1.2f, GameInput.Jump);
        Tap(0.25f, GameInput.Attack);
        At(0.25f, "shot", "14_jump_attack");
        At(1.2f, "press", GameInput.Block);
        At(0.5f, "shot", "15_block");
        Tap(0.1f, GameInput.DebugHit);
        At(0.06f, "shot", "16_block_impact");
        At(0.6f, "release", GameInput.Block);
        Tap(0.4f, GameInput.DebugHit);
        At(0.1f, "shot", "17_hit");
        // Stairs (0.2 m risers) up to the 2.2 m landing, then run off its far edge.
        At(1.2f, "teleport", "17.5,0,2,0");
        At(0.2f, "press", GameInput.MoveForward);
        At(1.0f, "shot", "18_stairs");
        At(1.6f, "shot", "19_landing_edge");
        At(0.45f, "shot", "20_drop");
        At(0.3f, "release", GameInput.MoveForward);
        At(0.1f, "shot", "21_hard_landing");
        At(0.8f, "teleport", "0,0,2,0");
        At(0.2f, "yaw", "200");
        At(0.8f, "shot", "22_overview");
        Tap(0.2f, GameInput.AnimViewer);
        Tap(0.4f, GameInput.NextAnim);
        Tap(0.3f, GameInput.NextAnim);
        At(0.5f, "shot", "23_viewer");
        Tap(0.2f, GameInput.AnimViewer);
        At(0.5f, "quit");
    }

    public override void _PhysicsProcess(double delta)
    {
        _t += (float)delta;
        while (_next < _steps.Count && _steps[_next].At <= _t)
            Run(_steps[_next++]);

        _logTimer -= (float)delta;
        string state = $"{_player.Current}/{_player.Animator.Current}";
        if (_logTimer <= 0f || state != _lastState)
        {
            _logTimer = 0.5f;
            _lastState = state;
            var p = _player.GlobalPosition;
            GD.Print($"[demo] t={_t:0.00} state={_player.Current} anim={_player.Animator.Current} " +
                     $"pos=({p.X:0.00},{p.Y:0.00},{p.Z:0.00}) speed={_player.HorizontalSpeed:0.00} vy={_player.Velocity.Y:0.00} " +
                     $"floor={_player.IsOnFloor()} stamina={_player.Stamina:0} hearts={_player.Hearts} hits={_player.HitsLanded}");
        }
    }

    private void Run(Step s)
    {
        switch (s.Kind)
        {
            case "press": Input.ActionPress(s.Arg); break;
            case "release": Input.ActionRelease(s.Arg); break;
            case "yaw": _camera.SetYaw(Mathf.DegToRad(float.Parse(s.Arg, CultureInfo.InvariantCulture))); break;
            case "teleport":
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
                GD.Print($"[demo] shot {s.Arg} state={_player.Current} anim={_player.Animator.Current}");
                break;
            case "quit":
                GD.Print($"[demo] done, hits landed={_player.HitsLanded}");
                GetTree().Quit();
                break;
        }
    }
}
