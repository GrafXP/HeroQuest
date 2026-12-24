using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>
/// Closes a 3 x 4 m doorway. Origin: middle of the threshold. The slab rises into the wall above,
/// the grille sinks and lets arrows and blades through, the lid is a 6.6 m trapdoor that slides aside,
/// and the timber door goes up like the slab.
/// </summary>
public partial class Gate : Node3D, IMechanism
{
    public enum Make { Slab, Grille, Lid, Timber }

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
            if (Style == Make.Timber) _slab.AddChild(new MeshInstance3D { Name = "Timber", Mesh = _timber ??= Timber() });
            else
            {
                var mesh = VaultKit.Make(Style == Make.Grille ? "Grille" : "GateSlab", _slab);
                if (Style == Make.Grille && OpenAt >= 0) Hours.Paint(mesh, (Hour)OpenAt, .9f);
            }
            VaultKit.Box(_slab, new Vector3(3f, 4f, .4f), Vector3.Up * 2f);
        }
        IsOpen = StartOpen;
        _slab.Position = StartOpen ? Aside : Vector3.Zero;
        SetPhysicsProcess(OpenAt >= 0);
    }

    private static Mesh _timber;
    /// <summary>Planks behind iron bands, with a scale in the middle.</summary>
    private static Mesh Timber()
    {
        var paint = new World.Painter(88);
        Color wood = World.Painter.Paint("8a5a36"), iron = World.Painter.Paint("4a4344"), gold = World.Painter.Gold, teal = World.Painter.Paint("2a8078");
        for (int i = 0; i < 7; i++) paint.Block(new Vector3((i - 3) * .428f, 0, 0), new Vector3(.42f, 4f, .26f), wood * paint.Range(.82f, 1.08f), rough: .006f);
        foreach (float y in new[] { .35f, 1.95f, 3.55f })
        {
            paint.Block(new Vector3(0, y, 0), new Vector3(3f, .2f, .36f), iron, rough: .004f);
            for (int i = 0; i < 7; i++)
                foreach (int face in new[] { -1, 1 }) paint.Shaft(new Vector3((i - 3) * .428f, y + .1f, face * .17f), new Vector3((i - 3) * .428f, y + .1f, face * .23f), .05f, .03f, World.Painter.Bronze, 7);
        }
        foreach (int face in new[] { -1, 1 })
        {
            paint.Shaft(new Vector3(0, 2.05f, face * .1f), new Vector3(0, 2.05f, face * .22f), .62f, .6f, teal, 20);
            float z = face * .235f;
            paint.Beam(new Vector3(0, 1.7f, z), new Vector3(0, 2.42f, z), .06f, .03f, gold, Vector3.Right);
            paint.Beam(new Vector3(-.4f, 2.34f, z), new Vector3(.4f, 2.34f, z), .05f, .03f, gold, Vector3.Up);
            foreach (int side in new[] { -1, 1 })
            {
                paint.Beam(new Vector3(side * .38f, 2.34f, z), new Vector3(side * .38f, 2.0f, z), .02f, .02f, gold, Vector3.Right);
                paint.Shaft(new Vector3(side * .38f, 1.93f, z), new Vector3(side * .38f, 2.0f, z), .07f, .17f, gold, 10);
            }
        }
        return paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") });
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
