using System.Linq;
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
    /// <summary>The list of the keys lies over the picture.</summary>
    public static bool Helping { get; private set; }
    private float _staminaAlpha;
    private float _fps;
    private float _prompt = 14f;
    private static readonly Color Ink = new("172435"), Gold = new("ffe2a1"), Jade = new("60f5d2");
    private float _fade;
    private float _spin;

    // [texts]
    private static readonly (string Keys, string Does)[] Help =
    {
        ("WASD / Left stick", "Move"),
        ("Mouse / Right stick", "Camera (wheel: zoom)"),
        ("Shift / RB / L3", "Sprint (uses stamina)"),
        ("Alt / Caps Lock", "Walk"),
        ("Space / A", "Jump"),
        ("Ctrl / B", "Roll (again: chain, late in a fall: soft landing)"),
        ("C / L3", "Crouch (sneak, fits 1.3 m gaps)"),
        ("E / Tab / R3", "Lock on (flick mouse or stick: switch)"),
        ("LMB / F / X / RT", "Attack (3 x: combo)"),
        ("Hold LMB", "Charge, release: spin"),
        ("LMB in the air", "Jump attack (slams the ground)"),
        ("RMB / Q / LB", "Shield block (bow: aim in first person)"),
        ("1-5, T / D-pad", "Choose a weapon"),
        ("V / Hold D-pad down", "Sheathe or draw"),
        ("G / D-pad up", "Throw (hold: aim), again: call back"),
        ("Bow: hold LMB / RT", "Draw, release: shoot (wheel: zoom)"),
        ("B / D-pad down", "Torch (hold block: stretch it out)"),
        ("R / Y", "Use: take, lift, push, open, rest"),
        ("X / Y", "Eat what is at hand"),
        ("I / Back", "Satchel"),
        ("M / Back, L3", "Map"),
        ("J", "Log: everything you have read"),
        ("Walk into steep rock", "Climb (Space: leap, with back: kick off, Ctrl: let go)"),
        ("Deep water", "Swim (Shift: faster, Space: leap out)"),
        ("Space in the air", "Open or close the glider"),
        ("LMB while gliding", "Drop into a plunging strike"),
        ("H", "Simulate getting hit"),
        ("F2", "Animation viewer (Z / X: switch clip)"),
        ("F3 / F4", "Slow motion / respawn"),
        ("F5", "Save the journey"),
        ("F1", "Close this guide"),
        ("Esc / Start", "Pause, main menu"),
    };
    // [/texts]

    public override void _Ready()
    {
        Helping = false;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(new ArmsHud { Name = "ArmsHud" });
        AddChild(new SkyHud { Name = "SkyHud" });
        AddChild(new PouchHud { Name = "PouchHud" });
        AddChild(new SatchelMenu { Name = "Satchel" });
        AddChild(new TravelBook { Name = "TravelBook" });
        AddChild(new PauseMenu { Name = "PauseMenu" });
    }

    public override void _Process(double delta)
    {
        _player ??= GetTree().GetFirstNodeInGroup(Core.Groups.Player) as PlayerController;
        if (Input.IsActionJustPressed(GameInput.ToggleHelp))
        {
            Helping = !Helping;
            foreach (Node3D sign in GetTree().GetNodesInGroup("course_sign"))
                sign.Visible = Helping;
            foreach (Node node in GetTree().CurrentScene.FindChildren("*", "CSGPrimitive3D", true, false))
            {
                var material = node switch
                {
                    CsgBox3D b => b.Material,
                    CsgCylinder3D c => c.Material,
                    CsgSphere3D s => s.Material,
                    _ => null
                };
                if (material is ShaderMaterial m) m.SetShaderParameter("survey", Helping);
            }
        }
        if (Input.IsActionJustPressed(GameInput.SlowMo))
            Engine.TimeScale = Engine.TimeScale < 0.99 ? 1.0 : 0.25;
        float real = (float)(delta / Mathf.Max(Engine.TimeScale, 0.01));
        _fps = Mathf.Lerp(_fps, 1f / Mathf.Max(real, 1e-4f), 0.05f);
        if (_player != null)
        {
            bool show = _player.Stamina < _player.MaxStamina - 0.01f || _player.Sprinting;
            _staminaAlpha = Mathf.MoveToward(_staminaAlpha, show ? 1f : 0f, real * 3f);
            _fade = _player.DeathFade > _fade ? _player.DeathFade : Mathf.MoveToward(_fade, 0f, real * 1.5f);
            _prompt -= real;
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

        if (_prompt > 0 && !Helping && _player.Current == PlayerController.State.Move)
        {
            float alpha = Mathf.Min(1, _prompt);
            var pos = new Vector2(size.X - 190, size.Y - 58);
            DrawRect(new Rect2(pos, 160, 32), new Color(Ink, .72f * alpha));
            DrawString(font, pos + new Vector2(14, 22), Lang.T("F1    Field guide"), HorizontalAlignment.Left, -1, 16, new Color(Gold, alpha));
        }
        if (camera != null)
        {
            DrawHealthBars(camera);
            if (_player.LockTarget is ILockable locked && !camera.IsPositionBehind(locked.LockPoint))
                DrawReticle(camera.UnprojectPosition(locked.LockPoint));
        }

        DrawHearts(new Vector2(48, 47));
        var wheel = _player.Current switch
        {
            PlayerController.State.Climb or PlayerController.State.ClimbJump or PlayerController.State.Mantle
                => new Vector2(152, 36),
            PlayerController.State.Glide => new Vector2(133, 78),
            _ => new Vector2(105, -38)
        };
        DrawStamina(size * .5f + wheel);
        if (_player.Current == PlayerController.State.Charge)
            DrawCharge(size * 0.5f + new Vector2(0, -150));

        if (_player.Current == PlayerController.State.Viewer)
        {
            var a = _player.Animator;
            string banner = Lang.T("ANIMATION VIEWER   {0}   ({1}/{2})   {3:0.00}s / {4:0.00}s     Z / X switch   F2 exit", _player.ViewerClip, _player.ViewerIndex + 1, a.Clips.Length, a.Position, a.Length);
            DrawPanel(new Rect2(size.X * 0.5f - 380, 16, 760, 34));
            Text(font, new Vector2(size.X * 0.5f - 365, 39), banner, 17, new Color(1f, 0.9f, 0.55f));
        }

        // debug readout
        if (Helping)
        {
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

        }
        if (_fade > 0.001f)
        {
            DrawRect(new Rect2(Vector2.Zero, size), new Color(0, 0, 0, _fade));
            if (_player.Current == PlayerController.State.Dead)
                DrawString(font, new Vector2(0, size.Y * 0.5f), Lang.T("You fell..."), HorizontalAlignment.Center, size.X, 36,
                    new Color(1f, 0.9f, 0.8f, _fade));
        }

        if (Helping)
        {
            // The columns are as wide as the longest texts in them, whatever the language.
            float Wide(string text) => font.GetStringSize(Lang.T(text), HorizontalAlignment.Left, -1, 14).X;
            float left = Help.Max(l => Wide(l.Keys)) + 18f, w = left + Help.Max(l => Wide(l.Does)) + 26f, h = Help.Length * 19 + 34;
            var r = new Rect2(size.X - w - 16, 16, w, h);
            DrawPanel(r);
            Text(font, r.Position + new Vector2(12, 22), Lang.T("CONTROLS"), 15, new Color(1f, 0.85f, 0.4f));
            float hy = r.Position.Y + 44;
            foreach (var (keys, does) in Help)
            {
                Text(font, new Vector2(r.Position.X + 12, hy), Lang.T(keys), 14, Gold);
                Text(font, new Vector2(r.Position.X + 12 + left, hy), Lang.T(does), 14, Colors.White);
                hy += 19;
            }
        }
    }

    private void Diamond(Vector2 c, float r, Color col)
    {
        DrawColoredPolygon(new[] { c + Vector2.Up * r, c + Vector2.Right * r * .79f, c + Vector2.Down * r, c + Vector2.Left * r * .79f }, col);
    }

    private void DrawReticle(Vector2 c)
    {
        float r = 28f + 2.2f * Mathf.Sin(_spin * 2.5f);
        foreach (int sign in new[] { -1, 1 })
        {
            float center = sign > 0 ? 0 : Mathf.Pi;
            DrawArc(c, r, center - .74f, center + .74f, 24, new Color(Ink, .84f), 5, true);
            DrawArc(c, r, center - .74f, center + .74f, 24, Gold, 2, true);
            var p = c + Vector2.Right * sign * r;
            Diamond(p, 8, Ink);
            Diamond(p, 5, Gold);
        }
        Diamond(c, 4, Ink);
        Diamond(c, 2.7f, Colors.White);
    }

    private void DrawHealthBars(Camera3D camera)
    {
        foreach (var node in GetTree().GetNodesInGroup(Core.Groups.Lockable))
        {
            if (node is not IHasHealth h || node is not Node3D n || h.Health <= 0 || n.IsInGroup(Core.Groups.Boss))
                continue;
            bool locked = n == _player.LockTarget;
            if (h.Health >= h.MaxHealth && !locked)
                continue;
            var point = h.HealthBarPoint;
            if (camera.IsPositionBehind(point) || point.DistanceTo(camera.GlobalPosition) > 30f)
                continue;
            var c = camera.UnprojectPosition(point);
            const float w = 74f, hgt = 5f;
            var rect = new Rect2(c.X - w / 2, c.Y - hgt / 2, w, hgt);
            DrawRect(rect.Grow(3f), new Color(Ink, .87f));
            DrawLine(rect.Position - Vector2.Down * 2, rect.Position + new Vector2(w, -2), new Color(Gold, .83f), 1);
            if (locked) Diamond(c - new Vector2(46, 0), 4, Gold);
            DrawRect(new Rect2(rect.Position, new Vector2(w * h.Health / h.MaxHealth, hgt)),
                n.IsInGroup(Core.Groups.Enemies) ? new Color(0.95f, 0.35f, 0.25f) : new Color(0.95f, 0.8f, 0.35f));
        }
    }

    private void DrawHearts(Vector2 origin)
    {
        var end = origin + Vector2.Right * (44 + (_player.MaxHearts - 1) * 32);
        var medallion = origin + Vector2.Down * 1;
        var edge = new[]{origin+new Vector2(-22,0), origin+new Vector2(0,-24),
            origin+new Vector2(24,-16),end+new Vector2(12,-16),end+new Vector2(29,0),
            end+new Vector2(12,16),origin+new Vector2(24,16),origin+new Vector2(0,24)};
        DrawColoredPolygon(edge, new Color(Ink, .83f));
        DrawPolyline(new[] { edge[2], edge[3], edge[4], edge[5], edge[6] }, Gold, 1.5f, true);
        Diamond(medallion, 29, Gold);
        Diamond(medallion, 26, Ink);
        Diamond(medallion, 19, Jade);
        Diamond(medallion + Vector2.Down * 2, 13, new Color("137e80"));
        Diamond(medallion - Vector2.Down * 5, 7, Colors.White);
        for (int i = 0; i < _player.MaxHearts; i++)
        {
            var c = origin + new Vector2(44 + i * 32, 0);
            bool full = i < _player.Hearts;
            Heart(c, 12f, full ? Gold : new Color("777379"));
            Heart(c, 10.2f, full ? new Color("ef4245") : Ink);
            if (full)
            {
                DrawColoredPolygon(new[] { c + new Vector2(-8, 2), c + new Vector2(8, 2), c + new Vector2(0, 10) }, new Color("be2943"));
                DrawLine(c + new Vector2(-7, -3), c + new Vector2(-4, -5), new Color("fff1c6"), 2.5f, true);
            }
        }
    }

    private void Heart(Vector2 c, float r, Color color)
    {
        var points = new Vector2[40];
        for (int i = 0; i < points.Length; i++)
        {
            float a = i * Mathf.Tau / points.Length;
            points[i] = c + r * new Vector2(Mathf.Pow(Mathf.Abs(Mathf.Sin(a)), 3) * Mathf.Sign(Mathf.Sin(a)),
                (-13 * Mathf.Cos(a) + 5 * Mathf.Cos(2 * a) + 2 * Mathf.Cos(3 * a) + Mathf.Cos(4 * a) - 2) / 16);
        }
        DrawColoredPolygon(points, color);
    }

    private void DrawStamina(Vector2 c)
    {
        if (_staminaAlpha <= 0.01f)
            return;
        float frac = _player.Stamina / _player.MaxStamina;
        var bg = new Color(0.05f, 0.08f, 0.05f, 0.55f * _staminaAlpha);
        var fg = _player.Exhausted ? new Color(0.95f, 0.35f, 0.2f, _staminaAlpha)
            : frac < 0.3f ? new Color(0.95f, 0.8f, 0.2f, _staminaAlpha)
            : new Color(Jade, _staminaAlpha);
        DrawArc(c, 22, 0, Mathf.Tau, 64, bg, 9f, true);
        DrawArc(c, 28, 0, Mathf.Tau, 64, new Color(Gold, .83f * _staminaAlpha), 1.3f, true);
        Diamond(c + Vector2.Up * 29, 4, new Color(Gold, _staminaAlpha));
        if (frac > 0.001f)
            DrawArc(c, 22, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * frac, 64, fg, 5f, true);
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

    private void DrawPanel(Rect2 r)
    {
        DrawRect(r, new Color(Ink, .89f));
        DrawLine(r.Position, r.Position + Vector2.Right * r.Size.X, Gold, 2);
    }

    private void Text(Font font, Vector2 pos, string s, int fontSize, Color color)
    {
        DrawString(font, pos + new Vector2(1, 1), s, HorizontalAlignment.Left, -1, fontSize, new Color(0, 0, 0, 0.7f));
        DrawString(font, pos, s, HorizontalAlignment.Left, -1, fontSize, color);
    }
}
