using Godot;
using static Godot.Mathf;

namespace HeroQuest.UI;

/// <summary>
/// Flat drawings of everything that can be carried, shared by the satchel, the HUD and the cards of finds. At scale
/// 1 they fill a square of about 64 pixels. The medallion can give a weapon a single tint.
/// </summary>
public static class Glyphs
{
    private static readonly Color Pale = new(.93f, .98f, .95f);

    /// <summary>tone: the colour of weapons and tools. alpha dims everything; shadow draws only the outline shape.</summary>
    public static void Draw(CanvasItem c, string id, Vector2 at, float s, float alpha = 1f, bool shadow = false, Color? tone = null)
    {
        Color Ink(string hex) => shadow ? new Color("0b1420", .9f * alpha) : new Color(new Color(hex), alpha);
        var arm = shadow ? new Color("0b1420", .9f * alpha) : new Color(tone ?? Pale, (tone ?? Pale).A * alpha);
        Vector2 P(float x, float y) => at + new Vector2(x, y) * s;
        void Dot(float x, float y, float r, Color col) => c.DrawCircle(P(x, y), r * s, col, true, -1f, true);
        void Oval(float x, float y, float rx, float ry, Color col, float turn = 0f)
        {
            var p = new Vector2[26];
            for (int i = 0; i < 26; i++) p[i] = P(x, y) + (new Vector2(Cos(i * Tau / 26f) * rx, Sin(i * Tau / 26f) * ry) * s).Rotated(turn);
            c.DrawColoredPolygon(p, col);
        }
        void Shape(Color col, params float[] xy)
        {
            var p = new Vector2[xy.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = P(xy[i * 2], xy[i * 2 + 1]);
            c.DrawColoredPolygon(p, col);
        }
        void Line(Color col, float w, params float[] xy)
        {
            var p = new Vector2[xy.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = P(xy[i * 2], xy[i * 2 + 1]);
            c.DrawPolyline(p, col, w * s, true);
        }
        // Weapons point up and to the right.
        Vector2 W(float x, float y) => at + new Vector2(x, y).Rotated(Pi / 4f) * s;
        Color Metal(string hex) => tone.HasValue || shadow ? arm : Ink(hex);
        var steel = Metal("a2c9db");
        var gold = Metal("ffcb63");
        var grip = Metal("b96a40");
        void Edge(float x0, float y0, float x1, float y1, float w, Color color) => c.DrawLine(W(x0, y0), W(x1, y1), color, w * s, true);
        void Blade(Color color, params Vector2[] p)
        {
            for (int i = 0; i < p.Length; i++) p[i] = W(p[i].X, p[i].Y);
            c.DrawColoredPolygon(p, color);
        }

        switch (id)
        {
            case "sword" or "greatsword":
                bool great = id == "greatsword";
                float width = great ? 6 : 3.6f, reach = great ? -31 : -25, guard = great ? 13 : 9, end = great ? 28 : 21;
                Blade(steel, new(-width, 8), new(-width, reach + 9), new(0, reach), new(width, reach + 9), new(width, 8));
                Blade(Metal("efffff"), new(-width, 8), new(-width, reach + 9), new(0, reach), new(0, 8));
                Edge(0, 9, 0, end, 5, grip);
                Edge(-guard, 9, guard, 9, 5, gold);
                Edge(-3, end, 3, end, 4, gold);
                Edge(-2, 9, 2, 9, 4, Metal("21958d"));
                break;
            case "spear":
                Edge(0, 30, 0, -18, 4, grip);
                Blade(steel, new(0, -34), new(7, -21), new(0, -15), new(-7, -21));
                Blade(Metal("efffff"), new(0, -34), new(0, -15), new(-7, -21));
                Edge(-5, -12, 5, -12, 3, gold);
                Edge(0, 28, 0, 31, 5, gold);
                break;
            case "axe":
                Edge(0, 26, 0, -22, 5, grip);
                Blade(steel, new(-2, -20), new(-11, -25), new(-19, -14), new(-17, -3), new(-10, -7), new(-2, -9));
                Blade(Metal("efffff"), new(-11, -25), new(-19, -14), new(-17, -3), new(-14, -13));
                Blade(steel, new(2, -18), new(11, -14), new(2, -10));
                Edge(0, -21, 0, -8, 6, gold);
                Edge(0, 22, 0, 27, 6, gold);
                break;
            case "bow":
                var arc = new Vector2[13];
                for (int i = 0; i < 13; i++)
                {
                    float t = i / 12f * 2f - 1f;
                    arc[i] = W(-13f + 17f * t * t, t * 29f);
                }
                c.DrawPolyline(arc, grip, 5f * s, true);
                foreach (int k in new[] { 0, 5, 10 }) c.DrawLine(arc[k], arc[k + 2], gold, 4f * s, true);
                c.DrawLine(arc[0], arc[12], new Color(arm, arm.A * .8f), 1.5f * s, true);
                Edge(-20, 0, 16, 0, 2.5f, gold);
                Blade(steel, new(-27, 0), new(-18, -4), new(-18, 4));
                break;
            case "torch":
                Line(shadow ? arm : Ink("9a6a42"), 6, -13, 27, 5, -4);
                Line(shadow ? arm : Ink("d9a35a"), 8, 1, 3, 7, -8);
                Shape(shadow ? arm : Ink("ff7a26"), 6, -6, -5, -14, 1, -21, 0, -28, 9, -23, 14, -33, 21, -19, 17, -8);
                Shape(shadow ? arm : Ink("ffd25e"), 8, -8, 3, -14, 8, -18, 11, -24, 16, -15, 14, -9);
                break;
            case "glider":
                Shape(Metal("45baa9"), 0, -10, -31, 4, -25, 10, -9, 5, 0, 2);
                Shape(Metal("278580"), 0, -10, 31, 4, 25, 10, 9, 5, 0, 2);
                Line(gold, 2.5f, -30, 5, 0, -10, 30, 5);
                Line(gold, 2.5f, -12, 6, 0, 22, 12, 6);
                Line(grip, 4, -9, 22, 9, 22);
                break;

            case "apple":
                Line(Ink("6b4630"), 4, 1, -14, 4, -25);
                Oval(13, -21, 9, 4.5f, Ink("7fae3e"), -.5f);
                Oval(-7, 4, 17, 20, Ink("c93a2e"));
                Oval(8, 4, 16, 20, Ink("b02a2b"));
                Oval(-1, 5, 18, 18, Ink("d9473a"));
                Oval(-10, -4, 4, 7, Ink("f7a08c"), .4f);
                break;
            case "berries":
                Line(Ink("5b7a35"), 3, 0, -25, -3, -8, -10, 2);
                Line(Ink("5b7a35"), 3, -3, -10, 9, 0);
                Oval(12, -19, 12, 6, Ink("7fae3e"), .35f);
                Oval(-13, -20, 11, 5.5f, Ink("5f8f38"), -.35f);
                foreach (var (x, y) in new[] { (-14f, 6f), (0f, 2f), (14f, 7f), (-7f, 19f), (8f, 20f) })
                {
                    Dot(x, y, 10, Ink("3b2a63"));
                    Dot(x - 1, y - 1, 8, Ink("5a3f94"));
                    Dot(x - 3.5f, y - 3.5f, 2.6f, Ink("c9b4ff"));
                }
                break;
            case "bread":
                Oval(0, 5, 30, 18, Ink("8f5a2c"));
                Oval(0, 1, 29, 17, Ink("cf8f4a"));
                Oval(-3, -4, 23, 10, Ink("e6b46c"));
                foreach (float x in new[] { -15f, -2f, 11f }) Line(Ink("8f5a2c"), 3.5f, x - 4, 7, x + 5, -12);
                break;
            case "jerky":
                Line(Ink("c4ac7c"), 2.5f, -4, -31, 0, -22, 4, -31);
                Shape(Ink("6b2a22"), -9, -21, 9, -23, 14, -6, 10, 8, 15, 22, 4, 30, -10, 26, -8, 10, -14, -4);
                Shape(Ink("93402f"), -6, -18, 6, -20, 10, -6, 6, 8, 10, 20, 2, 26, -6, 23, -4, 9, -9, -4);
                Line(Ink("d99a7a"), 2.5f, -2, -14, 1, -2, -1, 8, 3, 20);
                Line(Ink("d99a7a"), 2, 5, -15, 6, -5);
                break;
            case "game" or "roast":
                bool done = id == "roast";
                Line(Ink("efe4cb"), 7f, -27, 21, -6, 5);
                Dot(-29, 18, 5.2f, Ink("efe4cb"));
                Dot(-25, 25, 5.2f, Ink("efe4cb"));
                Oval(7, -6, 24, 17, Ink(done ? "8a4a22" : "b04a40"), -.62f);
                Oval(9, -8, 19, 12.5f, Ink(done ? "b86f36" : "d8705f"), -.62f);
                foreach (float x in new[] { -2f, 7f, 16f }) Line(Ink(done ? "5e2f16" : "f0c9b4"), 2.4f, x - 3, -4 - x * .5f, x + 5, -13 - x * .5f);
                if (done) foreach (float x in new[] { -7f, 5f, 17f }) Line(Ink("f3e6cf"), 1.8f, x, -26, x + 1.8f, -28, x + 2, -30, x, -32.5f, x - 2, -35, x - 1.8f, -37, x, -39);
                break;
            case "rawfish":
                Shape(Ink("56603c"), 16, 0, 31, -13, 27, 0, 31, 13);
                Oval(-4, 0, 25, 11, Ink("7d8a52"));
                Oval(-4, 4, 22, 6.5f, Ink("e9dcb8"));
                foreach (var (x, y) in new[] { (-10f, -4f), (-1f, -6f), (7f, -3f), (13f, -4f) }) Dot(x, y, 1.7f, Ink("3d4629"));
                Dot(-20, -2, 3f, Ink("f0e6a0"));
                Dot(-20, -2, 1.6f, Ink("1b1420"));
                Shape(Ink("56603c"), -5, -10, 7, -17, 9, -8);
                break;
            case "hide":
                Shape(Ink("8a5f3a"), -22, -25, -9, -20, 0, -27, 10, -20, 23, -25, 20, -8, 28, 4, 18, 12, 21, 27, 7, 20, 0, 28, -8, 20, -21, 26, -18, 11, -28, 3, -20, -9);
                Shape(Ink("c69a66"), -16, -18, -7, -14, 0, -20, 8, -14, 17, -18, 14, -6, 20, 3, 12, 9, 14, 19, 5, 14, 0, 20, -6, 14, -14, 18, -12, 8, -20, 2, -14, -7);
                foreach (var (x, y) in new[] { (-6f, -5f), (5f, -6f), (0f, 3f), (-6f, 8f), (7f, 7f) }) Line(Ink("8a5f3a"), 1.8f, x, y, x + 1.5f, y + 5);
                break;
            case "fish":
                Shape(Ink("9a5a26"), 16, 0, 31, -14, 27, 0, 31, 14);
                Oval(-4, 0, 25, 12, Ink("b8712f"));
                Oval(-4, 3, 24, 9, Ink("d99a4e"));
                foreach (float x in new[] { -4f, 4f, 12f }) c.DrawArc(P(x, 0), 7 * s, -1.1f, 1.1f, 10, Ink("9a5a26"), 1.8f * s, true);
                Line(Ink("7d441a"), 2.5f, -15, -9, -12, 0, -15, 9);
                Dot(-20, -3, 2.6f, Ink("1b1420"));
                Shape(Ink("9a5a26"), -4, -11, 8, -18, 10, -8);
                break;
            case "honey":
                foreach (var (x, y, k) in new[] { (-12f, -10f, 0), (12f, -10f, 1), (0f, 11f, 2), (-24f, 11f, 1), (24f, 11f, 0) })
                {
                    var hex = new Vector2[6];
                    var core = new Vector2[6];
                    for (int i = 0; i < 6; i++)
                    {
                        var d = Vector2.Up.Rotated(i * Tau / 6f);
                        hex[i] = P(x, y) + d * 13.6f * s;
                        core[i] = P(x, y) + d * 9.5f * s;
                    }
                    c.DrawColoredPolygon(hex, Ink("b8691c"));
                    c.DrawColoredPolygon(core, Ink(new[] { "ffbe3a", "ffd25e", "f7a823" }[k]));
                }
                Shape(Ink("ffd25e"), -4, 20, 5, 20, 3, 31, 0, 34, -3, 31);
                break;
            case "sunwort":
                Line(Ink("4f7a34"), 4, 0, 31, 1, 8, 0, -6);
                Oval(-12, 17, 12, 5, Ink("6f9f42"), .5f);
                Oval(13, 12, 12, 5, Ink("5f8f38"), -.55f);
                for (int i = 0; i < 9; i++)
                {
                    var d = Vector2.Up.Rotated(i * Tau / 9f);
                    Oval(d.X * 13, -11 + d.Y * 13, 5, 9.5f, Ink(i % 2 == 0 ? "ffd44a" : "ffbf2e"), i * Tau / 9f);
                }
                Dot(0, -11, 7.5f, Ink("a8581e"));
                Dot(-1.5f, -12.5f, 3, Ink("d98a3c"));
                break;
            case "ringcap":
                Shape(Ink("e9dcc0"), -7, 28, -5, -2, 6, -2, 9, 28);
                Shape(Ink("cdb994"), 3, 28, 2, -2, 6, -2, 9, 28);
                Oval(0, 6, 12, 4, Ink("f4ead2"));
                var cap = new Vector2[18];
                for (int i = 0; i < 18; i++) cap[i] = P(-Cos(i * Pi / 17f) * 27, -2 - Sin(i * Pi / 17f) * 25);
                c.DrawColoredPolygon(cap, Ink("8c2f56"));
                Oval(0, -1, 27, 6, Ink("6d2144"));
                Oval(-5, -13, 15, 7, Ink("b14a76"), -.15f);
                c.DrawArc(P(0, -2), 19 * s, Pi + .25f, Tau - .25f, 20, Ink("ffd9e6"), 3 * s, true);
                break;
            case "nightbulb":
                Line(Ink("5f8f38"), 4, 0, -14, -5, -25, -12, -30);
                Line(Ink("7fae3e"), 3.5f, 1, -14, 7, -26, 14, -27);
                Shape(Ink("3d2f6e"), 0, -20, 11, -9, 21, 8, 16, 22, 0, 29, -16, 22, -21, 8, -11, -9);
                Shape(Ink("6a52b8"), 0, -16, 7, -7, 13, 8, 9, 19, 0, 24, -11, 19, -15, 8, -8, -7);
                Oval(-1, 9, 6.5f, 10, Ink("b9a2ff"));
                Oval(-1, 11, 3, 5.5f, Ink("f1eaff"));
                foreach (float x in new[] { -9f, 0f, 9f }) Line(Ink("8d7355"), 2, x * .5f, 27, x, 34);
                break;

            case "den_key" or "yard_key":
                var metal = id == "den_key" ? Ink("b8894a") : Ink("ffd27a");
                c.DrawArc(P(-14, -14), 10 * s, 0, Tau, 28, metal, 5.5f * s, true);
                Line(metal, 5.5f, -7, -7, 8, id == "den_key" ? 4 : 8, 22, 22);
                Line(metal, 5, 12, 12, 19, 5);
                Line(metal, 5, 18, 18, 26, 10);
                if (id == "den_key") Shape(Ink("e9dcc0"), -26, 2, -14, -4, -9, 8, -21, 14);
                break;
            case "shard_1" or "shard_2" or "shard_3":
                float turn = id[^1] - '1';
                var piece = new Vector2[7];
                float[] radii = { 29, 24, 31, 25, 30, 22, 28 };
                for (int i = 0; i < 7; i++) piece[i] = at + Vector2.Right.Rotated(i * Tau / 7f + turn * .7f) * radii[(i + (int)turn * 2) % 7] * s;
                c.DrawColoredPolygon(piece, Ink("8d8578"));
                for (int i = 0; i < 7; i++) piece[i] = at + (piece[i] - at) * .86f;
                c.DrawColoredPolygon(piece, Ink("142133"));
                float hole = 6 + 4 * turn;
                c.DrawArc(P(0, 2), hole * s, 0, Tau, 26, Ink("8a72e8"), 3 * s, true);
                for (int i = 0; i < 3 - (int)turn; i++) Dot(Sin(i * 2.1f - 1) * 17, 2 - Cos(i * 2.1f - 1) * 17, 3.2f, Ink("ffd27a"));
                break;

            case "heart_vessel" or "heart":
                var heart = new Vector2[40];
                for (int k = 0; k < 2; k++)
                {
                    for (int i = 0; i < 40; i++)
                    {
                        float a = i * Tau / 40f, r = k == 0 ? 28 : 23.5f;
                        heart[i] = P(r * Pow(Abs(Sin(a)), 3) * Sign(Sin(a)), r * (-13 * Cos(a) + 5 * Cos(2 * a) + 2 * Cos(3 * a) + Cos(4 * a) - 2) / 16);
                    }
                    c.DrawColoredPolygon(heart, Ink(k == 0 ? "ffd27a" : "ef4245"));
                }
                Oval(-10, -9, 4, 6, Ink("ffd3c6"), .5f);
                break;
            case "breath_vessel" or "breath":
                var drop = new Vector2[30];
                for (int k = 0; k < 2; k++)
                {
                    for (int i = 0; i < 30; i++)
                    {
                        float a = i * Tau / 30f, r = k == 0 ? 21 : 16.5f;
                        drop[i] = P(Sin(a) * r * (1 - .42f * Max(0, Cos(a))), 6 - Cos(a) * r * (Cos(a) > 0 ? 1.65f : 1));
                    }
                    c.DrawColoredPolygon(drop, Ink(k == 0 ? "ffd27a" : "1f9c93"));
                }
                Oval(-5, 7, 5, 9, Ink("60f5d2"), .3f);
                Oval(-6, 4, 2.2f, 4, Ink("eafff8"), .3f);
                break;
            case "barrow_twig":
                Oval(0, 23, 15, 7, Ink("7b7f78"));
                Oval(-3, 21, 9, 4, Ink("70933a"));
                Line(Ink("5c4433"), 4.5f, 0, 20, 2, 2, -5, -18);
                Line(Ink("5c4433"), 3f, 1, 4, 14, -12);
                foreach (var (x, y, lean, light) in new[] { (-13f, -4f, .5f, false), (-15f, -18f, .9f, true), (-3f, -25f, 1.7f, false), (9f, -2f, 2.4f, true), (22f, -15f, 2.6f, false), (13f, -22f, 1.9f, true) }) Oval(x, y, 9, 4.6f, Ink(light ? "99bc41" : "63943c"), lean);
                break;
            case "weft_silk":
                Shape(Ink("cfc8d6"), -13, -17, 13, -17, 20, 0, 13, 17, -13, 17, -20, 0);
                foreach (float y in new[] { -11f, -4f, 3f, 10f }) Line(Ink(y is -4f or 10f ? "d7e85a" : "f6f2e8"), 3.2f, -16, y + 2, 0, y + 4, 16, y);
                Shape(Ink("4a3b4e"), -21, -26, 21, -26, 21, -17, -21, -17);
                Shape(Ink("4a3b4e"), -21, 17, 21, 17, 21, 26, -21, 26);
                Line(Ink("f6f2e8"), 2.2f, 15, 11, 25, 16, 22, 26, 30, 30);
                break;
            case "harbour_lamp":
                c.DrawArc(P(0, -19), 9 * s, Pi, Tau, 14, Ink("a86a3a"), 3 * s, true);
                Shape(Ink("4d5a5c"), -8, -21, 8, -21, 17, -11, -17, -11);
                Shape(Ink("ffd98a"), -13, -11, 13, -11, 13, 14, -13, 14);
                Oval(0, 3, 5, 9, Ink("fff3c8"));
                foreach (float x in new[] { -13f, 0f, 13f }) Line(Ink("6f3b2e"), 2.6f, x, -11, x, 14);
                Shape(Ink("4d5a5c"), -17, 14, 17, 14, 20, 24, -20, 24);
                Dot(15, 21, 4.5f, Ink("d8d2c0"));
                break;
            case "ninth_chip":
                Shape(Ink("6e7072"), -16, 24, -20, 0, -9, -25, 6, -27, 18, -8, 17, 24);
                Shape(Ink("9a9c9a"), -10, 22, -13, 0, -5, -20, 5, -23, 12, -7, 11, 22);
                Shape(Ink("70933a"), -9, -25, 6, -27, 12, -17, 0, -14, -13, -16);
                foreach (var (y, k) in new[] { (-7f, 6f), (2f, 8f), (11f, 5f) }) Line(Ink("8fe0ff"), 3f, -k, y, k, y - 2);
                break;
            case "skarn_tooth":
                Shape(Ink("ece0c4"), -14, 16, -11, -4, -1, -20, 17, -29, 10, -14, 8, 2, 9, 17);
                Line(Ink("c9b48e"), 2.2f, -4, 14, -2, -2, 7, -18);
                Shape(Ink("5a3a30"), -18, 14, 13, 14, 11, 27, -14, 27);
                foreach (var (x, y) in new[] { (-10f, 19f), (-1f, 23f), (7f, 18f) }) Dot(x, y, 2.8f, Ink("ff7a2a"));
                break;
            case "gale_feather":
                Shape(Ink("4f6a7c"), -19, 22, -21, 2, -8, -18, 14, -29, 20, -26, 16, -8, 2, 12, -13, 24);
                Shape(Ink("25303f"), -8, -18, 14, -29, 20, -26, 18, -14, 4, -14);
                Line(Ink("d9a23c"), 3f, -17, 4, -8, 9);
                Line(Ink("d9a23c"), 3f, -11, -7, 2, 0);
                Line(Ink("efe6cc"), 2.6f, -25, 29, -12, 14, 4, -7, 17, -27);
                break;
            case "pocket":
                Shape(Ink("6b4630"), -22, -12, 22, -12, 26, 20, 16, 29, -16, 29, -26, 20);
                Shape(Ink("8f6242"), -19, -9, 19, -9, 22, 19, 14, 26, -14, 26, -22, 19);
                Shape(Ink("7a5037"), -24, -18, 24, -18, 20, 2, 0, 8, -20, 2);
                Line(Ink("c4ac7c"), 2, -20, -15, 20, -15);
                Dot(0, 5, 4.5f, Ink("ffd27a"));
                break;
        }
    }
}
