using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.World;

namespace HeroQuest.Wild;

/// <summary>
/// What all animals have in common: a body with clips, senses, health, and what they leave behind. Beast, Bird and
/// Fish decide what to do. Wildlife brings them in and takes them away again.
/// </summary>
public abstract partial class Animal : CharacterBody3D, IHittable, ILockable, IHasHealth, INamed, IProvokable, IUsable
{
    public static readonly StringName Group = "animals";
    /// <summary>Everybody who is there at the moment. Much cheaper to go through than the group.</summary>
    public static readonly List<Animal> All = new();

    public Species Kind;
    /// <summary>Where it belongs.</summary>
    public Vector3 Home;
    /// <summary>The one it follows, or null. rank: its place behind the leader.</summary>
    public Animal Leader;
    public int Rank;
    public float Size = 1f;
    /// <summary>A stag, or a young one that cannot fly yet.</summary>
    public bool Crowned, Young;

    public int Health { get; protected set; }
    public int MaxHealth => Kind.Health;
    public bool Fallen => Health <= 0;
    public string Label => Kind.Name;
    public string KindId => Kind.Id;
    public abstract string Doing { get; }
    public abstract bool Hostile { get; }
    public virtual bool CanLock => !Fallen && (Kind.Temper == Temper.Fierce || Hostile);
    public virtual Vector3 LockPoint => GlobalPosition + Vector3.Up * Kind.Height * Size * .6f;
    public Vector3 HealthBarPoint => GlobalPosition + Vector3.Up * (Kind.Height * Size + .35f);
    public Vector3 Facing => new(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
    public string Clip { get; private set; } = "";
    /// <summary>It has been hunted, by whomever.</summary>
    public event System.Action Killed;
    /// <summary>Something is after it, or was just now.</summary>
    public Vector3? Fright { get; protected set; }

    protected Node3D Visual { get; private set; }
    protected PlayerController Hero { get; private set; }
    protected float Yaw, StateTime, Clock;
    protected readonly RandomNumberGenerator Rng = new();
    protected Vector3 Lean = Vector3.Up;
    private AnimationPlayer _anim;
    private CollisionShape3D _shape;
    private float _sense, _talk, _gone, _stride;
    private bool _seesHero, _taken;
    private static readonly StringName Coat = "coat";
    private static ShaderMaterial _plain;
    private static readonly Dictionary<float, Material> Outlined = new();
    private Material _ink;
    private static readonly Dictionary<string, PackedScene> Models = new();

    public static Animal Make(Species kind) => kind.Realm switch
    {
        Realm.Air => new Bird { Kind = kind },
        Realm.Water => new Fish { Kind = kind },
        _ => new Beast { Kind = kind },
    };

    // ---- body -----------------------------------------------------------------------------------------
    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree()
    {
        All.Remove(this);
        // Nobody follows one who is not there any more.
        foreach (var one in All) if (one.Leader == this) one.Leader = null;
    }

    private static string Path(Species kind) => $"res://assets/characters/wildlife/{kind.Id}.glb";
    /// <summary>Reads all models in the background, so that nobody has to wait for one on the way.</summary>
    public static void Prepare() { foreach (var kind in Bestiary.All) if (!Models.ContainsKey(kind.Id)) ResourceLoader.LoadThreadedRequest(Path(kind)); }
    private static PackedScene ModelOf(Species kind)
    {
        if (Models.TryGetValue(kind.Id, out var model)) return model;
        bool asked = ResourceLoader.LoadThreadedGetStatus(Path(kind)) is ResourceLoader.ThreadLoadStatus.InProgress or ResourceLoader.ThreadLoadStatus.Loaded;
        return Models[kind.Id] = asked ? (PackedScene)ResourceLoader.LoadThreadedGet(Path(kind)) : GD.Load<PackedScene>(Path(kind));
    }

    public override void _Ready()
    {
        Rng.Randomize();
        Health = Kind.Health;
        Yaw = GlobalRotation.Y;
        GlobalRotation = Vector3.Zero;
        CollisionLayer = Layers.Hittable | (Kind.Solid ? Layers.Enemy : 0u);
        CollisionMask = Layers.World;
        FloorSnapLength = .35f;
        FloorMaxAngle = .95f;
        float r = Kind.Radius * Size, h = Kind.Height * Size;
        AddChild(_shape = new CollisionShape3D { Shape = h > r * 2.1f ? new CapsuleShape3D { Radius = r, Height = h } : new SphereShape3D { Radius = Mathf.Max(r, h * .5f) }, Position = Vector3.Up * Middle(h) });
        AddChild(Visual = new Node3D { Scale = Vector3.One * Size });
        var model = ModelOf(Kind).Instantiate<Node3D>();
        model.RotationDegrees = new Vector3(0, 180, 0);
        Visual.AddChild(model);
        Dress(model);
        _anim = model.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        foreach (var name in _anim.GetAnimationList())
            _anim.GetAnimation(name).LoopMode = Once.Contains(name.ToString()) ? Animation.LoopModeEnum.None : Animation.LoopModeEnum.Linear;
        AddToGroup(Group);
        if (Kind.Temper == Temper.Fierce) AddToGroup("enemies");
        _talk = Rng.RandfRange(2f, 18f);
        Play("Idle", 0f);
        _anim.Seek(Rng.Randf() * _anim.CurrentAnimationLength, true);
        _wait = (int)(Rng.Randi() % 6);
        Visual.Visible = false;
        _anim.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
    }

    private static readonly string[] Once = { "Attack", "Hit", "Death", "Leap", "Howl", "Rear", "Curl" };
    protected virtual float Middle(float height) => height * .5f;

    // Colour, contact shading, gloss and luminous details are baked into the skin.
    // All coats share the same shader. Antlers still come off separately.
    private readonly List<MeshInstance3D> _meshes = new();

    private void Dress(Node3D model)
    {
        _plain ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/wildlife.gdshader") };
        if (!Outlined.TryGetValue(Kind.Outline, out _ink))
        {
            _ink = new ShaderMaterial
            {
                Shader = _plain.Shader,
                NextPass = ToonMaterials.CreateOutline(Kind.Outline * .7f, new Color("23192b")),
            };
            Outlined.Add(Kind.Outline, _ink);
        }
        // A small, stable difference in warmth and value within herds, with no extra materials.
        float tone = Mathf.Clamp((Size - 1f) * 10f, -1f, 1f);
        var coat = new Vector4(1f + tone * .21f, 1f + tone * .09f, 1f - tone * .06f, 0f);
        if (Kind.Id == "duck")
        {
            if (Young) coat = new Vector4(1.62f, 1.29f, .6f, 2f);
            else if (Rank == -1) coat = new Vector4(1.08f, .92f, .72f, 1f);
        }
        foreach (MeshInstance3D mesh in model.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (!Crowned && mesh.Name.ToString().Contains("Antlers")) { mesh.Visible = false; continue; }
            mesh.MaterialOverride = _plain;
            mesh.SetInstanceShaderParameter(Coat, coat);
            mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            _meshes.Add(mesh);
        }
    }

    // ---- coming into sight ------------------------------------------------------------------------------
    private float _drawn = -1f, _beat, _owed;
    private bool _inked, _shaded, _smooth, _atOnce;
    private int _wait;

    /// <summary>0 not to be seen, 1 completely there.</summary>
    public float Shown { get; private set; }
    /// <summary>On its way out: it fades and is gone.</summary>
    public bool Leaving { get; private set; }

    /// <summary>There from the first picture on, because the picture itself is new.</summary>
    public void AtOnce() => _atOnce = true;

    public void Leave()
    {
        if (Shown <= 0f || !Eye.Sees(GlobalPosition)) QueueFree();
        else Leaving = true;
    }

    /// <summary>
    /// Nobody pops up: each one fades in on the way closer. The further away, the less it costs: first the ink line goes,
    /// then the shadow, and the clips run in larger steps. Whoever is not in the picture holds still.
    /// </summary>
    private void Appear(float dt)
    {
        float far = GlobalPosition.DistanceTo(Eye.At), looks = far * Eye.Zoom;
        float want = Leaving ? 0f : 1f - Mathf.SmoothStep(Kind.Wake * .64f, Kind.Wake * .94f, looks);
        Shown = _atOnce ? want : Mathf.MoveToward(Shown, want, dt / 2.2f);
        _atOnce = false;
        if (Leaving && Shown <= 0f) { QueueFree(); return; }
        if (Mathf.Abs(Shown - _drawn) > .015f || Shown != _drawn && Shown is 0f or 1f)
        {
            _drawn = Shown;
            Visual.Visible = Shown > 0f;
            foreach (var mesh in _meshes) mesh.Transparency = 1f - Shown;
        }
        bool inked = Shown >= 1f && looks < (_inked ? 36f : 32f), shaded = Shown >= 1f && looks < Kind.Height * Size * (_shaded ? 78f : 72f) + 6f;
        if (inked != _inked)
        {
            _inked = inked;
            foreach (var mesh in _meshes) mesh.MaterialOverride = inked ? _ink : _plain;
        }
        if (shaded != _shaded)
        {
            _shaded = shaded;
            foreach (var mesh in _meshes) mesh.CastShadow = shaded ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        }
        bool seen = Shown > 0f && (far < 15f || Eye.Sees(GlobalPosition)), smooth = seen && looks < 38f;
        if (smooth != _smooth)
        {
            _smooth = smooth;
            _anim.CallbackModeProcess = smooth ? AnimationMixer.AnimationCallbackModeProcess.Idle : AnimationMixer.AnimationCallbackModeProcess.Manual;
        }
        if (smooth) { _beat = 0f; return; }
        // Whoever comes back into the picture has done in the meantime what it was about to do: a fall is over by then.
        _beat = Mathf.Min(_beat + dt, 4f);
        if (!seen || _beat < (looks < 80f ? .03f : .06f)) return;
        _anim.Advance(_beat);
        _beat = 0f;
    }

    private bool _within;
    private static readonly StringName[] Reachable = { Core.Groups.Hittable, Core.Groups.Lockable, IUsable.Group };

    /// <summary>Whoever is too far away to be hit, aimed at or picked up is not in the lists that the hero and the HUD go through all the time.</summary>
    private void Approach(float far)
    {
        if (far < (_within ? 48f : 40f) == _within) return;
        _within = !_within;
        foreach (var list in Reachable) if (_within) AddToGroup(list); else RemoveFromGroup(list);
    }

    /// <summary>How many ticks it may do without thinking. In between it keeps going the way it goes.</summary>
    protected virtual int Pace => 1;
    protected virtual void Coast(float dt) => GlobalPosition += Velocity * dt;

    protected bool Has(string clip) => _anim.HasAnimation(clip);
    protected float LengthOf(string clip) => (float)_anim.GetAnimation(clip).Length;
    protected void Play(string clip, float blend = .16f, bool again = false, float speed = 1f)
    {
        _anim.SpeedScale = speed;
        if (Clip == clip && !again || !_anim.HasAnimation(clip)) return;
        bool same = Clip == clip;
        Clip = clip;
        _anim.Play(clip, blend);
        if (same) _anim.Seek(0, true);
    }

    protected void Say(string sound, float db = 0f, float pitch = 1f)
    {
        if (sound != "") Sfx.Play(sound, LockPoint, db, pitch / Mathf.Lerp(1f, Size, .6f));
    }

    // ---- every tick ----------------------------------------------------------------------------------
    public override void _PhysicsProcess(double delta)
    {
        float tick = (float)delta;
        Hero ??= GetTree().GetFirstNodeInGroup(Core.Groups.Player) as PlayerController;
        Eye.Open(this);
        Appear(tick);
        Approach(Far);
        _owed += tick;
        if (++_wait < (Fallen ? 1 : Pace))
        {
            if (Velocity.LengthSquared() > .001f) Coast(tick);
            return;
        }
        float dt = _owed;
        (_wait, _owed) = (0, 0f);
        StateTime += dt;
        Clock += dt;
        if (Fallen)
        {
            Lie(dt);
            if (((_gone += dt) > 150f || _gone > 12f && Far > 70f) && !Leaving) Leave();
        }
        else
        {
            if ((_sense -= dt) <= 0f)
            {
                _sense = .18f + .05f * Rng.Randf();
                _seesHero = LooksAtHero();
                Sense();
            }
            if (Kind.Voice != "" && (_talk -= dt) <= 0f)
            {
                _talk = Rng.RandfRange(14f, 46f);
                if (Far < 60f && !Hostile && !Young) Chat();
            }
            Think(dt);
        }
        Move(tick);
        Visual.Basis = new Basis(new Quaternion(Vector3.Up, Lean.Normalized())) * new Basis(Vector3.Up, Yaw) * Tilt() * Basis.FromScale(Vector3.One * Size);
    }

    protected abstract void Sense();
    protected abstract void Think(float dt);
    protected abstract void Move(float dt);
    protected abstract void Lie(float dt);
    protected virtual Basis Tilt() => Basis.Identity;
    protected virtual void Chat() => Say(Kind.Voice, -4f);

    // ---- senses ---------------------------------------------------------------------------------------
    protected static Vector3 Flat(Vector3 v) => new(v.X, 0, v.Z);
    protected bool HeroAlive => Hero is { Hearts: > 0 };
    protected Vector3 ToHero => Hero == null ? Facing * 999f : Hero.GlobalPosition - GlobalPosition;
    protected float Far => ToHero.Length();

    private bool LooksAtHero()
    {
        float far = Far;
        if (!HeroAlive || far > Kind.Sight * 1.6f) return false;
        if (far < 3f) return true;
        // Bodies of animals are not on the layer of the world, so its own is not in the way.
        using var ray = PhysicsRayQueryParameters3D.Create(LockPoint, Hero.GlobalPosition + Vector3.Up * (Hero.Crouched ? .8f : 1.3f), Layers.World);
        using var hit = GetWorld3D().DirectSpaceState.IntersectRay(ray);
        return hit.Count == 0;
    }

    /// <summary>
    /// Whether it notices the hero within this distance. Sneaking helps, and so does coming from behind. But whoever runs
    /// is heard.
    /// </summary>
    protected bool Notices(float range)
    {
        // Whoever stands its ground does not care how quietly somebody comes too close.
        if (Kind.Temper == Temper.Stubborn && range <= Kind.Near) return HeroAlive && Far < range && (_seesHero || Far < 1.5f);
        if (!_seesHero) return HeroAlive && Far < range * .3f * Hero.Presence;
        var to = Flat(ToHero);
        float behind = Kind.Realm == Realm.Water || Facing.Dot(to.Normalized()) > -.35f ? 1f : Hero.Presence > 1f ? .85f : .55f;
        return Far < range * Hero.Presence * behind;
    }

    private static readonly List<Node3D> Foes = new();
    private static ulong _foesAt = ulong.MaxValue;

    /// <summary>The closest thing it should be afraid of, other than the hero.</summary>
    protected Node3D Predator(float range)
    {
        // One look around is enough for everybody.
        ulong now = Engine.GetPhysicsFrames();
        if (now - _foesAt > 8)
        {
            _foesAt = now;
            Foes.Clear();
            var all = GetTree().GetNodesInGroup(Core.Groups.Enemies);
            foreach (var node in all) if (node is Node3D one) Foes.Add(one);
        }
        foreach (var foe in Foes)
        {
            if (foe == this || !IsInstanceValid(foe) || !foe.IsInsideTree() || foe is Animal other && (other.Fallen || other.Kind == Kind || System.Array.IndexOf(other.Kind.Prey, Kind.Id) < 0 && other.Kind.Temper != Temper.Fierce)) continue;
            if (foe.GlobalPosition.DistanceSquaredTo(GlobalPosition) < range * range) return foe;
        }
        return null;
    }

    /// <summary>Someone in the herd has seen something.</summary>
    public virtual void Alarm(Vector3 from) { if (!Fallen) Fright = from; }

    protected void Warn(Vector3 from)
    {
        foreach (var mate in All)
            if (mate != this && mate.Kind == Kind && mate.GlobalPosition.DistanceSquaredTo(GlobalPosition) < 22f * 22f) mate.Alarm(from);
    }

    /// <summary>A loud noise: an arrow in a tree, a hammer on a rock.</summary>
    public static void Noise(Vector3 at, float range)
    {
        foreach (var one in All)
            if (!one.Fallen && one.Kind.Temper != Temper.Fierce && one.GlobalPosition.DistanceSquaredTo(at) < range * range) one.Alarm(at);
    }

    // ---- being hit ------------------------------------------------------------------------------------
    public void Provoke() { }

    public virtual bool TakeHit(in HitInfo hit)
    {
        if (Fallen) return false;
        // Whoever has not noticed the hunter is hit where it counts.
        bool unaware = hit.Ranged && !hit.Critical && Fright == null && !Hostile;
        Health -= unaware ? hit.Damage * 2 : hit.Damage;
        Fx.Flash(Visual);
        if (Fallen)
        {
            Say(Kind.Pain, 0f, .85f);
            Hostilities(false);
            StateTime = 0f;
            _gone = 0f;
            CollisionLayer = 0;
            Killed?.Invoke();
            Drop(hit.Direction * Mathf.Min(hit.Knockback, 5f));
            Warn(hit.Origin);
            return true;
        }
        Say(Kind.Pain);
        Struck(hit);
        return true;
    }

    protected abstract void Struck(in HitInfo hit);
    protected abstract void Drop(Vector3 push);

    /// <summary>Stubborn ones count as enemies only while they attack: for the music and for the lock.</summary>
    protected void Hostilities(bool on)
    {
        if (Kind.Temper == Temper.Fierce && !Fallen) return;
        if (on == IsInGroup(Core.Groups.Enemies)) return;
        if (on) AddToGroup("enemies");
        else RemoveFromGroup("enemies");
    }

    /// <summary>A predator has caught it. Nothing is left for the hero.</summary>
    public void Devoured()
    {
        Health = 0;
        StateTime = 0f;
        _taken = true;
        _gone = 130f;
        CollisionLayer = 0;
        Say(Kind.Pain);
        Killed?.Invoke();
        Drop(Vector3.Zero);
    }

    // ---- what it leaves behind ------------------------------------------------------------------------
    /// <summary>Slow enough to be grabbed alive: fish, frogs and crabs, by somebody who sneaks up on them.</summary>
    protected virtual bool Slippery => false;
    public bool Afloat => Kind.Realm == Realm.Water || Water.At(GlobalPosition, out _);
    public Vector3 Spot => GlobalPosition;
    public float Range => Fallen ? 2f : Kind.Realm == Realm.Water ? 2f : 1.35f;
    public string Prompt => !Fallen ? Lang.T("Catch   {0}", Kind.Name)
        : Lang.T("Take   {0}", Kind.Loot.Length > 0 ? string.Join(", ", Kind.Loot.Select(l => Items.Of(l.Id).Name + (l.Count > 1 ? $" ×{l.Count}" : ""))) : Lang.T("Feathers"));
    public bool CanUse(PlayerController hero) => !_taken && (Fallen ? StateTime > .8f && (Kind.Loot.Length > 0 || Kind.Feathers > 0) : Slippery);

    public void Use(PlayerController hero)
    {
        if (Kind.Loot.Length > 0 && !Satchel.Fits(Kind.Loot[0].Id))
        {
            hero.Remark("There is no room for that in the satchel.");
            return;
        }
        _taken = true;
        if (!Fallen) Caught();
        foreach (var (id, count) in Kind.Loot) Satchel.Add(id, count);
        if (Kind.Feathers > 0 && hero.TakeArrows(Kind.Feathers)) Sfx.Ui("arrows");
        Sfx.Play(Kind.Loot.Any(l => l.Id == "hide") ? "skin" : "item_take", GlobalPosition);
        Fx.Dust(GetParent(), GlobalPosition + Vector3.Up * .1f, .5f);
        QueueFree();
    }

    private void Caught()
    {
        Health = 0;
        Killed?.Invoke();
    }

    // ---- walking ----------------------------------------------------------------------------------------
    protected void Tread(float dt, float length)
    {
        if (Kind.Step == "") return;
        _stride += Flat(Velocity).Length() * dt;
        if (_stride < length) return;
        _stride = 0f;
        if (Far < 26f) Say(Kind.Step, Flat(Velocity).Length() > Kind.Walk * 2f ? 2f : -5f);
    }

    protected void Face(Vector3 way, float dt, float sharp)
    {
        if (way.X * way.X + way.Z * way.Z < 1e-5f) return;
        Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(-way.X, -way.Z), 1f - Mathf.Exp(-sharp * dt));
    }
}
