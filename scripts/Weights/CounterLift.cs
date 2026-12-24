using Godot;
using HeroQuest.Audio;
using HeroQuest.Dungeon;
using HeroQuest.World;
using static HeroQuest.World.Painter;

namespace HeroQuest.Weights;

/// <summary>
/// A platform and a basket on the two ends of one rope. The heavier one sinks and pulls the other up, faster the more
/// it outweighs it. The platform alone weighs one, so it comes back down when the basket is empty.
/// </summary>
public partial class CounterLift : Node3D
{
    /// <summary>Lower stop of the platform and upper stop of the basket.</summary>
    public Vector3 Low, High;
    /// <summary>Metres both move, and the height of the wheels.</summary>
    public float Travel = 3f, Wheels = 9f;
    public const int Own = 1;
    /// <summary>Half the width of the basket.</summary>
    public float Roomy = .8f;
    /// <summary>A catch holds the platform down until somebody stands on it, so that the basket can be filled in peace.</summary>
    public bool Waits = true;
    /// <summary>Another catch, which holds it down until this is true.</summary>
    public System.Func<bool> Unbound;
    /// <summary>A pawl falls in when it arrives at the top with somebody on it, and holds it there.</summary>
    public bool Pawl;
    /// <summary>The pawl holds it. Set it before it enters the scene to begin at the top.</summary>
    public bool Docked;
    public event System.Action Arrived;
    private bool _home;

    public Deck Platform { get; private set; }
    public Deck Basket { get; private set; }
    /// <summary>Metres the platform has risen.</summary>
    public float Risen { get; private set; }

    private float _speed;
    private readonly MeshInstance3D[] _ropes = new MeshInstance3D[2], _wheels = new MeshInstance3D[2];
    private SoundLoop _creak;

    public override void _Ready()
    {
        var paint = new Painter(63);
        Color wood = Paint("7a5236"), dark = Paint("54382a");
        var look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        const float half = .95f;
        // The platform: planks between two beams, held by a yoke.
        for (int i = 0; i < 5; i++) paint.Block(new Vector3((i - 2) * .38f, -.1f, 0), new Vector3(.36f, .1f, half * 2f), wood * paint.Range(.86f, 1.1f), rough: .006f);
        foreach (int side in new[] { -1, 1 })
        {
            paint.Beam(new Vector3(-half, -.15f, side * .6f), new Vector3(half, -.15f, side * .6f), .14f, .1f, dark);
            paint.Shaft(new Vector3(0, -.1f, side * half), new Vector3(0, 2.7f, side * .12f), .035f, .035f, dark, 6);
        }
        AddChild(Platform = new Deck { Name = "Platform", Half = Vector2.One * half, Position = Low });
        Platform.AddChild(new MeshInstance3D { Mesh = paint.Bake(look) });

        // The basket has a rim, so that things can be thrown in.
        const float rim = .42f;
        float small = Roomy;
        paint.Block(Up(-.12f), new Vector3(small * 2f, .12f, small * 2f), dark, rough: .006f);
        for (int side = 0; side < 4; side++)
        {
            var out_ = Radial(side * Mathf.Pi / 2f);
            var along = Radial(side * Mathf.Pi / 2f + Mathf.Pi / 2f);
            for (int k = 0; k < 3; k++) paint.Beam(out_ * (small - .04f) - along * small + Up(.07f + k * .145f), out_ * (small - .04f) + along * small + Up(.07f + k * .145f), .08f, .11f, Paint("b88a50") * paint.Range(.86f, 1.08f));
            var corner = (out_ + along) * (small - .05f);
            paint.Shaft(corner + Up(.4f), Up(2.3f), .02f, .02f, dark, 5);
        }
        AddChild(Basket = new Deck { Name = "Basket", Half = Vector2.One * small, Rim = rim, Position = High });
        Basket.AddChild(new MeshInstance3D { Mesh = paint.Bake(look) });

        var hemp = VaultKit.Pigment(new Color("c79a5b"));
        for (int i = 0; i < 2; i++)
        {
            var at = (i == 0 ? Low : High) with { Y = Wheels };
            // One metre long: its scale is its length.
            AddChild(_ropes[i] = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .045f, BottomRadius = .045f, Height = 1f, RadialSegments = 6, Rings = 1, Material = hemp }, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off });
            _wheels[i] = VaultKit.Make("Cog", this, at);
            _wheels[i].Scale = new Vector3(.42f, .42f, .8f);
        }
        var span = new Painter(64);
        span.Shaft(Low with { Y = Wheels + .42f }, High with { Y = Wheels + .42f }, .045f, .045f, Paint("c79a5b"), 6);
        AddChild(new MeshInstance3D { Mesh = span.Bake(look) });
        _creak = SoundLoop.On(this, "clockwork", 0f, Low with { Y = Wheels }, .3f);
        if (Docked) Risen = Travel;
    }

    /// <summary>Down again, whatever lies in the basket.</summary>
    public void Return() => (Docked, _home) = (false, true);

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        int more = Basket.Weigh(dt) - Platform.Weigh(dt) - Own;
        float want = more == 0 ? 0f : Mathf.Sign(more) * Mathf.Min(1.5f, .5f + .22f * Mathf.Abs(more));
        if (_home) want = -2.4f;
        if (_home && Risen <= 0f) _home = false;
        if (Docked) want = 0f;
        if (want < 0f && Risen <= 0f || want > 0f && Risen >= Travel) want = 0f;
        // At the bottom it only starts when everything has been weighed. Otherwise somebody who steps on and off again
        // would send it on its way alone.
        if (want >= 0f && Risen < .06f && !Docked && (Waits && !Platform.Boarded || !Platform.Sure || Unbound?.Invoke() == false)) want = Risen > 0f ? -.4f : 0f;
        // Nobody gets crushed.
        if (want > 0f && Basket.Blocked || want < 0f && Platform.Blocked) (want, _speed) = (0f, 0f);
        _speed = Mathf.MoveToward(_speed, want, dt * 1.6f);
        float before = Risen;
        Risen = Mathf.Clamp(Risen + _speed * dt, 0f, Travel);
        if (Risen != before && Risen is 0f || Risen != before && Risen == Travel)
        {
            Sfx.Play("stone_stop", (_speed > 0f ? Basket : Platform).GlobalPosition, -4f);
            DungeonDirector.Rumble(this, .04f, 16f);
            _speed = 0f;
            if (Risen > 0f && Pawl && Platform.Boarded && !Docked)
            {
                Docked = true;
                Sfx.Play("stone_lock", Platform.GlobalPosition);
                Arrived?.Invoke();
            }
        }
        Platform.MoveTo(Low + Up(Risen));
        Basket.MoveTo(High - Up(Risen));
        Hang(_ropes[0], Low, Low.Y + Risen + 2.65f);
        Hang(_ropes[1], High, High.Y - Risen + 2.25f);
        for (int i = 0; i < 2; i++) _wheels[i].Rotation = new Vector3(0, 0, Risen / .45f);
        _creak.Level = Mathf.Min(1f, Mathf.Abs(_speed));
    }

    private void Hang(MeshInstance3D rope, Vector3 at, float from)
    {
        rope.Position = new Vector3(at.X, (from + Wheels) / 2f, at.Z);
        rope.Scale = new Vector3(1f, Mathf.Max(.05f, Wheels - from), 1f);
    }
}
