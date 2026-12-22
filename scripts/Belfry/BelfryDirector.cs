using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>
/// Root of the Hourless Belfry. The whole tower stands at one hour, and every hour bell can turn
/// it: stones rise, winds change and grilles sink all over the building. The tower starts with one
/// hour; each keeper guards the tongue of another bell. With all four, the bells rung in the right
/// order in the shaft (the long peal) open the way to the roof.
/// </summary>
public partial class BelfryDirector : DungeonDirector
{
    /// <summary>The order that the three shrines tell.</summary>
    public static readonly Hour[] LongPeal = { Hour.Noon, Hour.Dawn, Hour.Dusk, Hour.Midnight };

    /// <summary>The door that takes the two sun seals.</summary>
    [Export] public NodePath SealGate;
    /// <summary>Bells count for the long peal while the hero is this close to the tower's axis.</summary>
    [Export] public float ShaftRadius = 17f;
    [Export] public float RoofHeight = 31f;

    public Hour Now { get; private set; } = Hour.Dusk;
    public int Seals => (GameState.Done.Contains("belfry_seal_west") ? 1 : 0) + (GameState.Done.Contains("belfry_seal_east") ? 1 : 0);
    /// <summary>Bells of the long peal rung in the right order so far.</summary>
    public int Rung { get; private set; }
    public bool PealDone { get; private set; }

    private Environment _air;
    private Color _tint = Hour.Dusk.Tint();
    private float _pulse;
    private DirectionalLight3D _moon;
    /// <summary>The last bell has fallen and the sun is up.</summary>
    public bool Ended { get; private set; }

    public BelfryDirector() => (Title, Subtitle) = ("The Hourless Belfry", "The bells fell silent at dusk, and dusk has not ended since.");

    protected override VaultHud MakeHud() => new BelfryHud { Tower = this };
    protected override string EntrySting => "belfry_entered";
    public static BelfryDirector Of(Node node) => Any(node) as BelfryDirector;

    /// <summary>Tongues brought back from the keepers, 0..3.</summary>
    public int Tongues => LongPeal.Count(Knows) - 1;
    public bool Knows(Hour hour) => hour == Hour.Dusk || GameState.Done.Contains(Key(hour));
    private static string Key(Hour hour) => "belfry_" + hour.ToString().ToLowerInvariant();

    /// <summary>Forget everything done in the tower. For the tests.</summary>
    public void Forget() => GameState.Done.RemoveWhere(k => k.StartsWith("belfry"));

    public override void _Ready()
    {
        base._Ready();
        _air = GetNodeOrNull<WorldEnvironment>("WorldEnvironment")?.Environment;
        _moon = GetNodeOrNull<DirectionalLight3D>("Moon");
        WakeTarget = .35f;
        Shade(1f);
        if (GameState.Done.Contains("belfry_curfew")) Daybreak(.01f);
        if (GameState.Done.Contains("belfry_peal")) Callable.From(OpenRoof).CallDeferred();
    }

    /// <summary>A bell was struck. Returns false when it has no tongue yet.</summary>
    public bool Ring(Hour hour)
    {
        if (!Knows(hour)) return false;
        Count(hour);
        _pulse = 1f;
        if (hour == Now || hour == Hour.Midnight) return true;
        Now = hour;
        Sfx.Ui("hour_turn");
        Hero(this)?.Rumble(.09f);
        (Overlay as BelfryHud)?.Turn(hour);
        return true;
    }

    /// <summary>Explain a bell that stays silent, once in a while.</summary>
    public void Say(HourBell bell) => Overlay.Whisper($"The bell of {bell.Hour.ToString().ToLowerInvariant()} has lost its tongue. Whoever keeps this tower must have torn it out.");

    private void Count(Hour hour)
    {
        if (PealDone || !Knows(Hour.Midnight) || Hero(this) is not { } hero) return;
        var at = ToLocal(hero.GlobalPosition);
        if (Mathf.Max(Mathf.Abs(at.X), Mathf.Abs(at.Z)) > ShaftRadius || at.Y < -2f) return;
        Rung = LongPeal[Rung] == hour ? Rung + 1 : LongPeal[0] == hour ? 1 : 0;
        if (Rung < LongPeal.Length) return;
        GameState.Done.Add("belfry_peal");
        Music.Sting("breath_taken");
        Overlay.Announce("The Long Peal", "The tower draws breath. Something on the roof has heard it.");
        Rumble(this, .3f, 80f);
        OpenRoof();
    }

    private void OpenRoof()
    {
        PealDone = true;
        Rung = LongPeal.Length;
        WakeTarget = 1f;
        Start("peal");
    }

    /// <summary>The evening is over: a real dawn rises over the roof.</summary>
    public void Daybreak(float seconds = 7f)
    {
        Ended = true;
        Now = Hour.Dawn;
        var tween = CreateTween().SetParallel();
        tween.SetTrans(Tween.TransitionType.Sine);
        if (_air?.Sky?.SkyMaterial is ProceduralSkyMaterial sky)
            foreach (var (property, color) in new[] { ("sky_top_color", "4d86c4"), ("sky_horizon_color", "ffc58a"), ("ground_horizon_color", "e0a279"), ("ground_bottom_color", "58607a") })
                tween.TweenProperty(sky, property, new Color(color), seconds);
        if (_moon == null) return;
        tween.TweenProperty(_moon, "light_color", new Color("ffd9a0"), seconds);
        tween.TweenProperty(_moon, "light_energy", 1.7f, seconds);
        tween.TweenProperty(_moon, "rotation_degrees", new Vector3(-24f, 118f, 0f), seconds);
    }

    /// <summary>Set every machine of a group going.</summary>
    public void Start(string group)
    {
        foreach (var machine in GetTree().GetNodesInGroup(group).OfType<IMechanism>()) machine.Set(true);
    }

    public void TongueTaken(Hour hour)
    {
        GameState.Done.Add(Key(hour));
        Music.Sting("breath_taken");
        int more = LongPeal.Count(h => !Knows(h));
        WakeTarget = .35f + .15f * (3 - more);
        Overlay.Announce($"The Tongue of {hour}", hour == Hour.Midnight ? "All four bells can speak. The shaft waits for the long peal."
            : $"Every bell of {hour.ToString().ToLowerInvariant()} can speak again.");
    }

    public void SealTaken(string id)
    {
        GameState.Done.Add(id);
        Music.Sting("treasure");
        Overlay.Announce("A Sun Seal", Seals < 2 ? "Half a sun. The door in the north of the shaft has room for two halves." : "Both halves of the sun. The northern door will know them.");
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        Shade((float)delta * 1.6f);
        if (Hero(this) is not { } hero) return;
        if (_moon != null) _moon.Visible = hero.GlobalPosition.Y > RoofHeight - 3f;
        if (Seals == 2 && GetNodeOrNull<Gate>(SealGate) is { IsOpen: false } door && hero.GlobalPosition.DistanceTo(door.GlobalPosition) < 8f)
        {
            Music.Sting("solved");
            door.Open();
        }
    }

    /// <summary>Let light, haze and carvings follow the hour.</summary>
    private void Shade(float step)
    {
        _pulse = Mathf.MoveToward(_pulse, 0f, step * .6f);
        _tint = _tint.Lerp(Now.Tint(), Mathf.Min(1f, step));
        RenderingServer.GlobalShaderParameterSet("hour_tint", _tint * (1f + 1.5f * _pulse));
        if (_air == null) return;
        _air.AmbientLightColor = new Color(.62f, .62f, .68f).Lerp(_tint, .3f);
        _air.FogLightColor = _tint * .2f;
        _air.VolumetricFogAlbedo = Colors.White.Lerp(_tint, .45f);
        foreach (var node in GetTree().GetNodesInGroup("hour_lights"))
            if (node is Light3D light) light.LightColor = Colors.White.Lerp(_tint, .4f);
    }
}
