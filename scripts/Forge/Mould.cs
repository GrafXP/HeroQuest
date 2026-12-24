using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Monastery;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Forge;

/// <summary>
/// The rules of a casting bed: bars of fireclay in a square of fields. Every bar only slides along its own line, one field
/// at a time, and never through another. What they leave open is where the metal goes. It is ready when exactly the
/// fields with a stud are open.
/// </summary>
public sealed class Mould
{
    /// <summary>across: it slides from west to east in the row Line, otherwise from north to south in the column Line. At: its first field.</summary>
    public readonly record struct Bar(char Name, bool Across, int Line, int At, int Long = 2);

    public readonly int Size;
    public readonly Bar[] Bars;
    /// <summary>The way of the metal, from the inlet to the outlet: row and column of every field, from 0.</summary>
    public readonly (int Row, int Col)[] Path;
    private readonly int[] _at;

    public Mould(int size, Bar[] bars, (int, int)[] path)
    {
        (Size, Bars, Path) = (size, bars, path);
        _at = bars.Select(b => b.At).ToArray();
    }

    public int Place(int bar) => _at[bar];

    /// <summary>The bar on a field, or -1.</summary>
    public int On(int row, int col)
    {
        for (int i = 0; i < Bars.Length; i++)
        {
            var bar = Bars[i];
            int along = bar.Across ? col : row, line = bar.Across ? row : col;
            if (line == bar.Line && along >= _at[i] && along < _at[i] + bar.Long) return i;
        }
        return -1;
    }

    /// <summary>One field to the east or south (+1), to the west or north (-1). False if something is in the way.</summary>
    public bool Pull(int bar, int way)
    {
        var b = Bars[bar];
        int next = way > 0 ? _at[bar] + b.Long : _at[bar] - 1;
        if (next < 0 || next >= Size || On(b.Across ? b.Line : next, b.Across ? next : b.Line) >= 0) return false;
        _at[bar] += way;
        return true;
    }

    /// <summary>How far chalk dust gets that is blown in at the inlet.</summary>
    public HashSet<(int Row, int Col)> Reached()
    {
        var seen = new HashSet<(int, int)>();
        var open = new Queue<(int Row, int Col)>();
        if (On(Path[0].Row, Path[0].Col) < 0) open.Enqueue(Path[0]);
        while (open.Count > 0)
        {
            var (r, c) = open.Dequeue();
            if (r < 0 || c < 0 || r >= Size || c >= Size || On(r, c) >= 0 || !seen.Add((r, c))) continue;
            foreach (var (dr, dc) in new[] { (0, 1), (1, 0), (0, -1), (-1, 0) }) open.Enqueue((r + dr, c + dc));
        }
        return seen;
    }

    public bool Ready => Path.All(p => On(p.Row, p.Col) < 0) && Reached().Count == Path.Length;
    /// <summary>Studs that lie open.</summary>
    public int Bare => Path.Count(p => On(p.Row, p.Col) < 0);

    public void Reset() { for (int i = 0; i < Bars.Length; i++) _at[i] = Bars[i].At; }

    /// <summary>The bed as text, row by row. For the journal and the tests.</summary>
    public string Letters => string.Join("/", Enumerable.Range(0, Size).Select(r => string.Concat(Enumerable.Range(0, Size).Select(c => On(r, c) is var i && i >= 0 ? Bars[i].Name : '.'))));
    /// <summary>Where every bar stands, as digits.</summary>
    public string Key
    {
        get => string.Concat(_at);
        set { if (value.Length == _at.Length) for (int i = 0; i < _at.Length; i++) _at[i] = Clamp(value[i] - '0', 0, Size - Bars[i].Long); }
    }
}

/// <summary>
/// A casting bed one can see: a sunken square of sand with studs of bronze, the bars, and at both ends of every line a
/// capstan that pulls its bar one field towards itself. Chalk dust shows how far the metal would run. Poured and cooled,
/// what was empty is a piece of iron.
/// </summary>
public partial class MouldBed : Node3D
{
    public Mould Rules;
    /// <summary>Metres of one field.</summary>
    public float Cell = 2.4f;
    /// <summary>How deep the sand lies below the rim.</summary>
    public float Deep = 1.2f;
    /// <summary>From the edge of the sand to the capstans.</summary>
    public float Rim = .75f;
    /// <summary>Seconds the metal needs for one field.</summary>
    public float Pace = 1f;
    /// <summary>The bars can be moved.</summary>
    public Func<bool> MayPull = () => true;
    /// <summary>The casting has already been taken out on an earlier visit.</summary>
    public bool Empty;

    public event Action Changed, Cast, Ran, Short;
    public string Letters => Rules.Letters;
    public bool Bared => Rules.Ready;
    public int Bare => Rules.Bare;
    public bool Pouring { get; private set; }
    /// <summary>The metal has arrived at the outlet.</summary>
    public bool Full => Pouring && _run >= Rules.Path.Length;
    public bool Cooling { get; private set; }
    /// <summary>Pulls that have led nowhere in a row.</summary>
    public int Stalls { get; private set; }

    private float Half => Rules.Size * Cell / 2f;
    private Node3D[] _bars;
    private MeshInstance3D[] _chalk, _metal;
    private ShaderMaterial[] _molten, _studs;
    private AnimatableBody3D[] _bodies;
    private float _run, _heat = 1f;
    private SoundLoop _seethe;
    private OmniLight3D _glow;
    private bool _told;
    private static readonly Color Clay = Paint("b98d6a"), Sand = Paint("6b5a4c"), Ash = Paint("3b343a");

    /// <summary>The middle of a field, on the sand.</summary>
    public Vector3 Field(float row, float col) => new(-Half + (col + .5f) * Cell, -Deep, -Half + (row + .5f) * Cell);

    public override void _Ready()
    {
        var paint = new Painter(841);
        int n = Rules.Size;
        for (int r = 0; r < n; r++)
            for (int c = 0; c < n; c++)
            {
                var at = Field(r, c);
                paint.Block(at - Up(.2f), new Vector3(Cell - .03f, .2f, Cell - .03f), Sand * ((r + c) % 2 == 0 ? 1f : .86f) * paint.Range(.92f, 1.05f), rough: .01f);
            }
        // A white line on the rim over the way that leads out, and the lip of the sand pit.
        foreach (int s in new[] { -1, 1 })
        {
            for (int i = 0; i < n; i++)
            {
                float t = -Half + (i + .5f) * Cell;
                paint.Block(new Vector3(t, -Deep, s * (Half + .14f)), new Vector3(Cell - .03f, Deep + .02f, .28f), Ash * paint.Range(.9f, 1.2f), rough: .012f);
                paint.Block(new Vector3(s * (Half + .14f), -Deep, t), new Vector3(.28f, Deep + .02f, Cell - .03f), Ash * paint.Range(.9f, 1.2f), rough: .012f);
            }
        }
        AddChild(new MeshInstance3D { Name = "Sand", Mesh = paint.Bake(House.Look) });
        var floor = new StaticBody3D { Name = "SandBody", CollisionLayer = Layers.World, CollisionMask = 0 };
        VaultKit.Box(floor, new Vector3(Half * 2f, .4f, Half * 2f), Vector3.Down * (Deep + .2f));
        AddChild(floor);

        _studs = new ShaderMaterial[Rules.Path.Length];
        _chalk = new MeshInstance3D[n * n];
        _metal = new MeshInstance3D[Rules.Path.Length];
        _molten = new ShaderMaterial[Rules.Path.Length];
        var dust = new StandardMaterial3D { AlbedoColor = new Color(.94f, .93f, .86f, .72f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoTexture = Campfire.Puff };
        for (int i = 0; i < n * n; i++)
            AddChild(_chalk[i] = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One * Cell * 1.36f, Orientation = PlaneMesh.OrientationEnum.Y, Material = dust }, Position = Field(i / n, i % n) + Up(.03f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
        var drop = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/molten.gdshader") };
        for (int i = 0; i < Rules.Path.Length; i++)
        {
            var (r, c) = Rules.Path[i];
            _studs[i] = VaultKit.Pigment(new Color("ffb84a"), .3f, .4f);
            AddChild(new MeshInstance3D { Name = $"Stud{i + 1}", Mesh = new SphereMesh { Radius = .2f * Cell / 2.4f, Height = .22f * Cell / 2.4f, RadialSegments = 14, Rings = 6, Material = _studs[i] }, Position = Field(r, c) + Up(.03f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            var from = i == 0 ? Rules.Path[0] with { Col = Rules.Path[0].Col - 1 } : Rules.Path[i - 1];
            var way = new Vector3(c - from.Col, 0, r - from.Row);
            _molten[i] = (ShaderMaterial)drop.Duplicate();
            _molten[i].SetShaderParameter("way", way);
            _molten[i].SetShaderParameter("start", -Cell / 2f);
            _molten[i].SetShaderParameter("span", Cell);
            _molten[i].SetShaderParameter("heat", 1f);
            AddChild(_metal[i] = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(Cell, .42f * Deep, Cell) }, MaterialOverride = _molten[i], Position = Field(r, c) + Up(.21f * Deep), Visible = false });
        }

        _bars = new Node3D[Rules.Bars.Length];
        _bodies = new AnimatableBody3D[Rules.Bars.Length];
        for (int i = 0; i < Rules.Bars.Length; i++)
        {
            var bar = Rules.Bars[i];
            var body = _bodies[i] = new AnimatableBody3D { Name = $"Bar{bar.Name}", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = false };
            float length = bar.Long * Cell - .06f, high = Deep * .82f;
            var size = bar.Across ? new Vector3(length, high, Cell - .06f) : new Vector3(Cell - .06f, high, length);
            VaultKit.Box(body, size, Up(high / 2f));
            paint.Block(Vector3.Zero, size, Clay * paint.Range(.86f, 1.06f), rough: .012f, taper: .02f);
            // Two iron straps, eyes at both ends, and its stamp.
            foreach (int s in new[] { -1, 1 })
            {
                float at = s * length * .36f;
                paint.Block(bar.Across ? new Vector3(at, high - .02f, 0) : new Vector3(0, high - .02f, at), bar.Across ? new Vector3(.12f, .05f, Cell - .1f) : new Vector3(Cell - .1f, .05f, .12f), Mason.Iron, rough: .003f);
                var eye = bar.Across ? new Vector3(s * (length / 2f), high * .6f, 0) : new Vector3(0, high * .6f, s * (length / 2f));
                paint.Shaft(eye, eye + (bar.Across ? Vector3.Right : Vector3.Back) * s * .02f, .16f, .14f, Mason.Iron, 9);
            }
            Stamp(paint, new Transform3D(Basis.Identity, Up(high + .012f)), Rules.Bars.Length > 2 ? i : i + 2, Cell * .3f);
            body.AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
            AddChild(body);
            _bars[i] = body;
            // At either end of its line a capstan.
            foreach (int s in new[] { -1, 1 })
            {
                float line = -Half + (bar.Line + .5f) * Cell, off = s * (Half + .28f + Rim);
                var post = new Handle { Name = $"Pull{bar.Name}{(s < 0 ? (bar.Across ? "W" : "N") : bar.Across ? "E" : "S")}", Does = Core.Lang.Key("Pull the bar closer"), When = () => MayPull() && !Pouring && !Empty, Position = bar.Across ? new Vector3(off, 0, line) : new Vector3(line, 0, off) };
                int me = i, way = s;
                post.Turned += () => Pull(me, way);
                AddChild(post);
                // The stamp of its bar on a plate at its foot.
                paint.At = new Transform3D(Basis.Identity, post.Position);
                paint.Shaft(Up(.0f), Up(.05f), .62f, .6f, Ash, 16);
                Stamp(paint, new Transform3D(Basis.Identity, (bar.Across ? Vector3.Right : Vector3.Back) * s * .02f + Up(.056f)), Rules.Bars.Length > 2 ? i : i + 2, .56f, true);
                paint.At = Transform3D.Identity;
                AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
            }
        }
        _glow = VaultKit.Light(this, Up(1.5f), VaultKit.Flame, Half * 2.6f, 0f);
        _seethe = SoundLoop.On(this, "metal_seethe", 0f, Vector3.Zero, .4f);
        Settle(true);
    }

    /// <summary>Eight animals out of a few strokes, so that nobody mixes up two bars. wide: only what sticks out beside a post.</summary>
    private static void Stamp(Painter paint, Transform3D at, int which, float size, bool wide = false)
    {
        var tint = wide ? Gold : Paint("4a2f24");
        void Line(params (float X, float Y)[] p)
        {
            for (int i = 0; i + 1 < p.Length; i++)
            {
                Vector3 a = at * (new Vector3(p[i].X, 0, -p[i].Y) * size), b = at * (new Vector3(p[i + 1].X, 0, -p[i + 1].Y) * size);
                var side = (b - a).Cross(Vector3.Up).Normalized() * size * .075f;
                paint.Quad(a - side, a + side, b + side, b - side, tint);
            }
        }
        void Dot(float x, float y, float r) => paint.Ring(at * (new Vector3(x, 0, -y) * size), r * size, r * size, tint, 12);
        switch (which)
        {
            case 0: Line((0, -.8f), (0, 0)); Line((0, 0), (-.5f, .4f), (-.8f, .9f)); Line((0, 0), (.5f, .4f), (.8f, .9f)); Line((-.5f, .4f), (-.2f, .9f)); Line((.5f, .4f), (.2f, .9f)); break;         // stag
            case 1: Dot(0, -.35f, .45f); Line((-.2f, 0), (-.35f, .95f)); Line((.2f, 0), (.35f, .95f)); break;                                                                                                   // hare
            case 2: Line((-.8f, 0), (-.2f, .45f), (.5f, 0), (-.2f, -.45f), (-.8f, 0)); Line((.5f, 0), (.9f, .4f)); Line((.5f, 0), (.9f, -.4f)); break;                                                          // fish
            case 3: Line((-.95f, .5f), (-.45f, .1f), (0, -.35f), (.45f, .1f), (.95f, .5f)); Line((0, -.35f), (0, -.8f)); break;                                                                                 // bird
            case 4: Line((-.9f, -.6f), (.8f, -.6f), (.95f, .1f)); Dot(-.15f, 0, .5f); break;                                                                                                                    // snail
            case 5: Line((-.9f, -.5f), (-.5f, .4f), (-.05f, -.4f), (.4f, .4f), (.85f, -.3f)); Dot(.85f, -.3f, .16f); break;                                                                                     // snake
            case 6: Line((-.7f, .8f), (-.55f, -.1f), (0, -.8f), (.55f, -.1f), (.7f, .8f), (.2f, .35f), (-.2f, .35f), (-.7f, .8f)); break;                                                                       // fox
            default: Dot(0, 0, .5f); Line((-.35f, -.45f), (-.8f, .1f)); Line((.35f, -.45f), (.8f, .1f)); Line((-.3f, .4f), (-.45f, .85f)); Line((.3f, .4f), (.45f, .85f)); break;                               // boar
        }
    }

    private Vector3 Where(int i)
    {
        var bar = Rules.Bars[i];
        float along = Rules.Place(i) + (bar.Long - 1) / 2f;
        return bar.Across ? Field(bar.Line, along) : Field(along, bar.Line);
    }

    /// <summary>One field towards a capstan.</summary>
    public bool Pull(int bar, int way)
    {
        if (Pouring || Empty || !MayPull()) return false;
        int before = Rules.Bare;
        if (!Rules.Pull(bar, way))
        {
            Sfx.Play("stone_knock", ToGlobal(Where(bar)), 0f, .8f);
            var knock = CreateTween();
            var from = Where(bar);
            var nudge = (Rules.Bars[bar].Across ? Vector3.Right : Vector3.Back) * way * .07f;
            knock.TweenProperty(_bars[bar], "position", from + nudge, .07f);
            knock.TweenProperty(_bars[bar], "position", from, .12f);
            if (!_told) DungeonDirector.Hud(this)?.Whisper("Something is in its way. No bar slides through another, and none leaves its line.");
            _told = true;
            return false;
        }
        Sfx.Play("stone_slide", ToGlobal(Where(bar)), -2f, 1.1f);
        var move = CreateTween();
        move.SetProcessMode(Tween.TweenProcessMode.Physics);
        move.TweenProperty(_bars[bar], "position", Where(bar), .5f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
        Stalls = Rules.Bare > before ? 0 : Stalls + 1;
        Settle(false);
        Changed?.Invoke();
        return true;
    }

    /// <summary>All bars back to where they stood in the beginning.</summary>
    public void Restore()
    {
        if (Pouring || Empty) return;
        Rules.Reset();
        for (int i = 0; i < _bars.Length; i++) CreateTween().TweenProperty(_bars[i], "position", Where(i), .7f).SetTrans(Tween.TransitionType.Cubic);
        Sfx.Play("stone_return", GlobalPosition);
        Settle(false);
        Changed?.Invoke();
    }

    /// <summary>Chalk, studs and, at the beginning, the places of the bars.</summary>
    private void Settle(bool now)
    {
        if (now) for (int i = 0; i < _bars.Length; i++) _bars[i].Position = Where(i);
        var chalk = Rules.Reached();
        int n = Rules.Size;
        for (int i = 0; i < n * n; i++) _chalk[i].Visible = !Empty && !Pouring && chalk.Contains((i / n, i % n));
        for (int i = 0; i < _studs.Length; i++) _studs[i].SetShaderParameter("glow", !Empty && chalk.Contains(Rules.Path[i]) ? 2.4f : .15f);
    }

    /// <summary>For the journal: puts the bars where they were.</summary>
    public string Key { get => Rules.Key; set { Rules.Key = value; if (_bars != null) Settle(true); } }

    public bool Pour()
    {
        if (Pouring || Empty || !Rules.Ready) return false;
        (Pouring, Cooling, _run, _heat) = (true, false, 0f, 1f);
        Sfx.Play("metal_pour", ToGlobal(Field(Rules.Path[0].Row, Rules.Path[0].Col)), 2f);
        Settle(false);
        return true;
    }

    /// <summary>Snow falls on the bed. Too early, and the casting stays short: then the metal runs back.</summary>
    public bool Quench()
    {
        if (!Pouring || Cooling) return false;
        if (!Full)
        {
            Pouring = false;
            foreach (var part in _metal) part.Visible = false;
            Sfx.Play("metal_quench", GlobalPosition, 0f, 1.2f);
            Settle(false);
            Short?.Invoke();
            return false;
        }
        Cooling = true;
        Sfx.Play("metal_quench", GlobalPosition, 2f, .8f);
        return true;
    }

    /// <summary>Whether a point lies in the glowing metal.</summary>
    public bool Burns(Vector3 feet)
    {
        if (!Pouring || _heat < .35f) return false;
        var at = ToLocal(feet);
        if (at.Y > -Deep * .4f || at.Y < -Deep - .5f) return false;
        for (int i = 0; i < Rules.Path.Length && i < _run; i++)
        {
            var field = Field(Rules.Path[i].Row, Rules.Path[i].Col);
            if (Abs(at.X - field.X) < Cell / 2f && Abs(at.Z - field.Z) < Cell / 2f) return true;
        }
        return false;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _seethe.Level = Pouring ? _heat : 0f;
        _glow.LightEnergy = Pouring ? 2.6f * _heat * Min(1f, _run / 3f) : 0f;
        if (!Pouring) return;
        float before = _run;
        if (_run < Rules.Path.Length)
        {
            _run = Min(Rules.Path.Length, _run + dt / Pace);
            if (FloorToInt(before) != FloorToInt(_run)) Sfx.Play("metal_ping", ToGlobal(Field(Rules.Path[Min(Rules.Path.Length - 1, (int)_run)].Row, Rules.Path[Min(Rules.Path.Length - 1, (int)_run)].Col)), 0f, .8f + .05f * _run);
            if (_run >= Rules.Path.Length) Ran?.Invoke();
        }
        for (int i = 0; i < _metal.Length; i++)
        {
            _metal[i].Visible = _run > i;
            _molten[i].SetShaderParameter("fill", Clamp(_run - i, 0f, 1f));
            _molten[i].SetShaderParameter("heat", _heat);
        }
        if (!Cooling) return;
        _heat = MoveToward(_heat, 0f, dt / 2.4f);
        if (_heat > 0f) return;
        (Pouring, Cooling, Empty) = (false, false, true);
        foreach (var part in _metal) part.Visible = false;
        Sfx.Play("metal_set", GlobalPosition, 3f, .8f);
        Settle(false);
        Cast?.Invoke();
    }
}
