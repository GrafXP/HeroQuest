using Godot;
using HeroQuest.Audio;
using HeroQuest.World;

namespace HeroQuest.Dungeon;

/// <summary>A floor grate that breathes: rising air for OnTime seconds, then still for OffTime. OffTime 0 never stops.</summary>
public partial class PulseVent : Node3D, IMechanism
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
    /// <summary>In the belfry: only breathes while this Hour (0 Dusk, 1 Dawn, 2 Noon) rules.</summary>
    [Export] public int BlowsAt = -1;

    public bool Blowing => _draft.Active;
    private Updraft _draft;
    private ShaderMaterial _glow;
    private float _time, _breathLeft;

    public override void _Ready()
    {
        var ring = VaultKit.Make("VentRing", this);
        ring.Scale = new Vector3(Radius * .82f, 1.4f, Radius * .82f);
        _glow = VaultKit.OwnGlow(ring, "Jade");
        if (BlowsAt >= 0)
        {
            _glow?.SetShaderParameter("pigment", ((Hour)BlowsAt).Tint());
            for (int i = 0; i < 4; i++)
            {
                // Its sign around the rim, leaning outwards.
                var stand = new Node3D { Rotation = new Vector3(0, i * Mathf.Pi / 2f, 0) };
                AddChild(stand);
                Hours.Paint(Hours.Sign(stand, (Hour)BlowsAt, new Vector3(0, .2f, Radius * .82f + .05f), 0f, .9f), (Hour)BlowsAt, .8f);
            }
        }
        _time = Phase;
        _draft = new Updraft { Name = "Draft", Radius = Radius, Height = Height, Speed = Speed, Gather = Gather, Active = !Asleep && IsOn() };
        AddChild(_draft);
    }

    /// <summary>Wake a sleeping vent for a while.</summary>
    public void Breathe(float seconds) => _breathLeft = seconds;

    /// <summary>Wake a sleeping vent for good, or put it back to sleep.</summary>
    public void Set(bool on) => Asleep = !on;

    private bool IsOn() => BlowsAt >= 0 && BelfryDirector.Of(this)?.Now != (Hour)BlowsAt ? false : OffTime <= 0f || _time % (OnTime + OffTime) < OnTime;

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
