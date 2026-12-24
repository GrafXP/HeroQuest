using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Mill;

/// <summary>
/// The third warden stands on an island, laced to his gates by a harness. He strikes left and right with two oars, then
/// foam shows where the flood is going to run; it breaks at the three piers. While the water runs off, the vanes behind
/// the piers can be struck: his harness locks for ten seconds, and turns its front to that pier. The knot is on his back,
/// where nothing gets but an axe on its way home. Unlaced he falls onto the shore, and a blade reaches the clasps. After
/// the first clasp the flood comes twice, and for the last one there are two straps, and only the vane behind him still
/// turns. Timings come from art/blender/build_mill_creatures.py.
/// </summary>
public partial class Ferryman : Boss
{
    public enum Mode { Asleep, Rise, Rest, RowLeft, RowRight, Foam, Flood, Ebb, Strain, Leap, Dumped, Flinch, Return, Release, Tend }

    /// <summary>Seconds the harness stays locked, and seconds he lies on the shore.</summary>
    [Export] public float Locked = 10f;
    [Export] public float Lying = 6f;
    /// <summary>The fight is long over: he stands at his wheel.</summary>
    public bool Relieved;

    private const float RiseLength = 60f / 30f, RowLength = 40f / 30f, RowHit = 24f / 30f, FoamLength = 1.5f, EbbLength = 6.5f, LeapLength = .8f, FlinchLength = 24f / 30f, ReturnLength = 1f;
    private const float OarReach = 12.6f, Fan = .9f, Shore = 9.8f;

    public Mode Current { get; private set; } = Mode.Asleep;
    public string Doing => Current.ToString();
    public bool Exposed => Current == Mode.Dumped;
    /// <summary>Straps that still hold him.</summary>
    public int Straps { get; private set; } = 1;
    private int Broken => MaxHealth - Health;

    public override string Title => "The Ferryman";
    public override string Epithet => "Third of the Wardens";
    public override string Theme => "ferryman";
    public override (string, string) Farewell => ("The Gates Stand Open", "He takes the sixth coat from the boat, and lays it over the axle where it leaks.");
    public override bool Asleep => Current == Mode.Asleep || Relieved;
    public override bool Waking => Current == Mode.Rise;
    public override int Stage => Broken;
    public override Vector3 LockPoint => IsInsideTree() ? Bone("Chest") + Up(.5f) : GlobalPosition + Up(2.6f);
    public override Vector3 HealthBarPoint => GlobalPosition + Up(5f);
    public override float DeathTime => 5.4f;
    public override bool CanLock => base.CanLock && !Relieved;
    protected override string[] LoopingClips => Loops;
    private static readonly string[] Loops = { "Idle", "Strain", "Dumped", "Sleep", "Tend" };

    private readonly MeshInstance3D[] _straps = new MeshInstance3D[2], _clasps = new MeshInstance3D[3];
    private MeshInstance3D _fan, _wave;
    private ShaderMaterial _foam;
    private float _wait = 1f, _front, _aim, _turnTo;
    private int _round, _floods, _missed;
    private bool _struck, _sounded, _loose;
    private Vector3 _from, _to;

    private DrownedMill House => DrownedMill.Any(this) as DrownedMill;
    private Vector3 Center => Relieved ? GlobalPosition : Floor;

    public override void _Ready()
    {
        base._Ready();
        for (int i = 0; i < 2; i++) _straps[i] = Visual.FindChild($"FerryStrap{i}", true, false) as MeshInstance3D;
        for (int i = 0; i < 3; i++) _clasps[i] = Visual.FindChild($"FerryClasp{i}", true, false) as MeshInstance3D;
        if (_straps[1] != null) _straps[1].Visible = false;
        _foam = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/foamfan.gdshader") };
        AddChild(_fan = new MeshInstance3D { Name = "Fan", TopLevel = true, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, Mesh = Sector(DrownedMill.Isle, DrownedMill.Ring - .2f), MaterialOverride = _foam });
        AddChild(_wave = new MeshInstance3D { Name = "Wave", TopLevel = true, Visible = false, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, Mesh = Crest(), MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/floodcrest.gdshader") } });
        Play("Sleep", 0f);
        if (Relieved) Callable.From(Pose).CallDeferred();
    }

    /// <summary>A flat part of a ring around +X. U runs outwards in metres, V from one edge to the other.</summary>
    private static ArrayMesh Sector(float r0, float r1)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        const int n = 28;
        for (int i = 0; i < n; i++)
        {
            float a = Lerp(-Fan, Fan, i / (float)n), b = Lerp(-Fan, Fan, (i + 1f) / n);
            foreach (var (t, r) in new[] { (a, r0), (a, r1), (b, r1), (a, r0), (b, r1), (b, r0) })
            {
                tool.SetUV(new Vector2(r, (t + Fan) / (2f * Fan)));
                tool.AddVertex(Radial(t) * r);
            }
        }
        return tool.Commit();
    }

    /// <summary>The front of the flood, one metre from the middle: scaled up it travels outwards.</summary>
    private static ArrayMesh Crest()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        const int n = 40;
        // Distance and height, over its back from the foot in front to the foot behind.
        var back = new[] { (1.05f, 0f), (1.075f, .3f), (1.08f, .62f), (1.055f, .88f), (1.01f, .96f), (.975f, .76f), (.94f, .4f), (.88f, 0f) };
        for (int i = 0; i < n; i++)
            for (int j = 0; j < back.Length - 1; j++)
                foreach (var (di, dj) in new[] { (0, 0), (1, 0), (1, 1), (0, 0), (1, 1), (0, 1) })
                {
                    float u = (i + di) / (float)n, taper = SmoothStep(0f, .08f, u) * SmoothStep(0f, .08f, 1f - u);
                    var (r, y) = back[j + dj];
                    tool.SetUV(new Vector2(u, (j + dj) / (back.Length - 1f)));
                    tool.AddVertex(Radial(Lerp(-Fan, Fan, u)) * r + Up(y * taper));
                }
        tool.GenerateNormals();
        return tool.Commit();
    }

    /// <summary>How the hero finds him on a later visit.</summary>
    private void Pose()
    {
        Enter(Mode.Tend);
        foreach (string group in new[] { "enemies", "lockable", "hittable", "boss" }) RemoveFromGroup(group);
        Health = 0;
        (CollisionLayer, CollisionMask) = (Layers.World, 0);
        foreach (var part in _straps.Concat(_clasps)) if (part != null) part.Visible = false;
        Play("Tend", 0f);
    }

    private void Enter(Mode mode)
    {
        Current = mode;
        StateTime = 0f;
        (_struck, _sounded) = (false, false);
    }

    private void Act(Mode mode, string clip, float blend = .14f, float speed = 1f)
    {
        Enter(mode);
        Play(clip, blend, true, speed);
    }

    public override void Provoke()
    {
        if (Current != Mode.Asleep || Relieved) return;
        Act(Mode.Rise, "Rise", 0f);
        Say("verger_wake", 0f, .6f);
    }

    private void Halt(float seconds)
    {
        _wait = seconds;
        Enter(Mode.Rest);
    }

    // ---- what the court asks ----------------------------------------------------------------------------------------
    /// <summary>Whether this vane would turn now: only while water runs off, and for the last clasp only the one behind him.</summary>
    public bool Takes(int pier) => !Fallen && Current == Mode.Ebb && (Broken < 2 || pier == Behind);

    /// <summary>The pier he turns his back to.</summary>
    public int Behind => Enumerable.Range(0, DrownedMill.Piers).OrderByDescending(i => Abs(AngleDifference(Atan2(Facing.Z, Facing.X), DrownedMill.PierTurn(i)))).First();

    /// <summary>A vane has been struck: the wheel under him turns, and his harness locks.</summary>
    public void Brace(int pier)
    {
        if (Current != Mode.Ebb) return;
        _turnTo = DrownedMill.PierTurn(pier);
        Act(Mode.Strain, "Strain", .2f);
        Say("ferry_strain", 2f);
        Sfx.Play("vane_turn", GlobalPosition, 3f, .6f);
        DungeonDirector.Rumble(this, .1f, 30f);
        _missed = 0;
        if (_loose) Leap();
    }

    // ---- the fight ---------------------------------------------------------------------------------------------------
    protected override void Think(float dt)
    {
        float t = StateTime;
        Velocity = Vector3.Zero;
        switch (Current)
        {
            case Mode.Asleep: break;
            case Mode.Rise:
                Face(ToHero, dt, t > .8f ? 2f : 0f);
                if (!_sounded && t > 1.2f) { _sounded = true; Hero?.Rumble(.2f); Sfx.Play("water_rise", GlobalPosition, 3f, .7f); }
                if (t > RiseLength) Halt(1.2f);
                break;
            case Mode.Rest:
                Play("Idle", .25f);
                if (HeroAlive) Face(ToHero, dt, 2.4f);
                if (HeroAlive && t > _wait) Row(_round % 2 == 0);
                break;
            case Mode.RowLeft: Oar(t, true, dt); break;
            case Mode.RowRight: Oar(t, false, dt); break;
            case Mode.Foam:
                // Where it is going to run was decided when the oars went up.
                _foam.SetShaderParameter("rise", Clamp(t / FoamLength, 0f, 1f));
                if (t < FoamLength) break;
                Act(Mode.Flood, "Flood", .06f);
                Say("ferry_flood", 4f);
                _front = DrownedMill.Isle;
                _wave.Visible = true;
                break;
            case Mode.Flood: Flood(t, dt); break;
            case Mode.Ebb:
                Play("Idle", .3f);
                if (HeroAlive && Broken < 2) Face(ToHero, dt, .8f);
                _foam.SetShaderParameter("rise", 1f - Clamp(t / EbbLength, 0f, 1f));
                if (t < EbbLength) break;
                _fan.Visible = false;
                if (++_missed == 2) DungeonDirector.Hud(this)?.Whisper(Broken < 2 ? "While the water runs off, the vanes behind the piers can be struck." : "The nearer vanes are jammed. The one behind him still turns.");
                Halt(.8f);
                break;
            case Mode.Strain:
                _fan.Visible = false;
                Play("Strain", .2f);
                Yaw = LerpAngle(Yaw, Atan2(-Cos(_turnTo), -Sin(_turnTo)), 1f - Exp(-3f * dt));
                if (t > Locked) { Say("ferry_strain", 0f, 1.15f); Halt(1f); }
                break;
            case Mode.Leap:
                float k = Clamp(t / LeapLength, 0f, 1f);
                GlobalPosition = _from.Lerp(_to, k) + Up(1.7f * Sin(k * Pi));
                if (k < 1f) break;
                GlobalPosition = _to;
                Act(Mode.Dumped, "Dumped", .08f);
                Fx.Dust(GetParent(), GlobalPosition, 2.4f);
                Sfx.Play("slam", GlobalPosition, 0f, .8f);
                Hero?.Rumble(.2f);
                break;
            case Mode.Dumped:
                Play("Dumped", .1f);
                if (t > Lying) Home_();
                break;
            case Mode.Flinch:
                if (t > FlinchLength) Home_();
                break;
            case Mode.Return:
                float back = Clamp(t / ReturnLength, 0f, 1f);
                GlobalPosition = _from.Lerp(_to, back) + Up(2f * Sin(back * Pi));
                if (back < 1f) break;
                GlobalPosition = _to;
                Fx.Dust(GetParent(), GlobalPosition, 1.8f);
                Sfx.Play("borrun_step", GlobalPosition, 0f, .9f);
                Halt(1.4f);
                break;
            case Mode.Release:
                if (_eye != null) Face(Flat(_eye.GlobalPosition - GlobalPosition), dt, 2f);
                if (t < 4.6f) break;
                LookBack();
                Enter(Mode.Tend);
                CollisionLayer = Layers.World;
                break;
            case Mode.Tend: Play("Tend", .5f); break;
        }
    }

    private void Row(bool left)
    {
        Act(left ? Mode.RowLeft : Mode.RowRight, left ? "RowLeft" : "RowRight");
        Say("ferry_oar", 0f, left ? 1f : .92f);
    }

    /// <summary>One oar comes down over half of what lies before him. The other half stays dry.</summary>
    private void Oar(float t, bool left, float dt)
    {
        if (t < .4f && HeroAlive) Face(ToHero, dt, 5f);
        if (!_struck && t > RowHit)
        {
            _struck = true;
            Sfx.Play("slam", GlobalPosition + Facing * 7f, -2f, 1.05f);
            Hero?.Rumble(.14f);
            var side = Facing.Cross(Vector3.Up) * (left ? -1f : 1f);
            for (int i = 1; i < 4; i++) Fx.Dust(GetParent(), GlobalPosition + (Facing * .8f + side * .5f).Normalized() * (3f * i + 1.5f), 1.4f);
            if (HeroAlive)
            {
                var to = ToHero;
                float turn = AngleDifference(Atan2(Facing.Z, Facing.X), Atan2(to.Z, to.X)) * (left ? -1f : 1f);
                if (to.Length() < OarReach && turn is > -.12f and < 1.25f) Smite(Hero.GlobalPosition + Up(.8f), 1f, 8f, side);
            }
        }
        if (t < RowLength) return;
        // Left and right, and then the water.
        if (left == (_round % 2 == 0)) { Row(!left); return; }
        _round++;
        _floods = 0;
        Gather();
    }

    private void Gather()
    {
        Act(Mode.Foam, "Foam", .15f);
        Say("ferry_foam");
        var to = HeroAlive ? ToHero : Facing;
        _aim = Atan2(to.Z, to.X);
        Yaw = Atan2(-to.X, -to.Z);
        _fan.GlobalTransform = new Transform3D(new Basis(Vector3.Up, -_aim), Center + Up(.04f));
        _fan.Visible = true;
    }

    private void Flood(float t, float dt)
    {
        _front += 11.5f * dt;
        _wave.GlobalTransform = new Transform3D(new Basis(Vector3.Up, -_aim).Scaled(new Vector3(_front, 1.35f, _front)), Center);
        if (!_struck && HeroAlive)
        {
            var off = Flat(Hero.GlobalPosition - Center);
            if (Abs(off.Length() - _front) < .8f && Abs(AngleDifference(_aim, Atan2(off.Z, off.X))) < Fan && !DrownedMill.OnPier(Hero.GlobalPosition))
                _struck = Smite(Hero.GlobalPosition + Up(.5f), 1.1f, 11f, off.Normalized()) != Blow.Missed || Hero.GlobalPosition.Y > Center.Y + 1.2f;
        }
        if (_front < DrownedMill.Ring) return;
        _wave.Visible = false;
        for (int i = -2; i <= 2; i++) VaultKit.Shatter(GetParent(), Center + Radial(_aim + i * .35f) * (DrownedMill.Ring - .6f) + Up(.6f), new Color("cfe3da"), 12, 5f);
        // After the first clasp a second flood follows at once, to where the hero is now.
        if (Broken > 0 && ++_floods < 2) { Gather(); return; }
        Enter(Mode.Ebb);
    }

    private void Leap()
    {
        _loose = true;
        var way = HeroAlive ? ToHero.Normalized() : Facing;
        // Onto the shore on the side of the hero, but beside a pier rather than into it.
        for (int i = 0; i < DrownedMill.Piers; i++)
        {
            float off = AngleDifference(DrownedMill.PierTurn(i), Atan2(way.Z, way.X));
            if (Abs(off) < .36f) way = Radial(DrownedMill.PierTurn(i) + (off < 0f ? -.36f : .36f));
        }
        (_from, _to) = (GlobalPosition, Center + way * Shore);
        Yaw = Atan2(-way.X, -way.Z);
        Act(Mode.Leap, "Leap", .08f);
        Say("ferry_hurt", 2f, .85f);
    }

    private void Home_()
    {
        (_from, _to) = (GlobalPosition, Center);
        Act(Mode.Return, "Return", .1f);
    }

    public override bool TakeHit(in HitInfo hit)
    {
        if (Fallen || Relieved || Current is Mode.Asleep or Mode.Rise or Mode.Release or Mode.Flinch or Mode.Leap or Mode.Return) return false;
        if (Current == Mode.Dumped)
        {
            if (hit.Ranged && !hit.Returning) { Glance(hit, "It glances off the oilskin. The clasp wants a blade in the hand."); return false; }
            var clasp = _clasps[Broken];
            if (clasp != null) clasp.Visible = false;
            VaultKit.Shatter(GetParent(), LockPoint, new Color("ffd572"), 26, 6f, true);
            Sfx.Play("curfew_crack", LockPoint, 0f, 1.05f);
            Hero?.Rumble(.26f);
            _loose = false;
            if (Hurt(1, true, 4.2f)) { Die(); return true; }
            Straps = Broken == 2 ? 2 : 1;
            _straps[0].Visible = true;
            if (Straps == 2 && _straps[1] != null) _straps[1].Visible = true;
            Act(Mode.Flinch, "Flinch", .05f);
            Say("ferry_hurt", 2f);
            if (Broken == 2) DungeonDirector.Hud(this)?.Whisper("He pulls a second strap across his back, and two of the vanes grind to a halt.");
            return true;
        }
        // The knot is on his back. A blade that comes home from beyond him finds it.
        if (Current == Mode.Strain && hit.Through(this))
        {
            Straps--;
            var strap = _straps[Straps];
            if (strap != null) strap.Visible = false;
            Sfx.Play("rope_cut", LockPoint, 2f);
            VaultKit.Shatter(GetParent(), Bone("Chest") - Facing * .8f, new Color("8a6a42"), 20, 5f);
            if (Straps > 0) { DungeonDirector.Hud(this)?.Whisper("One strap has gone. The other still holds."); StateTime = Min(StateTime, Locked - 7f); return true; }
            Leap();
            return true;
        }
        Glance(hit, Current == Mode.Strain ? "The coat turns every blow from the front. The harness is laced behind, and only what comes home gets there." : "The coat hangs like a sail before him. Nothing gets through as long as he can turn.", "verger_guard");
        return false;
    }

    private void Die()
    {
        _fan.Visible = _wave.Visible = false;
        Act(Mode.Release, "Release", .12f);
        Say("ferry_hurt", 2f, .7f);
        foreach (var strap in _straps) if (strap != null) strap.Visible = false;
        Callable.From(Witness).CallDeferred();
    }

    private Camera3D _eye;

    /// <summary>For this one moment the picture shows the warden from the front, wherever the hero is.</summary>
    private void Witness()
    {
        AddChild(_eye = new Camera3D { TopLevel = true, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, Fov = 52f, Near = .1f, Far = 200f });
        var out_ = Flat(GlobalPosition - Center).Normalized();
        var side = out_.Cross(Vector3.Up);
        _eye.LookAtFromPosition(GlobalPosition + side * 5.6f - out_ * 4.2f + Up(2.6f), GlobalPosition + Up(2.2f), Vector3.Up);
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
