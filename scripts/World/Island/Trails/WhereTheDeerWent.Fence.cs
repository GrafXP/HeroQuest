using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Forge;
using HeroQuest.Player;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>The five hunters on the beach, the rings in the east wood, and the fence that lets the small ones through.</summary>
public partial class WhereTheDeerWent
{
    // [texts]
    private const string HunterLook = "Five stones, and an eye of brass in each of them. They open and close, one after the other. A wooden deer stands on a rail in front of them, and between the eyes there are hurdles to hide behind.";
    private const string Seen = "An eye has seen it. The deer runs back to where it came from.";
    private const string Unseen = "Past the fifth stone. The deer lifts its head, and a template with two tracks hangs from its antlers, a narrow one and a wide one.";
    private const string RingsShut = "Three rings, and three cords that run into a box. Its lid has a keyhole in the shape of a little hoof.";
    private const string RingsLook = "Three rings on three cords. The knots on their ends say how long each cord is. Tied to a cleat too far away, a cord pulls its ring up. Too close, and the ring hangs down.";
    private const string RingsLevel = "The rings hang still, all three in one line. From the stone with the two hooves one looks through all of them.";
    private const string RingsAdvice = "All three with one throw, or it does not count.";
    private const string RingsDone = "All three, and the wind holds its breath. Far away in the west a bolt slides back.";
    private const string FenceLacks = "The two walkers do not move. The fence lacks {0}.";
    private const string LackScreen = "its lever: a screen of branches is in front of it", LackTrack = "the tracks they walk in", LackBolt = "somebody who draws its bolt";
    private const string FenceLook = "A fence with two gates, and in each of them a low door for the small one. The handle has three pictures: a hunter, a deer, a bent branch. Two wooden walkers are waiting.";
    private const string TurnBack = "The hunter comes, and both of them turn back.";
    private const string CalfIn = "The branch bends. The little one slips through the low door and waits between the gates.";
    private const string BigFirst = "The big gate swings open and pins the low door shut. The doe looks around for the little one and does not go.";
    private const string DoeIn = "The big gate opens, and the doe walks in. Now both of them stand between the gates.";
    private const string CalfAlone = "The little one runs out through the low door, alone. The doe stands behind the big gate and does not see it any more.";
    private const string NothingMoves = "Nobody moves. This gate is behind them already.";
    private const string BothOut = "The little one goes first and tips the latch with its nose, and the big gate opens for its mother. The fence stays open. Their tracks go on to the old farm.";
    // [/texts]

    // ---- E4: five hunters, one trail -------------------------------------------------------------------------------
    private Transform3D _huntAt;
    private Node3D _prey, _template;
    private readonly Node3D[] _lids = new Node3D[5];
    private StandardMaterial3D[] _gleam;
    private float _huntTime, _preyWay, _fled;
    private int _stop;
    private const float Rail = 4.7f, Watch = 1.75f, Rest_ = 2.35f;
    private static float StopAt(int i) => -6.52f + i * 2.61f;
    private static float EyeAt(int i) => (i - 2) * 2.61f;

    private void FiveHunters()
    {
        const string id = "trail_e4";
        bool done = Did(id);
        var at = _huntAt = new Transform3D(Basis.Identity, Land.Landmark("Hunting stones"));
        Vector3 G(float x, float z, float lift) => new(x, On(at.Origin.X + x, at.Origin.Z + z).Y - at.Origin.Y + lift, z);
        Paint.At = at;
        // The rail the deer runs on, and a hurdle at every stop.
        for (int i = 0; i < 15; i++) Paint.Beam(G(-7.3f + i * .98f, Rail, .12f), G(-7.3f + (i + 1) * .98f, Rail, .12f), .12f, .12f, Tar);
        for (int i = 0; i < 16; i++) Paint.Beam(G(-7.2f + i * .96f, Rail - .3f, .05f), G(-7.2f + i * .96f, Rail + .3f, .05f), .14f, .07f, Plank);
        for (int i = 0; i < 6; i++)
        {
            // It stands between the deer and the stones.
            float x = StopAt(i);
            for (int k = 0; k < 6; k++) Paint.Shaft(G(x - .62f + k * .25f, Rail - .75f, -.3f), G(x - .62f + k * .25f, Rail - .75f, 1.25f + .06f * (k * 5 % 3)), .035f, .025f, Withy, 6);
            for (int j = 0; j < 5; j++) for (int k = 0; k < 5; k++) Paint.Beam(G(x - .62f + k * .25f, Rail - .75f + ((j + k) % 2 * .08f - .04f), .22f + j * .23f), G(x - .37f + k * .25f, Rail - .75f + ((j + k + 1) % 2 * .08f - .04f), .22f + j * .23f), .02f, .1f, Withy * 1.15f, Vector3.Up);
        }
        Flush("DeerRail", 150f);
        _gleam = new StandardMaterial3D[5];
        for (int i = 0; i < 5; i++)
        {
            // An eye on the south face of each stone, where it leans over the rail.
            float z = i % 2 * 2.15f + .82f;
            var eye = at * new Vector3(EyeAt(i), 1.65f, z);
            var frame = Put(new Node3D { Name = $"Hunter{i + 1}" }, new Transform3D(new Basis(Vector3.Right, .22f), eye));
            frame.AddChild(Thing("Socket", () => { Paint.Shaft(new Vector3(0, 0, -.35f), new Vector3(0, 0, .02f), .36f, .32f, Slate, 14); Paint.Ring3(new Vector3(0, 0, .03f), Vector3.Back, .28f, .045f, Bronze, 18); }, 150f));
            _gleam[i] = new StandardMaterial3D { AlbedoColor = new Color("d9a441"), EmissionEnabled = true, Emission = new Color("ffb640") };
            frame.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .22f, Height = .3f, RadialSegments = 16, Rings = 8, Material = _gleam[i] }, Position = new Vector3(0, 0, .02f), VisibilityRangeEnd = 150f });
            frame.AddChild(Thing("Pupil", () => Paint.Shaft(new Vector3(0, -.03f, .14f), new Vector3(0, -.03f, .19f), .07f, .06f, Tar, 10), 150f));
            frame.AddChild(_lids[i] = new Node3D { Name = "Lid", Position = new Vector3(0, .27f, .06f) });
            _lids[i].AddChild(Thing("LidLeaf", () => Paint.Block(new Vector3(0, -.52f, .14f), new Vector3(.54f, .52f, .05f), Bronze * .75f, rough: .003f), 150f));
        }
        _prey = Put(new Node3D { Name = "RailDeer" }, at);
        _prey.AddChild(Thing("Deer", () => { Paint.At = new Transform3D(new Basis(Vector3.Up, Pi), Vector3.Zero); WoodenDeer(Paint, .8f, true); Paint.Beam(new Vector3(-.5f, .02f, 0), new Vector3(.5f, .02f, 0), .12f, .08f, Tar, Vector3.Back); }, 160f));
        _template = Thing("Template", () =>
        {
            Paint.Block(new Vector3(0, -.3f, 0), new Vector3(.7f, .5f, .03f), Bronze, rough: .002f);
            Paint.Beam(new Vector3(-.3f, .02f, .02f), new Vector3(.3f, .06f, .02f), .1f, .012f, Tar, Vector3.Up);
            Paint.Beam(new Vector3(-.3f, -.16f, .02f), new Vector3(.3f, -.12f, .02f), .05f, .012f, Tar, Vector3.Up);
        });
        _prey.AddChild(_template);
        _template.Position = new Vector3(.72f, 1.5f, .3f);
        _template.Visible = done;
        LeverAt("PushDeer", new Transform3D(Basis.Identity, On(at.Origin.X, at.Origin.Z + 8.4f)), Lang.Key("Push the deer on"), PushDeer, () => !Did(id) && _fled <= 0f && _preyWay == _stop).Near = 1.7f;
        Look("HunterLook", new Transform3D(Basis.Identity, On(at.Origin.X + 1.9f, at.Origin.Z + 8.6f)), HunterLook, 1.7f);
        Post(id, at.Origin.X - 2.2f, at.Origin.Z + 8.8f, 0f, "fence");
        if (done) (_stop, _preyWay) = (5, 5f);
        PosePrey();
    }

    /// <summary>One eye after the other opens for a while.</summary>
    private bool Watches(int i) => !Did("trail_e4") && PosMod(_huntTime + i * 1.37f, Watch + Rest_) < Watch;

    private void PushDeer()
    {
        _stop++;
        Sfx.Play("wheel_spin", _prey.GlobalPosition, -8f, 1.3f);
    }

    private void PosePrey()
    {
        var at = _huntAt.Origin;
        float x = Lerp(StopAt(0), StopAt(5), _preyWay / 5f);
        _prey.Position = On(at.X + x, at.Z + Rail) + Up(.18f);
    }

    private void TickHunters(float dt, Vector3 here)
    {
        if (here.DistanceTo(_huntAt.Origin) > 70f)
        {
            if (!Did("trail_e4") && _preyWay > 0f) { (_stop, _preyWay, _fled) = (0, 0f, 0f); PosePrey(); }
            return;
        }
        _huntTime += dt;
        for (int i = 0; i < 5; i++)
        {
            bool open = Watches(i);
            float now = _lids[i].Rotation.X;
            // It blinks before it opens for good, so that one can see it coming.
            float phase = PosMod(_huntTime + i * 1.37f, Watch + Rest_);
            float goal = open ? -1.9f : phase > Watch + Rest_ - .5f && !Did("trail_e4") ? -.35f : 0f;
            _lids[i].Rotation = new Vector3(MoveToward(now, goal, dt * 11f), 0, 0);
            _gleam[i].EmissionEnergyMultiplier = open ? 1.8f : .1f;
        }
        if (_fled > 0f)
        {
            _fled -= dt;
            _preyWay = MoveToward(_preyWay, 0f, dt * 3.4f);
            PosePrey();
            return;
        }
        if (_preyWay == _stop) return;
        _preyWay = MoveToward(_preyWay, _stop, dt / 1.05f);
        PosePrey();
        int near = _stop - 1;
        float x = Lerp(StopAt(0), StopAt(5), _preyWay / 5f);
        if (Watches(near) && Abs(x - EyeAt(near)) < .72f)
        {
            (_stop, _fled) = (0, 1.6f);
            Sfx.Play("lock_on", _lids[near].GlobalPosition, 0f, .7f);
            Sfx.Play("deer_call", _prey.GlobalPosition, -4f, 1.1f);
            VaultKit.Shatter(this, _lids[near].GlobalPosition, new Color("ffb640"), 10, 3f, true);
            Tell(Seen);
            return;
        }
        if (_preyWay < _stop) return;
        Sfx.Play("stone_lock", _prey.GlobalPosition, -8f, 1.6f);
        if (_stop < 5) return;
        _template.Visible = true;
        Solve("trail_e4", _prey.GlobalPosition + Up(1.6f), Unseen);
        OutfitFence();
    }

    // ---- E5: the rings that remember the wind ---------------------------------------------------------------------------
    private Vector3 _knotsAt;
    private RingRow _rings;
    private Swapper _ends;
    private readonly Vector3[] _level = new Vector3[3];
    private readonly Cord[] _ringCords = new Cord[3], _cleatCords = new Cord[3];
    private Node3D _boxLid;
    private Vector3 _pulley;
    private bool _wasLevel;
    /// <summary>How long the cord of each ring is: 0 short, 2 long.</summary>
    private static readonly int[] Lengths = { 1, 2, 0 };
    private static readonly Color[] CordColors = { Red, Teal, Gold };

    private bool Level => Lengths.Select((length, ring) => _ends.Holds[length] == ring).All(fits => fits);

    private void KnotsInTheWind()
    {
        const string id = "trail_e5";
        bool done = Did(id);
        const float z = 319f;
        _knotsAt = On(1037f, z) + Up(.08f);
        Paint.At = new Transform3D(new Basis(Vector3.Up, Pi / 2f), _knotsAt);
        Paint.Firm = true;
        Paint.Shaft(Up(-.6f), Vector3.Zero, 1.05f, .98f, Paint("cfc7ae") * .85f, 9);
        Paint.Firm = false;
        Paint.At = new Transform3D(Basis.Identity, _knotsAt);
        foreach (int s in new[] { -1, 1 }) HoofPrint(new Vector3(0, .015f, s * .2f), .34f, Pi, Tar);
        var from = _knotsAt + Up(1.45f);
        var to = On(1055f, z) + Up(2.7f);
        for (int i = 0; i < 3; i++)
        {
            float t = (9f + 4.5f * i) / 18f;
            _level[i] = from.Lerp(to, t) + Up(.52f * t * (1f - t));
            var foot = On(_level[i].X, z);
            Paint.At = new Transform3D(Basis.Identity, foot);
            Paint.Firm = true;
            foreach (int s in new[] { -1, 1 })
            {
                var leg = On(foot.X, z + s * 1.7f) - foot;
                Paint.Shaft(leg - Up(.5f), new Vector3(0, _level[i].Y - foot.Y + 2.9f, s * 1.5f), .13f, .1f, Wood, 8);
            }
            Paint.Shaft(new Vector3(0, _level[i].Y - foot.Y + 2.8f, -2f), new Vector3(0, _level[i].Y - foot.Y + 2.8f, 2f), .11f, .1f, Wood, 8);
            Paint.Firm = false;
            Paint.Block(new Vector3(-.02f, 1.1f, 1.62f), new Vector3(.12f, .34f, .3f), CordColors[i], rough: .004f);
        }
        Flush("RingGallows", 240f, false, "wood");
        // The rail with three cleats, at different distances from the pulley.
        _pulley = On(1044.4f, 324.4f);
        Vector3 end = On(1049f, 324.4f);
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        Paint.Shaft(_pulley - Up(.5f), _pulley + Up(1.7f), .13f, .1f, Tar, 8);
        for (int i = 0; i < 3; i++) { var p = CleatAt(i); Paint.Shaft(On(p.X, p.Z) - Up(.5f), p - Up(.02f), .1f, .08f, Tar, 7); Paint.Firm = false; foreach (int s in new[] { -1, 1 }) Paint.Shaft(p - Up(.06f), p + new Vector3(s * .2f, .06f, 0), .035f, .025f, Bronze, 6); Paint.Firm = true; }
        // The box the cords come out of.
        Paint.Block(_pulley + new Vector3(-.55f, -.1f, 0), new Vector3(.62f, .8f, .5f), Pine, rough: .006f);
        Paint.Firm = false;
        Paint.Shaft(_pulley + new Vector3(0, 1.6f, -.1f), _pulley + new Vector3(0, 1.6f, .1f), .16f, .16f, Bronze, 14);
        Flush("CleatRail", 110f, false);
        _boxLid = Put(new Node3D { Name = "HoofLid" }, new Transform3D(Basis.Identity, _pulley + new Vector3(-.86f, .72f, 0)));
        _boxLid.AddChild(Thing("Lid", () => { Paint.Block(new Vector3(.31f, 0, 0), new Vector3(.66f, .06f, .54f), Plank, rough: .003f); Paint.At = new Transform3D(new Basis(Vector3.Right, -Pi / 2f), new Vector3(.31f, .065f, 0)); Signs.Draw(Paint, "hoof", Vector3.Zero, .26f, Tar, Tar); }));

        var rings = new RingTarget[3];
        for (int i = 0; i < 3; i++)
        {
            rings[i] = Put(new RingTarget { Name = $"SeedRing{i + 1}" }, new Transform3D(new Basis(Vector3.Up, Pi / 2f), _level[i]));
            _ringCords[i] = Put(new Cord(CordColors[i], .025f), Transform3D.Identity);
            _cleatCords[i] = Put(new Cord(CordColors[i], .02f), Transform3D.Identity);
        }
        _rings = new RingRow { Name = "SeedRow", Rings = rings, When = () => Level && _ends.Held < 0 && !Did(id), Advice = RingsAdvice, Done = done };
        AddChild(_rings);
        _rings.Pierced += () => { Solve("trail_e5", _level[2], Did("trail_e3") ? AlreadyOpen : RingsDone); OutfitFence(); };
        var ends = new Node3D[3];
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            ends[i] = Thing("CordEnd", () =>
            {
                // A toggle of wood on the end. As many knots as the cord is long.
                Paint.Shaft(new Vector3(-.17f, .1f, 0), new Vector3(.17f, .1f, 0), .035f, .035f, Pine, 7);
                Paint.Shaft(new Vector3(0, .1f, 0), new Vector3(0, -.42f, 0), .022f, .018f, CordColors[k], 6);
                for (int n = 0; n <= Lengths[k]; n++) Paint.Boulder(new Vector3(0, -.05f - n * .14f, 0), .06f, CordColors[k], .9f, 0f, 2, 7, true);
            });
        }
        _ends = Put(new Swapper
        {
            Name = "Cleats", Things = ends, Holds = done ? new[] { 2, 0, 1 } : new[] { 0, 1, 2 }, Near = 1.35f, Raise = .25f, Sound = "climb_grab", When = () => Did("trail_e1") && !Did(id),
            Places = Enumerable.Range(0, 3).Select(i => new Transform3D(Basis.Identity, CleatAt(i) - _pulley)).ToArray(), Reach = new Vector3(0, -.85f, .8f),
            TakeIt = Lang.Key("Untie the cord"), SwapIt = Lang.Key("Swap the cords"), BackIt = Lang.Key("Tie it again"),
        }, new Transform3D(Basis.Identity, _pulley));
        var look = On(1046.8f, 326.6f);
        Put(new Knob { Name = "RingsLook", Late = true, Star = null, Near = 2f, Does = Lang.Key("Look at it"), Done = () => Tell(Did("trail_e1") ? RingsLook : RingsShut) }, new Transform3D(Basis.Identity, look));
        Post(id, 1042.4f, 325f, 20f, "fence");
        _wasLevel = done;
        if (Did("trail_e1")) _boxLid.Rotation = new Vector3(0, 0, 1.9f);
        PoseRings(1f);
    }

    /// <summary>The nearest cleat first.</summary>
    private Vector3 CleatAt(int i)
    {
        float x = 1045.7f + i * 1.4f;
        return On(x, 324.4f) + Up(.95f);
    }

    private void PoseRings(float ease)
    {
        if (Did("trail_e1")) _boxLid.Rotation = new Vector3(0, 0, Lerp(_boxLid.Rotation.Z, 1.9f, ease));
        bool level = Level && _ends.Held < 0;
        if (level && !_wasLevel && !Did("trail_e5")) { Sfx.Play("stone_lock", _pulley + Up(1.6f), -4f, 1.4f); Tell(RingsLevel); }
        _wasLevel = level;
        for (int i = 0; i < 3; i++)
        {
            int cleat = System.Array.IndexOf(_ends.Holds, i);
            // A cord that has been taken off lets its ring down to the grass.
            float lift = _ends.Held == cleat ? -1.3f : (cleat - Lengths[i]) * .62f;
            float swing = level ? 0f : .22f * Sin((float)Time.GetTicksMsec() * .0011f * (1f + .3f * i) + i * 2f);
            var ring = _rings.Rings[i];
            var goal = _level[i] + Up(lift) + Vector3.Back * swing;
            ring.Position = ring.Position.Lerp(goal, ease * .7f);
            var beam = _level[i] + Up(2.8f);
            _ringCords[i].Span(ring.Position + Up(1.2f), beam);
            _cleatCords[i].Span(_pulley + Up(1.75f), _ends.GlobalPosition + _ends.Things[i].Position + Up(.1f));
        }
    }

    // ---- E6: the fence -------------------------------------------------------------------------------------------------
    private Transform3D _fenceAt;
    private Node3D _calf, _doe, _dial, _branches, _grooves, _bolt;
    private readonly Node3D[] _low = new Node3D[2], _tall = new Node3D[2];
    private int _calfAt, _doeAt, _wish;             // the wish on the handle: 0 hunter, 1 deer, 2 branch
    private float _calfX = CalfPlaces[0], _doeX = DoePlaces[0], _pace;
    private bool _walks, _out;
    private const float Track = .98f;
    private static readonly float[] CalfPlaces = { 3.6f, -.75f, -4.9f }, DoePlaces = { 5.3f, .95f, -3.3f };

    private string FenceMissing()
    {
        if (!Did("trail_e2")) return LackScreen;
        if (!Did("trail_e4")) return LackTrack;
        return Any("trail_e3", "trail_e5") ? "" : LackBolt;
    }

    private void FenceForTheSmall()
    {
        const string id = "trail_e6";
        bool done = Did(id);
        // Seen from the south. The forest is on the right, the river and the farm on the left.
        var at = _fenceAt = Facing(838.5f, 352.6f, 0f);
        Vector3 G(float x, float z, float lift) { var p = at * new Vector3(x, 0, z); return new Vector3(x, On(p.X, p.Z).Y - at.Origin.Y + lift, z); }
        Paint.At = at;
        Paint.Firm = true;
        for (int i = 0; i < 24; i++) Paint.Block(new Vector3(-6f + i * .52f, Track - .14f, 0), new Vector3(.5f, .12f, 1.5f), Plank * Paint.Range(.84f, 1.08f), rough: .004f);
        for (int i = 0; i < 6; i++) foreach (int s in new[] { -1, 1 }) Paint.Shaft(G(-5.7f + i * 2.3f, s * .6f, -.5f), new Vector3(-5.7f + i * 2.3f, Track - .14f, s * .6f), .1f, .09f, Tar, 7);
        // The old fence runs up and down the hill on both sides of the track.
        foreach (int s in new[] { -1, 1 })
            foreach (float x in new[] { 2.1f, -2.4f })
                for (int i = 0; i < 4; i++)
                {
                    float z = s * (.95f + i * 1.5f);
                    if (s > 0 && i > 0) break;
                    Paint.Shaft(G(x, z, -.5f), G(x, z, 0) with { Y = Track + 1.55f + .1f * (i % 2) }, .09f, .075f, Wood, 7);
                    if (i == 3 || s > 0) continue;
                    foreach (float y in new[] { .5f, 1.1f }) Paint.Beam(new Vector3(x, Track + y, z), new Vector3(x, Track + y + .05f, z + s * 1.5f), .06f, .12f, Withy, Vector3.Right);
                }
        // The lintels over the two gates.
        foreach (float x in new[] { 2.1f, -2.4f }) Paint.Beam(new Vector3(x, Track + 2.75f, -1f), new Vector3(x, Track + 2.75f, 1f), .14f, .14f, Tar);
        foreach (float x in new[] { 2.1f, -2.4f }) foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(x, Track, s * .92f), new Vector3(x, Track + 2.8f, s * .92f), .09f, .08f, Tar, 7);
        Flush("OldFence", 200f, false, "wood");
        // The dial of the handle, on a post in front.
        Paint.At = at * new Transform3D(Basis.Identity, G(.2f, 2.35f, 0));
        Paint.Firm = true;
        Paint.Shaft(Up(-.4f), Up(1.35f), .1f, .09f, Tar, 7);
        Paint.Firm = false;
        Paint.Shaft(new Vector3(0, 1.55f, -.04f), new Vector3(0, 1.55f, .06f), .62f, .62f, Pine, 22);
        for (int i = 0; i < 3; i++)
        {
            float a = Pi / 2f + (i - 1) * -1.5f;
            var p = new Vector3(Cos(a) * .38f, 1.55f + Sin(a) * .38f, .065f);
            Paint.Shaft(p - Vector3.Back * .01f, p + Vector3.Back * .008f, .2f, .2f, Lime, 14);
            Signs.Draw(Paint, i switch { 0 => "hunter", 1 => "doe", _ => "branch" }, p + Vector3.Back * .012f, .29f, Tar, Red, i == 0);
        }
        Flush("FenceDial", 130f);
        _dial = Put(Thing("Needle", () => { Paint.Beam(new Vector3(0, -.14f, 0), new Vector3(0, .2f, 0), .07f, .04f, Red, Vector3.Right); Paint.Shaft(new Vector3(0, 0, -.03f), new Vector3(0, 0, .05f), .08f, .07f, Gold, 10); }), at * new Transform3D(Basis.Identity, G(.2f, 2.35f, 1.55f) + new Vector3(0, 0, .1f)));
        for (int g = 0; g < 2; g++)
        {
            float x = g == 0 ? 2.1f : -2.4f;
            // The low door hangs from above and swings, the tall one turns on a post.
            _low[g] = Put(new Node3D { Name = $"LowDoor{g + 1}" }, at * Shift(x, Track + 1.12f, 0));
            _low[g].AddChild(Thing("Low", () => { for (int i = 0; i < 4; i++) Paint.Block(new Vector3(0, -1.06f, -.33f + i * .22f), new Vector3(.05f, 1.04f, .19f), Withy * Paint.Range(.9f, 1.15f), rough: .004f); Paint.Shaft(new Vector3(0, 0, -.5f), new Vector3(0, 0, .5f), .03f, .03f, Iron, 6); }, 160f));
            _tall[g] = Put(new Node3D { Name = $"TallGate{g + 1}" }, at * Shift(x, Track, -.86f));
            _tall[g].AddChild(Thing("Tall", () =>
            {
                foreach (float z in new[] { .06f, 1.64f }) Paint.Block(new Vector3(0, .02f, z), new Vector3(.09f, 2.55f, .1f), Pine, rough: .004f);
                foreach (float z in new[] { .3f, 1.4f }) Paint.Block(new Vector3(0, .02f, z), new Vector3(.06f, 1.2f, .1f), Pine, rough: .004f);
                foreach (float y in new[] { 1.2f, 1.85f, 2.45f }) Paint.Block(new Vector3(0, y, .85f), new Vector3(.08f, .1f, 1.66f), Pine, rough: .004f);
                for (int i = 0; i < 6; i++) Paint.Block(new Vector3(0, 1.22f, .28f + i * .23f), new Vector3(.05f, 1.2f, .12f), Withy, rough: .004f);
            }, 160f));
        }
        _calf = Put(new Node3D { Name = "WoodCalf" }, at);
        _calf.AddChild(Thing("Calf", () => WoodenDeer(Paint, .55f), 200f));
        _doe = Put(new Node3D { Name = "WoodDoe" }, at);
        _doe.AddChild(Thing("Doe", () => WoodenDeer(Paint, .98f), 200f));
        _grooves = Put(Thing("Grooves", () => { foreach (var (z, w) in new[] { (-.2f, .16f), (.32f, .09f) }) Paint.Beam(new Vector3(-5.9f, Track - .01f, z), new Vector3(5.9f, Track - .01f, z), w, .04f, Bronze); }), at);
        _bolt = Put(Thing("FenceBolt", () => { Paint.Block(new Vector3(0, -.06f, 0), new Vector3(.14f, .12f, .9f), Iron, rough: .003f); Paint.Shaft(new Vector3(.1f, 0, .3f), new Vector3(.24f, 0, .3f), .05f, .06f, Gold, 8); }), at * Shift(2.24f, Track + 1.5f, .1f));
        _branches = Put(Thing("BranchScreen", () => { for (int i = 0; i < 22; i++) Paint.Clump(new Vector3(-1f + (i * 7 % 11) * .22f, .3f + (i * 5 % 9) * .2f, .12f * (i % 3)), .34f, Leaf * Paint.Range(.75f, 1.2f), 6); for (int i = 0; i < 8; i++) Paint.Shaft(new Vector3(-1.1f + i * .32f, 0, .1f), new Vector3(-1f + i * .32f, 1.9f, .1f), .035f, .02f, Withy, 5); }), at * new Transform3D(Basis.Identity, G(.4f, 3f, 0)));
        var crank = new Handle { Name = "FenceHandle", Does = Lang.Key("Turn the handle"), Near = 1.4f, When = () => Did("trail_e2") && !_walks && !Did(id) };
        crank.Turned += () => _wish = (_wish + 1) % 3;
        Put(crank, at * new Transform3D(Basis.Identity, G(-1.1f, 3.1f, 0)));
        LeverAt("FenceWalk", at * new Transform3D(Basis.Identity, G(1.5f, 3.1f, 0)), Lang.Key("Let them walk"), LetWalk, () => Did("trail_e2") && !_walks && !Did(id)).Near = 1.4f;
        Put(new Knob { Name = "FenceLook", Late = true, Star = null, Near = 2.2f, Does = Lang.Key("Look at it"), Done = () => { string lacks = FenceMissing(); Tell(lacks == "" ? FenceLook : Lang.T(FenceLacks, Lang.T(lacks))); } }, at * new Transform3D(Basis.Identity, G(.2f, 4.2f, 0)));
        var post = at * new Vector3(3.6f, 0, 3.2f);
        Post(id, post.X, post.Z, 0f, "farm");
        if (done) (_calfAt, _doeAt, _calfX, _doeX, _out, _wish) = (2, 2, CalfPlaces[2], DoePlaces[2], true, 2);
        OutfitFence();
        PoseFence(1f);
    }

    /// <summary>What has been found elsewhere is where it belongs.</summary>
    private void OutfitFence()
    {
        if (_grooves == null) return;
        _grooves.Visible = Did("trail_e4");
        _bolt.Visible = !Any("trail_e3", "trail_e5");
        _branches.Visible = !Did("trail_e2");
    }

    private void LetWalk()
    {
        string lacks = FenceMissing();
        if (lacks != "")
        {
            Sfx.Play("coffer_locked", _doe.GlobalPosition, -6f, .9f);
            Tell(Lang.T(FenceLacks, Lang.T(lacks)));
            return;
        }
        switch (_wish)
        {
            case 0:
                if (_calfAt == 0 && _doeAt == 0) { Tell(NothingMoves); return; }
                (_calfAt, _doeAt) = (0, 0);
                Tell(TurnBack);
                break;
            case 1:
                if (_calfAt != 1) { Tell(_calfAt == 0 ? BigFirst : NothingMoves); _pace = .9f; _walks = true; break; }
                if (_doeAt == 1) { Tell(NothingMoves); return; }
                _doeAt = 1;
                Tell(DoeIn);
                break;
            default:
                if (_calfAt == 0) { _calfAt = 1; Tell(CalfIn); }
                else if (_calfAt == 1 && _doeAt == 1) (_calfAt, _out) = (2, true);
                else if (_calfAt == 1) { _calfAt = 2; Tell(CalfAlone); }
                else { Tell(NothingMoves); return; }
                break;
        }
        _walks = true;
        Sfx.Play("wheel_spin", _calf.GlobalPosition, -8f, 1f);
    }

    private void PoseFence(float ease)
    {
        _calf.Transform = _fenceAt * Shift(_calfX, Track, .32f);
        _doe.Transform = _fenceAt * Shift(_doeX, Track, -.2f);
        _dial.Basis = new Basis(Vector3.Back, LerpAngle(_dial.Basis.GetEuler().Z, (_wish - 1) * -1.5f, ease));
        // Doors open for whoever is passing.
        for (int g = 0; g < 2; g++)
        {
            float x = g == 0 ? 2.1f : -2.4f;
            bool calf = Abs(_calfX - x) < 1f, doe = Abs(_doeX - x) < 1.7f || Did("trail_e6") || g == 0 && _pace > 0f && _calfAt == 0;
            _low[g].Rotation = new Vector3(0, 0, Lerp(_low[g].Rotation.Z, calf || doe ? -1.5f : 0f, ease));
            _tall[g].Rotation = new Vector3(0, Lerp(_tall[g].Rotation.Y, doe ? 1.6f : 0f, ease), 0);
        }
    }

    private void TickFence(float dt, Vector3 here)
    {
        if (here.DistanceTo(_fenceAt.Origin) > 55f)
        {
            if (!Did("trail_e6") && (_calfAt > 0 || _doeAt > 0)) { (_calfAt, _doeAt, _calfX, _doeX, _walks, _out) = (0, 0, CalfPlaces[0], DoePlaces[0], false, false); PoseFence(1f); }
            return;
        }
        _pace = MoveToward(_pace, 0f, dt);
        _calfX = MoveToward(_calfX, CalfPlaces[_calfAt], dt * 2.3f);
        // The doe waits until the little one is out and has tipped the latch.
        if (_out && _doeAt == 1 && _calfX < CalfPlaces[2] + .3f)
        {
            _doeAt = 2;
            Sfx.Play("stone_lock", _fenceAt * new Vector3(-2.4f, 1.6f, 0), -2f, 1.5f);
        }
        _doeX = MoveToward(_doeX, DoePlaces[_doeAt], dt * 1.9f);
        PoseFence(1f - Exp(-9f * dt));
        if (!_walks || _pace > 0f || _calfX != CalfPlaces[_calfAt] || _doeX != DoePlaces[_doeAt] || _out && _doeAt < 2) return;
        _walks = false;
        if (_doeAt == 2 && _calfAt == 2 && !Did("trail_e6")) Solve("trail_e6", _doe.GlobalPosition + Up(1.6f), BothOut);
    }
}
