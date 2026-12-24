using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;

namespace HeroQuest.World.Island;

/// <summary>
/// The breath of the sea. Since somebody has walled up the gate of the lagoon, it stands still. Once the wall is broken
/// the sea goes out twice a day, all around the island: it is low when the sun stands low, in the morning and in the
/// evening, and high at noon and at midnight. When it is out, the lagoon lies dry.
/// </summary>
public partial class Tide : Node3D
{
    public const string Id = "sea_wall";
    /// <summary>The hours at which it is highest, and how long the first ebb lasts at least, in seconds.</summary>
    public const float High = 12.75f, First = 150f;
    public Island Island;
    /// <summary>Hangs beside the lagoon and rings whenever the water turns.</summary>
    public Node3D Bell;

    private Land Land => Island.Land;
    public bool Breathes { get; private set; }
    /// <summary>The bottom of the lagoon can be walked on.</summary>
    public bool Out => Land.Lagoon < Land.Salt.Ebb + .35f;
    public float Level => Land.Sea;
    private float _hold, _hour = -1f, _swing;
    private int _way;
    private SoundLoop _run;

    /// <summary>1 when the sea is in, 0 when it is out. It lingers at both ends.</summary>
    public static float At(float hour) => SmoothStep(.12f, .88f, .5f + .5f * Cos((hour - High) / 12f * Tau));

    public override void _Ready()
    {
        Breathes = GameState.Done.Contains(Id);
        var gate = Land.Salt.Gate;
        _run = SoundLoop.On(this, "tide_run", 0f, new Vector3(gate.X, 0, gate.Y), 1.5f);
        if (!Breathes) return;
        Follow(DayNight.Of(this)?.Hour ?? 12f, 99f);
        Callable.From(() => Island.Wildlife?.Tide()).CallDeferred();
    }

    /// <summary>The wall is broken: whatever the hour, the sea first goes out.</summary>
    public void Release()
    {
        if (Breathes) return;
        (Breathes, _hold) = (true, First);
        Sfx.Play("tide_out", new Vector3(Land.Salt.Gate.X, 1f, Land.Salt.Gate.Y), 4f);
        Island.Wildlife?.Tide();
        var word = CreateTween();
        word.TweenInterval(3.2f);
        word.TweenCallback(Callable.From(() => DungeonDirector.Hud(this)?.Whisper("The sea lets go of a long breath, and goes out.")));
        word.TweenInterval(12f);
        word.TweenCallback(Callable.From(() => Music.Sting("solved")));
    }

    private void Follow(float hour, float most)
    {
        float want = _hold > 0f ? Land.Salt.Ebb : Lerp(Land.Salt.Ebb, 0f, At(hour));
        float before = Land.Sea;
        Land.Sea = MoveToward(Land.Sea, want, most);
        Land.Lagoon = MoveToward(Land.Lagoon, Land.Sea, most * 1.6f);
        Island.Waters.Swell();
        int way = Abs(Land.Sea - before) < 1e-6f ? 0 : Sign(Land.Sea - before);
        if (way != 0 && _way != 0 && way != _way) Turn();
        if (way != 0) _way = way;
        _run.Level = _hold > 0f && Land.Lagoon > Land.Salt.Ebb + .05f ? 1f : 0f;
    }

    private void Turn()
    {
        _swing = 1f;
        if (Bell != null) Sfx.Play("tide_bell", Bell.GlobalPosition, 2f);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Breathes) return;
        float dt = (float)delta, hour = DayNight.Of(this)?.Hour ?? 12f;
        // While the hero rests the hours fly, and the sea with them.
        bool flies = _hour >= 0f && Abs(hour - _hour) > .01f;
        _hour = hour;
        _hold -= dt;
        Follow(hour, flies ? 99f : dt * (_hold > 0f ? .21f : .07f));
    }

    public override void _Process(double delta)
    {
        if (Bell == null || _swing <= 0f) return;
        _swing = MoveToward(_swing, 0f, (float)delta * .22f);
        Bell.Rotation = new Vector3(.5f * _swing * Sin(_swing * 40f), Bell.Rotation.Y, 0);
    }
}

/// <summary>Something that lies on the ground of the sea. It only shows itself while no water stands over it.</summary>
public partial class Drowned : Node3D
{
    public System.Func<Node3D> Make;
    private Node3D _what;
    private float _look;

    public override void _PhysicsProcess(double delta)
    {
        if ((_look -= (float)delta) > 0f) return;
        _look = .5f;
        bool dry = Water.LevelAt(GlobalPosition) < GlobalPosition.Y + .3f;
        if (_what != null && !IsInstanceValid(_what)) _what = null;
        if (dry && _what == null) AddChild(_what = Make());
        else if (!dry && _what != null) { _what.QueueFree(); _what = null; }
    }
}
