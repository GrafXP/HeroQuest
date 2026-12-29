using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Monastery;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Mill;

/// <summary>A tank of glass with a mark for every measure. The origin is the middle of its floor.</summary>
public partial class Tank : Node3D
{
    public int Holds = 5;
    public float Half = 4f;
    /// <summary>Metres of water that make one measure.</summary>
    public float Step = 1f;
    /// <summary>The mark at which the boats meet, drawn in brass. 0: none.</summary>
    public int Goal;
    /// <summary>With a boat, whose deck lies one metre above the water.</summary>
    public bool Boat;
    /// <summary>Walls that stop a hero. A model on a table needs none.</summary>
    public bool Solid = true;
    /// <summary>Openings in the north and the south wall, from this height up. They stay shut until Part.</summary>
    public float Door = -1f;
    public float Level { get; private set; }
    public float Want { get; private set; }
    public float Speed = 1f;
    public bool Still => IsEqualApprox(Level, Want);
    public AnimatableBody3D Raft { get; private set; }
    /// <summary>The pump draws from here: the whole frame shines.</summary>
    public bool Chosen;
    /// <summary>Every tank has a colour of its own. Its number, its vane and the flag of its boat have the same.</summary>
    public Color Tone => Holds switch { 8 => new Color("f7b04a"), 5 => new Color("5fc0ff"), _ => new Color("a4e06c") };
    private MeshInstance3D _water, _glow;
    private StandardMaterial3D _shine;
    private float _lit, _time;
    private readonly StaticBody3D[] _panes = new StaticBody3D[2];
    private static StandardMaterial3D _glass, _wet;

    public static StandardMaterial3D GlassPaint => _glass ??= new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.62f, .84f, .8f, .13f), Roughness = .06f, RimEnabled = true, Rim = .6f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
    private static StandardMaterial3D WaterPaint => _wet ??= new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.07f, .36f, .38f, .66f), Roughness = .1f, EmissionEnabled = true, Emission = new Color("145b5e"), EmissionEnergyMultiplier = .5f };

    public override void _Ready()
    {
        float high = Holds * Step, rim = high + .0f;
        StaticBody3D Pane(Vector3 size, Vector3 at)
        {
            var pane = new StaticBody3D { CollisionLayer = Solid ? Layers.World : 0, CollisionMask = 0, Position = at };
            pane.AddToGroup("noclimb");
            if (Solid) VaultKit.Box(pane, size, Vector3.Zero);
            pane.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = GlassPaint }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            AddChild(pane);
            return pane;
        }
        float t = Solid ? .24f : .02f;
        foreach (int s in new[] { -1, 1 })
        {
            Pane(new Vector3(t, rim, Half * 2f), new Vector3(s * Half, rim / 2f, 0));
            if (Door < 0f) { Pane(new Vector3(Half * 2f, rim, t), new Vector3(0, rim / 2f, s * Half)); continue; }
            Pane(new Vector3(Half * 2f, Door, t), new Vector3(0, Door / 2f, s * Half));
            foreach (int e in new[] { -1, 1 }) Pane(new Vector3(Half - 1.6f, rim - Door, t), new Vector3(e * (Half + 1.6f) / 2f, (rim + Door) / 2f, s * Half));
            _panes[(s + 1) / 2] = Pane(new Vector3(3.2f, rim - Door, t), new Vector3(0, (rim + Door) / 2f, s * Half));
        }
        // The frame, and a stripe for every measure on all four sides.
        var paint = new Painter(570 + Holds);
        float w = Solid ? .2f : .035f;
        foreach (int s in new[] { -1, 1 })
            foreach (int e in new[] { -1, 1 })
            {
                paint.Beam(new Vector3(s * Half, 0, e * Half), new Vector3(s * Half, rim, e * Half), w * 1.4f, w * 1.4f, Mason.Iron);
                foreach (float y in new[] { 0f, rim })
                {
                    if (e > 0) paint.Beam(new Vector3(s * Half, y, -Half), new Vector3(s * Half, y, Half), w, w, Bronze);
                    if (e < 0) paint.Beam(new Vector3(-Half, y, s * Half), new Vector3(Half, y, s * Half), w, w, Bronze);
                }
            }
        for (int k = 1; k < Holds; k++)
        {
            bool goal = k == Goal;
            float y = k * Step, long_ = goal ? Half : Half * .34f, h = goal ? w * .8f : w * .45f;
            var col = goal ? Gold : Chalk;
            foreach (int s in new[] { -1, 1 })
            {
                paint.Beam(new Vector3(s * (Half + w * .4f), y, -long_), new Vector3(s * (Half + w * .4f), y, long_), w * .4f, h, col);
                // Not across the opening for the boat.
                if (Door >= 0f && y > Door) foreach (int e in new[] { -1, 1 }) paint.Beam(new Vector3(e * 1.75f, y, s * (Half + w * .4f)), new Vector3(e * 2.9f, y, s * (Half + w * .4f)), w * .4f, h, col);
                else paint.Beam(new Vector3(-long_, y, s * (Half + w * .4f)), new Vector3(long_, y, s * (Half + w * .4f)), w * .4f, h, col);
            }
        }
        AddChild(new MeshInstance3D { Name = "Frame", Mesh = paint.Bake(House.Look) });
        if (Solid) Number(paint);
        AddChild(_water = new MeshInstance3D { Name = "Body", Mesh = new BoxMesh { Size = new Vector3(Half * 2f - t * 1.5f, 1f, Half * 2f - t * 1.5f), Material = WaterPaint }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off });
        if (Boat) Launch(paint);
        Settle();
    }

    /// <summary>
    /// How many measures it holds, large on every side, and a small number at every mark, as on a jug. Then the same number
    /// and the edges once more, as they shine while the pump draws from here.
    /// </summary>
    private void Number(Painter paint)
    {
        var tone = Tone.SrgbToLinear();
        for (int side = 0; side < 4; side++)
        {
            var face = new Transform3D(new Basis(Vector3.Up, side * Pi / 2f), Vector3.Zero);
            Transform3D On(float x, float y, float out_ = .16f) => face * new Transform3D(Basis.Identity, new Vector3(x, y, Half + out_));
            Digits.Draw(paint, Holds, On(-2.75f, 1.05f), 1.5f, tone, thick: 0f);
            for (int k = 1; k < Holds; k++)
            {
                bool goal = k == Goal, door = Door >= 0f && k > Door && side % 2 == 0;
                Digits.Draw(paint, k, On(door ? 3.3f : 1.72f, goal ? k * Step + .37f : k * Step), goal ? .52f : .42f, goal ? Gold : Chalk, thick: 0f);
            }
        }
        // A coat of paint on the glass. From behind, through the water, nobody has to read it the wrong way around.
        AddChild(new MeshInstance3D { Name = "Numbers", Mesh = paint.Bake(new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 1f, EmissionEnabled = true, Emission = new Color("2a2a26") }), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        var light = new Painter(580 + Holds);
        float high = Holds * Step;
        for (int side = 0; side < 4; side++)
        {
            var turn = new Basis(Vector3.Up, side * Pi / 2f);
            Digits.Draw(light, Holds, new Transform3D(turn, Vector3.Zero) * new Transform3D(Basis.Identity, new Vector3(-2.75f, 1.05f, Half + .19f)), 1.5f, Colors.White, .17f, 0f);
            light.Beam(turn * new Vector3(Half, 0, Half), turn * new Vector3(Half, high, Half), .36f, .36f, Colors.White);
            foreach (float y in new[] { 0f, high }) light.Beam(turn * new Vector3(-Half, y, Half), turn * new Vector3(Half, y, Half), .28f, .28f, Colors.White);
        }
        _shine = new StandardMaterial3D { AlbedoColor = new Color(Tone, 0f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        AddChild(_glow = new MeshInstance3D { Name = "Glow", Mesh = light.Bake(null), MaterialOverride = _shine, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
    }

    /// <summary>Half of a ferry: as long as the tank, and as wide as a door on both sides of the middle.</summary>
    private void Launch(Painter paint)
    {
        Raft = new AnimatableBody3D { Name = "Raft", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = true };
        Raft.AddToGroup("noclimb");
        Raft.AddToGroup("wood");
        float run = Half - .16f;
        VaultKit.Box(Raft, new Vector3(5f, .4f, run * 2f), Vector3.Down * .2f);
        for (int i = 0; i < 13; i++) paint.Beam(new Vector3(-2.5f, -.06f, -run + .3f + i * (run * 2f - .6f) / 12f), new Vector3(2.5f, -.06f, -run + .3f + i * (run * 2f - .6f) / 12f), .58f, .12f, Mason.Pine * paint.Range(.74f, 1.02f));
        foreach (int s in new[] { -1, 1 })
        {
            // A finger below the deck, which lies on it.
            paint.Beam(new Vector3(s * 2.4f, -.51f, -run), new Vector3(s * 2.4f, -.51f, run), .24f, .98f, Mason.Tar);
            paint.Beam(new Vector3(s * 2.45f, .7f, -run), new Vector3(s * 2.45f, .7f, run), .1f, .1f, Mason.Oak);
            for (int i = 0; i < 5; i++) paint.Shaft(new Vector3(s * 2.45f, 0, -run + .2f + i * (run * 2f - .4f) / 4f), new Vector3(s * 2.45f, .7f, -run + .2f + i * (run * 2f - .4f) / 4f), .05f, .05f, Mason.Oak, 6);
        }
        // Its flag can be seen from every corner of the hall.
        paint.Shaft(new Vector3(-2.2f, 0, 0), new Vector3(-2.2f, 3f, 0), .07f, .04f, Mason.Oak, 7);
        for (int i = 0; i < 4; i++) paint.Quad(new Vector3(-2.15f + i * .32f, 2.95f, .06f * Sin(i)), new Vector3(-1.83f + i * .32f, 2.95f, .06f * Sin(i + 1f)), new Vector3(-1.83f + i * .32f, 2.2f + .06f * i, .06f * Sin(i + 1f)), new Vector3(-2.15f + i * .32f, 2.2f, .06f * Sin(i)), Holds == 8 ? Paint("d8973c") : Paint("2f7f95"), .3f);
        Raft.AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
        AddChild(Raft);
    }

    public void Go(float measures, bool atOnce = false)
    {
        Want = measures;
        if (!atOnce) return;
        Level = measures;
        if (_water != null) Settle();
    }

    /// <summary>Opens both doors for good.</summary>
    public void Part()
    {
        foreach (var pane in _panes) { if (pane == null) continue; pane.CollisionLayer = 0; pane.Visible = false; }
    }

    private void Settle()
    {
        float y = Max(.004f, Level * Step);
        _water.Scale = new Vector3(1f, y, 1f);
        _water.Position = Up(y / 2f + .01f);
        _water.Visible = Level > .01f;
        if (Raft != null) Raft.Position = Up(Level * Step + 1f);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_glow != null && (Chosen || _lit > 0f))
        {
            (_lit, _time) = (MoveToward(_lit, Chosen ? 1f : 0f, (float)delta * 3f), _time + (float)delta);
            _glow.Visible = _lit > 0f;
            _shine.AlbedoColor = new Color(Tone, _lit * (.8f + .2f * Sin(_time * 3f)));
        }
        if (Still) return;
        Level = MoveToward(Level, Want, Speed * (float)delta);
        Settle();
    }
}

/// <summary>
/// A pump between three tanks. A stroke runs until its source is empty or its goal is full, never less. That is the
/// whole riddle: eight measures have to become twice four.
/// </summary>
public sealed class Pump
{
    public readonly Tank[] Tanks;
    public readonly int[] Now;
    public int Source { get; private set; }
    /// <summary>Tanks whose outlet still is lashed shut.</summary>
    public readonly bool[] Shut;
    public bool Done;
    public int Strokes { get; private set; }

    public Pump(Tank[] tanks, params int[] now)
    {
        (Tanks, Now, Shut) = (tanks, now, new bool[tanks.Length]);
        for (int i = 0; i < tanks.Length; i++) tanks[i].Go(now[i], true);
    }

    public bool Still => Tanks.All(t => t.Still);

    /// <summary>The tank from which it draws after another turn of the wheel.</summary>
    public int Coming
    {
        get
        {
            int next = Source;
            do next = (next + 1) % Tanks.Length; while (Shut[next]);
            return next;
        }
    }

    public void Next()
    {
        if (!Done) Source = Coming;
    }

    /// <summary>How much one stroke into this tank would move now.</summary>
    public int Much(int to) => Done || to == Source || !Still ? 0 : Min(Now[Source], Tanks[to].Holds - Now[to]);
    public bool Can(int to) => Much(to) > 0;

    /// <summary>One stroke into this tank. Returns how much has moved.</summary>
    public int Stroke(int to)
    {
        int much = Much(to);
        if (much == 0) return 0;
        Now[Source] -= much;
        Now[to] += much;
        Strokes++;
        Show();
        return much;
    }

    public void Set(params int[] now)
    {
        if (Done) return;
        now.CopyTo(Now, 0);
        Source = 0;
        Show();
    }

    private void Show() { for (int i = 0; i < Tanks.Length; i++) Tanks[i].Go(Now[i]); }

    /// <summary>For the journey: what is in the tanks, and from which it draws.</summary>
    public string Written => string.Join(",", Now.Append(Source));

    /// <summary>As it was left. Anything that cannot be is ignored, and everything stays as it is.</summary>
    public bool Recall(string written)
    {
        var parts = (written ?? "").Split(',');
        if (Done || parts.Length != Tanks.Length + 1) return false;
        var read = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++) if (!int.TryParse(parts[i], out read[i]) || read[i] < 0) return false;
        int from = read[^1];
        if (from >= Tanks.Length || Shut[from] || read.SkipLast(1).Sum() != Now.Sum()) return false;
        for (int i = 0; i < Tanks.Length; i++) if (read[i] > Tanks[i].Holds) return false;
        for (int i = 0; i < Tanks.Length; i++) Tanks[i].Go(Now[i] = read[i], true);
        Source = from;
        return true;
    }
}

/// <summary>
/// A carriage on two ropes that somebody rides from one end of a long shaft to the other. The weight of the hero sets
/// it going; a red stone at each end calls it.
/// </summary>
public partial class Winch : Node3D
{
    public Vector3 From, To;
    public float Seconds = 13f;
    public bool AtEnd;
    public float Place { get; private set; }
    public bool Moving { get; private set; }
    private AnimatableBody3D _deck;
    private SoundLoop _creak;
    private bool _on, _left = true;
    private float _time, _wait, _from;
    private const float Half = 1.6f;

    public override void _Ready()
    {
        _deck = new AnimatableBody3D { Name = "Deck", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = true };
        _deck.AddToGroup("noclimb");
        _deck.AddToGroup("wood");
        VaultKit.Box(_deck, new Vector3(Half * 2f, .3f, Half * 2f), Vector3.Down * .15f);
        var paint = new Painter(577);
        for (int i = 0; i < 6; i++) paint.Beam(new Vector3(-Half, -.06f, -1.33f + i * .533f), new Vector3(Half, -.06f, -1.33f + i * .533f), .51f, .12f, Mason.Pine * paint.Range(.78f, 1.04f));
        foreach (int s in new[] { -1, 1 })
        {
            paint.Beam(new Vector3(s * 1.5f, -.22f, -Half), new Vector3(s * 1.5f, -.22f, Half), .2f, .24f, Mason.Tar);
            foreach (int e in new[] { -1, 1 }) paint.Shaft(new Vector3(s * 1.5f, 0, e * 1.5f), new Vector3(s * .9f, 3.3f, 0), .05f, .05f, Mason.Iron, 6);
            for (int k = -1; k <= 1; k += 2) paint.Shaft(new Vector3(s * .9f - .07f, 3.4f, k * .5f), new Vector3(s * .9f + .07f, 3.4f, k * .5f), .24f, .24f, Bronze, 12);
        }
        _deck.AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
        AddChild(_deck);
        foreach (int s in new[] { -1, 1 }) paint.Shaft(From + new Vector3(s * .9f, 3.16f, 0), To + new Vector3(s * .9f, 3.16f, 0), .035f, .035f, Mason.Iron, 5);
        AddChild(new MeshInstance3D { Name = "Ropes", Mesh = paint.Bake(House.Look), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _creak = SoundLoop.On(_deck, "clockwork", 0f, Vector3.Up, .4f);
        Place = AtEnd ? 1f : 0f;
        _deck.Position = From.Lerp(To, Place);
    }

    public void Go(bool toEnd)
    {
        if (Moving || Place > .5f == toEnd) return;
        (Moving, _on, _time, _from) = (true, toEnd, 0f, Place);
        Sfx.Play("vane_turn", _deck.GlobalPosition);
        _creak.Level = 1f;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (!Moving)
        {
            if (DungeonDirector.Hero(this) is not { } hero) return;
            var at = _deck.ToLocal(hero.GlobalPosition);
            bool aboard = Abs(at.X) < Half + .2f && Abs(at.Z) < Half + .2f && at.Y is > -.2f and < 1.5f && hero.IsOnFloor();
            if (!aboard) (_left, _wait) = (true, 0f);
            else if (_left && (_wait += dt) > .9f) { _left = false; Go(Place < .5f); }
            return;
        }
        _time += dt;
        float t = Min(1f, _time / Seconds);
        Place = Lerp(_from, _on ? 1f : 0f, t * t * (3f - 2f * t));
        _deck.Position = From.Lerp(To, Place);
        if (t < 1f) return;
        Moving = false;
        _creak.Level = 0f;
        Sfx.Play("stone_stop", _deck.GlobalPosition);
        DungeonDirector.Rumble(this, .06f, 40f);
    }
}

/// <summary>A water wheel that turns about its Z axis: twelve paddles, and one of them is red.</summary>
public partial class MillWheel : Node3D
{
    public float R = 6f, Wide = 5f;
    /// <summary>It stands in the way itself. The big ones have a body from their room, or nobody gets near them.</summary>
    public bool Firm;
    /// <summary>Turns per second it tries to reach. The sign is its direction.</summary>
    public float Want;
    public float Speed { get; private set; }
    private Node3D _wheel;
    private SoundLoop _creak;

    public override void _Ready()
    {
        AddChild(_wheel = new Node3D());
        if (Firm)
        {
            var body = new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0 };
            body.AddToGroup("noclimb");
            body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = R, Height = Wide }, Rotation = new Vector3(Pi / 2f, 0, 0) });
            AddChild(body);
        }
        var paint = new Painter(578);
        const int parts = 24;
        for (int i = 0; i < parts; i++)
        {
            float a = i * Tau / parts, b = (i + 1) * Tau / parts;
            Vector3 P(float t, float r, float z) => new(Cos(t) * r, Sin(t) * r, z);
            foreach (int s in new[] { -1, 1 })
            {
                float z = s * Wide * .42f;
                paint.Beam(P(a, R * .92f, z), P(b, R * .92f, z), R * .1f, .16f, Mason.Oak * paint.Range(.7f, .95f), Vector3.Back.Cross(P(b, 1f, 0) - P(a, 1f, 0)));
                if (i % 4 == 0) paint.Beam(P(a, .3f, z), P(a, R * .9f, z), .24f, .2f, Mason.Tar);
            }
            if (i % 2 != 0) continue;
            var col = i == 0 ? Mason.Red : Mason.Pine * paint.Range(.66f, .9f);
            paint.Beam(P(a, R * .97f, -Wide / 2f), P(a, R * .97f, Wide / 2f), R * .2f, .1f, col, P(a, 1f, 0));
        }
        paint.Shaft(new Vector3(0, 0, -Wide * .62f), new Vector3(0, 0, Wide * .62f), R * .07f, R * .07f, Mason.Iron, 12);
        foreach (int s in new[] { -1, 1 }) paint.Shaft(new Vector3(0, 0, s * Wide * .42f - .14f), new Vector3(0, 0, s * Wide * .42f + .14f), R * .14f, R * .14f, Bronze, 14);
        _wheel.AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided });
        _creak = SoundLoop.On(this, "clockwork", 0f, Vector3.Zero, .6f);
        _creak.Pitch = _creak.PitchScale = .6f;
        Speed = Want;
    }

    public override void _PhysicsProcess(double delta)
    {
        Speed = MoveToward(Speed, Want, (float)delta * .05f);
        _wheel.RotateZ(Speed * Tau * (float)delta);
        _creak.Level = Clamp(Abs(Speed) * 14f, 0f, 1f);
    }
}
