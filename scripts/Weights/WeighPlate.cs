using Godot;
using HeroQuest.Audio;
using HeroQuest.Dungeon;
using HeroQuest.World;
using static HeroQuest.World.Painter;

namespace HeroQuest.Weights;

/// <summary>
/// A stone in the floor that sinks under a weight. Along its front stand as many studs as it needs, and one lights up
/// for every weight on it. All lit, it sets its target going, and lets go again when somebody takes a weight away.
/// </summary>
public partial class WeighPlate : Node3D
{
    private const float High = .16f, Low = .035f;

    [Export] public int Needs = 3;
    [Export] public NodePath Target;
    [Export] public float Size = 2f;
    /// <summary>Once down it stays down.</summary>
    [Export] public bool Stays;

    public bool Down { get; private set; }
    /// <summary>It was pressed for good on an earlier visit.</summary>
    public bool Pressed;
    /// <summary>It has gone down (true) or let go (false).</summary>
    public event System.Action<bool> Moved;
    /// <summary>A weight that a machine puts on it.</summary>
    public int Bears { get => _deck.Built; set => _deck.Built = value; }
    /// <summary>The middle of its surface.</summary>
    public Vector3 Top => _deck.GlobalPosition;
    public int Load => _deck.Load;
    private Deck _deck;
    private MeshInstance3D[] _studs;
    private ShaderMaterial _lit, _dark;
    private float _place = High;
    private int _shown = -1;

    public override void _Ready()
    {
        if (Pressed) (Stays, Down, _place) = (true, true, Low);
        var paint = new Painter(61);
        Color rim = Paint("77787a"), top = Paint("a9a08c");
        float half = Size / 2f, edge = half + .13f;
        foreach (int side in new[] { -1, 1 })
        {
            paint.Block(new Vector3(0, -.05f, side * edge), new Vector3(Size + .52f, High + .05f, .24f), rim, rough: .006f);
            paint.Block(new Vector3(side * edge, -.05f, 0), new Vector3(.24f, High + .05f, Size + .02f), rim, rough: .006f);
        }
        var stone = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        AddChild(new MeshInstance3D { Name = "Frame", Mesh = paint.Bake(stone) });
        var frame = new StaticBody3D { Name = "FrameBody", CollisionLayer = Combat.Layers.World, CollisionMask = 0 };
        foreach (int side in new[] { -1, 1 })
        {
            VaultKit.Box(frame, new Vector3(Size + .5f, High, .24f), new Vector3(0, High / 2f, side * edge));
            VaultKit.Box(frame, new Vector3(.24f, High, Size), new Vector3(side * edge, High / 2f, 0));
        }
        AddChild(frame);

        AddChild(_deck = new Deck { Name = "Deck", Half = Vector2.One * half, Position = Vector3.Up * High });
        paint.Block(Vector3.Down * .2f, new Vector3(Size - .03f, .2f, Size - .03f), top, rough: .004f);
        paint.Ring(Up(.004f), half * .62f, .07f, Bronze, 40);
        paint.Seal(Up(.005f), half * .5f, false);
        _deck.AddChild(new MeshInstance3D { Mesh = paint.Bake(stone) });

        _lit = VaultKit.Pigment(new Color("ffd572"), 1.6f);
        _dark = VaultKit.Pigment(new Color("5a5348"));
        _studs = new MeshInstance3D[Needs];
        var ball = new SphereMesh { Radius = .065f, Height = .1f, RadialSegments = 10, Rings = 5 };
        for (int i = 0; i < Needs; i++)
            AddChild(_studs[i] = new MeshInstance3D { Mesh = ball, Position = new Vector3((i - (Needs - 1) / 2f) * Mathf.Min(.26f, Size / Needs), High, edge), MaterialOverride = _dark });
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        int load = _deck.Weigh(dt);
        bool full = load >= Needs || Down && Stays;
        float want = full ? Low : Mathf.Lerp(High, Low + .03f, load / (float)Needs);
        if (!Mathf.IsEqualApprox(_place, want)) _place = Mathf.MoveToward(_place, want, dt * .32f);
        _deck.MoveTo(Vector3.Up * _place);
        int shown = Down && Stays ? Needs : Mathf.Min(load, Needs);
        if (shown != _shown)
        {
            if (_shown >= 0 && shown > _shown) Sfx.Play("seed_reveal", GlobalPosition, -14f, .7f + .1f * shown);
            _shown = shown;
            for (int i = 0; i < Needs; i++) _studs[i].MaterialOverride = i < shown ? _lit : _dark;
        }
        if (full == Down || full && _place > Low + .01f) return;
        Down = full;
        Sfx.Play(full ? "stone_lock" : "stone_return", GlobalPosition);
        if (full) DungeonDirector.Rumble(this, .05f, 14f);
        if (Target != null) (GetNodeOrNull(Target) as IMechanism)?.Set(full);
        Moved?.Invoke(full);
    }
}
