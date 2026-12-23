using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using HeroQuest.Combat;

namespace HeroQuest.World.Island;

/// <summary>
/// The ground of the whole island in tiles of 64 m. All tiles are always there: detailed around the
/// camera, coarser further away. Detail is built in the background when the hero comes near. Before a tile
/// changes, all of its points have already moved to where the coarser net has them, so nobody sees the change.
/// </summary>
public partial class Ground : Node3D
{
    public static readonly StringName Group = "island_ground";
    private const int Side = 64;
    private static readonly StringName Eye = "eye";
    /// <summary>Metres between the points of each level of detail, and how far from the tile it is used.</summary>
    private static readonly int[] Steps = { 1, 2, 4, 8 };
    private static readonly float[] Reach = { 70f, 200f, 440f, 1e9f };

    private sealed class Tile
    {
        public int X, Z, Shown = -1, Wanted;
        public MeshInstance3D Node;
        public readonly ArrayMesh[] Levels = new ArrayMesh[Steps.Length];
        public readonly Task<Shape>[] Work = new Task<Shape>[Steps.Length];
    }

    /// <summary>Later: for each point how far it rises on the way to the next level, and x and z of its normal there.</summary>
    private sealed record Shape(Vector3[] Points, Vector3[] Normals, float[] Later);

    private static readonly int[][] Triangles = new int[Steps.Length][];
    private readonly List<Tile> _tiles = new();
    private Land _land;
    private ShaderMaterial _paint;
    private Vector3 _seen = Vector3.One * 1e6f;
    private bool _busy;

    public ShaderMaterial Paint => _paint;
    public int Tiles => _tiles.Count;
    /// <summary>Tiles shown at each level of detail, for the tests.</summary>
    public int[] Shown()
    {
        var count = new int[Steps.Length];
        foreach (var tile in _tiles) if (tile.Shown >= 0) count[tile.Shown]++;
        return count;
    }

    public void Build(Land land, Vector3 eye)
    {
        _land = land;
        _paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/island.gdshader") };
        _paint.SetShaderParameter("land_a", land.Texture(land.A));
        _paint.SetShaderParameter("land_b", land.Texture(land.B));
        _paint.SetShaderParameter("land_c", land.Texture(land.C));
        _paint.SetShaderParameter("land_size", new Vector2(land.Width, land.Depth));
        for (int k = 0; k < Steps.Length; k++) Triangles[k] ??= Net(Side / Steps[k]);

        for (int z = 0; z + Side < land.Depth; z += Side)
            for (int x = 0; x + Side < land.Width; x += Side)
            {
                float top = -99f;
                for (int j = 0; j <= Side; j++)
                    for (int i = 0; i <= Side; i++) top = Mathf.Max(top, land.Point(x + i, z + j));
                if (top < -7f) continue;     // open sea: the water hides the floor
                var tile = new Tile { X = x, Z = z, Node = new MeshInstance3D { Name = $"Tile_{x}_{z}" } };
                AddChild(tile.Node);
                _tiles.Add(tile);
                Collide(tile);
            }
        // Everything the hero can see at once is ready before the first picture.
        foreach (var tile in _tiles) Want(tile, eye);
        Parallel.ForEach(_tiles, tile => Start(tile, tile.Wanted).RunSynchronously());
        foreach (var tile in _tiles) Show(tile, tile.Wanted);
        _paint.SetShaderParameter(Eye, eye);
        _seen = eye;
    }

    private void Collide(Tile tile)
    {
        var heights = new float[(Side + 1) * (Side + 1)];
        for (int j = 0; j <= Side; j++)
            for (int i = 0; i <= Side; i++) heights[j * (Side + 1) + i] = _land.Point(tile.X + i, tile.Z + j);
        var body = new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0, Position = new Vector3(tile.X + Side / 2f, 0, tile.Z + Side / 2f) };
        body.AddToGroup(Group);
        body.AddChild(new CollisionShape3D { Shape = new HeightMapShape3D { MapWidth = Side + 1, MapDepth = Side + 1, MapData = heights } });
        AddChild(body);
    }

    public override void _Process(double delta)
    {
        if (_land == null || GetViewport().GetCamera3D() is not { } camera) return;
        var eye = camera.GlobalPosition;
        _paint.SetShaderParameter(Eye, eye);
        if (eye.DistanceSquaredTo(_seen) > 36f)
        {
            _seen = eye;
            foreach (var tile in _tiles)
            {
                Want(tile, eye);
                // The next finer net is on its way before it is needed.
                int next = tile.Wanted - 1;
                if (next >= 0 && tile.Levels[next] == null && tile.Work[next] == null && Away(tile, eye) < Reach[next] + 24f) Start(tile, next).Start();
            }
            _busy = true;
        }
        if (!_busy) return;
        _busy = false;
        int made = 0;
        foreach (var tile in _tiles)
        {
            int level = tile.Wanted;
            if (tile.Shown == level) continue;
            if (tile.Levels[level] == null)
            {
                if (tile.Work[level] == null) Start(tile, level).Start();
                if (!tile.Work[level].IsCompleted || made >= 2) { _busy = true; continue; }
                made++;
            }
            Show(tile, level);
        }
    }

    /// <summary>Distance to the square itself, so that the tile underfoot is always the finest.</summary>
    private static float Away(Tile tile, Vector3 eye)
    {
        float dx = Mathf.Max(0f, Mathf.Max(tile.X - eye.X, eye.X - tile.X - Side)), dz = Mathf.Max(0f, Mathf.Max(tile.Z - eye.Z, eye.Z - tile.Z - Side));
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    private static void Want(Tile tile, Vector3 eye)
    {
        float far = Away(tile, eye);
        int level = 0;
        while (far > Reach[level]) level++;
        // Keep the finer mesh a little longer than needed, or walking on the border would swap it all the time.
        if (tile.Shown >= 0 && level == tile.Shown + 1 && far < Reach[tile.Shown] + 14f) level = tile.Shown;
        tile.Wanted = level;
    }

    private Task<Shape> Start(Tile tile, int level) => tile.Work[level] = new Task<Shape>(() => Compute(tile.X, tile.Z, Steps[level]));

    private void Show(Tile tile, int level)
    {
        if (tile.Levels[level] == null)
        {
            var shape = tile.Work[level].Result;
            var data = new Godot.Collections.Array();
            data.Resize((int)Mesh.ArrayType.Max);
            data[(int)Mesh.ArrayType.Vertex] = shape.Points;
            data[(int)Mesh.ArrayType.Normal] = shape.Normals;
            data[(int)Mesh.ArrayType.Index] = Triangles[level];
            data[(int)Mesh.ArrayType.Custom0] = shape.Later;
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data, flags: (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift));
            mesh.SurfaceSetMaterial(0, _paint);
            tile.Levels[level] = mesh;
            tile.Work[level] = null;
        }
        tile.Node.Mesh = tile.Levels[level];
        // Done a little early: the camera may be some metres ahead of the last look at the distances.
        tile.Node.SetInstanceShaderParameter("morph", new Vector2(Reach[level] * .72f, Reach[level] - 8f));
        tile.Node.CastShadow = level < 2 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        tile.Shown = level;
    }

    /// <summary>Points and normals of one tile. A skirt around it hides the gaps to neighbours of another detail.</summary>
    private Shape Compute(int x0, int z0, int step)
    {
        int n = Side / step + 1;
        var points = new Vector3[n * n + 4 * n];
        var normals = new Vector3[points.Length];
        var later = new float[points.Length * 3];
        Vector3 Normal(int x, int z, int r) => new Vector3(_land.Point(x - r, z) - _land.Point(x + r, z), 2f * r, _land.Point(x, z - r) - _land.Point(x, z + r)).Normalized();
        bool coarsest = step == Steps[^1];
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                int x = x0 + i * step, z = z0 + j * step, r = Mathf.Max(1, step / 2);
                points[j * n + i] = new Vector3(x, _land.Point(x, z), z);
                normals[j * n + i] = Normal(x, z, r);
                // The next net lacks every second point. There, this one ends up in the middle of an edge or of the diagonal.
                int u = i % 2 * step, v = j % 2 * step;
                var (ax, az, bx, bz) = u > 0 && v > 0 ? (x + u, z - v, x - u, z + v) : (x - u, z - v, x + u, z + v);
                var turned = coarsest ? normals[j * n + i] : ((Normal(ax, az, step) + Normal(bx, bz, step)) * .5f).Normalized();
                int k = (j * n + i) * 3;
                later[k] = coarsest ? 0f : (_land.Point(ax, az) + _land.Point(bx, bz)) * .5f - points[j * n + i].Y;
                (later[k + 1], later[k + 2]) = (turned.X, turned.Z);
            }
        for (int side = 0; side < 4; side++)
            for (int i = 0; i < n; i++)
            {
                int from = Rim(side, i, n), to = n * n + side * n + i;
                points[to] = points[from] + Vector3.Down * (1f + step * 1.6f);
                normals[to] = normals[from];
                for (int k = 0; k < 3; k++) later[to * 3 + k] = later[from * 3 + k];
            }
        return new Shape(points, normals, later);
    }

    private static int Rim(int side, int i, int n) => side switch { 0 => i, 1 => (n - 1) * n + i, 2 => i * n, _ => i * n + n - 1 };

    /// <summary>The triangles of a tile of quads x quads. The diagonal runs like the one of the collision shape.</summary>
    private static int[] Net(int quads)
    {
        int n = quads + 1;
        var net = new List<int>();
        for (int j = 0; j < quads; j++)
            for (int i = 0; i < quads; i++)
            {
                int a = j * n + i, b = a + 1, c = a + n, d = c + 1;
                net.AddRange(new[] { a, b, c, b, d, c });
            }
        for (int side = 0; side < 4; side++)
            for (int i = 0; i < quads; i++)
            {
                int a = Rim(side, i, n), b = Rim(side, i + 1, n), c = n * n + side * n + i, d = c + 1;
                net.AddRange(side is 0 or 3 ? new[] { a, c, b, b, c, d } : new[] { a, b, c, b, d, c });
            }
        return net.ToArray();
    }
}
