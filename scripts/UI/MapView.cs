using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.World.Island;
using static Godot.Mathf;

namespace HeroQuest.UI;

/// <summary>
/// The map of the island with everything on it that has been found, and the hero. Drag or walk over it, and zoom. The mouse
/// points at things; with keys and a gamepad the cross in the middle does.
/// </summary>
public partial class MapView : Control
{
    /// <summary>Of the picture: metres of the island, and of the sea around it. As in tools/gen_map.py, like the place of the lake.</summary>
    private static readonly Vector2 Whole = new(1320, 1120), Edge = new(-60, -60);
    private static readonly Rect2 Lake = new(713, 256, 293, 442);
    private const float Furthest = 9f;
    private static float _zoom = 2.6f;
    private static ShaderMaterial _look, _lakeLook;

    /// <summary>The place that is pointed at, or null.</summary>
    public Atlas.Place Chosen { get; private set; }
    public System.Action Changed, Picked;
    /// <summary>Where the hero is, or null if this place is on no map. In a dungeon that is its door.</summary>
    public Vector2? Here { get; private set; }
    /// <summary>In English, or "": the dungeon in which the hero is.</summary>
    public string Inside { get; private set; } = "";

    private ColorRect _sea;
    private TextureRect _land, _lake;
    private Ink _ink;
    private Vector2 _middle, _mouse;
    private bool _pointing, _dragging;
    private float _dragged, _time;
    private Vector2 _way;
    private (Atlas.Place Place, Vector2 At)[] _places;
    /// <summary>In pixels: how far a sign has moved aside for its neighbours, and for which scale that was worked out.</summary>
    private Vector2[] _aside;
    private float _asideFor;

    private float Radius => Clamp(7.4f + 1.5f * _zoom, 8f, 15f);
    private Vector2 Sign(int i) => OnView(_places[i].At) + _aside[i];
    private float Scale_ => Min(Size.X / Whole.X, Size.Y / Whole.Y) * _zoom;
    private Vector2 OnView(Vector2 metres) => (metres - _middle) * Scale_ + Size / 2f;
    private Vector2 OnLand(Vector2 pixels) => (pixels - Size / 2f) / Scale_ + _middle;

    public override void _Ready()
    {
        ClipContents = true;
        // Beyond the picture there is only more of the sea.
        AddChild(_sea = new ColorRect { Color = new Color("ab9878"), MouseFilter = MouseFilterEnum.Ignore });
        _sea.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        _land = Piece("island", ref _look, new Rect2(Edge, Whole));
        if (GameState.Done.Contains(Sluice.Id)) _lake = Piece("lake", ref _lakeLook, Lake);
        AddChild(_ink = new Ink { View = this, MouseFilter = MouseFilterEnum.Ignore });
        _ink.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        // Trees and rocks do not count: in the order of the table the small things come first, and the dungeons lie on top.
        _places = Atlas.Found.Select(f => (f.Place, new Vector2(f.At.X, f.At.Z))).OrderBy(p => MapSigns.Size(p.Place.Kind)).ToArray();
        Locate();
        _middle = Here ?? new Vector2(600, 500);
        Resized += Lay;
        MouseExited += () => { if (_pointing && !_dragging) Choose(null); };
        Lay();
    }

    private TextureRect Piece(string name, ref ShaderMaterial look, Rect2 where)
    {
        if (look == null)
        {
            look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/map.gdshader") };
            look.SetShaderParameter("from", (where.Position - Edge) / Whole);
            look.SetShaderParameter("part", where.Size / Whole);
        }
        var walked = Image.CreateEmpty(Chronicle.Columns, Chronicle.Rows, false, Image.Format.R8);
        for (int i = 0; i < Chronicle.Walked.Length; i++) if (Chronicle.Walked[i]) walked.SetPixel(i % Chronicle.Columns, i / Chronicle.Columns, Colors.White);
        look.SetShaderParameter("walked", ImageTexture.CreateFromImage(walked));
        var piece = new TextureRect
        {
            Texture = GD.Load<Texture2D>($"res://assets/ui/map/{name}.webp"), Material = look, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale, TextureFilter = TextureFilterEnum.LinearWithMipmaps, MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(piece);
        return piece;
    }

    private void Locate()
    {
        (Here, Inside, _way) = (null, "", Vector2.Zero);
        if (DungeonDirector.Hero(this) is not { } hero) return;
        if (Land.Current != null)
        {
            Here = new Vector2(hero.GlobalPosition.X, hero.GlobalPosition.Z);
            _way = new Vector2(hero.Facing.X, hero.Facing.Z).Normalized();
        }
        else if (DungeonDirector.Any(this) is { } dungeon && Atlas.Titled(dungeon.Title) is { } door) (Here, Inside) = (new Vector2(door.X, door.Z), dungeon.Title);
    }

    /// <summary>Puts the picture where it belongs, and never shows what lies beyond it.</summary>
    private void Lay()
    {
        var half = Size / 2f / Scale_;
        for (int i = 0; i < 2; i++)
        {
            float low = Edge[i] + half[i], high = Edge[i] + Whole[i] - half[i];
            _middle[i] = low < high ? Clamp(_middle[i], low, high) : Edge[i] + Whole[i] / 2f;
        }
        void Put(TextureRect piece, Rect2 metres) => (piece.Position, piece.Size) = (OnView(metres.Position), metres.Size * Scale_);
        Put(_land, new Rect2(Edge, Whole));
        if (_lake != null) Put(_lake, Lake);
        Part();
        Point();
        _ink.QueueRedraw();
    }

    /// <summary>Signs that would lie on top of each other move apart, but never far.</summary>
    private void Part()
    {
        if (_aside != null && IsEqualApprox(_asideFor, Scale_)) return;
        (_aside, _asideFor) = (new Vector2[_places.Length], Scale_);
        for (int round = 0; round < 8; round++)
            for (int i = 0; i < _places.Length; i++)
                for (int k = i + 1; k < _places.Length; k++)
                {
                    float room = Radius * (MapSigns.Size(_places[i].Place.Kind) + MapSigns.Size(_places[k].Place.Kind)) * 1.02f;
                    var way = (_places[i].At - _places[k].At) * Scale_ + _aside[i] - _aside[k];
                    float far = way.Length();
                    if (far >= room) continue;
                    way = far < .5f ? Vector2.Right : way / far;
                    float most = Radius * 1.5f;
                    _aside[i] = (_aside[i] + way * (room - far) / 2f).LimitLength(most);
                    _aside[k] = (_aside[k] - way * (room - far) / 2f).LimitLength(most);
                }
    }

    /// <summary>What lies under the mouse, or under the cross.</summary>
    private void Point()
    {
        var at = _pointing ? _mouse : Size / 2f;
        Atlas.Place best = null;
        float near = _pointing ? 20f : 34f;
        for (int i = 0; i < _places.Length; i++)
            if (Sign(i).DistanceTo(at) is var far && far < near) (near, best) = (far, _places[i].Place);
        Choose(best);
    }

    private void Choose(Atlas.Place place)
    {
        if (place == Chosen) return;
        Chosen = place;
        if (place != null) Sfx.Ui("lock_on");
        _ink.QueueRedraw();
        Changed?.Invoke();
    }

    public void Zoom(float by, Vector2? around = null)
    {
        var at = around ?? Size / 2f;
        var fixed_ = OnLand(at);
        _zoom = Clamp(_zoom * by, 1f, Furthest);
        _middle += fixed_ - OnLand(at);
        Lay();
    }

    /// <summary>Back to the hero.</summary>
    public void Home()
    {
        _pointing = false;
        LookAt(Here ?? new Vector2(600, 500));
    }

    public void LookAt(Vector2 metres)
    {
        _middle = metres;
        Lay();
    }

    public override void _GuiInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true } up: Zoom(1.18f, up.Position); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true } down: Zoom(1f / 1.18f, down.Position); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } click:
                if (click.Pressed) (_dragging, _dragged) = (true, 0f);
                else
                {
                    _dragging = false;
                    if (_dragged < 5f && Chosen != null) Picked?.Invoke();
                }
                break;
            case InputEventMouseMotion move:
                (_pointing, _mouse) = (true, move.Position);
                if (_dragging)
                {
                    _dragged += move.Relative.Length();
                    _middle -= move.Relative / Scale_;
                    Lay();
                }
                else Point();
                break;
            default: return;
        }
        AcceptEvent();
    }

    public override void _Process(double delta)
    {
        float dt = Min((float)delta, .05f);
        _time += dt;
        var way = Input.GetVector(GameInput.MoveLeft, GameInput.MoveRight, GameInput.MoveForward, GameInput.MoveBack);
        if (way.LengthSquared() > .02f)
        {
            _pointing = false;
            _middle += way * 620f / Scale_ * dt;
            Lay();
        }
        float zoom = 0f;
        foreach (var key in new[] { Key.Equal, Key.KpAdd, Key.Pageup }) if (Input.IsPhysicalKeyPressed(key)) zoom = 1f;
        foreach (var key in new[] { Key.Minus, Key.KpSubtract, Key.Pagedown }) if (Input.IsPhysicalKeyPressed(key)) zoom = -1f;
        float pull = Input.GetJoyAxis(0, JoyAxis.TriggerRight) - Input.GetJoyAxis(0, JoyAxis.TriggerLeft);
        if (Abs(pull) > .12f) zoom = pull;
        if (zoom != 0f) Zoom(Pow(3.2f, zoom * dt));
        // Only the hero moves on it.
        _ink.QueueRedraw();
    }

    /// <summary>Everything that is drawn over the picture.</summary>
    private sealed partial class Ink : Control
    {
        public MapView View;

        public override void _Draw()
        {
            var font = ThemeDB.FallbackFont;
            void Label(Vector2 at, string text, int size, Color color, float spread = 0f)
            {
                float w = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X + spread * (text.Length - 1);
                var p = at - new Vector2(w / 2f, 0);
                if (spread <= 0f)
                {
                    DrawStringOutline(font, p, text, HorizontalAlignment.Left, -1, size, 6, new Color(MapSigns.Ink, .85f * color.A));
                    DrawString(font, p, text, HorizontalAlignment.Left, -1, size, color);
                    return;
                }
                foreach (char letter in text)
                {
                    string one = letter.ToString();
                    DrawStringOutline(font, p, one, HorizontalAlignment.Left, -1, size, 6, new Color(MapSigns.Ink, .6f * color.A));
                    DrawString(font, p, one, HorizontalAlignment.Left, -1, size, color);
                    p.X += font.GetStringSize(one, HorizontalAlignment.Left, -1, size).X + spread;
                }
            }
            // The regions the hero has been to, large and thin, and out of the way when one looks closely.
            float faint = Clamp(1.5f - _zoom / 5f, .25f, .8f);
            foreach (var (region, x, z) in Regions)
            {
                string name = Island.NameOf(region);
                if (Visited(x, z)) Label(View.OnView(new Vector2(x, z)), Lang.T(name).ToUpperInvariant(), RoundToInt(Clamp(13f + 3f * _zoom, 15f, 30f)), new Color(MapSigns.Pale, faint), 3f + _zoom);
            }
            float r = View.Radius;
            for (int i = 0; i < View._places.Length; i++)
            {
                var place = View._places[i].Place;
                var at = View.Sign(i);
                if (at.X < -30f || at.Y < -30f || at.X > Size.X + 30f || at.Y > Size.Y + 30f || place == View.Chosen) continue;
                MapSigns.Draw(this, place, at, r * MapSigns.Size(place.Kind));
                if (_zoom > 5f && place.Kind != Atlas.Kind.Puzzle || place.Kind == Atlas.Kind.Dungeon && _zoom > 1.8f) Label(at + new Vector2(0, r * MapSigns.Size(place.Kind) + 17f), Lang.T(place.Name), 14, new Color(MapSigns.Gold, .95f));
            }
            if (View.Chosen is { } chosen)
            {
                var at = View.Sign(System.Array.FindIndex(View._places, p => p.Place == chosen));
                float big = r * MapSigns.Size(chosen.Kind) * 1.3f;
                DrawArc(at, big + 9f + 1.5f * Sin(View._time * 4f), 0f, Tau, 48, MapSigns.Gold, 2f, true);
                MapSigns.Draw(this, chosen, at, big);
                Label(at + new Vector2(0, big + 27f), Lang.T(chosen.Name), 17, MapSigns.Gold);
            }
            // The hero lies on top of everything.
            if (View.Here is { } here) Hero(View.OnView(here));
            if (!View._pointing)
                foreach (var d in new[] { Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right })
                    DrawLine(Size / 2f + d * 15f, Size / 2f + d * 26f, new Color(MapSigns.Pale, .8f), 2f, true);
            Compass(new Vector2(Size.X - 40f, 44f), font);
            Rule(new Vector2(22f, Size.Y - 22f), font);
        }

        /// <summary>An arrow that points where the hero looks. In a dungeon a ring around its door.</summary>
        private void Hero(Vector2 at)
        {
            // Beyond the edge it stays at the edge and shows the way.
            var inner = new Rect2(Vector2.Zero, Size).Grow(-20f);
            if (inner.Size.X <= 0f || inner.Size.Y <= 0f) return;
            bool outside = !inner.HasPoint(at);
            var way = View._way;
            if (outside) (at, way) = (at.Clamp(inner.Position, inner.End), (at - Size / 2f).Normalized());
            float beat = PosMod(View._time * .7f, 1f);
            DrawArc(at, 13f + 24f * beat, 0f, Tau, 48, new Color(MapSigns.Red, .8f * (1f - beat)), 2.5f, true);
            if (way == Vector2.Zero)
            {
                DrawArc(at, 25f, 0f, Tau, 48, MapSigns.Red, 3.5f, true);
                return;
            }
            var side = new Vector2(-way.Y, way.X);
            Vector2[] Arrow(float k) => new[] { at + way * 19f * k, at - way * 12f * k + side * 12.5f * k, at - way * 5.5f * k, at - way * 12f * k - side * 12.5f * k };
            void Fill(Vector2[] a, Color color)
            {
                DrawColoredPolygon(new[] { a[0], a[1], a[2] }, color);
                DrawColoredPolygon(new[] { a[0], a[2], a[3] }, color);
            }
            Fill(Arrow(1.42f), MapSigns.Ink);
            Fill(Arrow(1.16f), Colors.White);
            Fill(Arrow(.86f), MapSigns.Red);
        }

        private void Compass(Vector2 c, Font font)
        {
            DrawCircle(c, 25f, new Color(MapSigns.Ink, .8f), true, -1f, true);
            DrawArc(c, 25f, 0f, Tau, 48, new Color(MapSigns.Gold, .8f), 1.5f, true);
            DrawColoredPolygon(new[] { c + new Vector2(0, -8), c + new Vector2(5, 8), c + new Vector2(-5, 8) }, MapSigns.Red);
            string north = Lang.T("North")[..1];
            DrawString(font, c + new Vector2(-font.GetStringSize(north, HorizontalAlignment.Left, -1, 13).X / 2f, -11f), north, HorizontalAlignment.Left, -1, 13, MapSigns.Gold);
        }

        private void Rule(Vector2 at, Font font)
        {
            float metres = 200f;
            foreach (float m in new[] { 100f, 50f, 25f }) if (metres * View.Scale_ > 190f) metres = m;
            float w = metres * View.Scale_;
            DrawRect(new Rect2(at - new Vector2(10, 22), new Vector2(w + 20f, 32f)), new Color(MapSigns.Ink, .72f));
            DrawPolyline(new[] { at + new Vector2(0, -5), at, at + new Vector2(w, 0), at + new Vector2(w, -5) }, MapSigns.Gold, 1.6f);
            DrawString(font, at + new Vector2(0, -7f), Lang.T("{0} m", (int)metres), HorizontalAlignment.Center, w, 13, MapSigns.Gold);
        }

        private static readonly (Land.Region Region, float X, float Z)[] Regions =
        {
            (Land.Region.HomeMeadows, 556, 742), (Land.Region.HighCliffs, 238, 612), (Land.Region.GreyMoor, 300, 330), (Land.Region.ForgePeaks, 560, 130),
            (Land.Region.Rootwood, 1000, 210), (Land.Region.MillWater, 880, 520), (Land.Region.SaltCoast, 1010, 690), (Land.Region.Sink, 572, 520),
        };

        /// <summary>Somebody has been near the middle of a region.</summary>
        private static bool Visited(float x, float z)
        {
            int i = (int)((x + Chronicle.Margin) / Chronicle.Cell), j = (int)((z + Chronicle.Margin) / Chronicle.Cell);
            for (int b = -3; b <= 3; b++)
                for (int a = -3; a <= 3; a++) if (Chronicle.Walked[(j + b) * Chronicle.Columns + i + a]) return true;
            return false;
        }
    }

    // For the tests.
    public string ChosenId => Chosen?.Id ?? "";
    public int Shown => _places.Length;
    public Vector2 HereOnLand => Here ?? Vector2.Inf;
    public float ZoomNow => _zoom;
    public Vector2 Middle => _middle;
    public void Closer(float by) => Zoom(by);
    public Vector2 ToView(Vector2 metres) => OnView(metres);
}
