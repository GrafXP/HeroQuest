using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Monastery;

/// <summary>
/// The first warden, bent under a yoke that carries two bowls. Nothing from below reaches the three clasps on it. The
/// Bearer sweeps the bowls around, draws a loud breath, and plants one bowl where the hero stood at that moment. If
/// that was a wing plate, the bowl weighs it down for eight seconds: the vent blows, and whoever rides it can plunge
/// onto the next clasp. For the last one the wind comes up one plate further on. In the end the Bearer catches the
/// roof, and stays. Timings come from art/blender/build_monastery_creatures.py.
/// </summary>
public partial class Bearer : Boss
{
    public enum Mode { Asleep, Rise, Stalk, Windup, Sweep, Settle, Inhale, Plant, Strain, Stuck, Heave, Stomp, Flinch, Catch, Hold }

    [Export] public float WalkSpeed = 1.05f;
    /// <summary>Seconds that the bowl holds a wing plate down.</summary>
    [Export] public float Opening = 8f;
    /// <summary>The fight is long over: it stands in its place and holds the roof.</summary>
    public bool Relieved;

    private const float RiseLength = 64f / 30f, WindupLength = 27f / 30f, SweepLength = 1.45f, SettleLength = 20f / 30f, InhaleLength = 1.4f, HeaveLength = 26f / 30f, StompHit = 17f / 30f, StompLength = 38f / 30f, FlinchLength = 22f / 30f, WalkAnimSpeed = .95f;
    /// <summary>Scale of a bowl, and metres from its foot to its hook.</summary>
    private const float Size = .8f, Hook = 2.55f * Size, Slack = .55f;

    public Mode Current { get; private set; } = Mode.Asleep;
    public string Doing => Current.ToString();
    /// <summary>Wing plate the bowl lies on, or -1, and the vent that blows for it.</summary>
    public int Wing { get; private set; } = -1;
    public int Vent { get; private set; } = -1;
    /// <summary>Where the bowl is going to land.</summary>
    public Vector3 Target { get; private set; }
    public bool Exposed => Current == Mode.Strain;
    private int Broken => MaxHealth - Health;

    public override string Title => "The Bearer";
    public override string Epithet => "First of the Wardens";
    public override string Theme => "bearer";
    public override (string, string) Farewell => ("The Bearer Stays", "Somebody has to hold up the roof. The way to the table is free.");
    public override bool Asleep => Current == Mode.Asleep || Relieved;
    public override bool Waking => Current == Mode.Rise;
    public override int Stage => Broken;
    public override Vector3 LockPoint => Exposed && Broken < 3 ? Bone($"Clasp{Broken}") + Up(.1f) : GlobalPosition + Up(2.4f);
    public override Vector3 HealthBarPoint => GlobalPosition + Up(5f);
    public override float DeathTime => 6.2f;
    public override bool CanLock => base.CanLock && !Relieved;
    protected override string[] LoopingClips => Loops;
    private static readonly string[] Loops = { "Idle", "Walk", "Sleep", "Spin", "Strain", "Hold" };

    /// <summary>One of the two bowls, on its chain from an end of the yoke.</summary>
    private sealed class Bowl
    {
        public Node3D Model;
        public MeshInstance3D Line;
        public string Tip;
        public Vector3 At, Speed;
        public bool Fallen;
    }

    private readonly Bowl[] _bowls = new Bowl[2];
    private readonly BearerClasp[] _clasps = new BearerClasp[3];
    private MeshInstance3D _shade;
    private Node3D _yoke, _keystone;
    private float _rest = 1f, _near, _from, _drop, _keyHeight;
    private int _sweeps, _missed;
    private bool _done, _sounded, _ribbon, _hitOnce;
    private Vector3 _slide;
    private Footfall _gait;

    private Monastery House => Monastery.Any(this) as Monastery;
    /// <summary>The middle of the floor. On a later visit there is no lair any more, only the warden in its middle.</summary>
    private Vector3 Center => Relieved ? GlobalPosition : Floor;

    public override void _Ready()
    {
        base._Ready();
        _yoke = Visual.FindChild("BearerYoke", true, false) as Node3D;
        for (int i = 0; i < 2; i++)
        {
            var bowl = _bowls[i] = new Bowl { Model = FallingBowl.Model(Size), Line = FallingBowl.Line(), Tip = i == 0 ? "TipR" : "TipL" };
            foreach (var node in new Node3D[] { bowl.Model, bowl.Line })
            {
                (node.TopLevel, node.PhysicsInterpolationMode) = (true, PhysicsInterpolationModeEnum.Off);
                AddChild(node);
            }
        }
        for (int i = 0; i < 3; i++) AddChild(_clasps[i] = new BearerClasp { Name = $"Clasp{i + 1}", Bearer = this });
        AddChild(_shade = FallingBowl.Shade(1.3f));
        _shade.TopLevel = true;
        _shade.Visible = false;
        AddChild(_keystone = Keystone());
        _keystone.TopLevel = true;
        Play("Sleep", 0f);
        if (Relieved) Callable.From(Pose).CallDeferred();
        else Callable.From(() => { _keyHeight = 16.6f; Hang(0f, true); }).CallDeferred();
    }

    /// <summary>How the hero finds it on a later visit.</summary>
    private void Pose()
    {
        Enter(Mode.Hold);
        foreach (string group in new[] { "enemies", "lockable", "hittable", "boss" }) RemoveFromGroup(group);
        Health = 0;
        (CollisionLayer, CollisionMask) = (Layers.World, 0);
        Play("Hold", 0f);
        if (_yoke != null) _yoke.Visible = false;
        foreach (var clasp in _clasps) clasp.Part();
        for (int i = 0; i < 2; i++)
        {
            (_bowls[i].Fallen, _bowls[i].Line.Visible) = (true, false);
            _bowls[i].Model.GlobalPosition = Center + new Vector3(i == 0 ? 5.4f : -5.2f, 0f, i == 0 ? 2.4f : -1.8f);
            _bowls[i].Model.Rotation = new Vector3(.18f, i, 0);
        }
        _keyHeight = HoldHeight;
    }

    private const float HoldHeight = 5.05f;

    /// <summary>The stone in the middle of the dome. It comes down when the yoke breaks.</summary>
    private static Node3D Keystone()
    {
        var paint = new Painter(92);
        for (int i = 0; i < 14; i++)
        {
            float a = i * Tau / 14f;
            paint.Block(Radial(a) * 2.35f, new Vector3(1.5f, 1.1f, 1.1f), Mason.Pale * paint.Range(.72f, .95f), -a, rough: .05f);
            if (i % 3 == 0) paint.Beam(Radial(a) * 2.4f + Up(.7f), Radial(a + .1f) * paint.Range(3.4f, 4.2f) + Up(paint.Range(.8f, 1.6f)), .4f, .42f, Mason.Tar);
        }
        paint.Shaft(Up(.05f), Up(1f), 1.75f, 1.75f, Mason.Slate, 20);
        paint.Shaft(Up(-.22f), Up(.06f), 1.1f, 1.5f, Mason.Copper, 20);
        var stone = new Node3D { Name = "Keystone", PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        stone.AddChild(new MeshInstance3D { Mesh = paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") }), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided });
        return stone;
    }

    private void Enter(Mode mode)
    {
        Current = mode;
        StateTime = 0f;
        _done = _sounded = _hitOnce = false;
    }

    private void Act(Mode mode, string clip, float blend = .14f, float speed = 1f)
    {
        Enter(mode);
        Play(clip, blend, true, speed);
    }

    private void Rest(float seconds)
    {
        _rest = seconds;
        Enter(Mode.Stalk);
    }

    public override void Provoke()
    {
        if (Current != Mode.Asleep || Relieved) return;
        Act(Mode.Rise, "Rise", 0f);
        Say("verger_wake", 0f, .72f);
    }

    protected override void Think(float dt)
    {
        if (Clip == "Walk" && _gait.Lands(Clip, ClipPhase)) Sfx.Play("borrun_step", GlobalPosition, -5f, 1.1f);
        float t = StateTime;
        switch (Current)
        {
            case Mode.Asleep: Velocity = Vector3.Zero; break;
            case Mode.Rise:
                Velocity = Vector3.Zero;
                Face(ToHero, dt, t > .6f ? 2f : 0f);
                if (!_sounded && t > 1.3f) { _sounded = true; Hero?.Rumble(.16f); Sfx.Play("gong_great", GlobalPosition + Up(3f), -7f, .8f); }
                if (t > RiseLength) Rest(.6f);
                break;
            case Mode.Stalk: Stalk(dt); break;
            case Mode.Windup:
                Steer(Vector3.Zero, 0f, dt);
                Yaw -= .55f * dt * (_sweeps % 2 == 0 ? 1f : -1f);
                if (t > WindupLength) { Act(Mode.Sweep, "Spin", .1f); Say("verger_swing", 3f, .6f); }
                break;
            case Mode.Sweep: Sweep(t, dt); break;
            case Mode.Settle:
                Steer(Vector3.Zero, 0f, dt);
                if (t < SettleLength) break;
                if (_sweeps < (Broken > 0 ? 2 : 1)) { Act(Mode.Windup, "Windup"); break; }
                Inhale();
                break;
            case Mode.Inhale:
                Steer(Vector3.Zero, 0f, dt);
                SideOn(dt, 5f);
                Darken(t / InhaleLength);
                if (Vent >= 0 && !_ribbon && t > .35f) { _ribbon = true; House?.Ribbon(Vent); }
                if (!_sounded && t > .9f && Vent >= 0) { _sounded = true; House?.Ribbon(Vent); }
                if (t < InhaleLength) break;
                Act(Mode.Plant, "Plant", .06f);
                _drop = 0f;
                Say("verger_swing", 2f, .7f);
                break;
            case Mode.Plant:
                SideOn(dt, 7f);
                Darken(1f);
                break;       // Hang tells when the bowl has landed
            case Mode.Strain:
                Steer(Vector3.Zero, 0f, dt);
                Play("Strain", .2f);
                if (t > Opening) LetGo();
                break;
            case Mode.Stuck:
                Steer(Vector3.Zero, 0f, dt);
                Play("Strain", .2f);
                if (t > 1.7f) LetGo();
                break;
            case Mode.Heave:
                Steer(Vector3.Zero, 0f, dt);
                if (t > HeaveLength) Rest(Broken == 0 ? 1.5f : 1f);
                break;
            case Mode.Flinch:
                Steer(Vector3.Zero, 0f, dt);
                if (t > FlinchLength) LetGo();
                break;
            case Mode.Stomp:
                Steer(Vector3.Zero, 0f, dt);
                if (!_done && t > StompHit)
                {
                    _done = true;
                    Wave(GlobalPosition, 7.5f, 9f);
                    Fx.Dust(GetParent(), GlobalPosition, 2f);
                    Sfx.Play("borrun_stomp", GlobalPosition, -2f, 1.1f);
                    Hero?.Rumble(.2f);
                }
                if (t > StompLength) Rest(.4f);
                break;
            case Mode.Catch: End(t, dt); break;
            case Mode.Hold: Velocity = Vector3.Zero; Play("Hold", .3f); break;
        }
    }

    private void Stalk(float dt)
    {
        var to = ToHero;
        Face(to, dt, 1.7f);
        // It stays near the middle: from there the yoke reaches every plate.
        var off = Flat(GlobalPosition - Center);
        var way = off.Length() > 1.9f ? -off : to.Length() > 3.4f ? to : Vector3.Zero;
        Steer(way, HeroAlive ? WalkSpeed : 0f, dt, 5f);
        float pace = Flat(Velocity).Length() / WalkAnimSpeed;
        if (pace > .2f) Play("Walk", .25f, false, pace);
        else Play("Idle", .3f);
        _near = HeroAlive && to.Length() < 2.7f ? _near + dt : 0f;
        if (!HeroAlive) return;
        if (_near > 1.5f) { _near = 0f; Act(Mode.Stomp, "Stomp"); return; }
        if ((_rest -= dt) > 0f) return;
        _sweeps = 0;
        Act(Mode.Windup, "Windup");
        Say("verger_hurt", -6f, .6f);
    }

    /// <summary>All the way around, with both bowls flying out. The way back turns the other way.</summary>
    private void Sweep(float t, float dt)
    {
        Steer(Vector3.Zero, 0f, dt);
        float turn = _sweeps % 2 == 0 ? 1f : -1f, k = Clamp(t / SweepLength, 0f, 1f);
        Yaw += turn * dt * 7.6f * Sin(Pi * Min(1f, .12f + k * .88f));
        if (!_hitOnce && k is > .08f and < .92f)
            foreach (var bowl in _bowls)
            {
                var way = Flat(bowl.At - GlobalPosition).Normalized().Cross(Vector3.Down) * turn;
                if (Smite(bowl.At + Up(.55f), 1.55f, 9f, way) == Blow.Missed) continue;
                _hitOnce = true;
                break;
            }
        if (t < SweepLength) return;
        _sweeps++;
        Act(Mode.Settle, "Settle", .16f);
    }

    /// <summary>The place is chosen now, and does not change any more.</summary>
    private void Inhale()
    {
        Act(Mode.Inhale, "Inhale", .2f);
        Sfx.Play("borrun_inhale", GlobalPosition + Up(3f), 3f, .8f);
        _ribbon = false;
        var at = Hero?.GlobalPosition ?? GlobalPosition + Facing * 5f;
        Wing = House?.WingNear(at) ?? -1;
        var off = Flat(at - Center).LimitLength(11f);
        if (Flat(at - GlobalPosition).Length() < 2.2f) off = Flat(GlobalPosition - Center) + Flat(at - GlobalPosition + Facing * .01f).Normalized() * 2.4f;
        Target = Wing >= 0 ? Monastery.WingAt(Wing) + Up(.08f) : Center + off;
        Vent = Wing < 0 ? -1 : Broken >= 2 ? (Wing + 1) % 3 : Wing;
        _shade.GlobalPosition = Target + Up(Wing >= 0 ? .14f : .03f);
        _shade.Visible = true;
    }

    private void Darken(float k) => FallingBowl.Tint(_shade, .15f + .55f * Clamp(k, 0f, 1f));

    /// <summary>Turns its right shoulder, and the end of the yoke, towards the place.</summary>
    private void SideOn(float dt, float sharpness) => Face(Vector3.Up.Cross(Flat(Target - GlobalPosition).Normalized()), dt, sharpness);

    private void Landed()
    {
        _shade.Visible = false;
        Smite(Target + Up(.5f), 1.7f, 10f, Flat((Hero?.GlobalPosition ?? Target) - Target).Normalized());
        Fx.Dust(GetParent(), Target, 2.2f);
        Hero?.Rumble(.24f);
        Sfx.Play("gong_great", Target, 0f, .62f);
        if (Wing >= 0)
        {
            House?.Press(Wing, true, Vent);
            Enter(Mode.Strain);
            Play("Strain", .12f);
            _missed = 0;
            return;
        }
        Wave(Target, 5.5f, 8f);
        Enter(Mode.Stuck);
        Play("Strain", .12f);
        if (++_missed == 2) DungeonDirector.Hud(this)?.Whisper("The bowl falls where you stood when it drew its breath. Three studs light up under your boots, and the plates want five.");
    }

    private void LetGo()
    {
        if (Wing >= 0) House?.Press(Wing, false, Vent);
        Wing = Vent = -1;
        Act(Mode.Heave, "Heave");
        Say("verger_hurt", -4f, .65f);
    }

    public override bool TakeHit(in HitInfo hit)
    {
        if (Fallen || Relieved || Current is Mode.Asleep or Mode.Rise or Mode.Catch) return false;
        bool above = hit.Falling && Hero != null && Hero.GlobalPosition.Y > GlobalPosition.Y + 2.1f;
        if (Current == Mode.Strain && above)
        {
            var clasp = _clasps[Broken];
            VaultKit.Shatter(GetParent(), clasp.GlobalPosition, new Color("ffd572"), 26, 6f, true);
            VaultKit.Shatter(GetParent(), clasp.GlobalPosition, new Color("b83c2c"), 14, 5f);
            Sfx.Play("curfew_crack", clasp.GlobalPosition, 0f, 1.1f);
            Sfx.Play("bridge_fall", GlobalPosition + Up(3f), -2f, 1.3f);
            clasp.Part();
            Hero.Rumble(.26f);
            Hero.Launch(Flat(Hero.GlobalPosition - GlobalPosition + Facing * .4f).Normalized() * 5.5f + Up(5.5f));
            if (Hurt(1, true, 4.4f)) { Die(); return true; }
            Act(Mode.Flinch, "Flinch", .05f);
            Say("verger_hurt", 2f, .7f);
            if (Broken == 2) DungeonDirector.Hud(this)?.Whisper("The floor has cracked. Under it a pipe runs on, from each plate to the next one.");
            return true;
        }
        Glance(hit, "The chain rattles and holds. The clasps sit on top of the yoke, and nothing from below gets there.", "verger_guard");
        return false;
    }

    private void Die()
    {
        if (Wing >= 0) House?.Press(Wing, false, Vent);
        Act(Mode.Catch, "Catch", .1f);
        Say("verger_death", 2f, .7f);
        _slide = GlobalPosition;
        Callable.From(Witness).CallDeferred();
        if (_yoke != null) _yoke.Visible = false;
        for (int i = 0; i < 4; i++) VaultKit.Shatter(GetParent(), Bone(i % 2 == 0 ? "Clasp0" : i == 1 ? "TipL" : "TipR"), new Color("8a5a36"), 20, 5f);
        foreach (var bowl in _bowls) (bowl.Fallen, bowl.Line.Visible, bowl.Speed) = (true, false, Vector3.Zero);
    }

    /// <summary>For this one moment the picture shows the warden from the front, wherever the hero is.</summary>
    private void Witness()
    {
        var side = Flat((Hero?.GlobalPosition ?? Center + Vector3.Back) - Center).Normalized();
        if (side.LengthSquared() < .1f) side = Vector3.Back;
        var spot = Center + side.Rotated(Up(1f), .7f) * 10.6f + Up(2.6f);
        AddChild(_eye = new Camera3D { TopLevel = true, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, Fov = 58f, Near = .1f, Far = 200f });
        _eye.LookAtFromPosition(spot, Center + Up(4.3f), Vector3.Up);
        _eye.MakeCurrent();
    }

    private void LookBack()
    {
        if (_eye == null) return;
        if (_eye.Current) Hero?.GetNode<Player.CameraRig>("CameraRig").Camera.MakeCurrent();
        _eye.QueueFree();
        _eye = null;
    }

    private Camera3D _eye;

    /// <summary>The roof comes down, and is caught.</summary>
    private void End(float t, float dt)
    {
        Velocity = Vector3.Zero;
        GlobalPosition = _slide.Lerp(Center with { Y = _slide.Y }, SmoothStep(0f, .7f, t));
        const float falls = .85f, caught = 1.25f;
        if (!_sounded && t > falls - .5f) { _sounded = true; Sfx.Play("wall_break", Center + Up(15f), 2f, .7f); Hero?.Rumble(.2f); VaultKit.Shatter(GetParent(), Center + Up(15.5f), new Color("cfc7ae"), 40, 7f); }
        if (t > falls) _keyHeight = Lerp(16.6f, HoldHeight - .35f, Pow(Clamp((t - falls) / (caught - falls), 0f, 1f), 2f));
        if (t > caught)
        {
            if (!_done)
            {
                _done = true;
                Sfx.Play("curfew_crash", GlobalPosition + Up(4f), -2f, .9f);
                Hero?.Rumble(.4f);
                for (int i = 0; i < 6; i++) Fx.Dust(GetParent(), Center + Radial(i * Tau / 6f) * 2.6f, 2f);
            }
            _keyHeight = Lerp(HoldHeight - .35f, HoldHeight, SmoothStep(1.7f, 2.6f, t));
        }
        // It turns to the camera while everybody looks up.
        if (_eye != null) Face(Flat(_eye.GlobalPosition - GlobalPosition), dt, 3f);
        if (t < 4.4f) return;
        LookBack();
        Enter(Mode.Hold);
        CollisionLayer = Layers.World;
    }

    public override void _Process(double delta)
    {
        if (!IsInsideTree()) return;
        for (int i = 0; i < 3; i++)
        {
            if (!_clasps[i].Visible) continue;
            // They lie across the yoke, whichever way it leans.
            var along = (Bone("TipL") - Bone("TipR")).Normalized();
            var up = (Up(1f) - along * along.Y).Normalized();
            _clasps[i].GlobalTransform = new Transform3D(new Basis(along, up, along.Cross(up)), Bone($"Clasp{i}"));
        }
        if (_keyHeight > 0f) _keystone.GlobalTransform = new Transform3D(Basis.Identity, Center + Up(_keyHeight));
        Hang((float)delta, false);
    }

    /// <summary>Moves both bowls: they swing after the yoke, fly out in a sweep, and one of them is thrown.</summary>
    private void Hang(float dt, bool atOnce)
    {
        for (int i = 0; i < 2; i++)
        {
            var bowl = _bowls[i];
            if (bowl.Fallen)
            {
                if (Relieved) continue;
                // It drops where it is and tips over.
                bowl.Speed += Vector3.Down * 26f * dt;
                bowl.At += bowl.Speed * dt;
                if (bowl.At.Y < Center.Y)
                {
                    if (bowl.Speed.Y < -3f) Sfx.Play("gong_great", bowl.At, -6f, .8f);
                    (bowl.At.Y, bowl.Speed) = (Center.Y, Vector3.Zero);
                    bowl.Model.Rotation = new Vector3(.16f, i * 2f, .05f);
                }
                bowl.Model.GlobalPosition = bowl.At;
                continue;
            }
            var tip = Bone(bowl.Tip);
            bool thrown = i == 0 && Current is Mode.Inhale or Mode.Plant or Mode.Strain or Mode.Stuck or Mode.Flinch && i == 0;
            var rest = tip - Up(Slack + Hook);
            if (atOnce) (bowl.At, bowl.Speed) = (rest, Vector3.Zero);
            else if (thrown) Throw(bowl, rest, dt);
            else
            {
                var out_ = Flat(tip - GlobalPosition).Normalized();
                bool spin = Current is Mode.Sweep || Current == Mode.Windup && StateTime > WindupLength * .7f;
                if (spin) rest = (tip + out_ * 1.5f) with { Y = Center.Y + .35f };
                rest.Y = Max(rest.Y, Center.Y + .12f);
                // A little loose, so that it goes on after the shoulders have stopped.
                float hold = spin ? 130f : 30f, damp = spin ? 20f : 3.4f;
                bowl.Speed += ((rest - bowl.At) * hold - bowl.Speed * damp) * Min(dt, .03f);
                bowl.At += bowl.Speed * Min(dt, .03f);
                if (bowl.At.DistanceTo(rest) > 9f) (bowl.At, bowl.Speed) = (rest, Vector3.Zero);
            }
            var hook = bowl.At + Up(Hook);
            bowl.Model.GlobalPosition = bowl.At;
            // The chain pulls it straight.
            var pull = (tip - hook).LengthSquared() > .04f ? (tip - hook).Normalized() : Vector3.Up;
            var lean = thrown ? Vector3.Up : Vector3.Up.Lerp(pull.Y > .1f ? pull : Vector3.Up, .6f).Normalized();
            bowl.Model.GlobalBasis = new Basis(new Quaternion(Vector3.Up, lean)) * Basis.FromScale(Vector3.One * Size);
            hook = bowl.At + lean * Hook;
            float length = Max(.05f, hook.DistanceTo(tip));
            var dir = (tip - hook) / length;
            bowl.Line.GlobalTransform = new Transform3D(new Basis(new Quaternion(Vector3.Up, Abs(dir.Dot(Vector3.Down)) > .999f ? (dir + Vector3.Right * .01f).Normalized() : dir)) * Basis.FromScale(new Vector3(1f, length, 1f)), (hook + tip) / 2f);
        }
    }

    private void Throw(Bowl bowl, Vector3 rest, float dt)
    {
        if (Current == Mode.Inhale)
        {
            // Up in a wide arc, until it hangs over the mark.
            float k = SmoothStep(.1f, InhaleLength * .86f, StateTime);
            if (StateTime < .06f) _slide = bowl.At;
            bowl.At = _slide.Lerp(Target, k) + Up(Sin(k * Pi / 2f) * 6.4f);
            bowl.Speed = Vector3.Zero;
            return;
        }
        if (Current == Mode.Plant)
        {
            _drop += 70f * dt;
            bowl.At = (Target with { Y = Max(Target.Y, bowl.At.Y - _drop * dt) });
            if (bowl.At.Y > Target.Y + .01f || _done) return;
            _done = true;
            Callable.From(Landed).CallDeferred();
            return;
        }
        bowl.At = Target;
    }

    public override void _ExitTree()
    {
        LookBack();
        // The hero has fallen, and with the fight everything it held down.
        if (Wing >= 0 && !Relieved) House?.Press(Wing, false, Vent);
    }
}
