using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Combat;
using static Godot.Mathf;

namespace HeroQuest.Lighthouse;

/// <summary>Something that light can meet: a mirror, a prism, a shell. Bodies and furniture only cast shadows.</summary>
public abstract partial class Optic : Node3D
{
    public static readonly StringName Group = "optics";
    /// <summary>How far beside its middle a ray may pass and still meet it.</summary>
    public float Girth = .6f;
    /// <summary>It is not there for the light at the moment.</summary>
    public bool Idle;
    public Vector3 Heart => GlobalPosition;

    public override void _EnterTree() => AddToGroup(Group);
    /// <summary>Before the light is followed anew.</summary>
    public virtual void Begin() { }
    /// <summary>A ray arrives. Whatever is added to on goes on from here.</summary>
    public abstract void Take(Vector3 way, List<Vector3> on);
    /// <summary>After all light has been followed.</summary>
    public virtual void Settle(float dt) { }
}

/// <summary>Where a ray begins.</summary>
public partial class PilotLamp : Node3D
{
    public static readonly StringName Group = "pilot_lamps";
    public Vector3 Way = Vector3.Forward;
    public bool Lit = true;
    /// <summary>A bare source, for light that comes out of a pipe.</summary>
    public bool Bare;

    public override void _EnterTree() => AddToGroup(Group);

    public override void _Ready()
    {
        if (Bare) return;
        var paint = new World.Painter(41);
        var brass = World.Painter.Bronze;
        // The housing points along +Z of the painter, and is turned towards the ray afterwards.
        Vector3 Z(float z) => new(0, 0, z);
        paint.Shaft(Z(-.62f), Z(-.5f), .16f, .3f, World.Painter.Dark, 12);
        paint.Shaft(Z(-.5f), Z(.1f), .36f, .36f, brass * .8f, 14);
        paint.Shaft(Z(.1f), Z(.24f), .44f, .44f, World.Painter.Gold, 16);
        foreach (float z in new[] { -.42f, -.2f }) paint.Shaft(Z(z), Z(z + .06f), .39f, .39f, World.Painter.Gold, 14);
        for (int i = 0; i < 6; i++)
        {
            var d = new Vector3(Cos(i * Tau / 6f), Sin(i * Tau / 6f), 0);
            paint.Shaft(d * .38f + Z(-.5f), d * .42f + Z(.2f), .03f, .03f, World.Painter.Dark, 5);
        }
        var body = new Node3D { Basis = Light.Toward(Way) };
        AddChild(body);
        body.AddChild(new MeshInstance3D { Mesh = paint.Bake(Light.Paint) });
        _glass = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Light.White * 1.5f };
        body.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .33f, BottomRadius = .33f, Height = .04f, RadialSegments = 20, Material = _glass }, Position = Z(.25f), Rotation = new Vector3(Pi / 2f, 0, 0) });
        _shine = Dungeon.VaultKit.Light(this, Way * .9f, Light.White, 6f, 1.6f);
    }

    private StandardMaterial3D _glass;
    private OmniLight3D _shine;

    public override void _Process(double delta)
    {
        if (_glass == null) return;
        _glass.AlbedoColor = _glass.AlbedoColor.Lerp(Lit ? Light.White * 1.5f : new Color("26343c"), 1f - Exp(-6f * (float)delta));
        _shine.LightEnergy = MoveToward(_shine.LightEnergy, Lit ? 1.6f : 0f, 4f * (float)delta);
    }
}

/// <summary>Colours, materials and directions that everything optical shares.</summary>
public static class Light
{
    public static readonly Color White = new(1f, .97f, .86f), Sea = new("5fc9d6");
    private static ShaderMaterial _paint;
    public static ShaderMaterial Paint => _paint ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };

    /// <summary>A frame whose +Z points along a direction.</summary>
    public static Basis Toward(Vector3 way)
    {
        var z = way.Normalized();
        var x = (Abs(z.Y) > .98f ? Vector3.Right : Vector3.Up.Cross(z)).Normalized();
        x = (x - z * x.Dot(z)).Normalized();
        return new Basis(x, z.Cross(x), z);
    }

    /// <summary>The face a mirror needs to send light from one direction into another.</summary>
    public static Vector3 Between(Vector3 from, Vector3 to) => from.Normalized().IsEqualApprox(to.Normalized())
        ? from.Cross(Abs(from.Normalized().Y) > .9f ? Vector3.Right : Vector3.Up).Normalized()          // it stands along the ray and lets it pass
        : (from.Normalized() - to.Normalized()).Normalized();
}

/// <summary>
/// Follows the light of a dungeon. Every lamp sends out a ray; it ends at a wall, or meets an optic and may go on from
/// there. The path is found anew in every physics step, so a machine only has to turn its mirrors.
/// </summary>
public partial class Beams : Node3D
{
    private const int Most = 14;
    private const float Reach = 110f;
    private Optic[] _optics;
    private PilotLamp[] _lamps;
    private readonly List<MeshInstance3D> _rays = new(), _flares = new();
    private readonly List<(Vector3 A, Vector3 B, bool Ends)> _path = new();
    private readonly List<Vector3> _on = new();
    private static CylinderMesh _ray;
    private static QuadMesh _flare;

    /// <summary>How many stretches of light there are, for the tests.</summary>
    public int Stretches => _path.Count;

    /// <summary>Whether light passes this point, for the tests.</summary>
    public bool Lights(Vector3 at) => _path.Any(p => Geometry3D.GetClosestPointToSegment(at, p.A, p.B).DistanceTo(at) < .4f);

    public override void _Ready()
    {
        ProcessPhysicsPriority = 20;       // after everything that turns mirrors
        _ray ??= new CylinderMesh { TopRadius = 1f, BottomRadius = 1f, Height = 1f, RadialSegments = 14, Rings = 1, CapTop = false, CapBottom = false, Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/lightbeam.gdshader") } };
        _flare ??= new QuadMesh { Size = Vector2.One * 2.1f, Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/lightflare.gdshader") } };
    }

    public override void _PhysicsProcess(double delta)
    {
        _optics ??= GetTree().GetNodesInGroup(Optic.Group).OfType<Optic>().ToArray();
        _lamps ??= GetTree().GetNodesInGroup(PilotLamp.Group).OfType<PilotLamp>().ToArray();
        _path.Clear();
        foreach (var optic in _optics) optic.Begin();
        var space = GetWorld3D().DirectSpaceState;
        foreach (var lamp in _lamps) if (lamp.Lit) Follow(space, lamp.GlobalPosition, lamp.Way.Normalized(), null, 0);
        foreach (var optic in _optics) optic.Settle((float)delta);
        Draw();
    }

    private void Follow(PhysicsDirectSpaceState3D space, Vector3 from, Vector3 way, Optic last, int depth)
    {
        if (depth >= Most) return;
        Optic met = null;
        float far = Reach;
        foreach (var optic in _optics)
        {
            if (optic == last || optic.Idle) continue;
            var to = optic.Heart - from;
            float t = to.Dot(way);
            if (t < .2f || t > far || (to - way * t).LengthSquared() > optic.Girth * optic.Girth) continue;
            (met, far) = (optic, t);
        }
        var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(from + way * .45f, from + way * far, Layers.World));
        // An optic may stand on a foot of its own. What lies clearly before it is a wall.
        if (hit.Count > 0 && ((Vector3)hit["position"] - from).Length() is var wall && (met == null || wall < far - .9f)) (met, far) = (null, wall);
        _path.Add((from, from + way * far, met == null));
        if (met == null) return;
        int first = _on.Count;
        met.Take(way, _on);
        int count = _on.Count - first;
        for (int i = 0; i < count; i++) Follow(space, met.Heart, _on[first + i], met, depth + 1);
        _on.RemoveRange(first, count);
    }

    private static MeshInstance3D Next(Node parent, List<MeshInstance3D> pool, int i, Mesh mesh)
    {
        while (pool.Count <= i)
        {
            var one = new MeshInstance3D { Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled };
            parent.AddChild(one);
            pool.Add(one);
        }
        pool[i].Visible = true;
        return pool[i];
    }

    private void Draw()
    {
        int flares = 0;
        for (int i = 0; i < _path.Count; i++)
        {
            var (a, b, ends) = _path[i];
            float run = Max(.05f, a.DistanceTo(b));
            var way = (b - a) / run;
            var turn = Light.Toward(way);
            // The mesh stands along Y.
            Next(this, _rays, i, _ray).GlobalTransform = new Transform3D(new Basis(turn.X * .13f, turn.Z * run, -turn.Y * .13f), (a + b) / 2f);
            var flare = Next(this, _flares, flares++, _flare);
            flare.GlobalPosition = ends ? b - way * .06f : b;
            flare.Scale = Vector3.One * (ends ? 1.15f : .8f);
        }
        for (int i = _path.Count; i < _rays.Count; i++) _rays[i].Visible = false;
        for (int i = flares; i < _flares.Count; i++) _flares[i].Visible = false;
    }
}
