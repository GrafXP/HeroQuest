using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;

namespace HeroQuest.Player;

/// <summary>What the hero sounds like: footsteps by ground, swings by weapon, the wind in the ears. Levels are in SoundBank.</summary>
public partial class PlayerController
{
    private SoundLoop _rush;
    private bool _swung, _winded;

    private bool Bladed => Weapon.Id is WeaponId.Sword or WeaponId.Greatsword;

    private void InitSound()
    {
        Sfx.Wake(GetTree());
        _rush = SoundLoop.On(this, "glide_wind", 0f, Vector3.Up * 1.8f, .35f);
        _animator.Stepped += Step;
    }

    private void Say(string sound, float db = 0f, float pitch = 1f) => Sfx.Play(sound, GlobalPosition + Vector3.Up, db, pitch);

    private void TickSound(float dt)
    {
        // Air rushes past under the glider, and past anyone who falls far enough.
        float speed = Velocity.Length();
        _rush.Level = Current == State.Glide ? Mathf.Clamp(.35f + speed / 16f, 0f, 1f) : Current is State.Air or State.JumpAttack ? Mathf.Clamp((-Velocity.Y - 10f) / 18f, 0f, 1f) : 0f;
        _rush.Pitch = .85f + Mathf.Min(speed, 24f) * .02f;
        if (Exhausted && !_winded) Sfx.Ui("exhausted");
        _winded = Exhausted;
    }

    private void Step()
    {
        if (Current is State.Climb) { Say("climb_grab"); return; }
        if (Current is not (State.Move or State.Block or State.Aim) || !IsOnFloor()) return;
        float pace = HorizontalSpeed;
        if (pace < .4f) return;
        float stride = Mathf.Clamp((pace - 1f) / 6f, 0f, 1f);
        float db = _crouched ? -12f : Mathf.Lerp(-6f, 1f, stride);
        Contact(db, Mathf.Lerp(.96f, 1.025f, stride));
    }

    private void Contact(float db, float pitch)
    {
        if (_wasWet) Wade(_water, db, pitch);
        else Sfx.Play(Ground(), GlobalPosition, db, pitch);
    }

    private void LandingSound()
    {
        // The fall can cross the waterline and hit the bottom in one physics tick.
        // TickWater sampled the feet before the move, so check the new position too.
        if (_wasWet) return;
        if (World.Water.At(GlobalPosition, out var water) && water.Level - GlobalPosition.Y > WetFeet)
        {
            Wade(water, 0f, .93f, _peakFallSpeed);
            return;
        }
        Sfx.Play(Ground(), GlobalPosition, _peakFallSpeed > 5f ? 2f : 0f, .93f);
        if (_peakFallSpeed > 5f) Say(_peakFallSpeed > HardLandingSpeed ? "land_hard" : "land");
    }

    /// <summary>The footstep for what is underfoot. The course's ground shader knows its own surface.</summary>
    private string Ground()
    {
        var feet = GlobalPosition + Vector3.Up * .3f;
        var hit = Ray(feet, feet + Vector3.Down);
        if (hit.Count == 0) return "step_stone";
        var ground = hit["collider"].AsGodotObject();
        if (ground is Node deck && deck.IsInGroup("wood")) return "step_wood";
        if (ground is Node straw && straw.IsInGroup("straw")) return "step_grass";
        if (Ambience.AreaOf(GetTree()) == Area.Vault) return "step_stone";
        if (ground is Node beach && beach.IsInGroup("sand")) return "step_sand";
        if (World.Island.Land.Current is { } land)
        {
            if (ground is not Node soil || !soil.IsInGroup(World.Island.Ground.Group) || ((Vector3)hit["normal"]).Y < .74f) return "step_stone";
            float x = GlobalPosition.X, z = GlobalPosition.Z;
            if (land.Sample(land.B, 2, x, z) > .5f) return "step_snow";
            if (land.Sample(land.B, 1, x, z) > .5f) return "step_sand";
            return land.Sample(land.B, 0, x, z) > .4f || land.Sample(land.A, 3, x, z) > .5f ? "step_earth" : "step_grass";
        }
        var paint = (ground switch
        {
            CsgBox3D box => box.Material,
            CsgCylinder3D disc => disc.Material,
            _ => null,
        }) as ShaderMaterial;
        if (paint == null)
        {
            // The hill: grass where it is flat enough to stand, rock on its ledges.
            for (var n = ground as Node; n != null; n = n.GetParent())
                if (n is World.ToonModel) return ((Vector3)hit["normal"]).Y > .86f ? "step_grass" : "step_stone";
            return "step_stone";
        }
        return paint.GetShaderParameter("surface").AsInt32() switch
        {
            0 => OnTrail(GlobalPosition) ? "step_earth" : "step_grass",
            2 => "step_earth",
            4 => "step_grass",
            _ => "step_stone",
        };
    }

    /// <summary>The two paths through the meadow, as field() in proto_grid.gdshader draws them.</summary>
    private static bool OnTrail(Vector3 at)
    {
        float a = Mathf.Abs(at.X - 1.32f * Mathf.Sin(.21f * at.Z)) + Mathf.Max(0f, Mathf.Abs(at.Z) - 40f);
        float b = Mathf.Abs(at.Z + 3.2f * Mathf.Sin(.18f * at.X) + .13f * at.X) + Mathf.Max(0f, Mathf.Abs(at.X) - 32f);
        return Mathf.Min(Mathf.Min(a, b), new Vector2(at.X, at.Z).Length() - 1.45f) < 1.2f;
    }

    /// <summary>Start the whoosh early enough that it is loudest while the blade can hit.</summary>
    private void SwingSound(AttackDef a, float t)
    {
        if (_swung) return;
        var (sound, lead) = Current switch
        {
            State.JumpAttack => ("plunge", .1f),
            State.Spin => ("swing_spin", .1f),
            _ when a.Length > 0f => ("swing_thrust", .03f),
            _ when Weapon.Id is WeaponId.Greatsword or WeaponId.Axe => ("swing_heavy", .15f),
            _ => ("swing_light", .06f),
        };
        if (t < a.HitStart - lead) return;
        _swung = true;
        // Finishers have more behind them. The greatsword moves the most air.
        bool finisher = a.Damage > 1 && ComboIndex == 2;
        Say(sound, finisher ? 1.5f : 0f, (Weapon.Id == WeaponId.Greatsword ? .84f : 1f) * (finisher ? .94f : 1f));
    }

    /// <summary>Steel meets bark, shell or mask. Straw, stone and clay answer for themselves.</summary>
    private static void StruckSound(Node3D target, int damage)
    {
        if (target is not IHasHealth || target is TrainingDummy) return;
        Sfx.Play(damage > 1 ? "hit_heavy" : "hit_light", target.GlobalPosition + Vector3.Up, damage > 2 ? 0f : damage > 1 ? -2f : 0f);
    }
}
