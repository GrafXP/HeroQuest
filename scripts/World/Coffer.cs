using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using static HeroQuest.World.Painter;

namespace HeroQuest.World;

/// <summary>A coffer with provisions, or with one thing that is worth holding up. Some need a key.</summary>
public partial class Coffer : StaticBody3D, IUsable
{
    /// <summary>Name of the event of opening it, so that it stays open.</summary>
    [Export] public string Id = "";
    /// <summary>What is in it. A number after a colon says how many: "bread:2".</summary>
    [Export] public string[] Holds = System.Array.Empty<string>();
    /// <summary>The key it needs, or "".</summary>
    [Export] public string Key = "";
    [Export] public int Arrows;

    public bool Open { get; private set; }
    public string Prompt => "Open";
    public Vector3 Spot => GlobalPosition;
    public float Range => 1.9f;

    private Node3D _lid;
    private static Mesh _box, _cover;

    public override void _Ready()
    {
        CollisionLayer = Layers.World;
        CollisionMask = 0;
        AddToGroup("noclimb");
        AddToGroup(IUsable.Group);
        if (_box == null) Build();
        AddChild(new MeshInstance3D { Mesh = _box });
        AddChild(_lid = new Node3D { Position = new Vector3(0, .46f, -.3f) });
        _lid.AddChild(new MeshInstance3D { Mesh = _cover });
        VaultKit.Box(this, new Vector3(1.02f, .74f, .64f), Vector3.Up * .37f);
        Open = GameState.Done.Contains(Id);
        if (Open) _lid.Rotation = new Vector3(-1.85f, 0, 0);
    }

    /// <summary>Front is +Z. The lid is built around its hinge.</summary>
    private static void Build()
    {
        var paint = new Painter(301);
        Color wood = Paint("7a5037"), dark = Paint("553726"), band = Paint("b8894a"), inside = Paint("241a18");
        for (int i = 0; i < 4; i++) paint.Block(new Vector3(0, .04f + i * .105f, .27f), new Vector3(.98f, .1f, .06f), wood * paint.Range(.85f, 1.1f), rough: .004f);
        for (int i = 0; i < 4; i++) paint.Block(new Vector3(0, .04f + i * .105f, -.27f), new Vector3(.98f, .1f, .06f), wood * paint.Range(.85f, 1.1f), rough: .004f);
        foreach (int side in new[] { -1, 1 })
        {
            paint.Block(new Vector3(side * .47f, .04f, 0), new Vector3(.06f, .42f, .56f), dark, rough: .004f);
            paint.Block(new Vector3(side * .34f, 0, 0), new Vector3(.09f, .47f, .64f), band * .8f, rough: .003f);
        }
        paint.Block(new Vector3(0, .02f, 0), new Vector3(.94f, .05f, .52f), dark, rough: .003f);
        paint.Quad(new Vector3(-.44f, .09f, -.24f), new Vector3(.44f, .09f, -.24f), new Vector3(.44f, .09f, .24f), new Vector3(-.44f, .09f, .24f), inside);
        var plate = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        _box = paint.Bake(plate);
        // The arched lid.
        for (int i = 0; i < 5; i++)
        {
            float a = Mathf.Pi * (i / 5f), b = Mathf.Pi * ((i + 1) / 5f);
            Vector3 P(float t, float x, float r) => new(x, Mathf.Sin(t) * .24f * r, .3f - Mathf.Cos(t) * .31f * r);
            foreach (var (x0, x1, r, col) in new[] { (-.49f, .49f, 1f, wood * paint.Range(.88f, 1.12f)), (-.39f, -.29f, 1.07f, band * .85f), (.29f, .39f, 1.07f, band * .85f) })
            {
                var middle = new Vector3(0, 0, .3f);
                paint.Face(P(a, x0, r), P(a, x1, r), P(b, x1, r), middle, col);
                paint.Face(P(a, x0, r), P(b, x1, r), P(b, x0, r), middle, col);
            }
            foreach (int side in new[] { -1, 1 }) paint.Face(P(a, side * .49f, 1), P(b, side * .49f, 1), new Vector3(side * .49f, 0, .3f), new Vector3(0, 0, .3f), dark);
        }
        paint.Quad(new Vector3(-.49f, 0, -.01f), new Vector3(.49f, 0, -.01f), new Vector3(.49f, 0, .61f), new Vector3(-.49f, 0, .61f), inside);
        paint.Block(new Vector3(0, -.1f, .615f), new Vector3(.17f, .2f, .05f), Gold, rough: .003f);
        paint.Block(new Vector3(0, -.05f, .643f), new Vector3(.03f, .07f, .01f), inside, rough: 0);
        _cover = paint.Bake(plate);
    }

    public bool CanUse(PlayerController hero) => !Open;

    public void Use(PlayerController hero)
    {
        if (Key != "" && !Satchel.Remove(Key))
        {
            Sfx.Play("coffer_locked", GlobalPosition + Vector3.Up * .5f);
            var shake = CreateTween();
            foreach (float a in new[] { -.05f, .02f, -.03f, 0f }) shake.TweenProperty(_lid, "rotation:x", a, .06f);
            hero.Remark("Locked. Somebody will have the key.");
            return;
        }
        Open = true;
        if (Id != "") GameState.Done.Add(Id);
        Sfx.Play("coffer_open", GlobalPosition + Vector3.Up * .5f);
        var tween = CreateTween();
        tween.TweenProperty(_lid, "rotation:x", -1.85f, .55f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(() => Give(hero)));
    }

    private void Give(PlayerController hero)
    {
        if (Arrows > 0 && hero.TakeArrows(Arrows)) Sfx.Ui("arrows");
        foreach (string entry in Holds)
        {
            var parts = entry.Split(':');
            int count = parts.Length > 1 ? int.Parse(parts[1]) : 1;
            if (!Items.Of(parts[0]).Edible) { hero.Find(parts[0]); continue; }
            Sfx.Ui("item_take");
            // What does not fit stays in front of it.
            for (int left = count - Satchel.Add(parts[0], count); left > 0; left--) Forage.Lay(GetParent(), parts[0], GlobalPosition + GlobalBasis.Z * (.75f + .2f * left) + GlobalBasis.X * (left - 1.5f) * .3f);
        }
    }
}
