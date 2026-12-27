using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;

namespace HeroQuest.Foes;

/// <summary>
/// A giant of the open land. It sleeps in its lair and looks like a part of the country. Whoever comes too close wakes
/// it. It fights only around its lair: when the hero has gone far enough away, it turns back, lies down and heals.
/// Beaten once, it stays beaten. Each has its own order of verses, see Titans.
/// </summary>
public abstract partial class Titan : Foe, IGiant
{
    /// <summary>One place of its body that can be struck. share: how much of a blow gets through. 0 is stone.</summary>
    public sealed partial class Part : Area3D, IHittable, INamed, IHasHealth
    {
        public Titan Of;
        // Whoever aims at it reads the name and the life of the whole.
        public string Label => Of.Label;
        public int Health => Of.Health;
        public int MaxHealth => Of.MaxHealth;
        public Vector3 HealthBarPoint => Of.HealthBarPoint;
        public string Bone;
        public float Share, Lift;
        public bool TakeHit(in HitInfo hit) => Of.Touched(this, hit);
    }

    public static Foe Of(string id) => id switch
    {
        "barrowback" => new Barrowback(),
        "weft" => new Weft(),
        "harbour" => new Harbour(),
        "ninth" => new Ninth(),
        "skarn" => new Skarn(),
        _ => new Galewing(),
    };

    public static string Mark(string id) => "titan_" + id;

    /// <summary>The middle of its lair, if it does not sleep there.</summary>
    public Vector3? Middle;
    /// <summary>What comes after its name.</summary>
    public abstract string Epithet { get; }
    /// <summary>Said when it has fallen.</summary>
    public abstract string Farewell { get; }
    /// <summary>What it leaves behind besides the vessel, and which vessel that is.</summary>
    public abstract string Trophy { get; }
    public virtual Pickup.Treasure Vessel => Pickup.Treasure.HeartVessel;
    public string FullName => $"{Label}, {Lang.T(Epithet)}";
    public virtual string Theme => "borrun";
    public bool Waking => Current == Mode.Alert;
    public virtual int Stage => Health <= MaxHealth / 2 ? 1 : 0;
    /// <summary>How near one may come while it sleeps, metres from its middle.</summary>
    protected virtual float Rouses => Kind.Radius + 5.5f;
    /// <summary>It lies in wait, and nobody can tell it from a hill.</summary>
    public bool Sleeping => Current == Mode.Hidden;
    public override bool CanLock => !Fallen && !Sleeping && Look.Shown > .4f;
    public override bool Hostile => !Fallen && Current is not (Mode.Hidden or Mode.Return);

    protected readonly List<Part> Parts = new();
    protected int Verses { get; private set; }
    private float _struckAt = -9f, _painAt = -9f, _idle, _turning;
    private HitInfo? _pending;
    private Part _where;
    private int _stage;
    private bool _named;

    public override void _Ready()
    {
        base._Ready();
        AddToGroup(Groups.Boss);
        // The bars stop the hero, but not arrows and blades: those have to find a part of the body.
        CollisionLayer = Layers.Grille;
        CollisionMask = Layers.World;
        FloorSnapLength = .6f;
        Anatomy();
        Enter(Mode.Hidden);
        Look.Play(Bed, 0f);
    }

    protected override void Body()
    {
        float r = Kind.Radius;
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = r }, Position = Vector3.Up * r });
    }

    protected override uint Bulk => Layers.Grille;
    protected abstract void Anatomy();
    protected virtual string Bed => "Asleep";

    protected Part Limb(string bone, float radius, float share, float lift = 0f)
    {
        var part = new Part { Of = this, Bone = bone, Share = share, Lift = lift, CollisionLayer = Layers.Hittable, CollisionMask = 0, Monitoring = false, Name = "Part" + bone };
        part.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = radius } });
        AddChild(part);
        Parts.Add(part);
        return part;
    }

    /// <summary>Nothing can be struck at the moment: it is under the ground or high up.</summary>
    protected void Reach(bool on)
    {
        foreach (var part in Parts) part.CollisionLayer = on ? Layers.Hittable : 0;
        CollisionLayer = on ? Layers.Grille : 0;
        _reached = on;
    }

    private bool _reached = true;
    protected override bool Embodied => base.Embodied && _reached;

    public override void _PhysicsProcess(double delta)
    {
        if (HeroFar < 70f && !Fallen) foreach (var part in Parts) part.GlobalPosition = Look.Bone(part.Bone) + Vector3.Up * part.Lift;
        if (_pending is { } hit && !Fallen) Settle(hit);
        // Nobody wants to see the inside of a hill.
        var middle = GlobalPosition + Vector3.Up * Girth * 1.05f;
        Look.Veil = Wild.Eye.At.DistanceTo(middle) < Girth * 1.45f + .6f ? 1f : 0f;
        base._PhysicsProcess(delta);
    }

    // ---- sleep and waking ------------------------------------------------------------------------------------
    protected override void Think(float dt)
    {
        switch (Current)
        {
            case Mode.Hidden:
                Steer(Vector3.Zero, 0f, dt);
                Look.Play(Bed, .9f);
                if (HeroAlive && StateTime > 1f && ToHero.Length() < Rouses && Mathf.Abs(ToHeroFull.Y) < 14f) Wake(false);
                break;
            case Mode.Alert:
                Steer(Vector3.Zero, 0f, dt);
                if (Rising(dt)) Enter(Mode.Hunt);
                break;
            default:
                base.Think(dt);
                break;
        }
    }

    /// <summary>Its first act. True when that is over.</summary>
    protected virtual bool Rising(float dt) => StateTime >= Look.LengthOf("Wake");

    protected override void Wake(bool calls)
    {
        if (!Sleeping && Current != Mode.Return) return;
        bool slept = Sleeping;
        Enter(slept ? Mode.Alert : Mode.Hunt);
        Say(Kind.Alarm);
        DungeonDirector.Rumble(this, .22f, 40f);
        var hud = DungeonDirector.Hud(this);
        // Now one knows where it lives.
        if (World.Island.Land.Current != null) Chronicle.Discover(Mark(Kind.Id), Middle ?? GlobalPosition);
        if (!_named) hud?.Announce(Kind.Title, Epithet);
        _named = true;
        hud?.ShowBoss(this, FullName);
        if (slept && Look.Has("Wake")) Look.Play("Wake", .1f, 1f, true);
        _stage = 0;
        Verses = 0;
        _idle = 0f;
    }

    public override void Provoke() => Wake(false);
    public override void Rouse(float seconds) => Wake(false);

    /// <summary>The bar belongs to the giant that woke up last. When it is done, another one that still fights gets it.</summary>
    private void HandOver(Node from)
    {
        Titan next = null;
        foreach (var other in All) if (other is Titan { Fallen: false, Leaving: false, Sleeping: false } titan && titan != this && titan.Hostile) next = titan;
        DungeonDirector.Hud(from)?.ShowBoss(next, next?.FullName ?? "");
    }

    // ---- fight -------------------------------------------------------------------------------------------------
    /// <summary>What comes next at this distance, or null: then it goes on towards the hero.</summary>
    protected abstract Verse Choose(float far);

    /// <summary>Far enough away from the lair for it to let go.</summary>
    protected bool Escaped => !HeroAlive || HomeOfHeroFar > Mathf.Min(Kind.Leash + 28f, 90f);

    protected override void Hunt(float dt)
    {
        _idle += dt;
        // Out of reach on a rock for a long time: it loses interest as well.
        if (Escaped || Domain == null && _idle > 26f) { GiveUp(); return; }
        if (Stage > _stage)
        {
            _stage = Stage;
            Say(Kind.Alarm, 2f);
            Enraged();
        }
        var to = ToHero;
        float far = to.Length();
        var verse = Choose(far);
        Face(to, dt, Kind.Turn);
        if (verse != null)
        {
            Steer(Vector3.Zero, 0f, dt);
            // Whoever runs around it is not faster than its patience.
            if (Facing.Dot(to.Normalized()) < .93f && (_turning += dt) < 1.4f) { Look.Play(Look.Has("Walk") ? "Walk" : "Idle", .3f, .8f); return; }
            _idle = _turning = 0f;
            Verses++;
            Recite(verse);
            return;
        }
        Steer(Facing, Kind.Walk * 1.15f, dt, 6f);
        Pace();
    }

    protected virtual void Enraged() { }

    protected virtual void GiveUp()
    {
        Enter(Mode.Return);
        HandOver(this);
    }

    protected override void Retreat(float dt)
    {
        var to = Flat(Home - GlobalPosition);
        Steer(Bypass.Around(this, to.Normalized(), dt), Kind.Walk * 1.5f, dt);
        Face(Flat(Velocity), dt, Kind.Turn);
        Pace();
        // Cannot find the way: nobody has to see how it gets there.
        if (StateTime > 25f && (HeroFar > 45f || !Wild.Eye.Sees(LockPoint))) { GlobalPosition = Home; ResetPhysicsInterpolation(); to = Vector3.Zero; }
        if (to.Length() > 1.2f)
        {
            // It is easily talked into going on.
            if (StateTime > 2f && HeroAlive && HomeOfHeroFar < Kind.Leash * .8f && HeroFar < 24f) Wake(false);
            return;
        }
        Health = MaxHealth;
        Enter(Mode.Hidden);
    }

    /// <summary>It never leaves the ground it knows.</summary>
    protected Vector3 Tethered(Vector3 at)
    {
        var (middle, reach) = Patch;
        var out_ = Flat(at - middle);
        return out_.Length() <= reach ? at : (middle + out_.Normalized() * reach) with { Y = at.Y };
    }

    protected override Vector3 Allowed(Vector3 at) => Tethered(at);

    private (Vector3 Middle, float Reach) Patch => Domain ?? (Home, Kind.Leash);
    protected bool Straying(Vector3 way) => Flat(GlobalPosition - Patch.Middle).Length() > Patch.Reach && way.Dot(Flat(GlobalPosition - Patch.Middle)) > 0f;

    // ---- being hit -----------------------------------------------------------------------------------------------
    /// <summary>One swing can touch several parts. Only the best of them counts.</summary>
    private bool Touched(Part part, in HitInfo hit)
    {
        if (Fallen || !hit.Ranged && Clock - _struckAt < .16f) return false;
        if (_pending == null || Worth(part, hit) > Worth(_where, _pending.Value)) (_pending, _where) = (hit, part);
        return Worth(part, hit) > 0f;
    }

    private float Worth(Part part, in HitInfo hit) => ShareOf(part, hit) * hit.Damage;
    protected virtual float ShareOf(Part part, in HitInfo hit) => part?.Share ?? .5f;

    private void Settle(HitInfo hit)
    {
        float share = ShareOf(_where, hit);
        _pending = null;
        if (!hit.Ranged) _struckAt = Clock;
        if (Sleeping || Current == Mode.Return) Wake(false);
        if (share <= 0f) { Glance(hit); return; }
        bool open = Bared;
        int damage = Mathf.Max(1, Mathf.RoundToInt(hit.Damage * share * (open ? 2f : 1f)));
        Hurt(damage, open || hit.Heavy, _where?.GlobalPosition ?? LockPoint);
    }

    private bool _hinted;
    private void Glance(in HitInfo hit)
    {
        var at = hit.Ranged ? hit.Point : hit.Origin + hit.Direction * 1.1f + Vector3.Up;
        Fx.Sparks(GetParent(), at, false);
        Sfx.Play("clang", at, -2f, .8f);
        if (_hinted) return;
        _hinted = true;
        Hero?.Remark("Hard as stone there. It must have a softer side.", true);
    }

    public override void Bruise(int damage) => Hurt(damage, false, LockPoint);

    protected void Hurt(int damage, bool heavy, Vector3 at)
    {
        if (Fallen) return;
        Health = Mathf.Max(0, Health - damage);
        Fx.Flash(Look.Root);
        Fx.DamageNumber(this, damage, heavy, Mathf.Clamp(at.Y - GlobalPosition.Y + 1f, 1.5f, Kind.Height));
        if (Health == 0) { Die(Vector3.Zero); return; }
        if (Clock - _painAt < 1.4f) return;
        _painAt = Clock;
        Say(Kind.Pain);
    }

    /// <summary>A stone thrown back, or something from the hands that found no particular part.</summary>
    public override bool TakeHit(in HitInfo hit) => Touched(null, hit);

    // ---- fire --------------------------------------------------------------------------------------------------------
    private float _singed;
    public override void Ignite() { }

    protected void Singe(float dt)
    {
        _singed -= dt;
        if (!Kind.Burns || _singed > 0f || Fallen || Hero is not { Brandishing: true }) return;
        foreach (var part in Parts)
        {
            if (part.Share <= 0f || part.GlobalPosition.DistanceTo(Hero.TorchFlame) > 1.9f) continue;
            _singed = 1.1f;
            VaultKit.Shatter(GetParent(), Hero.TorchFlame, VaultKit.Flame, 16, 4f, true);
            Hurt(2, false, part.GlobalPosition);
            return;
        }
    }

    // ---- the end --------------------------------------------------------------------------------------------------------
    protected override void Die(Vector3 push)
    {
        base.Die(Vector3.Zero);
        Reach(false);
        CollisionMask = Layers.World;
        Music.Sting("boss_won");
        DungeonDirector.Rumble(this, .3f, 60f);
        HandOver(this);
        DungeonDirector.Hud(this)?.Announce(Kind.Title, Farewell);
        // What it has called or laid goes with it.
        foreach (var other in All.ToArray()) if (other != this && Band != 0 && other.Band == Band && !other.Fallen) other.Leave();
    }

    /// <summary>Whoever has brought it here decides what it leaves behind: see Threats.</summary>
    protected override void Spoils() { }

    protected override void Lie(float dt)
    {
        Steer(Vector3.Zero, 0f, dt, 7f);
        if (StateTime > 6.5f) { Look.Root.Position += Vector3.Down * dt * Kind.Height * .16f; Look.Want = 0f; }
        if (StateTime > 11f) QueueFree();
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        if (!Sleeping && !Fallen && Hero != null && IsInstanceValid(Hero) && Hero.IsInsideTree()) HandOver(Hero);
    }
}
