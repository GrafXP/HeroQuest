using System.Collections.Generic;
using Godot;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Foes;

namespace HeroQuest.Player;

/// <summary>
/// Keeps the hero and his enemies out of each other. It runs after everybody has moved: whoever has come too close is set
/// back, and the hero remembers how much room he has in front of him, so that his next step ends there. Whoever has moved
/// gives way; whoever leaps comes down in front of him, and whoever charges throws him aside.
/// </summary>
public partial class Elbowroom : Node
{
    private const float Near = 5f, Hero = .3f, Air = .14f;
    /// <summary>From here on a new kind is measured, one in a step: not in the moment in which it reaches him.</summary>
    private const float Ahead = 45f;
    /// <summary>A body never takes more than this beyond its pillar. What reaches further may touch.</summary>
    private const float Most = .85f;

    private sealed class Guest { public Girth Body; public bool Ready; public float Pillar, Berth = -1f; public ulong Seen; }

    /// <summary>Everybody close by: the way out, away from him, and the metres that are left.</summary>
    public readonly List<(Vector3 Out, float Gap)> Crowd = new();
    /// <summary>For the tests, in milliseconds: the longest time for which measuring a kind has held up the game.</summary
    public float Longest => Girth.Took;
    private readonly Dictionary<ulong, Guest> _guests = new();
    private readonly List<ulong> _gone = new();
    private PlayerController _hero;

    public override void _Ready()
    {
        _hero = GetParent<PlayerController>();
        ProcessPhysicsPriority = 50;
    }

    private static float PillarOf(Node3D enemy)
    {
        foreach (var child in enemy.GetChildren())
            if (child is CollisionShape3D { Shape: { } shape } at)
                return new Vector2(at.Position.X, at.Position.Z).Length() + shape switch { CapsuleShape3D c => c.Radius, SphereShape3D s => s.Radius, CylinderShape3D c => c.Radius, BoxShape3D b => Mathf.Min(b.Size.X, b.Size.Z) / 2f, _ => .4f };
        return .4f;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        ulong now = Engine.GetPhysicsFrames();
        Crowd.Clear();
        if (!_hero.TakesRoom) return;
        bool measured = false;
        foreach (var node in GetTree().GetNodesInGroup(Groups.Enemies))
        {
            if (node is not CharacterBody3D enemy) continue;
            float square = enemy.GlobalPosition.DistanceSquaredTo(_hero.GlobalPosition);
            if (square > Near * Near)
            {
                if (!measured && square < Ahead * Ahead) measured = Girth.Learn(enemy);
                continue;
            }
            // The giants have pillars that fit them, and weak spots that lie close to their body or below it.
            if (enemy is IGiant) continue;
            var foe = enemy as Foe;
            if ((foe != null ? !foe.Solid : (enemy.CollisionLayer & Layers.Enemy) == 0) || enemy is IHasHealth { Health: <= 0 }) continue;
            if (!_guests.TryGetValue(enemy.GetInstanceId(), out var guest)) _guests[enemy.GetInstanceId()] = guest = new Guest { Pillar = PillarOf(enemy) };
            if (!guest.Ready) guest.Body = Girth.Of(enemy, out guest.Ready);
            Part(enemy, foe, guest, dt, now);
        }
        if (now % 600 != 0) return;
        foreach (var (id, guest) in _guests) if (now - guest.Seen > 600) _gone.Add(id);
        foreach (ulong id in _gone) _guests.Remove(id);
        _gone.Clear();
    }

    private void Part(CharacterBody3D enemy, Foe foe, Guest guest, float dt, ulong now)
    {
        var off = _hero.GlobalPosition - enemy.GlobalPosition;
        // High above its back, or far below.
        float tall = foe != null ? foe.Kind.Height * foe.Size : 1.8f;
        if (off.Y > Mathf.Max(tall, 1f) || off.Y < -2f) return;
        float far = new Vector2(off.X, off.Z).Length();
        var out_ = far > .03f ? new Vector3(off.X, 0, off.Z) / far : -_hero.Facing;
        float core = guest.Pillar + Hero, body = guest.Body == null ? core : guest.Body.Reach(enemy.GlobalPosition, out_, _hero.GlobalPosition.Y) + Hero;
        body = Mathf.Clamp(body + Air, core + Air, core + Most);
        // It breathes and nods. The hero does not nod with it.
        guest.Berth = guest.Berth < 0f || now - guest.Seen > 3 ? body : Mathf.MoveToward(guest.Berth, body, (body > guest.Berth ? 7f : 1.4f) * dt);
        guest.Seen = now;
        float gap = far - guest.Berth;
        bool aloft = foe is { Aloft: true }, charges = foe is { Charging: true };
        if (!aloft && !charges) Crowd.Add((out_, gap));
        if (gap >= 0f) return;

        // Whoever has moved gives way.
        bool he = _hero.Velocity.Dot(-out_) > .4f, it = enemy.Velocity.Dot(out_) > .4f;
        bool planted = foe is { Kind.Way: Way.Root };
        float mine = planted || charges ? 1f : aloft ? 0f : he == it ? .5f : he ? 1f : 0f;
        float pace = aloft ? 15f : charges ? 12f : 4f - gap * 14f;
        float step = Mathf.Min(-gap, pace * dt);
        // Out of the way of a charge, to the side on which he already is.
        var aside = out_;
        if (charges)
        {
            var across = foe.Heading.Cross(Vector3.Up);
            aside = (across * (across.Dot(out_) < 0f ? -1f : 1f) + out_ * .3f).Normalized();
        }
        float left = step * mine - Go(_hero, aside * step * mine);
        // What a wall does not let the one do, the other has to.
        if (!planted && !charges) left = step * (1f - mine) + left - Go(enemy, -out_ * (step * (1f - mine) + left));
        else left = 0f;
        if (left > .002f) Go(_hero, out_ * left);
    }

    /// <summary>Moves a body, along a wall if there is one. Returns how far it got in the direction it was sent.</summary>
    private static float Go(CharacterBody3D body, Vector3 step)
    {
        if (step.LengthSquared() < 1e-8f) return 0f;
        var from = body.GlobalPosition;
        if (body.MoveAndCollide(step) is { } wall) body.MoveAndCollide(wall.GetRemainder().Slide(wall.GetNormal()) with { Y = 0f });
        return Mathf.Max(0f, (body.GlobalPosition - from).Dot(step.Normalized()));
    }
}
