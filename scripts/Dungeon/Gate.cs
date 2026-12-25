using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>
/// Closes a 3 x 4 m doorway. Origin: middle of the threshold. The slab rises into the wall above,
/// the grille sinks and lets arrows and blades through, the lid is a 6.6 m trapdoor that slides aside,
/// and the timber door, the shutter of brass, the sluice, the stone of the tomb, the plates of the forge and the eye of the deep go up like the slab.
/// </summary>
public partial class Gate : Node3D, IMechanism
{
    public enum Make { Slab, Grille, Lid, Timber, Shutter, Sluice, Tomb, Plates, Eye }

    [Export] public Make Style;
    [Export] public bool StartOpen;
    [Export] public float Travel = 3.9f;
    /// <summary>In the belfry: stands open while this Hour (0 Dusk, 1 Dawn, 2 Noon) rules, and only then.</summary>
    [Export] public int OpenAt = -1;

    public bool IsOpen { get; private set; }
    private AnimatableBody3D _slab;
    private Tween _move;
    private Vector3 Aside => Style switch { Make.Grille => Vector3.Down * 4.05f, Make.Lid => Vector3.Left * 6.8f, _ => Vector3.Up * Travel };

    public override void _Ready()
    {
        AddToGroup("noclimb");
        _slab = new AnimatableBody3D { Name = "Slab", CollisionLayer = Style == Make.Grille ? Layers.Grille : Layers.World, CollisionMask = 0, SyncToPhysics = false };
        AddChild(_slab);
        if (Style == Make.Lid)
        {
            VaultKit.Make("Lid", _slab);
            VaultKit.Box(_slab, new Vector3(6.6f, .5f, 6.6f), Vector3.Down * .25f);
        }
        else
        {
            if (Style == Make.Timber) _slab.AddChild(new MeshInstance3D { Name = "Timber", Mesh = _timber ??= Timber() });
            else if (Style == Make.Sluice) _slab.AddChild(new MeshInstance3D { Name = "Sluice", Mesh = _sluice ??= Sluice() });
            else if (Style == Make.Tomb) _slab.AddChild(new MeshInstance3D { Name = "Tomb", Mesh = _tomb ??= Tomb() });
            else if (Style == Make.Plates) _slab.AddChild(new MeshInstance3D { Name = "Plates", Mesh = _plates ??= Plates() });
            else if (Style == Make.Eye) _slab.AddChild(new MeshInstance3D { Name = "Eye", Mesh = _eye ??= Eye() });
            else if (Style == Make.Shutter) _slab.AddChild(new MeshInstance3D { Name = "Shutter", Mesh = _shutter ??= Shutter() });
            else
            {
                var mesh = VaultKit.Make(Style == Make.Grille ? "Grille" : "GateSlab", _slab);
                if (Style == Make.Grille && OpenAt >= 0) Hours.Paint(mesh, (Hour)OpenAt, .9f);
            }
            VaultKit.Box(_slab, new Vector3(3f, 4f, .4f), Vector3.Up * 2f);
        }
        IsOpen = StartOpen;
        _slab.Position = StartOpen ? Aside : Vector3.Zero;
        SetPhysicsProcess(OpenAt >= 0);
    }

    private static Mesh _sluice;
    /// <summary>Thick wet boards between two racks of iron teeth, and a wave cut out of bronze.</summary>
    private static Mesh Sluice()
    {
        var paint = new World.Painter(90);
        Color tar = World.Painter.Paint("4a3526"), iron = World.Painter.Paint("3c3a38"), bronze = World.Painter.Bronze, cream = World.Painter.Paint("eadfbe"), slime = World.Painter.Paint("55663a");
        for (int i = 0; i < 9; i++)
        {
            var wood = tar.Lerp(slime, Mathf.Clamp(.5f - i * .16f, 0f, 1f)) * paint.Range(.85f, 1.12f);
            paint.Block(new Vector3(0, i * .445f, 0), new Vector3(2.96f, .435f, .28f), wood, rough: .008f);
        }
        foreach (int s in new[] { -1, 1 })
        {
            paint.Block(new Vector3(s * 1.08f, 0, 0), new Vector3(.24f, 4f, .4f), iron, rough: .004f);
            for (int i = 0; i < 16; i++) foreach (int face in new[] { -1, 1 }) paint.Block(new Vector3(s * 1.08f, .06f + i * .25f, face * .23f), new Vector3(.2f, .12f, .1f), iron * 1.25f, rough: .003f);
        }
        foreach (int face in new[] { -1, 1 })
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 8; i++)
                {
                    Vector3 P(float x) => new(x, 1.7f + row * .3f + .1f * Mathf.Sin(x * 5f + row), face * .17f);
                    float a = -.84f + i * .21f;
                    paint.Beam(P(a), P(a + .21f), .07f, .1f - .02f * row, row == 1 ? cream : bronze, Vector3.Up);
                }
        return paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") });
    }

    private static Mesh _eye;
    /// <summary>A slab of dark stone with a closed eye on it. Its five lashes have the colours of the wardens.</summary>
    private static Mesh Eye()
    {
        var paint = new World.Painter(95);
        Color stone = World.Painter.Paint("4f4a63"), dark = World.Painter.Paint("1c1930"), bronze = World.Painter.Bronze, bone = World.Painter.Paint("cfc9d8");
        for (int i = 0; i < 4; i++)
            for (int k = 0; k < 2; k++) paint.Block(new Vector3((k - .5f) * 1.48f, i * .995f, 0), new Vector3(1.47f, .985f, .32f), stone * paint.Range(.82f, 1.08f), rough: .012f);
        foreach (int s in new[] { -1, 1 }) paint.Block(new Vector3(s * 1.42f, 0, 0), new Vector3(.12f, 3.98f, .4f), bronze * .7f, rough: .004f);
        foreach (int face in new[] { -1, 1 })
        {
            Vector3 P(float x, float y, float lift = 0f) => new(x, y, face * (.185f + lift));
            void Tri(Vector3 a, Vector3 b, Vector3 c, Color col) => paint.Face(a, b, c, new Vector3(0, 2f, 0), col);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.Tau / 24f, b = (i + 1) * Mathf.Tau / 24f;
                Tri(P(0, 2.2f), P(Mathf.Cos(a) * 1.05f, 2.2f + Mathf.Sin(a) * 1.05f), P(Mathf.Cos(b) * 1.05f, 2.2f + Mathf.Sin(b) * 1.05f), dark);
                paint.Beam(P(Mathf.Cos(a) * 1.05f, 2.2f + Mathf.Sin(a) * 1.05f), P(Mathf.Cos(b) * 1.05f, 2.2f + Mathf.Sin(b) * 1.05f), .08f, .06f, bronze);
            }
            for (int i = 0; i < 12; i++)
            {
                // The lid, and below it the lashes.
                float x0 = -.84f + i * .14f, x1 = x0 + .14f;
                float Lid(float x) => 2.32f - .3f * (1f - x * x / .7f);
                paint.Beam(P(x0, Lid(x0), .012f), P(x1, Lid(x1), .012f), .1f, .06f, bone);
            }
            for (int i = 0; i < 5; i++)
            {
                float x = -.6f + i * .3f, y = 2.32f - .3f * (1f - x * x / .7f);
                Tri(P(x - .07f, y, .02f), P(x + .07f, y, .02f), P(x * 1.35f, y - .5f, .02f), World.Island.TheSink.Signs[i].SrgbToLinear());
            }
        }
        return paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") });
    }

    private static Mesh _plates;
    /// <summary>Six plates of iron, riveted like scales, and on them a spear of bronze that points down into a drop of light.</summary>
    private static Mesh Plates()
    {
        var paint = new World.Painter(94);
        Color iron = World.Painter.Paint("4b4753"), dark = World.Painter.Paint("2b2831"), copper = World.Painter.Paint("c9773f"), bronze = World.Painter.Bronze, ember = World.Painter.Paint("ffb45e");
        paint.Block(Vector3.Zero, new Vector3(2.96f, 3.98f, .2f), dark, rough: .004f);
        for (int i = 0; i < 6; i++)
            for (int k = 0; k < 3; k++)
            {
                float wide = i % 2 == 0 ? .96f : k == 1 ? .96f : 1f, x = (k - 1) * .985f + (i % 2 == 0 ? 0f : (k - 1) * -.02f);
                paint.Block(new Vector3(x, .03f + i * .655f, 0), new Vector3(wide, .64f, .3f + .03f * (i % 2)), iron * paint.Range(.82f, 1.12f), rough: .012f);
                foreach (int face in new[] { -1, 1 }) foreach (int s in new[] { -1, 1 }) paint.Shaft(new Vector3(x + s * .4f, .56f + i * .655f, face * .15f), new Vector3(x + s * .4f, .56f + i * .655f, face * .2f), .045f, .03f, copper, 6);
            }
        foreach (int s in new[] { -1, 1 }) paint.Block(new Vector3(s * 1.4f, 0, 0), new Vector3(.16f, 3.98f, .4f), copper * .75f, rough: .004f);
        foreach (int face in new[] { -1, 1 })
        {
            Vector3 P(float x, float y) => new(x, y, face * .2f);
            var inside = new Vector3(0, 2f, 0);
            paint.Beam(P(0, 1.35f), P(0, 3.3f), .1f, .08f, bronze, Vector3.Right);
            paint.Beam(P(-.3f, 2.9f), P(.3f, 2.9f), .08f, .07f, bronze, Vector3.Up);
            paint.Face(P(-.24f, 1.5f), P(.24f, 1.5f), P(0, .86f), inside, bronze * 1.1f);
            paint.Face(P(-.24f, 1.5f), P(.24f, 1.5f), P(0, 1.72f), inside, bronze);
            for (int i = 0; i < 14; i++) { float a = i * Mathf.Tau / 14f, b = (i + 1) * Mathf.Tau / 14f; paint.Beam(P(Mathf.Cos(a) * .78f, 2.05f + Mathf.Sin(a) * .78f), P(Mathf.Cos(b) * .78f, 2.05f + Mathf.Sin(b) * .78f), .07f, .07f, copper, Vector3.Back); }
            paint.Face(P(-.1f, .62f), P(.1f, .62f), P(0, .82f), inside, ember);
            paint.Face(P(-.1f, .62f), P(.1f, .62f), P(0, .5f), inside, ember);
        }
        return paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") });
    }

    private static Mesh _tomb;
    /// <summary>A pale slab in a frame of bronze, and on it a tree whose roots are as wide as its crown.</summary>
    private static Mesh Tomb()
    {
        var paint = new World.Painter(92);
        Color stone = World.Painter.Paint("c4b999"), red = World.Painter.Paint("a93a2d"), bronze = World.Painter.Bronze, bark = World.Painter.Paint("6d5140"), leaf = World.Painter.Paint("6f9145");
        // The stones end a finger above the bronze, and the rails above the sill: seen from below, a raised door would flicker.
        for (int i = 0; i < 4; i++) paint.Block(new Vector3(0, i == 0 ? .03f : i, 0), new Vector3(2.96f, i == 0 ? .955f : .985f, .3f), stone * paint.Range(.8f, .96f), rough: .012f);
        foreach (int s in new[] { -1, 1 }) paint.Block(new Vector3(s * 1.38f, .015f, 0), new Vector3(.2f, 3.97f, .37f), bronze * .8f, rough: .004f);
        foreach (float y in new[] { 0f, 3.8f }) paint.Block(new Vector3(0, y, 0), new Vector3(2.9f, .2f, .38f), bronze * .8f, rough: .004f);
        foreach (int face in new[] { -1, 1 })
        {
            Vector3 P(float x, float y) => new(x, 2f + y, face * .17f);
            for (int i = 0; i < 26; i++)
            {
                float a = i * Mathf.Tau / 26f, b = (i + 1) * Mathf.Tau / 26f;
                paint.Shaft(P(Mathf.Cos(a) * 1.04f, Mathf.Sin(a) * 1.4f), P(Mathf.Cos(b) * 1.04f, Mathf.Sin(b) * 1.4f), .05f, .05f, red, 6);
            }
            paint.Shaft(P(0, -.42f), P(0, .42f), .1f, .08f, bark, 7);
            foreach (int k in new[] { -1, 1 })
                foreach (int s in new[] { -1, 1 })
                    foreach (var (x, y) in new[] { (.72f, .5f), (.5f, .82f), (.2f, 1.04f) })
                    {
                        Vector3 foot = P(0, k * .3f), elbow = P(s * x * .5f, k * (.34f + y * .3f)), tip = P(s * x, k * y);
                        paint.Shaft(foot, elbow, .055f, .045f, bark, 6);
                        paint.Shaft(elbow, tip, .045f, .015f, bark, 6);
                        if (k > 0) paint.Boulder(tip, .1f, leaf, .8f, 0f, 2, 6, true);
                    }
        }
        return paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") });
    }

    private static Mesh _shutter;
    /// <summary>Slats of brass in an iron frame, and half a sun that rises over a wave.</summary>
    private static Mesh Shutter()
    {
        var paint = new World.Painter(89);
        Color iron = World.Painter.Paint("2f3f4a"), brass = World.Painter.Bronze, gold = World.Painter.Gold, sea = World.Painter.Paint("2c7f8c"), foam = World.Painter.Paint("cfe3df");
        paint.Block(Vector3.Zero, new Vector3(2.96f, 4f, .14f), iron * .8f, rough: .004f);
        foreach (int s in new[] { -1, 1 }) paint.Block(new Vector3(s * 1.4f, 0, 0), new Vector3(.2f, 4f, .38f), iron, rough: .004f);
        foreach (float y in new[] { 0f, 1.32f, 2.72f, 3.82f }) paint.Block(new Vector3(0, y, 0), new Vector3(2.9f, .18f, .36f), iron, rough: .004f);
        foreach (int face in new[] { -1, 1 })
        {
            for (int i = 0; i < 15; i++)
            {
                float y = .26f + i * .25f;
                if (y is > 1.26f and < 2.8f) continue;
                paint.Beam(new Vector3(-1.28f, y, face * .11f), new Vector3(1.28f, y, face * .11f), .2f, .05f, brass * paint.Range(.7f, .95f), new Vector3(0, .5f, face));
            }
            float z = face * .1f;
            Vector3 P(float x, float y) => new(x, 1.9f + y, z);
            var inside = new Vector3(0, 2f, 0);
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.Pi * i / 12f, b = Mathf.Pi * (i + 1) / 12f;
                paint.Face(P(0, 0), P(Mathf.Cos(a) * .42f, Mathf.Sin(a) * .42f), P(Mathf.Cos(b) * .42f, Mathf.Sin(b) * .42f), inside, gold);
                if (i % 2 == 0) paint.Face(P(Mathf.Cos(a) * .5f, Mathf.Sin(a) * .5f), P(Mathf.Cos(b) * .5f, Mathf.Sin(b) * .5f), P(Mathf.Cos((a + b) / 2f) * .74f, Mathf.Sin((a + b) / 2f) * .74f), inside, brass);
            }
            for (int i = 0; i < 6; i++)
            {
                float x = -1.26f + i * .42f;
                paint.Face(P(x, -.02f), P(x + .42f, -.02f), P(x + .3f, .14f), inside, foam);
                paint.Face(P(x, -.02f), P(x + .42f, -.02f), P(x + .42f, -.4f), inside, sea);
                paint.Face(P(x, -.02f), P(x + .42f, -.4f), P(x, -.4f), inside, sea * .8f);
            }
        }
        return paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") });
    }

    private static Mesh _timber;
    /// <summary>Planks behind iron bands, with a scale in the middle.</summary>
    private static Mesh Timber()
    {
        var paint = new World.Painter(88);
        Color wood = World.Painter.Paint("8a5a36"), iron = World.Painter.Paint("4a4344"), gold = World.Painter.Gold, teal = World.Painter.Paint("2a8078");
        for (int i = 0; i < 7; i++) paint.Block(new Vector3((i - 3) * .428f, 0, 0), new Vector3(.42f, 4f, .26f), wood * paint.Range(.82f, 1.08f), rough: .006f);
        foreach (float y in new[] { .35f, 1.95f, 3.55f })
        {
            paint.Block(new Vector3(0, y, 0), new Vector3(3f, .2f, .36f), iron, rough: .004f);
            for (int i = 0; i < 7; i++)
                foreach (int face in new[] { -1, 1 }) paint.Shaft(new Vector3((i - 3) * .428f, y + .1f, face * .17f), new Vector3((i - 3) * .428f, y + .1f, face * .23f), .05f, .03f, World.Painter.Bronze, 7);
        }
        foreach (int face in new[] { -1, 1 })
        {
            paint.Shaft(new Vector3(0, 2.05f, face * .1f), new Vector3(0, 2.05f, face * .22f), .62f, .6f, teal, 20);
            float z = face * .235f;
            paint.Beam(new Vector3(0, 1.7f, z), new Vector3(0, 2.42f, z), .06f, .03f, gold, Vector3.Right);
            paint.Beam(new Vector3(-.4f, 2.34f, z), new Vector3(.4f, 2.34f, z), .05f, .03f, gold, Vector3.Up);
            foreach (int side in new[] { -1, 1 })
            {
                paint.Beam(new Vector3(side * .38f, 2.34f, z), new Vector3(side * .38f, 2.0f, z), .02f, .02f, gold, Vector3.Right);
                paint.Shaft(new Vector3(side * .38f, 1.93f, z), new Vector3(side * .38f, 2.0f, z), .07f, .17f, gold, 10);
            }
        }
        return paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") });
    }

    public override void _PhysicsProcess(double delta)
    {
        if (BelfryDirector.Of(this) is { } tower) Set(tower.Now == (Hour)OpenAt);
    }

    public void Open() => Move(true, Style == Make.Lid ? 2.6f : 1.6f);
    public void Close() => Move(false, Style == Make.Lid ? 1.2f : .45f);
    public void Set(bool on)
    {
        if (on) Open();
        else Close();
    }

    private void Move(bool open, float seconds)
    {
        if (IsOpen == open) return;
        IsOpen = open;
        Sfx.Play(open ? "gate_open" : "gate_close", GlobalPosition + Vector3.Up * 2f);
        _move?.Kill();
        _move = CreateTween();
        _move.SetProcessMode(Tween.TweenProcessMode.Physics);
        _move.TweenProperty(_slab, "position", open ? Aside : Vector3.Zero, seconds)
            .SetTrans(open ? Tween.TransitionType.Cubic : Tween.TransitionType.Quad).SetEase(open ? Tween.EaseType.InOut : Tween.EaseType.In);
        if (open) Fx.Dust(this, GlobalPosition + Vector3.Up * .05f, 1.3f);
        else _move.TweenCallback(Callable.From(() =>
        {
            Fx.Dust(this, GlobalPosition + Vector3.Up * .05f, 1.2f);
            DungeonDirector.Rumble(this, .14f, 14f);
        }));
    }
}
