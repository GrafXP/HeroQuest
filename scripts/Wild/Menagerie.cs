using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Player;
using HeroQuest.World;

namespace HeroQuest.Wild;

/// <summary>
/// The animals of the test meadow: some that live there, and a post that calls every kind of the island, one after
/// the other.
/// </summary>
public partial class Menagerie : Node3D, IUsable
{
    /// <summary>Middle of the pond, in this node's space.</summary>
    [Export] public Vector3 Pond = new(-30, 0, 31);

    private Wildlife _wild;
    private int _next;
    public Animal Called { get; private set; }

    public string Prompt => Core.Lang.T("Call   {0}", Bestiary.All[_next].Name);
    public Vector3 Spot => GlobalPosition;
    public float Range => 1.9f;
    public string NextKind => Bestiary.All[_next].Id;
    public bool CanUse(PlayerController hero) => true;

    public override void _Ready()
    {
        AddToGroup(IUsable.Group);
        AddChild(_wild = new Wildlife { Name = "Wildlife", TopLevel = true });
        AddChild(new Flutter { Name = "Flutter" });
        void Live(string id, float x, float z, int count, float y = 0f, bool family = false) =>
            _wild.Homes.Add(new Wildlife.Hold { Kind = Bestiary.Of(id), At = new Vector3(x, y, z), Count = count, Key = $"meadow_{id}{x:0}", Family = family });
        float level = World.Pond.Level;
        Live("deer", -27f, -15f, 4);
        Live("hare", 12f, -9f, 2);
        Live("hare", -16f, 3f, 1);
        Live("finch", 8f, 6f, 7);
        Live("finch", -20f, 18f, 6);
        Live("hedgehog", 31f, 14f, 1);
        Live("duck", Pond.X + 4.6f, Pond.Z - 1f, 5, level, true);
        Live("frog", Pond.X + 9.6f, Pond.Z - 10.2f, 3);
        Live("trout", Pond.X - 1f, Pond.Z + 6f, 5, level - .7f);
        Build();
    }

    /// <summary>A post with a horn, and the shapes of animals carved into it.</summary>
    private void Build()
    {
        var paint = new Painter(88) { Firm = true };
        Color wood = Painter.Paint("6b4a35"), bronze = Painter.Bronze;
        paint.Shaft(Painter.Up(-.3f), Painter.Up(1.5f), .15f, .12f, wood, 8);
        paint.Firm = false;
        paint.Shaft(Painter.Up(1.42f), Painter.Up(1.56f), .2f, .2f, wood * .7f, 8);
        for (int i = 0; i < 4; i++) paint.Ring(Painter.Up(.5f + i * .22f), .15f, .02f, bronze, 12);
        for (int i = 0; i < 7; i++)
        {
            float a = i * .32f - .9f, b = a + .32f, r = .035f + .014f * i;
            paint.Shaft(new Vector3(Mathf.Sin(a) * .26f, 1.86f - Mathf.Cos(a) * .22f, 0), new Vector3(Mathf.Sin(b) * .26f, 1.86f - Mathf.Cos(b) * .22f, 0), r, r + .014f, Painter.Paint(i % 3 == 2 ? "c78438" : "e2d3b0"), 9);
        }
        var look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        look.SetShaderParameter("weathered", true);
        AddChild(new MeshInstance3D { Mesh = paint.Bake(look) });
        var body = new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0 };
        body.AddToGroup("noclimb");
        body.AddChild(new CollisionShape3D { Shape = paint.TakeBody() });
        AddChild(body);
    }

    public void Use(PlayerController hero)
    {
        if (Called != null && IsInstanceValid(Called)) Called.QueueFree();
        var kind = Bestiary.All[_next];
        _next = (_next + 1) % Bestiary.All.Length;
        Sfx.Play("stag_roar", GlobalPosition + Vector3.Up * 1.8f, -8f, 1.7f);
        Called = _wild.Call(kind.Id, Place(kind));
        if (Called != null) Called.Rotation = Vector3.Zero;
        hero.Remark(kind.Temper == Temper.Fierce ? Core.Lang.T("{0}. Careful.", kind.Name) : kind.Name + ".");
    }

    private Vector3 Place(Species kind)
    {
        if (kind.Realm == Realm.Water || kind.Is(Ways.Floats)) return Pond + new Vector3(4.5f, World.Pond.Level - (kind.Realm == Realm.Water ? .8f : 0f), 4f);
        if (kind.Is(Ways.Shore) || kind.Is(Ways.Wades)) return Pond + new Vector3(9.2f, kind.Is(Ways.Wades) ? -.5f : 0f, kind.Is(Ways.Wades) ? -6.4f : -10.2f);
        // On open grass, away from the water.
        for (int i = 0; i < 30; i++)
        {
            var at = GlobalPosition + new Vector3(8f + 6f * GD.Randf(), 0, -9f + 8f * GD.Randf());
            if (Wildlife.Suits(this, Bestiary.Of("finch"), at, out var spot) && Mathf.Abs(spot.Y) < .1f) return spot + Vector3.Up * .05f;
        }
        return GlobalPosition + new Vector3(7f, .05f, -6f);
    }
}
