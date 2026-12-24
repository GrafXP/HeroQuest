using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Mill;
using HeroQuest.Weights;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>A stair of water on the dam, a wheel in the gorge, and the lift for boats that both of them drive.</summary>
public partial class LastBoatAcross
{
    // [texts]
    private const string PoolsDry = "Four little pools on the wall, and all of them are dry. Four spouts are waiting for water, and each of them bears a picture of a roof.";
    private const string NoSieve = "Water runs from all four spouts, and the pools hold it. There is a place for a sieve under each spout, but no sieve.";
    private const string PoolLook = "Each wheel lifts the two pools beside it by one notch. The sieve lets one notch out of the pool it lies under. Leaves have piled up under the spout with the two chimneys. At the tail of the stair waits a tin fish.";
    private const string FishFalls = "The fish leaps, and the next pool is not one step higher. It falls back into its bowl.";
    private const string FishUp = "One, two, three, four: the fish leaps up the whole stair and strikes a little bell. Below the dam a side race opens, and its foam runs down into the gorge.";
    private const string WheelLook = "A wheel of boards turns in front of a niche over the gorge. A quarter of it is missing. Behind it hang two tarred lines, and they show themselves for a moment when the gap goes by.";
    private const string OneRope = "One of the two lines is cut. The wheel shudders and turns on.";
    private const string WheelStops = "Both lines are cut. A brake falls onto the wheel and holds it, and a cable goes tight, down the gorge and to the other bank.";
    private const string LiftDead = "A boat on a slope, and two screws between the rails. Neither of them turns as it should. {0}";
    private const string NeedMill = "The upper one has no drive: the great wheel of the mill stands still.", NeedFoam = "The upper one is dry: no foam comes down from the dam.", NeedBrake = "The lower one runs wild: nothing holds it.";
    private const string LiftLook = "Empty, the boat rides above both screws. Four studs are set into the low rail, two into the high one. Halfway up a basket hangs beside the track, with two studs of its own.";
    private const string SpinsFree = "The screw turns under the keel and does not reach it. The boat lies too high.";
    private const string RunsAground = "The keel grinds on the ground. That is too much for the boat.";
    private const string HalfWay = "The lower screw bites and pushes the boat up to the catch. From here on it is the high rail.";
    private const string TooDeep = "The boat lies too deep for the upper screw. It would have to be lighter.";
    private const string NoCounter = "The boat lies right, but the upper screw does not turn. The basket beside the track hangs empty.";
    private const string BoatUp = "The upper screw bites. The boat climbs the last stretch, knocks against the stop, and a tank tips over the salt works. A child has scratched a fish into the post, on a ladder.";
    // [/texts]

    // ---- D4: a gate for minnows ----------------------------------------------------------------------------------------
    private Transform3D _damAt;
    private readonly int[] _pools = { 1, 1, 1, 1 };
    private readonly MeshInstance3D[] _water = new MeshInstance3D[4], _jets = new MeshInstance3D[4];
    private Node3D _sieve, _tinFish, _fishBell;
    private int _under;
    private float _leap = -1f;
    private int _reach;
    private const float PoolStep = .115f;
    private static float PoolAt(int i) => -1.35f + i * .9f;
    private bool Fed => Did("trail_d2");

    private void MinnowGate()
    {
        const string id = "trail_d4";
        bool done = Did(id);
        // On the western half of the crest, against the low wall over the lake. One reads it with the water behind it.
        var at = _damAt = Land.Mill.Dam * new Transform3D(Basis.Identity, new Vector3(-9.9f, 13.03f, -.92f));
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(new Vector3(0, 0, 0), new Vector3(4.6f, .72f, .62f), Slate, rough: .01f);
        Paint.Firm = false;
        // Four pools with a scale of five notches, open to the front.
        for (int i = 0; i < 4; i++)
        {
            float x = PoolAt(i);
            Paint.Block(new Vector3(x, .72f, -.24f), new Vector3(.8f, .74f, .05f), Grey, rough: .003f);
            foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(x + s * .4f, .72f, 0), new Vector3(.05f, .74f, .5f), Grey, rough: .003f);
            Paint.Block(new Vector3(x, .72f, .24f), new Vector3(.8f, .06f, .05f), Grey, rough: .003f);
            for (int n = 1; n <= 5; n++) Paint.Block(new Vector3(x - .28f, .72f + n * PoolStep, -.21f), new Vector3(n % 2 == 0 ? .1f : .15f, .02f, .02f), n == 5 ? Red : Bone, rough: .001f);
            // The spout over it, and the picture of its roof.
            Paint.Shaft(new Vector3(x + .1f, 1.62f, -.34f), new Vector3(x + .1f, 1.62f, -.08f), .055f, .05f, Bronze, 8);
            Paint.Block(new Vector3(x, 1.72f, -.32f), new Vector3(.6f, .44f, .05f), Lime, rough: .003f);
            Signs.Draw(Paint, Roofs[i], new Vector3(x, 1.94f, -.29f), .4f, Slate, Red);
        }
        for (int i = 0; i < 9; i++) Paint.Boulder(new Vector3(PoolAt(2) + Paint.Range(-.3f, .3f), .74f, Paint.Range(-.1f, .2f)), .05f, Paint("8a7a3f"), .3f, 0f, 1, 5);
        Paint.Beam(new Vector3(-2.1f, 1.7f, -.34f), new Vector3(2.1f, 1.7f, -.34f), .08f, .1f, Tar);
        foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * 2.05f, .7f, -.32f), new Vector3(s * 2.05f, 1.74f, -.32f), .08f, .08f, Tar);
        // The bowl of the fish at the tail, on the left, and the little bell at the head.
        Paint.Shaft(new Vector3(-2.12f, .72f, .05f), new Vector3(-2.12f, .86f, .05f), .14f, .2f, Copper, 12);
        Paint.Shaft(new Vector3(2.2f, .7f, .05f), new Vector3(2.2f, 1.7f, .05f), .03f, .025f, Bronze, 6);
        for (int i = 0; i < 3; i++)
        {
            // A wheel between every two pools.
            float x = (PoolAt(i) + PoolAt(i + 1)) / 2f;
            Paint.Ring3(new Vector3(x, .48f, .36f), Vector3.Back, .15f, .022f, Bronze, 14);
            for (int k = 0; k < 3; k++) Paint.Shaft(new Vector3(x, .48f, .36f) - new Vector3(Cos(k * Pi / 3f), Sin(k * Pi / 3f), 0) * .15f, new Vector3(x, .48f, .36f) + new Vector3(Cos(k * Pi / 3f), Sin(k * Pi / 3f), 0) * .15f, .014f, .014f, Bronze, 5);
        }
        Flush("MinnowStair", 120f, false);
        var wet = new StandardMaterial3D { AlbedoColor = new Color(.2f, .52f, .62f, .78f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = .15f, Metallic = .1f };
        for (int i = 0; i < 4; i++)
        {
            _water[i] = Put(new MeshInstance3D { Name = $"PoolWater{i + 1}", Mesh = new BoxMesh { Size = new Vector3(.74f, 1f, .44f), Material = wet }, VisibilityRangeEnd = 90f }, at);
            _jets[i] = Put(new MeshInstance3D { Name = $"Jet{i + 1}", Mesh = new CylinderMesh { TopRadius = .03f, BottomRadius = .045f, Height = 1f, RadialSegments = 7, Rings = 0, Material = wet }, VisibilityRangeEnd = 60f }, at);
        }
        _sieve = Put(Thing("Sieve", () => { Paint.Ring3(Vector3.Zero, Vector3.Up, .17f, .02f, Copper, 14); for (int i = -3; i <= 3; i++) { float w = Sqrt(Max(0f, .028f - i * i * .0025f)); Paint.Shaft(new Vector3(-w, -.02f, i * .05f), new Vector3(w, -.02f, i * .05f), .007f, .007f, Copper, 4); Paint.Shaft(new Vector3(i * .05f, -.02f, -w), new Vector3(i * .05f, -.02f, w), .007f, .007f, Copper, 4); } }), at);
        _tinFish = Put(Thing("TinFish", () => { Paint.Shaft(new Vector3(-.12f, 0, 0), new Vector3(.02f, 0, 0), .02f, .055f, Lead, 8); Paint.Shaft(new Vector3(.02f, 0, 0), new Vector3(.14f, 0, 0), .055f, .015f, Lead, 8); Paint.Tri(new Vector3(-.1f, 0, 0), new Vector3(-.2f, .07f, 0), new Vector3(-.2f, -.07f, 0), Red); }), at);
        _fishBell = Put(Thing("FishBell", () => { Paint.Shaft(Up(-.1f), Vector3.Zero, .09f, .04f, Gold, 10); Paint.Shaft(Up(-.14f), Up(-.09f), .02f, .02f, Tar, 6); }), at * Shift(2.05f, 1.62f, .05f));
        bool Free() => Fed && _leap < 0f && !Did(id);
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            Use($"PoolWheel{i + 1}", at * Shift((PoolAt(i) + PoolAt(i + 1)) / 2f, 0, 1.05f), Lang.Key("Turn the wheel"), () => { Pour(k); Pour(k + 1); Sfx.Play("water_rise", at.Origin + Up(1f), -14f, 1.7f); }, Free, 1.2f).Star = new Vector3(0, .75f, -.55f);
        }
        Use("MoveSieve", at * Shift(1.85f, 0, 1.05f), Lang.Key("Move the sieve"), () => { _under = (_under + 1) % 4; Sfx.Play("glass_unfold", at.Origin + Up(1f), -10f, 1.7f); }, () => Free() && Did("trail_d3"), 1.15f).Star = new Vector3(0, 1.4f, -.6f);
        LeverAt("DrainLever", at * Turn(2.95f, 0, .3f, 0), Lang.Key("Let one notch out"), () => { if (_pools[_under] > 0) _pools[_under]--; Sfx.Play("water_fall", at.Origin + Up(1f), -12f, 1.6f); }, () => Free() && Did("trail_d3")).Near = 1.3f;
        LeverAt("FishLever", at * Turn(-2.95f, 0, .3f, 0), Lang.Key("Let the fish go"), LetFishGo, () => Free() && Did("trail_d3")).Near = 1.3f;
        Use("EmptyPools", at * Shift(-1.95f, 0, 1.05f), Lang.Key("Pull the plugs"), () => { for (int i = 0; i < 4; i++) _pools[i] = 1; Sfx.Play("water_fall", at.Origin + Up(1f), -8f, 1.2f); }, () => Free() && _pools.Any(p => p != 1), 1.1f).Star = new Vector3(0, .9f, -.6f);
        Put(new Knob { Name = "PoolLook", Late = true, Star = null, Near = 2.1f, Does = Lang.Key("Look at it"), Done = () => Tell(!Fed ? PoolsDry : !Did("trail_d3") ? NoSieve : PoolLook) }, at * Shift(0, 0, 1.75f));
        PostAt(id, at * new Transform3D(Basis.Identity, new Vector3(-3.9f, 0, .1f)), "uphill");
        if (done) { for (int i = 0; i < 4; i++) _pools[i] = i + 1; _under = 2; }
        OutfitDam();
        PosePools(1f, 0f);
    }

    /// <summary>One notch more. Over the fifth it runs over the edge.</summary>
    private void Pour(int i) => _pools[i] = Min(5, _pools[i] + 1);

    private void OutfitDam()
    {
        if (_sieve == null) return;
        _sieve.Visible = Did("trail_d3");
        foreach (var jet in _jets) jet.Visible = Fed;
    }

    private void LetFishGo()
    {
        (_leap, _reach) = (0f, 0);
        while (_reach < 4 && _pools[_reach] == _reach + 1) _reach++;
        Sfx.Play("splash_small", _tinFish.GlobalPosition, -4f, 1.6f);
    }

    private void PosePools(float ease, float dt)
    {
        for (int i = 0; i < 4; i++)
        {
            float high = Fed ? _pools[i] * PoolStep : .001f;
            float now = _water[i].Scale.Y, next = Lerp(now, Max(.002f, high), ease);
            _water[i].Transform = _damAt * new Transform3D(Basis.FromScale(new Vector3(1f, next, 1f)), new Vector3(PoolAt(i), .73f + next / 2f, 0));
            _water[i].Visible = Fed;
            float fall = 1.6f - .73f - next;
            _jets[i].Transform = _damAt * new Transform3D(Basis.FromScale(new Vector3(1f, Max(.05f, fall), 1f)), new Vector3(PoolAt(i) + .1f, 1.6f - fall / 2f, -.06f));
        }
        var sieve = _damAt.AffineInverse() * _sieve.Position;
        _sieve.Position = _damAt * new Vector3(Lerp(sieve.X, PoolAt(_under) + .1f, ease), 1.5f, -.02f);
        Vector3 Surface(int step) => step == 0 ? new Vector3(-2.12f, .9f, .05f) : new Vector3(PoolAt(step - 1), .75f + _pools[step - 1] * PoolStep, .06f);
        if (_leap < 0f) { _tinFish.Transform = _damAt * new Transform3D(Basis.Identity, Did("trail_d4") ? Surface(4) : Surface(0)); return; }
        _leap += dt * 1.9f;
        int hop = (int)_leap;
        float t = _leap - hop;
        if (hop < _reach)
        {
            var (a, b) = (Surface(hop), Surface(hop + 1));
            _tinFish.Transform = _damAt * new Transform3D(new Basis(Vector3.Back, Lerp(.9f, -.7f, t)), a.Lerp(b, t) + Up(.9f * t * (1f - t)));
            if (t < dt * 2f) Sfx.Play("splash_small", _tinFish.GlobalPosition, -8f, 1.4f + .12f * hop);
            return;
        }
        if (_reach == 4)
        {
            _leap = -1f;
            Sfx.Play("bell_small", _fishBell.GlobalPosition, 0f, 1.5f);
            Solve("trail_d4", _fishBell.GlobalPosition, FishUp);
            OutfitLift();
            return;
        }
        // The next step is wrong: it knocks against it and drops back into the bowl.
        float u = _leap - _reach;
        var from = Surface(_reach);
        var bump = from + new Vector3(.42f, .3f, 0);
        _tinFish.Transform = _damAt * new Transform3D(new Basis(Vector3.Back, u * 5f), u < .5f ? from.Lerp(bump, u * 2f) : bump.Lerp(Surface(0), (u - .5f) * 2f) + Up(.5f * Sin((u - .5f) * Tau) * (1f - u)));
        if (u < 1f) return;
        _leap = -1f;
        Tell(FishFalls);
    }

    // ---- D5: under the drawbridge ----------------------------------------------------------------------------------------
    private Vector3 _wheelAt;
    private AnimatableBody3D _boards;
    private readonly Lashing[] _ropes2 = new Lashing[2];
    private Node3D _shoe;
    private float _turnOf, _spin = 1f;

    private void UnderTheDrawbridge()
    {
        const string id = "trail_d5";
        bool done = Did(id);
        // On the western bank, north of the bridge. The wheel stands at the edge and faces the meadow.
        _wheelAt = new Vector3(861.4f, 20.6f, 798.6f);
        var at = new Transform3D(new Basis(Vector3.Up, -Pi / 2f), _wheelAt with { Y = 19f });
        Paint.At = at;
        Paint.Firm = true;
        // A niche of masonry behind the wheel, open to the front and to nothing else.
        Paint.Block(new Vector3(0, -4.6f, -1.75f), new Vector3(5.4f, 4.5f, 3.1f), Slate, rough: .03f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * 2.45f, -.1f, -1.6f), new Vector3(.5f, 4.1f, 2.8f), Grey, rough: .03f);
        Paint.Block(new Vector3(0, -.1f, -3f), new Vector3(5.2f, 4.1f, .4f), Slate * .8f, rough: .03f);
        Paint.Block(new Vector3(0, 3.9f, -1.6f), new Vector3(5.6f, .4f, 3.2f), Grey, rough: .03f);
        Paint.Firm = false;
        for (int i = 0; i < 16; i++) { float a = i * Tau / 16f; if (Sin(a) < -.7f) continue; Paint.Beam(new Vector3(Cos(a) * 2.02f, 1.6f + Sin(a) * 2.02f, -.12f), new Vector3(Cos(a + Tau / 16f) * 2.02f, 1.6f + Sin(a + Tau / 16f) * 2.02f, -.12f), .14f, .2f, Grey, Vector3.Back); }
        // Where to stand.
        var stand = On(853.6f, 798.6f);
        Paint.At = new Transform3D(new Basis(Vector3.Up, Pi / 2f), stand);
        Paint.Firm = true;
        Paint.Shaft(Up(-.5f), Up(.1f), .9f, .85f, Slate, 16);
        Paint.Firm = false;
        Paint.Ring(Up(.11f), .78f, .07f, Gold, 22);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * .16f, .1f, .02f), new Vector3(.16f, .015f, .4f), Bone, rough: .002f);
        Flush("GorgeWheelHouse", 220f, false);

        // The wheel: boards over three quarters of the circle.
        _boards = Put(new AnimatableBody3D { Name = "SectorWheel", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = false }, new Transform3D(at.Basis, _wheelAt));
        _boards.AddToGroup("noclimb");
        _boards.AddChild(Thing("Boards", () =>
        {
            for (int i = 0; i < 9; i++)
            {
                float a = Pi / 2f + (i + .5f) * (1.5f * Pi) / 9f;
                var d = new Vector3(Cos(a), Sin(a), 0);
                var side = new Vector3(-d.Y, d.X, 0);
                for (int r = 0; r < 4; r++) Paint.Beam(d * (.3f + r * .4f), d * (.71f + r * .4f), (.3f + r * .4f + .2f) * 2f * Tan(Pi / 12f) * .98f, .08f, Plank * Paint.Range(.82f, 1.1f), side);
                if (i % 3 == 0) Paint.Beam(d * .2f + Vector3.Back * .06f, d * 1.9f + Vector3.Back * .06f, .12f, .06f, Tar, side);
            }
            Paint.Ring3(Vector3.Zero, Vector3.Back, 1.92f, .055f, Iron, 34);
            Paint.Shaft(new Vector3(0, 0, -.2f), new Vector3(0, 0, .2f), .26f, .24f, Bronze, 12);
            foreach (float a in new[] { 0f, Pi / 2f }) Paint.Beam(Vector3.Zero, new Vector3(Cos(a), Sin(a), 0) * 1.9f, .1f, .1f, Red, new Vector3(-Sin(a), Cos(a), 0));
        }, 220f));
        for (int i = 0; i < 9; i++)
        {
            float a0 = Pi / 2f + i * Pi / 6f, a1 = a0 + Pi / 6f;
            var hull = new Vector3[8];
            for (int k = 0; k < 8; k++) { float a = k % 4 < 2 ? a0 : a1, r = k % 4 is 0 or 3 ? .1f : 1.9f; hull[k] = new Vector3(Cos(a) * r, Sin(a) * r, k < 4 ? -.05f : .05f); }
            _boards.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = hull } });
        }
        for (int i = 0; i < 2; i++)
        {
            int k = i;
            // One hangs on the left behind the wheel, one on the right.
            _ropes2[i] = Put(new Lashing { Name = $"WheelLine{i + 1}", High = 3.9f, Cut = done }, at * new Transform3D(Basis.Identity, new Vector3(i == 0 ? -1.05f : 1.05f, -.08f, -1.3f)));
            _ropes2[i].Parted += () =>
            {
                if (!_ropes2.All(l => l.Cut)) { Tell(OneRope); return; }
                Solve("trail_d5", _wheelAt + at.Basis.Z * .6f, WheelStops);
                OutfitLift();
            };
        }
        _shoe = Put(Thing("WheelShoe", () => { Paint.Block(new Vector3(0, -.2f, 0), new Vector3(.9f, .34f, .3f), Iron, rough: .006f); Paint.Beam(new Vector3(0, .1f, 0), new Vector3(0, 1f, 0), .14f, .14f, Tar); }), new Transform3D(at.Basis, _wheelAt));
        Look("WheelLook", new Transform3D(Basis.Identity, stand + new Vector3(-1.6f, .1f, 0)), WheelLook, 1.6f);
        Post(id, 851.8f, 800.8f, -90f, "uphill");
        if (done) (_spin, _turnOf) = (0f, .4f);
        PoseWheel();
    }

    private void PoseWheel()
    {
        _boards.Basis = new Basis(Vector3.Up, -Pi / 2f) * new Basis(Vector3.Back, _turnOf);
        _shoe.Position = _wheelAt + Up(Lerp(1.95f, 2.9f, _spin));
    }

    private void TickWheel(float dt)
    {
        // Once around in seven seconds. When its brake has fallen, it runs out.
        _spin = MoveToward(_spin, Did("trail_d5") ? 0f : 1f, dt * .6f);
        _turnOf = PosMod(_turnOf - dt * Tau / 7f * _spin, Tau);
        PoseWheel();
    }

    // ---- D6: the boat that runs uphill --------------------------------------------------------------------------------------
    private Transform3D _slope;
    private Deck _boat, _basket;
    private Node3D _lowScrew, _highScrew, _foam, _brakeCable;
    private float _climb, _draught = .7f, _trouble, _boarded;
    private int _leg;                   // 0 below, 1 to the catch, 2 at the catch, 3 to the top, 4 there, 5 being let down again
    private bool _ridesDown;
    private const float Run = 22f, Rise = 5.4f, Half_ = .47f, Bed = .62f;

    private static bool MillTurns => GameState.Done.Contains(DrownedMill.Story);
    private string LiftMissing() => !MillTurns ? NeedMill : !Did("trail_d4") ? NeedFoam : !Did("trail_d5") ? NeedBrake : "";
    private Vector3 Keel(float t) => new(0, Bed + Rise * t, -Run * t);

    private void UphillBoat()
    {
        const string id = "trail_d6";
        bool done = Did(id);
        // It climbs north, up to the high road. +Z looks down the slope.
        var foot = On(906.6f, 787f);
        var at = _slope = new Transform3D(Basis.Identity, foot);
        float G(float x, float z) => On(foot.X + x, foot.Z + z).Y - foot.Y;
        Paint.At = at;
        Paint.Firm = true;
        for (int i = 0; i <= 11; i++)
        {
            var p = Keel(i / 11f);
            foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .72f, G(s * .72f, p.Z) - .5f, p.Z), new Vector3(s * .72f, p.Y - .18f, p.Z), .1f, .085f, Tar, 7);
            Paint.Beam(new Vector3(-1f, p.Y - .24f, p.Z), new Vector3(1f, p.Y - .24f, p.Z), .16f, .14f, Tar);
        }
        foreach (int s in new[] { -1, 1 }) Paint.Beam(Keel(-.06f) + new Vector3(s * .72f, -.12f, 0), Keel(1.06f) + new Vector3(s * .72f, -.12f, 0), .12f, .12f, Iron);
        // Landings on the right, below, halfway and at the top, with steps down to the grass.
        void Landing(float t, float length)
        {
            var p = Keel(t);
            float y = p.Y + .32f;
            int n = RoundToInt(length / .5f);
            for (int i = 0; i < n; i++) Paint.Block(new Vector3(2.45f, y - .13f, p.Z - length / 2f + (i + .5f) * length / n), new Vector3(2.4f, .13f, length / n - .02f), Plank * Paint.Range(.84f, 1.08f), rough: .004f);
            foreach (float z in new[] { -length / 2f + .2f, length / 2f - .2f }) foreach (float x in new[] { 1.5f, 3.4f }) Paint.Shaft(new Vector3(x, G(x, p.Z + z) - .5f, p.Z + z), new Vector3(x, y - .13f, p.Z + z), .1f, .09f, Tar, 7);
            Steps_(at * new Transform3D(new Basis(Vector3.Up, Pi / 2f), new Vector3(3.63f, y, p.Z)), 1.5f);
            Paint.At = at;
            Paint.Firm = true;
        }
        Landing(0f, 4f);
        Landing(Half_, 5f);
        Landing(1f, 4f);
        Paint.Firm = false;
        // Studs on the rails: four below, two above.
        foreach (var (t, n) in new[] { (.06f, 4), (.2f, 4), (Half_ + .09f, 2), (.8f, 2) })
        {
            var p = Keel(t) + new Vector3(.8f, -.1f, 0);
            for (int i = 0; i < n; i++) Paint.Shaft(p + new Vector3(0, 0, (i - (n - 1) / 2f) * .15f), p + new Vector3(.04f, 0, (i - (n - 1) / 2f) * .15f), .05f, .032f, Gold, 8);
        }
        // The gallows of the basket at the catch, and the tank at the top with its spout to the south, where the salt works lie.
        var mid = Keel(Half_);
        Paint.Shaft(new Vector3(3.5f, G(3.5f, mid.Z - 1.9f) - .5f, mid.Z - 1.9f), new Vector3(3.5f, mid.Y + 3.4f, mid.Z - 1.9f), .12f, .1f, Tar, 8);
        Paint.Beam(new Vector3(3.6f, mid.Y + 3.3f, mid.Z - 1.9f), new Vector3(1.9f, mid.Y + 3.3f, mid.Z - 1.9f), .13f, .14f, Tar);
        var top = Keel(1f);
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(-2.6f + s * .7f, G(-2.6f, top.Z) - .5f, top.Z), new Vector3(-2.6f + s * .7f, top.Y + 1.9f, top.Z), .11f, .1f, Tar, 7);
        Paint.Shaft(new Vector3(-2.6f, top.Y + 1.7f, top.Z), new Vector3(-2.6f, top.Y + 2.8f, top.Z), .95f, 1.05f, Pine, 14);
        foreach (float y in new[] { 1.9f, 2.55f }) Paint.Ring3(new Vector3(-2.6f, top.Y + y, top.Z), Vector3.Up, 1.04f, .035f, Iron, 20);
        // A fish on a ladder, scratched into the post by somebody small.
        Paint.At = at * new Transform3D(new Basis(Vector3.Up, 0f), new Vector3(-1.9f, top.Y + 1.1f, top.Z + .12f));
        Signs.Draw(Paint, "fish", new Vector3(0, .1f, 0), .26f, Bone, Bone);
        Flush("BoatSlope", 320f, false, "wood");

        Mesh Screw(float length) { var paint = new Painter(631); for (int i = 0; i < (int)(length / .16f); i++) { float z = -i * .16f, a = i * .9f; paint.Beam(new Vector3(Cos(a) * .06f, Sin(a) * .06f, z), new Vector3(Cos(a) * .22f, Sin(a) * .22f, z - .05f), .12f, .05f, Bronze, Vector3.Back); } paint.Shaft(Vector3.Zero, new Vector3(0, 0, -length), .06f, .06f, Iron, 8); return paint.Bake(Material); }
        float slant = Atan2(Rise, Run), long_ = new Vector2(Run, Rise).Length();
        _lowScrew = Put(new Node3D { Name = "LowScrew" }, at * new Transform3D(new Basis(Vector3.Right, slant), Keel(.02f) + Up(-.12f)));
        _lowScrew.AddChild(new MeshInstance3D { Mesh = Screw(long_ * (Half_ - .04f)), VisibilityRangeEnd = 160f });
        _highScrew = Put(new Node3D { Name = "HighScrew" }, at * new Transform3D(new Basis(Vector3.Right, slant), Keel(Half_ + .03f) + Up(.12f)));
        _highScrew.AddChild(new MeshInstance3D { Mesh = Screw(long_ * (1f - Half_ - .05f)), VisibilityRangeEnd = 160f });
        // Foam out of the gorge for the upper one, and the cable from the wheel that holds the lower one.
        _foam = Put(Thing("FoamRace", () =>
        {
            Vector3 L(float x, float y, float z) => new(x, y, z);
            for (int i = 0; i < 12; i++)
            {
                Vector3 P(int k) => L(-1.2f - k * .75f, Lerp(mid.Y - .1f, G(-9f, mid.Z) + .5f, k / 12f), mid.Z - 1f);
                foreach (int s in new[] { -1, 1 }) Paint.Beam(P(i) + new Vector3(0, .1f, s * .24f), P(i + 1) + new Vector3(0, .1f, s * .24f), .06f, .24f, Tar);
                Paint.Quad(P(i) + new Vector3(0, .12f, -.2f), P(i) + new Vector3(0, .12f, .2f), P(i + 1) + new Vector3(0, .12f, .2f), P(i + 1) + new Vector3(0, .12f, -.2f), Paint(i % 2 == 0 ? "cfe6ea" : "8fc3cf"), .2f);
                if (i % 4 == 0) Paint.Shaft(P(i) - Up(3f), P(i), .08f, .07f, Tar, 6);
            }
        }, 200f), at);
        _brakeCable = Put(Thing("BrakeCable", () => { var from = at.AffineInverse() * (_wheelAt + new Vector3(2.2f, 1.2f, 0)); for (int i = 0; i < 20; i++) { Vector3 P(int k) { float t = k / 20f; return from.Lerp(Keel(.03f) + new Vector3(-.9f, .1f, 0), t) - Up(6f * t * (1f - t)); } Paint.Shaft(P(i), P(i + 1), .03f, .03f, Tar, 4); } }, 260f), at);

        // The boat: a hull that rides on the rails, with a floor that knows what lies on it.
        _boat = new Deck { Name = "HillBoat", Half = new Vector2(.95f, 1.5f) };
        _boat.AddChild(Thing("Hull", () =>
        {
            Vector3 H(float s, float u, int side) => new(side * 1.05f * Pow(Sin(Pi * Clamp(.12f + .8f * s, 0f, 1f)), .6f) * (.55f + .45f * u), -.55f + u * .95f + .35f * Pow(Abs(2f * s - 1f), 3f), (s - .5f) * 4.2f);
            for (int i = 0; i < 12; i++) foreach (int side in new[] { -1, 1 }) for (int j = 0; j < 4; j++) Paint.Quad(H(i / 12f, j / 4f, side), H((i + 1) / 12f, j / 4f, side), H((i + 1) / 12f, (j + 1) / 4f, side), H(i / 12f, (j + 1) / 4f, side), j == 3 ? Red : j % 2 == 0 ? Pine : Plank);
            for (int i = 0; i < 12; i++) foreach (int side in new[] { -1, 1 }) Paint.Beam(H(i / 12f, 1f, side), H((i + 1) / 12f, 1f, side), .1f, .07f, Lime);
            for (int i = 0; i < 9; i++) Paint.Block(new Vector3(0, -.07f, -1.4f + i * .35f), new Vector3(1.5f, .07f, .33f), Plank * Paint.Range(.85f, 1.1f), rough: .003f);
            Paint.Beam(new Vector3(0, -.62f, -1.6f), new Vector3(0, -.62f, 1.6f), .12f, .2f, Tar);
        }, 260f));
        var frame = Put(new Node3D { Name = "HillBoatFrame" }, at);
        frame.AddChild(_boat);
        _basket = new Deck { Name = "TallyBasket", Half = new Vector2(.55f, .5f) };
        _basket.AddChild(Thing("Basket", () => { for (int i = 0; i < 5; i++) Paint.Block(new Vector3(0, -.07f, -.4f + i * .2f), new Vector3(1.08f, .07f, .18f), Withy_, rough: .003f); foreach (int s in new[] { -1, 1 }) { Paint.Beam(new Vector3(s * .54f, .06f, -.5f), new Vector3(s * .54f, .06f, .5f), .05f, .16f, Withy_); Paint.Beam(new Vector3(-.54f, .06f, s * .5f), new Vector3(.54f, .06f, s * .5f), .05f, .16f, Withy_); foreach (int e in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .52f, .1f, e * .48f), new Vector3(0, 2.3f, 0), .018f, .018f, Rope, 4); } for (int i = 0; i < 2; i++) Paint.Shaft(new Vector3(-.57f, .04f, -.08f + i * .16f), new Vector3(-.61f, .04f, -.08f + i * .16f), .05f, .03f, Gold, 8); }));
        frame.AddChild(_basket);
        if (!done)
            foreach (var (x, z) in new[] { (4.6f, 2.8f), (5.6f, 2.2f) }) Load(Weights.Load.Stone, On(foot.X + x, foot.Z + z) + Up(.06f), at * new Vector3(1f, 0, -11f), 18f);
        else
        {
            (_leg, _climb) = (4, 1f);
            Put(new Cargo { Kind = Weights.Load.Stone, Fixed = true }, at * new Transform3D(Basis.Identity, BasketAt + Up(.02f)));
        }
        var low = Keel(0f) + new Vector3(3.1f, .32f, 1.3f);
        LeverAt("BoatLeverLow", at * new Transform3D(new Basis(Vector3.Up, -Pi / 2f), low), Lang.Key("Let the boat go"), () => Go(1), () => _leg == 0 && !Did(id));
        LeverAt("BoatLeverMid", at * new Transform3D(new Basis(Vector3.Up, -Pi / 2f), mid + new Vector3(3.1f, .32f, 1.9f)), Lang.Key("Let the boat go on"), () => Go(3), () => _leg == 2 && !Did(id));
        Put(new Lever { Name = "BoatLeverBack", Does = Lang.Key("Let the boat down again"), When = () => _leg == 2 && !Did(id), Done = () => _leg = 5 }, at * new Transform3D(new Basis(Vector3.Up, -Pi / 2f), mid + new Vector3(3.1f, .32f, .4f))).Near = 1.2f;
        var look = On(foot.X + 5.4f, foot.Z + .4f);
        Put(new Knob { Name = "LiftLook", Late = true, Star = null, Near = 2f, Does = Lang.Key("Look at it"), Done = () => { string lacks = LiftMissing(); Tell(lacks == "" ? LiftLook : Lang.T(LiftDead, Lang.T(lacks))); } }, new Transform3D(Basis.Identity, look));
        var post = On(foot.X + 6.8f, foot.Z - 1.2f);
        Post(id, post.X, post.Z, 60f, "pans");
        OutfitLift();
        PoseBoat(1f);
    }

    private static readonly Color Withy_ = Paint("8a6b43");
    private Vector3 BasketAt => Keel(Half_) + new Vector3(1.95f, .4f, -1.9f);

    private void OutfitLift()
    {
        if (_foam == null) return;
        _foam.Visible = Did("trail_d4");
        _brakeCable.Visible = Did("trail_d5");
    }

    private void Go(int leg)
    {
        string lacks = LiftMissing();
        if (lacks != "") { Sfx.Play("wheel_spin", _boat.GlobalPosition, -8f, 1.4f); Tell(Lang.T(LiftDead, Lang.T(lacks))); return; }
        int load = _boat.Load;
        int want = leg == 1 ? 4 : 2;
        if (load != want)
        {
            Sfx.Play(load < want ? "wheel_spin" : "stone_slide", _boat.GlobalPosition, -5f, load < want ? 1.6f : .7f);
            _trouble = 1f;
            Tell(load < want ? SpinsFree : leg == 1 ? RunsAground : TooDeep);
            return;
        }
        if (leg == 3 && _basket.Load != 2) { Sfx.Play("coffer_locked", _basket.GlobalPosition, -5f, .8f); Tell(NoCounter); return; }
        _leg = leg;
        Sfx.Play("drum_turn", _boat.GlobalPosition, -2f, .8f);
    }

    /// <summary>How deep it lies: four weights bring the keel onto the low screw, two onto the high one.</summary>
    private float Draught(int load) => load >= 5 ? -.02f : load >= 4 ? .1f : load >= 2 ? .3f : .46f;

    private void PoseBoat(float ease)
    {
        float want = Did("trail_d6") ? .3f : Draught(_boat.Load);
        _draught = Lerp(_draught, want, ease * .4f);
        _boat.MoveTo(Keel(_climb) + Up(_draught + .02f * Sin(_trouble * 30f) * _trouble));
        _basket.MoveTo(BasketAt - Up(_basket.Load > 0 || Did("trail_d6") ? .08f : 0f));
    }

    private void TickBoat(float dt, Vector3 here)
    {
        if (here.DistanceTo(_slope * new Vector3(0, 3f, -11f)) > 60f)
        {
            if (!Did("trail_d6") && _leg != 0) (_leg, _climb) = (0, 0f);
            return;
        }
        _boat.Weigh(dt);
        _basket.Weigh(dt);
        _trouble = MoveToward(_trouble, 0f, dt * 1.2f);
        bool ready = LiftMissing() == "";
        float low = _leg == 1 ? 7f : ready ? 1.6f : 5f, high = _leg == 3 || _ridesDown ? 7f : ready ? 1.6f : 0f;
        _lowScrew.RotateObjectLocal(Vector3.Forward, dt * low);
        _highScrew.RotateObjectLocal(Vector3.Forward, dt * high);
        switch (_leg)
        {
            case 1:
                _climb = MoveToward(_climb, Half_, dt / 9f);
                if (_climb < Half_) break;
                _leg = 2;
                Sfx.Play("stone_lock", _boat.GlobalPosition, 0f, .9f);
                Tell(HalfWay);
                break;
            case 3:
                _climb = MoveToward(_climb, 1f, dt / 9f);
                if (_climb < 1f) break;
                _leg = 4;
                Sfx.Play("stone_stop", _boat.GlobalPosition, 0f, .9f);
                Sfx.Play("splash", _slope * (Keel(1f) + new Vector3(-2.6f, 2.8f, 0)), 0f, .9f);
                foreach (var node in GetTree().GetNodesInGroup(Cargo.Group)) if (node is Cargo cargo && (cargo.On == _boat || cargo.On == _basket)) cargo.RemoveFromGroup(IUsable.Group);
                Solve("trail_d6", _boat.GlobalPosition + Up(1.4f), BoatUp);
                break;
            case 5:
                _climb = MoveToward(_climb, 0f, dt / 6f);
                if (_climb == 0f) _leg = 0;
                break;
            case 4:
                // From now on it carries whoever steps in, up and down.
                _boarded = _boat.Boarded && _climb is 0f or 1f && _boat.Boarded ? _boarded + dt : 0f;
                if (_climb is 0f or 1f && _boarded > .9f) { _ridesDown = _climb >= 1f; _leg = 6; _boarded = 0f; Sfx.Play("drum_turn", _boat.GlobalPosition, -4f, .8f); }
                break;
            case 6:
                _climb = MoveToward(_climb, _ridesDown ? 0f : 1f, dt / 13f);
                if (_climb is not (0f or 1f)) break;
                Sfx.Play("stone_stop", _boat.GlobalPosition, -4f, 1f);
                if (!_boat.Boarded) _leg = 4;
                break;
        }
        PoseBoat(1f - Exp(-8f * dt));
    }
}
