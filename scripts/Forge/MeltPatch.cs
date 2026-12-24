using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.World;
using static Godot.Mathf;

namespace HeroQuest.Forge;

/// <summary>An inlay of iron in the floor that can be made to glow. First its seams light up, then all of it burns, then it goes dull again.</summary>
public partial class MeltPatch : Node3D
{
    public enum Phase { Cold, Warn, Hot, Cooling }
    public Mesh Shape;
    /// <summary>Whether a point belongs to it, around this node. Only x and z count.</summary>
    public Func<Vector3, bool> Covers = _ => false;
    public Phase Now { get; private set; }
    /// <summary>Seconds until it changes by itself.</summary>
    public float Left { get; private set; }
    private float _hold, _heat, _span;
    private ShaderMaterial _look;

    public override void _Ready()
    {
        _look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/molten.gdshader") };
        _look.SetShaderParameter("fill", 2f);
        _look.SetShaderParameter("start", -200f);
        _look.SetShaderParameter("span", 400f);
        _look.SetShaderParameter("way", new Vector3(.8f, 0, .6f));
        AddChild(new MeshInstance3D { Mesh = Shape, MaterialOverride = _look, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    /// <summary>Seams for so many seconds, then fire for so many.</summary>
    public void Heat(float warn, float hold) => (Now, Left, _span, _hold) = (Phase.Warn, warn, warn, hold);

    /// <summary>Cold air: dull within a second. Returns whether it was hot.</summary>
    public bool Chill()
    {
        if (Now is not (Phase.Hot or Phase.Warn)) return false;
        (Now, Left) = (Phase.Cooling, 1f);
        return true;
    }

    public bool Burns(Vector3 feet)
    {
        if (Now != Phase.Hot) return false;
        var at = ToLocal(feet);
        return at.Y is > -.4f and < .45f && Covers(at);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (Now != Phase.Cold && (Left -= dt) <= 0f)
            (Now, Left) = Now switch { Phase.Warn => (Phase.Hot, _hold), Phase.Hot => (Phase.Cooling, 1.4f), _ => (Phase.Cold, 0f) };
        float want = Now switch { Phase.Warn => .2f + .2f * (1f - Left / Max(.1f, _span)) + .05f * Sin(Time.GetTicksMsec() * .02f), Phase.Hot => 1f, _ => 0f };
        if (_heat == want) return;
        _heat = MoveToward(_heat, want, dt * (Now == Phase.Hot ? 6f : 1.6f));
        _look.SetShaderParameter("heat", _heat);
    }
}
