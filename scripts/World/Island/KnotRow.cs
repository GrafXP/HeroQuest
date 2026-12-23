using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.World.Island;

/// <summary>
/// Three knots in the roots of the eastern ridge. They only stand in one line when seen from one spot, and only a
/// spear goes through all of them. Then the fist of roots behind them opens and lets go of what it holds.
/// </summary>
public partial class KnotRow : Node3D
{
    public const float Radius = .95f;
    public string Id = "";
    /// <summary>In world space.</summary>
    public Vector3[] Knots;
    public Vector3 Fist;
    public Mesh Knot, Finger;
    public Pickup.Treasure Gift = Pickup.Treasure.HeartVessel;

    public bool Broken { get; private set; }
    public int Struck { get; private set; }
    private RootKnot[] _knots;
    private readonly Node3D[] _fingers = new Node3D[7];
    private ulong _throw;
    private int _mask;
    private float _wait;
    private bool _told;

    public override void _Ready()
    {
        Broken = GameState.Done.Contains(Id);
        _knots = new RootKnot[Knots.Length];
        for (int i = 0; i < Knots.Length && !Broken; i++) AddChild(_knots[i] = new RootKnot { Name = $"Knot{i + 1}", Row = this, Index = i, Face = Knot, Position = Knots[i] });
        for (int i = 0; i < _fingers.Length; i++)
        {
            AddChild(_fingers[i] = new Node3D { Position = Fist + Painter.Radial(i * Mathf.Tau / 7f) * 1.05f, Rotation = new Vector3(0, -i * Mathf.Tau / 7f, 0) });
            _fingers[i].AddChild(new MeshInstance3D { Mesh = Finger });
            Bend(i, Broken ? 1f : 0f);
        }
        if (Broken) { Offer(); return; }
        var shut = new StaticBody3D { Name = "Fist", CollisionLayer = Layers.World, CollisionMask = 0, Position = Fist };
        VaultKit.Cylinder(shut, 1.35f, 2.6f);
        AddChild(shut);
    }

    /// <summary>A finger points in, or lies on the ground.</summary>
    private void Bend(int i, float open) => _fingers[i].Rotation = _fingers[i].Rotation with { Z = Mathf.Lerp(0f, -1.35f, open) };

    private void Offer() => AddChild(new Pickup { Name = "KnotTreasure", Kind = Gift, Id = Id + "_gift", Position = Fist });

    /// <summary>Returns whether it burns from this blow.</summary>
    internal bool Hit(int index, in HitInfo hit)
    {
        if (Broken || hit.Weapon != WeaponId.Spear || !hit.Ranged || hit.Returning) return false;
        ulong flight = 0;
        foreach (var node in GetTree().GetNodesInGroup("thrown")) flight = node.GetInstanceId();
        if (flight != _throw || _wait <= 0f) (_throw, _mask) = (flight, 0);
        _mask |= 1 << index;
        Struck = System.Numerics.BitOperations.PopCount((uint)_mask);
        _wait = 1.2f;
        if (Struck == _knots.Length) Untie();
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Broken || _wait <= 0f || (_wait -= (float)delta) > 0f) return;
        _mask = 0;
        if (_told) return;
        _told = true;
        DungeonDirector.Hud(this)?.Whisper("The others have not noticed. From somewhere up here they must stand in one line.");
    }

    private void Untie()
    {
        Broken = true;
        GameState.Finish(Id);
        for (int i = 0; i < _knots.Length; i++)
        {
            var knot = _knots[i];
            float pitch = 1f - i * .14f;
            var burst = CreateTween();
            burst.TweenInterval(.3f + i * .22f);
            burst.TweenCallback(Callable.From(() =>
            {
                Sfx.Play("rope_cut", knot.GlobalPosition, 2f, pitch * .7f);
                for (int k = 0; k < 2; k++) VaultKit.Shatter(this, knot.GlobalPosition, k == 0 ? new Color("8a6142") : TheSink.Signs[3], 24, 5f, k == 1);
                knot.QueueFree();
            }));
        }
        var open = CreateTween();
        open.SetProcessMode(Tween.TweenProcessMode.Physics);
        open.TweenInterval(1.5f);
        open.TweenCallback(Callable.From(() =>
        {
            Sfx.Play("bridge_fall", Fist + Vector3.Up, -6f, 1.3f);
            GetNode("Fist").QueueFree();
        }));
        open.TweenMethod(Callable.From<float>(t => { for (int i = 0; i < _fingers.Length; i++) Bend(i, Mathf.Clamp(t * 1.5f - i % 3 * .2f, 0f, 1f)); }), 0f, 1f, 1.6f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        open.TweenCallback(Callable.From(() => { Music.Sting("solved"); Offer(); }));
    }
}

/// <summary>A lump of roots with something red in it.</summary>
public partial class RootKnot : StaticBody3D, IHittable, INamed
{
    public KnotRow Row;
    public int Index;
    public Mesh Face;
    public string Label => "Knot";
    private ShaderMaterial _heart;
    private float _bright, _time;

    public override void _Ready()
    {
        CollisionLayer = Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("hittable");
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = KnotRow.Radius } });
        AddChild(new MeshInstance3D { Mesh = Face, Rotation = new Vector3(0, Index * 2.1f, Index * .7f) });
        _heart = VaultKit.Pigment(TheSink.Signs[3], .6f);
        AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .5f, Height = 1f, RadialSegments = 14, Rings = 7, Material = _heart } });
    }

    public bool TakeHit(in HitInfo hit)
    {
        Sfx.Play("arrow_stone", GlobalPosition, 0f, .7f);
        VaultKit.Shatter(GetParent(), GlobalPosition, new Color("8a6142"), 8, 3f);
        if (Row.Hit(Index, hit)) _bright = 1f;
        return true;
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _bright = Mathf.MoveToward(_bright, 0f, (float)delta * .8f);
        _heart.SetShaderParameter("glow", .5f + .25f * Mathf.Sin(_time * 1.7f + Index) + 3f * _bright);
    }
}
