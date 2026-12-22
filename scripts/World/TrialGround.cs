using Godot;
using HeroQuest.Dungeon;
using HeroQuest.World.Island;
using static HeroQuest.World.Painter;

namespace HeroQuest.World;

/// <summary>
/// The yard in the test meadow where mechanics are tried before they go into the island. So far: the hours, resting
/// at a fire, the torch with things that burn, and the monsters of the night.
/// </summary>
public partial class TrialGround : Node3D
{
    private readonly Painter _paint = new(909);

    public override void _Ready()
    {
        Color grey = Paint("a49f90"), wood = Paint("644032");
        // Pavement in the middle, the camp on it.
        _paint.Shaft(Up(-.3f), Up(.05f), 5.2f, 5.1f, grey, 28);
        _paint.Ring(Up(.06f), 4.7f, .22f, Bronze, 48, .2f);
        for (int i = 0; i < 9; i++) _paint.Boulder(Radial(i * Mathf.Tau / 9f) * .82f + Up(.08f), .22f, Paint("77797a"), .8f, .1f, 2, 6);
        for (int i = 0; i < 3; i++)
        {
            var d = Radial(i * Mathf.Pi / 3f + .3f) * .62f;
            _paint.Shaft(-d + Up(.12f), d + Up(.28f), .09f, .08f, Paint("4b3a2f"), 6);
        }
        _paint.Firm = true;
        foreach (float a in new[] { .4f, 2.5f, 4.6f })
        {
            var p = Radial(a) * 2.6f;
            var along = Radial(a + Mathf.Pi / 2f) * .9f;
            _paint.Shaft(p - along + Up(.26f), p + along + Up(.26f), .24f, .22f, wood, 8);
        }
        _paint.Firm = false;
        Put(new Campfire { Name = "Camp", Camp = true }, new Vector3(0, .05f, 0));
        Put(new Sundial { Name = "Sundial" }, new Vector3(-4.2f, .02f, 5.6f));

        // Three cold braziers in front of a gate: a torch lights them, and then it opens.
        var latch = new Latch { Name = "Latch", Needs = 3, Target = "../Gate" };
        AddChild(new Gate { Name = "Gate", Position = new Vector3(8.6f, 0, -3.5f), Rotation = new Vector3(0, -Mathf.Pi / 2f, 0) });
        AddChild(latch);
        for (int i = 0; i < 3; i++)
        {
            var pot = new VaultProp { Name = $"Brazier{i + 1}", Prop = "Brazier", Cold = true };
            pot.Lit += () => latch.Set(true);
            Put(pot, new Vector3(6.4f, 0, -6.4f + i * 2.9f));
        }
        _paint.Firm = true;
        foreach (int side in new[] { -1, 1 }) Wall(new Vector3(8.6f, 0, -3.5f + side * 1.55f), new Vector3(8.6f, 0, -3.5f + side * 3.9f), 4.3f, grey);
        Wall(new Vector3(8.6f, 0, -7.4f), new Vector3(12.4f, 0, -7.4f), 3f, grey);
        Wall(new Vector3(8.6f, 0, .4f), new Vector3(12.4f, 0, .4f), 3f, grey);
        Wall(new Vector3(12.4f, 0, -7.4f), new Vector3(12.4f, 0, .4f), 3f, grey);
        _paint.Beam(new Vector3(8.6f, 4.35f, -7.4f), new Vector3(8.6f, 4.35f, .4f), .8f, .4f, Paint("cfc7ae"));
        // A second yard, closed by thorns.
        Wall(new Vector3(-3.4f, 0, -8.6f), new Vector3(-3.4f, 0, -12.2f), 2.6f, grey);
        Wall(new Vector3(.6f, 0, -8.6f), new Vector3(.6f, 0, -12.2f), 2.6f, grey);
        Wall(new Vector3(-3.4f, 0, -12.2f), new Vector3(.6f, 0, -12.2f), 2.6f, grey);
        _paint.Firm = false;
        Put(new Bramble { Name = "Thorns", Width = 3.5f }, new Vector3(-1.4f, 0, -8.6f));
        Put(new Urn(), new Vector3(-1.4f, 0, -11f));
        Put(new Urn(), new Vector3(10.6f, 0, -5.4f));
        Put(new Urn(), new Vector3(10.6f, 0, -1.6f));
        Put(new ArrowRack { Fills = 30 }, new Vector3(4.4f, .02f, 5.2f));
        Put(new Tablet { Name = "Word", Text = "Turn the dial, and the hours pass. B takes out the torch, and blocking stretches it out. What comes at night does not like fire." }, new Vector3(-6.6f, 0, 1.4f), -Mathf.Pi / 2f);

        // Provisions, a locked coffer, and its key behind the thorns.
        int n = 0;
        foreach (string id in new[] { "apple", "berries", "bread", "honey", "sunwort", "ringcap", "nightbulb", "fish" })
        {
            var at = Radial(2.05f + n * .16f) * 6.4f;
            Put(new Forage { Name = "Sample_" + id, Id = id }, at);
            n++;
        }
        Put(new Keepsake { Name = "YardKey", Id = "yard_key", Lift = .3f }, new Vector3(-2.4f, 0, -10.6f));
        Put(new Coffer { Name = "YardCoffer", Id = "yard_coffer", Key = "yard_key", Holds = new[] { "bread:2", "pocket" } }, new Vector3(-1.2f, 0, 6.6f), Mathf.Pi);

        var stone = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        stone.SetShaderParameter("weathered", true);
        AddChild(new MeshInstance3D { Name = "Yard", Mesh = _paint.Bake(stone), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided });
        var body = new StaticBody3D { Name = "YardBody", CollisionLayer = Combat.Layers.World, CollisionMask = 0 };
        body.AddChild(new CollisionShape3D { Shape = _paint.TakeBody() });
        AddChild(body);
    }

    private void Wall(Vector3 a, Vector3 b, float high, Color stone)
    {
        var run = b - a;
        float length = run.Length(), yaw = Mathf.Atan2(-run.Z, run.X);
        int rows = Mathf.RoundToInt(high / .75f), n = Mathf.Max(1, Mathf.RoundToInt(length / 1.25f));
        for (int j = 0; j < rows; j++)
            for (int i = 0; i < n; i++)
                _paint.Block(a.Lerp(b, (i + .5f) / n) + Up(j * high / rows), new Vector3(length / n + .02f, high / rows + .02f, .6f), stone * _paint.Range(.78f, 1.04f), yaw, rough: .02f);
    }

    private void Put(Node3D node, Vector3 at, float yaw = 0f)
    {
        (node.Position, node.Rotation) = (at, new Vector3(0, yaw, 0));
        AddChild(node);
    }
}
