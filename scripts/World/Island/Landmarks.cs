using Godot;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>Landmarks from the island plan. Each has its own visibility range and collision mesh.</summary>
public partial class Landmarks : Section
{
    private static readonly Color Ashlar = Paint("a89d87"), Flint = Paint("636572"), Oak = Paint("865439"),
        Rust = Paint("a13b2f"), Cream = Paint("e0d7ae");

    // [texts]
    private const string Clock = "The rod throws its shadow on one stone after the other. Thirteen stones, and three of them are short. For the hours of the night there is none.";
    // [/texts]

    protected override void Raise()
    {
        Stones("Moor circle", true);
        Stones("Hunting stones", false);
        Ruin("Watchtower", 16, 7);
        Ruin("Toll house", 6, -32);
        Ruin("Old farm", 4, 16);
        Beacon();
        SaltWorks();
        SeaArch();
        foreach (int i in new[] { 0, 1, 2, 4 }) Lookout(i);
    }

    private Transform3D Site(string name, float yaw = 0) => new(new Basis(Vector3.Up, DegToRad(yaw)), Land.Landmark(name));

    private void Stones(string name, bool circle)
    {
        var at = Site(name);
        Paint.At = at;
        int count = circle ? 13 : 5;
        for (int i = 0; i < count; i++)
        {
            float a = i * Tau / count;
            var p = circle ? Radial(a) * 7.35f : new Vector3((i - 2) * 2.61f, 0, (i % 2) * 2.15f);
            float h = circle ? Paint.Range(2.7f, 5.65f) : 6.7f - Abs(i - 2) * 1.6f;
            if (circle && i % 5 == 2) h *= .3f;
            Paint.At = at * new Transform3D(new Basis(Vector3.Up, circle ? -a - Pi / 2 : 0), p);
            Paint.Firm = true;
            Paint.Menhir(Vector3.Zero, new Vector3(2.18f, h, 1.36f), 0, Ashlar * Paint.Range(.76f, 1.04f), .042f);
            Paint.Firm = false;
            if (h > 2.4f)
            {
                var mark = new Vector3(0, h * .56f, .78f);
                Paint.Shaft(mark - Vector3.Back * .57f, mark, .48f, .43f, Flint, 10);
                Paint.Shaft(mark, mark + Vector3.Back * .028f, .34f, .3f, Bronze, 10);
                Paint.Shaft(mark + Vector3.Back * .03f, mark + Vector3.Back * .06f, .25f, .21f, Dark, 4);
            }
            Paint.Shrubs(Vector3.Right * .74f, .68f);
        }
        Paint.At = at;
        if (circle)
        {
            Paint.Firm = true;
            Paint.Shaft(Up(-.18f), Up(.26f), 2.44f, 2.36f, Flint, 16);
            Paint.Firm = false;
            Paint.Seal(Up(.278f), 2.21f, false);
            // A rod in the middle: its shadow walks from stone to stone.
            Paint.Shaft(Up(.26f), Up(3.5f), .07f, .035f, Bronze, 7);
            Paint.Shaft(Up(.26f), Up(.5f), .2f, .1f, Bronze * .8f, 9);
            Paint.Boulder(Up(3.52f), .1f, Gold, 1f, 0f, 2, 6, true);
            Put(new Sight { Name = "ClockSight", Words = Clock, Near = 2.2f }, at * new Transform3D(Basis.Identity, new Vector3(0, .5f, 1.6f)));
        }
        Flush(circle ? "MoorCircle" : "HuntingStones", 555f);
    }

    private void Ruin(string name, int courses, float yaw)
    {
        var at = Site(name, yaw);
        bool tower = name == "Watchtower";
        Paint.At = at;
        // Staggered courses, missing corners and narrow windows. A gateway is left through the south wall.
        for (int face = 0; face < 4; face++)
        {
            Paint.At = at * new Transform3D(new Basis(Vector3.Up, face * Pi / 2), Vector3.Zero);
            Paint.Firm = true;
            for (int row = 0; row < courses; row++)
            {
                bool window = tower && row >= 6 && row % 6 is 0 or 1 or 2;
                float shift = row % 2 == 0 || window || face == 0 && row < 4 ? 0 : .56f;
                for (int i = -3; i <= 3; i++)
                {
                    float x = i * 1.14f + shift;
                    if (x > 3.7f || face == 0 && Abs(x) < 1.57f && row < 4) continue;
                    if (window && i == 0) continue;
                    // Break down from the top so no stone is left hanging over a gap.
                    int loss = face switch { 1 => i < 1 ? 3 : 1, 2 => Abs(i + 1), 3 => 2 - i / 2, _ => 0 };
                    if (!tower && row >= Max(1, courses - loss)) continue;
                    float y = row * .78f - .22f;
                    Paint.Block(new Vector3(x, y, 3.52f), new Vector3(1.18f, .82f, .82f), (row % 6 == 5 ? Flint : Ashlar) * Paint.Range(.69f, 1.1f), rough: .036f);
                }
            }
            if (tower)
            {
                Paint.Beam(new Vector3(-3.39f, 3.08f, 3.52f), new Vector3(3.39f, 3.08f, 3.52f), 1f, .36f, Ashlar);
                foreach (int side in new[] { -1, 1 })
                {
                    Paint.Block(new Vector3(side * 3.51f, -.32f, 3.59f), new Vector3(1.43f, 7.76f, 1.43f), Flint, taper: .17f);
                    Paint.Block(new Vector3(side * 3.51f, 7.4f, 3.59f), new Vector3(1.38f, .32f, 1.38f), Ashlar);
                }
                foreach (float y in new[] { 4.47f, 9.15f })
                {
                    Paint.Block(new Vector3(0, y - .14f, 3.54f), new Vector3(1.76f, .24f, 1.24f), Stone);
                    Paint.Block(new Vector3(0, y + 2.24f, 3.54f), new Vector3(1.76f, .36f, 1.24f), Stone);
                    foreach (int side in new[] { -1, 1 })
                        Paint.Block(new Vector3(side * .58f, y, 3.54f), new Vector3(.33f, 2.32f, 1.18f), Ashlar);
                }
                Paint.Beam(new Vector3(-4.21f, 12.4f, 3.51f), new Vector3(4.21f, 12.4f, 3.51f), 1.21f, .58f, Ashlar);
                for (int i = -2; i <= 2; i++)
                    Paint.Block(new Vector3(i * 1.74f, 12.65f, 3.52f), new Vector3(.93f, Paint.Range(.77f, 1.25f), .87f), Ashlar);
            }
            Paint.Firm = false;
            if (tower)
            {
                var pole = new Vector3(2.05f, 12.28f, 4.29f);
                Paint.Shaft(pole - Vector3.Right * .86f, pole + Vector3.Right * .86f, .071f, .071f, Bronze);
                for (int i = 0; i < 7; i++)
                {
                    float x = (i - 3) * .19f;
                    var a = pole + Vector3.Right * x;
                    var b = a - Up(3.91f - Abs(x) * 1.24f) + Vector3.Back * .19f;
                    var w = Vector3.Right * .095f;
                    Paint.Quad(a - w, a + w, b + w, b - w, i is 0 or 6 ? Bronze : Rust, .12f);
                }
            }
            // Curtains of ivy on the shaded corner.
            for (int i = 0; i < (tower || face == 0 ? 4 : 0); i++)
            {
                float x = Paint.Range(-3.45f, -1.76f);
                float top = tower ? 12.64f : 1.47f;
                int leaves = Paint.Pick(tower ? 8 : 3) + 2;
                for (int j = 0; j < leaves; j++)
                {
                    var p = new Vector3(x + Sin(j * 1.33f) * .14f, top - j * .36f, 3.91f);
                    Paint.Clump(p, .48f - j * .025f, Moss * Paint.Range(.5f, 1f), 5);
                    Paint.Spray(p + Vector3.Back * .2f, Vector3.Back, .29f, Moss);
                }
            }
            Paint.Shrubs(new Vector3(2.91f, 0, 4.02f), 1.02f);
        }
        Paint.At = at;
        if (tower)
        {
            Paint.Firm = true;
            for (int j = 0; j < 13; j++)
                Paint.Beam(new Vector3(-3.37f, 12.07f, j * .5f - 3), new Vector3(3.37f, 12.07f, j * .5f - 3), .5f, .22f, Oak);
            Paint.Firm = false;
            Paint.Standard(new Vector3(2.55f, 12.18f, .28f), 6.47f, true);
        }
        else if (name == "Old farm")
        {
            // Remnants of a barn roof and a broken cart wheel beside the yard.
            Paint.Firm = true;
            for (int i = -1; i <= 1; i++)
            {
                float z = i * 3.22f;
                Paint.Beam(new Vector3(-3.72f, 2.75f, z), new Vector3(0, 5.23f, z), .24f, .29f, Wood);
                Paint.Beam(new Vector3(0, 5.23f, z), new Vector3(3.72f, 2.75f, z), .24f, .29f, Wood);
                Paint.Beam(new Vector3(3.54f, -.17f, z), new Vector3(3.54f, 2.92f, z), .27f, .28f, Wood);
            }
            for (int j = 0; j < 7; j++)
            {
                var p = new Vector3(-3.65f + .45f * j, 2.98f + .29f * j, 0);
                Paint.Beam(p - Vector3.Back * 3.67f, p + Vector3.Back * Paint.Range(1.4f, 3.61f), .54f, .21f, Oak);
            }
            Paint.Firm = false;
            Paint.At = at * new Transform3D(new Basis(Vector3.Right, 1.33f), new Vector3(-2.19f, .89f, 4.37f));
            Paint.Ring(Vector3.Zero, 1f, .13f, Wood, 18);
            for (int j = 0; j < 5; j++) Paint.Beam(-Radial(j * Pi / 5), Radial(j * Pi / 5), .08f, .08f, Oak);
        }
        else
        {
            Paint.Standard(new Vector3(2.89f, 0, 4.51f), 7.38f, true);
            Paint.Firm = true;
            Paint.Beam(new Vector3(-3.98f, 3.17f, 3.52f), new Vector3(3.98f, 3.17f, 3.52f), 1.07f, .42f, Stone);
        }
        Flush(tower ? "Watchtower" : name == "Old farm" ? "OldFarm" : "TollHouse", tower ? 850f : 520f);
    }

    private void Beacon()
    {
        Paint.At = Site("Beacon");
        Paint.Firm = true;
        // Tapered, cross-braced trestle on stone footings.
        for (int i = 0; i < 4; i++)
        {
            Vector3 Joint(int leg, int level) => Radial(leg * Pi / 2) * (3.6f - level * .51f) + Up(level * 3.28f);
            Paint.Block(Joint(i, 0) - Up(.26f), new Vector3(1.33f, 1.26f, 1.33f), Flint, taper: .27f);
            Paint.Shaft(Joint(i, 0), Joint(i, 4), .36f, .22f, Wood);
            for (int j = 0; j < 4; j++)
            {
                Paint.Beam(Joint(i, j + 1), Joint(i + 1, j + 1), .28f, .27f, Rust);
                Paint.Beam(Joint(i, j), Joint(i + 1, j + 1), .21f, .22f, Oak);
                Paint.Beam(Joint(i + 1, j), Joint(i, j + 1), .21f, .22f, Oak);
            }
        }
        Paint.Shaft(Up(12.83f), Up(13.26f), 2.76f, 2.88f, Wood, 12);
        Paint.Shaft(Up(13.22f), Up(14.65f), 1.19f, 2.07f, Flint, 12);
        Paint.Shaft(Up(14.46f), Up(14.76f), 2.12f, 2.13f, Bronze, 12);
        Paint.Firm = false;
        for (int j = 0; j < 11; j++)
        {
            var d = Radial(j * 2.4f);
            Paint.Shaft(Up(14.72f) + d * 1.67f, Up(Paint.Range(16.29f, 17.58f)) - d * .52f, .26f, .21f, Wood);
        }
        // Nobody gets in between the logs of the pyre: one lands on its tip, or slides down to the rim.
        for (int j = 0; j < 11; j++)
        {
            Vector3 a = Radial(j * Tau / 11f), b = Radial((j + 1) * Tau / 11f), low = Up(14.6f), high = Up(16.6f);
            Paint.Barrier(low + a * 1.75f, low + b * 1.75f, high + b * .45f);
            Paint.Barrier(low + a * 1.75f, high + b * .45f, high + a * .45f);
            Paint.Barrier(high + a * .45f, high + b * .45f, Up(17.1f));
        }
        Paint.Standard(new Vector3(0, 0, 4.7f), 6f, true);
        Flush("Beacon", 830f);
    }

    private void SaltWorks()
    {
        var at = Site("Salt works", -13);
        Paint.At = at;
        // Timber evaporation pans edged with salt deposits, with a gantry and hanging buckets.
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
            {
                var p = new Vector3(i * 5.2f, .055f, j * 4.3f);
                Paint.Block(p - Up(.24f), new Vector3(4.23f, .26f, 3.47f), (i + j) % 2 == 0 ? Paint("91c3b3") : Cream);
                foreach (int side in new[] { -1, 1 })
                {
                    Paint.Block(p + new Vector3(side * 2.14f, -.18f, 0), new Vector3(.13f, .33f, 3.65f), Oak);
                    Paint.Block(p + new Vector3(0, -.18f, side * 1.77f), new Vector3(4.36f, .33f, .13f), Oak);
                }
                for (int k = 0; k < 5; k++)
                    Paint.Boulder(p + new Vector3(Paint.Range(-1.62f, 1.62f), .02f, -1.22f), Paint.Range(.31f, .73f), Chalk, .72f, 0);
            }
        Paint.Firm = true;
        foreach (int side in new[] { -1, 1 })
        {
            Paint.Beam(new Vector3(side * 2.6f, -.32f, 2.2f), new Vector3(side * 2.6f, 4.72f, 2.2f), .28f, .32f, Wood);
            Paint.Beam(new Vector3(side * 2.6f, 3.11f, 2.2f), new Vector3(side * 1.25f, 4.55f, 2.2f), .18f, .18f, Wood);
        }
        Paint.Beam(new Vector3(-4.55f, 4.45f, 2.2f), new Vector3(4.1f, 4.45f, 2.2f), .34f, .37f, Oak);
        Paint.Firm = false;
        foreach (float x in new[] { -3.87f, 3.53f })
        {
            var p = new Vector3(x, 1.62f, 2.2f);
            Paint.Shaft(p, p + Up(2.88f), .036f, .036f, Cream, 5);
            Paint.Shaft(p - Up(.35f), p + Up(.31f), .32f, .42f, Oak, 10);
            Paint.Shaft(p + Up(.21f), p + Up(.32f), .427f, .43f, Flint, 10);
        }
        Flush("SaltWorks", 510f);
    }

    private void SeaArch()
    {
        // The map pin is on the seabed. Start the stacks there and bridge them above the waves.
        var p = Land.Landmark("Sea arch");
        Paint.At = new Transform3D(new Basis(Vector3.Up, -1.16f), p with { Y = 0 });
        Paint.Firm = true;
        foreach (int side in new[] { -1, 1 })
        {
            var stack = new Vector3(side * 12f, p.Y - .5f, 0);
            Paint.Menhir(stack, new Vector3(15, 22 - p.Y, 14), .22f, Ashlar, .028f, .1f);
            Paint.Menhir(stack + new Vector3(side * 4, 0, 4), new Vector3(9, 14 - p.Y, 10), .1f, Flint, .04f, .12f);
            Paint.Boulder(new Vector3(side * 16, 0, -4), 7.8f, Flint, .93f, 0);
            Paint.Boulder(new Vector3(side * 7.2f, 14.23f, 0), 5.35f, Ashlar, .91f, .17f, closed: true);
            for (int j = 0; j < 6; j++)
            {
                var baseRock = new Vector3(side * 12f, -.42f, 0) + Radial(j * Tau / 6) * 6.53f;
                Paint.Boulder(baseRock, Paint.Range(2.18f, 4.65f), Flint, .86f, 0);
            }
        }
        Paint.Boulder(Up(17.4f), 8.64f, Stone, .57f, .29f, closed: true);
        Paint.Boulder(Up(20.91f), 5.6f, Ashlar, .42f, .67f);
        Flush("SeaArch", 980f);
    }

    private void Lookout(int i)
    {
        var at = Land.View(i);
        float yaw = i switch { 0 => -90, 1 => 180, 2 => 90, _ => 123 };
        Paint.At = new Transform3D(new Basis(Vector3.Up, DegToRad(yaw)), at);
        Paint.Firm = true;
        var stone = i == 1 ? Chalk : Ashlar;
        for (int j = 0; j < 7; j++)
        {
            float radius = .88f - j * .093f;
            Paint.Boulder(new Vector3(-1.71f, .21f + j * (.61f - j * .034f), 0), radius, j % 2 == 0 ? stone : Flint, .54f, .12f);
        }
        foreach (int side in new[] { -1, 1 })
            Paint.Block(new Vector3(.58f + side * .77f, -.4f, 0), new Vector3(.42f, .85f, .58f), Flint);
        Paint.Block(new Vector3(.58f, .41f, 0), new Vector3(2.36f, .18f, .68f), stone);
        Paint.Firm = false;
        Paint.Standard(new Vector3(1.85f, 0, -1.2f), 4.8f, i is 1 or 4);
        Flush($"Lookout{i}", 500f);
    }
}
