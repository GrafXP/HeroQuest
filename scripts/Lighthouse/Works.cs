using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Lighthouse;

/// <summary>A small capstan. A hand turns it, and something elsewhere turns with it.</summary>
public partial class Handle : StaticBody3D, IUsable
{
    public string Does = Core.Lang.Key("Turn the mirror");
    public Func<bool> When;
    public event Action Turned;
    public string Prompt => Does;
    public Vector3 Spot => GlobalPosition;
    public float Range => 1.9f;
    public bool CanUse(PlayerController hero) => _wait <= 0f && When?.Invoke() != false;
    private float _wait, _turn;
    private Node3D _wheel;
    private static Mesh _post, _spokes;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask) = (Layers.World, 0);
        AddToGroup(IUsable.Group);
        AddToGroup("noclimb");
        if (_post == null)
        {
            var paint = new Painter(48);
            paint.Shaft(Vector3.Zero, Up(.12f), .42f, .36f, Monastery.Mason.Slate, 12);
            paint.Shaft(Up(.1f), Up(.86f), .13f, .1f, Bronze, 10);
            foreach (float y in new[] { .2f, .72f }) paint.Shaft(Up(y), Up(y + .06f), .17f, .17f, Gold, 10);
            _post = paint.Bake(Light.Paint);
            paint.Shaft(Up(-.05f), Up(.09f), .14f, .12f, Gold, 10);
            for (int i = 0; i < 4; i++)
            {
                var d = Radial(i * Tau / 4f);
                paint.Shaft(d * .08f, d * .46f + Up(.03f), .032f, .028f, Bronze, 6);
                paint.Shaft(d * .44f + Up(.0f), d * .44f + Up(.2f), .035f, .045f, Wood, 7);
            }
            for (int i = 0; i < 16; i++) paint.Shaft(Radial(i * Tau / 16f) * .36f + Up(.02f), Radial((i + 1) * Tau / 16f) * .36f + Up(.02f), .025f, .025f, Bronze, 5);
            _spokes = paint.Bake(Light.Paint);
        }
        AddChild(new MeshInstance3D { Mesh = _post });
        AddChild(_wheel = new Node3D { Position = Up(.88f) });
        _wheel.AddChild(new MeshInstance3D { Mesh = _spokes });
        VaultKit.Cylinder(this, .3f, 1f);
    }

    public void Use(PlayerController hero)
    {
        (_wait, _turn) = (.75f, _turn + Pi / 2f);
        Sfx.Play("vane_turn", GlobalPosition + Up(.9f), -5f, 1.4f);
        Turned?.Invoke();
    }

    public override void _PhysicsProcess(double delta)
    {
        _wait -= (float)delta;
        _wheel.Rotation = new Vector3(0, Lerp(_wheel.Rotation.Y, _turn, 1f - Exp(-9f * (float)delta)), 0);
    }
}

/// <summary>A brass feather that an arrow can set. Some stay as they are then, others go back and forth with every shot. +Z looks towards the archer.</summary>
public partial class Feather : StaticBody3D, IHittable, INamed
{
    public string Label => "Feather";
    /// <summary>One shot is enough for good.</summary>
    public bool Stays;
    public bool Down { get; private set; }
    public float Size = 1f;
    /// <summary>Refuses to move while this is false.</summary>
    public Func<bool> When;
    public event Action Struck;
    private Node3D _vane;
    private float _tilt, _shake, _wait;
    private StandardMaterial3D _eye;
    private static Mesh _plume, _base;

    public Feather(bool down = false) => Down = down;
    public Feather() { }

    public override void _Ready()
    {
        // Only blades and arrows meet it. Light and feet pass.
        (CollisionLayer, CollisionMask) = (Layers.Hittable, 0);
        AddToGroup("hittable");
        if (_plume == null)
        {
            var paint = new Painter(49);
            // The quill stands on the hinge and bends a little.
            Vector3 Quill(float t) => new(.1f * Sin(t * 2.2f), -.42f + 1.02f * t, 0);
            for (int i = 0; i < 6; i++) paint.Shaft(Quill(i / 6f), Quill((i + 1) / 6f), .035f - .004f * i, .031f - .004f * i, Bronze, 6);
            for (int i = 0; i < 9; i++)
            {
                float t = .24f + i * .082f, wide = .34f * Sin(Pi * (.16f + .8f * i / 9f));
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 a = Quill(t), b = Quill(t + .1f), c = a + new Vector3(s * wide, .17f, .03f);
                    var tint = (s > 0 ? Gold : Bronze) * (i % 2 == 0 ? 1f : .86f);
                    paint.Face(a, b, c, new Vector3(0, 0, -2f), tint);
                    paint.Face(a, b, c, new Vector3(0, 0, 2f), tint * .7f);
                }
            }
            _plume = paint.Bake(Light.Paint);
            foreach (int s in new[] { -1, 1 }) paint.Block(new Vector3(s * .17f, -.62f, 0), new Vector3(.09f, .3f, .22f), Dark, rough: .004f);
            paint.Shaft(new Vector3(-.24f, -.42f, 0), new Vector3(.24f, -.42f, 0), .05f, .05f, Gold, 8);
            paint.Block(new Vector3(0, -.68f, -.04f), new Vector3(.6f, .1f, .34f), Dark, rough: .004f);
            _base = paint.Bake(Light.Paint);
        }
        var body = new Node3D { Scale = Vector3.One * Size };
        AddChild(body);
        body.AddChild(new MeshInstance3D { Mesh = _base });
        body.AddChild(_vane = new Node3D { Position = new Vector3(0, -.42f, 0) });
        _vane.AddChild(new MeshInstance3D { Mesh = _plume, Position = new Vector3(0, .42f, 0) });
        _eye = new StandardMaterial3D { AlbedoColor = new Color("6a4a2a"), EmissionEnabled = true, Emission = Light.Sea };
        _vane.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .075f, Height = .15f, RadialSegments = 12, Rings = 6, Material = _eye }, Position = new Vector3(.07f, .62f, .05f) });
        VaultKit.Box(this, new Vector3(1f, 1.35f, .3f) * Size, new Vector3(0, .02f, 0) * Size);
        VaultKit.Light(this, new Vector3(0, .2f, .7f), new Color("ffdf9a"), 3.2f, .9f);
        _tilt = Down ? 1f : 0f;
        Pose();
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (!hit.Ranged)
        {
            _shake = .5f;
            Sfx.Play("feather_ring", GlobalPosition, -8f, .8f);
            return true;
        }
        if (_wait > 0f) return true;
        _wait = .5f;
        _shake = 1f;
        if (Stays && Down || When?.Invoke() == false)
        {
            Sfx.Play("feather_ring", GlobalPosition, -6f, .8f);
            return true;
        }
        Down = !Down;
        Sfx.Play("feather_ring", GlobalPosition, 0f, Down ? 1f : 1.12f);
        VaultKit.Shatter(GetParent(), GlobalPosition, new Color("ffd572"), 8, 3f, true);
        Struck?.Invoke();
        return true;
    }

    /// <summary>Puts it back without telling anyone.</summary>
    public void Rest(bool down) => Down = down;

    private void Pose() => _vane.Rotation = new Vector3(-1.15f * _tilt + .16f * _shake * Sin(_shake * 40f), 0, 0);

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _wait -= dt;
        _eye.EmissionEnergyMultiplier = Down == Stays && Stays ? .2f : 1.3f + .5f * Sin(Time.GetTicksMsec() * .004f);
        if (_shake <= 0f && _tilt == (Down ? 1f : 0f)) return;
        _shake = MoveToward(_shake, 0f, dt * 1.6f);
        _tilt = MoveToward(_tilt, Down ? 1f : 0f, dt * 6f);
        Pose();
    }
}

/// <summary>
/// A way over a gap made of leaves that unfold one after the other, level or as steps. Leaves of glass last as long as
/// their shell is lit, leaves of oak stay. From and To are points on the way itself.
/// </summary>
public partial class LeafWay : Node3D, IMechanism
{
    public Vector3 From, To;
    public float Wide = 2.4f;
    public bool Glass = true, StartOn;
    public bool On { get; private set; }
    /// <summary>It can be walked on right now.</summary>
    public bool Firm => _body.CollisionLayer != 0;
    private StaticBody3D _body;
    private MeshInstance3D[] _leaves;
    private Transform3D[] _rest;
    private float _k;
    private static StandardMaterial3D _glass;

    public override void _Ready()
    {
        var run = To - From;
        var flat = run with { Y = 0f };
        var x = flat.Normalized();
        var turn = new Basis(x, Vector3.Up, x.Cross(Vector3.Up));
        int n = Max(2, RoundToInt(flat.Length() / (Abs(run.Y) > .1f ? .42f : .62f)));
        _leaves = new MeshInstance3D[n];
        _rest = new Transform3D[n];
        float deep = flat.Length() / n;
        _glass ??= new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.66f, .93f, .97f, .46f), Roughness = .15f, Metallic = .1f, EmissionEnabled = true, Emission = new Color("bfeef0"), EmissionEnergyMultiplier = .55f, RimEnabled = true, Rim = .6f };
        Mesh leaf;
        if (Glass) leaf = new BoxMesh { Size = new Vector3(deep - .05f, .12f, Wide), Material = _glass };
        else
        {
            var paint = new Painter(50);
            paint.Block(new Vector3(0, -.09f, 0), new Vector3(deep - .03f, .17f, Wide), Monastery.Mason.Oak * 1.1f, rough: .006f);
            foreach (int s in new[] { -1, 1 }) paint.Block(new Vector3(0, -.12f, s * Wide * .46f), new Vector3(deep, .24f, .14f), Bronze, rough: .003f);
            leaf = paint.Bake(Light.Paint);
        }
        for (int i = 0; i < n; i++)
        {
            float y = Abs(run.Y) > .1f ? run.Y * (run.Y > 0f ? i + 1f : i) / n : 0f;
            _rest[i] = new Transform3D(turn, From + x * (deep * (i + .5f)) + Vector3.Up * (y - .07f));
            AddChild(_leaves[i] = new MeshInstance3D { Mesh = leaf, CastShadow = Glass ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On });
        }
        _body = new StaticBody3D { CollisionMask = 0 };
        if (!Glass) _body.AddToGroup("wood");
        AddChild(_body);
        var along = run.Normalized();
        var side = along.Cross(Vector3.Up).Normalized();
        _body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(run.Length() + .1f, .2f, Wide) }, Transform = new Transform3D(new Basis(along, side.Cross(along), side), (From + To) / 2f + Vector3.Down * .1f) });
        (On, _k) = (StartOn, StartOn ? 1f : 0f);
        Pose();
    }

    public void Set(bool on)
    {
        if (on == On) return;
        On = on;
        Sfx.Play(on ? "glass_unfold" : "glass_fold", (GlobalTransform * From + GlobalTransform * To) / 2f, 0f, Glass ? 1f : .7f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float want = On ? 1f : 0f;
        if (_k == want) return;
        _k = MoveToward(_k, want, (float)delta / (On ? .8f : .6f));
        Pose();
    }

    private void Pose()
    {
        // It bears as soon as it lies, and until most of it has gone.
        _body.CollisionLayer = (On ? _k > .9f : _k > .45f) ? Layers.World : 0;
        for (int i = 0; i < _leaves.Length; i++)
        {
            float k = Clamp(_k * (_leaves.Length + 3f) / 3f - i / 3f, 0f, 1f);
            _leaves[i].Visible = k > .01f;
            _leaves[i].Transform = _rest[i] * new Transform3D(new Basis(Vector3.Back, (1f - k) * -1.5f), new Vector3((1f - k) * -.3f, 0, 0));
            _leaves[i].Transparency = Glass ? 1f - k : 0f;
        }
    }
}
