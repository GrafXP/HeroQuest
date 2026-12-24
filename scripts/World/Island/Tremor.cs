using Godot;
using HeroQuest.Audio;
using HeroQuest.Dungeon;

namespace HeroQuest.World.Island;

/// <summary>
/// Since the fourth warden has let go the Sink is not quiet any more. Now and then a piece of its rim comes down, and
/// whoever is near feels it. It hurts nobody.
/// </summary>
public partial class Tremor : Node3D
{
    public Vector3 Edge;
    private const float Heard = 150f;
    private float _wait = 9f;

    public override void _PhysicsProcess(double delta)
    {
        if ((_wait -= (float)delta) > 0f) return;
        _wait = (float)GD.RandRange(38f, 80f);
        if (DungeonDirector.Hero(this) is not { } hero || hero.GlobalPosition.DistanceTo(Edge) > Heard) return;
        Sfx.Play("sink_fall", Edge);
        DungeonDirector.Rumble(this, .16f, Heard);
        for (int i = 0; i < 5; i++) Core.Fx.Dust(this, Edge + new Vector3((float)GD.RandRange(-5f, 5f), -(float)GD.RandRange(0f, 9f), (float)GD.RandRange(-5f, 5f)), 3f);
    }
}
