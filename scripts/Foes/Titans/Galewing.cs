using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.World;

namespace HeroQuest.Foes;

/// <summary>
/// Galewing: a nest on a ledge, and the ribs in it are not from sheep. It dives twice out of the height, a cry before each.
/// Then it hangs in the air for a moment, comes a third time close above the ground, lands, and beats three rows of
/// feathers out of its wings. An arrow while it hangs in the air brings it down. So does patience: after the last beat it
/// is out of breath.
/// </summary>
public partial class Galewing : Titan
{
    // [texts]
    public override string Epithet => "the storm that nests";
    public override string Farewell => "The wind goes on without it.";
    // [/texts]
    public override string Trophy => "gale_feather";
    public override Pickup.Treasure Vessel => Pickup.Treasure.BreathVessel;
    public override string Theme => "borrun";
    public override Vector3 LockPoint => Look.Bone("Hips");
    protected override float Rouses => 13f;
    protected override float Gravity => _air && !Fallen ? 0f : 24f;

    public enum Phase { Ground, Lift, Circle, Cry, Dive, Pull, Hang, Turn, Low, Land }
    public Phase Flight { get; private set; } = Phase.Ground;

    private const float High = 12f, Wide = 15f, Speed = 23f;
    private bool _air, _hit;
    private float _time, _angle;
    private int _dives, _gusts;
    private Vector3 _way, _goal;

    protected override float Girth => 1.3f;
    protected override bool Embodied => base.Embodied && !_air;
    protected override void Body() => AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = 1.3f }, Position = Vector3.Up * 1.3f });

    protected override void Anatomy()
    {
        Limb("Hips", 1.6f, 1f);
        Limb("Head", 1f, 1.5f);
        Limb("Neck", .9f, 1f);
        Limb("MidL", 1.1f, .5f);
        Limb("MidR", 1.1f, .5f);
    }

    protected override Verse Choose(float far) => null;

    private void Go(Phase phase, string clip, float speed = 1f)
    {
        (Flight, _time, _hit) = (phase, 0f, false);
        _air = phase != Phase.Ground;
        CollisionMask = _air && phase != Phase.Land ? 0 : Layers.World;
        CollisionLayer = _air ? 0 : Layers.Grille;
        Look.Play(clip, .2f, speed, true);
    }

    private float Ground(Vector3 at) => World.Island.Land.Current is { } land ? Mathf.Max(land.HeightAt(at.X, at.Z), Water.LevelAt(at)) : Home.Y;

    private void Glide(Vector3 to, float speed, float dt, float sharp = 3f)
    {
        Velocity = Velocity.Lerp((to - GlobalPosition).LimitLength(1f) * speed, 1f - Mathf.Exp(-sharp * dt));
        if (Flat(Velocity).Length() > 1f) Face(Flat(Velocity), dt, 4f);
    }

    protected override void Hunt(float dt)
    {
        _time += dt;
        if (Escaped && Flight is Phase.Ground or Phase.Circle) { GiveUp(); return; }
        if (!HeroAlive) return;
        var hero = Hero.GlobalPosition;
        switch (Flight)
        {
            case Phase.Ground:
                Steer(Vector3.Zero, 0f, dt);
                Look.Play("Idle", .2f);
                Face(ToHero, dt, Kind.Turn);
                // After the feathers it needs a moment. Whoever stands close is pecked at, once.
                if (_gusts > 0 && ToHero.Length() < 5.4f && Facing.Dot(ToHero.Normalized()) > .8f) { _gusts = -1; Answer(Kind.Of("Peck")); return; }
                if (_time > 1.3f) { _dives = _gusts = 0; Sfx.Play("vesper_flap", LockPoint, 6f, .5f); Go(Phase.Lift, "Fly", 1.3f); }
                break;
            case Phase.Lift:
                Velocity = Velocity.Lerp(Vector3.Up * 10f + Facing * 4f, 1f - Mathf.Exp(-2.5f * dt));
                if (GlobalPosition.Y > Mathf.Max(Ground(GlobalPosition), hero.Y) + High - 1f || _time > 2.2f) { _angle = Mathf.Atan2(GlobalPosition.Z - hero.Z, GlobalPosition.X - hero.X); Go(Phase.Circle, "Fly"); }
                break;
            case Phase.Circle:
                _angle += 10f / Wide * dt;
                Glide(hero + new Vector3(Mathf.Cos(_angle) * Wide, High, Mathf.Sin(_angle) * Wide), 14f, dt);
                if (_time > (_dives == 0 ? 2.4f : 1.5f)) { Say(("eagle_cry", 8f, .6f)); Go(Phase.Cry, "Cry"); }
                break;
            case Phase.Cry:
                Velocity = Velocity.Lerp(Vector3.Zero, 1f - Mathf.Exp(-5f * dt));
                Face(ToHero, dt, 9f);
                if (_time < .95f) break;
                _way = (hero + Vector3.Up * .8f - GlobalPosition).Normalized();
                Say(("vesper_dive", 4f, .7f));
                Go(Phase.Dive, "Dive");
                break;
            case Phase.Dive:
                Velocity = _way * Speed;
                Face(Flat(_way), dt, 30f);
                Claw(2);
                if (GlobalPosition.Y > Ground(GlobalPosition) + 1.2f && _time < 1.7f) break;
                Fx.Dust(GetParent(), GlobalPosition with { Y = Ground(GlobalPosition) }, 2.4f);
                Sfx.Play("vesper_flap", GlobalPosition, 6f, .6f);
                _dives++;
                Go(Phase.Pull, "Fly", 1.5f);
                break;
            case Phase.Pull:
                Velocity = Velocity.Lerp(Flat(_way).Normalized() * 9f + Vector3.Up * 13f, 1f - Mathf.Exp(-4f * dt));
                if (_time > 1.1f) { _angle = Mathf.Atan2(GlobalPosition.Z - hero.Z, GlobalPosition.X - hero.X); if (_dives < 2) Go(Phase.Circle, "Fly"); else Go(Phase.Hang, "Hover"); }
                break;
            case Phase.Hang:
                // Here an arrow decides it.
                Glide(hero + Flat(GlobalPosition - hero).Normalized() * 13f + Vector3.Up * 7.5f, 5f, dt);
                Face(ToHero, dt, 6f);
                if (_time > 2.1f) Go(Phase.Turn, "Glide");
                break;
            case Phase.Turn:
                // Out, and down to the ground.
                if (_time < dt * 1.5f) _goal = Tethered(hero + Flat(GlobalPosition - hero).Normalized() * 21f);
                Glide(_goal with { Y = Ground(_goal) + 1.5f }, 17f, dt, 4f);
                if (_time < 1.9f && GlobalPosition.DistanceTo(_goal with { Y = Ground(_goal) + 1.5f }) > 2.5f) break;
                Say(("eagle_cry", 8f, .75f));
                _way = Flat(hero - GlobalPosition).Normalized();
                Go(Phase.Low, "Glide", 1.2f);
                break;
            case Phase.Low:
                if (_time < .7f) { Velocity *= Mathf.Exp(-4f * dt); Face(ToHero, dt, 9f); _way = Flat(ToHero).Normalized(); break; }
                Velocity = _way * 19f + Vector3.Up * (Ground(GlobalPosition + _way * 2f) + .55f - GlobalPosition.Y) * 6f;
                Face(_way, dt, 20f);
                Claw(1);
                if (Mathf.PosMod(_time, .1f) < dt) Fx.Dust(GetParent(), GlobalPosition with { Y = Ground(GlobalPosition) + .05f }, 1.1f);
                if (_time < 2.3f && !(Flat(GlobalPosition - hero).Dot(_way) > 8f)) break;
                _goal = Landing(hero);
                Go(Phase.Land, "Hover", 1.3f);
                break;
            case Phase.Land:
                Glide(_goal + Vector3.Up * .2f, 8f, dt, 4f);
                Face(ToHero, dt, 5f);
                if (GlobalPosition.Y > Ground(GlobalPosition) + .6f && _time < 3f) break;
                Go(Phase.Ground, "Idle");
                Velocity = Vector3.Zero;
                Answer(Kind.Of("Gust"));
                break;
        }
    }

    /// <summary>Somewhere flat, some steps away from the hero.</summary>
    private Vector3 Landing(Vector3 hero)
    {
        for (int i = 0; i < 9; i++)
        {
            var way = Flat(GlobalPosition - hero).Normalized().Rotated(Vector3.Up, (i + 1) / 2 * (i % 2 == 0 ? .7f : -.7f));
            var at = Tethered(hero + way * 9.5f);
            if (World.Island.Land.Current is not { } land) return at with { Y = Home.Y };
            if (land.NormalAt(at.X, at.Z).Y > .86f && Mathf.Abs(land.HeightAt(at.X, at.Z) - hero.Y) < 4f && Water.LevelAt(at) < land.HeightAt(at.X, at.Z)) return at with { Y = land.HeightAt(at.X, at.Z) };
        }
        return Home;
    }

    private void Claw(int damage)
    {
        if (_hit || !HeroAlive || Hero.GlobalPosition.DistanceTo(GlobalPosition + Vector3.Up * .4f) > 2.3f) return;
        _hit = Smite(damage, 10f, true, GlobalPosition - Flat(_way) * 3f) != Struck.Missed;
    }

    protected override void Ends(Blow blow)
    {
        if (blow.Clip != "Down" || Fallen) return;
        _gusts = 0;
        (Flight, _time) = (Phase.Ground, .6f);
    }

    protected override void During(Blow blow, float t, float dt)
    {
        if (blow.Clip != "Gust") return;
        _time = 0f;
        for (int beat = 0; beat < 3; beat++)
        {
            if (!Passes(34 + beat * 30, dt)) continue;
            _gusts = 1;
            Say(("vesper_flap", 8f, .5f));
            Fx.Dust(GetParent(), GlobalPosition + Facing * 2.5f, 2.4f);
            var from = GlobalPosition + Vector3.Up * 1.3f + Facing * 2.2f;
            var to = from + Facing * 14f;
            to.Y = Ground(to) + .9f;
            // The gaps of one row are where the feathers of the next one fly.
            float shift = beat == 1 ? 8f : 0f;
            for (int i = -3; i <= 3; i++) Shot.Fly(this, Missile.Feather, from, to, 15f, i * 16f + shift);
            if (HeroAlive && ToHero.Length() < 14f && Facing.Dot(ToHero.Normalized()) > .5f && !Hero.Evading) Hero.Velocity += Facing * 5f;
        }
    }

    protected override float ShareOf(Part part, in HitInfo hit)
    {
        if (hit.Ranged && Flight == Phase.Hang && Now == null && part != null) CallDeferred(nameof(Plummet));
        return base.ShareOf(part, hit);
    }

    private void Plummet()
    {
        if (Fallen || Flight != Phase.Hang) return;
        Go(Phase.Ground, "Down");
        Velocity = Vector3.Down * 6f;
        Sfx.Play("borrun_crash", GlobalPosition, 4f, 1f);
        Answer(Kind.Of("Down"));
    }

    protected override void Retreat(float dt)
    {
        if (Flight == Phase.Ground && HomeFar < 2f && GlobalPosition.Y < Home.Y + 1.5f) { Health = MaxHealth; _air = false; Enter(Mode.Hidden); return; }
        if (Flight != Phase.Circle) Go(Phase.Circle, "Fly");
        bool above = HomeFar < 3f;
        Glide(Home + Vector3.Up * (above ? .3f : 9f), above ? 5f : 13f, dt);
        if (above && GlobalPosition.Y < Home.Y + .8f) { Go(Phase.Ground, "Idle"); Velocity = Vector3.Zero; }
    }

    protected override void GiveUp()
    {
        base.GiveUp();
        Go(Phase.Lift, "Fly");
    }

    protected override void Wake(bool calls)
    {
        base.Wake(calls);
        if (Flight != Phase.Ground) Go(Phase.Circle, "Fly");
        _time = 0f;
    }

    protected override Basis Tilt() => Flight == Phase.Dive && !Fallen ? new Basis(Vector3.Right, Mathf.Asin(Mathf.Clamp(_way.Y, -1f, 1f)) * .8f) : Basis.Identity;

    protected override void Die(Vector3 push)
    {
        base.Die(push);
        _air = false;
    }

    protected override void Move(float dt)
    {
        Velocity += Vector3.Down * Gravity * dt;
        if (Gravity > 0f && IsOnFloor()) Velocity = Velocity with { Y = Mathf.Max(Velocity.Y, -1f) };
        MoveAndSlide();
    }
}
