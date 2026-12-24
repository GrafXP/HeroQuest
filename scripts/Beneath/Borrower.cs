using System;
using System.Collections.Generic;
using System.Linq;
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
/// The thing beneath the land. It has no shape and no weight of its own, so it can only be held with what the hero
/// leaves to it. Three acts, and in every one of them something is given to it:
///   0  weight: it comes down where the hero last stood. On a plate for six with a step of the hero on it, it is
///      stuck for nine seconds, and a blade from above breaks a sleeve. Twice.
///   1  a body: two bars of light and a dark lane between them turn with it. An arrow out of the lane puts out the lamp
///      on its breast, an axe on its way home drops the spout on its hand, and hot and cold make that hand iron.
///   2  something to hold: it reaches for where the hero stood a moment ago. If only his step is there, its palm lies on
///      it for ten seconds, and the hole in that palm stands in one line with four rings.
/// A defeat begins the same act again. Timings come from art/blender/build_beneath_creatures.py.
/// </summary>
public partial class Borrower : Boss
{
    public enum Mode { Asleep, Rise, Rest, Leap, Land, Stuck, Swipe, Flinch, Fan, Dazzled, Turn, Pinned, Tear, Stalk, Commit, Slam, Hold, Close }

    private const float RiseLength = 96f / 30f, UpAt = 14f / 30f, LandAt = 4f / 30f, LandLength = 36f / 30f, SwipeAt = 24f / 30f, SwipeLength = 44f / 30f, FlinchLength = 38f / 30f, DazzledLength = 34f / 30f, TearAt = 44f / 30f, TearLength = 70f / 30f,
        GrabAt = 30f / 30f, SlamAt = 12f / 30f, SlamLength = 30f / 30f, CloseLength = 170f / 30f;
    /// <summary>Seconds from the shadow to the blow, how long a plate holds it, how long its palm stays, and how late it copies the hero.</summary>
    public const float Fall = 1.5f, Held = 9f, Grip = 10f, Late = 1f;
    /// <summary>Half of the dark lane between its two bars of light, and how fast they turn.</summary>
    public const float Lane = .48f, Turning = .27f;
    /// <summary>The middle of the hole in its palm, from where it stands, and of its left hand.</summary>
    public static readonly Vector3 HoleAt = new(0, 1.95f, -2.5f), LeftAt = new(-2f, .24f, -2.25f);

    public Mode Current { get; private set; } = Mode.Asleep;
    public string Doing => Current.ToString();
    public float StateTimeNow => StateTime;
    /// <summary>Which act it is in, and how much of the second one is done.</summary>
    public int Act { get; private set; }
    public int Given { get; private set; }
    /// <summary>Its palm lies on a step that nobody stands on.</summary>
    public bool Holding => Current == Mode.Hold;
    public Vector3 Shadow => _aim;
    public float Bearing => _beam;
    public float Iron => _iron;

    public override string Title => "The Borrower";
    public override string Epithet => "Held down by five";
    public override string Theme => "borrower";
    public override (string, string) Farewell => ("The Empty Hand", "It closes around its own shadow. For the first time, nothing walks behind you.");
    public override bool Asleep => Current == Mode.Asleep;
    public override bool Waking => Current == Mode.Rise;
    public override int Stage => Act;
    public override bool CanLock => base.CanLock && Current != Mode.Close && Visual.Visible;
    public override Vector3 LockPoint => IsInsideTree() ? Bone("Chest") + Up(.5f) : GlobalPosition + Up(3.4f);
    public override Vector3 HealthBarPoint => GlobalPosition + Up(6f);
    public override float DeathTime => CloseLength + .6f;
    protected override string[] LoopingClips => Loops;
    private static readonly string[] Loops = { "Idle", "Stuck", "Fan", "Pinned", "Loom", "Hold" };
    private static readonly int[] Before = { 0, 2, 5 };

    private BeneathTheLand House => DungeonDirector.Any(this) as BeneathTheLand;
    private MeshInstance3D[] _sleeves;
    private MeshInstance3D _fan, _hood, _ironHand, _spot, _ring;
    private readonly MeshInstance3D[] _bars = new MeshInstance3D[2];
    private ShaderMaterial _hot;
    private Node3D _claw;
    private readonly Queue<Vector3> _past = new();
    private Vector3 _aim, _from;
    private float _wait = 1f, _beam, _spin = 1f, _burn, _iron, _claws, _sweepTime;
    private int _missed, _plate = -1, _losses;
    private bool _struck, _sounded, _toldStuck, _toldPalm;
    private SoundLoop _breath;

    public override void _Ready()
    {
        base._Ready();
        MeshInstance3D Part(string name) => (MeshInstance3D)Visual.FindChild(name, true, false);
        _sleeves = new[] { Part("BorrowerSleeve0"), Part("BorrowerSleeve1") };
        (_fan, _hood, _ironHand) = (Part("BorrowerFan"), Part("BorrowerHood"), Part("BorrowerIron"));
        Act = House?.Act ?? 0;
        Health = MaxHealth - Before[Act];
        _hot = VaultKit.Pigment(new Color("ff8a34"), 2f);
        MeshInstance3D Ghost(Mesh mesh, Material look)
        {
            var one = new MeshInstance3D { Mesh = mesh, MaterialOverride = look, TopLevel = true, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
            AddChild(one);
            return one;
        }
        _spot = Ghost(Blot(), new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled });
        _ring = Ghost(new TorusMesh { InnerRadius = .94f, OuterRadius = 1f, Rings = 40, RingSegments = 5 }, VaultKit.Pigment(new Color("9a86ff"), 2.2f));
        var light = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/lightbeam.gdshader") };
        light.SetShaderParameter("tint", new Color(.86f, .84f, 1f));
        light.SetShaderParameter("power", 2.4f);
        for (int i = 0; i < 2; i++) _bars[i] = Ghost(new CylinderMesh { TopRadius = .22f, BottomRadius = .3f, Height = 1f, RadialSegments = 12, Rings = 1, CapTop = false, CapBottom = false }, light);
        // A hand of shadow that comes out of the floor where it reaches.
        AddChild(_claw = new Node3D { TopLevel = true, Visible = false });
        var shade = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/shade.gdshader") };
        shade.SetShaderParameter("tall", 3.4f);
        _claw.AddChild(new MeshInstance3D { Mesh = Claw(), MaterialOverride = shade, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _breath = SoundLoop.On(this, "borrower_breath", 0f, Up(3f), .6f);
        _aim = GlobalPosition;
        Visual.Visible = false;
        CollisionLayer = 0;
        Dress();
        Play("Idle", 0f);
        Callable.From(() => House?.ClearPalm(Act)).CallDeferred();
    }

    /// <summary>What it wears in this act.</summary>
    private void Dress()
    {
        for (int i = 0; i < 2; i++) _sleeves[i].Visible = Act == 0 && MaxHealth - Health <= i;
        _fan.Visible = Act == 1;
        _hood.Visible = Act < 1 || Act == 1 && Given == 0;
        _ironHand.Visible = Act == 2;
    }

    /// <summary>A blot with two soles in it.</summary>
    private static ArrayMesh Blot()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        void Oval(float x, float z, float rx, float rz, Color mid, Color edge, float y)
        {
            for (int i = 0; i < 28; i++)
                foreach (var (k, c) in new[] { (-1, mid), (i, edge), (i + 1, edge) })
                {
                    tool.SetColor(c);
                    tool.AddVertex(k < 0 ? new Vector3(x, y, z) : new Vector3(x + Cos(k * Tau / 28f) * rx, y, z + Sin(k * Tau / 28f) * rz));
                }
        }
        Oval(0, 0, 1f, 1f, new Color(.03f, .02f, .09f, .85f), new Color(.05f, .03f, .14f, .1f), 0f);
        var sole = new Color(.62f, .54f, 1f, .95f);
        foreach (int s in new[] { -1, 1 }) { Oval(s * .17f, -.1f, .1f, .17f, sole, sole, .006f); Oval(s * .16f, .17f, .075f, .09f, sole, sole, .006f); }
        return tool.Commit();
    }

    /// <summary>A hand that reaches up out of the ground.</summary>
    private static Mesh Claw()
    {
        var paint = new Painter(931);
        paint.Shaft(Up(-1.4f), Up(.5f), .5f, .62f, Colors.White, 12);
        paint.Boulder(Up(.95f), .78f, Colors.White, 1f, 0f, 5, 12, true);
        for (int i = 0; i < 5; i++)
        {
            float a = i * Tau / 5f;
            Vector3 p = Radial(a) * .5f + Up(1.2f), q = Radial(a) * 1.35f + Up(2.2f), t = Radial(a) * .75f + Up(3.3f);
            paint.Shaft(p, q, .24f, .2f, Colors.White, 8);
            paint.Shaft(q, t, .2f, .06f, Colors.White, 8);
        }
        return WetStone.Soft(paint.Bake(HeroQuest.Dungeon.House.Look));
    }

    // ---- turns of the fight ----------------------------------------------------------------------------------------------
    private void Enter(Mode mode)
    {
        Current = mode;
        StateTime = 0f;
        (_struck, _sounded) = (false, false);
    }

    private void Begin(Mode mode, string clip, float blend = .14f)
    {
        Enter(mode);
        Play(clip, blend, true);
    }

    private void Rest(float seconds)
    {
        _wait = seconds;
        Enter(Mode.Rest);
    }

    public override void Provoke()
    {
        if (Current != Mode.Asleep) return;
        Visual.Visible = true;
        CollisionLayer = Layers.Hittable | Layers.Enemy;
        Begin(Mode.Rise, "Rise", 0f);
        Sfx.Play("borrower_rise", GlobalPosition + Up(1f), 3f);
        _breath.Level = 1f;
    }

    /// <summary>Something has been given to it, and it cannot give it back.</summary>
    private void Give(string whisper)
    {
        var at = LockPoint;
        VaultKit.Shatter(GetParent(), at, new Color("8f86c8"), 26, 5f);
        Hero?.Rumble(.25f);
        _missed = 0;
        Hurt(1, true, 5.4f);
        Say("borrower_hurt", 2f, 1f - .06f * Act);
        DungeonDirector.Hud(this)?.Whisper(whisper);
    }

    /// <summary>The next act. The floor is clean again, and dry.</summary>
    private void Next(int act)
    {
        (Act, Given, _iron) = (act, 0, 0f);
        Soles.Forget();
        if (House is { } house) { house.Act = act; house.ClearPalm(act); }
        Dress();
    }

    public override bool TakeHit(in HitInfo hit)
    {
        if (Fallen || Current is Mode.Asleep or Mode.Rise or Mode.Close || !Visual.Visible) return false;
        if (Current is Mode.Stuck or Mode.Swipe && hit.Falling && hit.Weapon == WeaponId.Greatsword)
        {
            int sleeve = MaxHealth - Health;
            _sleeves[Min(1, sleeve)].Visible = false;
            VaultKit.Shatter(GetParent(), Bone(sleeve == 0 ? "ForeL" : "ForeR"), new Color("9b93ad"), 30, 6f);
            Sfx.Play("wall_break", GlobalPosition + Up(1f), 0f, .8f);
            WakeVents(0f);
            Soles.Forget();
            Give(sleeve == 0 ? Lang.Key("A sleeve of stone falls off. It looks at your feet.") : Lang.Key("The second sleeve. It goes to the middle, kneels, and opens a fan of mirrors."));
            Begin(Mode.Flinch, "Flinch", .05f);
            return true;
        }
        if (Current == Mode.Fan && Given == 0 && hit.Ranged && hit.Weapon == WeaponId.Bow)
        {
            if (Abs(AngleDifference(_beam, Atan2(-ToHero.X, -ToHero.Z))) < Lane + .1f)
            {
                Given = 1;
                Dress();
                Sfx.Play("glass_break", Bone("Chest") + Up(.6f), 0f, 1.2f);
                House?.BareSpout();
                Give(Lang.Key("The lamp goes out. By the wall a root lets go of the rope that holds the spout."));
                Begin(Mode.Dazzled, "Dazzled", .05f);
                return true;
            }
            Glance(hit, "The blades throw it back. Only from the dark lane between the two lights is the fan open.", "clang");
            return false;
        }
        Glance(hit, Act switch
        {
            0 => "The blade goes through it as through water. It only has arms where it presses down.",
            1 => "It bends around the blow like a reed. The lamp on its breast does not.",
            _ => "The iron hand turns every blow. The other one only holds still while it holds something.",
        }, "borrower_pass");
        return false;
    }

    /// <summary>The spout comes down on its hand.</summary>
    public void Pin()
    {
        if (Act != 1 || Given != 1) return;
        Given = 2;
        Enter(Mode.Turn);
        Play("Fan", .2f);
        _spin = 0f;
    }

    /// <summary>One throw through four rings and its own palm.</summary>
    public void Pierced()
    {
        if (Current != Mode.Hold || Fallen) return;
        VaultKit.Shatter(GetParent(), ToGlobal(Basis.FromEuler(new Vector3(0, Yaw, 0)) * HoleAt), new Color("b9a9ff"), 40, 7f);
        Hero?.Rumble(.35f);
        Hurt(1, true, 5.4f);
        Begin(Mode.Close, "Close", .06f);
        Sfx.Play("borrower_fall", GlobalPosition + Up(2f), 4f);
        _breath.Level = 0f;
        Hide_();
    }

    private void Hide_()
    {
        (_spot.Visible, _ring.Visible, _claw.Visible, _bars[0].Visible, _bars[1].Visible) = (false, false, false, false, false);
    }

    // ---- the fight ---------------------------------------------------------------------------------------------------------
    protected override void Think(float dt)
    {
        Velocity = Vector3.Zero;
        if (House is not { } house) return;
        float t = StateTime;
        _burn -= dt;
        Remember();
        switch (Current)
        {
            case Mode.Asleep: break;
            case Mode.Rise:
                if (HeroAlive && Act == 0) Face(ToHero, dt, 3f);
                if (t < RiseLength) break;
                if (Act == 0) Rest(.6f);
                else if (Act == 1) { Begin(Mode.Fan, "Fan", .3f); StartFan(); }
                else Away(house.LoomAt);
                break;
            case Mode.Rest:
                Play("Idle", .2f);
                if (HeroAlive) Face(ToHero, dt, 4f);
                if (!HeroAlive || t < _wait) break;
                Away(Ground());
                break;
            case Mode.Leap: Leaping(t); break;
            case Mode.Land: Landing(t, house); break;
            case Mode.Stuck:
                Play("Stuck", .15f);
                if (HeroAlive) Face(ToHero, dt, 1.6f);
                _wait -= dt;
                if (_wait <= 0f) { Loosen(); break; }
                if (t > 1.8f && HeroAlive && ToHero.Length() < 4f && Hero.GlobalPosition.Y < Floor.Y + 1.2f) { Begin(Mode.Swipe, "Swipe"); Say("borrower_huff"); }
                break;
            case Mode.Swipe:
                _wait -= dt;
                if (t < .5f && HeroAlive) Face(ToHero, dt, 5f);
                if (!_struck && t > SwipeAt) { _struck = true; Sfx.Play("swing_heavy", GlobalPosition + Up(1f), 0f, .8f); Smite(GlobalPosition + Facing * 2.4f + Up(.6f), 2.5f, 12f); }
                if (t > SwipeLength) { Enter(Mode.Stuck); if (_wait <= 0f) Loosen(); }
                break;
            case Mode.Flinch:
                if (t < FlinchLength) break;
                if (Health > MaxHealth - 2) { Rest(1.2f); break; }
                Next(1);
                Away(Floor);
                break;
            case Mode.Fan: case Mode.Pinned: Sweep(dt, t, house); break;
            case Mode.Dazzled:
                Bars(false);
                if (t < DazzledLength) break;
                Begin(Mode.Fan, "Fan", .2f);
                StartFan();
                break;
            case Mode.Turn:
                Bars(false);
                Face(Vector3.Back, dt, 7f);
                if (t > .75f && !_struck) { _struck = true; house.DropSpout(); }
                if (t < 1.35f) break;
                Yaw = Pi;
                Give(Lang.Key("The spout pins its hand to the floor. Above it is iron, and there are a hot stone and a cold one."));
                Begin(Mode.Pinned, "Pinned", .1f);
                StartFan();
                break;
            case Mode.Tear:
                Bars(false);
                if (!_struck && t > TearAt)
                {
                    _struck = true;
                    house.LiftSpout();
                    _ironHand.MaterialOverride = null;
                    Sfx.Play("wall_break", GlobalPosition, 2f, .7f);
                    Hero?.Rumble(.3f);
                }
                if (t < TearLength) break;
                Next(2);
                Away(house.LoomAt);
                break;
            case Mode.Stalk: Stalk(t); break;
            case Mode.Commit: Commit(t, house); break;
            case Mode.Slam:
                if (!_struck && t > SlamAt) { _struck = true; Sfx.Play("slam", _aim, 2f, .7f); Hero?.Rumble(.25f); for (int i = 0; i < 6; i++) Fx.Dust(GetParent(), _aim + Radial(i * Tau / 6f) * 1.2f, 1.2f); }
                if (t < SlamLength) break;
                Begin(Mode.Hold, "Hold", .1f);
                if (!_toldPalm) DungeonDirector.Hud(this)?.Whisper("It holds what you have left there. Its palm stands behind the four rings, in one line.");
                _toldPalm = true;
                break;
            case Mode.Hold:
                Play("Hold", .1f);
                _ring.Visible = true;
                _ring.GlobalPosition = _aim + Up(.1f);
                _ring.Scale = Vector3.One * (.4f + 2.2f * Max(0f, 1f - t / Grip));
                if (t < Grip) break;
                _ring.Visible = false;
                Soles.Forget();
                Say("borrower_huff", 0f, .8f);
                if (++_losses % 2 == 0) DungeonDirector.Hud(this)?.Whisper("The hand is empty, and it notices. One throw from the step, as long as it holds your weight.");
                Begin(Mode.Stalk, "Loom", .4f);
                break;
            case Mode.Close:
                if (t < DeathTime + .5f) break;
                Visual.Visible = false;
                CollisionLayer = 0;
                break;
        }
        if (_claws > 0f)
        {
            // The hand of shadow comes up, closes, and is gone.
            _claws -= dt;
            float k = 1f - _claws / .8f;
            _claw.Position = _aim + Up(-3.2f + 3.2f * Min(1f, k * 5f) - Max(0f, k - .5f) * 6.4f);
            _claw.Visible = _claws > 0f;
        }
    }

    /// <summary>Keeps where the hero has stood during the last second.</summary>
    private void Remember()
    {
        if (!HeroAlive) return;
        if (Hero.IsOnFloor() || _past.Count == 0) _past.Enqueue(Hero.GlobalPosition with { Y = Floor.Y });
        else _past.Enqueue(_past.Last());
        while (_past.Count > Late * Engine.PhysicsTicksPerSecond) _past.Dequeue();
    }

    /// <summary>Where the hero last stood on the floor.</summary>
    private Vector3 Ground()
    {
        var at = _past.Count > 0 ? _past.Last() : Floor;
        var off = Flat(at - Floor);
        return Floor + (off.Length() > 14f ? off.Normalized() * 14f : off);
    }

    // ---- first act -----------------------------------------------------------------------------------------------------------
    /// <summary>Up, and gone. A shadow stays where it is going to come down.</summary>
    private void Away(Vector3 to)
    {
        (_aim, _from) = (to with { Y = Floor.Y }, GlobalPosition);
        Begin(Mode.Leap, "Leap", .1f);
        Say("borrower_huff", 0f, 1.1f);
    }

    private void Leaping(float t)
    {
        _spot.Visible = _ring.Visible = true;
        float k = Clamp(t / Fall, 0f, 1f);
        _spot.GlobalPosition = _aim + Up(.03f);
        _spot.Scale = new Vector3(1, 1, 1) * Lerp(.8f, 2.7f, k);
        _ring.GlobalPosition = _aim + Up(.05f);
        _ring.Scale = Vector3.One * Lerp(5.4f, 2.7f, k);
        if (t > UpAt) GlobalPosition = _from with { Y = Floor.Y + Pow((t - UpAt) * 9f, 2f) * .4f };
        if (t > UpAt + .5f) Visual.Visible = false;
        if (!_sounded && t > .55f) { _sounded = true; Sfx.Play("wet_step", _aim, 2f, .7f); }
        if (t < Fall - LandAt) return;
        Visual.Visible = true;
        GlobalPosition = _aim + Up(7f);
        var look = Act == 2 ? Vector3.Back : HeroAlive ? Flat(Hero.GlobalPosition - _aim) : Facing;
        if (look.Length() > .5f) Yaw = Atan2(-look.X, -look.Z);
        ResetPhysicsInterpolation();
        Begin(Mode.Land, "Land", 0f);
    }

    private void Landing(float t, BeneathTheLand house)
    {
        GlobalPosition = _aim + Up(7f * Max(0f, 1f - t / LandAt));
        if (!_struck && t >= LandAt)
        {
            _struck = true;
            _spot.Visible = _ring.Visible = false;
            Sfx.Play("slam", _aim, 2f, .75f);
            Hero?.Rumble(.25f);
            for (int i = 0; i < 7; i++) Fx.Dust(GetParent(), _aim + Radial(i * Tau / 7f) * 2f, 1.5f);
            _plate = Act == 0 ? house.PlateUnder(_aim) : -1;
            if (_plate >= 0)
            {
                // Three of the hero, and three of its own.
                _aim = house.Wings[_plate].GlobalPosition;
                GlobalPosition = _aim with { Y = Floor.Y };
                house.Sits = _plate;
                Smite(_aim + Up(.6f), 2.2f, 10f);
                WakeVents(Held);
                _wait = Held;
                Sfx.Play("stone_lock", _aim, 3f, .7f);
                if (!_toldStuck) DungeonDirector.Hud(this)?.Whisper("Six. The plate holds it, and around it the wind wakes up. It never looks up.");
                _toldStuck = true;
                Enter(Mode.Stuck);
                Play("Stuck", .2f);
                return;
            }
            Smite(_aim + Up(.6f), 2.9f, 13f);
            Wave(_aim, 12f, 9.5f);
        }
        if (t < LandLength) return;
        if (Act == 1) { Begin(Mode.Fan, "Fan", .3f); StartFan(); return; }
        if (Act == 2) { Begin(Mode.Stalk, "Loom", .3f); return; }
        if (++_missed % 4 == 3) DungeonDirector.Hud(this)?.Whisper("It comes down where you last stood. On a plate for six, your step and its weight would do.");
        Rest(1.1f);
    }

    private void Loosen()
    {
        if (House is { } house) house.Sits = -1;
        Soles.Forget();
        WakeVents(0f);
        Say("borrower_huff");
        if (++_missed % 2 == 0) DungeonDirector.Hud(this)?.Whisper("It gets free again. Ride the wind, and fall on it with the heaviest blade.");
        Rest(.8f);
    }

    // ---- second act ------------------------------------------------------------------------------------------------------------
    private void StartFan()
    {
        _sweepTime = 0f;
        _beam = Current == Mode.Pinned ? Pi : HeroAlive ? Atan2(-ToHero.X, -ToHero.Z) : Yaw;
        _spin = _spin >= 0f ? 1f : -1f;
    }

    private void Bars(bool on, float power = 1f)
    {
        for (int i = 0; i < 2; i++)
        {
            _bars[i].Visible = on;
            if (!on) continue;
            var way = new Vector3(-Sin(_beam + (i == 0 ? -Lane : Lane)), 0, -Cos(_beam + (i == 0 ? -Lane : Lane)));
            var turn = Lighthouse.Light.Toward(way);
            const float near = 1.6f, far = 15.4f;
            _bars[i].GlobalTransform = new Transform3D(new Basis(turn.X * power, turn.Z * (far - near), -turn.Y * power), Floor + way * (near + far) / 2f + Up(.62f));
        }
    }

    /// <summary>Two bars of light turn around it, and between them there is a lane.</summary>
    private void Sweep(float dt, float t, BeneathTheLand house)
    {
        bool pinned = Current == Mode.Pinned;
        Play(pinned ? "Pinned" : "Fan", .2f);
        _sweepTime += dt;
        if (!HeroAlive) { Bars(false); return; }
        // At first they are thin, and burn nobody.
        const float warn = 1.3f;
        bool live = _sweepTime > warn;
        if (live)
        {
            if (pinned) _beam = Pi + .95f * Sin((_sweepTime - warn) * .62f);
            else
            {
                _beam += _spin * Turning * dt;
                // Now and then it turns around.
                if (_sweepTime > warn + 9f) { _sweepTime = 0f; _spin = -_spin; Sfx.Play("mirror_turn", LockPoint, 0f, .7f); }
            }
        }
        if (!pinned) Yaw = LerpAngle(Yaw, _beam, 1f - Exp(-8f * dt));
        Bars(true, live ? 1f : .25f);
        if (live && _burn <= 0f && Hero.GlobalPosition.Y < Floor.Y + .78f && !Hero.Evading)
        {
            var off = ToHero;
            float r = off.Length(), at = Atan2(-off.X, -off.Z);
            for (int i = 0; i < 2; i++)
            {
                if (r is < 1.8f or > 15.4f || Abs(AngleDifference(at, _beam + (i == 0 ? -Lane : Lane))) * r > .5f) continue;
                _burn = 1.2f;
                Sfx.Play("metal_quench", Hero.GlobalPosition, -4f, 1.8f);
                Smite(Hero.GlobalPosition + Up(.7f), 1f, 8f, off.Normalized());
                if (Given == 0 && ++_missed % 3 == 2) DungeonDirector.Hud(this)?.Whisper("Walk along with the dark lane. Whoever stands outside has to jump the light.");
                break;
            }
        }
        if (Given == 1 && _sweepTime > 6f && _missed == 0) { _missed = 1; DungeonDirector.Hud(this)?.Whisper("By the wall the rope of the spout hangs bare. It wears iron on this side, and behind it stands a plank."); }
        if (!pinned) return;
        // Third gift: iron over its hand, and then the water.
        bool hot = house.HotStep.Pressed, cold = house.ColdStep.Pressed;
        float before = _iron;
        if (hot || _iron >= 1f) _iron = MoveToward(_iron, 1f, dt / 3.2f);
        else _iron = MoveToward(_iron, 0f, dt / 2f);
        house.PourSpout(hot && _iron < 1f ? 1 : cold ? 2 : 0);
        _ironHand.Visible = _iron > .3f;
        _hot.SetShaderParameter("glow", .4f + 2f * _iron);
        _ironHand.MaterialOverride = _hot;
        if (before < 1f && _iron >= 1f) { Sfx.Play("stone_lock", ToGlobal(Basis.FromEuler(new Vector3(0, Yaw, 0)) * LeftAt), 0f, 1.2f); DungeonDirector.Hud(this)?.Whisper("Its knuckles glow. Now the cold stone, before it understands."); }
        if (before > .5f && _iron < before && _iron < .5f) DungeonDirector.Hud(this)?.Whisper("The iron runs off again. The hot stone has to stay down until the hand is full.");
        if (_iron < 1f || !cold) return;
        Given = 3;
        house.PourSpout(0);
        Sfx.Play("metal_quench", GlobalPosition, 4f, .8f);
        Give(Lang.Key("It pulls against an iron copy of its own hand. Now it has a weight, and does not know where to put it."));
        Begin(Mode.Tear, "Tear", .1f);
    }

    // ---- third act -------------------------------------------------------------------------------------------------------------
    /// <summary>A shadow walks where the hero was a moment ago.</summary>
    private void Stalk(float t)
    {
        Yaw = Pi;
        Play("Loom", .2f);
        if (_past.Count == 0) return;
        var at = _past.Peek();
        _spot.Visible = true;
        _spot.GlobalPosition = at + Up(.03f);
        _spot.Scale = Vector3.One * 1.5f;
        if (!HeroAlive || t < 2.6f) return;
        _aim = at;
        Begin(Mode.Commit, "Grab", .15f);
        Sfx.Play("wet_settle", _aim, 4f, .7f);
    }

    private void Commit(float t, BeneathTheLand house)
    {
        _spot.Visible = _ring.Visible = true;
        _spot.GlobalPosition = _aim + Up(.03f);
        _spot.Scale = Vector3.One * 1.9f;
        _ring.GlobalPosition = _aim + Up(.05f);
        _ring.Scale = Vector3.One * Lerp(4f, 1.9f, Clamp(t / GrabAt, 0f, 1f));
        bool here = Flat(_aim - house.PrintStep.GlobalPosition).Length() < 1.4f;
        if (t < GrabAt) return;
        _spot.Visible = _ring.Visible = false;
        if (here && house.PrintStep.Kept)
        {
            _aim = house.PrintStep.GlobalPosition;
            Begin(Mode.Slam, "Slam", .1f);
            return;
        }
        _claws = .8f;
        Sfx.Play("borrower_grab", _aim, 2f);
        for (int i = 0; i < 5; i++) Fx.Dust(GetParent(), _aim + Radial(i * Tau / 5f), 1f);
        if (Smite(_aim + Up(.7f), 1.95f, 9f) == Blow.Landed) _missed = 0;
        else if (++_missed % 5 == 4) DungeonDirector.Hud(this)?.Whisper("It reaches for where you have been. Wait on the wet stone until its shadow stops, and then leave.");
        Begin(Mode.Stalk, "Loom", .5f);
    }

    public override void _ExitTree() => Hide_();
}
