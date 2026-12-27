using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>
/// One trail of small puzzles across the open island (docs/overworld). Every puzzle stands beside a post with the sign of
/// its trail, leaves its name in GameState.Done, and what it changes stays changed. What one puzzle gives to another is
/// never carried in the satchel: the other place looks into GameState.Done when it is built, and hears of it afterwards.
/// </summary>
public abstract partial class Trail : Section
{
    protected static readonly Color Pine = Paint("996439"), Plank = Paint("8d6a45"), Tar = Paint("4b3a2f"), Iron = Paint("4a4f5a"), Rust = Paint("8a4a2e"),
        Brick = Paint("a8573c"), Lime = Paint("e2cb99"), Bone = Paint("e9e0c4"), Slate = Paint("5d646c"), Grey = Paint("a49f90"), Clay = Paint("b56a43"),
        Flour = Paint("f3ecd9"), Ash = Paint("6d6862"), Rope = Paint("b0905c"), Red = Paint("b84630"), Blue = Paint("257475"), Hemp = Paint("8a6a42"), Teal = Paint("1f8f86");

    /// <summary>In English, from a table of texts.</summary>
    protected abstract string Name_ { get; }
    /// <summary>The names of its puzzles in GameState.Done, in their order.</summary>
    protected abstract string[] Steps { get; }
    /// <summary>The picture that is carved into its posts.</summary>
    protected abstract string Emblem { get; }

    protected static bool Did(string id) => GameState.Done.Contains(id);
    protected static bool Any(params string[] ids) => ids.Any(Did);
    /// <summary>A line in the text panel. It is translated there.</summary>
    protected void Tell(string words) => Tell(words, true);
    /// <summary>keep: it goes into the log.</summary>
    protected void Tell(string words, bool keep) => DungeonDirector.Hud(this)?.Whisper(words, this, keep);
    protected PlayerController Hero => DungeonDirector.Hero(this);
    /// <summary>The puzzle of this trail whose post is closest to a place.</summary>
    public string Nearest(Vector3 at) => Steps.Where(Atlas.Posts.ContainsKey).MinBy(id => Atlas.Posts[id].DistanceSquaredTo(at));
    protected bool Close(Vector3 at, float reach) => Hero is { } hero && hero.GlobalPosition.DistanceTo(at) < reach;

    /// <summary>A puzzle of this trail is solved, for good.</summary>
    protected void Solve(string id, Vector3 at, string words = "")
    {
        if (Did(id)) return;
        GameState.Finish(id);
        Music.Sting("solved");
        VaultKit.Shatter(this, at, new Color("ffd572"), 26, 3.4f, true);
        int n = Steps.Count(Did);
        DungeonDirector.Hud(this)?.Announce(Name_, n == Steps.Length ? Lang.T("The trail is complete.") : Lang.T("{0} of {1}", n, Steps.Length), false);
        if (words != "") Tell(words);
        foreach (var node in GetParent().GetChildren())
            if (node is Trail trail) trail.Heard(id);
        foreach (var node in GetTree().GetNodesInGroup(TrailPost.Group))
            if (node is TrailPost post && post.Id == id) post.Wake();
    }

    /// <summary>Another place has been solved while this one stands here already.</summary>
    protected virtual void Heard(string id) { }

    /// <summary>The post beside a puzzle. It faces along yaw and shows where the trail goes next.</summary>
    protected TrailPost Post(string id, float x, float z, float yawDeg, params string[] next) => PostAt(id, Facing(x, z, yawDeg), next);
    protected TrailPost PostAt(string id, Transform3D at, params string[] next)
    {
        // The place to read stands before the post. Beacons moves it a little aside where something else is in reach.
        Put(new Reader { Name = "Sign_" + id[6..], Id = id, Near = 1.1f, High = 2.15f, Post = at }, at * Shift(0, 0, .75f));
        return Put(new TrailPost { Name = "Post_" + id[6..], Id = id, Emblem = Emblem, Next = next }, at);
    }

    /// <summary>In front of a puzzle the hero can ask as well, wherever the key has nothing else to do. Only the post is marked for it.</summary>
    protected Reader Ask(string name, Transform3D at, string id, float near = 1.8f) => Put(new Reader { Name = name, Id = id, Near = near }, at);

    /// <summary>Here something belongs that is not done with the use key: feet or a weight, an arrow or a blade.</summary>
    protected Hotspot Spot(Beacons.Sort sort, Vector3 at, Func<bool> when, float wide = 0f, float high = 0f, string id = "") =>
        Put(new Hotspot { Sort = sort, When = when, Wide = wide, Id = id, Star = Up(high > 0f ? high : sort == Beacons.Sort.Aim ? 0f : .6f) }, new Transform3D(Basis.Identity, at));
    /// <summary>The same on something that moves.</summary>
    protected static void Spot(Beacons.Sort sort, Node3D on, Func<bool> when, Vector3 star, string id = "") => on.AddChild(new Hotspot { Sort = sort, When = when, Star = star, Id = id, Moves = true });

    /// <summary>Whether something from elsewhere is still missing for this puzzle. If so, the hero hears of it, and the note says what.</summary>
    protected bool Lacks(string id)
    {
        if (Guide.Parts(id).Count == 0) return false;
        DungeonDirector.Hud(this)?.Whisper(Missing_, this, false);
        UI.GuideCard.Of(this)?.Open(id);
        return true;
    }
    // [texts]
    private const string Missing_ = "Something is still missing here. The note on the left says what.";
    // [/texts]

    /// <summary>A frame on the ground whose +Z looks along yaw: 0 = south, 90 = east.</summary>
    protected Transform3D Facing(float x, float z, float yawDeg, float lift = 0f) => new(new Basis(Vector3.Up, DegToRad(yawDeg)), On(x, z) + Up(lift));
    /// <summary>The same frame moved over the ground, however uneven it is.</summary>
    protected Transform3D Along_(Transform3D at, float x, float z)
    {
        var p = at * new Vector3(x, 0, z);
        return at with { Origin = On(p.X, p.Z) };
    }
    protected static Transform3D Shift(float x, float y, float z) => new(Basis.Identity, new Vector3(x, y, z));
    protected static Transform3D Turn(float x, float y, float z, float yaw) => new(new Basis(Vector3.Up, yaw), new Vector3(x, y, z));

    /// <summary>What has been painted around its own origin, as a thing that may move and does not stop anybody.</summary>
    protected MeshInstance3D Thing(string name, Action draw, float sight = 90f)
    {
        var (building, paint) = (Paint, new Painter(name.Length * 101));
        Paint = paint;
        try { draw(); }
        finally { Paint = building; }
        paint.At = Transform3D.Identity;
        return new MeshInstance3D { Name = name, Mesh = paint.Bake(Material), VisibilityRangeEnd = sight };
    }

    protected Knob Use(string name, Transform3D at, string does, Action done, Func<bool> when = null, float near = 1.6f) =>
        Put(new Knob { Name = name, Does = does, Done = done, When = when, Near = near }, at);
    protected Sight Look(string name, Transform3D at, string words, float near = 1.8f) => Put(new Sight { Name = name, Words = words, Near = near }, at);

    /// <summary>A loaf or something like it, once in a lifetime. If the satchel is full, it waits.</summary>
    protected void Gift(string id, string food, Vector3 at)
    {
        string key = id + "_gift";
        if (!Did(id) || GameState.Taken.ContainsKey(key) || HasNode(key)) return;
        AddChild(new Forage { Name = key, Id = food, Key = key, Position = at });
    }

    /// <summary>For a moment one sees what an eye at this place sees. It ends as soon as the hero moves.</summary>
    protected void Peek(Vector3 eye, Vector3 at, float angle = 34f)
    {
        if (Hero is not { } hero || GetNodeOrNull("Spyglass") != null) return;
        AddChild(new Spyglass { Name = "Spyglass", Hero = hero, Transform = new Transform3D(Basis.LookingAt((at - eye).Normalized(), Vector3.Up), eye), Fov = angle });
    }

    /// <summary>How high the water stands over a place, or a negative number.</summary>
    protected static float Under(Vector3 at) => Water.LevelAt(at) - at.Y;

    // ---- loads that belong to a puzzle -----------------------------------------------------------------
    private readonly List<(Weights.Cargo Load, Vector3 Middle, float Reach, float Low)> _loads = new();
    private readonly Dictionary<Weights.Cargo, float> _astray = new();

    /// <summary>A weight a puzzle needs. Left too far from its middle, or thrown down a cliff, it soon stands where it stood in the beginning.</summary>
    protected Weights.Cargo Load(Weights.Load kind, Vector3 at, Vector3 middle, float reach)
    {
        var cargo = Put(new Weights.Cargo { Kind = kind }, new Transform3D(Basis.Identity, at));
        _loads.Add((cargo, middle, reach, at.Y - 3f));
        return cargo;
    }

    protected void TickLoads(float dt)
    {
        foreach (var (load, middle, reach, low) in _loads)
        {
            var here = load.GlobalPosition;
            bool lost = !load.Held && load.Visible && (here.Y < low || (here - middle) with { Y = 0f } is var off && off.Length() > reach);
            float since = lost ? _astray.GetValueOrDefault(load) + dt : 0f;
            _astray[load] = since;
            if (since < 2.5f) continue;
            _astray[load] = 0f;
            load.Return();
            Fx.Dust(this, load.GlobalPosition, .7f);
        }
    }

    /// <summary>A lever in its box. It leans over while something is on.</summary>
    protected Lever LeverAt(string name, Transform3D at, string does, Action done, Func<bool> when = null) => Put(new Lever { Name = name, Does = does, Done = done, When = when }, at);

    // ---- shapes many of them need ----------------------------------------------------------------------
    /// <summary>A short flight of wooden steps from the edge at the origin down along local +Z to the ground. What it is baked into must not be climbable.</summary>
    protected void Steps_(Transform3D top, float width)
    {
        // The hero feels .32 m ahead. A step that is less deep than that has them touch two edges at once and stand still.
        const float deep = .37f, rise = .17f;
        // The further it reaches, the lower the ground may be.
        float high = .4f;
        int n = 1;
        for (int i = 0; i < 8; i++)
        {
            float low = float.MaxValue;
            for (int k = -1; k <= 1; k++)
            {
                var foot = top * new Vector3(k * width * .4f, 0, n * deep + .2f);
                low = Min(low, On(foot.X, foot.Z).Y);
            }
            high = Clamp(top.Origin.Y - low + .02f, .1f, 6f);
            n = Max(1, CeilToInt(high / rise));
        }
        var before = Paint.At;
        Paint.At = top;
        Paint.Firm = true;
        for (int i = 0; i < n; i++)
        {
            float y = -(i + 1) * high / n;
            Paint.Block(new Vector3(0, -high - .35f, (i + .5f) * deep), new Vector3(width, y + high + .35f, deep + .02f), i % 2 == 0 ? Plank : Pine, rough: .004f);
        }
        Paint.Firm = false;
        Paint.At = before;
    }

    /// <summary>Two ruts in the grass that follow the ground.</summary>
    protected void Ruts(Vector2 from, Vector2 to, float gauge, Color earth)
    {
        var before = Paint.At;
        Paint.At = Transform3D.Identity;
        var run = to - from;
        var side = new Vector2(-run.Y, run.X).Normalized();
        int n = Max(2, RoundToInt(run.Length() / .7f));
        foreach (int s in new[] { -1, 1 })
            for (int i = 0; i < n; i++)
            {
                Vector3 P(int k, float off)
                {
                    var p = from + run * (k / (float)n) + side * (s * gauge / 2f + off + .05f * Sin(k * 1.7f + s));
                    return On(p.X, p.Y) + Up(.035f);
                }
                Paint.Quad(P(i, -.1f), P(i + 1, -.1f), P(i + 1, .1f), P(i, .1f), earth * Paint.Range(.86f, 1.1f));
            }
        Paint.At = before;
    }

    /// <summary>A post with a crossbar and a rope or two: what everything else hangs from.</summary>
    protected void Gallows(float width, float high, Color wood)
    {
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Shaft(new Vector3(s * width / 2f, -.4f, 0), new Vector3(s * width / 2f, high + .12f, 0), .09f, .075f, wood, 7);
            Paint.Beam(new Vector3(s * width / 2f, high - .5f, 0), new Vector3(s * (width / 2f - .42f), high, 0), .07f, .08f, wood);
        }
        Paint.Beam(new Vector3(-width / 2f - .2f, high, 0), new Vector3(width / 2f + .2f, high, 0), .13f, .14f, wood);
    }
}

/// <summary>A place where the use key does something. Beacons marks it, so that everybody sees where there is something to do.</summary>
public partial class Knob : Node3D, IUsable
{
    public string Does = "";
    /// <summary>If the words change.</summary>
    public Func<string> Says;
    public Func<bool> When;
    public Action Done;
    public float Near = 1.6f;
    /// <summary>Everything else in reach goes first.</summary>
    public bool Late;
    /// <summary>Where its sign floats, or null: over the place itself.</summary>
    public Vector3? Star = Vector3.Up * .34f;
    public string Prompt => Says?.Invoke() ?? Does;
    public Vector3 Spot => GlobalPosition;
    public float Range => Near;
    public bool Minor => Late;
    /// <summary>What it works on lies behind a rail or in the ground: hands do not have to get there.</summary>
    public bool Hands = true;
    /// <summary>Still marked when the puzzle has been solved.</summary>
    public bool Always;
    /// <summary>There is only something to read here.</summary>
    public bool Reads;
    public bool NeedsHands => Hands;
    private float _wait;

    /// <summary>There is something to do here now.</summary>
    public bool Live => When?.Invoke() != false && Prompt != "";
    public bool CanUse(PlayerController hero) => Live && Abs(hero.GlobalPosition.Y - GlobalPosition.Y) < 2.2f;

    public void Use(PlayerController hero)
    {
        // Offered all the same, or a quick second press would work the thing next to it.
        if (_wait > 0f) return;
        _wait = .3f;
        Done?.Invoke();
    }

    public override void _Ready() => AddToGroup(IUsable.Group);

    public override void _Process(double delta)
    {
        if (_wait > 0f) _wait -= (float)delta;
    }
}

/// <summary>A lever in an iron box: pulled, it leans over and comes back, or stays while On.</summary>
public partial class Lever : Knob
{
    public bool On;
    private Node3D _arm;
    private float _pull;
    private static Mesh _box, _stick;

    public override void _Ready()
    {
        Star = Vector3.Up * 1.45f;
        base._Ready();
        if (_box == null)
        {
            var paint = new Painter(4711);
            paint.Block(Up(-.3f), new Vector3(.42f, .78f, .34f), Paint("4a4f5a"), rough: .006f);
            paint.Block(Up(.44f), new Vector3(.5f, .08f, .42f), Bronze, rough: .004f);
            _box = paint.Bake(House.Look);
            paint.Shaft(Vector3.Zero, Up(.72f), .035f, .03f, Paint("2f343d"), 7);
            paint.Shaft(Up(.66f), Up(.9f), .055f, .05f, Red, 8);
            _stick = paint.Bake(House.Look);
        }
        AddChild(new MeshInstance3D { Mesh = _box, VisibilityRangeEnd = 90f });
        AddChild(_arm = new Node3D { Position = Up(.44f) });
        _arm.AddChild(new MeshInstance3D { Mesh = _stick, VisibilityRangeEnd = 90f });
        var body = new StaticBody3D { CollisionLayer = Combat.Layers.World, CollisionMask = 0 };
        body.AddToGroup("noclimb");
        AddChild(body);
        VaultKit.Box(body, new Vector3(.46f, .9f, .4f), Up(.05f));
        var done = Done;
        Done = () =>
        {
            _pull = 1f;
            Sfx.Play("switch_strike", GlobalPosition + Up(.6f), -6f, .8f);
            done?.Invoke();
        };
        Pose(1f);
    }

    private static readonly Color Red = Paint("b84630");
    private void Pose(float ease) => _arm.Rotation = new Vector3(Lerp(_arm.Rotation.X, On || _pull > .35f ? .62f : -.42f, ease), 0, 0);

    public override void _PhysicsProcess(double delta)
    {
        _pull = MoveToward(_pull, 0f, (float)delta * 1.6f);
        Pose(1f - Exp(-11f * (float)delta));
    }
}

/// <summary>
/// A post by the way with a carved sign. Everything that belongs to one trail bears the same sign. When the puzzle beside
/// it is solved, the sign begins to shine, and under it two small pictures show where the trail goes on.
/// </summary>
public partial class TrailPost : Node3D
{
    public static readonly StringName Group = "trail_post";
    public string Id = "", Emblem = "";
    public string[] Next = System.Array.Empty<string>();
    private MeshInstance3D _shine;
    private static ShaderMaterial _paint;
    private static readonly StandardMaterial3D Glow = new() { AlbedoColor = new Color("ffcf6e"), EmissionEnabled = true, Emission = new Color("ffc45a"), EmissionEnergyMultiplier = 1.5f };

    public override void _Ready()
    {
        AddToGroup(Group);
        if (_paint == null)
        {
            _paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
            _paint.SetShaderParameter("weathered", true);
        }
        var paint = new Painter(Id.Length * 7 + Id[^1]);
        var wood = Paint("7b5a3c");
        paint.Shaft(Up(-.5f), Up(1.5f), .12f, .1f, wood, 7);
        paint.Shaft(new Vector3(0, 1.55f, -.05f), new Vector3(0, 1.55f, .08f), .37f, .37f, wood * .8f, 14);
        paint.Ring3(new Vector3(0, 1.55f, .08f), Vector3.Back, .35f, .028f, Bronze, 18);
        for (int i = 0; i < Next.Length; i++)
        {
            float y = .98f - i * .42f;
            paint.Block(new Vector3(0, y - .18f, .12f), new Vector3(.4f, .36f, .05f), Paint("d9c79c"), rough: .006f);
            Signs.Draw(paint, Next[i], new Vector3(0, y, .15f), .3f, Paint("4b3a2f"), Paint("8a4a2e"));
        }
        // Stones around its foot.
        for (int i = 0; i < 5; i++) paint.Boulder(Radial(i * Tau / 5f + .4f) * .24f, .13f, Paint("77797a"), .7f, .3f, 2, 6);
        AddChild(new MeshInstance3D { Mesh = paint.Bake(_paint), VisibilityRangeEnd = 150f });
        Signs.Draw(paint, Emblem, new Vector3(0, 1.55f, .085f), .52f, Paint("cdb98c"), Paint("cdb98c"));
        AddChild(_shine = new MeshInstance3D { Mesh = paint.Bake(_paint), VisibilityRangeEnd = 150f });
        var body = new StaticBody3D { CollisionLayer = Combat.Layers.World, CollisionMask = 0 };
        body.AddToGroup("noclimb");
        AddChild(body);
        VaultKit.Cylinder(body, .14f, 1.9f);
        if (GameState.Done.Contains(Id)) Wake();
    }

    public bool Awake => _shine.MaterialOverride != null;

    public void Wake()
    {
        if (Awake) return;
        _shine.MaterialOverride = Glow;
        VaultKit.Light(this, new Vector3(0, 1.55f, .5f), new Color("ffcf7a"), 3.4f, .9f);
    }
}

/// <summary>
/// Things in a row of places. The key takes one out, and at the next place it is put down, against whatever stands there.
/// What is held is left behind again when the hero goes away.
/// </summary>
public partial class Swapper : Node3D
{
    /// <summary>In the frame of this node. Things stand here.</summary>
    public Transform3D[] Places;
    /// <summary>From a place to where the hero reaches for it.</summary>
    public Vector3 Reach = Vector3.Zero;
    public Node3D[] Things;
    /// <summary>Which thing is at a place, or -1.</summary>
    public int[] Holds;
    /// <summary>Only these things may go to a place. Null: all of them.</summary>
    public Func<int, int, bool> Fits;
    public Func<bool> When;
    public string TakeIt = Lang.Key("Take it"), PutIt = Lang.Key("Put it here"), SwapIt = Lang.Key("Swap them"), BackIt = Lang.Key("Put it back");
    /// <summary>For an empty place, or a thing, while nothing is held: other words, and what happens then.</summary>
    public Func<int, string> Idle;
    public Action<int> Rest;
    public Action Changed;
    public float Near = 1.5f, Raise = .3f;
    public string Sound = "stone_knock";
    /// <summary>Somebody else moves the things for now.</summary>
    public bool Frozen;
    /// <summary>The place from which something has been taken out, or -1.</summary>
    public int Held { get; private set; } = -1;

    public override void _Ready()
    {
        for (int i = 0; i < Things.Length; i++) AddChild(Things[i]);
        for (int i = 0; i < Places.Length; i++)
        {
            int k = i;
            AddChild(new Knob
            {
                Name = $"Place{i + 1}", Position = Places[i].Origin + Reach, Near = Near, Star = Places[i].Basis.Y.Normalized() * .5f - Reach,
                Says = () => Words(k), Done = () => Act(k), When = () => When?.Invoke() != false,
            });
        }
        Pose(1f);
    }

    private string Words(int i)
    {
        if (Held < 0) return Holds[i] >= 0 ? TakeIt : Idle?.Invoke(i) ?? "";
        if (i == Held) return BackIt;
        if (!Goes(Held, i)) return "";
        return Holds[i] >= 0 ? SwapIt : PutIt;
    }

    private bool Goes(int from, int to) => Fits == null || Fits(Holds[from], to) && (Holds[to] < 0 || Fits(Holds[to], from));

    private void Act(int i)
    {
        if (Held < 0)
        {
            if (Holds[i] < 0) { Rest?.Invoke(i); return; }
            Held = i;
            Sfx.Play("climb_grab", GlobalTransform * Places[i].Origin, -6f, 1.2f);
            return;
        }
        int from = Held;
        Held = -1;
        Sfx.Play(Sound, GlobalTransform * Places[i].Origin, -5f, 1.3f);
        if (i == from) return;
        (Holds[from], Holds[i]) = (Holds[i], Holds[from]);
        Changed?.Invoke();
    }

    private void Pose(float ease)
    {
        for (int i = 0; i < Places.Length; i++)
        {
            if (Holds[i] < 0) continue;
            var goal = Places[i];
            if (i == Held) goal.Origin += Vector3.Up * Raise + Reach * .25f;
            var thing = Things[Holds[i]];
            thing.Transform = ease >= 1f ? goal : thing.Transform.InterpolateWith(goal, ease);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (DungeonDirector.Hero(this) is not { } hero || hero.GlobalPosition.DistanceTo(GlobalPosition) > 30f) return;
        if (Held >= 0 && hero.GlobalPosition.DistanceTo(GlobalTransform * Places[Held].Origin) > 6f) Held = -1;
        if (!Frozen) Pose(1f - Exp(-12f * (float)delta));
    }
}

/// <summary>A line between two points that may both move.</summary>
public partial class Cord : MeshInstance3D
{
    private static Mesh _strand;
    public float Thick = .035f;

    public Cord() { }
    public Cord(Color color, float thick = .035f)
    {
        Thick = thick;
        CastShadow = ShadowCastingSetting.Off;
        MaterialOverride = new StandardMaterial3D { AlbedoColor = color.LinearToSrgb(), Roughness = 1f };
    }

    public override void _Ready() => Mesh = _strand ??= new CylinderMesh { TopRadius = 1f, BottomRadius = 1f, Height = 1f, RadialSegments = 6, Rings = 0 };

    /// <summary>In the frame of its parent.</summary>
    public void Span(Vector3 a, Vector3 b)
    {
        var run = b - a;
        float far = run.Length();
        if (far < .01f) { Visible = false; return; }
        Visible = true;
        var up = run / far;
        var side = up.Cross(Abs(up.Y) < .95f ? Vector3.Up : Vector3.Right).Normalized();
        Transform = new Transform3D(new Basis(side * Thick, up * far, side.Cross(up) * Thick), (a + b) / 2f);
    }
}

/// <summary>The view through a slit, a rail or a sight. Whoever takes a step, or waits long enough, is back on the ground.</summary>
public partial class Spyglass : Camera3D
{
    public PlayerController Hero;
    private Vector3 _from;
    private float _time;

    public override void _Ready()
    {
        (Near, Far) = (.05f, 2400f);
        _from = Hero.GlobalPosition;
        Hero.Visible = false;
        MakeCurrent();
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        bool moves = false;
        foreach (string key in new[] { "move_forward", "move_back", "move_left", "move_right", "jump", "attack" }) moves |= InputMap.HasAction(key) && Input.IsActionPressed(key);
        if (_time > 7f || moves && _time > .25f || Hero.GlobalPosition.DistanceTo(_from) > .3f) QueueFree();
    }

    public override void _ExitTree()
    {
        if (!IsInstanceValid(Hero)) return;
        Hero.Visible = true;
        if (Current) Hero.GetNodeOrNull<CameraRig>("CameraRig")?.Camera.MakeCurrent();
    }
}
