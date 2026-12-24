using System.Collections.Generic;
using Godot;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.Weights;

/// <summary>
/// A platform that knows what stands on it: the hero with everything in his hands, things that were put down or
/// thrown here, pushed blocks, and enemies. Its owner moves it and calls Weigh in every step. The origin is the
/// middle of the surface.
/// </summary>
public partial class Deck : AnimatableBody3D
{
    private const float Reach = 2.6f, Thick = .16f;

    /// <summary>Half its width and depth.</summary>
    public Vector2 Half = Vector2.One;
    /// <summary>A weight that belongs to it for good, or that a machine puts on it.</summary>
    public int Built;
    /// <summary>A rim keeps in what is thrown.</summary>
    public float Rim;
    /// <summary>Everything on it together. A jump does not count: it takes a moment until a change is believed.</summary>
    public int Load { get; private set; }
    public bool Boarded { get; private set; }
    /// <summary>Nothing has come or gone in the last moment.</summary>
    public bool Sure => _seen == Load;
    /// <summary>The hero is right below it. Then it must not come down any further.</summary>
    public bool Blocked { get; private set; }

    private readonly Dictionary<Cargo, Vector3> _standing = new();
    private readonly List<Cargo> _off = new();
    private Transform3D _now;
    private int _seen;
    private float _since;

    public override void _Ready()
    {
        CollisionLayer = Layers.World;
        CollisionMask = 0;
        SyncToPhysics = true;
        AddToGroup("noclimb");
        VaultKit.Box(this, new Vector3(Half.X * 2f, Thick, Half.Y * 2f), Vector3.Down * Thick / 2f);
        if (Rim > 0f)
            foreach (int side in new[] { -1, 1 })
            {
                VaultKit.Box(this, new Vector3(Half.X * 2f, Rim, .08f), new Vector3(0, Rim / 2f, side * (Half.Y - .04f)));
                VaultKit.Box(this, new Vector3(.08f, Rim, Half.Y * 2f), new Vector3(side * (Half.X - .04f), Rim / 2f, 0));
            }
        _now = GlobalTransform;
    }

    /// <summary>Moves it, with everything that stands on it, to a place in its parent.</summary>
    public void MoveTo(Vector3 place)
    {
        Position = place;
        _now = GetParent<Node3D>().GlobalTransform * new Transform3D(Basis.Identity, place);
        foreach (var (cargo, at) in _standing) cargo.GlobalPosition = _now * at;
    }

    private bool Over(Vector3 at, float more = 0f) => Mathf.Abs(at.X) < Half.X + more && Mathf.Abs(at.Z) < Half.Y + more;

    /// <summary>Looks at what is on it now. Returns Load.</summary>
    public int Weigh(float dt)
    {
        (Boarded, Blocked) = (false, false);
        // Nobody is there to put anything on it or to see it.
        if (DungeonDirector.Hero(this) is not { } hero || hero.GlobalPosition.DistanceTo(GlobalPosition) > 60f) return Load;
        var here = _now.AffineInverse();
        int sum = Built;
        foreach (var node in GetTree().GetNodesInGroup(Cargo.Group))
        {
            if (node is not Cargo { Slow: true, On: null } cargo) continue;
            var at = here * cargo.GlobalPosition;
            if (Over(at) && Supported(at, cargo)) Keep(cargo, at);
        }
        foreach (var cargo in _standing.Keys) sum += cargo.Weight;

        var feet = here * hero.GlobalPosition;
        if (Over(feet, .2f))
        {
            Boarded = feet.Y is > -.2f and < Reach && hero.IsOnFloor() && hero.Current != PlayerController.State.Dead;
            Blocked = feet.Y is > -2.1f and < -.2f;
        }
        if (Boarded) sum += hero.Weight;
        foreach (var node in GetTree().GetNodesInGroup(Groups.Enemies))
            if (node is CharacterBody3D foe && foe.IsOnFloor() && here * foe.GlobalPosition is { Y: > -.2f and < 1f } at && Over(at)) sum += 3;
        foreach (var node in GetTree().GetNodesInGroup(PushBlock.Group))
            if (node is PushBlock block && here * block.GlobalPosition is { Y: > -.25f and < .3f } at && Over(at)) sum += block.Weight;

        if (sum == Load) (_seen, _since) = (sum, 0f);
        else if (sum != _seen) (_seen, _since) = (sum, 0f);
        else if ((_since += dt) > .14f) Load = sum;
        return Load;
    }

    private bool Supported(Vector3 at, Cargo cargo)
    {
        if (at.Y is > -.2f and < .12f) return true;
        if (at.Y > Reach) return false;
        foreach (var (below, foot) in _standing)
            if (Mathf.Abs(at.Y - foot.Y - below.Tall) < .12f && Mathf.Max(Mathf.Abs(at.X - foot.X), Mathf.Abs(at.Z - foot.Z)) < below.Wide + cargo.Wide) return true;
        return false;
    }

    private void Keep(Cargo cargo, Vector3 at)
    {
        cargo.Rest(this);
        _standing[cargo] = at with { Y = Mathf.Max(0f, at.Y) };
    }

    /// <summary>It is lifted, broken or gone. Whatever stood on it falls by itself.</summary>
    internal void Lose(Cargo cargo)
    {
        _standing.Remove(cargo);
        cargo.On = null;
    }

    /// <summary>The marked iron of the monastery lies here.</summary>
    public bool Crowned
    {
        get
        {
            foreach (var cargo in _standing.Keys) if (cargo.Crowned) return true;
            return false;
        }
    }

    /// <summary>Everything on it, for tests and riddles.</summary>
    public int Things => _standing.Count;

    public override void _ExitTree()
    {
        _off.AddRange(_standing.Keys);
        foreach (var cargo in _off) cargo.On = null;
        _standing.Clear();
    }
}
