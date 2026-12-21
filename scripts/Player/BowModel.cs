using Godot;

namespace HeroQuest.Player;

/// <summary>
/// The bow with bending limbs, a string and a nocked arrow. Local axes: upper limb +Z, arrow +X,
/// origin in the fist. Used in the hero's hand, on the back and in the first-person view.
/// </summary>
public partial class BowModel : Node3D
{
    // From arsenal.py: hinge of the limbs, string nock on a limb (distance, x) and the pull of bow() in build_hero.py.
    private const float LimbRoot = .115f, TipDistance = .525f, TipX = -.07f, Brace = -.1f, Pull = .45f;

    /// <summary>0 = at rest, 1 = full draw.</summary>
    public float Draw { get; set; }
    public bool Nocked { get; set; }
    /// <summary>Shortens the pull, e.g. to keep the drawing hand in the first-person view.</summary>
    public float PullScale { get; set; } = 1f;
    public Vector3 Nock { get; private set; }
    public MeshInstance3D Arrow { get; private set; }

    private readonly Node3D[] _limbs = new Node3D[2];
    private readonly MeshInstance3D[] _strings = new MeshInstance3D[2];
    private float _twang, _was;

    public override void _Ready()
    {
        WeaponKit.Make("BowRiser", this);
        var cord = new StandardMaterial3D { AlbedoColor = new Color("f6ead0"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        for (int i = 0; i < 2; i++)
        {
            _limbs[i] = new Node3D { Position = new Vector3(0, 0, i == 0 ? LimbRoot : -LimbRoot) };
            AddChild(_limbs[i]);
            WeaponKit.Make(i == 0 ? "BowUpper" : "BowLower", _limbs[i]);
            _strings[i] = new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = .0032f, BottomRadius = .0032f, Height = 1f, RadialSegments = 5, Rings = 1, Material = cord },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(_strings[i]);
        }
        Arrow = WeaponKit.Make("Arrow", this);
        Pose(0f);
    }

    /// <summary>Let the string snap back and hum.</summary>
    public void Twang()
    {
        _twang = 1f;
        Draw = 0f;
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        _twang = Mathf.MoveToward(_twang, 0f, (float)delta * 3f);
        _was += (float)delta;
        Pose(Draw - .07f * _twang * _twang * Mathf.Sin(_was * 90f));
    }

    private void Pose(float draw)
    {
        Nock = new Vector3(Brace - Pull * PullScale * draw, 0, 0);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? 1f : -1f;
            // The tips swing toward the archer as the string comes back.
            _limbs[i].Rotation = new Vector3(0, -side * (.05f + .24f * Mathf.Max(0f, draw)), 0);
            var tip = _limbs[i].Transform * new Vector3(TipX, 0, side * TipDistance);
            var run = Nock - tip;
            var y = run.Normalized();
            _strings[i].Transform = new Transform3D(new Basis(Vector3.Up, y, Vector3.Up.Cross(y)).Scaled(Vector3.One), (tip + Nock) / 2f);
            _strings[i].Scale = new Vector3(1, run.Length(), 1);
        }
        Arrow.Visible = Nocked;
        Arrow.Transform = new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2f), Nock);
    }
}
