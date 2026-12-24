using Godot;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// The secrets of the coast. Under the wall in the spit an arch has been bricked up, and only the greatsword opens it:
/// then the sea goes out for the first time in years, and between the ribs of a whale lies what the water has hidden.
/// Far out in the east stands a white rock that belongs to whoever comes through the air. It breathes, and its breath
/// carries on to the pilot's rock, and from there back to the land.
/// </summary>
public partial class SaltCoast
{
    // [texts]
    private const string Bricked = "The arch has been bricked up in a hurry, from this side. The mortar is full of fingerprints. On the last brick somebody has scratched: Let it stay in there.";
    private const string Grip = "Five furrows run in from all sides and end at the bones. The bottom is smooth in them, as if something had closed around the whale and held on.";
    private const string LeapWords = "A pole with feathers. They all point the same way: over the water, to the white rock in the east.";
    private const string Pilot = "A seat of stone, its back to the land. Beside it the pilot has carved what the sea did: in, out, in, out, and then one long line.";
    // [/texts]

    // ---- the cracked sea wall: greatsword --------------------------------------------------------------------------------------------
    private void SeaWall()
    {
        var gate = Strand.Gate;
        // Local X runs along the wall, +Z looks at the lagoon.
        float a = DegToRad(gate.Z);
        var x = new Vector3(Cos(a), 0, Sin(a));
        var at = new Transform3D(new Basis(x, Vector3.Up, x.Cross(Vector3.Up)), new Vector3(gate.X, 0, gate.Y));
        Paint.At = at;
        const float half = 1.8f, crown = .1f, top = 2.6f;
        bool Arch(float s, float y) { float q = s - 7.6f; y -= 3.3f; return Abs(q) < half && (y < crown || q * q + (y - crown) * (y - crown) < half * half); }
        Paint.Firm = true;
        Masonry(new Vector3(-7.6f, -3.3f, 0), new Vector3(7.6f, -3.3f, 0), top + 3.1f, 3f, Brick, Arch);
        // Wedges around the arch on both faces, and slabs on top that one can walk on.
        foreach (int s in new[] { -1, 1 })
            for (int i = 0; i < 9; i++)
            {
                float t = Pi * (i + .5f) / 9f;
                var d = new Vector3(Cos(t), Sin(t), 0);
                Paint.Beam(new Vector3(0, crown, s * 1.45f) + d * 1.76f, new Vector3(0, crown, s * 1.45f) + d * (i == 4 ? 2.75f : 2.45f), Pi * 2.1f / 9f * 1.02f, .36f, (i == 4 ? Stone_ * 1.2f : Stone_) * Paint.Range(.86f, 1.04f), d.Cross(Vector3.Back));
            }
        for (int i = 0; i < 13; i++) Paint.Block(new Vector3(-7.5f + i * 1.25f, top - .22f, 0), new Vector3(1.22f, .24f, 3.3f), Stone_ * Paint.Range(.85f, 1.1f), rough: .02f);
        // A low parapet towards the sea.
        for (int i = 0; i < 12; i++) if (i % 5 != 3) Paint.Block(new Vector3(-6.9f + i * 1.25f, top, -1.45f), new Vector3(1.1f, .62f, .4f), Brick * Paint.Range(.8f, 1.05f), rough: .03f);
        // On the side of the lagoon a ledge just above the water, and steps down to it.
        for (int i = 0; i < 9; i++) Paint.Block(new Vector3(-4.6f + i * 1.1f, .22f, 2.5f), new Vector3(1.08f, .34f, 2.1f), Stone_ * Paint.Range(.82f, 1.05f), rough: .02f);
        foreach (float px in new[] { -2.7f, 2.7f }) Paint.Block(new Vector3(px, -3.3f, 2.6f), new Vector3(1f, 3.55f, 1.6f), Brick * .8f, rough: .03f);
        for (int i = 0; i < 8; i++) Paint.Block(new Vector3(4.3f + i * .42f, .3f - 1.2f, 2.4f), new Vector3(.44f, 1.5f + i * .27f, 1.9f), Stone_ * Paint.Range(.85f, 1.05f), rough: .015f);
        Paint.Firm = false;
        // Weed below the line of the water, and cracks from the arch upwards.
        for (int i = 0; i < 40; i++) { float s = Paint.Range(-7f, 7f); if (Abs(s) < 2.6f) continue; Paint.Boulder(new Vector3(s, Paint.Range(-2.4f, .3f), i % 2 == 0 ? 1.52f : -1.52f), Paint.Range(.14f, .34f), Weed * Paint.Range(.7f, 1.2f), .5f, 0f, 2, 6); }
        foreach (int f in new[] { -1, 1 })
            foreach (var (s0, y0, s1, y1) in new[] { (.3f, 1.9f, .8f, 2.36f), (-1.2f, 1.5f, -2.1f, 2.1f), (-2.1f, 2.1f, -2.2f, 2.38f), (1.5f, 1.2f, 2.9f, 1.55f), (2.9f, 1.55f, 3.3f, 2.3f) }) Paint.Beam(new Vector3(s0, y0, f * 1.515f), new Vector3(s1, y1, f * 1.515f), .07f, .02f, Night, new Vector3(-(y1 - y0), s1 - s0, 0));
        Flush("SeaWall", 520f, climbable: false);

        // The bricks: another colour, badly laid.
        var bricks = new System.Collections.Generic.List<Mesh>();
        var where = new System.Collections.Generic.List<Vector3>();
        const float foot = -2.5f;
        for (int j = 0; j < 12; j++)
        {
            float y = foot + j * .37f, wide = y + .18f < crown ? half : Sqrt(Max(0f, half * half - (y + .18f - crown) * (y + .18f - crown)));
            if (wide < .3f) continue;
            for (float s = -wide + (j % 2) * -.3f; s < wide - .06f; s += .62f)
            {
                float b0 = Max(s, -wide), b1 = Min(s + .62f, wide);
                if (b1 - b0 < .12f) continue;
                Paint.At = Transform3D.Identity;
                Paint.Block(Vector3.Zero, new Vector3(b1 - b0 - .05f, .32f, .46f), Rust.Lerp(Drift, Paint.Range(.1f, .6f)) * Paint.Range(.8f, 1.05f), Paint.Range(-.07f, .07f), rough: .022f);
                bricks.Add(Paint.Bake(Material));
                where.Add(new Vector3((b0 + b1) / 2f, y - foot + .02f, Paint.Range(-.06f, .06f)));
            }
        }
        Put(new BrickWall { Name = "GateWall", Id = Tide.Id, Bricks = bricks.ToArray(), Where = where.ToArray(), Size = new Vector2(3.7f, 4.5f), Dust = new Color("9b8a78"), Fell = _tide.Release }, at * new Transform3D(Basis.Identity, new Vector3(0, foot, 1.1f)));
        if (!Core.GameState.Done.Contains(Tide.Id)) Put(new Sight { Name = "WallSight", Words = Bricked, Near = 1.7f }, at * new Transform3D(Basis.Identity, new Vector3(-2.4f, .9f, 2.3f)));
    }

    // ---- what lies at the bottom ---------------------------------------------------------------------------------------------------------
    private void Bones()
    {
        var b = Strand.Bones;
        float a = DegToRad(b.Z);
        var along = new Vector3(Cos(a), 0, Sin(a));
        var side = along.Cross(Vector3.Up);
        var middle = On(b.X, b.Y);
        float floor = middle.Y;
        Vector3 P(float s, float w, float y) { var p = new Vector3(b.X, 0, b.Y) + along * s + side * w; return p with { Y = floor + y }; }
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        // Nine pairs of ribs. Their tips look out of the water even when it is high.
        for (int i = 0; i < 9; i++)
        {
            float s = -7.2f + i * 1.75f, k = .62f + .42f * Sin((i + 1.2f) / 10.4f * Pi);
            foreach (int f in new[] { -1, 1 })
            {
                if (i == 6 && f > 0) continue;                 // one has fallen
                float lean = Paint.Range(-.12f, .18f);
                var line = new Vector3[8];
                for (int j = 0; j < 8; j++) { float t = j / 7f; line[j] = P(s + lean * t * 2f, f * k * (.5f + 2.75f * Sin(t * 2.5f)), k * (-.25f + 4.9f * Pow(t, .9f))); }
                Limb(line, .24f * k + .05f, .09f, Bone, 8);
            }
        }
        Limb(new[] { P(3.4f, 3.2f, .1f), P(4.4f, 3.9f, .22f), P(5.6f, 4.1f, .24f), P(6.8f, 3.6f, .12f) }, .24f, .1f, Bone, 8);
        // The back, half in the sand, and a tail that gets lost in it.
        for (int i = 0; i < 17; i++)
        {
            float s = -8.4f + i * 1.02f, r = .46f * (i < 13 ? 1f : 1f - (i - 12) * .15f);
            Vertebra(new Transform3D(new Basis(Vector3.Up, -a - Pi / 2f + Paint.Range(-.08f, .08f)), P(s, .25f * Sin(i * .5f), -.32f)), r);
        }
        Paint.Firm = true;
        // The skull: a long wedge with two dark hollows, and the jaws beside it.
        var head = new Transform3D(new Basis(Vector3.Up, -a + Pi / 2f), P(-9.6f, 0, 0));
        Paint.At = head;
        Paint.Block(new Vector3(0, -.3f, -1.3f), new Vector3(2.7f, 1.7f, 2.4f), Bone, 0f, .22f, .05f);
        for (int i = 0; i < 5; i++) Paint.Block(new Vector3(0, -.3f, -2.9f - i * .95f), new Vector3(1.75f - i * .3f, 1.05f - i * .16f, 1f), Bone * Paint.Range(.93f, 1.03f), 0f, .1f, .03f);
        foreach (int f in new[] { -1, 1 }) Limb(new[] { new Vector3(f * 1.5f, .1f, -.6f), new Vector3(f * 1.9f, .12f, -2.6f), new Vector3(f * 1.5f, .1f, -4.8f), new Vector3(f * .55f, .05f, -7.2f) }, .26f, .12f, Bone * .97f, 8);
        Paint.Firm = false;
        foreach (int f in new[] { -1, 1 }) Paint.Boulder(new Vector3(f * 1.12f, .62f, -1.75f), .38f, Night, .8f, 0f, 3, 8, true);
        Paint.At = Transform3D.Identity;
        Flush("Whale", 520f, climbable: false);
        // Weed and shells on the bottom, a way of white shells from the pier to the bones, and an anchor.
        for (int i = 0; i < 90; i++)
        {
            float x = Paint.Range(1014f, 1080f), z = Paint.Range(724f, 800f);
            if (!Land.InLagoon(x, z)) continue;
            var p = On(x, z);
            if (p.Y > -1.4f) continue;
            if (i % 3 == 0) for (int k = 0; k < 3; k++) Paint.Boulder(p + Radial(k * 2.1f + i) * .3f, Paint.Range(.14f, .3f), Weed * Paint.Range(.7f, 1.2f), .4f, 0f, 2, 6);
            else Paint.Boulder(p, Paint.Range(.07f, .19f), (i % 2 == 0 ? Shell : Bone) * Paint.Range(.88f, 1.05f), .6f, 0f, 2, 6);
        }
        for (int i = 0; i < 60; i++) { float t = i / 59f; var p = new Vector2(1023f, 750.4f).Lerp(new Vector2(1041.5f, 760.6f), t) + new Vector2(Paint.Range(-.3f, .3f), Paint.Range(-.75f, .75f)); Paint.Boulder(On(p.X, p.Y), Paint.Range(.09f, .17f), Shell, .5f, 0f, 2, 6); }
        var anchor = On(1062f, 777f) + Up(.1f);
        Paint.Beam(anchor, anchor + new Vector3(1.9f, .5f, .6f), .16f, .16f, Rust);
        Paint.Ring3(anchor + new Vector3(2.05f, .56f, .66f), Vector3.Back, .22f, .05f, Rust, 12);
        Limb(new[] { anchor + new Vector3(.4f, .1f, -1.1f), anchor + new Vector3(-.15f, .02f, -.6f), anchor + new Vector3(-.2f, 0, 0), anchor + new Vector3(-.45f, .3f, .7f), anchor + new Vector3(-.2f, .9f, 1.1f) }, .1f, .07f, Rust, 7);
        Flush("LagoonFloor", 190f);
        // Between the ribs, where the heart has been.
        var gift = P(-.6f, 0f, .16f);
        Put(new Drowned { Name = "WhaleHeart", Make = () => new Pickup { Name = "WhaleTreasure", Kind = Pickup.Treasure.HeartVessel, Id = "sea_wall_gift" } }, new Transform3D(Basis.Identity, gift + side * 1.5f));
        Put(new Sight { Name = "GripSight", Words = Grip, Near = 2.4f }, new Transform3D(Basis.Identity, P(1.6f, 4.6f, .3f)));
        HeroQuest.Audio.SoundLoop.On(this, "bone_hum", .8f, middle + Up(3.4f), 1f);
    }

    // ---- the rocks far out: glider -----------------------------------------------------------------------------------------------------------
    private void Rocks()
    {
        // The pole on the edge of the eastern cliffs.
        var leap = At(Strand.Leap);
        float yaw = Atan2(-(Strand.Stack.X - leap.X), -(Strand.Stack.Y - leap.Z));
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), leap);
        Paint.Firm = true;
        Paint.Shaft(new Vector3(-1.5f, -.5f, 0), new Vector3(-1.5f, 4.4f, 0), .11f, .07f, White, 7);
        for (int i = 0; i < 4; i++) Paint.Block(new Vector3(0, -.35f, .8f - i * 1.05f), new Vector3(1.7f - i * .16f, .44f, 1f), Stone_ * Paint.Range(.9f, 1.1f), rough: .03f);
        Paint.Firm = false;
        Paint.Ring3(new Vector3(-1.5f, 3.9f, 0), Vector3.Back, .3f, .035f, Rope, 14);
        for (int i = 0; i < 6; i++) { float t = i * .5f; var p = new Vector3(-1.5f + .3f * Cos(t * 2.1f), 3.9f + .3f * Sin(t * 2.1f), 0); Paint.Tri(p, p + new Vector3(.03f, .05f, -.6f - .1f * (i % 3)), p + new Vector3(0, -.09f, -.5f), i % 2 == 0 ? Bone : Blue, .5f, true); Paint.Tri(p, p + new Vector3(0, -.09f, -.5f), p + new Vector3(.03f, .05f, -.6f - .1f * (i % 3)), i % 2 == 0 ? Bone : Blue, .5f, true); }
        Flush("LeapPole", 260f);
        Put(new Sight { Name = "LeapSight", Words = LeapWords, Near = 2f }, new Transform3D(Basis.Identity, leap + new Basis(Vector3.Up, yaw) * new Vector3(-1f, .5f, .9f)));

        // The white rock: birds have lived here for longer than people have built. Basalt keeps swimmers out.
        var stack = At(Strand.Stack);
        Paint.At = new Transform3D(Basis.Identity, stack);
        for (int i = 0; i < 26; i++) { var p = Radial(i * 2.4f) * (1.4f + 4.4f * Sqrt(i / 26f)); Paint.Boulder(p + Up(Land.HeightAt(stack.X + p.X, stack.Z + p.Z) - stack.Y), Paint.Range(.2f, .55f), Salt * Paint.Range(.86f, 1f), .3f, 0f, 2, 7); }
        foreach (var (px, pz, r) in new[] { (3.6f, 1.8f, .55f), (-1.2f, 4.2f, .5f), (3.1f, -3f, .48f), (-3.9f, -2.4f, .6f) })
        {
            // Nests, and in each of them something round.
            for (int i = 0; i < 11; i++) Paint.Shaft(new Vector3(px, .05f, pz) + Radial(i * .57f) * r, new Vector3(px, .16f, pz) + Radial(i * .57f + 1f) * r, .045f, .03f, Drift * Paint.Range(.8f, 1.1f), 5);
            for (int i = 0; i < 3; i++) Paint.Boulder(new Vector3(px, .14f, pz) + Radial(i * 2.1f) * .16f, .1f, Blue.Lerp(Salt, .65f), 1.2f, 0f, 3, 7, true);
        }
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) Paint.Menhir(new Vector3(4.4f * s, 0, -.6f * s), new Vector3(1.1f, 2.1f + .7f * s, .8f), .4f * s, Salt * .9f, .12f, 0f);
        Flush("WhiteRock", 620f);
        Detail("WhiteRockTeeth", 700f, () =>
        {
            Paint.At = Transform3D.Identity;
            Paint.Firm = true;
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 52; i++)
                {
                    float a = (i + row * .5f) * Tau / 52f, r = 12.4f + row * 1.35f + Paint.Range(-.12f, .12f), high = row == 0 ? Paint.Range(3.2f, 5.6f) : Paint.Range(2.4f, 4f);
                    var foot = new Vector3(stack.X, -6.5f, stack.Z) + Radial(a) * r;
                    Paint.Shaft(foot, foot + Up(6.5f + high) + Radial(a) * Paint.Range(-.12f, .1f), .95f, .88f, Slate * Paint.Range(.7f, 1.1f), 6);
                    if (i % 2 == row) Paint.Boulder(foot + Up(6.5f + high), .8f, Salt * .95f, .3f, 0f, 2, 6);
                }
        }, false);
        Put(new Pickup { Name = "StackTreasure", Kind = Pickup.Treasure.BreathVessel, Id = "sea_stack" }, new Transform3D(Basis.Identity, On(stack.X + 1.2f, stack.Z + .6f) + Up(.05f)));
        Put(new HeroQuest.World.Updraft { Name = "StackBreath", Radius = 2.6f, Height = 31f, Speed = 7.5f, Gather = 5f }, new Transform3D(Basis.Identity, On(stack.X - 2.6f, stack.Z + .4f)));

        // The pilot's rock: a seat, a chest, and a second breath that carries home.
        var rock = At(Strand.Pilot);
        Paint.At = new Transform3D(new Basis(Vector3.Up, -Pi / 2f), rock);
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -.2f, 1.7f), new Vector3(1.4f, .68f, .9f), Stone_, rough: .03f);
        Paint.Block(new Vector3(0, -.2f, 2.2f), new Vector3(1.5f, 1.75f, .34f), Stone_ * 1.05f, 0f, .08f, .03f);
        Paint.Menhir(new Vector3(1.9f, -.2f, 1.6f), new Vector3(1f, 2.2f, .5f), .2f, Stone_ * .9f, .05f, .1f);
        Paint.Firm = false;
        // In, out, in, out, and a line.
        for (int i = 0; i < 16; i++) { float t = i / 15f; float y = 1.1f + (t < .62f ? .14f * Sin(t / .62f * 4f * Pi) : 0f); Paint.Block(new Vector3(1.58f + t * .62f, y, 1.33f), new Vector3(.05f, .035f, .02f), Night, rough: 0f); }
        for (int i = 0; i < 12; i++) { var p = Radial(i * 2.4f) * (1f + 2.6f * Sqrt(i / 12f)); Paint.Boulder(p, Paint.Range(.15f, .4f), Salt * Paint.Range(.86f, 1f), .3f, 0f, 2, 6); }
        Flush("PilotSeat", 520f);
        var home = new Transform3D(new Basis(Vector3.Up, -Pi / 2f), rock);
        Put(new Coffer { Name = "PilotCoffer", Id = "coffer_PilotCoffer", Holds = new[] { "sunwort:2", "honey" }, Arrows = 20 }, home * new Transform3D(new Basis(Vector3.Up, .5f), new Vector3(-1.9f, 0, 1f)));
        Put(new Sight { Name = "PilotSight", Words = Pilot, Near = 1.9f }, home * new Transform3D(Basis.Identity, new Vector3(.9f, .5f, .8f)));
        Put(new HeroQuest.World.Updraft { Name = "PilotBreath", Radius = 2.4f, Height = 27f, Speed = 7.5f, Gather = 5f }, home * new Transform3D(Basis.Identity, new Vector3(0, 0, -1.9f)));
    }
}
