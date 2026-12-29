using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Monastery;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Mill;

/// <summary>Numbers of painted strokes, as somebody writes them on a cask with a brush.</summary>
public static class Digits
{
    // Corners in a box that is .6 wide and 1 high.
    private static readonly float[][][] Strokes =
    {
        new[] { new[] { .2f, 0, .04f, .2f, .04f, .8f, .2f, 1, .4f, 1, .56f, .8f, .56f, .2f, .4f, 0, .2f, 0 } },
        new[] { new[] { .12f, .76f, .36f, 1, .36f, 0 } },
        new[] { new[] { .03f, .8f, .14f, .96f, .3f, 1, .48f, .95f, .57f, .78f, .52f, .58f, .02f, 0, .6f, 0 } },
        new[] { new[] { .03f, .9f, .2f, 1, .42f, .99f, .55f, .85f, .53f, .67f, .38f, .55f, .2f, .55f }, new[] { .38f, .55f, .57f, .42f, .58f, .18f, .43f, .02f, .18f, 0, .01f, .13f } },
        new[] { new[] { .44f, 0, .44f, 1, .02f, .3f, .62f, .3f } },
        new[] { new[] { .55f, 1, .1f, 1, .06f, .57f, .3f, .63f, .5f, .54f, .59f, .33f, .52f, .11f, .3f, 0, .02f, .09f } },
        new[] { new[] { .5f, 1, .22f, .78f, .04f, .4f, .06f, .15f, .2f, 0, .42f, 0, .57f, .16f, .57f, .36f, .42f, .52f, .2f, .5f, .05f, .34f } },
        new[] { new[] { .01f, 1, .6f, 1, .22f, 0 } },
        new[] { new[] { .3f, .54f, .1f, .66f, .07f, .85f, .2f, 1, .4f, 1, .53f, .85f, .5f, .66f, .3f, .54f, .55f, .4f, .59f, .17f, .43f, 0, .17f, 0, .01f, .17f, .05f, .4f, .3f, .54f } },
    };

    /// <summary>A number from 0 to 8. at: its middle. +Z of the frame looks at the reader, +Y is up. thick 0: only a coat of paint, that shows nothing from behind.</summary>
    public static void Draw(Painter paint, int n, Transform3D at, float high, Color col, float bold = .15f, float thick = .05f)
    {
        var before = paint.At;
        paint.At = before * at;
        foreach (var line in Strokes[n])
            for (int i = 0; i + 3 < line.Length; i += 2)
            {
                Vector3 P(int k) => new((line[k] - .3f) * high, (line[k + 1] - .5f) * high, 0);
                Vector3 a = P(i), b = P(i + 2), reach = (b - a).Normalized() * high * bold * .3f;
                var side = Vector3.Back.Cross(b - a).Normalized();
                if (thick > 0f) { paint.Beam(a - reach, b + reach, high * bold, thick, col, side); continue; }
                side *= high * bold / 2f;
                paint.Face(a - reach - side, b + reach - side, b + reach + side, Vector3.Forward * 9f, col);
                paint.Face(a - reach - side, b + reach + side, a - reach + side, Vector3.Forward * 9f, col);
            }
        paint.At = before;
    }

    private static readonly Dictionary<int, Mesh> Cut = new();
    /// <summary>The same as a mesh of its own, one metre high, for a sign that changes. 9 is an arrow to the right.</summary>
    public static Mesh Loose(int n)
    {
        if (Cut.TryGetValue(n, out var mesh)) return mesh;
        var paint = new Painter(590 + n);
        if (n < 9) Draw(paint, n, Transform3D.Identity, 1f, Colors.White, .17f, .08f);
        else
        {
            paint.Beam(new Vector3(-.55f, 0, 0), new Vector3(.12f, 0, 0), .2f, .08f, Colors.White, Vector3.Up);
            paint.Beam(new Vector3(.58f, 0, 0), new Vector3(.02f, 0, 0), .8f, .08f, Colors.White, Vector3.Up, .02f);
        }
        return Cut[n] = paint.Bake(null);
    }
}

/// <summary>
/// The board at a vane of the pump. It says what a blow would do now: from which tank into which. When the pump draws
/// from this very tank, only its number is left. While a blow would do nothing, all of it is dark. A board without a
/// vane hangs over the wheel and says from which tank the pump draws.
/// </summary>
public partial class Plate : Node3D
{
    public Pump Pump;
    /// <summary>The tank of its vane, or -1.</summary>
    public int To = -1;
    public float High = .42f;
    private readonly MeshInstance3D[] _from = new MeshInstance3D[3];
    private MeshInstance3D _arrow, _to;
    private static readonly Dictionary<(Color, bool), StandardMaterial3D> Paints = new();

    private static StandardMaterial3D Glow(Color tone, bool on)
    {
        if (Paints.TryGetValue((tone, on), out var paint)) return paint;
        return Paints[(tone, on)] = new StandardMaterial3D { AlbedoColor = on ? tone : tone.Darkened(.62f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
    }

    public override void _Ready()
    {
        MeshInstance3D Piece(int n, float x)
        {
            var piece = new MeshInstance3D { Mesh = Digits.Loose(n), Position = new Vector3(x, 0, .06f), Scale = new Vector3(High, High, 1f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(piece);
            return piece;
        }
        for (int i = 0; i < 3; i++) _from[i] = Piece(Pump.Tanks[i].Holds, (To < 0 ? -.8f : -1.33f) * High);
        _arrow = Piece(9, To < 0 ? .5f * High : 0f);
        if (To >= 0) _to = Piece(Pump.Tanks[To].Holds, 1.33f * High);
    }

    /// <summary>For the tests: "8>5", "8>5 dark", or "8" alone.</summary>
    public string Shows { get; private set; } = "";

    public override void _PhysicsProcess(double delta)
    {
        bool own = Pump.Source == To, on = To < 0 ? !Pump.Done : Pump.Can(To);
        string says = To < 0 ? $"{Pump.Tanks[Pump.Source].Holds}>{(on ? "" : " dark")}" : own ? $"{Pump.Tanks[To].Holds}" : $"{Pump.Tanks[Pump.Source].Holds}>{Pump.Tanks[To].Holds}{(on ? "" : " dark")}";
        if (says == Shows) return;
        Shows = says;
        for (int i = 0; i < 3; i++)
        {
            _from[i].Visible = !own && i == Pump.Source;
            _from[i].MaterialOverride = Glow(Pump.Tanks[i].Tone, on);
        }
        _arrow.Visible = !own;
        _arrow.MaterialOverride = Glow(new Color("fff3d6"), on);
        if (_to == null) return;
        _to.MaterialOverride = Glow(Pump.Tanks[To].Tone, on);
        _to.Position = new Vector3(own ? 0f : 1.33f * High, 0, .06f);
    }
}

/// <summary>
/// The overlay of the mill. Two diamonds under the hearts once the pump runs: the outlet and the split. In the hall of the
/// tanks also a gauge in the corner, because from below one tank hides the other: how much is in each of them, where the
/// golden line is, from which the pump draws, and how far the others would rise.
/// </summary>
public partial class MillHud : VaultHud
{
    public Pump Pump;
    /// <summary>The hero stands in front of the tanks.</summary>
    public bool Near;
    private float _gauge;

    protected override void DrawEmblems(Vector2 origin)
    {
        if (!DrownedMill.Did("brake") || DrownedMill.Over) return;
        Seeds = DrownedMill.Parts;
        base.DrawEmblems(origin);
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        _gauge = MoveToward(_gauge, Near && Pump is { Done: false } && !UI.Hud.Helping ? 1f : 0f, (float)(delta / Max(Engine.TimeScale, .01)) * 4f);
    }

    public override void _Draw()
    {
        if (_gauge > .01f && Pump != null) Gauge(ThemeDB.FallbackFont, _gauge);
        base._Draw();
    }

    private void Gauge(Font font, float a)
    {
        const float wide = 306f, high = 246f, unit = 15f, column = 50f;
        var r = new Rect2(GetViewportRect().Size.X - wide - 22f + 26f * (1f - a), 22f, wide, high);
        DrawRect(r, new Color(Ink, .86f * a));
        DrawLine(r.Position, r.Position + Vector2.Right * wide, new Color(Gold, a), 2f);
        void Say(string text, float x, float y, int size, Color tone, float room) => DrawString(font, r.Position + new Vector2(x - room / 2f, y), text, HorizontalAlignment.Center, room, size, new Color(tone, tone.A * a));
        var source = Pump.Tanks[Pump.Source];
        bool dry = Pump.Now[Pump.Source] == 0 && Pump.Still;
        Say(dry ? Lang.T("Tank {0} is empty. Turn the wheel.", source.Holds) : Lang.T("The pump draws from tank {0}", source.Holds), wide / 2f, 24f, 16, dry ? new Color("ffa050") : Gold, wide - 16f);
        float floor = r.Position.Y + 188f;
        // In the same order as the vanes, seen from in front of them.
        for (int k = 0; k < 3; k++)
        {
            int i = 2 - k;
            var tank = Pump.Tanks[i];
            var tone = tank.Tone;
            float x = r.Position.X + 58f + k * 95f, left = x - column / 2f, top = floor - tank.Holds * unit;
            bool from = i == Pump.Source;
            DrawRect(new Rect2(left, top, column, floor - top), new Color(.55f, .8f, .8f, .13f * a));
            DrawRect(new Rect2(left, floor - tank.Level * unit, column, tank.Level * unit), new Color(.16f, .6f, .66f, .95f * a));
            // What a blow would add.
            int more = Pump.Much(i);
            if (more > 0)
            {
                var rise = new Rect2(left, floor - (Pump.Now[i] + more) * unit, column, more * unit);
                DrawRect(rise, new Color(tone, (.2f + .1f * Sin(Clock * 4f)) * a));
                DrawString(font, new Vector2(left, rise.Position.Y + rise.Size.Y / 2f + 6f), $"+{more}", HorizontalAlignment.Center, column, 16, new Color(1f, 1f, 1f, a));
            }
            for (int m = 1; m < tank.Holds; m++) DrawLine(new Vector2(left, floor - m * unit), new Vector2(left + 12f, floor - m * unit), new Color(1f, 1f, 1f, .5f * a), 1f);
            if (tank.Goal > 0)
            {
                float y = floor - tank.Goal * unit;
                DrawLine(new Vector2(left - 6f, y), new Vector2(left + column + 6f, y), new Color(Gold, a), 3f);
                DrawString(font, new Vector2(left - 20f, y + 6f), $"{tank.Goal}", HorizontalAlignment.Left, -1, 17, new Color(Gold, a));
            }
            DrawRect(new Rect2(left, top, column, floor - top), new Color(from ? tone : new Color(tone, .6f), (from ? 1f : .6f) * a), false, from ? 4f : 1.5f);
            if (from)
            {
                float y = top - 6f + 2f * Sin(Clock * 5f);
                DrawColoredPolygon(new[] { new Vector2(x - 9f, y - 12f), new Vector2(x + 9f, y - 12f), new Vector2(x, y) }, new Color(tone, a));
            }
            DrawString(font, new Vector2(left - 20f, floor + 22f), Lang.T("{0} of {1}", Pump.Now[i], tank.Holds), HorizontalAlignment.Center, column + 40f, 17, new Color(tone, a));
        }
        Say(Lang.T("Goal: 4 in tank 8 and 4 in tank 5"), wide / 2f, high - 12f, 15, Gold, wide - 12f);
    }
}
