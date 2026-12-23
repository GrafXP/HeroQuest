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
    public const string Group = "animals";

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
    private static readonly Dictionary<string, Material[]> Paints = new();

    public static Animal Make(Species kind) => kind.Realm switch
    {
        Realm.Air => new Bird { Kind = kind },
        Realm.Water => new Fish { Kind = kind },
        _ => new Beast { Kind = kind },
    };

    // ---- body -----------------------------------------------------------------------------------------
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
        var model = GD.Load<PackedScene>($"res://assets/characters/wildlife/{Kind.Id}.glb").Instantiate<Node3D>();
        model.RotationDegrees = new Vector3(0, 180, 0);
        Visual.AddChild(model);
        Dress(model);
        _anim = model.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        foreach (var name in _anim.GetAnimationList())
            _anim.GetAnimation(name).LoopMode = Once.Contains(name.ToString()) ? Animation.LoopModeEnum.None : Animation.LoopModeEnum.Linear;
        AddToGroup(Group);
        AddToGroup("hittable");
        AddToGroup("lockable");
        AddToGroup(IUsable.Group);
        if (Kind.Temper == Temper.Fierce) AddToGroup("enemies");
        _talk = Rng.RandfRange(2f, 18f);
        Play("Idle", 0f);
        _anim.Seek(Rng.Randf() * _anim.CurrentAnimationLength, true);
    }

    private static readonly string[] Once = { "Attack", "Hit", "Death", "Leap", "Howl", "Rear", "Curl" };
    protected virtual float Middle(float height) => height * .5f;

    /// <summary>The cel paint. All animals of a kind share theirs.</summary>
    private void Dress(Node3D model)
    {
        foreach (MeshInstance3D mesh in model.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (mesh.Name.ToString().Contains("Antlers") && !Crowned) { mesh.Visible = false; continue; }
            string key = $"{Kind.Id}/{mesh.Name}";
            if (!Paints.TryGetValue(key, out var paint))
            {
                ToonMaterials.ApplyCreature(mesh.GetParent(), Kind.Outline, "Glow");
                foreach (MeshInstance3D all in model.FindChildren("*", "MeshInstance3D", true, false))
                    Paints[$"{Kind.Id}/{all.Name}"] = Enumerable.Range(0, all.Mesh.GetSurfaceCount()).Select(i => all.GetSurfaceOverrideMaterial(i)).ToArray();
                paint = Paints[key];
            }
            for (int i = 0; i < paint.Length; i++) mesh.SetSurfaceOverrideMaterial(i, paint[i]);
            mesh.VisibilityRangeEnd = Kind.Wake + 25f;
        }
    }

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
        float dt = (float)delta;
        Hero ??= GetTree().GetFirstNodeInGroup("player") as PlayerController;
        StateTime += dt;
        Clock += dt;
        if (Fallen)
        {
            Lie(dt);
            if ((_gone += dt) > 150f || _gone > 12f && Far > 70f) QueueFree();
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
        Move(dt);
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
        var ray = PhysicsRayQueryParameters3D.Create(LockPoint, Hero.GlobalPosition + Vector3.Up * (Hero.Crouched ? .8f : 1.3f), Layers.World, new() { GetRid() });
        return GetWorld3D().DirectSpaceState.IntersectRay(ray).Count == 0;
    }

    /// <summary>Whether it notices the hero within this distance. Sneaking helps, and so does coming from behind.</summary>
    protected bool Notices(float range)
    {
        // Whoever stands its ground does not care how quietly somebody comes too close.
        if (Kind.Temper == Temper.Stubborn && range <= Kind.Near) return HeroAlive && Far < range && (_seesHero || Far < 1.5f);
        if (!_seesHero) return HeroAlive && Far < range * .3f * Hero.Presence;
        var to = Flat(ToHero);
        float behind = Kind.Realm == Realm.Water || Facing.Dot(to.Normalized()) > -.35f ? 1f : .55f;
        return Far < range * Hero.Presence * behind;
    }

    /// <summary>The closest thing it should be afraid of, other than the hero.</summary>
    protected Node3D Predator(float range)
    {
        foreach (var node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node == this || node is not Node3D foe || node is Animal other && (other.Fallen || other.Kind == Kind || System.Array.IndexOf(other.Kind.Prey, Kind.Id) < 0 && other.Kind.Temper != Temper.Fierce)) continue;
            if (foe.GlobalPosition.DistanceSquaredTo(GlobalPosition) < range * range) return foe;
        }
        return null;
    }

    /// <summary>Someone in the herd has seen something.</summary>
    public virtual void Alarm(Vector3 from) { if (!Fallen) Fright = from; }

    protected void Warn(Vector3 from)
    {
        foreach (var node in GetTree().GetNodesInGroup(Group))
            if (node is Animal mate && mate != this && mate.Kind == Kind && mate.GlobalPosition.DistanceSquaredTo(GlobalPosition) < 22f * 22f) mate.Alarm(from);
    }

    /// <summary>A loud noise: an arrow in a tree, a hammer on a rock.</summary>
    public static void Noise(SceneTree tree, Vector3 at, float range)
    {
        foreach (var node in tree.GetNodesInGroup(Group))
            if (node is Animal { Fallen: false } one && one.Kind.Temper != Temper.Fierce && one.GlobalPosition.DistanceSquaredTo(at) < range * range) one.Alarm(at);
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
        if (on == IsInGroup("enemies")) return;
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
    public string Prompt => (Fallen ? "Take   " : "Catch   ") + (Kind.Loot.Length > 0 && Fallen ? string.Join(", ", Kind.Loot.Select(l => Items.Of(l.Id).Name + (l.Count > 1 ? $" ×{l.Count}" : ""))) : Fallen ? "Feathers" : Kind.Name);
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
