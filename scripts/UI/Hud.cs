using Godot;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.UI;

/// <summary>
/// Immediate-mode HUD: hearts, stamina wheel, charge meter, debug readout, controls help and
/// the animation-viewer banner. Also owns the global debug toggles (F1 help, F3 slow motion).
/// </summary>
public partial class Hud : Control
{
    private PlayerController _player;
    private bool _showHelp = true;
    private float _staminaAlpha;
    private float _fps;

    private static readonly string[] Help =
    {
        "WASD / Left stick   Move",
        "Mouse / Right stick Camera   Wheel  Zoom",
        "Shift / RB / L3     Sprint (uses stamina)",
        "Alt / CapsLock      Walk",
        "Space / A           Jump",
        "Ctrl / C / B        Roll",
        "LMB / F / X         Attack (tap x3 = combo)",
        "  hold LMB          Charge -> release = Spin",
        "  LMB in air        Jump attack",
        "RMB / Q / LB        Shield block",
        "H                   Simulate getting hit",
        "F2  Animation viewer (Z / X switch clip)",
        "F3  Slow motion   F4 / R  Respawn",
        "F1  Toggle this help   Esc  Free mouse",
    };

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    public override void _Process(double delta)
    {
        _player ??= GetTree().GetFirstNodeInGroup("player") as PlayerController;
        if (Input.IsActionJustPressed(GameInput.ToggleHelp))
            _showHelp = !_showHelp;
        if (Input.IsActionJustPressed(GameInput.SlowMo))
            Engine.TimeScale = Engine.TimeScale < 0.99 ? 1.0 : 0.25;
        float real = (float)(delta / Mathf.Max(Engine.TimeScale, 0.01));
        _fps = Mathf.Lerp(_fps, 1f / Mathf.Max(real, 1e-4f), 0.05f);
        if (_player != null)
        {
            bool show = _player.Stamina < _player.MaxStamina - 0.01f || _player.Sprinting;
            _staminaAlpha = Mathf.MoveToward(_staminaAlpha, show ? 1f : 0f, real * 3f);
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_player == null)
            return;
        var font = ThemeDB.FallbackFont;
        var size = GetViewportRect().Size;

        DrawHearts(new Vector2(30, 34));
        DrawStamina(size * 0.5f + new Vector2(95, -55));
        if (_player.Current == PlayerController.State.Charge)
            DrawCharge(size * 0.5f + new Vector2(0, -150));

        if (_player.Current == PlayerController.State.Viewer)
        {
            var a = _player.Animator;
            string banner = $"ANIMATION VIEWER   {_player.ViewerClip}   ({_player.ViewerIndex + 1}/{a.Clips.Length})   " +
                            $"{a.Position:0.00}s / {a.Length:0.00}s     Z / X switch   F2 exit";
            DrawPanel(new Rect2(size.X * 0.5f - 380, 16, 760, 34));
            Text(font, new Vector2(size.X * 0.5f - 365, 39), banner, 17, new Color(1f, 0.9f, 0.55f));
        }

        // debug readout
        var p = _player;
        string[] lines =
        {
            $"state  {p.Current}{(p.Current == PlayerController.State.Attack ? $" #{p.ComboIndex + 1}" : "")}",
            $"anim   {p.Animator.Current}  {p.Animator.Position:0.00}/{p.Animator.Length:0.00}s  x{p.Animator.SpeedScale:0.00}",
            $"speed  {p.HorizontalSpeed:0.00} m/s   vy {p.Velocity.Y:0.00}   floor {(p.IsOnFloor() ? "yes" : "no")}",
            $"stamina {p.Stamina:0}{(p.Exhausted ? " (exhausted)" : "")}   hits {p.HitsLanded}",
            $"fps {_fps:0}   time x{Engine.TimeScale:0.00}",
        };
        float y = size.Y - 22 - lines.Length * 20;
        DrawPanel(new Rect2(14, y - 20, 430, lines.Length * 20 + 14));
        foreach (var l in lines)
        {
            Text(font, new Vector2(24, y), l, 15, new Color(0.85f, 0.95f, 1f));
            y += 20;
        }

        if (_showHelp)
        {
            float w = 360, h = Help.Length * 19 + 34;
            var r = new Rect2(size.X - w - 16, 16, w, h);
            DrawPanel(r);
            Text(font, r.Position + new Vector2(12, 22), "CONTROLS", 15, new Color(1f, 0.85f, 0.4f));
            float hy = r.Position.Y + 44;
            foreach (var l in Help)
            {
                Text(font, new Vector2(r.Position.X + 12, hy), l, 14, Colors.White);
                hy += 19;
            }
        }
    }

    private void DrawHearts(Vector2 origin)
    {
        for (int i = 0; i < _player.MaxHearts; i++)
        {
            var c = origin + new Vector2(i * 38, 0);
            bool full = i < _player.Hearts;
            Heart(c + new Vector2(0, 2), 15f, new Color(0, 0, 0, 0.45f));
            Heart(c, 14f, full ? new Color(0.95f, 0.22f, 0.25f) : new Color(0.25f, 0.18f, 0.2f, 0.85f));
            if (full)
                DrawCircle(c + new Vector2(-5, -6), 3f, new Color(1f, 0.75f, 0.75f, 0.9f));
        }
    }

    private void Heart(Vector2 c, float r, Color color)
    {
        DrawCircle(c + new Vector2(-0.48f * r, -0.25f * r), 0.56f * r, color);
        DrawCircle(c + new Vector2(0.48f * r, -0.25f * r), 0.56f * r, color);
        DrawColoredPolygon(new[] { c + new Vector2(-1.02f * r, -0.1f * r), c + new Vector2(1.02f * r, -0.1f * r), c + new Vector2(0, 1.0f * r) }, color);
    }

    private void DrawStamina(Vector2 c)
    {
        if (_staminaAlpha <= 0.01f)
            return;
        float frac = _player.Stamina / _player.MaxStamina;
        var bg = new Color(0.05f, 0.08f, 0.05f, 0.55f * _staminaAlpha);
        var fg = _player.Exhausted ? new Color(0.95f, 0.35f, 0.2f, _staminaAlpha)
            : frac < 0.3f ? new Color(0.95f, 0.8f, 0.2f, _staminaAlpha)
            : new Color(0.45f, 0.95f, 0.35f, _staminaAlpha);
        DrawArc(c, 22, 0, Mathf.Tau, 48, bg, 9f, true);
        if (frac > 0.001f)
            DrawArc(c, 22, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * frac, 48, fg, 7f, true);
    }

    private void DrawCharge(Vector2 c)
    {
        float k = _player.ChargeAmount;
        var col = k >= 1f ? new Color(1f, 0.85f, 0.3f) : new Color(0.8f, 0.9f, 1f, 0.8f);
        DrawArc(c, 18, 0, Mathf.Tau, 40, new Color(0, 0, 0, 0.4f), 6f, true);
        DrawArc(c, 18, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * k, 40, col, 5f, true);
        if (k >= 1f)
            DrawCircle(c, 6f, col);
    }

    private void DrawPanel(Rect2 r) => DrawRect(r, new Color(0.03f, 0.05f, 0.08f, 0.55f));

    private void Text(Font font, Vector2 pos, string s, int fontSize, Color color)
    {
        DrawString(font, pos + new Vector2(1, 1), s, HorizontalAlignment.Left, -1, fontSize, new Color(0, 0, 0, 0.7f));
        DrawString(font, pos, s, HorizontalAlignment.Left, -1, fontSize, color);
    }
}
