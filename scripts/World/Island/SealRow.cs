using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.World.Island;

/// <summary>
/// Five seals that hang one behind the other. Every blow makes them ring. They only break when one and the
/// same throw goes through all five, and the spear is the only weapon that does not stop at the first.
/// </summary>
public partial class SealRow : Node3D
{
    public const float Radius = 1.15f, Height = 3.1f;
    public const string Id = "five_seals";

    /// <summary>Metres between two seals, towards +Z.</summary>
    public float Step = 5f;
    public readonly Mesh[] Faces = new Mesh[5];
    public IMechanism Target;
    public bool Broken { get; private set; }
    /// <summary>How many the last throw has gone through.</summary>
    public int Struck { get; private set; }

    private readonly HangingSeal[] _seals = new HangingSeal[5];
    private ulong _throw;
    private int _mask;
    private float _wait;
    private bool _told;

    public override void _Ready()
    {
        if (GameState.Done.Contains(Id)) { Broken = true; return; }
        for (int i = 0; i < 5; i++)
            AddChild(_seals[i] = new HangingSeal { Name = $"Seal{i + 1}", Row = this, Index = i, Face = Faces[i], Position = new Vector3(0, Height, i * Step) });
    }

    /// <summary>Returns whether the seal glows from this blow.</summary>
    internal bool Hit(int index, in HitInfo hit)
    {
        if (Broken || hit.Weapon != WeaponId.Spear || !hit.Ranged || hit.Returning) return false;
        ulong flight = 0;
        foreach (var node in GetTree().GetNodesInGroup("thrown")) flight = node.GetInstanceId();
        if (flight != _throw || _wait <= 0f) (_throw, _mask) = (flight, 0);
        _mask |= 1 << index;
        Struck = System.Numerics.BitOperations.PopCount((uint)_mask);
        _wait = 1.3f;
        if (Struck == 5) Break();
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Broken || _wait <= 0f || (_wait -= (float)delta) > 0f) return;
        foreach (var seal in _seals) seal.Quiet();
        _mask = 0;
        if (_told) return;
        _told = true;
        DungeonDirector.Hud(this)?.Whisper(Struck > 2 ? "They answered each other, almost to the last. Straighter." : "It sings, and falls silent before the others have heard it.");
    }

    private void Break()
    {
        Broken = true;
        GameState.Done.Add(Id);
        for (int i = 0; i < 5; i++)
        {
            var seal = _seals[i];
            float pitch = new[] { .5f, .561f, .667f, .749f, 1f }[i];
            After(.45f + i * .16f, () =>
            {
                Sfx.Play("bell_small", seal.GlobalPosition, 4f, pitch);
                Sfx.Play("wall_break", seal.GlobalPosition, -9f, 1.5f);
                for (int k = 0; k < 3; k++) VaultKit.Shatter(this, seal.GlobalPosition + Painter.Radial(k * 2.1f) * .4f, TheSink.Signs[seal.Index], 22, 6f, true);
                VaultKit.Shatter(this, seal.GlobalPosition, new Color("b57a35"), 30, 5f);
                seal.QueueFree();
            });
        }
        After(2f, () =>
        {
            Music.Sting("solved");
            Target?.Set(true);
        });
    }

    /// <summary>Does something a little later, unless this place is gone by then.</summary>
    private void After(float seconds, System.Action act)
    {
        var wait = CreateTween();
        wait.TweenInterval(seconds);
        wait.TweenCallback(Callable.From(act));
    }
}

/// <summary>One of them: a bronze disc on a chain that sways in the wind of the hole.</summary>
public partial class HangingSeal : StaticBody3D, IHittable, INamed
{
    public SealRow Row;
    public int Index;
    public Mesh Face;
    public string Label => "Seal";
    private Node3D _pivot;
    private MeshInstance3D _glow;
    private ShaderMaterial _light;
    private float _swing, _time, _bright;
    private bool _lit;

    public override void _Ready()
    {
        // Blows and throws strike it, the hero walks through below.
        CollisionLayer = Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("hittable");
        AddChild(_pivot = new Node3D { Position = Vector3.Up * 2.4f });
        ShaderMaterial Paint() => new() { Shader = GD.Load<Shader>("res://shaders/seal.gdshader") };
        _pivot.AddChild(new MeshInstance3D { Mesh = Face, MaterialOverride = Paint(), Position = Vector3.Down * 2.4f });
        for (float y = SealRow.Radius; y < 2.4f; y += .5f) VaultKit.Make("Chain", _pivot, Vector3.Down * (2.4f - y));
        // A hoop that lights up in its colour when it rings.
        _light = Paint();
        _light.SetShaderParameter("pigment", TheSink.Signs[Index]);
        _pivot.AddChild(_glow = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = SealRow.Radius - .02f, OuterRadius = SealRow.Radius + .1f, Rings = 28, RingSegments = 6, Material = _light },
            Position = Vector3.Down * 2.4f, Rotation = new Vector3(Mathf.Pi / 2f, 0, 0),
        });
        AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = SealRow.Radius, Height = .3f }, Rotation = new Vector3(Mathf.Pi / 2f, 0, 0) });
    }

    public bool TakeHit(in HitInfo hit)
    {
        (_swing, _time) = (1f, 0f);
        Sfx.Play("bell_small", GlobalPosition, 1f, new[] { .5f, .561f, .667f, .749f, 1f }[Index]);
        _bright = 1f;
        _lit = Row.Hit(Index, hit);
        return true;
    }

    public void Quiet() => _lit = false;

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        _swing = Mathf.MoveToward(_swing, 0f, dt * .35f);
        _bright = Mathf.MoveToward(_bright, _lit ? 1f : 0f, dt * 1.6f);
        _pivot.Rotation = new Vector3(.16f * _swing * Mathf.Sin(_time * 5f) + .012f * Mathf.Sin(_time * 1.1f + Index), 0, .014f * Mathf.Sin(_time * .8f + Index * 1.7f));
        _light.SetShaderParameter("glow", .2f + 3f * _bright);
    }
}
