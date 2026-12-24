using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using static Godot.Mathf;

namespace HeroQuest.Monastery;

/// <summary>
/// A stair or a bridge on a hinge, painted as it lies when it is down. It points along +X from its hinge, and its
/// counterweight lifts it whenever nothing holds it down. Nobody is thrown off: it waits until the hero has left it.
/// </summary>
public partial class WeightBridge : AnimatableBody3D, IMechanism
{
    public Mesh Model;
    public Vector3[] Hull;
    /// <summary>How far it is turned up, in radians, and how long it is.</summary>
    public float Raised = .85f, Long = 6f, Wide = 2.2f;
    /// <summary>Height of its end over its hinge when it is down.</summary>
    public float Climb;
    public bool Down { get; private set; }
    /// <summary>0 when it is down, 1 when it is up.</summary>
    public float Place { get; private set; } = 1f;
    public bool StartDown;
    public event System.Action Landed;

    private float _speed;

    public override void _Ready()
    {
        CollisionLayer = Layers.World;
        CollisionMask = 0;
        SyncToPhysics = true;
        AddToGroup("noclimb");
        AddToGroup("wood");
        AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = Hull } });
        AddChild(new MeshInstance3D { Mesh = Model, CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided });
        if (StartDown) (Down, Place) = (true, 0f);
        Rotation = new Vector3(0, Rotation.Y, Raised * Place);
    }

    public void Set(bool on)
    {
        if (on == Down) return;
        Down = on;
        Sfx.Play("vane_turn", GlobalPosition, 0f, on ? .8f : 1f);
    }

    private bool Trodden()
    {
        if (DungeonDirector.Hero(this) is not { } hero) return false;
        var at = ToLocal(hero.GlobalPosition);
        return at.X is > -.2f && at.X < Long + .3f && Abs(at.Z) < Wide / 2f + .3f && at.Y > -.6f + Climb * at.X / Long && at.Y < 2.6f + Climb * at.X / Long;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta, before = Place;
        float want = Down ? 0f : 1f;
        if (Place == want || !Down && Trodden()) { _speed = 0f; return; }
        // Down it falls faster and faster, up it goes steadily.
        _speed = Down ? Min(1.9f, _speed + 1.6f * dt) : .75f;
        Place = MoveToward(Place, want, _speed * dt);
        Rotation = new Vector3(0, Rotation.Y, Raised * Place);
        if (Place != want || before == want) return;
        Sfx.Play(Down ? "bridge_fall" : "stone_stop", ToGlobal(Vector3.Right * Long), Down ? -4f : -6f);
        if (!Down) return;
        Core.Fx.Dust(GetParent(), ToGlobal(new Vector3(Long, Climb, 0)), 1.4f);
        DungeonDirector.Rumble(this, .1f, 24f);
        Landed?.Invoke();
    }
}
