using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Monastery;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Forge;

/// <summary>
/// A nozzle on a joint that blows hot or cold air at one of a few places. Everything made of ice asks here whether warm
/// or cold air reaches it. While the hood is still turning it reaches nothing.
/// </summary>
public partial class Blast : Node3D
{
    private static readonly List<Blast> All = new();
    public bool Cold;
    /// <summary>Whether air is coming through the pipe.</summary>
    public Func<bool> On = () => true;
    /// <summary>The places it can look at, from this node.</summary>
    public Vector3[] Aims = { Vector3.Down * 5f };
    public int Aim;
    /// <summary>How far to the side of its line one still feels it.</summary>
    public float Wide = 1.5f;
    public float Size = 1f;

    public bool Blowing { get; private set; }
    public bool Settled => _turn >= 1f;
    private Node3D _head;
    private CpuParticles3D _air;
    private SoundLoop _hiss;
    private float _turn = 1f, _far;
    private Quaternion _from, _to;
    private static Mesh _hood, _joint;
    private OmniLight3D _glow;

    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);

    /// <summary>1: hot air arrives here, -1: cold air, 0: none.</summary>
    public static int At(Vector3 p)
    {
        foreach (var blast in All)
        {
            if (!blast.Blowing || !blast.Settled) continue;
            Vector3 a = blast.GlobalPosition, b = blast.ToGlobal(blast.Aims[blast.Aim]);
            var way = b - a;
            float along = Clamp((p - a).Dot(way) / way.LengthSquared(), 0f, 1.12f);
            if ((a + way * along).DistanceTo(p) < blast.Wide) return blast.Cold ? -1 : 1;
        }
        return 0;
    }

    public override void _Ready()
    {
        if (_hood == null)
        {
            var paint = new Painter(811);
            // The mouth looks along -Z.
            paint.Shaft(Vector3.Back * .3f, Vector3.Forward * .1f, .2f, .24f, Mason.Iron, 12);
            paint.Shaft(Vector3.Forward * .1f, Vector3.Forward * .75f, .24f, .46f, Mason.Copper, 14);
            paint.Shaft(Vector3.Forward * .72f, Vector3.Forward * .84f, .5f, .5f, Bronze, 14);
            paint.Shaft(Vector3.Forward * .845f, Vector3.Forward * .85f, .42f, .42f, Paint("17151c"), 14);
            foreach (int s in new[] { -1, 1 }) paint.Block(new Vector3(s * .3f, -.12f, -.04f), new Vector3(.09f, .24f, .4f), Mason.Iron, rough: .004f);
            _hood = paint.Bake(House.Look);
            paint.Shaft(new Vector3(-.42f, 0, 0), new Vector3(.42f, 0, 0), .1f, .1f, Bronze, 10);
            paint.Shaft(new Vector3(0, .1f, 0), new Vector3(0, .9f, 0), .16f, .2f, Mason.Iron, 10);
            paint.Shaft(new Vector3(0, .84f, 0), new Vector3(0, .96f, 0), .32f, .32f, Bronze, 12);
            _joint = paint.Bake(House.Look);
        }
        Scale = Vector3.One * Size;
        AddChild(new MeshInstance3D { Mesh = _joint });
        AddChild(_head = new Node3D());
        _head.AddChild(new MeshInstance3D { Mesh = _hood });
        for (int i = 0; i < Aims.Length; i++) Aims[i] /= Size;
        _far = Aims.Max(a => a.Length()) * Size;
        var haze = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
            BillboardKeepScale = true, AlbedoTexture = Campfire.Puff,
        };
        var fade = new Gradient();
        var tint = Cold ? new Color(.86f, .94f, 1f) : new Color(1f, .58f, .24f);
        fade.SetColor(0, new Color(tint, 0f));
        fade.SetColor(1, new Color(tint, 0f));
        fade.AddPoint(.12f, new Color(tint, Cold ? .5f : .34f));
        fade.AddPoint(.75f, new Color(tint * (Cold ? 1f : .8f), Cold ? .3f : .13f));
        var grow = new Curve();
        grow.AddPoint(new Vector2(0, .3f));
        grow.AddPoint(new Vector2(1, 1f));
        const float speed = 11f;
        _head.AddChild(_air = new CpuParticles3D
        {
            Position = Vector3.Forward * .8f, Emitting = false, Amount = Cold ? 90 : 56, Lifetime = Max(.35f, _far / speed), LocalCoords = false, ColorRamp = fade, ScaleAmountCurve = grow,
            Mesh = new QuadMesh { Size = Vector2.One * (Cold ? .32f : 1.1f), Material = haze }, Direction = Vector3.Forward, Spread = Cold ? 6f : 4f, Gravity = Vector3.Zero, InitialVelocityMin = speed * .9f, InitialVelocityMax = speed * 1.1f,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = .28f, ScaleAmountMin = .6f, ScaleAmountMax = 1.3f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        if (!Cold) _glow = VaultKit.Light(_head, Vector3.Forward * 1.2f, VaultKit.Flame, 5f, 0f);
        _hiss = SoundLoop.On(this, "blast_air", 0f, Vector3.Zero, .25f);
        _hiss.Pitch = _hiss.PitchScale = Cold ? 1.25f : .85f;
        _head.Quaternion = _to = Look(Aim);
    }

    private Quaternion Look(int i) => new(Basis.LookingAt(Aims[i].Normalized(), Abs(Aims[i].Normalized().Y) > .97f ? Vector3.Right : Vector3.Up));

    /// <summary>Turns the hood to another place.</summary>
    public void Point(int aim)
    {
        if (aim == Aim) return;
        Aim = aim;
        (_turn, _from, _to) = (0f, _head.Quaternion, Look(aim));
        Sfx.Play("vane_turn", GlobalPosition, 0f, .9f);
    }

    public override void _PhysicsProcess(double delta)
    {
        bool on = On();
        if (on != Blowing)
        {
            Blowing = on;
            _air.Emitting = on;
            if (on) Sfx.Play("vent_wake", GlobalPosition, 0f, Cold ? 1.2f : .8f);
        }
        _hiss.Level = on ? 1f : 0f;
        if (_glow != null) _glow.LightEnergy = MoveToward(_glow.LightEnergy, on ? 1.8f : 0f, (float)delta * 6f);
        if (_turn >= 1f) return;
        _turn = MoveToward(_turn, 1f, (float)delta * 1.7f);
        _head.Quaternion = _from.Slerp(_to, _turn * _turn * (3f - 2f * _turn));
    }
}

/// <summary>
/// Something made of ice: a bridge, a crust over a wall, rungs, a lock. Warm air takes it away from the edges inwards. If
/// that is not for good it grows back as soon as the air stands still.
/// </summary>
public partial class IceSheet : Node3D
{
    public Mesh Shape;
    /// <summary>What one runs against or walks on, around this node.</summary>
    public (Shape3D Shape, Transform3D At)[] Bodies = System.Array.Empty<(Shape3D, Transform3D)>();
    /// <summary>Where it feels the air, around this node.</summary>
    public Vector3[] Feels = { Vector3.Zero };
    public float Thaw = 2.2f, Grow = 3f;
    /// <summary>Once melted it is gone for good.</summary>
    public bool Lasting;
    /// <summary>It is there of itself. Otherwise only as long as cold air blows on it.</summary>
    public bool Natural = true;
    /// <summary>Hands find a hold on it.</summary>
    public bool Holds;
    /// <summary>It has already melted for good on an earlier visit.</summary>
    public bool Gone;
    public event Action Melted;

    /// <summary>1 frozen through, 0 nothing is left.</summary>
    public float Amount { get; private set; }
    public bool Firm { get; private set; }
    private StaticBody3D _body;
    private MeshInstance3D _mesh;
    private ShaderMaterial _look;
    private CpuParticles3D _drops;
    private static Mesh _drop;
    private bool _dripping;

    public override void _Ready()
    {
        Amount = Gone || !Natural ? 0f : 1f;
        _look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/ice.gdshader") };
        AddChild(_mesh = new MeshInstance3D { Mesh = Shape, MaterialOverride = _look });
        AddChild(_body = new StaticBody3D { Name = "Body", CollisionLayer = 0, CollisionMask = 0 });
        if (!Holds) _body.AddToGroup("noclimb");
        foreach (var (shape, at) in Bodies) _body.AddChild(new CollisionShape3D { Shape = shape, Transform = at });
        _drop ??= new SphereMesh { Radius = .035f, Height = .1f, RadialSegments = 5, Rings = 3, Material = new StandardMaterial3D { AlbedoColor = new Color(.7f, .88f, .95f), EmissionEnabled = true, Emission = new Color(.4f, .6f, .7f), EmissionEnergyMultiplier = .4f } };
        AddChild(_drops = new CpuParticles3D
        {
            Emitting = false, Amount = 22, Lifetime = .7f, Mesh = _drop, EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = Shape.GetAabb().Size * .42f, Position = Shape.GetAabb().GetCenter(),
            Direction = Vector3.Down, Spread = 12f, Gravity = Vector3.Down * 12f, InitialVelocityMax = .4f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        Show(true);
    }

    private void Show(bool now = false)
    {
        _mesh.Visible = Amount > .02f;
        _look.SetShaderParameter("melt", 1f - Amount);
        bool firm = Amount > .5f;
        if (firm && !Firm && !now && Inside()) firm = false;
        if (firm == Firm && !now) return;
        Firm = firm;
        _body.CollisionLayer = Firm ? Layers.World : 0u;
    }

    /// <summary>It does not close around the hero.</summary>
    private bool Inside()
    {
        if (DungeonDirector.Hero(this) is not { } hero) return false;
        var box = new Aabb();
        for (int i = 0; i < Bodies.Length; i++)
        {
            var part = Bodies[i].At * Bodies[i].Shape.GetDebugMesh().GetAabb();
            box = i == 0 ? part : box.Merge(part);
        }
        return box.Grow(.3f).HasPoint(ToLocal(hero.GlobalPosition + Up(.7f)));
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Gone) return;
        float dt = (float)delta;
        int air = 0;
        foreach (var point in Feels) if (Blast.At(ToGlobal(point)) is var felt && felt != 0) air = felt;
        float want = air > 0 ? 0f : air < 0 ? 1f : Natural ? 1f : 0f;
        bool melting = Amount > .02f && want < Amount;
        if (melting != _dripping)
        {
            _dripping = melting;
            _drops.Emitting = melting;
            if (melting) Sfx.Play("ice_melt", GlobalPosition);
        }
        if (Amount == want && Firm == Amount > .5f) return;
        bool before = Firm;
        Amount = MoveToward(Amount, want, dt / (want < Amount ? Thaw : Grow));
        Show();
        if (Firm && !before) Sfx.Play("ice_grow", GlobalPosition);
        if (Amount > 0f) return;
        if (!Lasting) return;
        Gone = true;
        _drops.Emitting = false;
        Melted?.Invoke();
    }
}
