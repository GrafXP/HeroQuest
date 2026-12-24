using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// The grate in the hall of the mill, and the bronze plug beside it. Turned, it lets the water below run off; then the
/// grate stands up and the stair goes down into the third dungeon. On a journey the second warden has to let go of it
/// before: until then a cord with the sign of the arrow holds the plug. Its frame is a part of the hall.
/// </summary>
public partial class MillPlug : Node3D, IUsable
{
    public const string Id = "mill_plug";
    /// <summary>Half the opening in the floor, and how deep it really goes. The rest of the stair is paint.</summary>
    public const float Half = 1.24f, Deep = .7f;
    /// <summary>The middle of the grate, from the middle of the hall.</summary>
    public static readonly Vector3 Place = new(4.3f, 0, 2.7f);
    private static readonly Vector3 Cap = new(-2f, 0, -1.5f);

    public bool Open { get; private set; }
    public static bool Bound => GameState.Journey && !HeroQuest.Lighthouse.Lighthouse.Over && !GameState.Done.Contains(Id);
    public string Prompt => Bound ? Lang.T("Look at it") : Lang.T("Turn the plug");
    public Vector3 Spot => ToGlobal(Cap);
    public float Range => 2.2f;
    public bool CanUse(PlayerController hero) => !Open && Water.LevelAt(GlobalPosition) < GlobalPosition.Y + .3f;

    private Node3D _bars, _cap;
    private MeshInstance3D _water;

    public override void _Ready()
    {
        AddToGroup(IUsable.Group);
        var look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        Color iron = Paint("40414b"), wet = Paint("55635a"), slate = Paint("4c5558"), dark = Paint("0b1319");
        var paint = new Painter(631);
        // Four walls, three steps, and the painted rest of the stair at the bottom.
        for (int k = 0; k < 4; k++)
        {
            Vector3 a = Corner(k), b = Corner(k + 1);
            for (int j = 0; j < 3; j++)
            {
                float y0 = -Deep * j / 3f, y1 = -Deep * (j + 1) / 3f;
                paint.Quad(a + Up(y1), b + Up(y1), b + Up(y0), a + Up(y0), wet.Lerp(dark, j * .32f) * paint.Range(.9f, 1.05f));
            }
        }
        const float run = 2f * Half / 7f;
        for (int i = 0; i < 7; i++)
        {
            float x = -Half + (i + .5f) * run, y = i < 3 ? -.2f * (i + 1) : -Deep + .02f - i * .001f;
            var tint = slate.Lerp(dark, i / 6f);
            paint.Block(new Vector3(x, y - .18f, 0), new Vector3(run + .02f, .18f, 2f * Half), tint, rough: .008f);
            paint.Beam(new Vector3(x - run * .5f, y + .004f, -Half), new Vector3(x - run * .5f, y + .004f, Half), .03f, .012f, tint * 1.5f);
        }
        paint.Block(new Vector3(0, -Deep - .3f, 0), new Vector3(2f * Half, .3f, 2f * Half), dark, rough: 0f);
        AddChild(new MeshInstance3D { Name = "Stair", Mesh = paint.Bake(look), VisibilityRangeEnd = 60f });
        var ramp = new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0, Position = new Vector3(0, -Deep - .1f, 0) };
        ramp.AddToGroup("noclimb");
        ramp.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2f * Half, .2f, 2f * Half) } });
        float length = new Vector2(1.1f, Deep).Length();
        ramp.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(length, .1f, 2f * Half) }, Transform = new Transform3D(new Basis(Vector3.Back, -Atan2(Deep, 1.1f)), new Vector3(-Half + .52f, Deep * .5f + .03f, 0)) });
        AddChild(ramp);

        // The bars hang on hinges at the wall.
        AddChild(_bars = new Node3D { Name = "Bars", Position = new Vector3(1.4f, .27f, 0) });
        for (int i = -3; i <= 3; i++)
        {
            paint.Beam(new Vector3(-1.4f + i * .38f, 0, -1.4f), new Vector3(-1.4f + i * .38f, 0, 1.4f), .09f, .09f, iron);
            if (i % 2 == 0) paint.Beam(new Vector3(-2.8f, -.06f, i * .38f), new Vector3(0, -.06f, i * .38f), .1f, .06f, iron);
        }
        paint.Shaft(new Vector3(0, 0, -1.3f), new Vector3(0, 0, 1.3f), .09f, .09f, Bronze, 8);
        foreach (int s in new[] { -1, 1 }) paint.Beam(new Vector3(-2.8f, 0, s * 1.36f), new Vector3(0, 0, s * 1.36f), .12f, .12f, iron * .8f);
        _bars.AddChild(new MeshInstance3D { Mesh = paint.Bake(look), VisibilityRangeEnd = 80f });
        var body = new AnimatableBody3D { CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = false };
        body.AddToGroup("noclimb");
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2.8f, .14f, 2.8f) }, Position = new Vector3(-1.4f, -.02f, 0) });
        _bars.AddChild(body);

        // The plug: a bronze cap with a bar across it, on a stone of its own.
        paint.Block(new Vector3(Cap.X, -.05f, Cap.Z), new Vector3(.8f, .42f, .8f), Paint("8d8772"), rough: .012f, taper: .08f);
        AddChild(new MeshInstance3D { Name = "Stone", Mesh = paint.Bake(look), VisibilityRangeEnd = 80f });
        var stone = new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0 };
        stone.AddToGroup("noclimb");
        VaultKit.Cylinder(stone, .4f, .6f);
        stone.Position = Cap;
        AddChild(stone);
        AddChild(_cap = new Node3D { Name = "Cap", Position = Cap + Up(.37f) });
        paint.Shaft(Vector3.Zero, Up(.1f), .31f, .27f, Bronze, 14);
        paint.Ring(Up(.105f), .2f, .035f, Gold, 18);
        paint.Beam(new Vector3(-.34f, .16f, 0), new Vector3(.34f, .16f, 0), .09f, .1f, Bronze * 1.15f);
        foreach (int s in new[] { -1, 1 }) paint.Shaft(new Vector3(s * .34f, .08f, 0), new Vector3(s * .34f, .26f, 0), .06f, .05f, Gold, 8);
        _cap.AddChild(new MeshInstance3D { Mesh = paint.Bake(look), VisibilityRangeEnd = 80f });

        if (GameState.Done.Contains(Id))
        {
            Open = true;
            _bars.Rotation = new Vector3(0, 0, Up_);
            _cap.Position += Up(.16f);
            Way();
            return;
        }
        var water = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/millwater.gdshader") };
        var g = GlobalPosition;
        water.SetShaderParameter("box", new Vector4(g.X - Half, g.Z - Half, g.X + Half, g.Z + Half));
        AddChild(_water = new MeshInstance3D { Name = "Water", Mesh = new PlaneMesh { Size = Vector2.One * 2f * Half, Material = water }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = Up(-.06f), VisibilityRangeEnd = 60f });
        if (Bound) Cord(look);
    }

    private static Vector3 Corner(int k) => (k % 4) switch { 0 => new(-Half, 0, -Half), 1 => new(-Half, 0, Half), 2 => new(Half, 0, Half), _ => new(Half, 0, -Half) };
    private static readonly float Up_ = DegToRad(-94f);

    private void Cord(ShaderMaterial look)
    {
        var paint = new Painter(632);
        var hemp = Paint("c4ac7c");
        for (int i = 0; i < 4; i++)
        {
            var d = Radial(i * Tau / 4f + .6f);
            paint.Shaft(Cap + d * .44f + Up(.02f), Cap + d * .33f + Up(.47f), .035f, .035f, hemp, 5);
            paint.Shaft(Cap + d * .33f + Up(.47f), Cap + Up(.6f), .035f, .035f, hemp, 5);
        }
        paint.Shaft(Cap + Up(.57f), Cap + Up(.64f), .19f, .17f, Paint("27484a"), 12);
        // An arrow: the sign of the second warden.
        var sign = TheSink.Signs[1].SrgbToLinear();
        paint.Beam(Cap + new Vector3(-.12f, .65f, 0), Cap + new Vector3(.05f, .65f, 0), .03f, .01f, sign, Vector3.Up);
        paint.Tri(Cap + new Vector3(.04f, .656f, -.07f), Cap + new Vector3(.14f, .656f, 0), Cap + new Vector3(.04f, .656f, .07f), sign);
        AddChild(new MeshInstance3D { Name = "Cord", Mesh = paint.Bake(look), VisibilityRangeEnd = 60f });
    }

    public void Use(PlayerController hero)
    {
        if (Bound)
        {
            DungeonDirector.Hud(this)?.Whisper("A cord is tied around the plug, with the sign of an arrow on its seal. Whoever tied it lives below the lighthouse.");
            return;
        }
        Open = true;
        GameState.Finish(Id);
        GetParent().GetNodeOrNull("MillGrate")?.QueueFree();
        Sfx.Play("mirror_turn", Spot, 2f, .75f);
        var tween = CreateTween();
        tween.TweenProperty(_cap, "rotation:y", Tau, 1.1f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        tween.Parallel().TweenProperty(_cap, "position:y", _cap.Position.Y + .16f, 1.1f);
        tween.TweenCallback(Callable.From(() =>
        {
            Sfx.Play("water_fall", GlobalPosition, 0f, 1.15f);
            DungeonDirector.Rumble(this, .1f, 16f);
        }));
        tween.TweenProperty(_water, "position:y", -Deep - .1f, 1.5f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tween.TweenCallback(Callable.From(() => { _water.Visible = false; Sfx.Play("stone_slide", GlobalPosition, 2f, 1.1f); }));
        tween.TweenProperty(_bars, "rotation:z", Up_, 1.2f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        tween.TweenCallback(Callable.From(Way));
    }

    /// <summary>Whoever walks down the first steps is gone.</summary>
    private void Way()
    {
        VaultKit.Light(this, new Vector3(.4f, -.2f, 0), new Color("9fd6d2"), 4f, .9f);
        AddChild(new Portal { Name = "WayDown", Scene = HeroQuest.Mill.DrownedMill.Scene, Arrival = "Entrance", Size = new Vector3(1.5f, 1.6f, 2.2f), Position = new Vector3(.45f, -.1f, 0) });
    }
}

/// <summary>Keeps a painted wheel turning around a point of its own section, as long as anyone is near enough to see it.</summary>
public partial class Turns : Node
{
    public Vector3 Middle, Axis = Vector3.Up;
    /// <summary>Radians per second.</summary>
    public float Speed = .5f;
    private float _angle;

    public override void _Process(double delta)
    {
        _angle = Wrap(_angle + Speed * (float)delta, 0f, Tau);
        var turn = new Basis(Axis, _angle);
        GetParent<Node3D>().Transform = new Transform3D(turn, Middle - turn * Middle);
    }
}
