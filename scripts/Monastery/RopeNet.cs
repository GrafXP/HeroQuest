using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using static Godot.Mathf;

namespace HeroQuest.Monastery;

/// <summary>A net of ropes that hangs rolled up at an edge until something lets it fall. Then it can be climbed. +Z points away from the wall, the origin is its foot.</summary>
public partial class RopeNet : Node3D, IMechanism
{
    public float High = 8f, Wide = 2f;
    public bool Hangs;
    private StaticBody3D _body;
    private MeshInstance3D _net;

    public override void _Ready()
    {
        var paint = new World.Painter(73);
        int n = RoundToInt(High / .5f);
        for (int i = 0; i <= 4; i++) paint.Shaft(new Vector3((i / 4f - .5f) * Wide, 0, .14f), new Vector3((i / 4f - .5f) * Wide, High, .1f), .03f, .03f, Mason.Rope, 5);
        for (int j = 0; j < n; j++) paint.Shaft(new Vector3(-Wide / 2f, .2f + j * .5f, .14f), new Vector3(Wide / 2f, .2f + j * .5f, .14f), .03f, .03f, Mason.Rope, 5);
        for (int j = 0; j < n; j += 3) paint.Quad(new Vector3(-Wide / 2f - .02f, .9f + j * .5f, .17f), new Vector3(-Wide / 2f + .16f, .9f + j * .5f, .17f), new Vector3(-Wide / 2f + .1f, .3f + j * .5f, .19f), new Vector3(-Wide / 2f - .06f, .2f + j * .5f, .19f), Mason.Red, .3f);
        AddChild(_net = new MeshInstance3D { Mesh = paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") }), Position = World.Painter.Up(High) });
        _net.Mesh.ResourceName = "Net";
        AddChild(_body = new StaticBody3D { Name = "Holds", CollisionLayer = 0, CollisionMask = 0 });
        VaultKit.Box(_body, new Vector3(Wide, High, .16f), new Vector3(0, High / 2f, .06f));
        Hang(Hangs ? 1f : .06f);
        if (Hangs) _body.CollisionLayer = Layers.World;
    }

    /// <summary>1 is all the way down. Rolled up, it lies under the edge.</summary>
    private void Hang(float k)
    {
        _net.Scale = new Vector3(1f, k, 1f);
        _net.Position = World.Painter.Up(High * (1f - k));
    }

    public void Set(bool on)
    {
        if (!on || Hangs) return;
        Hangs = true;
        Sfx.Play("rope_cut", GlobalPosition + World.Painter.Up(High), -3f);
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(Hang), .06f, 1f, .7f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(() => _body.CollisionLayer = Layers.World));
    }
}
