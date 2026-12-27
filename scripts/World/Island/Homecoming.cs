using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Beneath;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.UI;
using static Godot.Mathf;

namespace HeroQuest.World.Island;

/// <summary>
/// The end of the story. When the hero comes up out of the Sink for the first time after the last dungeon, a new morning
/// begins, and the eye goes once around the island: to each of the five places that wake up. Then everything is as before,
/// only quieter. It is shown once. Whoever does not want to see it presses use, jump or pause.
/// </summary>
public partial class Homecoming : Node3D
{
    public const string Seen = "homecoming";

    /// <summary>One stretch of the way: where the eye begins and ends, what it looks at, for how long, and what is said.</summary>
    private readonly record struct Shot(Vector3 From, Vector3 To, Vector3 Look, Vector3 Then, float Seconds, string Title = "", string Line = "");

    // [texts]
    private static readonly (string Title, string Line)[] Words =
    {
        ("The Bearer", "On the cliffs the grass bends, and stands up again."),
        ("The Lamplighter", "Over the sea the light goes round, and there is nobody left to watch for."),
        ("The Ferryman", "The wheel turns. The ferry goes across, and comes home by itself."),
        ("The Gardener", "In the old wood something is flowering for the first time."),
        ("The Smith", "Smoke stands over the peaks. Somebody has put on water for two."),
        ("The End", "The island is yours, for as long as you like."),
    };
    // [/texts]

    public GreatSeal Seal;
    public bool Running { get; private set; }
    /// <summary>Which stretch it is on, for the tests and for pictures.</summary>
    public int At { get; private set; } = -1;
    private Shot[] _way;
    private Camera3D _eye;
    private ColorRect _curtain;
    private Control _hud;
    private PlayerController _hero;
    private float _time, _dark, _hold, _wait;
    private bool _leaving;

    public static bool Due => BeneathTheLand.Over && !GameState.Done.Contains(Seen);

    public override void _PhysicsProcess(double delta)
    {
        if (Running || !Due) return;
        if (DungeonDirector.Hero(this) is not { } hero || hero.Hearts <= 0) return;
        // Out of the shaft, by whatever way.
        bool above = hero.GlobalPosition.Y > Seal.GlobalPosition.Y - .5f && hero.IsOnFloor() && !Seal.Moving;
        _wait = above ? _wait + (float)delta : 0f;
        if (_wait > 1.2f) Begin(hero);
    }

    private void Begin(PlayerController hero)
    {
        (Running, _hero, _time, _dark, At, _hold) = (true, hero, 0f, 0f, 0, 0f);
        GameState.Finish(Seen);
        var middle = Seal.GlobalPosition;
        var at = hero.GlobalPosition;
        Vector3 V(float x, float y, float z) => new(x, y, z);
        _way = new[]
        {
            new Shot(at + V(3.4f, 1.5f, 4.6f), at + V(9f, 17f, 15f), at + V(0, 1.2f, 0), at + V(0, 6f, 0), 9f),
            new Shot(V(398, 66, 716), V(352, 74, 690), V(262, 62, 634), V(256, 72, 626), 9f, Words[0].Title, Words[0].Line),
            new Shot(V(184, 57, 552), V(166, 65, 536), V(80, 52, 474), V(78, 58, 474), 9f, Words[1].Title, Words[1].Line),
            new Shot(V(770, 40, 652), V(792, 33, 636), V(868, 9, 594), V(872, 9, 590), 9f, Words[2].Title, Words[2].Line),
            new Shot(V(944, 58, 330), V(952, 52, 314), V(988, 40, 256), V(988, 47, 254), 9f, Words[3].Title, Words[3].Line),
            new Shot(V(538, 46, 352), V(545, 66, 322), V(546, 104, 190), V(556, 126, 176), 9f, Words[4].Title, Words[4].Line),
            new Shot(middle + V(-66, 168, 150), middle + V(48, 188, 146), middle + V(0, 46, 0), middle + V(0, 60, -24), 13.5f),
            new Shot(at + V(7f, 9f, 12f), at + V(2.2f, 2.1f, 3.8f), at + V(0, 1.4f, 0), at + V(0, 1.45f, 0), 9f, Words[5].Title, Words[5].Line),
        };
        hero.ProcessMode = ProcessModeEnum.Disabled;
        _hud = GetTree().CurrentScene?.GetNodeOrNull<Control>("UI/Hud");
        if (_hud != null) _hud.Visible = false;
        Menus(false);
        AddChild(_eye = new Camera3D { TopLevel = true, Fov = 52f, Near = .1f, Far = 2400f, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off });
        var layer = new CanvasLayer { Layer = 1 };
        AddChild(layer);
        layer.AddChild(_curtain = new ColorRect { Color = new Color(.02f, .03f, .06f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore });
        _curtain.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        // A new morning.
        DayNight.Of(this)?.SkipTo(6.1f, 7f);
        Music.Sting("homeward");
        Look(0f);
        _eye.MakeCurrent();
    }

    /// <summary>Nobody opens a menu that cannot be seen. The key for the pause ends the flight instead.</summary>
    private void Menus(bool on)
    {
        foreach (string name in new[] { "PauseMenu", "Satchel", "TravelBook" }) _hud?.GetNodeOrNull(name)?.SetProcessInput(on);
    }

    private void Look(float t)
    {
        var shot = _way[At];
        float k = Clamp(t / shot.Seconds, 0f, 1f);
        k = Lerp(k, k * k * (3f - 2f * k), .6f);
        _eye.GlobalPosition = shot.From.Lerp(shot.To, k);
        _eye.LookAt(shot.Look.Lerp(shot.Then, k), Vector3.Up);
    }

    public override void _Process(double delta)
    {
        if (!Running) return;
        float dt = (float)delta;
        _time += dt;
        bool enough = _hold > 1.5f && (Input.IsActionPressed(GameInput.Use) || Input.IsActionPressed(GameInput.Jump) || Input.IsActionPressed(GameInput.Pause));
        _hold += dt;
        if (enough && !_leaving) (_leaving, _hold) = (true, 9f);
        var shot = _way[At];
        // Between two places it goes dark for a moment.
        bool ends = _leaving || At < _way.Length - 1 && _time > shot.Seconds - .55f;
        _dark = MoveToward(_dark, ends ? 1f : 0f, dt * (ends ? 1.9f : 1.3f));
        _curtain.Color = _curtain.Color with { A = _dark };
        if (_leaving && _dark >= 1f) { Finish(); return; }
        if (_time >= shot.Seconds)
        {
            if (At == _way.Length - 1) { Finish(); return; }
            (At, _time) = (At + 1, 0f);
            if (_way[At].Title != "") DungeonDirector.Hud(this)?.Announce(_way[At].Title, _way[At].Line);
            // The morning goes on while the eye travels.
            if (At == 1) DayNight.Of(this)?.SkipTo(8.6f, 62f);
        }
        Look(_time);
    }

    private void Finish()
    {
        (Running, _leaving, At) = (false, false, -1);
        _hero.ProcessMode = ProcessModeEnum.Inherit;
        if (_hud != null) _hud.Visible = true;
        Menus(true);
        _hero.GetNode<CameraRig>("CameraRig").Camera.MakeCurrent();
        _eye.QueueFree();
        var lift = _curtain.CreateTween();
        lift.TweenProperty(_curtain, "color:a", 0f, .6f);
        lift.TweenCallback(Callable.From(_curtain.GetParent().QueueFree));
        _hero.Heal(20);
    }
}
