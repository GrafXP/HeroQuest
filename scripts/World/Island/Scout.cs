using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.World.Island.Trails;
using static HeroQuest.World.Island.Atlas;

namespace HeroQuest.World.Island;

/// <summary>Goes along with the hero, and puts on the map whatever comes close.</summary>
public partial class Scout : Node
{
    private readonly List<(Place Place, Vector3 At)> _open = new();
    private float _wait;
    private Vector3 _was = Vector3.Inf;

    /// <summary>When everything on the island has been built.</summary>
    public void Build(Island island)
    {
        Posts.Clear();
        foreach (var node in GetTree().GetNodesInGroup(TrailPost.Group)) if (node is TrailPost post) Posts[post.Id] = post.GlobalPosition;
        var where = new Dictionary<string, Vector3>(Posts);
        foreach (var hold in island.Threats.Holds) if (Of(hold.Key) != null) where[hold.Key] = hold.Lair ?? hold.At;
        foreach (var place in All)
        {
            if (!where.TryGetValue(place.Id, out var at))
            {
                if (place.Kind is Kind.Puzzle or Kind.Hold or Kind.Giant) { GD.PushWarning($"{place.Id} is not on the island."); continue; }
                at = Ground(place, island.Land);
            }
            // Journeys from before there was a map: what is done has also been found.
            if (Chronicle.Knows(place.Id) || place.Finished) Chronicle.Discover(place.Id, at, false);
            else _open.Add((place, at));
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if ((_wait -= (float)delta) > 0f || DungeonDirector.Hero(this) is not { } hero) return;
        _wait = .25f;
        var here = hero.GlobalPosition;
        if (here.DistanceSquaredTo(_was) > 9f)
        {
            _was = here;
            Chronicle.Walk(here);
        }
        for (int i = _open.Count - 1; i >= 0; i--)
        {
            var (place, at) = _open[i];
            var way = here - at;
            bool seen = place.Finished || new Vector2(way.X, way.Z).Length() < place.Near && Mathf.Abs(way.Y) < place.Rise;
            if (!seen && !Chronicle.Knows(place.Id)) continue;
            _open.RemoveAt(i);
            Chronicle.Discover(place.Id, at);
        }
    }

    // For the tests, which cannot see the tables.
    public string[] Places() => All.Select(p => p.Id).ToArray();
    public string NameOf(string id) => Of(id)?.Name ?? "";
    public string KindOf(string id) => Of(id)?.Kind.ToString() ?? "";
    public string MarkOf(string id) => Of(id)?.Mark ?? "";
    public bool Knows(string id) => Chronicle.Knows(id);
    public Vector3 WhereIs(string id) => _open.Where(o => o.Place.Id == id).Select(o => o.At).Append(Chronicle.At(id) is { } f ? new Vector3(f.X, f.Y, f.Z) : Vector3.Inf).First();
    public string[] TrailTitles() => Atlas.Trails.Select(t => t.Title).ToArray();
    public int WordCount => Chronicle.Words.Count;
    public string[] WordAt(int i) => Chronicle.Words[i] is var w ? new[] { w.Chapter, w.Spot, w.Head, w.Text } : null;
    public int WalkedCells => Chronicle.Walked.Count(w => w);
}
