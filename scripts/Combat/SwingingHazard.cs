using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Player;

namespace HeroQuest.Combat;

/// <summary>
/// A log on a rotating arm that knocks the hero back. Jump over it, roll through it
/// (invulnerability frames) or block it with the shield to test those reactions.
/// Expects children "Arm" (rotating) and "Arm/HitArea" (Area3D, mask = Player layer).
/// </summary>
public partial class SwingingHazard : Node3D
{
    [Export] public float DegreesPerSecond = 80f;
    [Export] public int Damage = 1;
    [Export] public float Knockback = 7f;
    [Export] public float Cooldown = 0.8f;

    private Node3D _arm;
    private Area3D _area;
    private float _turned;
    private readonly Dictionary<ulong, float> _cooldowns = new();

    public override void _Ready()
    {
        _arm = GetNode<Node3D>("Arm");
        _area = GetNode<Area3D>("Arm/HitArea");
        Core.ToonMaterials.Apply(this, 0.015f, 0.2f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _arm.RotateY(Mathf.DegToRad(DegreesPerSecond) * dt);
        _turned += Mathf.Abs(DegreesPerSecond) * dt;
        if (_turned >= 180f)
        {
            _turned -= 180f;
            Sfx.Play("swing_heavy", _area.GlobalPosition, -5f, .55f);
        }

        foreach (var id in new List<ulong>(_cooldowns.Keys))
        {
            float left = _cooldowns[id] - dt;
            if (left <= 0f)
                _cooldowns.Remove(id);
            else
                _cooldowns[id] = left;
        }

        foreach (var body in _area.GetOverlappingBodies())
        {
            if (body is not PlayerController player || _cooldowns.ContainsKey(player.GetInstanceId()))
                continue;
            _cooldowns[player.GetInstanceId()] = Cooldown;
            // The attack comes from the log, pushing along its direction of travel.
            var radial = player.GlobalPosition - GlobalPosition;
            radial.Y = 0f;
            var tangent = Vector3.Up.Cross(radial).Normalized() * Mathf.Sign(DegreesPerSecond);
            player.ReceiveHit(new HitInfo
            {
                Source = this,
                Origin = player.GlobalPosition - tangent,
                Direction = tangent,
                Damage = Damage,
                Knockback = Knockback,
                Heavy = true,
            });
        }
    }
}
