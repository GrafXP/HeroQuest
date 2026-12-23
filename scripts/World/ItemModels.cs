using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using static HeroQuest.World.Painter;

namespace HeroQuest.World;

/// <summary>Small models of everything that can be carried, as it lies in the grass or rises above the hero's hands.</summary>
public static class ItemModels
{
    private static readonly Dictionary<string, Mesh> Meshes = new();
    private static ShaderMaterial _paint;

    /// <summary>Items stand on their origin. The find camera sees the grand version from -Z.</summary>
    public static Node3D Make(string id, bool grand = false)
    {
        var root = new Node3D { Name = id };
        switch (id)
        {
            case "greatsword" or "spear" or "axe":
                var blade = WeaponKit.Make(id == "greatsword" ? "Greatsword" : id == "spear" ? "Spear" : "Axe", root);
                blade.Transform = new Transform3D(new Basis(Vector3.Right, -Mathf.Pi / 2f), Up(id == "greatsword" ? .4f : id == "spear" ? .88f : .2f));
                break;
            case "bow":
                root.AddChild(new BowModel { Position = Up(.56f), Rotation = new Vector3(-Mathf.Pi / 2f, 0, 0) });
                break;
            case "torch":
                root.AddChild(new MeshInstance3D { Mesh = TorchModel.Shape, Position = Up(.25f) });
                break;
            case "glider":
                var kite = GD.Load<PackedScene>("res://assets/props/glider.glb").Instantiate<Node3D>();
                ToonMaterials.ApplyHero(kite);
                kite.Position = Up(.55f);
                kite.Scale = Vector3.One * (grand ? .62f : .8f);
                root.AddChild(kite);
                break;
            case "rawfish":
                var trout = GD.Load<PackedScene>("res://assets/characters/wildlife/trout.glb").Instantiate<Node3D>();
                ToonMaterials.ApplyCreature(trout, .003f);
                (trout.Position, trout.RotationDegrees) = (Up(.07f), new Vector3(0, 90, 70));
                root.AddChild(trout);
                break;
            case "heart_vessel": VaultKit.Make("HeartVessel", root, Up(.8f)); break;
            case "breath_vessel": VaultKit.Make("BreathVessel", root, Up(.72f)); break;
            default:
                var model = new MeshInstance3D { Mesh = Of(id) };
                if (grand) model.Rotation = Up(Mathf.Pi);
                root.AddChild(model);
                if (id == "nightbulb")
                    root.AddChild(new OmniLight3D
                    {
                        Position = Up(.14f), LightColor = new Color("ae81ff"), LightEnergy = .48f, OmniRange = 1.35f,
                        DistanceFadeEnabled = true, DistanceFadeBegin = 12f, DistanceFadeLength = 5f,
                    });
                break;
        }
        return root;
    }

    private static Mesh Of(string id)
    {
        if (Meshes.TryGetValue(id, out var found)) return found;
        var p = new Painter(id.Length * 37 + id[0]);
        Color C(string hex) => Paint(hex);
        switch (id)
        {
            case "apple": Apple(p); break;
            case "berries": Berries(p); break;
            case "bread": Bread(p); break;
            case "jerky":
                for (int i = 0; i < 3; i++) p.Beam(new Vector3(-.13f, .02f + i * .024f, i * .03f - .03f), new Vector3(.13f, .03f + i * .024f, .02f - i * .02f), .06f, .02f, C(i == 1 ? "93402f" : "6b2a22"));
                p.Ring(Up(.05f), .03f, .012f, C("c4ac7c"), 10);
                break;
            case "fish": Fish(p); break;
            case "game" or "roast": Joint(p, id == "roast"); break;
            case "hide":
                // Rolled up, the fur outside, a cord around it.
                p.Shaft(new Vector3(-.15f, .07f, 0), new Vector3(.15f, .07f, 0), .07f, .07f, C("a5764a"), 10);
                foreach (float x in new[] { -.151f, .151f })
                    for (int i = 0; i < 3; i++) p.Shaft(new Vector3(x, .07f, 0), new Vector3(x * 1.012f, .07f, 0), .058f - .018f * i, .058f - .018f * i, C(i % 2 == 0 ? "e8d2ac" : "8a5f3a"), 10);
                foreach (float x in new[] { -.07f, .07f }) p.Shaft(new Vector3(x - .01f, .07f, 0), new Vector3(x + .01f, .07f, 0), .075f, .075f, C("4a3226"), 10);
                p.Quad(new Vector3(-.13f, .012f, .05f), new Vector3(.13f, .012f, .05f), new Vector3(.15f, .006f, .15f), new Vector3(-.14f, .006f, .14f), C("b98654"));
                break;
            case "honey":
                foreach (var (x, z) in new[] { (0f, 0f), (.075f, .043f), (-.075f, .043f), (0f, .087f), (.075f, -.043f), (-.075f, -.043f) })
                {
                    p.Shaft(new Vector3(x, 0, z), new Vector3(x, .07f, z), .048f, .048f, C("b8691c"), 6);
                    p.Shaft(new Vector3(x, .05f, z), new Vector3(x, .074f, z), .034f, .034f, C("ffbe3a"), 6);
                }
                break;
            case "sunwort":
                p.Shaft(Vector3.Zero, new Vector3(.02f, .3f, 0), .012f, .009f, C("4f7a34"), 5);
                for (int i = 0; i < 4; i++) p.Spray(Up(.03f + i * .05f), Radial(i * 2.4f) + Up(.35f), .15f, C(i % 2 == 0 ? "6f9f42" : "5f8f38"));
                for (int i = 0; i < 9; i++)
                {
                    var d = Radial(i * Mathf.Tau / 9f);
                    var w = d.Cross(Vector3.Up) * .025f;
                    p.Quad(new Vector3(.02f, .3f, 0) + d * .03f, new Vector3(.02f, .315f, 0) + d * .07f + w, new Vector3(.02f, .335f, 0) + d * .115f, new Vector3(.02f, .315f, 0) + d * .07f - w, C(i % 2 == 0 ? "ffd44a" : "ffbf2e"));
                }
                p.Boulder(new Vector3(.02f, .31f, 0), .035f, C("a8581e"), .6f, 0f, 2, 7, true);
                break;
            case "ringcap": RingCaps(p); break;
            case "nightbulb": Bulb(p); break;
            case "den_key" or "yard_key": Key(p, id == "den_key"); break;
            case "shard_1" or "shard_2" or "shard_3": Plaster(p, id[^1] - '1'); break;
            case "pocket": Pocket(p); break;
            case "barrow_twig":
                p.Shaft(Vector3.Zero, new Vector3(.02f, .2f, 0), .016f, .012f, C("5c4433"), 6);
                p.Shaft(new Vector3(.02f, .2f, 0), new Vector3(-.03f, .36f, .02f), .012f, .006f, C("5c4433"), 6);
                p.Shaft(new Vector3(.02f, .18f, 0), new Vector3(.1f, .3f, -.02f), .009f, .005f, C("5c4433"), 5);
                for (int i = 0; i < 8; i++)
                {
                    var from = i % 2 == 0 ? new Vector3(.01f - i * .006f, .2f + i * .022f, 0) : new Vector3(.04f + i * .01f, .21f + i * .014f, -.01f);
                    Leaf(p, from, from + Radial(i * 2.1f) * .085f + Up(.02f), .026f);
                }
                p.Boulder(Up(-.005f), .035f, C("7b7f78"), .7f, .8f, 2, 7, true);
                break;
            case "weft_silk":
                p.Shaft(Up(0f), Up(.025f), .075f, .075f, C("4a3b4e"), 12);
                p.Shaft(Up(.025f), Up(.095f), .03f, .062f, C("e9e4d6"), 12);
                p.Shaft(Up(.095f), Up(.165f), .062f, .03f, C("f6f2e8"), 12);
                p.Shaft(Up(.165f), Up(.19f), .075f, .075f, C("4a3b4e"), 12);
                for (int i = 0; i < 6; i++) p.Ring(Up(.045f + i * .02f), .062f - Mathf.Abs(i - 2.5f) * .008f, .006f, C(i % 2 == 0 ? "d7e85a" : "cfc8d6"), 16);
                p.Shaft(new Vector3(.05f, .09f, .02f), new Vector3(.14f, .012f, .06f), .004f, .003f, C("f6f2e8"), 4);
                break;
            case "harbour_lamp":
                p.Shaft(Up(0f), Up(.03f), .085f, .075f, C("4d5a5c"), 10);
                p.Shaft(Up(.03f), Up(.15f), .055f, .055f, C("ffd98a"), 10);
                for (int i = 0; i < 5; i++) p.Shaft(Radial(i * Mathf.Tau / 5f) * .066f + Up(.02f), Radial(i * Mathf.Tau / 5f) * .06f + Up(.17f), .007f, .007f, C("6f3b2e"), 5);
                p.Shaft(Up(.15f), Up(.18f), .08f, .06f, C("4d5a5c"), 10);
                p.Shaft(Up(.18f), Up(.215f), .05f, .015f, C("4d5a5c"), 10);
                for (int i = 0; i < 8; i++)
                {
                    Vector3 Bend(int k) => new(.045f * Mathf.Cos(k * Mathf.Pi / 8f), .215f + .05f * Mathf.Sin(k * Mathf.Pi / 8f), 0);
                    p.Shaft(Bend(i), Bend(i + 1), .006f, .006f, C("a86a3a"), 5);
                }
                p.Boulder(new Vector3(.07f, .02f, .03f), .022f, C("d8d2c0"), .8f, 0f, 2, 6, true);
                break;
            case "ninth_chip":
                p.Menhir(Vector3.Zero, new Vector3(.12f, .24f, .075f), .3f, C("8a8c8b"), .1f, .5f);
                foreach (float y in new[] { .07f, .115f, .16f }) p.Beam(new Vector3(-.03f, y, .046f), new Vector3(.03f, y + .012f, .044f), .012f, .012f, C("8fe0ff"));
                break;
            case "skarn_tooth":
                for (int i = 0; i < 7; i++)
                {
                    Vector3 On(int k) => new(.12f * Mathf.Sin(k * .16f), .3f * k / 7f, .02f * Mathf.Sin(k * .5f));
                    p.Shaft(On(i), On(i + 1), .05f * (1f - i / 7.4f), .05f * (1f - (i + 1) / 7.4f), C(i == 0 ? "5a3a30" : "ece0c4") * (1f - i * .03f), 9);
                }
                for (int i = 0; i < 6; i++) p.Boulder(Radial(i * 1.05f) * .042f + Up(.012f), .018f, C(i % 2 == 0 ? "ff7a2a" : "38302f"), .8f, 0f, 2, 6, true);
                break;
            case "gale_feather":
                p.Shaft(Vector3.Zero, new Vector3(.05f, .5f, 0), .009f, .003f, C("efe6cc"), 6);
                for (int i = 0; i < 13; i++)
                {
                    float t = i / 13f, wide = .075f * Mathf.Sin(Mathf.Pi * Mathf.Pow(.12f + .86f * t, .8f));
                    var on = new Vector3(.05f * (.16f + .84f * t), .5f * (.16f + .84f * t), 0);
                    foreach (int side in new[] { -1, 1 })
                        p.Quad(on, on + Up(.036f), on + new Vector3(side * wide * (side < 0 ? 1f : .6f), .075f, .006f), on + new Vector3(side * wide * (side < 0 ? 1f : .6f), .038f, .006f), C(i > 9 ? "25303f" : i % 4 == 3 ? "d9a23c" : "4f6a7c"));
                }
                break;
            default:
                p.Boulder(Up(.1f), .1f, Chalk, 1, 0, 3, 9, true);
                break;
        }
        _paint ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        var material = _paint;
        if (id == "nightbulb")
        {
            material = new ShaderMaterial { Shader = _paint.Shader };
            material.SetShaderParameter("bulb", true);
        }
        return Meshes[id] = p.Bake(material);
    }

    /// <summary>A leg with the bone in it, raw or brown from the fire.</summary>
    private static void Joint(Painter p, bool done)
    {
        Color C(string hex) => Paint(hex);
        p.Shaft(new Vector3(-.16f, .07f, 0), new Vector3(.05f, .08f, 0), .017f, .02f, C("efe4cb"), 7);
        foreach (float z in new[] { -.016f, .016f }) p.Boulder(new Vector3(-.168f, .07f, z), .024f, C("efe4cb"), 1f, 0f, 2, 7, true);
        p.Boulder(new Vector3(.06f, .0f, 0), .098f, C(done ? "9a5426" : "c4574a"), .86f, 0f, 4, 11, true);
        p.Boulder(new Vector3(-.02f, .025f, 0), .066f, C(done ? "b36a33" : "d46f5e"), .86f, 0f, 3, 10, true);
        for (int i = 0; i < 4; i++) p.Beam(new Vector3(.0f + i * .036f, .125f + .025f * Mathf.Sin(i * 1.1f), -.05f), new Vector3(.012f + i * .036f, .125f + .025f * Mathf.Sin(i * 1.1f), .05f), .012f, .012f, C(done ? "5e2f16" : "efc9b4"));
    }

    // The bands join successive rings of a profile. For a key bow, the inside point travels along the hoop.
    private static void Skin(Painter p, int sides, int bands, Vector3 inside,
        System.Func<int, float, Vector3> point, System.Func<int, float, Color> tint, float hollow = 0)
    {
        for (int j = 0; j < bands; j++)
            for (int i = 0; i < sides; i++)
            {
                float a = Mathf.Tau * i / sides, b = Mathf.Tau * (i + 1) / sides;
                var col = tint(j, (a + b) * .5f);
                var lo = point(j, a);
                var hi = point(j + 1, b);
                var core = inside;
                if (hollow > 0) core += new Vector3(Mathf.Cos((a + b) / 2), Mathf.Sin((a + b) / 2), 0) * hollow;
                p.Face(lo, point(j, b), hi, core, col);
                p.Face(lo, hi, point(j + 1, a), core, col);
            }
    }

    private static void Leaf(Painter p, Vector3 stem, Vector3 tip, float width)
    {
        var mid = stem.Lerp(tip, .45f) + Up(width * .46f);
        var w = (tip - stem).Cross(Vector3.Up).Normalized() * width;
        p.Tri(stem, mid + w, tip, Paint("63943c"));
        p.Tri(stem, mid - w, tip, Paint("99bc41"));
    }

    private static void Apple(Painter p)
    {
        (float Y, float R)[] curve = { (.012f, 0), (.002f, .028f), (.008f, .047f), (.028f, .064f), (.058f, .078f),
            (.092f, .085f), (.12f, .082f), (.142f, .068f), (.154f, .047f), (.151f, .028f), (.134f, 0) };
        Vector3 Point(int j, float a)
        {
            var (y, r) = curve[j];
            float lobe = Mathf.Cos(5f * a + .4f);
            return Radial(a) * (r * (1f + .025f * lobe)) + Up(y + (j == 1 ? -.002f : j is 8 or 9 ? .004f : 0f) * lobe);
        }
        var red = Paint("d63228");
        Skin(p, 20, curve.Length - 1, Up(.08f), Point, (j, a) =>
            red.Lerp(Paint("ff8047"), .15f + .11f * Mathf.Sin(a * 3f) + (j == 8 ? .18f : 0)) * (j < 3 || j == 9 ? .64f : 1f));
        var stem = new Vector3(.014f, .205f, 0);
        p.Shaft(Up(.132f), stem, .008f, .005f, Wood, 6);
        Leaf(p, Up(.166f) + Vector3.Right * .007f, new Vector3(.098f, .199f, .012f), .032f);
        var gloss = new Vector3(-.033f, .119f, .075f);
        p.Quad(gloss + new Vector3(-.005f, -.012f, .003f), gloss - Vector3.Right * .006f,
            gloss + new Vector3(.005f, .012f, -.004f), gloss + new Vector3(.006f, 0, .006f), Paint("ffab88"));
    }

    private static void Berries(Painter p)
    {
        var fork = Up(.145f);
        p.Shaft(fork, fork + new Vector3(.012f, .04f, -.005f), .007f, .005f, Moss, 5);
        for (int i = 0; i < 3; i++)
            Leaf(p, fork, fork + Radial(.3f + 2.1f * i) * .105f + Up(i == 2 ? .018f : .039f), .033f);
        for (int i = 0; i < 7; i++)
        {
            var d = Radial(i < 4 ? i * Mathf.Pi / 2f + .12f : i * Mathf.Tau / 3f + .65f);
            var at = d * (i < 4 ? .053f : .038f) + Up(i < 4 ? .096f : .036f);
            if (i < 4) p.Shaft(fork, at, .004f, .003f, Moss, 4);
            var fruit = Paint(i % 3 == 0 ? "72459e" : i % 3 == 1 ? "53338a" : "493072");
            Skin(p, 10, 6, at, (j, a) => at + .036f * (Radial(a) * Mathf.Sin(j * Mathf.Pi / 6f) + Up(Mathf.Cos(j * Mathf.Pi / 6f))),
                (j, a) => fruit * (1.24f - j * .13f));
            var shine = (d + Up(.7f) + d.Cross(Vector3.Up) * .35f).Normalized();
            p.Shaft(at + shine * .031f, at + shine * .0365f, .01f, .006f, Paint("d4baff"), 6);
            p.Shaft(at + d * .031f, at + d * .037f, .007f, .004f, Paint("291840"), 5);
        }
    }

    private static void Bread(Painter p)
    {
        // Three scores cut into the crust. The diagonal sections close again along the underside.
        float[] cuts = { -1, -.94f, -.78f, -.57f, -.5f, -.43f, -.24f, -.07f, 0, .07f, .24f, .43f, .5f, .57f, .78f, .94f, 1 };
        Vector3 Point(int j, float a)
        {
            float x = cuts[j], r = Mathf.Sqrt(1f - x * x), h = Mathf.Sin(a), z = r * Mathf.Cos(a);
            float depth = j is 4 or 8 or 12 ? .014f * Mathf.SmoothStep(.42f, .95f, h) : 0f;
            return new Vector3(.157f * x + .032f * z * r, .058f + r * (h < 0f ? .058f : .085f) * h - depth, .104f * z);
        }
        Color Crust(int j, float a)
        {
            float h = Mathf.Sin(a);
            if (h > .55f && j is 3 or 4 or 7 or 8 or 11 or 12) return Paint(j % 2 == 0 ? "a65225" : "ffe4a3");
            return Paint(h < -.15f ? "a35329" : h < .5f ? "cf7934" : "e9aa56") * p.Range(.92f, 1.06f);
        }
        Skin(p, 20, cuts.Length - 1, Up(.058f), Point, Crust);
    }

    private static void Fish(Painter p)
    {
        (float X, float R)[] body = { (-.19f, 0), (-.165f, .036f), (-.132f, .055f), (-.095f, .064f), (-.086f, .066f),
            (-.04f, .072f), (.012f, .067f), (.06f, .052f), (.096f, .032f), (.134f, .016f), (.145f, 0) };
        Vector3 Point(int j, float a)
        {
            var (x, r) = body[j];
            float y = Mathf.Sin(a);
            return new Vector3(x - (j is 3 or 4 ? .022f : .009f) * r / .07f * y * y, .072f + y * r, .59f * r * Mathf.Cos(a));
        }
        Color SkinColour(int j, float a)
        {
            float y = Mathf.Sin(a);
            if (j == 3) return Paint("68331c");
            return Paint(y > .7f ? "653421" : y > .33f ? "a65222" : y > -.28f ? "dc8739" : y > -.72f ? "f4b65c" : "f4d691");
        }
        Skin(p, 16, body.Length - 1, new Vector3(-.04f, .072f, 0), Point, SkinColour);
        var fin = Paint("8a4020");
        foreach (int side in new[] { -1, 1 })
        {
            // Two flukes with a notched trailing edge and a thin ridge along each ray.
            var root = new Vector3(.115f, .072f + side * .012f, 0);
            var outer = new Vector3(.213f, .072f + side * .069f, 0);
            var notch = new Vector3(.178f, .072f, 0);
            var ridge = outer.Lerp(notch, .48f) + Vector3.Back * .006f;
            p.Tri(root, outer, ridge, fin);
            p.Tri(root, ridge, notch, Paint("c56c29"));
            p.Tri(root, notch, new Vector3(.115f, .072f, 0), fin);
            var eye = new Vector3(-.14f, .088f, .026f * side);
            var outwards = new Vector3(-.3f, .14f, side);
            p.Shaft(eye, eye + outwards * .009f, .016f, .013f, Gold, 10);
            p.Shaft(eye + outwards * .009f, eye + outwards * .012f, .01f, .009f, Paint("261722"), 9);
            var wing = new Vector3(-.077f, .064f, .038f * side);
            p.Tri(wing, wing + new Vector3(.055f, -.032f, .015f * side), wing + new Vector3(.046f, .007f, .013f * side), fin);
            for (int j = 5; j <= 7; j++)
                for (int k = -2; k < 2; k++)
                {
                    Vector3 Mark(int n) => Point(j, (side < 0 ? Mathf.Pi : 0) + n * Mathf.Pi / 8f) + new Vector3(.01f - .003f * n * n, 0, .002f * side);
                    var w = Vector3.Right * .006f;
                    p.Quad(Mark(k), Mark(k + 1), Mark(k + 1) + w, Mark(k) + w, Paint("90441f"));
                }
        }
        p.Tri(new Vector3(-.062f, .135f, 0), new Vector3(.022f, .174f, .004f), new Vector3(.051f, .119f, 0), fin);
    }

    private static void RingCaps(Painter p)
    {
        foreach (var (x, z, k) in new[] { (0f, 0f, 1f), (.11f, .05f, .62f), (-.07f, .1f, .5f) })
        {
            var at = new Vector3(x, 0, z);
            p.Shaft(at, at + Up(.13f * k), .028f * k, .019f * k, Paint("e9dcc0"), 8);
            p.Shaft(at + Up(.085f * k), at + Up(.1f * k), .045f * k, .026f * k, Paint("f4ead2"), 10);
            var cap = at + Up(.119f * k);
            (float Y, float R)[] rim = { (-.006f, 0), (0, .104f), (.022f, .1f), (.046f, .084f), (.059f, .07f), (.076f, .04f), (.081f, 0) };
            Skin(p, 16, rim.Length - 1, cap + Up(.02f * k), (j, a) => cap + (Radial(a) * rim[j].R + Up(rim[j].Y)) * k,
                (j, a) => Paint(j switch { 0 => "e7b893", 1 => "762041", 2 => "9b305c", 3 => "ffe1c7", _ => "c54d73" }));
        }
    }

    private static void Bulb(Painter p)
    {
        (float Y, float R)[] husk = { (.019f, 0), (.034f, .053f), (.071f, .085f), (.11f, .079f), (.15f, .045f), (.193f, .014f), (.2f, 0) };
        Skin(p, 24, husk.Length - 1, Up(.085f), (j, a) =>
            Up(husk[j].Y) + Radial(a + j * .11f) * husk[j].R * (1f + .075f * Mathf.Cos(6f * a)),
            (j, a) => Paint((j is 2 or 3) && Mathf.Cos(a * 6f) < -.6f ? "bea0ff" : Mathf.Cos(a * 6f) < 0 ? "8866de" : "52399d"));
        for (int i = 0; i < 5; i++)
        {
            var d = Radial(i * Mathf.Tau / 5f);
            p.Shaft(d * .032f, Up(.036f) + d * .018f, .002f, .006f, Paint("ad8859"), 5);
            var elbow = Up(.213f) + d * .025f;
            p.Shaft(Up(.176f), elbow, .012f, .009f, Paint("356064"), 5);
            p.Shaft(elbow, Up(.228f + .037f * (i % 2)) + d * .071f, .009f, 0, Paint("78b594"), 5);
        }
    }

    private static void Pocket(Painter p)
    {
        // The gusset narrows at the mouth. The flap hangs over the curved front.
        var edge = Paint("502a20");
        (float Y, float W, float D)[] rows = { (0, .089f, .025f), (.023f, .129f, .043f), (.058f, .148f, .053f),
            (.14f, .142f, .043f), (.236f, .121f, .025f), (.252f, .109f, .021f) };
        Vector3 Point(int j, float a)
        {
            var (y, w, d) = rows[j];
            float Round(float v) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), .54f);
            return new Vector3(w * Round(Mathf.Cos(a)), y, d * Round(Mathf.Sin(a)));
        }
        Skin(p, 16, rows.Length - 1, Up(.12f), Point, (j, a) =>
            Mathf.Abs(Mathf.Sin(a)) < .4f || j == 0 ? edge : Paint(j > 2 ? "8e462a" : "ac5c33"));
        foreach (int j in new[] { 0, 5 })
            for (int i = 0; i < 16; i++) p.Face(Up(rows[j].Y), Point(j, i * Mathf.Tau / 16), Point(j, (i + 1) * Mathf.Tau / 16), Up(.12f), edge);

        void Seam(Vector3 a, Vector3 b, int count)
        {
            for (int i = 0; i < count; i++)
                p.Beam(a.Lerp(b, (i + .15f) / count), a.Lerp(b, (i + .75f) / count), .0035f, .004f, Paint("f4c27b"));
        }
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 P(float x, float y, float z) => new(s * x, y, z);
            var mouth = P(.142f, .255f, .038f);
            var corner = P(.122f, .151f, .055f);
            var peak = P(0, .106f, .071f);
            var top = P(0, .265f, .051f);
            var fold = P(.135f, .244f, -.028f);
            p.Quad(fold, P(0, .25f, -.027f), top, mouth, Paint("be7347"));
            p.Tri(fold, mouth, corner, edge);
            p.Quad(mouth, corner, peak, top, Paint("7c3d27"));
            p.Beam(corner, peak, .011f, .012f, edge);
            p.Beam(mouth, corner, .01f, .01f, edge);
            Seam(P(.11f, .159f, .059f), P(.014f, .124f, .073f), 5);
            Seam(P(.124f, .244f, .044f), P(0, .253f, .054f), 6);
            Seam(P(.117f, .143f, .038f), P(.124f, .059f, .046f), 4);
            Seam(P(.124f, .059f, .046f), P(.093f, .032f, .045f), 2);
            Seam(P(.093f, .032f, .046f), P(0, .029f, .049f), 5);
        }
        p.Shaft(new(0, .145f, .057f), new(0, .145f, .075f), .031f, .027f, edge, 12);
        p.Shaft(new(0, .145f, .075f), new(0, .145f, .083f), .024f, .02f, Bronze, 12);
        p.Shaft(new(0, .145f, .083f), new(0, .145f, .09f), .02f, .012f, Gold, 12);
    }

    private static void Key(Painter p, bool bent)
    {
        var brass = Paint(bent ? "b77b3e" : "efb34f");
        var bow = Up(.296f);
        Skin(p, 18, 8, bow, (j, a) =>
        {
            float b = j * Mathf.Tau / 8;
            var spoke = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
            return bow + spoke * (.054f + .015f * Mathf.Cos(b)) + Vector3.Back * (.013f * Mathf.Sin(b));
        }, (j, a) => j is 1 or 6 ? Gold : j is 3 or 4 ? brass * .55f : brass, .054f);
        var joint = Up(.13f);
        var foot = Vector3.Right * (bent ? .042f : 0);
        p.Shaft(joint, Up(.25f), .014f, .018f, brass, 9);
        p.Shaft(foot + Up(.005f), joint + Up(.01f), .016f, .014f, brass, 9);
        foreach (float h in new[] { .133f, .203f, .224f })
        {
            p.Shaft(Up(h), Up(h + .014f), .024f, .022f, brass * .62f, 10);
            p.Shaft(Up(h + .005f), Up(h + .013f), .026f, .024f, Gold, 10);
        }
        foreach (int i in new[] { 0, 1 })
        {
            var tooth = foot.Lerp(joint, .19f + i * .36f);
            p.Beam(tooth, tooth + Vector3.Right * (.066f - i * .016f), .023f, .023f, brass);
            p.Block(tooth + new Vector3(.05f - i * .016f, -.016f, 0), new(.018f, .038f, .024f), brass, rough: 0);
        }
        if (!bent) return;
        var tie = new Vector3(-.081f, .218f, 0);
        p.Shaft(tie, new(-.036f, .262f, .022f), .004f, .004f, Wood, 5);
        p.Shaft(tie, new(-.056f, .255f, -.016f), .004f, .004f, Wood, 5);
        p.At = new Transform3D(new Basis(Vector3.Back, -.32f), tie);
        p.Block(Up(-.104f), new(.069f, .109f, .01f), Paint("dab77d"), rough: .003f);
        p.Shaft(new(0, -.008f, 0), new(0, -.008f, .009f), .008f, .006f, Wood, 8);
        for (int j = 0; j < 4; j++)
            p.Block(new(-.004f, -.033f - j * .014f, .007f), new(j == 3 ? .026f : .048f, .004f, .002f), Wood, rough: 0);
    }

    // Use the same painted scene on the pieces and on the cellar wall. Each lost flame
    // leaves a charred plinth. The shadow creeps up from the centre in five ragged tongues.
    internal static void FadingLights(Painter p, int stage, float size)
    {
        Vector3 P(float x, float z, float lift) => new Vector3(x, lift, z) * size;
        float r = .075f + .071f * stage;
        var dark = Paint("0a0b1c");
        for (int k = 0; k < 5; k++)
        {
            var d = Radial(-Mathf.Pi / 2 + k * Mathf.Tau / 5) * size;
            var w = d.Cross(Vector3.Up);
            var lamp = d * .439f;
            Vector3 At(float x, float z, float y) => lamp + P(x, z, y);
            bool burning = k < 5 - stage;
            p.Tri(At(-.065f, .038f, .012f), At(.065f, .038f, .012f), At(0, .119f, .012f), burning ? Bronze : Paint("514762"));
            if (burning)
            {
                p.Ring(At(0, -.025f, .014f), .094f * size, .009f * size, Bronze, 14, .18f);
                p.Quad(At(0, -.149f, .016f), At(-.057f, -.026f, .016f), At(0, .046f, .016f), At(.057f, -.026f, .016f), Gold);
                p.Tri(At(-.026f, 0, .019f), At(.026f, 0, .019f), At(.007f, -.08f, .019f), Chalk);
            }
            else
            {
                p.Tri(d * r * .58f, d * .465f + w * .026f, d * r + w * .12f, Paint("7155a9"));
                p.Tri(d * r * .61f + Up(.003f * size), d * .494f, d * r - w * .15f, dark);
            }
        }
        r *= size;
        p.Ring(Up(.005f * size), r, r, dark, 24);
        p.Ring(Up(.008f * size), r, .021f * size, Paint("9176d7"), 24, .08f);
        p.Ring(Up(.009f * size), r * .79f, .01f * size, Paint("463c69"), 20, .32f);
    }

    private static void Plaster(Painter p, int n)
    {
        const int count = 13;
        var edges = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            float a = i * Mathf.Tau / count + n;
            edges[i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * p.Range(.143f, .182f);
        }
        var center = Up(-edges.Min(v => v.Y));
        for (int i = 0; i < count; i++)
        {
            var u = edges[i];
            var v = edges[(i + 1) % count];
            var a = center + u;
            var b = center + v;
            var c = center + u * .91f + Vector3.Back * .024f;
            var d = center + v * .91f + Vector3.Back * .024f;
            var col = Paint("d9c59e") * p.Range(.64f, 1.1f);
            p.Face(a, b, d, center - Vector3.Back * .01f, col);
            p.Face(a, d, c, center, col * .87f);
            p.Face(c, d, center + Vector3.Back * .024f, center, Paint("172641") * p.Range(.84f, 1.07f));
            p.Face(a, b, b + Vector3.Forward * .018f, center, col * .72f);
            p.Face(a, b + Vector3.Forward * .018f, a + Vector3.Forward * .018f, center, col * .84f);
            p.Face(a + Vector3.Forward * .018f, b + Vector3.Forward * .018f, center + Vector3.Forward * .018f, center, Paint("948575"));
            if (i % 3 == 1) p.Tri(c, c.Lerp(d, .26f), c.Lerp(center + Vector3.Back * .027f, .24f), col);
        }
        p.At = new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2), center + Vector3.Back * .026f);
        FadingLights(p, n + 2, .213f);
    }
}
