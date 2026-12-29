using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Monastery;
using HeroQuest.Player;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Mill;

/// <summary>
/// A tarred line as thick as an arm, taut between floor and roof. Arrows fray it, a sword slides off, an axe parts it.
/// With a sleeve of iron on its +Z side it can only be cut from behind: by an axe that comes home.
/// </summary>
public partial class Lashing : StaticBody3D, IHittable, ILockable, INamed
{
    /// <summary>Iron on the side one sees.</summary>
    public bool Sleeved;
    public float High = 5f;
    public bool Cut;
    public event Action Parted;
    public string Label => "Tarred Line";
    public bool CanLock => !Cut;
    public Vector3 LockPoint => GlobalPosition + Up(1.35f);
    private Node3D _upper, _lower, _sleeve;
    /// <summary>How far the sleeve slides down when nothing holds it any more: until it stands on the bollard.</summary>
    private const float Slip = .51f - .75f;
    private float _shiver;
    private static bool _told, _toldSleeve;
    private static readonly Color Hemp = Paint("8a6a42"), Pitch = Paint("33271f");

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask) = (Layers.Hittable, 0);
        AddToGroup("hittable");
        AddToGroup("lockable");
        AddToGroup("noclimb");
        var paint = new Painter(561);
        void Strand(float from, float to)
        {
            int n = Max(1, RoundToInt((to - from) / .2f));
            for (int i = 0; i < n; i++)
            {
                float a = Lerp(from, to, i / (float)n), b = Lerp(from, to, (i + 1f) / n);
                paint.Shaft(Up(a), Up(b), .085f, .095f, (i % 3 == 0 ? Pitch : Hemp) * paint.Range(.85f, 1.1f), 7);
            }
        }
        // Bollard and rings stay when the line is gone.
        paint.Shaft(Up(-.02f), Up(.4f), .26f, .2f, Mason.Iron, 10);
        paint.Shaft(Up(.4f), Up(.52f), .3f, .28f, Bronze, 10);
        AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
        AddChild(_lower = new Node3D());
        Strand(.4f, 1.3f);
        _lower.AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
        AddChild(_upper = new Node3D { Position = Up(High) });
        paint.At = new Transform3D(Basis.Identity, Up(-High));
        Strand(1.3f, High);
        // A small axe head is stamped into a tag of lead.
        paint.Block(new Vector3(0, 1.75f, .12f), new Vector3(.26f, .3f, .04f), Paint("8b9196"), rough: 0f);
        foreach (int s in new[] { -1, 1 }) paint.Quad(new Vector3(-.02f, 1.98f, s * .145f), new Vector3(.02f, 1.98f, s * .145f), new Vector3(.02f, 1.8f, s * .145f), new Vector3(-.02f, 1.8f, s * .145f), Pitch);
        paint.Quad(new Vector3(.0f, 1.98f, .15f), new Vector3(.1f, 2.0f, .15f), new Vector3(.1f, 1.86f, .15f), new Vector3(.0f, 1.9f, .15f), Pitch);
        paint.At = Transform3D.Identity;
        _upper.AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
        if (Sleeved)
        {
            for (int i = 0; i < 7; i++)
            {
                float a = Pi * i / 7f, b = Pi * (i + 1) / 7f;
                Vector3 P(float t, float y, float r) => new(Cos(t) * r, y, Sin(t) * r);
                foreach (float r in new[] { .24f, .19f })
                {
                    var inside = r > .2f ? Up(1.4f) : new Vector3(0, 1.4f, 3f);
                    paint.Face(P(a, .75f, r), P(b, .75f, r), P(b, 2.2f, r), inside, Mason.Iron * 1.25f);
                    paint.Face(P(a, .75f, r), P(b, 2.2f, r), P(a, 2.2f, r), inside, Mason.Iron * 1.25f);
                }
            }
            foreach (float y in new[] { .8f, 1.4f, 2.1f }) for (int i = 0; i < 5; i++) paint.Shaft(Radial(Pi * (i + .5f) / 5f) * .24f + Up(y), Radial(Pi * (i + .5f) / 5f) * .29f + Up(y), .04f, .025f, Gold, 6);
            // Its hooked arrow: out, and back from the other side.
            for (int i = 0; i < 6; i++) { float a = -1.2f + i * .5f, b = a + .5f; paint.Shaft(new Vector3(Cos(a) * .13f, 1.12f + Sin(a) * .13f, .255f), new Vector3(Cos(b) * .13f, 1.12f + Sin(b) * .13f, .255f), .018f, .018f, Gold, 4); }
            AddChild(_sleeve = new MeshInstance3D { Name = "Sleeve", Mesh = paint.Bake(House.Look) });
        }
        VaultKit.Box(this, new Vector3(.75f, 2.6f, .75f), Up(1.35f));
        if (Cut) Gone();
    }

    private void Gone()
    {
        (_upper.Visible, _lower.Visible, CollisionLayer) = (false, false, 0);
        if (_sleeve != null) _sleeve.Position = Up(Slip);
        RemoveFromGroup("lockable");
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (Cut) return false;
        var at = GlobalPosition + Up(1.4f);
        bool axe = hit.Weapon == WeaponId.Axe;
        if (!axe)
        {
            _shiver = 1f;
            Sfx.Play("straw_hit", at, -3f, .8f);
            if (!_told) DungeonDirector.Hud(this)?.Whisper("The line is soaked in tar. It frays a little and holds. A small axe is stamped into its tag.");
            _told = true;
            return false;
        }
        if (Sleeved && !hit.Through(this))
        {
            _shiver = .6f;
            Sfx.Play("clang", at, 0f, 1.1f);
            if (!_toldSleeve) DungeonDirector.Hud(this)?.Whisper("Iron on this side. The bare fibres are on the other, and an axe comes home by the straightest way.");
            _toldSleeve = true;
            return false;
        }
        Cut = true;
        CollisionLayer = 0;
        RemoveFromGroup("lockable");
        Sfx.Play("rope_cut", at, 1f);
        VaultKit.Shatter(GetParent(), at, new Color("8a6a42"), 22, 4.5f);
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(_upper, "scale", new Vector3(1f, .03f, 1f), .45f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenProperty(_lower, "scale", new Vector3(1f, .35f, 1f), .3f);
        tween.Chain().TweenCallback(Callable.From(_upper.Hide));
        if (_sleeve != null) CreateTween().TweenProperty(_sleeve, "position", Up(Slip), .5f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
        Parted?.Invoke();
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_shiver <= 0f) return;
        _shiver = MoveToward(_shiver, 0f, (float)delta * 1.8f);
        _upper.Rotation = new Vector3(0, 0, .03f * _shiver * Sin(_shiver * 50f));
    }
}

/// <summary>A bronze vane in the course of the water. Whatever strikes it turns it: arrow, blade or axe. +Z looks towards the hero.</summary>
public partial class Vane : StaticBody3D, IHittable, INamed
{
    public string Label => "Vane";
    /// <summary>Which of its two sides is turned to the front: the blue one, or the amber one.</summary>
    public bool Turned;
    /// <summary>One blow is enough for good.</summary>
    public bool Stays;
    /// <summary>It only shows whether it can be struck right now, and turns back by itself.</summary>
    public bool Springs;
    public Func<bool> When;
    public event Action Struck;
    /// <summary>A blow that turned nothing.</summary>
    public event Action Refused;
    public float Size = 1f;
    /// <summary>A leaf in this colour. Such a vane stands edge on and in the shade while it cannot be struck.</summary>
    public Color? Tint;
    private Node3D _blade;
    private MeshInstance3D _paint;
    private float _angle, _wait, _knock;
    private StandardMaterial3D _eye;
    private static Mesh _frame, _leaf;
    private static StandardMaterial3D _shade;
    private static StandardMaterial3D Shade => _shade ??= new StandardMaterial3D { AlbedoColor = new Color(.06f, .07f, .08f, .72f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled };

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask) = (Layers.Hittable, 0);
        AddToGroup("hittable");
        if (_frame == null)
        {
            var paint = new Painter(562);
            for (int i = 0; i < 20; i++) paint.Shaft(new Vector3(Cos(i * Tau / 20f), Sin(i * Tau / 20f), 0) * .72f, new Vector3(Cos((i + 1) * Tau / 20f), Sin((i + 1) * Tau / 20f), 0) * .72f, .06f, .06f, i % 5 == 0 ? Gold : Bronze, 6);
            foreach (int s in new[] { -1, 1 }) paint.Shaft(new Vector3(0, s * .72f, 0), new Vector3(0, s * .92f, 0), .07f, .05f, Mason.Iron, 7);
            _frame = paint.Bake(House.Look);
            _leaf = Leaf(paint, Paint("2f7f95"), Paint("d8973c"));
        }
        var body = new Node3D { Scale = Vector3.One * Size };
        AddChild(body);
        body.AddChild(new MeshInstance3D { Mesh = _frame });
        body.AddChild(_blade = new Node3D());
        _blade.AddChild(_paint = new MeshInstance3D { Mesh = Tint is { } tint ? Leaf(new Painter(563), tint, tint * .8f) : _leaf });
        _eye = new StandardMaterial3D { AlbedoColor = new Color("59422a"), EmissionEnabled = true, Emission = new Color("ffcf7a") };
        body.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .09f, Height = .18f, RadialSegments = 12, Rings = 6, Material = _eye }, Position = new Vector3(0, .98f, 0) });
        VaultKit.Box(this, new Vector3(1.5f, 1.6f, .3f) * Size, Vector3.Zero);
        VaultKit.Light(this, new Vector3(0, .3f, .8f), new Color("ffd9a0"), 3.4f, .8f);
        _angle = Turned ? Pi : 0f;
        _blade.Rotation = new Vector3(0, _angle, 0);
    }

    /// <summary>A leaf like the blade of an oar, with a colour on either side.</summary>
    private static Mesh Leaf(Painter paint, Color front, Color back)
    {
        foreach (int side in new[] { -1, 1 })
        {
            var col = side > 0 ? front : back;
            Vector3 E(float t) => new(Cos(t) * .54f, Sin(t) * .6f, side * .03f);
            for (int i = 0; i < 18; i++) paint.Face(new Vector3(0, 0, side * .07f), E(i * Tau / 18f), E((i + 1) * Tau / 18f), new Vector3(0, 0, -side), col * (i % 2 == 0 ? 1f : .9f));
            for (int k = -1; k <= 1; k++) paint.Beam(new Vector3(-.34f, k * .2f - .04f, side * .07f), new Vector3(.34f, k * .2f + .04f, side * .07f), .05f, .03f, Chalk, Vector3.Up);
        }
        paint.Shaft(new Vector3(0, -.7f, 0), new Vector3(0, .7f, 0), .05f, .05f, Gold, 8);
        return paint.Bake(House.Look);
    }

    private bool Yields => !(Stays && Turned) && When?.Invoke() != false;

    public bool TakeHit(in HitInfo hit)
    {
        if (_wait > 0f) return true;
        _wait = .6f;
        if (!Yields)
        {
            _knock = 1f;
            Sfx.Play("clang", GlobalPosition, -8f, .8f);
            Refused?.Invoke();
            return true;
        }
        Turned = !Turned;
        Sfx.Play("feather_ring", GlobalPosition, 0f, .72f);
        VaultKit.Shatter(GetParent(), GlobalPosition, new Color("d8973c"), 9, 3f, true);
        Struck?.Invoke();
        if (Springs) Turned = false;
        if (Springs) _angle = Tau;
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _wait -= dt;
        _knock = MoveToward(_knock, 0f, dt * 2.4f);
        bool shut = Tint != null && !Yields;
        if (Tint != null) _paint.MaterialOverlay = shut ? Shade : null;
        _angle = MoveToward(_angle, Turned ? Pi : shut ? Pi / 2f : 0f, dt * 7f);
        _blade.Rotation = new Vector3(0, _angle + .12f * _knock * Sin(_knock * 40f), 0);
        _eye.EmissionEnergyMultiplier = MoveToward(_eye.EmissionEnergyMultiplier, Yields ? 1.5f : .05f, dt * 5f);
    }
}
