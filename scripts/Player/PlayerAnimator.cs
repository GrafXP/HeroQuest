using System.Linq;
using Godot;
using HeroQuest.Core;

namespace HeroQuest.Player;

/// <summary>
/// Thin layer over the imported AnimationPlayer: crossfades, phase-matched locomotion,
/// hit-stop, loop setup, scarf spring bones and sword tip markers.
/// Clip names match the Blender actions (see art/blender/build_hero.py).
/// </summary>
public partial class PlayerAnimator : Node
{
    [Export] public NodePath ModelPath = "../Visual/Hero";
    [Export] public float DefaultBlend = 0.15f;
    /// <summary>Glider grip bar in model space; matches GLIDER_BAR in build_hero.py (forward 0.04, height 1.8).</summary>
    [Export] public Vector3 GliderMount = new(0, 1.8f, 0.04f);
    [Export] public string GliderScene = "res://assets/props/glider.glb";

    // Left boot contact on frame zero for ground motion, left hand for climbing.
    private static readonly string[] PhaseLockedClips =
    {
        "Walk", "Run", "Sprint", "BlockWalk",
        "BlockLeft", "BlockRight", "BlockBack", "CrouchWalk",
        "StrafeForwardLeft", "StrafeForwardRight", "StrafeForward", "StrafeBackLeft",
        "StrafeBackRight", "StrafeBack", "StrafeLeft", "StrafeRight",
        "StrafeRunForwardLeft", "StrafeRunForwardRight", "StrafeRunForward", "StrafeRunBackLeft",
        "StrafeRunBackRight", "StrafeRunBack", "StrafeRunLeft", "StrafeRunRight",
        "BlockForwardLeft", "BlockForwardRight", "BlockBackLeft", "BlockBackRight",
        "CrouchForwardLeft", "CrouchForwardRight", "CrouchBackLeft", "CrouchBackRight",
        "CrouchBack", "CrouchLeft", "CrouchRight", "ClimbUpLeft",
        "ClimbUpRight", "ClimbUp", "ClimbDownLeft", "ClimbDownRight",
        "ClimbDown", "ClimbLeft", "ClimbRight",
    };

    public static readonly string[] LoopingClips = PhaseLockedClips.Concat(new[] {
        "Idle", "JumpAir", "Fall", "ChargeLoop", "BlockIdle", "LockIdle", "CrouchIdle", "ClimbIdle", "Glide"
    }).ToArray();

    private AnimationPlayer _player;
    private float _speedScale = 1f;
    private float _hitStop;
    private Node3D _glider;
    private ClimbContact _contact;
    private TwoBoneIK3D _limbIK;
    private Tween _gliderTween;
    private BoneAttachment3D _pack;
    private Node3D _port, _starboard;
    private float _spread, _air;
    private MeshInstance3D[] _gear = System.Array.Empty<MeshInstance3D>();

    public Skeleton3D Skeleton { get; private set; }
    public Node3D Model { get; private set; }
    public Node3D BladeBase { get; private set; }
    public Node3D BladeTip { get; private set; }
    public string Current { get; private set; } = "";
    public string[] Clips { get; private set; } = System.Array.Empty<string>();
    public float Position => _player == null ? 0f : (float)_player.CurrentAnimationPosition;
    public float Length => _player == null || !_player.HasAnimation(Current) ? 0f : (float)_player.GetAnimation(Current).Length;
    public float Normalized => Length > 0f ? Mathf.Clamp(Position / Length, 0f, 1f) : 0f;
    public bool IsDone => _player == null || !_player.IsPlaying();
    public float SpeedScale => _speedScale;

    public override void _Ready()
    {
        Model = GetNode<Node3D>(ModelPath);
        _player = Model.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().FirstOrDefault();
        Skeleton = Model.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().FirstOrDefault();
        if (_player == null || Skeleton == null)
        {
            GD.PushError("PlayerAnimator: model has no AnimationPlayer/Skeleton3D");
            return;
        }

        foreach (var name in _player.GetAnimationList())
        {
            var anim = _player.GetAnimation(name);
            // The duplicated endpoint is the interpolation target for the last interval.
            anim.LoopMode = LoopingClips.Contains(name.ToString())
                ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None;
        }
        Clips = _player.GetAnimationList().Select(n => n.ToString()).ToArray();
        _player.PlaybackDefaultBlendTime = DefaultBlend;

        ToonMaterials.ApplyHero(Model);
        SetupScarf();
        SetupBladeMarkers();
        SetupGlider();
        SetupClimbIK();
        _gear = Model.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()
            .Where(m => m.Name.ToString().Contains("Sword") || m.Name.ToString().Contains("Shield")).ToArray();
        SetupPack();
        Play("Idle", 0f);
    }

    public bool Has(string clip) => _player != null && _player.HasAnimation(clip);

    /// <summary>Crossfade to a clip. restart=true replays it from the start even if it is already playing.</summary>
    public void Play(string clip, float blend = -1f, float speed = 1f, bool restart = false)
    {
        if (_player == null || !_player.HasAnimation(clip))
            return;
        SetSpeed(speed);
        if (Current == clip && _player.IsPlaying() && !restart)
            return;
        if (blend < 0f)
            blend = DefaultBlend;
        bool same = Current == clip;
        Current = clip;
        _player.Play(clip, blend, 1f);
        if (same || restart)
            _player.Seek(0, true);
    }

    /// <summary>Locomotion cycles: keeps the foot phase when switching between walk/run/sprint.</summary>
    public void PlayLoco(string clip, float speed, float blend = 0.2f)
    {
        SetSpeed(Mathf.Clamp(speed, 0.08f, 2.35f));
        if (Current == clip && _player.IsPlaying())
            return;
        bool stepping = PhaseLockedClips.Contains(clip) && !clip.StartsWith("Climb");
        bool rolling = Current is "Roll" or "RollChain";
        bool recovering = Current.Contains("Attack") || Current is "Hit" or "BlockImpact";
        bool keepPhase = PhaseLockedClips.Contains(Current) && PhaseLockedClips.Contains(clip)
            && Current.StartsWith("Climb") == clip.StartsWith("Climb");
        // The roll catches on the left boot. The second cut finishes right
        // foot forward. Start the matching support phase before the hips rise.
        float phase = keepPhase ? Normalized : Current == "Attack2" ? .5f : 0f;
        if (stepping && (rolling || recovering))
            blend = rolling ? .135f : .16f;
        Current = clip;
        _player.Play(clip, blend, 1f);
        if (keepPhase || (stepping && phase > 0f))
            _player.Seek(phase * _player.GetAnimation(clip).Length, true);
    }

    public void SetSpeed(float speed)
    {
        _speedScale = speed;
        if (_hitStop <= 0f) _player.SpeedScale = speed;
    }

    // Rigid copies use the original mesh surfaces and palette. Transform from
    // model bind space to the back socket so both hands can release their gear.
    private void SetupPack()
    {
        _pack = new BoneAttachment3D { Name = "Pack", BoneName = "Chest", Visible = false };
        Skeleton.AddChild(_pack);
        var rest = Skeleton.GetBoneGlobalRest(Skeleton.FindBone("Chest")).AffineInverse();
        foreach (var mesh in _gear)
        {
            bool sword = mesh.Name.ToString().Contains("Sword");
            var anchor = sword ? new Vector3(-.695f, 1.345f, -.005f) : new Vector3(.53f, 1.4f, -.005f);
            var at = sword ? new Vector3(-.253f, 1.475f, -.176f) : new Vector3(.035f, 1.145f, -.208f);
            var blade = new Vector3(.627f, -.779f, 0).Normalized();
            var frame = sword ? new Basis(Vector3.Forward, blade.Cross(Vector3.Forward), blade)
                              : new Basis(Vector3.Right, Vector3.Forward, Vector3.Up);
            var packed = new MeshInstance3D
            {
                Mesh = mesh.Mesh,
                Skeleton = new NodePath(""),
                Transform = rest * new Transform3D(frame, at - frame * anchor)
            };
            for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                packed.SetSurfaceOverrideMaterial(i, mesh.GetSurfaceOverrideMaterial(i));
            _pack.AddChild(packed);
        }
    }

    public void SetGearStowed(bool stowed)
    {
        foreach (var mesh in _gear) mesh.Visible = !stowed;
        if (_pack != null) _pack.Visible = stowed;
    }

    public void OpenGlider()
    {
        if (_glider == null) return;
        _gliderTween?.Kill();
        if (!_glider.Visible) _spread = 0;
        _glider.Visible = true;
        _gliderTween = CreateTween();
        _gliderTween.TweenMethod(Callable.From<float>(SetSpread), _spread, 1f, .29)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }

    public void CloseGlider()
    {
        if (_glider == null || !_glider.Visible) return;
        _gliderTween?.Kill();
        _gliderTween = CreateTween();
        _gliderTween.TweenMethod(Callable.From<float>(SetSpread), _spread, 0f, .16)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _gliderTween.TweenCallback(Callable.From(() => _glider.Visible = false));
    }

    private void SetSpread(float value)
    {
        _spread = value;
        // Fold up at the hinge while the yoke telescopes into the hands.
        _glider.Scale = Vector3.One * Mathf.Lerp(.06f, 1, Mathf.SmoothStep(0, .79f, value));
    }

    /// <summary>Place hands and boots on the climbing surface (0 = off).</summary>
    public void SetClimbContact(float weight, Vector3 wallNormal, Vector3 wallRight)
    {
        if (_contact == null)
            return;
        _contact.Clip = Current;
        _contact.Phase = Normalized;
        if (weight <= .001f) _contact.Release();
        _contact.WallNormal = wallNormal;
        _contact.WallRight = wallRight;
        bool on = weight > 0.001f;
        _contact.Active = on;
        _limbIK.Active = on;
        _limbIK.Influence = weight;
    }

    private void SetupClimbIK()
    {
        _contact = new ClimbContact { Name = "ClimbContact", Active = false };
        _limbIK = new TwoBoneIK3D { Name = "LimbIK", Active = false, Influence = 0f };
        Skeleton.AddChild(_contact);
        Skeleton.AddChild(_limbIK);
        // Modifiers run in child order: contact probe, then IK, then the scarf spring.
        Skeleton.MoveChild(_contact, 0);
        Skeleton.MoveChild(_limbIK, 1);
        var chains = ClimbContact.Chains;
        _limbIK.SettingCount = chains.Length;
        for (int i = 0; i < chains.Length; i++)
        {
            _limbIK.SetRootBoneName(i, chains[i].Root);
            _limbIK.SetMiddleBoneName(i, chains[i].Middle);
            _limbIK.SetEndBoneName(i, chains[i].End);
            _limbIK.SetTargetNode(i, _limbIK.GetPathTo(_contact.Targets[i]));
            _limbIK.SetPoleNode(i, _limbIK.GetPathTo(_contact.Poles[i]));
        }
    }

    private void SetupGlider()
    {
        if (!ResourceLoader.Exists(GliderScene))
            return;
        _glider = GD.Load<PackedScene>(GliderScene).Instantiate<Node3D>();
        _glider.Name = "Glider";
        Model.AddChild(_glider);
        _glider.Position = GliderMount;
        _glider.Visible = false;
        _port = _glider.FindChild("Port", true, false) as Node3D;
        _starboard = _glider.FindChild("Starboard", true, false) as Node3D;
        ToonMaterials.ApplyCreature(_glider, 0.0016f, "Crystal");
    }

    /// <summary>Jump within the current clip (keeps any crossfade that is in progress).</summary>
    public void Seek(float seconds) => _player?.Seek(seconds, true);

    /// <summary>Freeze the pose for a moment to sell an impact.</summary>
    public void HitStop(float seconds)
    {
        _hitStop = Mathf.Max(_hitStop, seconds);
        _player.SpeedScale = 0.03f;
    }

    public override void _Process(double delta)
    {
        if (_player == null)
            return;
        if (_glider is { Visible: true } && _port != null && _starboard != null)
        {
            _air += (float)delta;
            float fold = 1.29f * (1 - _spread);
            float bow = .037f * Mathf.Sin(4.7f * _air) + .016f * Mathf.Sin(8.1f * _air);
            _port.Rotation = Vector3.Back * (fold + bow);
            _starboard.Rotation = Vector3.Forward * (fold + bow + .024f * Mathf.Sin(5 * _air));
        }
        if (_hitStop > 0f)
        {
            _hitStop -= (float)delta / (float)Mathf.Max(Engine.TimeScale, 0.01);
            if (_hitStop <= 0f) _player.SpeedScale = _speedScale;
        }
    }

    private void SetupScarf()
    {
        if (Skeleton.FindBone("Scarf1") < 0 || Skeleton.FindBone("Scarf3") < 0)
            return;
        var sim = new SpringBoneSimulator3D { Name = "ScarfSpring" };
        Skeleton.AddChild(sim);
        sim.SettingCount = 1;
        sim.SetRootBoneName(0, "Scarf1");
        sim.SetEndBoneName(0, "Scarf3");
        sim.SetExtendEndBone(0, true);
        sim.SetEndBoneLength(0, 0.1f);
        sim.SetRadius(0, 0.025f);
        sim.SetStiffness(0, 0.5f);
        sim.SetDrag(0, 0.35f);
        sim.SetGravity(0, 1.5f);
        sim.SetEnableAllChildCollisions(0, true);
        sim.AddChild(new SpringBoneCollisionCapsule3D { Name = "Torso", BoneName = "Chest", Radius = 0.15f, Height = 0.55f });
        sim.AddChild(new SpringBoneCollisionSphere3D { Name = "Hips", BoneName = "Hips", Radius = 0.17f });
    }

    private void SetupBladeMarkers()
    {
        if (Skeleton.FindBone("WeaponR") < 0)
            return;
        // Bone +Y runs along the blade (Blender bone axis), from the grip toward the tip.
        var attach = new BoneAttachment3D { Name = "WeaponSocket", BoneName = "WeaponR" };
        Skeleton.AddChild(attach);
        BladeBase = new Node3D { Name = "BladeBase", Position = new Vector3(0, 0.16f, 0) };
        BladeTip = new Node3D { Name = "BladeTip", Position = new Vector3(0, 0.832f, 0) };
        attach.AddChild(BladeBase);
        attach.AddChild(BladeTip);
    }
}
