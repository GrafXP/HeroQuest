using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;

namespace HeroQuest.World.Island;

/// <summary>
/// A door that listens. It opens when its bell is struck, stays open as long as the echo lasts, and falls shut again.
/// Whoever gets in meanwhile has convinced it for good.
/// </summary>
public partial class EchoGate : Node3D, IMechanism
{
    public float Seconds = 9f;
    public string Id = "";
    /// <summary>Middle and size of the room behind the door.</summary>
    public Vector3 Room = new(0, 1.5f, -3f), RoomSize = new(3f, 3f, 3f);

    public bool IsOpen => _gate.IsOpen;
    public bool Won { get; private set; }
    public float Left { get; private set; }
    private Gate _gate;
    private float _tick;

    public override void _Ready()
    {
        Won = GameState.Done.Contains(Id);
        AddChild(_gate = new Gate { Name = "Gate", StartOpen = Won, Travel = 3.4f });
        if (Won) return;
        VaultKit.Trigger(this, new BoxShape3D { Size = RoomSize }, Room).BodyEntered += _ =>
        {
            if (Won || !_gate.IsOpen) return;
            Won = true;
            GameState.Finish(Id);
            Music.Sting("solved");
        };
    }

    public void Set(bool on)
    {
        if (!on || Won) return;
        (Left, _tick) = (Seconds, .6f);
        _gate.Open();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Won || Left <= 0f) return;
        float dt = (float)delta;
        Left -= dt;
        // The echo: the same stroke again and again, softer and closer together.
        if ((_tick -= dt) <= 0f)
        {
            float gone = 1f - Left / Seconds;
            _tick = Mathf.Lerp(1f, .32f, gone);
            Sfx.Play("bell_small", GlobalPosition + Vector3.Up * 3f, Mathf.Lerp(-6f, -15f, gone), 1.5f);
        }
        if (Left <= 0f) _gate.Close();
    }
}
