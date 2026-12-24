using Godot;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>What several sections build with: walls, roofs, windows and mist.</summary>
public abstract partial class Section
{
    private static readonly Color Lime = Paint("e6d3a8"), Pine = Paint("996439"), Tar = Paint("4b3a2f");

    /// <summary>Coursed stone from a to b. open(s, y) tells where a window or a door is, s metres along the wall.</summary>
    protected void Masonry(Vector3 a, Vector3 b, float height, float thick, Color col, System.Func<float, float, bool> open = null)
    {
        var run = b - a;
        float length = run.Length(), yaw = Atan2(-run.Z, run.X);
        int rows = Max(1, RoundToInt(height / .72f)), n = Max(1, RoundToInt(length / 1.3f));
        float high = height / rows, wide = length / n;
        for (int j = 0; j < rows; j++)
            for (int i = 0; i <= n; i++)
            {
                // Every second course starts with half a stone.
                float from = j % 2 == 0 ? i * wide : (i - .5f) * wide, to = Min(length, from + wide);
                from = Max(0f, from);
                if (to - from < .1f || open != null && open((from + to) / 2f, (j + .5f) * high)) continue;
                Paint.Block(a + run / length * ((from + to) / 2f) + Up(j * high), new Vector3(to - from + .02f, high + .02f, thick), col * Paint.Range(.78f, 1.06f), yaw, rough: .018f);
            }
    }

    /// <summary>Something thick and crooked along a line of points: a root, a trunk, a rib.</summary>
    protected void Limb(Vector3[] line, float from, float to, Color col, int sides = 7)
    {
        for (int i = 0; i + 1 < line.Length; i++)
        {
            float a = Lerp(from, to, i / (line.Length - 1f)), b = Lerp(from, to, (i + 1f) / (line.Length - 1f));
            Paint.Shaft(line[i], line[i + 1] + (line[i + 1] - line[i]).Normalized() * b * .5f, a, b, col * Paint.Range(.86f, 1.08f), sides);
        }
    }

    /// <summary>A tiled gable roof. at is the middle of the eaves, the ridge runs along local X.</summary>
    protected void TileRoof(Vector3 at, float half, float length, float rise, Color tiles)
    {
        int rows = CeilToInt(new Vector2(half, rise).Length() / .5f), n = CeilToInt(length / .62f);
        float wide = length / n;
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 Slope(float t, float x) => at + new Vector3(x, rise * (1f - t) - .18f * Sin(t * Pi), side * half * t);
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = (i + .5f) * wide - length / 2f;
                    Paint.Beam(Slope(j / (float)rows, x) + Up(.04f), Slope((j + 1.14f) / rows, x) + Up(.1f), wide * .985f, .1f, tiles * Paint.Range(.8f, 1.14f), Vector3.Right);
                }
            foreach (int end in new[] { -1, 1 })
            {
                float x = end * (length / 2f - .3f);
                Paint.Face(at + new Vector3(x, 0, 0), at + new Vector3(x, 0, side * half * .94f), at + new Vector3(x, rise * .96f, 0), at, Lime * .9f);
                Paint.Beam(Slope(0, end * length / 2f) + Up(.16f), Slope(1.12f, end * length / 2f) + Up(.12f), .16f, .24f, Tar, Vector3.Right);
            }
        }
        Paint.Beam(at + new Vector3(-length / 2f - .2f, rise + .14f, 0), at + new Vector3(length / 2f + .2f, rise + .14f, 0), .34f, .24f, tiles * .72f);
        foreach (int end in new[] { -1, 1 }) Paint.Shaft(at + new Vector3(end * (length / 2f + .1f), rise + .1f, 0), at + new Vector3(end * (length / 2f + .1f), rise + .95f, 0), .13f, 0f, Bronze, 6);
    }

    protected void Window(Vector3 at, float w, float h, Color shutter)
    {
        Paint.Block(at + new Vector3(0, 0, .02f), new Vector3(w, h, .1f), Paint("221d2a"), rough: 0f);
        Paint.Block(at + new Vector3(0, -.16f, .1f), new Vector3(w + .3f, .16f, .3f), Pine, rough: .005f);
        Paint.Block(at + new Vector3(0, h, .08f), new Vector3(w + .3f, .16f, .24f), Tar, rough: .005f);
        Paint.Block(at + new Vector3(0, 0, .08f), new Vector3(.07f, h, .06f), Tar, rough: 0f);
        Paint.Block(at + new Vector3(0, h * .52f, .08f), new Vector3(w, .07f, .06f), Tar, rough: 0f);
        foreach (int side in new[] { -1, 1 }) Paint.Block(at + new Vector3(side * (w * .77f + .06f), .02f, .06f), new Vector3(w * .5f, h * .96f, .09f), shutter * Paint.Range(.85f, 1.05f), rough: .006f);
    }

    protected CpuParticles3D Mist(string name, Vector3 at, float radius, int amount, float size, float sight)
    {
        var haze = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BillboardKeepScale = true, AlbedoTexture = Campfire.Puff,
        };
        var fade = new Gradient();
        fade.SetColor(0, new Color(.8f, .92f, .95f, 0f));
        fade.SetColor(1, new Color(.8f, .9f, .96f, 0f));
        fade.AddPoint(.25f, new Color(.84f, .94f, .97f, .17f));
        var grow = new Curve();
        grow.AddPoint(new Vector2(0, .35f));
        grow.AddPoint(new Vector2(1, 1f));
        var mist = new CpuParticles3D
        {
            Name = name, Position = at, Amount = amount, Lifetime = 3.4f, Preprocess = 3.4f, ColorRamp = fade, ScaleAmountCurve = grow, Mesh = new QuadMesh { Size = Vector2.One * size, Material = haze },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring, EmissionRingAxis = Vector3.Up, EmissionRingRadius = radius, EmissionRingInnerRadius = 0f, EmissionRingHeight = .4f,
            Direction = Vector3.Up, Spread = 60f, InitialVelocityMin = .5f, InitialVelocityMax = 1.8f, Gravity = Vector3.Up * .12f, ScaleAmountMin = .6f, ScaleAmountMax = 1.2f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = sight,
        };
        mist.AddToGroup(DayNight.Pale);
        AddChild(mist);
        return mist;
    }
}
