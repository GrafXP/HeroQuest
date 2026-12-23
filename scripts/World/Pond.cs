using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World;

/// <summary>
/// The pond in the test meadow, where swimming is tried out: a beach, deep water with steep banks, a pier, an island,
/// a rock to climb and to jump from, and a current between them that only a fast swimmer crosses. It fills the round
/// hole in the ground that tools/gen_test_room.py leaves.
/// </summary>
public partial class Pond : Node3D, IWaterBody
{
    /// <summary>Radius of the hole, height of the water, depth of the bed.</summary>
    public const float Wide = 13f, Level = -.35f, Bed = -3.7f;
    private const int Sides = 48;
    private static readonly Vector3 Isle = new(-6.2f, 0, -2.6f), Inlet = new(1.2f, 0, -12.2f), Outlet = new(-1.4f, 0, 12.2f);
    private const float IsleTop = .28f, IsleRadius = 2.3f, RaceWidth = 2.5f, RaceSpeed = 3.1f;

    private readonly Painter _paint = new(613);

    // ---- the bed ------------------------------------------------------------------------------------
    /// <summary>Height of the ground at a place, seen from the middle. The beach lies in the north-east, towards the meadow.</summary>
    private static float Ground(float x, float z)
    {
        float r = new Vector2(x, z).Length(), a = Atan2(z, x);
        float beach = 1f - SmoothStep(DegToRad(36f), DegToRad(60f), Abs(AngleDifference(a, DegToRad(-46f))));
        float flat = -(Wide - r) * .285f, steep = -(Wide - r) * 3.1f;
        float h = Lerp(Max(steep, Bed), Max(flat, Bed), beach);
        h += .1f * Sin(x * 1.3f) * Cos(z * 1.1f) * SmoothStep(Wide, Wide - 3f, r);
        // The foot of the island.
        float off = new Vector2(x - Isle.X, z - Isle.Z).Length();
        return Max(h, Lerp(Bed, -1.9f, 1f - SmoothStep(IsleRadius, IsleRadius + 2.2f, off)));
    }

    public override void _EnterTree() => Water.Add(this);
    public override void _ExitTree() => Water.Remove(this);

    public bool At(Vector3 at, out Wet wet)
    {
        wet = default;
        var p = at - GlobalPosition;
        if (p.X * p.X + p.Z * p.Z > Wide * Wide || new Vector2(p.X - Isle.X, p.Z - Isle.Z).Length() < IsleRadius - .1f) return false;
        wet = new Wet(GlobalPosition.Y + Level, Level - Ground(p.X, p.Z), Race(p));
        return true;
    }

    /// <summary>The current from the spout in the north to the grille in the south.</summary>
    private static Vector3 Race(Vector3 p)
    {
        var way = (Outlet - Inlet).Normalized();
        float along = (p - Inlet).Dot(way), off = Abs((p - Inlet).Dot(way.Cross(Vector3.Up)));
        float run = (Outlet - Inlet).Length();
        return way * RaceSpeed * SmoothStep(RaceWidth, RaceWidth * .55f, off) * SmoothStep(-.5f, 1.5f, along) * SmoothStep(run - .4f, run - 2.4f, along);
    }

    // ---- building -------------------------------------------------------------------------------------
    public override void _Ready()
    {
        Color sand = Paint("cdb283"), mud = Paint("6d6a55"), grey = Paint("a49f90"), rock = Paint("77797a"), wood = Paint("6b4a35");
        _paint.Firm = true;
        float[] rings = { Wide + .35f, Wide, 12.6f, 12.2f, 11.7f, 11f, 10f, 9f, 8f, 6.6f, 5.2f, 3.6f, 1.8f, 0f };
        Vector3 Spot(int i, int k) { var p = Radial(i * Tau / Sides) * rings[k]; return p with { Y = k == 0 ? -.05f : Ground(p.X, p.Z) }; }
        for (int k = 1; k < rings.Length; k++)
            for (int i = 0; i < Sides; i++)
            {
                Vector3 a = Spot(i, k - 1), b = Spot(i + 1, k - 1), c = Spot(i + 1, k), d = Spot(i, k);
                float low = (a.Y + c.Y) / 2f, steep = Abs(a.Y - d.Y) / Max(.1f, rings[k - 1] - rings[k]);
                var tint = sand.Lerp(mud, Clamp(-low / 2.6f, 0f, 1f)).Lerp(rock, Clamp((steep - .8f) * .8f, 0f, .9f)) * _paint.Range(.92f, 1.06f);
                _paint.Quad(a, b, c, d, tint);
            }
        Flush("Bed", "sand");

        // Stones along the steep banks, reeds between them.
        for (int i = 0; i < 64; i++)
        {
            float a = i * Tau / 64f + _paint.Range(-.03f, .03f), off = Abs(AngleDifference(a, DegToRad(-46f)));
            if (off < DegToRad(50f) || Abs(AngleDifference(a, DegToRad(20f))) < .14f || Abs(AngleDifference(a, DegToRad(-150f))) < .3f) continue;
            _paint.Boulder(Radial(a) * (Wide + _paint.Range(-.1f, .4f)) - Up(.12f), _paint.Range(.24f, .5f), rock * _paint.Range(.8f, 1.15f), .7f, .4f, 2, 6);
        }
        foreach (float deg in new[] { 34f, 41f, 49f, 58f, 112f, 121f, 165f, 172f, -118f })
        {
            _paint.At = new Transform3D(new Basis(Vector3.Up, deg), Radial(DegToRad(deg)) * (Wide - .5f) + Up(-.6f));
            _paint.Rushes();
        }
        _paint.At = Transform3D.Identity;

        // The island: a stump of rock with grass on it.
        _paint.Firm = true;
        _paint.Shaft(Isle + Up(Bed), Isle + Up(IsleTop - .12f), IsleRadius + 1.1f, IsleRadius, rock, 13);
        _paint.Shaft(Isle + Up(IsleTop - .12f), Isle + Up(IsleTop), IsleRadius + .06f, IsleRadius - .1f, Paint("7d9a45"), 13);

        // The rock to jump from. Its face towards the water can be climbed, stairs lead up behind it.
        float turn = DegToRad(-150f);
        Vector3 out_ = Radial(turn), side = out_.Cross(Vector3.Up);
        var foot = out_ * 14.1f;
        float yaw = Atan2(-side.Z, side.X);
        for (int j = 0; j < 4; j++)
            _paint.Block(foot + Up(j * 1.45f - 1.2f) + side * _paint.Range(-.12f, .12f), new Vector3(4.6f - j * .25f, 1.5f, 4f), rock * (.86f + .07f * j), yaw, .03f, .09f);
        for (int j = 0; j < 15; j++)
            _paint.Block(foot + out_ * .5f + side * (2.5f + (14 - j) * .44f) - Up(.1f), new Vector3(.5f, .1f + .3f * (j + 1), 2.2f), grey * _paint.Range(.84f, 1.02f), yaw, 0f, .015f);

        Flush("Banks");

        // Keep the plank deck separate so footsteps can identify the wood.
        _paint.Firm = true;
        var way = Radial(DegToRad(20f));
        var across = way.Cross(Vector3.Up);
        for (int j = 0; j < 17; j++) _paint.Block(way * (6.5f + j * .43f) + Up(.2f), new Vector3(.4f, .1f, 2f), wood * _paint.Range(.8f, 1.12f), Atan2(-way.Z, way.X), 0f, .012f);
        foreach (float d in new[] { 6.7f, 9.4f, 12.1f })
            foreach (int s in new[] { -1, 1 }) _paint.Shaft(way * d + across * s * .9f + Up(Bed), way * d + across * s * .9f + Up(d < 7f ? 1.1f : .75f), .13f, .11f, wood * .7f, 7);
        foreach (int s in new[] { -1, 1 }) _paint.Beam(way * 6.5f + across * s * .8f + Up(.14f), way * 13.6f + across * s * .8f + Up(.14f), .16f, .16f, wood * .75f);
        Flush("Pier", "wood");

        // Where the water comes in and goes out.
        _paint.Firm = true;
        Gatehouse(Inlet, -1, 2.3f, grey);
        Gatehouse(Outlet, 1, 1.2f, grey);
        Flush("Weirs", "noclimb");
        _paint.Firm = false;

        Fill();
        AddChild(new Coffer { Name = "PondCoffer", Id = "coffer_pond", Holds = new[] { "fish:2" }, Position = Isle + Up(IsleTop), Rotation = new Vector3(0, DegToRad(100f), 0) });
        var word = new Dungeon.Tablet { Name = "PondWord", Text = "Walk in, and you swim. Sprint makes you faster and takes your strength. Without strength you go under. Jump out of the water to catch hold of something.", Position = new Vector3(10.4f, 0, -13f), Rotation = new Vector3(0, DegToRad(-40f), 0) };
        AddChild(word);
        SoundLoop.On(this, "brook", 1f, Inlet + Up(1f));
    }

    /// <summary>Two posts and a lintel over a dark hole. The one that drinks the water has bars in front of it.</summary>
    private void Gatehouse(Vector3 at, int side, float high, Color stone)
    {
        var back = Vector3.Back * side;
        foreach (int s in new[] { -1, 1 }) _paint.Block(at + new Vector3(s * 1.7f, Bed, 0) + back * 1.1f, new Vector3(1.1f, high - Bed, 1.6f), stone * _paint.Range(.86f, 1f), 0f, 0f, .02f);
        _paint.Block(at + Up(high - .7f) + back * 1.1f, new Vector3(4.5f, .75f, 1.8f), stone, 0f, 0f, .02f);
        _paint.Block(at + Up(Bed) + back * 1.5f, new Vector3(2.4f, high - .7f - Bed, .8f), Paint("1b2430"), 0f, 0f, .005f);
        if (side < 0) _paint.Block(at + Up(1f) + back * .9f, new Vector3(1.9f, .22f, 1.5f), stone * .8f, 0f, 0f, .01f);
        else
            for (int i = 0; i < 7; i++)
            {
                float x = -1.05f + i * .35f;
                _paint.Shaft(at + new Vector3(x, Bed, 0) + back * .7f, at + new Vector3(x, high - .7f, 0) + back * .7f, .055f, .055f, Paint("3c4450"), 6);
            }
    }

    private void Fill()
    {
        // The water wants to know how deep it is: heights of the bed, twice per metre.
        const int n = 61;
        const float grain = .5f;
        var heights = Image.CreateEmpty(n, n, false, Image.Format.Rf);
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = (i - n / 2) * grain, z = (j - n / 2) * grain;
                float h = new Vector2(x, z).Length() > Wide + .3f ? 0f : Ground(x, z);
                if (new Vector2(x - Isle.X, z - Isle.Z).Length() < IsleRadius) h = IsleTop;
                heights.SetPixel(i, j, new Color(GlobalPosition.Y + h, 0, 0));
            }
        var map = ImageTexture.CreateFromImage(heights);
        var corner = new Vector2(GlobalPosition.X, GlobalPosition.Z) - Vector2.One * (n / 2) * grain;
        ShaderMaterial Brew(int kind) => Waters.Brew(kind, map, Vector2.One * n, corner, grain);

        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetNormal(Vector3.Up);
        for (int i = 0; i < Sides; i++)
            foreach (var p in new[] { Vector3.Zero, Radial(i * Tau / Sides) * Wide, Radial((i + 1) * Tau / Sides) * Wide }) tool.AddVertex(p);
        tool.SetMaterial(Brew(1));
        void Sheet(string name, Mesh mesh, float y) => AddChild(new MeshInstance3D { Name = name, Mesh = mesh, Position = Up(y), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        Sheet("Water", tool.Commit(), Level);

        var line = new Vector4[13];
        for (int i = 0; i < line.Length; i++)
        {
            var p = Inlet.Lerp(Outlet, i / (line.Length - 1f)) + Vector3.Back * Lerp(-.2f, .5f, i / (line.Length - 1f));
            line[i] = new Vector4(p.X, 0, p.Z, RaceWidth * Lerp(.55f, .8f, SmoothStep(0, .3f, i / (line.Length - 1f))));
        }
        Sheet("Race", Waters.Ribbon(line, Brew(2)), Level + .01f);
        var fall = new Vector4[7];
        for (int i = 0; i < fall.Length; i++)
        {
            float t = Max(0f, i - 2) / 4f;
            fall[i] = new Vector4(Inlet.X, 1.3f - 1.62f * t * t, Inlet.Z - 1.4f + .55f * Min(i, 2) + .62f * t, .85f);
        }
        Sheet("Spout", Waters.Ribbon(fall, Brew(2)), 0f);
    }

    private void Flush(string name, string group = "")
    {
        _paint.Firm = false;
        var stone = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        stone.SetShaderParameter("weathered", true);
        AddChild(new MeshInstance3D { Name = name, Mesh = _paint.Bake(stone), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided });
        var body = new StaticBody3D { Name = name + "Body", CollisionLayer = Layers.World, CollisionMask = 0 };
        if (group != "") body.AddToGroup(group);
        body.AddChild(new CollisionShape3D { Shape = _paint.TakeBody() });
        AddChild(body);
    }
}
