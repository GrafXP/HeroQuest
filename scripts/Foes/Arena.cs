using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Night;
using HeroQuest.Player;
using HeroQuest.UI;
using HeroQuest.Weights;
using HeroQuest.World;
using static HeroQuest.World.Painter;

namespace HeroQuest.Foes;

/// <summary>
/// A level of its own for trying out enemies: a round floor of 160 metres, and a menu in which one says who shall come
/// and how many of them. Nothing that happens here touches a journey.
/// </summary>
public partial class Arena : Node3D
{
    /// <summary>Metres from the middle to the wall.</summary>
    public const float Reach = 80f;
    /// <summary>At most of one kind.</summary>
    public const int Most = 99;

    // ---- what has been chosen. It stays for the next visit ------------------------------------------------------
    public enum Pick { Where, Mind, Hearts, Wounds, Turns, Light }
    // [texts]
    public static readonly (string Title, string[] Options)[] Picks =
    {
        ("Where", new[] { "In front of you", "All around you", "Spread out" }),
        ("They", new[] { "Attack at once", "Wait to be found" }),
        ("Hearts", new[] { "5", "8", "12", "20" }),
        ("Wounds", new[] { "As in the game", "Heal at once" }),
        ("Turns", new[] { "Two or three strike", "Everybody strikes" }),
        ("Light", new[] { "Day", "Evening", "Night" }),
    };
    private static readonly Dictionary<string, string> Olders = new() { ["gnarl"] = "Gnarl", ["umber"] = "Umber", ["clinker"] = "Clinker", ["whistler"] = "Whistler" };
    // [/texts]
    private static readonly Dictionary<string, (string Scene, float Radius)> Scenes = new()
    {
        ["gnarl"] = ("res://scenes/Gnarl.tscn", .5f), ["umber"] = ("res://scenes/Umber.tscn", .6f), ["clinker"] = ("res://scenes/Clinker.tscn", .5f), ["whistler"] = ("res://scenes/Whistler.tscn", .6f),
    };
    private static readonly int[] HeartCounts = { 5, 8, 12, 20 };

    /// <summary>Everybody one can call: the kinds of the island, the four older ones, and at the end the giants.</summary>
    public static readonly string[] Roster = Horde.All.Where(k => k.Way != Way.Titan).Select(k => k.Id).Concat(Scenes.Keys).Concat(Horde.All.Where(k => k.Way == Way.Titan).Select(k => k.Id)).ToArray();
    public static bool Giant(string id) => !Scenes.ContainsKey(id) && Horde.Of(id).Way == Way.Titan;
    public static string NameOf(string id) => Scenes.ContainsKey(id) ? Lang.T(Olders[id]) : Horde.Of(id).Name;

    /// <summary>How many of each.</summary>
    public static readonly Dictionary<string, int> Wish = new();
    public static readonly int[] Chosen = new int[Picks.Length];
    public static int Total => Wish.Values.Sum();
    private static bool _read;

    public static void Set(string id, int count)
    {
        count = Mathf.Clamp(count, 0, Most);
        if (count == 0) Wish.Remove(id);
        else Wish[id] = count;
    }

    private static void Read()
    {
        if (_read) return;
        _read = true;
        foreach (string entry in Settings.Get("arena", "list", "").AsString().Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = entry.Split(':');
            if (parts.Length == 2 && Roster.Contains(parts[0]) && int.TryParse(parts[1], out int count)) Set(parts[0], count);
        }
        var picks = Settings.Get("arena", "picks", "").AsString().Split(',', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < Mathf.Min(picks.Length, Chosen.Length); i++)
            if (int.TryParse(picks[i], out int which)) Chosen[i] = Mathf.Clamp(which, 0, Picks[i].Options.Length - 1);
    }

    public static void Keep()
    {
        Settings.Set("arena", "list", string.Join(",", Wish.Select(e => $"{e.Key}:{e.Value}")));
        Settings.Set("arena", "picks", string.Join(",", Chosen));
        Settings.Save();
    }

    // ---- the fight ------------------------------------------------------------------------------------------------
    /// <summary>Rocks and pillars on the floor: x, z, radius.</summary>
    private readonly List<Vector3> _blocks = new();
    private readonly Queue<(string Id, Vector3 At, float Yaw, int Band)> _coming = new();
    private readonly List<Node3D> _older = new();
    private int _band = 1, _hearts, _lost, _sent;
    private float _fight, _quiet, _tick;
    private bool _on;
    private PlayerController _hero;
    private MusterMenu _menu;

    /// <summary>Everybody who is still on their feet.</summary>
    public int Standing => Foe.All.Count(f => !f.Fallen && !f.Leaving) + _older.Count(n => IsInstanceValid(n) && !n.IsQueuedForDeletion() && n is IHasHealth { Health: > 0 });
    public int Waiting => _coming.Count;
    public bool Choosing => _menu != null && IsInstanceValid(_menu) && !_menu.IsQueuedForDeletion();

    private static int Picked(Pick pick) => Chosen[(int)pick];

    /// <summary>The hours, the hearts and the turns take effect as soon as the menu is shut.</summary>
    public void Apply()
    {
        Foe.Unruly = Picked(Pick.Turns) == 1;
        if (DayNight.Of(this) is { } clock) clock.Hour = new[] { 14f, 19.8f, .5f }[Picked(Pick.Light)];
        if (_hero == null || _hero.MaxHearts == HeartCounts[Picked(Pick.Hearts)]) return;
        _hero.MaxHearts = HeartCounts[Picked(Pick.Hearts)];
        _hero.Heal(99);
        _hearts = _hero.Hearts;
    }

    /// <summary>Lets everybody on the list in. afresh: whoever is still there has to go first.</summary>
    public void Send(bool afresh)
    {
        if (_hero == null) return;
        if (afresh) Clear();
        if (Total == 0) { DungeonDirector.Hud(this)?.Whisper("Nobody is on the list yet."); return; }
        if (!_on) (_fight, _lost, _sent) = (0f, 0, 0);
        (_on, _quiet) = (true, 0f);
        _sent += Total;
        // The large ones find their places first, the others fill the gaps.
        var guests = Wish.SelectMany(e => Enumerable.Repeat(e.Key, e.Value)).OrderByDescending(Radius).ToList();
        int band = ++_band;
        foreach (var (id, at) in Places(guests))
        {
            var to = _hero.GlobalPosition - at;
            float yaw = Picked(Pick.Mind) == 0 ? Mathf.Atan2(-to.X, -to.Z) : GD.Randf() * Mathf.Tau;
            _coming.Enqueue((id, at, yaw, Giant(id) ? ++_band : band));
        }
        _band++;
        Sfx.Play("gong_great", _hero.GlobalPosition + Vector3.Up * 2f, -4f, 1.1f);
    }

    /// <summary>Everybody leaves, and what they have thrown and laid goes with them.</summary>
    public void Clear()
    {
        _coming.Clear();
        _on = false;
        foreach (var foe in Foe.All.ToArray()) if (!foe.Leaving) foe.Leave();
        foreach (var one in _older) if (IsInstanceValid(one)) one.QueueFree();
        _older.Clear();
        foreach (string group in new[] { "eggs", "shots" }) foreach (var thing in GetTree().GetNodesInGroup(group)) thing.QueueFree();
    }

    private static float Radius(string id) => Scenes.TryGetValue(id, out var old) ? old.Radius : Horde.Of(id).Radius;

    /// <summary>Room for everybody: on a spiral around a middle, not on each other, not in a rock, and not on the hero.</summary>
    private IEnumerable<(string Id, Vector3 At)> Places(List<string> guests)
    {
        int where = Picked(Pick.Where);
        var hero = _hero.GlobalPosition with { Y = 0f };
        var middle = where switch
        {
            0 => (hero + _hero.Facing * 27f).LimitLength(Reach - 24f),
            1 => hero,
            _ => Vector3.Zero,
        };
        // Spread out: as far apart as the floor allows.
        float step = where == 2 ? (Reach - 10f) / Mathf.Sqrt(guests.Count * 1.7f + 1f) : .9f, gap = where == 1 ? 13f : 15f;
        var taken = new List<(Vector3 At, float Radius)>();
        foreach (string id in guests)
        {
            float r = Radius(id);
            Vector3? found = null;
            for (int k = 0; k < 9000 && found == null; k++)
            {
                var at = middle + Radial(k * 2.39996f) * step * Mathf.Sqrt(k + (where == 1 ? 180f : 0f));
                if (at.Length() > Reach - r - 4f || at.DistanceTo(hero) < gap + r) continue;
                if (_blocks.Any(b => new Vector2(at.X - b.X, at.Z - b.Y).Length() < b.Z + r + .8f)) continue;
                if (taken.Any(t => t.At.DistanceTo(at) < t.Radius + r + .8f)) continue;
                found = at;
            }
            // No room left anywhere: then they stand closer.
            var spot = found ?? Radial(GD.Randf() * Mathf.Tau) * (Reach - 8f) * Mathf.Sqrt(GD.Randf());
            taken.Add((spot, r));
            yield return (id, spot);
        }
    }

    private void Bring(string id, Vector3 at, float yaw, int band)
    {
        bool eager = Picked(Pick.Mind) == 0;
        if (Scenes.TryGetValue(id, out var old))
        {
            var one = GD.Load<PackedScene>(old.Scene).Instantiate<Node3D>();
            if (one is Gnarl gnarl) (gnarl.RespawnDelay, gnarl.LeashRange, gnarl.LoseRange) = (0f, 999f, 999f);
            if (one is Whistler whistler) whistler.Leash = 999f;
            one.Position = at + Vector3.Up * (id == "whistler" ? 1.6f : .06f);
            one.Rotation = new Vector3(0, yaw, 0);
            AddChild(one);
            _older.Add(one);
            if (eager && one is IProvokable angry) angry.Provoke();
            return;
        }
        var foe = Foe.Make(id);
        foe.Band = band;
        // Whoever attacks at once never gives up. The others behave as they do out in the country.
        if (eager) foe.Domain = (Vector3.Zero, Reach - 13f);
        foe.Position = at + Vector3.Up * .05f;
        foe.Rotation = new Vector3(0, yaw, 0);
        AddChild(foe);
        foe.AtOnce();
        if (!Giant(id)) Fx.Dust(this, at + Vector3.Up * .05f, Mathf.Clamp(foe.Kind.Radius * 1.8f, .5f, 1.6f));
        if (eager) foe.Rouse(.15f + .9f * GD.Randf());
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (_hero == null) return;
        for (int i = 0; i < 3 && _coming.TryDequeue(out var next); i++) Bring(next.Id, next.At, next.Yaw, next.Band);
        if (_hero.Hearts < _hearts) _lost += _hearts - _hero.Hearts;
        if (Picked(Pick.Wounds) == 1 && _hero.Hearts > 0 && _hero.Hearts < _hero.MaxHearts) _hero.Heal(99);
        _hearts = _hero.Hearts;
        if (_on && _hero.Hearts > 0) _fight += dt;
        if ((_tick -= dt) > 0f) return;
        _tick = .25f;
        // The quiver never runs dry here.
        _hero.TakeArrows(2);
        _older.RemoveAll(n => !IsInstanceValid(n));
        if (!_on || _coming.Count > 0) return;
        _quiet = Standing == 0 ? _quiet + .25f : 0f;
        if (_quiet < 1.2f) return;
        _on = false;
        Music.Sting("fight_won");
        DungeonDirector.Hud(this)?.Announce("Nobody is left", Lang.T("{0} enemies in {1:0} seconds, {2} hearts lost", _sent, _fight - 1.2f, _lost));
    }

    // ---- keys ---------------------------------------------------------------------------------------------------------
    public override void _UnhandledInput(InputEvent e)
    {
        if (GetTree().Paused || _hero is not { Hearts: > 0 }) return;
        if (e.IsActionPressed(GameInput.Muster)) Choose();
        else if (e.IsActionPressed(GameInput.MusterAgain)) Send(true);
        else if (e.IsActionPressed(GameInput.MusterOut)) Clear();
        else return;
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Opens the menu.</summary>
    public void Choose()
    {
        if (Choosing) return;
        AddChild(_menu = new MusterMenu { Name = "MusterMenu", Arena = this });
    }

    // ---- the place ------------------------------------------------------------------------------------------------------
    /// <summary>Title cards, the bar of a giant, and in the corner what the keys do here.</summary>
    private sealed partial class Overlay : VaultHud
    {
        public Arena Arena;

        protected override void DrawEmblems(Vector2 origin)
        {
            var font = ThemeDB.FallbackFont;
            var at = origin + new Vector2(-22f, -4f);
            void Line(string text, Color color)
            {
                DrawString(font, at + Vector2.One * 1.5f, text, HorizontalAlignment.Left, -1, 17, new Color(0, 0, 0, .7f));
                DrawString(font, at, text, HorizontalAlignment.Left, -1, 17, color);
                at.Y += 24f;
            }
            int left = Arena.Standing + Arena.Waiting;
            Line(left == 0 ? Lang.T("Nobody is here") : Lang.N("One enemy left", "{0} enemies left", left), Gold);
            foreach (string hint in new[] { Lang.Key("{muster}   choose enemies"), Lang.Key("{muster_again}   the same once more"), Lang.Key("{muster_out}   send them away") }) Line(Lang.K(hint), new Color(.86f, .95f, .95f, .8f));
        }
    }

    public override void _EnterTree() => AddToGroup("highland");

    public override void _Ready()
    {
        Read();
        Build();
        var layer = new CanvasLayer { Layer = 2 };
        AddChild(layer);
        layer.AddChild(new Overlay { Arena = this });
        _hero = DungeonDirector.Hero(this);
        if (_hero == null) return;
        _hero.GetNode<CameraRig>("CameraRig").Camera.Far = 1600f;
        var start = new Vector3(0, .05f, 58f);
        _hero.SetCheckpoint(start, 0f);
        _hero.Teleport(start, 0f);
        _hearts = _hero.Hearts;
        _hero.Respawned += Clear;
        Apply();
        DungeonDirector.Hud(this)?.Announce("The Arena", "Nobody comes unless you call.");
    }

    public override void _ExitTree() => Foe.Unruly = false;

    private T Put<T>(T node, Vector3 at, float yaw = 0f) where T : Node3D
    {
        (node.Position, node.Rotation) = (at, new Vector3(0, yaw, 0));
        AddChild(node);
        return node;
    }

    private void Build()
    {
        var paint = new Painter(4711);
        Color sand = Paint("c9b284"), stone = Paint("a7a294"), pale = Paint("cdc6b2"), dark = Paint("5d5b66"), wood = Paint("5a4236");
        // The floor. What one stands on is a single flat box; the pattern on it is only paint.
        for (int ring = 0; ring < 21; ring++)
        {
            int count = Mathf.Max(8, Mathf.Min(96, ring * 8));
            float near = ring * 4f, far = near + 4f;
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.Tau / count, b = (i + 1) * Mathf.Tau / count;
                var tone = sand * paint.Range(.9f, 1.05f);
                var below = Radial((a + b) / 2f) * (near + 2f) - Up(3f);
                paint.Face(Radial(a) * near, Radial(b) * far, Radial(a) * far, below, tone);
                if (ring > 0) paint.Face(Radial(a) * near, Radial(b) * near, Radial(b) * far, below, tone);
            }
        }
        // Every ring has more corners than the one inside of it, so a crack stays open at each seam. A plain floor a finger
        // lower fills them all.
        for (int i = 0; i < 96; i++) paint.Face(Up(-.01f), Radial(i * Mathf.Tau / 96f) * 84f - Up(.01f), Radial((i + 1) * Mathf.Tau / 96f) * 84f - Up(.01f), Up(-3f), sand);
        // A ring for every ten metres, to judge how far a blow reaches.
        for (int r = 10; r < 80; r += 10)
        {
            paint.Ring(Up(.03f), r, .16f, r % 20 == 0 ? pale : stone, 120);
            foreach (int side in new[] { 0, 1, 2, 3 })
                AddChild(new Label3D
                {
                    Text = $"{r} m", FontSize = 96, PixelSize = .011f, Modulate = new Color("6d5c40"), OutlineSize = 0, Shaded = false, DoubleSided = false,
                    Position = Radial(side * Mathf.Pi / 2f) * (r - 1f) + Up(.05f), Rotation = new Vector3(-Mathf.Pi / 2f, Mathf.Pi / 2f - side * Mathf.Pi / 2f, 0), VisibilityRangeEnd = 45f,
                });
        }
        paint.Seal(Up(.035f), 3.4f, true);
        for (int i = 0; i < 8; i++) paint.Beam(Radial(i * Mathf.Pi / 4f) * 4f + Up(.02f), Radial(i * Mathf.Pi / 4f) * (i % 2 == 0 ? 9.6f : 6.5f) + Up(.02f), .3f, .04f, pale);

        // Rocks and pillars between the ring of 40 and the ring of 60. Everything inside stays open.
        paint.Firm = true;
        for (int i = 0; i < 8; i++)
        {
            float a = (i + .5f) * Mathf.Pi / 4f;
            var at = Radial(a) * (i % 2 == 0 ? 45f : 50f);
            if (i % 2 == 0)
            {
                float r = 2.3f + .3f * (i % 3);
                paint.Boulder(at + Up(r * .25f), r, Paint("8d8f8c"), 1.05f, .4f, 4, 9);
                _blocks.Add(new Vector3(at.X, at.Z, r * 1.25f));
            }
            else
            {
                paint.Block(at - Up(.3f), new Vector3(2.6f, .8f, 2.6f), dark, -a);
                paint.Shaft(at + Up(.4f), at + Up(6.2f), .85f, .72f, stone, 10);
                paint.Block(at + Up(6.2f), new Vector3(2.2f, .6f, 2.2f), dark, -a);
                _blocks.Add(new Vector3(at.X, at.Z, 1.9f));
            }
        }
        // The wall, with a gate in every direction of the sky.
        const int sides = 72;
        for (int i = 0; i < sides; i++)
        {
            float a = (i + .5f) * Mathf.Tau / sides;
            float wide = 2f * (Reach + 2.4f) * Mathf.Tan(Mathf.Pi / sides) + .1f;
            bool gate = (i + 1) % 18 is 0 or 1;
            paint.Block(Radial(a) * (Reach + 1.2f) - Up(.4f), new Vector3(wide, gate ? 8.6f : 6.2f, 2.4f), (gate ? dark : stone) * paint.Range(.86f, 1.05f), Mathf.Pi / 2f - a, 0f, .02f);
        }
        paint.Firm = false;
        for (int i = 0; i < sides; i++)
        {
            float a = (i + .5f) * Mathf.Tau / sides;
            bool gate = (i + 1) % 18 is 0 or 1;
            if (!gate) paint.Block(Radial(a) * (Reach + 1.1f) + Up(5.8f), new Vector3(7.3f, .5f, 2.8f), pale * paint.Range(.9f, 1.04f), Mathf.Pi / 2f - a, 0f, .02f);
            // Seats behind it, one row above the other.
            for (int row = 0; row < 4; row++)
            {
                float r = Reach + 4.4f + row * 3.6f;
                float broad = 2f * (r + 1.8f) * Mathf.Tan(Mathf.Pi / sides) + .15f;
                paint.Block(Radial(a) * r + Up(0f), new Vector3(broad, 6.4f + row * 2.1f, 3.7f), (row % 2 == 0 ? stone : pale) * paint.Range(.82f, 1f), Mathf.Pi / 2f - a, 0f, .015f);
            }
            if (i % 6 == 3)
            {
                paint.At = new Transform3D(new Basis(Vector3.Up, -Mathf.Pi / 2f - a), Radial(a) * (Reach + 1.2f) + Up(6.2f));
                paint.Standard(Vector3.Zero, 4.4f, i % 12 == 3);
                paint.At = Transform3D.Identity;
            }
        }
        for (int gate = 0; gate < 4; gate++)
        {
            float a = gate * Mathf.Pi / 2f;
            var way = Radial(a);
            var side = way.Cross(Vector3.Up);
            paint.Block(way * (Reach - .15f) - Up(.1f), new Vector3(6f, 5.6f, .3f), Paint("15171d"), Mathf.Pi / 2f - a, 0f, .004f);
            paint.Firm = true;
            foreach (int s in new[] { -1, 1 }) paint.Shaft(way * (Reach - .4f) + side * s * 3.4f - Up(.2f), way * (Reach - .4f) + side * s * 3.4f + Up(6.4f), .6f, .5f, pale, 9);
            paint.Firm = false;
            paint.Block(way * (Reach - .4f) + Up(5.5f), new Vector3(8.4f, 1.1f, 1.1f), pale, Mathf.Pi / 2f - a, 0f, .02f);
            for (int bar = -5; bar <= 5; bar++) paint.Shaft(way * (Reach - .4f) + side * bar * .56f, way * (Reach - .4f) + side * bar * .56f + Up(5.5f), .07f, .07f, Paint("4f545c"), 6);
            for (int bar = 1; bar < 5; bar++) paint.Beam(way * (Reach - .42f) - side * 2.9f + Up(bar * 1.1f), way * (Reach - .42f) + side * 2.9f + Up(bar * 1.1f), .1f, .1f, Paint("4f545c"));
        }
        // Mountains, so that the sky does not begin behind the last row.
        for (int layer = 0; layer < 2; layer++)
        {
            var tone = Paint(layer == 0 ? "5f8a86" : "8fb2c4");
            float r = 420f + 190f * layer;
            float High(int i) => 46f + 34f * layer + 24f * Mathf.Sin(i * .52f + layer) + 13f * Mathf.Sin(i * 1.31f + layer * 2f) + 6f * Mathf.Sin(i * 2.77f);
            for (int i = 0; i < 90; i++)
            {
                Vector3 p = Radial(i * Mathf.Tau / 90f) * r, q = Radial((i + 1) * Mathf.Tau / 90f) * r;
                paint.Face(p - Up(20f), q - Up(20f), q + Up(High((i + 1) % 90)), p * 2f, tone);
                paint.Face(p - Up(20f), q + Up(High((i + 1) % 90)), p + Up(High(i)), p * 2f, tone);
            }
        }
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        material.SetShaderParameter("weathered", true);
        var body = new StaticBody3D { Name = "Walls", CollisionLayer = Layers.World, CollisionMask = 0 };
        body.AddToGroup("noclimb");
        body.AddChild(new CollisionShape3D { Shape = paint.TakeBody() });
        // The gates are shut: flat in front of their bars.
        for (int gate = 0; gate < 4; gate++) VaultKit.Box(body, gate % 2 == 0 ? new Vector3(.7f, 5.6f, 6.2f) : new Vector3(6.2f, 5.6f, .7f), Radial(gate * Mathf.Pi / 2f) * (Reach - .15f) + Up(2.8f));
        AddChild(body);
        AddChild(new MeshInstance3D { Name = "Stone", Mesh = paint.Bake(material), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided });
        var floor = new StaticBody3D { Name = "Floor", CollisionLayer = Layers.World, CollisionMask = 0 };
        floor.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Reach * 2.4f, 4f, Reach * 2.4f) }, Position = Vector3.Down * 2f });
        AddChild(floor);

        // By the southern gate, where the hero comes in: a gong for whoever plays with a gamepad, arrows, and things to throw.
        Put(new Gong { Name = "Gong", Arena = this }, new Vector3(4.4f, 0, 60f), Mathf.Pi);
        Put(new ArrowRack { Fills = 30 }, new Vector3(-4.6f, 0, 62f));
        for (int i = 0; i < 12; i++)
        {
            float a = i < 6 ? Mathf.Pi / 2f + (i - 2.5f) * .035f : Mathf.Pi * 1.5f + (i - 8.5f) * .035f;
            Put(new Cargo { Name = $"Load{i}", Kind = i % 3 == 2 ? Load.Stone : Load.Jar }, Radial(a) * 73f + Up(.02f));
        }
    }

    /// <summary>Opens the menu without a keyboard.</summary>
    private sealed partial class Gong : Node3D, IUsable
    {
        public Arena Arena;
        public string Prompt => "Choose enemies";
        public Vector3 Spot => GlobalPosition;
        public float Range => 2.2f;
        public bool CanUse(PlayerController hero) => true;
        public void Use(PlayerController hero)
        {
            Sfx.Play("gong_great", GlobalPosition + Vector3.Up * 1.6f, -6f, 1.4f);
            Arena.Choose();
        }

        public override void _Ready()
        {
            AddToGroup(IUsable.Group);
            var paint = new Painter(12) { Firm = true };
            Color wood = Paint("4a3338");
            foreach (int side in new[] { -1, 1 }) paint.Shaft(new Vector3(side * 1.05f, -.2f, 0), new Vector3(side * 1f, 2.5f, 0), .12f, .1f, wood, 8);
            paint.Shaft(new Vector3(-1.35f, 2.42f, 0), new Vector3(1.35f, 2.42f, 0), .1f, .1f, wood, 8);
            paint.Firm = false;
            foreach (int side in new[] { -1, 1 }) paint.Shaft(new Vector3(side * .4f, 2.4f, 0), new Vector3(side * .4f, 2.05f, 0), .02f, .02f, wood, 4);
            paint.Shaft(new Vector3(0, 1.38f, -.05f), new Vector3(0, 1.38f, .05f), .78f, .74f, Bronze, 26);
            paint.Shaft(new Vector3(0, 1.38f, .05f), new Vector3(0, 1.38f, .11f), .3f, .2f, Gold, 16);
            var look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
            AddChild(new MeshInstance3D { Mesh = paint.Bake(look) });
            var body = new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0 };
            body.AddToGroup("noclimb");
            body.AddChild(new CollisionShape3D { Shape = paint.TakeBody() });
            AddChild(body);
        }
    }

    // ---- for the tests, which see neither lists nor enums ------------------------------------------------------------------
    public string[] Everybody => Roster;
    public void Want(string id, int count) => Set(id, count);
    public void Opt(int pick, int option) { Chosen[pick] = option; Apply(); }
    public void Forget() { Wish.Clear(); Array.Clear(Chosen); Apply(); }
    public int Wanted => Total;
    public Vector3[] Blocks => _blocks.ToArray();
    public float Wall => Reach;
}
