using Godot;
using HeroQuest.Audio;
using HeroQuest.Dungeon;
using HeroQuest.World;
using HeroQuest.World.Island;

namespace HeroQuest.Player;

/// <summary>The torch in the hero's left hand. It stays upright and swings a little behind every movement.</summary>
public partial class TorchModel : Node3D
{
    private const float Head = .56f;
    public bool Lit { get; private set; }
    internal bool Preview { get; init; }
    /// <summary>Middle of the flame, in the world.</summary>
    public Vector3 Flame => GlobalPosition + _up * (Head + .1f);
    /// <summary>How far it is stretched out towards the front, 0..1.</summary>
    public float Reach;
    /// <summary>The way the hero looks.</summary>
    public Vector3 Forward = Vector3.Forward;

    private static Mesh _mesh;
    public static Mesh Shape => _mesh ??= Build();
    private CpuParticles3D _fire;
    private OmniLight3D _light;
    private MeshInstance3D _halo, _core;
    private SoundLoop _crackle;
    private Vector3 _up = Vector3.Up, _last, _lag;
    private float _time, _glow;

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        AddChild(new MeshInstance3D { Mesh = Shape });
        _fire = Campfire.Flames(.4f);
        _fire.Position = Vector3.Up * Head;
        _fire.Emitting = false;
        _fire.LocalCoords = true;
        _fire.Lifetime = .5f;
        AddChild(_fire);
        AddChild(_core = new MeshInstance3D
        {
            Mesh = Campfire.Tongue(.46f, VaultKit.Pigment(new Color("ffb331"), 1.75f)),
            Position = Vector3.Up * (Head + .07f), Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        AddChild(_light = new OmniLight3D
        {
            Position = Vector3.Up * (Head + .35f), LightColor = VaultKit.Flame, OmniRange = 15f, OmniAttenuation = 1.15f, LightEnergy = 0f, ShadowEnabled = !Preview, OmniShadowMode = OmniLight3D.ShadowMode.DualParaboloid, ShadowBias = .06f, Visible = false,
        });
        AddChild(_halo = Campfire.Halo(.3f));
        _halo.Position = Vector3.Up * (Head + .1f);
        if (!Preview)
        {
            _crackle = SoundLoop.On(this, "fire", 0f, Vector3.Up * Head, .3f);
            _crackle.Pitch = _crackle.PitchScale = 1.25f;
        }
        _last = GlobalPosition;
    }

    private static Mesh Build()
    {
        var paint = new Painter(77);
        Color wood = Painter.Paint("6b4630"), cloth = Painter.Paint("5a4636"), ring = Painter.Paint("c78438");
        paint.Shaft(new Vector3(0, -.24f, 0), new Vector3(0, .42f, 0), .022f, .03f, wood, 7);
        paint.Shaft(new Vector3(0, -.255f, 0), new Vector3(0, -.225f, 0), .034f, .03f, ring, 7);
        paint.Shaft(new Vector3(0, .37f, 0), new Vector3(0, .4f, 0), .05f, .055f, ring, 8);
        paint.Shaft(new Vector3(0, .4f, 0), new Vector3(0, .49f, 0), .05f, .078f, cloth, 8);
        paint.Shaft(new Vector3(0, .49f, 0), new Vector3(0, Head, 0), .078f, .055f, cloth * .55f, 8);
        for (int i = 0; i < 3; i++) paint.Beam(Painter.Radial(i * 2.1f) * .06f + Painter.Up(.4f), Painter.Radial(i * 2.1f + .9f) * .074f + Painter.Up(.51f), .03f, .014f, Painter.Paint("8d7355"));
        return paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") });
    }

    public void Light(bool on)
    {
        if (Lit == on) return;
        Lit = on;
        _fire.Emitting = on;
        _core.Visible = on;
        if (Preview) return;
        _crackle.Level = on ? .8f : 0f;
        Sfx.Play(on ? "torch_light" : "torch_out", Flame);
        if (!on) return;
        _light.Visible = true;
        VaultKit.Shatter(GetTree().CurrentScene, Flame, VaultKit.Flame, 12, 2.4f, true);
    }

    public override void _Process(double delta)
    {
        float dt = Mathf.Min(.1f, (float)delta);
        _time += dt;
        // The hand decides where it is, its own weight how it stands.
        var speed = (GlobalPosition - _last) / Mathf.Max(dt, .001f);
        _last = GlobalPosition;
        if (speed.Length() > 25f) speed = Vector3.Zero;
        _lag = _lag.Lerp(speed, 1f - Mathf.Exp(-7f * dt));
        var up = (Vector3.Up + Forward * Mathf.Lerp(.16f, .95f, Reach) - (_lag with { Y = 0f }) * .045f).Normalized();
        _up = _up.Slerp(up, 1f - Mathf.Exp(-12f * dt)).Normalized();
        var side = _up.Cross(Forward).Normalized();
        if (side.LengthSquared() < .5f) side = Vector3.Right;
        GlobalBasis = new Basis(side, _up, side.Cross(_up));

        _glow = Mathf.MoveToward(_glow, Lit ? 1f : 0f, dt * 4f);
        float dark = Preview ? 0f : 1f - DayNight.LightAt(this), flicker = 1f + .09f * Mathf.Sin(_time * 11f) + .07f * Mathf.Sin(_time * 17.3f + 1f) + .05f * Mathf.Sin(_time * 5.1f);
        _light.LightEnergy = _glow * flicker * Mathf.Lerp(1.1f, 3.6f, dark);
        _light.Visible = _glow > .01f;
        _halo.Visible = _glow > .01f && dark > .02f;
        _halo.Transparency = 1f - _glow * dark * .5f;
        _core.Scale = Vector3.One * (.85f + .25f * flicker - .15f);
    }
}
