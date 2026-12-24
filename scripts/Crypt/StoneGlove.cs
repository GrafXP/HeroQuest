using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Crypt;

/// <summary>
/// A fist of stone that comes up out of the ground and holds on to something. As long as roots are wound around it no
/// blade gets through; bare, it takes two blows of the greatsword.
/// </summary>
public partial class StoneGlove : StaticBody3D, IHittable, INamed
{
    public string Label => "Stone Hand";
    /// <summary>The roots around it.</summary>
    public RootWrap Wrap;
    public float Size = 1f;
    /// <summary>What it needs, in the damage of a greatsword.</summary>
    public float Left = 4f;
    /// <summary>It only breaks while this says so.</summary>
    public Func<bool> When;
    /// <summary>The way in which its links of chain lead, in its own frame.</summary>
    public Vector3 Chain = Vector3.Zero;
    public bool Broken { get; private set; }
    public event Action Shattered;
    public event Action Struck;
    private Node3D _hand;
    private float _shake, _full;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask) = (Layers.World | Layers.Hittable, 0);
        AddToGroup("noclimb");
        AddToGroup("hittable");
        _full = Left;
        AddChild(_hand = new Node3D { Scale = Vector3.One * Size });
        var paint = new Painter(741);
        Color stone = Paint("bdb39a"), dark = Paint("6b6454"), red = Paint("a93a2d");
        // A cuff with a red hem, a wrist, a palm, and fingers that close towards +Z.
        paint.Shaft(-Up(.3f), Up(.5f), .72f, .6f, stone * .82f, 12);
        paint.Shaft(Up(.42f), Up(.6f), .7f, .68f, red, 12);
        paint.Shaft(Up(.56f), Up(.98f), .42f, .46f, stone * .9f, 10);
        paint.Block(Up(.9f), new Vector3(1.24f, 1.02f, .56f), stone, rough: .03f, taper: -.06f);
        for (int i = 0; i < 4; i++)
        {
            float x = -.47f + i * .315f, y = 1.86f + .06f * Sin(i * 1.05f + .5f);
            Vector3 a = new(x, y, -.06f), b = new(x, y + .1f, .34f), c = new(x * .96f, y - .34f, .56f), d = new(x * .92f, y - .52f, .3f);
            foreach (var (p, q, r) in new[] { (a, b, .165f), (b, c, .155f), (c, d, .14f) }) { paint.Shaft(p, q, r, r * .96f, stone * paint.Range(.86f, 1.02f), 8); paint.Boulder(q, r * 1.06f, stone * .96f, 1f, 0f, 2, 7, true); }
        }
        // The thumb lies over them.
        Vector3 t0 = new(.66f, 1.2f, .1f), t1 = new(.62f, 1.5f, .52f), t2 = new(.18f, 1.52f, .72f);
        foreach (var (p, q) in new[] { (t0, t1), (t1, t2) }) { paint.Shaft(p, q, .17f, .15f, stone * .94f, 8); paint.Boulder(q, .17f, stone, 1f, 0f, 2, 7, true); }
        // Cracks between the plates.
        for (int i = 0; i < 6; i++) { var p = new Vector3(-.5f + i * .2f, 1f + .12f * (i % 3), .3f); paint.Beam(p, p + new Vector3(.12f, .3f, .0f), .03f, .02f, dark); }
        if (Chain != Vector3.Zero)
        {
            var way = Chain;
            int n = Max(2, RoundToInt(way.Length() / .42f));
            for (int i = 0; i < n; i++)
            {
                var at = new Vector3(0, 1.36f, .3f) + way * (i / (float)n) - Up(.9f * Sin(i / (float)n * Pi * .5f));
                var u = way.Normalized() * .19f;
                var v = (i % 2 == 0 ? Vector3.Up : u.Cross(Vector3.Up).Normalized()) * .1f;
                foreach (int s in new[] { -1, 1 }) { paint.Shaft(at - u + v * s, at + u + v * s, .035f, .035f, dark, 5); paint.Shaft(at + u * s - v, at + u * s + v, .035f, .035f, dark, 5); }
            }
        }
        _hand.AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided });
        VaultKit.Cylinder(this, .8f * Size, 2.2f * Size);
    }

    /// <summary>Whole again, for another attempt.</summary>
    public void Mend()
    {
        (Broken, Left) = (false, _full);
        _hand.Visible = true;
        CollisionLayer = Layers.World | Layers.Hittable;
    }

    /// <summary>Gone long ago.</summary>
    public void Remove()
    {
        Broken = true;
        _hand.Visible = false;
        CollisionLayer = 0;
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (Broken) return false;
        var at = GlobalPosition + Up(1.4f * Size);
        if (Wrap is { Bare: false } || When?.Invoke() == false)
        {
            Sfx.Play("straw_hit", at, -2f, .7f);
            DungeonDirector.Hud(this)?.Whisper("Roots lie around the stone, one over the other. No blade gets through as long as it is dark up here.");
            return false;
        }
        if (hit.Weapon != WeaponId.Greatsword)
        {
            Sfx.Play("arrow_stone", at);
            Fx.Sparks(GetParent(), at, false);
            DungeonDirector.Hud(this)?.Whisper("A shell of stone. It wants a heavier blow.");
            return false;
        }
        Left -= hit.Damage;
        _shake = 1f;
        Fx.Dust(GetParent(), at, 1.3f);
        VaultKit.Shatter(GetParent(), at, new Color("c9bd9c"), 24, 5f);
        DungeonDirector.Rumble(this, .22f, 20f);
        Struck?.Invoke();
        if (Left > 0f) { Sfx.Play("wall_break", at, -4f, 1.3f); return true; }
        Remove();
        Sfx.Play("glove_break", at);
        for (int i = 0; i < 4; i++) VaultKit.Shatter(GetParent(), GlobalPosition + Up((.3f + .5f * i) * Size), new Color(i % 2 == 0 ? "c9bd9c" : "a93a2d"), 20, 6f);
        Shattered?.Invoke();
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_shake <= 0f) return;
        _shake = Max(0f, _shake - (float)delta * 3f);
        _hand.Position = new Vector3(.07f * Sin(_shake * 40f), 0, .05f * Sin(_shake * 31f)) * _shake;
    }
}
