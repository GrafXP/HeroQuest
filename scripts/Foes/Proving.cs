using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Player;
using HeroQuest.World;

namespace HeroQuest.Foes;

/// <summary>A post in the test meadow that calls every enemy of the island, one after the other. The tests use it as well.</summary>
public partial class Proving : Node3D, IUsable
{
    /// <summary>Where they appear, in this node's space.</summary>
    [Export] public Vector3 Ring = new(2f, 0, -13f);

    private int _next;
    public Foe Called { get; private set; }

    public string Prompt => Core.Lang.T("Call   {0}", Horde.All[_next].Name);
    public Vector3 Spot => GlobalPosition;
    public float Range => 1.9f;
    public string NextKind => Horde.All[_next].Id;
    public int Count => Horde.All.Length;
    public bool CanUse(PlayerController hero) => true;

    public override void _Ready()
    {
        AddToGroup(IUsable.Group);
        var paint = new Painter(89) { Firm = true };
        Color wood = Painter.Paint("4a3338"), iron = Painter.Paint("8b8f98");
        paint.Shaft(Painter.Up(-.3f), Painter.Up(1.7f), .15f, .12f, wood, 8);
        paint.Firm = false;
        // A gong of dented shields on a post.
        foreach (float side in new[] { -1f, 1f })
        {
            paint.Shaft(new Vector3(0, 1.62f, 0), new Vector3(side * .62f, 1.72f, 0), .05f, .04f, wood, 6);
            paint.Shaft(new Vector3(side * .5f, 1.68f, 0), new Vector3(side * .5f, 1.42f, 0), .012f, .012f, iron * .6f, 5);
            paint.Shaft(new Vector3(side * .5f, 1.18f, -.03f), new Vector3(side * .5f, 1.18f, .03f), .27f, .25f, iron, 14);
            paint.Shaft(new Vector3(side * .5f, 1.18f, .03f), new Vector3(side * .5f, 1.18f, .09f), .09f, .05f, Painter.Bronze, 10);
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
        foreach (var foe in Foe.All.ToArray()) if (!foe.Fallen && foe.GetParent() == GetParent()) foe.Leave();
        var kind = Horde.All[_next];
        _next = (_next + 1) % Horde.All.Length;
        Sfx.Play("gong_great", GlobalPosition + Vector3.Up * 1.3f, -8f, 1.4f);
        var middle = ToGlobal(Ring);
        // Hordes come as hordes.
        int count = kind.Way is Way.Swarm ? 5 : kind.Way is Way.Pack ? 3 : 1;
        for (int i = 0; i < count; i++)
            Called = Call(kind.Id, middle + new Vector3((i - (count - 1) / 2f) * 1.8f, 0, i % 2 * 1.6f), GlobalRotation.Y + Mathf.Pi, 9000 + _next);
        hero.Remark(kind.Name + ".");
    }

    /// <summary>One of this kind, here.</summary>
    public Foe Call(string id, Vector3 at, float yaw, int band)
    {
        var ground = Night.NightWatch.Surface(this, at + Vector3.Up, out var spot, out _) ? spot : at;
        return Foe.Put(GetParent(), id, ground + Vector3.Up * .05f, yaw, band);
    }

    // For the tests, which see neither Horde nor HitInfo.
    public string IdOf(int index) => Horde.All[index].Id;
    public string TitleOf(int index) => Horde.All[index].Title;
    public string[] Faults()
    {
        var wrong = Horde.Check();
        foreach (var kind in Horde.All)
        {
            var guise = new Guise(kind, 1f);
            foreach (var blow in kind.Blows) if (!guise.Has(blow.Clip)) wrong.Add($"{kind.Id} has no clip {blow.Clip}");
            foreach (string clip in new[] { "Idle", "Hit", "Death" }) if (!guise.Has(clip)) wrong.Add($"{kind.Id} has no clip {clip}");
            guise.Root.Free();
        }
        return wrong.ToArray();
    }

    /// <summary>All the lines of the verse it would say at this distance, unhurt.</summary>
    public string[] LinesAt(string id, float far)
    {
        foreach (var verse in Horde.Of(id).Verses) if (verse.Below >= 1f && far >= verse.Near && far <= verse.Far) return verse.Lines;
        return System.Array.Empty<string>();
    }

    public float ReachOf(string id) => Horde.Of(id).Verses.Length == 0 ? 0f : System.Linq.Enumerable.Max(Horde.Of(id).Verses, v => v.Far);
    public string WayOf(string id) => Horde.Of(id).Way.ToString();

    /// <summary>A blow from somewhere, seen from the front of the foe: 0 in its face, 180 in its back. how: blade, axe, arrow, stone or jar.</summary>
    public bool Strike(Foe foe, string how, int damage, float degrees)
    {
        var from = foe.Facing.Rotated(Vector3.Up, Mathf.DegToRad(degrees));
        return foe.TakeHit(new HitInfo
        {
            Source = DungeonHero, Origin = foe.GlobalPosition + from * 1.6f, Direction = -from, Damage = damage, Knockback = 4f, Heavy = damage > 1, Point = foe.LockPoint + from * .4f,
            Ranged = how is "arrow" or "stone" or "jar", Weapon = how switch { "blade" => WeaponId.Sword, "axe" => WeaponId.Axe, "arrow" => WeaponId.Bow, _ => null },
        });
    }
    /// <summary>The same against one part of a giant.</summary>
    public bool StrikePart(Foe foe, string bone, string how, int damage)
    {
        foreach (var node in foe.GetChildren())
            if (node is Titan.Part part && part.Bone == bone)
                return part.TakeHit(new HitInfo { Source = DungeonHero, Origin = part.GlobalPosition + Vector3.Back * 2f, Direction = Vector3.Forward, Damage = damage, Point = part.GlobalPosition, Ranged = how == "arrow", Weapon = how == "arrow" ? WeaponId.Bow : WeaponId.Sword });
        return false;
    }
    private PlayerController DungeonHero => Dungeon.DungeonDirector.Hero(this);
}
