using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;

namespace HeroQuest.Foes;

/// <summary>
/// Skarn lives below a ring of warm ground in the snow. It circles under the earth, comes up where one stands, and bites
/// left, right and straight ahead: after the third one its head stays down. Then it breathes embers from left to right
/// and is gone again. Below half of its life the first rise is a feint.
/// </summary>
public partial class Skarn : Titan
{
    // [texts]
    public override string Epithet => "the fire under the snow";
    public override string Farewell => "The ground is only warm now.";
    // [/texts]
    public override string Trophy => "skarn_tooth";
    public override Vector3 LockPoint => Look.Bone("Head");
    protected override string Bed => "Gone";
    protected override float Rouses => 13f;
    protected override float Gravity => 0f;
    public override bool CanLock => base.CanLock && !_under;

    private static readonly Verse Once = new(0f, 60f, .8f, "Gone", "Rise", "BiteL", "BiteR", "BiteM", "Breath", "Sink");
    private static readonly Verse Twice = new(0f, 60f, .8f, "Gone", "Rise", "Sink", "Gone", "Rise", "BiteL", "BiteR", "BiteM", "Breath", "Sink");
    /// <summary>It follows below the ground until then. From there on it stays where it is, and the earth trembles.</summary>
    private const float Follows = 2.25f;
    private bool _under = true;
    private float _way;

    protected override float Girth => 1.25f;
    protected override void Body() => AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 1.25f, Height = 6f }, Position = Vector3.Up * 2.6f });

    protected override void Anatomy()
    {
        Limb("Head", 1.75f, 1f, .4f);
        Limb("S6", 1.2f, 1f);
        Limb("S4", 1.2f, .5f);
        Limb("S2", 1.2f, .5f);
        Limb("S1", 1.3f, .5f);
        Limb("S0", 1.3f, .5f);
        Reach(false);
    }

    protected override bool Rising(float dt)
    {
        if (StateTime < dt * 1.5f) { Keep(Sfx.Play("borrun_inhale", GlobalPosition, 6f, .6f)); }
        Boil(dt, GlobalPosition);
        return StateTime > 1.4f;
    }

    protected override Verse Choose(float far) => Stage > 0 ? Twice : Once;

    protected override void Hunt(float dt)
    {
        // It does not walk. From the ground to the ground.
        Steer(Vector3.Zero, 0f, dt);
        if (Escaped) { GiveUp(); return; }
        Yaw = Mathf.Atan2(-ToHero.X, -ToHero.Z);
        base.Hunt(dt);
    }

    protected override void Retreat(float dt)
    {
        Under(true);
        Look.Play("Gone", .2f);
        GlobalPosition = GlobalPosition.MoveToward(Home, 9f * dt);
        if (GlobalPosition.DistanceTo(Home) > .5f) return;
        Health = MaxHealth;
        Enter(Mode.Hidden);
    }

    private void Under(bool on)
    {
        if (_under == on) return;
        _under = on;
        Reach(!on);
    }

    private float Ground(Vector3 at) => World.Island.Land.Current is { } land ? land.HeightAt(at.X, at.Z) : Home.Y;

    private void Boil(float dt, Vector3 at)
    {
        if (Mathf.PosMod(Clock, .13f) >= dt) return;
        Fx.Dust(GetParent(), at with { Y = Ground(at) + .05f }, 1.7f);
        VaultKit.Shatter(GetParent(), at with { Y = Ground(at) + .2f }, new Color("ff8a2a"), 6, 4f, true);
        DungeonDirector.Rumble(this, .07f, 18f);
    }

    protected override void Begins(Blow blow)
    {
        if (blow.Clip == "Gone") Under(true);
        if (blow.Clip == "Rise") { Under(false); Yaw = Mathf.Atan2(-ToHero.X, -ToHero.Z); }
    }

    protected override void Ends(Blow blow) { if (blow.Clip == "Sink") Under(true); }

    protected override void During(Blow blow, float t, float dt)
    {
        switch (blow.Clip)
        {
            case "Gone":
                if (t < Follows && HeroAlive)
                {
                    var to = Tethered(Hero.GlobalPosition);
                    var at = GlobalPosition.MoveToward(to with { Y = GlobalPosition.Y }, 9.5f * dt);
                    GlobalPosition = at with { Y = Ground(at) };
                    if (Mathf.PosMod(t, .1f) < dt) Fx.Dust(GetParent(), GlobalPosition + Vector3.Up * .05f, 1f);
                }
                else Boil(dt, GlobalPosition);
                break;
            case "Breath":
                // Every third frame an ember, from the hero's left to the right.
                float f = t * 30f;
                if (f is < 34f or > 84f || Mathf.PosMod(f, 2.6f) >= dt * 30f) break;
                float turn = Mathf.Lerp(-52f, 52f, (f - 34f) / 50f);
                var way = Facing.Rotated(Vector3.Up, Mathf.DegToRad(turn));
                var goal = GlobalPosition + way * (7.5f + 4.5f * Mathf.PosMod(_way++ * .618f, 1f));
                Shot.Fly(this, Missile.Ember, Look.Bone("Head") + way * 1.4f, goal with { Y = Ground(goal) }, 13f);
                if (Mathf.PosMod(f, 10f) < 2.6f) Sfx.Play("torch_light", LockPoint, 0f, .6f);
                break;
        }
    }

    protected override void Move(float dt) { }
}
