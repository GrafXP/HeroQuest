using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Lighthouse;

/// <summary>
/// The second warden, a lamplighter whose own head has become the lamp. It walks from post to post around the hero, and
/// a stripe on the floor shows where it goes next. Two glints come before two darts, then a band of light sweeps low
/// over the floor. Whoever shoots the feather of the next post in time opens the light there: in it the hood goes clear
/// for five seconds, and an arrow takes one of its three shutters. After the first it skips posts and turns back, after
/// the second every feather opens the post beside it. Timings come from art/blender/build_lighthouse_creatures.py.
/// </summary>
public partial class Lamplighter : Boss
{
    public enum Mode { Asleep, Rise, Rest, Glint, Dart, Band, Sweep, Walk, Clear, Flinch, Release, Tend }

    /// <summary>Seconds it stays at a post, and seconds its hood stays clear.</summary>
    [Export] public float Pause = 4f;
    [Export] public float Opening = 5f;
    /// <summary>The fight is long over: it stands at its post and looks after the light.</summary>
    public bool Relieved;

    private const float RiseLength = 60f / 30f, GlintLength = 24f / 30f, DartLength = 34f / 30f, BandLength = 1.15f, SweepLength = 1.75f, FlinchLength = 26f / 30f, WalkAnimSpeed = 2.1f;
    private static readonly float[] DartAt = { 5f / 30f, 19f / 30f };
    private const float BandHigh = .4f, Arc = 2.7f, Reach = 25f;

    public Mode Current { get; private set; } = Mode.Asleep;
    public string Doing => Current.ToString();
    /// <summary>The post it stands at or has left, and the one it goes to next.</summary>
    public int Post { get; private set; }
    public int Next { get; private set; } = -1;
    public bool Exposed => Current == Mode.Clear;
    private int Broken => MaxHealth - Health;

    public override string Title => "The Lamplighter";
    public override string Epithet => "Second of the Wardens";
    public override string Theme => "lamplighter";
    public override (string, string) Farewell => ("The Hood Is Off", "Somebody has to keep the light. The way to the great lamp is free.");
    public override bool Asleep => Current == Mode.Asleep || Relieved;
    public override bool Waking => Current == Mode.Rise;
    public override int Stage => Broken;
    public override Vector3 LockPoint => IsInsideTree() ? Bone("Head") + Up(.25f) : GlobalPosition + Up(3f);
    public override Vector3 HealthBarPoint => GlobalPosition + Up(4.3f);
    public override float DeathTime => 5.6f;
    public override bool CanLock => base.CanLock && !Relieved;
    protected override string[] LoopingClips => Loops;
    private static readonly string[] Loops = { "Idle", "Walk", "Sleep", "Sweep", "Clear", "Tend" };

    private sealed class Spark { public MeshInstance3D Node; public Vector3 At, Way; public float Left; }
    private readonly List<Spark> _darts = new();
    private readonly MeshInstance3D[] _shutters = new MeshInstance3D[3];
    private GeometryInstance3D _hood;
    private MeshInstance3D _band, _warn;
    private OmniLight3D _light;
    private float _wait = 1f, _angle, _to, _aim, _side = 1f, _clear, _missed;
    private int _fired, _walks, _way = 1;
    private bool _struck, _sounded;
    private Footfall _gait;

    private Lighthouse House => Lighthouse.Any(this) as Lighthouse;
    private Vector3 Center => Floor;

    public override void _Ready()
    {
        base._Ready();
        for (int i = 0; i < 3; i++) _shutters[i] = Visual.FindChild($"LampShutter{i}", true, false) as MeshInstance3D;
        _hood = Visual.FindChild("LampHood", true, false) as GeometryInstance3D;
        var beam = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/lightbeam.gdshader") };
        beam.SetShaderParameter("tint", new Color(1f, .82f, .5f));
        beam.SetShaderParameter("power", 1.7f);
        AddChild(_band = new MeshInstance3D { Name = "Band", TopLevel = true, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, Mesh = new CylinderMesh { TopRadius = 1f, BottomRadius = 1f, Height = 1f, RadialSegments = 14, Rings = 1, CapTop = false, CapBottom = false, Material = beam } });
        // Where the band is going to pass, drawn on the floor before it does.
        AddChild(_warn = new MeshInstance3D { Name = "Warn", TopLevel = true, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, Mesh = Fan(), MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, CullMode = BaseMaterial3D.CullModeEnum.Disabled, VertexColorUseAsAlbedo = true } });
        _light = VaultKit.Light(this, Up(3.2f), new Color("ffe0a0"), 7f, 1.2f);
        Play("Sleep", 0f);
        if (Relieved) Callable.From(Pose).CallDeferred();
        else Callable.From(() => House?.Quiet()).CallDeferred();
    }

    /// <summary>A flat fan around +X with rays in it. Its two edges are the brightest.</summary>
    private static ArrayMesh Fan()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        const int n = 26;
        for (int i = 0; i < n; i++)
        {
            float a = Lerp(-Arc / 2f, Arc / 2f, i / (float)n), b = Lerp(-Arc / 2f, Arc / 2f, (i + 1f) / n);
            float ray = i is 0 or n - 1 ? .85f : i % 3 == 1 ? .42f : .13f;
            foreach (var (p, k) in new[] { (Radial((a + b) / 2f) * .8f, ray), (Radial(a) * Reach, ray), (Radial(b) * Reach, ray) })
            {
                tool.SetColor(new Color(1f, .7f, .35f, k));
                tool.AddVertex(p);
            }
        }
        return tool.Commit();
    }

    /// <summary>How the hero finds it on a later visit.</summary>
    private void Pose()
    {
        Enter(Mode.Tend);
        foreach (string group in new[] { "enemies", "lockable", "hittable", "boss" }) RemoveFromGroup(group);
        Health = 0;
        (CollisionLayer, CollisionMask) = (Layers.World, 0);
        Bare();
        Play("Tend", 0f);
    }

    /// <summary>Without the hood there is a face.</summary>
    private void Bare()
    {
        if (_hood != null) _hood.Visible = false;
        foreach (var shutter in _shutters) if (shutter != null) shutter.Visible = false;
        if (Visual.FindChild("LampWick", true, false) is Node3D wick) wick.Visible = false;
    }

    private void Enter(Mode mode)
    {
        Current = mode;
        StateTime = 0f;
        (_struck, _sounded, _fired) = (false, false, 0);
    }

    private void Act(Mode mode, string clip, float blend = .14f, float speed = 1f)
    {
        Enter(mode);
        Play(clip, blend, true, speed);
    }

    public override void Provoke()
    {
        if (Current != Mode.Asleep || Relieved) return;
        (Post, _angle) = (0, 0f);
        Act(Mode.Rise, "Rise", 0f);
        Say("verger_wake", 0f, .95f);
    }

    /// <summary>At a post. The next one is chosen now, so that there is time to get to its feather.</summary>
    private void Halt(float pause)
    {
        _wait = pause;
        Enter(Mode.Rest);
        int step = Broken == 0 ? 1 : 1 + _walks % 2;
        if (Broken > 0) _way = -_way;
        Next = PosMod(Post + _way * step, Lighthouse.Posts);
        House?.Stripe(Next);
    }

    protected override void Think(float dt)
    {
        if (Clip == "Walk" && _gait.Lands(Clip, ClipPhase)) Sfx.Play("step_water", GlobalPosition, 6f, .8f);
        float t = StateTime;
        _clear = MoveToward(_clear, Current == Mode.Clear ? 1f : 0f, dt * 4f);
        if (_hood != null) _hood.Transparency = .82f * _clear;
        _light.LightEnergy = 1.2f + 1.6f * _clear;
        Fly(dt);
        switch (Current)
        {
            case Mode.Asleep: Velocity = Vector3.Zero; break;
            case Mode.Rise:
                Velocity = Vector3.Zero;
                Face(ToHero, dt, t > .8f ? 2.4f : 0f);
                if (!_sounded && t > 1.2f) { _sounded = true; Hero?.Rumble(.14f); Sfx.Play("shell_light", LockPoint, 4f, .55f); }
                if (t > RiseLength) Halt(2.6f);
                break;
            case Mode.Rest:
                Stand(dt);
                Play("Idle", .25f);
                if (!HeroAlive) break;
                if (t > _wait) { Act(Mode.Glint, "Glint"); Say("lamp_glint"); }
                break;
            case Mode.Glint:
                Stand(dt, 8f);
                if (!_sounded && t > .38f) { _sounded = true; Say("lamp_glint", 0f, 1.12f); }
                if (t > GlintLength) Act(Mode.Dart, "Dart", .06f);
                break;
            case Mode.Dart:
                Stand(dt, 8f);
                if (_fired < 2 && t > DartAt[_fired]) { _fired++; Throw(); }
                if (t > DartLength) Lower();
                break;
            case Mode.Band:
                Hold();
                Face(Radial(_aim - _side * Arc / 2f), dt, 7f);
                _warn.Visible = true;
                _warn.GlobalTransform = new Transform3D(new Basis(Vector3.Up, -_aim), GlobalPosition with { Y = Center.Y + .035f });
                _warn.Transparency = Clamp(1f - t * 2.4f, 0f, 1f) * .9f + .1f * Abs(Sin(t * 9f));
                if (t > BandLength) { Act(Mode.Sweep, "Sweep", .08f); Say("lamp_sweep"); }
                break;
            case Mode.Sweep: Sweep(t); break;
            case Mode.Walk: Stride(dt); break;
            case Mode.Clear:
                Hold();
                Play("Clear", .16f);
                if (t > Opening) { House?.Arm(Post, false); Halt(1.6f); }
                break;
            case Mode.Flinch:
                Hold();
                if (t > FlinchLength) Halt(Broken == 2 ? 3.4f : 2.4f);
                break;
            case Mode.Release:
                Hold();
                if (_eye != null) Face(Flat(_eye.GlobalPosition - GlobalPosition), dt, 3f);
                if (!_sounded && t > 1.5f) { _sounded = true; Bare(); Sfx.Play("glass_ring", LockPoint, 2f, .5f); VaultKit.Shatter(GetParent(), LockPoint, new Color("dff5ee"), 34, 5f, true); }
                if (t < 4.6f) break;
                LookBack();
                Enter(Mode.Tend);
                CollisionLayer = Layers.World;
                break;
            case Mode.Tend: Velocity = Vector3.Zero; Play("Tend", .4f); break;
        }
        if (Current is not Mode.Band) _warn.Visible = false;
        if (Current is not Mode.Sweep) _band.Visible = false;
    }

    private void Hold() => Velocity = Vector3.Zero;

    private void Stand(float dt, float sharpness = 3.4f)
    {
        Hold();
        if (HeroAlive) Face(ToHero, dt, sharpness);
    }

    /// <summary>A splinter of light, straight to where the hero is now. A shield or two steps are enough.</summary>
    private void Throw()
    {
        var from = Bone("Tip");
        var to = (Hero?.GlobalPosition ?? Center) + Up(1.05f);
        var node = new MeshInstance3D { TopLevel = true, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Mesh = new CapsuleMesh { Radius = .09f, Height = 1.1f, RadialSegments = 8, Rings = 3, Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, .9f, .62f) * 1.8f } } };
        AddChild(node);
        _darts.Add(new Spark { Node = node, At = from, Way = (to - from).Normalized(), Left = 2.4f });
        Say("lamp_dart");
    }

    private void Fly(float dt)
    {
        for (int i = _darts.Count - 1; i >= 0; i--)
        {
            var dart = _darts[i];
            var before = dart.At;
            dart.At += dart.Way * 16f * dt;
            dart.Left -= dt;
            dart.Node.GlobalTransform = new Transform3D(new Basis(new Quaternion(Vector3.Up, dart.Way)), dart.At);
            bool ends = dart.Left <= 0f || GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(before, dart.At, Layers.World)).Count > 0;
            var blow = ends ? Blow.Missed : Smite(dart.At, .5f, 5f, Flat(dart.Way).Normalized());
            if (blow == Blow.Guarded) Sfx.Play("glass_ring", dart.At, -4f, 1.4f);
            if (!ends && blow == Blow.Missed) continue;
            VaultKit.Shatter(GetParent(), dart.At, new Color("ffe2a1"), 9, 3f, true);
            dart.Node.QueueFree();
            _darts.RemoveAt(i);
        }
    }

    /// <summary>The pole goes down. The band will pass the place where the hero stands now, right in the middle of its way.</summary>
    private void Lower()
    {
        Act(Mode.Band, "Band", .12f);
        var to = ToHero;
        _aim = Atan2(to.Z, to.X);
        _side = _walks % 2 == 0 ? 1f : -1f;
        Say("lamp_band");
    }

    private void Sweep(float t)
    {
        Hold();
        float k = Clamp(t / SweepLength, 0f, 1f), a = _aim + _side * Arc * (k - .5f);
        var way = Radial(a);
        Yaw = Atan2(-way.X, -way.Z);
        var from = GlobalPosition with { Y = Center.Y + BandHigh } + way * .7f;
        // The band ends at the wall.
        var off = Flat(from - Center);
        float b = off.Dot(way), run = -b + Sqrt(Max(0f, b * b - off.LengthSquared() + 12.9f * 12.9f));
        _band.Visible = true;
        var turn = Light.Toward(way);
        _band.GlobalTransform = new Transform3D(new Basis(turn.X * .3f, turn.Z * run, -turn.Y * .2f), from + way * run / 2f);
        if (!_struck && HeroAlive)
        {
            var to = Flat(Hero.GlobalPosition - from);
            float along = Clamp(to.Dot(way), 0f, run);
            // Whoever is half a metre up in the air gets over it.
            _struck = Smite(from + way * along, .4f, 8f, way.Cross(Vector3.Down) * _side) != Blow.Missed;
        }
        if (k < 1f) return;
        // On to the next post.
        _walks++;
        _to = _angle + AngleDifference(_angle, Next * Tau / Lighthouse.Posts);
        // Exactly halfway around both ways are as long. It keeps its direction then.
        if (Abs(Abs(_to - _angle) - Pi) < .01f) _to = _angle + _way * Pi;
        Enter(Mode.Walk);
    }

    private void Stride(float dt)
    {
        const float r = 10.3f;
        float left = _to - _angle, speed = Abs(left) > 1.4f ? 6.2f : 4.4f;
        _angle = MoveToward(_angle, _to, speed / r * dt);
        var goal = Center + Radial(_angle) * r;
        Velocity = Flat(goal - GlobalPosition) / dt;
        Velocity = Velocity.LimitLength(14f);
        Face(Radial(_angle + Sign(left) * Pi / 2f), dt, 9f);
        Play("Walk", .2f, false, speed / WalkAnimSpeed * .62f);
        if (Abs(_to - _angle) > .001f) return;
        _angle = PosMod(_angle, Tau);
        Post = Next;
        House?.Stripe(-1);
        if (House?.Armed(Post) == true)
        {
            _missed = 0;
            Act(Mode.Clear, "Clear", .12f);
            Say("lamp_clear", 2f);
            return;
        }
        if (++_missed == 2) DungeonDirector.Hud(this)?.Whisper(Broken < 2 ? "The stripe on the floor shows where it goes next. Shoot the feather there before it arrives." : "The pipes carry the light on by one post. The feather before the stripe is the right one now.");
        Halt(Pause);
    }

    public override bool TakeHit(in HitInfo hit)
    {
        if (Fallen || Relieved || Current is Mode.Asleep or Mode.Rise or Mode.Release or Mode.Flinch) return false;
        if (Current == Mode.Clear && hit.Ranged)
        {
            var shutter = _shutters[Broken];
            if (shutter != null) shutter.Visible = false;
            VaultKit.Shatter(GetParent(), LockPoint, new Color("ffd572"), 26, 6f, true);
            VaultKit.Shatter(GetParent(), LockPoint, new Color("c78438"), 12, 5f);
            Sfx.Play("curfew_crack", LockPoint, 0f, 1.25f);
            Hero?.Rumble(.24f);
            for (int i = 0; i < Lighthouse.Posts; i++) House?.Arm(i, false);
            if (Hurt(1, true, 3.9f)) { Die(); return true; }
            Act(Mode.Flinch, "Flinch", .05f);
            Say("lamp_hurt", 2f);
            if (Broken == 2)
            {
                House?.Link(true);
                DungeonDirector.Hud(this)?.Whisper("Behind the posts the pipes light up. Each of them leads on to the next one, clockwise.");
            }
            return true;
        }
        Glance(hit, Current == Mode.Clear ? "The blade slides off the brass. Only an arrow fits between the shutters." : "The glass of the hood is blind and rings like a bell. It has to stand in the light.", "glass_ring");
        return false;
    }

    private void Die()
    {
        foreach (var dart in _darts) dart.Node.QueueFree();
        _darts.Clear();
        House?.Quiet();
        Act(Mode.Release, "Release", .1f);
        Say("lamp_hurt", 2f, .7f);
        Callable.From(Witness).CallDeferred();
    }

    private Camera3D _eye;

    /// <summary>For this one moment the picture shows the warden from the front, wherever the hero is.</summary>
    private void Witness()
    {
        var side = Flat(Center - GlobalPosition).Normalized();
        AddChild(_eye = new Camera3D { TopLevel = true, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, Fov = 50f, Near = .1f, Far = 200f });
        _eye.LookAtFromPosition(GlobalPosition + side.Rotated(Up(1f), .5f) * 6.4f + Up(2.6f), GlobalPosition + Up(2.5f), Vector3.Up);
        _eye.MakeCurrent();
    }

    private void LookBack()
    {
        if (_eye == null) return;
        if (_eye.Current) Hero?.GetNode<Player.CameraRig>("CameraRig").Camera.MakeCurrent();
        _eye.QueueFree();
        _eye = null;
    }

    public override void _ExitTree() => LookBack();
}
