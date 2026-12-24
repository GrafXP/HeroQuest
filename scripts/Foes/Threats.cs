using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using HeroQuest.Wild;
using HeroQuest.World;
using HeroQuest.World.Island;
using Hours = HeroQuest.Wild.Hours;

namespace HeroQuest.Foes;

/// <summary>
/// Brings the enemies of the open land and takes them away again. There are camps (see Strongholds), groups that roam
/// the land between, always at the same places, and the giants in their lairs. They only exist while the hero is near.
/// A group is back after two days, a camp after three, a giant never.
/// </summary>
public partial class Threats : Node3D
{
    public readonly record struct Member(string Kind, Vector3 At, float Yaw, bool Posted);

    public sealed class Hold
    {
        public string Key;
        public Vector3 At;
        public Member[] Members;
        /// <summary>Days until somebody new has come. 0: never.</summary>
        public float Regrow = 2f;
        /// <summary>For camps: their name, and what is said when they have been cleared for the first time.</summary>
        public string Title = "", Line = "";
        /// <summary>A giant: the middle of its lair.</summary>
        public Vector3? Lair;
        public Hours Hours = Hours.Always;
        /// <summary>They only come while this is true. Null: always.</summary>
        public Func<bool> When;
        /// <summary>The round it walks, back to its home at the end. Empty: it stays where it is.</summary>
        public Vector3[] Round = Array.Empty<Vector3>();
        internal int Leg;
        internal float Pause;
        internal Foe[] Out;
        internal int Band;
        internal bool Cleared;
    }

    /// <summary>How many there are at once at most.</summary>
    public const int Most = 34;
    private const float Wake = 100f, Sleep = 132f, Far = 230f;

    public readonly List<Hold> Holds = new();
    [Export] public bool Active = true;
    private Land _land;
    private float _tick, _age;
    private Vector3 _was;
    private readonly Queue<(Hold Hold, int Place)> _coming = new();
    public int Awake => Holds.Sum(h => h.Out?.Count(f => f != null) ?? 0);

    // ---- groups that roam ------------------------------------------------------------------------------------
    /// <summary>Who goes together, how many such groups there are, how far apart, and from how far away from the start on.</summary>
    private sealed record Troop(string Id, int Homes, float Apart, float Start, Hours Hours, params (string Kind, int Count)[] Folk)
    {
        /// <summary>These go round the country. The others wait where they are.</summary>
        public bool Walks => Id is "foragers" or "scouts" or "patrol" or "band" or "knight" or "horn" or "hounds" or "golem" or "lights" or "drowned";
    }

    private static readonly Troop[] Troops =
    {
        new("foragers", 9, 95f, 190f, Hours.Always, ("gnarling", 3)),
        new("scouts", 7, 110f, 260f, Hours.Always, ("slinger", 1), ("gnarling", 2)),
        new("patrol", 5, 140f, 360f, Hours.Always, ("bulwark", 1), ("slinger", 1), ("gnarling", 2)),
        new("band", 3, 160f, 400f, Hours.Always, ("drummer", 1), ("gnarling", 4)),
        new("puddle", 8, 58f, 0f, Hours.Always, ("bogling", 3)),
        new("lights", 6, 70f, 0f, Hours.Night, ("lantern", 2)),
        new("knight", 5, 80f, 0f, Hours.Always, ("knight", 1)),
        new("sparks", 6, 62f, 0f, Hours.Always, ("cinderling", 4)),
        new("ice", 5, 70f, 0f, Hours.Always, ("rimeback", 1)),
        new("golem", 3, 110f, 0f, Hours.Always, ("golem", 1)),
        new("shrike", 6, 100f, 280f, Hours.Day, ("shrike", 1)),
        new("thorns", 11, 45f, 200f, Hours.Always, ("thornling", 2)),
        new("maw", 9, 48f, 240f, Hours.Always, ("gulper", 1)),
        new("nest", 6, 80f, 0f, Hours.Always, ("spiderling", 5)),
        new("weaver", 5, 70f, 0f, Hours.Always, ("weaver", 1)),
        new("horn", 6, 90f, 300f, Hours.Always, ("mosshorn", 1)),
        new("jellies", 7, 60f, 220f, Hours.Always, ("jelly", 3)),
        new("drowned", 5, 55f, 0f, Hours.Always, ("deckhand", 1)),
        new("spouts", 8, 45f, 230f, Hours.Always, ("spouter", 2)),
        new("hounds", 7, 110f, 260f, Hours.Night, ("gloomhound", 3)),
        new("hollow", 5, 60f, 0f, Hours.Always, ("sentinel", 1)),
    };

    private bool Likes(Troop troop, float x, float z)
    {
        var region = _land.RegionAt(x, z);
        float y = _land.HeightAt(x, z), level = _land.WaterAt(x, z), flat = _land.NormalAt(x, z).Y;
        float shade = _land.Sample(_land.C, 1, x, z), path = _land.Sample(_land.B, 0, x, z), sand = _land.Sample(_land.B, 1, x, z), snow = _land.Sample(_land.B, 2, x, z), dead = _land.Sample(_land.A, 3, x, z);
        bool home = region == Land.Region.HomeMeadows, wood = region == Land.Region.Rootwood, moor = region == Land.Region.GreyMoor, peaks = region == Land.Region.ForgePeaks, cliffs = region == Land.Region.HighCliffs, mill = region == Land.Region.MillWater, salt = region == Land.Region.SaltCoast, sink = region == Land.Region.Sink;
        if (level > y - .05f || flat < .88f || path > .25f) return false;
        bool Bank(float near) { for (int i = 0; i < 8; i++) { var p = Painter.Radial(i * Mathf.Tau / 8f) * near; float l = _land.WaterAt(x + p.X, z + p.Z); if (l > -900f && l - _land.HeightAt(x + p.X, z + p.Z) > .3f && Mathf.Abs(l - y) < 2.4f) return true; } return false; }
        return troop.Id switch
        {
            "foragers" or "scouts" => home || mill || wood || cliffs && y < 30f,
            "patrol" or "band" => mill || wood,
            "puddle" => moor,
            "lights" => moor || sink && dead > .3f,
            "knight" => moor && flat > .92f,
            "sparks" => peaks && y < 90f || cliffs && y is > 20f and < 60f,
            "ice" => peaks || cliffs && y > 30f,
            "golem" => peaks && y < 90f || cliffs && y is > 25f and < 70f,
            "shrike" => peaks && y < 110f || cliffs || salt,
            "thorns" => wood || home && shade > .3f || mill && shade > .35f,
            "maw" => (wood || moor || mill) && shade > .15f,
            "nest" or "weaver" => wood && shade > .3f,
            "horn" => (wood || mill) && flat > .94f && shade is > .08f and < .6f,
            "jellies" => sand > .4f && y < 3.4f && Bank(9f),
            "drowned" => (salt || mill) && y < 5f && Bank(12f),
            "spouts" => y is < 4f or (> 11f and < 15f) && (salt || mill || home) && Bank(6f),
            "hounds" => sink && dead > .2f || moor || wood,
            "hollow" => sink && dead > .3f && y > 12f,
            _ => false,
        };
    }

    /// <summary>Where nobody is to be attacked: x, z and radius.</summary>
    private readonly List<Vector3> _quiet = new();
    private static readonly string[] Fires = { "Home fire", "Pilgrims' rest", "Moor fire", "Edge camp", "Ferry house", "Woodcutters' camp", "Miners' hut", "Salt huts" };
    private static readonly Vector3[] Doors = { new(249, 636, 45), new(224, 627, 34), new(188, 505, 16), new(72, 505, 40), new(872, 596, 46), new(988, 262, 38), new(536, 200, 32), new(572, 428, 34), new(474, 706, 26), new(623, 455, 16), new(112, 706, 20), new(446, 660, 34), new(690, 690, 34),
        // The Forge Peaks: the road, the fires on the way up, the summit, and wherever one has to climb, glide or aim in peace.
        new(566, 236, 24), new(622, 212, 18), new(602, 196, 20), new(610, 152, 26), new(640, 116, 18), new(690, 132, 16), new(725, 112, 24), new(392, 210, 24), new(385, 238, 18), new(597, 268, 14),
        // The Grey Moor: the bog and its banks, the cellar, the row of stones, the seat above the sea.
        new(278, 346, 42), new(294, 292, 20), new(248, 272, 22), new(200, 352, 16),
        // The Salt Coast: the lagoon and its spit, the salt works, the leap to the white rock.
        new(1048, 764, 46), new(1090, 742, 30), new(1088, 790, 26), new(924, 800, 24), new(1118, 526, 18) };

    public void Build(Land land)
    {
        _land = land;
        foreach (string fire in Fires) { var at = land.Camp(fire); _quiet.Add(new Vector3(at.X, at.Z, 50f)); }
        _quiet.AddRange(Doors);
        foreach (string mark in new[] { "Moor circle", "Old oak", "Toll house", "Watchtower", "Old farm", "Beacon", "Hunting stones", "Salt works" }) { var at = land.Landmark(mark); _quiet.Add(new Vector3(at.X, at.Z, 26f)); }
        // The camps are known already. Nobody roams around their gates.
        foreach (var hold in Holds) _quiet.Add(new Vector3(hold.At.X, hold.At.Z, hold.Lair != null ? 60f : 46f));
        foreach (var troop in Troops)
        {
            var dice = new Random(3407 + Array.IndexOf(Troops, troop));
            var mine = new List<Vector3>();
            for (int i = 0; i < 30000 && mine.Count < troop.Homes; i++)
            {
                float x = 8f + dice.NextSingle() * (land.Width - 16f), z = 8f + dice.NextSingle() * (land.Depth - 16f);
                if (!Likes(troop, x, z)) continue;
                var at = land.On(x, z);
                if (at.DistanceTo(land.Start) < Mathf.Max(150f, troop.Start) || _quiet.Any(q => new Vector2(x - q.X, z - q.Y).Length() < q.Z)) continue;
                if (mine.Any(m => m.DistanceTo(at) < troop.Apart) || Holds.Any(h => h.At.DistanceTo(at) < 34f)) continue;
                mine.Add(at);
                var members = new List<Member>();
                foreach (var (kind, count) in troop.Folk)
                    for (int k = 0; k < count; k++)
                    {
                        var spot = at;
                        for (int t = 0; t < 14; t++)
                        {
                            var p = Painter.Radial(dice.NextSingle() * Mathf.Tau) * (members.Count == 0 ? 0f : 1.6f + 3.4f * dice.NextSingle());
                            var there = land.On(at.X + p.X, at.Z + p.Z);
                            if (Mathf.Abs(there.Y - at.Y) > 2f || land.WaterAt(there.X, there.Z) > there.Y || members.Any(m => m.At.DistanceTo(there) < 1.4f)) continue;
                            spot = there;
                            break;
                        }
                        members.Add(new Member(kind, spot, dice.NextSingle() * Mathf.Tau, false));
                    }
                var hold = new Hold { Key = $"{troop.Id}@{x:0},{z:0}", At = at, Members = members.ToArray(), Hours = troop.Hours };
                if (troop.Walks) hold.Round = Round(at, dice);
                Holds.Add(hold);
            }
        }
        // More company for the two old dens.
        Holds.Add(new Hold { Key = "ferry_den", At = land.On(690, 690), Members = new Member[] { new("slinger", land.On(694.5f, 684f), 2.6f, true), new("gnarling", land.On(687f, 693.5f), 1f, false), new("gnarling", land.On(692.5f, 694f), 4f, false) } });
        // What was left in the mud when the lake fell.
        bool ebbed() => land.Lake <= land.Mill.Low + .01f;
        Holds.Add(new Hold { Key = "drowned_lane", At = land.On(812, 594), When = ebbed, Members = new Member[] { new("bogling", land.On(810f, 595f), 1.2f, false), new("bogling", land.On(813.5f, 597f), 2.4f, false), new("bogling", land.On(809f, 599f), 0f, false) } });
        Holds.Add(new Hold { Key = "drowned_crew", At = land.On(829, 632), When = ebbed, Members = new Member[] { new("deckhand", land.On(829f, 631f), .4f, false), new("deckhand", land.On(818f, 641f), 2f, false) } });
        for (int i = 0; i < Holds.Count; i++) (Holds[i].Band, Holds[i].Out) = (i + 1, new Foe[Holds[i].Members.Length]);
        foreach (var hold in Holds) if (hold.Lair != null && GameState.Done.Contains(Titan.Mark(hold.Members[0].Kind))) Spoils(hold.Members[0].Kind, hold.Members[0].At);
    }

    /// <summary>Two to four places around a home, with an easy way from each to the next.</summary>
    private Vector3[] Round(Vector3 home, Random dice)
    {
        var round = new List<Vector3> { home };
        float turn = dice.NextSingle() * Mathf.Tau;
        for (int i = 0; i < 4; i++)
            for (int t = 0; t < 12; t++)
            {
                var way = Painter.Radial(turn + (i + dice.NextSingle() * .8f) * Mathf.Tau / 4f) * (22f + 26f * dice.NextSingle());
                var spot = _land.On(home.X + way.X, home.Z + way.Z);
                if (_quiet.Any(q => new Vector2(spot.X - q.X, spot.Z - q.Y).Length() < q.Z) || spot.DistanceTo(_land.Start) < 150f || !Easy(round[^1], spot) || !Easy(spot, home)) continue;
                round.Add(spot);
                break;
            }
        return round.Count > 1 ? round.ToArray() : Array.Empty<Vector3>();
    }

    /// <summary>Neither water nor steep ground on the straight line between two places.</summary>
    private bool Easy(Vector3 from, Vector3 to)
    {
        int steps = Mathf.Max(2, (int)(from.DistanceTo(to) / 2.5f));
        for (int i = 0; i <= steps; i++)
        {
            var p = from.Lerp(to, i / (float)steps);
            float y = _land.HeightAt(p.X, p.Z);
            if (_land.WaterAt(p.X, p.Z) > y + .2f || _land.NormalAt(p.X, p.Z).Y < .8f) return false;
        }
        return true;
    }

    /// <summary>Everybody calm and together: after a while they move on to the next place of their round.</summary>
    private void Walk(Hold hold)
    {
        if (hold.Round.Length == 0) return;
        var middle = hold.Round[hold.Leg];
        foreach (var foe in hold.Out)
        {
            if (foe is not { Fallen: false } || !IsInstanceValid(foe)) continue;
            if (!foe.Calm || new Vector2(foe.GlobalPosition.X - middle.X, foe.GlobalPosition.Z - middle.Z).Length() > 11f) return;
        }
        if ((hold.Pause -= .4f) > 0f) return;
        hold.Pause = 9f + 14f * GD.Randf();
        hold.Leg = (hold.Leg + 1) % hold.Round.Length;
        for (int i = 0; i < hold.Out.Length; i++)
            if (hold.Out[i] is { Fallen: false } foe && IsInstanceValid(foe)) foe.Home = Post(hold, i);
    }

    /// <summary>The place of one of them at this stop of the round.</summary>
    private Vector3 Post(Hold hold, int i)
    {
        if (hold.Round.Length == 0) return hold.Members[i].At;
        var at = hold.Round[hold.Leg] + (hold.Members[i].At - hold.At) with { Y = 0f };
        return _land.On(at.X, at.Z);
    }

    /// <summary>One of the six. middle: of its lair.</summary>
    public void Giant(string id, Vector3 at, float yaw, Vector3 middle) =>
        Holds.Add(new Hold { Key = Titan.Mark(id), At = at, Lair = middle, Regrow = 0f, Members = new[] { new Member(id, at, Mathf.DegToRad(yaw), true) } });

    /// <summary>The vessel and the trophy of a giant, unless they have been taken already.</summary>
    private void Spoils(string id, Vector3 at)
    {
        var giant = (Titan)Foe.Make(id);
        var (vessel, trophy) = (giant.Vessel, giant.Trophy);
        giant.Free();
        if (!GameState.Done.Contains(Titan.Mark(id) + "_vessel")) AddChild(new Pickup { Kind = vessel, Id = Titan.Mark(id) + "_vessel", Position = _land.On(at.X, at.Z) + Vector3.Up * .1f });
        if (!GameState.Done.Contains("took_" + trophy)) AddChild(new Keepsake { Id = trophy, Position = _land.On(at.X + 2.2f, at.Z + .8f) });
    }

    // ---- coming and going --------------------------------------------------------------------------------------
    private static string KeyOf(Hold hold, int i) => $"{hold.Key}/{i}";

    /// <summary>A cleared camp in which the hero has rested last stays with the hero. Nobody wants to wake up among them.</summary>
    private static bool Taken(Hold hold) => hold.Title != "" && GameState.Resume is { } fire && new Vector2(fire.At.X - hold.At.X, fire.At.Z - hold.At.Z).Length() < 16f && GameState.Done.Contains(hold.Key);

    /// <summary>Has fallen, and nobody has taken its place yet.</summary>
    private static bool Missing(Hold hold, int i) =>
        Taken(hold) || (hold.Lair != null ? GameState.Done.Contains(hold.Key) : GameState.Taken.TryGetValue(KeyOf(hold, i), out float when) && GameState.Now - when < hold.Regrow);

    /// <summary>Whether somebody is left there to guard something.</summary>
    public static bool Standing(Hold hold)
    {
        for (int i = 0; i < hold.Members.Length; i++) if (!Missing(hold, i)) return true;
        return false;
    }

    private bool Fresh => _age < 1.5f;

    public override void _PhysicsProcess(double delta)
    {
        if (!Active) { _coming.Clear(); return; }
        if (_land == null || DungeonDirector.Hero(this) is not { } hero) return;
        Eye.Open(this);
        var at = hero.GlobalPosition;
        _age += (float)delta;
        if (at.DistanceSquaredTo(_was) > 900f) (_age, _tick) = (0f, 0f);
        _was = at;
        // One at a time, so that no picture has to wait for a whole camp.
        for (int i = Fresh ? 8 : 1; i > 0 && _coming.TryDequeue(out var next); i--) Bring(next.Hold, next.Place, Fresh);
        if ((_tick -= (float)delta) > 0f) return;
        _tick = .4f;
        bool night = DayNight.Of(this) is { Night: true };
        int awake = 0;
        List<(float Far, Hold Hold)> wanted = null;
        foreach (var hold in Holds)
        {
            float far = hold.At.DistanceTo(at), wake = hold.Lair != null ? Far : Wake;
            bool time = (hold.Hours & (night ? Hours.Night : Hours.Day)) != 0 && hold.When?.Invoke() != false, out_ = false;
            for (int i = 0; i < hold.Out.Length; i++)
            {
                if (hold.Out[i] is not { } foe) continue;
                if (!IsInstanceValid(foe) || foe.IsQueuedForDeletion()) { hold.Out[i] = null; continue; }
                out_ = true;
                if (foe.Fallen) continue;
                awake++;
                if (far > (hold.Lair != null ? Far + 30f : Sleep) && foe.GlobalPosition.DistanceTo(at) > 70f || !time && foe.Calm && (foe.GlobalPosition.DistanceTo(at) > 55f || !Eye.Sees(foe.GlobalPosition))) foe.Leave();
            }
            if (out_) { Walk(hold); continue; }
            hold.Leg = 0;
            if (!time || far > wake) continue;
            // Nobody appears where the hero is looking from close by.
            if (!Fresh && far < 26f || !Fresh && far < 62f && Eye.Sees(hold.At + Vector3.Up) && Open(hold.At + Vector3.Up * 1.4f)) continue;
            if (Standing(hold)) (wanted ??= new()).Add((far, hold));
        }
        if (wanted == null || _coming.Count > 0) return;
        wanted.Sort((a, b) => a.Far.CompareTo(b.Far));
        foreach (var (_, hold) in wanted)
        {
            if (awake + hold.Members.Length > Most && hold.Lair == null) continue;
            hold.Cleared = false;
            for (int i = 0; i < hold.Members.Length; i++)
            {
                if (Missing(hold, i)) continue;
                _coming.Enqueue((hold, i));
                awake++;
            }
        }
    }

    private bool Open(Vector3 spot)
    {
        using var ray = PhysicsRayQueryParameters3D.Create(Eye.At, spot, Layers.World);
        return GetWorld3D().DirectSpaceState.IntersectRay(ray).Count == 0;
    }

    private void Bring(Hold hold, int i, bool atOnce)
    {
        if (hold.Out[i] != null) return;
        var member = hold.Members[i];
        var foe = Foe.Make(member.Kind);
        (foe.Band, foe.Posted) = (hold.Band, member.Posted);
        if (foe is Titan titan) titan.Middle = hold.Lair;
        foe.Position = member.At + Vector3.Up * .06f;
        foe.Rotation = new Vector3(0, member.Yaw, 0);
        foe.Fell += one => Lost(hold, i, one);
        AddChild(foe);
        if (atOnce || hold.Lair != null && hold.At.DistanceTo(Eye.At) > 60f) foe.AtOnce();
        hold.Out[i] = foe;
    }

    private void Lost(Hold hold, int i, Foe foe)
    {
        GameState.Beaten++;
        if (hold.Lair != null)
        {
            GameState.Finish(hold.Key);
            // Not before the dust has settled.
            var at = foe is Skarn or Weft or Galewing ? hold.Members[0].At : foe.GlobalPosition;
            GetTree().CreateTimer(4.5f, false).Timeout += () => { if (IsInstanceValid(this) && IsInsideTree()) Spoils(hold.Members[0].Kind, at); };
            Journal.Soon();
            return;
        }
        GameState.Taken[KeyOf(hold, i)] = GameState.Now;
        if (hold.Title == "" || hold.Cleared || Standing(hold)) return;
        hold.Cleared = true;
        // Everybody has to stay away for as long as the last one.
        for (int k = 0; k < hold.Members.Length; k++) GameState.Taken[KeyOf(hold, k)] = GameState.Now;
        bool first = !GameState.Done.Contains(hold.Key);
        if (first) GameState.Finish(hold.Key);
        DungeonDirector.Hud(this)?.Announce(hold.Title, first ? hold.Line : "It is quiet here again.");
    }

    // For the tests.
    public int HoldCount => Holds.Count;
    public string KeyAt(int i) => Holds[i].Key;
    public Vector3 PlaceAt(int i) => Holds[i].At;
    public int SizeOf(int i) => Holds[i].Members.Length;
    public string[] FolkOf(int i) => Holds[i].Members.Select(m => m.Kind).ToArray();
    public bool StandingAt(int i) => Standing(Holds[i]);
    public Vector3[] RoundOf(int i) => Holds[i].Round;
    public Foe[] OutOf(int i) => Holds[i].Out.Where(f => f != null && IsInstanceValid(f)).ToArray();
}
