using Godot;

namespace HeroQuest.Dungeon;

/// <summary>The two sockets beside the northern door. A half sun appears in each when the hero has found it.</summary>
public partial class SealSockets : Node3D
{
    [Export] public float Spread = 2.9f;
    private readonly MeshInstance3D[] _halves = new MeshInstance3D[2];

    public override void _Ready()
    {
        for (int i = 0; i < 2; i++)
        {
            float x = (i == 0 ? -1f : 1f) * Spread;
            VaultKit.Make("SealSocket", this, new Vector3(x, 2.4f, 0));
            _halves[i] = VaultKit.Make("SunSeal", this, new Vector3(x, 2.4f, .12f), i == 0 ? 0f : Mathf.Pi);
            _halves[i].Scale = Vector3.One * 1.15f;
        }
    }

    public override void _Process(double delta)
    {
        int seals = BelfryDirector.Of(this)?.Seals ?? 0;
        for (int i = 0; i < 2; i++) _halves[i].Visible = i < seals;
    }
}
