using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>A creature with a room of its own (BossRoom), a name card, a health bar and its own music.</summary>
public abstract partial class Boss : Creature, IGiant
{
    public abstract string Title { get; }
    public abstract string Epithet { get; }
    /// <summary>"Borrun, the Wind-Eater".</summary>
    public string FullName
    {
        get
        {
            string epithet = Core.Lang.T(Epithet);
            return $"{Core.Lang.T(Title)}, {char.ToLowerInvariant(epithet[0])}{epithet[1..]}";
        }
    }
    /// <summary>Has not noticed the hero yet.</summary>
    public abstract bool Asleep { get; }
    /// <summary>Still in its opening act. The music starts when that ends.</summary>
    public virtual bool Waking => false;
    /// <summary>0 at the start of the fight. Higher stages add layers to the music.</summary>
    public virtual int Stage => Health <= MaxHealth / 2 ? 1 : 0;
    /// <summary>Which boss music plays, see Music.</summary>
    public virtual string Theme => "borrun";
    /// <summary>Title card for the victory.</summary>
    public virtual (string Title, string Text) Farewell => ("Victory", Core.Lang.T("{0} has fallen.", Core.Lang.T(Title)));
    /// <summary>Seconds from the last blow to the victory card.</summary>
    public virtual float DeathTime => 3.6f;

    public override bool Hostile => !Fallen && !Asleep;
    public override bool CanLock => !Fallen && !Asleep;
    protected override float DropChance => 0f;

    protected enum Blow { Missed, Landed, Guarded }
    private Skeleton3D _bones;
    private bool _hinted;

    public override void _Ready()
    {
        base._Ready();
        AddToGroup("boss");
        _bones = Visual.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();
    }

    /// <summary>Where a bone is right now.</summary>
    protected Vector3 Bone(string name) => _bones.GlobalTransform * _bones.GetBoneGlobalPose(_bones.FindBone(name)).Origin;

    /// <summary>The middle of the floor of its room.</summary>
    protected Vector3 Floor => GetParent<Node3D>().GlobalPosition;

    /// <summary>Hurt the hero if any part of him is within radius of a point. A shield can stop it, a roll slips through.</summary>
    protected Blow Smite(Vector3 at, float radius, float knockback, Vector3? way = null)
    {
        if (!HeroAlive || Hero.Evading) return Blow.Missed;
        var feet = Hero.GlobalPosition;
        var near = new Vector3(feet.X, Mathf.Clamp(at.Y, feet.Y + .2f, feet.Y + (Hero.Crouched ? 1f : 1.6f)), feet.Z);
        if (near.DistanceTo(at) > radius) return Blow.Missed;
        var push = way ?? Flat(feet - GlobalPosition).Normalized();
        var hit = new HitInfo { Source = this, Origin = feet - push * 1.5f, Direction = push, Damage = 1, Knockback = knockback, Heavy = true };
        bool guarded = Hero.Guards(hit.Origin);
        Hero.ReceiveHit(hit);
        return guarded ? Blow.Guarded : Blow.Landed;
    }

    protected Shockwave Wave(Vector3 at, float reach = 13f, float speed = 10f)
    {
        var wave = new Shockwave { Reach = reach, Speed = speed };
        GetParent().AddChild(wave);
        wave.GlobalPosition = at + Vector3.Up * .02f;
        return wave;
    }

    protected void WakeVents(float seconds)
    {
        foreach (var vent in GetTree().GetNodesInGroup("arena_vents").OfType<PulseVent>())
            if (vent.GlobalPosition.DistanceTo(Floor) < 26f) vent.Breathe(seconds);
    }

    /// <summary>Armour turns the blow: sparks, a clang, and a hint the first time.</summary>
    protected void Glance(in HitInfo hit, string hint, string sound = "clang")
    {
        var at = hit.Ranged ? hit.Point : hit.Origin + hit.Direction * 1.1f + Vector3.Up;
        Fx.Sparks(GetParent(), at, false);
        Sfx.Play(sound, at);
        if (_hinted) return;
        _hinted = true;
        DungeonDirector.Hud(this)?.Whisper(hint);
    }

    /// <summary>Two helpers at its sides, already on the hunt.</summary>
    protected void Summon(string scene, float apart)
    {
        var brood = GD.Load<PackedScene>(scene);
        foreach (float side in new[] { -1f, 1f })
        {
            var spawn = brood.Instantiate<Creature>();
            var at = GlobalPosition with { Y = Floor.Y + .4f } + Facing * 1.6f + Facing.Cross(Vector3.Up) * side * apart;
            spawn.Position = GetParent<Node3D>().ToLocal(at);   // before it enters the tree: it notes its home there
            GetParent().AddChild(spawn);
            spawn.Provoke();
        }
    }
}
