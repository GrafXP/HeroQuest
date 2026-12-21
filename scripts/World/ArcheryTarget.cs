using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;

namespace HeroQuest.World;

/// <summary>A straw target on a stand. Scores 1 to 10 by the distance from the middle, and can slide sideways.</summary>
public partial class ArcheryTarget : AnimatableBody3D, IHittable
{
    [Export] public float Slide;
    [Export] public float SlideTime = 3f;

    private const float Radius = .8f, Height = 1.5f;
    private Vector3 _start;
    private float _time, _sway;
    private Node3D _face;

    public override void _Ready()
    {
        _start = Position;
        SyncToPhysics = false;
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("noclimb");
        _face = new Node3D { Position = Vector3.Up * Height };
        AddChild(_face);
        string[] rings = { "f4ead2", "2f5d73", "e8433f", "ffd24d" };
        for (int i = 0; i < rings.Length; i++)
        {
            float r = Radius * (1f - i * .25f);
            Disc(_face, r, .22f + i * .012f, rings[i]);
        }
        foreach (float side in new[] { -1f, 1f })
        {
            var leg = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(.1f, 2.1f, .1f), Material = Paint("6b4028") },
                Position = new Vector3(side * .55f, 1f, -.2f), Rotation = new Vector3(-.12f, 0, side * -.14f),
            };
            AddChild(leg);
        }
        AddChild(new CollisionShape3D
        {
            Shape = new CylinderShape3D { Radius = Radius, Height = .24f }, Position = Vector3.Up * Height, Rotation = new Vector3(Mathf.Pi / 2f, 0, 0),
        });
    }

    private static StandardMaterial3D Paint(string hex) => new() { AlbedoColor = new Color(hex), Roughness = 1f, DiffuseMode = BaseMaterial3D.DiffuseModeEnum.Toon };

    private static void Disc(Node3D parent, float radius, float depth, string hex) => parent.AddChild(new MeshInstance3D
    {
        Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = depth, RadialSegments = 32, Rings = 1, Material = Paint(hex) },
        Rotation = new Vector3(Mathf.Pi / 2f, 0, 0),
    });

    public bool TakeHit(in HitInfo hit)
    {
        _sway = 1f;
        Sfx.Play("straw_hit", _face.GlobalPosition, 2f);
        if (!hit.Ranged) return true;   // a sword just knocks on the straw
        var at = _face.ToLocal(hit.Point);
        int score = Mathf.Clamp(10 - (int)(new Vector2(at.X, at.Y).Length() / Radius * 9.5f), 1, 10);
        if (score == 10) Sfx.Ui("bullseye");
        var label = new Label3D
        {
            Text = score == 10 ? "Bullseye! 10" : score.ToString(), FontSize = score == 10 ? 96 : 72, PixelSize = .006f, NoDepthTest = true, OutlineSize = 16,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = score == 10 ? new Color("ffd24d") : Colors.White, Position = Vector3.Up * 2.6f,
        };
        AddChild(label);
        var tween = label.CreateTween().SetParallel();
        tween.TweenProperty(label, "position:y", 3.6f, 1.3f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.TweenProperty(label, "modulate:a", 0f, .7f).SetDelay(.8f);
        tween.Chain().TweenCallback(Callable.From(label.QueueFree));
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        _sway = Mathf.MoveToward(_sway, 0f, (float)delta * 1.6f);
        _face.Rotation = new Vector3(.12f * _sway * _sway * Mathf.Sin(_time * 34f), 0, 0);
        if (Slide > 0f) Position = _start + Basis.X * Slide * Mathf.Sin(_time * Mathf.Tau / SlideTime / 2f);
    }
}
