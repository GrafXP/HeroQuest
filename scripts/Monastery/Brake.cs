using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Monastery;

/// <summary>
/// A drum with a copper rope on it, and a pin that keeps it from turning. A hand can pull the pin, or a machine does.
/// Stands with its back to a wall; +Z looks into the room.
/// </summary>
public partial class Brake : Node3D, IUsable, IMechanism
{
    /// <summary>The pin can be pulled by hand. Otherwise only a machine releases it.</summary>
    public bool ByHand = true;
    /// <summary>Lets go of nothing before this is true.</summary>
    public System.Func<bool> When;
    public string Does = Core.Lang.Key("Pull the pin");
    /// <summary>Its sign: a loaf, a knot, or none.</summary>
    public Color Sign = Mason.Copper;
    public bool Released;
    public event System.Action Let;

    public string Prompt => Does;
    public Vector3 Spot => GlobalPosition + GlobalBasis.Z * .5f;
    public float Range => 1.9f;
    public bool CanUse(PlayerController hero) => ByHand && !Released && When?.Invoke() != false;
    public void Use(PlayerController hero) => Set(true);

    private Node3D _drum, _pin;
    private float _spin;

    public override void _Ready()
    {
        AddToGroup(IUsable.Group);
        AddToGroup("noclimb");
        var paint = new Painter(71);
        foreach (int s in new[] { -1, 1 })
        {
            paint.Block(new Vector3(s * .62f, 0, .5f), new Vector3(.2f, 1.75f, .5f), Mason.Oak, taper: .1f, rough: .006f);
            paint.Block(new Vector3(s * .62f, 1.05f, .5f), new Vector3(.26f, .34f, .56f), Mason.Iron, rough: .004f);
            paint.Beam(new Vector3(s * .62f, .1f, .74f), new Vector3(s * .62f, .1f, 1.1f), .2f, .18f, Mason.Tar);
        }
        paint.Block(new Vector3(0, 1.72f, .5f), new Vector3(1.5f, .16f, .56f), Mason.Tar, rough: .006f);
        paint.Block(new Vector3(0, 0, .5f), new Vector3(1.6f, .12f, .8f), Mason.Tar, rough: .006f);
        // The sign over it.
        paint.At = new Transform3D(new Basis(Vector3.Right, Pi / 2f), new Vector3(0, 2.2f, .52f));
        paint.Ring(Vector3.Zero, .26f, .26f, Mason.Ink, 16);
        paint.Ring(Up(.01f), .24f, .035f, Gold, 20);
        paint.Ring(Up(.012f), .15f, .15f, Sign, 10);
        paint.At = Transform3D.Identity;
        paint.Block(new Vector3(0, 1.86f, .46f), new Vector3(.62f, .66f, .08f), Mason.Tar, rough: .004f);
        var look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        AddChild(new MeshInstance3D { Name = "Frame", Mesh = paint.Bake(look) });
        var body = new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0 };
        VaultKit.Box(body, new Vector3(1.6f, 1.9f, .8f), new Vector3(0, .95f, .5f));
        AddChild(body);

        AddChild(_drum = new Node3D { Name = "Drum", Position = new Vector3(0, 1.2f, .5f) });
        paint.Shaft(new Vector3(-.5f, 0, 0), new Vector3(.5f, 0, 0), .3f, .3f, Mason.Pine, 12);
        for (int i = 0; i < 9; i++) paint.Shaft(new Vector3(-.42f + i * .1f, 0, 0), new Vector3(-.34f + i * .1f, 0, 0), .36f, .36f, Mason.Copper * (i % 2 == 0 ? 1f : .8f), 14);
        foreach (int s in new[] { -1, 1 })
        {
            paint.Shaft(new Vector3(s * .48f, 0, 0), new Vector3(s * .53f, 0, 0), .46f, .46f, Mason.Iron, 16);
            for (int i = 0; i < 8; i++) paint.Shaft(new Vector3(s * .505f, 0, 0) + new Vector3(0, Cos(i * Tau / 8f), Sin(i * Tau / 8f)) * .44f, new Vector3(s * .505f, 0, 0) + new Vector3(0, Cos(i * Tau / 8f), Sin(i * Tau / 8f)) * .56f, .045f, .03f, Mason.Iron, 5);
        }
        _drum.AddChild(new MeshInstance3D { Mesh = paint.Bake(look) });
        AddChild(_pin = new Node3D { Name = "Pin", Position = new Vector3(.36f, 1.64f, .72f) });
        paint.Shaft(new Vector3(0, .12f, 0), new Vector3(0, -.4f, -.12f), .05f, .035f, Mason.Iron, 6);
        paint.Shaft(new Vector3(-.18f, .14f, 0), new Vector3(.18f, .14f, 0), .045f, .045f, Mason.Red, 8);
        paint.Quad(new Vector3(-.05f, .1f, .05f), new Vector3(.07f, .1f, .05f), new Vector3(.09f, -.42f, .1f), new Vector3(-.09f, -.5f, .1f), Mason.Red, .4f);
        _pin.AddChild(new MeshInstance3D { Mesh = paint.Bake(look) });
        if (Released) _pin.Visible = false;
        SetProcess(false);
    }

    public void Set(bool on)
    {
        if (!on || Released) return;
        Released = true;
        _spin = 26f;
        SetProcess(true);
        Sfx.Play("switch_strike", GlobalPosition + Up(1.4f), 0f, .8f);
        Sfx.Play("vane_turn", GlobalPosition + Up(1.2f), 2f, 1.2f);
        VaultKit.Shatter(GetParent(), _pin.GlobalPosition, new Color("ffd572"), 8, 3f, true);
        var tween = CreateTween();
        tween.TweenProperty(_pin, "position", _pin.Position + new Vector3(.3f, .7f, .5f), .22f);
        tween.TweenCallback(Callable.From(() => _pin.Visible = false));
        Let?.Invoke();
    }

    public override void _Process(double delta)
    {
        _drum.RotateX(_spin * (float)delta);
        _spin = MoveToward(_spin, 0f, (float)delta * 9f);
        if (_spin <= 0f) SetProcess(false);
    }
}
