using Godot;

namespace HeroQuest.World.Island;

/// <summary>
/// The light of the Sink. Over the dead ground the colours pale a little, and further down in the hole it grows
/// darker, colder and hazy. It follows the camera and leaves the rest of the island as it is.
/// </summary>
public partial class Gloom : Node3D
{
    public Land Land;
    private WorldEnvironment _sky;
    private float _pale, _deep;

    public override void _Process(double delta)
    {
        // The clock has painted this frame's light before. What happens here only dims it.
        _sky ??= GetNode<WorldEnvironment>("../../WorldEnvironment");
        if (GetViewport().GetCamera3D() is not { } eye) return;
        var at = eye.GlobalPosition;
        float off = new Vector2(at.X - Land.SinkCenter.X, at.Z - Land.SinkCenter.Y).Length();
        float pale = 1f - Mathf.SmoothStep(Land.SinkRadius + 12f, Land.SinkRadius + 75f, off);
        float deep = (1f - Mathf.SmoothStep(Land.SinkRadius - 8f, Land.SinkRadius + 4f, off)) * Mathf.SmoothStep(4f, 62f, 32f - at.Y);
        float dt = Mathf.Min(1f, (float)delta * 2.5f);
        (_pale, _deep) = (Mathf.Lerp(_pale, pale, dt), Mathf.Lerp(_deep, deep, dt));
        var air = _sky.Environment;
        bool here = _pale > .002f || _deep > .002f;
        air.AdjustmentEnabled = here;
        if (!here) return;
        float day = DayNight.LightAt(this);
        air.AdjustmentSaturation = 1f - .2f * _pale;
        air.AmbientLightEnergy *= 1f - .42f * _deep;
        air.AmbientLightColor = air.AmbientLightColor.Lerp(new Color(.62f, .58f, .95f) * Mathf.Lerp(.55f, 1f, day), .7f * _deep);
        air.FogDensity = Mathf.Lerp(air.FogDensity, .0058f, _deep);
        air.FogLightColor = air.FogLightColor.Lerp(new Color(.30f, .28f, .47f) * Mathf.Lerp(.37f, 1f, day), _deep);
    }
}
