using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>
/// Trail D. When the water rose, the last boat went from roof to roof. Four tickets at the ferry house, the bell of the
/// chapel and the well in the drowned lane say where; a stair of water on the dam and a drum in the gorge drive the lift
/// that hauled the boats up to the salt works.
/// </summary>
public partial class LastBoatAcross : Trail
{
    // [texts]
    private const string Title = "Last Boat Across";
    private const string TicketLook = "Four wooden tickets on a loop of rope. On the front of each is a piece of a row of roofs, on the back a hand. One of them hangs the wrong way round.";
    private const string RowBroken = "The rope runs once around and stops. The line of the roofs is broken somewhere, and the hook finds no hold.";
    private const string HandWaves = "The rope runs once around and stops. Between the roofs a hand is waving.";
    private const string RowWhole = "One roof after the other, without a gap. The hook catches a shutter and pulls it down. On its back somebody has drawn five ridge tiles and marked the third, and behind it hangs the handle of a winch.";
    private const string CorkLook = "A block of cork on a post with a scale, a winch without a handle, and five cords that go up to the ridge of the tower. Around the walls runs the line where the water once stood.";
    private const string CordsSlack = "The cord is slack. Nothing up there moves.";
    private const string WrongCord = "A tile rattles somewhere up there, and that is all.";
    private const string BellRings = "The third tile tips over. A small boat of lead starts to slide along its wire, over one roof after the other, and stops above the house with two chimneys. Far away on the dam water begins to run.";
    private const string WellLook = "A bucket on a rope, and a head that can be turned. On the rim are four pictures of houses. Halfway down an iron ring runs around the wall. There is flour on the handle.";
    private const string OnlyAtRing = "The head only turns while the bucket hangs in the iron ring.";
    private const string BucketDamp = "The bucket comes up damp. There is a little water in it, and a snail.", BucketDust = "The bucket comes up with dust in it, grey and dry.", BucketEmpty = "The bucket comes up empty.";
    private const string BucketFlour = "The bucket goes sideways into a chute and comes back white with flour. In it lie a loaf in a cloth and a sieve of copper. On the mud under it are two rings from jars, and three marks of boots.";
    // [/texts]

    protected override string Name_ => Title;
    protected override string[] Steps => new[] { "trail_d1", "trail_d2", "trail_d3", "trail_d4", "trail_d5", "trail_d6" };
    protected override string Emblem => "loop";
    private static readonly Color Cork = Paint("b98a55"), Sea = Paint("2f7f95"), Weed = Paint("4e6a45"), Copper = Paint("b5673b"), Lead = Paint("7c8791");
    private static readonly string[] Roofs = { "roof1", "roof2", "roof3", "roof4" };

    protected override void Raise()
    {
        Tickets();
        FloatingBell();
        SidewaysWell();
        MinnowGate();
        UnderTheDrawbridge();
        UphillBoat();
    }

    // ---- D1: tickets against the current -----------------------------------------------------------------------------
    private Transform3D _ropeAt;
    private Swapper _tickets;
    private readonly Node3D[] _faces = new Node3D[4];
    private readonly bool[] _backwards = { false, true, false, false };
    private Node3D _wheelA, _wheelB, _shutter, _handle;
    private float _loopRun = -1f;
    private bool _loopRight;

    private void Tickets()
    {
        const string id = "trail_d1";
        bool done = Did(id);
        var at = _ropeAt = Facing(740.6f, 630.2f, 180f);
        Paint.At = at;
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Shaft(new Vector3(s * 2.1f, -.5f, 0), new Vector3(s * 2.1f, 2.5f, 0), .13f, .1f, Tar, 8);
            Paint.Beam(new Vector3(s * 2.1f, .3f, 0), new Vector3(s * 2.75f, -.1f, 0), .1f, .1f, Tar);
        }
        Paint.Firm = false;
        Paint.Beam(new Vector3(-2.4f, 2.45f, 0), new Vector3(2.4f, 2.45f, 0), .12f, .13f, Pine);
        for (int i = 0; i < 12; i++) Paint.Beam(new Vector3(-2.45f + i * .45f, 2.5f, .34f), new Vector3(-2.45f + i * .45f, 2.72f, -.3f), .44f, .05f, Plank * Paint.Range(.85f, 1.1f), Vector3.Right);
        // The rope runs along the front and comes back behind.
        foreach (float z in new[] { .1f, -.14f }) for (int i = 0; i < 12; i++) Paint.Shaft(new Vector3(-1.85f + i * .308f, 1.95f - .05f * Sin(i / 12f * Pi), z), new Vector3(-1.85f + (i + 1) * .308f, 1.95f - .05f * Sin((i + 1) / 12f * Pi), z), .025f, .025f, i % 2 == 0 ? Rope : Hemp, 5);
        // The board behind them says where a row of roofs begins and ends: on the ground.
        Paint.Block(new Vector3(0, .82f, -.3f), new Vector3(3.9f, .14f, .06f), Sea, rough: .004f);
        foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * 1.78f, 1.06f, -.26f), new Vector3(s * 1.6f, 1.06f, -.26f), .06f, .02f, Red, Vector3.Up);
        Flush("TicketRope", 130f, true, "wood");
        foreach (int s in new[] { -1, 1 })
        {
            var wheel = Put(new Node3D { Name = s < 0 ? "RopeWheelA" : "RopeWheelB" }, at * Shift(s * 1.95f, 1.95f, -.02f));
            wheel.AddChild(Thing("Wheel", () => { Paint.Ring3(Vector3.Zero, Vector3.Up, .13f, .03f, Iron, 14); for (int i = 0; i < 3; i++) Paint.Shaft(Radial(i * Pi / 3f) * -.13f, Radial(i * Pi / 3f) * .13f, .018f, .018f, Iron, 5); }));
            if (s < 0) _wheelA = wheel; else _wheelB = wheel;
        }
        for (int i = 0; i < 4; i++)
        {
            int k = i;
            var hang = new Node3D { Name = $"Ticket{i + 1}" };
            hang.AddChild(_faces[i] = Thing("Board", () =>
            {
                Paint.Block(new Vector3(0, -.86f, 0), new Vector3(.78f, .82f, .05f), Lime, rough: .003f);
                Paint.Shaft(new Vector3(0, -.04f, 0), new Vector3(0, .02f, 0), .03f, .03f, Iron, 6);
                Signs.Draw(Paint, Roofs[k], new Vector3(0, -.45f, .03f), .76f, Slate, Red);
                Paint.At = new Transform3D(new Basis(Vector3.Up, Pi), Vector3.Zero);
                Signs.Draw(Paint, k == 1 ? "wave" : "fist", new Vector3(0, -.45f, .03f), .6f, Hemp, Tar);
            }));
            _faces[i].Position = Vector3.Zero;
        }
        _tickets = Put(new Swapper
        {
            Name = "Tickets", Things = _faces.Select(f => f.GetParent<Node3D>()).ToArray(), Holds = done ? new[] { 0, 1, 2, 3 } : new[] { 2, 0, 3, 1 }, Near = 1.3f, Raise = .16f, Reach = new Vector3(0, -1.9f, .85f),
            Places = Enumerable.Range(0, 4).Select(i => Shift(-1.17f + i * .78f, 1.9f, .1f)).ToArray(), When = () => _loopRun < 0f && !Did(id), Sound = "climb_grab",
        }, at);
        Use("TurnTicket", at * Shift(-2.75f, 0, .7f), Lang.Key("Turn the ticket over"), () =>
        {
            int ticket = _tickets.Holds[_tickets.Held];
            _backwards[ticket] = !_backwards[ticket];
            Sfx.Play("page_turn", at * Up(1.8f), -4f, .8f);
        }, () => _tickets.Held >= 0 && _loopRun < 0f && !Did(id), 1.35f).Star = new Vector3(.4f, 1.6f, -.6f);
        var crank = new Handle { Name = "TicketCrank", Does = Lang.Key("Run the rope"), Near = 1.4f, When = () => _tickets.Held < 0 && _loopRun < 0f && !Did(id) };
        crank.Turned += () => (_loopRun, _loopRight) = (0f, _tickets.Holds.SequenceEqual(new[] { 0, 1, 2, 3 }) && !_backwards.Any(b => b));
        Put(crank, at * Shift(2.75f, 0, .55f));
        // The shutter that the hook takes down, and what hangs behind it.
        _shutter = Put(new Node3D { Name = "RoofShutter" }, at * Shift(3.6f, 2f, -.1f));
        _shutter.AddChild(Thing("Leaf", () =>
        {
            Paint.Block(new Vector3(0, -.9f, 0), new Vector3(.8f, .9f, .05f), Teal, rough: .004f);
            for (int i = 0; i < 4; i++) Paint.Block(new Vector3(0, -.82f + i * .2f, .03f), new Vector3(.62f, .06f, .03f), Bone, rough: .002f);
            Paint.At = new Transform3D(new Basis(Vector3.Up, Pi), Vector3.Zero);
            for (int i = 0; i < 5; i++) Paint.Leafless(new Vector3(-.28f + i * .14f, -.5f, .03f), i == 2 ? Red : Bone);
        }));
        Paint.At = at;
        Paint.Firm = true;
        Paint.Shaft(new Vector3(3.6f, -.4f, -.3f), new Vector3(3.6f, 2.3f, -.3f), .09f, .08f, Tar, 7);
        Paint.Firm = false;
        Paint.Block(new Vector3(3.6f, 1.08f, -.2f), new Vector3(.74f, .86f, .04f), Pine, rough: .004f);
        Flush("ShutterPost", 110f);
        _handle = Put(Thing("WinchHandle", () => { Paint.Shaft(new Vector3(-.2f, 0, 0), new Vector3(.16f, 0, 0), .035f, .035f, Bronze, 7); Paint.Shaft(new Vector3(.16f, -.03f, 0), new Vector3(.16f, .2f, 0), .03f, .03f, Bronze, 7); Paint.Shaft(new Vector3(.16f, .2f, -.02f), new Vector3(.16f, .2f, .14f), .04f, .04f, Wood, 7); }), at * Shift(3.6f, 1.5f, -.12f));
        Look("TicketLook", at * Shift(0, 0, 1.7f), TicketLook, 1.7f);
        var post = at * new Vector3(-3.4f, 0, .2f);
        Post(id, post.X, post.Z, 180f, "cork", "well");
        if (done) { _backwards[1] = false; _shutter.Rotation += new Vector3(2.6f, 0, 0); }
        PoseTickets(1f);
    }

    private void PoseTickets(float ease)
    {
        for (int i = 0; i < 4; i++)
        {
            float turn = _backwards[i] ? Pi : 0f;
            // While the rope runs, they swing around and show their backs in turn.
            if (_loopRun >= 0f) turn += SmoothStep(.1f, .9f, _loopRun) * Tau;
            _faces[i].Rotation = new Vector3(0, _loopRun >= 0f ? turn : Lerp(_faces[i].Rotation.Y > 4f ? _faces[i].Rotation.Y - Tau : _faces[i].Rotation.Y, turn, ease), 0);
        }
    }

    private void TickTickets(float dt)
    {
        if (_loopRun >= 0f)
        {
            _loopRun += dt / 2.6f;
            foreach (var wheel in new[] { _wheelA, _wheelB }) wheel.RotateObjectLocal(Vector3.Up, dt * 9f);
            if (_loopRun >= 1f)
            {
                _loopRun = -1f;
                if (_loopRight)
                {
                    CreateTween().TweenProperty(_shutter, "rotation:x", 2.6f, .7f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
                    Sfx.Play("stone_knock", _shutter.GlobalPosition, 0f, 1.2f);
                    Solve("trail_d1", _shutter.GlobalPosition, RowWhole);
                    OutfitChapel();
                }
                else Tell(_backwards.Any(b => b) ? HandWaves : RowBroken);
            }
        }
        PoseTickets(1f - Exp(-9f * dt));
    }

    // ---- D2: the bell that floated ---------------------------------------------------------------------------------------
    private Transform3D _chapelAt;
    private Node3D _cork, _winchHandle, _tile, _leadBoat;
    private readonly Cord[] _bellCords = new Cord[5];
    private int _rise;
    private float _tug, _boatRun;
    private int _tugged = -1;
    private const int OldLevel = 6;
    /// <summary>One notch of the scale. The sixth is where the lake stood when it was full.</summary>
    private const float Notch = .7f;
    private static Vector3 CordAt(int i) => new(-.95f + i * .42f, 2.05f, 3.1f);

    private void FloatingBell()
    {
        const string id = "trail_d2";
        bool done = Did(id);
        // In front of the tower. +Z looks to the road, that is north; the walls end at 2.2.
        var at = _chapelAt = new Transform3D(new Basis(Vector3.Up, Pi), new Vector3(794f, 7.8f, 609f));
        Paint.At = at;
        // The line of the old water all around the tower, five metres over the ground of the lane.
        for (int k = 0; k < 4; k++)
        {
            Paint.At = at * new Transform3D(new Basis(Vector3.Up, k * Pi / 2f), Vector3.Zero);
            for (int i = 0; i < 9; i++) Paint.Block(new Vector3(-2.05f + i * .51f, 4.17f + .02f * Sin(i * 2.1f), 2.24f), new Vector3(.5f, .06f, .03f), Bone, rough: .008f);
        }
        Paint.At = at;
        Paint.Firm = true;
        Paint.Shaft(new Vector3(3.2f, -.6f, 3.2f), new Vector3(3.2f, 6.1f, 3.2f), .16f, .12f, Weed, 8);
        // The beam over the cords, on two posts beside the way to the door.
        foreach (float x in new[] { -2.9f, 1.3f }) Paint.Shaft(new Vector3(x, -.6f, 3.1f), new Vector3(x, 2.75f, 3.1f), .1f, .08f, Weed, 7);
        Paint.Beam(new Vector3(-3.1f, 2.7f, 3.1f), new Vector3(1.5f, 2.7f, 3.1f), .13f, .13f, Tar);
        Paint.Firm = false;
        for (int i = 0; i < 8; i++)
        {
            float y = .15f + i * Notch;
            Paint.Block(new Vector3(3.38f, y, 3.2f), new Vector3(.26f, .05f, .05f), i % 2 == 0 ? Chalk : Red, rough: .002f);
            // Up to the old mark the cork has polished the wood.
            if (i < OldLevel) Paint.Block(new Vector3(3.2f, y, 3.345f), new Vector3(.09f, Notch, .02f), Lime * .8f, rough: .002f);
        }
        Paint.Block(new Vector3(3.2f, .3f, 3.5f), new Vector3(.36f, .3f, .3f), Iron, rough: .004f);
        Paint.Shaft(new Vector3(3.0f, .75f, 3.5f), new Vector3(3.4f, .75f, 3.5f), .12f, .12f, Rope, 9);
        // Five little ridge tiles on the beam: one for each cord. And a wire with four roofs above the door.
        for (int i = 0; i < 5; i++) if (i != 2) Paint.Leafless(CordAt(i) + new Vector3(0, .86f, 0), Slate);
        for (int i = 0; i < 4; i++) Signs.Draw(Paint, Roofs[i], new Vector3(-1.32f + i * .88f, 3.15f, 2.3f), .88f, Slate * 1.2f, Red, false, .05f);
        Paint.Shaft(new Vector3(-1.9f, 3.92f, 2.42f), new Vector3(1.9f, 3.86f, 2.42f), .012f, .012f, Bone, 4);
        Flush("FloatingBell", 170f, false);
        _cork = Put(Thing("Cork", () => { Paint.Block(new Vector3(0, -.15f, 0), new Vector3(.62f, .3f, .5f), Cork, rough: .02f); for (int i = 0; i < 7; i++) Paint.Boulder(new Vector3(-.24f + i * .08f, .02f * (i % 3), .24f), .04f, Cork * .6f, 1f, 0f, 2, 5); }, 160f), at);
        _winchHandle = Put(Thing("Handle", () => { Paint.Shaft(new Vector3(.2f, 0, 0), new Vector3(.36f, 0, 0), .03f, .03f, Bronze, 7); Paint.Shaft(new Vector3(.36f, 0, 0), new Vector3(.36f, .22f, 0), .028f, .028f, Bronze, 7); Paint.Shaft(new Vector3(.36f, .22f, 0), new Vector3(.52f, .22f, 0), .038f, .038f, Wood, 7); }), at * Shift(3.2f, .75f, 3.5f));
        _tile = Put(Thing("ThirdTile", () => Paint.Leafless(Vector3.Zero, Red)), at * new Transform3D(Basis.Identity, CordAt(2) + new Vector3(0, .86f, 0)));
        _leadBoat = Put(Thing("LeadBoat", () => { Paint.Beam(new Vector3(-.17f, 0, 0), new Vector3(.17f, 0, 0), .1f, .09f, Lead, Vector3.Back); Paint.Shaft(new Vector3(0, 0, 0), new Vector3(0, .22f, 0), .012f, .01f, Lead, 5); Paint.Tri(new Vector3(.01f, .2f, 0), new Vector3(.01f, .07f, 0), new Vector3(.13f, .07f, 0), Lime); }), at);
        for (int i = 0; i < 5; i++)
        {
            int k = i;
            _bellCords[i] = Put(new Cord(i == 2 ? Rope : Hemp, .018f), at);
            Use($"BellCord{i + 1}", at * new Transform3D(Basis.Identity, CordAt(i) with { Y = 0f } + new Vector3(0, 0, .75f)), Lang.Key("Pull the cord"), () => Tug(k), () => Did("trail_d1") && Dry && _tug <= 0f && !Did(id), 1.25f).Star = new Vector3(0, 1.55f, -.5f);
        }
        Use("CorkWinch", at * Shift(3.2f, 0, 4.35f), Lang.Key("Turn the winch"), () => { _rise = (_rise + 1) % 8; Sfx.Play("drum_turn", at * new Vector3(3.2f, 1f, 3.4f), -8f, 1.4f); }, () => Did("trail_d1") && Dry && !Did(id), 1.5f).Star = new Vector3(0, 1.3f, -.7f);
        Put(new Knob { Name = "CorkLook", Late = true, Star = null, Near = 2.7f, Does = Lang.Key("Look at it"), When = () => Dry, Done = () => Tell(CorkLook) }, at * Shift(.9f, 0, 4.9f));
        PostAt(id, at * new Transform3D(Basis.Identity, new Vector3(4.6f, 0, 3.6f)), "chimneys", "stair");
        if (done) (_rise, _boatRun) = (OldLevel, 1f);
        OutfitChapel();
        PoseBell(1f);
    }

    /// <summary>The lake has fallen, and the lane lies in the air.</summary>
    private bool Dry => Under(_chapelAt.Origin + Up(.3f)) < 0f;
    private void OutfitChapel()
    {
        if (_winchHandle != null) _winchHandle.Visible = Did("trail_d1");
        if (_handle != null) _handle.Visible = !Did("trail_d1");
    }

    private void Tug(int i)
    {
        (_tugged, _tug) = (i, 1f);
        if (_rise != OldLevel) { Sfx.Play("climb_grab", _bellCords[i].GlobalPosition, -6f, .8f); Tell(CordsSlack); return; }
        if (i != 2) { Sfx.Play("stone_knock", _chapelAt * CordAt(i) + Up(.9f), -4f, 1.9f); Tell(WrongCord); return; }
        Sfx.Play("bell_dusk", _chapelAt * Up(7.8f), 2f, 1.2f);
        CreateTween().TweenMethod(Callable.From<float>(t => _boatRun = t), 0f, 1f, 3.4f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
        Solve("trail_d2", _chapelAt * new Vector3(0, 3.6f, 2.8f), BellRings);
        OutfitDam();
    }

    private void PoseBell(float ease)
    {
        var cork = _chapelAt.AffineInverse() * _cork.Position;
        _cork.Position = _chapelAt * new Vector3(3.2f, Lerp(cork.Y, .15f + _rise * Notch, ease * .5f), 3.52f);
        bool taut = _rise == OldLevel;
        for (int i = 0; i < 5; i++)
        {
            float pull = i == _tugged ? .14f * Sin(_tug * Pi) : 0f, sag = taut ? 0f : .16f;
            var top = CordAt(i) + new Vector3(0, .62f, 0);
            _bellCords[i].Span(top, CordAt(i) + new Vector3(sag * (i % 2 == 0 ? 1f : -1f), -.95f - pull - sag * .3f, sag));
        }
        bool tipped = Did("trail_d2");
        _tile.Basis = _chapelAt.Basis * new Basis(Vector3.Back, Lerp((_chapelAt.Basis.Inverse() * _tile.Basis).GetEuler().Z, tipped ? 1.3f : 0f, ease));
        // Over the roofs, and to a stop at the third.
        float x = Lerp(-1.85f, .46f, _boatRun);
        _leadBoat.Transform = _chapelAt * Shift(x, 3.86f, 2.42f);
    }

    // ---- D3: the well went sideways ------------------------------------------------------------------------------------------
    private Transform3D _wellAt;
    private Node3D _head, _bucket, _flour;
    private Cord _wellRope;
    private int _deep, _heading = 1;
    private bool _hauling;
    private float _bucketY = 1.25f;
    /// <summary>What stands on the rim, by quarters: the way each picture looks is the way to that house.</summary>
    private static readonly string[] Houses = { "fish", "chimneys", "millstone", "keel" };
    private static readonly Vector2[] HouseAt = { new(772f, 573f), new(815f, 577f), new(823f, 609f), new(774f, 602f) };
    private const int Miller = 2, Ring_ = 2;

    private float HeadingTo(int i) { var d = HouseAt[i] - new Vector2(804f, 600f); return Atan2(-d.Y, d.X); }

    private void SidewaysWell()
    {
        const string id = "trail_d3";
        bool done = Did(id);
        var at = _wellAt = new Transform3D(Basis.Identity, On(804f, 600f));
        Paint.At = at;
        // An iron ring halfway down, and four plates on the rim that look at four houses.
        Paint.Ring3(Up(-1.1f), Vector3.Up, .82f, .04f, Iron, 22);
        for (int i = 0; i < 4; i++)
        {
            float a = HeadingTo(i);
            Paint.At = at * new Transform3D(new Basis(Vector3.Up, a + Pi / 2f), Up(1.02f) + new Vector3(Cos(a), 0, -Sin(a)) * 1.28f);
            Paint.Block(new Vector3(0, -.26f, 0), new Vector3(.44f, .44f, .05f), Lime, rough: .003f);
            foreach (int f in new[] { 0, 1 }) { var keep = Paint.At; Paint.At *= new Transform3D(new Basis(Vector3.Up, f * Pi), new Vector3(0, 0, 0)); Signs.Draw(Paint, Houses[i], new Vector3(0, -.04f, .03f), .36f, Tar, Red); Paint.At = keep; }
            // The same picture on a board in front of the house itself.
            var house = HouseAt[i];
            var toWell = new Vector2(804f, 600f) - house;
            var spot = house + toWell.Normalized() * (i == 3 ? 5.2f : 5.6f);
            Paint.At = new Transform3D(new Basis(Vector3.Up, Atan2(toWell.X, toWell.Y)), On(spot.X, spot.Y));
            Paint.Firm = true;
            Paint.Shaft(Up(-.5f), Up(1.7f), .08f, .07f, Weed, 7);
            Paint.Firm = false;
            Paint.Block(new Vector3(0, 1.3f, .1f), new Vector3(.8f, .74f, .06f), Lime, rough: .006f);
            Signs.Draw(Paint, Houses[i], new Vector3(0, 1.67f, .14f), .62f, Tar, Red);
        }
        Flush("WellPlates", 160f);
        _head = Put(new Node3D { Name = "WellHead" }, at * Shift(0, 2.36f, 0));
        _head.AddChild(Thing("Head", () => { Paint.Shaft(Up(-.12f), Up(.1f), .16f, .14f, Iron, 10); Paint.Beam(new Vector3(-.35f, 0, 0), new Vector3(1.05f, 0, 0), .12f, .1f, Tar); Paint.Tri(new Vector3(1.3f, 0, 0), new Vector3(1.02f, .02f, -.16f), new Vector3(1.02f, .02f, .16f), Red); Paint.Shaft(new Vector3(.0f, -.02f, -.16f), new Vector3(0, -.02f, .16f), .1f, .1f, Bronze, 10); }));
        _bucket = Put(Thing("Bucket", () => { Paint.Shaft(Up(-.34f), Vector3.Zero, .17f, .23f, Pine, 11); Paint.Ring3(Up(-.02f), Vector3.Up, .23f, .02f, Iron, 14); for (int i = 0; i < 8; i++) { float a = Pi * i / 8f, b = Pi * (i + 1) / 8f; Paint.Shaft(new Vector3(Cos(a) * .22f, Sin(a) * .24f, 0), new Vector3(Cos(b) * .22f, Sin(b) * .24f, 0), .012f, .012f, Iron, 4); } }), at);
        _flour = Thing("Flour", () => { Paint.Boulder(Up(-.05f), .19f, Flour, .5f, 0f, 3, 9); Paint.Shaft(new Vector3(.02f, .02f, 0), new Vector3(.06f, .06f, 0), .15f, .15f, Copper, 12); });
        _bucket.AddChild(_flour);
        _flour.Visible = done;
        _wellRope = Put(new Cord(Rope, .02f), at);
        bool Works() => WellDry && !_hauling && !Did(id);
        Use("LowerBucket", at * Shift(-1.1f, 0, 1.75f), Lang.Key("Lower the bucket"), () => { if (_deep < 3) { _deep++; Sfx.Play("drum_turn", at.Origin + Up(1.6f), -8f, 1.5f); if (_deep == Ring_) Sfx.Play("stone_lock", at.Origin, -8f, 1.7f); } }, () => Works() && _deep < 3, 1.45f).Star = new Vector3(.5f, 1.5f, -.9f);
        Use("TurnHead", at * Shift(1.1f, 0, 1.75f), Lang.Key("Turn the head of the well"), () =>
        {
            if (_deep != Ring_) { Sfx.Play("coffer_locked", at.Origin + Up(2f), -6f, 1.2f); Tell(OnlyAtRing); return; }
            _heading = (_heading + 1) % 4;
            Sfx.Play("vane_turn", at.Origin + Up(2.2f), -8f, 1f);
        }, () => Works(), 1.45f).Star = new Vector3(-.5f, 1.9f, -.9f);
        Use("HaulBucket", at * Shift(0, 0, 2f), Lang.Key("Haul the bucket up"), Haul, () => Works() && _deep == 3, 1.3f).Star = new Vector3(0, 1.4f, -1f);
        Put(new Knob { Name = "WellLook", Late = true, Star = null, Near = 2.4f, Does = Lang.Key("Look at it"), When = () => WellDry, Done = () => Tell(WellLook) }, at * Shift(0, 0, 2.4f));
        Post(id, 806.8f, 601.8f, 30f, "stair");
        if (done) _heading = Miller;
        PoseWell(1f);
    }

    private bool WellDry => Under(_wellAt.Origin + Up(.3f)) < 0f;

    private void Haul()
    {
        _hauling = true;
        bool right = _heading == Miller;
        Sfx.Play("drum_turn", _wellAt.Origin + Up(1.6f), -6f, 1.1f);
        var tween = CreateTween();
        if (right)
        {
            // Sideways, into the chute: something falls, and the rope jerks.
            tween.TweenInterval(.5f);
            tween.TweenCallback(Callable.From(() => { Sfx.Play("stone_slide", _wellAt.Origin - Up(1.5f), -2f, .8f); Fx.Dust(this, _wellAt.Origin + Up(.6f), 1f); _flour.Visible = true; }));
            tween.TweenInterval(.7f);
        }
        tween.TweenCallback(Callable.From(() => { _deep = 0; }));
        tween.TweenInterval(1.4f);
        tween.TweenCallback(Callable.From(() =>
        {
            _hauling = false;
            if (!right) { Tell(_heading switch { 0 => BucketDamp, 1 => BucketDust, _ => BucketEmpty }); return; }
            Solve("trail_d3", _wellAt.Origin + Up(1.6f), BucketFlour);
            Gift("trail_d3", "bread", _wellAt * new Vector3(-.35f, .78f, .98f));
            OutfitDam();
        }));
    }

    private void PoseWell(float ease)
    {
        _head.Basis = new Basis(Vector3.Up, LerpAngle(_head.Basis.GetEuler().Y, HeadingTo(_heading), ease));
        _bucketY = Lerp(_bucketY, _deep switch { 0 => 1.55f, 1 => .2f, 2 => -1.0f, _ => -2.2f }, ease * .5f);
        bool side = _deep == 3 && _heading == Miller;
        var hang = _head.Basis * new Vector3(0, 0, 0);
        _bucket.Position = _wellAt * (new Vector3(0, _bucketY, 0) + hang + (side ? _head.Basis.X * .45f * SmoothStep(-1.2f, -2.1f, _bucketY) : Vector3.Zero));
        _wellRope.Span(Up(2.3f), _wellAt.AffineInverse() * _bucket.Position + Up(.22f));
    }

    protected override void Heard(string id)
    {
        if (id == "trail_d1") OutfitChapel();
        if (id is "trail_d2" or "trail_d3") OutfitDam();
        if (id is "trail_d4" or "trail_d5") OutfitLift();
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta, ease = 1f - Exp(-8f * dt);
        if (Hero is not { } hero) return;
        var here = hero.GlobalPosition;
        TickLoads(dt);
        _tug = MoveToward(_tug, 0f, dt * 1.6f);
        if (here.DistanceTo(_ropeAt.Origin) < 40f) TickTickets(dt);
        if (here.DistanceTo(_chapelAt.Origin) < 60f) { PoseBell(ease); PoseWell(ease); }
        if (here.DistanceTo(_damAt.Origin) < 50f) PosePools(ease, dt);
        if (here.DistanceTo(_wheelAt) < 60f) TickWheel(dt);
        TickBoat(dt, here);
    }
}

/// <summary>A small thing several puzzles of this trail need.</summary>
internal static class RidgeTile
{
    /// <summary>A ridge tile, seen from the front: a bent slate with a lip.</summary>
    public static void Leafless(this Painter paint, Vector3 at, Color col)
    {
        for (int i = 0; i < 5; i++)
        {
            float a = Pi * i / 5f, b = Pi * (i + 1) / 5f;
            paint.Beam(at + new Vector3(Cos(a) * .055f, Sin(a) * .06f, 0), at + new Vector3(Cos(b) * .055f, Sin(b) * .06f, 0), .06f, .02f, col, Vector3.Back);
        }
    }
}
