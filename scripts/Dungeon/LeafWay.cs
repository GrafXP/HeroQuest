using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Dungeon;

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
            leaf = paint.Bake(House.Look);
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
