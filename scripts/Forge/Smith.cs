using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Forge;

/// <summary>
/// The fifth warden does not want to win. He shows something three times and looks whether it has been understood. For
/// every lesson an iron collar drops from his hammer:
///   0  make footing: he taps twice, lifts a heel, and the iron around his stone glows. An arrow lets snow fall on one
///      quarter; over the dull iron the hero gets to him while he leans on his hammer, and strikes its haft with the spear.
///   1  move the line: a low backswing, then a thrust along the floor to where the hero stood. If that hits the plate
///      that is lit, the middle cuff slides into line for a while. One throw through all three.
///   2  show the way down: he kneels and sets up his hammer. Four rings come down before its eye. The iron glows by turns
///      on the step and around it. One throw through all five.
/// At the last heart he lowers the hammer and waits. Timings come from art/blender/build_forge_creatures.py.
/// </summary>
public partial class Smith : Boss
{
    public enum Mode { Asleep, Rise, Rest, Flood, Lean, Shove, Thrust, Flinch, Halt, Cross, Plant, Kneel, Beat, Release }

    private const float RiseLength = 2f, FloodLength = 66f / 30f, Tap1 = 14f / 30f, Tap2 = 28f / 30f, SlamAt = 52f / 30f, ThrustLength = 2f, ThrustAim = 22f / 30f, ThrustAt = 36f / 30f, ShoveLength = 40f / 30f, ShoveAt = 17f / 30f,
        FlinchLength = 36f / 30f, HaltLength = 3f, PlantLength = 44f / 30f, BeatLength = 48f / 30f;
    /// <summary>Seconds the iron glows after the first lesson's blow, how long he leans, and how far and wide a thrust runs.</summary>
    public const float Glow = 9f, Reach = 15.5f, Wide = 1.05f, Line = 8f;

    public Mode Current { get; private set; } = Mode.Asleep;
    public string Doing => Current.ToString();
    public float StateTimeNow => StateTime;
    /// <summary>He kneels behind his hammer, and its eye can be seen.</summary>
    public bool Kneeling => Current is Mode.Kneel or Mode.Beat;
    private int Lost => MaxHealth - Health;

    public override string Title => "The Smith";
    public override string Epithet => "Fifth of the Wardens";
    public override string Theme => "smith";
    public override (string, string) Farewell => ("The Last Collar", "He catches the point with an open hand, and turns it to the ground.");
    public override bool Asleep => Current == Mode.Asleep;
    public override bool Waking => Current == Mode.Rise;
    public override int Stage => Lost;
    public override bool CanLock => base.CanLock && Current != Mode.Release;
    public override Vector3 LockPoint => IsInsideTree() ? Bone("Chest") + Up(.5f) : GlobalPosition + Up(2.4f);
    public override Vector3 HealthBarPoint => GlobalPosition + Up(4.4f);
    public override float DeathTime => 5.2f;
    protected override string[] LoopingClips => Loops;
    private static readonly string[] Loops = { "Idle", "Sleep", "Lean", "Planted", "Tend" };

    private ForgeInTheSnow House => DungeonDirector.Any(this) as ForgeInTheSnow;
    private MeshInstance3D[] _collars;
    private float _wait = 1f, _burn, _gone;
    private int _missed, _beats, _taps;
    private bool _struck, _toldSpear, _toldFar;
    private Vector3 _from, _aim, _to;
    private MeshInstance3D _stripe;
    private ShaderMaterial _stripeLook;

    public override void _Ready()
    {
        base._Ready();
        _collars = Enumerable.Range(0, 3).Select(i => (MeshInstance3D)Visual.FindChild($"SmithCollar{i}", true, false)).ToArray();
        _stripeLook = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/seam.gdshader") };
        AddChild(_stripe = new MeshInstance3D { TopLevel = true, Visible = false, MaterialOverride = _stripeLook, Mesh = Stripe(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off });
        Play("Sleep", 0f);
        Callable.From(() => House?.ClearCourt()).CallDeferred();
    }

    /// <summary>A strip along -Z that the seam runs down.</summary>
    private static ArrayMesh Stripe()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        const int n = 24;
        for (int i = 0; i < n; i++)
            foreach (var (di, dr) in new[] { (0, 0), (1, 0), (1, 1), (0, 0), (1, 1), (0, 1) })
            {
                float u = (i + di) / (float)n;
                tool.SetUV(new Vector2(u, dr));
                tool.AddVertex(new Vector3((dr - .5f) * 2f * Wide, 0, -Lerp(2.4f, Reach, u)));
            }
        return tool.Commit();
    }

    private void Enter(Mode mode)
    {
        Current = mode;
        StateTime = 0f;
        _struck = false;
        _taps = 0;
        _stripe.Visible = false;
    }

    private void Act(Mode mode, string clip, float blend = .14f)
    {
        Enter(mode);
        Play(clip, blend, true);
    }

    public override void Provoke()
    {
        if (Current != Mode.Asleep) return;
        Act(Mode.Rise, "Rise", .1f);
        Say("smith_hum");
    }

    private void Rest(float seconds)
    {
        _wait = seconds;
        Enter(Mode.Rest);
    }

    // ---- lessons -----------------------------------------------------------------------------------------------------
    /// <summary>A lesson has been understood: a collar drops.</summary>
    public void Lose()
    {
        if (Fallen || Current is Mode.Asleep or Mode.Release or Mode.Flinch) return;
        var collar = _collars[2 - Lost];
        var at = Bone("Hammer") + Up(1.1f);
        collar.Visible = false;
        Sfx.Play("collar_drop", at, 2f);
        VaultKit.Shatter(GetParent(), at, new Color("8a8796"), 20, 4f);
        Fx.Sparks(GetParent(), at, true);
        Hero?.Rumble(.25f);
        foreach (var patch in House.Quarters) patch.Chill();
        House.StepIron.Chill();
        House.FloorIron.Chill();
        House.InLine = 0f;
        House.Armed = -1;
        _missed = 0;
        if (Hurt(1, true, 3.6f)) { Act(Mode.Release, "Release", .15f); Say("smith_laugh"); return; }
        Act(Mode.Flinch, "Flinch", .05f);
        Say("smith_huff", 1f);
        DungeonDirector.Hud(this)?.Whisper(Lost == 1 ? "One collar. He nods, and points at the plates in the floor, and at the rings along the wall." : "Two collars. One leap, and he is at the far end, kneels, and sets up his hammer like a door frame.");
    }

    public override bool TakeHit(in HitInfo hit)
    {
        if (Fallen || Current is Mode.Asleep or Mode.Rise or Mode.Release) return false;
        if (Current == Mode.Lean && hit.Weapon == Player.WeaponId.Spear)
        {
            if (!hit.Ranged) { Lose(); return true; }
            if (!_toldFar) DungeonDirector.Hud(this)?.Whisper("He turns the haft aside, and the spear slides off. From this far it does not count. He wants to see you cross.");
            _toldFar = true;
            Fx.Sparks(GetParent(), hit.Point, false);
            Sfx.Play("clang", GlobalPosition + Up(1.6f), 0f, 1.2f);
            return false;
        }
        if (Current == Mode.Lean && !hit.Ranged && !_toldSpear)
        {
            _toldSpear = true;
            DungeonDirector.Hud(this)?.Whisper("He looks at the blade and shakes his head. It is the spear he wants to see.");
        }
        Glance(hit, "Every blow lands on the haft or on the leather. He does not want to be hurt, he wants to be understood.");
        return false;
    }

    /// <summary>Whether something would touch the hero.</summary>
    private bool Meets(Vector3 at, float radius)
    {
        if (!HeroAlive || Hero.Evading) return false;
        var feet = Hero.GlobalPosition;
        return new Vector3(feet.X, Clamp(at.Y, feet.Y + .2f, feet.Y + 1.6f), feet.Z).DistanceTo(at) <= radius;
    }

    /// <summary>A blow that never takes the last heart.</summary>
    private void Teach(Vector3 at, float radius, float push, Vector3 way)
    {
        if (!Meets(at, radius)) return;
        if (Hero.Hearts <= 1 && !Hero.Guards(at - way * 1.5f)) { Yield(); return; }
        Smite(at, radius, push, way);
    }

    /// <summary>Enough for now: he lowers the hammer, and begins this lesson again.</summary>
    private void Yield()
    {
        if (Current == Mode.Halt) return;
        bool knelt = Lost == 2;
        House.ClearCourtFor(knelt);
        Hero.Heal(3);
        Say("smith_hum", 0f, .9f);
        DungeonDirector.Hud(this)?.Whisper("He lowers the hammer. Get your breath back, says his hand. Once more, from the line.");
        if (knelt) { Act(Mode.Kneel, "Planted", .3f); _wait = 4f; _beats = 0; }
        else Act(Mode.Halt, "Halt");
    }

    // ---- the fight ---------------------------------------------------------------------------------------------------
    protected override void Think(float dt)
    {
        float t = StateTime;
        Velocity = Vector3.Zero;
        if (House is not { } house) return;
        Burn(dt, house);
        switch (Current)
        {
            case Mode.Asleep: break;
            case Mode.Rise:
                if (HeroAlive) Face(ToHero, dt, 3f);
                if (t > RiseLength) Rest(.8f);
                break;
            case Mode.Rest:
                Play("Idle", .25f);
                if (HeroAlive) Face(ToHero, dt, 4f);
                if (!HeroAlive || t < _wait) break;
                if (ToHero.Length() < 4f) { Act(Mode.Shove, "Shove"); Say("smith_huff"); break; }
                if (Lost == 0) { Act(Mode.Flood, "Flood"); break; }
                if (house.Armed < 0) house.Armed = Next(house);
                Act(Mode.Thrust, "Thrust");
                Say("smith_huff", -2f, .9f);
                break;
            case Mode.Flood:
                if (HeroAlive && t < Tap2) Face(ToHero, dt, 4f);
                if (_taps == 0 && t > Tap1 || _taps == 1 && t > Tap2)
                {
                    _taps++;
                    Sfx.Play("anvil_ring", GlobalPosition, 0f, .7f);
                    Hero?.Rumble(.06f);
                    if (_taps == 2) foreach (var patch in house.Quarters) patch.Heat(SlamAt - Tap2, Glow);
                }
                if (!_struck && t > SlamAt)
                {
                    _struck = true;
                    Sfx.Play("slam", GlobalPosition, 0f, .9f);
                    Sfx.Play("metal_pour", GlobalPosition, 0f, .8f);
                    Hero?.Rumble(.25f);
                }
                if (t > FloodLength) { Enter(Mode.Lean); Play("Lean", .2f); }
                break;
            case Mode.Lean:
                Play("Lean", .2f);
                if (t < Glow - (FloodLength - SlamAt) - .6f) break;
                if (++_missed % 2 == 0) DungeonDirector.Hud(this)?.Whisper("He leans on his hammer until the iron is dull. A feather on the wall lets snow fall on one quarter of it, and then there is a way to him.");
                Rest(1.4f);
                break;
            case Mode.Shove:
                if (HeroAlive && t < ShoveAt - .15f) Face(ToHero, dt, 8f);
                if (!_struck && t > ShoveAt)
                {
                    _struck = true;
                    Sfx.Play("swing_heavy", GlobalPosition + Up(1.4f));
                    Teach(GlobalPosition + Facing * 2.4f + Up(1f), 2.7f, 13f, ToHero.Normalized());
                }
                if (t > ShoveLength) Rest(.9f);
                break;
            case Mode.Thrust:
                if (HeroAlive && t < ThrustAim) { Face(ToHero, dt, 9f); _aim = Facing; }
                if (_taps == 0 && t > ThrustAim)
                {
                    // Here he has chosen where it goes: to where the hero stands now.
                    _taps = 1;
                    if (HeroAlive && ToHero.Length() > .2f) _aim = ToHero.Normalized();
                    _stripe.GlobalTransform = new Transform3D(Basis.LookingAt(_aim, Vector3.Up), GlobalPosition with { Y = Floor.Y + .06f });
                    _stripe.Visible = true;
                }
                if (t > ThrustAim) { Face(_aim, dt, 14f); _stripeLook.SetShaderParameter("run", Clamp((t - ThrustAim) / (ThrustAt - ThrustAim), 0f, 1.1f)); _stripeLook.SetShaderParameter("fade", 1f - Clamp((t - ThrustAt) / .5f, 0f, 1f)); }
                if (!_struck && t > ThrustAt) { _struck = true; Run(house); }
                if (t > ThrustAt + .5f) _stripe.Visible = false;
                if (t > ThrustLength) Rest(house.InLine > 0f ? 2.2f : .8f);
                break;
            case Mode.Flinch:
                if (t < FlinchLength) break;
                if (Lost < 2) { Rest(2.6f); break; }
                Act(Mode.Cross, "Rise", .2f);
                (_from, _to) = (GlobalPosition, ForgeInTheSnow.Kneels + Up(.05f));
                break;
            case Mode.Halt:
                if (HeroAlive) Face(ToHero, dt, 3f);
                if (t > HaltLength) Rest(1.6f);
                break;
            case Mode.Cross:
                // One long leap to the far end.
                float way = Clamp((t - .5f) / 1.2f, 0f, 1f);
                Face(_to - _from, dt, 6f);
                GlobalPosition = _from.Lerp(_to, way * way * (3f - 2f * way)) + Up(4f * 2.6f * way * (1f - way));
                if (!_struck && way >= 1f) { _struck = true; Sfx.Play("slam", GlobalPosition, 0f, .8f); Hero?.Rumble(.2f); for (int i = 0; i < 6; i++) Fx.Dust(GetParent(), GlobalPosition + Radial(i * Tau / 6f) * 1.4f, 1.4f); }
                if (t < 2.1f) break;
                Act(Mode.Plant, "Plant");
                house.Lowered = true;
                Sfx.Play("chain_run", GlobalPosition + Vector3.Right * 14f + Up(6f), -2f, 1.2f);
                break;
            case Mode.Plant:
                Face(Vector3.Right, dt, 10f);
                if (t > PlantLength) { Enter(Mode.Kneel); Play("Planted", .1f); (_wait, _beats) = (3.4f, 0); }
                break;
            case Mode.Kneel:
                Yaw = -Pi / 2f;
                Play("Planted", .2f);
                if (t < _wait || !HeroAlive) break;
                Act(Mode.Beat, "Beat", .1f);
                break;
            case Mode.Beat:
                if (_taps == 0 && t > .4f || _taps == 1 && t > 1f)
                {
                    _taps++;
                    Sfx.Play("anvil_ring", GlobalPosition, 2f, .62f);
                    if (_taps == 2) (_beats % 2 == 0 ? house.FloorIron : house.StepIron).Heat(_beats == 0 ? 2.2f : 1.5f, 4.2f);
                }
                if (t < BeatLength) break;
                if (++_beats == 4) DungeonDirector.Hud(this)?.Whisper("The iron glows around the step, and then on it. In between, both are dull, and the rings hang still.");
                Enter(Mode.Kneel);
                _wait = 6.2f;
                break;
            case Mode.Release:
                if (t > 132f / 30f) Play("Tend", .3f);
                if (t < DeathTime + 1.6f) break;
                // He has gone ahead, to put on water.
                if (_gone == 0f) { Fx.Dust(GetParent(), GlobalPosition + Up(1f), 3f); Sfx.Play("metal_quench", GlobalPosition, -4f, .8f); }
                _gone += dt;
                if (_gone > .25f && Visual.Visible) { Visual.Visible = false; CollisionLayer = 0; }
                break;
        }
    }

    /// <summary>The nearest plate that the hero is not standing on yet.</summary>
    private int Next(ForgeInTheSnow house)
    {
        if (!HeroAlive) return 0;
        return Enumerable.Range(0, 3).OrderBy(i => Flat(house.Plates[i] - Hero.GlobalPosition).Length()).First();
    }

    /// <summary>The thrust runs along the floor. If a lit plate lies in its way, the carriage starts.</summary>
    private void Run(ForgeInTheSnow house)
    {
        var from = GlobalPosition;
        Sfx.Play("slam", from + _aim * 5f, -2f, 1.2f);
        Hero?.Rumble(.12f);
        for (int i = 1; i < 6; i++) Fx.Dust(GetParent(), (from + _aim * i * 2.6f) with { Y = Floor.Y }, 1f);
        float Off(Vector3 p) { var d = Flat(p - from); float along = d.Dot(_aim); return along < 0f || along > Reach ? 99f : (d - _aim * along).Length(); }
        if (HeroAlive && Off(Hero.GlobalPosition) < Wide && Hero.GlobalPosition.Y < Floor.Y + 1f) Teach(Hero.GlobalPosition + Up(.7f), 1f, 12f, _aim);
        if (house.InLine > 0f || house.Armed < 0) return;
        if (Off(house.Plates[house.Armed]) > 1.15f)
        {
            if (++_missed % 4 == 3) DungeonDirector.Hud(this)?.Whisper("He thrusts to where you stand when the hammer hangs low. One of the three plates is lit, and wants to be struck.");
            return;
        }
        house.InLine = Line;
        Sfx.Play("stone_slide", house.Cuffs.Rings[1].GlobalPosition, 2f, 1.3f);
        Sfx.Play("bell_small", house.Plates[house.Armed], 2f, 1.2f);
        house.Armed = -1;
        DungeonDirector.Hud(this)?.Whisper("The middle cuff slides into line. It will not stay there.");
    }

    /// <summary>Whoever stands in the glow is thrown out of it.</summary>
    private void Burn(float dt, ForgeInTheSnow house)
    {
        _burn -= dt;
        if (_burn > 0f || !HeroAlive || !Hero.IsOnFloor() || !house.Scorches(Hero.GlobalPosition)) return;
        _burn = 1.1f;
        Sfx.Play("metal_quench", Hero.GlobalPosition, -2f, 1.6f);
        if (Hero.Hearts <= 1) { Yield(); return; }
        var off = Flat(Hero.GlobalPosition - Floor);
        var out_ = Lost == 2 ? Vector3.Forward : off.Length() > (ForgeInTheSnow.Stone + ForgeInTheSnow.Moat) / 2f ? off.Normalized() : -off.Normalized();
        Hero.ReceiveHit(new HitInfo { Source = this, Origin = Hero.GlobalPosition - out_, Direction = out_, Damage = 1, Knockback = 12f, Heavy = true });
    }
}
