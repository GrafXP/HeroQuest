using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Monastery;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Forge;

/// <summary>
/// Targets that only count together: one and the same throw of the spear has to go through every one of them. Each one
/// rings a little higher than the one before and keeps its glow for a moment.
/// </summary>
public partial class RingRow : Node3D
{
    public RingTarget[] Rings = System.Array.Empty<RingTarget>();
    /// <summary>Whether a throw counts now.</summary>
    public Func<bool> When = () => true;
    public string Advice = "";
    /// <summary>Said when a spear flies through one of them although it cannot count yet.</summary>
    public string NotYet = "";
    private ulong _refused;
    public bool Done;
    public event Action Pierced;
    public int Struck => _flight.Struck;
    private readonly Flight _flight = new() { Patience = 1.4f };
    private int _failed;

    public override void _Ready()
    {
        for (int i = 0; i < Rings.Length; i++) (Rings[i].Row, Rings[i].Index) = (this, i);
    }

    internal bool Hit(int index, in HitInfo hit)
    {
        if (Done) return false;
        if (!When())
        {
            if (NotYet == "" || hit.Weapon != Player.WeaponId.Spear || !hit.Ranged || hit.Returning || Time.GetTicksMsec() < _refused) return false;
            _refused = Time.GetTicksMsec() + 3000;
            DungeonDirector.Hud(this)?.Whisper(NotYet, this);
            return false;
        }
        if (!_flight.Hit(this, index, hit)) return false;
        if (Struck < Rings.Length) return true;
        Done = true;
        Sfx.Play("ring_row", Rings[^1].GlobalPosition);
        foreach (var ring in Rings) ring.Keep();
        Pierced?.Invoke();
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Done || !_flight.Fades((float)delta)) return;
        foreach (var ring in Rings) ring.Quiet();
        // The first throw may go wrong without a word.
        if (++_failed % 3 == 2 && Advice != "") DungeonDirector.Hud(this)?.Whisper(Advice, this);
    }

    /// <summary>For another round.</summary>
    public void Again()
    {
        Done = false;
        foreach (var ring in Rings) ring.Quiet();
    }
}

/// <summary>A bronze ring with thin skin stretched over it, or a bag of wool. It hangs or stands, and looks along Z.</summary>
public partial class RingTarget : StaticBody3D, IHittable, INamed, ISkewered
{
    public const float Radius = 1.05f;
    public RingRow Row;
    public int Index;
    /// <summary>A bag of wool on a post, for practice.</summary>
    public bool Wool;
    /// <summary>Metres of chain above it, or 0.</summary>
    public float Chain;
    /// <summary>Metres of post below it, or 0.</summary>
    public float Post;
    public string Label => Wool ? "Bag of Wool" : "Ring";
    private Node3D _pivot;
    private ShaderMaterial _skin, _rim;
    private float _swing, _time, _bright;
    private bool _lit, _kept;
    private static readonly float[] Notes = { .75f, .841f, 1f, 1.122f, 1.26f };
    private static Mesh _ring, _bag, _loop;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask) = (Layers.Hittable, 0);
        AddToGroup("hittable");
        if (_ring == null)
        {
            var paint = new Painter(823);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Tau / 24f, b = (i + 1) * Tau / 24f;
                Vector3 P(float t, float r) => new(Cos(t) * r, Sin(t) * r, 0);
                paint.Shaft(P(a, Radius), P(b, Radius), .075f, .075f, i % 6 == 0 ? Gold : Bronze, 7);
                if (i % 3 == 0) paint.Shaft(P(a, Radius) + Vector3.Back * .02f, P(a, Radius * .9f) + Vector3.Back * .02f, .03f, .02f, Mason.Rope, 5);
            }
            foreach (int s in new[] { -1, 1 }) paint.Shaft(new Vector3(s * .16f, Radius + .02f, 0), new Vector3(0, Radius + .22f, 0), .04f, .04f, Mason.Iron, 6);
            _ring = paint.Bake(House.Look);
            Color wool = Paint("e6dcc4"), stitch = Paint("8a5a3a");
            for (int j = 0; j < 7; j++)
                for (int i = 0; i < 14; i++)
                {
                    Vector3 P(int u, int v) { float t = -Pi / 2f + v * Pi / 7f; return new Vector3(Cos(u * Tau / 14f) * Cos(t) * .92f, Sin(t) * 1.05f, Sin(u * Tau / 14f) * Cos(t) * .46f); }
                    paint.Face(P(i, j), P(i + 1, j), P(i + 1, j + 1), Vector3.Zero, wool * paint.Range(.84f, 1.02f));
                    paint.Face(P(i, j), P(i + 1, j + 1), P(i, j + 1), Vector3.Zero, wool * paint.Range(.84f, 1.02f));
                }
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 9; i++) { float t = -1.2f + i * .3f; paint.Shaft(new Vector3(-.07f, Sin(t) * .98f, s * (.47f * Cos(t) + .01f)), new Vector3(.07f, Sin(t) * .98f + .03f, s * (.47f * Cos(t) + .01f)), .016f, .016f, stitch, 4); }
            _bag = paint.Bake(House.Look);
            // A strap over the top of a bag, and the eye by which it hangs on its chain.
            foreach (int s in new[] { -1, 1 }) paint.Shaft(new Vector3(s * .3f, .96f, 0), new Vector3(s * .03f, 1.27f, 0), .035f, .035f, stitch, 6);
            paint.Ring3(new Vector3(0, 1.33f, 0), Vector3.Back, .09f, .022f, Mason.Iron, 12);
            _loop = paint.Bake(House.Look);
        }
        AddChild(_pivot = new Node3D { Position = Up(Chain) });
        var hub = new Node3D { Position = Up(-Chain) };
        _pivot.AddChild(hub);
        hub.AddChild(new MeshInstance3D { Mesh = Wool ? _bag : _ring });
        if (Wool && Chain > 0f) hub.AddChild(new MeshInstance3D { Mesh = _loop });
        _skin = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/seal.gdshader") };
        _skin.SetShaderParameter("pigment", Wool ? new Color("b3302a") : new Color("d8cbb0"));
        _rim = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/seal.gdshader") };
        _rim.SetShaderParameter("pigment", TheSink.Signs[4]);
        // The middle, where the point has to go through.
        foreach (int s in new[] { -1, 1 })
            hub.AddChild(new MeshInstance3D { Mesh = Disc(Wool ? .26f : Radius * .97f), MaterialOverride = _skin, Position = Vector3.Back * s * (Wool ? .475f : .01f), Rotation = new Vector3(0, s < 0 ? Pi : 0, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        hub.AddChild(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = Wool ? .3f : .34f, OuterRadius = Wool ? .37f : .42f, Rings = 24, RingSegments = 6 }, MaterialOverride = _rim, Rotation = new Vector3(Pi / 2f, 0, 0), Scale = new Vector3(1, Wool ? 14f : 1f, 1) });
        for (float y = Radius + .3f; y < Chain; y += .5f) VaultKit.Make("Chain", _pivot, Vector3.Down * (Chain - y));
        if (Post > 0f)
        {
            var paint = new Painter(829);
            paint.Shaft(Up(-Post), Up(-Radius * .9f), .09f, .07f, Mason.Oak, 7);
            paint.Shaft(Up(-Post), Up(-Post + .14f), .4f, .3f, Mason.Slate, 10);
            AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
        }
        AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = Radius, Height = Wool ? .7f : .3f }, Rotation = new Vector3(Pi / 2f, 0, 0) });
        Shine();
    }

    private static Mesh Disc(float r)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < 28; i++)
            foreach (var (k, q) in new[] { (0, 0f), (i + 1, r), (i, r) })
            {
                tool.SetNormal(Vector3.Back);
                tool.SetColor(Colors.White * (q == 0f ? 1f : .82f));
                tool.AddVertex(new Vector3(Cos(k * Tau / 28f) * q, Sin(k * Tau / 28f) * q, 0));
            }
        return tool.Commit();
    }

    /// <summary>
    /// Whoever stands in the line of a row and has any of its rings under the crosshair throws through all of them. The
    /// hand is beside the eye, and over twenty metres that would be enough to miss the last one.
    /// </summary>
    public Vector3 Through(Vector3 from, Vector3 at)
    {
        if (Row == null) return at;
        var last = Row.Rings.MaxBy(ring => ring.GlobalPosition.DistanceSquaredTo(from)).GlobalPosition;
        var way = (last - from).Normalized();
        foreach (var ring in Row.Rings)
        {
            var off = ring.GlobalPosition - from;
            if ((off - way * off.Dot(way)).Length() > Radius * .8f) return at;
        }
        return last;
    }

    public bool TakeHit(in HitInfo hit)
    {
        (_swing, _time) = (1f, 0f);
        _lit = Row != null && Row.Hit(Index, hit);
        _bright = _lit ? 1f : .4f;
        Sfx.Play(Wool ? "straw_hit" : "ring_pierce", GlobalPosition, 0f, Notes[Index % 5]);
        if (Wool && _lit) Sfx.Play("ring_pierce", GlobalPosition, -8f, Notes[Index % 5]);
        if (Wool) VaultKit.Shatter(GetParent(), GlobalPosition, new Color("e6dcc4"), 8, 2f);
        return true;
    }

    public void Quiet() => (_lit, _kept) = (false, false);
    /// <summary>It stays lit for good.</summary>
    public void Keep() => _kept = true;

    private void Shine()
    {
        _rim?.SetShaderParameter("glow", .35f + 3f * _bright);
        _skin?.SetShaderParameter("glow", .03f + .35f * _bright);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        _swing = MoveToward(_swing, 0f, dt * .5f);
        _bright = MoveToward(_bright, _lit || _kept ? 1f : 0f, dt * 1.4f);
        if (Chain > 0f) _pivot.Rotation = new Vector3(.07f * _swing * Sin(_time * 6f) + .008f * Sin(_time * 1.2f + Index), 0, .008f * Sin(_time * .9f + Index * 1.7f));
        Shine();
    }
}
