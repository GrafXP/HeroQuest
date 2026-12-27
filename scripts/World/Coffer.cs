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
    /// <summary>True as long as somebody is there who would not like it.</summary>
    public System.Func<bool> Guard;

    public bool Open { get; private set; }
    public string Prompt => "Open";
    public Vector3 Spot => GlobalPosition;
    public float Range => 1.9f;

    private Node3D _lid;
    private enum Finish { Oak, Driftwood, Iron, Pilgrim }
    private static readonly (Mesh Box, Mesh Cover)[] Models = new (Mesh, Mesh)[4];

    public override void _Ready()
    {
        CollisionLayer = Layers.World;
        CollisionMask = 0;
        AddToGroup("noclimb");
        AddToGroup(IUsable.Group);
        var finish = Key != "" ? Finish.Pilgrim : Id switch
        {
            "coffer_WreckCoffer" or "coffer_RidgeCoffer" => Finish.Driftwood,
            "coffer_SinkCoffer" or "coffer_SummitCoffer" => Finish.Iron,
            _ => Finish.Oak,
        };
        ref var model = ref Models[(int)finish];
        if (model.Box == null) model = Build(finish);
        AddChild(new MeshInstance3D { Mesh = model.Box });
        AddChild(_lid = new Node3D { Position = new Vector3(0, .46f, -.3f) });
        _lid.AddChild(new MeshInstance3D { Mesh = model.Cover });
        VaultKit.Box(this, new Vector3(1.02f, .74f, .64f), Vector3.Up * .37f);
        Open = GameState.Done.Contains(Id);
        if (Open) _lid.Rotation = new Vector3(-1.85f, 0, 0);
    }

    /// <summary>Front is +Z. The lid is built around its hinge.</summary>
    private static (Mesh, Mesh) Build(Finish finish)
    {
        var paint = new Painter(301);
        var (wood, band) = finish switch
        {
            Finish.Pilgrim => (Paint("225258"), Paint("d59546")),
            Finish.Driftwood => (Paint("947052"), Paint("456962")),
            Finish.Iron => (Paint("6a4142"), Paint("464658")),
            _ => (Paint("914f2e"), Paint("ad7541")),
        };
        var dark = wood * .5f;
        var inside = Paint("241a18");
        var trim = finish == Finish.Pilgrim ? Gold : Paint("daa65f");
        for (int i = 0; i < 4; i++) paint.Block(new Vector3(0, .04f + i * .105f, .27f), new Vector3(.98f, .1f, .06f), wood * paint.Range(.85f, 1.1f), rough: .004f);
        for (int i = 0; i < 4; i++) paint.Block(new Vector3(0, .04f + i * .105f, -.27f), new Vector3(.98f, .1f, .06f), wood * paint.Range(.85f, 1.1f), rough: .004f);
        foreach (int side in new[] { -1, 1 })
        {
            paint.Block(new Vector3(side * .47f, .04f, 0), new Vector3(.06f, .42f, .56f), dark, rough: .004f);
            paint.Block(new Vector3(side * .34f, 0, 0), new Vector3(.09f, .47f, .64f), band * .8f, rough: .003f);
        }
        foreach (int face in new[] { -1, 1 })
        {
            foreach (float y in new[] { .01f, .41f })
                paint.Block(new(0, y, .3f * face), new(1f, .045f, .034f), dark, rough: 0);
            foreach (int side in new[] { -1, 1 })
            {
                foreach (float y in new[] { .076f, .235f, .393f })
                    paint.Shaft(new(side * .34f, y, face * .318f), new(side * .34f, y, face * .334f), .022f, .013f, trim, 7);
                paint.Block(new(.46f * side, 0, .244f * face), new(.12f, .091f, .148f), band, taper: .1f, rough: .003f);
            }
        }
        // Forged drop handles on both ends.
        foreach (int side in new[] { -1, 1 })
        {
            paint.At = new Transform3D(new Basis(Vector3.Up, side * Mathf.Pi / 2), new(.5f * side, .27f, 0));
            paint.Block(new(0, -.05f, 0), new(.27f, .10f, .04f), band, rough: 0);
            for (int i = 0; i < 8; i++)
            {
                Vector3 Bend(int k) => new(.105f * Mathf.Cos(k * Mathf.Pi / 8), -.126f * Mathf.Sin(k * Mathf.Pi / 8), .035f);
                paint.Shaft(Bend(i), Bend(i + 1), .019f, .019f, trim, 6);
            }
        }
        paint.At = Transform3D.Identity;
        paint.Block(new Vector3(0, .02f, 0), new Vector3(.94f, .05f, .52f), dark, rough: .003f);
        paint.Quad(new Vector3(-.44f, .09f, -.24f), new Vector3(.44f, .09f, -.24f), new Vector3(.44f, .09f, .24f), new Vector3(-.44f, .09f, .24f), inside);
        var plate = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        var box = paint.Bake(plate);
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
        paint.Block(new(0, -.09f, .615f), new(.115f, .19f, .05f), band, rough: 0);
        if (finish == Finish.Pilgrim)
        {
            paint.Shaft(new(0, -.055f, .622f), new(0, -.055f, .66f), .142f, .126f, dark, 8);
            paint.Shaft(new(0, -.055f, .66f), new(0, -.055f, .68f), .111f, .10f, Gold, 8);
            paint.Shaft(new(0, -.03f, .68f), new(0, -.03f, .684f), .032f, .032f, inside, 10);
            paint.Block(new(0, -.116f, .682f), new(.054f, .088f, .006f), inside, taper: .6f, rough: 0);
            paint.At = new Transform3D(Basis.Identity, new(0, .229f, .30f));
            paint.Ring(Up(.003f), .093f, .01f, Gold, 24, .15f);
            paint.Seal(Up(.004f), .082f, false);
        }
        else
        {
            paint.Block(new(0, -.06f, .638f), new(.17f, .06f, .046f), trim, rough: 0);
            paint.Shaft(new(0, .04f, .638f), new(0, .04f, .65f), .018f, .016f, trim, 8);
        }
        return (box, paint.Bake(plate));
    }

    /// <summary>Nobody opens it under water.</summary>
    public bool CanUse(PlayerController hero) => !Open && Water.LevelAt(GlobalPosition) < GlobalPosition.Y + .5f;

    public void Use(PlayerController hero)
    {
        if (Guard?.Invoke() == true)
        {
            Sfx.Play("coffer_locked", GlobalPosition + Vector3.Up * .5f);
            hero.Remark("Not while one of them is still standing.");
            return;
        }
        if (Key != "" && !Satchel.Has(Key))
        {
            Sfx.Play("coffer_locked", GlobalPosition + Vector3.Up * .5f);
            var shake = CreateTween();
            foreach (float a in new[] { -.05f, .02f, -.03f, 0f }) shake.TweenProperty(_lid, "rotation:x", a, .06f);
            hero.Remark("Locked. Somebody will have the key.", true);
            return;
        }
        Open = true;
        Sfx.Play("coffer_open", GlobalPosition + Vector3.Up * .5f);
        var tween = CreateTween();
        tween.TweenProperty(_lid, "rotation:x", -1.85f, .55f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(() => Give(hero)));
    }

    /// <summary>Only now does the coffer count as opened, so that nobody can lose what was in it.</summary>
    private void Give(PlayerController hero)
    {
        if (hero.Hearts <= 0)
        {
            Open = false;
            _lid.Rotation = Vector3.Zero;
            return;
        }
        if (Key != "") Satchel.Remove(Key);
        if (Id != "") GameState.Finish(Id);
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
