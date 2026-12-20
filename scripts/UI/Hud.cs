using Godot;
using HeroQuest.Combat;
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
    private float _bars;
    private float _fade;
    private float _spin;

    private static readonly string[] Help =
    {
        "WASD / Left stick   Move",
        "Mouse / Right stick Camera   Wheel  Zoom",
        "Shift / RB / L3     Sprint (uses stamina)",
        "Alt / CapsLock      Walk",
        "Space / A           Jump",
        "Ctrl / B            Roll (again mid-roll = chain,",
        "                    late in a fall = landing roll)",
        "C / L3              Crouch (sneak, fits 1.3 m gaps)",
        "E / Tab / MMB / R3  Lock on  (flick mouse/stick: switch)",
        "LMB / F / X         Attack (tap x3 = combo)",
        "  hold LMB          Charge -> release = Spin",
        "  LMB in air        Jump attack (slams the ground)",
        "RMB / Q / LB        Shield block",
        "Walk into steep rock  Climb  (Space: climb jump,",
        "                    Space + back: kick off, Ctrl/B: let go)",
        "Space in the air    Open / close the glider",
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
            _fade = _player.DeathFade > _fade ? _player.DeathFade : Mathf.MoveToward(_fade, 0f, real * 1.5f);
            _bars = Mathf.MoveToward(_bars, _player.LockTarget != null ? 1f : 0f, real * 4f);
            _spin += real * 1.6f;
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_player == null)
            return;
        var font = ThemeDB.FallbackFont;
        var size = GetViewportRect().Size;
        var camera = GetViewport().GetCamera3D();

        // Cinematic bars slide in while locked on.
        if (_bars > 0.001f)
        {
            float barH = size.Y * 0.075f * Mathf.Ease(_bars, 0.4f);
            DrawRect(new Rect2(0, 0, size.X, barH), new Color(0, 0, 0, 0.92f));
            DrawRect(new Rect2(0, size.Y - barH, size.X, barH), new Color(0, 0, 0, 0.92f));
        }
        if (camera != null)
        {
            DrawHealthBars(camera);
            if (_player.LockTarget is ILockable locked && !camera.IsPositionBehind(locked.LockPoint))
                DrawReticle(camera.UnprojectPosition(locked.LockPoint));
        }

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
            $"state  {p.Current}{(p.Current == PlayerController.State.Attack ? $" #{p.ComboIndex + 1}" : "")}" +
            $"{(p.Crouched ? "  crouched" : "")}{(p.LockTarget != null ? $"  lock: {p.LockTarget.Name}" : "")}",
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

        if (_fade > 0.001f)
        {
            DrawRect(new Rect2(Vector2.Zero, size), new Color(0, 0, 0, _fade));
            if (_player.Current == PlayerController.State.Dead)
                DrawString(font, new Vector2(0, size.Y * 0.5f), "You fell...", HorizontalAlignment.Center, size.X, 36,
                    new Color(1f, 0.9f, 0.8f, _fade));
        }

        if (_showHelp)
        {
            float w = 420, h = Help.Length * 19 + 34;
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

    private void DrawReticle(Vector2 c)
    {
        var gold = new Color(1f, 0.82f, 0.3f);
        float r = 26f + 3f * Mathf.Sin(_spin * 2.5f);
        for (int i = 0; i < 4; i++)
        {
            float a = _spin + i * Mathf.Pi / 2f;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            var side = new Vector2(-dir.Y, dir.X);
            var tip = c + dir * r;
            Vector2[] tri = { tip, tip + dir * 13f + side * 7f, tip + dir * 13f - side * 7f };
            DrawColoredPolygon(tri, new Color(0, 0, 0, 0.5f));
            DrawColoredPolygon(new[] { tri[0] - dir * 1.5f, tri[1] - dir * 3f, tri[2] - dir * 3f }, gold);
        }
    }

    private void DrawHealthBars(Camera3D camera)
    {
        foreach (var node in GetTree().GetNodesInGroup("lockable"))
        {
            if (node is not IHasHealth h || node is not Node3D n || h.Health <= 0)
                continue;
            bool locked = n == _player.LockTarget;
            if (h.Health >= h.MaxHealth && !locked)
                continue;
            var point = h.HealthBarPoint;
            if (camera.IsPositionBehind(point) || point.DistanceTo(camera.GlobalPosition) > 30f)
                continue;
            var c = camera.UnprojectPosition(point);
            const float w = 64f, hgt = 7f;
            var rect = new Rect2(c.X - w / 2, c.Y - hgt / 2, w, hgt);
            DrawRect(rect.Grow(2f), new Color(0.05f, 0.04f, 0.06f, 0.8f));
            DrawRect(new Rect2(rect.Position, new Vector2(w * h.Health / h.MaxHealth, hgt)),
                n is Gnarl ? new Color(0.95f, 0.35f, 0.25f) : new Color(0.95f, 0.8f, 0.35f));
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
