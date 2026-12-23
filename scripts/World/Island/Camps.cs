using Godot;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>Roadside refuges. Local +Z opens towards the road, leaving a clear walk to the hearth.</summary>
public partial class Camps : Section
{
    private static readonly Color Pine = Paint("996439"), Iron = Paint("463b3f"), Lime = Paint("e2cb99"),
        Red = Paint("b84630"), Blue = Paint("257475"), Tile = Paint("9c4932"), Slate = Paint("536376");

    protected override void Raise()
    {
        Camp("Pilgrims' rest", "Pilgrims", 125, Red);
        Camp("Moor fire", "Moor", -90, Paint("98536f"));
        Camp("Edge camp", "Edge", 143, Paint("bc712f"));
        Camp("Ferry house", "Ferry", 86, Blue, Tile);
        Landing();
        Camp("Woodcutters' camp", "Woodcutters", 30, Moss);
        Camp("Miners' hut", "Miners", -34, Red, Slate);
        Camp("Salt huts", "Salt", -115, Blue, Paint("3a787e"));
    }

    private void Camp(string name, string id, float yaw, Color cloth, Color? roof = null)
    {
        var at = new Transform3D(new Basis(Vector3.Up, DegToRad(yaw)), Land.Camp(name));
        Transform3D Local(float x, float z, float turn = 0) => at * new Transform3D(new Basis(Vector3.Up, turn), new Vector3(x, 0, z));
        Hearth(at, 1f);
        Put(new Checkpoint { Name = id + "Rest", Size = new Vector3(8, 4, 6) }, Local(0, 1.9f));
        Put(new ArrowRack { Fills = 30 }, Local(2.55f, -1.86f, -.6f));
        // A loaf for whoever comes by, every day a new one.
        Island.Larder.Add("bread", Local(-2.03f, .5f).Origin + Vector3.Up * .46f, 1f);
        Paint.At = Local(0, -4.3f);
        if (roof is { } tiles) Cottage(tiles, cloth);
        else Pavilion(cloth);
        if (id == "Salt")
        {
            Paint.At = Local(-6, -.42f, 1.29f);
            Cottage(Slate, Red);
        }
        Paint.At = at;
        // A conspicuous striped pole and a lantern above the provisions.
        Paint.Standard(new Vector3(3.73f, 0, -2.38f), 5.8f, id is "Pilgrims" or "Edge" or "Miners");
        var pole = new Vector3(-3.18f, 0, -1.85f);
        Paint.Shaft(pole - Up(.32f), pole + Up(2.84f), .1f, .073f, Wood);
        Paint.Beam(pole + new Vector3(-.2f, 2.68f, 0), pole + new Vector3(.91f, 2.68f, 0), .14f, .12f, Pine);
        Paint.Beam(pole + Up(2.08f), pole + new Vector3(.48f, 2.68f, 0), .09f, .1f, Pine);
        var hook = at * (pole + new Vector3(.72f, 2.65f, 0));
        VaultKit.Make("Lantern", this, hook).Scale = Vector3.One * .72f;
        VaultKit.Light(this, hook - Up(.44f), VaultKit.Flame, 3.8f, 1.3f);
        foreach (int side in new[] { -1, 1 })
        {
            Paint.At = Local(side * 2.03f, .34f, side * .19f);
            Paint.Firm = true;
            Paint.Beam(new Vector3(0, .4f, -.93f), new Vector3(0, .4f, .93f), .5f, .13f, Pine);
            foreach (int end in new[] { -1, 1 })
                Paint.Block(new Vector3(0, -.19f, end * .64f), new Vector3(.41f, .57f, .25f), Wood);
            Paint.Firm = false;
        }
        Paint.At = Local(4.37f, .27f, .35f);
        if (id is "Salt" or "Ferry") FishRack();
        else if (id is "Miners" or "Edge") Supplies();
        else Logs(id == "Woodcutters" ? 6 : 3);
        Flush(id, 440f);
    }

    private void Pavilion(Color cloth)
    {
        // Open front, striped canvas stretched over a bowed ridge and two guy ropes.
        Paint.Firm = true;
        foreach (int end in new[] { -1, 1 })
            Paint.Shaft(new Vector3(0, -.38f, end * 1.6f), new Vector3(0, 3.02f, end * 1.6f), .086f, .07f, Wood);
        Paint.Beam(new Vector3(0, 2.71f, -1.84f), new Vector3(0, 2.71f, 1.84f), .16f, .16f, Pine);
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 Canvas(int i, int j)
            {
                float t = j / 4f, z = i * .45f - 1.8f;
                return new Vector3(side * t * 2.18f, 2.79f - t * 2.93f - .19f * Sin(t * Pi) - .08f * Cos(z * 1.6f), z);
            }
            for (int i = 0; i < 8; i++)
                for (int j = 0; j < 4; j++)
                    Paint.Quad(Canvas(i, j), Canvas(i + 1, j), Canvas(i + 1, j + 1), Canvas(i, j + 1), i is 0 or 7 ? cloth : Lime * Paint.Range(.8f, 1f));
            Paint.Tri(Canvas(0, 0), Canvas(0, 4), new Vector3(0, -.2f, -1.8f), cloth);
        }
        Paint.Firm = false;
        foreach (int side in new[] { -1, 1 })
        {
            var stake = new Vector3(side * 2.5f, .22f, 1.87f);
            Paint.Shaft(stake - Up(.51f), stake + Up(.12f), .066f, .054f, Wood, 5);
            Paint.Shaft(stake, new Vector3(0, 2.9f, 1.63f), .025f, .025f, Chalk, 5);
            for (int j = 1; j <= 4; j++)
            {
                var a = stake.Lerp(new Vector3(0, 2.9f, 1.63f), j * .17f);
                var b = a + new Vector3(-side * .22f, .23f, -.02f);
                Paint.Tri(a, b, a + new Vector3(-side * .16f, -.23f, .045f), j % 2 == 0 ? cloth : Gold, .14f);
            }
            Paint.Block(new Vector3(side * .71f, .015f, 0), new Vector3(.82f, .13f, 2.07f), cloth);
            Paint.Block(new Vector3(side * .71f, .14f, -.8f), new Vector3(.76f, .16f, .41f), Lime);
        }
    }

    private void Cottage(Color tiles, Color cloth)
    {
        // A stone footing and limewashed gables under overlapping rows of shingles.
        Paint.Firm = true;
        Paint.Block(Up(-.62f), new Vector3(4.88f, 1.12f, 3.87f), Stone, rough: .01f);
        Paint.Block(Up(.45f), new Vector3(4.65f, 2.54f, 3.7f), Lime, rough: .01f);
        Paint.Beam(new Vector3(0, 4.6f, -2.26f), new Vector3(0, 4.6f, 2.26f), .16f, .18f, Wood);
        foreach (int side in new[] { -1, 1 })
        {
            float z = side * 1.85f;
            Paint.Tri(new Vector3(-2.32f, 2.9f, z), new Vector3(2.32f, 2.9f, z), new Vector3(0, 4.63f, z), Pine);
            Paint.Quad(new Vector3(0, 4.55f, -2.25f), new Vector3(side * 2.84f, 2.55f, -2.25f),
                new Vector3(side * 2.84f, 2.55f, 2.25f), new Vector3(0, 4.55f, 2.25f), Iron);
            Paint.Firm = false;
            for (int row = 0; row < 6; row++)
                for (int i = 0; i < 9; i++)
                {
                    Vector3 Shingle(float t) => new(side * .475f * t, 4.68f - .33f * t, .5f * i - 2);
                    Paint.Beam(Shingle(row), Shingle(row + 1.08f) + Up(.05f), .495f, .105f, tiles * Paint.Range(.82f, 1.16f));
                }
            foreach (int end in new[] { -1, 1 })
            {
                float x = side * 2.31f;
                Paint.Beam(new Vector3(x, .42f, end * 1.84f), new Vector3(x, 3.02f, end * 1.84f), .18f, .19f, Wood);
                Paint.Beam(new Vector3(0, 4.64f, end * 2.26f), new Vector3(side * 2.99f, 2.61f, end * 2.26f), .16f, .2f, Pine);
                Paint.Beam(new Vector3(x, .49f, end * 1.86f), new Vector3(x, 1.54f, end * .82f), .12f, .16f, Wood);
            }
            Paint.Beam(new Vector3(-2.5f, 2.94f, z), new Vector3(2.5f, 2.94f, z), .2f, .2f, Wood);
            Paint.Beam(new Vector3(0, 2.95f, z), new Vector3(0, 4.57f, z), .18f, .19f, Wood);
            foreach (int end in new[] { -1, 1 })
                Paint.Beam(new Vector3(0, 3.03f, z), new Vector3(end * 1.17f, 3.74f, z), .15f, .15f, Wood);
            Paint.Beam(new Vector3(side * 2.33f, .56f, -.48f), new Vector3(side * 2.33f, 2.91f, -.48f), .16f, .18f, Wood);
            Paint.Block(new Vector3(side * 1.47f, 1.19f, 1.87f), new Vector3(.88f, 1f, .12f), Iron, rough: .004f);
            for (int j = -1; j <= 1; j++)
                Paint.Block(new Vector3(side * 1.47f + j * .23f, 1.26f, 1.95f), new Vector3(.18f, .84f, .07f), cloth, rough: .006f);
            Paint.Block(new Vector3(side * 1.47f, 1.15f, 1.94f), new Vector3(1.04f, .12f, .29f), Pine);
            Paint.Firm = true;
        }
        Paint.Block(new Vector3(1.45f, 3.21f, -.88f), new Vector3(.7f, 2.16f, .7f), Slate);
        Paint.Firm = false;
        Paint.Block(new Vector3(1.45f, 5.26f, -.88f), new Vector3(.9f, .22f, .91f), Iron);
        Paint.Block(new Vector3(0, .16f, 1.9f), new Vector3(1.35f, 2.27f, .22f), Wood);
        for (int i = -2; i <= 2; i++) Paint.Block(new Vector3(i * .23f, .17f, 2), new Vector3(.21f, 2.09f, .12f), Pine * Paint.Range(.8f, 1.08f), rough: .008f);
        foreach (float y in new[] { .46f, 1.92f }) Paint.Block(new Vector3(0, y, 2.06f), new Vector3(1.19f, .13f, .08f), Iron);
        Paint.Beam(new Vector3(-.5f, .52f, 2.07f), new Vector3(.5f, 1.95f, 2.07f), .063f, .115f, Wood);
        Paint.Shaft(new Vector3(.4f, 1.1f, 2.04f), new Vector3(.4f, 1.1f, 2.19f), .079f, .095f, Bronze);
        Paint.Shaft(new Vector3(0, 3.53f, 1.84f), new Vector3(0, 3.53f, 2.01f), .39f, .33f, Bronze);
        Paint.Shaft(new Vector3(0, 3.53f, 2.01f), new Vector3(0, 3.53f, 2.05f), .27f, .27f, cloth, 6);
        Paint.Shaft(new Vector3(0, 3.53f, 2.05f), new Vector3(0, 3.53f, 2.09f), .16f, .16f, Chalk, 4);
        Paint.Block(new Vector3(0, -.17f, 2.05f), new Vector3(1.62f, .36f, .69f), Stone);
    }

    private void Logs(int count)
    {
        Paint.Firm = true;
        for (int row = 0; row < count - 1; row++)
            for (int i = 0; i < count - row; i++)
            {
                var p = new Vector3((i - (count - row - 1) * .5f) * .37f, .16f + row * .32f, 0);
                var end = p + Vector3.Back * Paint.Range(1.14f, 1.39f);
                Paint.Shaft(p - Vector3.Back * 1.27f, end, .19f, .18f, Wood);
                Paint.Shaft(end, end + Vector3.Back * .01f, .16f, .16f, Lime);
            }
        Paint.Firm = false;
    }

    private void Supplies()
    {
        for (int i = 0; i < 3; i++)
        {
            var p = new Vector3(0, i == 2 ? .88f : -.08f, i == 2 ? 0 : i - .5f);
            Paint.Firm = true;
            Paint.Block(p, new Vector3(.96f, .95f, .96f), Pine, rough: .01f);
            Paint.Firm = false;
            foreach (float y in new[] { .08f, .78f }) Paint.Block(p + Up(y), new Vector3(1, .11f, 1), Iron, rough: .01f);
            Paint.Beam(p + new Vector3(-.49f, .09f, -.4f), p + new Vector3(-.49f, .89f, .42f), .08f, .11f, Wood);
        }
    }

    private void Landing()
    {
        // A short pier north of the ferry house. Its lake end rides above the water at 12 m.
        var house = Land.Camp("Ferry house");
        float water = Land.WaterAt(house.X + 6, house.Z - 24);
        Paint.At = new Transform3D(Basis.Identity, new Vector3(house.X + 6, water, house.Z - 7));
        Paint.Firm = true;
        for (int i = 0; i <= 36; i++)
        {
            var p = new Vector3(0, .68f - .006f * i, -.5f * i);
            var w = Vector3.Right * Paint.Range(1.29f, 1.39f);
            Paint.Beam(p - w, p + w, .488f, .13f, Pine * Paint.Range(.71f, 1.09f));
            if (i % 6 != 0) continue;
            foreach (int side in new[] { -1, 1 })
            {
                var post = p + Vector3.Right * (side * 1.27f);
                Paint.Shaft(post - Up(5f), post + Up(.61f), .155f, .135f, Wood);
                Paint.Shaft(post + Up(.42f), post + Up(.53f), .16f, .16f, Lime);
            }
        }
        Paint.Firm = false;
        Flush("Landing", 390f, group: "wood");
        // A moored skiff. The curved strakes meet at the stem and stern. It floats, so it is a body of its own.
        var mooring = new Transform3D(Basis.Identity, new Vector3(house.X + 9.18f, water, house.Z - 21.5f));
        Paint.At = new Transform3D(Basis.Identity, new Vector3(-3.18f, 0, 14.5f));
        Paint.Firm = true;
        Vector3 Hull(float t, int side, float height)
        {
            float half = Pow(Max(0, Sin(t * Pi)), .62f) * (1.02f + .38f * height);
            float rise = height < 0 ? -.29f : .13f + .71f * height + .32f * Pow(2f * t - 1f, 4);
            return new Vector3(3.18f + side * half, rise, -14.5f + 7.5f * (t - .5f));
        }
        const int ribs = 16;
        for (int i = 0; i < ribs; i++)
        {
            float a = i / (float)ribs, b = (i + 1f) / ribs;
            if (i > 0) Paint.Tri(Hull(a, -1, 0), Hull(b, 1, 0), Hull(a, 1, 0), Pine);
            if (i < ribs - 1) Paint.Tri(Hull(a, -1, 0), Hull(b, -1, 0), Hull(b, 1, 0), Pine);
            foreach (int side in new[] { -1, 1 })
            {
                for (int row = -1; row < 4; row++)
                {
                    float h = row * .25f;
                    Paint.Quad(Hull(a, side, h), Hull(b, side, h), Hull(b, side, h + .25f), Hull(a, side, h + .25f),
                        row == 3 ? Blue : row % 2 == 0 ? Wood : Pine);
                }
                Paint.Beam(Hull(a, side, 1), Hull(b, side, 1), .13f, .09f, Lime);
            }
            if (i is 4 or 8 or 12) Paint.Beam(Hull(a, -1, .62f), Hull(a, 1, .62f), .46f, .09f, Pine);
        }
        Paint.Firm = false;
        Island.Waters.Float(Loose("Skiff", mooring, 390f, "wood"), 0f);
    }

    private void FishRack()
    {
        foreach (int side in new[] { -1, 1 })
            Paint.Shaft(new Vector3(0, -.4f, side * 1.4f), new Vector3(0, 2.4f, side * 1.4f), .089f, .068f, Wood);
        Paint.Beam(new Vector3(0, 2.21f, -1.6f), new Vector3(0, 2.21f, 1.6f), .12f, .14f, Pine);
        for (int i = 0; i < 7; i++)
        {
            var a = new Vector3(0, 2.21f, i * .35f - 1.06f);
            var b = a - Up(Paint.Range(.21f, .6f));
            Paint.Shaft(a, b, .012f, .012f, Lime, 4);
            Paint.Shaft(b, b - Up(.35f), .03f, .114f, Slate, 5);
            Paint.Shaft(b - Up(.35f), b - Up(.67f), .114f, 0, Stone, 5);
            Paint.Tri(b + Vector3.Back * .13f, b - Vector3.Back * .13f, b - Up(.22f), Red);
        }
    }
}
