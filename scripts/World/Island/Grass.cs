using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace HeroQuest.World.Island;

/// <summary>
/// Grass and flowers around the camera. The patches move along: each one is always sown the same way,
/// so the meadow looks the same when the hero comes back.
/// </summary>
public partial class Grass : Node3D
{
    private const int Patch = 12;
    private const float Sight = 38f;
    private const int Tries = 1230, FlowerTries = 74;
    private const int Stride = 16;      // transform and custom data

    private sealed class Plot
    {
        public (int, int) Cell;
        public MultiMeshInstance3D Blades, Flowers;
        public Task<(float[] Blades, float[] Flowers, float Low, float High)> Sowing;
        public bool Used;
    }

    private readonly Dictionary<(int, int), Plot> _plots = new();
    private readonly Stack<Plot> _spare = new();
    private readonly List<(int, int)> _gone = new();
    private Land _land;
    private Mesh _tuft, _flower;
    private (int, int) _center = (int.MinValue, 0);
    private bool _waiting;

    public int Count
    {
        get
        {
            int sum = 0;
            foreach (var plot in _plots.Values) sum += plot.Blades.Multimesh.InstanceCount + plot.Flowers.Multimesh.InstanceCount;
            return sum;
        }
    }

    public void Build(Land land, Vector3 eye)
    {
        // Tufts change places in their lists as the camera moves. The engine would blend every
        // place from its old owner to the new one: for one picture they would stand all over the land.
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        _land = land;
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        paint.SetShaderParameter("meadow", true);
        var painter = new Painter(437);
        (_tuft, _flower) = (painter.Tuft(paint, false), painter.Tuft(paint, true));
        Follow(eye);
        foreach (var plot in _plots.Values) plot.Sowing?.Wait();
        Gather(int.MaxValue);
    }

    public override void _Process(double delta)
    {
        if (_land == null || GetViewport().GetCamera3D() is not { } camera) return;
        Follow(camera.GlobalPosition);
        if (_waiting) Gather(3);
    }

    private void Follow(Vector3 eye)
    {
        var center = (Mathf.FloorToInt(eye.X / Patch), Mathf.FloorToInt(eye.Z / Patch));
        if (center == _center) return;
        _center = center;
        foreach (var plot in _plots.Values) plot.Used = false;
        int r = Mathf.CeilToInt(Sight / Patch);
        for (int j = -r; j <= r; j++)
            for (int i = -r; i <= r; i++)
            {
                // Nearest corner of the patch as seen from anywhere in the middle one.
                float dx = Mathf.Max(0, Mathf.Abs(i) - 1) * Patch, dz = Mathf.Max(0, Mathf.Abs(j) - 1) * Patch;
                if (dx * dx + dz * dz > Sight * Sight) continue;
                var cell = (center.Item1 + i, center.Item2 + j);
                if (_plots.TryGetValue(cell, out var plot)) { plot.Used = true; continue; }
                plot = _spare.Count > 0 ? _spare.Pop() : New();
                (plot.Cell, plot.Used) = (cell, true);
                plot.Blades.Visible = plot.Flowers.Visible = false;
                plot.Sowing = Task.Run(() => Sow(cell));
                _plots.Add(cell, plot);
                _waiting = true;
            }
        _gone.Clear();
        foreach (var (cell, plot) in _plots) if (!plot.Used) _gone.Add(cell);
        foreach (var cell in _gone)
        {
            var plot = _plots[cell];
            _plots.Remove(cell);
            plot.Blades.Visible = plot.Flowers.Visible = false;
            plot.Sowing = null;
            _spare.Push(plot);
        }
    }

    private void Gather(int most)
    {
        _waiting = false;
        foreach (var plot in _plots.Values)
        {
            if (plot.Sowing == null) continue;
            if (!plot.Sowing.IsCompleted || most-- <= 0) { _waiting = true; continue; }
            var (blades, flowers, low, high) = plot.Sowing.Result;
            plot.Sowing = null;
            var box = new Aabb(new Vector3(plot.Cell.Item1 * Patch - .5f, low - .2f, plot.Cell.Item2 * Patch - .5f), new Vector3(Patch + 1f, high - low + 1f, Patch + 1f));
            Fill(plot.Blades, blades, box);
            Fill(plot.Flowers, flowers, box);
        }
    }

    private static void Fill(MultiMeshInstance3D node, float[] buffer, Aabb box)
    {
        node.Multimesh.InstanceCount = buffer.Length / Stride;
        node.Visible = buffer.Length > 0;
        if (buffer.Length == 0) return;
        node.Multimesh.CustomAabb = box;
        node.Multimesh.Buffer = buffer;
    }

    private Plot New()
    {
        MultiMeshInstance3D Layer(Mesh mesh)
        {
            var node = new MultiMeshInstance3D
            {
                Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(node);
            return node;
        }
        return new Plot { Blades = Layer(_tuft), Flowers = Layer(_flower) };
    }

    [ThreadStatic] private static float[] _sheet;

    /// <summary>Runs in the background: only reads the land.</summary>
    private (float[], float[], float, float) Sow((int X, int Z) cell)
    {
        var rng = new System.Random(HashCode.Combine(cell.X * 7919, cell.Z * 104729, 3));
        float Range(float a, float b) => Mathf.Lerp(a, b, rng.NextSingle());
        float low = 1e9f, high = -1e9f;
        float[] Kind(int tries, bool flower)
        {
            // Thousands of tufts are sown while the hero runs. One sheet of paper for all of them keeps the garbage collector quiet.
            var sheet = _sheet ??= new float[Math.Max(Tries, FlowerTries) * Stride];
            int filled = 0;
            for (int k = 0; k < tries; k++)
            {
                float x = (cell.X + rng.NextSingle()) * Patch, z = (cell.Z + rng.NextSingle()) * Patch, dice = rng.NextSingle();
                float grow = _land.Sample(_land.B, 3, x, z);
                if (grow < .06f || dice > grow) continue;
                float moor = _land.Sample(_land.A, 0, x, z), wood = _land.Sample(_land.A, 1, x, z), peaks = _land.Sample(_land.A, 2, x, z), shade = _land.Sample(_land.C, 1, x, z);
                // The same soft drifts as in the test meadow.
                float drift = Mathf.Sin(x * .81f + z * .58f) + Mathf.Cos(z * 1.29f) + Mathf.Sin(x * 2 - z * .43f);
                if (drift < Range(-3.4f, flower ? 6.5f + 5f * Mathf.Max(wood, moor) : .3f)) continue;
                float y = _land.HeightAt(x, z);
                float s = Range(.6f, 1.22f) * (1f - .25f * moor) * (1f - .3f * peaks), yaw = Range(0, Mathf.Tau);
                float tall = s * Range(.85f, 1.2f), cos = Mathf.Cos(yaw) * s, sin = Mathf.Sin(yaw) * s;
                (low, high) = (Mathf.Min(low, y), Mathf.Max(high, y));
                float light = Range(.8f, 1.24f) * (1f - .28f * shade - .12f * wood);
                float sand = Mathf.SmoothStep(.12f, .4f, _land.Sample(_land.B, 1, x, z));
                float r = light * Range(.78f, 1.1f) * (1f + .5f * moor + 1.1f * sand), g = light * (1f - .2f * moor + .32f * sand), b = light * Range(.75f, 1.2f) * (1f + .35f * moor + .25f * peaks + 1.3f * sand);
                var row = sheet.AsSpan(filled, Stride);
                filled += Stride;
                (row[0], row[1], row[2], row[3]) = (cos, 0, sin, x);
                (row[4], row[5], row[6], row[7]) = (0, tall, 0, y);
                (row[8], row[9], row[10], row[11]) = (-sin, 0, cos, z);
                (row[12], row[13], row[14], row[15]) = (r, g, b, 1);
            }
            return sheet.AsSpan(0, filled).ToArray();
        }
        var blades = Kind(Tries, false);
        var flowers = Kind(FlowerTries, true);
        return (blades, flowers, Mathf.Min(low, high), high < low ? low : high);
    }
}
