using System.Collections.Generic;
using Godot;

namespace HeroQuest.Player;

/// <summary>
/// Ribbon that follows the blade between two markers while Emitting, fading out over Lifetime.
/// Lives in world space (top-level) and rebuilds an ImmediateMesh every frame.
/// </summary>
public partial class SwordTrail : MeshInstance3D
{
    [Export] public float Lifetime = 0.17f;
    [Export] public Color Color = new(0.08f, 0.78f, 1f, 0.52f);

    public bool Emitting { get; set; }

    private struct Sample
    {
        public Vector3 Base, Tip;
        public float Age;
    }

    private readonly List<Sample> _samples = new();
    private ImmediateMesh _mesh;
    private Node3D _base, _tip;

    public void Init(Node3D basePoint, Node3D tipPoint)
    {
        _base = basePoint;
        _tip = tipPoint;
    }

    public override void _Ready()
    {
        TopLevel = true;
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        CastShadow = ShadowCastingSetting.Off;
        _mesh = new ImmediateMesh();
        Mesh = _mesh;
        MaterialOverride = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            VertexColorUseAsAlbedo = true,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
        };
    }

    // BoneAttachment3D updates after the normal process callbacks. Sample the
    // final pose for this render so the bright leading edge touches the tip.
    public override void _EnterTree() => RenderingServer.FramePreDraw += UpdateRibbon;
    public override void _ExitTree() => RenderingServer.FramePreDraw -= UpdateRibbon;

    private void UpdateRibbon()
    {
        float dt = (float)GetProcessDeltaTime();
        GlobalTransform = Transform3D.Identity;
        for (int i = _samples.Count - 1; i >= 0; i--)
        {
            var s = _samples[i];
            s.Age += dt;
            if (s.Age > Lifetime)
                _samples.RemoveAt(i);
            else
                _samples[i] = s;
        }
        if (Emitting && _base != null && _tip != null)
        {
            var tip = _tip.GlobalPosition;
            // Skip nearly coincident points during hit-stop.
            if (_samples.Count == 0 || tip.DistanceSquaredTo(_samples[^1].Tip) > 0.0001f)
                _samples.Add(new Sample { Base = _base.GlobalPosition, Tip = tip });
        }

        _mesh.ClearSurfaces();
        if (_samples.Count < 2)
            return;
        // Interpolate wide gaps on the fastest arcs, especially at low frame rates.
        DrawBand(false);
        DrawBand(true);
    }

    private void DrawBand(bool edge)
    {
        _mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
        for (int i = 0; i < _samples.Count - 1; i++)
        {
            var a = _samples[i];
            var b = _samples[i + 1];
            var prev = _samples[Mathf.Max(0, i - 1)];
            var next = _samples[Mathf.Min(i + 2, _samples.Count - 1)];
            int steps = Mathf.Clamp(Mathf.CeilToInt(a.Tip.DistanceTo(b.Tip) / 0.13f), 1, 8);
            for (int j = 0; j < steps; j++)
            {
                float t = (float)j / steps;
                DrawSection(a.Base.CubicInterpolate(b.Base, prev.Base, next.Base, t),
                    a.Tip.CubicInterpolate(b.Tip, prev.Tip, next.Tip, t), Mathf.Lerp(a.Age, b.Age, t), edge);
            }
        }
        var last = _samples[^1];
        DrawSection(last.Base, last.Tip, last.Age, edge);
        _mesh.SurfaceEnd();
    }

    private void DrawSection(Vector3 from, Vector3 to, float age, bool edge)
    {
        float life = 1f - age / Lifetime;
        float alpha = Color.A * life * life;
        var rim = to.Lerp(from, 0.065f * life);
        _mesh.SurfaceSetColor(edge ? Color with { A = alpha } : Colors.Transparent);
        _mesh.SurfaceAddVertex(edge ? rim : to.Lerp(from, life));
        _mesh.SurfaceSetColor(edge ? new Color(0.73f, 1f, 1f, alpha * 1.75f) : Color with { A = alpha });
        _mesh.SurfaceAddVertex(edge ? to : rim);
    }
}
