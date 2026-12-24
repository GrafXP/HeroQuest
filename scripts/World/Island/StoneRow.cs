using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;

namespace HeroQuest.World.Island;

/// <summary>
/// Three tall stones with a hole in each. In the evening the sun finds all three holes at once and lays a spot of light
/// on a low stone in front of them. Whoever stands there sees what the sun sees, and a spear flies the same way. Then
/// the stones answer, and the slab over a grave gives way.
/// </summary>
public partial class StoneRow : Node3D
{
    public const float Radius = .86f;
    public string Id = "";
    /// <summary>In world space: the middles of the holes, the grave, and where the light falls on the low stone.</summary>
    public Vector3[] Holes;
    public Vector3 Grave, Spot;
    /// <summary>From there towards the sun.</summary>
    public Vector3 Sun;
    public float Hour;
    /// <summary>The slab over the grave, painted around its hinge.</summary>
    public Mesh Slab;
    public Vector3 Hinge;
    public float Turn;

    public bool Broken { get; private set; }
    public int Struck => _flight.Struck;
    /// <summary>How bright the evening shines through the holes, 0 to 1.</summary>
    public float Shine { get; private set; }
    private readonly Flight _flight = new();
    private HoleTarget[] _holes;
    private Node3D _slab;
    private StaticBody3D _shut;
    private MeshInstance3D _ray, _spot;
    private ShaderMaterial _light, _pool;
    private bool _told;

    public override void _Ready()
    {
        Broken = GameState.Done.Contains(Id);
        _holes = new HoleTarget[Holes.Length];
        // The stones stand upright, only the line through them climbs.
        var back = Basis.LookingAt((-Sun with { Y = 0 }).Normalized(), Vector3.Up);
        for (int i = 0; i < Holes.Length; i++) AddChild(_holes[i] = new HoleTarget { Name = $"Hole{i + 1}", Row = this, Index = i, Transform = new Transform3D(back, Holes[i]) });
        AddChild(_slab = new Node3D { Name = "Slab", Position = Hinge, Rotation = new Vector3(0, Turn, Broken ? 1.9f : 0f) });
        _slab.AddChild(new MeshInstance3D { Mesh = Slab, VisibilityRangeEnd = 260f });
        if (Broken) Offer();
        else
        {
            AddChild(_shut = new StaticBody3D { Name = "Shut", CollisionLayer = Layers.World, CollisionMask = 0, Position = Grave });
            VaultKit.Box(_shut, new Vector3(2.2f, .5f, 1.5f), Vector3.Up * .2f);
        }
        // The evening: a long ray through all of them, and a spot of light on the stone where it ends.
        _light = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/lightbeam.gdshader") };
        _light.SetShaderParameter("tint", new Color(1f, .66f, .34f));
        float length = Holes[^1].DistanceTo(Spot) + 9f;
        AddChild(_ray = new MeshInstance3D { Name = "Ray", Mesh = new CylinderMesh { TopRadius = .5f, BottomRadius = .5f, Height = length, RadialSegments = 14, Rings = 1, CapTop = false, CapBottom = false, Material = _light }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
        _ray.Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, Sun)), Spot + Sun * length / 2f);
        _pool = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/lightbeam.gdshader") };
        _pool.SetShaderParameter("tint", new Color(1f, .7f, .4f));
        AddChild(_spot = new MeshInstance3D { Name = "Spot", Mesh = new CylinderMesh { TopRadius = .62f, BottomRadius = .62f, Height = .012f, RadialSegments = 26, Material = _pool }, Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, (Sun with { Y = 0 }).Normalized())), Spot), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
    }

    private void Offer() => AddChild(new Pickup { Name = "RowTreasure", Kind = Pickup.Treasure.HeartVessel, Id = Id + "_gift", Position = Grave + Vector3.Up * .1f });

    /// <summary>Where a spear flies if it is to go through all of them, or the point itself if the hero stands somewhere else.</summary>
    internal Vector3 Through(Vector3 from, Vector3 at)
    {
        var way = (Holes[^1] - from).Normalized();
        foreach (var hole in Holes)
        {
            var off = hole - from;
            if ((off - way * off.Dot(way)).Length() > Radius * .72f) return at;
        }
        return Holes[^1];
    }

    internal bool Hit(int index, in HitInfo hit)
    {
        if (Broken || !_flight.Hit(this, index, hit)) return false;
        if (Struck == _holes.Length) Answer();
        return true;
    }

    public override void _Process(double delta)
    {
        float hour = DayNight.Of(this)?.Hour ?? 12f;
        Shine = 1f - SmoothStep(.18f, .62f, Abs(hour - Hour));
        _ray.Visible = _spot.Visible = Shine > .01f;
        if (!_ray.Visible) return;
        _light.SetShaderParameter("power", .5f * Shine);
        _pool.SetShaderParameter("power", 1.5f * Shine);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Broken || !_flight.Fades((float)delta) || _told) return;
        _told = true;
        DungeonDirector.Hud(this)?.Whisper("The stone hums, and the others do not. In the evening the sun finds all three holes at once.");
    }

    private void Answer()
    {
        Broken = true;
        GameState.Finish(Id);
        foreach (var hole in _holes) hole.Keep();
        var act = CreateTween();
        act.SetProcessMode(Tween.TweenProcessMode.Physics);
        act.TweenInterval(.7f);
        act.TweenCallback(Callable.From(() => { Sfx.Play("stone_answer", Holes[1], 4f); DungeonDirector.Rumble(this, .16f, 40f); }));
        act.TweenInterval(1.1f);
        act.TweenCallback(Callable.From(() => { Sfx.Play("stone_slide", Grave, 2f, .7f); _shut?.QueueFree(); }));
        act.TweenProperty(_slab, "rotation:z", 1.9f, 1.5f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
        act.TweenCallback(Callable.From(() => { Fx.Dust(this, Grave + Vector3.Up * .3f, 1.6f); Music.Sting("solved"); Offer(); }));
    }
}

/// <summary>The hole in one of the stones.</summary>
public partial class HoleTarget : StaticBody3D, IHittable, INamed, ISkewered
{
    public StoneRow Row;
    public int Index;
    public string Label => "Stone with a Hole";
    private ShaderMaterial _rim;
    private float _bright;
    private bool _kept;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask) = (Layers.Hittable, 0);
        AddToGroup("hittable");
        AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = StoneRow.Radius, Height = .3f }, Rotation = new Vector3(Pi / 2f, 0, 0) });
        _rim = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/seal.gdshader") };
        _rim.SetShaderParameter("pigment", TheSink.Signs[4]);
        _kept = Row.Broken;
        foreach (int s in new[] { -1, 1 })
            AddChild(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = StoneRow.Radius - .035f, OuterRadius = StoneRow.Radius + .025f, Rings = 28, RingSegments = 6 }, MaterialOverride = _rim, Position = new Vector3(0, 0, s * .42f), Rotation = new Vector3(Pi / 2f, 0, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    public Vector3 Through(Vector3 from, Vector3 at) => Row.Through(from, at);
    public void Keep() => _kept = true;

    public bool TakeHit(in HitInfo hit)
    {
        Sfx.Play("stone_hum", GlobalPosition, 0f, new[] { .84f, 1f, 1.19f }[Index]);
        _bright = Row.Hit(Index, hit) ? 1f : Max(_bright, .35f);
        return true;
    }

    public override void _Process(double delta)
    {
        _bright = MoveToward(_bright, _kept ? .8f : 0f, (float)delta * .7f);
        _rim.SetShaderParameter("glow", .05f + 3f * _bright);
    }
}
