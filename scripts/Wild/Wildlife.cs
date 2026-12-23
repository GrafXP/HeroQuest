using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.World;
using HeroQuest.World.Island;

namespace HeroQuest.Wild;

/// <summary>
/// Keeps the land alive. Every animal has a home that suits its kind; the homes are found from the shape of the
/// island, always the same ones. The animals themselves only exist while the hero is near. Whoever has been hunted
/// comes back after some days.
/// </summary>
public partial class Wildlife : Node3D
{
    public sealed class Hold
    {
        public Species Kind;
        public Vector3 At;
        public int Count;
        public string Key;
        public Vector3[] Ledges = System.Array.Empty<Vector3>();
        /// <summary>A coffer that ravens keep an eye on.</summary>
        public Coffer Watched;
        public bool Family;
        public readonly List<Animal> Out = new();
    }

    /// <summary>Days until a home is full again, and how many animals there are at once at most.</summary>
    private const float Regrow = 2f;
    public const int Most = 64;

    public readonly List<Hold> Homes = new();
    private static readonly List<Vector3> Snags = new();
    private Land _land;
    private float _tick, _age;
    public int Awake => Homes.Sum(h => h.Out.Count);
    [Export] public bool Active = true;

    // ---- where they live ---------------------------------------------------------------------------------
    private readonly record struct Wish(string Id, int Homes, int Few, int Many, float Apart);
    private static readonly Wish[] Wishes =
    {
        new("deer", 17, 3, 6, 75f), new("hare", 34, 1, 3, 34f), new("fox", 12, 1, 1, 80f), new("hedgehog", 16, 1, 2, 40f), new("goat", 17, 2, 4, 34f), new("wolf", 10, 3, 4, 90f), new("bear", 6, 1, 1, 110f), new("boar", 11, 1, 3, 60f),
        new("adder", 15, 1, 1, 36f), new("otter", 7, 2, 2, 50f), new("frog", 16, 3, 5, 24f), new("crab", 20, 2, 4, 28f), new("seal", 8, 3, 5, 60f),
        new("finch", 34, 5, 9, 38f), new("duck", 9, 4, 6, 42f), new("gull", 16, 3, 6, 50f), new("owl", 11, 1, 1, 50f), new("heron", 9, 1, 2, 50f), new("eagle", 7, 1, 2, 110f), new("raven", 7, 2, 4, 70f),
        new("trout", 13, 4, 7, 26f), new("bream", 16, 7, 11, 40f), new("pike", 3, 1, 1, 60f), new("dolphin", 6, 3, 3, 130f),
    };

    public void Build(Land land)
    {
        _land = land;
        Snags.Clear();
        foreach (var plant in land.Plants) if (plant.Kind == Land.Plant.Snag) Snags.Add(plant.At);
        var dice = new System.Random(1222);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        foreach (var wish in Wishes)
        {
            var kind = Bestiary.Of(wish.Id);
            int found = 0;
            for (int i = 0; i < 26000 && found < wish.Homes; i++)
            {
                float x = 8f + dice.NextSingle() * (land.Width - 16f), z = 8f + dice.NextSingle() * (land.Depth - 16f);
                if (!Likes(kind, x, z)) continue;
                var at = Place(kind, x, z);
                // The first steps of a journey and the camps are safe.
                if (kind.Temper == Temper.Fierce && kind.Realm == Realm.Land && (at.DistanceTo(land.Start) < 150f || Camps.Any(c => at.DistanceTo(land.Camp(c)) < 55f))) continue;
                if (Homes.Any(h => h.Kind == kind && h.At.DistanceSquaredTo(at) < wish.Apart * wish.Apart)) continue;
                var hold = new Hold { Kind = kind, At = at, Count = dice.Next(wish.Few, wish.Many + 1), Key = $"{wish.Id}@{x:0},{z:0}", Family = dice.NextSingle() < .55f };
                if (kind.Is(Ways.Cliffs) && (hold.Ledges = Ledges(at)).Length < 7) continue;
                Homes.Add(hold);
                found++;
            }
        }
        SearchTime = clock.Elapsed.TotalMilliseconds;
    }

    /// <summary>Milliseconds spent on finding all homes.</summary>
    public double SearchTime { get; private set; }

    /// <summary>Walls and gardens, where no animal lives: x, z and radius. The monastery, its crown, the lighthouse, the barrow, the half house.</summary>
    private static readonly Vector3[] Inhabited = { new(249, 636, 34), new(224, 627, 34), new(188, 505, 16), new(72, 505, 34), new(474, 706, 13), new(623, 455, 14), new(112, 706, 16) };
    private static readonly string[] Camps = { "Home fire", "Pilgrims' rest", "Moor fire", "Edge camp", "Ferry house", "Woodcutters' camp", "Miners' hut", "Salt huts" };

    /// <summary>Two ravens for every coffer that nobody has opened yet. Look up to find one.</summary>
    public void Watch(IEnumerable<Coffer> coffers)
    {
        foreach (var coffer in coffers)
            if (!coffer.Open) Homes.Add(new Hold { Kind = Bestiary.Of("raven"), At = coffer.GlobalPosition, Count = 2, Key = "raven@" + coffer.Id, Watched = coffer });
    }

    private Vector3 Place(Species kind, float x, float z)
    {
        var at = _land.On(x, z);
        return kind.Realm == Realm.Water || kind.Is(Ways.Floats) && _land.WaterAt(x, z) > at.Y ? at with { Y = _land.WaterAt(x, z) - (kind.Realm == Realm.Water ? .7f : 0f) } : at;
    }

    /// <summary>Whether this kind would live here.</summary>
    private bool Likes(Species kind, float x, float z)
    {
        var region = _land.RegionAt(x, z);
        float y = _land.HeightAt(x, z), level = _land.WaterAt(x, z), deep = level > -900f ? level - y : 0f, flat = _land.NormalAt(x, z).Y;
        float shade = _land.Sample(_land.C, 1, x, z), path = _land.Sample(_land.B, 0, x, z), sand = _land.Sample(_land.B, 1, x, z), snow = _land.Sample(_land.B, 2, x, z), dead = _land.Sample(_land.A, 3, x, z), coast = _land.Sample(_land.C, 0, x, z) * 51f;
        bool dry = deep <= 0f, sea = Mathf.Abs(level) < .01f, lake = Mathf.Abs(level - 12f) < .02f;
        bool wood = region == Land.Region.Rootwood, moor = region == Land.Region.GreyMoor, peaks = region == Land.Region.ForgePeaks, cliffs = region == Land.Region.HighCliffs, home = region == Land.Region.HomeMeadows, mill = region == Land.Region.MillWater, salt = region == Land.Region.SaltCoast;
        bool Bank(float near) { for (int i = 0; i < 8; i++) { var p = Painter.Radial(i * Mathf.Tau / 8f) * near; float l = _land.WaterAt(x + p.X, z + p.Z); if (l > -900f && l - _land.HeightAt(x + p.X, z + p.Z) > .5f && Mathf.Abs(l - y) < 2f) return true; } return false; }
        bool Fresh() { for (int i = 0; i < 8; i++) { var p = Painter.Radial(i * Mathf.Tau / 8f) * 5f; float l = _land.WaterAt(x + p.X, z + p.Z); if (l > 1f) return true; } return false; }
        if (dead > .45f && kind.Id is not ("raven" or "adder")) return false;
        if (kind.Realm == Realm.Land && Inhabited.Any(p => new Vector2(x - p.X, z - p.Y).Length() < p.Z)) return false;
        if (kind.Realm == Realm.Land && !kind.Is(Ways.Cliffs) && (!dry || flat < .86f || path > .3f)) return false;
        return kind.Id switch
        {
            "deer" => (home || wood || mill || cliffs && y < 60f) && flat > .93f && shade < .75f && sand < .2f,
            "hare" => (home || moor || mill || salt || cliffs) && flat > .9f && shade < .5f && sand < .3f,
            "fox" => home || wood || moor || mill,
            "hedgehog" => (home || wood || mill) && shade > .15f,
            "goat" => (cliffs || peaks) && y > 26f && flat > .8f,
            "wolf" => wood || moor || peaks && y < 110f,
            "bear" => wood && shade > .3f || peaks && y < 90f && snow < .5f,
            "boar" => moor || wood || peaks && snow < .2f,
            "adder" => (moor || cliffs || salt || peaks && snow < .2f) && shade < .3f,
            "otter" => Bank(4f) && Fresh() && y < 30f,
            "frog" => Bank(2.2f) && Fresh() && y < 32f,
            "crab" => Bank(6f) && y < 1.6f && sand > .3f && !Fresh(),
            "seal" => Bank(7f) && y < 2.2f && flat > .93f && !Fresh() && !home,
            "finch" => dry && flat > .9f && !peaks && shade < .6f,
            "duck" => lake && deep > .9f && deep < 5f,
            "gull" => (sea && deep > .6f && coast < 26f) || dry && sand > .5f && y < 3f && flat > .9f,
            "owl" => dry && (wood || home || cliffs) && shade > .35f && flat > .85f,
            "heron" => deep is > .1f and < .4f && level > 1f && flat > .9f,
            "eagle" => dry && (peaks || cliffs) && y > 55f,
            "raven" => dry && (moor || dead > .3f || peaks && snow < .4f) && flat > .85f,
            "trout" => deep > .9f && level > 1f && y > -40f,
            "bream" => sea && deep is > 1.6f and < 7f && coast < 30f,
            "pike" => lake && deep > 4.5f,
            "dolphin" => sea && deep > 5f && coast is > 22f and < 46f,
            _ => false,
        };
    }

    /// <summary>Small level places in steep rock around a home, a leap apart from each other.</summary>
    private Vector3[] Ledges(Vector3 home)
    {
        var spots = new List<Vector3>();
        for (float r = 0f; r < 26f; r += 1.1f)
            for (float a = 0f; a < Mathf.Tau; a += 1.15f / Mathf.Max(1f, r))
            {
                var at = _land.On(home.X + Mathf.Cos(a) * r, home.Z + Mathf.Sin(a) * r);
                if (Mathf.Abs(at.Y - home.Y) > 22f || _land.NormalAt(at.X, at.Z).Y < .8f) continue;
                float steep = 1f, uneven = 0f;
                for (int i = 0; i < 6; i++)
                {
                    var d = Painter.Radial(i * Mathf.Tau / 6f);
                    steep = Mathf.Min(steep, _land.NormalAt(at.X + d.X * 2.3f, at.Z + d.Z * 2.3f).Y);
                    uneven = Mathf.Max(uneven, Mathf.Abs(_land.HeightAt(at.X + d.X * .45f, at.Z + d.Z * .45f) - at.Y));
                }
                if (steep > .66f || uneven > .42f || spots.Any(s => s.DistanceSquaredTo(at) < 3.2f)) continue;
                spots.Add(at);
                if (spots.Count >= 60) return spots.ToArray();
            }
        return spots.ToArray();
    }

    /// <summary>Whether a bird of this kind would settle here, and exactly where.</summary>
    public static bool Suits(Node3D who, Species kind, Vector3 at, out Vector3 spot)
    {
        spot = at;
        var space = who.GetWorld3D().DirectSpaceState;
        // Dead trees make the best seats.
        if (kind.Is(Ways.Perches) && Snags.Count > 0 && GD.Randf() < .8f)
        {
            var tree = Snags.Where(s => s.DistanceSquaredTo(at) < 26f * 26f).OrderBy(_ => GD.Randf()).FirstOrDefault(Vector3.Inf);
            if (tree != Vector3.Inf)
            {
                float top = -999f;
                for (int i = 0; i < 9; i++)
                {
                    var p = tree + (i == 0 ? Vector3.Zero : Painter.Radial(i * .785f) * .4f);
                    using var probe = PhysicsRayQueryParameters3D.Create(p + Vector3.Up * 11f, p + Vector3.Up * 1.5f, Layers.World);
                    var branch = space.IntersectRay(probe);
                    if (branch.Count > 0 && ((Vector3)branch["position"]).Y > top) (top, spot) = (((Vector3)branch["position"]).Y, (Vector3)branch["position"]);
                }
                if (top > -900f) return true;
            }
        }
        float high = Land.Current is { } land ? land.HeightAt(at.X, at.Z) : at.Y;
        if (Water.At(at with { Y = high }, out var wet) && wet.Depth > .02f)
        {
            if (kind.Is(Ways.Floats) && wet.Depth > .6f) { spot = at with { Y = wet.Level }; return true; }
            if (kind.Is(Ways.Wades) && wet.Depth is > .06f and < .42f) { spot = at with { Y = wet.Level - wet.Depth }; return true; }
            return false;
        }
        if (kind.Is(Ways.Wades) || kind.Id == "duck") return false;
        using var ray = PhysicsRayQueryParameters3D.Create(at with { Y = high + 9f }, at with { Y = high - 4f }, Layers.World);
        var hit = space.IntersectRay(ray);
        if (hit.Count == 0 || ((Vector3)hit["normal"]).Y < .86f) return false;
        spot = (Vector3)hit["position"];
        return Land.Current == null || Mathf.Abs(spot.Y - high) < .5f || kind.Is(Ways.Perches);
    }

    // ---- coming and going -----------------------------------------------------------------------------------
    public override void _PhysicsProcess(double delta)
    {
        if ((_tick -= (float)delta) > 0f) return;
        _tick = .4f;
        _age += .4f;
        if (!Active || DungeonDirector.Hero(this) is not { } hero) return;
        Meet(hero);
        bool night = DayNight.Of(this) is { Night: true };
        int awake = Awake;
        var at = hero.GlobalPosition;
        foreach (var hold in Homes)
        {
            hold.Out.RemoveAll(a => !IsInstanceValid(a) || a.IsQueuedForDeletion());
            float far = hold.At.DistanceTo(at);
            bool time = (hold.Kind.Hours & (night ? Hours.Night : Hours.Day)) != 0;
            if (hold.Out.Count > 0)
            {
                if (far > hold.Kind.Wake + 30f || !time) foreach (var one in hold.Out.ToArray()) if (one.GlobalPosition.DistanceTo(at) > (far > hold.Kind.Wake + 30f ? hold.Kind.Wake * .8f : 45f) && !one.Hostile) one.QueueFree();
                continue;
            }
            if (!time || far > hold.Kind.Wake || awake >= Most || hold.Watched is { Open: true }) continue;
            // Not out of thin air before the hero's eyes, unless they come from far above or below.
            if (far < 24f && hold.Kind.Realm == Realm.Land && _age > 3f) continue;
            awake += Bring(hold);
        }
    }

    private int Bring(Hold hold)
    {
        var kind = hold.Kind;
        Animal first = null;
        int brought = 0;
        for (int i = 0; i < hold.Count; i++)
        {
            string key = $"{hold.Key}/{i}";
            if (GameState.Taken.TryGetValue(key, out float when) && GameState.Now - when < Regrow) continue;
            var one = Animal.Make(kind);
            bool young = kind.Id == "duck" && hold.Family && i > 0;
            (one.Leader, one.Rank, one.Young, one.Crowned) = (first, kind.Id == "duck" && hold.Family && i == 0 ? -1 : i, young, kind.Id == "deer" && i == 0);
            one.Size = young ? .46f : kind.Id == "deer" ? i == 0 ? 1.08f : i == 3 ? .62f : .9f + .02f * i : .9f + .2f * GD.Randf();
            one.Home = hold.At;
            if (one is Beast beast) beast.Ledges = hold.Ledges;
            if (one is Bird bird) bird.Watched = hold.Watched;
            one.Position = ToLocal(Start(hold, i));
            one.Rotation = new Vector3(0, GD.Randf() * Mathf.Tau, 0);
            one.Killed += () => GameState.Taken[key] = GameState.Now;
            AddChild(one);
            first ??= one;
            hold.Out.Add(one);
            brought++;
        }
        return brought;
    }

    private Vector3 Start(Hold hold, int i)
    {
        var kind = hold.Kind;
        if (hold.Ledges.Length > 0) return hold.Ledges[(int)(GD.Randi() % (uint)Mathf.Min(hold.Ledges.Length, 14))];
        for (int k = 0; k < 12 && i > 0; k++)
        {
            var at = hold.At + Painter.Radial(GD.Randf() * Mathf.Tau) * (kind.Radius * 2.5f + (2f + kind.Radius * 8f) * Mathf.Sqrt(GD.Randf()));
            if (kind.Realm == Realm.Air) { if (Suits(this, kind, at, out var seat)) return seat; continue; }
            if (kind.Realm == Realm.Water) { if (Water.At(at, out var pool) && pool.Depth > kind.Radius * 4f) return at with { Y = pool.Level - Mathf.Min(.7f, pool.Depth * .5f) }; continue; }
            if (Water.At(at, out var wet) && wet.Depth > .2f) continue;
            return Land.Current is { } land ? land.On(at.X, at.Z) + Vector3.Up * .05f : at;
        }
        if (kind.Realm == Realm.Air && Suits(this, kind, hold.At, out var spot)) return spot;
        return hold.At + Vector3.Up * (kind.Realm == Realm.Land ? .05f : 0f);
    }

    /// <summary>The hero remembers every kind that has been seen from close by.</summary>
    private void Meet(PlayerController hero)
    {
        foreach (var node in GetTree().GetNodesInGroup(Animal.Group))
        {
            if (node is not Animal { Fallen: false } one || GameState.Met.Contains(one.Kind.Id)) continue;
            float near = one.Kind.Is(Ways.Soars) || one.Kind.Id == "dolphin" ? 34f : Mathf.Clamp(one.Kind.Height * 14f, 7f, 18f);
            if (one.GlobalPosition.DistanceTo(hero.GlobalPosition) > near) continue;
            GameState.Met.Add(one.Kind.Id);
            if (hero.RemarkTime <= 0f && !Audio.Music.Fighting) hero.Remark($"{one.Kind.Name}. ({GameState.Met.Count} of {Bestiary.All.Length} animals)");
        }
    }

    /// <summary>A dolphin near a drowning swimmer? Then the way to the shore is free of charge.</summary>
    public static bool Rescues(PlayerController hero)
    {
        foreach (var node in hero.GetTree().GetNodesInGroup(Animal.Group))
            if (node is Fish { Fallen: false } one && one.Kind.Is(Ways.Friend) && one.GlobalPosition.DistanceTo(hero.GlobalPosition) < 55f) return true;
        return false;
    }

    // For the tests, which see neither Species nor Hold.
    public int HomeCount => Homes.Count;
    public string HomeKind(int i) => Homes[i].Kind.Id;
    public Vector3 HomeAt(int i) => Homes[i].At;
    public int LedgeCount(int i) => Homes[i].Ledges.Length;
    public string[] Kinds => Bestiary.All.Select(k => k.Id).ToArray();
    public int MetCount => GameState.Met.Count;

    /// <summary>One animal at a place of one's choice.</summary>
    public Animal Call(string id, Vector3 at, int count = 1)
    {
        var hold = new Hold { Kind = Bestiary.Of(id), At = at, Count = count, Key = $"call{Homes.Count}@{at.X:0.0}" };
        Bring(hold);
        return hold.Out.FirstOrDefault();
    }
}
