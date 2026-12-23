using Godot;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Weights;
using static HeroQuest.World.Painter;

namespace HeroQuest.World;

/// <summary>
/// The yard behind the Gnarl camp for everything that has a weight. At the front, on -Z, lie the things to carry. Three
/// cells in the wall towards the camp open for a plate, a pair of scales and a pushed block, and on +X a lift with a
/// counterweight goes up to a tower. The red stone puts everything back.
/// </summary>
public partial class WeighYard : Node3D
{
    private readonly Painter _paint = new(717);
    private static readonly Color Grey = Paint("a49f90"), Pale = Paint("cfc7ae");

    /// <summary>Height of the stage of the lift, and how far the lift goes up from there.</summary>
    private const float Stage = 2.4f, Travel = 3.2f;

    public override void _Ready()
    {
        Pavement();
        Store();
        Cells();
        Lift();
        var stone = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        stone.SetShaderParameter("weathered", true);
        AddChild(new MeshInstance3D { Name = "Yard", Mesh = _paint.Bake(stone), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided });
        var body = new StaticBody3D { Name = "YardBody", CollisionLayer = Layers.World, CollisionMask = 0 };
        body.AddToGroup("noclimb");
        body.AddChild(new CollisionShape3D { Shape = _paint.TakeBody() });
        AddChild(body);
    }

    private void Pavement()
    {
        for (int x = -5; x <= 6; x++)
            for (int z = -4; z <= 2; z++)
                if (_paint.Range(0, 1) > .07f) _paint.Block(new Vector3(x * 2f - .2f, -.16f, z * 2f + .6f), new Vector3(1.96f, .175f, 1.96f), Grey * _paint.Range(.74f, .98f), rough: .012f);
        _paint.Ring(new Vector3(-1.2f, .03f, -4.6f), 1.5f, .12f, Bronze, 40, .15f);
    }

    /// <summary>Everything that can be carried, in rows by weight.</summary>
    private void Store()
    {
        Put(new Tablet { Name = "Word", Text = "The studs on a thing tell its weight. You weigh three, and what you carry comes on top. Take it, put it down, or throw it." }, new Vector3(-1.2f, 0, -7.4f), Mathf.Pi);
        foreach (var (kind, count, z) in new[] { (Load.Jar, 3, -6.6f), (Load.Stone, 3, -5.2f), (Load.Iron, 3, -3.8f) })
            for (int i = 0; i < count; i++) Put(new Cargo { Name = $"{kind}{i + 1}", Kind = kind }, new Vector3(-9.6f + i * 1.25f, .02f, z));
        var reset = new StrikeStone { Name = "Reset" };
        reset.Struck += () =>
        {
            foreach (var node in GetChildren())
            {
                if (node is Cargo cargo) cargo.Return();
                else if (node is PushBlock block) block.Return();
            }
        };
        Put(reset, new Vector3(-4.6f, 0, -5.2f));
        Put(new Forage { Id = "apple" }, new Vector3(-5.2f, 0, -7.2f));
    }

    /// <summary>Three cells behind bars. Each one opens for another machine in front of it.</summary>
    private void Cells()
    {
        const float front = 5f, back = 8.4f;
        float[] door = { -7.6f, -1.6f, 4.4f };
        _paint.Firm = true;
        Wall(new Vector3(-10.6f, 0, back), new Vector3(7.4f, 0, back), 4.3f);
        foreach (float x in new[] { -10.6f, -4.6f, 1.4f, 7.4f }) Wall(new Vector3(x, 0, front), new Vector3(x, 0, back), 4.3f);
        foreach (float x in door)
            foreach (int side in new[] { -1, 1 }) Wall(new Vector3(x + side * 1.55f, 0, front), new Vector3(x + side * 3f, 0, front), 4.3f);
        _paint.Beam(new Vector3(-10.9f, 4.3f, front), new Vector3(7.7f, 4.3f, front), .8f, .4f, Pale);
        _paint.Firm = false;
        for (int i = 0; i < 3; i++)
            Put(new Gate { Name = $"Gate{i + 1}", Style = Gate.Make.Grille }, new Vector3(door[i], 0, front));
        Put(new Coffer { Name = "PlateCoffer", Id = "weigh_plate", Holds = new[] { "bread:2" } }, new Vector3(door[0], 0, 7.4f), Mathf.Pi);
        Put(new Coffer { Name = "ScalesCoffer", Id = "weigh_scales", Holds = new[] { "honey:2" } }, new Vector3(door[1], 0, 7.4f), Mathf.Pi);
        Put(new Coffer { Name = "BlockCoffer", Id = "weigh_block", Holds = new[] { "berries:3" } }, new Vector3(door[2], 0, 7.4f), Mathf.Pi);

        // Five: the hero alone is too light, and has to leave it to go through.
        Put(new WeighPlate { Name = "Plate", Needs = 5, Target = "../Gate1" }, new Vector3(door[0], 0, 2f));
        // Six on the left pan for good.
        var scales = new Scales { Name = "Scales", Target = "../Gate2" };
        Put(scales, new Vector3(door[1], 0, 1.4f), Mathf.Pi);
        foreach (var (kind, x, z) in new[] { (Load.Iron, 0f, -.35f), (Load.Stone, 0f, .35f) })
            Put(new Cargo { Name = $"Fixed{kind}", Kind = kind, Fixed = true }, scales.Transform * (scales.Left.Position + new Vector3(x, .03f, z)));
        // Eight: the block, pushed onto it.
        Put(new WeighPlate { Name = "BlockPlate", Needs = 8, Size = 2f, Target = "../Gate3" }, new Vector3(door[2], 0, 2.4f));
        Put(new PushBlock { Name = "Block" }, new Vector3(door[2], .02f, -3.6f));
    }

    /// <summary>A stage with a stair, the lift at its side, and a tower that only the lift reaches.</summary>
    private void Lift()
    {
        const float x = 11.2f;
        _paint.Firm = true;
        // The stage, and its stair from the front.
        _paint.Block(new Vector3(x - .8f, 0, 3.3f), new Vector3(3.2f, Stage, 5.4f), Grey * .92f, rough: .015f);
        for (int i = 0; i < 12; i++) _paint.Block(new Vector3(x - .8f, 0, -4.2f + i * .4f), new Vector3(2.6f, .2f * (i + 1), .42f), Grey * _paint.Range(.84f, 1f), rough: .008f);
        // The tower behind it.
        _paint.Block(new Vector3(x + .4f, 0, 8.4f), new Vector3(6f, Stage + Travel, 4.4f), Pale * .86f, rough: .02f, taper: .02f);
        _paint.Firm = false;
        var lift = new CounterLift
        {
            Name = "Lift", Travel = Travel, Wheels = Stage + Travel + 3.6f,
            Low = new Vector3(x + 1.9f, Stage, 5.1f), High = new Vector3(x + 1.85f, Stage + .8f, 2.4f),
        };
        Put(lift, Vector3.Zero);
        // The gallows that carry the wheels.
        Color wood = Paint("5d3f2d");
        float top = Stage + Travel + 4.4f;
        foreach (float z in new[] { .9f, 6.4f }) _paint.Beam(new Vector3(x + 3.2f, 0, z), new Vector3(x + 3.2f, top, z), .3f, .3f, wood);
        _paint.Beam(new Vector3(x + 3.2f, top, .5f), new Vector3(x + 3.2f, top, 6.8f), .34f, .34f, wood);
        foreach (float z in new[] { 2.4f, 5.1f }) _paint.Beam(new Vector3(x + 3.3f, top - .1f, z), new Vector3(x + 1.5f, top - .1f, z), .24f, .24f, wood);
        Put(new Coffer { Name = "TowerCoffer", Id = "weigh_tower", Holds = new[] { "ringcap:2" }, Arrows = 10 }, new Vector3(x - .6f, Stage + Travel, 9.4f), Mathf.Pi);
        Put(new Tablet { Name = "LiftWord", Text = "What goes down on one side comes up on the other. The platform weighs one, and you weigh three. A catch holds it until somebody steps on." }, new Vector3(x - 2f, Stage, 1.3f), Mathf.Pi / 2f);
    }

    private void Wall(Vector3 a, Vector3 b, float high)
    {
        var run = b - a;
        float length = run.Length(), yaw = Mathf.Atan2(-run.Z, run.X);
        int rows = Mathf.RoundToInt(high / .75f), n = Mathf.Max(1, Mathf.RoundToInt(length / 1.25f));
        for (int j = 0; j < rows; j++)
            for (int i = 0; i < n; i++)
                _paint.Block(a.Lerp(b, (i + .5f) / n) + Up(j * high / rows), new Vector3(length / n + .02f, high / rows + .02f, .6f), Grey * _paint.Range(.78f, 1.04f), yaw, rough: .02f);
    }

    private void Put(Node3D node, Vector3 at, float yaw = 0f)
    {
        (node.Position, node.Rotation) = (at, new Vector3(0, yaw, 0));
        AddChild(node);
    }
}
