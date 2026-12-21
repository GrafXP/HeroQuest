using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>A stone slab that rises into the wall above a 3 x 4 m doorway. Origin: middle of the threshold.</summary>
public partial class Gate : Node3D
{
    [Export] public bool StartOpen;
    [Export] public float Travel = 3.9f;

    public bool IsOpen { get; private set; }
    private AnimatableBody3D _slab;
    private Tween _move;

    public override void _Ready()
    {
        AddToGroup("noclimb");
        _slab = new AnimatableBody3D { Name = "Slab", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = false };
        AddChild(_slab);
        VaultKit.Make("GateSlab", _slab);
        VaultKit.Box(_slab, new Vector3(3f, 4f, .4f), Vector3.Up * 2f);
        IsOpen = StartOpen;
        _slab.Position = Vector3.Up * (StartOpen ? Travel : 0f);
    }

    public void Open() => Move(true, 1.6f);
    public void Close() => Move(false, .45f);

    private void Move(bool open, float seconds)
    {
        if (IsOpen == open) return;
        IsOpen = open;
        Sfx.Play(open ? "gate_open" : "gate_close", GlobalPosition + Vector3.Up * 2f);
        _move?.Kill();
        _move = CreateTween();
        _move.SetProcessMode(Tween.TweenProcessMode.Physics);
        _move.TweenProperty(_slab, "position:y", open ? Travel : 0f, seconds)
            .SetTrans(open ? Tween.TransitionType.Cubic : Tween.TransitionType.Quad).SetEase(open ? Tween.EaseType.InOut : Tween.EaseType.In);
        if (open) Fx.Dust(this, GlobalPosition + Vector3.Up * .05f, 1.3f);
        else _move.TweenCallback(Callable.From(() =>
        {
            Fx.Dust(this, GlobalPosition + Vector3.Up * .05f, 1.2f);
            VaultDirector.Rumble(this, .14f, 14f);
        }));
    }
}
