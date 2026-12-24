using Godot;
using HeroQuest.Audio;
using HeroQuest.Dungeon;

namespace HeroQuest.World.Island;

/// <summary>
/// The Sink breathes. It draws air in for a while, holds it, and lets it out: then a column of cold wind rises
/// around the great seal and carries a glider up over the rim.
/// </summary>
public partial class Breath : Node3D
{
    public const float In = 4.5f, Hold = 1.2f, Out = 11f, Rest = 5.5f;
    public GreatSeal Seal;
    public float Radius = 9f, Height = 106f;

    /// <summary>The story is told: no breath any more, only a draught.</summary>
    private static bool Quiet => Beneath.BeneathTheLand.Over;
    /// <summary>The wind is rising.</summary>
    public bool Rising => _draft.Active;
    private Updraft _draft;
    private CpuParticles3D _ash, _drawn;
    private float _time;
    private int _phase = -1;

    public override void _Ready()
    {
        AddChild(_draft = new Updraft { Name = "Draft", Radius = Radius, Height = Height, Speed = 11f, Gather = 4.6f, Active = false, RibbonWidth = .63f, Position = Vector3.Up * .4f });
        // Spread the ash up the column so the change of direction reaches the rim promptly.
        _ash = Flakes(320, 5.8f, 9f, 13f, Vector3.Up, Radius * .95f, Height * .35f + .5f, Height * .7f);
        _drawn = Flakes(210, 4f, 7f, 10f, Vector3.Down, Radius * 1.7f, Height * .86f, 1f);
        _time = In + Hold + Out;
    }

    /// <summary>Dust that shows which way the air goes.</summary>
    private CpuParticles3D Flakes(int amount, float life, float slow, float fast, Vector3 way, float radius, float from, float span)
    {
        var fade = new Gradient();
        fade.SetColor(0, new Color(.8f, .78f, .95f, 0f));
        fade.SetColor(1, new Color(.8f, .78f, .95f, 0f));
        fade.AddPoint(.15f, new Color(.86f, .84f, 1f, .75f));
        fade.AddPoint(.75f, new Color(.8f, .8f, .96f, .5f));
        var paint = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true, BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY,
        };
        var flakes = new CpuParticles3D
        {
            Emitting = false, Amount = amount, Lifetime = life, ColorRamp = fade, Mesh = new QuadMesh { Size = new Vector2(.134f, 1.76f), Material = paint }, Position = Vector3.Up * from,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring, EmissionRingAxis = Vector3.Up, EmissionRingRadius = radius, EmissionRingInnerRadius = radius * .25f, EmissionRingHeight = span,
            Direction = way, Spread = 3f, InitialVelocityMin = slow, InitialVelocityMax = fast, Gravity = Vector3.Zero, ScaleAmountMin = .5f, ScaleAmountMax = 1.5f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 260f,
        };
        AddChild(flakes);
        return flakes;
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        // While the shaft is open there is nothing for the wind to press through.
        // Nothing breathes down there any more. What still rises is only the draught of a deep shaft: quiet, and always.
        if (Quiet)
        {
            if (_phase == 9) return;
            _phase = 9;
            (_drawn.Emitting, _ash.Emitting) = (false, false);
            _draft.SetActive(true);
            return;
        }
        bool shut = Seal == null || Seal.Place < .02f && !Seal.Moving;
        float t = _time % (In + Hold + Out + Rest);
        int phase = !shut ? 3 : t < In ? 0 : t < In + Hold ? 1 : t < In + Hold + Out ? 2 : 3;
        if (phase == _phase) return;
        _phase = phase;
        _drawn.Emitting = phase == 0;
        _ash.Emitting = phase == 2;
        _draft.SetActive(phase == 2);
        if (phase == 0) Sfx.Play("sink_inhale", GlobalPosition + Vector3.Up * 6f);
        if (phase != 2) return;
        Sfx.Play("sink_exhale", GlobalPosition + Vector3.Up * 6f);
        DungeonDirector.Rumble(this, .05f, 60f);
    }
}
