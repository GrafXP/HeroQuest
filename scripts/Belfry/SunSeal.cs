using Godot;
using HeroQuest.Audio;

namespace HeroQuest.Dungeon;

/// <summary>Half of the sun that opens the northern door.</summary>
public partial class SunSeal : Node3D
{
    [Export] public string Id = "belfry_seal_west";
    public bool Taken { get; private set; }
    private MeshInstance3D _mesh;
    private float _time;

    public override void _Ready()
    {
        if (Core.GameState.Done.Contains(Id)) { Taken = true; QueueFree(); return; }
        _mesh = VaultKit.Make("SunSeal", this, Vector3.Up * 1.4f);
        VaultKit.Light(this, Vector3.Up * 1.6f, new Color("ffd889"), 7f, 1.8f);
        SoundLoop.On(this, "seed_hum", .7f, Vector3.Up * 1.4f, .9f);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Taken) return;
        _time += (float)delta;
        _mesh.Rotation = new Vector3(0, _time * 1.5f, 0);
        _mesh.Position = Vector3.Up * (1.4f + .09f * Mathf.Sin(_time * 2.4f));
        if (DungeonDirector.Hero(this) is not { Hearts: > 0 } hero || hero.GlobalPosition.DistanceTo(GlobalPosition) > 1.5f) return;
        Taken = true;
        BelfryDirector.Of(this)?.SealTaken(Id);
        VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * 1.4f, new Color("ffd889"), 34, 5f, true);
        QueueFree();
    }
}
