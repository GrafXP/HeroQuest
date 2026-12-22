using Godot;

namespace HeroQuest.World.Island;

/// <summary>
/// The sea, the lake and the rivers: how they look, and where they carry whoever is in them.
/// PlayerController.Swim.cs does the wading and swimming.
/// </summary>
public partial class Waters : Node3D, IWaterBody
{
    private const float LakeLevel = 12f;
    /// <summary>Metres from the shore where the pull of the sea begins, and its full speed.</summary>
    public const float TideFrom = 36f, TideSpeed = 4.8f;

    private Land _land;
    private ImageTexture _heights, _shore;

    public void Build(Land land)
    {
        _land = land;
        _heights = land.HeightTexture();
        _shore = land.Texture(land.C);
        void Add(string name, Mesh mesh, Vector3 at = default) => AddChild(new MeshInstance3D { Name = name, Mesh = mesh, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });

        Add("Sea", new PlaneMesh { Size = new Vector2(7000, 7000), Material = Paint(0) }, new Vector3(600, 0, 500));
        Add("Lake", Lake(Paint(1)));
        var river = Paint(2);
        for (int i = 0; i < land.Rivers.Length; i++) Add($"River{i}", Ribbon(land.Rivers[i], river));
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

    /// <summary>Every square of 4 m that has lake water in it.</summary>
    private Mesh Lake(Material paint)
    {
        const int cell = 4;
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetNormal(Vector3.Up);
        for (int z = 440; z < 740; z += cell)
            for (int x = 660; x < 1040; x += cell)
            {
                bool any = false;
                for (int k = 0; k < 9 && !any; k++) any = Mathf.IsEqualApprox(_land.Water[(z + k / 3 * 2) * _land.Width + x + k % 3 * 2], 12f, .01f);
                if (!any) continue;
                Vector3 a = new(x, 12, z), b = new(x + cell, 12, z), c = new(x, 12, z + cell), d = new(x + cell, 12, z + cell);
                foreach (var p in new[] { a, b, c, b, d, c }) tool.AddVertex(p);
            }
        tool.SetMaterial(paint);
        return tool.Commit();
    }

    /// <summary>Running water along a line of points: x, height, z and half the width.</summary>
    public static Mesh Ribbon(Vector4[] line, Material paint)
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
            float fall = Mathf.Clamp(-step.Y / Mathf.Max(.1f, flat.Length()) * 2.2f - .12f, 0f, 1f);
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
        if (level < -900f) return false;
        wet = new Wet(level, level - _land.HeightAt(at.X, at.Z), Mathf.Abs(level) < .01f ? Tide(at) : Mathf.Abs(level - LakeLevel) < .01f ? Vector3.Zero : Stream(at));
        return true;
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
