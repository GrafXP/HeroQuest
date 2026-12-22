using System.Collections.Generic;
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

    /// <summary>The model of an item, standing on its origin. Arms are larger than life by grand.</summary>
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
            case "heart_vessel": VaultKit.Make("HeartVessel", root, Up(.8f)); break;
            case "breath_vessel": VaultKit.Make("BreathVessel", root, Up(.72f)); break;
            default:
                root.AddChild(new MeshInstance3D { Mesh = Of(id) });
                break;
        }
        return root;
    }

    private static Mesh Of(string id)
    {
        if (Meshes.TryGetValue(id, out var found)) return found;
        var p = new Painter(id.Length * 37 + id[0]);
        void Ball(Vector3 at, float r, Color col, float flat = 1f) => p.Boulder(at, r, col, flat, 0f, 3, 9, true);
        Color C(string hex) => Paint(hex);
        switch (id)
        {
            case "apple":
                Ball(Up(.085f), .085f, C("d9473a"), .92f);
                p.Shaft(Up(.15f), new Vector3(.012f, .205f, 0), .009f, .006f, C("6b4630"), 5);
                p.Tri(Up(.17f), new Vector3(.03f, .205f, .035f), new Vector3(.085f, .19f, 0), C("7fae3e"));
                p.Tri(Up(.17f), new Vector3(.085f, .19f, 0), new Vector3(.03f, .185f, -.035f), C("5f8f38"));
                break;
            case "berries":
                foreach (var (x, y, z) in new[] { (-.05f, .05f, .02f), (.045f, .045f, .035f), (0f, .055f, -.05f), (.01f, .11f, 0f), (-.045f, .1f, -.03f) }) Ball(new Vector3(x, y, z), .046f, C("5a3f94"));
                for (int i = 0; i < 3; i++) { var d = Radial(i * 2.1f) * .12f; p.Quad(Up(.13f), Up(.16f) + d * .5f + d.Cross(Vector3.Up) * .3f, Up(.12f) + d, Up(.16f) + d * .5f - d.Cross(Vector3.Up) * .3f, C("6f9f42")); }
                break;
            case "bread":
                p.Boulder(Up(.075f), .15f, C("cf8f4a"), .52f, 0f, 4, 10, true);
                for (int i = -1; i <= 1; i++) p.Beam(new Vector3(i * .075f - .02f, .148f, -.06f), new Vector3(i * .075f + .02f, .148f, .06f), .018f, .018f, C("8f5a2c"));
                break;
            case "jerky":
                for (int i = 0; i < 3; i++) p.Beam(new Vector3(-.13f, .02f + i * .024f, i * .03f - .03f), new Vector3(.13f, .03f + i * .024f, .02f - i * .02f), .06f, .02f, C(i == 1 ? "93402f" : "6b2a22"));
                p.Ring(Up(.05f), .03f, .012f, C("c4ac7c"), 10);
                break;
            case "fish":
                p.Shaft(new Vector3(-.17f, .05f, 0), new Vector3(-.03f, .055f, 0), .012f, .055f, C("b8712f"), 7);
                p.Shaft(new Vector3(-.03f, .055f, 0), new Vector3(.13f, .05f, 0), .055f, .016f, C("d99a4e"), 7);
                p.Face(new Vector3(.12f, .05f, 0), new Vector3(.21f, .11f, 0), new Vector3(.21f, 0, 0), new Vector3(.15f, .05f, 1), C("9a5a26"));
                p.Face(new Vector3(.12f, .05f, 0), new Vector3(.21f, .11f, 0), new Vector3(.21f, 0, 0), new Vector3(.15f, .05f, -1), C("9a5a26"));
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
            case "ringcap":
                foreach (var (x, z, k) in new[] { (0f, 0f, 1f), (.11f, .05f, .62f), (-.07f, .1f, .5f) })
                {
                    var at = new Vector3(x, 0, z);
                    p.Shaft(at, at + Up(.13f * k), .028f * k, .022f * k, C("e9dcc0"), 7);
                    p.Shaft(at + Up(.085f * k), at + Up(.095f * k), .045f * k, .04f * k, C("f4ead2"), 9);
                    p.Shaft(at + Up(.12f * k), at + Up(.15f * k), .105f * k, .09f * k, C("8c2f56"), 11);
                    p.Shaft(at + Up(.15f * k), at + Up(.2f * k), .09f * k, .02f * k, C("b14a76"), 11);
                }
                break;
            case "nightbulb":
                Ball(Up(.08f), .085f, C("6a52b8"), 1.05f);
                Ball(new Vector3(0, .085f, .035f), .058f, C("cbb8ff"), 1.1f);
                for (int i = 0; i < 3; i++) p.Spray(Up(.15f), Radial(i * 2.1f) * .5f + Up(1), .13f, C("7fae3e"));
                break;
            case "den_key" or "yard_key":
                var metal = C(id == "den_key" ? "b8894a" : "ffd27a");
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.Tau / 10f, b = (i + 1) * Mathf.Tau / 10f;
                    p.Shaft(new Vector3(Mathf.Cos(a) * .055f, .3f + Mathf.Sin(a) * .055f, 0), new Vector3(Mathf.Cos(b) * .055f, .3f + Mathf.Sin(b) * .055f, 0), .013f, .013f, metal, 5);
                }
                p.Shaft(Up(.25f), Up(.03f), .014f, .014f, metal, 6);
                foreach (float y in new[] { .05f, .1f }) p.Block(new Vector3(.032f, y - .015f, 0), new Vector3(.06f, .03f, .018f), metal, rough: 0);
                break;
            case "shard_1" or "shard_2" or "shard_3":
                int n = id[^1] - '1';
                float[] radii = { .17f, .14f, .18f, .15f, .175f, .13f, .165f };
                Vector3 E(int i, float k, float z) => Up(.19f) + new Vector3(Mathf.Cos(i * Mathf.Tau / 7f + n * .7f), Mathf.Sin(i * Mathf.Tau / 7f + n * .7f), 0) * radii[(i + n * 2) % 7] * k + new Vector3(0, 0, z);
                var inside = Up(.19f);
                for (int i = 0; i < 7; i++)
                {
                    int k = (i + 1) % 7;
                    p.Face(E(i, 1, .025f), E(k, 1, .025f), Up(.19f) + new Vector3(0, 0, .025f), inside, C("142133"));
                    p.Face(E(i, 1, -.025f), E(k, 1, -.025f), Up(.19f) + new Vector3(0, 0, -.025f), inside, C("8d8578"));
                    p.Face(E(i, 1, .025f), E(k, 1, .025f), E(k, 1, -.025f), inside, C("a49c8c"));
                    p.Face(E(i, 1, .025f), E(k, 1, -.025f), E(i, 1, -.025f), inside, C("a49c8c"));
                }
                var face = new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2f), new Vector3(0, .19f, .027f));
                p.At = face;
                p.Ring(Vector3.Zero, .04f + n * .025f, .014f, C("8a72e8"), 18);
                for (int i = 0; i < 3 - n; i++) p.Ring(Radial(i * 2.1f - 2.5f) * .1f, .018f, .018f, C("ffd27a"), 8);
                p.At = Transform3D.Identity;
                break;
            case "pocket":
                p.Block(Vector3.Zero, new Vector3(.3f, .26f, .1f), C("8f6242"), taper: .12f);
                p.Block(new Vector3(0, .15f, .012f), new Vector3(.32f, .13f, .1f), C("6b4630"), taper: .06f);
                p.Shaft(new Vector3(0, .17f, .055f), new Vector3(0, .17f, .08f), .024f, .02f, Gold, 8);
                break;
            default:
                Ball(Up(.1f), .1f, Chalk);
                break;
        }
        _paint ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        return Meshes[id] = p.Bake(_paint);
    }
}
