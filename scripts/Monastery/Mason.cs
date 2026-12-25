using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Monastery;

/// <summary>
/// Builds the rooms of a dungeon out of boxes: walls with openings, floors with holes, ledges and stairs, together
/// with their collision. The look comes from a shader of the house, such as monastery.gdshader. Ornament is painted with Paint and has no
/// collision unless Paint.Firm is set. All heights are heights in the dungeon, not in the room.
/// </summary>
public sealed class Mason
{
    /// <summary>In the order of the skins in monastery.gdshader.</summary>
    public enum Surface { Plaster, Stone, Flags, PlanksX, PlanksZ, Boards, Rock, Straw }

    /// <summary>An opening in a wall: side N, S, E or W, middle along the wall, width, foot and height.</summary>
    public readonly record struct Hole(char Side, float At, float Wide, float Sill, float High);
    /// <summary>An opening in a floor.</summary>
    public readonly record struct Pit(float X0, float X1, float Z0, float Z1);

    public static readonly Color Lime = Paint("dfceaa"), Grey = Paint("a49f90"), Pale = Paint("cfc7ae"), Slate = Paint("6b6e76"), Pine = Paint("996439"), Oak = Paint("7a5236"), Tar = Paint("4b3a2f"),
        Iron = Paint("463b3f"), Tile = Paint("a5492f"), Red = Paint("b83c2c"), Teal = Paint("257475"), Rope = Paint("c4ac7c"), Copper = Paint("c9713c"), Ink = Paint("142133"), Straw = Paint("cfa04a"), Rock = Paint("8f887c");

    /// <summary>Walls are half a metre thick, so two rooms a metre apart share one wall.</summary>
    private const float Half = .5f;
    /// <summary>The upper part of a ledge, which hands can hold.</summary>
    private const float Rim = .8f;

    private static readonly Dictionary<string, ShaderMaterial> Skins = new();
    private static ShaderMaterial _paint;
    private readonly ShaderMaterial _skin;
    private readonly Node3D _house;
    private readonly List<Vector3> _v = new(), _n = new();
    private readonly List<Color> _c = new();
    private readonly List<Vector2> _uv = new();
    private Node3D _room;
    private readonly Dictionary<string, StaticBody3D> _bodies = new();
    private float _level, _tall = 7f;

    public Painter Paint { get; private set; }
    public Node3D Room => _room;

    /// <summary>look: the shader that draws walls and floors. Every house has its own, with the same eight skins.</summary>
    public Mason(Node3D house, string look = "monastery")
    {
        _house = house;
        if (!Skins.TryGetValue(look, out _skin)) Skins[look] = _skin = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/{look}.gdshader") };
        if (_paint != null) return;
        _paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        _paint.SetShaderParameter("weathered", true);
    }

    /// <summary>Everything from here to Close belongs to one room, which becomes a node of this name.</summary>
    public Node3D Open(string name)
    {
        _room = new Node3D { Name = name };
        _house.AddChild(_room);
        _bodies.Clear();
        Paint = new Painter(name.Length * 97 + name[0]);
        return _room;
    }

    public void Close()
    {
        if (_v.Count > 0)
        {
            var data = new Godot.Collections.Array();
            data.Resize((int)Mesh.ArrayType.Max);
            data[(int)Mesh.ArrayType.Vertex] = _v.ToArray();
            data[(int)Mesh.ArrayType.Normal] = _n.ToArray();
            data[(int)Mesh.ArrayType.Color] = _c.ToArray();
            data[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data);
            mesh.SurfaceSetMaterial(0, _skin);
            _room.AddChild(new MeshInstance3D { Name = "Walls", Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided });
            _v.Clear(); _n.Clear(); _c.Clear(); _uv.Clear();
        }
        Trim("Trim");
    }

    /// <summary>Bakes what has been painted since the last call.</summary>
    public MeshInstance3D Trim(string name, bool shadow = true, bool climbable = false)
    {
        Paint.At = Transform3D.Identity;
        Paint.Firm = false;
        if (Paint.TakeBody() is { } shape) Body(climbable ? "Holds" : "Furniture").AddChild(new CollisionShape3D { Shape = shape });
        if (Paint.Points().Length == 0) return null;
        var mesh = new MeshInstance3D { Name = name, Mesh = Paint.Bake(_paint), CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.DoubleSided : GeometryInstance3D.ShadowCastingSetting.Off };
        _room.AddChild(mesh);
        return mesh;
    }

    /// <summary>A mesh for something that moves, painted around its own origin. The room keeps what has been painted for it.</summary>
    public ArrayMesh Loose(Action draw)
    {
        var room = Paint;
        Paint = new Painter(_room.Name.ToString().Length * 31 + 7);
        try
        {
            draw();
            Paint.At = Transform3D.Identity;
            return Paint.Bake(_paint);
        }
        finally { Paint = room; }
    }

    public T Put<T>(T node, Vector3 at, float yaw = 0f) where T : Node3D
    {
        (node.Position, node.Rotation) = (at, new Vector3(0, yaw, 0));
        _room.AddChild(node);
        return node;
    }

    /// <summary>Walls refuse every hold. Floors and rims give one, and so does Holds. Straw and wood sound different underfoot.</summary>
    private StaticBody3D Body(string kind)
    {
        if (_bodies.TryGetValue(kind, out var body)) return body;
        body = new StaticBody3D { Name = kind + "Body", CollisionLayer = Layers.World, CollisionMask = 0 };
        if (kind is "Walls" or "Furniture" or "Wood" or "Straw") body.AddToGroup("noclimb");
        if (kind.StartsWith("Wood")) body.AddToGroup("wood");
        if (kind == "Straw") body.AddToGroup("straw");
        _room.AddChild(body);
        return _bodies[kind] = body;
    }

    private static string FloorBody(Surface skin) => skin switch { Surface.PlanksX or Surface.PlanksZ => "WoodFloor", Surface.Straw => "Straw", _ => "Floors" };

    // ---- faces ---------------------------------------------------------------------------------------------
    private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Surface skin, Color tint)
    {
        // Seen from the front, corners run clockwise.
        if ((b - a).Cross(c - a).Dot(normal) > 0f) (b, d) = (d, b);
        var col = new Color(tint, (int)skin / 10f);
        foreach (var p in new[] { a, b, c, a, c, d })
        {
            _v.Add(p);
            _n.Add(normal);
            _c.Add(col);
            _uv.Add(new Vector2(_level, _tall));
        }
    }

    /// <summary>A box of which only some sides are drawn: letters out of NSEW, T for the top and B for the bottom.</summary>
    public void Box(float x0, float x1, float y0, float y1, float z0, float z1, Surface skin, Color tint, string body = "Walls", string sides = "NSEWT", Surface? top = null, Color? topTint = null)
    {
        if (x1 - x0 < .001f || y1 - y0 < .001f || z1 - z0 < .001f) return;
        if (body != "") VaultKit.Box(Body(body), new Vector3(x1 - x0, y1 - y0, z1 - z0), new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f));
        foreach (char side in sides)
            switch (side)
            {
                case 'N': Face(new(x0, y0, z0), new(x1, y0, z0), new(x1, y1, z0), new(x0, y1, z0), Vector3.Forward, skin, tint); break;
                case 'S': Face(new(x0, y0, z1), new(x1, y0, z1), new(x1, y1, z1), new(x0, y1, z1), Vector3.Back, skin, tint); break;
                case 'W': Face(new(x0, y0, z0), new(x0, y0, z1), new(x0, y1, z1), new(x0, y1, z0), Vector3.Left, skin, tint); break;
                case 'E': Face(new(x1, y0, z0), new(x1, y0, z1), new(x1, y1, z1), new(x1, y1, z0), Vector3.Right, skin, tint); break;
                case 'T': Face(new(x0, y1, z0), new(x1, y1, z0), new(x1, y1, z1), new(x0, y1, z1), Vector3.Up, top ?? skin, topTint ?? tint); break;
                case 'B': Face(new(x0, y0, z0), new(x1, y0, z0), new(x1, y0, z1), new(x0, y0, z1), Vector3.Down, Surface.Boards, Tar); break;
            }
    }

    /// <summary>The lines at which a wall or a floor is cut so that every opening is a cell of its own.</summary>
    private static float[] Cuts(float lo, float hi, IEnumerable<float> at) => at.Where(v => v > lo + .001f && v < hi - .001f).Append(lo).Append(hi).Distinct().OrderBy(v => v).ToArray();

    // ---- rooms ---------------------------------------------------------------------------------------------
    /// <summary>
    /// Four walls, a floor and a ceiling. level is where one walks, if that is not the bottom of the room. Leave the
    /// floor or the ceiling out to lay a Slab of your own.
    /// </summary>
    public void Shell(float x0, float x1, float y0, float y1, float z0, float z1, Color tint, Hole[] holes, Surface wall = Surface.Plaster, Surface floor = Surface.Flags, Color? floorTint = null, float? level = null, bool ground = true, bool roof = true, Pit[] roofPits = null)
    {
        (_level, _tall) = (level ?? y0, y1 - (level ?? y0));
        foreach (char side in "NSEW")
        {
            bool along = side is 'N' or 'S';
            float lo = along ? x0 - Half : z0, hi = along ? x1 + Half : z1, inner = side switch { 'N' => z0, 'S' => z1, 'W' => x0, _ => x1 }, outer = inner + (side is 'N' or 'W' ? -Half : Half);
            var mine = holes.Where(h => h.Side == side).ToArray();
            var us = Cuts(lo, hi, mine.SelectMany(h => new[] { h.At - h.Wide / 2f, h.At + h.Wide / 2f }));
            var vs = Cuts(y0, y1, mine.SelectMany(h => new[] { h.Sill, h.Sill + h.High }));
            bool Empty(int i, int j)
            {
                if (i < 0 || j < 0 || i >= us.Length - 1 || j >= vs.Length - 1) return false;
                float u = (us[i] + us[i + 1]) / 2f, v = (vs[j] + vs[j + 1]) / 2f;
                return mine.Any(h => Abs(u - h.At) < h.Wide / 2f && v > h.Sill && v < h.Sill + h.High);
            }
            for (int i = 0; i < us.Length - 1; i++)
                for (int j = 0; j < vs.Length - 1; j++)
                {
                    if (Empty(i, j)) continue;
                    // The inner face, and the sides of the opening next to it.
                    string sides = side switch { 'N' => "S", 'S' => "N", 'W' => "E", _ => "W" };
                    if (Empty(i - 1, j)) sides += along ? "W" : "N";
                    if (Empty(i + 1, j)) sides += along ? "E" : "S";
                    if (Empty(i, j - 1)) sides += "B";
                    if (Empty(i, j + 1)) sides += "T";
                    float a = Min(inner, outer), b = Max(inner, outer);
                    if (along) Box(us[i], us[i + 1], vs[j], vs[j + 1], a, b, wall, tint, "Walls", sides);
                    else Box(a, b, vs[j], vs[j + 1], us[i], us[i + 1], wall, tint, "Walls", sides);
                }
        }
        if (ground) Slab(x0 - Half, x1 + Half, z0 - Half, z1 + Half, y0, 1f, floor, floorTint ?? Pale);
        if (roof) Ceiling(x0 - Half, x1 + Half, z0 - Half, z1 + Half, y1, roofPits ?? Array.Empty<Pit>());
    }

    /// <summary>A floor, with openings. Its edges can be held.</summary>
    public void Slab(float x0, float x1, float z0, float z1, float top, float thick, Surface skin, Color tint, params Pit[] pits) => Plate(x0, x1, z0, z1, top - thick, top, skin, tint, FloorBody(skin), "T", pits);

    private void Ceiling(float x0, float x1, float z0, float z1, float y, Pit[] pits) => Plate(x0, x1, z0, z1, y, y + 1f, Surface.Boards, Tar, "Walls", "B", pits);

    private void Plate(float x0, float x1, float z0, float z1, float y0, float y1, Surface skin, Color tint, string body, string seen, Pit[] pits)
    {
        var xs = Cuts(x0, x1, pits.SelectMany(p => new[] { p.X0, p.X1 }));
        var zs = Cuts(z0, z1, pits.SelectMany(p => new[] { p.Z0, p.Z1 }));
        bool Empty(int i, int j)
        {
            if (i < 0 || j < 0 || i >= xs.Length - 1 || j >= zs.Length - 1) return false;
            float x = (xs[i] + xs[i + 1]) / 2f, z = (zs[j] + zs[j + 1]) / 2f;
            return pits.Any(p => x > p.X0 && x < p.X1 && z > p.Z0 && z < p.Z1);
        }
        for (int i = 0; i < xs.Length - 1; i++)
            for (int j = 0; j < zs.Length - 1; j++)
            {
                if (Empty(i, j)) continue;
                string sides = seen;
                if (Empty(i - 1, j)) sides += "W";
                if (Empty(i + 1, j)) sides += "E";
                if (Empty(i, j - 1)) sides += "N";
                if (Empty(i, j + 1)) sides += "S";
                Box(xs[i], xs[i + 1], y0, y1, zs[j], zs[j + 1], skin == Surface.Boards ? Surface.Stone : skin, tint, body, sides);
            }
    }

    /// <summary>
    /// A solid step in a room: dressed stone below, a rim that hands can hold on top. rim: false refuses every hold. It
    /// always has an underside, for some of them hang in the air.
    /// </summary>
    public void Ledge(float x0, float x1, float z0, float z1, float bottom, float top, Surface skin = Surface.Flags, Color? tint = null, bool rim = true, string sides = "NSEW")
    {
        float cut = Max(bottom, top - Rim);
        if (cut > bottom) Box(x0, x1, bottom, cut, z0, z1, Surface.Stone, Grey, "Walls", sides + "B");
        Box(x0, x1, cut, top, z0, z1, Surface.Stone, Grey, rim ? FloorBody(skin) : skin is Surface.PlanksX or Surface.PlanksZ ? "Wood" : "Walls", sides + (cut > bottom ? "T" : "TB"), skin, tint ?? Pale);
    }

    /// <summary>A gallery: planks on beams, seen from below as well.</summary>
    public void Gallery(float x0, float x1, float z0, float z1, float top, Surface skin = Surface.PlanksX, string sides = "NSEW")
    {
        Box(x0, x1, top - .34f, top, z0, z1, skin, Oak, "WoodFloor", sides + "TB");
        bool wide = x1 - x0 > z1 - z0;
        float run = wide ? x1 - x0 : z1 - z0;
        int n = Max(1, RoundToInt(run / 1.6f));
        for (int i = 0; i <= n; i++)
        {
            float t = Lerp(.12f, run - .12f, i / (float)n);
            if (wide) Paint.Beam(new Vector3(x0 + t, top - .46f, z0), new Vector3(x0 + t, top - .46f, z1), .2f, .26f, Tar);
            else Paint.Beam(new Vector3(x0, top - .46f, z0 + t), new Vector3(x1, top - .46f, z0 + t), .2f, .26f, Tar);
        }
    }

    /// <summary>Posts with a rope along an edge. It warns, but holds nobody.</summary>
    public void Rail(Vector3 a, Vector3 b)
    {
        float run = a.DistanceTo(b);
        int n = Max(1, RoundToInt(run / 1.9f));
        for (int i = 0; i <= n; i++)
        {
            var p = a.Lerp(b, i / (float)n);
            Paint.Shaft(p, p + Up(.86f), .06f, .05f, Oak, 6);
            Paint.Shaft(p + Up(.84f), p + Up(.95f), .075f, .03f, Copper, 6);
            if (i == n) continue;
            var q = a.Lerp(b, (i + 1f) / n);
            foreach (float y in new[] { .46f, .8f })
            {
                var mid = (p + q) / 2f + Up(y - .07f);
                Paint.Shaft(p + Up(y), mid, .022f, .022f, Rope, 4);
                Paint.Shaft(mid, q + Up(y), .022f, .022f, Rope, 4);
            }
        }
    }

    /// <summary>A straight stair from the edge of a lower floor to the edge of an upper one, along x or z. Feet walk on a ramp.</summary>
    public void Stair(Vector3 low, Vector3 high, float wide, bool open = false, Color? tint = null, bool wood = false)
    {
        var run = (high - low) with { Y = 0f };
        float length = run.Length(), rise = high.Y - low.Y;
        var dir = run / length;
        var side = dir.Cross(Vector3.Up) * (wide / 2f);
        int n = Max(1, RoundToInt(rise / .2f));
        var col = tint ?? (wood ? Oak : Grey);
        for (int i = 0; i < n; i++)
        {
            float y = low.Y + rise * (i + 1f) / n;
            var middle = low with { Y = 0f } + dir * (length * (i + .5f) / n);
            float foot = open ? y - .34f : low.Y - .05f;
            Paint.Block(middle + Up(foot), new Vector3(Abs(dir.X) > .5f ? length / n + .03f : wide, y - foot - .02f, Abs(dir.X) > .5f ? wide : length / n + .03f), col * Paint.Range(.84f, 1.02f), rough: .008f);
        }
        if (open)
            foreach (int s in new[] { -1, 1 })
                Paint.Beam(low + side * s * .94f + Up(-.12f), high + side * s * .94f + Up(-.3f), .2f, .34f, wood ? Tar : Slate);
        // The ramp runs through the middle of the steps.
        float half = rise / n / 2f;
        Vector3 a = low + Up(half * .4f) - dir * .1f, b = high + Up(-half * .2f);
        var hull = new List<Vector3>();
        foreach (int s in new[] { -1, 1 }) hull.AddRange(new[] { a + side * s, b + side * s, b + side * s + dir * .02f, a + side * s - Up(.5f), b + side * s - Up(open ? .55f : rise) });
        if (!open) foreach (int s in new[] { -1, 1 }) hull.Add(b + side * s - Up(rise + .3f));
        Body(wood ? "Wood" : "Walls").AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = hull.ToArray() } });
    }

    /// <summary>
    /// A strip of living rock on a wall, with pegs and red cloth: here one can climb. at is the middle of its foot, out_
    /// points away from the wall.
    /// </summary>
    public void Holds(Vector3 at, Vector3 out_, float wide, float high)
    {
        var side = out_.Cross(Vector3.Up);
        var turn = new Basis(side, Vector3.Up, out_);
        var body = Body("Holds");
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(wide, high, .24f) }, Transform = new Transform3D(turn, at + Up(high / 2f)) });
        Vector3 P(float x, float y) => at + side * x + Up(y) + out_ * .12f;
        Face(P(-wide / 2f, 0), P(wide / 2f, 0), P(wide / 2f, high), P(-wide / 2f, high), out_, Surface.Rock, Rock);
        foreach (int s in new[] { -1, 1 })
        {
            var edge = at + side * (wide / 2f * s);
            Face(edge, edge + out_ * .12f, edge + out_ * .12f + Up(high), edge + Up(high), side * s, Surface.Rock, Rock);
        }
        for (float y = .5f; y < high - .2f; y += .62f)
        {
            // Rough shelves and pegs.
            float x = Paint.Range(-.36f, .36f) * wide;
            Paint.At = new Transform3D(turn, P(x, y));
            Paint.Boulder(new Vector3(0, 0, -.1f), Paint.Range(.2f, .34f), Rock * Paint.Range(.85f, 1.15f), .5f, 0f, 2, 6, true);
        }
        for (int i = 0; i * 1.4f < high - .5f; i++)
        {
            Paint.At = new Transform3D(turn, P((i % 2 == 0 ? .34f : -.34f) * wide, .55f + i * 1.4f));
            Paint.Shaft(new Vector3(0, 0, -.1f), new Vector3(0, .05f, .3f), .06f, .045f, Pine, 6);
            Paint.Quad(new Vector3(-.09f, 0, .24f), new Vector3(.09f, 0, .24f), new Vector3(.07f, -.62f, .2f), new Vector3(-.1f, -.72f, .22f), Red, .3f);
        }
        Paint.At = Transform3D.Identity;
    }

    // ---- ornament ------------------------------------------------------------------------------------------
    /// <summary>A frame of dressed stone around an opening of the usual width. +Z of the frame looks into the room.</summary>
    public void Frame(Vector3 threshold, float yaw, float wide = 3f, float high = 4f, Color? sign = null)
    {
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), threshold);
        foreach (int s in new[] { -1, 1 })
        {
            for (int i = 0; i < 5; i++) Paint.Block(new Vector3(s * (wide / 2f + .24f), i * high / 5f, .02f), new Vector3(i % 2 == 0 ? .6f : .48f, high / 5f - .02f, .36f), Pale * Paint.Range(.76f, .96f), rough: .012f);
            Paint.Block(new Vector3(s * (wide / 2f + .26f), -.02f, .1f), new Vector3(.74f, .34f, .5f), Slate, rough: .012f);
        }
        // A finger above the underside of the wall. At the same height the two would flicker.
        for (int i = -2; i <= 2; i++) Paint.Block(new Vector3(i * (wide + 1f) / 5f, high + .01f, .04f), new Vector3((wide + 1f) / 5f - .02f, .62f - .05f * Abs(i), .42f), (i == 0 ? Copper : Pale) * Paint.Range(.78f, .98f), rough: .012f);
        if (sign is { } tint)
        {
            Paint.At *= new Transform3D(new Basis(Vector3.Right, Pi / 2f), new Vector3(0, high + .32f, .28f));
            Paint.Ring(Vector3.Zero, .24f, .24f, Ink, 14);
            Paint.Ring(Up(.008f), .19f, .19f, tint, 12);
        }
        Paint.At = Transform3D.Identity;
    }

    /// <summary>A square pillar of timber or stone.</summary>
    public void Pillar(float x, float z, float y0, float y1, float wide = .5f, bool stone = false)
    {
        var col = stone ? Pale : Oak;
        VaultKit.Box(Body("Walls"), new Vector3(wide, y1 - y0, wide), new Vector3(x, (y0 + y1) / 2f, z));
        Paint.Block(new Vector3(x, y0, z), new Vector3(wide + .22f, .4f, wide + .22f), stone ? Slate : Slate * .9f, rough: .01f);
        if (stone) for (float y = y0 + .38f; y < y1 - .3f; y += .7f) Paint.Block(new Vector3(x, y, z), new Vector3(wide, Min(.7f, y1 - y), wide) * new Vector3(Paint.Range(.97f, 1.03f), 1f, Paint.Range(.97f, 1.03f)), col * Paint.Range(.78f, 1f), rough: .012f);
        else Paint.Block(new Vector3(x, y0 + .3f, z), new Vector3(wide * .86f, y1 - y0 - .3f, wide * .86f), col, rough: .008f);
        Paint.Block(new Vector3(x, y1 - .3f, z), new Vector3(wide + .3f, .3f, wide + .3f), stone ? Slate : Tar, rough: .01f);
        if (!stone) foreach (float y in new[] { y0 + .8f, y1 - .75f }) Paint.Block(new Vector3(x, y, z), new Vector3(wide * .86f + .07f, .12f, wide * .86f + .07f), Copper, rough: .003f);
    }

    /// <summary>A rope or a cable that hangs a little between its ends.</summary>
    public void Line(Color col, float thick, float sag, params Vector3[] points)
    {
        for (int k = 0; k < points.Length - 1; k++)
        {
            Vector3 a = points[k], b = points[k + 1];
            int n = sag > 0f ? 8 : 1;
            Vector3 P(int i) { float t = i / (float)n; return a.Lerp(b, t) - Up(sag * 4f * t * (1f - t)); }
            for (int i = 0; i < n; i++) Paint.Shaft(P(i), P(i + 1), thick, thick, col, 6);
        }
    }

    /// <summary>A wheel for a rope, its axle along the direction given.</summary>
    public void Wheel(Vector3 at, Vector3 axle, float r)
    {
        axle = axle.Normalized() * .11f;
        Paint.Shaft(at - axle, at - axle * .3f, r, r * .86f, Copper, 16);
        Paint.Shaft(at + axle, at + axle * .3f, r, r * .86f, Copper, 16);
        Paint.Shaft(at - axle * .4f, at + axle * .4f, r * .84f, r * .84f, Tar, 14);
        Paint.Shaft(at - axle * 1.8f, at + axle * 1.8f, r * .22f, r * .22f, Iron, 8);
    }

    /// <summary>A long banner with the sign of the house, a wing. +Z of the frame looks into the room.</summary>
    public void Banner(Vector3 top, float yaw, float wide, float length, Color tint)
    {
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), top);
        Paint.Shaft(new Vector3(-wide * .62f, 0, .1f), new Vector3(wide * .62f, 0, .1f), .045f, .045f, Copper, 6);
        // Two pins hold the rod to the wall behind it.
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * wide * .5f, 0, .1f), new Vector3(s * wide * .5f, 0, -.1f), .03f, .03f, Iron, 5);
        Vector3 P(float x, float t) => new(x * wide, -length * t - .3f * t * Abs(x), .12f + .04f * Sin(x * 9f + t * 5f));
        void Strip(float x0, float x1, float a, float b, Color col) => Paint.Quad(P(x0, a), P(x1, a), P(x1, b), P(x0, b), col, .12f * b);
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f, b = (i + 1) / 8f;
            Strip(-.5f, -.42f, a, b, Gold);
            Strip(-.42f, 0, a, b, tint);
            Strip(0, .42f, a, b, tint * .94f);
            Strip(.42f, .5f, a, b, Gold);
        }
        Vector3 Q(float x, float t) => P(x, t) + Vector3.Back * .02f;
        // The wing: three feathers.
        for (int i = 0; i < 3; i++)
        {
            float y = .3f + i * .075f;
            Paint.Tri(Q(-.26f + i * .05f, y), Q(.3f - i * .05f, y - .09f), Q(-.2f + i * .05f, y + .06f), Chalk);
        }
        Paint.At = Transform3D.Identity;
    }

    /// <summary>A tall window with a glow of daylight behind small panes. +Z of the frame looks into the room.</summary>
    public void Window(Vector3 sill, float yaw, float wide, float high)
    {
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), sill);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * (wide / 2f + .16f), -.1f, .02f), new Vector3(.32f, high + .3f, .34f), Pale * .86f, rough: .012f);
        Paint.Block(new Vector3(0, -.34f, .08f), new Vector3(wide + .9f, .3f, .5f), Pale * .8f, rough: .012f);
        Paint.Block(new Vector3(0, high + .1f, .04f), new Vector3(wide + .8f, .4f, .4f), Pale * .8f, rough: .012f);
        int across = Max(2, RoundToInt(wide / .5f)), up = Max(3, RoundToInt(high / .55f));
        for (int i = 1; i < across; i++) Paint.Block(new Vector3((i / (float)across - .5f) * wide, 0, .06f), new Vector3(.05f, high + .1f, .05f), Iron, rough: 0f);
        for (int j = 1; j < up; j++) Paint.Block(new Vector3(0, j * high / up, .06f), new Vector3(wide, .05f, .05f), Iron, rough: 0f);
        Paint.At = Transform3D.Identity;
        _room.AddChild(new MeshInstance3D
        {
            Name = "Daylight", Mesh = new QuadMesh { Size = new Vector2(wide, high + .1f), Material = Daylight }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Transform = new Transform3D(new Basis(Vector3.Up, yaw), sill + Up(high / 2f) + new Basis(Vector3.Up, yaw) * Vector3.Back * .02f),
        });
    }

    private static StandardMaterial3D _daylight;
    private static StandardMaterial3D Daylight => _daylight ??= new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, .93f, .76f) * 1.25f, DisableReceiveShadows = true };

    /// <summary>A beam of daylight, with a shadow, from one point to another.</summary>
    public SpotLight3D Shine(Vector3 from, Vector3 to, float angle, float energy, Color? tint = null, float fog = 1.6f)
    {
        var d = to - from;
        var light = new SpotLight3D
        {
            LightColor = tint ?? new Color(1f, .9f, .72f), LightEnergy = energy * 1.7f, LightVolumetricFogEnergy = fog, ShadowEnabled = true, ShadowBlur = 1.4f, SpotRange = d.Length() * 1.5f, SpotAngle = angle,
            SpotAttenuation = .7f, DistanceFadeEnabled = true, DistanceFadeBegin = 48f, DistanceFadeLength = 10f,
        };
        light.Transform = new Transform3D(Basis.LookingAt(d.Normalized(), Abs(d.Normalized().Y) > .98f ? Vector3.Right : Vector3.Up), from);
        _room.AddChild(light);
        return light;
    }

    /// <summary>A lantern on a chain from the ceiling.</summary>
    public void Lantern(Vector3 at, float chain, float range = 9f, float energy = 1.7f)
    {
        Put(new VaultProp { Prop = "Lantern", LightRange = range, LightEnergy = energy }, at);
        if (chain > 0f) Paint.Shaft(at, at + Up(chain), .025f, .025f, Iron, 5);
    }

    /// <summary>A lamp on a bracket. out_ points away from the wall.</summary>
    public void Sconce(Vector3 at, Vector3 out_, float range = 7.5f, float energy = 1.4f)
    {
        var hook = at + out_ * .5f;
        Paint.Beam(at - Up(.35f), hook + Up(.05f), .07f, .07f, Iron);
        Paint.Beam(at + Up(.06f), hook + Up(.08f), .08f, .08f, Iron);
        VaultKit.Make("Lantern", _room, hook).Scale = Vector3.One * .72f;
        VaultKit.Light(_room, hook - Up(.4f) + out_ * .2f, VaultKit.Flame.Lerp(new Color("ffd9a0"), .4f), range, energy);
    }

    /// <summary>Something round that stands in the way: a vat, a pile, a pot.</summary>
    public void Solid(Vector3 foot, float radius, float high) => Body("Walls").AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = radius, Height = high }, Position = foot + Up(high / 2f) });
    /// <summary>Something square that stands in the way.</summary>
    public void Solid(Vector3 foot, Vector3 size) => VaultKit.Box(Body("Walls"), size, foot + Up(size.Y / 2f));
    /// <summary>The same, turned, and of another kind: "Straw", "Wood".</summary>
    public void Solid(Vector3 foot, Vector3 size, float yaw, string kind = "Walls") =>
        Body(kind).AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Transform = new Transform3D(new Basis(Vector3.Up, yaw), foot + Up(size.Y / 2f)) });
}
