using System;
using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Dungeon;
using HeroQuest.World;
using static Godot.Mathf;

namespace HeroQuest.Lighthouse;

/// <summary>
/// A shell with a pearl that answers to light. A plain one has to stay lit. One with teeth takes a second, then they
/// snap shut around the pearl and it stays on for good. +Z looks towards the light.
/// </summary>
public partial class Scallop : Optic
{
    public bool Toothed;
    /// <summary>Seconds of light until the teeth close.</summary>
    public float Needs = 1f;
    public float Size = 1f;
    /// <summary>It was closed on an earlier visit.</summary>
    public bool StartOn;
    public bool On { get; private set; }
    public event Action<bool> Changed;

    private bool _lit;
    private float _time, _dark = 9f, _bite, _glow;
    private readonly Node3D[] _jaws = new Node3D[2];
    private StandardMaterial3D _pearl;
    private OmniLight3D _light;
    private static Mesh _fan, _jaw;

    public Scallop() => Girth = .55f;

    public override void _Ready()
    {
        var body = new Node3D { Scale = Vector3.One * Size };
        AddChild(body);
        body.AddChild(new MeshInstance3D { Mesh = _fan ??= Fan() });
        _pearl = new StandardMaterial3D { AlbedoColor = new Color("dcd3c4"), Roughness = .3f, EmissionEnabled = true, Emission = Light.White, EmissionEnergyMultiplier = 0f };
        body.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .2f, Height = .4f, RadialSegments = 18, Rings = 9, Material = _pearl }, Position = new Vector3(0, 0, .1f) });
        if (Toothed)
            for (int i = 0; i < 2; i++)
            {
                body.AddChild(_jaws[i] = new Node3D());
                _jaws[i].AddChild(new MeshInstance3D { Mesh = _jaw ??= Jaw() });
            }
        _light = VaultKit.Light(this, new Vector3(0, 0, .8f), Light.White, 5.5f, 0f);
        if (StartOn && Toothed) (On, _bite, _glow) = (true, 1f, 1f);
        Pose();
    }

    /// <summary>Ribs that spread from a hinge at the bottom, a cup behind the pearl.</summary>
    private static Mesh Fan()
    {
        var paint = new Painter(46);
        const int ribs = 11;
        Vector3 P(float i, float r)
        {
            float a = Lerp(-1.95f, 1.95f, i / ribs);
            float edge = r > .95f ? 1f + .05f * Cos(i * Tau) : 1f;
            return new Vector3(Sin(a) * r * .72f * edge, -.42f + (Cos(a) * .5f + .5f) * r * 1.1f * edge, -.16f + .3f * r * r);
        }
        for (int i = 0; i < ribs; i++)
        {
            var tint = Painter.Paint(i % 2 == 0 ? "e7c9a6" : "d79f86");
            var ridge = new Vector3(0, 0, .05f);
            var inside = new Vector3(0, .1f, 1f);
            foreach (var (r0, r1) in new[] { (.12f, .55f), (.55f, 1f) })
            {
                Vector3 a = P(i, r0), b = P(i, r1), c = P(i + 1, r0), d = P(i + 1, r1), m0 = P(i + .5f, r0) + ridge * r0, m1 = P(i + .5f, r1) + ridge;
                foreach (var (p, q, r, s, k) in new[] { (a, b, m1, m0, 1f), (m0, m1, d, c, .86f) })
                {
                    paint.Face(p, q, r, new Vector3(0, 0, -3f), tint * k);
                    paint.Face(p, r, s, new Vector3(0, 0, -3f), tint * k);
                    paint.Face(p, q, r, inside * 3f, tint * .5f);
                    paint.Face(p, r, s, inside * 3f, tint * .5f);
                }
            }
        }
        paint.Block(new Vector3(0, -.6f, -.16f), new Vector3(.62f, .2f, .2f), Painter.Bronze, rough: .01f);
        foreach (int s in new[] { -1, 1 }) paint.Shaft(new Vector3(s * .22f, -.5f, -.05f), new Vector3(s * .22f, -.5f, .04f), .06f, .05f, Painter.Gold, 8);
        return paint.Bake(Light.Paint);
    }

    /// <summary>Half a ring of brass teeth. It waits outside and closes over the pearl.</summary>
    private static Mesh Jaw()
    {
        var paint = new Painter(47);
        for (int i = 0; i < 6; i++)
        {
            float a = Pi * (i + .5f) / 6f, b = Pi * (i + 1f) / 6f, c = Pi * i / 6f;
            Vector3 R(float t, float r) => new(Cos(t) * r, Sin(t) * r, .12f);
            paint.Shaft(R(c, .46f), R(b, .46f), .045f, .045f, Painter.Bronze, 6);
            paint.Face(R(a - .13f, .44f), R(a + .13f, .44f), R(a, .2f) + new Vector3(0, 0, .1f), new Vector3(0, 0, -1f), Painter.Gold);
            paint.Face(R(a - .13f, .44f), R(a + .13f, .44f), R(a, .2f) + new Vector3(0, 0, .1f), new Vector3(0, 0, 1f), Painter.Bronze);
        }
        return paint.Bake(Light.Paint);
    }

    public override void Begin() => _lit = false;
    public override void Take(Vector3 way, List<Vector3> on) => _lit = true;

    public override void Settle(float dt)
    {
        (_time, _dark) = _lit ? (_time + dt, 0f) : (_dark > .12f ? 0f : _time, _dark + dt);
        bool want = Toothed ? On || _time >= Needs : _lit || On && _dark < .2f;
        if (want != On)
        {
            On = want;
            if (Toothed) Sfx.Play("shell_lock", GlobalPosition);
            else if (On) Sfx.Play("shell_light", GlobalPosition);
            Changed?.Invoke(On);
        }
        float glow = On ? 1f : _lit ? .35f + .5f * Min(1f, _time / Needs) : 0f;
        if (IsEqualApprox(_glow, glow) && IsEqualApprox(_bite, On ? 1f : 0f)) return;
        _glow = MoveToward(_glow, glow, dt * 5f);
        _bite = MoveToward(_bite, On ? 1f : 0f, dt * 7f);
        Pose();
    }

    private void Pose()
    {
        _pearl.EmissionEnergyMultiplier = 2.4f * _glow;
        _light.LightEnergy = 1.5f * _glow;
        if (!Toothed) return;
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? 1f : -1f;
            _jaws[i].Position = new Vector3(0, side * .34f * (1f - _bite), 0);
            _jaws[i].Rotation = new Vector3(0, 0, i == 0 ? 0f : Pi);
        }
    }
}
