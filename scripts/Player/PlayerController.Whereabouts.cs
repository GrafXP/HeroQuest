using Godot;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.World;

namespace HeroQuest.Player;

/// <summary>
/// Remembers in every tick of a journey where the hero stands, so that it goes on at that very place, on the island and
/// in the dungeons. Whoever climbs, flies or falls goes on where the feet last had ground under them.
/// </summary>
public partial class PlayerController
{
    /// <summary>Seconds of play between two entries in the journal, besides those for fires and finds.</summary>
    private const float KeepEvery = 10f;
    private float _keep = KeepEvery, _firmWait;
    /// <summary>The last ground that does not move: no lift, no raft, no block.</summary>
    private Vector3? _firm;
    private string _scene;
    /// <summary>The place to go on from, until it is clear that one can stand there.</summary>
    private Whereabouts? _landing;
    /// <summary>
    /// Ticks in which no checkpoint counts. In the first step the physics still find the hero where the scene file puts
    /// him, often in the checkpoint at the entrance, and that would take the place of the saved one.
    /// </summary>
    private int _settling;

    /// <summary>
    /// Goes on where the journey stopped. For _Ready of a scene, when everything in it has been built. False: it did not
    /// stop in this scene, or nobody wants to go on.
    /// </summary>
    public bool GoOn(string scene)
    {
        bool wanted = GameState.Return;
        GameState.Return = false;
        if (!wanted || GameState.Here is not { } here || here.Scene != scene) return false;
        SetCheckpoint(here.Back, here.BackYaw);
        Teleport(here.At, here.Yaw);
        (_landing, _firm, _settling) = (here, here.Firm, 5);
        return true;
    }

    /// <summary>
    /// The first tick after that. Machines, loads and water are back where they begin, so the ground may be gone, or
    /// something else may stand there now. Then the last firm ground has to do, and the last resting place if need be.
    /// </summary>
    private void Arrive(Whereabouts here)
    {
        _landing = null;
        if (Fits(here.At, out bool low)) SetCrouched(low);
        else if (Fits(here.Firm, out low))
        {
            Teleport(here.Firm, here.Yaw);
            SetCrouched(low);
        }
        else Teleport(here.Back, here.BackYaw);
    }

    /// <summary>Ground under the feet or water to swim in, and room for the body. low: only if it ducks.</summary>
    private bool Fits(Vector3 feet, out bool low)
    {
        low = false;
        if (!Ground(feet))
            return Water.At(feet, out var wet) && !wet.Mire && wet.Level - feet.Y > 1f && Free(feet + Vector3.Up * .35f, 1.1f);
        if (Free(feet, StandHeight)) return true;
        return low = Free(feet, CrouchHeight);
    }

    // All of this feels with bodies. A ray is too thin: it slips through the seam between two pieces of a floor.
    private PhysicsShapeQueryParameters3D Feeler(Shape3D shape, Vector3 middle) => new()
    {
        Shape = shape, Transform = new Transform3D(Basis.Identity, middle), CollisionMask = Layers.World | Layers.Grille, Exclude = new() { GetRid() },
    };

    /// <summary>Something carries the hero here, at most a high step below the feet.</summary>
    private bool Ground(Vector3 feet)
    {
        using var ball = new SphereShape3D { Radius = _capsule.Radius - .03f };
        using var query = Feeler(ball, feet + Vector3.Up * .45f);
        query.Motion = Vector3.Down * .6f;
        return GetWorld3D().DirectSpaceState.CastMotion(query)[1] < 1f;
    }

    /// <summary>A little slimmer than the hero, who may lean on a wall or stand on a slope.</summary>
    private bool Free(Vector3 feet, float height)
    {
        using var body = new CapsuleShape3D { Radius = _capsule.Radius - .06f, Height = height - .14f };
        using var query = Feeler(body, feet + Vector3.Up * (height / 2f + .06f));
        return GetWorld3D().DirectSpaceState.IntersectShape(query, 1).Count == 0;
    }

    /// <summary>The hero stands on ground that does not move, and on nothing else.</summary>
    private bool Firm(Vector3 feet)
    {
        using var ball = new SphereShape3D { Radius = .12f };
        using var query = Feeler(ball, feet);
        var under = GetWorld3D().DirectSpaceState.IntersectShape(query, 4);
        foreach (var one in under) if (one["collider"].AsGodotObject() is not StaticBody3D or AnimatableBody3D) return false;
        return under.Count > 0;
    }

    private void RememberPlace(float dt)
    {
        if (_settling > 0) _settling--;
        if (!GameState.Journey) return;
        _scene ??= GetTree().CurrentScene?.SceneFilePath;
        if (string.IsNullOrEmpty(_scene)) return;
        bool swims = Current == State.Swim;
        bool stands = IsOnFloor() && !Seated && Current is not (State.Climb or State.ClimbJump or State.Mantle or State.Glide or State.Dead or State.Drown or State.Viewer);
        if (swims || stands)
        {
            var at = GlobalPosition;
            if (stands && (_firmWait -= dt) <= 0f)
            {
                _firmWait = .25f;
                if (Firm(at)) _firm = at;
            }
            bool arrived = GameState.Here?.Scene != _scene;
            GameState.Here = new Whereabouts(_scene, at, _facingYaw, _firm ?? _spawnPosition, _spawnPosition, _spawnYaw);
            // Through a door into another scene: worth an entry of its own.
            if (arrived) Journal.Soon();
        }
        if ((_keep -= dt) > 0f) return;
        _keep = KeepEvery;
        Journal.Soon();
    }
}
