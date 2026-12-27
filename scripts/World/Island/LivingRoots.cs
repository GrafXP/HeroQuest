using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// Pale roots that fear the light. A torch or a fire close to them makes them shiver, draw back and let one pass; in
/// the dark they grow together again. Blades are no use. The node stands in the middle of the threshold, the curtain
/// spans local X.
/// </summary>
public partial class LivingRoots : Node3D
{
    private const float Shiver = .5f, Retreat = 1f, Growth = 2f, Dark = .7f;

    public float Width = 3f, Height = 3f;
    /// <summary>Behind each of these waits the next one: they recoil, but the way stays shut.</summary>
    public Func<bool> Holds;
    public bool Stubborn => Holds?.Invoke() == true;

    /// <summary>0 grown together, 1 drawn back.</summary>
    public float Place { get; private set; }
    public bool Open => Place > .85f;
    public Vector3 Bud => ToGlobal(new Vector3(0, Height * .52f, .1f));

    private readonly System.Collections.Generic.List<(Node3D Root, Vector3 Turn, float Phase)> _roots = new();
    private StaticBody3D _body;
    private CollisionShape3D _shape;
    private ShaderMaterial _bud;
    private MeshInstance3D _heart;
    private float _lit, _dark = 9f, _time;
    private bool _back;

    private sealed partial class Bark : StaticBody3D, IHittable, INamed
    {
        public bool Told;
        public string Label => "Pale Roots";
        public bool TakeHit(in HitInfo hit)
        {
            Sfx.Play("straw_hit", hit.Point, -4f, .7f);
            if (!Told && DungeonDirector.Hero(this) is { } hero) { Told = true; hero.Remark("It has grown again before the blade is back.", true); }
            return true;
        }
    }

    public override void _Ready()
    {
        _body = new Bark { Name = "Bark", CollisionLayer = Layers.World | Layers.Hittable, CollisionMask = 0 };
        _body.AddToGroup("noclimb");
        _body.AddToGroup("hittable");
        _body.AddChild(_shape = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Width, Height, .6f) }, Position = Vector3.Up * Height / 2f });
        AddChild(_body);
        var paint = new Painter(77 + (int)(Width * 10));
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        Color pale = Paint("e4d9bd"), pink = Paint("d9b49c"), tip = Paint("f6efd8");
        int n = Mathf.RoundToInt((Width + Height) * 4.8f);
        for (int i = 0; i < n; i++)
        {
            // From the frame towards the middle, past it, and around its neighbours.
            float a = i * 2.39996f, x = Mathf.Cos(a), y = Mathf.Sin(a), k = Mathf.Min(1f / Mathf.Max(.001f, Mathf.Abs(x)), 1f / Mathf.Max(.001f, Mathf.Abs(y)));
            var from = new Vector3(x * k * Width / 2f, Height / 2f + y * k * Height / 2f, paint.Range(-.2f, .2f));
            var to = new Vector3(-from.X * paint.Range(.1f, .8f), Height / 2f - (from.Y - Height / 2f) * paint.Range(.1f, .8f), paint.Range(-.22f, .22f));
            var way = to - from;
            float length = way.Length(), r = paint.Range(.055f, .12f);
            var side = way.Cross(Vector3.Back).Normalized();
            float bend = paint.Range(-.34f, .34f);
            Vector3 At(float t) => way.Normalized() * length * t + side * Mathf.Sin(t * Mathf.Pi) * bend + Vector3.Back * Mathf.Sin(t * 7f + i) * .07f;
            const int parts = 7;
            for (int j = 0; j < parts; j++)
            {
                float t = j / (float)parts, u = (j + 1f) / parts;
                paint.Shaft(At(t), At(u), r * (1f - t * .8f), r * (1f - u * .8f), (i % 3 == 0 ? pink : pale).Lerp(tip, t), 6);
                if (j > 1 && paint.Pick(2) == 0) paint.Shaft(At(u), At(u) + new Vector3(paint.Range(-.2f, .2f), paint.Range(-.2f, .2f), paint.Range(-.12f, .12f)), r * .3f, 0f, tip, 4);
            }
            var root = new Node3D { Position = from };
            root.AddChild(new MeshInstance3D { Mesh = paint.Bake(material) });
            AddChild(root);
            _roots.Add((root, side.Cross(way).Normalized(), paint.Range(0f, 6f)));
        }
        // The bud breathes. It is what feels the light.
        _bud = VaultKit.Pigment(new Color("f3b7a0"), .5f);
        AddChild(_heart = new MeshInstance3D { Mesh = new SphereMesh { Radius = .2f, Height = .46f, RadialSegments = 12, Rings = 6, Material = _bud }, Position = new Vector3(0, Height * .52f, .18f) });
    }

    /// <summary>A torch close by, further if it is stretched out, or a fire.</summary>
    private bool Shines(PlayerController hero)
    {
        if (hero is { TorchLit: true } && hero.TorchFlame.DistanceTo(Bud) < (hero.Brandishing ? 4.6f : 3f)) return true;
        return Fires.Over(Bud) is { } fire && fire.Hearth.DistanceTo(Bud) < 4.8f;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        var hero = DungeonDirector.Hero(this);
        if (hero == null || hero.GlobalPosition.DistanceSquaredTo(GlobalPosition) > 1600f) return;
        _time += dt;
        bool light = Shines(hero);
        (_lit, _dark) = light ? (_lit + dt, 0f) : (0f, _dark + dt);
        float want = light && _lit > Shiver ? Stubborn ? .32f : 1f : _dark > Dark ? 0f : Place;
        if (want > Place && !_back) { _back = true; Sfx.Play("vent_wake", Bud, -2f, .6f); Sfx.Play("straw_hit", Bud, -6f, .5f); }
        if (want < Place)
        {
            // Nobody gets caught in it.
            var at = ToLocal(hero.GlobalPosition);
            if (Mathf.Abs(at.X) < Width / 2f + .4f && Mathf.Abs(at.Z) < 1f && at.Y > -1.5f && at.Y < Height) want = Place;
            else if (_back) { _back = false; Sfx.Play("straw_hit", Bud, -8f, .4f); }
        }
        Place = Mathf.MoveToward(Place, want, dt / (want > Place ? Retreat : Growth));
        _shape.Disabled = Open;
        float shake = light && _lit < Shiver + Retreat ? .07f : Stubborn && light ? .03f : .008f;
        foreach (var (root, turn, phase) in _roots)
        {
            float mine = Mathf.Clamp(Place * 1.3f - .3f * Mathf.PosMod(phase, 1f), 0f, 1f);
            root.Scale = Vector3.One * Mathf.Lerp(1f, .1f, mine * mine * (3f - 2f * mine));
            root.Rotation = turn * (Mathf.Sin(_time * (light ? 31f : 1.4f) + phase) * shake + mine * .5f);
        }
        _heart.Scale = Vector3.One * ((1f - Place * .8f) * (1f + .09f * Mathf.Sin(_time * 1.9f)));
        _bud.SetShaderParameter("glow", light ? 1.6f : .45f + .2f * Mathf.Sin(_time * 1.9f));
    }
}
