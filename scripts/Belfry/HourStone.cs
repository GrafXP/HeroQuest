using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;

namespace HeroQuest.Dungeon;

/// <summary>
/// A block that stands at a different height in every hour. Most sleep flush with the floor and
/// rise in one hour only; the great lift in the shaft stops at a gallery for each. Whoever stands
/// on it goes along. The node marks the middle of the top at height 0.
/// </summary>
public partial class HourStone : AnimatableBody3D
{
    [Export] public Vector3 Size = new(3, 4, 3);
    /// <summary>Height of the top at Dusk, Dawn and Noon.</summary>
    [Export] public Vector3 Levels = new(3, 0, 0);
    [Export] public float Speed = 5f;

    private const float Brake = 11f;
    public bool Moving { get; private set; }
    public float Height { get; private set; }
    private Vector3 _base;
    private int _own = -1;   // the one hour in which it rises, or -1
    private float _pace;
    private ShaderMaterial[] _glow;
    private SoundLoop _grind;

    public override void _Ready()
    {
        _base = GlobalPosition;
        SyncToPhysics = true;
        CollisionLayer = Layers.World;
        CollisionMask = 0;
        AddToGroup("noclimb");
        AddToGroup("hour_stones");
        VaultKit.Box(this, Size, Vector3.Down * Size.Y / 2f);
        float top = Mathf.Max(Levels.X, Mathf.Max(Levels.Y, Levels.Z)), low = Mathf.Min(Levels.X, Mathf.Min(Levels.Y, Levels.Z));
        int high = 0;
        for (int i = 0; i < 3; i++)
            if (Levels[i] > low + .05f) { high++; if (Mathf.IsEqualApprox(Levels[i], top)) _own = i; }
        if (high != 1) _own = -1;
        Build();
        _grind = SoundLoop.On(this, "stone_slide", 0f, Vector3.Down * .5f, .12f);
        Height = Target;
        GlobalPosition = _base + Vector3.Up * Height;
        ResetPhysicsInterpolation();
    }

    private float Target => Levels[(int)(BelfryDirector.Of(this)?.Now ?? Hour.Dusk)];

    private void Build()
    {
        var rock = VaultKit.Pigment(new Color("4b4a5c"));
        var pale = VaultKit.Pigment(new Color("8f866f"));
        var brass = VaultKit.Pigment(new Color("d99a3a"), polish: .9f);
        void Slab(Vector3 size, Vector3 at, Material paint) =>
            AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = paint }, Position = at });
        Slab(Size - new Vector3(.12f, 0, .12f), Vector3.Down * (Size.Y / 2f + .02f), rock);
        Slab(new Vector3(Size.X - .3f, .06f, Size.Z - .3f), Vector3.Up * -.028f, pale);
        // Brass rim, and a second band further down the shaft.
        for (float y = .09f; y < Mathf.Min(Size.Y, 7f); y += 2.4f)
            foreach (float s in new[] { -1f, 1f })
            {
                Slab(new Vector3(Size.X, .18f, .12f), new Vector3(0, -y, s * (Size.Z / 2f - .06f)), brass);
                Slab(new Vector3(.12f, .18f, Size.Z), new Vector3(s * (Size.X / 2f - .06f), -y, 0), brass);
            }
        // The hour it answers to, on top and on every side. The lift wears the ruling hour.
        var hours = _own >= 0 ? new[] { (Hour)_own } : new[] { Hour.Dusk, Hour.Dawn, Hour.Noon };
        var paints = new System.Collections.Generic.List<ShaderMaterial>();
        float wide = Mathf.Min(Size.X, Size.Z);
        for (int i = 0; i < hours.Length; i++)
        {
            float size = wide * (hours.Length == 1 ? .95f : .5f);
            var at = hours.Length == 1 ? Vector3.Zero : new Vector3(Mathf.Sin(i * Mathf.Tau / 3f), 0, -Mathf.Cos(i * Mathf.Tau / 3f)) * wide * .27f;
            var top = Hours.Sign(this, hours[i], at + Vector3.Up * .012f, 0f, size);
            top.Rotation = new Vector3(-Mathf.Pi / 2f, 0, 0);
            top.Scale = new Vector3(size, size, .25f);
            paints.Add(Hours.Paint(top, hours[i], .2f));
        }
        if (_own >= 0 && Size.Y > 1.4f)
            for (int side = 0; side < 4; side++)
            {
                float half = side % 2 == 0 ? Size.Z / 2f : Size.X / 2f;
                var way = Vector3.Back.Rotated(Vector3.Up, side * Mathf.Pi / 2f);
                paints.Add(Hours.Paint(Hours.Sign(this, (Hour)_own, way * (half - .07f) + Vector3.Down * 1.2f, side * Mathf.Pi / 2f, .9f), (Hour)_own, .2f));
            }
        _glow = paints.ToArray();
    }

    /// <summary>The hero stands in the way of the falling stone.</summary>
    private bool HeroBelow()
    {
        if (DungeonDirector.Hero(this) is not { } hero) return false;
        var d = hero.GlobalPosition - GlobalPosition;
        return Mathf.Abs(d.X) < Size.X / 2f + .3f && Mathf.Abs(d.Z) < Size.Z / 2f + .3f && d.Y < -Size.Y + .2f && d.Y > -Size.Y - 2.2f;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta, left = Target - Height;
        bool held = left < 0f && Size.Y < 2f && HeroBelow();
        Moving = Mathf.Abs(left) > .001f && !held;
        // Fast on the way, slow enough at the end that a rider keeps his feet.
        _pace = Moving ? Mathf.MoveToward(_pace, Mathf.Min(Speed, Mathf.Sqrt(2f * Brake * Mathf.Abs(left)) + .12f), 14f * dt) : 0f;
        if (Moving)
        {
            _pace = Mathf.Min(_pace, Mathf.Sqrt(2f * Brake * Mathf.Abs(left)) + .12f);
            Height = Mathf.MoveToward(Height, Target, _pace * dt);
            GlobalPosition = _base + Vector3.Up * Height;
        }
        _grind.Level = Moving ? 1f : 0f;
        var now = BelfryDirector.Of(this)?.Now ?? Hour.Dusk;
        for (int i = 0; i < _glow.Length; i++)
            _glow[i]?.SetShaderParameter("glow", (_own >= 0 ? now == (Hour)_own : (int)now == i) ? 1.7f : .12f);
    }
}
