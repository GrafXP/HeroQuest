using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Player;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Dungeon;

/// <summary>A small capstan. A hand turns it, and something elsewhere turns with it.</summary>
public partial class Handle : StaticBody3D, IUsable
{
    public string Does = Core.Lang.Key("Turn the mirror");
    public Func<bool> When;
    public event Action Turned;
    public string Prompt => Does;
    public Vector3 Spot => GlobalPosition;
    /// <summary>Less where several of them stand side by side.</summary>
    public float Near = 1.9f;
    public float Range => Near;
    /// <summary>There is something to turn, now or in a moment.</summary>
    public bool Live => When?.Invoke() != false && Does != "";
    public bool CanUse(PlayerController hero) => _wait <= 0f && When?.Invoke() != false;
    private float _wait, _turn;
    private Node3D _wheel;
    private static Mesh _post, _spokes;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask) = (Layers.World, 0);
        AddToGroup(IUsable.Group);
        AddToGroup("noclimb");
        if (_post == null)
        {
            var paint = new Painter(48);
            paint.Shaft(Vector3.Zero, Up(.12f), .42f, .36f, Monastery.Mason.Slate, 12);
            paint.Shaft(Up(.1f), Up(.86f), .13f, .1f, Bronze, 10);
            foreach (float y in new[] { .2f, .72f }) paint.Shaft(Up(y), Up(y + .06f), .17f, .17f, Gold, 10);
            _post = paint.Bake(House.Look);
            paint.Shaft(Up(-.05f), Up(.09f), .14f, .12f, Gold, 10);
            for (int i = 0; i < 4; i++)
            {
                var d = Radial(i * Tau / 4f);
                paint.Shaft(d * .08f, d * .46f + Up(.03f), .032f, .028f, Bronze, 6);
                paint.Shaft(d * .44f + Up(.0f), d * .44f + Up(.2f), .035f, .045f, Wood, 7);
            }
            for (int i = 0; i < 16; i++) paint.Shaft(Radial(i * Tau / 16f) * .36f + Up(.02f), Radial((i + 1) * Tau / 16f) * .36f + Up(.02f), .025f, .025f, Bronze, 5);
            _spokes = paint.Bake(House.Look);
        }
        AddChild(new MeshInstance3D { Mesh = _post });
        AddChild(_wheel = new Node3D { Position = Up(.88f) });
        _wheel.AddChild(new MeshInstance3D { Mesh = _spokes });
        VaultKit.Cylinder(this, .3f, 1f);
    }

    public void Use(PlayerController hero)
    {
        (_wait, _turn) = (.75f, _turn + Pi / 2f);
        Sfx.Play("vane_turn", GlobalPosition + Up(.9f), -5f, 1.4f);
        Turned?.Invoke();
    }

    public override void _PhysicsProcess(double delta)
    {
        _wait -= (float)delta;
        _wheel.Rotation = new Vector3(0, Lerp(_wheel.Rotation.Y, _turn, 1f - Exp(-9f * (float)delta)), 0);
    }
}
