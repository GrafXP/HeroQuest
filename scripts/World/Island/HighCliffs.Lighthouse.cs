using Godot;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

// The lighthouse on its rock in the Lantern Sound. The rock is 22 m high and too smooth to climb, so the
// only way to it is through the air. The dungeon will lie below the iron lid in its floor.
public partial class HighCliffs
{
    /// <summary>Height of the rock, of the ground floor, and of the lamp room.</summary>
    private const float Rock = 22f, Hall = 22.6f, LampFloor = 64.6f;
    private const int Sides = 24;
    private const float Bore = 4.5f;                       // inner radius
    private const int Rows = 26;
    private const float CourseHeight = (LampFloor - Hall) / Rows;
    /// <summary>The stairs begin where they have to so that they arrive behind the lamp, away from the way out.</summary>
    private const float StairIn = 2.55f, StairStart = 2.7f, Rise = .21f, Going = .1f;
    private static int Steps => RoundToInt((LampFloor - Hall) / Rise);
    /// <summary>Direction of the shore where the way back lands.</summary>
    private const float Home = -.335f;

    private static float Outer(float y) => Lerp(6.4f, 4.95f, Clamp((y - Rock) / (LampFloor - Rock), 0f, 1f));

    private void Lighthouse()
    {
        var foot = new Vector3(72f, 0, 505f);
        Paint.At = new Transform3D(Basis.Identity, foot);
        Shell();
        Stairs();
        Detail("TowerJoinery", 86f, TowerJoinery);
        LampRoom();
        Flush("Lighthouse", 2200f, climbable: false);

        // The rock around it: a bench, a rack for nets, jars, and a fire that waits for somebody.
        Paint.At = new Transform3D(Basis.Identity, foot + Up(Rock));
        Paint.Firm = true;
        for (int i = 0; i < 22; i++)
        {
            float a = i * Tau / 22f + .1f;
            if (Abs(AngleDifference(a, 0f)) < .5f) continue;                                 // the side one arrives on
            Paint.Boulder(Radial(a) * 14.6f + Up(.1f), Paint.Range(.5f, 1.05f), Slate, .7f, .1f, 2, 7);
        }
        Paint.Firm = false;
        for (int i = 0; i < 7; i++) Paint.Block(new Vector3(7.6f + i * 1.05f, -.12f, Paint.Range(-.1f, .1f)), new Vector3(.95f, .2f, 1.7f), Pale * Paint.Range(.78f, 1f), rough: .02f);
        Paint.At = new Transform3D(new Basis(Vector3.Up, .4f), foot + new Vector3(3.4f, Rock, 10.4f));
        foreach (int side in new[] { -1, 1 }) Paint.Shaft(new Vector3(side * 1.6f, -.3f, 0), new Vector3(side * 1.6f, 2.2f, 0), .09f, .07f, Wood, 6);
        Paint.Beam(new Vector3(-1.8f, 2.05f, 0), new Vector3(1.8f, 2.05f, 0), .1f, .12f, Pine);
        for (int i = 0; i < 9; i++)
            for (int j = 0; j < 4; j++)
            {
                Vector3 Net(int a, int b) => new(-1.6f + a * .356f, 2f - b * .38f - .12f * Sin(a * .9f) * b * .4f, .05f * Sin(a * 1.7f + b));
                Paint.Shaft(Net(i, j), Net(i + 1, j + 1), .014f, .014f, Rope, 3);
                Paint.Shaft(Net(i + 1, j), Net(i, j + 1), .014f, .014f, Rope, 3);
            }
        Flush("LighthouseRock", 420f);
        Hearth(new Transform3D(new Basis(Vector3.Up, .8f), foot + new Vector3(10.6f, Rock, -5.6f)), .95f);
        Flush("LighthouseFire", 300f);
        Put(new Checkpoint { Name = "LighthouseRest", Size = new Vector3(9, 4, 14) }, new Transform3D(new Basis(Vector3.Up, Pi / 2f), foot + new Vector3(11f, Rock + .05f, 0)));
        Put(new ArrowRack { Fills = 30 }, new Transform3D(Basis.Identity, foot + new Vector3(7.8f, Rock, -4.2f)));
        foreach (var (x, z) in new[] { (7.9f, 3.6f), (7.2f, 4.7f) }) Put(new Urn(), new Transform3D(Basis.Identity, foot + new Vector3(x, Rock, z)));

        // Lanterns on the inner wall light the stairs.
        for (int i = 14; i < Steps; i += 31)
        {
            float a = StairStart + i * Going;
            var p = foot + Radial(a) * (Bore - .35f) + Up(Hall + i * Rise + 3f);
            VaultKit.Make("Lantern", this, p).Scale = Vector3.One * .8f;
            VaultKit.Light(this, p - Radial(a) * .4f - Up(.5f), VaultKit.Flame, 7.5f, 1.6f);
        }
        VaultKit.Trigger(this, new CylinderShape3D { Radius = 2.2f, Height = 3f }, foot + Up(Hall + 1.5f)).BodyEntered += _ =>
            DungeonDirector.Hud(this)?.Whisper("An iron lid, bolted from below. A beam of light is engraved on it, broken in the middle.");
    }

    /// <summary>One piece of a ring wall between two angles, two radii and two heights.</summary>
    private void Arc(float a, float b, float r0, float r1, float y0, float y1, Color col, float r1Top = -1f, Color? lining = null)
    {
        if (r1Top < 0f) r1Top = r1;
        Vector3 P(float k, float r, float y) => Radial(k) * r + Up(y);
        var c = Radial((a + b) / 2f) * (r0 + r1) / 2f + Up((y0 + y1) / 2f);
        void Side(Vector3 p, Vector3 q, Vector3 r, Vector3 s, Color tint)
        {
            Paint.Face(p, q, r, c, tint);
            Paint.Face(p, r, s, c, tint);
        }
        Side(P(a, r1, y0), P(b, r1, y0), P(b, r1Top, y1), P(a, r1Top, y1), col);
        Side(P(a, r0, y0), P(b, r0, y0), P(b, r0, y1), P(a, r0, y1), lining ?? col * .86f);
        Side(P(a, r0, y1), P(b, r0, y1), P(b, r1Top, y1), P(a, r1Top, y1), col * 1.08f);
        Side(P(a, r0, y0), P(b, r0, y0), P(b, r1, y0), P(a, r1, y0), col * .7f);
        Side(P(a, r0, y0), P(a, r1, y0), P(a, r1Top, y1), P(a, r0, y1), col * .92f);
        Side(P(b, r0, y0), P(b, r1, y0), P(b, r1Top, y1), P(b, r0, y1), col * .92f);
    }

    private static float Turn(int i) => (i + .5f) * Tau / Sides;

    private static bool HasWindow(int i, int row)
    {
        float stair = StairStart + (row * CourseHeight - 1.3f) / Rise * Going;
        return row > 2 && row < Rows - 2 && row % 3 == 0 && Abs(AngleDifference(Turn(i), stair)) < Pi / Sides;
    }

    private void Shell()
    {
        Paint.Firm = true;
        // Plinth with steps up to the door in the east.
        Paint.Shaft(Up(Rock - 1.5f), Up(Hall), 7.4f, 7.2f, Slate, Sides);
        for (int i = 0; i < 2; i++) Paint.Block(new Vector3(7.35f + i * .42f, Rock - .1f, 0), new Vector3(.9f, .42f - i * .2f, 2.6f), Pale, rough: .01f);
        for (int j = 0; j < Rows; j++)
        {
            float y0 = Hall + j * CourseHeight, y1 = y0 + CourseHeight;
            // Two broad red bands, like on the map.
            bool red = j is >= 7 and < 11 || j is >= 17 and < 21;
            for (int i = 0; i < Sides; i++)
            {
                // The door: two pieces wide, two courses high. Windows follow the stairs.
                if ((j < 2 && i is 23 or 0) || HasWindow(i, j)) continue;
                float tint = Paint.Range(.9f, 1.04f);
                var lining = j < 2 ? Dark : j is 5 or 13 or 22 ? Indigo : Pale;
                Arc(Turn(i) - Pi / Sides, Turn(i) + Pi / Sides, Bore, Outer(y0), y0, y1, (red ? Red : Paint("efe6d2")) * tint, Outer(y1), lining * tint);
            }
        }
        Paint.Firm = false;
        // A frame around the door and a small roof over it.
        foreach (int side in new[] { -1, 1 }) Paint.Block(new Vector3(6.35f, Hall, side * 1.72f), new Vector3(.7f, 3.3f, .4f), Slate);
        Paint.Beam(new Vector3(6.35f, Hall + 3.4f, -2f), new Vector3(6.35f, Hall + 3.4f, 2f), .8f, .36f, Slate, Vector3.Right);
        Paint.Beam(new Vector3(6.1f, Hall + 4.5f, -1.95f), new Vector3(7.7f, Hall + 3.75f, -1.95f), .16f, .2f, Tar, Vector3.Back);
        Paint.Beam(new Vector3(6.1f, Hall + 4.5f, 1.95f), new Vector3(7.7f, Hall + 3.75f, 1.95f), .16f, .2f, Tar, Vector3.Back);
        for (int i = 0; i < 7; i++) Paint.Beam(new Vector3(6.1f, Hall + 4.6f, -1.8f + i * .6f), new Vector3(7.85f, Hall + 3.78f, -1.8f + i * .6f), .58f, .1f, Tile * Paint.Range(.85f, 1.1f), Vector3.Back);
        // The lid of the way down.
        Paint.Firm = true;
        Paint.Shaft(Up(Hall - .02f), Up(Hall + .1f), 2.3f, 2.25f, Iron, 20);
        Paint.Firm = false;
        Paint.Ring(Up(Hall + .115f), 2.1f, .16f, Bronze, 28, .15f);
        Paint.Ring(Up(Hall + .115f), .55f, .14f, Gold, 18);
        for (int i = 0; i < 8; i++)
        {
            var ray = Radial(i * Tau / 8f + .2f);
            var wide = ray.Cross(Vector3.Up) * .1f;
            float to = i == 0 ? 1.1f : 1.75f;                                                 // one beam is broken off
            Paint.Tri(ray * .7f - wide + Up(Hall + .12f), ray * to + Up(Hall + .12f), ray * .7f + wide + Up(Hall + .12f), i % 2 == 0 ? Gold : Bronze);
        }
    }

    private void Stairs()
    {
        int n = Steps;
        Paint.Firm = true;
        for (int i = 0; i < n; i++)
        {
            float a = StairStart + i * Going, top = Hall + (i + 1) * Rise;
            Arc(a, a + Going * 1.06f, StairIn, Bore + .05f, top - (i == 0 ? .21f : .46f), top, (i % 2 == 0 ? Grey : Pale) * Paint.Range(.78f, .94f));
        }
        Paint.Firm = false;
        for (int i = 0; i < n; i += 5)
        {
            float a = StairStart + i * Going;
            var p = Radial(a) * (StairIn + .1f) + Up(Hall + (i + 1) * Rise);
            Paint.Shaft(p, p + Up(1.05f), .05f, .04f, Iron, 5);
            if (i + 5 >= n) break;
            var q = Radial(a + 5 * Going) * (StairIn + .1f) + Up(Hall + (i + 6) * Rise);
            Paint.Shaft(p + Up(1f), q + Up(1f), .045f, .045f, Rope, 5);
        }
        // The clockwork's weight hangs in the well. Its chain runs up to the lamp, which no longer turns.
        Paint.Shaft(Up(Hall + 9f), Up(LampFloor - .3f), .05f, .05f, Iron, 5);
        Paint.Shaft(Up(Hall + 7.2f), Up(Hall + 9f), .5f, .42f, Bronze, 10);
        Paint.Shaft(Up(Hall + 6.9f), Up(Hall + 7.25f), .2f, .52f, Iron, 10);
    }

    private void TowerJoinery()
    {
        var tower = Paint.At;
        for (int i = 0; i < Sides; i++)
        {
            float angle = Turn(i);
            var wall = tower * new Transform3D(new Basis(Vector3.Up, -angle - Pi / 2f), Radial(angle) * (Bore * Cos(Pi / Sides)));
            Paint.At = wall;
            if (i is not (0 or 23))
            {
                Paint.Block(new Vector3(0, Hall + 2 * CourseHeight - .12f, 0), new Vector3(1.18f, .14f, .18f), Tar, rough: .004f);
                Paint.Block(new Vector3(0, Hall + 2 * CourseHeight - .24f, .01f), new Vector3(1.18f, .06f, .08f), Bronze, rough: 0);
            }
            for (int j = 3; j < Rows; j++)
            {
                float sill = Hall + j * CourseHeight;
                if (HasWindow(i, j))
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        Paint.Block(new Vector3(side * .59f, sill, .025f), new Vector3(.14f, CourseHeight, .19f), Tar, rough: .005f);
                        Paint.Block(new Vector3(side * .59f, sill + .22f, .04f), new Vector3(.18f, .18f, .2f), Bronze, rough: .003f);
                    }
                    Paint.Block(new Vector3(0, sill - .12f, .02f), new Vector3(1.56f, .15f, .43f), Slate, rough: .01f);
                    Paint.Block(new Vector3(0, sill + CourseHeight, .02f), new Vector3(1.53f, .18f, .33f), Pine, rough: .01f);
                    Paint.Block(new Vector3(0, sill + 1.16f, 0), new Vector3(1.14f, .06f, .08f), Iron, rough: 0);
                }
                else if ((j is 7 or 10 or 16 or 19 or 24) && (i + j) % 8 < 5)
                {
                    // Flocks rising above the sea, with an occasional gold sun behind a wing.
                    float y = sill + .78f + .26f * ((i + j) % 8);
                    Paint.At = wall * Panel(new Vector3(0, y, .018f));
                    if ((i + j) % 8 == 2)
                        Paint.Ring(new Vector3(0, 0, -.31f), .48f, .48f, Bronze, 20);
                    int gulls = 1 + Paint.Pick(3);
                    for (int k = 0; k < gulls; k++)
                    {
                        var p = new Vector3(Paint.Range(-.13f, .13f), .015f, k * .51f + Paint.Range(-.25f, .03f));
                        float w = Paint.Range(.24f, .45f);
                        foreach (int side in new[] { -1, 1 })
                        {
                            var bend = p + new Vector3(w * side * .54f, 0, -w * .52f);
                            var tail = p + new Vector3(w * side * .44f, 0, -w * .2f);
                            Paint.Tri(p, bend, tail, Indigo);
                            Paint.Tri(tail, bend, p + new Vector3(w * side, 0, -w * .3f), Teal);
                        }
                    }
                    Paint.At = wall;
                }
                if (j is not (5 or 13 or 22)) continue;
                // Painted courses of waves, with a wind rose at each quarter turn.
                foreach (float y in new[] { sill, sill + CourseHeight - .12f })
                {
                    Paint.Block(new Vector3(0, y, 0), new Vector3(1.19f, .12f, .14f), Tar, rough: .003f);
                    Paint.Block(new Vector3(0, y + .04f, .07f), new Vector3(1.16f, .035f, .02f), Bronze, rough: 0);
                }
                Paint.At = wall * Panel(new Vector3(0, sill + CourseHeight / 2f, .024f));
                if (i % 6 == 0)
                {
                    Paint.Ring(Vector3.Zero, .56f, .56f, Teal, 24);
                    Paint.Seal(Up(.01f), .56f, true);
                }
                else
                {
                    for (int k = 0; k < 2; k++)
                    {
                        float y = k * .36f;
                        Paint.Tri(new Vector3(-.58f, y * .03f, .26f + y), new Vector3(.58f, y * .03f, .26f + y),
                            new Vector3(.31f, y * .03f, -.37f + y), k == 0 ? Teal : Jade);
                        Paint.Tri(new Vector3(.31f, .025f, -.37f + y), new Vector3(.06f, .025f, -.19f + y),
                            new Vector3(.38f, .025f, -.2f + y), Chalk);
                    }
                }
                Paint.At = wall;
            }
        }
        Paint.At = tower;
        // Coils of spare line wound round wooden drums by the door.
        foreach (var (angle, h) in new[] { (.64f, 1.22f), (.91f, .76f), (2f, .94f) })
        {
            var p = Radial(angle) * 3.93f + Up(Hall);
            Paint.Shaft(p, p + Up(h), .28f, .28f, Tar, 12);
            foreach (float y in new[] { 0f, h - .1f })
                Paint.Shaft(p + Up(y), p + Up(y + .1f), .48f, .48f, Pine, 14);
            for (float y = .1f; y < h - .12f; y += .09f)
                Paint.Shaft(p + Up(y), p + Up(y + .089f), .414f, .39f, Rope * Paint.Range(.72f, .96f), 12);
        }
        for (int i = 0; i < Steps; i += 5)
        {
            float a = StairStart + i * Going, top = Hall + (i + 1) * Rise;
            var ray = Radial(a);
            var post = ray * (StairIn + .1f) + Up(top);
            Paint.Shaft(post, post + Up(.14f), .105f, .085f, Bronze, 6);
            Paint.Shaft(post + Up(.91f), post + Up(1.08f), .072f, .078f, Bronze, 6);
            if (i < 10 || i % 10 != 0) continue;
            var bracket = ray * (Bore - .03f) + Up(top - .45f);
            Paint.Beam(bracket, bracket - ray * 1.77f, .22f, .17f, Wood);
            Paint.Beam(bracket - Up(1.42f), bracket - ray * 1.53f, .17f, .19f, Pine);
            Paint.Beam(bracket - Up(1.58f), bracket, .24f, .19f, Tar, ray);
        }
        for (int i = 14; i < Steps; i += 31)
        {
            var ray = Radial(StairStart + i * Going);
            var hook = ray * (Bore - .35f) + Up(Hall + i * Rise + 3f);
            Paint.Beam(hook - ray * .08f, hook + ray * .48f, .09f, .09f, Iron);
            Paint.Beam(hook, hook + ray * .41f + Up(.32f), .05f, .05f, Bronze);
        }
        // The winding drum, cable ferrules and the iron cage around the weight.
        Paint.Shaft(Up(LampFloor - .82f), Up(LampFloor - .28f), .53f, .74f, Dark, 16);
        foreach (float y in new[] { .39f, .58f, .79f })
            Paint.Shaft(Up(LampFloor - y), Up(LampFloor - y + .08f), .82f, .82f, Bronze, 16);
        for (float y = Hall + 9f; y < LampFloor - 1f; y += 1.45f)
            Paint.Shaft(Up(y), Up(y + .16f), .085f, .085f, Bronze, 6);
        foreach (float y in new[] { 7.25f, 7.54f, 8.58f, 8.87f })
            Paint.Shaft(Up(Hall + y), Up(Hall + y + .14f), .54f, .54f, Dark, 12);
        for (int i = 0; i < 6; i++)
        {
            var ray = Radial(i * Tau / 6f);
            Paint.Shaft(ray * .5f + Up(Hall + 7.3f), ray * .44f + Up(Hall + 8.96f), .046f, .046f, Iron, 5);
            Paint.Shaft(ray * .44f + Up(Hall + 8.96f), Up(Hall + 9.53f), .05f, .05f, Bronze, 5);
        }
    }

    private void LampRoom()
    {
        float end = StairStart + Steps * Going;
        Paint.Firm = true;
        // Floor: a round middle, and a ring that leaves the stairs open.
        Paint.Shaft(Up(LampFloor - .3f), Up(LampFloor), StairIn, StairIn, Pine, 20);
        for (int i = 0; i < 48; i++)
        {
            float a = i * Tau / 48f, back = PosMod(end - a - Pi / 48f, Tau);
            // The hole covers the last 2.1 radians before the stairs arrive, so nobody hits their head.
            if (back < 2.1f) continue;
            Arc(a, a + Tau / 48f, StairIn - .02f, Bore + .02f, LampFloor - .3f, LampFloor, Pine * Paint.Range(.8f, 1f));
        }
        // The gallery around it, on brackets.
        for (int i = 0; i < 48; i++)
        {
            float a = i * Tau / 48f;
            Arc(a, a + Tau / 48f, Bore, 7.1f, LampFloor - .32f, LampFloor, (i % 2 == 0 ? Slate : Grey) * Paint.Range(.85f, 1f));
            if (i % 3 == 0) Paint.Beam(Radial(a) * 4.9f + Up(LampFloor - 2.2f), Radial(a) * 6.8f + Up(LampFloor - .4f), .24f, .3f, Iron);
        }
        for (int i = 0; i < 40; i++)
        {
            float a = i * Tau / 40f, b = a + Tau / 40f;
            // One gap in the rail, towards the shore the way back leads to.
            if (Abs(AngleDifference(a, Home)) < .3f) continue;
            Paint.Shaft(Radial(a) * 6.9f + Up(LampFloor), Radial(a) * 6.9f + Up(LampFloor + 1f), .06f, .05f, Iron, 5);
            if (Abs(AngleDifference(b, Home)) < .3f) continue;
            foreach (float y in new[] { .5f, 1f }) Paint.Beam(Radial(a) * 6.9f + Up(LampFloor + y), Radial(b) * 6.9f + Up(LampFloor + y), .08f, .09f, Iron);
        }
        // A rail around the opening of the stairs.
        for (int i = 0; i <= 7; i++)
        {
            float a = end - 2.1f + i * .3f;
            Paint.Shaft(Radial(a) * (StairIn - .08f) + Up(LampFloor), Radial(a) * (StairIn - .08f) + Up(LampFloor + 1f), .05f, .05f, Iron, 5);
            if (i < 7) Paint.Beam(Radial(a) * (StairIn - .08f) + Up(LampFloor + .98f), Radial(a + .3f) * (StairIn - .08f) + Up(LampFloor + .98f), .08f, .08f, Bronze);
        }
        // Posts, a low sill, and the roof. Two bays are open to the gallery.
        for (int i = 0; i < 12; i++)
        {
            float a = Home + (i + .5f) * Tau / 12f;
            Paint.Beam(Radial(a) * 4.6f + Up(LampFloor), Radial(a) * 4.6f + Up(LampFloor + 4.1f), .22f, .22f, Iron);
            if (i is 11 or 5) continue;
            Arc(a, a + Tau / 12f, 4.5f, 4.72f, LampFloor, LampFloor + .7f, Paint("efe6d2"));
        }
        Paint.Shaft(Up(LampFloor + 4f), Up(LampFloor + 4.4f), 5.5f, 5.7f, Tar, Sides);
        Paint.Shaft(Up(LampFloor + 4.4f), Up(LampFloor + 9.4f), 5.6f, .5f, Red, 16);
        Paint.Firm = false;
        Paint.Shaft(Up(LampFloor + 9.3f), Up(LampFloor + 10.2f), .62f, .5f, Gold, 10);
        Paint.Shaft(Up(LampFloor + 10.2f), Up(LampFloor + 13f), .1f, 0f, Gold, 6);
        // The lamp: rings of glass around a wick that has gone out, and a mirror with a crack.
        Paint.Firm = true;
        Paint.Shaft(Up(LampFloor), Up(LampFloor + 1f), .95f, .7f, Bronze, 12);
        Paint.Firm = false;
        Paint.Shaft(Up(LampFloor + 2.95f), Up(LampFloor + 3.5f), .64f, .1f, Bronze, 12);
        Paint.Shaft(Up(LampFloor + 3.45f), Up(LampFloor + 3.9f), .1f, .14f, Iron);
        for (int i = 0; i < 9; i++)
        {
            var brass = Bronze * Paint.Range(.82f, 1.15f);
            float a = i * Tau / 9f;
            Paint.Shaft(Mirror(a, 1.18f), Mirror(a + Pi / 9f, 1.18f), .085f, .085f, brass);
            Paint.Shaft(Mirror(a + Pi / 9f, 1.18f), Mirror(a + Tau / 9f, 1.18f), .085f, .085f, brass);
        }
        Detail("LampFittings", 135f, LampFittings);
        Detail("Optics", 600f, Optics).MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/beacon_glass.gdshader") };
    }

    // A shallow silver dish, cupped towards the shore.
    private static Vector3 Mirror(float a, float r)
    {
        var back = Radial(Home + Pi);
        return back * (1.72f - .24f * r * r) + back.Cross(Vector3.Up) * (r * Cos(a)) + Up(LampFloor + 2f + r * Sin(a));
    }

    private void Optics()
    {
        // Each prism returns to the foot of the next one. The facets share their edges all the way round.
        var glass = Paint("72d2d8");
        void Course(float y, float height, float bottom, float top, Color tint)
        {
            var axis = Up(LampFloor + y);
            for (int i = 0; i < Sides; i++)
            {
                var a = Radial(i * Tau / Sides);
                var b = Radial((i + 1) * Tau / Sides);
                var p = axis + a * bottom;
                var q = axis + b * bottom;
                var r = axis + Up(height) + b * top;
                var s = axis + Up(height) + a * top;
                Paint.Face(p, q, r, axis, tint);
                Paint.Face(p, r, s, axis, tint);
            }
        }
        float Radius(int i) => .54f + .36f * Sin(i * Pi / 9f);
        for (int i = 0; i < 9; i++)
        {
            float y = 1.1f + i * .2f, lip = Max(Radius(i), Radius(i + 1)) + .085f;
            Course(y, .045f, Radius(i), lip, Paint("428e9f"));
            Course(y + .045f, .13f, lip, lip - .02f, glass);
            Course(y + .175f, .025f, lip - .02f, Radius(i + 1), Paint("c7fcf9"));
        }
        // The lower left sector broke away. The fracture changes direction at each bevel.
        var inside = Radial(Home + Pi) * 3f + Up(LampFloor + 2f);
        for (int i = 0; i < 18; i++)
        {
            if (i == 10) continue;
            Vector3 Point(int edge, float r)
            {
                float chip = edge is 10 or 11 ? (r < .5f ? .11f : r < 1f ? -.13f : .04f) : 0;
                return Mirror(edge * Tau / 18f + chip, r);
            }
            float from = 0f;
            foreach (float to in new[] { .42f, .85f, 1.15f })
            {
                var colour = Paint("c1e3f0") * Paint.Range(.8f, 1f);
                Paint.Face(Point(i, from), Point(i, to), Point(i + 1, to), inside, colour);
                Paint.Face(Point(i, from), Point(i + 1, to), Point(i + 1, from), inside, colour);
                from = to;
            }
        }
    }

    private void LampFittings()
    {
        var floor = Up(LampFloor);
        var back = Radial(Home + Pi);
        var side = back.Cross(Vector3.Up);
        Paint.Shaft(floor, floor + Up(.18f), 1.18f, 1.12f, Iron, 24);
        Paint.Shaft(floor + Up(.17f), floor + Up(.26f), 1.04f, 1f, Gold, 24);
        Paint.Shaft(floor + Up(.28f), floor + Up(.78f), .92f, .8f, Dark, 16);
        Paint.Shaft(floor + Up(.77f), floor + Up(.88f), .87f, .85f, Gold, 16);
        foreach (float y in new[] { .95f, 2.87f })
        {
            Paint.Shaft(floor + Up(y), floor + Up(y + .17f), 1.04f, 1.04f, Iron, Sides);
            Paint.Shaft(floor + Up(y + .04f), floor + Up(y + .09f), 1.06f, 1.06f, Bronze, Sides);
        }
        for (int i = 0; i < 24; i++)
        {
            var ray = Radial(i * Tau / 24f);
            var foot = floor + ray * 1.09f;
            Paint.Block(foot + Up(.1f), new Vector3(.25f, .11f, .14f), Bronze, -i * Tau / 24f, rough: .002f);
            if (i % 4 != 0) continue;
            Paint.Shaft(foot + Up(.99f), foot + Up(2.99f), .038f, .038f, Bronze, 6);
            foreach (float y in new[] { .92f, 2.82f })
                Paint.Shaft(foot + Up(y), foot + Up(y + .2f), .085f, .085f, Gold, 6);
            Paint.Shaft(floor + ray * .9f + Up(.24f), floor + ray * .76f + Up(.8f), .048f, .048f, Bronze, 6);
        }
        for (int i = 0; i < 18; i++)
        {
            float a = i * Tau / 18f;
            var stud = Mirror(a, 1.18f);
            Paint.Shaft(stud + back * .1f, stud - back * .1f, .046f, .046f, Gold, 6);
            if (i % 3 != 0) continue;
            var brace = Mirror(a, .65f) + back * .15f;
            Paint.Beam(stud + back * .06f, brace, .07f, .08f, Bronze);
            Paint.Beam(brace, Mirror(0, 0) + back * .12f, .07f, .08f, Bronze);
        }
        foreach (int sign in new[] { -1, 1 })
        {
            var axle = floor + back * 1.39f + side * (sign * 1.26f);
            Paint.Shaft(axle, axle + Up(.2f), .22f, .19f, Bronze);
            Paint.Shaft(axle + Up(.19f), axle + Up(2f), .09f, .065f, Iron);
            Paint.Shaft(axle + Up(2f) - side * sign * .14f, axle + Up(2f) + side * sign * .14f, .18f, .18f, Gold, 10);
        }
        // The exposed ribs under the copper cap and the brackets of the twelve gallery posts.
        Paint.Shaft(floor + Up(3.77f), floor + Up(4.02f), .72f, .86f, Bronze, 12);
        for (int i = 0; i < 12; i++)
        {
            float a = Home + (i + .5f) * Tau / 12f;
            var ray = Radial(a);
            var post = floor + ray * 4.6f;
            Paint.Beam(floor + Up(3.91f), post + ray * .8f + Up(3.91f), .16f, .2f, Pine);
            Paint.Beam(post + Up(3.22f), post - ray * .74f + Up(3.91f), .11f, .12f, Bronze);
            foreach (float y in new[] { .64f, 3.2f, 3.69f })
                Paint.Block(post + Up(y), new Vector3(.36f, .13f, .36f), Bronze, -a, rough: .004f);
            if (i is not (11 or 5))
                Paint.Beam(post + Up(.71f), floor + Radial(a + Tau / 12f) * 4.6f + Up(.71f), .34f, .1f, Tar);
        }
    }
}
