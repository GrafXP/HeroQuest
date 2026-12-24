using System;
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

namespace HeroQuest.Crypt;

/// <summary>
/// The fourth warden kneels on an island with both arms deep in the earth. Three hands of stone come up around him, and
/// all of them hold the same chain. He strikes with one of them: two fans of thorns, then a white seam runs along the
/// floor and a root comes up where it was. After that this hand is tired, and petals fall over it. Its lamp can be turned
/// up now: the roots around the stone draw back from the light, and in the dark below a span grows. Two blows with the
/// greatsword break it. The second lamp leaks, and the third is worked from the far side of the crown. Timings come from
/// art/blender/build_crypt_creatures.py.
/// </summary>
public partial class Gardener : Boss
{
    public enum Mode { Asleep, Rise, Rest, Fan, Seam, Tired, Shake, Flinch, Release }

    /// <summary>Seconds a hand stays tired if nobody touches its lamp.</summary>
    [Export] public float Weary = 9f;

    private const float RiseLength = 66f / 30f, FanLength = 44f / 30f, FanAt = 22f / 30f, SeamLength = 56f / 30f, SeamAt = 38f / 30f, ShakeLength = 48f / 30f, ShakeAt = 32f / 30f, FlinchLength = 36f / 30f;
    /// <summary>How wide a seam is, how far it reaches to both sides, and how fast a thorn flies.</summary>
    private const float SeamHalf = .85f, Arc = 1f, ThornSpeed = 13f;

    public Mode Current { get; private set; } = Mode.Asleep;
    public string Doing => Current.ToString();
    public float StateTimeNow => StateTime;
    private int Lost => MaxHealth - Health;
    /// <summary>The hand he uses now.</summary>
    public int Hand => Min(Lost, OvergrownCrypt.Hands - 1);

    public override string Title => "The Gardener";
    public override string Epithet => "Fourth of the Wardens";
    public override string Theme => "gardener";
    public override (string, string) Farewell => ("Nobody Holds the Chain", "He reached for it once more, and it took him along.");
    public override bool Asleep => Current == Mode.Asleep;
    public override bool Waking => Current == Mode.Rise;
    public override int Stage => Lost;
    public override Vector3 LockPoint => IsInsideTree() ? Bone("Chest") + Up(.4f) : GlobalPosition + Up(2.6f);
    public override Vector3 HealthBarPoint => GlobalPosition + Up(5f);
    public override float DeathTime => 5.6f;
    protected override string[] LoopingClips => Loops;
    private static readonly string[] Loops = { "Idle", "Sleep", "Tired" };

    private sealed class Seam
    {
        public float R, Turn, Time, Way;
        public bool Up, Hit;
        public MeshInstance3D Line, Root;
        public ShaderMaterial Look, Skin;
    }

    private readonly List<(Node3D Body, Vector3 Speed, float Left)> _thorns = new();
    private readonly List<Seam> _seams = new();
    private float _wait = 1f;
    private int _fans, _missed, _round;
    private bool _struck;
    private CpuParticles3D _petals;
    private static Mesh _thorn;

    private OvergrownCrypt House => DungeonDirector.Any(this) as OvergrownCrypt;
    private Vector3 Center => Floor;

    public override void _Ready()
    {
        base._Ready();
        if (_thorn == null)
        {
            var paint = new Painter(751);
            paint.Shaft(Vector3.Back * .45f, Vector3.Forward * .55f, .11f, .0f, Paint("e4d9bd"), 6);
            for (int i = 0; i < 3; i++) { var d = Radial(i * Tau / 3f); d = new Vector3(d.X, d.Z, 0); paint.Shaft(d * .06f + Vector3.Back * .2f, d * .24f + Vector3.Back * .46f, .05f, 0f, Paint("b8453a"), 5); }
            _thorn = paint.Bake(Dungeon.House.Look);
        }
        var fall = new Curve();
        fall.AddPoint(new Vector2(0, .3f));
        fall.AddPoint(new Vector2(.2f, 1f));
        fall.AddPoint(new Vector2(1, .6f));
        AddChild(_petals = new CpuParticles3D
        {
            Name = "Petals", TopLevel = true, Emitting = false, Amount = 26, Lifetime = 2.6f, EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = 1.5f, Direction = Vector3.Down, Spread = 30f,
            Gravity = Vector3.Down * .7f, InitialVelocityMin = .2f, InitialVelocityMax = .8f, AngularVelocityMin = -160f, AngularVelocityMax = 160f, AngleMax = 360f, ScaleAmountCurve = fall,
            Mesh = new QuadMesh { Size = new Vector2(.2f, .13f), Material = new StandardMaterial3D { AlbedoColor = new Color("e2553f"), EmissionEnabled = true, Emission = new Color("c23a28"), EmissionEnergyMultiplier = .7f, CullMode = BaseMaterial3D.CullModeEnum.Disabled, BillboardMode = BaseMaterial3D.BillboardModeEnum.Disabled } },
        });
        Play("Sleep", 0f);
        Callable.From(Prepare).CallDeferred();
    }

    /// <summary>A new attempt: every hand is whole again, and all lamps hang down.</summary>
    private void Prepare()
    {
        if (House is not { } house) return;
        foreach (var post in house.Posts)
        {
            post.Glove.Mend();
            post.Mark(false);
            if (post.Raised) post.Fall();
        }
    }

    private void Enter(Mode mode)
    {
        Current = mode;
        StateTime = 0f;
        _struck = false;
    }

    private void Act(Mode mode, string clip, float blend = .14f)
    {
        Enter(mode);
        Play(clip, blend, true);
    }

    public override void Provoke()
    {
        if (Current != Mode.Asleep) return;
        Act(Mode.Rise, "Rise", 0f);
        Say("verger_wake", 0f, .7f);
    }

    private void Halt(float seconds)
    {
        _wait = seconds;
        Enter(Mode.Rest);
    }

    // ---- what the crown asks -----------------------------------------------------------------------------------------
    /// <summary>Whether the feather for this hand moves now: only while that hand is tired.</summary>
    public bool Takes(int hand) => !Fallen && Current == Mode.Tired && hand == Hand && House is { } house && !house.Posts[hand].Raised;

    /// <summary>The lamp of this hand has been turned up.</summary>
    public void Bare(int hand)
    {
        if (Current != Mode.Tired || hand != Hand) return;
        StateTime = 0f;
        _missed = 0;
        Say("gard_groan", 0f, 1.1f);
    }

    /// <summary>A hand has been broken.</summary>
    public void Lose(int hand)
    {
        if (Fallen || Current is Mode.Asleep or Mode.Release) return;
        Mark(false);
        if (House is { } house && house.Posts[hand].Raised) house.Posts[hand].Fall();
        Hero?.Rumble(.3f);
        if (Hurt(1, true, 4.6f)) { Die(); return; }
        Act(Mode.Flinch, "Flinch", .05f);
        Say("gard_hurt", 2f);
        DungeonDirector.Hud(this)?.Whisper(Lost == 1 ? "One hand has let go. He reaches for the chain with the next." : "Two hands have let go. The last one lies in the light of a lamp whose feather is not beside it.");
    }

    private void Mark(bool on)
    {
        if (House is not { } house) return;
        house.Posts[Hand].Mark(on);
        _petals.GlobalPosition = house.Posts[Hand].Glove.GlobalPosition + Up(4f);
        _petals.Emitting = on;
    }

    /// <summary>The hero is on the island, or on his way there.</summary>
    private bool Near => HeroAlive && Flat(Hero.GlobalPosition - Center).Length() < OvergrownCrypt.Isle + .4f && Hero.GlobalPosition.Y > Center.Y + .8f;

    // ---- the fight ---------------------------------------------------------------------------------------------------
    protected override void Think(float dt)
    {
        float t = StateTime;
        Velocity = Vector3.Zero;
        Fly(dt);
        Break(dt);
        switch (Current)
        {
            case Mode.Asleep: break;
            case Mode.Rise:
                if (!_struck && t > 1.4f) { _struck = true; Hero?.Rumble(.2f); Sfx.Play("root_shrink", GlobalPosition, 4f, .6f); }
                if (t > RiseLength) Halt(1.1f);
                break;
            case Mode.Rest:
                Play("Idle", .25f);
                if (HeroAlive) Face(ToHero, dt, 2.2f);
                if (!HeroAlive || t < _wait) break;
                if (Near) { Act(Mode.Shake, "Shake"); Say("gard_groan", 2f, .8f); break; }
                _fans = 0;
                Act(Mode.Fan, "Fan");
                Say("thorn_gather");
                break;
            case Mode.Fan:
                if (HeroAlive && t < FanAt - .12f) Face(ToHero, dt, 6f);
                if (!_struck && t > FanAt) { _struck = true; Thorns(); }
                if (t < FanLength) break;
                if (++_fans < (Lost == 2 ? 3 : 2)) { Act(Mode.Fan, "Fan"); Say("thorn_gather"); }
                else { _round = 0; Act(Mode.Seam, "Seam"); Say("gard_groan", 0f, .95f); Draw(); }
                break;
            case Mode.Seam:
                if (HeroAlive) Face(ToHero, dt, 1.4f);
                if (t < SeamLength) break;
                if (++_round < (Lost == 0 ? 1 : 2)) { Act(Mode.Seam, "Seam"); Draw(); break; }
                if (Near) { Act(Mode.Shake, "Shake"); break; }
                Act(Mode.Tired, "Tired", .3f);
                Say("gard_tired");
                Mark(true);
                break;
            case Mode.Tired:
                Play("Tired", .3f);
                bool raised = House is { } house && house.Posts[Hand].Raised;
                if (raised) { StateTime = 0f; _struck = true; break; }
                if (t < (_struck ? .5f : Weary)) break;
                Mark(false);
                if (!_struck && ++_missed % 2 == 0)
                    DungeonDirector.Hud(this)?.Whisper(Lost == 0 ? "Petals fall over the hand that has just struck. Its lamp hangs on the wall behind, with a feather beside it."
                        : Lost == 1 ? "This hand is tired as well. But its lamp drips light onto the bud of the span, whichever way it points." : "The feather beside the last lamp is gone. A pipe of green glass runs from there around the wall.");
                Halt(.9f);
                break;
            case Mode.Shake:
                // Whoever stands beside him is sent back over the edge.
                if (!_struck && t > ShakeAt)
                {
                    _struck = true;
                    Sfx.Play("slam", GlobalPosition, 0f, .7f);
                    Hero?.Rumble(.2f);
                    for (int i = 0; i < 8; i++) Fx.Dust(GetParent(), GlobalPosition + Radial(i * Tau / 8f) * 4f, 1.6f);
                    if (Near) Smite(Hero.GlobalPosition + Up(.6f), 1.2f, 15f, ToHero.Normalized());
                }
                if (t > ShakeLength) Halt(.5f);
                break;
            case Mode.Flinch:
                if (t > FlinchLength) Halt(3.4f);
                break;
            case Mode.Release:
                // He grabs at the chain once more, and it takes him along.
                if (t > 2.9f) Visual.Position = -Up(Pow(Max(0f, t - 2.9f), 2f) * 2.6f);
                if (!_struck && t > 2.9f) { _struck = true; Sfx.Play("chain_run", GlobalPosition, 4f); DungeonDirector.Rumble(this, .3f, 50f); }
                if (t < 5f) break;
                LookBack();
                Visual.Visible = false;
                break;
        }
    }

    /// <summary>Seven thorns side by side, or nine. The second fan flies through the gaps of the first.</summary>
    private void Thorns()
    {
        int n = Lost == 0 ? 7 : 9;
        var from = Center + Up(OvergrownCrypt.IsleHigh + 2.2f) + (HeroAlive ? ToHero.Normalized() : Facing) * 1.6f;
        var aim = HeroAlive ? Hero.GlobalPosition + Up(.95f) - from : Facing * 14f;
        Sfx.Play("thorn_fan", from);
        float shift = _fans % 2 == 1 ? .5f : 0f;
        for (int i = 0; i < n; i++)
        {
            float off = (i - (n - 1) / 2f + shift) * .155f;
            var way = aim.Rotated(Vector3.Up, off).Normalized();
            var body = new Node3D { TopLevel = true, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
            body.AddChild(new MeshInstance3D { Mesh = _thorn, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Scale = Vector3.One * 1.15f });
            AddChild(body);
            body.GlobalTransform = new Transform3D(Basis.LookingAt(way, Vector3.Up), from);
            _thorns.Add((body, way * ThornSpeed, 2.4f));
        }
    }

    private void Fly(float dt)
    {
        for (int i = _thorns.Count - 1; i >= 0; i--)
        {
            var (body, speed, left) = _thorns[i];
            var at = body.GlobalPosition + speed * dt;
            left -= dt;
            bool done = left <= 0f;
            if (!done && HeroAlive && Smite(at, .55f, 4f, Flat(speed).Normalized()) != Blow.Missed) done = true;
            if (!done && at.Y < Center.Y + .05f && Flat(at - Center).Length() > OvergrownCrypt.Walk || Flat(at - Center).Length() > OvergrownCrypt.Ring) done = true;
            if (done)
            {
                VaultKit.Shatter(GetParent(), body.GlobalPosition, new Color("e4d9bd"), 6, 2.6f);
                body.QueueFree();
                _thorns.RemoveAt(i);
                continue;
            }
            body.GlobalPosition = at;
            _thorns[i] = (body, speed, left);
        }
    }

    /// <summary>
    /// A seam, exactly where the hero stands: a part of a ring around the crown. A step inwards or outwards is enough. For
    /// the last hand there are two at once, with a way between them.
    /// </summary>
    private void Draw()
    {
        if (!HeroAlive) return;
        var off = Flat(Hero.GlobalPosition - Center);
        float r = Clamp(off.Length(), OvergrownCrypt.Walk + 1f, OvergrownCrypt.Ring - 1f), turn = Atan2(off.Z, off.X);
        Lay(r, turn, _round % 2 == 0 ? 1f : -1f);
        if (Lost == 2) Lay(r > (OvergrownCrypt.Walk + OvergrownCrypt.Ring) / 2f ? r - 2.9f : r + 2.9f, turn, _round % 2 == 0 ? -1f : 1f);
    }

    private void Lay(float r, float turn, float way)
    {
        var seam = new Seam { R = r, Turn = turn, Way = way };
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        const int n = 40;
        for (int i = 0; i < n; i++)
            foreach (var (di, dr) in new[] { (0, 0), (1, 0), (1, 1), (0, 0), (1, 1), (0, 1) })
            {
                float u = (i + di) / (float)n;
                tool.SetUV(new Vector2(u, dr));
                tool.AddVertex(Radial(turn + way * Lerp(-Arc, Arc, u)) * (r + (dr - .5f) * 2f * SeamHalf));
            }
        seam.Look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/seam.gdshader") };
        AddChild(seam.Line = new MeshInstance3D { TopLevel = true, Mesh = tool.Commit(), MaterialOverride = seam.Look, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off });
        seam.Line.GlobalPosition = Center + Up(.035f);
        _seams.Add(seam);
        Sfx.Play("root_seam", Center + Radial(turn) * r);
    }

    /// <summary>The seams run, and after their time roots stand where they were.</summary>
    private void Break(float dt)
    {
        for (int i = _seams.Count - 1; i >= 0; i--)
        {
            var seam = _seams[i];
            seam.Time += dt;
            seam.Look.SetShaderParameter("run", Clamp(seam.Time / (SeamAt - .25f), 0f, 1.1f));
            if (!seam.Up && seam.Time > SeamAt)
            {
                seam.Up = true;
                AddChild(seam.Root = new MeshInstance3D { TopLevel = true, Mesh = Lash(seam), PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off });
                seam.Root.MaterialOverride = seam.Skin = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/liveroot.gdshader") };
                seam.Root.GlobalPosition = Center;
                Sfx.Play("root_lash", Center + Radial(seam.Turn) * seam.R);
                for (int k = -2; k <= 2; k++) Fx.Dust(GetParent(), Center + Radial(seam.Turn + k * .4f) * seam.R, 1.5f);
                Hero?.Rumble(.12f);
            }
            if (!seam.Up) continue;
            float t = seam.Time - SeamAt;
            seam.Skin.SetShaderParameter("grown", t < .16f ? t / .16f : 1f - Clamp((t - .5f) / .6f, 0f, 1f));
            seam.Look.SetShaderParameter("fade", 1f - Clamp(t / .5f, 0f, 1f));
            if (!seam.Hit && t < .34f && HeroAlive)
            {
                var off = Flat(Hero.GlobalPosition - Center);
                if (Abs(off.Length() - seam.R) < SeamHalf && Abs(AngleDifference(seam.Turn, Atan2(off.Z, off.X))) < Arc && Hero.GlobalPosition.Y < Center.Y + 1.7f && Hero.GlobalPosition.Y > Center.Y - .8f)
                    seam.Hit = Smite(Hero.GlobalPosition + Up(.6f), 1.2f, 7f, off.Normalized() * (off.Length() > seam.R ? 1f : -1f)) != Blow.Missed;
            }
            if (t < 1.2f) continue;
            seam.Line.QueueFree();
            seam.Root.QueueFree();
            _seams.RemoveAt(i);
        }
    }

    /// <summary>A row of roots that shoot up out of the seam and bend over it, in the vertices the shader of living roots wants.</summary>
    private static ArrayMesh Lash(Seam seam)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        Color foot = Paint("d9b49c"), tip = Paint("f6efd8");
        const int n = 26, rings = 7, sides = 5;
        for (int i = 0; i < n; i++)
        {
            float a = seam.Turn + Lerp(-Arc, Arc, (i + .5f) / n), lean = (i % 2 == 0 ? 1f : -1f) * .55f, high = 1.5f + .5f * Sin(i * 2.3f);
            Vector3 At(float t) => Radial(a + .05f * Sin(t * 4f + i)) * (seam.R + lean * Sin(t * 2.6f)) + Up(high * Sin(t * 2.1f) - .25f);
            for (int k = 0; k < rings; k++)
                for (int j = 0; j < sides; j++)
                    foreach (var (dk, dj) in new[] { (0, 0), (1, 0), (1, 1), (0, 0), (1, 1), (0, 1) })
                    {
                        float t = (k + dk) / (float)rings, r = .15f * (1f - .92f * t), b = (j + dj) * Tau / sides;
                        var way = (At(t + .02f) - At(t - .02f)).Normalized();
                        var side = way.Cross(Radial(a)).Normalized();
                        var d = side * Cos(b) + way.Cross(side) * Sin(b);
                        tool.SetNormal(d);
                        tool.SetColor(foot.Lerp(tip, t));
                        tool.SetUV(new Vector2(t, r));
                        tool.SetUV2(new Vector2(i * 1.37f % 9f, 0));
                        tool.AddVertex(At(t) + d * r);
                    }
        }
        return tool.Commit();
    }

    public override bool TakeHit(in HitInfo hit)
    {
        if (Fallen || Current is Mode.Asleep or Mode.Rise or Mode.Release) return false;
        Glance(hit, "The robe hangs on him like bark, and nothing gets through. It is his hands that hold on.", "straw_hit");
        return false;
    }

    private void Die()
    {
        foreach (var (body, _, _) in _thorns) body.QueueFree();
        _thorns.Clear();
        _petals.Emitting = false;
        Act(Mode.Release, "Release", .1f);
        Say("gard_hurt", 2f, .7f);
        Callable.From(Witness).CallDeferred();
    }

    private Camera3D _eye;

    /// <summary>For this one moment the picture shows the warden and his chain, wherever the hero is.</summary>
    private void Witness()
    {
        AddChild(_eye = new Camera3D { TopLevel = true, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, Fov = 54f, Near = .1f, Far = 200f });
        var side = Facing.Cross(Vector3.Up);
        _eye.LookAtFromPosition(GlobalPosition + Facing * 7.4f + side * 3f + Up(3.6f), GlobalPosition + Up(1.5f), Vector3.Up);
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
