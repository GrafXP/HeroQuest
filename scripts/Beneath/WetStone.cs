using System;
using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Beneath;

/// <summary>
/// The one step that this place remembers. Whoever leaves a wet stone leaves his weight behind on it, until he sets foot
/// on another one, washes his soles, or falls.
/// </summary>
public static class Soles
{
    public static WetStone Kept { get; private set; }
    /// <summary>It lies on another stone now, or on none.</summary>
    public static event Action Changed;

    internal static void Keep(WetStone stone)
    {
        if (Kept == stone) return;
        var before = Kept;
        Kept = stone;
        if (GodotObject.IsInstanceValid(before)) before.Dry();
        Changed?.Invoke();
    }

    public static void Forget() => Keep(null);
    internal static void Left(WetStone stone) { if (Kept == stone) Kept = null; }
    internal static void Clear() => (Kept, Changed) = (null, null);
}

/// <summary>
/// A wet stone with two footprints in it. It goes down under the hero, and stays down when he has gone, because
/// something stands on it that has exactly his weight. Bare it is only the carving on somebody else's floor.
/// </summary>
public partial class WetStone : Node3D
{
    private const float High = .16f, Low = .035f;
    /// <summary>What a remembered step weighs: as much as the hero himself.</summary>
    public const int Heavy = PlayerController.OwnWeight;

    public float Size = 2f;
    /// <summary>No stone of its own: it lies on something that moves.</summary>
    public bool Bare;
    /// <summary>The colour of what it moves.</summary>
    public Color Tint = new("9a86ff");
    /// <summary>One of the five signs, or -1.</summary>
    public int Emblem = -1;
    /// <summary>As long as this says no, no step stays on it.</summary>
    public Func<bool> When;

    /// <summary>The hero stands on it.</summary>
    public bool Stands { get; private set; }
    /// <summary>Nobody stands there, and yet it is pressed down.</summary>
    public bool Kept => Soles.Kept == this && !Stands;
    public bool Pressed => Stands || Soles.Kept == this;
    public int Bears => Pressed ? Heavy : 0;
    /// <summary>It has gone down, or let go.</summary>
    public event Action<bool> Moved;

    private AnimatableBody3D _slab;
    private Node3D _drops;
    private MeshInstance3D _shade;
    private ShaderMaterial _soles, _look, _bead;
    private OmniLight3D _gleam;
    private bool _down;
    private float _place = High, _there, _off, _time, _glow;
    private static Mesh _figure, _print;

    public override void _Ready()
    {
        float half = Size / 2f;
        var paint = new Painter(901);
        Color wet = Paint("232335"), rim = Paint("5a5668");
        Node3D floor = this;
        if (!Bare)
        {
            float edge = half + .13f;
            foreach (int s in new[] { -1, 1 })
            {
                paint.Block(new Vector3(0, -.05f, s * edge), new Vector3(Size + .52f, High + .05f, .24f), rim, rough: .006f);
                paint.Block(new Vector3(s * edge, -.05f, 0), new Vector3(.24f, High + .05f, Size + .02f), rim, rough: .006f);
            }
            AddChild(new MeshInstance3D { Name = "Frame", Mesh = paint.Bake(House.Look) });
            var frame = new StaticBody3D { Name = "FrameBody", CollisionLayer = Layers.World, CollisionMask = 0 };
            foreach (int s in new[] { -1, 1 })
            {
                VaultKit.Box(frame, new Vector3(Size + .5f, High, .24f), new Vector3(0, High / 2f, s * edge));
                VaultKit.Box(frame, new Vector3(.24f, High, Size), new Vector3(s * edge, High / 2f, 0));
            }
            AddChild(frame);
            AddChild(_slab = new AnimatableBody3D { Name = "Slab", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = true, Position = Up(High) });
            _slab.AddToGroup("noclimb");
            VaultKit.Box(_slab, new Vector3(Size, .2f, Size), Vector3.Down * .1f);
            floor = _slab;
        }
        // Dark stone that never dries, a hollow for two feet, and around them a line of the colour that it sends out.
        if (!Bare) paint.Block(Vector3.Down * .2f, new Vector3(Size - .03f, .2f, Size - .03f), wet, rough: .004f);
        paint.Ring(Up(.006f), half * .82f, .05f, Tint.SrgbToLinear() * .8f, 40);
        paint.Ring(Up(.006f), half * .73f, .02f, Tint.SrgbToLinear() * .5f, 40);
        if (Emblem >= 0) for (int i = 0; i < 4; i++) World.Island.TheSink.Badge(paint, Emblem, Radial(i * Tau / 4f + Tau / 8f) * half * 1.08f + Up(.008f), .15f, Tint.SrgbToLinear());
        floor.AddChild(new MeshInstance3D { Name = "Stone", Mesh = paint.Bake(House.Look) });
        _print ??= Print();
        _soles = VaultKit.Pigment(new Color("0c0b16"), 0f, 1f);
        floor.AddChild(new MeshInstance3D { Name = "Soles", Mesh = _print, MaterialOverride = _soles, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = Up(.012f), Scale = new Vector3(1.45f, 1f, 1.45f) });
        _figure ??= Figure();
        _look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/shade.gdshader") };
        floor.AddChild(_shade = new MeshInstance3D { Name = "Shade", Mesh = _figure, MaterialOverride = _look, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // Three drops around the rim while something stands there.
        _bead = VaultKit.Pigment(Tint, 1.8f, 1f);
        floor.AddChild(_drops = new Node3D { Name = "Drops", Visible = false });
        for (int i = 0; i < 3; i++)
            _drops.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .07f, Height = .17f, RadialSegments = 10, Rings = 6 }, MaterialOverride = _bead, Position = Radial(i * Tau / 3f) * half * .82f + Up(.3f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _gleam = VaultKit.Light(floor, Up(1f), Tint, 4.5f, 0f);
    }

    /// <summary>Two soles, as they are carved: heel and ball, a little apart.</summary>
    private static Mesh Print()
    {
        var paint = new Painter(902);
        foreach (int s in new[] { -1, 1 })
        {
            void Oval(float x, float z, float rx, float rz)
            {
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Tau / 16f, b = (i + 1) * Tau / 16f;
                    paint.Tri(new Vector3(x, 0, z), new Vector3(x + Cos(b) * rx, 0, z + Sin(b) * rz), new Vector3(x + Cos(a) * rx, 0, z + Sin(a) * rz), Colors.White);
                    paint.Tri(new Vector3(x, 0, z), new Vector3(x + Cos(a) * rx, 0, z + Sin(a) * rz), new Vector3(x + Cos(b) * rx, 0, z + Sin(b) * rz), Colors.White);
                }
            }
            Oval(s * .19f, -.12f, .115f, .19f);
            Oval(s * .175f, .16f, .085f, .1f);
            paint.Quad(new Vector3(s * .19f - .07f, 0, -.02f), new Vector3(s * .19f + .06f, 0, -.02f), new Vector3(s * .175f + .055f, 0, .14f), new Vector3(s * .175f - .055f, 0, .14f), Colors.White);
        }
        return paint.Bake(House.Look);
    }

    /// <summary>The hero as something remembers him that only knows his weight: boots, a tunic, shoulders, a head, and no face.</summary>
    internal static Mesh Figure()
    {
        var paint = new Painter(903);
        var c = Colors.White;
        foreach (int s in new[] { -1, 1 })
        {
            paint.Shaft(new Vector3(s * .15f, 0, -.04f), new Vector3(s * .15f, .34f, 0), .1f, .11f, c, 9);
            paint.Boulder(new Vector3(s * .16f, .07f, -.1f), .13f, c, .6f, 0f, 3, 9, true);
            paint.Shaft(new Vector3(s * .15f, .3f, 0), new Vector3(s * .12f, .82f, 0), .1f, .12f, c, 9);
            paint.Shaft(new Vector3(s * .3f, 1.32f, 0), new Vector3(s * .4f, 1.0f, .02f), .085f, .07f, c, 8);
            paint.Shaft(new Vector3(s * .4f, 1.02f, .02f), new Vector3(s * .38f, .74f, -.08f), .07f, .055f, c, 8);
            paint.Boulder(new Vector3(s * .375f, .7f, -.1f), .075f, c, 1f, 0f, 3, 8, true);
        }
        paint.Shaft(new Vector3(0, .7f, 0), new Vector3(0, 1.02f, 0), .29f, .2f, c, 12);
        paint.Shaft(new Vector3(0, 1f, 0), new Vector3(0, 1.36f, 0), .2f, .25f, c, 12);
        paint.Shaft(new Vector3(0, 1.36f, 0), new Vector3(0, 1.46f, 0), .25f, .09f, c, 12);
        paint.Boulder(new Vector3(0, 1.6f, -.01f), .165f, c, 1.1f, 0f, 5, 12, true);
        return Soft(paint.Bake(House.Look));
    }

    /// <summary>The same shape without edges: corners that lie together share their normal.</summary>
    internal static ArrayMesh Soft(ArrayMesh mesh)
    {
        var data = mesh.SurfaceGetArrays(0);
        var points = data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normals = data[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var sums = new Dictionary<Vector3I, Vector3>();
        static Vector3I Key(Vector3 p) => (Vector3I)(p * 500f).Round();
        for (int i = 0; i < points.Length; i++) sums[Key(points[i])] = sums.GetValueOrDefault(Key(points[i])) + normals[i];
        for (int i = 0; i < points.Length; i++) normals[i] = sums[Key(points[i])].Normalized();
        data[(int)Mesh.ArrayType.Normal] = normals;
        var soft = new ArrayMesh();
        soft.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data);
        return soft;
    }

    /// <summary>Another stone has taken over, or the print is gone.</summary>
    internal void Dry()
    {
        if (!IsInsideTree()) return;
        Sfx.Play("wet_dry", GlobalPosition, -2f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        if (DungeonDirector.Hero(this) is not { } hero || hero.GlobalPosition.DistanceSquaredTo(GlobalPosition) > 6400f && Soles.Kept != this && !_down) return;
        var at = GlobalTransform.AffineInverse() * hero.GlobalPosition;
        float half = Size / 2f + .1f;
        bool on = Abs(at.X) < half && Abs(at.Z) < half && at.Y is > -.25f and < .75f && hero.IsOnFloor() && hero.Current != PlayerController.State.Dead && When?.Invoke() != false;
        if (on)
        {
            _off = 0f;
            if (!Stands)
            {
                Stands = true;
                Sfx.Play("wet_step", GlobalPosition, -3f, 1f);
                // Only one step is remembered. Whoever stands here has already lost the other one.
                Soles.Keep(this);
            }
            _shade.GlobalRotation = new Vector3(0, Atan2(-hero.Facing.X, -hero.Facing.Z), 0);
        }
        else if (Stands && (_off += dt) > .1f)
        {
            Stands = false;
            if (Soles.Kept == this) Sfx.Play("wet_settle", GlobalPosition, 0f);
        }
        bool pressed = Pressed;
        // The second pair of heels settles in a moment after the first has gone.
        _there = MoveToward(_there, Kept ? 1f : 0f, dt * (Kept ? 1.7f : 4f));
        if (_shade.Visible = _there > .01f) _look.SetShaderParameter("there", _there);
        if (_drops.Visible = _there > .3f)
        {
            _drops.Rotation = new Vector3(0, _time * .8f, 0);
            for (int i = 0; i < 3; i++) _drops.GetChild<Node3D>(i).Position = Radial(i * Tau / 3f) * Size * .41f + Up(.26f + .07f * Sin(_time * 2.2f + i * 2f));
        }
        _glow = MoveToward(_glow, pressed ? 1f : 0f, dt * 3f);
        _soles.SetShaderParameter("glow", .16f + 1.5f * _glow * (Kept ? .8f + .2f * Sin(_time * 3f) : .6f));
        _soles.SetShaderParameter("pigment", Tint.Darkened(.35f).Lerp(Tint, _glow));
        _gleam.LightEnergy = 1.3f * _glow;
        if (_slab != null)
        {
            _place = MoveToward(_place, pressed ? Low : High, dt * .5f);
            _slab.Position = Up(_place);
        }
        if (pressed == _down) return;
        _down = pressed;
        if (!Bare) Sfx.Play(pressed ? "stone_lock" : "stone_return", GlobalPosition, -5f);
        Moved?.Invoke(pressed);
    }

    public override void _ExitTree() => Soles.Left(this);
}

/// <summary>A basin with clear water. Whoever rinses his soles leaves no weight behind anywhere.</summary>
public partial class Rinse : StaticBody3D, IUsable
{
    public string Prompt => "Rinse your soles";
    public Vector3 Spot => GlobalPosition;
    public float Range => 1.8f;
    public bool Minor => Soles.Kept == null;
    public bool CanUse(PlayerController hero) => _wait <= 0f;
    private float _wait;
    private static Mesh _bowl;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask) = (Layers.World, 0);
        AddToGroup(IUsable.Group);
        AddToGroup("noclimb");
        if (_bowl == null)
        {
            var paint = new Painter(904);
            Color stone = Paint("6d6f86"), dark = Paint("3a3b4e");
            paint.Shaft(Vector3.Zero, Up(.14f), .5f, .44f, dark, 12);
            paint.Shaft(Up(.14f), Up(.36f), .28f, .34f, stone, 12);
            paint.Shaft(Up(.36f), Up(.56f), .5f, .72f, stone * 1.1f, 16);
            paint.Shaft(Up(.56f), Up(.62f), .74f, .74f, dark, 16);
            paint.Ring(Up(.625f), .74f, .08f, stone * 1.2f, 32);
            _bowl = paint.Bake(House.Look);
        }
        AddChild(new MeshInstance3D { Mesh = _bowl });
        AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = .65f, BottomRadius = .65f, Height = .02f, RadialSegments = 24, Material = new StandardMaterial3D { AlbedoColor = new Color("5fb5c4"), Roughness = .08f, Metallic = .2f, EmissionEnabled = true, Emission = new Color("2b7f92"), EmissionEnergyMultiplier = .5f } },
            Position = Up(.63f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        VaultKit.Light(this, Up(1.1f), new Color("8fe0ee"), 3.6f, .7f);
        VaultKit.Cylinder(this, .68f, .64f);
    }

    public void Use(PlayerController hero)
    {
        _wait = 1f;
        Sfx.Play("splash_small", GlobalPosition + Up(.6f), -2f);
        VaultKit.Shatter(GetParent(), GlobalPosition + Up(.7f), new Color("a5e4ee"), 12, 2.4f);
        Soles.Forget();
    }

    public override void _PhysicsProcess(double delta) => _wait -= (float)delta;
}

/// <summary>Wet prints that the hero draws behind him for a few steps, so that everybody sees from where they come.</summary>
public partial class WetTrail : Node3D
{
    private const int Count = 14;
    private const float Stride = .62f, Stays = 9f;
    private readonly MeshInstance3D[] _marks = new MeshInstance3D[Count];
    private readonly float[] _age = new float[Count];
    private int _next, _left;
    private Vector3 _last;
    private WetStone _from;

    public override void _Ready()
    {
        var look = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.05f, .05f, .12f, .7f), CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        var sole = new SphereMesh { Radius = .5f, Height = 1f, RadialSegments = 12, Rings = 5, Material = look };
        for (int i = 0; i < Count; i++)
        {
            _age[i] = Stays;
            AddChild(_marks[i] = new MeshInstance3D { Mesh = sole, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off });
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        for (int i = 0; i < Count; i++)
        {
            if (_age[i] >= Stays) continue;
            _age[i] += (float)delta;
            _marks[i].Transparency = Clamp(_age[i] / Stays, 0f, 1f);
            if (_age[i] >= Stays) _marks[i].Visible = false;
        }
        if (DungeonDirector.Hero(this) is not { } hero) return;
        if (Soles.Kept is { Stands: true } stone) (_from, _left, _last) = (stone, Count - 2, hero.GlobalPosition);
        if (_from == null || _left <= 0 || !hero.IsOnFloor() || hero.GlobalPosition.DistanceTo(_last) < Stride || _from.Stands) return;
        var way = hero.GlobalPosition - _last;
        _last = hero.GlobalPosition;
        _left--;
        var up = hero.GetFloorNormal();
        var ahead = (way - up * way.Dot(up)).Normalized();
        var side = ahead.Cross(up);
        var mark = _marks[_next];
        mark.GlobalTransform = new Transform3D(new Basis(side * .2f, up * .012f, -ahead * .36f), hero.GlobalPosition + side * (_left % 2 == 0 ? .16f : -.16f) + up * .012f);
        mark.Visible = true;
        _age[_next] = 0f;
        _next = (_next + 1) % Count;
    }
}
