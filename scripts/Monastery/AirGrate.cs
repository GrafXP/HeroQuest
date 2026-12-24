using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Weights;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Monastery;

/// <summary>A grate through which air rises, unless a block stands on it.</summary>
public partial class AirGrate : Node3D
{
    public bool Covered { get; private set; }
    private Updraft _air;

    public override void _Ready()
    {
        var paint = new Painter(76);
        paint.Block(Vector3.Down * .09f, new Vector3(1.7f, .1f, 1.7f), Mason.Ink, rough: 0f);
        for (int i = 0; i < 7; i++) paint.Beam(new Vector3((i - 3) * .24f, .03f, -.84f), new Vector3((i - 3) * .24f, .03f, .84f), .06f, .06f, Mason.Iron);
        foreach (int s in new[] { -1, 1 })
        {
            paint.Beam(new Vector3(-.92f, .03f, s * .9f), new Vector3(.92f, .03f, s * .9f), .12f, .07f, Mason.Copper);
            paint.Beam(new Vector3(s * .9f, .03f, -.92f), new Vector3(s * .9f, .03f, .92f), .12f, .07f, Mason.Copper);
        }
        AddChild(new MeshInstance3D { Mesh = paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") }) });
        AddChild(_air = new Updraft { Radius = .7f, Height = 3.6f, Speed = 3f, RibbonWidth = .07f });
    }

    public override void _PhysicsProcess(double delta)
    {
        Covered = false;
        foreach (var node in GetTree().GetNodesInGroup(PushBlock.Group))
            if (node is PushBlock block && block.GlobalPosition.DistanceTo(GlobalPosition) < .62f) Covered = true;
        _air.SetActive(!Covered);
    }
}
