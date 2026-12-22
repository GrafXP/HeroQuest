using Godot;
using HeroQuest.Combat;
using HeroQuest.Player;

namespace HeroQuest.UI;

/// <summary>
/// Weapon interface: the medallion with the current weapon, the first-person bow sight and the
/// crosshair for throws. The bow sight marks where the arrow will really land (Arrow.Trace),
/// how far that is and what stands there.
/// </summary>
public partial class ArmsHud : Control
{
    private static readonly Color Ink = new("172435"), Gold = new("ffe2a1"), Jade = new("60f5d2"), Red = new("ff5d56"), Pale = new(.93f, .98f, .95f);

    private PlayerController _player;
    private float _time, _strip, _sight, _throw, _marker, _hint = 7f, _full;
    private int _changes = -1, _hits;
    private bool _critical;
    private Arrow.Impact _impact;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    public override void _Process(double delta)
    {
        _player ??= GetTree().GetFirstNodeInGroup("player") as PlayerController;
        if (_player == null) return;
        float dt = (float)(delta / Mathf.Max(Engine.TimeScale, .01));
        _time += dt;
        bool aiming = _player.Current == PlayerController.State.Aim;
        _sight = Mathf.MoveToward(_sight, aiming && _player.FirstPersonAmount > .6f ? 1f : 0f, dt * 6f);
        _throw = Mathf.MoveToward(_throw, _player.AimingThrow ? 1f : 0f, dt * 7f);
        if (_changes != _player.WeaponChanges)
        {
            _strip = _changes < 0 ? 0f : 2.2f;
            _changes = _player.WeaponChanges;
        }
        _strip = Mathf.Max(0f, _strip - dt);
        if (_hits != _player.RangedHits)
        {
            (_hits, _critical, _marker) = (_player.RangedHits, _player.LastHitCritical, 1f);
        }
        _marker = Mathf.MoveToward(_marker, 0f, dt * 2.4f);
        _full = _player.DrawAmount >= .98f ? Mathf.Min(1f, _full + dt * 6f) : 0f;
        if (_sight > 0f)
        {
            _hint -= dt;
            var (origin, velocity) = _player.ArrowLaunch(Mathf.Max(.22f, _player.DrawAmount));
            _impact = Arrow.Trace(_player, origin, velocity);
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_player == null || _player.Current == PlayerController.State.Viewer) return;
        var size = GetViewportRect().Size;
        var font = ThemeDB.FallbackFont;
        var camera = GetViewport().GetCamera3D();
        if (_sight > .01f && camera != null) DrawSight(font, size, camera);
        else if (_throw > .01f) DrawThrow(font, size);
        if (_marker > .01f) DrawHitMarker(font, size / 2f);
        DrawMedallion(font, size);
    }

    // ---- bow sight -------------------------------------------------------------------------
    private void DrawSight(Font font, Vector2 size, Camera3D camera)
    {
        float a = _sight, draw = _player.DrawAmount;
        var c = size / 2f;
        DrawVignette(size, a * (.62f + .2f * draw));

        bool foe = _impact.Target is ILockable { CanLock: true }, weak = foe && Hittables.IsWeakSpot(_impact.Target, _impact.Point);
        var tone = weak ? Gold : foe ? Red : Pale;
        // The ring closes around the point of aim as the string comes back.
        float r = Mathf.Lerp(54f, 19f, Mathf.SmoothStep(0f, 1f, draw)) + 1.2f * Mathf.Sin(_time * 24f) * _full;
        for (int i = 0; i < 4; i++)
        {
            float at = i * Mathf.Pi / 2f + Mathf.Pi / 4f;
            DrawArc(c, r, at - .5f, at + .5f, 16, new Color(Ink, .7f * a), 5f, true);
            DrawArc(c, r, at - .5f, at + .5f, 16, new Color(tone, a), 2f, true);
            var d = Vector2.Right.Rotated(i * Mathf.Pi / 2f);
            var p = c + d * (r + 5f);
            var n = d.Orthogonal() * 4.5f;
            DrawColoredPolygon(new[] { p, p + d * 10f + n, p + d * 10f - n }, new Color(_full > 0f ? Gold : Jade, a));
        }
        DrawCircle(c, 2.6f, new Color(Ink, .8f * a));
        DrawCircle(c, 1.5f, new Color(Pale, a));

        // Power along the lower arc, with notches where the damage goes up.
        const float from = Mathf.Pi * .72f, to = Mathf.Pi * .28f;
        DrawArc(c, 78f, to, from, 40, new Color(Ink, .72f * a), 8f, true);
        if (draw > .01f) DrawArc(c, 78f, from, Mathf.Lerp(from, to, draw), 40, new Color(_full > 0f ? Gold : Jade, a), 4f, true);
        foreach (float notch in new[] { .5f, .98f })
        {
            var d = Vector2.Right.Rotated(Mathf.Lerp(from, to, notch));
            DrawLine(c + d * 72f, c + d * 85f, new Color(Gold, a), 2f, true);
        }

        DrawImpact(font, c, camera, tone, a);
        if (foe) DrawTarget(font, c, weak, a);
        DrawQuiver(font, size, a);
        DrawZoom(size, a);
        if (_hint > 0f)
            Centered(font, size.Y - 26f, "Hold attack to draw, release to loose      Wheel zooms      Let go of block to lower the bow", 15, new Color(Pale, .8f * a * Mathf.Min(1f, _hint)), size.X);
    }

    /// <summary>The true point of impact, with a plumb line down from the point of aim.</summary>
    private void DrawImpact(Font font, Vector2 c, Camera3D camera, Color tone, float a)
    {
        float distance = _impact.Point.DistanceTo(camera.GlobalPosition);
        var p = c;
        if (_impact.Hit && !camera.IsPositionBehind(_impact.Point))
        {
            p = camera.UnprojectPosition(_impact.Point);
            float drop = p.DistanceTo(c);
            for (float d = 6f; d < drop - 6f; d += 7f) DrawCircle(c.Lerp(p, d / drop), 1.2f, new Color(tone, .75f * a));
            Diamond(p, 8f, new Color(Ink, .75f * a));
            Diamond(p, 5.5f, new Color(tone, a));
            Diamond(p, 2.2f, new Color(Colors.White, a));
        }
        string range = _impact.Hit ? $"{distance:0} m" : "out of range";
        Shadowed(font, c + new Vector2(96f, 6f), range, 17, new Color(tone, a));
        DrawLine(c + new Vector2(80f, 0f), c + new Vector2(91f, 0f), new Color(tone, .8f * a), 1.5f, true);
    }

    private void DrawTarget(Font font, Vector2 c, bool weak, float a)
    {
        float y = c.Y - 104f;
        string name = NameOf(_impact.Target);
        Centered(font, y, name, 18, new Color(Gold, a), c.X * 2f);
        if (_impact.Target is IHasHealth { Health: > 0 } h)
        {
            var bar = new Rect2(c.X - 60f, y + 8f, 120f, 5f);
            DrawRect(bar.Grow(3f), new Color(Ink, .85f * a));
            DrawRect(new Rect2(bar.Position, new Vector2(120f * h.Health / h.MaxHealth, 5f)), new Color(Red, a));
        }
        if (weak) Centered(font, y + 31f, "weak spot", 14, new Color(Gold, a * (.7f + .3f * Mathf.Sin(_time * 9f))), c.X * 2f);
    }

    private static string NameOf(IHittable target) => target switch
    {
        TrainingDummy => "Training Dummy",
        Dungeon.Boss boss => boss.FullName,
        INamed named => named.Label,
        _ => target.GetType().Name,
    };

    private void DrawQuiver(Font font, Vector2 size, float a)
    {
        var at = new Vector2(size.X / 2f - 118f, size.Y - 92f);
        int shown = Mathf.Min(12, _player.Arrows);
        for (int i = 0; i < 12; i++)
        {
            bool full = i < shown;
            var p = at + Vector2.Right * i * 15f;
            var shaft = new Color(full ? Gold : Ink, a * (full ? 1f : .55f));
            DrawLine(p, p + new Vector2(0, 26f), shaft, 2f, true);
            DrawColoredPolygon(new[] { p + new Vector2(-3.5f, 3f), p + new Vector2(0, -5f), p + new Vector2(3.5f, 3f) }, full ? new Color(Pale, a) : shaft);
            DrawLine(p + new Vector2(-3f, 26f), p + new Vector2(0, 19f), new Color(full ? Red : Ink, a), 2f, true);
            DrawLine(p + new Vector2(3f, 26f), p + new Vector2(0, 19f), new Color(full ? Red : Ink, a), 2f, true);
        }
        Shadowed(font, at + new Vector2(188f, 21f), _player.Arrows == 0 ? "empty" : $"× {_player.Arrows}", 20, new Color(_player.Arrows == 0 ? Red : Gold, a));
    }

    private void DrawZoom(Vector2 size, float a)
    {
        var top = new Vector2(size.X / 2f + 210f, size.Y / 2f - 60f);
        DrawLine(top, top + Vector2.Down * 120f, new Color(Pale, .35f * a), 1.5f, true);
        for (int i = 0; i <= 4; i++) DrawLine(top + new Vector2(-4f, i * 30f), top + new Vector2(4f, i * 30f), new Color(Pale, .5f * a), 1.5f, true);
        Diamond(top + Vector2.Down * 120f * (1f - _player.AimZoom), 7f, new Color(Gold, a));
    }

    private void DrawVignette(Vector2 size, float alpha)
    {
        // A soft-edged oval opening.
        const int steps = 48;
        var c = size / 2f;
        Color clear = new(.01f, .03f, .05f, 0f), dark = new(.01f, .03f, .05f, alpha);
        for (int i = 0; i < steps; i++)
        {
            Vector2 u = Vector2.Right.Rotated(i * Mathf.Tau / steps), v = Vector2.Right.Rotated((i + 1) * Mathf.Tau / steps);
            Vector2 near = size * .43f, far = size * .82f;
            DrawPolygon(new[] { c + u * near, c + v * near, c + v * far, c + u * far }, new[] { clear, clear, dark, dark });
        }
    }

    // ---- throwing --------------------------------------------------------------------------
    private void DrawThrow(Font font, Vector2 size)
    {
        var c = size / 2f;
        float a = _throw, spin = _time * 3.4f, r = Mathf.Lerp(40f, 17f, Mathf.SmoothStep(0f, 1f, a));
        for (int i = 0; i < 3; i++)
        {
            float at = spin + i * Mathf.Tau / 3f;
            DrawArc(c, r, at, at + 1.25f, 16, new Color(Ink, .75f * a), 5f, true);
            DrawArc(c, r, at, at + 1.25f, 16, new Color(Gold, a), 2f, true);
            Diamond(c + Vector2.Right.Rotated(at + 1.25f) * r, 4.5f, new Color(Jade, a));
        }
        DrawCircle(c, 2.4f, new Color(Pale, a));
        float distance = _player.ThrowTarget().DistanceTo(_player.GlobalPosition);
        Shadowed(font, c + new Vector2(30f, 6f), $"{distance:0} m", 16, new Color(Pale, a));
        Centered(font, c.Y + 62f, "release to throw", 14, new Color(Pale, .7f * a), size.X);
    }

    private void DrawHitMarker(Font font, Vector2 c)
    {
        float a = _marker, gap = 9f + 7f * (1f - a), length = _critical ? 13f : 9f;
        var color = new Color(_critical ? Gold : Colors.White, a);
        for (int i = 0; i < 4; i++)
        {
            var d = Vector2.Right.Rotated(Mathf.Pi / 4f + i * Mathf.Pi / 2f);
            DrawLine(c + d * gap, c + d * (gap + length), new Color(Ink, .8f * a), 5f, true);
            DrawLine(c + d * gap, c + d * (gap + length), color, 2.5f, true);
        }
        if (_critical) Centered(font, c.Y - 44f, "WEAK SPOT", 17, color, c.X * 2f);
    }

    // ---- medallion -------------------------------------------------------------------------
    private void DrawMedallion(Font font, Vector2 size)
    {
        var c = new Vector2(size.X - 74f, size.Y - 132f);
        bool ready = _player.Drawn && !_player.WeaponAway;
        Diamond(c, 46f, new Color(Gold, .92f));
        Diamond(c, 43f, Ink);
        Icon(_player.Weapon.Id, c, 1f, _player.WeaponAway ? new Color(Pale, .22f) : ready ? Pale : new Color(Pale, .5f));
        if (_player.WeaponAway)
            DrawArc(c, 20f, _time * 5f, _time * 5f + 4.2f, 28, Jade, 2.5f, true);
        string state = _player.WeaponAway ? "G  call back" : ready ? _player.Weapon.Name : "sheathed";
        float width = font.GetStringSize(state, HorizontalAlignment.Left, -1, 14).X;
        Shadowed(font, new Vector2(Mathf.Min(c.X - width / 2f, size.X - width - 12f), c.Y + 62f), state, 14, new Color(Gold, ready ? .95f : .7f));
        if (_player.Weapon.Id == WeaponId.Bow)
            Shadowed(font, c + new Vector2(12f, 30f), _player.Arrows.ToString(), 17, _player.Arrows == 0 ? Red : Gold);
        if (_strip <= 0f) return;
        float a = Mathf.Min(1f, _strip * 2.5f);
        for (int i = 0; i < Arsenal.All.Length; i++)
        {
            bool chosen = Arsenal.All[i].Id == _player.Weapon.Id;
            var p = c + new Vector2(-96f - (Arsenal.All.Length - 1 - i) * 58f, 0f);
            Diamond(p, chosen ? 31f : 25f, new Color(chosen ? Gold : Pale, (chosen ? .95f : .35f) * a));
            Diamond(p, chosen ? 28.5f : 23.5f, new Color(Ink, .92f * a));
            Icon(Arsenal.All[i].Id, p, chosen ? .66f : .52f, new Color(chosen ? Pale : Gold, (chosen ? 1f : .6f) * a));
            Shadowed(font, p + new Vector2(-4f, 45f), (i + 1).ToString(), 13, new Color(Gold, .8f * a));
        }
    }

    /// <summary>Weapon glyphs, pointing up and to the right.</summary>
    private void Icon(WeaponId id, Vector2 c, float s, Color color)
    {
        Vector2 P(float x, float y) => c + new Vector2(x, y).Rotated(Mathf.Pi / 4f) * s;   // y up the weapon is negative
        void Line(float x0, float y0, float x1, float y1, float w) => DrawLine(P(x0, y0), P(x1, y1), color, w * s, true);
        void Shape(params Vector2[] points)
        {
            for (int i = 0; i < points.Length; i++) points[i] = P(points[i].X, points[i].Y);
            DrawColoredPolygon(points, color);
        }
        switch (id)
        {
            case WeaponId.Sword:
                Shape(new(-3, 8), new(-3, -18), new(0, -25), new(3, -18), new(3, 8));
                Line(-9, 10, 9, 10, 4);
                Line(0, 10, 0, 21, 4);
                break;
            case WeaponId.Greatsword:
                Shape(new(-6, 7), new(-6.5f, -20), new(0, -31), new(6.5f, -20), new(6, 7));
                Line(-13, 9, 13, 9, 5);
                Line(0, 9, 0, 28, 5);
                break;
            case WeaponId.Spear:
                Line(0, 30, 0, -18, 3);
                Shape(new(0, -34), new(6, -21), new(0, -15), new(-6, -21));
                Line(-5, -11, 5, -11, 3);
                break;
            case WeaponId.Axe:
                Line(0, 26, 0, -22, 4);
                Shape(new(-2, -20), new(-11, -25), new(-19, -14), new(-17, -3), new(-10, -7), new(-2, -9));
                Shape(new(2, -18), new(11, -14), new(2, -10));
                break;
            case WeaponId.Bow:
                var arc = new Vector2[13];
                for (int i = 0; i < 13; i++)
                {
                    float t = i / 12f * 2f - 1f;
                    arc[i] = P(-13f + 17f * t * t, t * 29f);
                }
                DrawPolyline(arc, color, 4f * s, true);
                DrawLine(arc[0], arc[12], new Color(color, color.A * .8f), 1.5f * s, true);
                Line(-20, 0, 16, 0, 2.5f);
                Shape(new(-27, 0), new(-18, -4), new(-18, 4));
                break;
        }
    }

    private void Diamond(Vector2 c, float r, Color color) =>
        DrawColoredPolygon(new[] { c + Vector2.Up * r, c + Vector2.Right * r * .79f, c + Vector2.Down * r, c + Vector2.Left * r * .79f }, color);

    private void Shadowed(Font font, Vector2 at, string text, int size, Color color)
    {
        DrawString(font, at + Vector2.One * 1.5f, text, HorizontalAlignment.Left, -1, size, new Color(0, 0, 0, .7f * color.A));
        DrawString(font, at, text, HorizontalAlignment.Left, -1, size, color);
    }

    private void Centered(Font font, float y, string text, int size, Color color, float width)
    {
        DrawString(font, new Vector2(1.5f, y + 1.5f), text, HorizontalAlignment.Center, width, size, new Color(0, 0, 0, .7f * color.A));
        DrawString(font, new Vector2(0, y), text, HorizontalAlignment.Center, width, size, color);
    }
}
