using System.Linq;
using Godot;
using HeroQuest.Audio;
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
    /// <summary>The inventory uses the same rig and weapon poses without traversal or world effects.</summary>
    [Export] public bool Preview { get; set; }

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

    /// <summary>The arms hold something over the head, whatever the legs do.</summary>
    public bool Hauling { get; set; }
    /// <summary>The middle between both fists in the world.</summary>
    public Vector3 Palms => (_socket.GlobalPosition + _leftFist.GlobalPosition) / 2f;

    public static readonly string[] LoopingClips = PhaseLockedClips.Concat(new[] {
        "Idle", "JumpAir", "Fall", "ChargeLoop", "BlockIdle", "LockIdle", "CrouchIdle", "ClimbIdle", "Glide",
        "GreatReady", "GreatCarry", "GreatGuard", "SpearReady", "SpearCarry", "SpearTrail", "SpearGuard", "AxeReady",
        "BowCarry", "FreeIdle", "FreeWalk", "FreeRun", "Sit", "SwimIdle", "Swim", "SwimFast", "Haul", "PushIdle", "Push", "Pull",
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
    private readonly Node3D[] _inHand = new Node3D[Arsenal.All.Length], _onBack = new Node3D[Arsenal.All.Length];
    private Node3D _shieldInHand, _shieldOnBack, _quiver;
    private WeaponDef _weapon = Arsenal.All[0];
    private bool _drawn = true, _away, _stowed, _acting;
    private UpperBody _upper, _lantern;
    private bool _torchOut;
    private Node3D _leftFist;
    /// <summary>The torch, in the left fist or on the back.</summary>
    public TorchModel Torch { get; private set; }
    private Footfall _gait;

    /// <summary>A boot meets the ground in a walking cycle, or a hand the rock in a climbing one.</summary>
    public event System.Action Stepped;

    public Skeleton3D Skeleton { get; private set; }
    public Node3D Model { get; private set; }
    public Node3D BladeBase { get; private set; }
    public Node3D BladeTip { get; private set; }
    /// <summary>The bow in the left hand.</summary>
    public BowModel Bow { get; private set; }
    /// <summary>Middle of the right fist in the world.</summary>
    public Vector3 Fist => _socket.GlobalPosition;
    private BoneAttachment3D _socket;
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
        if (!Preview)
        {
            SetupGlider();
            SetupClimbIK();
        }
        _gear = Model.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()
            .Where(m => m.Name.ToString().Contains("Sword") || m.Name.ToString().Contains("Shield")).ToArray();
        SetupPack();
        SetupArsenal();
        if (Preview)
            foreach (MeshInstance3D mesh in Model.FindChildren("*", "MeshInstance3D", true, false))
                mesh.SetInstanceShaderParameter("studio_light", true);
        _upper = new UpperBody { Name = "UpperBody", Source = _player };
        Skeleton.AddChild(_upper);
        Skeleton.MoveChild(_upper, 0);   // before the climbing IK and the scarf
        // The arm with the torch is raised whatever the rest of the body does.
        _lantern = new UpperBody { Name = "TorchArm", Source = _player };
        Skeleton.AddChild(_lantern);
        Skeleton.MoveChild(_lantern, 1);
        ShowGear();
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
        bool recovering = Current.Contains("Attack") || Current is "Hit" or "BlockImpact" || Arsenal.FindAttack(Current) != null;
        bool keepPhase = PhaseLockedClips.Contains(Current) && PhaseLockedClips.Contains(clip)
            && Current.StartsWith("Climb") == clip.StartsWith("Climb");
        // The roll catches on the left boot. The second cut finishes right
        // foot forward. Start the matching support phase before the hips rise.
        float phase = keepPhase ? Normalized : Current is "Attack2" or "Great2" or "Axe2" ? .5f : 0f;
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
        _pack = new BoneAttachment3D { Name = "Pack", BoneName = "Chest" };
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
            if (sword) (_inHand[0], _onBack[0]) = (mesh, packed);
            else (_shieldInHand, _shieldOnBack) = (mesh, packed);
        }
    }

    /// <summary>Mount the other weapons in the fists and on the back. Resting places match stow() in build_hero.py.</summary>
    private void SetupArsenal()
    {
        var chest = Skeleton.GetBoneGlobalRest(Skeleton.FindBone("Chest")).AffineInverse();
        var fist = new Transform3D(Skeleton.GetBoneGlobalRest(Skeleton.FindBone("WeaponR")).Basis.Inverse(), Vector3.Zero);
        void Mount(WeaponId id, string part, Vector3 at, Vector3 haft, Vector3 fingers)
        {
            var held = WeaponKit.Make(part, _socket);
            held.Transform = fist;
            var worn = WeaponKit.Make(part, _pack);
            worn.Transform = chest * new Transform3D(WeaponKit.Frame(haft, fingers), at);
            (_inHand[(int)id], _onBack[(int)id]) = (held, worn);
        }
        Mount(WeaponId.Greatsword, "Greatsword", new(-.25f, 1.52f, -.2f), new(.588f, -.809f, 0), new(-.8f, -.588f, .25f));
        Mount(WeaponId.Spear, "Spear", new(-.2f, 1.42f, -.2f), new(-.309f, .951f, 0), Vector3.Left);
        Mount(WeaponId.Axe, "Axe", new(-.25f, 1.475f, -.18f), new(.629f, -.777f, 0), new(-.777f, -.629f, 0));

        var left = new BoneAttachment3D { Name = "BowSocket", BoneName = "LeftHand" };
        Skeleton.AddChild(left);
        Bow = new BowModel { Transform = Skeleton.GetBoneGlobalRest(Skeleton.FindBone("LeftHand")).AffineInverse() * new Transform3D(Basis.Identity, new Vector3(.695f, 1.345f, -.005f)) };
        left.AddChild(Bow);
        _leftFist = new Node3D { Name = "Fist", Transform = Bow.Transform };
        left.AddChild(_leftFist);
        _leftFist.AddChild(Torch = new TorchModel { Name = "Torch", Visible = false, Preview = Preview });
        var slung = new BowModel { Transform = chest * new Transform3D(new Basis(Vector3.Back, new Vector3(-.866f, -.5f, 0), new Vector3(-.5f, .866f, 0)), new Vector3(.09f, 1.3f, -.2f)) };
        _pack.AddChild(slung);
        (_inHand[(int)WeaponId.Bow], _onBack[(int)WeaponId.Bow]) = (Bow, slung);
        _quiver = WeaponKit.Make("Quiver", _pack);
        _quiver.Transform = chest * new Transform3D(WeaponKit.Frame(new(.36f, -.93f, 0), new(-.9f, -.3f, .3f)), new Vector3(-.15f, 1.47f, -.17f));
    }

    /// <summary>Which weapon the hero uses and where it is: in hand, on the back, or away after a throw.</summary>
    public void SetWeapon(WeaponDef weapon, bool drawn, bool away)
    {
        (_weapon, _drawn, _away) = (weapon, drawn, away);
        if (weapon.BladeTo > 0f)
        {
            BladeBase.Position = Vector3.Up * weapon.BladeFrom;
            BladeTip.Position = Vector3.Up * weapon.BladeTo;
        }
        ShowGear();
    }

    private void ShowGear()
    {
        bool inHand = _drawn && !_away && !_stowed;
        for (int i = 0; i < _inHand.Length; i++)
        {
            bool used = i == (int)_weapon.Id;
            _inHand[i].Visible = used && inHand;
            _onBack[i].Visible = used && !_away && !inHand;
        }
        _shieldInHand.Visible = _weapon.Shield && _drawn && !_stowed && !_torchOut;
        _shieldOnBack.Visible = !_shieldInHand.Visible;
        _quiver.Visible = _weapon.Id == WeaponId.Bow;
    }

    /// <summary>Climbing and gliding need both hands: everything goes on the back meanwhile.</summary>
    public void SetGearStowed(bool stowed)
    {
        _stowed = stowed;
        ShowGear();
        // While both hands climb or hold the glider it burns on over the shoulder.
        Node3D place = stowed ? _pack : _leftFist;
        if (Torch.GetParent() == place) return;
        Torch.GetParent().RemoveChild(Torch);
        place.AddChild(Torch);
        Torch.Position = stowed ? Skeleton.GetBoneGlobalRest(Skeleton.FindBone("Chest")).AffineInverse() * new Vector3(.2f, 1.42f, -.27f) : Vector3.Zero;
    }

    /// <summary>Put something small into the right fist.</summary>
    public void Hold(Node3D thing)
    {
        _socket.AddChild(thing);
        thing.Rotation = new Vector3(0, 0, -Mathf.Pi / 2f);
    }

    public void SetTorch(bool out_)
    {
        _torchOut = Torch.Visible = out_;
        ShowGear();
    }

    /// <summary>A loose copy of the weapon in hand, for throwing.</summary>
    public Node3D CloneWeapon()
    {
        if (_weapon.Id != WeaponId.Sword) return WeaponKit.Make(_inHand[(int)_weapon.Id].Name, null);
        // The sword is modelled in the hero's bind pose: move its grip to the origin.
        var holder = new Node3D();
        var copy = WeaponKit.Copy((MeshInstance3D)_inHand[0]);
        copy.Skeleton = new NodePath("");
        copy.Position = new Vector3(.695f, -1.345f, .005f);
        holder.AddChild(copy);
        // Its edges lie across the fingers, the other weapons' along them.
        copy.Transform = new Transform3D(new Basis(Vector3.Back, Mathf.Pi / 2f), Vector3.Zero) * copy.Transform;
        return holder;
    }

    private float _veil;

    /// <summary>Lets one look through the hero while the lens is very close to him. 0 solid, 1 gone.</summary>
    public void SetVeil(float veil)
    {
        veil = Mathf.Round(veil * 20f) / 20f;
        if (veil == _veil) return;
        _veil = veil;
        foreach (var node in Model.FindChildren("*", "MeshInstance3D", true, false))
            ((MeshInstance3D)node).SetInstanceShaderParameter("veil", veil);
    }

    /// <summary>Hide the body in first person. It keeps its shadow.</summary>
    public void SetBodyVisible(bool visible)
    {
        var mode = visible ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.ShadowsOnly;
        foreach (var node in Model.FindChildren("*", "MeshInstance3D", true, false))
            ((MeshInstance3D)node).CastShadow = mode;
    }

    // ---- upper body layer ------------------------------------------------------------------
    /// <summary>A one-off action of the arms and torso (sheathe, throw, draw the bow) over the current gait.</summary>
    public void PlayUpper(string clip, float speed = 1f, float blend = .1f, bool restart = true)
    {
        _acting = true;
        _upper.Play(clip, UpperBody.Mask.Torso, blend, speed, restart);
    }

    /// <summary>Freeze the action at a clip time, or let it run on with null.</summary>
    public void PinUpper(float? time)
    {
        _upper.Pinned = time != null;
        if (time != null) _upper.Time = time.Value;
    }

    /// <summary>Jump ahead in the running action.</summary>
    public void SkipUpper(float time) => _upper.Time = time;

    public void EndUpper() => _acting = false;

    /// <summary>Choose how the arms carry the current weapon through the current full-body clip.</summary>
    private void Carry()
    {
        bool raise = _torchOut && !_stowed && (Current is "Idle" or "Walk" or "Run" or "Sprint" or "JumpStart" or "JumpAir" or "Fall" or "Land" or "LockIdle" || Current.StartsWith("Strafe") || Current.StartsWith("Crouch"));
        if (raise) _lantern.Play("BlockIdle", UpperBody.Mask.LeftArm, .2f);
        else _lantern.Release(.18f);
        if (Hauling)
        {
            _upper.Play("Haul", UpperBody.Mask.Arms, .12f);
            return;
        }
        if (_acting) return;
        bool standing = Current is "Idle", walking = Current is "Walk", running = Current is "Run" or "Sprint";
        bool sneaking = Current.StartsWith("Crouch") && Current != "CrouchAttack", airborne = Current is "JumpStart" or "JumpAir" or "Fall" or "Land";
        bool dueling = Current == "LockIdle" || Current.StartsWith("Strafe"), guarding = Current.StartsWith("Block") && Current != "BlockImpact";
        bool roaming = standing || walking || running;
        if (_stowed || !(roaming || sneaking || airborne || dueling || guarding)) { _upper.Release(); return; }
        if (!_drawn || _away && !_weapon.Shield)
        {
            // Empty hands swing with the stride. The guard clips already look right with bare fists.
            if (roaming)
            {
                _upper.Play(standing ? "FreeIdle" : walking ? "FreeWalk" : "FreeRun", UpperBody.Mask.Arms, .2f);
                if (!standing) _upper.Time = Normalized * (walking ? 32f : 20f) / 30f;
            }
            else _upper.Release(.2f);
            return;
        }
        var arms = UpperBody.Mask.Arms;
        var right = UpperBody.Mask.RightArm;
        switch (_weapon.Id)
        {
            case WeaponId.Greatsword:
                if (guarding) _upper.Play("GreatGuard", arms);
                else if (dueling) _upper.Play("GreatReady", arms, .2f);
                else _upper.Play("GreatCarry", right, .24f);
                break;
            case WeaponId.Spear:
                if (guarding) _upper.Play("SpearGuard", arms);
                else if (dueling) _upper.Play("SpearReady", arms, .2f);
                else _upper.Play(standing || walking ? "SpearCarry" : "SpearTrail", right, .24f);
                break;
            case WeaponId.Axe:
                if (dueling) _upper.Play("AxeReady", right, .2f);
                else _upper.Release();
                break;
            case WeaponId.Bow:
                _upper.Play("BowCarry", running || dueling ? UpperBody.Mask.LeftArm : arms, .2f);
                break;
            default: _upper.Release(); break;
        }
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
        Carry();
        if (_gait.Lands(Current, Normalized) && PhaseLockedClips.Contains(Current)) Stepped?.Invoke();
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
        var attach = _socket = new BoneAttachment3D { Name = "WeaponSocket", BoneName = "WeaponR" };
        Skeleton.AddChild(attach);
        BladeBase = new Node3D { Name = "BladeBase", Position = new Vector3(0, 0.16f, 0) };
        BladeTip = new Node3D { Name = "BladeTip", Position = new Vector3(0, 0.832f, 0) };
        attach.AddChild(BladeBase);
        attach.AddChild(BladeTip);
    }
}
