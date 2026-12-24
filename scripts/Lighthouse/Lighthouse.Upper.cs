using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Monastery;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Lighthouse;

// 01 Split lid, 02 Salt stair, 03 Glass well, 04 Prism shop, 05 Foghorn, 18 Shell choir, 06 Keeper's walk.
public partial class Lighthouse
{
    // [texts]
    private const string ShipWords = "A ship in a bottle, painted on the wall. Its bow points straight down, and the crew is waving.";
    private const string HornWords = "The horn of the keeper. Its throat is as wide as a door.";
    // [/texts]

    private static readonly Vector3 Door01 = new(0, 7.05f, -49f);

    /// <summary>A short passage from a round room to the next one. side: 0 east, 1 south, 2 west, 3 north.</summary>
    private void Neck(Vector3 middle, float r, int side, float run)
    {
        var way = Radial(side * Pi / 2f).Round();
        Vector3 a = middle + way * (r + .1f), b = middle + way * (r + run);
        bool east = side % 2 == 0;
        float x0 = east ? Min(a.X, b.X) : middle.X - 1.7f, x1 = east ? Max(a.X, b.X) : middle.X + 1.7f, z0 = east ? middle.Z - 1.7f : Min(a.Z, b.Z), z1 = east ? middle.Z + 1.7f : Max(a.Z, b.Z);
        char near = "WNES"[side], far = "ESWN"[side];
        float along = east ? middle.Z : middle.X;
        _m.Shell(x0, x1, middle.Y, middle.Y + 4.6f, z0, z1, Wet, new Hole[] { new(near, along, 3.4f, middle.Y, 4.6f), new(far, along, 3f, middle.Y, 4f) }, Surface.Stone);
        // Between it and the round wall stands a pier on either side.
        var across = way.Cross(Vector3.Up);
        foreach (int s in new[] { -1, 1 })
        {
            var at = middle + way * (r - .1f) + across * (s * 2.5f);
            var size = east ? V(1.3f, 4.7f, 1.6f) : V(1.6f, 4.7f, 1.3f);
            for (int i = 0; i < 6; i++) Paint.Block(at + Up(i * .78f), size with { Y = .77f }, Deck * Paint.Range(.7f, .95f), rough: .014f);
            _m.Solid(at, size);
        }
    }

    /// <summary>The underside of the lid. The joined groove lets the light of the tower in.</summary>
    private void SplitLid()
    {
        _m.Open("SplitLid");
        _m.Shell(-5, 5, 7, 14, -53, -44, Lime, new Hole[] { new('N', 0, 3, 7, 4), new('S', 0, 3, 7, 4) });
        _m.Frame(V(0, 7, -53), 0, sign: Gold);
        _m.Frame(V(0, 7, -44), Pi);
        _m.Box(-2, 2, 6, 7, -55.5f, -53.5f, Surface.Flags, Deck, "Floors", "T");
        _m.Put(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(4.4f, 4.6f), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, .96f, .86f) * 1.4f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V(0, 9.1f, -55.2f));
        _m.Put(new Portal { Name = "WayOut", Scene = Outside, Arrival = "LighthouseLid", Size = V(3, 4, 1) }, V(0, 7, -54.3f));
        _m.Put(new ArrivalPoint { Name = "Entrance" }, Door01, Pi);
        // The lid from below: four bolts that have drawn back, and the ray in it.
        var lid = V(0, 13.94f, -48.5f);
        Paint.Shaft(lid - Up(.3f), lid, 2.3f, 2.4f, Iron, 28);
        for (int i = 0; i < 4; i++)
        {
            var d = Radial(i * Tau / 4f + .4f);
            Paint.Beam(lid - Up(.42f) + d * 2.35f, lid - Up(.42f) + d * 3.5f, .34f, .26f, Brass);
            Paint.Beam(lid - Up(.42f) + d * 3.1f - d.Cross(Vector3.Up) * .5f, lid - Up(.42f) + d * 3.1f + d.Cross(Vector3.Up) * .5f, .2f, .4f, Slate);
        }
        _m.Put(new MeshInstance3D { Mesh = new BoxMesh { Size = V(.24f, .05f, 3.8f), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Light.White * 1.6f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, lid - Up(.33f));
        _m.Shine(lid - Up(.6f), V(.4f, 7, -47.6f), 30f, 5f, Light.White, 2.2f);
        _m.Sconce(V(-5, 10, -47), Vector3.Right, 6f, 1.1f);
        _m.Sconce(V(5, 10, -47), Vector3.Left, 6f, 1.1f);
        _m.Put(new Tablet { Name = "LidWord", Text = "Light goes straight on until it finds glass. A shell with teeth remembers it." }, V(3.7f, 7, -45.4f), -.5f);
        Coil(V(-4, 7, -51.6f));
        Barrel(V(-3.9f, 7, -45.4f), .9f);
        Jug(V(4.1f, 7, -51.8f));
        Jug(V(3.4f, 7, -52.2f));
        _m.Close();
    }

    /// <summary>The first mirror: a quarter turn, and the stair comes down to whoever stands above.</summary>
    private void SaltStair()
    {
        const float run = 13f, rise = 7f;
        _m.Open("SaltStair");
        _m.Shell(-7, 7, 0, 18, -43, -16, Lime, new Hole[] { new('N', 0, 3, 7, 4), new('S', 0, 3, 0, 4) });
        _m.Ledge(-7, 7, -43, -36, 0, 7, sides: "S");
        _m.Frame(V(0, 7, -43), 0);
        _m.Frame(V(0, 0, -16), Pi, sign: Sea);
        _m.Holds(V(-5.2f, 0, -36), Vector3.Back, 2f, 7f);
        foreach (int s in new[] { -1, 1 }) _m.Rail(V(s * 1.5f, 7, -36.1f), V(s * (s < 0 ? 4f : 6.8f), 7, -36.1f));

        var steps = _m.Loose(() =>
        {
            for (int i = 0; i < 34; i++)
            {
                float x = (i + .5f) * run / 34f, y = (i + 1) * rise / 34f;
                Paint.Block(V(x, y - .15f, 0), V(run / 34f + .04f, .14f, 2.3f), Deck * Paint.Range(.86f, 1.08f), rough: .006f);
            }
            foreach (int s in new[] { -1, 1 }) Paint.Beam(V(-.1f, -.18f, s * 1.05f), V(run, rise - .22f, s * 1.05f), .2f, .36f, Mason.Iron);
        });
        var hull = new List<Vector3>();
        foreach (int s in new[] { -1, 1 }) hull.AddRange(new[] { V(0, .04f, s * 1.15f), V(run, rise, s * 1.15f), V(0, -.35f, s * 1.15f), V(run, rise - .4f, s * 1.15f) });
        var stair = _m.Put(new WeightBridge { Name = "ShellStair", Model = steps, Hull = hull.ToArray(), Raised = .72f, Long = run, Wide = 2.3f, Climb = rise, StartDown = Did("stair") }, V(0, 0, -23), Pi / 2f);
        var door = Door("StairDoor", V(0, 0, -15.5f), false, Did("stair"));

        Lamp("StairLamp", V(-6.2f, 8.7f, -39.4f), Vector3.Right);
        var glass = Glass("StairMirror", V(4.6f, 8.7f, -39.4f), Vector3.Right, Vector3.Right, Vector3.Back);
        // In its first stop the disc stands along the ray and lets it pass into the salt.
        if (Did("stair")) glass.Go(1, true);
        Paint.Shaft(V(4.6f, 7, -39.4f), V(4.6f, 7.75f, -39.4f), .3f, .12f, Slate, 10);
        _m.Solid(V(4.6f, 7, -39.4f), .3f, .8f);
        Crank("StairCrank", V(3.2f, 7, -38.6f), Lang.Key("Turn the mirror"), glass.Turn);
        Salt(V(7, 8.7f, -39.4f), Vector3.Left);
        var shell = Shell("StairShell", V(4.6f, 8.7f, -16.2f), Vector3.Forward, true, Did("stair"), 1.25f);
        shell.Changed += _ => { Mark("stair"); stair.Set(true); door.Open(); Music.Sting("solved"); };
        Groove(V(4.6f, 7.9f, -16.04f), V(4.6f, 4.5f, -16.04f), V(1.9f, 4.5f, -16.04f));
        // The stair hangs from two chains.
        foreach (int s in new[] { -1, 1 }) _m.Line(Mason.Iron, .035f, .5f, V(s * 1.3f, 17.6f, -34f), V(s * 1.3f, 17.6f, -20f));
        for (int i = 0; i < 6; i++) Paint.Beam(V(-7, 17.7f, -41 + i * 4.6f), V(7, 17.7f, -41 + i * 4.6f), .34f, .5f, Tar);
        _m.Window(V(-6.98f, 11.4f, -28), Pi / 2f, 1.6f, 4f);
        _m.Window(V(-6.98f, 11.4f, -21), Pi / 2f, 1.6f, 4f);
        _m.Shine(V(-6.2f, 15, -26), V(3, 0, -22), 34f, 5f, new Color(.8f, .95f, 1f), 2f);
        _m.Sconce(V(7, 3.4f, -30), Vector3.Left, 8f, 1.4f);
        _m.Sconce(V(-7, 3.4f, -19), Vector3.Right, 8f, 1.4f);
        _m.Sconce(V(7, 10.4f, -42), Vector3.Left, 7f, 1.2f);
        Pennant(V(-6.95f, 9.4f, -24.5f), Pi / 2f, 1.5f, 5f, Sea);
        for (int i = 0; i < 12; i++) Paint.Boulder(V(Paint.Range(-6.4f, 6.4f), .05f, Paint.Range(-35, -33.4f)), Paint.Range(.2f, .5f), Foam * Paint.Range(.7f, 1f), .6f, 0f, 2, 7);
        Barrel(V(6.2f, 0, -17.4f));
        Barrel(V(5.3f, 0, -17.1f), .8f);
        Jug(V(-6.1f, 0, -17));
        Jug(V(6.2f, 7, -42.1f));
        _m.Close();
    }

    // ---- the middle of the house ------------------------------------------------------------------------------
    private Hoist _ship;
    private StaticBody3D _shipPane;
    private Scallop _bell;
    private float _toll = 2f;

    /// <summary>The column of the great light rises here from the chart far below, until the chart is turned.</summary>
    private const float ColumnX = -6f, ColumnZ = -4f;

    /// <summary>
    /// A ring around a floor of glass. A bridge of light leads to the ship in the middle, which is a lift. At first a
    /// slow screen cuts its ray to pieces.
    /// </summary>
    private void GlassWell()
    {
        const float r = 12f, inner = 8.5f, foot = -4f;
        _m.Open("GlassWell");
        Drum(V(0, foot, 0), r, 18f, new[] { (0f, 3.4f, 4f, 4.6f), (Pi / 2f, 3.4f, 4f, 4.6f), (Pi, 3.4f, 4f, 4.6f), (-Pi / 2f, 3.4f, 4f, 4.6f) }, Lime, Lime * .94f);
        for (int side = 0; side < 4; side++) Neck(Vector3.Zero, r, side, 3f);
        Round(Vector3.Zero, inner, r + .1f, .5f, Deck);
        // Stone around an opening, in it panes that lie on iron. The store below can be seen through them.
        _m.Slab(-13, 13, -13, 13, foot, 1f, Surface.Flags, Wet * 1.3f, new Pit(-8.5f, 8.5f, -7.5f, 7.5f));
        foreach (var (x0, x1, z0, z1) in new[] { (-8.5f, 8.5f, -7.5f, -1.7f), (-8.5f, 8.5f, 1.7f, 7.5f), (-8.5f, -1.7f, -1.7f, 1.7f), (1.7f, 8.5f, -1.7f, 1.7f) }) Pane("Pane", x0, x1, z0, z1, foot);
        for (int i = -3; i <= 3; i++) if (i != 0) Paint.Beam(V(i * 2.6f, foot - .2f, -7.5f), V(i * 2.6f, foot - .2f, 7.5f), .14f, .26f, Mason.Iron);
        foreach (float z in new[] { -5f, -1.8f, 1.8f, 5f }) Paint.Beam(V(-8.5f, foot - .2f, z), V(8.5f, foot - .2f, z), .14f, .26f, Mason.Iron);
        _shipPane = Pane("ShipPane", -1.7f, 1.7f, -1.7f, 1.7f, foot);
        if (Did("lift")) _shipPane.QueueFree();
        for (int i = 0; i < 10; i++)
        {
            float a = (i + .5f) * Tau / 10f;
            Paint.Shaft(Radial(a) * 9f + Up(foot), Radial(a) * 9f + Up(-.45f), .2f, .16f, Mason.Iron, 9);
            Paint.Shaft(Radial(a) * 9f + Up(-.75f), Radial(a) * 9f + Up(-.45f), .18f, .42f, Brass, 9);
            _m.Solid(Radial(a) * 9f + Up(foot), .22f, 3.4f);
        }
        // Whoever falls climbs up again on a net.
        const float net = 2.36f;
        _m.Put(new RopeNet { Name = "WellNet", High = 4f, Wide = 2.2f, Hangs = true }, Radial(net) * (inner - .02f) + Up(foot), Atan2(-Cos(net), -Sin(net)));
        const int posts = 34;
        for (int i = 0; i < posts; i++)
        {
            float a = i * Tau / posts, b = (i + 1) * Tau / posts;
            if (Abs(AngleDifference(a, 0)) < .19f || Abs(AngleDifference(b, 0)) < .19f || Abs(AngleDifference(a, net)) < .2f || Abs(AngleDifference(b, net)) < .2f) continue;
            _m.Rail(Radial(a) * (inner + .12f), Radial(b) * (inner + .12f));
        }

        // The ship. It hangs over its pane until something far away lets go of its cable.
        var hull = _m.Loose(ShipHull);
        var none = _m.Loose(() => Paint.Block(Vector3.Zero, V(.1f, .1f, .1f), Slate));
        _ship = _m.Put(new Hoist { Name = "Ship", Rise = -Stores, Seconds = 9f, Wheel = 13f, Weight = V(-.9f, 60f, 0), LowerStone = V(3.4f, 0, 3f), UpperStone = V(9.9f, -Stores, 3.2f), Deck = hull, Stone = none, Held = !Did("lift"), Raised = true }, V(0, Stores, 0));
        VaultKit.Trigger(_m.Room, new BoxShape3D { Size = V(3, 2, 3) }, V(0, 1, 0)).BodyEntered += _ => { if (_ship.Held) Overlay.Whisper("The ship does not move. Its cable runs up, along the ceiling, and out over the south door."); };
        _m.Line(Mason.Iron, .05f, .6f, V(0, 13.4f, 0), V(0, 11f, 11.6f), V(0, 5.4f, 11.9f));

        // The bridge, and the ray that carries it: at first from above, through the screen.
        var way = _m.Put(new LeafWay { Name = "WellBridge", From = V(8.55f, 0, 0), To = V(1.5f, 0, 0), StartOn = Did("fork") }, Vector3.Zero);
        var post = V(-8.75f, 2.6f, 0);
        Paint.Shaft(post with { Y = 0 }, post - Up(.5f), .16f, .1f, Mason.Iron, 9);
        _m.Solid(post with { Y = 0 }, .2f, 2f);
        var shell = Shell("BridgeShell", post, Vector3.Right, size: 1.1f);
        shell.Changed += way.Set;
        Lamp("WellLamp", V(-8.75f, 11.4f, 0), Vector3.Down);
        Paint.Beam(V(-12, 12f, 0), V(-8.6f, 12f, 0), .2f, .26f, Mason.Iron);
        _m.Put(new Screen { Name = "WellScreen", Period = 8f, Share = .56f }, V(-8.75f, 7.2f, 0));
        Paint.Beam(V(-12, 7.2f, .1f), V(-8.2f, 7.2f, .1f), .14f, .18f, Mason.Iron);

        _bell = Shell("Bell", V(ColumnX, 11.2f, ColumnZ), Vector3.Down, size: 1.5f);
        Paint.Shaft(V(ColumnX, 11.5f, ColumnZ), V(ColumnX, 14f, ColumnZ), .07f, .07f, Mason.Iron, 6);
        for (int i = 0; i < 3; i++) Paint.Shaft(V(ColumnX, 11.7f + .22f * i, ColumnZ), V(ColumnX, 11.9f + .22f * i, ColumnZ), .8f - .24f * i, .62f - .24f * i, Brass * (1f - .1f * i), 16);

        // The roof: a dome of ribs, and what is painted under it.
        _m.Box(-13.5f, 13.5f, 14, 15, -13.5f, 13.5f, Surface.Stone, Wet, "Walls", "B");
        for (int i = 0; i < 10; i++) Paint.Beam(Radial(i * Tau / 10f) * 12f + Up(9.5f), Radial(i * Tau / 10f) * 2f + Up(13.8f), .3f, .4f, Mason.Iron);
        Picture(Radial(-.79f) * 11.93f + Up(4.4f), Atan2(-Cos(-.79f), -Sin(-.79f)), 1.5f, 2.2f, PaintedShip);
        _m.Put(new Sight { Name = "ShipSight", Words = ShipWords, Near = 2.4f }, Radial(-.79f) * 10.9f + Up(.3f));
        for (int i = 0; i < 4; i++) Pennant(Radial(Pi / 4f + .42f + i * Pi / 2f) * 11.9f + Up(9.6f), Atan2(-Cos(Pi / 4f + .42f + i * Pi / 2f), -Sin(Pi / 4f + .42f + i * Pi / 2f)), 1.5f, 5.2f, i % 2 == 0 ? Sea : Coral);
        for (int i = 0; i < 6; i++) { float a = .52f + i * Tau / 6f; _m.Sconce(Radial(a) * 11.95f + Up(3.5f), -Radial(a), 8.5f, 1.4f); }
        _m.Shine(V(4, 13.4f, 5), V(-1, foot, -1), 36f, 6f, new Color(.8f, .95f, 1f), 2f);
        _m.Frame(V(12.1f, 0, 0), -Pi / 2f, sign: Gold);
        _m.Frame(V(0, 0, 12.1f), Pi);
        _m.Frame(V(-12.1f, 0, 0), Pi / 2f);
        _m.Frame(V(0, 0, -12.1f), 0);
        foreach (float a in new[] { .95f, 1.05f, -2.2f }) Jug(Radial(a) * 11.2f);
        Rest("WellRest", V(1.4f, 0, -10.4f), Pi, V(6, 3, 4));
        _m.Close();
    }

    /// <summary>A small ship whose deck is the platform. The boards that stick out over it are only looks.</summary>
    private void ShipHull()
    {
        for (int i = 0; i < 7; i++) Paint.Beam(V(-1.5f, -.06f, -1.28f + i * .427f), V(1.5f, -.06f, -1.28f + i * .427f), .41f, .12f, Mason.Pine * Paint.Range(.75f, 1.05f));
        // Bow to the west, stern to the east, open where the bridge arrives.
        for (int k = 0; k < 4; k++)
        {
            float y0 = -.1f - k * .3f, y1 = y0 - .3f, w0 = 1.55f - .12f * k * k, w1 = 1.55f - .12f * (k + 1) * (k + 1), b0 = 3.1f - .42f * k, b1 = 3.1f - .42f * (k + 1), s0 = 1.6f - .1f * k, s1 = 1.6f - .1f * (k + 1);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 bow0 = V(-b0, y0 + .12f, 0), bow1 = V(-b1, y1 + .06f, 0), a0 = V(-1.2f, y0, s * w0), a1 = V(-1.2f, y1, s * Max(.12f, w1)), c0 = V(s0, y0, s * w0), c1 = V(s1, y1, s * Max(.12f, w1));
                var tint = (k % 2 == 0 ? Foam : Sea) * Paint.Range(.85f, 1f);
                foreach (var (p, q, u, v) in new[] { (bow0, a0, a1, bow1), (a0, c0, c1, a1) }) { Paint.Face(p, q, u, V(0, y0, 0), tint); Paint.Face(p, u, v, V(0, y0, 0), tint); }
                if (s > 0) { Paint.Face(c0, V(s0, y0, -w0), V(s1, y1, -Max(.12f, w1)), V(0, y0, 0), tint); Paint.Face(c0, V(s1, y1, -Max(.12f, w1)), c1, V(0, y0, 0), tint); }
            }
        }
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Beam(V(-1.4f, .34f, s * 1.5f), V(1.5f, .34f, s * 1.5f), .1f, .1f, Brass);
            for (int i = 0; i < 4; i++) Paint.Shaft(V(-1.3f + i * .92f, 0, s * 1.5f), V(-1.3f + i * .92f, .34f, s * 1.5f), .04f, .04f, Brass, 6);
            foreach (int e in new[] { -1, 1 }) Paint.Shaft(V(e * 1.4f, 0, s * 1.45f), Up(2.95f), .03f, .03f, Mason.Rope, 4);
        }
        Paint.Shaft(V(-3f, .02f, 0), V(-4.1f, .34f, 0), .09f, .03f, Gold, 7);
        Paint.Shaft(Up(2.7f), Up(3f), .16f, .1f, Gold, 10);
    }

    /// <summary>A picture in a brass frame. draw paints on a plane of 2 w by 2 h.</summary>
    private void Picture(Vector3 middle, float yaw, float w, float h, Action<Func<float, float, float, Vector3>> draw)
    {
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), middle);
        Vector3 P(float x, float y, float lift) => new(x, y, .03f + lift);
        Paint.Block(V(0, -h - .1f, 0), V(2f * w + .2f, 2f * h + .2f, .05f), Tar, rough: 0f);
        void Panel(float k, float lift, Color col) => Paint.Quad(P(-w * k, -h * k, lift), P(w * k, -h * k, lift), P(w * k, h * k, lift), P(-w * k, h * k, lift), col);
        Panel(1f, 0f, Brass);
        Panel(.955f, .004f, Paint("163a4c"));
        draw(P);
        Paint.At = Transform3D.Identity;
    }

    private void Stroke(Func<float, float, float, Vector3> p, float x0, float y0, float x1, float y1, float wide, float lift, Color col)
    {
        var n = new Vector2(y0 - y1, x1 - x0).Normalized() * wide / 2f;
        Paint.Quad(p(x0 - n.X, y0 - n.Y, lift), p(x0 + n.X, y0 + n.Y, lift), p(x1 + n.X, y1 + n.Y, lift), p(x1 - n.X, y1 - n.Y, lift), col);
    }

    private void Disc(Func<float, float, float, Vector3> p, float x, float y, float r, float lift, Color col, int sides = 14)
    {
        for (int i = 0; i < sides; i++)
        {
            float a = i * Tau / sides, b = (i + 1) * Tau / sides;
            Paint.Tri(p(x, y, lift), p(x + Cos(a) * r, y + Sin(a) * r, lift), p(x + Cos(b) * r, y + Sin(b) * r, lift), col);
        }
    }

    private void PaintedShip(Func<float, float, float, Vector3> p)
    {
        // The neck of the bottle points up, the ship down.
        Paint.Quad(p(-1.15f, -1.7f, .008f), p(1.15f, -1.7f, .008f), p(1.15f, .7f, .008f), p(-1.15f, .7f, .008f), Sea * 1.2f);
        Paint.Quad(p(-.4f, .7f, .008f), p(.4f, .7f, .008f), p(.4f, 1.7f, .008f), p(-.4f, 1.7f, .008f), Sea * 1.2f);
        foreach (int s in new[] { -1, 1 }) Paint.Tri(p(s * 1.15f, .7f, .008f), p(s * .4f, .7f, .008f), p(s * .4f, 1.1f, .008f), Sea * 1.2f);
        Paint.Quad(p(-.46f, 1.6f, .012f), p(.46f, 1.6f, .012f), p(.4f, 1.95f, .012f), p(-.4f, 1.95f, .012f), Cork);
        Paint.Quad(p(-.42f, .1f, .014f), p(.05f, .1f, .014f), p(.05f, -.8f, .014f), p(-.3f, -.8f, .014f), Mason.Pine);
        Paint.Tri(p(-.3f, -.8f, .014f), p(.05f, -.8f, .014f), p(.05f, -1.35f, .014f), Mason.Pine);
        Stroke(p, .05f, -.35f, .95f, -.35f, .06f, .015f, Mason.Oak);
        Paint.Tri(p(.12f, .02f, .017f), p(.9f, -.3f, .017f), p(.12f, -.32f, .017f), Foam);
        Paint.Tri(p(.12f, -.4f, .017f), p(.9f, -.4f, .017f), p(.12f, -1.1f, .017f), Foam);
        for (int i = 0; i < 3; i++) Disc(p, -.02f, -.0f - i * .3f, .07f, .02f, Coral, 8);
        for (int i = 0; i < 5; i++) Stroke(p, -1f + i * .45f, -1.55f, -.8f + i * .45f, -1.45f, .05f, .012f, Foam);
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        // While the column still reaches the bell, it tolls now and then.
        if (_bell is { On: true } && (_toll -= (float)delta) < 0f)
        {
            _toll = 11f;
            Sfx.Play("bell_small", _bell.GlobalPosition, -7f, .7f);
        }
        Choir((float)delta);
        ChartWork((float)delta);
        _watch?.Invoke();
    }

    /// <summary>What some room still waits for.</summary>
    private Action _watch;

    // ---- the east wing -------------------------------------------------------------------------------------------
    private PilotLamp _walkLamp;
    private StandardMaterial3D _sail;

    /// <summary>One ray, two uses: a prism splits it for the bridge and for the pipe.</summary>
    private void PrismShop()
    {
        _m.Open("PrismShop");
        _m.Shell(16, 32, 0, 8, -8, 8, Lime, new Hole[] { new('W', 0, 3, 0, 4), new('E', -5, 3, 0, 4), new('E', 0, .9f, 2.15f, .9f) });
        _m.Frame(V(16, 0, 0), Pi / 2f);
        _m.Frame(V(32, 0, -5), -Pi / 2f, sign: Sea);
        var door = Door("ShopDoor", V(32.5f, 0, -5), true, Did("fork"));
        Lamp("ShopLamp", V(24, 2.6f, -7.2f), Vector3.Back);
        var fork = _m.Put(new Fork { Name = "Fork", Ways = new[] { Vector3.Left, Vector3.Right } }, V(24, 2.6f, 0));
        fork.Set(Did("fork"), true);
        Paint.Shaft(V(24, 0, 0), V(24, .3f, 0), .62f, .5f, Slate, 14);
        Paint.Shaft(V(24, .3f, 0), V(24, 1.95f, 0), .3f, .22f, Brass, 12);
        _m.Solid(V(24, 0, 0), .5f, 1.8f);
        Crank("ForkCrank", V(24, 0, 1.7f), Lang.Key("Turn the prism"), () => fork.Set(!fork.Split));
        _watch += () =>
        {
            if (!fork.Split || Did("fork")) return;
            Mark("fork");
            door.Open();
            Music.Sting("solved");
            Overlay.Whisper("One half goes back to the well, the other into the pipe. Somewhere beyond the wall a sail begins to glow.");
        };
        Salt(V(24, 2.6f, 8), Vector3.Forward);
        Pipe(V(31.6f, 2.6f, 0), V(33.6f, 2.6f, 0));
        // Two crescents of brass where the halves leave.
        foreach (int s in new[] { -1, 1 })
            for (int i = 0; i < 9; i++)
            {
                float a = -1.2f + i * .3f, b = a + .3f;
                float x = s < 0 ? 16.06f : 31.94f, y = s < 0 ? 4.9f : 2.6f;
                Vector3 C(float t, float r) => V(x, y + Sin(t) * r, Cos(t) * r + .1f);
                Paint.Shaft(C(a, .8f), C(b, .8f), .07f * Cos(a) + .03f, .07f * Cos(b) + .03f, Gold, 6);
            }
        // Benches with prisms and half-ground lenses.
        foreach (var (x, z, yaw) in new[] { (18.6f, -6.9f, 0f), (28.8f, 6.8f, 0f), (18.8f, 6.8f, 0f) })
        {
            Paint.Block(V(x, .82f, z), V(3.4f, .12f, 1.1f), Mason.Oak, rough: .006f);
            foreach (int s in new[] { -1, 1 }) Paint.Block(V(x + s * 1.4f, 0, z), V(.2f, .84f, .9f), Tar, rough: .004f);
            _m.Solid(V(x, 0, z), V(3.4f, .94f, 1.1f));
            for (int i = 0; i < 5; i++)
            {
                var at = V(x - 1.3f + i * .62f, .94f, z + Paint.Range(-.3f, .3f));
                if (i % 2 == 0) Paint.Shaft(at, at + Up(.08f), .2f, .2f, Foam, 16);
                else Paint.Shaft(at, at + Up(.36f), .14f, .14f, Sea * 1.4f, 3);
            }
        }
        for (int i = 0; i < 7; i++) Paint.Shaft(V(17.4f + i * 1.1f, 5.6f, -7.86f), V(17.4f + i * 1.1f, 5.6f, -7.76f), .42f, .42f, i % 3 == 0 ? Coral : Foam * .9f, 18);
        Pennant(V(28.6f, 6.8f, -7.95f), 0, 1.4f, 4f, Coral);
        _m.Lantern(V(20, 5f, 3.6f), 3f, 9f, 1.7f);
        _m.Lantern(V(28.4f, 5f, 3.6f), 3f, 9f, 1.7f);
        for (int i = 0; i < 4; i++) Paint.Beam(V(17.6f + i * 4.3f, 7.75f, -8), V(17.6f + i * 4.3f, 7.75f, 8), .3f, .4f, Tar);
        Jug(V(30.8f, 0, -7.2f));
        Jug(V(17, 0, 7));
        _m.Close();
    }

    private Mirror _swing;
    private float _swinging;
    private Scallop[] _choir = Array.Empty<Scallop>();

    /// <summary>A flight past a glowing sail. The mirror on the other side sends the ray back under the way one came.</summary>
    private void Foghorn()
    {
        const float low = -7f;
        _m.Open("Foghorn");
        _m.Shell(33, 63, -12, 11, -9, 9, Lime, new Hole[] { new('W', -5, 3, 0, 4), new('W', 0, .9f, 2.15f, .9f), new('S', 60, 3, low, 4), new('N', 58, 3, low, 4) }, level: -7);
        _m.Ledge(33, 37, -9, 9, -12, 0, sides: "E");
        _m.Ledge(53, 63, -9, 9, -12, low, sides: "W");
        _m.Frame(V(33, 0, -5), Pi / 2f);
        _m.Frame(V(60, low, 9), Pi, sign: Sea);
        _m.Frame(V(58, low, -9), 0);
        Deep(V(45, -10.6f, 0), V(16, 2, 18));
        Pool(37, 53, -9, 9, -11.3f);
        _m.Rail(V(36.9f, 0, 1.6f), V(36.9f, 0, 8.8f));
        _m.Rail(V(36.9f, 0, -8.8f), V(36.9f, 0, -7.2f));

        Mirror elbow = Glass("HornElbow", V(58, 2.6f, 0), Vector3.Right, Vector3.Down);
        Paint.Beam(V(58, 11, 0), V(58, 3.6f, 0), .14f, .14f, Mason.Iron);
        var glass = Glass("HornMirror", V(58, low + 1.8f, 0), Vector3.Down, Vector3.Right, Vector3.Left);
        if (Did("horn")) glass.Go(1, true);
        Paint.Shaft(V(58, low, 0), V(58, low + .9f, 0), .34f, .14f, Slate, 12);
        _m.Solid(V(58, low, 0), .32f, .9f);
        Crank("HornCrank", V(58, low, 1.7f), Lang.Key("Turn the mirror"), glass.Turn);
        Salt(V(63, low + 1.8f, 0), Vector3.Left);
        var shell = Shell("HornShell", V(37.2f, low + 1.8f, 0), Vector3.Right, true, Did("horn"), 1.3f);
        shell.Changed += _ =>
        {
            Mark("horn");
            _walkLamp.Lit = true;
            Music.Sting("solved");
            Overlay.Whisper("The light runs back under the ledge and on through the rock. In the south a lamp has woken.");
        };
        _m.Line(Copper, .07f, 0f, V(37.05f, low + 1.2f, 0), V(37.05f, low - .4f, 0), V(37.05f, low - .4f, 8.9f));

        // Two halves of a sail beside the way, that glow as soon as the pipe is lit.
        _sail = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 1f, CullMode = BaseMaterial3D.CullModeEnum.Disabled, EmissionEnabled = true, Emission = new Color("a89468"), EmissionEnergyMultiplier = Did("fork") ? .5f : 0f };
        var cloth = new Painter(51);
        foreach (int s in new[] { -1, 1 })
        {
            // Cut like the sail of a boat: long at the mast, short at the end of the yard, and full of wind.
            Vector3 P(float a, float b) => V(45f + 1.3f * Sin(Pi * a) * Sin(Pi * (.15f + .7f * b)), 9.1f - b * (7.6f - 4.6f * a * a), s * (1.5f + a * 5.6f));
            const int across = 9, down = 12;
            for (int i = 0; i < across; i++)
                for (int j = 0; j < down; j++)
                {
                    Vector3 p = P(i / (float)across, j / (float)down), q = P((i + 1f) / across, j / (float)down), u = P((i + 1f) / across, (j + 1f) / down), v = P(i / (float)across, (j + 1f) / down);
                    var col = j % 4 == 1 ? Coral : Foam * (.9f + .1f * (i % 2));
                    cloth.Face(p, q, u, V(20f, 5f, s * 4f), col);
                    cloth.Face(p, u, v, V(20f, 5f, s * 4f), col);
                }
            for (int j = 0; j < down; j++) Paint.Shaft(P(0, j / (float)down), P(0, (j + 1f) / down), .05f, .05f, Mason.Rope, 5);
            for (int i = 0; i < across; i++) Paint.Shaft(P(i / (float)across, 1f), P((i + 1f) / across, 1f), .05f, .05f, Mason.Rope, 5);
        }
        _m.Put(new MeshInstance3D { Name = "Sail", Mesh = cloth.Bake(_sail), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided }, Vector3.Zero);
        Paint.Beam(V(45, 9.4f, -8.8f), V(45, 9.4f, 8.8f), .22f, .22f, Mason.Oak);
        _watch += () => _sail.EmissionEnergyMultiplier = MoveToward(_sail.EmissionEnergyMultiplier, Did("fork") ? .5f : 0f, .01f);

        // The horn, and the breath that comes out of it.
        var throat = V(62.6f, low + 1.6f, -5.4f);
        for (int i = 0; i < 7; i++) Paint.Shaft(throat + V(-i * .42f, i * .05f, 0), throat + V(-(i + 1) * .42f, (i + 1) * .05f, 0), .2f + .03f * i * i, .2f + .03f * (i + 1) * (i + 1), i % 2 == 0 ? Brass : Brass * .86f, 18);
        for (int i = 0; i < 18; i++) Paint.Shaft(throat + V(-2.95f, .35f + Sin(i * Tau / 18f) * 1.68f, Cos(i * Tau / 18f) * 1.68f), throat + V(-2.95f, .35f + Sin((i + 1) * Tau / 18f) * 1.68f, Cos((i + 1) * Tau / 18f) * 1.68f), .08f, .08f, Gold, 6);
        foreach (float x in new[] { 60.6f, 62.2f }) Paint.Block(V(x, low, -5.4f), V(.3f, 1.3f, 1f), Tar, rough: .006f);
        _m.Solid(V(61.4f, low, -5.4f), V(2.6f, 3f, 1.6f));
        var air = _m.Put(new PulseVent { Name = "HornVent", Radius = 2.2f, Height = 14f, Speed = 8f, Gather = 4.5f, Asleep = true }, V(55.4f, low, -5.4f));
        Crank("HornValve", V(61, low, -2.8f), Lang.Key("Sound the horn"), () =>
        {
            Sfx.Play("foghorn", throat, 3f);
            DungeonDirector.Rumble(this, .12f, 60f);
            Hero(this)?.Rumble(.2f);
            air.Breathe(12f);
            _swinging = 13f;
            _swing?.Go(1);
        });
        _m.Put(new Sight { Name = "HornSight", Words = HornWords, Near = 2f }, V(60, low + .3f, -6.6f));

        // The counterweight of a crane that no longer turns.
        Paint.Block(V(54.4f, low + 2.6f, 4.6f), V(1.7f, 2f, 1.7f), Slate, taper: .1f);
        foreach (float y in new[] { .3f, 1.5f }) Paint.Block(V(54.4f, low + 2.6f + y, 4.6f), V(1.8f, .2f, 1.8f), Brass, rough: .004f);
        Paint.Shaft(V(54.4f, low + 4.6f, 4.6f), V(54.4f, 10.6f, 4.6f), .05f, .05f, Mason.Iron, 6);
        Paint.Beam(V(46, 10.6f, 4.6f), V(62, 10.6f, 4.6f), .3f, .34f, Mason.Iron);
        _m.Window(V(45, -1, -8.98f), 0, 2f, 6f);
        _m.Shine(V(45, 6, -8), V(47, -10, 3), 36f, 5f, new Color(.8f, .95f, 1f), 2f);
        _m.Sconce(V(33, 3.4f, 4), Vector3.Right, 8f, 1.4f);
        _m.Sconce(V(63, low + 3.4f, 4), Vector3.Left, 8f, 1.4f);
        _m.Sconce(V(55, low + 3.4f, 9), Vector3.Forward, 8f, 1.3f);
        Pennant(V(50, 8.6f, 8.95f), Pi, 1.6f, 6f, Coral);
        Jug(V(62.2f, low, 7.9f));
        Jug(V(62.3f, low, -8.2f), true);
        Rest("HornRest", V(56, low, 6), Pi / 2f, V(7, 3, 5));
        _m.Close();

        // The way on: a stair that climbs back to the ring.
        _m.Open("KeeperStair");
        _m.Shell(43, 62, low, 5, 10, 15, Lime, new Hole[] { new('N', 60, 3, low, 4), new('W', 12.5f, 3, 0, 4) }, level: low);
        _m.Ledge(43, 46, 10, 15, low, 0, sides: "");
        _m.Stair(V(58, low, 12.5f), V(46, 0, 12.5f), 5f);
        _m.Sconce(V(56, -2, 15), Vector3.Forward, 7f, 1.3f);
        _m.Sconce(V(46, 3, 15), Vector3.Forward, 6f, 1.1f);
        Barrel(V(61.3f, low, 14.3f));
        _m.Close();
    }

    /// <summary>Two shells need the prism, the third only gets light while the horn swings its reflector.</summary>
    private void ShellChoir()
    {
        const float low = -7f, y = low + 2.4f;
        _m.Open("ShellChoir");
        _m.Shell(50, 63, low, 0, -21, -10, Lime, new Hole[] { new('S', 58, 3, low, 4) });
        _m.Frame(V(58, low, -10), Pi);
        Lamp("ChoirLamp", V(62.4f, y, -13.4f), Vector3.Left);
        var fork = _m.Put(new Fork { Name = "ChoirFork", Ways = new[] { Vector3.Left, Vector3.Forward } }, V(56, y, -13.4f));
        fork.Set(Did("choir"), true);
        Paint.Shaft(V(56, low, -13.4f), V(56, y - .6f, -13.4f), .3f, .16f, Brass, 12);
        _m.Solid(V(56, low, -13.4f), .32f, 1.6f);
        Crank("ChoirCrank", V(56, low, -11.8f), Lang.Key("Turn the prism"), () => fork.Set(!fork.Split));
        Lamp("ChoirReflectorLamp", V(62.4f, low + 5f, -17.4f), Vector3.Left);
        _swing = Glass("ChoirReflector", V(60.6f, low + 5f, -17.4f), Vector3.Left, Vector3.Up, Vector3.Forward);
        Paint.Beam(V(60.6f, 0, -17.4f), V(60.6f, low + 5.9f, -17.4f), .1f, .1f, Mason.Iron);
        _choir = new[] { Shell("ChoirShell1", V(50.2f, y, -13.4f), Vector3.Right, size: 1.4f), Shell("ChoirShell2", V(56, y, -20.8f), Vector3.Back, size: 1.4f), Shell("ChoirShell3", V(60.6f, low + 5f, -20.8f), Vector3.Back, size: 1.1f) };
        for (int i = 0; i < 3; i++)
        {
            float pitch = new[] { .75f, .94f, 1.12f }[i];
            var shell = _choir[i];
            shell.Changed += on => { if (on) Sfx.Play("bell_small", shell.GlobalPosition, -3f, pitch); };
        }
        _chest = _m.Put(new Coffer { Name = "ChoirCoffer", Id = "coffer_lighthouse_choir", Holds = new[] { "fish:3" } }, V(52.6f, Did("choir") ? low : low - 1.2f, -17.6f), Pi / 2f);
        Paint.Ring(V(52.6f, low + .012f, -17.6f), 1.1f, .12f, Gold, 26, .2f);
        for (int i = 0; i < 9; i++) Paint.Shaft(V(50.05f, low + 4f + .5f * Sin(i), -19f + i * .9f), V(50.18f, low + 4f + .5f * Sin(i), -19f + i * .9f), .2f, .12f, i % 2 == 0 ? Coral : Foam, 9);
        _m.Lantern(V(53.4f, low + 4.8f, -11.6f), 2f, 8f, 1.3f);
        _m.Sconce(V(63, low + 3.2f, -11.6f), Vector3.Left, 6f, 1.1f);
        Jug(V(62.2f, low, -20.1f));
        _m.Close();
    }

    private Coffer _chest;

    private void Choir(float dt)
    {
        if (_swinging > 0f && (_swinging -= dt) <= 0f) _swing.Go(0);
        if (Did("choir") || _choir.Length < 3 || !_choir.All(s => s.On)) return;
        Mark("choir");
        Music.Sting("solved");
        CreateTween().TweenProperty(_chest, "position:y", -7f, 1.6f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        Sfx.Play("stone_slide", _chest.GlobalPosition);
    }

    /// <summary>Two mirrors on one rod. The ray has to leave the bridge home before it can let go of the ship, and then come back.</summary>
    private void KeepersWalk()
    {
        const float y = 2.6f, deep = -5f, z = 21f;
        _m.Open("KeepersWalk");
        _m.Shell(16, 42, -10, 9, 10, 30, Lime, new Hole[] { new('E', 12.5f, 3, 0, 4), new('W', 18, 3, 0, 4) }, level: 0);
        _m.Ledge(33, 42, 10, 30, -10, 0, sides: "W");
        _m.Ledge(16, 20, 10, 30, -10, 0, sides: "E");
        _m.Frame(V(42, 0, 12.5f), -Pi / 2f);
        _m.Frame(V(16, 0, 18), Pi / 2f, sign: Gold);
        Deep(V(26.5f, -8.6f, 20), V(13, 2, 20));
        Pool(20, 33, 10, 30, -9.2f);
        var way = _m.Put(new LeafWay { Name = "WalkBridge", From = V(33, 0, 18), To = V(20, 0, 18), StartOn = Did("lift") }, Vector3.Zero);
        foreach (float x in new[] { 33.1f, 19.9f }) { _m.Rail(V(x, 0, 10.2f), V(x, 0, 16.5f)); _m.Rail(V(x, 0, 19.5f), V(x, 0, x > 25 ? 24f : 29.8f)); }

        _walkLamp = Lamp("WalkLamp", V(31, y, 29.4f), Vector3.Forward, Did("horn"));
        var near = Glass("WalkMirror1", V(31, y, z), Vector3.Forward, Vector3.Left, Vector3.Down);
        var elbow = Glass("WalkElbow", V(31, deep, z), Vector3.Down, Vector3.Left);
        var far = Glass("WalkMirror2", V(22.6f, deep, z), Vector3.Left, Vector3.Forward, Vector3.Back);
        // One rod: through the first, down the wall, and across to the second.
        Paint.Beam(V(31, 9, z), V(31, y + .95f, z), .12f, .12f, Mason.Iron);
        Paint.Beam(V(33, deep, z), V(31.8f, deep, z), .12f, .12f, Mason.Iron);
        Paint.Beam(V(20, deep, z + .9f), V(22.6f, deep, z + .9f), .12f, .12f, Mason.Iron);
        foreach (var (a, b) in new[] { (V(34.6f, .1f, z + 1.1f), V(31, .1f, z + 1.1f)), (V(31, .1f, z + 1.1f), V(31, deep + 1.3f, z + 1.1f)), (V(31, deep + 1.3f, z + 1.1f), V(22.6f, deep + 1.3f, z + 1.1f)) }) Paint.Shaft(a, b, .07f, .07f, Gold, 8);
        Crank("WalkCrank", V(35, 0, z + 1.1f), Lang.Key("Turn the rod"), () => { near.Turn(); far.Turn(); });
        var bridge = Shell("WalkShell", V(16.2f, y, z), Vector3.Right, size: 1.2f);
        bridge.Changed += way.Set;
        Pipe(V(22.6f, deep, 10.05f), V(22.6f, deep, 11f), mouthA: false);
        var hold = Shell("LiftCatch", V(22.6f, deep, 29.8f), Vector3.Forward, true, Did("lift"), 1.5f);
        hold.Changed += _ =>
        {
            Mark("lift");
            _ship.Held = false;
            _shipPane?.QueueFree();
            _shipPane = null;
            Music.Sting("solved");
            Sfx.Play("bridge_fall", hold.GlobalPosition, -4f, .7f);
            DungeonDirector.Rumble(this, .14f, 80f);
            Overlay.Whisper("The teeth have closed around the pearl. In the well a cable goes slack, and the ship is free.");
        };
        _m.Line(Mason.Iron, .05f, .4f, V(22.6f, deep + 1.2f, 29.9f), V(18f, 8.6f, 29.6f), V(16.1f, 5.2f, 18f));

        var guard = GD.Load<PackedScene>("res://scenes/Whistler.tscn").Instantiate<Whistler>();
        (guard.Name, guard.Leash) = ("WalkWhistler", 2.2f);
        _m.Put(guard, V(18, 0, 25));
        foreach (float x in new[] { 24f, 29f }) _m.Window(V(x, 2.6f, 10.02f), 0, 1.7f, 4.4f);
        _m.Shine(V(26.5f, 7.6f, 11), V(26, -8, 22), 36f, 5f, new Color(.8f, .95f, 1f), 2f);
        _m.Sconce(V(42, 3.4f, 20), Vector3.Left, 8.5f, 1.5f);
        _m.Sconce(V(42, 3.4f, 27), Vector3.Left, 8.5f, 1.5f);
        _m.Sconce(V(16, 3.4f, 13), Vector3.Right, 8f, 1.3f);
        _m.Sconce(V(20.6f, -2f, 30), Vector3.Forward, 7f, 1.1f);
        Pennant(V(41.95f, 7.4f, 23.4f), -Pi / 2f, 1.5f, 4.4f, Sea);
        Coil(V(40.6f, 0, 28.4f), .6f);
        Barrel(V(41.2f, 0, 26.8f));
        Jug(V(41, 0, 16.2f), true);
        Jug(V(17, 0, 11));
        Rest("WalkRest", V(38, 0, 16), Pi / 2f, V(6, 3, 6));
        _m.Close();

        _m.Open("Vestibule");
        _m.Shell(-4, 15, 0, 5, 16, 20, Lime, new Hole[] { new('N', 0, 3, 0, 4), new('E', 18, 3, 0, 4) });
        _m.Frame(V(0, 0, 16), 0);
        _m.Sconce(V(3, 3, 20), Vector3.Forward, 6.5f, 1.2f);
        _m.Sconce(V(11, 3, 20), Vector3.Forward, 6.5f, 1.2f);
        for (int i = 0; i < 6; i++) Paint.Shaft(V(5f + i * .5f, 3.4f, 16.05f), V(5f + i * .5f, 3.4f, 16.2f), .22f, .22f, i % 2 == 0 ? Coral : Foam, 12);
        Coil(V(-3, 0, 19));
        Jug(V(14, 0, 16.9f));
        _m.Close();
    }
}
