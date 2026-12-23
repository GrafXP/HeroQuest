using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Player;
using HeroQuest.World;

namespace HeroQuest.Dungeon;

/// <summary>
/// Shared body of the vault's monsters: model setup, clip playback, steering, facing and health.
/// Scenes need a "Collision" shape and "Visual/Model". Each creature runs its own state machine in Think.
/// </summary>
public abstract partial class Creature : CharacterBody3D, IHittable, ILockable, IHasHealth, IProvokable
{
    [Export] public int MaxHealth { get; set; } = 2;
    [Export] public float Gravity = 24f;
    [Export] public float TurnSharpness = 8f;
    [Export] public float Outline = .006f;

    public int Health { get; protected set; }
    public bool Fallen => Health <= 0;
    public virtual bool CanLock => !Fallen;
    public abstract bool Hostile { get; }
    public abstract Vector3 LockPoint { get; }
    public abstract Vector3 HealthBarPoint { get; }
    public Vector3 Facing => new(-Mathf.Sin(Yaw), 0, -Mathf.Cos(Yaw));
    public string Clip { get; private set; } = "";

    protected Node3D Visual { get; private set; }
    protected PlayerController Hero { get; private set; }
    protected float Yaw, StateTime;
    protected Vector3 Home;
    protected readonly RandomNumberGenerator Rng = new();
    protected abstract string[] LoopingClips { get; }
    /// <summary>Chance to drop a heart on defeat, if the hero is hurt.</summary>
    protected virtual float DropChance => .35f;
    private AnimationPlayer _anim;

    public override void _Ready()
    {
        Visual = GetNode<Node3D>("Visual");
        _anim = Visual.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        foreach (var name in _anim.GetAnimationList())
            _anim.GetAnimation(name).LoopMode = LoopingClips.Contains(name.ToString()) ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None;
        ToonMaterials.ApplyCreature(Visual, Outline, "Glow", "Core");
        Home = GlobalPosition;
        Yaw = GlobalRotation.Y;
        GlobalRotation = Vector3.Zero;
        Visual.Rotation = new Vector3(0, Yaw, 0);
        Health = MaxHealth;
        Rng.Randomize();
        AddToGroup("enemies");
        AddToGroup("lockable");
        AddToGroup("hittable");
        Play("Idle", 0f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Hero ??= GetTree().GetFirstNodeInGroup(Core.Groups.Player) as PlayerController;
        StateTime += dt;
        Think(dt);
        if (Gravity > 0f)
            Velocity = Velocity with { Y = IsOnFloor() && Velocity.Y <= 0f ? 0f : Velocity.Y - Gravity * dt };
        MoveAndSlide();
        Visual.Rotation = Visual.Rotation with { Y = Yaw };
    }

    protected abstract void Think(float dt);
    public abstract void Provoke();
    public abstract bool TakeHit(in HitInfo hit);

    protected void Say(string sound, float db = 0f, float pitch = 1f) => Sfx.Play(sound, LockPoint, db, pitch);
    /// <summary>0..1 through the current clip.</summary>
    protected float ClipPhase => (float)(_anim.CurrentAnimationPosition / _anim.CurrentAnimationLength);

    /// <summary>Health, flash and number for a blow that lands. Returns true when it was the last one.</summary>
    protected bool Hurt(int damage, bool heavy, float height)
    {
        Health = Mathf.Max(0, Health - damage);
        Fx.Flash(Visual);
        Fx.DamageNumber(this, damage, heavy, height);
        if (Health > 0) return false;
        CollisionLayer = 0;
        CollisionMask = Layers.World;
        RemoveFromGroup("hittable");
        if (Hero != null && Hero.Hearts < Hero.MaxHearts && Rng.Randf() < DropChance)
            Pickup.Drop(GetParent(), GlobalPosition);
        return true;
    }

    /// <summary>Fade a fallen creature into the floor, then remove it.</summary>
    protected void Sink(float after)
    {
        if (StateTime > after)
            Visual.Position += Vector3.Down * .4f * (float)GetPhysicsProcessDeltaTime();
        if (StateTime > after + 2.4f)
            QueueFree();
    }

    protected bool HeroAlive => Hero is { Hearts: > 0 };
    protected Vector3 ToHero => Hero == null ? Facing : Flat(Hero.GlobalPosition - GlobalPosition);

    protected bool Sees(float range, float near)
    {
        if (!HeroAlive || Mathf.Abs(Hero.GlobalPosition.Y - Home.Y) > 5f) return false;
        float dist = ToHero.Length();
        if (dist < near) return true;
        if (dist > range) return false;
        var ray = PhysicsRayQueryParameters3D.Create(LockPoint, Hero.GlobalPosition + Vector3.Up * 1.2f, Layers.World, new() { GetRid() });
        return GetWorld3D().DirectSpaceState.IntersectRay(ray).Count == 0;
    }

    protected void Steer(Vector3 direction, float speed, float dt, float accel = 14f)
    {
        var want = direction.LengthSquared() > 1e-4f ? direction.Normalized() * speed : Vector3.Zero;
        foreach (var node in GetTree().GetNodesInGroup(Core.Groups.Enemies))
        {
            if (node == this || node is not Node3D other) continue;
            var away = Flat(GlobalPosition - other.GlobalPosition);
            float d = away.Length();
            if (d is > .01f and < 1.2f) want += away / d * (1.2f - d) * 2.5f;
        }
        if (Gravity > 0f) want = Water.Ashore(this, want);
        var flat = Flat(Velocity).MoveToward(want, accel * dt);
        Velocity = new Vector3(flat.X, Velocity.Y, flat.Z);
    }

    protected void Face(Vector3 direction, float dt, float sharpness = -1f)
    {
        if (direction.LengthSquared() < 1e-4f) return;
        Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(-direction.X, -direction.Z), 1f - Mathf.Exp(-(sharpness < 0 ? TurnSharpness : sharpness) * dt));
    }

    protected static Vector3 Flat(Vector3 v) => new(v.X, 0, v.Z);

    protected void Play(string clip, float blend = .12f, bool restart = false, float speed = 1f)
    {
        _anim.SpeedScale = speed;
        if (Clip == clip && !restart && (_anim.IsPlaying() || !LoopingClips.Contains(clip))) return;
        bool same = Clip == clip;
        Clip = clip;
        _anim.Play(clip, blend);
        if (same) _anim.Seek(0, true);
    }
}
