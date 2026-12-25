using System;
using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.World;
using static Godot.Mathf;

namespace HeroQuest.Lighthouse;

/// <summary>
/// A silver disc that throws light back from both sides. It has fixed stops and turns from one to the next; on its way
/// it throws nothing. With a single stop it never moves.
/// </summary>
public partial class Mirror : Optic
{
    public const float TurnTime = .55f;
    /// <summary>The direction its face looks at each stop, see Light.Between.</summary>
    public Vector3[] Faces = { Vector3.Up };
    public int Stop { get; private set; }
    public float Size = .8f;
    public bool Turning => _time < 1f;
    private Node3D _disc;
    private Vector3 _from;
    private float _time = 1f;
    private static readonly Dictionary<float, Mesh> Models = new();

    public override void _Ready()
    {
        if (!Models.TryGetValue(Size, out var model)) Models[Size] = model = Model(Size);
        AddChild(_disc = new Node3D { Name = "Disc" });
        _disc.AddChild(new MeshInstance3D { Mesh = model });
        foreach (int side in new[] { -1, 1 })
            _disc.AddChild(new MeshInstance3D { Mesh = Glass(Size), Position = new Vector3(0, 0, side * .045f), Rotation = new Vector3(side * Pi / 2f, 0, 0) });
        Pose(Faces[Stop]);
    }

    private static readonly Dictionary<float, Mesh> Glasses = new();
    private static Mesh Glass(float size)
    {
        if (Glasses.TryGetValue(size, out var glass)) return glass;
        return Glasses[size] = new CylinderMesh
        {
            TopRadius = size * .88f, BottomRadius = size * .88f, Height = .012f, RadialSegments = 28,
            Material = new StandardMaterial3D { AlbedoColor = new Color("cfe6ea"), Metallic = .55f, Roughness = .22f, EmissionEnabled = true, Emission = new Color("4f7d88"), EmissionEnergyMultiplier = .35f },
        };
    }

    /// <summary>The disc lies in the XY plane and looks along Z. A pointer sticks out of its rim, so that its stop can be read from the side.</summary>
    private static Mesh Model(float r)
    {
        var paint = new Painter(43);
        for (int i = 0; i < 20; i++)
        {
            float a = i * Tau / 20f, b = (i + 1) * Tau / 20f;
            Vector3 P(float t) => new(Cos(t) * r * .94f, Sin(t) * r * .94f, 0);
            paint.Shaft(P(a), P(b), .07f, .07f, i % 5 == 0 ? Painter.Gold : Painter.Bronze, 6);
        }
        foreach (int s in new[] { -1, 1 })
        {
            paint.Shaft(new Vector3(0, s * r, 0), new Vector3(0, s * (r + .3f), 0), .06f, .02f, Painter.Gold, 6);
            paint.Shaft(new Vector3(s * r, 0, 0), new Vector3(s * (r + .16f), 0, 0), .09f, .09f, Painter.Dark, 8);
        }
        return paint.Bake(Light.Paint);
    }

    /// <summary>The line about which it turns from its first stop to the second. Its two dark pins lie on it.</summary>
    public Vector3 Axle => Across(Faces[0].Normalized());

    private Vector3 Across(Vector3 z)
    {
        var axis = Faces.Length > 1 ? Faces[0].Cross(Faces[1]).Normalized() : Vector3.Zero;
        if (axis.LengthSquared() < .5f) axis = Abs(z.Z) < .5f ? Vector3.Back : Vector3.Up;
        return (axis - z * axis.Dot(z)).Normalized();
    }

    private void Pose(Vector3 face)
    {
        // The pointer stays in the plane in which the light turns.
        var z = face.Normalized();
        var axis = Across(z);
        _disc.Basis = new Basis(axis, z.Cross(axis), z);
    }

    public void Turn() => Go((Stop + 1) % Faces.Length);

    public void Go(int stop, bool atOnce = false)
    {
        if (stop == Stop && !Turning) return;
        _from = IsInsideTree() && Turning ? _disc.Basis.Z : Faces[Stop];
        Stop = stop;
        _time = atOnce ? 1f : 0f;
        if (!IsInsideTree()) return;
        if (atOnce) Pose(Faces[Stop]);
        else Sfx.Play("mirror_turn", GlobalPosition);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_time >= 1f) return;
        _time = Min(1f, _time + (float)delta / TurnTime);
        float k = _time * _time * (3f - 2f * _time);
        Pose(_from.Slerp(Faces[Stop], k));
    }

    public override void Take(Vector3 way, List<Vector3> on)
    {
        if (Turning) return;
        var face = Faces[Stop];
        float into = way.Dot(face);
        // Seen from its edge a mirror is hardly there.
        on.Add(Abs(into) < .08f ? way : (way - 2f * into * face).Normalized());
    }
}

/// <summary>A prism on a turntable. In its second stop it splits a ray into several.</summary>
public partial class Fork : Optic
{
    /// <summary>Where the light goes when it is split.</summary>
    public Vector3[] Ways = Array.Empty<Vector3>();
    public bool Split { get; private set; }
    private Node3D _glass;
    private float _turn;

    public Fork() => Girth = .5f;

    public override void _Ready()
    {
        var paint = new Painter(44);
        foreach (float y in new[] { -.62f, .5f }) paint.Shaft(new Vector3(0, y, 0), new Vector3(0, y + .12f, 0), .5f, .5f, Painter.Bronze, 18);
        for (int i = 0; i < 3; i++) { var d = Painter.Radial(i * Tau / 3f + Pi / 6f) * .46f; paint.Shaft(d - Painter.Up(.55f), d + Painter.Up(.55f), .04f, .04f, Painter.Gold, 6); }
        AddChild(_glass = new Node3D { Name = "Glass" });
        _glass.AddChild(new MeshInstance3D { Mesh = paint.Bake(Light.Paint) });
        _glass.AddChild(new MeshInstance3D
        {
            Mesh = new PrismMesh { Size = new Vector3(.72f, .62f, 1f), Material = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.7f, .95f, 1f, .5f), Roughness = .1f, EmissionEnabled = true, Emission = Light.Sea, EmissionEnergyMultiplier = .5f } },
            Rotation = new Vector3(Pi / 2f, 0, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        _turn = Split ? Pi / 2f : 0f;
        _glass.Rotation = new Vector3(0, _turn, 0);
    }

    public void Set(bool split, bool atOnce = false)
    {
        Split = split;
        if (atOnce) _turn = split ? Pi / 2f : 0f;
        else Sfx.Play("mirror_turn", GlobalPosition, 0f, 1.15f);
    }

    public override void _PhysicsProcess(double delta)
    {
        _turn = MoveToward(_turn, Split ? Pi / 2f : 0f, (float)delta * 3f);
        _glass.Rotation = new Vector3(0, _turn, 0);
    }

    public override void Take(Vector3 way, List<Vector3> on)
    {
        if (_turn < .02f) on.Add(way);
        else if (_turn > Pi / 2f - .02f) on.AddRange(Ways);
    }
}

/// <summary>A disc of slate with a window in it. The ray passes while the window is in its way, or once it has been taken away.</summary>
public partial class Screen : Optic
{
    /// <summary>Seconds for one turn, of which the window is open for Share. 0: it stands still and is shut until Away.</summary>
    public float Period = 7f, Share = .55f;
    /// <summary>The direction of the ray it stands in.</summary>
    public Vector3 Across = Vector3.Down;
    public bool Away;
    /// <summary>From its middle to the rail on which it runs aside. Zero: none.</summary>
    public Vector3 Rail;
    public bool Open => Away || Period > 0f && _time % Period < Period * Share;
    private float _time, _gone;
    private Node3D _disc;
    private const float Wide = 1.25f;

    public override void _Ready()
    {
        var paint = new Painter(45);
        Vector3 P(float a, float r, float z) => new(Cos(a) * r, Sin(a) * r, z);
        // The ray passes at its half radius: the window is an arc there. A shut one is whole.
        var middle = Vector3.Zero;
        for (int i = 0; i < 30; i++)
        {
            float a = i * Tau / 30f, b = (i + 1) * Tau / 30f;
            bool window = Period > 0f && i / 30f < Share;
            foreach (var (r0, r1) in window ? new[] { (0f, .3f), (1.05f, Wide) } : new[] { (0f, Wide) })
                foreach (int s in new[] { -1, 1 })
                {
                    paint.Face(P(a, r0, s * .04f), P(a, r1, s * .04f), P(b, r1, s * .04f), middle, Monastery.Mason.Slate * (i % 2 == 0 ? 1f : .9f));
                    if (r0 > 0f) paint.Face(P(a, r0, s * .04f), P(b, r1, s * .04f), P(b, r0, s * .04f), middle, Monastery.Mason.Slate);
                }
            paint.Shaft(P(a, Wide, 0), P(b, Wide, 0), .06f, .06f, Painter.Bronze, 5);
        }
        paint.Shaft(new Vector3(0, 0, -.16f), new Vector3(0, 0, .16f), .14f, .14f, Painter.Gold, 10);
        var stand = new Node3D { Basis = Light.Toward(Across) };
        if (Rail != Vector3.Zero)
        {
            // An arm from the rim, and the sleeve that slides along.
            var on = stand.Basis.Inverse() * Rail;
            paint.Shaft(on.Normalized() * (Wide - .3f), on, .07f, .07f, Painter.Bronze, 7);
            paint.Shaft(on - Vector3.Right * .2f, on + Vector3.Right * .2f, .12f, .12f, Painter.Gold, 10);
        }
        AddChild(stand);
        // Its axle stands beside the ray.
        if (Period > 0f) stand.Position = stand.Basis.X * .68f;
        stand.AddChild(_disc = new Node3D());
        _disc.AddChild(new MeshInstance3D { Mesh = paint.Bake(Light.Paint) });
        _gone = Away ? 1f : 0f;
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        if (Period > 0f) _disc.Rotation = new Vector3(0, 0, -Tau * _time / Period + Pi);
        _gone = MoveToward(_gone, Away ? 1f : 0f, (float)delta * 1.4f);
        // Taken away it swings to the side.
        if (Period <= 0f) _disc.Position = new Vector3(_gone * _gone * 2.4f, 0, 0);
    }

    public override void Take(Vector3 way, List<Vector3> on)
    {
        if (Open) on.Add(way);
    }
}
