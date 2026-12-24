using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Monastery;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Mill;

/// <summary>
/// A flat ferry on a chain in a lock with two berths. Over the western one lies a beam that keeps it down, between them
/// stands a gate that it only passes while the water is low. So it has to change its berth first and rise afterwards.
/// </summary>
public partial class LockFerry : Node3D
{
    public Basin Lock;
    public float West, East, Middle, Low, High;
    /// <summary>The deck lies this far above the water, and cannot get above Lid in the western berth.</summary>
    public float Deck = 1f, Lid;
    public bool AtEast, Flooded, Here = true;
    public bool Moving { get; private set; }
    /// <summary>It lies high in the eastern berth.</summary>
    public bool Docked => Here && AtEast && !Moving && Lock.Still && Flooded;
    public event Action Raised;
    private AnimatableBody3D _hull;
    private float _x, _knock, _slide;
    private bool _was;
    public const float HalfLong = 3f, HalfWide = 3.6f;

    public override void _Ready()
    {
        _x = AtEast ? East : West;
        _hull = new AnimatableBody3D { Name = "Hull", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = true };
        _hull.AddToGroup("noclimb");
        _hull.AddToGroup("wood");
        VaultKit.Box(_hull, new Vector3(HalfLong * 2f, 1.5f, HalfWide * 2f), Vector3.Down * .75f);
        var paint = new Painter(563);
        for (int i = 0; i < 11; i++) paint.Beam(new Vector3(-HalfLong + .27f + i * .545f, -.06f, -HalfWide), new Vector3(-HalfLong + .27f + i * .545f, -.06f, HalfWide), .52f, .12f, Mason.Pine * paint.Range(.72f, 1f));
        foreach (int s in new[] { -1, 1 })
        {
            paint.Beam(new Vector3(-HalfLong, -.5f, s * (HalfWide - .08f)), new Vector3(HalfLong, -.5f, s * (HalfWide - .08f)), .2f, .9f, Mason.Tar);
            paint.Beam(new Vector3(s * (HalfLong - .08f), -.5f, -HalfWide), new Vector3(s * (HalfLong - .08f), -.5f, HalfWide), .2f, .9f, Mason.Tar);
            foreach (int e in new[] { -1, 1 }) paint.Shaft(new Vector3(s * 2.6f, 0, e * 3.2f), new Vector3(s * 2.6f, .5f, e * 3.2f), .13f, .1f, Mason.Oak, 8);
        }
        // An arrow of white paint through the low gate: that is the way it goes.
        paint.Quad(new Vector3(-1.6f, .012f, -.16f), new Vector3(.8f, .012f, -.16f), new Vector3(.8f, .012f, .16f), new Vector3(-1.6f, .012f, .16f), Chalk);
        paint.Tri(new Vector3(.7f, .013f, -.6f), new Vector3(1.8f, .013f, 0), new Vector3(.7f, .013f, .6f), Chalk);
        // Boxes at the southern rail: a step up to the quay.
        paint.Block(new Vector3(0, 0, 3f), new Vector3(3f, .62f, 1.1f), Mason.Oak, rough: .01f);
        foreach (int s in new[] { -1, 1 }) paint.Block(new Vector3(s * 1f, .05f, 3f), new Vector3(.12f, .6f, 1.16f), Mason.Iron, rough: .003f);
        VaultKit.Box(_hull, new Vector3(3f, .62f, 1.1f), new Vector3(0, .31f, 3f));
        _hull.AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
        AddChild(_hull);
        Lock.Go(Flooded ? High : Low, true);
        Lock.Settled += () => { if (Docked) Raised?.Invoke(); };
        Place();
        if (!Here) { _hull.Visible = false; _hull.CollisionLayer = 0; }
    }

    /// <summary>It drifts out of the screen into the western berth.</summary>
    public void Arrive()
    {
        if (Here) return;
        (Here, AtEast, Moving) = (true, false, true);
        _x = West - 9f;
        _hull.Visible = true;
        _hull.CollisionLayer = Layers.World;
        Place();
    }

    /// <summary>The paddle on the chain: to the other berth. In high water it only knocks against the gate.</summary>
    public void Haul()
    {
        if (!Here || Moving) return;
        if (Flooded || !Lock.Still) { Knock(); return; }
        AtEast = !AtEast;
        Moving = true;
        Sfx.Play("vane_turn", _hull.GlobalPosition, 2f, .7f);
    }

    public void Fill(bool on)
    {
        if (on == Flooded) return;
        if (Moving) { Knock(); return; }
        Flooded = on;
        Lock.Go(on ? High : Low);
        Sfx.Play(on ? "water_rise" : "water_fall", new Vector3((West + East) / 2f, Low, Middle), 2f);
    }

    private void Knock()
    {
        _knock = 1f;
        Sfx.Play("stone_knock", _hull.GlobalPosition, 0f, .6f);
        DungeonDirector.Rumble(this, .05f, 30f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (!Here) return;
        if (Moving)
        {
            float to = AtEast ? East : West;
            _slide = MoveToward(_slide, Min(2.6f, .5f + Abs(to - _x) * .9f), dt * 1.6f);
            _x = MoveToward(_x, to, _slide * dt);
            if (_x == to) { Moving = false; _slide = 0f; Sfx.Play("stone_knock", _hull.GlobalPosition, -4f, .7f); }
        }
        bool pressed = !AtEast && Lock.Level + Deck > Lid;
        if (pressed && !_was) Knock();
        _was = pressed;
        _knock = MoveToward(_knock, 0f, dt * 1.3f);
        Place();
    }

    private void Place()
    {
        float y = Lock.Level + Deck;
        if (!AtEast || _x < (West + East) / 2f) y = Min(y, Lid);
        _hull.Position = new Vector3(_x + .16f * _knock * Sin(_knock * 9f), y - .1f * _knock * Sin(_knock * Pi), Middle);
    }
}
