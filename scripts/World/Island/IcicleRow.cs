using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;

namespace HeroQuest.World.Island;

/// <summary>
/// Three icicles below an old water channel, one behind the other, and something violet is frozen into each. A blow
/// makes them ring. Only one and the same throw of the spear through all three breaks them, and with them the bell of
/// ice at the end of the row.
/// </summary>
public partial class IcicleRow : Node3D
{
    public const float Radius = .92f;
    public string Id = "";
    /// <summary>In world space: what is frozen in them, and the ground under the bell.</summary>
    public Vector3[] Hearts;
    public Vector3 Hollow;
    /// <summary>Painted around their hearts.</summary>
    public Mesh[] Shapes;
    public Mesh Bell;
    public ShaderMaterial Ice;

    public bool Broken { get; private set; }
    public int Struck => _flight.Struck;
    private readonly Flight _flight = new();
    private Icicle[] _icicles;
    private StaticBody3D _bell;
    private bool _told;

    public override void _Ready()
    {
        Broken = GameState.Done.Contains(Id);
        if (Broken) { Offer(); return; }
        _icicles = new Icicle[Hearts.Length];
        for (int i = 0; i < Hearts.Length; i++) AddChild(_icicles[i] = new Icicle { Name = $"Icicle{i + 1}", Row = this, Index = i, Shape = Shapes[i], Ice = (ShaderMaterial)Ice.Duplicate(), Position = Hearts[i] });
        AddChild(_bell = new StaticBody3D { Name = "Bell", CollisionLayer = Layers.World, CollisionMask = 0, Position = Hollow });
        _bell.AddToGroup("noclimb");
        _bell.AddChild(new MeshInstance3D { Mesh = Bell, MaterialOverride = Ice, VisibilityRangeEnd = 420f });
        _bell.AddChild(new CollisionShape3D { Shape = Bell.CreateConvexShape() });
    }

    private void Offer() => AddChild(new Pickup { Name = "IceTreasure", Kind = Pickup.Treasure.BreathVessel, Id = Id + "_gift", Position = Hollow + Vector3.Up * .36f });

    /// <summary>Returns whether it burns from this blow.</summary>
    internal bool Hit(int index, in HitInfo hit)
    {
        if (Broken || !_flight.Hit(this, index, hit)) return false;
        if (Struck == _icicles.Length) Shatter();
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Broken || !_flight.Fades((float)delta) || _told) return;
        _told = true;
        DungeonDirector.Hud(this)?.Whisper("They ring one after the other, and the last one stays silent. All three must hear the same throw.");
    }

    private void Shatter()
    {
        Broken = true;
        GameState.Finish(Id);
        for (int i = 0; i < _icicles.Length; i++)
        {
            var icicle = _icicles[i];
            float pitch = 1f + i * .12f;
            After(.25f + i * .2f, () =>
            {
                Sfx.Play("ice_break", icicle.GlobalPosition, 0f, pitch);
                for (int k = -1; k <= 2; k++) VaultKit.Shatter(this, icicle.GlobalPosition + Vector3.Up * k * 1.1f, new Color("b9deea"), 22, 5f);
                VaultKit.Shatter(this, icicle.GlobalPosition, TheSink.Signs[4], 20, 4f, true);
                icicle.QueueFree();
            });
        }
        After(1.5f, () =>
        {
            Sfx.Play("ice_break", Hollow + Vector3.Up, 3f, .7f);
            DungeonDirector.Rumble(this, .12f, 40f);
            for (int k = 0; k < 6; k++) VaultKit.Shatter(this, Hollow + Painter.Radial(k * 1.05f) * 1.4f + Vector3.Up * (.5f + k % 3 * .8f), new Color("cfeaf2"), 20, 5f);
            _bell.QueueFree();
            Music.Sting("solved");
            Offer();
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

/// <summary>One of them.</summary>
public partial class Icicle : StaticBody3D, IHittable, INamed
{
    public IcicleRow Row;
    public int Index;
    public Mesh Shape;
    public ShaderMaterial Ice;
    public string Label => "Icicle";
    private float _bright, _time;

    public override void _Ready()
    {
        // Blows and throws strike its heart. Nobody walks through the rest of it.
        CollisionLayer = Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("hittable");
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = IcicleRow.Radius } });
        AddChild(new MeshInstance3D { Mesh = Shape, MaterialOverride = Ice, VisibilityRangeEnd = 420f });
        AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .3f, Height = .9f, RadialSegments = 10, Rings = 5, Material = VaultKit.Pigment(TheSink.Signs[4], 1.6f) }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        var foot = new StaticBody3D { Name = "Foot", CollisionLayer = Layers.Grille, CollisionMask = 0 };
        foot.AddToGroup("noclimb");
        AddChild(foot);
        VaultKit.Cylinder(foot, .5f, 6f, -2.6f);
    }

    public bool TakeHit(in HitInfo hit)
    {
        Sfx.Play("ice_ring", GlobalPosition, 0f, new[] { .84f, 1f, 1.19f }[Index]);
        VaultKit.Shatter(GetParent(), GlobalPosition, new Color("cfeaf2"), 8, 3f);
        _bright = Row.Hit(Index, hit) ? 1f : Mathf.Max(_bright, .35f);
        return true;
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _bright = Mathf.MoveToward(_bright, 0f, (float)delta * .7f);
        Ice.SetShaderParameter("glow", .55f + .2f * Mathf.Sin(_time * 1.3f + Index * 2f) + 2.6f * _bright);
    }
}
