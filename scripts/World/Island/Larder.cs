using System.Collections.Generic;
using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;

namespace HeroQuest.World.Island;

/// <summary>
/// Everything edible on the island. The places come from the plants: some trees bear apples, some bushes berries,
/// and mushrooms stand in the shade. Sections add their own, such as the bread at the camps. Things only exist near
/// the hero, and what has been picked grows again after some days.
/// </summary>
public partial class Larder : Node3D
{
    private readonly record struct Bed(string Id, Vector3 At, float Days, string Key);

    private const float Near = 46f, Far = 60f;
    private readonly List<Bed> _beds = new();
    private readonly Dictionary<int, Forage> _out = new();
    private float _tick;

    public int Places => _beds.Count;
    /// <summary>For the tests: the closest place where this can be found.</summary>
    public Vector3 Closest(string id, Vector3 to)
    {
        var best = Vector3.Inf;
        foreach (var bed in _beds) if (bed.Id == id && bed.At.DistanceSquaredTo(to) < best.DistanceSquaredTo(to)) best = bed.At;
        return best;
    }

    public void Add(string id, Vector3 at, float days) => _beds.Add(new Bed(id, at, days, $"{id}@{at.X:0.0},{at.Z:0.0}"));

    public void Build(Land land)
    {
        for (int i = 0; i < land.Plants.Length; i++)
        {
            var plant = land.Plants[i];
            if (plant.Scale <= 0f) continue;
            // The same tree bears every time.
            uint luck = (uint)(plant.At.X * 7919f) * 2654435761u ^ (uint)(plant.At.Z * 6007f) * 2246822519u;
            luck ^= luck >> 15;
            float turn = luck % 628 / 100f;
            var region = land.RegionAt(plant.At.X, plant.At.Z);
            bool shady = land.Sample(land.C, 1, plant.At.X, plant.At.Z) > .55f || region == Land.Region.Rootwood;
            void Around(string id, int count, float reach, float days)
            {
                for (int k = 0; k < count; k++)
                {
                    var p = plant.At + Painter.Radial(turn + k * 2.2f) * reach * (.8f + .35f * k / count);
                    if (land.NormalAt(p.X, p.Z).Y < .8f || land.WaterAt(p.X, p.Z) > land.HeightAt(p.X, p.Z)) continue;
                    Add(id, land.On(p.X, p.Z), days);
                }
            }
            switch (plant.Kind)
            {
                case Land.Plant.Leaf when region is Land.Region.HomeMeadows or Land.Region.MillWater or Land.Region.SaltCoast or Land.Region.None && luck % 24 == 0:
                    if (luck % 24 == 0) Around("apple", 2 + (int)(luck / 24 % 2), 1.9f, 1.5f);
                    break;
                case Land.Plant.Leaf or Land.Plant.Fir when shady && luck % 17 == 3: Around("ringcap", 1, 1.3f, 2f); break;
                case Land.Plant.Bush when luck % 26 == 5: Around("berries", 2, 1.15f, 1.5f); break;
                case Land.Plant.Flowers when plant.At.Y > 38f && luck % 34 == 7 || luck % 170 == 7: Around("sunwort", 1, .3f, 2f); break;
            }
        }
    }

    private static bool Grown(Bed bed) => !GameState.Taken.TryGetValue(bed.Key, out float when) || GameState.Now - when >= bed.Days;

    public override void _PhysicsProcess(double delta)
    {
        if ((_tick -= (float)delta) > 0f) return;
        _tick = .4f;
        if (DungeonDirector.Hero(this) is not { } hero) return;
        var at = hero.GlobalPosition;
        for (int i = 0; i < _beds.Count; i++)
        {
            float d = _beds[i].At.DistanceSquaredTo(at);
            bool there = _out.TryGetValue(i, out var thing);
            if (there && !IsInstanceValid(thing)) { _out.Remove(i); there = false; }
            if (there && d > Far * Far)
            {
                thing.QueueFree();
                _out.Remove(i);
            }
            else if (!there && d < Near * Near && Grown(_beds[i]))
            {
                var bed = _beds[i];
                AddChild(_out[i] = new Forage { Id = bed.Id, Key = bed.Key, Position = bed.At });
            }
        }
    }
}
