using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>Trail J: the places where two trails meet, and the long table in the meadow.</summary>
public partial class LongWayHome : Trail
{
    // [texts]
    private const string Title = "The Long Way Home";
    private const string ParcelLook = "A bag of letters, blown flat against the wrong side of the grille. In front of it a loop of rope lies in the grass, and its line leads to a forked peg.";
    private const string NoDrum = "A cart with an empty axle. A wire comes in over the road and ends right above it.";
    private const string NoLine = "The drum turns, and nothing hangs on it. High above, the wind goes through an empty hook.";
    private const string RunsOver = "The line runs over your head and off the drum again. The loop stays where it is.";
    private const string LoopUp = "The line goes tight under the peg, and the loop rises in front of the grille.";
    private const string LoopDown = "The line goes slack, and the loop sinks back into the grass.";
    private const string BagFree = "The loop swings, and the bag comes clear over the grille. Now it hangs in the loop and waits for a lift.";
    private const string BagSinks = "The bag sinks into the grass together with the loop. This way it does not get up to the cart.";
    private const string Delivered = "High over the peg the bag comes up to the cart. In one letter there is a drawing: a long bench, a loaf at one end of it, a mitten at the other.";
    // [/texts]

    protected override string Name_ => Title;
    protected override string[] Steps => new[] { "trail_j1", "trail_j2", "trail_j3", "trail_j4", "trail_j5" };
    protected override string Emblem => "hands";

    protected override void Raise()
    {
        ParcelForTheOtherSide();
        LastToCross();
        MessageInTheSalt();
        WarmEndOfTheWire();
        ExtraPlace();
    }

    /// <summary>Where the wire from the toll house ends: on the ground below the drum.</summary>
    internal static Vector3 DrumPlace(Land land) => land.On(371f, 661.6f);

    // ---- J1: cart and kite under the cliffs ------------------------------------------------------------------------
    private Vector3 _top, _bottom, _peg, _loopHigh, _loopLow;
    private AnimatableBody3D _cart;
    private Node3D _drum, _reel, _kite, _loop, _bag, _letter;
    private Cord _toPeg, _toLoop, _toKite, _bagRope;
    private Updraft _lift;
    private float _way, _goal, _raised, _time, _bagLift;
    private bool _over, _free, _carried, _tight;

    private bool Both => _drum.Visible && Did("trail_b6");

    private void ParcelForTheOtherSide()
    {
        const string id = "trail_j1";
        bool done = Did(id);
        _top = On(371f, 661.6f) + Up(.34f);
        _bottom = On(371f, 646f) + Up(.34f);
        _peg = On(367.4f, 658.6f);
        var grille = On(363.6f, 648f);
        _loopLow = On(363.6f, 650f) + Up(.12f);
        _loopHigh = On(363.6f, 650f) + Up(7.1f);

        // The track, from the end of the wire down along the foot of the cliff.
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        for (int i = 0; i < 13; i++)
        {
            var p = _top.Lerp(_bottom, (i - .5f) / 11f) - Up(.34f);
            Paint.Block(p + Up(-.3f), new Vector3(1.9f, .36f, .34f), Tar * Paint.Range(.9f, 1.2f), rough: .01f);
        }
        Paint.Block(On(371f, 663.6f) - Up(.3f), new Vector3(1.5f, .95f, .35f), Grey, rough: .02f);
        Paint.Block(On(371f, 644f) - Up(.3f), new Vector3(1.5f, .95f, .35f), Grey, rough: .02f);
        Paint.Firm = false;
        foreach (int s in new[] { -1, 1 }) Paint.Beam(_top.Lerp(_bottom, -.07f) + new Vector3(s * .5f, -.24f, 0), _top.Lerp(_bottom, 1.07f) + new Vector3(s * .5f, -.24f, 0), .09f, .1f, Iron);
        // The last post of the wire, with a hook over the cart.
        Paint.Firm = true;
        Paint.Shaft(On(373.2f, 661.6f) - Up(.5f), On(373.2f, 661.6f) + Up(4.6f), .15f, .12f, Tar, 8);
        // The peg with its two grooves: one at the ground, one overhead. Its head is a fork.
        Paint.Shaft(_peg - Up(.5f), _peg + Up(4.3f), .17f, .13f, Tar, 9);
        Paint.Firm = false;
        Paint.Beam(On(373.2f, 661.6f) + Up(4.45f), DrumPlace(Land) + new Vector3(-.3f, 4.25f, 0), .13f, .15f, Tar);
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(_peg + Up(4.2f), _peg + new Vector3(s * .24f, 4.75f, s * .12f), .06f, .045f, Tar, 6);
        foreach (float y in new[] { .42f, 4.3f })
        {
            Paint.Shaft(_peg + Up(y - .12f), _peg + Up(y - .05f), .24f, .24f, Bronze, 12);
            Paint.Shaft(_peg + Up(y + .05f), _peg + Up(y + .12f), .24f, .24f, Bronze, 12);
        }
        Flush("ParcelTrack", 260f, false, "wood");

        // The grille in its frame of stone. The bag hangs on the far side.
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) Paint.Block(grille + new Vector3(s * 2.4f, -.5f, 0), new Vector3(.8f, 6.2f, .8f), Grey, taper: .08f, rough: .03f);
        Paint.Block(grille + Up(-.4f), new Vector3(4.6f, .7f, .7f), Grey, rough: .03f);
        for (int i = 0; i < 9; i++) Paint.Shaft(grille + new Vector3(-1.8f + i * .45f, .2f, 0), grille + new Vector3(-1.8f + i * .45f, 5.1f, 0), .035f, .035f, Iron, 6);
        for (int i = 0; i < 3; i++) Paint.Beam(grille + new Vector3(-2.1f, .9f + i * 1.9f, 0), grille + new Vector3(2.1f, .9f + i * 1.9f, 0), .07f, .07f, Iron);
        Paint.Firm = false;
        for (int i = 0; i < 9; i++) Paint.Shaft(grille + new Vector3(-1.8f + i * .45f, 5.1f, 0), grille + new Vector3(-1.8f + i * .45f, 5.4f, 0), .05f, 0f, Iron, 5);
        Flush("ParcelGrille", 220f, false);

        // The ramp for the leap: planks up its back, a floor, and the wing at its edge.
        const float high = 8.3f;
        var foot = On(363.8f, 663f);
        float floor = foot.Y + high;
        Paint.Firm = true;
        for (int i = 0; i < 8; i++) Paint.Block(new Vector3(foot.X - 1.4f + i * .4f, foot.Y - .6f, foot.Z + 1.32f + .012f * (i % 2)), new Vector3(.42f, high + .6f, .16f), (i % 2 == 0 ? Pine : Plank) * Paint.Range(.85f, 1.06f), rough: .003f);
        Flush("RampBack", 260f, true, "wood");
        Paint.Firm = true;
        for (int i = 0; i < 7; i++) Paint.Block(new Vector3(foot.X, floor - .14f, foot.Z + 1.02f - i * .47f), new Vector3(3.2f, .14f, .45f), Plank * Paint.Range(.84f, 1.08f), rough: .004f);
        foreach (int s in new[] { -1, 1 })
            foreach (float z in new[] { 1.1f, -1.7f })
            {
                var p = On(foot.X + s * 1.45f, foot.Z + z);
                Paint.Shaft(p - Up(.6f), new Vector3(p.X, floor - .14f, p.Z), .15f, .12f, Tar, 8);
            }
        foreach (int s in new[] { -1, 1 })
            for (int i = 0; i < 2; i++) Paint.Beam(new Vector3(foot.X + s * 1.45f, foot.Y + .4f + i * 3.8f, foot.Z + 1.1f), new Vector3(foot.X + s * 1.45f, foot.Y + 4.1f + i * 3.8f, foot.Z - 1.7f), .1f, .11f, Pine);
        Paint.Firm = false;
        foreach (int s in new[] { -1, 1 }) Paint.Tri(new Vector3(foot.X + s * .1f, floor + .012f, foot.Z - 1.9f), new Vector3(foot.X + s * .9f, floor + .012f, foot.Z - .7f), new Vector3(foot.X + s * .1f, floor + .012f, foot.Z - .9f), s > 0 ? Teal : Gold);
        Flush("RampFloor", 260f, false, "wood");

        // The cart, and what comes onto its axle.
        for (int i = 0; i < 6; i++) Paint.Block(new Vector3(0, -.04f, -1f + i * .4f), new Vector3(1.3f, .09f, .38f), Plank * Paint.Range(.85f, 1.1f), rough: .003f);
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -.06f, 0), new Vector3(1.4f, .14f, 2.3f), Pine, rough: .004f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * .62f, .08f, 0), new Vector3(.12f, .62f, .3f), Tar, rough: .004f);
        Paint.Firm = false;
        foreach (int i in new[] { -1, 1 })
            foreach (int s in new[] { -1, 1 }) Paint.Ring3(new Vector3(s * .56f, -.04f, i * .75f), Vector3.Right, .2f, .035f, Iron, 14);
        _cart = Loose("ParcelCart", new Transform3D(Basis.Identity, _top), 220f, "wood");
        _reel = new Node3D { Name = "Axle", Position = Up(.62f) };
        _cart.AddChild(_reel);
        _reel.AddChild(Thing("Reel", () =>
        {
            foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .42f, 0, 0), new Vector3(s * .47f, 0, 0), .44f, .44f, Iron, 16);
            Paint.Shaft(new Vector3(-.6f, 0, 0), new Vector3(.6f, 0, 0), .06f, .06f, Bronze, 8);
            for (int i = 0; i < 9; i++) Paint.Shaft(new Vector3(-.42f + i * .093f, 0, 0), new Vector3(-.42f + (i + .9f) * .093f, 0, 0), .31f, .3f, i % 2 == 0 ? Rope : Red, 14);
        }, 220f));
        _drum = _reel;

        _loop = Put(new Node3D { Name = "Loop" }, new Transform3D(Basis.Identity, _loopLow));
        _loop.AddChild(Thing("Ring", () =>
        {
            for (int i = 0; i < 24; i++)
            {
                float a = i * Tau / 24f, b = a + Tau / 24f;
                Paint.Shaft(new Vector3(Cos(a), Sin(a), 0) * 1.55f, new Vector3(Cos(b), Sin(b), 0) * 1.55f, .06f, .06f, i % 2 == 0 ? Red : Chalk, 6);
            }
        }, 260f));
        _bag = Put(Thing("ParcelBag", () =>
        {
            Paint.Boulder(Up(-.45f), .42f, Lime, 1.15f, 0f, 4, 9);
            Paint.Shaft(Up(-.12f), Up(.06f), .13f, .18f, Rope, 8);
            foreach (int s in new[] { -1, 1 })
            {
                Paint.At = new Transform3D(new Basis(Vector3.Up, s > 0 ? 0f : Pi), new Vector3(0, -.42f, s * .4f));
                Signs.Draw(Paint, "hands", Vector3.Zero, .34f, Red, Tar);
            }
        }, 260f), new Transform3D(Basis.Identity, BagStuck));
        _kite = Put(Thing("HookKite", () => LettersOnTheWind.Sail(Paint), 420f), new Transform3D(Basis.Identity, _loopHigh + Up(9f)));
        (_toPeg, _toLoop, _toKite, _bagRope) = (Put(new Cord(Red, .025f), Transform3D.Identity), Put(new Cord(Red, .025f), Transform3D.Identity), Put(new Cord(Lime, .014f), Transform3D.Identity), Put(new Cord(Rope, .02f), Transform3D.Identity));

        // What the letter shows: who sat at the ends of the bench.
        var board = On(369f, 665.2f);
        Paint.At = new Transform3D(new Basis(Vector3.Up, Pi), board);
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .72f, -.4f, 0), new Vector3(s * .72f, 1.75f, 0), .06f, .05f, Tar, 6);
        Paint.Firm = false;
        Paint.Block(new Vector3(0, .75f, 0), new Vector3(1.6f, .95f, .06f), Pine, rough: .004f);
        Flush("LetterBoard", 90f);
        _letter = Put(Thing("Letter", () =>
        {
            Paint.Block(new Vector3(0, .82f, .035f), new Vector3(1.4f, .8f, .012f), Bone, rough: .003f);
            Paint.Beam(new Vector3(-.58f, 1.08f, .05f), new Vector3(.58f, 1.08f, .05f), .06f, .012f, Tar, Vector3.Up);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * .5f, 1.06f, .05f), new Vector3(s * .5f, .9f, .05f), .05f, .012f, Tar, Vector3.Right);
            Signs.Draw(Paint, "loaf", new Vector3(-.46f, 1.28f, .05f), .27f, Bronze, Tar);
            Signs.Draw(Paint, "mitten", new Vector3(.46f, 1.28f, .05f), .27f, Red, Tar);
            foreach (int s in new[] { -1, 1 }) Paint.Ring3(new Vector3(s * .15f, 1.24f, .05f), Vector3.Back, .08f, .008f, Tar, 12);
        }, 90f), new Transform3D(new Basis(Vector3.Up, Pi), board));

        var crank = On(369.1f, 660.9f);
        Put(new Lever { Name = "CartLeverTop", Says = Order, Done = SendCart, When = Rests }, new Transform3D(new Basis(Vector3.Up, -Pi / 2f), crank));
        crank = On(369.1f, 646.4f);
        Put(new Lever { Name = "CartLeverLow", Says = Order, Done = SendCart, When = Rests }, new Transform3D(new Basis(Vector3.Up, -Pi / 2f), crank));
        var peg = Put(new Lever { Name = "PegLever", Says = () => _over ? Lang.Key("Lay the line under the peg") : Lang.Key("Lay the line over the peg"), Done = () => { _over = !_over; Sfx.Play("rope_brake", _peg + Up(2f), -8f, 1.4f); }, When = () => Rests() && Both }, new Transform3D(new Basis(Vector3.Up, -2.2f), On(366f, 659.6f)));
        peg.Near = 1.5f;
        Look("ParcelLook", new Transform3D(Basis.Identity, On(363.6f, 652.4f)), ParcelLook, 2f);
        Post(id, 374.6f, 665.4f, 60f, "table");
        if (done) (_over, _free, _carried) = (true, true, true);
        Outfit();
        Pose(1f);
    }

    private Vector3 BagStuck => On(363.6f, 648f) + new Vector3(.5f, 3.4f, -.42f);
    private bool Rests() => _way == _goal && !Did("trail_j1");
    private string Order() => _goal > .5f ? Lang.Key("Wind the cart up again") : Lang.Key("Let the cart roll down");

    /// <summary>What other places have sent here.</summary>
    private void Outfit()
    {
        _drum.Visible = Did("trail_a6") && !_onTheWire;
        bool line = Did("trail_b6");
        (_kite.Visible, _letter.Visible) = (line, Did("trail_j1"));
        if (Did("trail_j1") && _lift == null)
        {
            // Where the kite stands in the wind, the air climbs up the cliff.
            _lift = Put(new Updraft { Name = "CliffWind", Radius = 2.6f, Height = 34f, Speed = 8f, Gather = 4f }, new Transform3D(Basis.Identity, On(359f, 651f)));
        }
    }

    private bool _onTheWire;
    protected override void Heard(string id)
    {
        if (id == "trail_a6") _onTheWire = true;
        Outfit();
        OutfitFarm();
        OutfitPans();
        OutfitTable();
    }

    internal void DrumArrives()
    {
        _onTheWire = false;
        Outfit();
        Sfx.Play("stone_lock", _top, 0f, .8f);
        VaultKit.Shatter(this, _top + Up(1f), new Color("ffd572"), 12, 3f, true);
    }

    private void SendCart()
    {
        if (!Both)
        {
            Sfx.Play("stone_stop", _cart.Position, -6f, 1.1f);
            Tell(_drum.Visible ? NoLine : NoDrum);
            if (!_drum.Visible) return;
        }
        _goal = _goal > .5f ? 0f : 1f;
        Sfx.Play("wheel_spin", _cart.Position, -5f, .8f);
        if (!Both) return;
        if (_goal > .5f && !_over) _tight = true;
        else if (_goal > .5f) Tell(RunsOver);
        else if (_free && _over && _tight) _carried = true;
    }

    private void Arrived()
    {
        Sfx.Play("stone_stop", _cart.Position, -4f, 1f);
        if (_goal > .5f && _tight && _raised < 1f) Tell(LoopUp);
        if (_goal > .5f) return;
        if (_carried)
        {
            Solve("trail_j1", _bag.Position, Delivered);
            Outfit();
            return;
        }
        if (_tight) Tell(_free ? BagSinks : LoopDown);
        _tight = false;
    }

    private void Pose(float dt)
    {
        _cart.Position = _top.Lerp(_bottom, _way);
        _reel.Rotation = new Vector3(_way * 36f, 0, 0);
        // The loop hangs from the kite and is held by the line.
        _loop.Position = _loopLow.Lerp(_loopHigh, SmoothStep(0f, 1f, _raised));
        _loop.Rotation = new Vector3((1f - _raised) * -1.45f, 0, .05f * Sin(_time * 1.6f) * _raised);
        float turn = _time * .55f;
        var kite = _loopHigh + new Vector3(3.2f * Cos(turn), 9.5f + 1.1f * Sin(_time * .8f), 3.2f * Sin(turn) + 1f);
        _kite.Transform = new Transform3D(new Basis(Vector3.Up, -turn - Pi / 2f) * new Basis(Vector3.Back, .35f), kite);
        bool line = Did("trail_b6");
        _toKite.Visible = _toPeg.Visible = _toLoop.Visible = line;
        if (line)
        {
            var groove = _peg + Up(_over ? 4.3f : .42f);
            var knot = _loop.Position + _loop.Basis * new Vector3(0, 1.55f, 0);
            _toKite.Span(knot, kite - Up(.3f));
            _toLoop.Span(groove, _loop.Position + _loop.Basis * new Vector3(1.55f, 0, 0));
            if (_drum.Visible) _toPeg.Span(_cart.Position + Up(.9f), groove);
            else _toPeg.Visible = false;
        }
        // The bag: at the grille, in the loop, or on its way over the peg to the cart.
        Vector3 bag;
        if (Did("trail_j1")) bag = _top + new Vector3(0, .75f, -.75f);
        else if (!_free) bag = BagStuck + new Vector3(.02f * Sin(_time * 5f), .03f * Sin(_time * 3.1f), 0);
        else
        {
            var hang = _loop.Position + _loop.Basis * new Vector3(0, -1.55f, 0) + new Vector3(0, _raised > .3f ? -.1f : .85f, 0);
            float over = Sin(_bagLift * Pi) * 2.6f;
            bag = BagStuck.Lerp(hang, _bagLift) + Up(over);
            if (_carried) bag = Along(hang, 1f - _way);
        }
        _bag.Position = bag;
        _bagRope.Visible = _free && !Did("trail_j1");
        if (_bagRope.Visible) _bagRope.Span(_carried ? bag + Up(.6f) : _loop.Position + _loop.Basis * new Vector3(0, -1.55f, 0), bag + Up(.02f));
    }

    /// <summary>From the loop up to the high groove, over it, and down to the cart.</summary>
    private Vector3 Along(Vector3 from, float t)
    {
        var groove = _peg + Up(3.7f);
        return t < .6f ? from.Lerp(groove, t / .6f) + Up(.8f * Sin(t / .6f * Pi)) : groove.Lerp(_top + new Vector3(0, .75f, -.75f), (t - .6f) / .4f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        TickFarm(dt);
        if (Close(_pans.Origin, 45f)) PosePans(1f - Exp(-6f * dt));
        if (Close(_wireAt.Origin, 40f)) TickWire(dt);
        if (Close(_tableAt.Origin, 45f)) PoseTable(1f - Exp(-8f * dt));
        if (!Close(_peg, 130f)) return;
        _time += dt;
        if (!Close(_peg, 60f) && !Did("trail_j1") && (_goal > 0f || _tight))
        {
            // Whoever goes away finds everything as it was in the beginning, but a bag that is free stays free.
            (_goal, _way, _tight, _carried, _raised) = (0f, 0f, false, false, 0f);
        }
        if (_way != _goal)
        {
            _way = MoveToward(_way, _goal, dt / (_goal > _way ? 3.6f : 4.6f));
            if (_way == _goal) Arrived();
        }
        float want = _tight && !_carried ? _goal > .5f || _way > .02f && _goal > .5f ? _way : _way : _carried ? 1f : 0f;
        _raised = MoveToward(_raised, want, dt * .6f);
        if (_free && _bagLift < 1f) _bagLift = MoveToward(_bagLift, 1f, dt / 1.4f);
        Pose(dt);
        if (_free || _raised < .9f || Hero is not { Current: PlayerController.State.Glide } hero) return;
        var d = hero.GlobalPosition + Up(.9f) - _loop.Position;
        if (Abs(d.Z) > .9f || new Vector2(d.X, d.Y).Length() > 1.75f) return;
        _free = true;
        Sfx.Play("straw_hit", _bag.Position, 0f, .9f);
        Sfx.Play("glass_unfold", _loop.Position, -2f, 1.2f);
        Tell(BagFree);
    }
}
