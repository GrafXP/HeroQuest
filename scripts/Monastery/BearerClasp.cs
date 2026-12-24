using Godot;
using HeroQuest.Combat;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Monastery;

/// <summary>One of the three clasps on the yoke of the Bearer. It passes every blow on.</summary>
public partial class BearerClasp : Area3D, IHittable
{
    public Bearer Bearer;

    public override void _Ready()
    {
        (TopLevel, PhysicsInterpolationMode) = (true, PhysicsInterpolationModeEnum.Off);
        (CollisionLayer, CollisionMask, Monitoring) = (Layers.Hittable, 0, false);
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = .62f }, Position = Up(.2f) });
        var paint = new Painter(91);
        paint.Shaft(Vector3.Zero, Up(.2f), .42f, .4f, Mason.Copper, 16);
        paint.Shaft(Up(.16f), Up(.36f), .36f, .3f, Mason.Red, 16);
        paint.Shaft(Up(.34f), Up(.44f), .16f, .1f, Gold, 12);
        for (int i = 0; i < 8; i++) paint.Shaft(Radial(i * Tau / 8f) * .38f + Up(.1f), Radial(i * Tau / 8f) * .45f + Up(.1f), .045f, .025f, Gold, 6);
        AddChild(new MeshInstance3D { Mesh = paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") }) });
    }

    public bool TakeHit(in HitInfo hit) => Visible && Bearer.TakeHit(hit);

    /// <summary>It has parted.</summary>
    public void Part()
    {
        Visible = false;
        CollisionLayer = 0;
    }
}
