using System.Collections.Generic;
using Godot;

namespace HeroQuest.Dungeon;

/// <summary>Overlay of the belfry: the hours that can be rung, the ruling one, the sun seals and the long peal.</summary>
public partial class BelfryHud : VaultHud
{
    public BelfryDirector Tower;
    private float _turn;
    private readonly float[] _size = { 1f, 0f, 0f, 0f };

    /// <summary>A ring of light runs over the screen when the hour changes.</summary>
    public void Turn(Hour hour) => _turn = 1f;

    public override void _Process(double delta)
    {
        base._Process(delta);
        float dt = (float)delta;
        _turn = Mathf.MoveToward(_turn, 0f, dt * 1.5f);
        for (int i = 0; i < 4; i++) _size[i] = Mathf.Lerp(_size[i], (Hour)i == Tower.Now ? 1f : 0f, 1f - Mathf.Exp(-8f * dt));
    }

    protected override void DrawEmblems(Vector2 origin)
    {
        if (_turn > 0f)
        {
            var size = GetViewportRect().Size;
            float r = size.X * .75f * (1f - _turn * _turn);
            DrawArc(size / 2f, r, 0, Mathf.Tau, 96, new Color(Tower.Now.Tint(), .5f * _turn), 26f * _turn + 2f, true);
        }
        for (int i = 0; i < 4; i++)
        {
            var hour = (Hour)i;
            var c = origin + Vector2.Right * i * 40f;
            bool known = Tower.Knows(hour);
            float r = 18f + 5f * _size[i];
            Diamond(c, r, new Color(Gold, .9f));
            Diamond(c, r - 2.5f, Ink);
            var tint = known ? hour.Tint() : new Color(Gold, .28f);
            if (known) Diamond(c, r - 5f, new Color(tint, .12f + .34f * _size[i] + .06f * Mathf.Sin(Clock * 3f) * _size[i]));
            Sign(c, hour, 7f + 1.6f * _size[i], known ? tint.Lerp(Colors.White, .45f * _size[i]) : tint);
        }
        var under = origin + new Vector2(0, 40f);
        if (Tower.Seals > 0 && !Tower.PealDone && !Tower.Knows(Hour.Midnight))
            for (int i = 0; i < 2; i++)
                HalfDisc(under + Vector2.Right * (i * 6f + 2f), 10f, i == 0 ? Mathf.Pi / 2f : -Mathf.Pi / 2f, i < Tower.Seals ? Gold : new Color(Gold, .25f));
        if (Tower.Knows(Hour.Midnight) && !Tower.PealDone)
            for (int i = 0; i < 4; i++)
            {
                var c = under + Vector2.Right * i * 40f;
                Diamond(c, 7f, new Color(Gold, .8f));
                Diamond(c, 5f, i < Tower.Rung ? BelfryDirector.LongPeal[i].Tint() : Ink);
            }
    }

    private void HalfDisc(Vector2 c, float r, float from, Color color)
    {
        var points = new List<Vector2>();
        for (int i = 0; i <= 12; i++) points.Add(c + Vector2.FromAngle(from + Mathf.Pi * i / 12f) * r);
        DrawColoredPolygon(points.ToArray(), color);
    }

    /// <summary>The same signs as on the bells: setting, rising and high sun, and the moon.</summary>
    private void Sign(Vector2 c, Hour hour, float r, Color color)
    {
        switch (hour)
        {
            case Hour.Dusk:
                HalfDisc(c + Vector2.Up * 1f, r * .85f, 0f, color);
                DrawLine(c + new Vector2(-r, -2f), c + new Vector2(r, -2f), color, 1.8f, true);
                break;
            case Hour.Dawn:
                HalfDisc(c + Vector2.Down * 3f, r * .7f, Mathf.Pi, color);
                DrawLine(c + new Vector2(-r, 4.5f), c + new Vector2(r, 4.5f), color, 1.8f, true);
                for (int i = 0; i < 3; i++)
                {
                    var ray = Vector2.FromAngle(-Mathf.Pi * (.22f + .28f * i));
                    DrawLine(c + Vector2.Down * 3f + ray * r * .9f, c + Vector2.Down * 3f + ray * r * 1.35f, color, 1.6f, true);
                }
                break;
            case Hour.Noon:
                DrawCircle(c, r * .56f, color);
                for (int i = 0; i < 8; i++)
                {
                    var ray = Vector2.FromAngle(Mathf.Tau * i / 8f);
                    DrawLine(c + ray * r * .75f, c + ray * r * 1.15f, color, 1.6f, true);
                }
                break;
            default:
                var moon = new List<Vector2>();
                for (int i = 0; i <= 12; i++) moon.Add(c + Vector2.FromAngle(Mathf.Lerp(-1.15f, 1.15f, i / 12f) + Mathf.Pi) * r);
                for (int i = 12; i >= 0; i--) moon.Add(c + Vector2.Right * r * .55f + Vector2.FromAngle(Mathf.Lerp(-1.15f, 1.15f, i / 12f) * 1.05f + Mathf.Pi) * r);
                for (int i = 0; i < 12; i++) DrawColoredPolygon(new[] { moon[i], moon[i + 1], moon[25 - i - 1], moon[25 - i] }, color);
                break;
        }
    }
}
