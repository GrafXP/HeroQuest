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
    private void Arc(float a, float b, float r0, float r1, float y0, float y1, Color col, float r1Top = -1f)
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
        Side(P(a, r0, y0), P(b, r0, y0), P(b, r0, y1), P(a, r0, y1), col * .86f);
        Side(P(a, r0, y1), P(b, r0, y1), P(b, r1Top, y1), P(a, r1Top, y1), col * 1.08f);
        Side(P(a, r0, y0), P(b, r0, y0), P(b, r1, y0), P(a, r1, y0), col * .7f);
        Side(P(a, r0, y0), P(a, r1, y0), P(a, r1Top, y1), P(a, r0, y1), col * .92f);
        Side(P(b, r0, y0), P(b, r1, y0), P(b, r1Top, y1), P(b, r0, y1), col * .92f);
    }

    private static float Turn(int i) => (i + .5f) * Tau / Sides;

    private void Shell()
    {
        Paint.Firm = true;
        // Plinth with steps up to the door in the east.
        Paint.Shaft(Up(Rock - 1.5f), Up(Hall), 7.4f, 7.2f, Slate, Sides);
        for (int i = 0; i < 2; i++) Paint.Block(new Vector3(7.35f + i * .42f, Rock - .1f, 0), new Vector3(.9f, .42f - i * .2f, 2.6f), Pale, rough: .01f);
        const float course = 1.6f;
        int rows = RoundToInt((LampFloor - Hall) / course);
        float high = (LampFloor - Hall) / rows;
        for (int j = 0; j < rows; j++)
        {
            float y0 = Hall + j * high, y1 = y0 + high;
            // Two broad red bands, like on the map.
            bool red = j is >= 7 and < 11 || j is >= 17 and < 21;
            for (int i = 0; i < Sides; i++)
            {
                // The door: two pieces wide, two courses high. Windows follow the stairs.
                bool door = j < 2 && i is 23 or 0 && j < 2;
                float stair = StairStart + (y0 - 1.3f - Hall) / Rise * Going;
                bool window = j > 2 && j < rows - 2 && j % 3 == 0 && Abs(AngleDifference(Turn(i), stair)) < Tau / Sides / 2f;
                if (door || window) continue;
                Arc(Turn(i) - Pi / Sides, Turn(i) + Pi / Sides, Bore, Outer(y0), y0, y1, (red ? Red : Paint("efe6d2")) * Paint.Range(.9f, 1.04f), Outer(y1));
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
        for (int i = 0; i < 7; i++)
        {
            float t = i / 6f, r = .55f + .42f * Sin(t * Pi);
            Paint.Shaft(Up(LampFloor + 1.05f + i * .27f), Up(LampFloor + 1.25f + i * .27f), r, r * .94f, i % 2 == 0 ? Paint("9fc4c9") : Paint("d9efe9"), 14);
        }
        Paint.Shaft(Up(LampFloor + 2.95f), Up(LampFloor + 3.5f), .6f, .1f, Bronze, 12);
        var face = Radial(Home + Pi);
        var side = face.Cross(Vector3.Up);
        for (int i = 0; i < 10; i++)
        {
            float a = i * Tau / 10f, b = a + Tau / 10f;
            Vector3 M(float k, float r) => face * (1.7f - .25f * r) + (side * Cos(k) + Up(Sin(k))) * r + Up(LampFloor + 2f);
            if (i != 7) Paint.Face(M(0, 0), M(a, 1.15f), M(b, 1.15f), face * 3f + Up(LampFloor + 2f), Paint("cfe3e6") * Paint.Range(.7f, 1.1f));
            Paint.Shaft(M(a, 1.18f), M(b, 1.18f), .06f, .06f, Bronze, 5);
        }
        Paint.Shaft(face * 1.75f + Up(LampFloor), face * 1.75f + Up(LampFloor + .9f), .1f, .08f, Iron, 6);
    }
}
