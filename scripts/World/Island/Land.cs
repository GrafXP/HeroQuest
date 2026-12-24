using System;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using Godot;

namespace HeroQuest.World.Island;

/// <summary>
/// The numbers of the island: heights, water, ground colours, plants and named places, as
/// tools/gen_world.py writes them. One grid point per metre. x and z are those of docs/world_plan.py.
/// </summary>
public sealed class Land
{
    public enum Region { None, HomeMeadows, HighCliffs, GreyMoor, ForgePeaks, Rootwood, MillWater, SaltCoast, Sink }
    // Order matches KINDS in tools/gen_world.py.
    public enum Plant { Leaf, Fir, Bush, Rock, Snag, Fern, Flowers, Rushes, Gravel, Driftwood }

    public readonly record struct Sprout(Plant Kind, Vector3 At, float Yaw, float Scale);
    public readonly record struct Bridge(Vector3 From, Vector3 To, float Water);
    /// <summary>Ground over a hollow: heights of the undisturbed surface around it, one per metre.</summary>
    public readonly record struct Roof(string Name, int X, int Z, int Width, int Depth, float Floor, float[] Heights);

    /// <summary>
    /// The places of the Sink, see tools/world_sink.py. Wardens from north clockwise; the two halves of the ledge from
    /// top to bottom; the way a fall of water leaves its lip; the split in the floor that drinks it (like a river).
    /// </summary>
    public sealed record Hollow(float Floor, float Shaft, Vector3[] Wardens, Vector3[][] Ledges, Vector3[] Gap, Vector2[][] Cracks, Vector3 Cellar, float FallAngle,
        Vector3 Lip, Vector3 Flow, float FlowSpeed, Vector3 Pool, float PoolRadius, Vector4[] Drain, float[] Rim)
    {
        /// <summary>Metres from the middle to the edge, by degrees from east over south.</summary>
        public float RimAt(float degrees)
        {
            float t = Mathf.PosMod(degrees, 360f) / 5f;
            int i = (int)t;
            return Mathf.Lerp(Rim[i % 72], Rim[(i + 1) % 72], t - i);
        }
    }

    /// <summary>
    /// The places of Mill Water, see tools/world_mill.py. Low: the lake once its dam is open. Dam: the middle of the dam at
    /// sea level, looking downstream along +Z; Below: the river at its foot. Inflow: how the northern river then runs down
    /// over the bed of the lake (x, surface, z, half the width). Road: through the drowned village to the mill.
    /// </summary>
    public sealed record Basin(float Low, Transform3D Dam, float Below, Vector4[] Inflow, Vector3[] Road, Vector3[] Ferry, Vector3 Mill, Vector2 Switch, Vector3 Stack, Vector3 Vault);

    /// <summary>
    /// The places of Rootwood, see tools/world_wood.py. Crypt: the middle of its round room, at the height of the door in
    /// the south; Deep: the floor of the room. Canopy: decks in the great trees, the first one in the Elder Root; Feet: the
    /// ground below the others. Knots: where to stand, three knots, and the fist they open.
    /// </summary>
    public sealed record Grove(Vector3 Crypt, float Deep, float Door, Vector3[] Canopy, float[] Feet, Vector2[] Knots, Vector2[] Log);

    /// <summary>
    /// The Forge Peaks, see tools/world_peaks.py. Forge and Gallery: the middle of each doorway, floor and all. Rope: the lower
    /// and the upper stop of the ropeway. Way, High, Summit, Ice: the ledges one after the other; between two of them one climbs.
    /// Icicles: where to stand, the three, and the hollow behind them.
    /// </summary>
    public sealed record Massif(Vector3 Forge, Vector3 Gallery, float Brink, Vector3 Tarn, Vector3 Chimney, Vector3[] Rope, Vector3[] Road, Vector3[][] Way, Vector3[] Pass, Vector3[][] High, Vector3[][] Summit, Vector3[][] Ice,
        Vector2[] Icicles, Vector3[] GalleryRoad);

    /// <summary>
    /// The Grey Moor, see tools/world_moor.py. Level: the surface of the bog. Isles: x, z, radius, height above it. Tufts: where
    /// white grass grows the moss holds; Weak: only for a moment; Pools: black water. Road: from bank to isle to isle to isle to
    /// bank, sunk by somebody. Cellar: the middle of its threshold. Row: where to stand; Sun: from there to the evening sun, and
    /// how much it climbs per metre; Hour: when that is. Pine: a seat on the western cliff.
    /// </summary>
    public sealed record Fen(float Level, Vector2[] Shore, Vector4[] Isles, Vector3[] Tufts, Vector3[] Weak, Vector3[] Pools, Vector2[] Road, Vector3 Cellar, Vector3[] Stair, Vector3 Row, Vector3 Sun, float Hour, Vector3 Pine);

    /// <summary>
    /// The Salt Coast, see tools/world_salt.py. Full: the lagoon while its gate is walled up; Ebb: the sea at its lowest. Gate:
    /// the middle of the wall (x, z) and which way it runs, in degrees from east towards south. Bones: the skeleton, and which way
    /// it lies. Furrows: from their tips to the bones. Leap: from here the wind carries as far as Stack, and from there to Pilot.
    /// </summary>
    public sealed record Strand(float Full, float Ebb, Vector3 Gate, Vector3 Bones, Vector2[][] Furrows, Vector3[] Spit, Vector2 Post, Vector3 Bow, Vector2[] Road, Vector2[] Beach, Vector2 Leap, Vector2 Stack, Vector2 Pilot, Vector2[] LeapWay);

    /// <summary>The land of the scene that is open, or null.</summary>
    public static Land Current { get; internal set; }

    public readonly int Width, Depth;
    public readonly float[] Heights;
    /// <summary>Height of the water surface, NaN where there is none.</summary>
    public readonly float[] Water;
    /// <summary>A: moor, wood, peaks, dead ground. B: path, sand, snow, grass. C: distance to the shore, shade of trees, cliffs, region.</summary>
    public readonly byte[] A, B, C;
    public readonly Sprout[] Plants;
    /// <summary>Along each river: x, surface, z and half the width.</summary>
    public readonly Vector4[][] Rivers;
    public readonly Bridge[] Bridges;
    public readonly Roof[] Roofs;
    public readonly Vector2 SinkCenter;
    public readonly float SinkRadius;
    public readonly Hollow Sink;
    public readonly Basin Mill;
    public readonly Grove Wood;
    public readonly Massif Peaks;
    public readonly Fen Moor;
    public readonly Strand Salt;
    /// <summary>The sea and the lagoon at this moment. Tide moves them.</summary>
    public float Sea { get; internal set; }
    public float Lagoon { get; internal set; }
    /// <summary>Height of the lake while its dam is shut, and at this moment. Waters lets it fall.</summary>
    public const float LakeFull = 12f;
    public float Lake { get; internal set; } = LakeFull;
    /// <summary>Circles (x, z, radius) in which the rock is too smooth to climb.</summary>
    private readonly Vector3[] _smooth;
    private readonly JsonElement _places;

    public Land()
    {
        using var packed = new MemoryStream(Godot.FileAccess.GetFileAsBytes("res://assets/world/island.bin"));
        using var zip = new GZipStream(packed, CompressionMode.Decompress);
        using var all = new MemoryStream(24_000_000);
        zip.CopyTo(all);
        var data = all.GetBuffer();
        if (BitConverter.ToInt32(data, 0) != 0x314C5148) throw new InvalidDataException("island.bin: run uv run tools/gen_world.py");
        Width = BitConverter.ToInt32(data, 4);
        Depth = BitConverter.ToInt32(data, 8);
        int plants = BitConverter.ToInt32(data, 12), size = Width * Depth, at = 24;
        float low = BitConverter.ToSingle(data, 16), step = BitConverter.ToSingle(data, 20);

        Heights = new float[size];
        Water = new float[size];
        for (int i = 0; i < size; i++)
        {
            Heights[i] = low + (BitConverter.ToUInt16(data, at + i * 2) - 1) * step;
            ushort wet = BitConverter.ToUInt16(data, at + (size + i) * 2);
            Water[i] = wet == 0 ? float.NaN : low + (wet - 1) * step;
        }
        at += size * 4;
        byte[] Map()
        {
            var map = new byte[size * 4];
            Array.Copy(data, at, map, 0, map.Length);
            at += map.Length;
            return map;
        }
        (A, B, C) = (Map(), Map(), Map());
        Plants = new Sprout[plants];
        for (int i = 0; i < plants; i++, at += 20)
        {
            float x = BitConverter.ToSingle(data, at + 4), z = BitConverter.ToSingle(data, at + 8);
            Plants[i] = new Sprout((Plant)(int)BitConverter.ToSingle(data, at), new Vector3(x, HeightAt(x, z), z), BitConverter.ToSingle(data, at + 12), BitConverter.ToSingle(data, at + 16));
        }

        _places = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://assets/world/island.json")).RootElement;
        static float F(JsonElement e) => e.GetSingle();
        Rivers = Array.ConvertAll(Items(_places.GetProperty("rivers")), river => Array.ConvertAll(Items(river), p => new Vector4(F(p[0]), F(p[1]), F(p[2]), F(p[3]))));
        Vector3 End(JsonElement e) => new(F(e[0]), F(e[1]), F(e[2]));
        Bridges = Array.ConvertAll(Items(_places.GetProperty("bridges")), b => new Bridge(End(b.GetProperty("a")), End(b.GetProperty("b")), F(b.GetProperty("water"))));
        Roofs = Array.ConvertAll(Items(_places.GetProperty("roofs")), r => new Roof(r.GetProperty("name").GetString(), r.GetProperty("x").GetInt32(), r.GetProperty("z").GetInt32(),
            r.GetProperty("w").GetInt32(), r.GetProperty("h").GetInt32(), F(r.GetProperty("floor")), Array.ConvertAll(Items(r.GetProperty("heights")), F)));
        _smooth = Array.ConvertAll(Items(_places.GetProperty("smooth")), End);
        var sink = _places.GetProperty("sink");
        (SinkCenter, SinkRadius) = (new Vector2(F(sink[0]), F(sink[1])), F(sink[2]));
        var mill = _places.GetProperty("mill");
        JsonElement[] Of(string name) => Items(mill.GetProperty(name));
        var (dam, lever) = (Of("dam"), Of("switch"));
        Mill = new Basin(F(mill.GetProperty("low")), new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(F(dam[2]))), new Vector3(F(dam[0]), 0, F(dam[1]))), F(dam[3]),
            Array.ConvertAll(Of("inflow"), p => new Vector4(F(p[0]), F(p[1]), F(p[2]), F(p[3]))), Array.ConvertAll(Of("road"), End),
            Array.ConvertAll(Of("ferry"), p => new Vector3(F(p[0]), LakeFull, F(p[1]))), End(mill.GetProperty("mill")), new Vector2(F(lever[0]), F(lever[1])), End(mill.GetProperty("stack")), End(mill.GetProperty("vault")));
        // Under the floor of its hall the ground makes room for the first steps of the stair, see MillPlug.
        var pit = Mill.Mill + MillPlug.Place;
        for (int j = Mathf.FloorToInt(pit.Z - MillPlug.Half); j <= Mathf.CeilToInt(pit.Z + MillPlug.Half); j++)
            for (int i = Mathf.FloorToInt(pit.X - MillPlug.Half); i <= Mathf.CeilToInt(pit.X + MillPlug.Half); i++) Heights[j * Width + i] = Mathf.Min(Heights[j * Width + i], pit.Y - 1.4f);
        var wood = _places.GetProperty("wood");
        Vector2 Flat(JsonElement p) => new(F(p[0]), F(p[1]));
        Wood = new Grove(End(wood.GetProperty("crypt")), F(wood.GetProperty("deep")), F(wood.GetProperty("door")), Array.ConvertAll(Items(wood.GetProperty("canopy")), p => new Vector3(F(p[0]), F(p[2]), F(p[1]))),
            Array.ConvertAll(Items(wood.GetProperty("feet")), F), Array.ConvertAll(Items(wood.GetProperty("knots")), Flat), Array.ConvertAll(Items(wood.GetProperty("log")), Flat));
        var peaks = _places.GetProperty("peaks");
        // x, z and height, as the plan has them.
        Vector3 Step(JsonElement p) => new(F(p[0]), F(p[2]), F(p[1]));
        Vector3[] Line(string name) => Array.ConvertAll(Items(peaks.GetProperty(name)), Step);
        Vector3[][] Lines(string name) => Array.ConvertAll(Items(peaks.GetProperty(name)), line => Array.ConvertAll(Items(line), Step));
        Peaks = new Massif(End(peaks.GetProperty("forge")), End(peaks.GetProperty("gallery")), F(peaks.GetProperty("brink")), End(peaks.GetProperty("tarn")), End(peaks.GetProperty("chimney")), Line("rope"),
            Line("road"), Lines("way"), Line("pass"), Lines("high"), Lines("summit"), Lines("ice"), Array.ConvertAll(Items(peaks.GetProperty("icicles")), Flat), Line("gallery_road"));
        var moor = _places.GetProperty("moor");
        JsonElement[] Moss(string name) => Items(moor.GetProperty(name));
        Vector3 Round(JsonElement p) => new(F(p[0]), F(p[1]), F(p[2]));
        Moor = new Fen(F(moor.GetProperty("level")), Array.ConvertAll(Moss("shore"), Flat), Array.ConvertAll(Moss("isles"), p => new Vector4(F(p[0]), F(p[1]), F(p[2]), F(p[3]))), Array.ConvertAll(Moss("tufts"), Round),
            Array.ConvertAll(Moss("weak"), Round), Array.ConvertAll(Moss("pools"), Round), Array.ConvertAll(Moss("road"), Flat), End(moor.GetProperty("cellar")), Array.ConvertAll(Moss("stair"), Step), End(moor.GetProperty("row")),
            new Vector3(F(moor.GetProperty("sun")[0]), F(moor.GetProperty("sun")[2]), F(moor.GetProperty("sun")[1])), F(moor.GetProperty("hour")), End(moor.GetProperty("pine")));
        var salt = _places.GetProperty("salt");
        JsonElement[] Sand(string name) => Items(salt.GetProperty(name));
        Vector2[] Trail(string name) => Array.ConvertAll(Sand(name), Flat);
        Vector2 Place(string name) => Flat(salt.GetProperty(name));
        Salt = new Strand(F(salt.GetProperty("full")), F(salt.GetProperty("ebb")), Round(salt.GetProperty("gate")), Round(salt.GetProperty("bones")), Array.ConvertAll(Sand("furrows"), line => Array.ConvertAll(Items(line), Flat)),
            Array.ConvertAll(Sand("spit"), Round), Place("post"), Round(salt.GetProperty("bow")), Trail("road"), Trail("beach"), Place("leap"), Place("stack"), Place("pilot"), Trail("leap_way"));
        Lagoon = Salt.Full;
        var hollow = _places.GetProperty("hollow");
        JsonElement[] List(string name) => Items(hollow.GetProperty(name));
        var (gap, cellar, fall, pool) = (List("planks"), List("cellar"), List("fall"), List("pool"));
        Sink = new Hollow(F(hollow.GetProperty("floor")), F(hollow.GetProperty("shaft")), Array.ConvertAll(List("wardens"), w => new Vector3(F(w[0]), F(w[2]), F(w[1]))),
            Array.ConvertAll(List("ledges"), ledge => Array.ConvertAll(Items(ledge), End)), new[] { new Vector3(F(gap[0][0]), F(gap[2]), F(gap[0][1])), new Vector3(F(gap[1][0]), F(gap[3]), F(gap[1][1])) },
            Array.ConvertAll(List("cracks"), crack => Array.ConvertAll(Items(crack), p => new Vector2(F(p[0]), F(p[1])))), new Vector3(F(cellar[0]), F(cellar[1]), F(cellar[2])), F(cellar[3]),
            new Vector3(F(fall[0]), F(fall[1]), F(fall[2])), new Vector3(F(fall[3]), 0, F(fall[4])), F(fall[5]), new Vector3(F(pool[0]), F(pool[1]), F(pool[2])), F(pool[3]),
            Array.ConvertAll(List("drain"), p => new Vector4(F(p[0]), F(p[1]), F(p[2]), F(p[3]))), Array.ConvertAll(List("rim"), F));
    }

    private static JsonElement[] Items(JsonElement list)
    {
        var items = new JsonElement[list.GetArrayLength()];
        for (int i = 0; i < items.Length; i++) items[i] = list[i];
        return items;
    }

    private Vector3 Spot(JsonElement p) => On(p[0].GetSingle(), p[1].GetSingle());
    /// <summary>Whether the rock at this point refuses every hold.</summary>
    public bool IsSmooth(Vector3 at) => Array.Exists(_smooth, s => new Vector2(at.X - s.X, at.Z - s.Y).Length() < s.Z);

    public Vector3 Start => Spot(_places.GetProperty("start"));
    public Vector3 Landmark(string name) => Spot(_places.GetProperty("landmarks").GetProperty(name));
    public Vector3 Camp(string name) => Spot(_places.GetProperty("camps").GetProperty(name));
    public Vector3 View(int index) => Spot(_places.GetProperty("views")[index]);

    /// <summary>Height of a grid point. Outside the grid lies the floor of the sea.</summary>
    public float Point(int x, int z) => x < 0 || z < 0 || x >= Width || z >= Depth ? -13f : Heights[z * Width + x];

    /// <summary>Height of the ground, on the same triangles as the mesh and the collision.</summary>
    public float HeightAt(float x, float z)
    {
        int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(z);
        float u = x - i, v = z - j;
        float b = Point(i + 1, j), c = Point(i, j + 1);
        return u + v < 1f
            ? Point(i, j) * (1f - u - v) + b * u + c * v
            : Point(i + 1, j + 1) * (u + v - 1f) + b * (1f - v) + c * (1f - u);
    }

    /// <summary>The point of the ground at x, z.</summary>
    public Vector3 On(float x, float z) => new(x, HeightAt(x, z), z);

    public Vector3 NormalAt(float x, float z) => new Vector3(HeightAt(x - .5f, z) - HeightAt(x + .5f, z), 1f, HeightAt(x, z - .5f) - HeightAt(x, z + .5f)).Normalized();

    private int Cell(float x, float z) => Mathf.Clamp(Mathf.RoundToInt(z), 0, Depth - 1) * Width + Mathf.Clamp(Mathf.RoundToInt(x), 0, Width - 1);

    /// <summary>Height of the water surface at x, z, or a value far below everything.</summary>
    public float WaterAt(float x, float z)
    {
        if (x < 0 || z < 0 || x > Width - 1 || z > Depth - 1) return Sea;
        int cell = Cell(x, z);
        float level = Water[cell];
        // The sea goes out, and leaves dry sand behind.
        if (Sea < 0f && Mathf.Abs(level) < .005f) return Sea > Heights[cell] - .02f ? Sea : -999f;
        if (InLagoon(x, z)) return Lagoon > Heights[cell] - .02f ? Lagoon : -999f;
        // Where the lake has gone there is no water at all, not even below the ground.
        if (Lake < LakeFull && IsLake(level)) return Lake > Heights[cell] - .02f ? Lake : -999f;
        return float.IsNaN(level) ? -999f : level;
    }

    private static bool IsLake(float level) => Mathf.Abs(level - LakeFull) < .01f;
    /// <summary>Whether this belongs to the lake while it is full.</summary>
    public bool InLake(float x, float z) => IsLake(Water[Cell(x, z)]);

    /// <summary>Whether this belongs to the sea when it is in.</summary>
    public bool IsSea(float x, float z) => x < 0 || z < 0 || x > Width - 1 || z > Depth - 1 || Mathf.Abs(Water[Cell(x, z)]) < .005f;
    /// <summary>Whether this belongs to the lagoon of the Salt Coast.</summary>
    public bool InLagoon(float x, float z) => x is > 996f and < 1100f && z is > 700f and < 820f && Mathf.Abs(Water[Cell(x, z)] - Salt.Full) < .02f;

    /// <summary>Whether this point lies in the bog of the Grey Moor.</summary>
    public bool InBog(float x, float z) => x is > 240f and < 312f && z is > 300f and < 392f && Mathf.Abs(Water[Cell(x, z)] - Moor.Level) < .02f;

    /// <summary>One channel (0 to 3) of a colour map, 0..1.</summary>
    public float Sample(byte[] map, int channel, float x, float z) => map[Cell(x, z) * 4 + channel] / 255f;
    public Region RegionAt(float x, float z) => (Region)C[Cell(x, z) * 4 + 3];

    public ImageTexture Texture(byte[] map) => ImageTexture.CreateFromImage(Image.CreateFromData(Width, Depth, false, Image.Format.Rgba8, map));

    public ImageTexture HeightTexture()
    {
        var bytes = new byte[Heights.Length * 4];
        Buffer.BlockCopy(Heights, 0, bytes, 0, bytes.Length);
        return ImageTexture.CreateFromImage(Image.CreateFromData(Width, Depth, false, Image.Format.Rf, bytes));
    }
}
