using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>A thick rope made fast to a stone bollard. Only the axe parts it, in the hand or thrown.</summary>
public partial class RopeTie : StaticBody3D, IHittable, INamed
{
    /// <summary>The other end of the rope, from this node.</summary>
    [Export] public Vector3 Reach = new(0, 8, -4);
    [Export] public NodePath Target;
    /// <summary>What it is called when somebody strikes it.</summary>
    [Export] public string Called = Core.Lang.Key("Bell Rope");

    public bool Cut { get; private set; }
    public string Label => Called;
    private Node3D _rope;
    private float _time, _shiver;

    public override void _Ready()
    {
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("noclimb");
        AddToGroup("hittable");
        VaultKit.Make("RopePost", this);
        VaultKit.Cylinder(this, .34f, 1.3f);
        // The taut rope can be struck too, up to head height.
        var foot = Vector3.Up * 1.05f;
        var way = (Reach - foot).Normalized();
        AddChild(new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Radius = .22f, Height = 2.6f }, Position = foot + way * 1.3f, Basis = Along(way),
        });
        _rope = new Node3D { Position = foot, Basis = Along(way) };
        AddChild(_rope);
        float length = foot.DistanceTo(Reach);
        _rope.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = .075f, BottomRadius = .075f, Height = length, RadialSegments = 8, Rings = 1, Material = VaultKit.Pigment(new Color("c79a5b")) },
            Position = Vector3.Up * length / 2f,
        });
        for (float y = .3f; y < length; y += .55f)
            _rope.AddChild(new MeshInstance3D
            {
                Mesh = new TorusMesh { InnerRadius = .06f, OuterRadius = .1f, Rings = 8, RingSegments = 4, Material = VaultKit.Pigment(new Color("8d6433")) },
                Position = Vector3.Up * y, Rotation = new Vector3(.4f, 0, 0),
            });
    }

    private static Basis Along(Vector3 up)
    {
        var side = Mathf.Abs(up.Dot(Vector3.Right)) > .95f ? Vector3.Forward : Vector3.Right;
        var z = side.Cross(up).Normalized();
        return new Basis(up.Cross(z).Normalized(), up, z);
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (Cut) return false;
        var at = GlobalPosition + Vector3.Up * 1.2f;
        if (hit.Weapon != WeaponId.Axe)
        {
            _shiver = 1f;
            Sfx.Play("straw_hit", at, -3f, .8f);
            DungeonDirector.Hud(this)?.Whisper("The rope is as thick as an arm and only shivers. A broad edge might part it.");
            return false;
        }
        Cut = true;
        Sfx.Play("rope_cut", at);
        VaultKit.Shatter(GetParent(), at, new Color("c79a5b"), 20, 4f);
        foreach (var child in GetChildren())
            if (child is CollisionShape3D { Shape: CapsuleShape3D } shape) shape.SetDeferred("disabled", true);
        // The loose end whips up and away.
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(_rope, "position", Reach, .5f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenProperty(_rope, "scale", new Vector3(1f, .02f, 1f), .5f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.Chain().TweenCallback(Callable.From(_rope.Hide));
        (GetNodeOrNull(Target) as IMechanism)?.Set(true);
        return true;
    }

    public override void _Process(double delta)
    {
        if (Cut || _shiver <= 0f) return;
        _time += (float)delta;
        _shiver = Mathf.MoveToward(_shiver, 0f, (float)delta * 1.8f);
        _rope.Position = Vector3.Up * 1.05f + Vector3.Right * .06f * _shiver * Mathf.Sin(_time * 50f);
    }
}
