using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.World.Island;

/// <summary>
/// The island: one piece of land without loading screens. The ground, the plants and the water are
/// complete; the regions are furnished one after the other (see Section). Start the scene with
/// "-- --at=474,730" to begin at another place of the map.
/// </summary>
public partial class Island : Node3D
{
    /// <summary>What appears below the name of a region on the first visit.</summary>
    // [texts]
    private static readonly Dictionary<Land.Region, (string Name, string Line)> Names = new()
    {
        [Land.Region.HomeMeadows] = ("Home Meadows", "The wind has not turned here for a long time."),
        [Land.Region.HighCliffs] = ("High Cliffs", "Two steps of rock above the sea."),
        [Land.Region.GreyMoor] = ("Grey Moor", "Stones that stand, and ground that does not."),
        [Land.Region.ForgePeaks] = ("Forge Peaks", "Snow over cold chimneys."),
        [Land.Region.Rootwood] = ("Rootwood", "Paths go in."),
        [Land.Region.MillWater] = ("Mill Water", "The wheel stands still."),
        [Land.Region.SaltCoast] = ("Salt Coast", "White sand, white bones, white wood."),
        [Land.Region.Sink] = ("The Sink", "Nothing grows towards it."),
    };
    // [/texts]

    /// <summary>In English. Lang.T translates it where it is shown.</summary>
    public static string NameOf(Land.Region region) => Names.TryGetValue(region, out var name) ? name.Name : "";

    public Land Land { get; private set; }
    public Ground Ground { get; private set; }
    public Grass Grass { get; private set; }
    public Waters Waters { get; private set; }
    public Larder Larder { get; private set; }
    public Wild.Wildlife Wildlife { get; private set; }
    public Foes.Threats Threats { get; private set; }
    /// <summary>Milliseconds the land took to build.</summary>
    public double BuildTime { get; private set; }
    public Land.Region Region { get; private set; }

    private readonly HashSet<Land.Region> _visited = new();
    private Land.Region _entering;
    private float _stay, _listen;
    private SoundLoop _surf, _brook;
    private VaultHud _overlay;
    private UI.GuideCard _note;

    /// <summary>Overlay without the emblems of the dungeons.</summary>
    private sealed partial class IslandHud : VaultHud
    {
        protected override void DrawEmblems(Vector2 origin) { }
    }

    public override void _EnterTree()
    {
        AddToGroup("highland");
        // What has only been lent in the forge stays there.
        HeroQuest.Forge.ForgeInTheSnow.TakeBack();
        Land.Current = Land = new Land();
    }

    public override void _ExitTree()
    {
        if (Land.Current == Land) Land.Current = null;
    }

    public override void _Ready()
    {
        var clock = Stopwatch.StartNew();
        var start = Land.Start;
        float yaw = 0f;
        foreach (string arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--at="))
            {
                var p = arg[5..].Split(',');
                start = Land.On(float.Parse(p[0], CultureInfo.InvariantCulture), float.Parse(p[1], CultureInfo.InvariantCulture));
                if (p.Length > 2) yaw = Mathf.DegToRad(float.Parse(p[2], CultureInfo.InvariantCulture));
            }

        // A journey goes on where it stopped, or where the hero last rested. The land is built around that place.
        if (Core.GameState.Return && Core.GameState.Resume is { } fire) (start, yaw) = (fire.At, fire.Yaw);
        if (Core.GameState.Return && Core.GameState.Here is { } last && last.Scene == SceneFilePath) start = last.At;

        AddChild(Ground = new Ground { Name = "Ground" });
        Ground.Build(Land, start);
        AddChild(Grass = new Grass { Name = "Grass" });
        Grass.Build(Land, start);
        var plants = new Plants { Name = "Plants" };
        AddChild(plants);
        plants.Build(Land, start);
        AddChild(Waters = new Waters { Name = "Waters" });
        Waters.Build(Land);
        AddChild(Larder = new Larder { Name = "Larder" });
        Larder.Build(Land);
        // The camps tell it who lives there.
        Threats = new Foes.Threats { Name = "Threats" };
        foreach (var section in new Section[] { new Bridges(), new HomeMeadows(), new HighCliffs(), new TheSink(), new MillWater(), new Rootwood(), new ForgePeaks(), new GreyMoor(), new SaltCoast(), new Camps(), new Landmarks(), new Finds(), new Foes.Strongholds(), new Trails.BreadForTheRoad(), new Trails.LettersOnTheWind(), new Trails.TheMissingHour(), new Trails.LastBoatAcross(), new Trails.WhereTheDeerWent(), new Trails.CoastOnTwoCharts(), new Trails.FireUnderTheSnow(), new Trails.BothHalvesOfAHouse(), new Trails.LongWayHome() })
        {
            section.Name = section.GetType().Name;
            AddChild(section);
            section.Build(this);
        }
        AddChild(Wildlife = new Wild.Wildlife { Name = "Wildlife" });
        Wildlife.Build(Land);
        Wildlife.Watch(FindChildren("*Coffer", "", true, false).OfType<Coffer>());
        AddChild(Threats);
        Threats.Build(Land);
        AddChild(new Wild.Flutter { Name = "Flutter" });
        var scout = new Scout { Name = "Scout" };
        AddChild(scout);
        scout.Build(this);
        var beacons = new Trails.Beacons { Name = "Beacons" };
        AddChild(beacons);
        beacons.Build(this);
        // Animals and enemies choose their places on the land as it was in the beginning. Only then the lake falls.
        if (Core.GameState.Done.Contains(Sluice.Id)) Ebb(true);
        BuildTime = clock.Elapsed.TotalMilliseconds;

        var layer = new CanvasLayer { Layer = 2 };
        AddChild(layer);
        layer.AddChild(_overlay = new IslandHud());
        layer.AddChild(_note = new UI.GuideCard { Name = "GuideCard" });
        // They hang on nothing: Listen moves them to the nearest shore and stream.
        _surf = SoundLoop.On(this, "surf", 0f, default, 1.5f);
        _brook = SoundLoop.On(this, "brook", 0f, default, 1.2f);

        if (DungeonDirector.Hero(this) is not { } hero) return;
        // The floor of the Sink lies far below the depth at which falling ends elsewhere.
        hero.KillHeight = -90f;
        hero.GetNode<CameraRig>("CameraRig").Camera.Far = 2400f;
        if (hero.GoOn(SceneFilePath)) return;
        hero.SetCheckpoint(start + Vector3.Up * .05f, yaw);
        hero.Teleport(start + Vector3.Up * .05f, yaw);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (DungeonDirector.Hero(this) is not { } hero) return;
        float dt = (float)delta;
        var at = hero.GlobalPosition;
        _overlay.Visible = _note.Visible = hero.Current != PlayerController.State.Find;
        var here = Land.RegionAt(at.X, at.Z);
        if (here != _entering) (_entering, _stay) = (here, 0f);
        _stay += dt;
        if (_stay > 1.2f && here != Region)
        {
            Region = here;
            if (here != Land.Region.None)
            {
                Core.GameState.Place = NameOf(here);
                if (_visited.Add(here)) _overlay.Announce(Names[here].Name, Names[here].Line);
            }
        }
        if ((_listen -= dt) <= 0f)
        {
            _listen = .3f;
            Listen(at);
        }
    }


    /// <summary>The dam is open: the lake sinks, and whoever lives in it looks for another place. atOnce: long ago.</summary>
    public void Ebb(bool atOnce)
    {
        Waters.Ebb(atOnce);
        Wildlife.Ebb();
    }

    /// <summary>For the tests: has this happened already?</summary>
    public bool Finished(string id) => Core.GameState.Done.Contains(id);

    /// <summary>For the tests and for pictures, before the scene is opened: what has happened already, and whether the hero has everything.</summary>
    public void Prepare(string[] done, bool full)
    {
        Core.GameState.Begin(full);
        foreach (string id in done) Core.GameState.Done.Add(id);
    }

    // For the tests, which cannot see Land.
    public float HeightAt(float x, float z) => Land.HeightAt(x, z);
    public float WaterAt(float x, float z) => Land.WaterAt(x, z);
    public string RegionName => Region.ToString();
    public int GrassCount => Grass.Count;
    public int[] TilesShown => Ground.Shown();
    public Vector3[] BridgeEnds(int i) => new[] { Land.Bridges[i].From, Land.Bridges[i].To, new Vector3(0, Land.Bridges[i].Water, 0) };
    public int BridgeCount => Land.Bridges.Length;

    /// <summary>Surf comes from the nearest piece of coast, the brook from the nearest running water.</summary>
    private void Listen(Vector3 at)
    {
        float best = float.MaxValue;
        for (float r = 0f; r <= 84f && best == float.MaxValue; r += 6f)
            for (int i = 0; i < 16; i++)
            {
                var p = at + Painter.Radial(i * Mathf.Tau / 16f) * r;
                if (Land.HeightAt(p.X, p.Z) > -.1f || !Land.IsSea(p.X, p.Z) || Land.WaterAt(p.X, p.Z) < -900f) continue;
                best = r;
                _surf.GlobalPosition = p with { Y = Mathf.Max(0f, Mathf.Min(at.Y, 3f)) };
                break;
            }
        _surf.Level = best < float.MaxValue ? 1f : 0f;

        float near = 45f * 45f;
        foreach (var river in Land.Rivers)
            for (int i = 0; i < river.Length; i += 2)
            {
                var p = new Vector3(river[i].X, river[i].Y, river[i].Z);
                float d = p.DistanceSquaredTo(at);
                if (d < near) (near, _brook.GlobalPosition) = (d, p);
            }
        _brook.Level = near < 45f * 45f ? 1f : 0f;
    }
}
