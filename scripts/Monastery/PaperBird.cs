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

/// <summary>A folded bird of paper that wakes when the glider has been taken, and flies ahead.</summary>
public partial class PaperBird : Node3D
{
    public Vector3[] Way = System.Array.Empty<Vector3>();
    private Node3D _left, _right;
    private float _time;
    private bool _flies;

    public override void _Ready()
    {
        var look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        var paint = new Painter(77);
        paint.Tri(new Vector3(0, .03f, -.24f), new Vector3(-.05f, 0, .16f), new Vector3(.05f, 0, .16f), Chalk);
        paint.Tri(new Vector3(0, .1f, -.3f), new Vector3(0, 0, -.12f), new Vector3(.03f, .02f, -.12f), Mason.Teal);
        AddChild(new MeshInstance3D { Mesh = paint.Bake(look) });
        foreach (int s in new[] { -1, 1 })
        {
            var wing = new Node3D();
            paint.Tri(new Vector3(0, .02f, -.14f), new Vector3(s * .4f, .04f, .06f), new Vector3(0, .02f, .1f), s < 0 ? Chalk : Chalk * .93f);
            wing.AddChild(new MeshInstance3D { Mesh = paint.Bake(look) });
            AddChild(wing);
            if (s < 0) _left = wing;
            else _right = wing;
        }
        Fold(1.35f);
    }

    private void Fold(float a) => (_left.Rotation, _right.Rotation) = (new Vector3(0, 0, -a), new Vector3(0, 0, a));

    public void Wake()
    {
        if (_flies || Way.Length == 0) return;
        _flies = true;
        Sfx.Play("page_turn", GlobalPosition);
        var tween = CreateTween();
        var from = Position;
        foreach (var to in Way)
        {
            tween.TweenProperty(this, "position", to, from.DistanceTo(to) / 3.4f).SetTrans(Tween.TransitionType.Sine);
            from = to;
        }
        tween.TweenCallback(Callable.From(QueueFree));
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        if (!_flies) { Fold(1.35f + .05f * Sin(_time * 1.6f)); return; }
        Fold(.15f + .5f * Sin(_time * 13f));
    }
}
