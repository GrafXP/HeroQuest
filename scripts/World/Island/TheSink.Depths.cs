using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>What lies below the rim: the ledge, the falling river and the cellar behind it, the floor, the great seal and the shaft under it.</summary>
public partial class TheSink
{
    private const float ShaftR = 9.95f;

    // ---- the ledge ------------------------------------------------------------------------------
    private void Descent()
    {
        var (upper, lower) = (Hollow.Ledges[0], Hollow.Ledges[1]);
        // Where it leaves the rim: two posts, a rope and a board. The people of the camp warn everyone.
        Paint.At = Facing(upper[0], upper[2]);
        foreach (int side in new[] { -1, 1 })
        {
            Paint.Shaft(new Vector3(side * 2.5f, -.6f, 0), new Vector3(side * 2.4f, 2.5f, 0), .13f, .1f, Tar, 7);
            Paint.Quad(new Vector3(side * 2.4f, 2.4f, .1f), new Vector3(side * 2.4f - .5f, 2.36f, .1f), new Vector3(side * 2.4f - .46f, 1.3f, .16f), new Vector3(side * 2.4f - .05f, 1.5f, .16f), Paint("b83c2c"), .35f);
        }
        Paint.Beam(new Vector3(-2.4f, 2.05f, 0), new Vector3(2.4f, 2.2f, 0), .1f, .16f, Pine);
        Paint.At *= new Transform3D(Basis.Identity, new Vector3(0, 1.95f, -.08f)) * new Transform3D(new Basis(Vector3.Up, Pi), Vector3.Zero) * Panel(Vector3.Zero);
        Paint.Block(new Vector3(0, -.06f, 0), new Vector3(1.5f, .08f, .8f), Pine * 1.1f);
        Paint.Ring(Up(.035f), .3f, .3f, Night, 14);
        foreach (int side in new[] { -1, 1 }) Paint.Tri(new Vector3(side * .4f, .035f, -.24f), new Vector3(side * .64f, .035f, 0), new Vector3(side * .4f, .035f, .24f), Paint("b83c2c"));
        Paint.At = Transform3D.Identity;
        // A rope along the wall on the first stretch, and stakes at the drop.
        Vector3? last = null;
        for (int i = 2; i < upper.Length - 1; i += 3)
        {
            var p = upper[i];
            var out_ = ((p - Middle) with { Y = 0 }).Normalized();
            var foot = On(p.X - out_.X * 2f, p.Z - out_.Z * 2f);
            if (Abs(foot.Y - p.Y) > .7f || p.DistanceTo(Hollow.Gap[0]) < 4.5f || p.DistanceTo(Hollow.Gap[1]) < 4.5f || p.DistanceTo(Hollow.Cellar) < 8f) { last = null; continue; }
            var top = foot + Up(.95f) - out_ * .1f;
            Paint.Shaft(foot - Up(.4f), top + Up(.08f), .07f, .055f, Tar, 5);
            if (last is { } q)
            {
                var sag = q.Lerp(top, .5f) - Up(.22f);
                Paint.Shaft(q, sag, .03f, .03f, Rope, 4);
                Paint.Shaft(sag, top, .03f, .03f, Rope, 4);
            }
            last = top;
        }
        // Two planks over the place where it has broken away.
        Vector3 a = Hollow.Gap[0], b = Hollow.Gap[1];
        var way = (b - a).Normalized();
        var across = Vector3.Up.Cross(way).Normalized();
        Paint.Firm = true;
        foreach (float k in new[] { -.52f, .06f, .62f })
            Paint.Beam(a - way * .5f + across * k + Up(.1f), b + way * (.5f + k * .2f) + across * (k * .94f) + Up(.1f), .52f, .13f, Pine * Paint.Range(.75f, 1.05f), across);
        Paint.Firm = false;
        // Pegs with red cloth lead from the end of the upper ledge down to the lower one.
        var (end, start) = (upper[^1], lower[0]);
        for (int i = 0; i < 9; i++)
        {
            float t = (i + .5f) / 9f;
            float angle = DegToRad(301.5f) + (i % 2 == 0 ? .012f : -.012f);
            var dir = Radial(angle);
            float y = Lerp(start.Y + 1.2f, end.Y - .3f, t), r = 30f;
            while (r < 60f && Land.HeightAt(Middle.X + dir.X * r, Middle.Z + dir.Z * r) < y) r += .1f;
            var p = new Vector3(Middle.X, y, Middle.Z) + dir * r;
            Paint.Shaft(p + dir * .5f, p - dir * .34f + Up(.05f), .075f, .06f, Pine, 6);
            if (i % 2 != 0) continue;
            var side = dir.Cross(Vector3.Up) * .1f;
            var tip = p - dir * .28f;
            Paint.Quad(tip + side, tip - side, tip - side * .8f - Up(.62f), tip + side * 1.2f - Up(.76f), Paint("b83c2c"), .45f);
        }
        Flush("Ledge", 300f);
        Detail("LedgeScree", 180f, () =>
        {
            foreach (var trail in Hollow.Ledges)
                for (int k = 3; k < trail.Length - 2; k += 2)
                {
                    var q = trail[k];
                    if (q.DistanceTo(Hollow.Cellar) < 10 || q.DistanceTo(Hollow.Gap[0]) < 6 || q.DistanceTo(Hollow.Gap[1]) < 6) continue;
                    var back = ((q - Middle) with { Y = 0 }).Normalized();
                    var side = back.Cross(Vector3.Up);
                    for (int j = 0; j < 5; j++)
                    {
                        var spot = q + back * Paint.Range(1.7f, 2.48f) + side * Paint.Range(-1.4f, 1.4f);
                        var foot = On(spot.X, spot.Z);
                        if (Abs(foot.Y - q.Y) > 1.45f) continue;
                        Paint.Boulder(foot, Paint.Range(.13f, .5f), Basalt.Lerp(Grey, Paint.Range(0, .7f)), Paint.Range(.45f, 1.15f), 0, 2, 6);
                    }
                }
        });
        var rest = lower[lower.Length / 3];
        Put(new Checkpoint { Name = "LedgeRest", Size = new Vector3(5, 4, 5) }, Facing(rest, rest * 2f - lower[lower.Length / 3 + 2]) with { Origin = rest });
        // Where the ledge is at its widest. Beside it stays a metre to walk.
        Put(new Urn(), new Transform3D(Basis.Identity, On(589.1f, 443.5f) - Up(.05f)));
    }

    // ---- the river ------------------------------------------------------------------------------
    /// <summary>The place of the falling water after so many seconds.</summary>
    private Vector3 Falling(float t) => Hollow.Lip + Hollow.Flow * (.4f + Hollow.FlowSpeed * t) - Up(4.9f * t * t);

    private void WaterFall()
    {
        var side = new Vector3(-Hollow.Flow.Z, 0, Hollow.Flow.X);
        float time = Sqrt((Hollow.Lip.Y - Hollow.Pool.Y) / 4.9f);
        const int rows = 30, columns = 10;
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var (back, spread, phase) in new[] { (0f, 1f, 0f), (.55f, .86f, 7.3f), (-.4f, .62f, 3.1f) })
        {
            (Vector3 At, float Along) P(int i, int j)
            {
                float t = time * i / rows, x = j / (float)columns - .5f;
                float half = Lerp(2.7f, 3.9f, t / time) * spread;
                var p = Falling(t) + side * (x * 2f * half) - Hollow.Flow * (back * Min(1f, t * 3f) + .5f * Abs(x) * t + .16f * Sin(j * 2.1f + phase) * Min(1f, t * 2f));
                return (p, t * 7f + 4.9f * t * t);
            }
            void Corner(int i, int j)
            {
                var (at, along) = P(i, j);
                tool.SetNormal(Vector3.Up);
                tool.SetColor(new Color(1, Abs(j / (float)columns - .5f) * 2f * Min(1f, i / 5f), 0));
                // Neighbouring sheets show different streaks.
                tool.SetUV(new Vector2(along + phase * 3f, (j + phase) / columns));
                tool.AddVertex(at);
            }
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < columns; j++)
                    foreach (var (u, v) in new[] { (i, j), (i, j + 1), (i + 1, j), (i, j + 1), (i + 1, j + 1), (i + 1, j) }) Corner(u, v);
        }
        tool.SetMaterial(Island.Waters.Paint(2));
        AddChild(new MeshInstance3D { Name = "Fall", Mesh = tool.Commit(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        var pool = Island.Waters.Paint(1);
        pool.SetShaderParameter("impact", new Vector2(Hollow.Pool.X, Hollow.Pool.Z));
        AddChild(new MeshInstance3D { Name = "Pool", Mesh = Disc(Hollow.PoolRadius), MaterialOverride = pool, Position = Hollow.Pool, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddChild(new MeshInstance3D { Name = "Drain", Mesh = Waters.Ribbon(Hollow.Drain, Island.Waters.Paint(2)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });

        // The hard rock from which it leaps.
        var lip = Hollow.Lip;
        Paint.At = Facing(lip, lip + Hollow.Flow);
        Paint.Firm = true;
        Paint.Beam(new Vector3(0, -1.1f, -2.6f), new Vector3(0, -1.25f, .55f), 6f, 1.3f, Basalt, Vector3.Right);
        foreach (int k in new[] { -1, 1 })
        {
            Paint.Boulder(new Vector3(k * 3.7f, -.4f, -.6f), 1.5f, Basalt, .8f, .05f, 3, 8);
            Paint.Boulder(new Vector3(k * 4.1f, -.2f, -3f), 1.2f, Grey, .8f, .1f, 3, 8);
        }
        Paint.Firm = false;
        Flush("FallLip", 500f);

        Detail("WetRocks", 170f, () =>
        {
            Paint.Firm = true;
            for (int i = 0; i < 22; i++)
            {
                var at = Hollow.Pool + Radial(i * 2.4f) * Paint.Range(4.9f, 8.4f);
                if (at.DistanceTo(Middle) < 16f || at.DistanceTo(Middle) > Hollow.Pool.DistanceTo(Middle) + 6f) continue;
                var foot = On(at.X, at.Z);
                Paint.Boulder(foot, Paint.Range(.44f, 1.38f), Basalt * Paint.Range(.51f, .98f), .72f, 0, 3, 7, true);
            }
        });
        Mist("PoolMist", Hollow.Pool + Up(.8f), 3.6f, 52, 6.5f, 260f);
        var sprayPaint = new StandardMaterial3D { AlbedoColor = new Color("bbdfed"), Roughness = .8f };
        AddChild(new CpuParticles3D
        {
            Name = "Spindrift", Position = Hollow.Pool, Amount = 130, Lifetime = 1.65f, Preprocess = 1.65f,
            Mesh = new SphereMesh { Radius = .054f, Height = .34f, Rings = 1, RadialSegments = 4, Material = sprayPaint },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring, EmissionRingAxis = Vector3.Up,
            EmissionRingInnerRadius = .4f, EmissionRingRadius = 2.65f, EmissionRingHeight = .24f,
            Direction = Vector3.Up, Spread = 44f, InitialVelocityMin = 3.4f, InitialVelocityMax = 8.2f, Gravity = Vector3.Down * 10f,
            ParticleFlagAlignY = true, ScaleAmountMin = .32f, ScaleAmountMax = 1.2f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 125f,
        });
        VaultKit.Light(this, Hollow.Pool + Up(2.4f), new Color("76cce4"), 12f, .69f);
        var spray = Falling(time * .47f);
        Mist("LedgeMist", new Vector3(spray.X, Hollow.Cellar.Y - 1f, spray.Z), 2.2f, 14, 2.6f, 90f);
        var roar = SoundLoop.On(this, "waterfall", 1f, Hollow.Pool, .5f);
        roar.Column = 62f;
    }

    /// <summary>A flat round sheet. The water paint hides what lies under the ground.</summary>
    private static Mesh Disc(float r)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetNormal(Vector3.Up);
        for (int i = 0; i < 24; i++)
            for (int k = 0; k < 4; k++)
            {
                Vector3 P(int a, int b) => Radial(a * Tau / 24f) * (r * b / 4f);
                foreach (var p in new[] { P(i, k), P(i + 1, k + 1), P(i, k + 1), P(i, k), P(i + 1, k), P(i + 1, k + 1) }) tool.AddVertex(p);
            }
        return tool.Commit();
    }

    // A strip of mountain silhouettes above each panel. Below it the road is swallowed.
    private void PaintedHour(int i)
    {
        ItemModels.FadingLights(Paint, i, 1f);
        for (int k = 0; k < 7; k++)
        {
            float x = -.54f + k * .18f;
            float high = .74f + .235f * Abs(Sin(4.4f * i + k * 2.4f));
            var peak = new Vector3(x + .028f, .007f, -high);
            Paint.Tri(new(x - .092f, .007f, -.69f), peak, new(x + .09f, .007f, -.69f), Paint("39767a") * (1f - .15f * i));
            Paint.Tri(new(x, .009f, -.69f), peak + Up(.002f), new(x + .09f, .009f, -.69f), Paint("23465b"));
        }
        for (int k = 0; k < 2; k++)
        {
            float x = k == 0 ? -1 : 1;
            Paint.Tri(new(x * .54f, .009f, .97f), new(x * .16f, .009f, .97f), new(x * .07f, .009f, .62f), Bronze * .81f);
            Paint.Tri(new(x * .51f, .008f, .91f), new(x * .51f, .008f, .75f), new(x * .12f, .008f, .6f), Paint("386076"));
        }
        for (int k = 0; k < 5 - i; k++) Paint.Ring(new(0, .011f, .97f - .078f * k), .021f, .021f, Chalk, 6);
        for (int k = 0; k < 19; k++)
        {
            var d = Radial((k + .5f) * Tau / 19f);
            var w = d.Cross(Vector3.Up) * .018f;
            Paint.Tri(d * .548f - w + Up(.006f), d * .548f + w + Up(.006f), d * .591f + Up(.006f), Bronze * .8f);
        }
    }

    /// <summary>A cellar of the wardens in the rock behind the water. Someone has painted down what they knew.</summary>
    private void Cellar()
    {
        Cover("Veil", 4.9f);
        var room = Facing(Hollow.Cellar, Middle);
        Paint.At = room;
        Paint.Firm = true;
        foreach (int side in new[] { -1, 1 })
        {
            for (int i = 0; i < 6; i++) Paint.Block(new Vector3(side * 4.1f, -.4f, -2.7f - i * 1.5f), new Vector3(3.2f, 5.4f + Paint.Range(0, .1f), 1.54f), Basalt * Paint.Range(.85f, 1.05f), rough: .02f);
            // The portal: rough pillars, half natural.
            Paint.Block(new Vector3(side * 2.35f, -.5f, -1.75f), new Vector3(1.15f, 4.6f, 1.2f), Grey * .86f, taper: .08f, rough: .05f);
            Paint.Boulder(new Vector3(side * 4.5f, 1.1f, -3f), 1.8f, Basalt, 1.35f, .1f, 3, 8, true);
            Paint.Boulder(new Vector3(side * 4f, 4.5f, -2.9f), 1.9f, Basalt, .95f, .1f, 3, 8, true);
        }
        Paint.Block(new Vector3(0, -.4f, -12.1f), new Vector3(11f, 5.5f, 2.4f), Basalt * .9f);
        for (int i = 0; i < 7; i++) Paint.Beam(new Vector3(-5.6f, 4.75f, -2.2f - i * 1.42f), new Vector3(5.6f, 4.75f, -2.2f - i * 1.42f), 1.46f, .5f, Basalt * Paint.Range(.7f, .85f));
        Paint.Beam(new Vector3(-3.3f, 4.35f, -1.75f), new Vector3(3.3f, 4.35f, -1.75f), 1.3f, .75f, Grey * .86f);
        Paint.Boulder(new Vector3(0, 5.8f, -2.5f), 1.9f, Basalt, .7f, .1f, 3, 9, true);
        Paint.Block(new Vector3(0, -.3f, -6.1f), new Vector3(5.6f, .34f, 10f), Grey * .62f, rough: .005f);
        Paint.Firm = false;
        for (int i = -2; i <= 2; i++)
            for (int j = 0; j < 9; j++)
                if (Paint.Pick(11) > 0) Paint.Block(new Vector3(i * 1.02f, .03f, -1.7f - j), new Vector3(1f, .03f, .97f), Basalt * Paint.Range(1.05f, 1.5f), rough: .004f);

        // The back wall: five stand in a circle and look in. Seen from above, like a map.
        Paint.At = room * Panel(new Vector3(0, 2.35f, -10.86f));
        Paint.Ring(Vector3.Zero, 2.05f, 2.05f, Ink, 40);
        Paint.Ring(Up(.01f), 2.03f, .09f, Bronze, 40, .16f);
        for (int i = 0; i < 40; i++)
        {
            // The land around them.
            var d = Radial(i * Tau / 40f);
            var w = d.Cross(Vector3.Up) * .11f;
            Paint.Tri(d * 1.62f - w + Up(.012f), d * 1.62f + w + Up(.012f), d * Paint.Range(1.76f, 1.9f) + Up(.012f), i % 3 == 0 ? Paint("38998b") : Paint("214457"));
        }
        Paint.Ring(Up(.015f), .62f, .62f, Night * .5f, 30);
        Paint.Ring(Up(.02f), .64f, .035f, Chalk, 30, .3f);
        Paint.Quad(new Vector3(-.36f, .025f, 0), new Vector3(0, .025f, -.055f), new Vector3(.36f, .025f, 0), new Vector3(0, .025f, .055f), Paint("8a72e8"));
        for (int i = 0; i < 5; i++)
        {
            float a = -Pi / 2f + i * Tau / 5f;
            var d = Radial(a);
            var w = d.Cross(Vector3.Up);
            for (int k = 0; k < 4; k++) Paint.Ring(d * (.72f + k * .085f) + Up(.02f), .035f, .016f, Gold, 8);
            Paint.Tri(d * 1.06f + Up(.02f), d * 1.56f - w * .27f + Up(.02f), d * 1.56f + w * .27f + Up(.02f), Sign(i) * .8f);
            Paint.Ring(d * 1.13f + Up(.03f), .135f, .135f, Gold, 14);
            Paint.Ring(d * 1.13f + Up(.034f), .1f, .1f, Ink, 14);
            Paint.Tri(d * 1.05f + Up(.04f), d * 1.19f - w * .07f + Up(.04f), d * 1.19f + w * .07f + Up(.04f), Chalk);
        }
        // The long walls: the five gifts on one side, on the other a picture that someone has struck off.
        foreach (int side in new[] { -1, 1 })
        {
            Paint.At = room * new Transform3D(new Basis(Vector3.Up, -side * Pi / 2f), new Vector3(side * 2.41f, 2.2f, -6.4f)) * Panel(Vector3.Zero);
            Paint.Quad(new Vector3(-3.3f, 0, -1.2f), new Vector3(3.3f, 0, -1.2f), new Vector3(3.3f, 0, 1.2f), new Vector3(-3.3f, 0, 1.2f), Ink);
            foreach (float z in new[] { -1.12f, 1.12f }) Paint.Quad(new Vector3(-3.24f, .01f, z - .03f), new Vector3(3.24f, .01f, z - .03f), new Vector3(3.24f, .01f, z + .03f), new Vector3(-3.24f, .01f, z + .03f), Bronze);
            var middle = Paint.At;
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 1.26f;
                Paint.At = middle * new Transform3D(Basis.Identity, new Vector3(x, .01f, 0));
                if (side < 0)
                {
                    Paint.Ring(Vector3.Zero, .54f, .035f, Gold, 24);
                    Emblem(i, .4f, Sign(i), .01f);
                    if (i < 4) Paint.Tri(new Vector3(.59f, .01f, -.09f), new Vector3(.59f, .01f, .09f), new Vector3(.71f, .01f, 0), Chalk);
                }
                else if (i < 2) PaintedHour(i);
                else
                {
                    // A chipped hollow, with the lime visible along the fracture.
                    for (int k = 0; k < 20; k++)
                    {
                        Vector3 Edge(int j, float scale)
                        {
                            float angle = j * Tau / 20;
                            float r = .95f + .043f * Sin(7 * angle + i);
                            return new Vector3(.59f * Cos(angle), .007f, 1.01f * Sin(angle)) * r * scale;
                        }
                        var a = Edge(k, 1f);
                        var b = Edge(k + 1, 1f);
                        var tint = Paint.Range(.78f, 1.18f);
                        Paint.Tri(a, b, Up(.005f), Basalt * tint);
                        Paint.Quad(a, b, Edge(k + 1, 1.06f), Edge(k, 1.06f), Grey * tint);
                    }
                }
            }
        }
        Paint.At = room;
        foreach (int side in new[] { -1, 1 })
        {
            Paint.Firm = true;
            Paint.Block(new Vector3(side * 1.7f, .03f, -10f), new Vector3(1.1f, .5f, .9f), Grey * .8f);
            Paint.Firm = false;
            for (int k = 0; k < 5; k++) Paint.Boulder(new Vector3(side * Paint.Range(1.5f, 2.3f), .06f, Paint.Range(-9f, -2.4f)), Paint.Range(.1f, .26f), Basalt, .7f, 0, 2, 6);
            Put(new VaultProp { Prop = "Candles", Size = .85f, LightRange = 5f, LightEnergy = 1.2f }, room * new Transform3D(new Basis(Vector3.Up, side), new Vector3(side * 1.7f, .53f, -10f)));
        }
        Flush("VeilCellar", 130f);
        // The three missing pieces of the painting. They wait for whoever finds them.
        var mural = new Mural { Name = "Mural" };
        for (int i = 2; i < 5; i++)
        {
            Paint.Quad(new Vector3(-.61f, 0, -1.02f), new Vector3(.6f, 0, -1.05f), new Vector3(.62f, 0, 1.03f), new Vector3(-.6f, 0, 1.04f), Ink * 1.15f);
            Paint.Quad(new Vector3(-.61f, -.004f, -1.05f), new Vector3(.63f, -.004f, -1.08f), new Vector3(.65f, -.004f, 1.06f), new Vector3(-.63f, -.004f, 1.07f), Grey * .7f);
            PaintedHour(i);
            mural.Pieces[i - 2] = new MeshInstance3D
            {
                Name = $"Piece{i - 1}", Mesh = Paint.Bake(Material), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Transform = new Transform3D(new Basis(Vector3.Up, -Pi / 2f), new Vector3(.62f, 2.2f, 0)) * Panel(Vector3.Zero) * new Transform3D(Basis.Identity, new Vector3((i - 2) * 1.26f, .03f, 0)),
            };
        }
        Put(mural, room * new Transform3D(Basis.Identity, new Vector3(1.79f, 0, -6.4f)));
        Put(new Tablet { Name = "VeilWord", Text = "Five in a circle. None of them looks out." }, room * new Transform3D(Basis.Identity, new Vector3(0, .05f, -9.6f)));
        Put(new Checkpoint { Name = "VeilRest", Size = new Vector3(5, 4, 5) }, room * new Transform3D(new Basis(Vector3.Up, Pi), new Vector3(0, .06f, -4.4f)));
        Put(new Urn(), room * new Transform3D(Basis.Identity, new Vector3(-1.9f, .06f, -8.2f)));
        Put(new Urn(), room * new Transform3D(Basis.Identity, new Vector3(1.95f, .06f, -7.6f)));
        Put(new ArrowRack { Fills = 20 }, room * new Transform3D(new Basis(Vector3.Up, -1.2f), new Vector3(1.9f, .05f, -3.6f)));
        VaultKit.Light(this, room * new Vector3(0, 2.9f, -2.6f), new Color("a9e6ee"), 8f, 1.1f);
    }

    // ---- the floor ------------------------------------------------------------------------------
    private void Bottom()
    {
        // A ring of worn pavement around the great seal.
        Paint.At = new Transform3D(Basis.Identity, Middle);
        Paint.Firm = true;
        for (int ring = 0; ring < 4; ring++)
        {
            float r0 = ShaftR + ring * 1.35f, r1 = r0 + 1.32f;
            int n = 34 + ring * 5;
            for (int i = 0; i < n; i++)
            {
                bool worn = ring == 3 && Paint.Pick(3) == 0;
                float a = (i + ring * .37f) * Tau / n, b = a + Tau / n * .985f, lift = .05f + Paint.Range(-.012f, .02f);
                // In the north every slab is there: below them lies the room behind the door.
                if (worn && Abs(AngleDifference((a + b) / 2f, -Pi / 2f)) > .4f) continue;
                var inside = Radial((a + b) / 2f) * ((r0 + r1) / 2f) - Up(.5f);
                Vector3 P(float t, float r, float y) => Radial(t) * r + Up(y);
                var tint = Grey * Paint.Range(.62f, .84f);
                // The innermost ring closes the ragged edge of the shaft.
                Paint.Face(P(a, r0, lift), P(b, r0, lift), P(b, r1, lift), inside, tint);
                Paint.Face(P(a, r0, lift), P(b, r1, lift), P(a, r1, lift), inside, tint);
                foreach (float r in new[] { r0, r1 })
                {
                    Paint.Face(P(a, r, lift), P(b, r, lift), P(b, r, -.7f), inside, tint * .7f);
                    Paint.Face(P(a, r, lift), P(b, r, -.7f), P(a, r, -.7f), inside, tint * .7f);
                }
                Paint.Face(P(a, r0, -.7f), P(b, r0, -.7f), P(b, r1, -.7f), inside + Up(1f), tint * .5f);
                Paint.Face(P(a, r0, -.7f), P(b, r1, -.7f), P(a, r1, -.7f), inside + Up(1f), tint * .5f);
            }
        }
        Paint.Firm = false;
        Paint.Ring(Up(.085f), ShaftR + .5f, .16f, Bronze, 60, .1f);
        Flush("SealRing", 420f);

        // Stumps of five lamps between the wardens' directions.
        for (int i = 0; i < 5; i++)
        {
            float a = -Pi / 2f + (i + .5f) * Tau / 5f;
            var p = Radial(a) * 16.2f + Middle;
            Paint.At = new Transform3D(new Basis(Vector3.Up, -a), On(p.X, p.Z));
            Paint.Firm = true;
            Paint.Block(Up(-.3f), new Vector3(1.5f, .8f, 1.5f), Grey * .8f, taper: .1f);
            Paint.Shaft(Up(.4f), Up(2.2f + i % 3 * .7f), .42f, .36f, Pale * .76f, 9);
            Paint.Firm = false;
            float top = 2.2f + i % 3 * .7f;
            Paint.Shaft(Up(.44f), Up(.68f), .61f, .43f, Basalt, 9);
            Paint.Shaft(Up(top - .29f), Up(top - .21f), .42f, .425f, Bronze * .78f, 9);
            Paint.Shaft(Up(top - .17f), Up(top + .08f), .38f, .63f, Grey, 9);
            Paint.Shaft(Up(top + .08f), Up(top + .14f), .63f, .62f, Iron, 9);
            // The bowls have gone cold. A few still hold chips of blue glass.
            if (i % 3 == 1) continue;
            for (int j = 0; j < 7; j++)
            {
                var base_ = Up(top + .13f) + Radial(j * 2.4f) * .41f;
                Paint.Shaft(base_, base_ + Up(.17f + .13f * Sin(j * 1.6f)), .083f, .015f, Paint("509298"), 4);
            }
            var glow = new Color("76d7db");
            var glass = VaultKit.Pigment(glow, polish: .5f);
            glass.SetShaderParameter("fill", 1.8f);
            Put(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = .27f, Height = .21f, RadialSegments = 9, Rings = 3, Material = glass },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 145f,
            }, Paint.At * new Transform3D(Basis.Identity, Up(top + .18f)));
            VaultKit.Light(this, Paint.At * (Up(top + .49f) + Vector3.Left * .74f), glow, 14f, 1.75f);
            // The upper part lies beside it.
            Paint.Shaft(new Vector3(1.6f, .3f, 1.4f), new Vector3(3.1f, .34f, 2.6f), .36f, .34f, Pale * .7f, 9);
            Paint.Boulder(new Vector3(1.2f, .1f, -1.3f), .4f, Grey, .7f, 0, 2, 6);
        }
        Flush("LampStumps", 260f);

        // The missing half of the house, and a cart from the old road.
        var home = OnRim(331f, 3.4f);
        var way = ((home - Middle) with { Y = 0 }).Normalized();
        var heap = Middle + way * 23.5f;
        Paint.At = Facing(On(heap.X, heap.Z), Middle);
        Paint.Firm = true;
        for (int i = 0; i < 9; i++) Paint.Block(new Vector3(Paint.Range(-3f, 3f), -.3f, Paint.Range(-1.4f, 2f)), new Vector3(Paint.Range(.6f, 1.5f), Paint.Range(.5f, 1.3f), Paint.Range(.4f, .9f)), Lime * Paint.Range(.55f, .8f), Paint.Range(0, 3f), .1f, .08f);
        Paint.Firm = false;
        for (int i = 0; i < 11; i++)
        {
            var p = new Vector3(Paint.Range(-3f, 3f), Paint.Range(.1f, 1f), Paint.Range(-1.6f, 2.4f));
            var d = new Vector3(Paint.Range(-1, 1), Paint.Range(.1f, .8f), Paint.Range(-1, 1)).Normalized() * Paint.Range(1f, 2.2f);
            Paint.Beam(p - d * .5f, p + d, .2f, .22f, Tar);
        }
        for (int i = 0; i < 24; i++)
        {
            var p = new Vector3(Paint.Range(-3.6f, 3.6f), 0, Paint.Range(-1.6f, 3.4f));
            var g = Paint.At * p;
            Paint.Block(new Vector3(p.X, On(g.X, g.Z).Y - Paint.At.Origin.Y - .02f, p.Z), new Vector3(.56f, .09f, .5f), Tile * Paint.Range(.7f, 1.05f), Paint.Range(0, 3f), rough: .05f);
        }
        Detail("FallenWindow", 165f, () =>
        {
            Paint.Firm = true;
            // The same shutter and tiles as the rim house, lying against the rubble.
            var at = Paint.At;
            Paint.At = at * new Transform3D(Basis.FromEuler(new(-.62f, -.13f, -.23f)), new(-.71f, -.12f, 2.12f));
            foreach (int side in new[] { -1, 1 })
            {
                Paint.Block(new(side * 1.28f, 0, 0), new(.9f, 2.52f, .36f), Lime * .62f, rough: .04f);
                Paint.Beam(new(side * .86f, .38f, .2f), new(side * .86f, 2.58f, .2f), .14f, .18f, Tar);
            }
            foreach (float h in new[] { .62f, 2.43f })
                Paint.Beam(new(-1.96f, h, .2f), new(1.94f, h, .2f), .24f, .18f, Pine);
            for (int k = 0; k < 4; k++)
                Paint.Block(new(-.7f + k * .18f, .68f, .17f), new(.166f, 1.55f, .07f), Paint("38625a") * Paint.Range(.68f, .95f));
            Paint.At = at * new Transform3D(Basis.FromEuler(new(.49f, .37f, -.18f)), new(1.65f, 1.1f, .56f));
            for (int j = -2; j < 3; j++) Paint.Beam(new(j * .64f, 0, -2.25f), new(j * .64f, 0, 2.3f), .15f, .23f, Tar);
            for (int j = -2; j < 3; j++)
                for (int k = -3; k < 4; k++)
                    if (Paint.Pick(6) != 0) Paint.Block(new(.64f * j, .11f, k * .59f), new(.622f, .09f, .58f), Tile * Paint.Range(.64f, 1.04f), rough: .012f);
        });
        Flush("FallenHalf", 260f);

        var cart = Middle + Radial(DegToRad(126f)) * 21f;
        Paint.At = Settled(cart, Basis.FromEuler(new Vector3(.16f, 1.1f, .42f)));
        Paint.Firm = true;
        Paint.Block(Up(.55f), new Vector3(1.5f, .14f, 2.6f), Pine * .8f);
        foreach (int side in new[] { -1, 1 })
        {
            Paint.Beam(new Vector3(side * .74f, .95f, -1.3f), new Vector3(side * .74f, .95f, 1.3f), .08f, .4f, Pine * .75f, Vector3.Right);
            Paint.Beam(new Vector3(side * .4f, .6f, 1.3f), new Vector3(side * .4f, .2f, 3f), .1f, .1f, Tar);
            if (side < 0) continue;
            for (int k = 0; k < 12; k++) Paint.Beam(new Vector3(.95f, .55f + Sin(k * Tau / 12) * .62f, Cos(k * Tau / 12) * .62f), new Vector3(.95f, .55f + Sin((k + 1) * Tau / 12) * .62f, Cos((k + 1) * Tau / 12) * .62f), .1f, .1f, Tar);
            for (int k = 0; k < 4; k++) Paint.Beam(new Vector3(.95f, .55f - Sin(k * Pi / 4) * .6f, -Cos(k * Pi / 4) * .6f), new Vector3(.95f, .55f + Sin(k * Pi / 4) * .6f, Cos(k * Pi / 4) * .6f), .07f, .06f, Pine);
        }
        Flush("FallenCart", 200f);
        // Two jars have rolled clear of the shafts.
        foreach (var off in new[] { new Vector3(2.44f, 0, -.79f), new Vector3(3.24f, 0, .11f) }) Put(new Urn(), Settled(cart + off, Basis.Identity));
        Put(new Checkpoint { Name = "DepthRest", Size = new Vector3(9, 4, 9) }, Facing(On(577f, 497f), Middle * 2f - On(577f, 497f)) with { Origin = On(577f, 497f) });
    }

    // ---- the shaft and the door -----------------------------------------------------------------
    /// <summary>Under the great seal: a round shaft, and at its bottom the door of the sixth dungeon.</summary>
    private void Shaft()
    {
        float depth = Hollow.Floor - Hollow.Shaft;
        Paint.At = new Transform3D(Basis.Identity, Middle - Up(depth));
        Paint.Firm = true;
        const float inset = 10.35f;
        const int sides = 48;
        int rows = 12;
        for (int j = 0; j < rows; j++)
            for (int i = 0; i < sides; i++)
            {
                float a = (i + j % 2 * .5f) * Tau / sides, b = a + Tau / sides, y0 = depth * j / rows, y1 = depth * (j + 1) / rows;
                Vector3 p = Radial(a) * ShaftR, q = Radial(b) * ShaftR;
                var outside = Radial((a + b) / 2f) * 20f + Up(y0);
                var tint = Basalt * (Paint.Range(.8f, 1.15f) * Lerp(.72f, 1f, j / (float)rows));
                // The recessed doorway has bodies of its own, see Vestibule.
                if (j is >= 1 and <= 5 && p.Z < -9f && q.Z < -9f && p.X < 2.4f && q.X > -2.4f)
                {
                    Paint.Firm = false;
                    foreach (var end in new[] { p, q })
                    {
                        if (Abs(end.X) < 2.4f) continue;
                        var edge = new Vector3(Sign(end.X) * 2.32f, 0, -inset);
                        Paint.Quad(end + Up(y0), end + Up(y1), edge + Up(y1), edge + Up(y0), tint * .84f);
                    }
                    Paint.Firm = true;
                    continue;
                }
                Paint.Face(p + Up(y0), q + Up(y0), q + Up(y1), outside, tint);
                Paint.Face(p + Up(y0), q + Up(y1), p + Up(y1), outside, tint);
                // Bevels painted within the face. The seal passes the entire wall.
                Paint.Firm = false;
                var u = p * .999f;
                var v = q * .999f;
                Paint.Quad(u + Up(y0), v + Up(y0), v + Up(y0 + .06f), u + Up(y0 + .06f), tint * .46f);
                Paint.Quad(u + Up(y1), v + Up(y1), v + Up(y1 - .05f), u + Up(y1 - .05f), tint * 1.4f);
                Paint.Quad(u + Up(y0), u.Lerp(v, .036f) + Up(y0 + .06f), u.Lerp(v, .036f) + Up(y1 - .05f), u + Up(y1), tint * .59f);
                Paint.Firm = true;
            }
        Paint.Firm = false;
        // Five painted lines run down from the wardens. Halfway they turn into pictures of the gifts.
        for (int i = 0; i < 5; i++)
        {
            float a = -Pi / 2f + i * Tau / 5f + .32f;
            var frame = Paint.At;
            Paint.At = frame * new Transform3D(new Basis(Vector3.Up, -a - Pi / 2f), Radial(a) * (ShaftR - .06f)) * Panel(Vector3.Zero);
            Paint.Quad(new Vector3(-.09f, 0, -depth + .4f), new Vector3(.09f, 0, -depth + .4f), new Vector3(.09f, 0, -10.6f), new Vector3(-.09f, 0, -10.6f), Sign(i) * .8f);
            Paint.Quad(new Vector3(-.09f, 0, -7.4f), new Vector3(.09f, 0, -7.4f), new Vector3(.09f, 0, -2f), new Vector3(-.09f, 0, -2f), Sign(i) * .8f);
            Paint.At *= new Transform3D(Basis.Identity, new Vector3(0, .02f, -9f));
            Paint.Ring(Vector3.Zero, 1.3f, 1.3f, Ink, 24);
            Paint.Ring(Up(.01f), 1.28f, .09f, Gold, 24);
            Emblem(i, .9f, Sign(i), .015f);
            Paint.At = frame;
        }
        // Recess the masonry outwards. Nothing projects into the lift.
        foreach (int s in new[] { -1, 1 })
            for (int j = 0; j < 5; j++)
                Paint.Block(new(s * 2.46f, 1.5f + j * 1.5f, -10.04f), new(.38f, 1.48f, .84f), Grey * (.59f + .07f * (j % 2)), rough: .008f);
        Paint.Block(new(0, 1.46f, -10.22f), new(6.5f, .21f, .91f), Basalt, rough: .01f);
        Paint.Block(new(0, 7.94f, -10.16f), new(6.48f, 1.12f, .72f), Basalt, rough: .01f);
        Paint.Block(new(0, 7.91f, -10.04f), new(5.55f, .29f, .56f), Grey, rough: .008f);
        Paint.At = new Transform3D(Basis.Identity, new Vector3(Middle.X, Sill, Middle.Z - inset)) * Panel(Vector3.Zero);
        void Plate(float x0, float y0, float x1, float y1, Color col, float lift) =>
            Paint.Quad(new Vector3(x0, lift, -y1), new Vector3(x1, lift, -y1), new Vector3(x1, lift, -y0), new Vector3(x0, lift, -y0), col);
        foreach (int side in new[] { -1, 1 })
            for (int j = 0; j < 8; j++)
                Plate(side * 2.14f - .125f, j * .78f, side * 2.14f + .125f, j * .78f + .73f, j % 2 == 1 ? Basalt : Grey * .68f, -.008f);
        Plate(-2.45f, 6f, 2.45f, 6.5f, Night, -.02f);
        Flush("Shaft", 200f);
        // Both leaves with the eye on them go up in one piece.
        Paint.At = Panel(Vector3.Zero);
        Plate(-2f, 0, 2f, 6f, Iron, -.006f);
        foreach (int side in new[] { -1, 1 })
        {
            Plate(side * 1.02f - .92f, .1f, side * 1.02f + .92f, 5.9f, Paint("4f4a63"), 0);
            for (int k = 0; k < 5; k++) Plate(side * 1.02f - .92f, .3f + k * 1.32f, side * 1.02f + .92f, .42f + k * 1.32f, Bronze * .75f, .006f);
        }
        // Inset panels, lintel stones and hammered studs stay behind the face of the lock.
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * 1.02f;
            foreach (float h in new[] { .56f, 4.49f })
            {
                Plate(x - .69f, h, x + .69f, h + .95f, Night, .003f);
                Plate(x - .56f, h + .12f, x + .56f, h + .85f, Basalt, .005f);
                Paint.Tri(new(x - .66f, .006f, -h), new(x + .66f, .006f, -h), new(x - .56f, .006f, -h - .12f), Grey);
            }
            for (int j = 0; j < 5; j++)
                foreach (float dx in new[] { -.78f, .78f })
                    Paint.Ring(new(x + dx, .01f, -.36f - j * 1.32f), .066f, .066f, Gold * .88f, 8);
            Plate(x - .94f, .02f, x - .89f, 5.94f, Bronze, .009f);
            Plate(x + .89f, .02f, x + .94f, 5.94f, Bronze, .009f);
        }
        // An eye over both leaves. It is shut.
        var lid = Paint.At;
        Paint.At = lid * new Transform3D(Basis.Identity, new Vector3(0, .012f, -3.35f));
        Paint.Ring(Vector3.Zero, 1.42f, 1.42f, Ink, 36);
        Paint.Ring(Up(.006f), 1.4f, .12f, Gold, 36);
        Paint.Quad(new Vector3(-1.12f, .012f, 0), new Vector3(0, .012f, -.2f), new Vector3(1.12f, .012f, 0), new Vector3(0, .012f, .2f), Chalk * .8f);
        for (int i = 0; i < 5; i++)
        {
            float a = Lerp(.45f, Pi - .45f, i / 4f);
            Paint.Tri(new Vector3(Cos(a) * .82f - .07f, .012f, Sin(a) * .5f), new Vector3(Cos(a) * .82f + .07f, .012f, Sin(a) * .5f), new Vector3(Cos(a) * 1.18f, .012f, Sin(a) * 1.02f), Sign(i));
        }
        Paint.At = Transform3D.Identity;
        Vestibule(inset, Paint.Bake(Material));
    }

    // ---- the great seal -------------------------------------------------------------------------
    private const float GreatSealTravel = 16.6f;

    /// <summary>A stone lid on the shaft, held by the chains of the wardens who have not let go yet.</summary
    private void Lid()
    {
        var seal = new GreatSeal { Name = "GreatSeal", Travel = GreatSealTravel };
        const float r = GreatSeal.Radius;
        Paint.At = Transform3D.Identity;
        Paint.Shaft(Up(-1.3f), Up(-.1f), r, r, Basalt * .8f, 48);
        Paint.Shaft(Up(-.12f), Up(.27f), r, r - .16f, Basalt, 48);
        Paint.Ring(Up(.28f), r - .17f, .5f, Bronze * .8f, 48);
        Paint.Ring(Up(.283f), r - .75f, .1f, Gold, 48, .2f);
        for (int i = 0; i < 24; i++)
        {
            // Worn slabs between two rings, then the star.
            float a = i * Tau / 24f, b = a + Tau / 24f * .97f;
            Paint.Quad(Radial(a) * 8.5f + Up(.281f), Radial(b) * 8.5f + Up(.281f), Radial(b) * 6.1f + Up(.281f), Radial(a) * 6.1f + Up(.281f), Basalt * Paint.Range(.9f, 1.3f));
        }
        Paint.Seal(Up(.285f), 5.9f, false);
        Paint.Ring(Up(.31f), 1.75f, 1.75f, Night, 32);
        Paint.Ring(Up(.314f), 1.75f, .14f, Gold, 32);
        for (int i = 0; i < 5; i++)
        {
            var d = ((Hollow.Wardens[i] - Middle) with { Y = 0 }).Normalized();
            float turn = Atan2(d.X, d.Z);
            Paint.At = new Transform3D(new Basis(Vector3.Up, turn), d * 7.3f + Up(.29f));
            Paint.Ring(Vector3.Zero, 1.08f, 1.08f, Ink, 24);
            Paint.Ring(Up(.004f), 1.06f, .09f, Gold, 24);
            Emblem(i, .74f, Sign(i), .008f);
            Paint.At = new Transform3D(new Basis(Vector3.Up, turn), d * 8.95f);
            Paint.Block(Up(.1f), new Vector3(1.2f, .85f, .85f), Bronze * .8f, taper: .18f, rough: .02f);
            Paint.At = Transform3D.Identity;
        }
        seal.Stone = Paint.Bake(Material);

        for (int i = 0; i < 5; i++)
        {
            var from = i == 0 ? new Vector3(Middle.X, Hollow.Wardens[0].Y - 1.75f, PierEnd + 3.1f) : Lip(i);
            var d = ((Hollow.Wardens[i] - Middle) with { Y = 0 }).Normalized();
            var to = Middle + d * 9.1f + Up(.95f);
            var line = new List<Vector3>();
            float sag = i == 0 ? .6f : 3.6f;
            for (int k = 0; k <= 40; k++)
            {
                float t = k / 40f;
                line.Add(from.Lerp(to, t) - Up(sag * 4f * t * (1f - t)) - Middle);
            }
            Chain(line, 1.12f, Iron * 1.05f);
            seal.Chains[i] = Paint.Bake(Material);
            // Where it comes within reach of the ground it is as solid as it looks. High up nobody can tell.
            var hold = seal.Holds[i] = new StaticBody3D { Name = $"ChainHold{i + 1}", CollisionLayer = 0, CollisionMask = 0, Position = Middle };
            hold.AddToGroup("noclimb");
            for (int k = 0; k + 1 < line.Count; k++)
            {
                Vector3 a = line[k], b = line[k + 1], half = (a + b) / 2f + Middle;
                float ground = new Vector2(half.X - Middle.X, half.Z - Middle.Z).Length() < GreatSeal.Radius + .3f ? Middle.Y : Land.HeightAt(half.X, half.Z);
                if (half.Y - ground > 3.4f) continue;
                var way = (b - a).Normalized();
                var side = Vector3.Up.Cross(way).Normalized();
                hold.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(.95f, .95f, a.DistanceTo(b) + .1f) }, Transform = new Transform3D(new Basis(side, way.Cross(side), way), (a + b) / 2f) });
            }
            AddChild(hold);
            seal.Eyes[i] = GetNode<MeshInstance3D>($"Eye{i + 1}");
            seal.Feet[i] = GetNodeOrNull<Node3D>($"ChainFoot{i + 1}");
            // Once it has fallen it lies in a heap beside the stone, on the pavement: the ground below that falls off into the shaft.
            Vector3 Paved(Vector3 p) => On(p.X, p.Z) is var ground && ground.Y < Hollow.Floor + .1f ? ground with { Y = Hollow.Floor + .1f } : ground;
            var heap = new List<Vector3>();
            for (int k = 0; k < 26; k++)
            {
                float a = k * .62f + i, wide = 1.5f - .035f * k;
                var p = Middle + d * 12.4f + Radial(a) * wide;
                heap.Add(Paved(p) + Up(.28f + .021f * k + .1f * Sin(k * 1.9f)));
            }
            var tail = Middle + d * 10.1f;
            heap.Insert(0, Paved(tail) + Up(.24f));
            Chain(heap, 1.12f, Iron * .95f);
            var trace = new Node3D { Name = $"Fallen{i + 1}" };
            trace.AddChild(new MeshInstance3D { Mesh = Paint.Bake(Material), VisibilityRangeEnd = 260f });
            AddChild(trace);
            if (GetNodeOrNull<Node3D>($"ChainTrace{i + 1}") is { } groove)
            {
                groove.GetParent().RemoveChild(groove);
                groove.Visible = true;
                trace.AddChild(groove);
            }
            seal.Traces[i] = trace;
        }
        Put(seal, new Transform3D(Basis.Identity, Middle));
        GetNode<SealRow>("SealRow").Target = seal;
        Put(new Breath { Name = "Breath", Seal = seal }, new Transform3D(Basis.Identity, Middle));
        Put(new Homecoming { Name = "Homecoming", Seal = seal }, Transform3D.Identity);
    }
}
