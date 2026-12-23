using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.World;
using static HeroQuest.World.Painter;

namespace HeroQuest.Foes;

/// <summary>
/// The Ninth Stone: one too many in a circle. A slow fist, another one, a sweep. The fist that struck stays in the ground
/// for two seconds. From afar it throws. Below half of its life it falls to pieces, and eight stones rise around the hero
/// and close in. Where the ninth would stand is the way out, and that is always towards the middle of its circle.
/// </summary>
public partial class Ninth : Titan
{
    // [texts]
    public override string Epithet => "that nobody has counted";
    public override string Farewell => "Eight stones, as in the old maps.";
    // [/texts]
    public override string Trophy => "ninth_chip";
    public override string Theme => "curfew";
    public override int Stage => Health <= MaxHealth / 4 ? 2 : Health <= MaxHealth / 2 ? 1 : 0;
    public override Vector3 LockPoint => Look.Bone(Now is { Clip: "FistL" } ? "HandL" : Now is { Clip: "FistR" } ? "HandR" : "Chest");

    private static readonly Verse Fists = new(0f, 11.5f, 1.7f, "FistR", "FistL", "Sweep"), Throws = new(9f, 40f, 1.2f, "Hurl"), Falls = new(0f, 40f, 1.4f, "Alert");
    private const float Apart = .8f, Starts = 1.7f, Closed = 3.3f, Circle = 7.5f;
    private readonly List<MeshInstance3D> _stones = new();
    private Vector3 _middle;
    private float _gap;
    private bool _hit;
    private static Mesh _menhir;

    protected override float Girth => 1.5f;
    protected override void Body() => AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 1.5f, Height = 6f }, Position = Vector3.Up * 3f });

    protected override void Anatomy()
    {
        Limb("HandR", 1.5f, 1f);
        Limb("HandL", 1.5f, 1f);
        Limb("ForeR", 1.2f, 1f);
        Limb("ForeL", 1.2f, 1f);
        Limb("ShinR", 1.1f, .5f);
        Limb("ShinL", 1.1f, .5f);
        Limb("Chest", 2f, .6f);
        Limb("Head", 1.2f, 1.5f);
    }

    protected override Verse Choose(float far)
    {
        if (Stage > 0 && Verses % 3 == 2) return Falls;
        return far <= Fists.Far ? Fists : Throws;
    }

    protected override Vector3 Target(Blow blow) => blow.Clip switch
    {
        "FistR" => Look.Bone("HandR") with { Y = GlobalPosition.Y },
        "FistL" => Look.Bone("HandL") with { Y = GlobalPosition.Y },
        _ => base.Target(blow),
    };

    protected override Vector3 Muzzle(Blow blow) => Look.Bone("HandR") + Facing * 1.2f;

    protected override void During(Blow blow, float t, float dt)
    {
        if (blow.Clip != "Alert") return;
        if (Passes(24, dt)) FallApart();
        if (t < Apart || _stones.Count == 0) return;
        // Up out of the ground, a moment to look for the gap, then all of them at once.
        float up = Mathf.SmoothStep(Apart, Apart + .5f, t), shut = Mathf.Pow(Mathf.Clamp((t - Starts) / (Closed - Starts), 0f, 1f), 2f);
        for (int i = 0; i < _stones.Count; i++)
        {
            var way = Vector3.Forward.Rotated(Vector3.Up, _gap + (i + 1) * Mathf.Tau / 9f);
            var at = _middle + way * Mathf.Lerp(Circle, .9f, shut);
            at.Y = Ground(at) - 3.4f * (1f - up);
            _stones[i].GlobalPosition = at;
            _stones[i].Rotation = new Vector3(-.12f * shut, Mathf.Atan2(-way.X, -way.Z), 0);
            if (_hit || t < Starts || !HeroAlive || Flat(Hero.GlobalPosition - at).Length() > 1.15f) continue;
            _hit = true;
            Smite(1, 8f, true, _middle + way * Circle);
        }
        if (Passes((int)(Closed * 30f), dt)) Gather();
    }

    private float Ground(Vector3 at) => World.Island.Land.Current is { } land ? land.HeightAt(at.X, at.Z) : GlobalPosition.Y;

    private void FallApart()
    {
        Sfx.Play("wall_break", LockPoint, 6f, .6f);
        VaultKit.Shatter(GetParent(), Look.Bone("Chest"), new Color("8d8f90"), 50, 8f);
        Look.Show(0f);
        Reach(false);
        _hit = false;
        _middle = Tethered(HeroAlive ? Hero.GlobalPosition : GlobalPosition);
        _middle.Y = Ground(_middle);
        var home = Flat((Middle ?? Home) - _middle);
        // No stone towards the middle of the circle.
        _gap = home.LengthSquared() > 1f ? Mathf.Atan2(-home.X, -home.Z) : 0f;
        for (int i = 0; i < 8; i++)
        {
            var stone = new MeshInstance3D { Mesh = _menhir ??= Menhir() };
            GetParent().AddChild(stone);
            stone.GlobalPosition = _middle + Vector3.Down * 6f;
            _stones.Add(stone);
        }
        Keep(Sfx.Play("stone_slide", _middle, 6f, .6f));
    }

    private void Gather()
    {
        Clear();
        GlobalPosition = _middle;
        ResetPhysicsInterpolation();
        Look.Show(1f);
        Reach(true);
        Sfx.Play("borrun_stomp", _middle, 8f, .6f);
        Fx.Dust(GetParent(), _middle, 3f);
        DungeonDirector.Rumble(this, .3f, 40f);
        if (HeroAlive && Flat(Hero.GlobalPosition - _middle).Length() < 3.2f) Smite(2, 12f, true, _middle);
        Wave(_middle, 9f);
        Look.Play("Hit", 0f, .5f, true);
    }

    private void Clear()
    {
        foreach (var stone in _stones) if (IsInstanceValid(stone)) stone.QueueFree();
        _stones.Clear();
    }

    protected override void Ends(Blow blow)
    {
        if (blow.Clip != "Alert") return;
        if (_stones.Count > 0) { Clear(); if (!Fallen) { Look.Show(1f); Reach(true); } }
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        Clear();
    }

    private static Mesh Menhir()
    {
        var paint = new Painter(909);
        paint.Menhir(Vector3.Down * .5f, new Vector3(1.5f, 3.9f, 1f), 0f, Paint("8a8c8b"));
        return paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") });
    }
}
