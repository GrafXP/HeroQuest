using Godot;

namespace HeroQuest.World.Island;

/// <summary>
/// The light of the Sink. Over the dead ground the colours pale a little, and further down in the hole it grows
/// darker, colder and hazy. It follows the camera and leaves the rest of the island as it is.
/// </summary>
public partial class Gloom : Node3D
{
    public Land Land;
    private Environment _air;
    private float _energy, _fog, _pale, _deep;
    private Color _ambient, _haze;
    private bool _touched;

    public override void _Ready()
    {
        if (GetTree().CurrentScene?.GetNodeOrNull<WorldEnvironment>("WorldEnvironment") is { } sky) Take(sky);
    }

    private void Take(WorldEnvironment sky)
    {
        // The scene file shares its environment with every later copy of the scene.
        _air = sky.Environment = (Environment)sky.Environment.Duplicate();
        (_energy, _fog, _ambient, _haze) = (_air.AmbientLightEnergy, _air.FogDensity, _air.AmbientLightColor, _air.FogLightColor);
    }

    public override void _Process(double delta)
    {
        if (_air == null)
        {
            if (GetParent()?.GetParent()?.GetNodeOrNull<WorldEnvironment>("WorldEnvironment") is not { } sky) return;
            Take(sky);
        }
        if (GetViewport().GetCamera3D() is not { } eye) return;
        var at = eye.GlobalPosition;
        float off = new Vector2(at.X - Land.SinkCenter.X, at.Z - Land.SinkCenter.Y).Length();
        float pale = 1f - Mathf.SmoothStep(Land.SinkRadius + 12f, Land.SinkRadius + 75f, off);
        float deep = (1f - Mathf.SmoothStep(Land.SinkRadius - 8f, Land.SinkRadius + 4f, off)) * Mathf.SmoothStep(4f, 62f, 32f - at.Y);
        float dt = Mathf.Min(1f, (float)delta * 2.5f);
        (_pale, _deep) = (Mathf.Lerp(_pale, pale, dt), Mathf.Lerp(_deep, deep, dt));
        if (_pale < .002f && _deep < .002f)
        {
            if (!_touched) return;
            _touched = false;
            (_pale, _deep) = (0f, 0f);
        }
        else _touched = true;
        _air.AdjustmentEnabled = _touched;
        _air.AdjustmentSaturation = 1f - .2f * _pale;
        _air.AmbientLightEnergy = _energy * (1f - .42f * _deep);
        _air.AmbientLightColor = _ambient.Lerp(new Color(.62f, .58f, .95f), .7f * _deep);
        _air.FogDensity = Mathf.Lerp(_fog, .0058f, _deep);
        _air.FogLightColor = _haze.Lerp(new Color(.30f, .28f, .47f), _deep);
    }
}
