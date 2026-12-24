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
/// The iron lid in the floor of the lighthouse. A ray is engraved on it, and its outer half has been turned away from
/// the inner one. When both meet, light runs through the groove, the lid parts, and the way down is open for good. On a
/// journey the first warden has to let go of it before: until then a cord with the sign of the wing holds it.
/// </summary>
public partial class TowerLid : Node3D, IUsable
{
    public const string Id = "lighthouse_lid";
    private const float R = 2.25f;
    private const int Notches = 8, Off = 3;

    public bool Open { get; private set; }
    public static bool Bound => GameState.Journey && !HeroQuest.Monastery.Monastery.Over && !GameState.Done.Contains(Id);
    public string Prompt => Bound ? Lang.T("Look at it") : Lang.T("Turn the ray");
    public Vector3 Spot => GlobalPosition;
    public float Range => 3.3f;
    public bool CanUse(PlayerController hero) => !Open && _wait <= 0f;

    private readonly Node3D[] _halves = new Node3D[2];
    private Node3D _heart;
    private StaticBody3D _body;
    private StandardMaterial3D _groove;
    private int _notch = Off;
    private float _wait;

    public override void _Ready()
    {
        AddToGroup(IUsable.Group);
        var look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        Color iron = Paint("3b444c"), dark = Paint("0c1a24");
        var paint = new Painter(611);
        // The hole: steps that wind down into the dark, seen once the lid has parted.
        paint.Ring(Up(.006f), R + .12f, .2f, Gold, 40);
        for (int i = 0; i < 16; i++)
        {
            float a = i * Tau / 16f, b = (i + 1) * Tau / 16f;
            var tint = dark.Lerp(Paint("8fb7bd"), .75f * (1f - i / 15f));
            paint.Quad(Radial(a) * .5f + Up(.004f), Radial(a) * R + Up(.004f), Radial(b) * R + Up(.004f), Radial(b) * .5f + Up(.004f), tint);
        }
        paint.Ring(Up(.005f), .5f, .5f, dark, 20);
        AddChild(new MeshInstance3D { Name = "Hole", Mesh = paint.Bake(look) });

        // Two halves on hinges, north and south. The outer half of the ray lies on the southern one, towards the door.
        for (int k = 0; k < 2; k++)
        {
            float side = k == 0 ? -1f : 1f;
            AddChild(_halves[k] = new Node3D { Name = $"Half{k + 1}", Position = new Vector3(0, 0, side * R) });
            Vector3 At(Vector3 p) => p - new Vector3(0, 0, side * R);
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                float a = side * Pi * i / n, b = side * Pi * (i + 1) / n;
                foreach (var (y, tint) in new[] { (.1f, iron), (.02f, dark) }) paint.Face(At(Up(y)), At(Radial(a) * R + Up(y)), At(Radial(b) * R + Up(y)), At(Up(.06f)), tint);
                paint.Face(At(Radial(a) * R + Up(.02f)), At(Radial(b) * R + Up(.02f)), At(Radial(b) * R + Up(.1f)), At(Up(.06f)), iron * .8f);
                paint.Face(At(Radial(a) * R + Up(.02f)), At(Radial(b) * R + Up(.1f)), At(Radial(a) * R + Up(.1f)), At(Up(.06f)), iron * .8f);
                paint.Shaft(At(Radial(a) * 2.12f + Up(.1f)), At(Radial(b) * 2.12f + Up(.1f)), .035f, .035f, Bronze, 5);
            }
            for (int i = 1; i < 8; i++)
            {
                // Seven short rays, and in the east the outer half of the long one.
                float a = i * Tau / 8f;
                if ((Sin(a) > 0f) != (side > 0f) || Abs(Sin(a)) < .01f) continue;
                paint.Tri(At(Radial(a - .07f) * 1.25f + Up(.108f)), At(Radial(a) * 1.72f + Up(.108f)), At(Radial(a + .07f) * 1.25f + Up(.108f)), Bronze);
            }
            _halves[k].AddChild(new MeshInstance3D { Mesh = paint.Bake(look) });
        }
        _groove = new StandardMaterial3D { AlbedoColor = new Color("6b5a34"), EmissionEnabled = true, Emission = new Color("fff0c0"), EmissionEnergyMultiplier = .06f };
        AddChild(new MeshInstance3D { Name = "OuterRay", Mesh = new BoxMesh { Size = new Vector3(.95f, .03f, .17f), Material = _groove }, Position = new Vector3(1.62f, .11f, 0) });
        AddChild(_heart = new Node3D { Name = "Heart" });
        paint.Shaft(Up(.09f), Up(.14f), 1.08f, 1.04f, iron * 1.25f, 24);
        paint.Ring(Up(.145f), 1f, .07f, Gold, 30);
        paint.Ring(Up(.145f), .34f, .34f, Gold, 18);
        paint.Ring(Up(.15f), .2f, .2f, Paint("f2e2b7"), 16);
        for (int i = 0; i < 4; i++) paint.Shaft(Radial(i * Tau / 4f + .8f) * .78f + Up(.14f), Radial(i * Tau / 4f + .8f) * .78f + Up(.24f), .07f, .06f, Bronze, 8);
        _heart.AddChild(new MeshInstance3D { Mesh = paint.Bake(look) });
        _heart.AddChild(new MeshInstance3D { Name = "InnerRay", Mesh = new BoxMesh { Size = new Vector3(.66f, .03f, .17f), Material = _groove }, Position = new Vector3(.66f, .15f, 0) });
        _heart.Rotation = new Vector3(0, -_notch * Tau / Notches, 0);

        AddChild(_body = new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0 });
        _body.AddToGroup("noclimb");
        VaultKit.Cylinder(_body, R, .1f);
        if (Bound) Cord(look);
        if (GameState.Done.Contains(Id)) Part(true);
    }

    private Node3D _cord;
    private void Cord(ShaderMaterial look)
    {
        var paint = new Painter(612);
        var hemp = Paint("c4ac7c");
        foreach (int s in new[] { -1, 1 })
        {
            paint.Shaft(new Vector3(0, .2f, s * 2.4f), new Vector3(0, .26f, 0), .05f, .05f, hemp, 6);
            paint.Shaft(new Vector3(0, 0, s * 2.4f), new Vector3(0, .32f, s * 2.4f), .09f, .06f, Bronze, 8);
        }
        paint.Shaft(new Vector3(0, .22f, 0), new Vector3(0, .32f, 0), .34f, .32f, Paint("27484a"), 14);
        // A wing: the sign of the first warden.
        for (int i = 0; i < 3; i++) paint.Tri(new Vector3(-.2f + i * .03f, .33f, -.14f + i * .11f), new Vector3(.24f - i * .05f, .33f, -.2f + i * .12f), new Vector3(-.14f + i * .03f, .33f, -.04f + i * .11f), TheSink.Signs[0].SrgbToLinear());
        AddChild(_cord = new Node3D { Name = "Cord" });
        _cord.AddChild(new MeshInstance3D { Mesh = paint.Bake(look) });
    }

    public void Use(PlayerController hero)
    {
        if (Bound)
        {
            DungeonDirector.Hud(this)?.Whisper("A taut cord holds the lid, with the sign of a wing on its seal. Whoever tied it lives in the monastery on the cliffs.");
            return;
        }
        _wait = .7f;
        _notch = PosMod(_notch - 1, Notches);
        Sfx.Play("mirror_turn", GlobalPosition, 2f, .7f);
        var tween = CreateTween();
        tween.TweenProperty(_heart, "rotation:y", _heart.Rotation.Y + Tau / Notches, .5f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        if (_notch != 0) return;
        Open = true;
        GameState.Finish(Id);
        tween.TweenCallback(Callable.From(() =>
        {
            Sfx.Play("shell_lock", GlobalPosition, 2f, .8f);
            _groove.EmissionEnergyMultiplier = 3f;
        }));
        tween.TweenInterval(.7f);
        tween.TweenCallback(Callable.From(() => Part(false)));
    }

    private void Part(bool atOnce)
    {
        Open = true;
        _groove.EmissionEnergyMultiplier = 3f;
        var ray = GetNode<Node3D>("OuterRay");
        (ray.Visible, _heart.Visible) = (!atOnce, !atOnce);
        VaultKit.Light(this, Up(.5f), new Color("dff4ff"), 5f, 1.8f);
        if (atOnce)
        {
            for (int k = 0; k < 2; k++) _halves[k].Rotation = new Vector3((k == 0 ? -1f : 1f) * 1.75f, 0, 0);
            Free_();
            return;
        }
        Sfx.Play("stone_slide", GlobalPosition, 4f, .8f);
        DungeonDirector.Rumble(this, .14f, 20f);
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(_heart, "scale", Vector3.One * .02f, .5f);
        tween.TweenProperty(ray, "scale", Vector3.One * .02f, .5f);
        for (int k = 0; k < 2; k++) tween.TweenProperty(_halves[k], "rotation:x", (k == 0 ? -1f : 1f) * 1.75f, 1.5f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        tween.Chain().TweenCallback(Callable.From(Free_));
    }

    /// <summary>Nothing lies over the hole any more: whoever steps in is gone.</summary>
    private void Free_()
    {
        (_heart.Visible, GetNode<Node3D>("OuterRay").Visible) = (false, false);
        _body.CollisionLayer = 0;
        AddChild(new Portal { Name = "WayDown", Scene = HeroQuest.Lighthouse.Lighthouse.Scene, Arrival = "Entrance", Size = new Vector3(2.4f, 2f, 2.4f) });
    }

    public override void _PhysicsProcess(double delta) => _wait -= (float)delta;
}

/// <summary>The great lamp, once it points at the sky again: two rays that turn over the sea and the coast at night.</summary>
public partial class SeaBeam : Node3D
{
    /// <summary>Metres around the tower in which the ground stays shut at night.</summary>
    public const float Guards = 330f;
    public static readonly Vector2 Tower = new(72f, 505f);
    private const float Long = 240f;
    private ShaderMaterial _look;
    private OmniLight3D _lamp;

    /// <summary>Whether the light of the tower watches over this place.</summary>
    public static bool Over(Vector3 at) => HeroQuest.Lighthouse.Lighthouse.Over && new Vector2(at.X, at.Z).DistanceTo(Tower) < Guards;

    public override void _Ready()
    {
        _look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/lightbeam.gdshader") };
        foreach (int s in new[] { -1, 1 })
            AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 6.5f, BottomRadius = .5f, Height = Long, RadialSegments = 20, Rings = 1, CapTop = false, CapBottom = false, Material = _look }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Rotation = new Vector3(0, 0, -s * Pi / 2f), Position = new Vector3(s * Long / 2f, 0, 0),
            });
        _lamp = new OmniLight3D { LightColor = new Color("fff0c8"), OmniRange = 26f, LightEnergy = 0f };
        AddChild(_lamp);
    }

    public override void _Process(double delta)
    {
        RotateY((float)delta * .3f);
        float dark = Clamp(1.15f - DayNight.LightAt(this) * 1.4f, 0f, 1f);
        _look.SetShaderParameter("power", .1f + .5f * dark);
        _lamp.LightEnergy = .4f + 3f * dark;
    }
}
