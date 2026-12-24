using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;

namespace HeroQuest.World.Island;

/// <summary>
/// The sea, the lake and the rivers: how they look, and where they carry whoever is in them.
/// PlayerController.Swim.cs does the wading and swimming. The lake falls when its dam is opened (Ebb), and everything
/// that floats on it goes down with it.
/// </summary>
public partial class Waters : Node3D, IWaterBody
{
    /// <summary>Seconds the lake needs to fall.</summary>
    public const float EbbTime = 20f;
    /// <summary>Metres from the shore where the pull of the sea begins, and its full speed.</summary>
    public const float TideFrom = 36f, TideSpeed = 4.8f;

    private Land _land;
    private ImageTexture _heights, _shore;
    private MeshInstance3D _lake, _inflow, _sea, _lagoon, _outfall;
    private ShaderMaterial _seaPaint;
    private SoundLoop _run;
    private float _ebb = -1f;
    private readonly List<(Node3D Node, float Ground, float Draft)> _afloat = new();

    /// <summary>The lake is on its way down, or has arrived there.</summary>
    public bool Ebbing => _ebb >= 0f;
    public bool Low => _land.Lake <= _land.Mill.Low + .001f;

    public void Build(Land land)
    {
        _land = land;
        _heights = land.HeightTexture();
        _shore = land.Texture(land.C);
        MeshInstance3D Add(string name, Mesh mesh, Vector3 at = default)
        {
            var node = new MeshInstance3D { Name = name, Mesh = mesh, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(node);
            return node;
        }

        _sea = Add("Sea", new PlaneMesh { Size = new Vector2(7000, 7000), Material = _seaPaint = Paint(0) }, new Vector3(600, 0, 500));
        _lagoon = Add("Lagoon", Lagoon(Paint(1)));
        _lake = Add("Lake", Lake(Paint(1)));
        var river = Paint(2);
        for (int i = 0; i < land.Rivers.Length; i++) Add($"River{i}", Ribbon(land.Rivers[i], river));
        _inflow = Add("Inflow", Ribbon(land.Mill.Inflow, river));
        _outfall = Add("Outfall", Ribbon(Outfall(land.Rivers[1]), river));
        var mouth = land.Mill.Inflow[land.Mill.Inflow.Length / 2];
        _run = SoundLoop.On(this, "brook", 0f, new Vector3(mouth.X, mouth.Y, mouth.Z), 2f);
        Settle();
        Swell();
    }

    // ---- the tide ----------------------------------------------------------------------------------------------------------
    /// <summary>After Tide has moved the sea or the lagoon.</summary>
    public void Swell()
    {
        _sea.Position = _sea.Position with { Y = _land.Sea };
        // The lagoon has a surface of its own as long as it does not stand level with the sea.
        bool alone = _land.Lagoon > _land.Sea + .02f;
        _lagoon.Visible = alone;
        _lagoon.Position = Vector3.Up * _land.Lagoon;
        _seaPaint.SetShaderParameter("basin_on", alone);
        _outfall.Visible = _land.Sea < -.25f;
    }

    /// <summary>Every square metre of the lagoon, and a picture of it that keeps the sea out.</summary>
    private Mesh Lagoon(Material paint)
    {
        const int x0 = 996, z0 = 700, w = 104, d = 120;
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetNormal(Vector3.Up);
        var map = Image.CreateEmpty(w, d, false, Image.Format.R8);
        for (int z = z0; z < z0 + d; z++)
            for (int x = x0; x < x0 + w; x++)
            {
                bool In(int i, int j) => _land.InLagoon(i, j);
                if (In(x, z)) map.SetPixel(x - x0, z - z0, Colors.White);
                if (!In(x, z) && !In(x + 1, z) && !In(x, z + 1) && !In(x + 1, z + 1)) continue;
                Vector3 a = new(x, 0, z), b = new(x + 1, 0, z), c = new(x, 0, z + 1), e = new(x + 1, 0, z + 1);
                foreach (var p in new[] { a, b, c, b, e, c }) tool.AddVertex(p);
            }
        tool.SetMaterial(paint);
        _seaPaint.SetShaderParameter("basin", ImageTexture.CreateFromImage(map));
        _seaPaint.SetShaderParameter("basin_frame", new Vector4(x0 - .5f, z0 - .5f, w, d));
        return tool.Commit();
    }

    /// <summary>Where the southern river runs on over the sand when the sea is out.</summary>
    private Vector4[] Outfall(Vector4[] river)
    {
        var line = new List<Vector4>();
        var (last, before) = (river[^1], river[Mathf.Max(0, river.Length - 5)]);
        var way = new Vector2(last.X - before.X, last.Z - before.Z).Normalized();
        for (int i = 0; i <= 8; i++)
        {
            var at = new Vector2(last.X, last.Z) + way * (i - 1) * 1.7f;
            line.Add(new Vector4(at.X, Mathf.Lerp(last.Y, _land.Salt.Ebb - .2f, Mathf.SmoothStep(0f, 1f, i / 8f)), at.Y, last.W * (1f + i * .015f)));
        }
        return line.ToArray();
    }

    /// <summary>The dam is open: the lake sinks to the level of the old river. atOnce: it did so long ago.</summary>
    public void Ebb(bool atOnce = false)
    {
        if (Ebbing) return;
        _ebb = atOnce ? EbbTime : 0f;
        if (atOnce) _land.Lake = _land.Mill.Low;
        Settle();
    }

    /// <summary>From now on this rides on the lake. draft: metres of it below the surface. Without water it lies on the ground.</summary>
    public void Float(Node3D node, float draft)
    {
        _afloat.Add((node, _land.HeightAt(node.GlobalPosition.X, node.GlobalPosition.Z), draft));
        Settle();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_land == null || !Ebbing || _ebb >= EbbTime) return;
        _ebb = Mathf.Min(EbbTime, _ebb + (float)delta);
        float t = _ebb / EbbTime;
        _land.Lake = Mathf.Lerp(Land.LakeFull, _land.Mill.Low, t * t * (3f - 2f * t));
        Settle();
    }

    private void Settle()
    {
        _lake.Position = Vector3.Up * (_land.Lake - Land.LakeFull);
        _inflow.Visible = _land.Lake < Land.LakeFull - .3f;
        _run.Level = _inflow.Visible ? 1f : 0f;
        foreach (var (node, ground, draft) in _afloat)
            node.GlobalPosition = node.GlobalPosition with { Y = Mathf.Max(_land.Lake - draft, ground) };
    }

    /// <summary>The paint of the sea (0), of still water (1) or of running water (2).</summary>
    public ShaderMaterial Paint(int kind)
    {
        var paint = Brew(kind, _heights, new Vector2(_land.Width, _land.Depth));
        paint.SetShaderParameter("land_c", _shore);
        paint.SetShaderParameter("sink", new Vector3(_land.SinkCenter.X, _land.SinkCenter.Y, _land.SinkRadius + 25f));
        return paint;
    }

    /// <summary>The same water anywhere. ground: heights below it, size in points, which begin at corner and are grain metres apart.</summary>
    public static ShaderMaterial Brew(int kind, Texture2D ground, Vector2 size, Vector2 corner = default, float grain = 1f)
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water.gdshader") };
        paint.SetShaderParameter("kind", kind);
        paint.SetShaderParameter("ground", ground);
        paint.SetShaderParameter("land_size", size);
        paint.SetShaderParameter("corner", corner);
        paint.SetShaderParameter("grain", grain);
        return paint;
    }

    /// <summary>Every square of 4 m that has lake water in it. Next to a river of another height, every square metre.</summary>
    private Mesh Lake(Material paint)
    {
        const int cell = 4;
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetNormal(Vector3.Up);
        for (int z = 440; z < 740; z += cell)
            for (int x = 660; x < 1040; x += cell)
            {
                bool any = false, river = false;
                for (int k = 0; k < 25; k++)
                {
                    float level = _land.Water[(z + k / 5) * _land.Width + x + k % 5];
                    if (_land.InLake(x + k % 5, z + k / 5)) any = true;
                    else river |= !float.IsNaN(level);
                }
                if (!any) continue;
                if (!river) { Square(x, z, cell); continue; }
                for (int k = 0; k < 16; k++)
                    if (_land.InLake(x + k % 4, z + k / 4) || _land.InLake(x + k % 4 + 1, z + k / 4 + 1)) Square(x + k % 4, z + k / 4, 1);
            }
        void Square(int x, int z, int size)
        {
            Vector3 a = new(x, 12, z), b = new(x + size, 12, z), c = new(x, 12, z + size), d = new(x + size, 12, z + size);
            foreach (var p in new[] { a, b, c, b, d, c }) tool.AddVertex(p);
        }
        tool.SetMaterial(paint);
        return tool.Commit();
    }

    /// <summary>Running water along a line of points: x, height, z and half the width. rush: at least so white, 0 to 1.</summary>
    public static Mesh Ribbon(Vector4[] line, Material paint, float rush = 0f)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.TriangleStrip);
        float along = 0f;
        for (int i = 0; i < line.Length; i++)
        {
            var here = new Vector3(line[i].X, line[i].Y, line[i].Z);
            var before = line[Mathf.Max(0, i - 1)];
            var after = line[Mathf.Min(line.Length - 1, i + 1)];
            var step = new Vector3(after.X - before.X, after.Y - before.Y, after.Z - before.Z);
            var flat = new Vector3(step.X, 0, step.Z);
            var side = flat.Normalized().Cross(Vector3.Up) * line[i].W;
            float fall = Mathf.Clamp(-step.Y / Mathf.Max(.1f, flat.Length()) * 2.2f - .12f, rush, 1f);
            if (i > 0) along += new Vector3(here.X - before.X, here.Y - before.Y, here.Z - before.Z).Length();
            tool.SetNormal(step.Cross(side).Normalized() * (step.Cross(side).Y < 0 ? -1 : 1));
            tool.SetColor(new Color(fall, 0, 0));
            tool.SetUV(new Vector2(along, 0));
            tool.AddVertex(here - side + Vector3.Up * .03f);
            tool.SetUV(new Vector2(along, 1));
            tool.AddVertex(here + side + Vector3.Up * .03f);
        }
        tool.SetMaterial(paint);
        return tool.Commit();
    }

    // ---- what it does to whoever is in it -----------------------------------------------------------
    public override void _EnterTree() => Water.Add(this);
    public override void _ExitTree() => Water.Remove(this);

    public bool At(Vector3 at, out Wet wet)
    {
        wet = default;
        if (_land == null) return false;
        float level = _land.WaterAt(at.X, at.Z);
        if (Ebbing && Rill(at, level, out wet)) return true;
        if (level < -900f) return false;
        wet = new Wet(level, level - _land.HeightAt(at.X, at.Z), _land.IsSea(at.X, at.Z) ? Tide(at) : _land.InLake(at.X, at.Z) || _land.InBog(at.X, at.Z) || _land.InLagoon(at.X, at.Z) ? Vector3.Zero : Stream(at)) { Mire = _land.InBog(at.X, at.Z) };
        return true;
    }

    /// <summary>The northern river on its way down over the bed of the lake.</summary>
    private bool Rill(Vector3 at, float level, out Wet wet)
    {
        wet = default;
        var line = _land.Mill.Inflow;
        if (at.Z < line[0].Z - 1f || at.Z > line[^1].Z + 1f || Mathf.Abs(at.X - line[0].X) > 9f) return false;
        for (int i = 1; i < line.Length; i++)
        {
            if (at.Z > line[i].Z && i < line.Length - 1) continue;
            var (a, b) = (line[i - 1], line[i]);
            float t = Mathf.Clamp((at.Z - a.Z) / Mathf.Max(.01f, b.Z - a.Z), 0f, 1f), high = Mathf.Lerp(a.Y, b.Y, t);
            if (high <= level || Mathf.Abs(at.X - Mathf.Lerp(a.X, b.X, t)) > Mathf.Lerp(a.W, b.W, t)) return false;
            wet = new Wet(high, high - _land.HeightAt(at.X, at.Z), new Vector3(b.X - a.X, 0, b.Z - a.Z).Normalized() * 2.6f);
            return true;
        }
        return false;
    }

    /// <summary>Far out the sea carries everything back to the land, faster than anybody swims.</summary>
    private Vector3 Tide(Vector3 at)
    {
        float Out(float x, float z) => x < 1 || z < 1 || x > _land.Width - 2 || z > _land.Depth - 2 ? 51f : _land.Sample(_land.C, 0, x, z) * 51f;
        float off = Out(at.X, at.Z);
        if (off < TideFrom) return Vector3.Zero;
        const float d = 6f;
        var home = new Vector3(Out(at.X - d, at.Z) - Out(at.X + d, at.Z), 0, Out(at.X, at.Z - d) - Out(at.X, at.Z + d));
        // Beyond the map of the shore: towards the middle of the island.
        if (home.Length() < 1f) home = new Vector3(_land.Width / 2f - at.X, 0, _land.Depth / 2f - at.Z);
        return home.Normalized() * TideSpeed * Mathf.SmoothStep(TideFrom, 50f, off);
    }

    /// <summary>Down the river, faster where it is steep and slower at its banks.</summary>
    private Vector3 Stream(Vector3 at)
    {
        var here = new Vector2(at.X, at.Z);
        float nearest = float.MaxValue;
        var flow = Vector3.Zero;
        foreach (var river in _land.Rivers)
            for (int i = 1; i < river.Length; i++)
            {
                Vector2 a = new(river[i - 1].X, river[i - 1].Z), b = new(river[i].X, river[i].Z);
                float t = Mathf.Clamp((here - a).Dot(b - a) / Mathf.Max(.01f, a.DistanceSquaredTo(b)), 0f, 1f), off = here.DistanceTo(a.Lerp(b, t));
                if (off >= nearest) continue;
                nearest = off;
                float half = Mathf.Lerp(river[i - 1].W, river[i].W, t), drop = (river[i - 1].Y - river[i].Y) / Mathf.Max(.5f, a.DistanceTo(b));
                var way = (b - a).Normalized();
                flow = new Vector3(way.X, 0, way.Y) * Mathf.Clamp(1.1f + drop * 9f, 1.1f, 4.6f) * Mathf.Clamp(1.25f - off / Mathf.Max(.5f, half), 0f, 1f);
            }
        return flow;
    }
}
