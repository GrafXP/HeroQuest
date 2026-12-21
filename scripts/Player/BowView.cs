using Godot;

namespace HeroQuest.Player;

/// <summary>First-person arms and bow, hung on the camera while aiming. Sways with movement and drops away when lowered.</summary>
public partial class BowView : Node3D
{
    private static readonly Vector3 Fist = new(-.2f, -.17f, -.74f);   // left of the line of sight

    public float Draw { get; set; }
    public bool Nocked { get; set; }
    /// <summary>Lens width relative to the unzoomed view. Keeps the bow the same size on screen while zooming.</summary>
    public float Lens { get; set; } = 1f;
    /// <summary>0 = out of view, 1 = raised.</summary>
    public float Raised { get; private set; }

    private BowModel _bow;
    private Node3D _hand;
    private MeshInstance3D _bowArm, _drawArm;
    private float _time, _kick, _sway;
    private Vector2 _lag;
    private Vector3 _lastForward;

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        _bow = new BowModel { PullScale = .72f };
        AddChild(_bow);
        _bowArm = WeaponKit.Make("ViewArmL", _bow);
        // The elbow hangs down and out while the fist stays on the riser.
        _bowArm.Basis = new Basis(Vector3.Back, Mathf.DegToRad(-24f)) * new Basis(Vector3.Up, Mathf.DegToRad(-30f));
        _hand = new Node3D();
        _bow.AddChild(_hand);
        _drawArm = WeaponKit.Make("ViewArmR", _hand);
        _hand.Basis = new Basis(Vector3.Back, Mathf.DegToRad(16f)) * new Basis(Vector3.Up, Mathf.DegToRad(24f));
        WeaponKit.MakeForeground(this);
        Visible = false;
    }

    public void Loose()
    {
        _kick = 1f;
        _bow.Twang();
    }

    /// <summary>Called every frame by the camera rig.</summary>
    public void Pose(float raise, float speed, Vector3 forward, float dt)
    {
        Raised = Mathf.MoveToward(Raised, raise, dt * 6f);
        Visible = Raised > .01f;
        if (!Visible) { _lastForward = forward; return; }
        _time += dt;
        _kick = Mathf.MoveToward(_kick, 0f, dt * 3.5f);
        _sway = Mathf.Lerp(_sway, Mathf.Min(speed / 2f, 1f), 1f - Mathf.Exp(-6f * dt));
        // The arms trail behind quick turns.
        var turn = forward - _lastForward;
        _lastForward = forward;
        var right = forward.Cross(Vector3.Up).Normalized();
        _lag = (_lag + new Vector2(turn.Dot(right), turn.Y) * .5f).LimitLength(.07f) * Mathf.Exp(-9f * dt);

        float up = Mathf.SmoothStep(0f, 1f, Raised), breath = Mathf.Sin(_time * 1.7f) * .004f;
        float step = _time * 9f;
        float strain = Draw * Draw * .0022f * Mathf.Sin(_time * 31f);
        var place = Fist + new Vector3(-_lag.X + _sway * .012f * Mathf.Sin(step * .5f) + strain, -_lag.Y + breath + _sway * .01f * Mathf.Sin(step) - (1f - up) * .55f,
            .03f * Draw - .06f * _kick);
        // Bow frame: arrow (+X) into the view, upper limb (+Z) up, tipped to the right.
        var level = new Basis(Vector3.Up, Mathf.DegToRad(-4.5f)) * new Basis(Vector3.Forward, Vector3.Left, Vector3.Up);
        var pose = new Basis(Vector3.Back, Mathf.DegToRad(-13f - 8f * _kick)) * new Basis(Vector3.Right, Mathf.DegToRad(1.6f + 5f * _kick - 24f * (1f - up))) * level;
        Transform = new Transform3D(Basis.FromScale(new Vector3(Lens, Lens, 1f)), Vector3.Zero) * new Transform3D(pose, place);
        _bow.Draw = Draw;
        _bow.Nocked = Nocked;
        _hand.Position = _bow.Nock;
        // After the shot the hand drifts back before it fetches the next arrow.
        _hand.Position += new Vector3(-.16f * _kick, .05f * _kick, 0);
    }
}
