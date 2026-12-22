using Godot;

namespace HeroQuest.World;

/// <summary>
/// Ping-pongs between its start position and start + Offset with eased ends and a pause
/// at each end. The CharacterBody3D inherits platform velocity automatically.
/// </summary>
public partial class MovingPlatform : AnimatableBody3D, Dungeon.IMechanism
{
    [Export] public Vector3 Offset = new(0, 0, 8);
    [Export] public float TravelTime = 3.5f;
    [Export] public float PauseTime = 1.0f;
    /// <summary>Waits at its start until something sets it going.</summary>
    [Export] public bool Idle;

    private Vector3 _start;
    private float _time;

    public override void _Ready()
    {
        _start = GlobalPosition;
        SyncToPhysics = true;
        AddToGroup("noclimb");   // grabbing a moving ledge is not supported
        Core.ToonMaterials.Apply(this, 0.02f, 0.1f);
    }

    public void Set(bool on) => Idle = !on;

    public override void _PhysicsProcess(double delta)
    {
        if (!Idle) _time += (float)delta;
        float cycle = 2f * (TravelTime + PauseTime);
        float t = _time % cycle;
        float s;
        if (t < PauseTime) s = 0f;
        else if (t < PauseTime + TravelTime) s = Smooth((t - PauseTime) / TravelTime);
        else if (t < 2f * PauseTime + TravelTime) s = 1f;
        else s = 1f - Smooth((t - 2f * PauseTime - TravelTime) / TravelTime);
        GlobalPosition = _start + Offset * s;
    }

    private static float Smooth(float x) => x * x * (3f - 2f * x);
}
