using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>A block resting on a cushion of air. See DriftFloor.</summary>
public partial class DriftStone : AnimatableBody3D, IHittable
{
    private const float Speed = 9f;

    public DriftFloor Floor;
    public Vector2I Home, Cell;
    public bool Moving { get; private set; }
    private MeshInstance3D _mesh;
    private ShaderMaterial _glow;
    private Vector3 _target;
    private SoundLoop _grind;

    public override void _Ready()
    {
        Cell = Home;
        SyncToPhysics = false;
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("hittable");
        _mesh = VaultKit.Make("DriftStone", this);
        _glow = VaultKit.OwnGlow(_mesh, "Core");
        VaultKit.Box(this, new Vector3(1.7f, 1.35f, 1.7f), Vector3.Up * .675f);
        _grind = SoundLoop.On(this, "stone_slide", 0f, Vector3.Up * .3f, .07f);
    }

    public bool TakeHit(in HitInfo hit)
    {
        // The stone leaves along the grid axis closest to the blow.
        var d = hit.Direction;
        var way = Mathf.Abs(d.X) > Mathf.Abs(d.Z) ? new Vector2I(Mathf.Sign(d.X), 0) : new Vector2I(0, Mathf.Sign(d.Z));
        if (Moving) return false;
        Sfx.Play("stone_knock", GlobalPosition + Vector3.Up * .7f);
        // Only a blow square onto a face moves it. A wide swing also grazes the stone next door.
        var from = GlobalPosition - hit.Origin;
        bool square = Mathf.Abs(way.X != 0 ? from.Z : from.X) < 1f;
        if (!square || !Floor.Shove(this, way)) Rock(new Vector3(way.X, 0, way.Y));
        return true;
    }

    public void SlideTo(Vector2I cell, Vector3 position)
    {
        Cell = cell;
        _target = position;
        Moving = true;
        _grind.Level = 1f;
        Fx.Dust(GetParent(), GlobalPosition + Vector3.Up * .05f, .9f);
    }

    public void GoHome(Vector3 position)
    {
        Cell = Home;
        Position = position;
        ResetPhysicsInterpolation();
        _mesh.Scale = Vector3.One * .1f;
        Sfx.Play("stone_return", GlobalPosition);
        CreateTween().TweenProperty(_mesh, "scale", Vector3.One, .35f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * .7f, VaultKit.Breath, 14, 3f, true);
    }

    public void Lock()
    {
        RemoveFromGroup("hittable");
        AddToGroup("noclimb");
        _glow?.SetShaderParameter("glow", 3.2f);
        Sfx.Play("stone_lock", GlobalPosition);
        CreateTween().TweenProperty(_mesh, "position:y", -.12f, .5f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
    }

    private void Rock(Vector3 way)
    {
        var tween = CreateTween();
        tween.TweenProperty(_mesh, "position", way * .07f, .05f);
        tween.TweenProperty(_mesh, "position", Vector3.Zero, .2f).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Moving) return;
        Position = Position.MoveToward(_target, Speed * (float)delta);
        _mesh.Position = Vector3.Up * .05f;
        if (Position != _target) return;
        Moving = false;
        _grind.Level = 0f;
        Sfx.Play("stone_stop", GlobalPosition);
        _mesh.Position = Vector3.Zero;
        Fx.Dust(GetParent(), GlobalPosition + Vector3.Up * .05f, .8f);
        DungeonDirector.Rumble(this, .08f, 16f);
        Floor.Refresh();
    }
}
