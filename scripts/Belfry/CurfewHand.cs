using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>
/// A bronze gauntlet on a chain. It slams or sweeps and then lies on the floor for a moment. A
/// greatsword cracks the bronze; while the cracked hand twitches, an axe cuts its chain.
/// </summary>
public partial class CurfewHand : AnimatableBody3D, IHittable, ILockable, INamed
{
    public enum Mode { Hover, Raise, Slam, Rest, Ready, Sweep, Limp, Lift, Gone }

    internal Curfew Bell;
    /// <summary>1 on the bell's right, -1 on its left.</summary>
    internal float Side;

    private const float Lying = .46f;
    private const int Links = 22;
    public Mode Current { get; private set; }
    public float Bronze { get; private set; } = 9f;
    public bool Waiting => Current == Mode.Hover && _time > .5f;
    public bool Cut => Current == Mode.Gone;
    public string Label => Current == Mode.Limp ? "Chain of Curfew" : "Hand of Curfew";
    public Vector3 LockPoint => GlobalPosition + Vector3.Up * .3f + _forward * .5f;
    public bool CanLock => Current is Mode.Rest or Mode.Limp;

    private Node3D _visual;
    private AnimationPlayer _anim;
    private MultiMeshInstance3D _chain;
    private ShaderMaterial _shackle;
    private MeshInstance3D _ring;
    private Vector3 _forward = Vector3.Forward, _from, _to;
    private float _time, _yaw, _link = 4f;
    private bool _struck, _again;
    private string _clip = "";

    public override void _Ready()
    {
        TopLevel = true;
        SyncToPhysics = false;
        CollisionLayer = Layers.Hittable;
        CollisionMask = 0;
        foreach (var group in new[] { "noclimb", "hittable", "lockable" }) AddToGroup(group);
        AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.4f, .85f, 2.1f) }, Position = new Vector3(0, 0, -.6f) });
        _visual = GD.Load<PackedScene>("res://assets/characters/curfewhand/curfewhand.glb").Instantiate<Node3D>();
        // The model is a right hand that looks along +Z.
        _visual.Rotation = new Vector3(0, Mathf.Pi, 0);
        _visual.Scale = new Vector3(Side > 0f ? 1f : -1f, 1f, 1f);
        AddChild(_visual);
        _anim = _visual.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        foreach (string clip in new[] { "Idle", "Limp" }) _anim.GetAnimation(clip).LoopMode = Animation.LoopModeEnum.Linear;
        ToonMaterials.ApplyCreature(_visual, .014f, "Glow", "Core");
        _shackle = VaultKit.Pigment(new Color("d99a3a"), 0f, .8f);
        _ring = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = .2f, OuterRadius = .34f, Rings = 16, RingSegments = 8, Material = _shackle }, Position = new Vector3(0, 0, .62f), Rotation = new Vector3(0, 0, Mathf.Pi / 2f) };
        AddChild(_ring);
        _chain = new MultiMeshInstance3D
        {
            TopLevel = true,
            Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = VaultKit.MeshOf("Chain"), InstanceCount = Links },
            CustomAabb = new Aabb(new Vector3(-40, -40, -40), new Vector3(80, 80, 80)),
        };
        AddChild(_chain);
        GlobalPosition = Home;
        _yaw = Bell.HeadYaw;
        Pose("Idle");
        ResetPhysicsInterpolation();
    }

    private Vector3 Home => Bell.GlobalPosition with { Y = Bell.Ground } + Bell.Facing * 3.2f + Bell.Facing.Cross(Vector3.Up) * Side * 6.4f
        + Vector3.Up * (3.1f + .35f * Mathf.Sin(Bell.Clock * 1.6f + Side));

    private void Enter(Mode mode)
    {
        Current = mode;
        _time = 0f;
        CollisionLayer = mode == Mode.Gone ? 0 : Layers.Hittable;
    }

    /// <summary>
    /// Solid to the hero only while it lies still, and never while he is inside: a body that appears
    /// around him would squeeze him through the floor.
    /// </summary>
    private void Harden()
    {
        if (Current is not (Mode.Rest or Mode.Limp) || Bell.Prey is not { } hero) return;
        var at = ToLocal(hero.GlobalPosition);
        if (Mathf.Abs(at.X) > 1.2f || Mathf.Abs(at.Z + .6f) > 1.55f) CollisionLayer = Layers.Hittable | Layers.Enemy;
    }

    private void Pose(string clip)
    {
        if (_clip == clip) return;
        _anim.Play(_clip = clip, .15f);
    }

    public void Slam(bool twice)
    {
        _again = twice;
        Enter(Mode.Raise);
        Pose("Fist");
        Sfx.Play("curfew_chain", GlobalPosition);
    }

    public void Sweep()
    {
        Enter(Mode.Ready);
        Pose("Flat");
        Sfx.Play("curfew_chain", GlobalPosition, 0f, .85f);
        var hero = Bell.Prey?.GlobalPosition ?? Bell.Floor;
        var right = Bell.Facing.Cross(Vector3.Up);
        var line = Bell.Floor + (hero - Bell.Floor).Slide(right);
        _from = line with { Y = Bell.Ground + Lying } + right * Side * 11f;
        _to = line with { Y = Bell.Ground + Lying } - right * Side * 11f;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        float yaw = Bell.HeadYaw;
        switch (Current)
        {
            case Mode.Hover:
                Glide(Home, 9f, dt);
                Pose("Idle");
                break;
            case Mode.Raise:
                var above = Bell.Prey?.GlobalPosition ?? GlobalPosition;
                float wind = _struck ? .55f : Bell.Hurried ? .8f : 1.05f;
                if (_time < wind - .2f) _to = above with { Y = Bell.Ground + 5.4f };
                Glide(_to, 15f, dt);
                if (_time > wind)
                {
                    _struck = false;
                    Enter(Mode.Slam);
                    Sfx.Play("swing_heavy", GlobalPosition, 4f, .5f);
                }
                break;
            case Mode.Slam:
                GlobalPosition += Vector3.Down * 32f * dt;
                if (GlobalPosition.Y > Bell.Ground + Lying) break;
                GlobalPosition = GlobalPosition with { Y = Bell.Ground + Lying };
                Bell.Pound(GlobalPosition + _forward * .7f);
                if (_again)
                {
                    (_again, _struck) = (false, true);
                    Enter(Mode.Raise);
                }
                else Enter(Mode.Rest);
                break;
            case Mode.Rest:
                if (_time > (Bell.Hurried ? 2.6f : 3.3f)) Enter(Mode.Lift);
                break;
            case Mode.Ready:
                yaw = Bell.HeadYaw + Side * Mathf.Pi / 2f;
                Glide(_from, 17f, dt);
                if (_time > .95f) { Enter(Mode.Sweep); Sfx.Play("verger_swing", GlobalPosition, 2f, .7f); }
                break;
            case Mode.Sweep:
                yaw = Bell.HeadYaw + Side * Mathf.Pi / 2f;
                float k = Mathf.Clamp(_time / 1.35f, 0f, 1f);
                GlobalPosition = _from.Lerp(_to, k * k * (3f - 2f * k));
                Bell.Brush(GlobalPosition + _forward * .6f, (_to - _from).Normalized());
                if (Engine.GetPhysicsFrames() % 5 == 0) Fx.Dust(GetParent(), GlobalPosition with { Y = Bell.Ground + .05f }, .7f);
                if (k >= 1f) Enter(Mode.Rest);
                break;
            case Mode.Limp:
                Pose("Limp");
                if (_time < 9f) break;
                Bronze = 5f;   // the metal closes again, but not as well as before
                Bell.Tell("The split in the bronze closes. The chain must go while the hand lies still!");
                Enter(Mode.Lift);
                break;
            case Mode.Lift:
                Glide(Home, 7f, dt);
                Pose("Idle");
                if (_time > .8f) Enter(Mode.Hover);
                break;
            case Mode.Gone:
                if (_time > 1.6f) _visual.Position += Vector3.Down * .5f * dt;
                if (_time > 4f) { Visible = false; _chain.Visible = false; SetPhysicsProcess(false); }
                break;
        }
        if (Current is not (Mode.Rest or Mode.Limp or Mode.Slam or Mode.Gone)) _yaw = Mathf.LerpAngle(_yaw, yaw, 1f - Mathf.Exp(-7f * dt));
        _forward = new Vector3(-Mathf.Sin(_yaw), 0, -Mathf.Cos(_yaw));
        float pitch = Current == Mode.Hover ? -.35f : 0f;
        GlobalBasis = Basis.FromEuler(new Vector3(pitch, _yaw, 0));
        Harden();
        _shackle.SetShaderParameter("glow", Current == Mode.Limp ? 1.6f + 1.2f * Mathf.Sin(_time * 9f) : 0f);
    }

    private void Glide(Vector3 to, float speed, float dt)
    {
        var step = (to - GlobalPosition) * Mathf.Min(1f, dt * 5f);
        GlobalPosition += step.LimitLength(speed * dt);
    }

    public override void _Process(double delta)
    {
        if (Current == Mode.Gone && _time > .1f) return;
        // Links along a hanging curve from the bell's shoulder to the wrist.
        Vector3 a = Bell.Shoulder(Side), b = ToGlobal(new Vector3(0, 0, .9f));
        float span = a.DistanceTo(b), sag = Mathf.Max(.4f, 3.2f - span * .22f);
        Vector3 At(float t) => a.Lerp(b, t) + Vector3.Down * sag * 4f * t * (1f - t);
        for (int i = 0; i < Links; i++)
        {
            Vector3 p = At(i / (float)Links), q = At((i + 1f) / Links), up = q - p;
            float length = Mathf.Max(.01f, up.Length());
            up /= length;
            var x = up.Cross(i % 2 == 0 ? Vector3.Right : Vector3.Forward);
            x = x.LengthSquared() < .01f ? up.Cross(Vector3.Up).Normalized() : x.Normalized();
            _chain.Multimesh.SetInstanceTransform(i, new Transform3D(new Basis(x * 1.5f, up * length / .5f, x.Cross(up) * 1.5f), p));
        }
    }

    public bool TakeHit(in HitInfo hit)
    {
        var at = GlobalPosition + Vector3.Up * .5f;
        if (Current == Mode.Limp)
        {
            if (hit.Weapon != WeaponId.Axe)
            {
                Sfx.Play("clang", at, 0f, .8f);
                Fx.Sparks(GetParent(), at, false);
                Bell.Tell("The bronze has split and the hand lies still, but its chain holds. Links want a broad edge.");
                return false;
            }
            _link -= hit.Damage;
            Sfx.Play("curfew_chain", at, 3f, 1.3f);
            Fx.Sparks(GetParent(), ToGlobal(new Vector3(0, .2f, .7f)), true);
            if (_link <= 0f) Sever();
            return true;
        }
        if (Current != Mode.Rest || hit.Weapon != WeaponId.Greatsword)
        {
            Sfx.Play("clang", at, 0f, .75f);
            Fx.Sparks(GetParent(), at, false);
            if (Current == Mode.Rest) Bell.Tell("The hand is cast bronze, a hand thick. Something heavy might crack it.");
            return false;
        }
        Bronze -= hit.Damage;
        Fx.Flash(_visual);
        VaultKit.Shatter(GetParent(), at, new Color("c58a45"), 14, 4f);
        if (Bronze > 0f)
        {
            Sfx.Play("tocsin_ring", at, -2f, 1.3f);
            _time = Mathf.Min(_time, 1.8f);   // the blow keeps it down a little longer
            return true;
        }
        Sfx.Play("curfew_crack", at);
        VaultKit.Shatter(GetParent(), at, Hour.Midnight.Tint(), 30, 6f, true);
        DungeonDirector.Rumble(this, .3f, 40f);
        _link = 4f;
        Enter(Mode.Limp);
        return true;
    }

    private void Sever()
    {
        Enter(Mode.Gone);
        RemoveFromGroup("lockable");
        RemoveFromGroup("hittable");
        Sfx.Play("rope_cut", GlobalPosition, 3f, .7f);
        Sfx.Play("curfew_crack", GlobalPosition, 0f, .8f);
        VaultKit.Shatter(GetParent(), GlobalPosition, new Color("c58a45"), 40, 7f);
        _ring.Visible = false;
        // The chain falls where it hung.
        var fall = CreateTween();
        fall.TweenProperty(_chain, "global_position:y", -6f, .7f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        Bell.Comfort(GlobalPosition);
        Bell.HandLost();
    }
}
