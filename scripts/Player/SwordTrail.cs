using System.Collections.Generic;
using Godot;

namespace HeroQuest.Player;

/// <summary>
/// Ribbon that follows the blade between two markers while Emitting, fading out over Lifetime.
/// Lives in world space (top-level) and rebuilds an ImmediateMesh every frame.
/// </summary>
public partial class SwordTrail : MeshInstance3D
{
    [Export] public float Lifetime = 0.14f;
    [Export] public Color Color = new(0.85f, 0.95f, 1f, 0.55f);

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

    public override void _Process(double delta)
    {
        float dt = (float)delta;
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
            _samples.Add(new Sample { Base = _base.GlobalPosition, Tip = _tip.GlobalPosition, Age = 0f });

        _mesh.ClearSurfaces();
        if (_samples.Count < 2)
            return;
        _mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
        foreach (var s in _samples)
        {
            float a = 1f - s.Age / Lifetime;
            var c = new Color(Color.R, Color.G, Color.B, Color.A * a * a);
            _mesh.SurfaceSetColor(c with { A = c.A * 0.2f });
            _mesh.SurfaceAddVertex(s.Base);
            _mesh.SurfaceSetColor(c);
            _mesh.SurfaceAddVertex(s.Tip);
        }
        _mesh.SurfaceEnd();
    }
}
