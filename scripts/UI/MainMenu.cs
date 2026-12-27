using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.World;
using static HeroQuest.World.Painter;

namespace HeroQuest.UI;

/// <summary>
/// The first screen: choose between the island, the test area and the arena. Arguments after "--" skip it:
/// --world or --at=x,z open the island, --test and --demo the test area, --arena the arena.
/// </summary>
public partial class MainMenu : Node3D
{
    public const string Scene = "res://scenes/MainMenu.tscn", WorldScene = "res://scenes/World.tscn", TestScene = "res://scenes/TestRoom.tscn", ArenaScene = "res://scenes/Arena.tscn";

    private Control _screen;
    private ColorRect _curtain;
    private Label _wait;
    private Camera3D _camera;
    private Vector3 _view;
    private string _next;
    private float _fade = 1f, _time;
    private int _black;
    private MenuCard _goOn, _anew;
    private readonly System.Collections.Generic.List<Journal.Page> _saved = new();

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        if (args.Any(a => a.StartsWith("--demo") || a == "--test")) { Skip(TestScene); return; }
        if (args.Any(a => a.StartsWith("--at=") || a == "--world")) { Skip(WorldScene); return; }
        if (args.Contains("--arena")) { Skip(ArenaScene); return; }

        // Wind, but no birds and no music: those wait for a hero.
        AddToGroup("highland");
        Sfx.Wake(GetTree());
        Input.MouseMode = Input.MouseModeEnum.Visible;
        Backdrop();
        Choices();
    }

    public override void _Notification(int what)
    {
        // These lines are put together from parts, so the cards cannot translate them.
        if (what == NotificationTranslationChanged) Count();
    }

    private void Skip(string scene) => GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, scene);

    // ---- screen ---------------------------------------------------------------------------------
    private void Choices()
    {
        var layer = new CanvasLayer();
        AddChild(layer);
        layer.AddChild(_screen = new Control());
        _screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var shade = new TextureRect
        {
            Texture = new GradientTexture2D { Gradient = new Gradient { Colors = new[] { new Color("172435", .82f), new Color("172435", 0f) }, Offsets = new[] { 0f, 1f } }, Width = 512, Height = 4 },
            StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = Control.MouseFilterEnum.Ignore, AnchorRight = .58f, AnchorBottom = 1f,
        };
        _screen.AddChild(shade);

        var column = new VBoxContainer { AnchorTop = .5f, AnchorBottom = .5f, OffsetLeft = 96, OffsetTop = -352, OffsetBottom = 352, OffsetRight = 580 };
        column.AddThemeConstantOverride("separation", 10);
        _screen.AddChild(column);
        var title = new Label { Text = "HeroQuest" };
        title.AddThemeFontSizeOverride("font_size", 64);
        title.AddThemeColorOverride("font_color", new Color("ffe2a1"));
        title.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, .55f));
        title.AddThemeConstantOverride("shadow_offset_y", 4);
        column.AddChild(title);
        column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 6) });

        MenuCard Card(string name, string text, string line, System.Action act)
        {
            var card = new MenuCard { Name = name, Title = text, Line = line };
            card.Pressed += act;
            column.AddChild(card);
            // Seven of them have to fit below each other.
            card.CustomMinimumSize = new Vector2(470, line == "" ? 50 : 80);
            return card;
        }
        // Whoever goes on chooses a journey first, even if there is only one: nobody shall play on in somebody else's by mistake.
        _goOn = Card("GoOn", "Go on", " ", () => Slots(_goOn));
        // It goes to a free place. None of the others is ever written over.
        _anew = Card("Journey", "A new journey", " ", () =>
        {
            if (Journal.FirstFree() is > 0 and var free && Journal.Begin(free)) Open(WorldScene);
            else Slots(_anew);
        });
        Count();
        var first = _goOn.Visible ? _goOn : _anew;
        Card("World", "The island, fully equipped", "To look around with every weapon and tool", () => { GameState.Begin(true); Open(WorldScene); });
        Card("TestArea", "Test area", "The practice meadow and both test dungeons", () => { GameState.Begin(true); Open(TestScene); });
        Card("Arena", "Arena", "Call any enemies, as many as you like", () => { GameState.Begin(true); Open(ArenaScene); });
        MenuCard settings = null;
        settings = Card("Settings", "Settings", "", () => SettingsPage.Open(column, settings));
        Card("Quit", "Quit", "", () => GetTree().Quit());
        Callable.From(first.GrabFocus).CallDeferred();

        _screen.AddChild(_curtain = new ColorRect { Color = new Color(.02f, .05f, .07f), MouseFilter = Control.MouseFilterEnum.Ignore });
        _curtain.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _screen.AddChild(_wait = new Label { Text = "One moment...", HorizontalAlignment = HorizontalAlignment.Center, AnchorRight = 1, AnchorTop = .5f, AnchorBottom = .5f, OffsetTop = -16, OffsetBottom = 16, Visible = false });
        _wait.AddThemeFontSizeOverride("font_size", 22);
        _wait.AddThemeColorOverride("font_color", new Color("ffe2a1"));
    }

    private void Slots(Control back) => SlotsPage.Open((Control)_goOn.GetParent(), back, Open, Count);

    /// <summary>Looks what is saved, and says so on the first two cards.</summary>
    private void Count()
    {
        if (_goOn == null) return;
        _saved.Clear();
        int taken = 0;
        for (int slot = 1; slot <= Journal.Slots; slot++)
        {
            if (!Journal.Free(slot)) taken++;
            if (Journal.Read(slot) is { } page) _saved.Add(page);
        }
        _goOn.Visible = taken > 0;
        _goOn.Say(_saved.Count == 1 ? _saved[0].Line : Lang.N("One journey is saved", "{0} journeys are saved", _saved.Count));
        _anew.Say(taken < Journal.Slots ? Lang.T("Sword and shield. Everything else has to be found") : Lang.T("All {0} places are taken. Delete a journey first", Journal.Slots));
    }

    private void Open(string scene)
    {
        if (_next != null) return;
        _next = scene;
        foreach (var card in _screen.FindChildren("*", "Button", true, false)) ((Button)card).Disabled = true;
        // A fresh start: no doorway of an earlier visit.
        GameState.Arrival = null;
        Sfx.Ui("portal");
    }

    public override void _Process(double delta)
    {
        if (_screen == null) return;
        float dt = (float)delta;
        _time += dt;
        _camera.Position = _view + new Vector3(.10f * Mathf.Sin(_time * .23f), .05f * Mathf.Sin(_time * .31f), 0);
        _fade = Mathf.MoveToward(_fade, _next == null ? 0f : 1f, dt * 1.8f);
        _curtain.Color = _curtain.Color with { A = _fade };
        if (_next == null || _fade < 1f) return;
        // The words have to be on the screen before the next scene takes the machine for a second.
        _wait.Visible = true;
        if (++_black == 3) GetTree().ChangeSceneToFile(_next);
    }

    // ---- picture behind it ------------------------------------------------------------------------
    private void Backdrop()
    {
        var paint = new Painter(71);
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        float Hill(float x, float z) => 2.2f * Mathf.Exp(-(x * x + z * z) / 60f) - .012f * z * z * (z < 0 ? 1.6f : .1f) - .004f * x * x + .12f * Mathf.Sin(x * .9f + z * .6f);
        var grass = Paint("6f9a34");
        for (int z = -30; z < 12; z++)
            for (int x = -34; x < 34; x++)
            {
                Vector3 P(int a, int b) => new(a, Hill(a, b), b);
                paint.Quad(P(x, z), P(x + 1, z), P(x + 1, z + 1), P(x, z + 1), grass * paint.Range(.72f, 1.06f));
            }
        // Ranges in the distance, paler the further they are.
        for (int layer = 0; layer < 4; layer++)
        {
            var col = Paint(new[] { "3f7a63", "4f8390", "7da7bd", "a9cbdc" }[layer]);
            float far = -70f - 55f * layer;
            float Ridge(float x) => -16f + 8f * layer + (7f + 4.5f * layer) * (Mathf.Sin(x * .021f + layer * 2f) + .55f * Mathf.Sin(x * .057f + layer) + .24f * Mathf.Sin(x * .19f + layer * 3f));
            for (int i = -60; i < 60; i++)
            {
                float a = i * (3f + layer * 1.6f), b = (i + 1) * (3f + layer * 1.6f);
                Vector3 l = new(a, Ridge(a), far), r = new(b, Ridge(b), far);
                bool snow = layer > 1 && Mathf.Max(l.Y, r.Y) > 9f + 6f * layer;
                paint.Quad(l with { Y = -60 }, r with { Y = -60 }, r, l, col * paint.Range(.93f, 1.05f));
                if (snow) paint.Tri(l + new Vector3(0, .05f, .3f), r + new Vector3(0, .05f, .3f), l.Lerp(r, .5f) + new Vector3(0, -4.5f, .3f), Paint("eef5f8"));
            }
        }
        paint.At = new Transform3D(Basis.Identity, new Vector3(7.2f, Hill(7.2f, -3.4f), -3.4f));
        paint.Tree(Vector3.Zero, 1.05f);
        paint.At = Transform3D.Identity;
        paint.Boulder(new Vector3(3.6f, Hill(3.6f, -.4f) + .1f, -.4f), .55f, Stone);
        paint.Boulder(new Vector3(.4f, Hill(.4f, -2.2f) + .05f, -2.2f), .8f, Stone);
        AddChild(new MeshInstance3D { Mesh = paint.Bake(material), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided });

        var blades = (ShaderMaterial)material.Duplicate();
        blades.SetShaderParameter("meadow", true);
        for (int kind = 0; kind < 2; kind++)
        {
            var tufts = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = paint.Tuft(blades, kind == 1), InstanceCount = kind == 0 ? 5200 : 420 };
            for (int i = 0; i < tufts.InstanceCount; i++)
            {
                float x = paint.Range(-13, 17), z = paint.Range(-15, 7);
                tufts.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, paint.Range(0, Mathf.Tau)).Scaled(Vector3.One * paint.Range(.7f, 1.35f)), new Vector3(x, Hill(x, z) - .02f, z)));
                tufts.SetInstanceCustomData(i, new Color(paint.Range(.78f, 1.3f), paint.Range(.8f, 1.1f), paint.Range(.7f, 1.2f)));
            }
            AddChild(new MultiMeshInstance3D { Multimesh = tufts, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }

        var hero = GD.Load<PackedScene>("res://assets/characters/hero/hero.glb").Instantiate<Node3D>();
        hero.Position = new Vector3(2.15f, Hill(2.15f, -.2f), -.2f);
        hero.Rotation = new Vector3(0, Mathf.DegToRad(152f), 0);
        AddChild(hero);
        ToonMaterials.ApplyHero(hero);
        if (hero.FindChildren("*", "AnimationPlayer", true, false).FirstOrDefault() is AnimationPlayer player && player.HasAnimation("Idle"))
        {
            player.GetAnimation("Idle").LoopMode = Animation.LoopModeEnum.Linear;
            player.Play("Idle");
        }
        _view = new Vector3(.2f, Hill(0, 4.6f) + 1.75f, 4.9f);
        AddChild(_camera = new Camera3D { Position = _view, Fov = 48f, Far = 900f, Current = true });
        _camera.LookAt(new Vector3(.6f, _view.Y + .12f, -4f));
    }
}
