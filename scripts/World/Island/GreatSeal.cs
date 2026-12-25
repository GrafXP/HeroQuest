using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.World.Island;

/// <summary>
/// The stone lid at the bottom of the Sink. Every warden holds it with a chain. Whoever has been relieved in his dungeon
/// lets go: when the hero steps out onto the island, that chain falls and the eye of that warden goes out. The five
/// seals on the pier are the last hold. When they break, whatever still hangs falls too, and the lid sinks with whoever
/// stands on the eye in its middle, down to the door, and comes up again the same way.
/// </summary
public partial class GreatSeal : Node3D, IMechanism
{
    public const float Radius = 9.6f;
    /// <summary>What relieves each warden, in their order.</summary>
    public static readonly string[] Stories = { Monastery.Monastery.Story, Lighthouse.Lighthouse.Story, Mill.DrownedMill.Story, Crypt.OvergrownCrypt.Story, ForgePeaks.Story };
    // [texts]
    private static readonly string[] Heard =
    {
        "Far away, in the middle of the land, a chain falls. It takes a long time to arrive.",
        "The second chain. On the rim of the Sink another eye has gone out.",
        "The third chain. From here it sounds as if somebody had let out a breath.",
        "The fourth chain. The ground answers, and that is not an echo.",
        "The last chain. Now only the five seals on the pier still hold the stone.",
    };
    // [/texts]
    private const float Eye = 1.75f;

    public float Travel = 16f, Seconds = 9f;
    public Mesh Stone;
    /// <summary>In the order of the wardens, around this node.</summary>
    public readonly Mesh[] Chains = new Mesh[5];
    public readonly MeshInstance3D[] Eyes = new MeshInstance3D[5];
    /// <summary>The end that lies on the ground before a warden, and what is there instead once it has gone: a groove up here, a heap down there.</summary>
    public readonly Node3D[] Feet = new Node3D[5], Traces = new Node3D[5];
    /// <summary>What can be felt of the chains near the ground.</summary>
    public readonly StaticBody3D[] Holds = new StaticBody3D[5];

    /// <summary>No chain holds it any more.</summary>
    public bool Loose { get; private set; }
    /// <summary>How many chains still hang.</summary>
    public int Holding { get; private set; }
    public bool Moving { get; private set; }
    /// <summary>0 on the floor of the Sink, 1 in front of the door.</summary>
    public float Place { get; private set; }

    private readonly MeshInstance3D[] _chains = new MeshInstance3D[5];
    private readonly bool[] _falling = new bool[5];
    private float _since;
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
            bool holds = !Loose && !GameState.Done.Contains(Gone(i));
            Eyes[i].Visible = holds;
            if (Feet[i] != null) Feet[i].Visible = holds;
            Ground(i, holds);
            if (Traces[i] != null) Traces[i].Visible = !holds;
            if (!holds) continue;
            Holding++;
            AddChild(_chains[i] = new MeshInstance3D { Name = $"Chain{i + 1}", Mesh = Chains[i], VisibilityRangeEnd = 700f });
        }
        _glow = Loose ? 1f : 0f;
    }

    private static string Gone(int i) => $"chain_{i + 1}";

    /// <summary>The end on the ground can be stepped on as long as it lies there, and so can the chain where it touches a ledge or the stone.</summary>
    private void Ground(int i, bool there)
    {
        Holds[i]?.SetDeferred(CollisionObject3D.PropertyName.CollisionLayer, there ? Layers.World : 0u);
        if (Feet[i]?.GetParent().GetNodeOrNull<StaticBody3D>($"{Feet[i].Name}Body") is { } body) body.SetDeferred(CollisionObject3D.PropertyName.CollisionLayer, there ? Layers.World : 0u);
    }

    /// <summary>A warden has been relieved, and the hero has come out into the open: his chain falls.</summary>
    private void Listen(float dt, PlayerController hero)
    {
        if (Loose || hero.Current == PlayerController.State.Dead || !hero.IsOnFloor()) return;
        int next = -1;
        for (int i = 0; i < 5 && next < 0; i++) if (_chains[i] != null && !_falling[i] && GameState.Done.Contains(Stories[i])) next = i;
        if (next < 0) return;
        if ((_since += dt) < 3.5f) return;
        // More than one at a time: only whoever goes on with an older journey hears that.
        _since = 2f;
        Drop(next, 0f);
        GameState.Finish(Gone(next));
        // It is heard all over the island, from the direction in which it happens.
        var way = GlobalPosition + Vector3.Up * 60f - hero.GlobalPosition;
        float far = way.Length();
        if (far > 60f) Sfx.Play("sink_fall", hero.GlobalPosition + way / far * 26f, -5f, .8f);
        int fallen = 5 - Holding;
        var later = CreateTween();
        later.TweenInterval(1.6f);
        later.TweenCallback(Callable.From(() => DungeonDirector.Hud(this)?.Whisper(Heard[fallen - 1])));
        later.TweenInterval(1.4f);
        later.TweenCallback(Callable.From(() => DungeonDirector.Rumble(this, .1f, 2000f)));
    }

    /// <summary>One warden lets go: his eye goes out, the end at his feet runs over the edge, and all of it arrives below.</summary>
    private void Drop(int i, float after)
    {
        var (chain, eye, foot, trace) = (_chains[i], Eyes[i], Feet[i], Traces[i]);
        _falling[i] = true;
        Holding--;
        var fall = CreateTween();
        fall.TweenInterval(after + .05f);
        fall.TweenCallback(Callable.From(() =>
        {
            Sfx.Play("bridge_fall", GlobalPosition + Vector3.Up * 40f, 3f, .7f);
            if (foot != null) Sfx.Play("chain_run", foot.GlobalPosition, 2f);
            DungeonDirector.Rumble(this, .12f, 160f);
            Ground(i, false);
            if (eye.Mesh is PrimitiveMesh { Material: ShaderMaterial light })
            {
                // It flares up once more before it goes out.
                var dim = eye.CreateTween();
                dim.TweenMethod(Callable.From<float>(g => light.SetShaderParameter("glow", g)), 3f, 7f, .25f);
                dim.TweenMethod(Callable.From<float>(g => light.SetShaderParameter("glow", g)), 7f, 0f, 1.5f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
                dim.TweenCallback(Callable.From(eye.Hide));
            }
            else eye.Visible = false;
        }));
        fall.TweenProperty(chain, "position:y", -72f, 2.6f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        fall.Parallel().TweenProperty(chain, "rotation:y", i % 2 == 0 ? .3f : -.3f, 2.6f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        if (foot != null)
        {
            // The mesh is painted in world space: it is drawn towards the middle, and down over the edge.
            var pull = ((GlobalPosition - Eyes[i].GlobalPosition) with { Y = 0 }).Normalized() * 9f;
            fall.Parallel().TweenProperty(foot, "position", pull + Vector3.Down * 2.4f, 1.3f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            fall.Parallel().TweenCallback(Callable.From(foot.Hide)).SetDelay(1.3f);
        }
        fall.TweenCallback(Callable.From(() =>
        {
            Sfx.Play("slam", GlobalPosition, 0f, .6f);
            DungeonDirector.Rumble(this, .2f, 120f);
            if (trace != null) trace.Visible = true;
            chain.QueueFree();
        }));
    }

    /// <summary>The seals are broken: whoever still holds lets go, one after the other.</summary>
    public void Set(bool on)
    {
        if (!on || Loose) return;
        Loose = true;
        int n = 0;
        for (int i = 0; i < 5; i++)
            if (_chains[i] != null && !_falling[i]) Drop(i, .7f * n++);
        var word = CreateTween();
        word.TweenInterval(n > 0 ? 2.7f + .7f * n : 1.2f);
        word.TweenCallback(Callable.From(() =>
        {
            if (n == 0) { Sfx.Play("slam", GlobalPosition, 2f, .5f); DungeonDirector.Rumble(this, .2f, 160f); }
            DungeonDirector.Hud(this)?.Whisper("Far below, stone moves on stone. Nothing holds it any more.");
        }));
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _glow = Mathf.MoveToward(_glow, Loose ? 1f : 0f, dt * .3f);
        _eye.SetShaderParameter("glow", .25f + _glow * (1.9f + .7f * Mathf.Sin(Time.GetTicksMsec() * .0016f)));
        if (DungeonDirector.Hero(this) is not { } hero) return;
        Listen(dt, hero);
        if (!Loose) return;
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
        if (off < Radius + .34f && at.Y < -.4f)
        {
            _grind.Level = 0f;
            // Whoever waits at the edge of the landing is pushed back from it by the air that the stone drives before it.
            if (off > Radius - .5f) hero.AddWind(((hero.GlobalPosition - _stone.GlobalPosition) with { Y = 0f }).Normalized() * 2.4f);
            return;
        }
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

    /// <summary>Somebody at the door wants to go up. Returns whether it starts to come down.</summary>
    public bool Call()
    {
        if (!Loose || Moving || Place > .5f) return false;
        _left = true;
        Go(true);
        return true;
    }

    private void Go(bool down)
    {
        (Moving, _down, _time, _from, _alone) = (true, down, 0f, Place, 0f);
        Sfx.Play("vane_turn", _stone.GlobalPosition, 2f, .6f);
        DungeonDirector.Rumble(this, .1f, 40f);
    }
}
