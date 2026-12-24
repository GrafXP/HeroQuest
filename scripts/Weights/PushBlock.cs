using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.World;
using static HeroQuest.World.Painter;

namespace HeroQuest.Weights;

/// <summary>
/// A block that is too heavy to lift. The hero takes hold of one of its sides and pushes or pulls it, always straight
/// ahead. It grinds over low rims and falls over edges. Walking against it he only leans on it; a jump takes him up.
/// </summary>
public partial class PushBlock : CharacterBody3D, IUsable, IWeighs
{
    public static readonly StringName Group = "pushblock";
    /// <summary>The highest rim it gets over.</summary>
    private const float Rim = .2f;

    [Export] public float Size = 1.4f;
    public int Weight => 8;

    public string Prompt => "Take hold";
    public Vector3 Spot => GlobalPosition;
    public float Range => Size / 2f + .95f;
    public bool Minor => true;

    private Transform3D _home;
    private SoundLoop _grind;
    private float _moving, _fall;

    public override void _Ready()
    {
        AddToGroup(Group);
        AddToGroup(IUsable.Group);
        CollisionLayer = Layers.World;
        CollisionMask = Layers.World | Layers.Grille | Layers.Enemy;
        VaultKit.Box(this, new Vector3(Size, Size, Size), Up(Size / 2f));
        var paint = new Painter(65);
        Color stone = Paint("8a8d93");
        paint.Block(Vector3.Zero, Vector3.One * Size, stone, rough: .008f);
        for (int side = 0; side < 4; side++)
        {
            var out_ = Radial(side * Mathf.Pi / 2f);
            var along = Radial(side * Mathf.Pi / 2f + Mathf.Pi / 2f);
            paint.Shaft((out_ + along) * (Size / 2f - .06f), (out_ + along) * (Size / 2f - .06f) + Up(Size + .012f), .1f, .1f, Bronze, 6);
            foreach (float high in new[] { .14f, Size - .14f }) paint.Beam(out_ * (Size / 2f) - along * Size * .46f + Up(high), out_ * (Size / 2f) + along * Size * .46f + Up(high), .05f, .09f, stone * .62f);
            // Two worn places for the hands, and its weight in two rows of four.
            foreach (int hand in new[] { -1, 1 }) paint.Block(out_ * (Size / 2f - .015f) + along * hand * .22f + Up(1.03f), new Vector3(side % 2 == 0 ? .05f : .2f, .2f, side % 2 == 0 ? .2f : .05f), stone * .5f, rough: .004f);
            for (int i = 0; i < 8; i++)
            {
                var at = out_ * (Size / 2f) + along * (i % 4 - 1.5f) * .15f + Up(.4f + i / 4 * .15f);
                paint.Shaft(at, at + out_ * .03f, .045f, .026f, Gold, 8);
            }
        }
        var look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        AddChild(new MeshInstance3D { Mesh = paint.Bake(look) });
        _grind = SoundLoop.On(this, "stone_slide", 0f, Up(.1f), .1f);
        _grind.Pitch = _grind.PitchScale = .8f;
        _home = GlobalTransform;
    }

    /// <summary>It has lost the ground for good. Grinding along, it hops a little all the time.</summary>
    public bool Falling => _fall < -2.4f;

    /// <summary>The side the hero stands at, as a direction away from the block, or zero.</summary>
    public Vector3 SideOf(PlayerController hero)
    {
        var at = GlobalTransform.AffineInverse() * hero.GlobalPosition;
        if (Mathf.Abs(at.Y) > .35f) return Vector3.Zero;
        bool wide = Mathf.Abs(at.X) > Mathf.Abs(at.Z);
        float ahead = wide ? at.X : at.Z, aside = wide ? at.Z : at.X;
        if (Mathf.Abs(ahead) < Size / 2f || Mathf.Abs(aside) > Size * .6f) return Vector3.Zero;
        return GlobalBasis * (wide ? new Vector3(Mathf.Sign(ahead), 0, 0) : new Vector3(0, 0, Mathf.Sign(ahead)));
    }

    public bool CanUse(PlayerController hero) => IsOnFloor() && SideOf(hero) is var side && side != Vector3.Zero && hero.Facing.Dot(side) < -.35f;
    public void Use(PlayerController hero) => hero.Grip(this);

    /// <summary>One step in this direction. Returns false when something is in the way.</summary>
    public bool Shove(Vector3 step)
    {
        // Lifted a little, pushed, and set down again: that takes it over rims.
        var up = Vector3.Up * Rim;
        if (TestMove(GlobalTransform, up)) return false;
        var raised = GlobalTransform.Translated(up);
        if (TestMove(raised, step)) return false;
        Cargo.Above(GetTree(), GlobalPosition + Up(Size), Size / 2f);
        var hit = new KinematicCollision3D();
        var ahead = raised.Translated(step);
        float down = TestMove(ahead, -up * 1.25f, hit) ? hit.GetTravel().Y : -Rim;
        GlobalPosition = ahead.Origin + Vector3.Up * down;
        _moving = .1f;
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _moving = Mathf.Max(0f, _moving - dt);
        _grind.Level = _moving > 0f ? 1f : 0f;
        if (DungeonDirector.Hero(this) is not { } hero || hero.GlobalPosition.DistanceTo(GlobalPosition) > 60f) return;
        // Only down: nothing but the hero moves it sideways.
        _fall = IsOnFloor() ? 0f : Mathf.Max(_fall - 20f * dt, -18f);
        float speed = _fall;
        Velocity = new Vector3(0, Mathf.Min(_fall, -.5f), 0);
        MoveAndSlide();
        if (IsOnFloor() && speed < -3f)
        {
            Sfx.Play("stone_stop", GlobalPosition, 0f, .7f);
            Fx.Dust(GetParent(), GlobalPosition, 1.4f);
            DungeonDirector.Rumble(this, .12f, 18f);
        }
        if (GlobalPosition.Y < _home.Origin.Y - 40f) Return();
    }

    /// <summary>Back to the beginning.</summary>
    public void Return()
    {
        Cargo.Above(GetTree(), GlobalPosition + Up(Size), Size / 2f);
        GlobalTransform = _home;
        _fall = 0f;
        ResetPhysicsInterpolation();
    }
}
