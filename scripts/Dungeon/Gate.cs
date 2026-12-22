using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>
/// Closes a 3 x 4 m doorway. Origin: middle of the threshold. The slab rises into the wall above,
/// the grille sinks and lets arrows and blades through, the lid is a 6.6 m trapdoor that slides aside.
/// </summary>
public partial class Gate : Node3D, IMechanism
{
    public enum Make { Slab, Grille, Lid }

    [Export] public Make Style;
    [Export] public bool StartOpen;
    [Export] public float Travel = 3.9f;
    /// <summary>In the belfry: stands open while this Hour (0 Dusk, 1 Dawn, 2 Noon) rules, and only then.</summary>
    [Export] public int OpenAt = -1;

    public bool IsOpen { get; private set; }
    private AnimatableBody3D _slab;
    private Tween _move;
    private Vector3 Aside => Style switch { Make.Grille => Vector3.Down * 4.05f, Make.Lid => Vector3.Left * 6.8f, _ => Vector3.Up * Travel };

    public override void _Ready()
    {
        AddToGroup("noclimb");
        _slab = new AnimatableBody3D { Name = "Slab", CollisionLayer = Style == Make.Grille ? Layers.Grille : Layers.World, CollisionMask = 0, SyncToPhysics = false };
        AddChild(_slab);
        if (Style == Make.Lid)
        {
            VaultKit.Make("Lid", _slab);
            VaultKit.Box(_slab, new Vector3(6.6f, .5f, 6.6f), Vector3.Down * .25f);
        }
        else
        {
            var mesh = VaultKit.Make(Style == Make.Grille ? "Grille" : "GateSlab", _slab);
            if (Style == Make.Grille && OpenAt >= 0) Hours.Paint(mesh, (Hour)OpenAt, .9f);
            VaultKit.Box(_slab, new Vector3(3f, 4f, .4f), Vector3.Up * 2f);
        }
        IsOpen = StartOpen;
        _slab.Position = StartOpen ? Aside : Vector3.Zero;
        SetPhysicsProcess(OpenAt >= 0);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (BelfryDirector.Of(this) is { } tower) Set(tower.Now == (Hour)OpenAt);
    }

    public void Open() => Move(true, Style == Make.Lid ? 2.6f : 1.6f);
    public void Close() => Move(false, Style == Make.Lid ? 1.2f : .45f);
    public void Set(bool on)
    {
        if (on) Open();
        else Close();
    }

    private void Move(bool open, float seconds)
    {
        if (IsOpen == open) return;
        IsOpen = open;
        Sfx.Play(open ? "gate_open" : "gate_close", GlobalPosition + Vector3.Up * 2f);
        _move?.Kill();
        _move = CreateTween();
        _move.SetProcessMode(Tween.TweenProcessMode.Physics);
        _move.TweenProperty(_slab, "position", open ? Aside : Vector3.Zero, seconds)
            .SetTrans(open ? Tween.TransitionType.Cubic : Tween.TransitionType.Quad).SetEase(open ? Tween.EaseType.InOut : Tween.EaseType.In);
        if (open) Fx.Dust(this, GlobalPosition + Vector3.Up * .05f, 1.3f);
        else _move.TweenCallback(Callable.From(() =>
        {
            Fx.Dust(this, GlobalPosition + Vector3.Up * .05f, 1.2f);
            DungeonDirector.Rumble(this, .14f, 14f);
        }));
    }
}
