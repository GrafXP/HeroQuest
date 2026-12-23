using System.Linq;
using Godot;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.Weights;
using HeroQuest.World;

namespace HeroQuest.Foes;

/// <summary>
/// The Spouter. Shut, it is as hard as stone, but one can lift it like any other thing and throw it, and that it does
/// not survive. Put down gently it opens again after a while, and is not amused.
/// </summary>
public partial class Shell : Foe, IUsable
{
    private Cargo _carried;
    private float _still;

    protected override bool Shut => Current == Mode.Hidden || Now is { Clip: "Shut" } || Now is { Clip: "Close" } && Into > .2f;
    public override bool CanLock => base.CanLock && _carried == null;
    public override bool Hostile => base.Hostile && _carried == null;

    public string Prompt => "Lift";
    public Vector3 Spot => GlobalPosition;
    public float Range => 1.4f;
    public bool Minor => true;
    public bool CanUse(PlayerController hero) => !Fallen && _carried == null && Shut && hero.Burden == null && Mathf.Abs(ToHeroFull.Y) < 1.5f && Cargo.Before(hero, GlobalPosition);

    public override void _Ready()
    {
        base._Ready();
        AddToGroup(IUsable.Group);
    }

    public void Use(PlayerController hero)
    {
        _carried = new Cargo { Kind = Load.Jar, Returns = false, Chance = .5f };
        GetParent().AddChild(_carried);
        _carried.GlobalPosition = GlobalPosition;
        _carried.ResetPhysicsInterpolation();
        _carried.Model.Mesh = null;
        var guise = new Guise(Kind, Size);
        _carried.Model.AddChild(guise.Root);
        guise.Show(1f);
        guise.Play("Shut", 0f);
        guise.Root.Rotation = new Vector3(0, Yaw, 0);
        _carried.Broke += Broken;
        _still = 0f;
        Enter(Mode.Hidden);
        Look.Root.Visible = false;
        CollisionLayer = CollisionMask = 0;
        hero.Lift(_carried);
    }

    private void Broken(Vector3 at)
    {
        _carried = null;
        GlobalPosition = at;
        Die(Vector3.Zero);
        Look.Show(0f);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_carried == null) { base._PhysicsProcess(delta); return; }
        // Fallen into the sea, or gone with a scene.
        if (!IsInstanceValid(_carried)) { _carried = null; Die(Vector3.Zero); return; }
        GlobalPosition = _carried.GlobalPosition;
        _still = _carried.Standing ? _still + (float)delta : 0f;
        if (_still < 3f) return;
        _carried.Broke -= Broken;
        _carried.QueueFree();
        _carried = null;
        ResetPhysicsInterpolation();
        CollisionLayer = Layers.Enemy | Layers.Hittable;
        CollisionMask = Layers.World | Layers.Player | Layers.Enemy;
        Look.Show(1f);
        Enter(Mode.Hidden);
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        if (_carried != null && IsInstanceValid(_carried)) _carried.QueueFree();
    }
}
