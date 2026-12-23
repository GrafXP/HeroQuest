using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.World;
using static HeroQuest.World.Painter;

namespace HeroQuest.Foes;

/// <summary>
/// Mother Weft hangs in the crowns over her clearing. She leaps twice, and after the second leap two of her legs are
/// stuck in the ground. Then a fan of webs. After that she climbs up, lets down three eggs and drops on the hero: her
/// shadow tells where. Below half of her life the forelegs hammer in a row as well. An arrow takes her off the thread.
/// </summary>
public partial class Weft : Titan
{
    // [texts]
    public override string Epithet => "who knits the wood shut";
    public override string Farewell => "The wood lets go of what it held.";
    // [/texts]
    public override string Trophy => "weft_silk";
    public override string Theme => "keeper";
    public override Vector3 LockPoint => Look.Bone("Head");
    protected override string Bed => "Hang";
    protected override float Rouses => 11f;
    protected override float Gravity => _high ? 0f : 30f;

    private const float Height = 9.5f, Lays = 4.4f, Fixed = 6.1f, Drops = 6.9f;
    private static readonly Verse Leaps = new(0f, 18f, 1.3f, "Leap", "Leap", "Stuck", "Spit"), Legs = new(0f, 8.5f, 1.2f, "Hammer"), Above = new(0f, 60f, 1.5f, "Climb", "Hang");
    private bool _high = true, _down;
    private Verse _last;
    private MeshInstance3D _thread, _shadow;
    private Vector3 _spot;

    protected override float Girth => 1.35f;
    protected override bool Embodied => base.Embodied && !_high;
    protected override void Body() => AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = 1.35f }, Position = Vector3.Up * 1.4f });

    protected override void Anatomy()
    {
        Limb("Head", 1.15f, 1f);
        Limb("Hips", 1.35f, 1f);
        Limb("Back", 1.8f, 1f);
        foreach (var leg in new[] { "LoL0", "LoR0", "LoL1", "LoR1" }) Limb(leg, .7f, .5f);
        GlobalPosition += Vector3.Up * Height;
        AddChild(_thread = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = .05f, BottomRadius = .05f, Height = 14f, RadialSegments = 5, Rings = 1, Material = new StandardMaterial3D { AlbedoColor = new Color("e6e2d4") } },
            Position = Vector3.Up * 9.4f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    protected override Verse Choose(float far)
    {
        // Always the same round, whenever the hammering joins it.
        var next = _last == Leaps ? Stage > 0 ? Legs : Above : _last == Legs ? Above : Leaps;
        return far <= next.Far ? next : null;
    }

    public override void _PhysicsProcess(double delta)
    {
        _thread.Visible = _high && !Fallen;
        base._PhysicsProcess(delta);
        Singe((float)delta);
    }

    private float Ground(Vector3 at) => World.Island.Land.Current is { } land ? land.HeightAt(at.X, at.Z) : Home.Y;

    /// <summary>Down from the thread. True when she stands on the ground.</summary>
    private bool Fall()
    {
        if (_high) (_high, _down) = (false, false);
        if (!_down && Velocity.Y > -12f) Velocity = new Vector3(0, -13f, 0);
        if (!IsOnFloor() && GlobalPosition.Y > Ground(GlobalPosition) + .3f || _down) return _down;
        _down = true;
        Sfx.Play("borrun_stomp", GlobalPosition, 4f, 1f);
        Fx.Dust(GetParent(), GlobalPosition, 2.6f);
        DungeonDirector.Rumble(this, .22f, 30f);
        if (HeroAlive && ToHero.Length() < 3.6f && Mathf.Abs(ToHeroFull.Y) < 2f) Smite(2, 11f, true, GlobalPosition);
        Wave(GlobalPosition, 9f);
        return true;
    }

    protected override bool Rising(float dt)
    {
        if (StateTime < .5f) return false;
        if (!_down) { if (Fall()) { StateTime = 1f; Look.Play("Alert", .1f, 1f, true); } return false; }
        return StateTime > 1f + Look.LengthOf("Alert");
    }

    protected override void Wake(bool calls)
    {
        base.Wake(calls);
        _down = !_high;
        _last = null;
    }

    protected override void Retreat(float dt)
    {
        if (!_high && Flat(Home - GlobalPosition).Length() > 1.4f) { base.Retreat(dt); return; }
        // Up into the crowns again.
        _high = true;
        Look.Play("Climb", .2f);
        Velocity = Vector3.Zero;
        GlobalPosition = GlobalPosition.MoveToward(Home with { Y = Ground(Home) + Height }, 7f * dt);
        if (GlobalPosition.Y < Ground(Home) + Height - .2f) return;
        Health = MaxHealth;
        Enter(Mode.Hidden);
    }

    protected override void Done(Verse verse)
    {
        _last = verse;
        base.Done(verse);
    }

    protected override void Begins(Blow blow) { if (blow.Clip == "Hang") _spot = Home; }

    protected override void During(Blow blow, float t, float dt)
    {
        if (blow.Clip == "Climb")
        {
            _high = true;
            Velocity = Vector3.Zero;
            GlobalPosition = GlobalPosition with { Y = Mathf.MoveToward(GlobalPosition.Y, Ground(GlobalPosition) + Height, 9f * dt * Mathf.Min(1f, t * 3f)) };
            return;
        }
        if (blow.Clip != "Hang") return;
        if (t < Drops)
        {
            Velocity = Vector3.Zero;
            if (t > Lays && t < Fixed && HeroAlive) _spot = Tethered(Hero.GlobalPosition);
            var over = _spot with { Y = Ground(_spot) + Height };
            GlobalPosition = GlobalPosition.MoveToward(over, (t < Lays ? 7f : 13f) * dt);
            for (int i = 0; i < 3; i++)
                if (Passes(24 + i * 38, dt)) Lay(i);
            if (t > Lays) Shade(Mathf.SmoothStep(Lays, Fixed, t));
            return;
        }
        if (!Fall()) return;
        Bright();
        Into = blow.Length;
    }

    protected override void Ends(Blow blow)
    {
        Bright();
        if (blow.Clip == "Hang" && !Fallen && _high) _high = _down = false;
    }

    protected override float ShareOf(Part part, in HitInfo hit)
    {
        // Shot off the thread she falls on her side.
        if (hit.Ranged && Now is { Clip: "Hang" } && Into < Drops && part != null) CallDeferred(nameof(CutLoose));
        return base.ShareOf(part, hit);
    }

    private void CutLoose()
    {
        if (Fallen || Now is not { Clip: "Hang" }) return;
        _high = _down = false;
        Answer(Kind.Of("Stuck"));
        Sfx.Play("borrun_crash", GlobalPosition, 2f, 1f);
    }

    /// <summary>On the thread nothing else moves her. The ground would hold her feet.</summary>
    protected override void Move(float dt)
    {
        if (!_high) base.Move(dt);
    }

    protected override void Die(Vector3 push)
    {
        _high = false;
        base.Die(push);
        // Nothing hatches after her.
        foreach (var egg in GetTree().GetNodesInGroup("eggs")) if (egg is Egg one && one.Band == Band) one.QueueFree();
    }

    private void Shade(float much)
    {
        _shadow ??= Disc();
        if (_shadow.GetParent() == null) GetParent().AddChild(_shadow);
        var at = GlobalPosition with { Y = Ground(GlobalPosition) + .08f };
        _shadow.GlobalPosition = at;
        _shadow.Scale = new Vector3(1f, 1f, 1f) * Mathf.Lerp(.4f, 3.6f, much);
        if (World.Island.Land.Current is { } land) _shadow.Quaternion = new Quaternion(Vector3.Up, land.NormalAt(at.X, at.Z));
    }

    private void Bright()
    {
        _shadow?.QueueFree();
        _shadow = null;
    }

    private static MeshInstance3D Disc() => new()
    {
        Mesh = new CylinderMesh
        {
            TopRadius = 1f, BottomRadius = 1f, Height = .02f, RadialSegments = 36, Rings = 1, CapBottom = false,
            Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.08f, .04f, .1f, .55f) },
        },
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    private void Lay(int which)
    {
        Say(("umber_rise", 2f, 1.4f));
        if (All.Count(f => f.Band == Band && f.KindId == "spiderling" && !f.Fallen) >= 6) return;
        var at = Home + Vector3.Forward.Rotated(Vector3.Up, which * Mathf.Tau / 3f + Verses) * 6.5f;
        var egg = new Egg { Band = Band, Down = at with { Y = Ground(at) } };
        GetParent().AddChild(egg);
        egg.GlobalPosition = GlobalPosition + Vector3.Down;
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        if (_shadow != null && IsInstanceValid(_shadow)) _shadow.QueueFree();
    }
}

/// <summary>An egg of Mother Weft. After five seconds something comes out, unless it has been struck or burned before.</summary>
public partial class Egg : StaticBody3D, IHittable, IBurns, INamed
{
    public string Label => "Spider's Egg";
    public int Band;
    public Vector3 Down;
    private MeshInstance3D _mesh;
    private float _age;
    private bool _open;
    private static Mesh _shape;

    public bool CanBurn => !_open;
    public Vector3 Tinder => GlobalPosition + Vector3.Up * .5f;
    public float Touch => 1.2f;

    public override void _Ready()
    {
        AddToGroup(Groups.Hittable);
        AddToGroup(IBurns.Group);
        AddToGroup("eggs");
        CollisionLayer = Layers.Hittable;
        CollisionMask = 0;
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = .55f }, Position = Vector3.Up * .5f });
        if (_shape == null)
        {
            var paint = new Painter(515);
            paint.Boulder(Up(.52f), .5f, Paint("e9e2cf"), 1.18f, 0f, 4, 10, true);
            for (int i = 0; i < 7; i++) paint.Shaft(Up(.3f) + Radial(i * .9f) * .42f, Radial(i * .9f) * .9f, .035f, .01f, Paint("f4f0e4"), 4);
            _shape = paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") });
        }
        AddChild(_mesh = new MeshInstance3D { Mesh = _shape });
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (_open) return;
        if (GlobalPosition.Y > Down.Y + .01f)
        {
            GlobalPosition = GlobalPosition.MoveToward(Down, 11f * dt);
            return;
        }
        _age += dt;
        // The closer it is, the more it trembles.
        float shake = Mathf.SmoothStep(1.5f, 5f, _age);
        _mesh.Scale = Vector3.One * (1f + .09f * shake * Mathf.Sin(_age * (9f + 16f * shake)));
        if (_age < 5f) return;
        Burst(false);
        var young = Foe.Put(GetParent(), "spiderling", GlobalPosition + Vector3.Up * .1f, GD.Randf() * Mathf.Tau, Band);
        young.AtOnce();
        young.Provoke();
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (_open) return false;
        Burst(false);
        return true;
    }

    public void Ignite() => Burst(true);

    private void Burst(bool fire)
    {
        _open = true;
        Sfx.Play(fire ? "torch_light" : "splash", GlobalPosition, 0f, 1.3f);
        VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * .5f, fire ? VaultKit.Flame : new Color("eae4d2"), 20, 4f, fire);
        QueueFree();
    }
}
