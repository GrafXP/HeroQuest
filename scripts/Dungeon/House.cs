using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Monastery;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Dungeon;

/// <summary>
/// The root of a dungeon whose rooms are built in code, with the pieces that every such house needs: gates, resting
/// places, round rooms and the necks that join them to square ones, bars, handles, pictures and small furniture. A
/// house says what its stones look like, and builds with Mason.
/// </summary>
public abstract partial class House : DungeonDirector
{
    protected Mason _m;
    protected Painter Paint => _m.Paint;
    protected static readonly Color Brass = Bronze;
    private static ShaderMaterial _look;
    /// <summary>The paint of everything that is built in code and moves.</summary>
    public static ShaderMaterial Look => _look ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };

    /// <summary>The gates of this house, unless one asks for something else.</summary>
    protected virtual Gate.Make Doors => Gate.Make.Timber;
    /// <summary>Rough stone of passages, dressed stone of piers, and both tones at the foot of a round wall.</summary>
    protected virtual Color Rough => Grey;
    protected virtual Color Dressed => Pale;
    protected virtual Color Foot1 => Slate;
    protected virtual Color Foot2 => Grey;

    protected static Vector3 V(float x, float y, float z) => new(x, y, z);
    /// <summary>A gate in an opening of the usual size. across: it stands in a wall that runs along z.</summary>
    protected Gate Door(string name, Vector3 at, bool across, bool open, Gate.Make? style = null) => _m.Put(new Gate { Name = name, Style = style ?? Doors, StartOpen = open }, at, across ? Pi / 2f : 0f);

    protected Checkpoint Rest(string name, Vector3 at, float yaw, Vector3? size = null) => _m.Put(new Checkpoint { Name = name, Size = size ?? new Vector3(4, 4, 4) }, at + Up(.05f), yaw);

    protected Handle Crank(string name, Vector3 at, string does, Action turned)
    {
        var handle = _m.Put(new Handle { Name = name, Does = does }, at);
        handle.Turned += turned;
        return handle;
    }

    protected void Jug(Vector3 at, bool heart = false) => _m.Put(new Urn { Heart = heart }, at);

    protected void Barrel(Vector3 at, float size = 1f)
    {
        float r = .42f * size, h = 1.05f * size;
        Paint.Shaft(at, at + Up(h / 2f), r * .86f, r, Mason.Pine * Paint.Range(.7f, .9f), 11);
        Paint.Shaft(at + Up(h / 2f), at + Up(h), r, r * .86f, Mason.Pine * Paint.Range(.7f, .9f), 11);
        foreach (float y in new[] { .14f, .5f, .84f }) Paint.Shaft(at + Up(h * y), at + Up(h * y + .06f), r * 1.03f, r * 1.03f, Mason.Iron, 11);
        _m.Solid(at, r, h);
    }

    /// <summary>A coil of rope.</summary>
    protected void Coil(Vector3 at, float r = .5f)
    {
        for (int k = 0; k < 4; k++)
            for (int i = 0; i < 12; i++)
                Paint.Shaft(at + Radial(i * Tau / 12f) * (r - .03f * k) + Up(.07f + k * .12f), at + Radial((i + 1) * Tau / 12f) * (r - .03f * k) + Up(.07f + k * .12f), .065f, .065f, Mason.Rope * Paint.Range(.78f, 1f), 5);
    }

    /// <summary>
    /// A round wall. gaps: turn, width in metres, sill and height above the foot. Its stones are painted in courses, and
    /// every stretch between two corners has a body of its own that refuses all holds.
    /// </summary>
    protected void Drum(Vector3 middle, float r, float high, (float Turn, float Wide, float Sill, float High)[] gaps, Color stone, Color upper, int parts = 40, float tiles = 1.7f)
    {
        float wide = Tau * r / parts * 1.05f;
        for (int i = 0; i < parts; i++)
        {
            float a = i * Tau / parts;
            var out_ = Radial(a);
            var foot = middle + out_ * (r + .5f);
            var cuts = new System.Collections.Generic.List<(float From, float To)> { (0f, high) };
            foreach (var gap in gaps)
                if (Abs(AngleDifference(a, gap.Turn)) * r < gap.Wide / 2f + wide * .45f)
                    cuts = cuts.SelectMany(c => new[] { (c.From, Min(c.To, gap.Sill)), (Max(c.From, gap.Sill + gap.High), c.To) }).Where(c => c.Item2 - c.Item1 > .05f).ToList();
            foreach (var (from, to) in cuts)
            {
                // Below a sill the rough stones end a little lower, or they would come through the floor on it.
                float top = to < high - .01f ? to - .03f : to;
                var body = new StaticBody3D { CollisionLayer = Combat.Layers.World, CollisionMask = 0, Transform = new Transform3D(new Basis(Vector3.Up, -a), foot + Up((from + to) / 2f)) };
                body.AddToGroup("noclimb");
                VaultKit.Box(body, V(1f, to - from, wide), Vector3.Zero);
                _m.Room.AddChild(body);
                for (float y = from; y < top - .02f; y += .84f)
                {
                    float h = Min(.86f, top - y);
                    var col = PosMod(y, 9f) < tiles ? (Paint.Range(0, 1) < .5f ? Foot1 : Foot2) : i % 2 == 0 ? stone : upper;
                    Paint.Block(foot + Up(y), V(1f, h, wide), col * Paint.Range(.8f, 1f), -a, rough: .012f);
                }
            }
        }
    }

    /// <summary>A floor in the shape of a ring, or a part of one. Its edges can be held.</summary>
    protected void Round(Vector3 middle, float r0, float r1, float thick, Color tint, float from = 0f, float to = Tau, int parts = 40)
    {
        Paint.Firm = true;
        int n = Max(1, RoundToInt(parts * (to - from) / Tau));
        for (int i = 0; i < n; i++)
        {
            float a = Lerp(from, to, i / (float)n), b = Lerp(from, to, (i + 1f) / n);
            Vector3 P(float t, float r, float y) => middle + Radial(t) * r + Up(y);
            var c = middle + Radial((a + b) / 2f) * (r0 + r1) / 2f - Up(thick / 2f);
            var col = tint * Paint.Range(.84f, 1.02f);
            void Side(Vector3 p, Vector3 q, Vector3 r, Vector3 s, float k) { Paint.Face(p, q, r, c, col * k); Paint.Face(p, r, s, c, col * k); }
            Side(P(a, r0, 0), P(b, r0, 0), P(b, r1, 0), P(a, r1, 0), 1.06f);
            Side(P(a, r0, -thick), P(b, r0, -thick), P(b, r1, -thick), P(a, r1, -thick), .5f);
            Side(P(a, r1, -thick), P(b, r1, -thick), P(b, r1, 0), P(a, r1, 0), .8f);
            if (r0 > .01f) Side(P(a, r0, -thick), P(b, r0, -thick), P(b, r0, 0), P(a, r0, 0), .8f);
        }
        Paint.Firm = false;
        _m.Trim("Ring", climbable: true);
    }

    /// <summary>Iron bars in an opening. Hands and boots stop there, eyes, light and arrows do not.</summary>
    protected void Bars(Vector3 foot, float wide, float high, bool across)
    {
        var body = new StaticBody3D { Name = "Bars", CollisionLayer = Combat.Layers.Grille, CollisionMask = 0 };
        body.AddToGroup("noclimb");
        _m.Put(body, foot);
        VaultKit.Box(body, across ? V(.2f, high, wide) : V(wide, high, .2f), Up(high / 2f));
        var along = across ? Vector3.Back : Vector3.Right;
        int n = RoundToInt(wide / .55f);
        for (int i = 0; i <= n; i++) { var at = foot + along * (wide * (i / (float)n - .5f)); Paint.Shaft(at, at + Up(high), .04f, .04f, Mason.Iron, 6); }
        foreach (float y in new[] { .02f, .5f, .98f }) Paint.Beam(foot - along * wide / 2f + Up(y * high), foot + along * wide / 2f + Up(y * high), .1f, .08f, Mason.Iron);
    }

    /// <summary>Falls cost nothing here: the sea hands the hero back.</summary>
    protected void Deep(Vector3 at, Vector3 size) => _m.Put(new Abyss { Name = "Deep", Size = size, Price = 0 }, at);

    /// <summary>
    /// A short passage from a round room to the next one. side: 0 east, 1 south, 2 west, 3 north. paved: how many metres the
    /// floor of the round room goes on behind its wall, 0 if there is none at this height. Two floors at the same height
    /// flicker, so there that of the passage lies a finger lower. Feet do not notice.
    /// </summary>
    protected void Neck(Vector3 middle, float r, int side, float run, float paved = 1f)
    {
        var way = Radial(side * Pi / 2f).Round();
        Vector3 a = middle + way * (r + .1f), b = middle + way * (r + run);
        bool east = side % 2 == 0;
        float x0 = east ? Min(a.X, b.X) : middle.X - 1.7f, x1 = east ? Max(a.X, b.X) : middle.X + 1.7f, z0 = east ? middle.Z - 1.7f : Min(a.Z, b.Z), z1 = east ? middle.Z + 1.7f : Max(a.Z, b.Z);
        char near = "WNES"[side], far = "ESWN"[side];
        float along = east ? middle.Z : middle.X;
        // The round wall begins again 4.6 m above the threshold, and this ceiling just above that.
        const float tall = 4.61f;
        _m.Shell(x0, x1, middle.Y, middle.Y + tall, z0, z1, Rough, new Hole[] { new(near, along, 3.4f, middle.Y, tall), new(far, along, 3f, middle.Y, 4f) }, Surface.Stone, ground: paved <= 0f);
        if (paved > 0f)
        {
            void Floor(float from, float to, float sunk, string body, string sides)
            {
                Vector3 p = middle + way * from, q = middle + way * to;
                _m.Box(east ? Min(p.X, q.X) : middle.X - 2.2f, east ? Max(p.X, q.X) : middle.X + 2.2f, middle.Y - 1f, middle.Y - sunk, east ? middle.Z - 2.2f : Min(p.Z, q.Z), east ? middle.Z + 2.2f : Max(p.Z, q.Z), Surface.Flags, Pale, body, sides);
            }
            Floor(r - .4f, r + run + .5f, 0f, "Floors", "");
            Floor(r - .4f, r + paved, .01f, "", "T");
            Floor(r + paved, r + run + .5f, 0f, "", "T" + near);
        }
        // Between it and the round wall stands a pier on either side.
        var across = way.Cross(Vector3.Up);
        foreach (int s in new[] { -1, 1 })
        {
            var at = middle + way * (r - .1f) + across * (s * 2.5f);
            var size = east ? V(1.3f, 4.7f, 1.6f) : V(1.6f, 4.7f, 1.3f);
            // Its stones stand a little into the passage, so that they cover the edge of the wall behind them.
            for (int i = 0; i < 6; i++) Paint.Block(at - across * (s * .04f) + Up(i * .78f), size with { Y = .77f }, Dressed * Paint.Range(.7f, .95f), rough: .014f);
            _m.Solid(at, size);
        }
    }

    /// <summary>
    /// Holds a mirror by the two pins on which it turns. rod: the way from its middle to the rod or the foot that is there
    /// already. Two arms leave the rod, go around outside of the rim and its pointers, and end in a ring at either pin.
    /// </summary>
    protected void Cradle(HeroQuest.Lighthouse.Mirror glass, Vector3 rod)
    {
        float wide = glass.Size + .45f;
        var at = glass.Position;
        foreach (int s in new[] { -1, 1 })
        {
            var pin = glass.Axle * s;
            int n = CeilToInt(rod.AngleTo(pin) / .3f);
            for (int i = 0; i < n; i++) Paint.Shaft(at + rod.Slerp(pin, i / (float)n) * wide, at + rod.Slerp(pin, (i + 1f) / n) * wide, .05f, .05f, Mason.Iron, 7);
            Paint.Shaft(at + pin * wide, at + pin * (glass.Size + .14f), .05f, .05f, Mason.Iron, 7);
            Paint.Ring3(at + pin * (glass.Size + .17f), pin, .13f, .04f, Brass, 12);
        }
    }

    /// <summary>A picture in a brass frame. draw paints on a plane of 2 w by 2 h.</summary>
    protected void Picture(Vector3 middle, float yaw, float w, float h, Action<Func<float, float, float, Vector3>> draw)
    {
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), middle);
        Vector3 P(float x, float y, float lift) => new(x, y, .03f + lift);
        Paint.Block(V(0, -h - .1f, 0), V(2f * w + .2f, 2f * h + .2f, .05f), Tar, rough: 0f);
        void Panel(float k, float lift, Color col) => Paint.Quad(P(-w * k, -h * k, lift), P(w * k, -h * k, lift), P(w * k, h * k, lift), P(-w * k, h * k, lift), col);
        Panel(1f, 0f, Brass);
        Panel(.955f, .004f, World.Painter.Paint("163a4c"));
        draw(P);
        Paint.At = Transform3D.Identity;
    }

    protected void Stroke(Func<float, float, float, Vector3> p, float x0, float y0, float x1, float y1, float wide, float lift, Color col)
    {
        var n = new Vector2(y0 - y1, x1 - x0).Normalized() * wide / 2f;
        Paint.Quad(p(x0 - n.X, y0 - n.Y, lift), p(x0 + n.X, y0 + n.Y, lift), p(x1 + n.X, y1 + n.Y, lift), p(x1 - n.X, y1 - n.Y, lift), col);
    }

    protected void Disc(Func<float, float, float, Vector3> p, float x, float y, float r, float lift, Color col, int sides = 14)
    {
        for (int i = 0; i < sides; i++)
        {
            float a = i * Tau / sides, b = (i + 1) * Tau / sides;
            Paint.Tri(p(x, y, lift), p(x + Cos(a) * r, y + Sin(a) * r, lift), p(x + Cos(b) * r, y + Sin(b) * r, lift), col);
        }
    }
}
