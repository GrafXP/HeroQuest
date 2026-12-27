using System;
using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Lighthouse;
using HeroQuest.Player;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Crypt;

/// <summary>
/// The bud of a living root: it breathes, and it is what feels the light. A ray that meets it goes on behind it. A bud
/// in the shape of an open hand also feels a torch and a fire; one under glass only what falls on it.
/// </summary>
public partial class RootBud : Optic
{
    public bool Palm;
    /// <summary>Lies in stone, or is not there yet.</summary>
    public bool Hidden { get; set; }
    /// <summary>A ray meets it.</summary>
    public bool Ray { get; private set; }
    private bool _now;
    private Node3D _heart;
    private ShaderMaterial _skin;
    private float _time, _glow;
    private static Mesh _calyx, _hand, _case;

    public override void _Ready()
    {
        if (_calyx == null)
        {
            Color pink = Paint("d9b49c"), pale = Paint("e4d9bd"), tip = Paint("f6efd8");
            var paint = new Painter(701);
            for (int i = 0; i < 6; i++)
            {
                var d = new Basis(Vector3.Back, i * Tau / 6f) * Vector3.Right;
                var side = new Basis(Vector3.Back, Pi / 2f) * d;
                Vector3 a = d * .06f - Vector3.Back * .16f, b = d * .27f + Vector3.Back * .02f, c = d * .33f + Vector3.Back * .2f;
                paint.Face(a - side * .06f, a + side * .06f, b + side * .1f, Vector3.Zero, pink);
                paint.Face(a - side * .06f, b + side * .1f, b - side * .1f, Vector3.Zero, pink);
                paint.Face(b - side * .1f, b + side * .1f, c, Vector3.Zero, pale);
            }
            paint.Shaft(Vector3.Forward * .5f, Vector3.Forward * .1f, .1f, .15f, pale, 8);
            _calyx = paint.Bake(House.Look);
            // Five fingers around it: this one can be warmed by hand.
            for (int i = 0; i < 5; i++)
            {
                float a = -.35f + i * (Pi + .7f) / 4f;
                Vector3 d = new(Cos(a), Sin(a), 0);
                float far = i is 0 or 4 ? .4f : .56f;
                paint.Shaft(d * .2f, d * far * .75f + Vector3.Back * .1f, .06f, .05f, pale, 6);
                paint.Shaft(d * far * .74f + Vector3.Back * .1f, d * far + Vector3.Back * .24f, .05f, .022f, tip, 6);
            }
            _hand = paint.Bake(House.Look);
            foreach (int k in new[] { 0, 1, 2 })
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Tau / 12f, b = (i + 1) * Tau / 12f, r = k == 0 ? .42f : .4f, z = -.14f + .06f * k;
                    if (k < 2) paint.Shaft(new Vector3(Cos(a) * r, Sin(a) * r, z), new Vector3(Cos(b) * r, Sin(b) * r, z), .035f, .035f, Bronze, 5);
                    else if (i % 3 == 0) paint.Shaft(new Vector3(Cos(a) * r, Sin(a) * r, -.1f), new Vector3(0, 0, .4f), .02f, .02f, Bronze, 4);
                }
            _case = paint.Bake(House.Look);
        }
        AddChild(new MeshInstance3D { Mesh = _calyx });
        AddChild(new MeshInstance3D { Mesh = Palm ? _hand : _case });
        _skin = VaultKit.Pigment(new Color("f3b7a0"), .5f);
        AddChild(_heart = new MeshInstance3D { Mesh = new SphereMesh { Radius = .2f, Height = .42f, RadialSegments = 14, Rings = 7, Material = _skin }, Position = Vector3.Back * .06f });
        if (!Palm)
            AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = .38f, Height = .76f, RadialSegments = 18, Rings = 9 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.78f, .93f, .9f, .16f), Roughness = .1f, RimEnabled = true, Rim = 1f },
            });
        Visible = !Hidden;
    }

    public override void Begin() => _now = false;
    public override void Take(Vector3 way, List<Vector3> on)
    {
        _now = true;
        on.Add(way);
    }
    public override void Settle(float dt) => Ray = _now;

    /// <summary>Called by the root it belongs to.</summary>
    public void Breathe(float dt, bool light)
    {
        _time += dt;
        Visible = !Hidden;
        _glow = MoveToward(_glow, light ? 1.7f : .35f + .2f * Sin(_time * 1.9f), dt * 6f);
        _skin.SetShaderParameter("glow", _glow);
        _heart.Scale = Vector3.One * (light ? .72f + .04f * Sin(_time * 40f) : 1f + .1f * Sin(_time * 1.9f));
    }
}

/// <summary>
/// Something made of living roots with one bud. In the light it shivers for half a second and draws back within one; in
/// the dark it takes two to grow. All that differs is what it does while it is grown.
/// </summary>
public abstract partial class RootWork : Node3D
{
    protected const float Shiver = .5f, Retreat = 1f, Growth = 2f, Dark = .7f;
    protected static readonly Color Pale = Paint("e4d9bd"), Pink = Paint("d9b49c"), Tip = Paint("f6efd8");

    /// <summary>Where its bud sits, in the frame of this node, and where that looks.</summary>
    public Vector3 BudAt = Vector3.Up;
    public Vector3 BudLooks = Vector3.Back;
    /// <summary>A torch and a fire count, too.</summary>
    public bool Palm;
    /// <summary>A lamp that is not a ray.</summary>
    public Func<bool> Fed;
    /// <summary>As long as this says so it does not grow at all.</summary>
    public Func<bool> Bound;
    /// <summary>Without a bud of its own that can be seen: it hangs on another one.</summary>
    public RootBud Shares;
    /// <summary>1 grown, 0 drawn back.</summary>
    public float Place { get; private set; } = 1f;
    public bool Lit { get; private set; }
    public RootBud Bud { get; private set; }

    protected ShaderMaterial Skin { get; private set; }
    protected Painter Rng { get; private set; }
    private readonly List<Vector3> _v = new(), _n = new();
    private readonly List<Color> _c = new();
    private readonly List<Vector2> _uv = new(), _uv2 = new();
    private float _lit, _dark, _age, _show = -1f;
    private int _strands;
    private bool _back;
    private static Shader _shader;

    protected abstract void Weave();
    protected abstract void Pose();
    /// <summary>Whether the hero stands where it wants to grow.</summary>
    protected virtual bool Occupied(PlayerController hero) => false;
    /// <summary>What is left of it when it has drawn back.</summary>
    protected virtual float Stump => .08f;
    protected virtual Vector3 Middle => BudAt;

    public override void _Ready()
    {
        _shader ??= GD.Load<Shader>("res://shaders/liveroot.gdshader");
        Skin = new ShaderMaterial { Shader = _shader };
        Rng = new Painter(Name.ToString().Length * 41 + Name.ToString()[^1]);
        if (Shares == null)
        {
            var z = BudLooks.Normalized();
            AddChild(Bud = new RootBud { Name = "Bud", Palm = Palm, Transform = new Transform3D(Light.Toward(z), BudAt) });
        }
        else Bud = Shares;
        Weave();
        var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex] = _v.ToArray();
        data[(int)Mesh.ArrayType.Normal] = _n.ToArray();
        data[(int)Mesh.ArrayType.Color] = _c.ToArray();
        data[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
        data[(int)Mesh.ArrayType.TexUV2] = _uv2.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data);
        mesh.SurfaceSetMaterial(0, Skin);
        AddChild(new MeshInstance3D { Name = "Roots", Mesh = mesh, ExtraCullMargin = 1f });
        _v.Clear(); _n.Clear(); _c.Clear(); _uv.Clear(); _uv2.Clear();
        Redraw();
    }

    /// <summary>One root along a line. from, to: when its foot and its tip are reached, from 0 to 1.</summary>
    protected void Strand(Vector3[] line, Func<float, float> r, Color foot, Color tip, float from = 0f, float to = 1f, int sides = 6)
    {
        float seed = _strands++ * 1.37f % 9f;
        int n = line.Length;
        var side = Vector3.Zero;
        var rings = new (Vector3 P, Vector3 N)[n, sides];
        for (int i = 0; i < n; i++)
        {
            var way = (line[Min(i + 1, n - 1)] - line[Max(i - 1, 0)]).Normalized();
            side = i == 0 ? way.Cross(Abs(way.Y) < .9f ? Vector3.Up : Vector3.Right).Normalized() : (side - way * side.Dot(way)).Normalized();
            var up = way.Cross(side);
            for (int j = 0; j < sides; j++)
            {
                float a = j * Tau / sides;
                var d = side * Cos(a) + up * Sin(a);
                rings[i, j] = (line[i] + d * r(i / (n - 1f)), d);
            }
        }
        for (int i = 0; i + 1 < n; i++)
            for (int j = 0; j < sides; j++)
            {
                int k = (j + 1) % sides;
                var corners = new[] { (i, j), (i, k), (i + 1, k), (i, j), (i + 1, k), (i + 1, j) };
                // Seen from outside, corners run clockwise.
                var (a, b, c) = (rings[i, j], rings[i, k], rings[i + 1, k]);
                bool flip = (b.P - a.P).Cross(c.P - a.P).Dot(a.N + b.N) > 0f;
                for (int q = 0; q < 6; q++)
                {
                    var (x, y) = corners[flip ? (q / 3) * 3 + 2 - q % 3 : q];
                    float t = x / (n - 1f);
                    _v.Add(rings[x, y].P);
                    _n.Add(rings[x, y].N);
                    _c.Add(foot.Lerp(tip, t));
                    _uv.Add(new Vector2(Lerp(from, to, t), r(t)));
                    _uv2.Add(new Vector2(seed, 0));
                }
            }
    }

    /// <summary>A smooth line through some points.</summary>
    protected static Vector3[] Curve(int steps, params Vector3[] p)
    {
        var line = new Vector3[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps * (p.Length - 1);
            int k = Min(p.Length - 2, (int)t);
            line[i] = p[k].CubicInterpolate(p[k + 1], k > 0 ? p[k - 1] : 2f * p[0] - p[1], k + 2 < p.Length ? p[k + 2] : 2f * p[^1] - p[^2], t - k);
        }
        return line;
    }

    /// <summary>A torch close by, further if it is stretched out, or a fire.</summary>
    private bool Warm(PlayerController hero)
    {
        var at = Bud.GlobalPosition;
        if (hero is { TorchLit: true } && hero.TorchFlame.DistanceTo(at) < (hero.Brandishing ? 4.6f : 3f)) return true;
        return Fires.Over(at) is { } fire && fire.Hearth.DistanceTo(at) < 4.8f;
    }

    /// <summary>For the tests, and for what has been grown long ago: takes this place at once.</summary>
    public void Set(float place)
    {
        Place = place;
        Redraw();
    }

    private void Redraw()
    {
        if (Place == _show) return;
        _show = Place;
        Skin.SetShaderParameter("grown", Lerp(Stump, 1f, Place * Place * (3f - 2f * Place)));
        Pose();
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        var hero = DungeonDirector.Hero(this);
        if (hero == null || hero.GlobalPosition.DistanceSquaredTo(GlobalPosition) > 4900f) return;
        _age += dt;
        bool bound = Bound?.Invoke() == true;
        Lit = Bud.Ray || Fed?.Invoke() == true || Bud.Palm && Warm(hero);
        (_lit, _dark) = Lit ? (_lit + dt, 0f) : (0f, _dark + dt);
        if (_age < .3f && Place is 0f or 1f)
        {
            // Whoever comes in finds everything as the light has left it.
            Set(Lit || bound ? 0f : 1f);
            (_lit, _dark, _back) = (Lit ? 9f : 0f, Lit ? 0f : 9f, Place == 0f);
        }
        float want = bound ? 0f : Lit ? _lit > Shiver ? 0f : Place : _dark > Dark ? 1f : Place;
        if (want < Place && !_back) { _back = true; Sfx.Play("root_shrink", ToGlobal(Middle)); }
        if (want > Place)
        {
            if (Occupied(hero)) want = Place;
            else if (_back) { _back = false; Sfx.Play("root_grow", ToGlobal(Middle)); }
        }
        Place = MoveToward(Place, want, dt / (want < Place ? Retreat : Growth));
        Skin.SetShaderParameter("shiver", Lit && Place > .02f ? _lit < Shiver ? .03f : .018f : 0f);
        Skin.SetShaderParameter("lit", Lit ? 1f : 0f);
        if (Shares == null) Bud.Breathe(dt, Lit);
        Redraw();
    }
}

/// <summary>A curtain in an opening. The node stands in the middle of the threshold, the curtain spans local X.</summary>
public partial class RootCurtain : RootWork
{
    public float Width = 3f, Height = 4f;
    public bool Open => Place < .15f;
    private CollisionShape3D _shape;

    private sealed partial class Bark : StaticBody3D, IHittable, INamed
    {
        public bool Told;
        public string Label => "Pale Roots";
        public bool TakeHit(in HitInfo hit)
        {
            Sfx.Play("straw_hit", hit.Point, -4f, .7f);
            if (!Told && DungeonDirector.Hero(this) is { } hero) { Told = true; hero.Remark("It has grown again before the blade is back.", true); }
            return true;
        }
    }

    protected override float Stump => .13f;
    protected override Vector3 Middle => Up(Height * .5f);

    protected override void Weave()
    {
        var body = new Bark { Name = "Bark", CollisionLayer = Layers.World | Layers.Hittable, CollisionMask = 0 };
        body.AddToGroup("noclimb");
        body.AddToGroup("hittable");
        body.AddChild(_shape = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Width, Height, .5f) }, Position = Up(Height / 2f) });
        AddChild(body);
        int n = RoundToInt((Width + Height) * 5.4f);
        for (int i = 0; i < n; i++)
        {
            // From the frame towards the middle, past it, and around its neighbours.
            float a = i * 2.39996f, x = Cos(a), y = Sin(a), k = Min(1f / Max(.001f, Abs(x)), 1f / Max(.001f, Abs(y)));
            var from = new Vector3(x * k * Width / 2f, Height / 2f + y * k * Height / 2f, Rng.Range(-.18f, .18f));
            var to = new Vector3(-from.X * Rng.Range(.1f, .85f), Height / 2f - (from.Y - Height / 2f) * Rng.Range(.1f, .85f), Rng.Range(-.2f, .2f));
            var side = (to - from).Cross(Vector3.Back).Normalized() * Rng.Range(-.5f, .5f);
            float r = Rng.Range(.07f, .14f);
            var line = Curve(9, from, from.Lerp(to, .35f) + side + Vector3.Back * Rng.Range(-.2f, .24f), from.Lerp(to, .7f) - side * .5f + Vector3.Back * Rng.Range(-.24f, .2f), to);
            Strand(line, t => r * (1f - .82f * t), i % 3 == 0 ? Pink : Pale, Tip, 0f, Rng.Range(.8f, 1f));
            var q = line[5];
            Strand(new[] { q, q + new Vector3(Rng.Range(-.2f, .2f), Rng.Range(-.25f, .1f), .12f), q + new Vector3(Rng.Range(-.34f, .34f), Rng.Range(-.4f, .2f), .2f) }, t => r * .4f * (1f - .9f * t), Pale, Tip, .6f, .95f, 4);
        }
    }

    protected override void Pose() => _shape.Disabled = Open;

    protected override bool Occupied(PlayerController hero)
    {
        // Nobody gets caught in it.
        var at = ToLocal(hero.GlobalPosition);
        return Abs(at.X) < Width / 2f + .4f && Abs(at.Z) < .9f && at.Y > -1.5f && at.Y < Height;
    }
}

/// <summary>
/// A bridge of roots, from the origin of this node to the point To. It carries while it is grown, and lies on nothing.
/// Light on its bud takes it away: first it shivers, then it is gone.
/// </summary>
public partial class RootSpan : RootWork
{
    public Vector3 To = new(8, 0, 0);
    public float Wide = 2.8f;
    public bool Firm { get; private set; } = true;
    private CollisionShape3D _shape;

    protected override float Stump => .1f;
    protected override Vector3 Middle => To * .5f;

    protected override void Weave()
    {
        var along = To.Normalized();
        var side = along.Cross(Vector3.Up).Normalized();
        var up = side.Cross(along);
        var body = new StaticBody3D { Name = "Deck", CollisionLayer = Layers.World, CollisionMask = 0 };
        body.AddToGroup("noclimb");
        body.AddToGroup("wood");
        body.AddChild(_shape = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(To.Length() + .3f, .3f, Wide) }, Transform = new Transform3D(new Basis(along, up, side), To * .5f - up * .13f) });
        AddChild(body);
        float run = To.Length();
        int n = RoundToInt(Wide / .2f), steps = Max(8, RoundToInt(run * 1.7f));
        for (int i = 0; i < n; i++)
        {
            // They come out of the bank below its edge, and weave over and under each other.
            float w = (i + .5f) / n - .5f, phase = i * 2.1f, r = Rng.Range(.11f, .16f);
            var line = new Vector3[steps + 3];
            line[0] = side * (w * Wide * .8f) - up * 1.5f - along * .5f;
            line[1] = side * (w * Wide * .95f) - up * .5f - along * .12f;
            for (int k = 0; k <= steps; k++)
            {
                float t = k / (float)steps, x = t * run, weave = Sin(x * 1.5f + phase) * .16f * Sin(Pi * Clamp(t * 1.1f, 0f, 1f));
                line[k + 2] = along * x + side * (w * Wide * (1f - .12f * Sin(t * Pi)) + weave) - up * (.16f + .05f * Cos(x * 1.5f + phase) + .0f);
            }
            Strand(line, t => r * (1f - .3f * t), i % 3 == 0 ? Pink : Pale, Pale.Lerp(Tip, .6f), 0f, Rng.Range(.86f, 1f));
        }
        for (float x = .7f; x < run - .3f; x += .62f)
        {
            // Thin ones tie them together, and some hang down.
            float t = x / run, w = Wide * .54f * (1f - .12f * Sin(t * Pi)), s = Rng.Range(0, 1) < .5f ? -1f : 1f, when = Lerp(.12f, .92f, t);
            Strand(Curve(6, along * x + side * (s * w) - up * .2f, along * (x + .16f) + side * (s * w * .4f) - up * .0f, along * (x + .1f) - side * (s * w * .4f) - up * .02f, along * (x + .26f) - side * (s * w) - up * .24f), q => .055f, Pink, Pale, when, when + .08f, 5);
            if (Rng.Pick(2) == 0) { var p = along * x + side * (s * w * .8f) - up * .28f; Strand(Curve(5, p, p - Up(.4f) + side * .1f, p - Up(Rng.Range(.7f, 1.6f))), q => .05f * (1f - .8f * q), Pale, Tip, when, Min(1f, when + .16f), 4); }
        }
    }

    protected override void Pose()
    {
        // It holds a moment longer than it looks, and not before it is there.
        Firm = Firm ? Place > .72f : Place > .93f;
        _shape.Disabled = !Firm;
    }

    protected override bool Occupied(PlayerController hero)
    {
        // It would come up through him.
        if (Firm) return false;
        var at = ToLocal(hero.GlobalPosition);
        float along = at.Dot(To.Normalized());
        return along > 0f && along < To.Length() && (at - To.Normalized() * along) is var off && Abs(off.Y + .6f) < 1.2f && new Vector2(off.X, off.Z).Length() < Wide / 2f + .3f;
    }
}

/// <summary>Roots wound around something that stands on the origin: a stone hand, a block. While they are there no blade gets through.</summary>
public partial class RootWrap : RootWork
{
    public float R = 1f, High = 2.4f;
    public bool Bare => Place < .3f;
    protected override float Stump => .12f;
    protected override Vector3 Middle => Up(High * .5f);

    protected override void Weave()
    {
        const int n = 15;
        for (int i = 0; i < n; i++)
        {
            float a = i * Tau / n, turn = (i % 2 == 0 ? 1f : -1f) * Rng.Range(1.5f, 2.8f), top = High * Rng.Range(.8f, 1.05f), r = Rng.Range(.08f, .14f);
            var line = new Vector3[13];
            for (int k = 0; k <= 12; k++)
            {
                float t = k / 12f, y = top * t;
                // Close to the shape of an egg that stands on its blunt end.
                line[k] = Radial(a + turn * t) * (R * (1.16f - .5f * t * t + .05f * Sin(k * 2f + i))) + Up(y - .15f);
            }
            Strand(line, t => r * (1f - .75f * t), i % 3 == 0 ? Pink : Pale, Tip, 0f, Rng.Range(.8f, 1f));
        }
    }

    protected override void Pose() { }
}
