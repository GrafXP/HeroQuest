using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.World.Island;

/// <summary>
/// The stone lid at the bottom of the Sink. Five chains hold it. Once they have fallen it sinks with whoever
/// stands on the eye in its middle, down to the door, and comes up again the same way.
/// </summary>
public partial class GreatSeal : Node3D, IMechanism
{
    public const float Radius = 9.6f;
    private const float Eye = 1.75f;

    public float Travel = 16f, Seconds = 9f;
    public Mesh Stone;
    /// <summary>In the order of the wardens, around this node.</summary>
    public readonly Mesh[] Chains = new Mesh[5];
    public readonly MeshInstance3D[] Eyes = new MeshInstance3D[5];

    /// <summary>No chain holds it any more.</summary>
    public bool Loose { get; private set; }
    public bool Moving { get; private set; }
    /// <summary>0 on the floor of the Sink, 1 in front of the door.</summary>
    public float Place { get; private set; }

    private readonly MeshInstance3D[] _chains = new MeshInstance3D[5];
    private AnimatableBody3D _stone;
    private ShaderMaterial _eye;
    private SoundLoop _grind;
    private float _time, _wait, _from, _glow, _alone;
    private bool _down, _left = true;

    public override void _Ready()
    {
        _stone = new AnimatableBody3D { Name = "Stone", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = true };
        _stone.AddToGroup("noclimb");
        _stone.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = Radius, Height = 1.58f }, Position = Vector3.Down * .51f });
        _stone.AddChild(new MeshInstance3D { Mesh = Stone });
        // The pupil: a slit of light.
        _eye = VaultKit.Pigment(TheSink.Signs[4], .3f);
        _stone.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 1.45f, Height = .1f, RadialSegments = 24, Rings = 3, Material = _eye }, Position = Vector3.Up * .31f, Scale = new Vector3(1, 1, .24f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        AddChild(_stone);
        _grind = SoundLoop.On(this, "clockwork", 0f, Vector3.Up, .6f);
        _grind.Pitch = _grind.PitchScale = .6f;
        Loose = GameState.Done.Contains(SealRow.Id);
        for (int i = 0; i < 5; i++)
        {
            if (Eyes[i] != null) Eyes[i].Visible = !Loose;
            if (!Loose) AddChild(_chains[i] = new MeshInstance3D { Name = $"Chain{i + 1}", Mesh = Chains[i], VisibilityRangeEnd = 700f });
        }
        _glow = Loose ? 1f : 0f;
    }

    /// <summary>The seals are broken: one warden after the other lets go.</summary>
    public void Set(bool on)
    {
        if (!on || Loose) return;
        Loose = true;
        for (int i = 0; i < 5; i++)
        {
            var (chain, eye) = (_chains[i], Eyes[i]);
            var fall = CreateTween();
            fall.TweenInterval(.7f * i + .05f);
            fall.TweenCallback(Callable.From(() =>
            {
                if (eye != null) eye.Visible = false;
                Sfx.Play("bridge_fall", GlobalPosition + Vector3.Up * 40f, 3f, .7f);
                DungeonDirector.Rumble(this, .12f, 160f);
            }));
            fall.TweenProperty(chain, "position:y", -72f, 2.6f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            fall.Parallel().TweenProperty(chain, "rotation:y", i % 2 == 0 ? .3f : -.3f, 2.6f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            fall.TweenCallback(Callable.From(() =>
            {
                Sfx.Play("slam", GlobalPosition, 0f, .6f);
                DungeonDirector.Rumble(this, .2f, 120f);
                chain.QueueFree();
            }));
        }
        var word = CreateTween();
        word.TweenInterval(6.2f);
        word.TweenCallback(Callable.From(() => DungeonDirector.Hud(this)?.Whisper("Far below, stone moves on stone. Nothing holds it any more.")));
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _glow = Mathf.MoveToward(_glow, Loose ? 1f : 0f, dt * .3f);
        _eye.SetShaderParameter("glow", .25f + _glow * (1.9f + .7f * Mathf.Sin(Time.GetTicksMsec() * .0016f)));
        if (!Loose || DungeonDirector.Hero(this) is not { } hero) return;
        var at = _stone.ToLocal(hero.GlobalPosition);
        float off = new Vector2(at.X, at.Z).Length();
        if (!Moving)
        {
            bool aboard = off < Eye && at.Y is > 0f and < 1.6f && hero.IsOnFloor() && hero.Current != PlayerController.State.Dead;
            // Arriving does not send it straight back: the hero has to leave the eye first.
            if (!aboard) (_left, _wait) = (true, 0f);
            else if (_left && (_wait += dt) > 1f)
            {
                _left = false;
                Go(Place < .5f);
            }
            // Left alone at the bottom, it returns to its place.
            bool gone = Place > .5f && (off > Radius + 3f || at.Y > Travel - 1f);
            _alone = gone ? _alone + dt : 0f;
            if (_alone > 4f) Go(false);
            return;
        }
        // Nobody gets crushed.
        if (!_down && off < Radius + .3f && at.Y < -.4f) { _grind.Level = 0f; return; }
        _grind.Level = 1f;
        _time += dt;
        float t = Mathf.Min(1f, _time / Seconds);
        Place = Mathf.Lerp(_from, _down ? 1f : 0f, t * t * (3f - 2f * t));
        _stone.Position = Vector3.Down * Travel * Place;
        if (t < 1f) return;
        Moving = false;
        _grind.Level = 0f;
        Sfx.Play("stone_stop", _stone.GlobalPosition, 2f, .7f);
        DungeonDirector.Rumble(this, .12f, 40f);
    }

    private void Go(bool down)
    {
        (Moving, _down, _time, _from, _alone) = (true, down, 0f, Place, 0f);
        Sfx.Play("vane_turn", _stone.GlobalPosition, 2f, .6f);
        DungeonDirector.Rumble(this, .1f, 40f);
    }
}
