using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>How many were on the cart: the old oak knows it, and so does the bench at the barrow.</summary>
public partial class BreadForTheRoad
{
    // [texts]
    private const string Tied = "Two little wooden boots, pulled up tight. Their cord runs up into the crown, to the three chimes.";
    private const string Dance = "A tall boot and a small one. They come down on the flour, one step after the other. Left feet outside, right feet inside.";
    private const string Miscount = "The stamp has five places. Pressed a sixth time, it wipes them clean.";
    private const string Spacer = "A drawer springs open. In it lies a strip of brass with three seats. The cart carried three, and one of them was small.";
    private const string Drawing = "A drawer springs open. In it lies a drawing: a child, with a loaf under its arm.";
    private const string Hollows = "Five hollows in the seat. Two have a hole for water and rings of dried clay. Under the other three, heels have scraped the stone.";
    private const string Wobble = "The bench rocks a little and stays as it is. It is not loaded as it used to be.";
    // [/texts]

    // ---- A3: the oak kept count ----------------------------------------------------------------------------
    private Transform3D _tableAt;
    private readonly Node3D[] _boots = new Node3D[2];
    private readonly Node3D[] _soles = new Node3D[6];
    private readonly Node3D[] _stamps = new Node3D[5];
    private readonly Node3D[] _strings = new Node3D[2];
    private Node3D _inner, _oakDrawer;
    private Swapper _seats;
    private Node3D _benchDrawer, _armrest;
    private int _turn = 2, _count, _groove;
    private float _dance = -1f, _settled;
    private bool _rung;

    private const float TableHigh = .72f;

    private bool Chimed => Did("old_oak") || GetNodeOrNull<Latch>("../HomeMeadows/OakLatch") is { Done: true };

    private void OakCount()
    {
        const string id = "trail_a3";
        var at = _tableAt = Facing(661.2f, 771.6f, -48f);
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(Up(-.5f), new Vector3(1f, .95f, 1f), Grey, .4f, .1f, .03f);
        Paint.Shaft(Up(.4f), Up(TableHigh - .02f), 1.02f, 1.08f, Slate, 24);
        Paint.At = at * Shift(0, 0, -.55f);
        Gallows(2.7f, 3f, Tar);
        Paint.At = at;
        Paint.Firm = false;
        Paint.Ring(Up(TableHigh - .012f), 1.05f, .42f, Flour * .92f, 30);
        Paint.Ring3(Up(TableHigh), Vector3.Up, 1.05f, .04f, Bronze, 28);
        // A strip with five places in front, for the stamp.
        Paint.Block(new Vector3(0, .5f, 1.02f), new Vector3(1.3f, .07f, .24f), Pine, rough: .004f);
        for (int i = 0; i < 5; i++) Paint.Shaft(new Vector3(-.48f + i * .24f, .57f, 1.02f), new Vector3(-.48f + i * .24f, .58f, 1.02f), .075f, .075f, Tar, 8);
        // The cord goes up into the tree.
        Paint.Shaft(new Vector3(0, 3f, -.55f), new Vector3(1.6f, 6.6f, -5.6f), .02f, .02f, Rope, 4);
        Flush("FlourTable", 150f);

        // Three left feet outside, on the stone; three right feet inside, on a disc that turns.
        _inner = Put(new Node3D { Name = "Inner" }, at * Shift(0, TableHigh, 0));
        _inner.AddChild(Thing("Disc", () =>
        {
            Paint.Shaft(Up(-.03f), Up(.012f), .6f, .6f, Flour * .8f, 24);
            for (int i = 0; i < 6; i++) Paint.Shaft(Radial(i * Pi / 3f) * .55f, Radial(i * Pi / 3f) * .55f + Up(.03f), .025f, .025f, Bronze, 6);
        }));
        for (int i = 0; i < 6; i++)
        {
            int k = i % 3;
            bool right = i >= 3;
            float a = Pi / 2f + k * Tau / 3f;
            var sole = _soles[i] = Thing("Sole", () => Sole(k, right));
            sole.Transform = new Transform3D(new Basis(Vector3.Up, -a - Pi / 2f), Radial(a) * (right ? .38f : .83f) + Up(right ? .015f : .004f));
            if (right) _inner.AddChild(sole);
            else Put(sole, at * Shift(0, TableHigh, 0) * sole.Transform);
        }
        for (int i = 0; i < 2; i++)
        {
            float k = i == 0 ? 1f : .68f;
            _boots[i] = Put(Thing("Boot", () =>
            {
                Paint.Block(new Vector3(0, 0, .04f), new Vector3(.12f, .09f, .32f) * k, Tar, rough: .003f);
                Paint.Block(new Vector3(0, .07f * k, -.05f * k), new Vector3(.12f, .24f, .15f) * k, i == 0 ? Red : Blue, rough: .004f);
                Paint.Shaft(new Vector3(0, .31f * k, -.05f * k), new Vector3(0, .34f * k, -.05f * k), .075f * k, .075f * k, Lime, 8);
            }), at);
            _strings[i] = Put(new Cord(Rope, .012f), Transform3D.Identity);
        }
        for (int i = 0; i < 5; i++)
        {
            _stamps[i] = Put(Thing("Passenger", () =>
            {
                Paint.Shaft(Vector3.Zero, Up(.13f), .05f, .025f, Bronze, 8);
                Paint.Shaft(Up(.13f), Up(.2f), .04f, .035f, Gold, 8);
            }), at * Shift(-.48f + i * .24f, .57f, 1.02f));
            _stamps[i].Visible = false;
        }
        _oakDrawer = Put(Drawer(), at * Shift(0, .16f, .3f));
        var crank = new Handle { Name = "OakCrank", Does = Lang.Key("Turn the tray"), When = () => _rung && !Did(id) };
        crank.Turned += () => { _turn = (_turn + 1) % 6; _settled = 0f; };
        var side = at * new Vector3(1.75f, 0, .5f);
        Put(crank, new Transform3D(at.Basis, On(side.X, side.Z)));
        side = at * new Vector3(-1.75f, 0, .5f);
        LeverAt("OakStamp", new Transform3D(at.Basis, On(side.X, side.Z)), Lang.Key("Press the stamp"), Stamp, () => _rung && !Did(id));
        Use("OakCord", at * Shift(0, 0, 1.6f), Lang.Key("Pull the cord"), () =>
        {
            Clear();
            _dance = 0f;
            Tell(Dance);
        }, () => _rung && _dance < 0f && !Did(id), 1.3f).Star = new Vector3(0, 1.3f, -.6f);
        Put(new Knob { Name = "OakLook", Does = Lang.Key("Look at it"), Near = 1.9f, Star = null, When = () => !_rung, Done = () => Tell(Tied) }, at * Shift(0, 0, 1.6f));
        Post(id, 659.6f, 775.6f, -40f, "carts");
        _rung = Chimed;
        if (Did(id)) Show(3);
        foreach (var sole in _soles) sole.Visible = Did(id);
        if (Did(id)) _turn = 0;
        PoseOak(1f);
    }

    /// <summary>A print in flour. Each pair has its own tread; the last one is small.</summary>
    private void Sole(int pair, bool right)
    {
        float k = pair == 2 ? .7f : 1f, s = right ? 1f : -1f;
        var dark = Paint("6d5b46");
        // Heel and ball, with the big toe on the inner side.
        Paint.Block(new Vector3(0, 0, -.12f) * k, new Vector3(.12f * k, .008f, .11f * k), dark, rough: .002f);
        Paint.Block(new Vector3(s * -.012f, 0, .07f) * k, new Vector3(.15f * k, .008f, .24f * k), dark, s * .1f, rough: .002f);
        var tread = Flour;
        for (int i = 0; i < 3; i++)
        {
            var p = new Vector3(0, .01f, -.01f + i * .075f) * k;
            if (pair == 0) Paint.Beam(p - Vector3.Right * .06f * k, p + Vector3.Right * .06f * k, .025f * k, .006f, tread);
            else if (pair == 1) foreach (int d in new[] { -1, 1 }) Paint.Shaft(p + new Vector3(d * .035f * k, 0, 0), p + new Vector3(d * .035f * k, .006f, 0), .02f * k, .02f * k, tread, 7);
            else if (i == 1) foreach (int d in new[] { -1, 1 }) Paint.Beam(p + new Vector3(-.05f, 0, d * -.07f) * k, p + new Vector3(.05f, 0, d * .07f) * k, .03f * k, .006f, tread);
        }
    }

    /// <summary>A shallow drawer with a brass strip in it, or with a drawing for whoever has the strip already.</summary>
    private Node3D Drawer()
    {
        var box = new Node3D();
        box.AddChild(Thing("Box", () =>
        {
            Paint.Block(Vector3.Zero, new Vector3(.9f, .05f, .44f), Pine, rough: .003f);
            foreach (int s in new[] { -1, 1 })
            {
                Paint.Block(new Vector3(s * .43f, 0, 0), new Vector3(.04f, .16f, .44f), Pine, rough: .003f);
                Paint.Block(new Vector3(0, 0, s * .2f), new Vector3(.9f, .16f, .04f), Plank, rough: .003f);
            }
            Paint.Shaft(new Vector3(0, .09f, .22f), new Vector3(0, .09f, .27f), .035f, .045f, Bronze, 8);
        }));
        var strip = Thing("Strip", () =>
        {
            Paint.Block(Up(.06f), new Vector3(.74f, .03f, .2f), Bronze, rough: .002f);
            for (int i = -1; i <= 1; i++) { Paint.Shaft(new Vector3(i * .24f, .08f, 0), new Vector3(i * .24f, .11f, 0), .085f, .085f, Gold, 12); Paint.Shaft(new Vector3(i * .24f, .11f, 0), new Vector3(i * .24f, .112f, 0), .05f, .05f, Tar, 10); }
        });
        var paper = Thing("Paper", () =>
        {
            Paint.Block(Up(.07f), new Vector3(.4f, .012f, .32f), Bone, .2f, rough: .003f);
            Paint.At = new Transform3D(new Basis(Vector3.Up, .2f) * new Basis(Vector3.Right, -Pi / 2f), Up(.09f));
            Signs.Draw(Paint, "child", Vector3.Zero, .28f, Paint("4b3a2f"), Red);
        });
        box.AddChild(strip);
        box.AddChild(paper);
        return box;
    }

    private static void Fill(Node3D drawer, bool strip) => (drawer.GetNode<Node3D>("Strip").Visible, drawer.GetNode<Node3D>("Paper").Visible) = (strip, !strip);

    private void Stamp()
    {
        if (_count >= 5) { Clear(); Tell(Miscount); return; }
        Show(_count + 1);
        Sfx.Play("stone_knock", _tableAt * new Vector3(0, .6f, 1f), -5f, 1.7f);
        _settled = 0f;
    }

    private void Clear() => Show(0);
    private void Show(int n)
    {
        _count = n;
        for (int i = 0; i < 5; i++) _stamps[i].Visible = i < n;
    }

    private void PoseOak(float ease)
    {
        _inner.Basis = _tableAt.Basis * new Basis(Vector3.Up, LerpAngle((_tableAt.Basis.Inverse() * _inner.Basis).GetEuler().Y, -_turn * Pi / 3f, ease));
        float open = Did("trail_a3") ? .82f : .3f;
        var drawer = _tableAt.AffineInverse() * _oakDrawer.Position;
        _oakDrawer.Position = _tableAt * (drawer with { Z = Lerp(drawer.Z, open, ease) });
        // The boots hang on their strings: up in the frame, or low over the flour, or on it.
        for (int i = 0; i < 2; i++)
        {
            var hook = new Vector3(i == 0 ? -.45f : .45f, 3f, -.55f);
            float high = _rung ? 1.25f : 2.35f;
            var place = new Vector3(hook.X, high + (i == 0 ? 0f : .1f), -.55f);
            if (_dance >= 0f && Step() is { } step && (step.Pair == 2) == (i == 1))
            {
                float a = Pi / 2f + step.Pair * Tau / 3f + (step.Right ? _turn * Pi / 3f : 0f);
                var goal = Radial(a) * (step.Right ? .38f : .83f) + Up(TableHigh);
                float t = Sin(step.Part * Pi);
                place = place.Lerp(goal + Up(.25f * (1f - t)), SmoothStep(0f, 1f, Min(1f, t * 1.3f)));
            }
            var now = _tableAt.AffineInverse() * _boots[i].Position;
            var next = _tableAt * now.Lerp(place, Min(1f, ease * 1.4f));
            _boots[i].Transform = new Transform3D(_tableAt.Basis, next);
            ((Cord)_strings[i]).Span(_tableAt * hook, next + Up(i == 0 ? .3f : .2f));
        }
    }

    /// <summary>Which print is being made right now: six of them, one after the other.</summary>
    private (int Pair, bool Right, float Part)? Step()
    {
        int n = (int)(_dance / .55f);
        return n >= 6 ? null : (n / 2, n % 2 == 1, _dance / .55f - n);
    }

    private void TickCount(float dt)
    {
        if (!Close(_tableAt.Origin, 45f) && !Close(_benchAt.Origin, 45f)) return;
        if (!_rung && Chimed)
        {
            _rung = true;
            _dance = 0f;
            Sfx.Play("rope_cut", _tableAt * Up(2.6f), -6f, 1.4f);
        }
        if (_dance >= 0f)
        {
            int before = (int)(_dance / .55f + .5f);
            if (_dance == 0f && !Did("trail_a3")) foreach (var sole in _soles) sole.Visible = false;
            _dance += dt;
            int after = (int)(_dance / .55f + .5f);
            if (after != before && before < 6)
            {
                int pair = before / 2, right = before % 2;
                _soles[pair + right * 3].Visible = true;
                Sfx.Play("stone_knock", _tableAt * Up(.7f), -8f, pair == 2 ? 2f : 1.5f);
                Fx.Dust(this, _soles[pair + right * 3].GlobalPosition, .25f);
            }
            if (_dance > 3.6f)
            {
                _dance = -1f;
                foreach (var sole in _soles) sole.Visible = true;
            }
        }
        PoseOak(1f - Exp(-10f * dt));
        PoseBench(1f - Exp(-8f * dt));
        // Three passengers, and every foot beside its fellow.
        if (Did("trail_a3") || !_rung || _dance >= 0f || _turn != 0 || _count != 3) { _settled = 0f; return; }
        if ((_settled += dt) < .8f) return;
        bool strip = !Any("trail_a4");
        Fill(_oakDrawer, strip);
        Solve("trail_a3", _tableAt * Up(1.1f), strip ? Spacer : Drawing);
    }

    // ---- A4: the bench at the barrow --------------------------------------------------------------------------
    private Transform3D _benchAt;
    private const float SeatHigh = .52f;

    private void ShelterForThree()
    {
        const string id = "trail_a4";
        var at = _benchAt = Facing(464.4f, 722.8f, 0f);
        Paint.At = at;
        Paint.Firm = true;
        foreach (float x in new[] { -1.9f, 0f, 1.9f }) Paint.Block(new Vector3(x, -.35f, 0), new Vector3(.4f, .74f, .62f), Slate, rough: .015f);
        Paint.Block(Up(.38f), new Vector3(4.5f, .14f, .82f), Pale(1f), rough: .012f);
        for (int i = 0; i < 4; i++) Paint.Block(new Vector3(-1.68f + i * 1.12f, -.3f, -.52f), new Vector3(1.09f, 1.55f + .1f * (i % 2), .22f), Grey * Paint.Range(.8f, 1f), rough: .025f, taper: .03f);
        // A shelf at the end for what is not in use.
        Paint.Block(new Vector3(3.35f, -.3f, 0), new Vector3(1.5f, .78f, .7f), Slate * .9f, rough: .02f);
        Paint.Firm = false;
        for (int i = 0; i < 5; i++)
        {
            var p = new Vector3(-1.6f + i * .8f, SeatHigh, .02f);
            Paint.Ring(p + Up(.006f), .29f, .29f, Slate * .8f, 18);
            Paint.Ring(p + Up(.01f), .29f, .03f, Grey * .7f, 18);
            if (i >= 3)
            {
                Paint.Ring(p + Up(.014f), .2f, .035f, Clay, 18);
                Paint.Ring(p + Up(.014f), .13f, .02f, Clay * .8f, 14);
                Paint.Ring(p + Up(.016f), .05f, .05f, Paint("15181c"), 10);
                Paint.Quad(new Vector3(p.X - .03f, .36f, .415f), new Vector3(p.X + .03f, .36f, .415f), new Vector3(p.X + .05f, .02f, .43f), new Vector3(p.X - .05f, .02f, .43f), Clay * .9f);
            }
            else foreach (int s in new[] { -1, 1 })
                for (int j = 0; j < 3; j++) Paint.Beam(new Vector3(p.X + s * .1f - .04f + j * .04f, .3f, .425f), new Vector3(p.X + s * .1f - .05f + j * .035f, .12f, .425f), .014f, .01f, Bone, Vector3.Right);
            if (i < 4) Paint.Block(new Vector3(p.X + .4f, SeatHigh - .004f, .02f), new Vector3(.07f, .012f, .7f), Paint("2a2521"), rough: .001f);
        }
        Flush("CartBench", 150f);

        Node3D Jar() => Thing("WaterJar", () =>
        {
            float[] high = { 0f, .12f, .3f, .46f, .55f, .63f }, wide = { .15f, .22f, .26f, .2f, .12f, .15f };
            for (int i = 0; i < 5; i++) Paint.Shaft(Up(high[i]), Up(high[i + 1]), wide[i], wide[i + 1], Clay * (i == 2 ? 1.1f : .9f), 12);
            for (int i = 0; i < 8; i++) Paint.Shaft(Radial(i * Tau / 8f) * .25f + Up(.26f), Radial((i + 1) * Tau / 8f) * .25f + Up(.34f), .016f, .016f, Blue, 4);
        });
        var places = new Transform3D[7];
        for (int i = 0; i < 5; i++) places[i] = Shift(-1.6f + i * .8f, SeatHigh, .02f);
        places[5] = Shift(3.05f, .48f, 0);
        places[6] = Shift(3.7f, .48f, 0);
        bool done = Did(id);
        _seats = Put(new Swapper
        {
            Name = "Hollows", Places = places, Things = new[] { Jar(), Jar() }, Holds = done ? new[] { -1, -1, -1, 0, 1, -1, -1 } : new[] { -1, -1, -1, -1, -1, 0, 1 },
            Reach = new Vector3(0, -SeatHigh, .8f), Near = 1.25f, Raise = .22f, Sound = "stone_knock",
            TakeIt = Lang.Key("Lift the jar"), PutIt = Lang.Key("Set the jar down here"), BackIt = Lang.Key("Set the jar down again"), SwapIt = Lang.Key("Swap the jars"),
            Idle = i => i < 5 ? Lang.Key("Sit down") : "",
        }, at);
        _seats.Rest = SitOn;
        _seats.Fits = (_, _) => !Did(id);
        _groove = done ? 2 : 0;
        _armrest = Put(Thing("Armrest", () =>
        {
            Paint.Block(Vector3.Zero, new Vector3(.08f, .3f, .1f), Pine, rough: .003f);
            Paint.Block(new Vector3(0, 0, .5f), new Vector3(.08f, .3f, .1f), Pine, rough: .003f);
            Paint.Block(new Vector3(0, .28f, .25f), new Vector3(.12f, .06f, .68f), Plank, rough: .003f);
        }), at);
        var crank = new Handle { Name = "ArmrestCrank", Does = Lang.Key("Slide the armrest"), When = () => !Did(id) };
        crank.Turned += () => { _groove = (_groove + 1) % 4; Sfx.Play("stone_slide", _armrest.GlobalPosition, -10f, 1.6f); };
        Put(crank, at * Shift(-3.05f, 0, .5f));
        _benchDrawer = Put(Drawer(), at * Shift(-.95f, .1f, 0));
        Look("BenchLook", at * Shift(0, 0, 1.6f), Hollows, 1.9f);
        Post(id, 461.1f, 724.6f, 10f, "carts");
        PoseBench(1f);
    }

    private static Color Pale(float k) => Paint("cfc7ae") * k;

    private void SitOn(int i)
    {
        if (Hero is not { } hero) return;
        bool right = _seats.Holds[3] >= 0 && _seats.Holds[4] >= 0 && _groove == 2 && i < 3;
        hero.SitAt(_benchAt * new Vector3(-1.6f + i * .8f, SeatHigh, .06f), 0f, 1.7f, () =>
        {
            if (Did("trail_a4")) return;
            if (!right)
            {
                Sfx.Play("stone_knock", _benchAt.Origin + Up(.4f), -8f, .8f);
                Tell(_seats.Holds[5] >= 0 && _seats.Holds[6] >= 0 ? Hollows : Wobble);
                return;
            }
            bool strip = !Any("trail_a3");
            Fill(_benchDrawer, strip);
            Sfx.Play("stone_lock", _benchAt.Origin + Up(.4f), 0f, .8f);
            Solve("trail_a4", _benchAt * new Vector3(-.95f, .3f, .7f), strip ? Spacer : Drawing);
        });
    }

    private void PoseBench(float ease)
    {
        var arm = _benchAt.AffineInverse() * _armrest.Position;
        _armrest.Position = _benchAt * new Vector3(Lerp(arm.X, -1.2f + .8f * _groove, ease), SeatHigh, -.24f);
        var box = _benchAt.AffineInverse() * _benchDrawer.Position;
        _benchDrawer.Position = _benchAt * (box with { Z = Lerp(box.Z, Did("trail_a4") ? .5f : 0f, ease) });
    }
}
