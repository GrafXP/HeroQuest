using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Lighthouse;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Crypt;

/// <summary>Roots that hold something from above. The node is where they grip; they grow down from the ceiling.</summary>
public partial class RootBearer : RootWork
{
    public float High = 5f, Half = 1.5f;
    protected override float Stump => .06f;

    protected override void Weave()
    {
        foreach (int s in new[] { -1, 1 })
        {
            for (int i = 0; i < 7; i++)
            {
                float a = i * Tau / 7f, r = Rng.Range(.09f, .15f);
                var foot = new Vector3(s * Half * .9f, High, 0) + Radial(a) * .55f;
                var line = new Vector3[13];
                for (int k = 0; k <= 9; k++) { float t = k / 9f, b = a + t * 3.4f * s; line[k] = new Vector3(s * Half * .9f, High * (1f - t) + .1f, 0) + Radial(b) * Lerp(.5f, .2f, Sin(t * Pi * .8f)); }
                // At the end they close around the edge of the stone.
                var edge = new Vector3(s * Half * .9f + Cos(a) * .5f, 0, Sin(a) * 1.3f);
                (line[10], line[11], line[12]) = (edge + Up(.05f), edge * new Vector3(1.05f, 1f, 1.04f) - Up(.35f), edge * new Vector3(.95f, 1f, 1f) - Up(.85f));
                line[0] = foot;
                Strand(line, t => r * (1f - .5f * t), i % 3 == 0 ? Pink : Pale, Tip, 0f, Rng.Range(.84f, 1f));
            }
        }
        // A thin one leads from the bud to the ceiling.
        var bud = BudAt - BudLooks.Normalized() * .4f;
        Strand(Curve(8, new Vector3(BudAt.X * .5f, High, BudAt.Z * .5f), new Vector3(BudAt.X * .8f, High - .5f, BudAt.Z * .8f), bud + Up(.7f), bud), t => .08f, Pale, Pink, 0f, .02f);
    }

    protected override void Pose() { }
}

/// <summary>
/// A stone casket that hangs in living roots over a pit. When they let go it falls onto its stop, and teeth hold it there
/// for good: its lid is a step now. The node lies in the middle of the lid as it lies in the end.
/// </summary>
public partial class Casket : AnimatableBody3D
{
    public float Hang = 5.5f, Long = 3.4f, Wide = 2.4f, Deep = 2.2f;
    public RootBearer Bearer;
    public bool Down { get; private set; }
    public bool StartDown;
    public event Action Fallen;
    private Vector3 _rest;
    private float _speed, _place = 1f;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask, SyncToPhysics) = (Combat.Layers.World, 0, false);
        AddToGroup("noclimb");
        _rest = Position;
        var paint = new Painter(731);
        Color stone = Paint("c4b999"), dark = Paint("545347");
        paint.Block(-Up(Deep), new Vector3(Long - .3f, Deep - .34f, Wide - .3f), stone * .86f, rough: .015f);
        paint.Block(-Up(.36f), new Vector3(Long, .35f, Wide), stone, rough: .01f);
        paint.Block(-Up(Deep), new Vector3(Long - .1f, .3f, Wide - .1f), dark, rough: .015f);
        // Panels with arches on its sides, and a sword down the middle of the lid.
        foreach (int s in new[] { -1, 1 })
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * (Long - .5f) / 4f;
                paint.Block(new Vector3(x, -Deep + .42f, s * (Wide / 2f - .15f)), new Vector3(.52f, 1.05f, .06f), dark, rough: 0f);
                paint.Shaft(new Vector3(x, -Deep + 1.47f, s * (Wide / 2f - .18f)), new Vector3(x, -Deep + 1.47f, s * (Wide / 2f - .12f)), .26f, .26f, dark, 12);
            }
        paint.Beam(new Vector3(-Long * .36f, .012f, 0), new Vector3(Long * .36f, .012f, 0), .16f, .03f, dark);
        paint.Beam(new Vector3(-Long * .2f, .012f, -.4f), new Vector3(-Long * .2f, .012f, .4f), .14f, .03f, dark);
        foreach (int s in new[] { -1, 1 }) paint.Beam(new Vector3(-Long / 2f + .1f, .006f, s * (Wide / 2f - .12f)), new Vector3(Long / 2f - .1f, .006f, s * (Wide / 2f - .12f)), .07f, .02f, Bronze);
        AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided });
        AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Long, Deep, Wide) }, Position = -Up(Deep / 2f) });
        if (StartDown) (Down, _place) = (true, 0f);
        Position = _rest + Up(Hang * _place);
    }

    /// <summary>Nobody stands where it comes down.</summary>
    private bool Clear()
    {
        if (DungeonDirector.Hero(this) is not { } hero) return true;
        var at = hero.GlobalPosition - (GlobalPosition - Up(Hang * _place));
        return Abs(at.X) > Long / 2f + .5f || Abs(at.Z) > Wide / 2f + .5f || at.Y > Hang || at.Y < -Deep - 2.4f;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_place <= 0f) return;
        if (!Down)
        {
            if (Bearer == null || Bearer.Place > .3f || !Clear()) return;
            Down = true;
            Sfx.Play("stone_slide", GlobalPosition, 2f, .8f);
        }
        _speed = Min(9f, _speed + 14f * (float)delta);
        _place = Max(0f, _place - _speed * (float)delta / Hang);
        Position = _rest + Up(Hang * _place);
        if (_place > 0f) return;
        Sfx.Play("casket_fall", GlobalPosition);
        DungeonDirector.Rumble(this, .26f, 34f);
        foreach (int s in new[] { -1, 1 }) Fx.Dust(GetParent(), GlobalPosition + new Vector3(s * 1.2f, -Deep, 0), 2f);
        Fallen?.Invoke();
    }
}
