using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.World;
using static Godot.Mathf;

namespace HeroQuest.Mill;

/// <summary>
/// A tank, a race or a lock: water between four walls, that rises, falls and flows. It knows where it begins and ends,
/// above and below as well, so the lake over the house and the rooms beside it stay out of it.
/// </summary>
public partial class Basin : Node3D, IWaterBody
{
    public float X0, X1, Z0, Z1, Bed, Level;
    /// <summary>Where it carries things, in m/s.</summary>
    public Vector3 Flow;
    /// <summary>Metres per second at which it follows Want.</summary>
    public float Speed = .8f;
    /// <summary>The level it rises or falls to.</summary>
    public float Want { get; private set; }
    public bool Still => IsEqualApprox(Level, Want);
    /// <summary>It has come to rest at a new level.</summary>
    public event Action Settled;

    private MeshInstance3D _face;
    private ShaderMaterial _look;
    private SoundLoop _rush;
    private Vector3 _shown;
    private float _phase;

    public override void _EnterTree() => Water.Add(this);
    public override void _ExitTree() => Water.Remove(this);

    public override void _Ready()
    {
        Want = Level;
        _look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/millwater.gdshader") };
        _look.SetShaderParameter("box", new Vector4(X0, Z0, X1, Z1));
        AddChild(_face = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(X1 - X0, Z1 - Z0), Material = _look }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off });
        _rush = SoundLoop.On(this, "brook", 0f, new Vector3((X0 + X1) / 2f, Level, (Z0 + Z1) / 2f), .6f);
        _shown = Flow;
        Settle();
    }

    public bool At(Vector3 at, out Wet wet)
    {
        wet = default;
        var p = at - GlobalPosition;
        if (p.X < X0 || p.X > X1 || p.Z < Z0 || p.Z > Z1 || p.Y > Level + 7f || p.Y < Bed - 1f || Level < Bed + .04f) return false;
        wet = new Wet(GlobalPosition.Y + Level, Level - Bed, Flow);
        return true;
    }

    public void Go(float level, bool atOnce = false)
    {
        Want = level;
        if (!atOnce) return;
        Level = level;
        if (_face != null) Settle();
    }

    private void Settle()
    {
        _face.Position = new Vector3((X0 + X1) / 2f, Level, (Z0 + Z1) / 2f);
        _face.Visible = Level > Bed + .04f;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        // The pattern drifts with the stream, and turns around softly when that does.
        _shown = _shown.MoveToward(Flow, dt * 3f);
        _phase += dt;
        _look.SetShaderParameter("drift", (Vector2)_look.GetShaderParameter("drift").AsVector2() + new Vector2(_shown.X, _shown.Z) * dt);
        _look.SetShaderParameter("race", _shown.Length());
        _rush.Level = Clamp(_shown.Length() / 3f, 0f, 1f) + (Still ? 0f : .8f);
        if (Still) return;
        Level = MoveToward(Level, Want, Speed * dt);
        Settle();
        if (Still) Settled?.Invoke();
    }
}
