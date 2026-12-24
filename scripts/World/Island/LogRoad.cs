using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using static Godot.Mathf;

namespace HeroQuest.World.Island;

/// <summary>
/// One stretch of the old road of logs. Whoever used it last has let it down into the bog behind them. The windlass at
/// its far end brings it up again, for good, and the lamp beside it burns from then on.
/// </summary>
public partial class LogRoad : Node3D
{
    private const float Under = 1.75f, RiseTime = 3.6f;
    /// <summary>What is finished when it lies there again.</summary>
    public string Id = "";
    /// <summary>The logs, painted around the middle of the stretch. They are moved up and down.</summary>
    public AnimatableBody3D Logs;
    /// <summary>In world space: the windlass, and the hook of the lamp.</summary>
    public Vector3 Winch, Lamp;
    public float WinchYaw;
    public System.Action Raised;

    public bool Up { get; private set; }
    public Handle Handle { get; private set; }
    private Vector3 _lies;
    private Node3D _light;

    public override void _Ready()
    {
        _lies = Logs.Position;
        Up = GameState.Done.Contains(Id);
        AddChild(Handle = new Handle { Name = "Windlass", Does = Lang.Key("Raise the road"), When = () => !Up, Position = Winch, Rotation = new Vector3(0, WinchYaw, 0) });
        Handle.Turned += Raise;
        AddChild(_light = new Node3D { Position = Lamp, Visible = Up });
        VaultKit.Make("Lantern", _light).Scale = Vector3.One * .72f;
        VaultKit.Light(_light, Vector3.Down * .45f, VaultKit.Flame, 8f, 1.7f);
        if (!Up) Logs.Position = _lies + Vector3.Down * Under;
    }

    private void Raise()
    {
        if (Up) return;
        Up = true;
        GameState.Finish(Id);
        Sfx.Play("chain_run", Winch + Vector3.Up, 0f, .8f);
        Sfx.Play("road_rise", Logs.GlobalPosition, 2f);
        DungeonDirector.Rumble(this, .1f, 26f);
        var rise = CreateTween();
        rise.SetProcessMode(Tween.TweenProcessMode.Physics);
        rise.TweenInterval(.4f);
        rise.TweenProperty(Logs, "position:y", _lies.Y + .07f, RiseTime).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        rise.TweenProperty(Logs, "position:y", _lies.Y, .5f).SetTrans(Tween.TransitionType.Sine);
        rise.TweenCallback(Callable.From(() =>
        {
            _light.Visible = true;
            Sfx.Play("item_take", _light.GlobalPosition, -4f, .8f);
            Raised?.Invoke();
        }));
        // Moss and water run off it on the way up.
        for (int i = 0; i < 7; i++)
        {
            float along = (i / 6f - .5f) * .9f;
            var drop = CreateTween();
            drop.TweenInterval(1.5f + .28f * i);
            drop.TweenCallback(Callable.From(() =>
            {
                var at = Logs.ToGlobal(new Vector3(0, .3f, along * Length));
                VaultKit.Shatter(this, at, new Color(i % 2 == 0 ? "5d6b2c" : "2c261f"), 14, 2.6f);
                Sfx.Play("bog_bubble", at, -2f, .8f);
            }));
        }
    }

    public float Length = 12f;
}
