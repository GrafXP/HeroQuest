using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using static Godot.Mathf;

namespace HeroQuest.World.Island;

/// <summary>
/// The bog of the Grey Moor: a blanket of moss over black water. It gives way under whoever walks on it, slowly at first,
/// and lets go of nobody who stands still. White cotton grass only grows where it holds. Grey tufts hold for a moment,
/// and black water not at all. Going under costs a heart, never the last one, and ends on the last dry place.
/// What the feet find is a plate that travels below the hero and sinks.
/// </summary>
public partial class Bog : Node3D
{
    /// <summary>So deep the moss lets go.</summary>
    public const float Deepest = 1.12f;
    private const float Firmly = .03f, Moss = .155f, Black = 1.15f, Holds = 1.5f, Rests = 3.2f;
    public Land Land;

    /// <summary>How deep the hero stands in the moss, in metres.</summary>
    public float Sink { get; private set; } = Firmly;
    /// <summary>How often it has let go of somebody.</summary>
    public int Swallowed { get; private set; }

    private StaticBody3D _plate;
    private ShaderMaterial _look;
    private float[] _tired;
    private float _bubble, _air;
    private bool _in, _told, _grounded;
    private SoundLoop _hum;

    private Land.Fen Fen => Land.Moor;

    public override void _Ready()
    {
        _tired = new float[Fen.Weak.Length];
        AddChild(_plate = new StaticBody3D { Name = "Moss", CollisionLayer = 0, CollisionMask = 0 });
        _plate.AddToGroup("straw");
        _plate.AddToGroup("noclimb");
        VaultKit.Box(_plate, new Vector3(2.8f, .5f, 2.8f), Vector3.Down * .25f);
        Blanket();
        Grass();
        _hum = SoundLoop.On(this, "bog_hum", 0f, new Vector3(278f, Fen.Level, 346f), 1.5f);
    }

    /// <summary>0 holds, 1 moss, 3 black water. On dry ground it says 0 as well.</summary>
    public float Soft(float x, float z)
    {
        if (!Land.InBog(x, z)) return 0f;
        var at = new Vector2(x, z);
        foreach (var t in Fen.Tufts) if (at.DistanceTo(new Vector2(t.X, t.Y)) < t.Z) return 0f;
        for (int i = 0; i < Fen.Weak.Length; i++) if (at.DistanceTo(new Vector2(Fen.Weak[i].X, Fen.Weak[i].Y)) < Fen.Weak[i].Z) return _tired == null || _tired[i] < Holds ? 0f : 2f;
        return Dark(at) > .5f ? 3f : 1f;
    }

    /// <summary>Black water: 1 in the middle of a pool, 0 outside of it.</summary>
    private float Dark(Vector2 at)
    {
        float most = 0f;
        foreach (var p in Fen.Pools)
        {
            var off = at - new Vector2(p.X, p.Y);
            float a = off.Angle(), r = p.Z * (1f + .13f * Sin(a * 3f + p.X) + .08f * Sin(a * 5f + p.Y));
            most = Max(most, 1f - SmoothStep(r - .45f, r + .45f, off.Length()));
        }
        return most;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        for (int i = 0; i < _tired.Length; i++) _tired[i] = Max(0f, _tired[i] - dt * Holds / Rests);
        if (DungeonDirector.Hero(this) is not { } hero) return;
        var at = hero.GlobalPosition;
        float off = new Vector2(at.X - 278f, at.Z - 346f).Length();
        _hum.Level = 1f - SmoothStep(34f, 62f, off);
        _in = Land.InBog(at.X, at.Z) && at.Y > Fen.Level - Deepest - .6f && at.Y < Fen.Level + 7f;
        // Nobody swims in this.
        if (_in && hero.Current == PlayerController.State.Swim) { Swallowed++; hero.Engulf(); }
        bool gone = hero.Current is PlayerController.State.Drown or PlayerController.State.Dead;
        _plate.CollisionLayer = _in && !gone ? Layers.World : 0u;
        if (!_in || gone)
        {
            (Sink, _air, _grounded) = (Firmly, 0f, false);
            Show(at, 0f);
            return;
        }
        float ground = Land.HeightAt(at.X, at.Z), soft = Soft(at.X, at.Z), speed = new Vector2(hero.Velocity.X, hero.Velocity.Z).Length();
        bool stands = hero.IsOnFloor() && at.Y < Fen.Level - Sink + .2f && at.Y > ground + .04f;
        float before = Sink;
        if (stands)
        {
            // Whoever comes down from above goes in deeper than whoever steps on it.
            if (!_grounded && _air > .1f) Sink += soft > 0f ? .2f + Clamp(_air * .16f, 0f, .7f) : 0f;
            for (int i = 0; i < _tired.Length; i++) if (new Vector2(at.X - Fen.Weak[i].X, at.Z - Fen.Weak[i].Y).Length() < Fen.Weak[i].Z) _tired[i] = Min(Holds + .3f, _tired[i] + dt * (1f + Holds / Rests));
            if (soft == 0f) Sink = MoveToward(Sink, Firmly, dt * 1.5f);
            else Sink += dt * (soft > 2.5f ? Black : soft > 1.5f ? .7f : Moss + (speed < .6f ? .3f : .085f * speed) + .06f * (hero.Weight - PlayerController.OwnWeight));
            _air = 0f;
        }
        else if (!hero.IsOnFloor()) _air += dt;
        else (Sink, _air) = (MoveToward(Sink, Firmly, dt * 1.5f), 0f);
        _grounded = hero.IsOnFloor();
        // Near the bank there is ground under the moss.
        Sink = Min(Sink, Min(Deepest, Max(Firmly, Fen.Level - ground + .02f)));
        _plate.GlobalPosition = new Vector3(at.X, Fen.Level - Sink, at.Z);
        if (stands && Sink < before) hero.GlobalPosition += Vector3.Up * (before - Sink);
        Show(at, Clamp(Fen.Level - at.Y, 0f, Deepest));
        if (!stands) return;
        if (Sink > .5f && !_told)
        {
            _told = true;
            DungeonDirector.Hud(this)?.Whisper("The moss gives way. Where the white tufts stand, it holds.");
        }
        if (soft > 0f && (_bubble -= dt) <= 0f)
        {
            _bubble = Lerp(.9f, .35f, Sink / Deepest);
            Sfx.Play("bog_bubble", at with { Y = Fen.Level }, Lerp(-9f, 0f, Sink / Deepest), 1.15f - .3f * Sink);
        }
        if (Sink < Deepest) return;
        Swallowed++;
        hero.Engulf();
    }

    private void Show(Vector3 at, float deep) => _look?.SetShaderParameter("foot", new Vector3(at.X, at.Z, deep));

    // ---- how it looks ----------------------------------------------------------------------------------------------------
    /// <summary>One net over the whole of it. A picture says where it is black and where it holds.</summary>
    private void Blanket()
    {
        const float x0 = 250f, z0 = 307f, w = 54f, d = 77f, grain = .6f;
        const int dots = 3;
        var map = Image.CreateEmpty((int)w * dots, (int)d * dots, false, Image.Format.Rg8);
        for (int j = 0; j < (int)d * dots; j++)
            for (int i = 0; i < (int)w * dots; i++)
            {
                var at = new Vector2(x0 + (i + .5f) / dots, z0 + (j + .5f) / dots);
                float firm = 0f;
                foreach (var t in Fen.Tufts) firm = Max(firm, 1f - SmoothStep(t.Z - .25f, t.Z + .5f, at.DistanceTo(new Vector2(t.X, t.Y))));
                foreach (var t in Fen.Weak) firm = Max(firm, .45f * (1f - SmoothStep(t.Z - .25f, t.Z + .5f, at.DistanceTo(new Vector2(t.X, t.Y)))));
                map.SetPixel(i, j, new Color(firm, Dark(at), 0));
            }
        _look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/bog.gdshader") };
        _look.SetShaderParameter("map", ImageTexture.CreateFromImage(map));
        _look.SetShaderParameter("frame", new Vector4(x0, z0, w, d));
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        int nx = CeilToInt(w / grain), nz = CeilToInt(d / grain);
        var index = new int[(nx + 1) * (nz + 1)];
        int count = 0;
        bool Wet(float x, float z) { for (int k = 0; k < 9; k++) if (Land.InBog(x + (k % 3 - 1) * .9f, z + (k / 3 - 1) * .9f)) return true; return false; }
        for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            {
                float x = x0 + i * grain, z = z0 + j * grain;
                index[j * (nx + 1) + i] = Wet(x, z) ? count++ : -1;
                if (index[j * (nx + 1) + i] < 0) continue;
                tool.SetNormal(Vector3.Up);
                tool.AddVertex(new Vector3(x, Fen.Level, z));
            }
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = index[j * (nx + 1) + i], b = index[j * (nx + 1) + i + 1], c = index[(j + 1) * (nx + 1) + i], e = index[(j + 1) * (nx + 1) + i + 1];
                if (a < 0 || b < 0 || c < 0 || e < 0) continue;
                foreach (int k in new[] { a, b, c, b, e, c }) tool.AddIndex(k);
            }
        tool.SetMaterial(_look);
        AddChild(new MeshInstance3D { Name = "Blanket", Mesh = tool.Commit(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    /// <summary>Cotton grass: white where it holds, grey where it soon will not, and a rim of it around every isle.</summary>
    private void Grass()
    {
        var dice = new RandomNumberGenerator { Seed = 77 };
        var white = new System.Collections.Generic.List<Transform3D>();
        var grey = new System.Collections.Generic.List<Transform3D>();
        void Grow(System.Collections.Generic.List<Transform3D> into, Vector2 middle, float from, float to, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float r = Sqrt(dice.RandfRange(from * from, to * to)), a = dice.RandfRange(0f, Tau), s = dice.RandfRange(.75f, 1.3f);
                var p = new Vector3(middle.X + Cos(a) * r, Fen.Level + .02f, middle.Y + Sin(a) * r);
                p.Y = Max(p.Y, Land.HeightAt(p.X, p.Z));
                into.Add(new Transform3D(new Basis(Vector3.Up, dice.RandfRange(0f, Tau)).Scaled(Vector3.One * s), p));
            }
        }
        foreach (var t in Fen.Tufts) Grow(white, new Vector2(t.X, t.Y), .1f, t.Z, (int)(t.Z * t.Z * 24f));
        foreach (var t in Fen.Weak) Grow(grey, new Vector2(t.X, t.Y), .1f, t.Z, (int)(t.Z * t.Z * 15f));
        foreach (var t in Fen.Isles) Grow(white, new Vector2(t.X, t.Y), t.Z * .75f, t.Z * 1.02f, (int)(t.Z * 13f));
        foreach (var (name, spots, puff, stem) in new[] { ("CottonGrass", white, new Color("f6f4ea"), new Color("8d9a58")), ("GreyGrass", grey, new Color("8f8a80"), new Color("77705a")) })
        {
            var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Tuft(puff.SrgbToLinear(), stem.SrgbToLinear()), InstanceCount = spots.Count };
            for (int i = 0; i < spots.Count; i++) many.SetInstanceTransform(i, spots[i]);
            AddChild(new MultiMeshInstance3D { Name = name, Multimesh = many, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 260f, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off });
        }
    }

    private static ArrayMesh Tuft(Color puff, Color stem)
    {
        var paint = new Painter(61);
        for (int i = 0; i < 5; i++)
        {
            var d = Painter.Radial(i * 1.257f + .3f);
            var top = d * paint.Range(.08f, .2f) + Painter.Up(paint.Range(.34f, .52f));
            paint.Shaft(d * .03f, top, .009f, .006f, stem, 3);
            if (i < 4) paint.Boulder(top, paint.Range(.05f, .075f), puff * paint.Range(.92f, 1f), 1.25f, 0f, 2, 5, true);
        }
        for (int i = 0; i < 6; i++) { var d = Painter.Radial(i * 1.05f); paint.Tri(d * .02f - d.Cross(Vector3.Up) * .014f, d * .02f + d.Cross(Vector3.Up) * .014f, d * .2f + Painter.Up(.24f), stem * .85f, .2f, true); }
        return paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") });
    }
}
