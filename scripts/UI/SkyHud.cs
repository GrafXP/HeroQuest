using Godot;
using HeroQuest.Core;
using HeroQuest.Player;
using HeroQuest.World;
using HeroQuest.World.Island;

namespace HeroQuest.UI;

/// <summary>
/// A small dial with the way of the sun, or of the moon at night. Below it all that concerns the place the hero
/// stands at: what the use key does here, and short remarks.
/// </summary>
public partial class SkyHud : Control
{
    private static readonly Color Ink = new("172435"), Gold = new("ffe2a1"), Pale = new("cfe3ff"), Dusk = new("ff9a5c");
    private PlayerController _player;
    private float _offer, _remark, _news;
    private Atlas.Place _found;
    private const float NewsTime = 6f;
    private string _prompt = "";

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    /// <summary>A menu over the picture: no hint shines through from below.</summary>
    public override void _Notification(int what)
    {
        if (what != NotificationPaused) return;
        (_offer, _remark) = (0f, 0f);
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _player ??= GetTree().GetFirstNodeInGroup(Core.Groups.Player) as PlayerController;
        if (_player == null) return;
        float dt = (float)(delta / Mathf.Max(Engine.TimeScale, .01));
        if (_player.Offered != null) _prompt = Lang.T(_player.Offered.Prompt);
        _offer = Mathf.MoveToward(_offer, _player.Offered != null ? 1f : 0f, dt * 6f);
        _remark = Hud.Helping ? 0f : Mathf.MoveToward(_remark, _player.RemarkTime > .35f ? 1f : 0f, dt * 3.5f);
        _news = Mathf.Max(0f, _news - dt);
        // One after the other. If there are many, each of them has less time.
        if (_news <= (Chronicle.News.Count > 0 ? NewsTime * .55f : 0f) && !Hud.Helping && Chronicle.News.TryDequeue(out string id) && Atlas.Of(id) is { } place)
        {
            (_found, _news) = (place, NewsTime);
            Audio.Sfx.Ui("page_turn");
        }
        QueueRedraw();
    }

    /// <summary>Below the dial: what has just been put on the map.</summary>
    private void News(Font font, Vector2 corner)
    {
        float a = Mathf.Min(1f, (NewsTime - _news) * 4f) * Mathf.Min(1f, _news * 2f);
        string name = Lang.T(_found.Name), more = Lang.K("new on the map   {map}");
        float w = 70f + Mathf.Max(font.GetStringSize(name, HorizontalAlignment.Left, -1, 18).X, font.GetStringSize(more, HorizontalAlignment.Left, -1, 14).X) + 18f;
        var r = new Rect2(corner.X - w + 24f * (1f - a), corner.Y, w, 54f);
        DrawRect(r, new Color(Ink, .84f * a));
        DrawLine(new Vector2(r.End.X, r.Position.Y), r.End, new Color(Gold, a), 2.5f);
        MapSigns.Draw(this, _found, r.Position + new Vector2(34f, 27f), 15f, a);
        DrawString(font, r.Position + new Vector2(68f, 24f), name, HorizontalAlignment.Left, -1, 18, new Color(Gold, a));
        DrawString(font, r.Position + new Vector2(68f, 43f), more, HorizontalAlignment.Left, -1, 14, new Color(.93f, .98f, .95f, .75f * a));
    }

    public override void _Draw()
    {
        if (_player == null) return;
        var size = GetViewportRect().Size;
        var font = ThemeDB.FallbackFont;
        if (DayNight.Of(this) is { } clock) Dial(new Vector2(size.X - 74f, 66f), clock);
        if (_news > 0f && _found != null && !Hud.Helping) News(font, new Vector2(size.X - 30f, 92f));
        if (_offer > .01f)
        {
            string key_ = Keys.Of(GameInput.Use);
            float w = font.GetStringSize(_prompt, HorizontalAlignment.Left, -1, 19).X + 74f;
            var r = new Rect2(size.X / 2f - w / 2f, size.Y * .7f + 8f * (1f - _offer), w, 38f);
            DrawRect(r, new Color(Ink, .82f * _offer));
            DrawLine(r.Position, r.Position + Vector2.Right * w, new Color(Gold, .8f * _offer), 1.5f, true);
            var key = r.Position + new Vector2(25f, 19f);
            Diamond(key, 15f, new Color(Gold, _offer));
            Diamond(key, 13f, new Color(Ink, _offer));
            DrawString(font, key + new Vector2(-5.5f, 6f), key_, HorizontalAlignment.Left, -1, 16, new Color(Gold, _offer));
            DrawString(font, r.Position + new Vector2(52f, 26f), _prompt, HorizontalAlignment.Left, -1, 19, new Color(Gold, _offer));
        }
        if (_player.Hint != "")
        {
            string hint = Lang.K(_player.Hint);
            float w = font.GetStringSize(hint, HorizontalAlignment.Left, -1, 17).X + 44f;
            var r = new Rect2(size.X / 2f - w / 2f, size.Y - 58f, w, 34f);
            DrawRect(r, new Color(Ink, .72f));
            DrawLine(r.Position, r.Position + Vector2.Right * w, new Color(Gold, .6f), 1.5f, true);
            DrawString(font, r.Position + new Vector2(22f, 23f), hint, HorizontalAlignment.Left, -1, 17, new Color(Gold, .95f));
        }
        if (_remark > .01f)
        {
            float y = size.Y * .78f;
            DrawString(font, new Vector2(1.5f, y + 1.5f), _player.Remarked, HorizontalAlignment.Center, size.X, 20, new Color(0, 0, 0, .7f * _remark));
            DrawString(font, new Vector2(0, y), _player.Remarked, HorizontalAlignment.Center, size.X, 20, new Color(.93f, .98f, .95f, _remark));
        }
    }

    private void Dial(Vector2 c, DayNight clock)
    {
        const float r = 34f;
        bool night = clock.Night;
        float span = night ? Mathf.PosMod(clock.Hour - DayNight.Sunset, 24f) / (24f - DayNight.Sunset + DayNight.Sunrise)
            : (clock.Hour - DayNight.Sunrise) / (DayNight.Sunset - DayNight.Sunrise);
        var tone = night ? Pale : Gold.Lerp(Dusk, clock.Glow);
        // The sky as a half disc, with the ground below it.
        var dome = new Vector2[26];
        for (int i = 0; i < 26; i++) dome[i] = c + Vector2.Left.Rotated(i / 25f * Mathf.Pi) * r;
        DrawColoredPolygon(dome, new Color(night ? new Color("0d1730") : Ink, .72f));
        DrawArc(c, r, Mathf.Pi, Mathf.Tau, 36, new Color(tone, .55f), 1.5f, true);
        DrawLine(c + Vector2.Left * (r + 12f), c + Vector2.Right * (r + 12f), new Color(Gold, .85f), 2f, true);
        // Noon, or midnight, at the top; the last hours of light are marked.
        for (int i = 1; i < 4; i++)
        {
            var d = Vector2.Left.Rotated(i / 4f * Mathf.Pi);
            DrawLine(c + d * (r - 5f), c + d * r, new Color(tone, .6f), 1.5f, true);
        }
        var p = c + Vector2.Left.Rotated(span * Mathf.Pi) * (r - 11f);
        if (night)
        {
            DrawCircle(p, 7f, Pale);
            DrawCircle(p + new Vector2(3.4f, -1.8f), 6f, new Color("0d1730"));
            foreach (var (x, y) in new[] { (-14f, -19f), (9f, -24f), (17f, -8f), (-3f, -11f) })
                if (p.DistanceTo(c + new Vector2(x, y)) > 11f) Diamond(c + new Vector2(x, y), 1.8f, new Color(Pale, .8f));
        }
        else
        {
            for (int i = 0; i < 8; i++)
            {
                var d = Vector2.Right.Rotated(i * Mathf.Pi / 4f);
                DrawLine(p + d * 7.5f, p + d * 10.5f, new Color(tone, .9f), 1.5f, true);
            }
            DrawCircle(p, 5.5f, tone);
        }
    }

    private void Diamond(Vector2 c, float r, Color color) =>
        DrawColoredPolygon(new[] { c + Vector2.Up * r, c + Vector2.Right * r * .79f, c + Vector2.Down * r, c + Vector2.Left * r * .79f }, color);
}
