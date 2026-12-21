using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;

namespace HeroQuest.Dungeon;

/// <summary>A diagonal sail on a post. Every blow swings it to the other diagonal. See WindLattice.</summary>
public partial class WindVane : StaticBody3D, IHittable
{
    public Vector2I Cell;
    /// <summary>0 = "/", 1 = "\" seen from above with north up.</summary>
    public int Lean;
    public event System.Action Turned;

    private MeshInstance3D _sail;
    private float _yaw;
    private bool _locked;
    private ulong _readyAt;

    public override void _Ready()
    {
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("hittable");
        VaultKit.Make("VaneBase", this);
        _yaw = Mathf.Pi / 4f + Lean * Mathf.Pi / 2f;
        _sail = VaultKit.Make("VaneSail", this, default, _yaw);
        VaultKit.Cylinder(this, .5f, 2.2f);
    }

    public bool TakeHit(in HitInfo hit)
    {
        // One swing is one turn, even when a spin attack sweeps past twice.
        if (_locked || Engine.GetPhysicsFrames() < _readyAt) return false;
        _readyAt = Engine.GetPhysicsFrames() + 16;
        Lean = 1 - Lean;
        Sfx.Play("vane_turn", GlobalPosition + Vector3.Up);
        _yaw += Mathf.Pi / 2f;
        CreateTween().TweenProperty(_sail, "rotation:y", _yaw, .4f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        Turned?.Invoke();
        return true;
    }

    public void Lock()
    {
        _locked = true;
        RemoveFromGroup("hittable");
        AddToGroup("noclimb");
        VaultKit.OwnGlow(_sail, "Jade")?.SetShaderParameter("glow", 1.8f);
    }
}
