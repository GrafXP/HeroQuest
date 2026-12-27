using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.World;
using HeroQuest.World.Island;

namespace HeroQuest.Night;

/// <summary>
/// Decides when the ground opens. After dusk, whoever walks outside of the light of a fire gets company. There are
/// few of them in the beginning. Every finished dungeon adds one, and near the Sink they come sooner. Where the light of
/// the tower turns again, the ground stays shut, and after the last dungeon it stays shut for good.
/// </summary>
public partial class NightWatch : Node3D
{
    [Export] public bool Active = true;
    /// <summary>Seconds in the dark before the first ones come, and between one pack and the next.</summary>
    [Export] public Vector2 First = new(14f, 26f), Pause = new(32f, 60f);

    public int Awake => GetTree().GetNodesInGroup("umbers").Count;
    /// <summary>How many may be out at the same time.</summary>
    public int Most => Mathf.Min(6, 2 + GameState.Dungeons + (AtTheSink ? 1 : 0));

    private static readonly PackedScene Foe = GD.Load<PackedScene>("res://scenes/Umber.tscn");
    private float _wait, _tick;
    private bool _warned;

    private bool AtTheSink => Land.Current is { } land && DungeonDirector.Hero(this) is { } hero && land.RegionAt(hero.GlobalPosition.X, hero.GlobalPosition.Z) == Land.Region.Sink;

    public override void _Ready() => _wait = Next(First);

    private static float Next(Vector2 span) => Mathf.Lerp(span.X, span.Y, GD.Randf());

    public override void _PhysicsProcess(double delta)
    {
        if ((_tick -= (float)delta) > 0f) return;
        _tick = .25f;
        // They came out of the Sink. Since nobody holds on to anything down there, the nights are only dark.
        if (Beneath.BeneathTheLand.Over) return;
        if (DayNight.Of(this) is not { } clock || DungeonDirector.Hero(this) is not { } hero) return;
        if (clock.Skipping || !clock.Night)
        {
            if (clock.Skipping) foreach (var node in GetTree().GetNodesInGroup("umbers")) (node as Umber)?.Leave();
            _wait = Next(First);
            return;
        }
        if (!Active || hero.Hearts <= 0) return;
        if (Awake > 0) { _wait = Mathf.Max(_wait, Next(Pause) * .5f); return; }
        // On a wall, in the air, in a house or at a fire nobody is found.
        if (hero.Current is PlayerController.State.Climb or PlayerController.State.Glide or PlayerController.State.Mantle or PlayerController.State.Rest
            || SeaBeam.Over(hero.GlobalPosition) || hero.Unseen > 0f || !hero.IsOnFloor() || Fires.Over(hero.GlobalPosition, 2f) != null || Roofed(hero)) return;
        _wait -= .25f * (AtTheSink ? 1.8f : 1f);
        if (_wait > 0f) return;
        if (Music.Fighting) { _wait = 8f; return; }
        Send(hero, Mathf.Min(Most, 1 + (GD.Randf() < .55f ? 1 : 0) + GameState.Dungeons / 2));
        _wait = Next(Pause);
    }

    /// <summary>A pack of them, somewhere around the hero, most of them where they can be seen.</summary>
    public int Send(PlayerController hero, int count)
    {
        int sent = 0;
        for (int attempt = 0; attempt < 40 && sent < count; attempt++)
        {
            float turn = GD.Randf() < .75f ? (GD.Randf() - .5f) * 2.4f : GD.Randf() * Mathf.Tau;
            var at = hero.GlobalPosition + hero.Facing.Rotated(Vector3.Up, turn) * Mathf.Lerp(7f, 12f, GD.Randf());
            if (!Ground(this, at, out var spot)) continue;
            var foe = Foe.Instantiate<Umber>();
            var to = hero.GlobalPosition - spot;
            foe.Position = ToLocal(spot);
            foe.Rotation = new Vector3(0, Mathf.Atan2(-to.X, -to.Z), 0);
            AddChild(foe);
            sent++;
        }
        if (sent > 0 && !_warned)
        {
            _warned = true;
            hero.Remark("The ground is moving. They will not like fire.", true);
        }
        return sent;
    }

    private bool Roofed(PlayerController hero)
    {
        var from = hero.GlobalPosition + Vector3.Up * 2f;
        var ray = PhysicsRayQueryParameters3D.Create(from, from + Vector3.Up * 25f, Layers.World);
        return GetWorld3D().DirectSpaceState.IntersectRay(ray).Count > 0;
    }

    /// <summary>The floor below or a little above a place.</summary>
    public static bool Surface(Node3D who, Vector3 at, out Vector3 ground, out Vector3 normal)
    {
        var ray = PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 2.6f, at + Vector3.Down * 5f, Layers.World);
        if (who is CollisionObject3D body) ray.Exclude = new() { body.GetRid() };
        var hit = who.GetWorld3D().DirectSpaceState.IntersectRay(ray);
        (ground, normal) = hit.Count > 0 ? ((Vector3)hit["position"], (Vector3)hit["normal"]) : (at, Vector3.Up);
        return hit.Count > 0;
    }

    /// <summary>Whether something can climb out of the ground here: even, dry, free, and outside of every light.</summary>
    public static bool Ground(Node3D who, Vector3 at, out Vector3 ground)
    {
        if (!Surface(who, at, out ground, out var normal) || normal.Y < .84f) return false;
        if (Water.LevelAt(ground) > ground.Y - .05f) return false;
        if (Land.Current is { } land && Mathf.Abs(ground.Y - land.HeightAt(ground.X, ground.Z)) > .4f) return false;
        if (Fires.Over(ground, 1.5f) != null) return false;
        using var ball = new SphereShape3D { Radius = .55f };
        using var room = new PhysicsShapeQueryParameters3D { Shape = ball, CollisionMask = Layers.World, Transform = new Transform3D(Basis.Identity, ground + Vector3.Up * .95f) };
        return who.GetWorld3D().DirectSpaceState.IntersectShape(room, 1).Count == 0;
    }
}
