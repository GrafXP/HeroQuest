using Godot;
using HeroQuest.Core;

namespace HeroQuest.World;

/// <summary>
/// The clock of a scene under the open sky. A day lasts 24 minutes, one for every hour. The sun rises at 5 and
/// sets at 21; between them the moon crosses the sky. This node moves the light, colours the sky, the haze and
/// the shade, and tells everyone else what time it is.
/// </summary>
public partial class DayNight : Node3D
{
    public static readonly StringName Group = "clock";
    public const float Sunrise = 5f, Sunset = 21f;
    /// <summary>The hour at which the scenes were painted: with it the light is exactly the one in the scene file.</summary>
    public const float Painted = 15.76f;

    /// <summary>Real minutes for a whole day.</summary>
    [Export] public float Minutes = 24f;
    [Export] public bool Running = true;
    /// <summary>The hour at which this scene begins, or -1 to go on with the hour of the last one.</summary>
    [Export] public float StartHour = -1f;
    /// <summary>Whether the ground opens after dusk.</summary>
    [Export] public bool Monsters = true;

    /// <summary>0 to 24.</summary>
    public float Hour
    {
        get => GameState.Hour;
        set => GameState.Hour = Mathf.PosMod(value, 24f);
    }

    /// <summary>The dark hours. Monsters come out of the ground.</summary>
    public bool Night => Hour is >= Sunset or < Sunrise;
    /// <summary>0 in the dark, 1 by day, soft at dusk and dawn.</summary>
    public float Daylight { get; private set; } = 1f;
    /// <summary>1 while the sun is at the horizon.</summary>
    public float Glow { get; private set; }
    /// <summary>Time is running fast towards an hour somebody has chosen.</summary>
    public bool Skipping => _skip > 0f;

    [Signal] public delegate void TurnedEventHandler(bool night);

    private DirectionalLight3D _light;
    private Environment _air;
    private (Color Sun, float Power, Color Ambient, float Shade, Color Fog, float Density, float Aerial, float Scatter) _day;
    /// <summary>Mist and spray: they are painted in the colours of the day and thin out in the dark.</summary>
    public const string Pale = "pale";
    private float _tick;
    private float _skip, _skipTotal, _skipSpan, _skipFrom, _drift;
    private bool _wasNight;
    private float _before;

    public static DayNight Of(Node node) => node.IsInsideTree() ? node.GetTree().GetFirstNodeInGroup(Group) as DayNight : null;
    /// <summary>0 where it is dark outside, 1 by day and in every scene without a sky.</summary>
    public static float LightAt(Node node) => Of(node)?.Daylight ?? 1f;

    public override void _EnterTree()
    {
        AddToGroup(Group);
        // Others change the light after this one: the gloom of the Sink, for example.
        ProcessPriority = -10;
    }

    public override void _Ready()
    {
        _light = GetNode<DirectionalLight3D>("../Sun");
        var sky = GetNode<WorldEnvironment>("../WorldEnvironment");
        // The scene file shares its environment with every later copy of the scene.
        _air = sky.Environment = (Environment)sky.Environment.Duplicate();
        _day = (_light.LightColor, _light.LightEnergy, _air.AmbientLightColor, _air.AmbientLightEnergy, _air.FogLightColor, _air.FogDensity, _air.FogAerialPerspective, _air.FogSunScatter);
        if (StartHour >= 0f) Hour = StartHour;
        foreach (string arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--hour=")) Hour = float.Parse(arg[7..], System.Globalization.CultureInfo.InvariantCulture);
        _wasNight = Night;
        _before = Hour;
        Paint();
        AddChild(new Night.NightWatch { Name = "NightWatch", Active = Monsters });
    }

    public override void _ExitTree()
    {
        // Dungeons have their own light.
        Tell(Vector3.Zero, Vector3.Zero, Vector4.Zero, Colors.White);
    }

    /// <summary>Let the hours fly until the given one, within so many seconds.</summary>
    public void SkipTo(float hour, float seconds)
    {
        (_skipFrom, _skipSpan, _skip, _skipTotal) = (Hour, Mathf.PosMod(hour - Hour, 24f), seconds, seconds);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        if (_skip > 0f)
        {
            _skip = Mathf.Max(0f, _skip - dt);
            float t = 1f - _skip / _skipTotal;
            Hour = _skipFrom + _skipSpan * (t * t * (3f - 2f * t));
            _drift += dt * .02f;
        }
        else if (Running) Hour += dt * 24f / (Minutes * 60f);
        _drift += dt * .0011f;
        // A new day begins at midnight, also while the hours fly.
        if (Hour < _before - 12f) GameState.Day++;
        _before = Hour;
        if ((_tick -= dt) <= 0f)
        {
            _tick = .4f;
            foreach (var node in GetTree().GetNodesInGroup(Pale))
                if (node is GeometryInstance3D haze) haze.Transparency = .8f * (1f - Daylight);
        }
        if (Night != _wasNight)
        {
            _wasNight = Night;
            EmitSignal(SignalName.Turned, Night);
        }
        Paint();
    }

    /// <summary>Degrees above the horizon and degrees from south towards west.</summary>
    private static (float High, float Around) Sun(float hour)
    {
        float t = (hour - Sunrise) / (Sunset - Sunrise);
        if (t is >= 0f and <= 1f) return (46.7f * Mathf.Sin(t * Mathf.Pi), Mathf.Lerp(-110f, 110f, t));
        float dark = Mathf.PosMod(hour - Sunset, 24f) / (24f - Sunset + Sunrise);
        return (-24f * Mathf.Sin(dark * Mathf.Pi), Mathf.Lerp(110f, 250f, dark));
    }

    private static (float High, float Around) Moon(float hour)
    {
        float t = (Mathf.PosMod(hour - 19.5f, 24f)) / 10.5f;
        return t <= 1f ? (52f * Mathf.Sin(t * Mathf.Pi), Mathf.Lerp(-95f, 95f, t)) : (-20f, 180f);
    }

    private static Basis Aim((float High, float Around) at) => Basis.FromEuler(new Vector3(-Mathf.DegToRad(at.High), -Mathf.DegToRad(at.Around), 0));

    private void Paint()
    {
        var sun = Sun(Hour);
        var moon = Moon(Hour);
        float e = sun.High;
        float day = Mathf.SmoothStep(-5f, 11f, e), night = 1f - Mathf.SmoothStep(-13f, 1f, e);
        float warm = Mathf.SmoothStep(-9f, .5f, e) * (1f - Mathf.SmoothStep(5f, 25f, e));
        (Daylight, Glow) = (day, warm);

        bool bySun = e > -1.5f;
        _light.Basis = Aim(bySun ? sun : moon);
        _light.LightColor = bySun ? _day.Sun.Lerp(new Color(1f, .55f, .27f), warm * .85f) : new Color(.56f, .70f, 1f);
        _light.LightEnergy = bySun ? _day.Power * Mathf.SmoothStep(-1.5f, 13f, e) : .62f * night * Mathf.SmoothStep(4f, 20f, moon.High);
        _light.Visible = _light.LightEnergy > .004f;

        _air.AmbientLightColor = new Color(.33f, .43f, .84f).Lerp(_day.Ambient, day).Lerp(new Color(.52f, .55f, .85f), warm * .6f);
        _air.AmbientLightEnergy = Mathf.Lerp(.40f, _day.Shade, day);
        _air.FogLightColor = new Color(.145f, .225f, .37f).Lerp(_day.Fog, day).Lerp(new Color(.46f, .47f, .73f), warm * .72f);
        // Leave the shadow side cool. Only the low sun catches the mist in front of it.
        _air.FogSunScatter = _day.Scatter + (bySun ? .75f * warm * (1f - day * .6f) : 0f);
        _air.FogDensity = _day.Density * Mathf.Lerp(1.5f, 1f, day);
        // The haze takes a part of its colour from a picture of the sky that is only taken once, by day.
        _air.FogAerialPerspective = _day.Aerial * day * (1f - warm);
        var fill = new Color(.17f, .225f, .42f).Lerp(Colors.White, day).Lerp(new Color(.70f, .63f, .83f), warm * .42f);
        Tell(Aim(sun).Z, Aim(moon).Z, new Vector4(night, warm, _drift, day), fill);
    }

    /// <summary>The sky and the paints that carry some light of their own read these. Global values leave the sky's stored picture alone.</summary>
    private static void Tell(Vector3 sun, Vector3 moon, Vector4 sky, Color fill)
    {
        RenderingServer.GlobalShaderParameterSet("day_sun", sun);
        RenderingServer.GlobalShaderParameterSet("day_moon", moon);
        RenderingServer.GlobalShaderParameterSet("day_sky", sky);
        RenderingServer.GlobalShaderParameterSet("day_fill", new Vector3(fill.R, fill.G, fill.B));
    }
}
