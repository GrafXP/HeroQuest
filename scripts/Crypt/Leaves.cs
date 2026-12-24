using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Dungeon;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Crypt;

/// <summary>The five leaves of the paper theatre: oak, fern, ivy, thorn and willow. Each has a shape and a colour.</summary>
public static class Leaf
{
    public const int Oak = 0, Fern = 1, Ivy = 2, Thorn = 3, Willow = 4, All = 5;
    public static readonly Color[] Tints = { new("e0912c"), new("86c94f"), new("2fb6a6"), new("dd4a3c"), new("a5b9f2") };

    /// <summary>A leaf of half height s in the XY plane of the painter, seen from +Z. at: its middle.</summary>
    public static void Draw(Painter p, int kind, Vector3 at, float s, Color col)
    {
        Vector3 P(float x, float y, float z = 0f) => at + new Vector3(x * s, y * s, z);
        void Tri(Vector3 a, Vector3 b, Vector3 c, Color tint) => p.Face(a, b, c, a + Vector3.Forward, tint);
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint) { Tri(a, b, c, tint); Tri(a, c, d, tint); }
        void Blade((float X, float Y)[] edge, float lean = 0f)
        {
            for (int i = 0; i + 1 < edge.Length; i++)
                foreach (int k in new[] { -1, 1 })
                {
                    var (x0, y0) = edge[i];
                    var (x1, y1) = edge[i + 1];
                    Quad(P(lean * y0, y0), P(lean * y0 + k * x0, y0), P(lean * y1 + k * x1, y1), P(lean * y1, y1), col * (k > 0 ? 1f : .84f));
                }
        }
        void Stem(float y0, float y1) => Quad(P(-.035f, y0, .004f), P(.035f, y0, .004f), P(.02f, y1, .004f), P(-.02f, y1, .004f), col * .6f);
        switch (kind)
        {
            case Oak:
                Blade(new[] { (.05f, -.72f), (.2f, -.62f), (.36f, -.5f), (.2f, -.38f), (.52f, -.16f), (.5f, -.04f), (.28f, .06f), (.56f, .3f), (.5f, .42f), (.26f, .46f), (.36f, .72f), (.24f, .88f), (0f, 1f) });
                Stem(-1f, .7f);
                break;
            case Fern:
                Stem(-1f, 1f);
                for (int i = 0; i < 9; i++)
                {
                    float y = -.72f + i * .19f, far = .62f * Sin(Pi * (.2f + .72f * i / 9f));
                    foreach (int k in new[] { -1, 1 }) Quad(P(0, y - .05f), P(k * far * .6f, y + .06f), P(k * far, y + .24f), P(k * far * .4f, y + .15f), col * (k > 0 ? 1f : .84f));
                }
                break;
            case Ivy:
                var star = new[] { (0f, 1f), (.24f, .34f), (.92f, .42f), (.42f, -.06f), (.66f, -.62f), (.12f, -.4f), (0f, -.46f) };
                for (int i = 0; i + 1 < star.Length; i++) foreach (int k in new[] { -1, 1 }) Tri(P(0, 0), P(k * star[i].Item1, star[i].Item2), P(k * star[i + 1].Item1, star[i + 1].Item2), col * (k > 0 ? 1f : .84f));
                Stem(-1f, .3f);
                break;
            case Thorn:
                Quad(P(-.09f, -1f), P(.09f, -1f), P(.03f, 1f), P(-.03f, 1f), col * .8f);
                for (int i = 0; i < 5; i++) { int k = i % 2 == 0 ? 1 : -1; float y = -.7f + i * .34f; Tri(P(0, y - .17f), P(0, y + .17f), P(k * .62f, y + .2f), col * (k > 0 ? 1f : .84f)); }
                break;
            default:
                Blade(new[] { (.02f, -.84f), (.13f, -.5f), (.17f, -.05f), (.13f, .45f), (0f, 1f) }, .22f);
                foreach (var (y, k) in new[] { (-.6f, 1f), (-.3f, -1f), (.02f, 1f), (.3f, -1f) }) Quad(P(y * .22f, y), P(y * .22f + k * .2f, y + .02f), P(y * .22f + k * .56f, y + .34f), P(y * .22f + k * .16f, y + .18f), col * (k > 0 ? 1f : .84f));
                break;
        }
    }

    private static readonly StandardMaterial3D[] _lit = new StandardMaterial3D[All], _dim = new StandardMaterial3D[All];
    /// <summary>Glass in the colour of a leaf, with light in it or without.</summary>
    public static StandardMaterial3D Glass(int kind, bool lit)
    {
        ref var one = ref (lit ? ref _lit[kind] : ref _dim[kind]);
        return one ??= lit
            ? new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Tints[kind].Lerp(Colors.White, .18f) * 1.35f }
            : new StandardMaterial3D { AlbedoColor = Tints[kind].Darkened(.72f), Roughness = .25f };
    }

    /// <summary>A round plate of slate with a leaf on it. +Z looks at the reader.</summary>
    public static void Plate(Painter p, Transform3D at, int kind, float s = .42f)
    {
        var outer = p.At;
        p.At = at;
        p.Shaft(new Vector3(0, 0, -.06f), new Vector3(0, 0, 0f), s * 1.42f, s * 1.42f, Paint("3b3a36"), 18);
        for (int i = 0; i < 18; i++) p.Shaft(new Vector3(Cos(i * Tau / 18f), Sin(i * Tau / 18f), 0) * s * 1.42f, new Vector3(Cos((i + 1) * Tau / 18f), Sin((i + 1) * Tau / 18f), 0) * s * 1.42f, .03f, .03f, Bronze, 5);
        Draw(p, kind, new Vector3(0, 0, .02f), s, Tints[kind].SrgbToLinear());
        p.At = outer;
    }
}

/// <summary>
/// Two drums with three perforated screens each, one behind the other. A leaf is lit when both screens in the light have
/// its slit. It knows nothing about roots: whoever wants to know asks Lit.
/// </summary>
public sealed class LeafSet
{
    /// <summary>Seed, Shoot and Tree. In the order oak, fern, ivy, thorn, willow.</summary>
    public static readonly bool[][] Front = { Of("BCD"), Of("ABD"), Of("ABCE") }, Rear = { Of("CDE"), Of("ABCD"), Of("ACD") };
    private static bool[] Of(string open) => "ABCDE".Select(c => open.Contains(c)).ToArray();

    /// <summary>The faces that stand in the light, or are on their way there.</summary>
    public int F { get; private set; }
    public int R { get; private set; }
    /// <summary>What can be seen now: a new face counts from the middle of its turn.</summary>
    public int ShownF { get; private set; }
    public int ShownR { get; private set; }
    /// <summary>One leaf may be covered by hand, in the small copy.</summary>
    public int Covered = -1;
    public event Action Changed;
    private float _f, _r;

    public LeafSet(int f = 0, int r = 0) => (F, R, ShownF, ShownR) = (f, r, f, r);
    public bool Lit(int leaf) => leaf != Covered && Front[ShownF][leaf] && Rear[ShownR][leaf];
    public string Letters => string.Concat(Enumerable.Range(0, Leaf.All).Where(Lit).Select(i => "ABCDE"[i]));
    public void TurnFront() { F = (F + 1) % 3; _f = .45f; }
    public void TurnRear() { R = (R + 1) % 3; _r = .45f; }
    public void Set(int f, int r) { (F, R, ShownF, ShownR) = (f, r, f, r); Changed?.Invoke(); }
    public void Cover(int leaf) { Covered = leaf; Changed?.Invoke(); }

    public void Tick(float dt)
    {
        bool before = _f > 0f || _r > 0f;
        (_f, _r) = (_f - dt, _r - dt);
        if (!before) return;
        int f = _f <= 0f ? F : ShownF, r = _r <= 0f ? R : ShownR;
        if (f == ShownF && r == ShownR) return;
        (ShownF, ShownR) = (f, r);
        Changed?.Invoke();
    }
}

/// <summary>
/// The lantern and its two drums. Light goes along local -Z. Each drum is a post with three screens around it, like a
/// revolving door; one of them stands in the light. Between them one sees which of the five rays goes on.
/// </summary>
public partial class LeafDrums : Node3D
{
    public LeafSet Set_;
    public float Size = 1f;
    private readonly Node3D[] _drums = new Node3D[2];
    private readonly MeshInstance3D[,] _rays = new MeshInstance3D[3, Leaf.All];
    private readonly float[] _turn = new float[2];
    /// <summary>Along the way of the light, before the scale: lantern, drum, drum, lenses.</summary>
    public const float FrontAt = -1.6f, RearAt = -3.4f, Lens = -5f, Wide = 2.9f, High = 2.3f;
    private static float X(int leaf) => (leaf - 2) * .54f;

    public override void _Ready()
    {
        Scale = Vector3.One * Size;
        var paint = new Painter(721);
        // The lantern: a house of bronze with a wide window.
        paint.Block(new Vector3(0, -1.5f, .55f), new Vector3(3f, .3f, 1.5f), Dark, rough: .004f);
        paint.Block(new Vector3(0, -1.2f, .75f), new Vector3(2.9f, 2.4f, 1f), Bronze * .8f, rough: .006f);
        paint.Block(new Vector3(0, 1.2f, .7f), new Vector3(3.1f, .26f, 1.3f), Gold, rough: .004f, taper: .1f);
        foreach (int s in new[] { -1, 1 }) paint.Block(new Vector3(s * 1.46f, -1.2f, .2f), new Vector3(.12f, 2.4f, .2f), Gold, rough: .003f);
        for (int i = 0; i < 3; i++) paint.Shaft(new Vector3((i - 1) * .8f, 1.46f, .8f), new Vector3((i - 1) * .8f, 1.9f, .8f), .16f, .1f, Bronze, 9);
        // Five lenses at the far end, each with its leaf.
        paint.Block(new Vector3(0, -1.5f, Lens - .3f), new Vector3(3f, .3f, .5f), Dark, rough: .004f);
        for (int i = 0; i < Leaf.All; i++)
        {
            paint.Shaft(new Vector3(X(i), 0, Lens + .02f), new Vector3(X(i), 0, Lens - .5f), .24f, .16f, Bronze, 12);
            paint.Shaft(new Vector3(X(i), -1.3f, Lens - .3f), new Vector3(X(i), -.1f, Lens - .3f), .05f, .05f, Bronze, 6);
            Leaf.Plate(paint, new Transform3D(new Basis(Vector3.Up, Pi / 2f), new Vector3(X(i), .74f, Lens - .3f)), i, .2f);
        }
        AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
        AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(2.7f, 1.7f), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, .93f, .72f) * 1.4f, CullMode = BaseMaterial3D.CullModeEnum.Disabled } }, Position = new Vector3(0, 0, .24f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        VaultKit.Light(this, new Vector3(0, .6f, -.8f), new Color("ffe2a8"), 9f, 1.9f);
        for (int d = 0; d < 2; d++)
        {
            // The post stands beside the light, so that one screen crosses it.
            AddChild(_drums[d] = new Node3D { Position = new Vector3(-Wide / 2f - .1f, 0, d == 0 ? FrontAt : RearAt) });
            var faces = d == 0 ? LeafSet.Front : LeafSet.Rear;
            paint.Shaft(Up(-1.5f), Up(1.6f), .11f, .11f, Dark, 10);
            foreach (float y in new[] { -1.5f, 1.3f }) paint.Shaft(Up(y), Up(y + .16f), .24f, .24f, Gold, 12);
            for (int f = 0; f < 3; f++)
            {
                paint.At = new Transform3D(new Basis(Vector3.Up, f * Tau / 3f), Vector3.Zero);
                var wood = d == 0 ? Paint("a2653a") : Paint("5b7466");
                // Rims and bars leave five slits; the closed ones have a board in them.
                foreach (float y in new[] { -1.15f, .95f }) paint.Block(new Vector3(.1f + Wide / 2f, y, 0), new Vector3(Wide, .2f, .09f), wood * .8f, rough: .004f);
                for (int i = 0; i <= Leaf.All; i++) paint.Block(new Vector3(.1f + Wide / 2f + X(i) - .27f, -1f, 0), new Vector3(i is 0 or Leaf.All ? .2f : .1f, 2f, .08f), wood, rough: .003f);
                for (int i = 0; i < Leaf.All; i++)
                {
                    var at = new Vector3(.1f + Wide / 2f + X(i), 0, 0);
                    if (!faces[f][i]) paint.Block(at - Up(1f), new Vector3(.48f, 2f, .05f), wood * .92f, rough: .004f);
                    foreach (int s in new[] { -1, 1 })
                    {
                        paint.At = new Transform3D(new Basis(Vector3.Up, f * Tau / 3f + (s < 0 ? Pi : 0f)), new Basis(Vector3.Up, f * Tau / 3f) * (at + new Vector3(0, .78f, s * .05f)));
                        Leaf.Draw(paint, i, Vector3.Zero, .15f, faces[f][i] ? Leaf.Tints[i].SrgbToLinear() : wood * .5f);
                        paint.At = new Transform3D(new Basis(Vector3.Up, f * Tau / 3f), Vector3.Zero);
                    }
                }
            }
            paint.At = Transform3D.Identity;
            _drums[d].AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
            _turn[d] = -(d == 0 ? Set_.F : Set_.R) * Tau / 3f;
            _drums[d].Rotation = new Vector3(0, _turn[d], 0);
        }
        // Lantern to front, front to rear, rear to lens.
        var shader = GD.Load<Shader>("res://shaders/lightbeam.gdshader");
        var stops = new[] { .2f, FrontAt, RearAt, Lens };
        for (int k = 0; k < 3; k++)
            for (int i = 0; i < Leaf.All; i++)
            {
                var ray = new ShaderMaterial { Shader = shader };
                ray.SetShaderParameter("tint", k == 0 ? new Color("fff2cc") : Leaf.Tints[i].Lerp(new Color("fff2cc"), k == 1 ? .55f : .15f));
                ray.SetShaderParameter("power", 1.3f);
                AddChild(_rays[k, i] = new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = .17f, BottomRadius = .17f, Height = stops[k] - stops[k + 1], RadialSegments = 12, Rings = 1, CapTop = false, CapBottom = false, Material = ray },
                    Position = new Vector3(X(i), 0, (stops[k] + stops[k + 1]) / 2f), Rotation = new Vector3(Pi / 2f, 0, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });
            }
        Set_.Changed += Glow;
        Glow();
    }

    private void Glow()
    {
        for (int i = 0; i < Leaf.All; i++)
        {
            _rays[1, i].Visible = LeafSet.Front[Set_.ShownF][i];
            _rays[2, i].Visible = LeafSet.Front[Set_.ShownF][i] && LeafSet.Rear[Set_.ShownR][i];
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        for (int d = 0; d < 2; d++)
        {
            float want = -(d == 0 ? Set_.F : Set_.R) * Tau / 3f, off = AngleDifference(_turn[d], want);
            if (Abs(off) < .001f) continue;
            // It only ever turns one way, like the hand that pushes it.
            _turn[d] += -Min(PosMod(-off, Tau), 2.5f * (float)delta);
            _drums[d].Rotation = new Vector3(0, _turn[d], 0);
        }
    }
}

/// <summary>
/// What the drums do, on a board: the slits of the front one, those of the rear one, and below them the leaves for which
/// both are open. +Z looks at the reader.
/// </summary>
public partial class LeafBoard : Node3D
{
    public LeafSet Set_;
    public float Size = 1f;
    private readonly MeshInstance3D[,] _slits = new MeshInstance3D[2, Leaf.All];
    private readonly MeshInstance3D[] _leaves = new MeshInstance3D[Leaf.All];
    private static StandardMaterial3D _open, _shut;

    public override void _Ready()
    {
        _open ??= new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, .93f, .72f) * 1.25f };
        _shut ??= new StandardMaterial3D { AlbedoColor = new Color("2b2a28"), Roughness = 1f };
        Scale = Vector3.One * Size;
        var paint = new Painter(722);
        paint.Block(new Vector3(0, -1.35f, -.12f), new Vector3(3.9f, 2.7f, .16f), Paint("7b6a52"), rough: .006f);
        paint.Block(new Vector3(0, -1.5f, -.1f), new Vector3(4.2f, .2f, .26f), Bronze, rough: .004f);
        paint.Block(new Vector3(0, 1.32f, -.1f), new Vector3(4.2f, .2f, .26f), Bronze, rough: .004f);
        // The two combs, in the colours of the drums.
        foreach (var (y, col) in new[] { (.82f, Paint("a2653a")), (.12f, Paint("5b7466")) }) paint.Block(new Vector3(0, y - .27f, -.03f), new Vector3(3.6f, .54f, .05f), col, rough: .004f);
        for (int i = 0; i < Leaf.All; i++) for (int k = 0; k < 3; k++) paint.Beam(new Vector3((i - 2) * .7f, -.32f - k * .09f, -.02f), new Vector3((i - 2) * .7f, -.36f - k * .09f, -.02f), .035f, .02f, Gold);
        AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
        for (int i = 0; i < Leaf.All; i++)
        {
            for (int d = 0; d < 2; d++) AddChild(_slits[d, i] = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(.3f, .44f, .02f) }, Position = new Vector3((i - 2) * .7f, d == 0 ? .82f : .12f, .01f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            Leaf.Draw(paint, i, Vector3.Zero, .3f, Colors.White);
            AddChild(_leaves[i] = new MeshInstance3D { Mesh = paint.Bake(House.Look), Position = new Vector3((i - 2) * .7f, -.92f, .02f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        Set_.Changed += Glow;
        Glow();
    }

    private void Glow()
    {
        for (int i = 0; i < Leaf.All; i++)
        {
            _slits[0, i].MaterialOverride = LeafSet.Front[Set_.ShownF][i] ? _open : _shut;
            _slits[1, i].MaterialOverride = LeafSet.Rear[Set_.ShownR][i] ? _open : _shut;
            _leaves[i].MaterialOverride = Leaf.Glass(i, Set_.Lit(i));
        }
    }
}

/// <summary>Glass pipes that carry the light of each leaf through the house. One mesh for each leaf, wherever its pipes run.</summary>
public partial class LeafPipes : Node3D
{
    public LeafSet Set_;
    private readonly MeshInstance3D[] _glass = new MeshInstance3D[Leaf.All];
    private readonly Painter[] _paint = new Painter[Leaf.All];

    public LeafPipes() { for (int i = 0; i < Leaf.All; i++) _paint[i] = new Painter(723 + i); }

    public void Run(int leaf, float thick, params Vector3[] line)
    {
        for (int i = 0; i + 1 < line.Length; i++)
        {
            _paint[leaf].Shaft(line[i], line[i + 1], thick, thick, Colors.White, 7);
            _paint[leaf].Shaft(line[i + 1] - Up(thick), line[i + 1] + Up(thick), thick * 1.25f, thick * 1.25f, Colors.White, 7);
        }
    }

    public override void _Ready()
    {
        for (int i = 0; i < Leaf.All; i++)
            if (_paint[i].Points().Length > 0) AddChild(_glass[i] = new MeshInstance3D { Name = $"Pipe{"ABCDE"[i]}", Mesh = _paint[i].Bake(House.Look), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        Set_.Changed += Glow;
        Glow();
    }

    private void Glow() { for (int i = 0; i < Leaf.All; i++) if (_glass[i] != null) _glass[i].MaterialOverride = Leaf.Glass(i, Set_.Lit(i)); }
}
