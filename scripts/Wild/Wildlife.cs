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
/// island, always the same ones. The animals themselves only exist while the hero is near. They arrive so far away
/// that they are not to be seen yet, or behind his back. Whoever has been hunted comes back after some days.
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
        /// <summary>How many of them are still waiting for their turn to arrive.</summary>
        public int Coming;
    }

    /// <summary>Days until a home is full again, and how many animals there are at once at most.</summary>
    private const float Regrow = 2f;
    public const int Most = 110;

    public readonly List<Hold> Homes = new();
    private static readonly List<Vector3> Snags = new();
    private Land _land;
    private float _tick, _age;
    private Vector3 _was;
    private readonly Queue<(Hold Hold, int Place)> _coming = new();
    private readonly List<(float Rank, Hold Hold)> _wanted = new();
    public int Awake => Homes.Sum(h => h.Out.Count + h.Coming);
    [Export] public bool Active = true;

    // ---- where they live ---------------------------------------------------------------------------------
    private readonly record struct Wish(string Id, int Homes, int Few, int Many, float Apart);
    private static readonly Wish[] Wishes =
    {
        new("deer", 20, 3, 6, 68f), new("hare", 40, 1, 3, 31f), new("fox", 14, 1, 1, 74f), new("hedgehog", 19, 1, 2, 37f), new("goat", 20, 2, 4, 32f), new("wolf", 10, 3, 4, 90f), new("bear", 6, 1, 1, 110f), new("boar", 11, 1, 3, 60f),
        new("adder", 16, 1, 1, 35f), new("otter", 8, 2, 2, 46f), new("frog", 19, 3, 5, 22f), new("crab", 23, 2, 4, 26f), new("seal", 9, 3, 5, 56f),
        new("finch", 40, 5, 9, 35f), new("duck", 10, 4, 6, 39f), new("gull", 19, 3, 6, 46f), new("owl", 13, 1, 1, 46f), new("heron", 10, 1, 2, 46f), new("eagle", 8, 1, 2, 100f), new("raven", 8, 2, 4, 64f),
        new("trout", 15, 4, 7, 24f), new("bream", 18, 7, 11, 37f), new("pike", 3, 1, 1, 60f), new("dolphin", 6, 3, 3, 130f),
    };

    public void Build(Land land)
    {
        _land = land;
        Animal.Prepare();
        Snags.Clear();
        foreach (var plant in land.Plants) if (plant.Kind == Land.Plant.Snag && plant.Scale > 0f) Snags.Add(plant.At);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        foreach (var wish in Wishes)
        {
            var kind = Bestiary.Of(wish.Id);
            // Each kind has its own dice: more hares do not send the deer to other places.
            var dice = new System.Random(1222 + System.Array.IndexOf(Bestiary.All, kind));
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
    private static readonly Vector3[] Inhabited = { new(249, 636, 34), new(224, 627, 34), new(188, 505, 16), new(72, 505, 34), new(474, 706, 13), new(623, 455, 14), new(112, 706, 16), new(988, 254, 17),
        new(536, 200, 15), new(622, 212, 7), new(601, 203, 6), new(601, 185, 7), new(608, 142, 11), new(640, 116, 9), new(725, 110, 14), new(392, 210, 9), new(597, 268, 6) };
    private static readonly string[] Camps = { "Home fire", "Pilgrims' rest", "Moor fire", "Edge camp", "Ferry house", "Woodcutters' camp", "Miners' hut", "Salt huts" };

    /// <summary>Two ravens for every coffer that nobody has opened yet. Look up to find one.</summary>
    public void Watch(IEnumerable<Coffer> coffers)
    {
        foreach (var coffer in coffers)
            if (!coffer.Open && _land.WaterAt(coffer.GlobalPosition.X, coffer.GlobalPosition.Z) < coffer.GlobalPosition.Y) Homes.Add(new Hold { Kind = Bestiary.Of("raven"), At = coffer.GlobalPosition, Count = 2, Key = "raven@" + coffer.Id, Watched = coffer });
    }

    /// <summary>From now on the sea comes and goes. Whoever lives in it moves to where water always remains.</summary>
    public void Tide()
    {
        foreach (var hold in Homes)
        {
            if (hold.Kind.Realm != Realm.Water || !_land.IsSea(hold.At.X, hold.At.Z) || _land.HeightAt(hold.At.X, hold.At.Z) < _land.Salt.Ebb - 1.5f) continue;
            for (float r = 3f; r < 90f; r += 3f)
            {
                bool found = false;
                for (float a = 0f; a < Mathf.Tau && !found; a += 3f / r)
                {
                    var p = hold.At + Painter.Radial(a) * r;
                    if (!_land.IsSea(p.X, p.Z) || _land.HeightAt(p.X, p.Z) > _land.Salt.Ebb - 1.6f) continue;
                    (hold.At, found) = (p with { Y = -.7f }, true);
                }
                if (found) break;
            }
            foreach (var one in hold.Out) if (IsInstanceValid(one)) one.Home = hold.At;
        }
    }

    /// <summary>The lake falls, or has fallen: whoever lives on it or in it moves to where water is going to remain.</summary>
    public void Ebb()
    {
        foreach (var hold in Homes)
        {
            var kind = hold.Kind;
            if (kind.Realm != Realm.Water && !kind.Is(Ways.Floats) || !_land.InLake(hold.At.X, hold.At.Z)) continue;
            float deep = kind.Realm != Realm.Water ? .6f : kind.Id == "pike" ? 1.6f : 1f;
            var at = hold.At;
            for (float r = 0f; r < 150f; r += 3f)
            {
                bool found = false;
                for (float a = 0f; a < Mathf.Tau && !found; a += 3f / Mathf.Max(3f, r))
                {
                    var p = hold.At + Painter.Radial(a) * r;
                    if (!_land.InLake(p.X, p.Z) || _land.Mill.Low - _land.HeightAt(p.X, p.Z) < deep) continue;
                    (at, found) = (p, true);
                }
                if (found) break;
            }
            hold.At = at with { Y = _land.Mill.Low - (kind.Realm == Realm.Water ? .7f : 0f) };
            foreach (var one in hold.Out)
            {
                if (!IsInstanceValid(one)) continue;
                one.Home = hold.At;
                if (kind.Realm == Realm.Water) one.Leave();
            }
        }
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
        bool dry = deep <= 0f, sea = _land.IsSea(x, z) && level > -900f, lake = Mathf.Abs(level - 12f) < .02f;
        bool wood = region == Land.Region.Rootwood, moor = region == Land.Region.GreyMoor, peaks = region == Land.Region.ForgePeaks, cliffs = region == Land.Region.HighCliffs, home = region == Land.Region.HomeMeadows, mill = region == Land.Region.MillWater, salt = region == Land.Region.SaltCoast;
        bool Bank(float near) { for (int i = 0; i < 8; i++) { var p = Painter.Radial(i * Mathf.Tau / 8f) * near; float l = _land.WaterAt(x + p.X, z + p.Z); if (l > -900f && l - _land.HeightAt(x + p.X, z + p.Z) > .5f && Mathf.Abs(l - y) < 2f) return true; } return false; }
        bool Fresh() { for (int i = 0; i < 8; i++) { var p = Painter.Radial(i * Mathf.Tau / 8f) * 5f; float l = _land.WaterAt(x + p.X, z + p.Z); if (l > 1f) return true; } return false; }
        if (dead > .45f && !lake && kind.Id is not ("raven" or "adder")) return false;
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
            "trout" => deep > .9f && level > 1f && y > -40f && !_land.InBog(x, z),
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
    /// <summary>The first moment at a new place. The whole picture is new, so everybody may be there at once.</summary>
    private bool Fresh => _age < 1.5f;

    public override void _PhysicsProcess(double delta)
    {
        if (!Active) { while (_coming.TryDequeue(out var left)) left.Hold.Coming--; return; }
        if (DungeonDirector.Hero(this) is not { } hero) return;
        Eye.Open(this);
        var at = hero.GlobalPosition;
        _age += (float)delta;
        if (at.DistanceSquaredTo(_was) > 900f) (_age, _tick) = (0f, 0f);
        _was = at;
        // One at a time, so that no picture has to wait for a whole herd.
        for (int i = Fresh ? 8 : 1; i > 0 && _coming.TryDequeue(out var next); i--)
        {
            next.Hold.Coming--;
            Bring(next.Hold, next.Place, Fresh);
        }
        if ((_tick -= (float)delta) > 0f) return;
        _tick = .4f;
        Meet(hero);
        bool night = DayNight.Of(this) is { Night: true };
        int awake = 0;
        _wanted.Clear();
        foreach (var hold in Homes)
        {
            hold.Out.RemoveAll(a => !IsInstanceValid(a) || a.IsQueuedForDeletion());
            awake += hold.Out.Count + hold.Coming;
            float far = hold.At.DistanceTo(at), wake = hold.Kind.Wake;
            bool time = (hold.Kind.Hours & (night ? Hours.Night : Hours.Day)) != 0, away = far > wake + 30f;
            if (hold.Out.Count + hold.Coming > 0)
            {
                if (away || !time)
                    foreach (var one in hold.Out)
                    {
                        if (one.Leaving || one.Hostile) continue;
                        float d = one.GlobalPosition.DistanceTo(at);
                        // Whose hours are over goes home when nobody looks.
                        if (away ? d > wake * .8f : d > 60f || d > 20f && !Eye.Sees(one.GlobalPosition)) one.Leave();
                    }
                continue;
            }
            if (!time || far > wake || hold.Watched is { Open: true } || !Fresh && Seen(hold, far)) continue;
            _wanted.Add((far / wake, hold));
        }
        // Those who live closest come first.
        _wanted.Sort((a, b) => a.Rank.CompareTo(b.Rank));
        foreach (var (_, hold) in _wanted)
        {
            if (awake >= Most) break;
            for (int i = 0; i < hold.Count; i++)
            {
                if (Missing(hold, i)) continue;
                _coming.Enqueue((hold, i));
                hold.Coming++;
                awake++;
            }
        }
    }

    /// <summary>Whether somebody who arrives here now would come out of thin air before the hero's eyes.</summary>
    private bool Seen(Hold hold, float far)
    {
        if (far < 24f && hold.Kind.Realm == Realm.Land) return true;
        var spot = hold.At + Vector3.Up * (hold.Kind.Is(Ways.Soars) ? hold.Kind.Cruise : hold.Kind.Height);
        if (far > hold.Kind.Wake * .8f || !Eye.Sees(spot)) return false;
        using var ray = PhysicsRayQueryParameters3D.Create(Eye.At, spot, Layers.World);
        return GetWorld3D().DirectSpaceState.IntersectRay(ray).Count == 0;
    }

    private static string KeyOf(Hold hold, int i) => $"{hold.Key}/{i}";
    private static bool Missing(Hold hold, int i) => GameState.Taken.TryGetValue(KeyOf(hold, i), out float when) && GameState.Now - when < Regrow;

    private void Bring(Hold hold, int i, bool atOnce)
    {
        var kind = hold.Kind;
        string key = KeyOf(hold, i);
        var one = Animal.Make(kind);
        bool young = kind.Id == "duck" && hold.Family && i > 0;
        (one.Leader, one.Rank, one.Young, one.Crowned) = (hold.Out.Find(IsInstanceValid), kind.Id == "duck" && hold.Family && i == 0 ? -1 : i, young, kind.Id == "deer" && i == 0);
        one.Size = young ? .46f : kind.Id == "deer" ? i == 0 ? 1.08f : i == 3 ? .62f : .9f + .02f * i : .9f + .2f * GD.Randf();
        one.Home = hold.At;
        if (one is Beast beast) beast.Ledges = hold.Ledges;
        if (one is Bird bird) bird.Watched = hold.Watched;
        one.Position = ToLocal(Start(hold, i));
        one.Rotation = new Vector3(0, GD.Randf() * Mathf.Tau, 0);
        one.Killed += () => GameState.Taken[key] = GameState.Now;
        if (atOnce) one.AtOnce();
        AddChild(one);
        hold.Out.Add(one);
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
        foreach (var one in Animal.All)
        {
            if (one.Fallen || GameState.Met.Contains(one.Kind.Id)) continue;
            float near = one.Kind.Is(Ways.Soars) || one.Kind.Id == "dolphin" ? 34f : Mathf.Clamp(one.Kind.Height * 14f, 7f, 18f);
            if (one.GlobalPosition.DistanceTo(hero.GlobalPosition) > near) continue;
            GameState.Met.Add(one.Kind.Id);
            if (hero.RemarkTime <= 0f && !Audio.Music.Fighting) hero.Remark(Lang.T("{0}. ({1} of {2} animals)", one.Kind.Name, GameState.Met.Count, Bestiary.All.Length));
        }
    }

    /// <summary>A dolphin near a drowning swimmer? Then the way to the shore is free of charge.</summary>
    public static bool Rescues(PlayerController hero)
    {
        foreach (var node in Animal.All)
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
        for (int i = 0; i < count; i++) if (!Missing(hold, i)) Bring(hold, i, false);
        return hold.Out.FirstOrDefault();
    }
}
