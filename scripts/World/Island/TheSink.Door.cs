using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Beneath;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

// The door at the bottom of the shaft, the landing behind it, and the plate that calls the great seal down.
public sealed partial class TheSink
{
    /// <summary>Behind the door of the last dungeon, where the great seal cannot reach anybody.</summary>
    public static readonly Vector3 Landing = new(572f, -62.25f, 465.1f);
    private float Sill => Hollow.Floor - GreatSealTravel + .3f;
    private CallPlate _call;

    private void Vestibule(float inset, Mesh leaf)
    {
        var at = new Vector3(Middle.X, Sill, Middle.Z);
        Color rough = Paint("4c4a60"), dark = Paint("2f2d42");
        Paint.At = new Transform3D(Basis.Identity, at);
        const float deep = -14.9f, half = 2.32f, high = 6.1f;
        // Floor, walls and roof in courses, and a mouth of darkness at the end.
        for (int j = 0; j < 4; j++)
            for (int i = 0; i < 4; i++)
                Paint.Block(new Vector3(-1.74f + i * 1.16f, -.6f, -10.4f - j * 1.32f), new Vector3(1.14f, .6f, 1.3f), Grey * Paint.Range(.5f, .66f), rough: .01f);
        Paint.Block(new Vector3(0, -.6f, -9.98f + .02f), new Vector3(4.64f, .6f, .5f), Basalt, rough: .006f);
        for (int row = 0; row < 7; row++)
        {
            foreach (int s in new[] { -1, 1 })
                for (int j = 0; j < 3; j++) Paint.Block(new Vector3(s * (half + .2f), row * .88f, -11.2f - j * 1.6f - .4f * (row % 2)), new Vector3(.44f, .87f, 1.58f), (row % 3 == 0 ? dark : rough) * Paint.Range(.85f, 1.12f), rough: .018f);
            foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * 1.95f, row * .88f, deep + 1.1f), new Vector3(.86f, .87f, .6f), Pale * Paint.Range(.4f, .55f), rough: .014f);
        }
        Paint.Block(new Vector3(0, 4.1f, deep + 1.1f), new Vector3(4.6f, 2.1f, .6f), rough, rough: .014f);
        Paint.Block(new Vector3(0, high, -12.6f), new Vector3(5.2f, .5f, 4.8f), dark, rough: .01f);
        const float dark_ = -13.96f;
        Paint.Quad(new Vector3(-1.56f, 4.14f, dark_), new Vector3(1.56f, 4.14f, dark_), new Vector3(1.56f, 0, dark_), new Vector3(-1.56f, 0, dark_), Night);
        // A lamp in each wall, and five thin lines that lead on.
        for (int i = 0; i < 5; i++) foreach (int s in new[] { -1, 1 }) Paint.Quad(new Vector3(s * (half - .03f), 1.7f + i * .1f, -10.6f), new Vector3(s * (half - .03f), 1.7f + i * .1f, deep + 1.4f), new Vector3(s * (half - .03f), 1.75f + i * .1f, deep + 1.4f), new Vector3(s * (half - .03f), 1.75f + i * .1f, -10.6f), Sign(i) * .8f);
        Flush("Vestibule", 120f);
        var body = new StaticBody3D { Name = "VestibuleBody", CollisionLayer = Layers.World, CollisionMask = 0, Position = at };
        body.AddToGroup("noclimb");
        AddChild(body);
        foreach (int s in new[] { -1, 1 })
        {
            VaultKit.Box(body, new Vector3(1.4f, 9f, 1.15f), new Vector3(s * 2.7f, 3.8f, -10.33f));
            VaultKit.Box(body, new Vector3(.5f, 7f, 5f), new Vector3(s * (half + .2f), 3.2f, -12.6f));
        }
        VaultKit.Box(body, new Vector3(6.8f, 3.4f, 1.15f), new Vector3(0, high + 1.6f, -10.33f));
        VaultKit.Box(body, new Vector3(5.4f, .5f, 5f), new Vector3(0, high + .25f, -12.6f));
        VaultKit.Box(body, new Vector3(5.4f, 7f, .5f), new Vector3(0, 3f, deep - .1f));
        // The floor can be held: whoever has stepped off into the pit gets up here again.
        var floor = new StaticBody3D { Name = "VestibuleFloor", CollisionLayer = Layers.World, CollisionMask = 0, Position = at };
        AddChild(floor);
        VaultKit.Box(floor, new Vector3(4.64f, 1f, 5.3f), new Vector3(0, -.5f, -9.72f - 2.65f));

        var door = new SealDoor { Name = "SealDoor", Leaf = leaf, Position = at + Vector3.Forward * inset };
        AddChild(door);
        AddChild(_call = new CallPlate { Name = "CallPlate", Position = at + new Vector3(0, .012f, -11.3f) });
        AddChild(new Portal { Name = "WayDown", Scene = BeneathTheLand.Scene, Arrival = "Entrance", Size = new Vector3(3f, 3.6f, .8f), Position = at + new Vector3(0, 0, deep + .9f) });
        Put(new ArrivalPoint { Name = "SealLanding" }, new Transform3D(new Basis(Vector3.Up, Pi), Landing));
        VaultKit.Light(this, at + new Vector3(0, 3.4f, -8.2f), new Color("9a86ff"), 9f, 1.6f);
        VaultKit.Light(this, at + new Vector3(0, 3.2f, -12.4f), new Color("a99cf4"), 7f, 1.4f);
    }
}

/// <summary>The door of the last dungeon: an eye that is shut. It goes up for whoever comes down on the great seal.</summary>
public partial class SealDoor : AnimatableBody3D
{
    // [texts]
    private const string Words = "The door is cold. Behind it something breathes in whenever you do.";
    // [/texts]
    public Mesh Leaf;
    public bool Open { get; private set; }
    private const float High = 6.15f;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask, SyncToPhysics) = (Layers.World, 0, false);
        AddToGroup("noclimb");
        AddChild(new MeshInstance3D { Mesh = Leaf });
        AddChild(new MeshInstance3D { Name = "Seam", Mesh = new QuadMesh { Size = new Vector2(.05f, 5.6f), Material = VaultKit.Pigment(new Color("8a72e8"), 2.2f) }, Position = new Vector3(0, 2.9f, .028f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        VaultKit.Box(this, new Vector3(4f, 6f, .3f), new Vector3(0, 3f, -.16f));
        // Whoever has been inside finds it as he has left it.
        if (GameState.Done.Contains(BeneathTheLand.Prefix + "door") || GameState.Arrival == "SealLanding") (Open, Position) = (true, Position + Up(High));
        VaultKit.Trigger(this, new BoxShape3D { Size = new Vector3(5, 3, 3.2f) }, new Vector3(0, 1.5f, 2.3f)).BodyEntered += body => { if (body is PlayerController { Hearts: > 0 }) Lift(); };
    }

    private void Lift()
    {
        if (Open) return;
        Open = true;
        GameState.Finish(BeneathTheLand.Prefix + "door");
        DungeonDirector.Hud(this)?.Whisper(Words);
        var up = CreateTween();
        up.TweenInterval(1.6f);
        up.TweenCallback(Callable.From(() => { Sfx.Play("gate_open", GlobalPosition + Up(2f), 2f, .7f); DungeonDirector.Rumble(this, .12f, 30f); }));
        up.TweenProperty(this, "position:y", Position.Y + High, 3.4f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut).SetDelay(.1f);
    }
}

/// <summary>A plate behind the door. It brings the great seal back to whoever wants to go up again.</summary>
public partial class CallPlate : Node3D
{
    private ShaderMaterial _eye;
    private float _glow, _wait;

    public override void _Ready()
    {
        var paint = new Painter(941);
        paint.Block(Vector3.Zero, new Vector3(2.2f, .05f, 1.5f), Paint("8f8ca4"), rough: .004f);
        paint.Ring(Up(.056f), .62f, .08f, Bronze, 32);
        for (int i = 0; i < 5; i++) { float a = Lerp(.5f, Pi - .5f, i / 4f); paint.Tri(new Vector3(Cos(a) * .3f, .058f, Sin(a) * .22f), new Vector3(Cos(a) * .3f + .06f, .058f, Sin(a) * .22f), new Vector3(Cos(a) * .52f, .058f, Sin(a) * .46f), TheSink.Signs[i].SrgbToLinear()); }
        AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
        _eye = VaultKit.Pigment(TheSink.Signs[4], .3f);
        AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .34f, Height = .05f, Material = _eye }, Position = Up(.055f), Scale = new Vector3(1, 1, .3f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _wait -= dt;
        if (DungeonDirector.Hero(this) is not { } hero || GetParent().GetNodeOrNull<GreatSeal>("GreatSeal") is not { } seal) return;
        var at = hero.GlobalPosition - GlobalPosition;
        bool on = Abs(at.X) < 1.3f && Abs(at.Z) < .95f && at.Y is > -.3f and < 1f && hero.IsOnFloor() && hero.Current != PlayerController.State.Dead;
        _glow = MoveToward(_glow, on || seal.Moving ? 1f : 0f, dt * 2.4f);
        _eye.SetShaderParameter("glow", .3f + 2f * _glow);
        if (!on || _wait > 0f || !seal.Call()) return;
        _wait = 2f;
        Sfx.Play("stone_lock", GlobalPosition, -2f, .8f);
        DungeonDirector.Hud(this)?.Whisper("Far above you a stone lets go of its place, and comes down.");
    }
}
