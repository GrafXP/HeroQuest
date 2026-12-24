using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Monastery;

/// <summary>A wooden prop that jams a hatch or a chute. Any blow knocks it out, a thrown stone as well.</summary>
public partial class Wedge : StaticBody3D, IHittable
{
    public bool Gone;
    public event System.Action Struck;
    private Node3D _model;

    public override void _Ready()
    {
        CollisionLayer = Gone ? 0 : Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("noclimb");
        if (!Gone) AddToGroup("hittable");
        AddChild(_model = new Node3D { Visible = !Gone });
        var paint = new Painter(72);
        paint.Beam(new Vector3(0, 0, .5f), new Vector3(0, 2.3f, -.3f), .2f, .2f, Mason.Pine, Vector3.Right);
        paint.Block(new Vector3(0, 0, .55f), new Vector3(.5f, .16f, .4f), Mason.Tar, rough: .006f);
        paint.Block(new Vector3(0, 1.0f, .12f), new Vector3(.28f, .3f, .3f), Mason.Red, rough: .006f);
        foreach (float y in new[] { .6f, 1.6f }) paint.Block(new Vector3(0, y, .5f - .35f * y), new Vector3(.25f, .1f, .27f), Mason.Copper, rough: .003f);
        _model.AddChild(new MeshInstance3D { Mesh = paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") }) });
        VaultKit.Box(this, new Vector3(.6f, 2.2f, 1.1f), new Vector3(0, 1.1f, .1f));
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (Gone) return false;
        Gone = true;
        CollisionLayer = 0;
        RemoveFromGroup("hittable");
        Sfx.Play("dummy_fall", GlobalPosition + Vector3.Up);
        VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up, new Color("996439"), 14, 4f);
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(_model, "rotation", new Vector3(1.4f, 0, .5f), .35f).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
        tween.TweenProperty(_model, "position", new Vector3(.2f, -.2f, .4f), .35f);
        Struck?.Invoke();
        return true;
    }
}
