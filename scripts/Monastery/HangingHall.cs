using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Monastery;

/// <summary>
/// The dining hall that hangs from one rope in the middle of the refectory. Two brakes hold it. Each one that is
/// released lets one side sag, and with both of them gone it sinks, as heavy as it is, and pulls other things up.
/// The origin is the middle of its floor.
/// </summary>
public partial class HangingHall : AnimatableBody3D
{
    public const float Long = 13.5f, Wide = 9f;

    /// <summary>Height of the wheel above the lowest place.</summary>
    public Vector3 Wheel;
    /// <summary>The kitchen holds the south side, the laundry the north side.</summary>
    public bool South = true, North = true;
    /// <summary>Metres still to go, and the height it is at now.</summary>
    public bool Moving { get; private set; }
    public float Height { get; private set; }
    public event System.Action Arrived;

    private Node3D _lamps;
    private const float LampRope = 4.85f;
    private readonly MeshInstance3D[] _cups = new MeshInstance3D[14];
    private MeshInstance3D _rope;
    private SoundLoop _creak;
    private float _from, _to, _time, _seconds, _tilt, _clock;
    private Vector3 _foot;

    public override void _Ready()
    {
        CollisionLayer = Layers.World;
        CollisionMask = 0;
        SyncToPhysics = true;
        AddToGroup("noclimb");
        AddToGroup("wood");
        _foot = Position;
        Height = Position.Y;
        VaultKit.Box(this, new Vector3(Long, .5f, Wide), Vector3.Down * .25f);
        foreach (int s in new[] { -1, 1 }) VaultKit.Box(this, new Vector3(8.4f, .78f, 1.1f), new Vector3(0, .39f, s * 2.1f));

        var paint = new Painter(404);
        Color oak = Mason.Oak, tar = Mason.Tar, copper = Mason.Copper;
        for (int i = 0; i < 27; i++) paint.Block(new Vector3((i - 13) * .5f, -.12f, 0), new Vector3(.48f, .12f, Wide), oak * paint.Range(.84f, 1.1f), rough: .006f);
        foreach (float z in new[] { -4f, -1.4f, 1.4f, 4f }) paint.Beam(new Vector3(-Long / 2f, -.3f, z), new Vector3(Long / 2f, -.3f, z), .34f, .36f, tar);
        foreach (int s in new[] { -1, 1 })
        {
            paint.Beam(new Vector3(s * Long / 2f, -.18f, -Wide / 2f), new Vector3(s * Long / 2f, -.18f, Wide / 2f), .24f, .5f, copper);
            paint.Beam(new Vector3(-Long / 2f, -.18f, s * Wide / 2f), new Vector3(Long / 2f, -.18f, s * Wide / 2f), .24f, .5f, copper);
        }
        // Corner posts, a frame on top of them, and four stays to the hook.
        var hook = Up(7.2f);
        foreach (int a in new[] { -1, 1 })
            foreach (int b in new[] { -1, 1 })
            {
                var foot = new Vector3(a * (Long / 2f - .2f), 0, b * (Wide / 2f - .2f));
                paint.Block(foot, new Vector3(.26f, 3.1f, .26f), oak * .9f, rough: .006f);
                paint.Block(foot + Up(3f), new Vector3(.42f, .2f, .42f), copper, rough: .004f);
                paint.Shaft(foot + Up(3.15f), hook, .05f, .05f, Mason.Rope, 6);
                paint.Shaft(foot + Up(3.1f), foot + Up(3.5f), .14f, .05f, copper, 8);
            }
        // On both sides a rope from stay to stay, for a lantern.
        foreach (int s in new[] { -1, 1 })
            foreach (int b in new[] { -1, 1 })
            {
                var stay = new Vector3(s * (Long / 2f - .2f), 3.15f, b * (Wide / 2f - .2f)).Lerp(hook, 1f - 3.4f / (Long / 2f - .2f));
                paint.Shaft(stay, new Vector3(s * 3.4f, LampRope, 0), .035f, .035f, Mason.Rope, 5);
            }
        foreach (int s in new[] { -1, 1 })
        {
            paint.Beam(new Vector3(-Long / 2f + .2f, 2.95f, s * (Wide / 2f - .2f)), new Vector3(Long / 2f - .2f, 2.95f, s * (Wide / 2f - .2f)), .2f, .24f, tar);
            paint.Beam(new Vector3(s * (Long / 2f - .2f), 2.95f, -Wide / 2f + .2f), new Vector3(s * (Long / 2f - .2f), 2.95f, Wide / 2f - .2f), .2f, .24f, tar);
            // A strip of cloth between the posts.
            for (int i = 0; i < 9; i++)
            {
                float x = (i - 4) * 1.4f;
                paint.Quad(new Vector3(x - .66f, 2.86f, s * (Wide / 2f - .2f)), new Vector3(x + .66f, 2.86f, s * (Wide / 2f - .2f)), new Vector3(x + .5f, 2.36f, s * (Wide / 2f - .16f)), new Vector3(x - .5f, 2.36f, s * (Wide / 2f - .16f)), i % 2 == 0 ? Mason.Teal : Mason.Lime, .25f);
            }
        }
        paint.Shaft(hook - Up(.3f), hook + Up(.5f), .3f, .16f, copper, 10);
        // Two long tables, benches, and what was left on them.
        foreach (int s in new[] { -1, 1 })
        {
            float z = s * 2.1f;
            paint.Block(new Vector3(0, .66f, z), new Vector3(8.6f, .12f, 1.15f), oak * 1.12f, rough: .006f);
            foreach (float x in new[] { -3.6f, -1.2f, 1.2f, 3.6f }) paint.Block(new Vector3(x, 0, z), new Vector3(.2f, .68f, .8f), tar, rough: .006f);
            foreach (int e in new[] { -1, 1 })
            {
                paint.Block(new Vector3(0, .36f, z + e * 1.02f), new Vector3(8.2f, .1f, .36f), oak * .9f, rough: .006f);
                foreach (float x in new[] { -3.4f, 0f, 3.4f }) paint.Block(new Vector3(x, 0, z + e * 1.02f), new Vector3(.12f, .38f, .28f), tar, rough: .004f);
            }
            for (int i = 0; i < 12; i++)
            {
                var at = new Vector3((i / 2 - 2.5f) * 1.42f + paint.Range(-.12f, .12f), .78f, z + (i % 2 == 0 ? -.33f : .33f));
                bool turned = paint.Range(0, 1) < .25f;
                var clay = Paint(i % 3 == 0 ? "c98a5a" : "d9c7a0");
                paint.Shaft(at, at + Up(.12f), turned ? .19f : .1f, turned ? .1f : .19f, clay, 12);
                if (!turned) paint.Ring(at + Up(.122f), .165f, .165f, Mason.Ink, 12);
                paint.Shaft(at + new Vector3(.3f, 0, 0), at + new Vector3(.3f, .16f, 0), .06f, .07f, Mason.Copper, 8);
            }
        }
        AddChild(new MeshInstance3D { Name = "Hall", Mesh = paint.Bake(Coat), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided });
        AddChild(_lamps = new Node3D { Name = "Lamps", Position = Up(LampRope) });
        foreach (int s in new[] { -1, 1 })
        {
            // From the rope between the stays, on which it hangs plumb.
            var at = new Vector3(s * 3.4f, 2.3f - LampRope, 0);
            paint.Shaft(at - Up(.03f), at with { Y = 0f }, .025f, .025f, Mason.Rope, 5);
            VaultKit.Make("Lantern", _lamps, at);
            VaultKit.Light(_lamps, at - Up(.4f), new Color("ffc27a"), 9f, 1.9f);
        }
        _lamps.AddChild(new MeshInstance3D { Name = "Cords", Mesh = paint.Bake(Coat) });
        // Cups on hooks under the floor. They hang level, however crooked the hall is.
        paint.Shaft(Up(.16f), Up(.02f), .02f, .02f, Mason.Iron, 5);
        paint.Shaft(Vector3.Zero, Up(-.16f), .06f, .085f, copper, 10);
        paint.Shaft(Up(-.16f), Up(-.19f), .085f, .05f, copper * .8f, 10);
        var cup = paint.Bake(Coat);
        for (int i = 0; i < _cups.Length; i++) AddChild(_cups[i] = new MeshInstance3D { Mesh = cup, Position = new Vector3((i / 2 - 3) * 1.8f, -.64f, i % 2 == 0 ? -2.7f : 2.7f) });
        GetParent().AddChild(_rope = new MeshInstance3D
        {
            Name = "GreatRope", Mesh = new CylinderMesh { TopRadius = .11f, BottomRadius = .11f, Height = 1f, RadialSegments = 8, Rings = 1, Material = VaultKit.Pigment(new Color("c79a5b")) }, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off,
        });
        _creak = SoundLoop.On(this, "clockwork", 0f, Up(5f), .6f);
        _creak.Pitch = _creak.PitchScale = .55f;
        _tilt = Lean;
        Settle();
    }

    private static ShaderMaterial _coat;
    private static ShaderMaterial Coat => _coat ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };

    /// <summary>The side without a brake sags.</summary>
    private float Lean => South == North ? 0f : South ? -.075f : .075f;

    /// <summary>Lets it down, or up, to another height.</summary>
    public void Go(float height, float seconds)
    {
        (_from, _to, _time, _seconds, Moving) = (Height, height, 0f, seconds, true);
        Sfx.Play("vane_turn", GlobalPosition, 3f, .55f);
        DungeonDirector.Rumble(this, .12f, 45f);
    }

    /// <summary>Where it was left on an earlier visit.</summary>
    public void Set(float height)
    {
        Height = height;
        Settle();
        ResetPhysicsInterpolation();
    }

    public void Release(bool south)
    {
        if (south) South = false;
        else North = false;
        Sfx.Play("bridge_fall", GlobalPosition, -5f, 1.1f);
        DungeonDirector.Rumble(this, .14f, 60f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _clock += dt;
        _tilt = Lerp(_tilt, Lean, 1f - Exp(-2.2f * dt));
        if (Moving)
        {
            _time += dt;
            float t = Min(1f, _time / _seconds);
            Height = Lerp(_from, _to, t * t * (3f - 2f * t));
            _creak.Level = 1f;
            if (t >= 1f)
            {
                Moving = false;
                _creak.Level = 0f;
                Sfx.Play("stone_stop", GlobalPosition, 2f, .6f);
                DungeonDirector.Rumble(this, .16f, 45f);
                Arrived?.Invoke();
            }
        }
        Settle();
    }

    private void Settle()
    {
        // It never hangs quite still.
        float swing = .006f * Sin(_clock * .7f);
        Transform = new Transform3D(Basis.FromEuler(new Vector3(_tilt + swing, 0, .004f * Sin(_clock * .53f))), _foot with { Y = Height });
        float low = Height + 7.5f, high = Wheel.Y;
        _rope.Position = new Vector3(_foot.X, (low + high) / 2f, _foot.Z);
        _rope.Scale = new Vector3(1f, Max(.05f, high - low), 1f);
        if (_lamps != null) _lamps.Rotation = new Vector3(-_tilt, 0, 0);
        for (int i = 0; i < _cups.Length; i++)
            if (_cups[i] != null) _cups[i].Rotation = new Vector3(-_tilt + .05f * Sin(_clock * 2f + i), 0, .04f * Sin(_clock * 1.7f + i * 2f));
    }
}
