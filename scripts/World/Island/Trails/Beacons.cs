using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.UI;
using HeroQuest.Weights;
using static Godot.Mathf;

namespace HeroQuest.World.Island.Trails;

/// <summary>
/// Shows at every puzzle where something can be done: a ring on the ground where the hero has to stand, and a sign over the
/// thing itself. Gold: use it or pick it up. A question mark: read what it is about. Jade: stand here, or put something
/// here. Orange: shoot at it, strike it, throw at it. Whatever the key would work right now shines brighter.
/// </summary>
public partial class Beacons : Node3D
{
    public enum Sort { Use, Look, Place, Aim }

    private sealed class Spot
    {
        public Node3D Of;
        public string Puzzle;
        public Sort Sort;
        public Func<bool> Ready;
        /// <summary>From the node to the sign, in its own frame. Wide: of the ring, or 0 for none.</summary>
        public Vector3 Star;
        public float Wide;
        /// <summary>It can move, so the signs go along.</summary>
        public bool Moves, Always;
        public Node3D Sign, Ring;
        public float Shown;
        public bool On;
    }

    /// <summary>From how far away one sees them. Targets are seen from as far away as one can hit them.</summary>
    private const float Far = 14f, Close = 11f, FarAim = 62f;
    private readonly List<Spot> _spots = new();
    private readonly List<Reader> _readers = new();
    private float _wait, _time;
    private static Mesh _gem, _arrow, _hoop, _circle;
    private static readonly StandardMaterial3D[] Dim = new StandardMaterial3D[4], Bright = new StandardMaterial3D[4];
    private static readonly Color[] Tones = { new("ffd061"), new("bfe4ff"), new("58f0c8"), new("ff8a3c") };

    /// <summary>When everything on the island stands, and the posts are known.</summary>
    public void Build(Island island)
    {
        Shapes();
        foreach (var node in island.GetChildren()) if (node is Trail trail) Collect(trail, trail);
        // Chests and fires belong to nobody's trail, but the key works them as well.
        var others = GetTree().GetNodesInGroup(IUsable.Group).OfType<Node3D>().Where(n => n is IUsable and not (Reader or Wild.Animal)).ToList();
        foreach (var reader in _readers) if (reader.Post is { } post) Settle(reader, post, island.Land, others);
    }

    /// <summary>
    /// Finds a place beside the post where the key can only mean the note: out of reach of everything else, on dry and level
    /// ground.
    /// </summary>
    private static void Settle(Reader reader, Transform3D post, Land land, List<Node3D> others)
    {
        var choices = new List<(float Worth, Vector3 At)>();
        foreach (float far in new[] { .8f, 1.15f, 1.5f, 2.1f, 2.8f })
            foreach (float turn in new[] { 0f, .6f, -.6f, 1.2f, -1.2f, 1.8f, -1.8f, 2.5f, -2.5f, Pi })
            {
                var p = post * new Vector3(Sin(turn) * far, 0, Cos(turn) * far);
                var ground = land.On(p.X, p.Z);
                // Some posts stand on a wall or a platform and not on the ground.
                bool earth = Abs(ground.Y - post.Origin.Y) < 1.1f;
                if (earth) p = ground + Vector3.Up * .02f;
                float steep = earth ? Max(0f, .9f - land.NormalAt(p.X, p.Z).Y) : 0f;
                float free = 3f;
                foreach (var other in others)
                    if (Abs(other.GlobalPosition.Y - p.Y) < 2.4f) free = Min(free, other.GlobalPosition.DistanceTo(p) - ((IUsable)other).Range);
                // Before the post and close to it, if there is room.
                float worth = Min(free, .35f) * 10f - far - Abs(turn) * .35f - Abs(p.Y - post.Origin.Y) * .8f - steep * 25f - (Water.LevelAt(p) > p.Y ? 5f : 0f);
                choices.Add((worth, p));
            }
        reader.Choices = choices.OrderByDescending(c => c.Worth).Select(c => c.At).ToArray();
        reader.GlobalPosition = reader.Choices[0];
    }

    /// <summary>
    /// Only the ground itself knows whether somebody can stand there, and it is only there when the hero comes near. So the
    /// first of the places that really carries somebody is taken then.
    /// </summary>
    private void Stand(Reader reader)
    {
        var space = GetWorld3D().DirectSpaceState;
        foreach (var p in reader.Choices)
        {
            using var down = PhysicsRayQueryParameters3D.Create(p + Vector3.Up * 1.3f, p + Vector3.Down * 1.3f, Layers.World | Layers.Grille);
            float low = float.MaxValue, high = float.MinValue;
            Vector3? middle = null;
            foreach (var off in new[] { Vector3.Zero, Vector3.Right * .26f, Vector3.Left * .26f, Vector3.Forward * .26f, Vector3.Back * .26f })
            {
                (down.From, down.To) = (p + off + Vector3.Up * 1.3f, p + off + Vector3.Down * 1.3f);
                var hit = space.IntersectRay(down);
                if (hit.Count == 0 || hit["normal"].AsVector3().Y < .8f) { low = float.MinValue; break; }
                var at = hit["position"].AsVector3();
                middle ??= at;
                (low, high) = (Min(low, at.Y), Max(high, at.Y));
            }
            if (middle is not { } foot || high - low > .34f) continue;
            using var body = new CapsuleShape3D { Radius = .3f, Height = 1.4f };
            using var room = new PhysicsShapeQueryParameters3D { Shape = body, Transform = new Transform3D(Basis.Identity, foot + Vector3.Up * 1.1f), CollisionMask = Layers.World | Layers.Grille };
            if (space.IntersectShape(room, 1).Count > 0) continue;
            reader.GlobalPosition = foot + Vector3.Up * .02f;
            break;
        }
        reader.Choices = null;
    }

    private void Collect(Trail trail, Node node)
    {
        foreach (var child in node.GetChildren())
        {
            switch (child)
            {
                case Reader reader:
                    _readers.Add(reader);
                    if (reader.Post != null) Add(trail, reader, Sort.Look, () => reader.Live, Vector3.Up * reader.High, .4f);
                    break;
                case Lever lever: Add(trail, lever, Sort.Use, () => lever.Live, lever.Star ?? Vector3.Up * 1.45f, .52f).Always = lever.Always; break;
                case Knob { Reads: true } words: Add(trail, words, Sort.Look, () => words.Live, Vector3.Up * 1.25f, .3f).Always = words.Always; break;
                case Sight sight: Add(trail, sight, Sort.Look, () => Water.LevelAt(sight.GlobalPosition) < sight.GlobalPosition.Y + .3f, Vector3.Up * 1.25f, .3f); break;
                case Knob knob: Add(trail, knob, Sort.Use, () => knob.Live, knob.Star ?? Vector3.Up * 1.25f, .3f).Always = knob.Always; break;
                case Handle handle: Add(trail, handle, Sort.Use, () => handle.Live, Vector3.Up * 1.4f, .62f); break;
                case Hotspot spot: Add(trail, spot, spot.Sort, () => spot.When?.Invoke() != false, spot.Star, spot.Wide).Moves = spot.Moves; break;
                case Cargo { Fixed: false } cargo: Add(trail, cargo, Sort.Use, () => !cargo.Held && cargo.On == null && cargo.Visible, Vector3.Up * (cargo.Tall + .42f), 0f).Moves = true; break;
            }
            Collect(trail, child);
        }
    }

    private Spot Add(Trail trail, Node3D of, Sort sort, Func<bool> ready, Vector3 star, float wide)
    {
        string puzzle = of switch { Reader reader => reader.Id, Hotspot { Id: not "" } spot => spot.Id, _ => trail.Nearest(of.GlobalPosition) };
        var made = new Spot { Of = of, Puzzle = puzzle, Sort = sort, Ready = ready, Star = star, Wide = wide };
        _spots.Add(made);
        return made;
    }

    // ---- shapes --------------------------------------------------------------------------------------------------
    private static void Shapes()
    {
        if (_gem != null) return;
        for (int i = 0; i < 4; i++)
        {
            StandardMaterial3D Paint(float alpha, float light) => new()
            {
                AlbedoColor = new Color(Tones[i].Lerp(Colors.White, light), alpha), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha, DisableReceiveShadows = true, DisableFog = true,
            };
            (Dim[i], Bright[i]) = (Paint(.6f, 0f), Paint(1f, .3f));
        }
        _gem = Pointed(.075f, .13f, .13f);
        _arrow = Pointed(.12f, .05f, .24f);
        // A flat band around the origin, lying down, and one that stands and always looks at the eye.
        Mesh Band(float inner, float outer, bool stands)
        {
            var tool = new SurfaceTool();
            tool.Begin(Mesh.PrimitiveType.Triangles);
            const int n = 40;
            Vector3 P(int k, float r) { float a = k * Tau / n; return stands ? new Vector3(Cos(a) * r, Sin(a) * r, 0) : new Vector3(Cos(a) * r, 0, Sin(a) * r); }
            for (int k = 0; k < n; k++)
            {
                if (stands && k % 10 is 4 or 5) continue;
                foreach (var p in new[] { P(k, inner), P(k, outer), P(k + 1, outer), P(k, inner), P(k + 1, outer), P(k + 1, inner) }) tool.AddVertex(p);
            }
            return tool.Commit();
        }
        _circle = Band(.84f, 1f, false);
        _hoop = Band(.19f, .25f, true);
    }

    /// <summary>Four sides, a point above and a point below.</summary>
    private static Mesh Pointed(float wide, float up, float down)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        var corners = new[] { Vector3.Right, Vector3.Back, Vector3.Left, Vector3.Forward };
        for (int i = 0; i < 4; i++)
            foreach (var tip in new[] { Vector3.Up * up, Vector3.Down * down })
                foreach (var p in new[] { corners[i] * wide, corners[(i + 1) % 4] * wide, tip }) tool.AddVertex(p);
        return tool.Commit();
    }

    private void Make(Spot spot)
    {
        if (spot.Sort == Sort.Look)
            spot.Sign = new Label3D
            {
                Text = "?", FontSize = 96, PixelSize = .0042f, OutlineSize = 26, Modulate = Tones[1], OutlineModulate = new Color("172435"), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
        else spot.Sign = new MeshInstance3D { Mesh = spot.Sort switch { Sort.Place => _arrow, Sort.Aim => _hoop, _ => _gem }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(spot.Sign);
        if (spot.Wide > 0f) AddChild(spot.Ring = new MeshInstance3D { Mesh = _circle, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        Lay(spot);
        Tint(spot, false);
    }

    /// <summary>The ring lies on whatever carries the hero there.</summary>
    private void Lay(Spot spot)
    {
        if (spot.Ring == null) return;
        var at = spot.Of.GlobalPosition;
        using var ray = PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 1.1f, at + Vector3.Down * 1.6f, Layers.World | Layers.Grille);
        // The box of a lever, or the capstan itself, is not the ground.
        if (spot.Of is CollisionObject3D body) ray.Exclude = new() { body.GetRid() };
        else foreach (var child in spot.Of.GetChildren()) if (child is CollisionObject3D part) ray.Exclude = new(ray.Exclude) { part.GetRid() };
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(ray);
        Vector3 place = hit.Count > 0 ? hit["position"].AsVector3() : at, up = hit.Count > 0 ? hit["normal"].AsVector3() : Vector3.Up;
        if (up.Y < .6f) up = Vector3.Up;
        var side = up.Cross(Vector3.Forward).Normalized();
        spot.Ring.Transform = new Transform3D(new Basis(side, up, side.Cross(up)), place + up * .045f);
    }

    private static void Tint(Spot spot, bool on)
    {
        spot.On = on;
        var look = (on ? Bright : Dim)[(int)spot.Sort];
        if (spot.Sign is MeshInstance3D sign) sign.MaterialOverride = look;
        if (spot.Ring is MeshInstance3D ring) ring.MaterialOverride = look;
    }

    // ---- every moment ----------------------------------------------------------------------------------------------
    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        if (DungeonDirector.Hero(this) is not { } hero) return;
        var here = hero.GlobalPosition;
        bool look = (_wait -= dt) <= 0f;
        if (look) _wait = .12f;
        // Somebody looks through a slit, or the story shows something: then nothing hangs in the picture.
        bool seen = hero.Visible && hero.ProcessMode != ProcessModeEnum.Disabled;
        var eye = GetViewport().GetCamera3D();
        foreach (var spot in _spots)
        {
            if (!look && (spot.Shown <= 0f || !IsInstanceValid(spot.Of) || !spot.Of.IsInsideTree())) continue;
            if (look)
            {
                if (spot.Of is Reader { Choices: not null } fresh && fresh.GlobalPosition.DistanceTo(here) < 40f && Engine.GetPhysicsFrames() > 8) Stand(fresh);
                float far = seen && IsInstanceValid(spot.Of) && spot.Of.IsInsideTree() ? spot.Of.GlobalPosition.DistanceTo(here) : 999f;
                float most = spot.Sort == Sort.Aim ? FarAim : Far;
                // A target only shows while the hero is at the puzzle to which it belongs.
                if (spot.Sort == Sort.Aim && (!Atlas.Posts.TryGetValue(spot.Puzzle, out var post) || post.DistanceTo(here) > 28f)) most = 0f;
                bool wanted = far < most && (spot.Always || !GameState.Done.Contains(spot.Puzzle)) && spot.Of.IsVisibleInTree() && spot.Ready();
                spot.Shown = !wanted ? 0f : spot.Sort == Sort.Aim ? Clamp(far / 9f, 1f, 4.5f) : Max(.02f, 1f - SmoothStep(Close, Far, far));
                if (wanted && spot.Sign == null) Make(spot);
                if (spot.Sign == null) continue;
                spot.Sign.Visible = wanted;
                if (spot.Ring != null) spot.Ring.Visible = wanted;
                if (!wanted) continue;
                if (spot.Moves) Lay(spot);
                bool on = hero.OfferedNode == spot.Of;
                if (on != spot.On) Tint(spot, on);
            }
            float k = spot.Shown * (spot.On ? 1.55f + .12f * Sin(_time * 6f) : 1f);
            var at = spot.Of.GlobalTransform * spot.Star + Vector3.Up * .05f * Sin(_time * 2.6f + spot.Star.X);
            var turn = spot.Sort == Sort.Aim && eye != null ? eye.GlobalBasis.Orthonormalized() * new Basis(Vector3.Back, _time * .8f) : new Basis(Vector3.Up, _time * (spot.On ? 2.6f : 1.1f));
            if (spot.Sort == Sort.Look) turn = Basis.Identity;
            spot.Sign.GlobalTransform = new Transform3D(turn.Scaled(Vector3.One * k), at);
            if (spot.Ring == null) continue;
            float r = spot.Wide * spot.Shown * (spot.On ? 1.2f + .1f * Sin(_time * 6f) : 1f);
            var lies = spot.Ring.Transform.Basis.Orthonormalized();
            spot.Ring.Transform = spot.Ring.Transform with { Basis = lies.Scaled(Vector3.One * Max(.01f, r)) };
        }
        if (look) Introduce(hero);
    }

    /// <summary>Whoever comes to a puzzle for the first time gets its note without having to ask.</summary>
    private void Introduce(PlayerController hero)
    {
        if (GuideCard.Of(this) is not { } card || hero.Current != PlayerController.State.Move || !hero.IsOnFloor() || Music.Fighting) return;
        // The note of the puzzle he comes from makes room, but not while he still stands there.
        if (card.Stage > 0 && Atlas.Posts.TryGetValue(card.Id, out var last) && last.DistanceTo(hero.GlobalPosition) < 12f) return;
        foreach (var reader in _readers)
        {
            var way = reader.GlobalPosition - hero.GlobalPosition;
            if (Abs(way.Y) > 2.4f || new Vector2(way.X, way.Z).Length() > 5.5f || !reader.Live || Guide.Read(reader.Id)) continue;
            card.Open(reader.Id);
            return;
        }
    }

    // For the tests.
    public string[] Lit() => _spots.Where(s => s.Shown > 0f).Select(s => $"{s.Puzzle}:{s.Sort}:{s.Of.Name}").ToArray();
    public int Count => _spots.Count;
    public string[] Owners() => _spots.Select(s => $"{s.Puzzle}:{s.Sort}").Distinct().ToArray();
}

/// <summary>A place at a puzzle where the use key does nothing, but where something belongs: feet, a weight, an arrow.</summary>
public partial class Hotspot : Node3D
{
    public Beacons.Sort Sort;
    public Func<bool> When;
    /// <summary>The puzzle, if it is not the nearest one.</summary>
    public string Id = "";
    public Vector3 Star = Vector3.Up * .55f;
    public float Wide;
    public bool Moves;
}

/// <summary>
/// Where the hero can ask what a puzzle is about: in front of it, and at its post. First comes what has to be done, whoever
/// asks again gets a hint, and after that the note can be put away.
/// </summary>
public partial class Reader : Knob, IUsable
{
    public string Id = "";
    public float High = 1.35f;
    /// <summary>Where the post stands to which it belongs, or null for a place before the puzzle itself.</summary>
    public Transform3D? Post;
    /// <summary>Places beside it that would do, the best one first, until one of them has been taken.</summary>
    internal Vector3[] Choices;
    public bool Last => true;

    public Reader()
    {
        (Late, Star, Hands) = (true, null, false);
        When = () => Water.LevelAt(GlobalPosition) < GlobalPosition.Y + .3f;
        Says = () => GameState.Done.Contains(Id) ? "" : (GuideCard.Of(this) is { } card && card.Id == Id ? card.Stage : 0) switch { 1 => Lang.Key("Get a hint"), 2 => Lang.Key("Put the note away"), _ => Lang.Key("Look at it") };
        Done = () => GuideCard.Of(this)?.Next(Id);
    }
}
