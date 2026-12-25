using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.Weights;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Monastery;

/// <summary>
/// The great bowl of a scale, as heavy as five. It is winched up, hangs for a moment, and falls on the same plate again
/// and again. Its shadow shows where. The origin is the middle of the plate's surface.
/// </summary>
public partial class FallingBowl : Node3D
{
    public const int Heavy = 5;
    public float High = 9f, Rope = 15f, Up_ = 2.2f, Hold = 1.6f, Stay = 6.5f;
    public WeighPlate Plate;

    /// <summary>It lies on the plate.</summary>
    public bool Lies { get; private set; }
    private Node3D _bowl;
    private MeshInstance3D _line, _shade;
    private StaticBody3D _body;
    private float _time, _height, _fall;
    private enum Phase { Rise, Hang, Fall, Lie }
    private Phase _phase = Phase.Rise;

    public override void _Ready()
    {
        AddChild(_bowl = Model(1f));
        AddChild(_line = Line());
        AddChild(_shade = Shade(1.35f));
        // It can be felt only while it lies: above that nobody reaches it, and on its way it pushes nobody into the floor.
        AddChild(_body = new StaticBody3D { Name = "Body", CollisionLayer = 0, CollisionMask = 0, Position = Up(.05f) });
        _body.AddToGroup("noclimb");
        VaultKit.Cylinder(_body, 1.22f, .8f);
        VaultKit.Cylinder(_body, .9f, 1f);
        _height = .1f;
        Settle();
    }

    /// <summary>A shallow bronze bowl with five studs, its rim up. The Bearer carries two of them.</summary>
    public static Node3D Model(float size)
    {
        var paint = new Painter(74);
        Color bronze = Bronze, dark = Mason.Tar;
        (float R, float Y)[] row = { (.3f, 0), (.75f, .1f), (1.05f, .36f), (1.2f, .74f) };
        for (int i = 0; i < 3; i++) paint.Shaft(Up(row[i].Y), Up(row[i + 1].Y), row[i].R, row[i + 1].R, bronze * (.8f + .12f * i), 24);
        paint.Shaft(Up(.7f), Up(.8f), 1.26f, 1.26f, Gold, 24);
        paint.Shaft(Up(.795f), Up(.805f), 1.12f, 1.12f, dark, 24);
        // Stones fill it.
        for (int i = 0; i < 9; i++) paint.Boulder(Radial(i * 2.4f) * Sqrt(i / 9f) * .85f + Up(.78f), paint.Range(.26f, .4f), Mason.Slate * paint.Range(.8f, 1.1f), .7f, 0f, 2, 7);
        for (int k = 0; k < 4; k++)
            for (int i = 0; i < Heavy; i++)
            {
                float a = k * Pi / 2f + (i - 2) * .13f;
                paint.Shaft(Radial(a) * 1.1f + Up(.56f), Radial(a) * 1.21f + Up(.55f), .06f, .035f, Gold, 8);
            }
        for (int i = 0; i < 4; i++)
        {
            var at = Radial(Pi / 4f + i * Pi / 2f) * 1.2f + Up(.78f);
            paint.Shaft(at, Up(2.4f), .035f, .035f, Mason.Iron, 5);
        }
        paint.Shaft(Up(2.3f), Up(2.55f), .12f, .08f, Mason.Copper, 8);
        var model = new Node3D { Scale = Vector3.One * size };
        model.AddChild(new MeshInstance3D { Mesh = paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") }), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided });
        return model;
    }

    /// <summary>One metre long: its scale is its length.</summary>
    public static MeshInstance3D Line() => new()
    {
        Mesh = new CylinderMesh { TopRadius = .055f, BottomRadius = .055f, Height = 1f, RadialSegments = 6, Rings = 1, Material = VaultKit.Pigment(new Color("c9713c"), 0f, .4f) }, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off,
    };

    /// <summary>The dark spot on the floor below something heavy.</summary>
    public static MeshInstance3D Shade(float radius) => new()
    {
        Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = .02f, RadialSegments = 32, Rings = 1, Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.05f, .02f, .06f, 0f), RenderPriority = 1 } },
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    public static void Tint(MeshInstance3D shade, float dark) => ((StandardMaterial3D)((CylinderMesh)shade.Mesh).Material).AlbedoColor = new Color(.05f, .02f, .06f, dark);

    private void Enter(Phase phase) => (_phase, _time) = (phase, 0f);

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (DungeonDirector.Hero(this) is not { } hero || hero.GlobalPosition.DistanceTo(GlobalPosition) > 45f) return;
        _time += dt;
        switch (_phase)
        {
            case Phase.Rise:
                _height = Lerp(.05f, High, SmoothStep(0f, 1f, _time / Up_));
                if (_time > Up_) Enter(Phase.Hang);
                break;
            case Phase.Hang:
                if (_time < Hold) break;
                Enter(Phase.Fall);
                _fall = 0f;
                Sfx.Play("rope_cut", _bowl.GlobalPosition, -6f, .8f);
                break;
            case Phase.Fall:
                _fall += 42f * dt;
                _height -= _fall * dt;
                if (_height > .05f) break;
                _height = .05f;
                Enter(Phase.Lie);
                Lies = true;
                Plate.Bears = Heavy;
                Sfx.Play("gong_great", _bowl.GlobalPosition, -5f, .7f);
                Fx.Dust(GetParent(), GlobalPosition, 2f);
                DungeonDirector.Rumble(this, .16f, 26f);
                var to = (hero.GlobalPosition - GlobalPosition) with { Y = 0f };
                if (to.Length() < 1.7f && Abs(hero.GlobalPosition.Y - GlobalPosition.Y) < 2f)
                    hero.ReceiveHit(new HitInfo { Source = this, Origin = GlobalPosition, Direction = to.Normalized(), Damage = 1, Knockback = 8f, Heavy = true });
                break;
            case Phase.Lie:
                if (_time < Stay || Bears(hero)) break;
                Lies = false;
                Plate.Bears = 0;
                Enter(Phase.Rise);
                Sfx.Play("vane_turn", _bowl.GlobalPosition, -4f, .7f);
                break;
        }
        Settle();
        VaultKit.Harden(_body, Lies);
    }

    /// <summary>With somebody on top it is too heavy to go up.</summary>
    private bool Bears(PlayerController hero)
    {
        var way = hero.GlobalPosition - GlobalPosition;
        return _body.CollisionLayer != 0 && way.Y is > .5f and < 1.5f && (way with { Y = 0f }).Length() < 1.6f;
    }

    private void Settle()
    {
        _bowl.Position = Up(_height);
        float low = _height + 2.4f;
        _line.Position = Up((low + Rope) / 2f);
        _line.Scale = new Vector3(1f, Max(.05f, Rope - low), 1f);
        _shade.Position = Up(.03f);
        Tint(_shade, _phase == Phase.Lie ? 0f : .2f + .45f * (1f - _height / High));
    }
}
