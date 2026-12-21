using Godot;
using HeroQuest.Audio;
using HeroQuest.World;

namespace HeroQuest.Dungeon;

/// <summary>A floor grate that breathes: rising air for OnTime seconds, then still for OffTime. OffTime 0 never stops.</summary>
public partial class PulseVent : Node3D
{
    [Export] public float OnTime = 4f;
    [Export] public float OffTime;
    [Export] public float Phase;
    [Export] public float Radius = 2.8f;
    [Export] public float Height = 16f;
    [Export] public float Speed = 8f;
    /// <summary>See Updraft.Gather.</summary>
    [Export] public float Gather;
    /// <summary>Off until something calls Breathe or sets this.</summary>
    [Export] public bool Asleep;

    public bool Blowing => _draft.Active;
    private Updraft _draft;
    private ShaderMaterial _glow;
    private float _time, _breathLeft;

    public override void _Ready()
    {
        var ring = VaultKit.Make("VentRing", this);
        ring.Scale = new Vector3(Radius * .82f, 1.4f, Radius * .82f);
        _glow = VaultKit.OwnGlow(ring, "Jade");
        _time = Phase;
        _draft = new Updraft { Name = "Draft", Radius = Radius, Height = Height, Speed = Speed, Gather = Gather, Active = !Asleep && IsOn() };
        AddChild(_draft);
    }

    /// <summary>Wake a sleeping vent for a while.</summary>
    public void Breathe(float seconds) => _breathLeft = seconds;

    private bool IsOn() => OffTime <= 0f || _time % (OnTime + OffTime) < OnTime;

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        _breathLeft = Mathf.Max(0f, _breathLeft - (float)delta);
        bool on = Asleep ? _breathLeft > 0f : IsOn();
        if (on && !_draft.Active) Sfx.Play("vent_wake", GlobalPosition + Vector3.Up * .5f);
        _draft.SetActive(on);
        // The rim brightens in the last second before the next breath.
        float cycle = OnTime + OffTime;
        float warm = on ? 1f : Asleep || OffTime <= 0f ? 0f : Mathf.Clamp(1f - (cycle - _time % cycle), 0f, 1f);
        _glow?.SetShaderParameter("glow", .15f + 2.2f * warm);
    }
}
