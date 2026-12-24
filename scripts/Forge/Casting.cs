using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Forge;

/// <summary>
/// A form that metal is poured into. As long as it glows it burns whoever touches it: that costs a heart, and he stands
/// at the last resting place again. Cold air makes it dull, it sounds one low note, and from then on it carries.
/// </summary>
public partial class Casting : Node3D
{
    public enum State { Empty, Molten, Firm }
    /// <summary>All forms of the open scene, for the question whether somebody stands in one.</summary>
    private static readonly List<Casting> All = new();

    public Mesh Shape;
    /// <summary>What it is as a body once it is cold.</summary>
    public (Shape3D Shape, Transform3D At)[] Bodies = System.Array.Empty<(Shape3D, Transform3D)>();
    /// <summary>Where it burns, around this node.</summary>
    public Aabb[] Hot = System.Array.Empty<Aabb>();
    /// <summary>Which way it runs in, and how long that takes.</summary>
    public Vector3 Way = Vector3.Right;
    public float Seconds = 1.6f, Cools = 1.6f;
    public State Now;
    public float Heat { get; private set; }
    public float Fill { get; private set; }
    public bool Full => Fill >= 1f;
    public event Action Firmed;

    private ShaderMaterial _look;
    private MeshInstance3D _mesh;
    private StaticBody3D _body;
    private OmniLight3D _glow;
    private SoundLoop _seethe;
    private bool _cooling, _draining;
    private CpuParticles3D _steam;

    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);

    /// <summary>Whether a point lies in glowing metal.</summary>
    public static bool Burns(Vector3 feet)
    {
        foreach (var form in All)
        {
            if (form.Now != State.Molten || form.Heat < .35f || form._draining) continue;
            var at = form.ToLocal(feet);
            foreach (var box in form.Hot)
            {
                if (!box.HasPoint(at)) continue;
                var end = form.Shape.GetAabb();
                float run = (at.Dot(form.Way) - Low(end, form.Way)) / Max(.1f, Span(end, form.Way));
                if (run < form.Fill) return true;
            }
        }
        return false;
    }

    private static float Low(Aabb box, Vector3 way) => Enumerable.Range(0, 8).Min(i => box.GetEndpoint(i).Dot(way));
    private static float Span(Aabb box, Vector3 way) => Enumerable.Range(0, 8).Max(i => box.GetEndpoint(i).Dot(way)) - Low(box, way);

    public override void _Ready()
    {
        _look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/molten.gdshader") };
        var box = Shape.GetAabb();
        _look.SetShaderParameter("way", Way);
        _look.SetShaderParameter("start", Low(box, Way));
        _look.SetShaderParameter("span", Max(.1f, Span(box, Way)));
        AddChild(_mesh = new MeshInstance3D { Mesh = Shape, MaterialOverride = _look });
        AddChild(_body = new StaticBody3D { Name = "Body", CollisionLayer = 0, CollisionMask = 0 });
        _body.AddToGroup("noclimb");
        foreach (var (shape, at) in Bodies) _body.AddChild(new CollisionShape3D { Shape = shape, Transform = at });
        _glow = VaultKit.Light(this, box.GetCenter() + Up(1f), VaultKit.Flame, Max(5f, box.Size.Length() * .8f), 0f);
        _seethe = SoundLoop.On(this, "metal_seethe", 0f, box.GetCenter(), .4f);
        AddChild(_steam = new CpuParticles3D
        {
            Emitting = false, Amount = 40, Lifetime = 1.7f, Position = box.GetCenter(), EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = box.Size * .45f, Direction = Vector3.Up, Spread = 20f, Gravity = Vector3.Up * .8f,
            InitialVelocityMin = .8f, InitialVelocityMax = 2.2f, ScaleAmountMin = .6f, ScaleAmountMax = 1.4f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ColorRamp = Steam(),
            Mesh = new QuadMesh { Size = Vector2.One * 1.5f, Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BillboardKeepScale = true, AlbedoTexture = World.Island.Campfire.Puff } },
        });
        if (Now == State.Firm) (Fill, Heat) = (1f, 0f);
        else if (Now == State.Molten) (Fill, Heat) = (1f, 1f);
        Paint_();
    }

    internal static Gradient Steam()
    {
        var ramp = new Gradient();
        ramp.SetColor(0, new Color(.95f, .96f, 1f, 0f));
        ramp.SetColor(1, new Color(.9f, .93f, 1f, 0f));
        ramp.AddPoint(.2f, new Color(.95f, .97f, 1f, .4f));
        return ramp;
    }

    private void Paint_()
    {
        _mesh.Visible = Now != State.Empty;
        _look.SetShaderParameter("fill", Fill);
        _look.SetShaderParameter("heat", Heat);
        _glow.LightEnergy = Now == State.Molten ? 2.2f * Heat * Fill : 0f;
        _seethe.Level = Now == State.Molten ? Heat : 0f;
        _body.CollisionLayer = Now == State.Firm ? Layers.World : 0u;
    }

    public void Pour()
    {
        if (Now != State.Empty) return;
        (Now, Fill, Heat, _cooling, _draining) = (State.Molten, 0f, 1f, false, false);
        Sfx.Play("metal_pour", GlobalPosition);
        Paint_();
    }

    /// <summary>Cold air reaches it. What has not run to the end yet runs back.</summary>
    public bool Quench()
    {
        if (Now != State.Molten || _draining) return false;
        if (!Full) { Drain(); return false; }
        if (_cooling) return true;
        _cooling = true;
        _steam.Emitting = true;
        Sfx.Play("metal_quench", GlobalPosition);
        return true;
    }

    /// <summary>The metal runs back where it came from.</summary>
    public void Drain()
    {
        if (Now == State.Empty) return;
        (_draining, _cooling, Heat) = (true, false, Max(Heat, .7f));
        if (Now == State.Firm) Now = State.Molten;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Now != State.Molten) return;
        float dt = (float)delta;
        if (_draining)
        {
            Fill = MoveToward(Fill, 0f, dt / Seconds * 2f);
            if (Fill <= 0f) (Now, _draining) = (State.Empty, false);
            Paint_();
            return;
        }
        if (Fill < 1f) Fill = MoveToward(Fill, 1f, dt / Seconds);
        if (_cooling)
        {
            Heat = MoveToward(Heat, 0f, dt / Cools);
            if (Heat <= 0f)
            {
                (Now, _cooling) = (State.Firm, false);
                _steam.Emitting = false;
                Sfx.Play("metal_set", GlobalPosition);
                Firmed?.Invoke();
            }
        }
        Paint_();
    }
}
