using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>
/// One stream of wind crosses a grid of sails. Each sail stands diagonally and throws the wind
/// through a right angle; a sword blow swings it to the other diagonal. The stream has to turn
/// every pinwheel at once. Cells are (column, row) with +X and +Z; the wind enters from the west.
/// </summary>
public partial class WindLattice : Node3D
{
    private const float FrontSpeed = 16f, StreamHeight = 1.25f;

    [Export] public int Cells = 5;
    [Export] public float CellSize = 3f;
    [Export] public int SourceRow = 4;
    [Export] public Vector2[] Vanes = System.Array.Empty<Vector2>();
    /// <summary>0 = "/", 1 = "\" seen from above with north up.</summary>
    [Export] public int[] Start = System.Array.Empty<int>();
    [Export] public Vector2[] Wheels = System.Array.Empty<Vector2>();
    [Export] public Vector2[] Blocks = System.Array.Empty<Vector2>();
    [Export] public NodePath Gate;

    private sealed class Wheel
    {
        public Vector2I Cell;
        public Node3D Head;
        public MeshInstance3D Rotor;
        public ShaderMaterial Glow;
        public float Spin, At;
        public SoundLoop Whirr;
    }

    public bool Solved { get; private set; }
    public int Turning => _wheels.Count(w => _reach >= w.At);
    private readonly List<WindVane> _vanes = new();
    private readonly List<Wheel> _wheels = new();
    private readonly List<Vector3> _path = new();
    private MeshInstance3D _stream;
    private ShaderMaterial _wind;
    private float _reach, _length, _held;

    private Vector3 Center(Vector2I c) => new((c.X - (Cells - 1) / 2f) * CellSize, StreamHeight, (c.Y - (Cells - 1) / 2f) * CellSize);
    public WindVane Vane(int index) => _vanes[index];

    public override void _Ready()
    {
        for (int i = 0; i < Vanes.Length; i++)
        {
            var vane = new WindVane { Cell = (Vector2I)Vanes[i], Lean = Start[i], Position = Center((Vector2I)Vanes[i]) with { Y = 0 } };
            vane.Turned += Trace;
            _vanes.Add(vane);
            AddChild(vane);
        }
        foreach (var cell in Wheels)
        {
            var post = new StaticBody3D { Position = Center((Vector2I)cell) with { Y = 0 }, CollisionLayer = Layers.World, CollisionMask = 0 };
            post.AddToGroup("noclimb");
            AddChild(post);
            VaultKit.Make("WheelPost", post);
            VaultKit.Cylinder(post, .4f, 1.9f);
            var head = new Node3D { Position = Vector3.Up * 1.62f };
            post.AddChild(head);
            var rotor = VaultKit.Make("WheelRotor", head, Vector3.Back * .14f);
            _wheels.Add(new Wheel { Cell = (Vector2I)cell, Head = head, Rotor = rotor, Glow = VaultKit.OwnGlow(rotor, "Core"), Whirr = SoundLoop.On(head, "wheel_spin", 0f) });
        }
        foreach (var cell in Blocks)
            AddChild(new VaultProp { Prop = "Column", Height = 4f, Position = Center((Vector2I)cell) with { Y = 0 } });
        // The mouth in the west wall.
        var mouth = VaultKit.Make("VentRing", this, Center(new Vector2I(0, SourceRow)) + Vector3.Left * (CellSize / 2f + 1.42f));
        mouth.Rotation = new Vector3(0, 0, -Mathf.Pi / 2f);
        VaultKit.OwnGlow(mouth, "Jade")?.SetShaderParameter("glow", 1.8f);

        _wind = VaultKit.Wind();
        _stream = new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_stream);
        Trace();
    }

    /// <summary>Follow the wind from its mouth, sail by sail. The part of the path that did not change keeps blowing.</summary>
    private void Trace()
    {
        var old = new List<Vector3>(_path);
        _path.Clear();
        foreach (var wheel in _wheels) wheel.At = float.MaxValue;
        var cell = new Vector2I(0, SourceRow);
        var dir = new Vector2I(1, 0);
        var seen = new HashSet<(Vector2I, Vector2I)>();
        _path.Add(Center(cell) + Vector3.Left * (CellSize / 2f + 1.4f));
        _length = 0f;
        void Run(Vector3 to)
        {
            _length += _path[^1].DistanceTo(to);
            _path.Add(to);
        }
        while (true)
        {
            var way = new Vector3(dir.X, 0, dir.Y);
            if (cell.X < 0 || cell.Y < 0 || cell.X >= Cells || cell.Y >= Cells)
            {
                Run(Center(cell - dir) + way * (CellSize / 2f + 1.5f));   // blows itself out on the wall
                break;
            }
            if (Blocks.Contains((Vector2)cell)) { Run(Center(cell) - way * .7f); break; }
            Run(Center(cell));
            if (_wheels.FirstOrDefault(w => w.Cell == cell) is { } wheel && wheel.At > _length)
            {
                wheel.At = _length;
                wheel.Head.Rotation = new Vector3(0, Mathf.Atan2(-way.X, -way.Z), 0);
            }
            if (!seen.Add((cell, dir))) break;
            if (_vanes.FirstOrDefault(v => v.Cell == cell) is { } vane)
                dir = vane.Lean == 0 ? new Vector2I(-dir.Y, -dir.X) : new Vector2I(dir.Y, dir.X);
            cell += dir;
        }
        float same = 0f;
        for (int i = 1; i < Mathf.Min(old.Count, _path.Count) && old[i].IsEqualApprox(_path[i]); i++)
            same += old[i].DistanceTo(old[i - 1]);
        _reach = old.Count == 0 ? 0f : Mathf.Min(_reach, same);
        Weave();
    }

    private void Weave()
    {
        // Ribbons twisted around the path, with rounded corners at the sails.
        const float step = .3f;
        var points = new List<(Vector3 P, float At)>();
        float at = 0f;
        for (int i = 1; i < _path.Count; i++)
        {
            float span = _path[i].DistanceTo(_path[i - 1]);
            for (float s = 0; s < span; s += step)
            {
                var p = _path[i - 1].Lerp(_path[i], s / span);
                if (s < .6f && i > 1) p = p.Lerp(Bend(i - 1, s), .5f);
                points.Add((p, at + s));
            }
            at += span;
        }
        Vector3 Bend(int corner, float s) => _path[corner].Lerp(_path[corner - 1], (.6f - s) * .5f);
        if (points.Count < 3) return;
        var mesh = new ImmediateMesh();
        for (int k = 0; k < 6; k++)
        {
            mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip, _wind);
            for (int i = 0; i < points.Count; i++)
            {
                var ahead = (points[Mathf.Min(i + 1, points.Count - 1)].P - points[Mathf.Max(i - 1, 0)].P).Normalized();
                var side = ahead.Cross(Vector3.Up).Normalized();
                float a = k * Mathf.Tau / 6f + points[i].At * .9f, r = k % 2 == 0 ? .42f : .24f;
                var radial = side * Mathf.Cos(a) + Vector3.Up * Mathf.Sin(a);
                var edge = (Vector3.Up * Mathf.Cos(a) - side * Mathf.Sin(a)) * (k % 2 == 0 ? .1f : .06f);
                for (int e = 0; e < 2; e++)
                {
                    mesh.SurfaceSetColor(new Color(1, 1, 1, k % 2 == 0 ? .85f : .55f));
                    mesh.SurfaceSetUV(new Vector2(points[i].At, e));
                    mesh.SurfaceAddVertex(points[i].P + radial * r + edge * (e * 2 - 1));
                }
            }
            mesh.SurfaceEnd();
        }
        _stream.Mesh = mesh;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _reach = Mathf.Min(_length + 2f, _reach + FrontSpeed * dt);
        _wind.SetShaderParameter("reach", _reach);
        foreach (var wheel in _wheels)
        {
            bool driven = _reach >= wheel.At;
            wheel.Spin = Mathf.MoveToward(wheel.Spin, driven ? 11f : 0f, dt * (driven ? 14f : 5f));
            wheel.Rotor.RotateObjectLocal(Vector3.Back, wheel.Spin * dt);
            wheel.Glow?.SetShaderParameter("glow", .1f + wheel.Spin * .3f);
            wheel.Whirr.Level = wheel.Spin / 11f;
            wheel.Whirr.Pitch = .5f + .5f * wheel.Spin / 11f;
        }
        _held = Turning == _wheels.Count ? _held + dt : 0f;
        if (!Solved && _held > .8f)
        {
            Solved = true;
            foreach (var vane in _vanes) vane.Lock();
            Music.Sting("solved");
            DungeonDirector.Rumble(this, .1f, 40f);
            GetNodeOrNull<Gate>(Gate)?.Open();
        }
        PushHero();
    }

    /// <summary>Standing in the stream drifts the hero along with it.</summary>
    private void PushHero()
    {
        if (DungeonDirector.Hero(this) is not { } player) return;
        var p = ToLocal(player.GlobalPosition);
        if (p.Y is < -.5f or > 1.9f) return;
        float at = 0f;
        for (int i = 1; i < _path.Count; i++)
        {
            Vector3 a = _path[i - 1] with { Y = 0 }, b = _path[i] with { Y = 0 }, d = b - a;
            float t = Mathf.Clamp((p - a).Dot(d) / Mathf.Max(d.LengthSquared(), 1e-4f), 0f, 1f);
            var near = a + d * t;
            if (at + d.Length() * t < _reach && near.DistanceTo(p with { Y = 0 }) < .55f)
            {
                player.AddWind(GlobalBasis * d.Normalized() * 1.7f);
                return;
            }
            at += d.Length();
        }
    }
}
