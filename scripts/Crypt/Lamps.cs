using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Lighthouse;
using HeroQuest.Player;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Crypt;

/// <summary>A lamp on a foot as high as a man. A little wheel turns up its wick, and a torch lights it as well.</summary>
public partial class WickLamp : StaticBody3D, IUsable, IFire, IBurns
{
    public bool Burning { get; private set; }
    public bool StartLit;
    public event Action Kindled;
    /// <summary>As long as this says so nobody gets at its wheel, nor at its wick.</summary>
    public Func<bool> Held;
    /// <summary>Seen on the island from far away, or only in a house.</summary>
    public float Seen = 0f;

    public Vector3 Hearth => GlobalPosition + Up(1.7f);
    public float Reach => 5f;
    public bool CanBurn => !Burning && Held?.Invoke() != true;
    public Vector3 Tinder => GlobalPosition + Up(1.6f);
    public float Touch => 1.1f;
    public string Prompt => Lang.T("Turn up the wick");
    public Vector3 Spot => GlobalPosition;
    public float Range => 1.5f;
    public bool CanUse(PlayerController hero) => CanBurn;
    private static Mesh _stand;
    private StandardMaterial3D _glass;
    private OmniLight3D _light;
    private float _time;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask) = (Layers.World, 0);
        AddToGroup("noclimb");
        AddToGroup(IUsable.Group);
        AddToGroup(IBurns.Group);
        if (_stand == null)
        {
            var paint = new Painter(711);
            for (int i = 0; i < 3; i++) paint.Shaft(Radial(i * Tau / 3f) * .36f + Up(.03f), Up(.42f), .05f, .05f, Dark, 6);
            paint.Shaft(Up(.3f), Up(1.42f), .06f, .05f, Bronze, 8);
            foreach (float y in new[] { .44f, .9f, 1.36f }) paint.Shaft(Up(y), Up(y + .06f), .1f, .1f, Gold, 10);
            paint.Shaft(Up(1.42f), Up(1.52f), .12f, .24f, Bronze, 12);
            paint.Shaft(Up(1.98f), Up(2.16f), .27f, .05f, Bronze, 12);
            for (int i = 0; i < 4; i++) paint.Shaft(Radial(i * Tau / 4f) * .22f + Up(1.5f), Radial(i * Tau / 4f) * .22f + Up(2f), .018f, .018f, Dark, 4);
            // The wheel for the wick.
            paint.Shaft(new Vector3(.1f, 1.46f, 0), new Vector3(.36f, 1.46f, 0), .02f, .02f, Bronze, 5);
            paint.Shaft(new Vector3(.34f, 1.46f, 0), new Vector3(.38f, 1.46f, 0), .09f, .09f, Gold, 10);
            _stand = paint.Bake(House.Look);
        }
        AddChild(new MeshInstance3D { Mesh = _stand, VisibilityRangeEnd = Seen });
        _glass = new StandardMaterial3D { AlbedoColor = new Color("6a5a48"), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, EmissionEnabled = true, Emission = VaultKit.Flame, EmissionEnergyMultiplier = 0f };
        AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .19f, BottomRadius = .19f, Height = .46f, RadialSegments = 12, Material = _glass }, Position = Up(1.75f), VisibilityRangeEnd = Seen, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        VaultKit.Cylinder(this, .22f, 2.1f);
        Fires.Add(this);
        if (StartLit) Burn();
    }

    public override void _ExitTree() => Fires.Remove(this);
    public void Use(PlayerController hero) => Ignite();

    public void Ignite()
    {
        if (Burning) return;
        Sfx.Play("torch_light", Hearth, -3f, 1.2f);
        Burn();
        Kindled?.Invoke();
    }

    private void Burn()
    {
        Burning = true;
        _glass.AlbedoColor = new Color(1f, .82f, .5f, .8f);
        _light = VaultKit.Light(this, Up(2.4f), VaultKit.Flame.Lerp(new Color("ffd9a0"), .4f), 8.5f, 1.7f);
    }

    public override void _Process(double delta)
    {
        if (!Burning) return;
        _time += (float)delta;
        float k = 1f + .07f * Sin(_time * 9f) + .05f * Sin(_time * 23f);
        _light.LightEnergy = 1.7f * k;
        _glass.EmissionEnergyMultiplier = 1.8f * k;
    }
}

/// <summary>
/// A lamp that throws one ray, with a hood that falls over its glass. A feather on a wire opens and shuts the hood.
/// </summary>
public partial class HoodLamp : Node3D
{
    public Vector3 Way = Vector3.Forward;
    public bool Hooded;
    /// <summary>Its wick is up.</summary>
    public bool Fed = true;
    /// <summary>What it stands on, in metres. 0: it hangs.</summary>
    public float Foot = 1.6f;
    public PilotLamp Lamp { get; private set; }
    public bool Shining => Fed && !Hooded;
    private Node3D _hood;
    private float _place;

    public override void _Ready()
    {
        AddChild(Lamp = new PilotLamp { Name = "Glass", Way = Way, Lit = Shining });
        var paint = new Painter(712);
        if (Foot > 0f)
        {
            paint.Shaft(-Up(Foot), -Up(Foot - .14f), .42f, .34f, Dark, 12);
            paint.Shaft(-Up(Foot - .1f), -Up(.3f), .1f, .08f, Bronze, 9);
            foreach (float y in new[] { .24f, Foot - .3f }) paint.Shaft(-Up(y + .1f), -Up(y), .15f, .15f, Gold, 10);
            var body = new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0, Position = -Up(Foot) };
            body.AddToGroup("noclimb");
            VaultKit.Cylinder(body, .36f, Foot - .5f);
            AddChild(body);
        }
        AddChild(new MeshInstance3D { Mesh = paint.Points().Length > 0 ? paint.Bake(House.Look) : null });
        // The hood is half a drum on a hinge above the glass.
        var turn = new Node3D { Basis = Light.Toward(Way) };
        AddChild(turn);
        turn.AddChild(_hood = new Node3D { Position = new Vector3(0, .5f, .1f) });
        for (int i = 0; i < 7; i++)
        {
            float a = Pi * i / 7f, b = Pi * (i + 1) / 7f;
            Vector3 P(float t, float z) => new(Cos(t) * .5f, -.5f + Sin(t) * .5f - .06f, z);
            Vector3 Q(float t, float z) => new(Cos(t) * .5f, -.5f - Sin(t) * .5f - .06f, z);
            foreach (var one in new Func<float, float, Vector3>[] { P, Q })
            {
                paint.Face(one(a, .24f), one(b, .24f), new Vector3(0, -.56f, .24f), new Vector3(0, -.5f, -1f), Paint("8e3b2e") * (i % 2 == 0 ? 1f : .85f));
                paint.Face(one(a, .24f), one(b, .24f), new Vector3(0, -.56f, .24f), new Vector3(0, -.5f, 2f), Dark);
                paint.Shaft(one(a, .24f), one(b, .24f), .03f, .03f, Gold, 5);
            }
        }
        paint.Shaft(new Vector3(-.3f, 0, 0), new Vector3(.3f, 0, 0), .05f, .05f, Bronze, 7);
        paint.Beam(Vector3.Zero, new Vector3(0, -.3f, .24f), .08f, .05f, Bronze);
        _hood.AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
        _place = Hooded ? 1f : 0f;
        Pose();
    }

    public void Toggle() => Hood(!Hooded);
    public void Hood(bool on)
    {
        if (on == Hooded) return;
        Hooded = on;
        Sfx.Play("lamp_hood", GlobalPosition, 0f, on ? .9f : 1.1f);
    }

    private void Pose() => _hood.Rotation = new Vector3(-1.9f * (1f - _place), 0, 0);

    public override void _PhysicsProcess(double delta)
    {
        float want = Hooded ? 1f : 0f;
        Lamp.Lit = Fed && _place < .5f;
        if (_place == want) return;
        _place = MoveToward(_place, want, (float)delta * 3.4f);
        Pose();
    }
}

/// <summary>A lamp on a long chain. Clockwork swings it slowly, towards something and away again.</summary>
public partial class SwingLamp : Node3D
{
    public float Long = 6.5f, Reach = .62f, Seconds = 8.4f;
    /// <summary>Along local Z.</summary>
    public Vector3 Flame => _lamp.GlobalPosition;
    private Node3D _arm, _lamp;
    private float _time;

    public override void _Ready()
    {
        AddChild(_arm = new Node3D());
        var paint = new Painter(713);
        paint.Shaft(Vector3.Zero, -Up(Long - .5f), .03f, .03f, Dark, 5);
        paint.Shaft(-Up(.1f), Up(.2f), .3f, .4f, Bronze, 12);
        _arm.AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
        _arm.AddChild(_lamp = new Node3D { Position = -Up(Long) });
        VaultKit.Make("Lantern", _lamp, Up(.5f)).Scale = Vector3.One * 1.2f;
        VaultKit.Light(_lamp, -Up(.2f), VaultKit.Flame.Lerp(new Color("ffd9a0"), .4f), 9f, 2.2f).ShadowEnabled = true;
        _arm.Rotation = new Vector3(-Reach, 0, 0);
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        _arm.Rotation = new Vector3(-Reach * Cos(_time * Tau / Seconds), 0, .02f * Sin(_time * 3f));
    }
}

/// <summary>A round shade on an arm. A crank swings it into a ray and out of it. The node stands at the foot of its post.</summary>
public partial class ShadeArm : AnimatableBody3D
{
    /// <summary>Turns of the arm: out of the light, and in it.</summary>
    public float Out, In = Pi / 2f, Long = 3f, High = 4f;
    public bool Shut;
    private float _place;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask, SyncToPhysics) = (Layers.World, 0, false);
        AddToGroup("noclimb");
        var paint = new Painter(714);
        paint.Shaft(Vector3.Zero, Up(High + .3f), .1f, .08f, Bronze, 9);
        paint.Shaft(Up(High + .3f), Up(High + .5f), .16f, .05f, Gold, 9);
        paint.Beam(new Vector3(0, High, 0), new Vector3(Long - .8f, High, 0), .1f, .12f, Bronze);
        paint.Shaft(new Vector3(0, High + .3f, 0), new Vector3(Long - .8f, High + .06f, 0), .025f, .025f, Dark, 4);
        paint.Shaft(new Vector3(Long, High - .06f, 0), new Vector3(Long, High + .06f, 0), .95f, .95f, Paint("8e3b2e"), 20);
        for (int i = 0; i < 20; i++) { float a = i * Tau / 20f, b = (i + 1) * Tau / 20f; paint.Shaft(new Vector3(Long, High, 0) + Radial(a) * .95f, new Vector3(Long, High, 0) + Radial(b) * .95f, .05f, .05f, Gold, 5); }
        AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
        AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = .95f, Height = .14f }, Position = new Vector3(Long, High, 0) });
        AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = .12f, Height = High }, Position = Up(High / 2f) });
        _place = Shut ? 1f : 0f;
        Rotation = new Vector3(0, Lerp(Out, In, _place), 0);
    }

    public override void _PhysicsProcess(double delta)
    {
        float want = Shut ? 1f : 0f;
        if (_place == want) return;
        _place = MoveToward(_place, want, (float)delta * .9f);
        Rotation = new Vector3(0, LerpAngle(Out, In, _place * _place * (3f - 2f * _place)), 0);
    }
}

/// <summary>Masonry that somebody has scored along its joints. Two blows of the greatsword bring it down, or one from above.</summary>
public partial class Scored : StaticBody3D, IHittable, INamed
{
    public Vector2 Size = new(3f, 4f);
    public float Thick = .5f, Left = 4f;
    public string Label => "Scored Wall";
    public event Action Broken;
    private Node3D _face;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask) = (Layers.World | Layers.Hittable, 0);
        AddToGroup("noclimb");
        AddToGroup("hittable");
        VaultKit.Box(this, new Vector3(Size.X, Size.Y, Thick), Up(Size.Y / 2f));
        AddChild(_face = new Node3D());
        var paint = new Painter(715 + (int)(Size.X * 7f));
        Color stone = Paint("c9bd9c"), chalk = Paint("f0e6c8"), dark = Paint("3a3430");
        int rows = Max(2, RoundToInt(Size.Y / .55f));
        for (int j = 0; j < rows; j++)
        {
            float h = Size.Y / rows;
            int n = Max(2, RoundToInt(Size.X / .8f));
            for (int i = 0; i <= n; i++)
            {
                float a = Max(-Size.X / 2f, (i - .5f * (j % 2)) * Size.X / n - Size.X / 2f), b = Min(Size.X / 2f, (i + 1 - .5f * (j % 2)) * Size.X / n - Size.X / 2f);
                if (b - a > .05f) paint.Block(new Vector3((a + b) / 2f, j * h + .01f, paint.Range(-.03f, .03f)), new Vector3(b - a - .035f, h - .035f, Thick - .06f), stone * paint.Range(.72f, .98f), rough: .02f);
            }
        }
        paint.Block(Vector3.Zero, new Vector3(Size.X - .02f, Size.Y, Thick - .16f), dark, rough: 0f);
        // The mark of the mason: a sword, scratched in chalk, and a crack along it. On both sides.
        foreach (int s in new[] { -1, 1 })
        {
            float z = s * (Thick / 2f + .015f), m = Size.Y * .52f, k = Min(1f, Size.Y / 3f);
            void Bar(float x0, float y0, float x1, float y1, float w, Color col) { var u = new Vector2(y0 - y1, x1 - x0).Normalized() * w / 2f; paint.Quad(new Vector3(x0 - u.X, y0 - u.Y, z), new Vector3(x0 + u.X, y0 + u.Y, z), new Vector3(x1 + u.X, y1 + u.Y, z), new Vector3(x1 - u.X, y1 - u.Y, z), col); }
            Bar(0, m - .7f * k, 0, m + .75f * k, .07f * k, chalk);
            Bar(-.26f * k, m + .36f * k, .26f * k, m + .36f * k, .07f * k, chalk);
            var p = new Vector2(-.12f * k, Size.Y * .06f);
            for (int i = 0; i < 9; i++) { var q = new Vector2(paint.Range(-.34f, .34f) * k, Size.Y * (.06f + .1f * (i + 1))); Bar(p.X, p.Y, q.X, q.Y, .04f, dark); p = q; }
        }
        _face.AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
    }

    public bool TakeHit(in HitInfo hit)
    {
        var at = ToGlobal(Up(Size.Y / 2f));
        if (hit.Weapon != WeaponId.Greatsword)
        {
            Sfx.Play("arrow_stone", at);
            DungeonDirector.Hud(this)?.Whisper("Mortar trickles from the cracks. This wall wants a heavier blow.");
            return false;
        }
        Left -= hit.Damage;
        Fx.Dust(GetParent(), at, 1.4f);
        VaultKit.Shatter(GetParent(), at, new Color("b0a68c"), 26, 5f);
        DungeonDirector.Rumble(this, .2f, 20f);
        if (Left > 0f)
        {
            Sfx.Play("wall_break", at, -5f, 1.25f);
            var shake = CreateTween();
            for (int i = 0; i < 4; i++) shake.TweenProperty(_face, "position:x", (i % 2 == 0 ? .05f : -.05f) * (1f - i * .2f), .04f);
            shake.TweenProperty(_face, "position:x", 0f, .04f);
            return true;
        }
        CollisionLayer = 0;
        Sfx.Play("wall_break", at);
        for (int i = 0; i < 4; i++) VaultKit.Shatter(GetParent(), ToGlobal(new Vector3(0, Size.Y * (.15f + .22f * i), 0)), new Color(i % 2 == 0 ? "c9bd9c" : "8f866e"), 18, 6f);
        Broken?.Invoke();
        QueueFree();
        return true;
    }
}
