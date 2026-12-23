using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;

namespace HeroQuest.Foes;

/// <summary>
/// Old Barrowback: a hill with a tree on it, until somebody comes close. Left foot, right foot, each with a ring to jump
/// over, then a bite, and after that the neck lies on the ground. Below two thirds it also rolls, three times straight
/// at the hero. A rock in its way turns it on its back.
/// </summary>
public partial class Barrowback : Titan
{
    // [texts]
    public override string Epithet => "the hill that walks";
    public override string Farewell => "The hill lies down, and this time it is one.";
    // [/texts]
    public override string Trophy => "barrow_twig";
    public override Vector3 LockPoint => Look.Bone(Now is { Clip: "Over" } ? "Hips" : "Head");

    private const float Spin = .6f, Speed = 14f, Far = 2.3f;
    private static readonly Verse Feet = new(0f, 13f, 2f, "StompL", "StompR", "Snap"), Rolls = new(0f, 60f, 2.6f, "Tuck", "Roll", "Roll", "Roll", "1.4");
    private bool _hit;

    protected override void Anatomy()
    {
        Limb("Head", 1.25f, 1f);
        Limb("Neck2", .95f, 1f);
        Limb("Neck1", 1f, 1f);
        foreach (var leg in new[] { "LoL0", "LoR0", "LoL1", "LoR1" }) Limb(leg, 1.1f, .5f);
        Limb("Back", 3.7f, 0f);
        Limb("Hips", 3.4f, 0f);
    }

    /// <summary>The belly is soft, but it shows it only when it lies on its back. Rolled up it is a ball of stone.</summary>
    protected override float ShareOf(Part part, in HitInfo hit) => Now switch
    {
        { Clip: "Over" } => part is { Bone: "Back" } ? 0f : 1f,
        { Clip: "Roll" or "Tuck" } => 0f,
        _ => base.ShareOf(part, hit),
    };

    protected override Verse Choose(float far)
    {
        bool angry = Health <= MaxHealth * 2 / 3;
        if (angry && (Verses % 2 == 1 || far > 18f)) return Rolls;
        return far <= Feet.Far ? Feet : null;
    }

    protected override Vector3 Target(Blow blow) => blow.Clip switch
    {
        "StompL" => Look.Bone("LoL0") with { Y = GlobalPosition.Y },
        "StompR" => Look.Bone("LoR0") with { Y = GlobalPosition.Y },
        _ => base.Target(blow),
    };

    protected override void Begins(Blow blow)
    {
        _hit = false;
        if (blow.Clip == "Roll") Say(("stone_slide", 4f, .55f));
    }

    protected override void During(Blow blow, float t, float dt)
    {
        if (blow.Clip != "Roll") return;
        if (t < Spin)
        {
            // It spins on the spot and takes aim. From then on it goes straight.
            Face(ToHero, dt, 5f);
            Heading = Facing;
            Velocity = Velocity with { X = 0f, Z = 0f };
            if (Mathf.PosMod(t, .12f) < dt) Fx.Dust(GetParent(), GlobalPosition - Heading * 2.6f, 1.3f);
            return;
        }
        Velocity = Heading * Speed + Vector3.Up * Velocity.Y;
        if (Mathf.PosMod(t, .14f) < dt) { Fx.Dust(GetParent(), GlobalPosition, 1.6f); DungeonDirector.Rumble(this, .1f, 30f); }
        if (!_hit && HeroAlive && ToHero.Length() < Kind.Radius + .75f && ToHeroFull.Y < 5f)
        {
            _hit = true;
            Smite(2, 13f, true, GlobalPosition - Heading * 2f);
        }
        if (t > Spin + .2f && Walled())
        {
            Sfx.Play("borrun_crash", GlobalPosition, 6f, .7f);
            Fx.Dust(GetParent(), GlobalPosition + Heading * 3f, 3f);
            DungeonDirector.Rumble(this, .3f, 50f);
            Velocity = -Heading * 3f + Vector3.Up * 4f;
            Answer(Kind.Of("Over"));
            return;
        }
        if (t < Spin + Far && !Straying(Heading)) return;
        Velocity = Velocity with { X = 0f, Z = 0f };
        Into = blow.Length;
    }
}
