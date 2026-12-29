using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Player;
using HeroQuest.World;
using static Godot.Mathf;

namespace HeroQuest.Dungeon;

/// <summary>
/// A question mark in a dungeon, where the hero can ask what a puzzle is about. The key opens a note that says what has to
/// be done and what is still missing, once more gives a hint, and once more puts the note away, as at the puzzles on the
/// island. It never opens by itself, and closes when the hero steps aside. Afterwards it is in the log.
/// </summary>
public partial class Notice : Node3D, IUsable
{
    /// <summary>In English, from a table of texts.</summary>
    public string Head = "", Mood = "", Task = "", Hint = "";
    /// <summary>What still has to be done before it can work, in English as well.</summary>
    public Func<string[]> Needs;
    /// <summary>As long as there is something to ask.</summary>
    public Func<bool> When;
    public float High = 1.75f;
    /// <summary>0: put away. 1: the task. 2: the hint.</summary>
    public int Stage { get; private set; }
    private const float Reach = 2.6f, Far = 24f;
    private Label3D _sign;
    private Card _card;
    private float _time, _wait;

    /// <summary>The note itself, on the left of the picture.</summary>
    private sealed partial class Card : Control
    {
        public Notice Of;
        private float _shown;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            SetAnchorsPreset(LayoutPreset.FullRect);
        }

        public override void _Process(double delta)
        {
            float before = _shown;
            _shown = MoveToward(_shown, Of.Stage > 0 && !UI.Hud.Helping ? 1f : 0f, (float)(delta / Max(Engine.TimeScale, .01)) * 5f);
            if (_shown > 0f || before > 0f) QueueRedraw();
        }

        public override void _Draw()
        {
            if (_shown > .01f) UI.GuideCard.Sheet(this, Of.Head, Of.Mood, Of.Task, Of.Missing, Of.Stage == 2 ? Of.Hint : null, _shown);
        }
    }

    public string Prompt => Stage switch { 1 => Lang.Key("Get a hint"), 2 => Lang.Key("Put the note away"), _ => Lang.Key("Look at it") };
    public Vector3 Spot => GlobalPosition;
    public float Range => 1.7f;
    public bool Minor => true;
    public bool Last => true;
    public bool NeedsHands => false;
    private bool Live => When?.Invoke() != false;
    /// <summary>In the language of the player.</summary>
    public string[] Missing => (Needs?.Invoke() ?? Array.Empty<string>()).Select(need => Lang.T(need)).ToArray();
    public bool CanUse(PlayerController hero) => Live && Abs(hero.GlobalPosition.Y - GlobalPosition.Y) < 2.2f;

    public override void _Ready()
    {
        AddToGroup(IUsable.Group);
        AddChild(_sign = new Label3D
        {
            Text = "?", FontSize = 128, PixelSize = .0045f, OutlineSize = 30, Modulate = new Color("bfe4ff"), OutlineModulate = new Color("172435"),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    public void Use(PlayerController hero)
    {
        // Offered all the same, or a quick second press would work the thing next to it.
        if (_wait > 0f || DungeonDirector.Hud(this) is not { } hud) return;
        _wait = .3f;
        Stage = (Stage + 1) % 3;
        Sfx.Ui(Stage switch { 1 => "tablet", 2 => "page_turn", _ => "satchel_put" });
        if (_card == null) hud.GetParent().AddChild(_card = new Card { Name = Name + "Card", Of = this });
        if (Stage > 0) World.Island.Atlas.Note(this, Stage == 1 ? Task : Hint, Head);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        if (_wait > 0f) _wait -= (float)delta;
        float far = DungeonDirector.Hero(this) is { } hero ? hero.GlobalPosition.DistanceTo(GlobalPosition) : 999f;
        if (far > Reach || !Live) Stage = 0;
        // Not while the note is open, and never right in front of the eye.
        _sign.Visible = Live && Stage == 0 && far < Far;
        _sign.Position = Vector3.Up * (High + .05f * Sin(_time * 2.6f));
        float eye = GetViewport().GetCamera3D() is { } camera ? camera.GlobalPosition.DistanceTo(_sign.GlobalPosition) : 9f;
        _sign.Scale = Vector3.One * Clamp(eye / 4.5f, .2f, 1f) * (far < Range ? 1.15f : 1f);
    }
}
