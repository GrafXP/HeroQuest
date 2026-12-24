using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Mill;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>What flies, and what makes it fly: the toy glider, the foot of the crane, the mail kite.</summary>
public partial class LettersOnTheWind
{
    // [texts]
    private const string NoReel = "A crank with an empty spindle. The toy glider beside it has no line.";
    private const string ModelLook = "A cloth with three holes, one after the other: a wide one, a slit, a wide one. Three streamers show the wind out there: away, up, and back again.";
    private const string TornFirst = "It hardly gets away from the wall. The first corner of the letter is torn.";
    private const string TornSecond = "It gets stuck in the narrow hoop. The second corner of the letter is torn.";
    private const string TornThird = "It drops out of the wind that should have carried it home. The third corner of the letter is torn.";
    private const string CameBack = "The letter is back, with a stamp on it: The Gate, Forecourt. Under the seal sits a small cam of brass.";
    private const string CraneLook = "Two lines hold the foot of the crane together. Both wear iron on the side to the rail, and one stripe of tar runs over both of them.";
    private const string OneLine = "One line has parted, and a stone has come down. The other one still holds.";
    private const string FalseFloor = "The box has a second floor, and now it hangs open. A cam of brass falls out of it.";
    private const string HoistRuns = "Two cams, one for the kite and one to spare. The spare one fits the old crane, and now its platform runs all the way down to the shore.";
    private const string KiteLook = "The kite weighs one and carries three. A bag of stones hangs on it, a bag of letters, and the ribbon in the frame shows how high it has to fly.";
    private const string NoParts = "The stand is not complete. It lacks {0}.";
    private const string PartReel = "a reel", PartLine = "a striped line", PartCam = "a cam that lets the kite go";
    private const string TooHeavy = "It hops, and lies down again. With both bags it is too heavy.";
    private const string TooLow = "It rises, scrapes along the sill, and comes back. A little too heavy still.";
    private const string TooLight = "It shoots up, hits the lintel, and comes back. Far too light.";
    private const string KiteOver = "Straight past the ribbon and down to the platform beyond the wall. There it hangs, and its line is hitched to a cleat.";
    private const string MailRuns = "Empty, the kite flies home high over the frame. The letters go on with the wind, to the low road under the cliffs. The mail runs again.";
    // [/texts]

    // ---- B4: the toy glider on the launch terrace -------------------------------------------------------------------
    private Transform3D _toyAt;
    private readonly bool[] _spread = { false, true, false };
    private readonly Node3D[] _tabs = new Node3D[3], _corners = new Node3D[3];
    private Node3D _toy, _reel;
    private readonly Node3D[] _wings = new Node3D[2];
    private Cord _toyLine;
    private float _flight = -1f, _toyRest = 6f;
    private int _fail;                      // the leg on which it goes wrong, or 0
    private float _wing = 1f;

    /// <summary>Out, up through the hoop, back over the top. In the frame of the stand.</summary>
    private static readonly Vector3[] ToyWay =
    {
        new(0, 1.5f, -.1f), new(.1f, 1.62f, -2f), new(0, 1.5f, -4.4f), new(0, 1.35f, -6.6f), new(0, 1.9f, -7.7f), new(0, 3.2f, -7.7f), new(0, 4.7f, -7.4f), new(0, 5.2f, -5.4f), new(0, 4.3f, -3f), new(0, 2.5f, -1f), new(0, 1.5f, -.1f),
    };

    private static Vector3 Along(Vector3[] way, float t)
    {
        t = Clamp(t, 0f, 1f) * (way.Length - 1);
        int i = Min(way.Length - 2, (int)t);
        float f = t - i;
        Vector3 a = way[Max(0, i - 1)], b = way[i], c = way[i + 1], d = way[Min(way.Length - 1, i + 2)];
        return .5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);
    }

    private void LetterThatCameBack()
    {
        const string id = "trail_b4";
        var at = _toyAt = new Transform3D(Basis.Identity, new Vector3(187.2f, 66.12f, 500.9f));
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(new Vector3(0, 0, 0), new Vector3(2.7f, .95f, .5f), Pine, rough: .006f);
        Paint.Block(new Vector3(0, .95f, 0), new Vector3(2.9f, .08f, .66f), Plank, rough: .004f);
        Paint.Firm = false;
        // The cloth with the three holes hangs between two sticks behind the tabs.
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * 1.25f, .95f, -.26f), new Vector3(s * 1.25f, 2.2f, -.26f), .035f, .03f, Tar, 6);
        Paint.Block(new Vector3(0, 1.62f, -.26f), new Vector3(2.5f, .52f, .015f), Lime, rough: .004f);
        for (int i = 0; i < 3; i++)
        {
            var p = new Vector3(-.78f + i * .78f, 1.88f, -.245f);
            var hole = Paint("2c5f74");
            Vector3 W(float x, float y) => p + new Vector3(x, y, 0);
            float half = i == 1 ? .055f : .27f;
            Paint.Quad(W(-half, -.1f), W(half, -.1f), W(half, .1f), W(-half, .1f), hole);
            // Which way the wind blows there: away, up, back.
            var a = i switch { 0 => new Vector2(0, -1), 1 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
            if (i != 1) for (int k = -1; k <= 1; k++) Paint.Beam(W(k * .16f, -.06f), W(k * .16f, .06f), .02f, .012f, i == 0 ? Chalk : Gold, Vector3.Right);
        }
        // A pole that reaches out over the edge, with a hoop and a streamer for each of the three winds.
        Paint.Firm = true;
        Paint.Shaft(new Vector3(1.25f, -.1f, -1.35f), new Vector3(1.25f, 3.6f, -1.35f), .1f, .08f, Tar, 8);
        Paint.Firm = false;
        Paint.Beam(new Vector3(1.25f, 3.45f, -.6f), new Vector3(1.05f, 3.75f, -9f), .1f, .12f, Pine);
        Paint.Shaft(new Vector3(1.25f, 1.6f, -1.35f), new Vector3(1.1f, 3.55f, -4.6f), .045f, .04f, Tar, 6);
        void Hoop(Vector3 middle, Vector3 axis, float r, Color col, Vector3 blow)
        {
            Paint.Ring3(middle, axis, r, .035f, col, 20);
            float z = middle.Z;
            var hang = new Vector3(1.25f + (z + .6f) * .0238f, 3.45f - (z + .6f) * .0357f, z);
            Paint.Shaft(hang, middle + (hang - middle).Normalized() * r, .02f, .02f, Rope, 4);
            for (int i = 0; i < 3; i++)
            {
                var foot = middle + Radial(i * Tau / 3f + .5f) with { Y = 0f } * r * .9f;
                if (Abs(axis.Z) > .5f) foot = middle + new Vector3(Cos(i * Tau / 3f + .5f), Sin(i * Tau / 3f + .5f), 0) * r;
                var side = blow.Cross(Vector3.Up).Length() > .3f ? Vector3.Up * .06f : Vector3.Right * .06f;
                Paint.Quad(foot - side, foot + side, foot + blow * .9f + side * .4f, foot + blow * .9f - side * .4f, i % 2 == 0 ? Red : Chalk, .3f);
            }
        }
        Hoop(new Vector3(0, 1.5f, -4.4f), Vector3.Back, .72f, Bronze, new Vector3(0, .05f, -1f));
        Hoop(new Vector3(0, 3.0f, -7.7f), Vector3.Up, .3f, Gold, new Vector3(0, 1f, 0));
        Hoop(new Vector3(0, 4.9f, -4.4f), Vector3.Back, .78f, Bronze, new Vector3(0, -.15f, 1f));
        // The letter on its peg, as it came back.
        Paint.Block(new Vector3(1.62f, 1.05f, .1f), new Vector3(.05f, .75f, .05f), Tar, rough: .003f);
        Flush("ToyStand", 160f);

        for (int i = 0; i < 3; i++)
        {
            int k = i;
            _tabs[i] = Put(new Node3D { Name = $"Tab{i + 1}" }, at * Shift(-.78f + i * .78f, 1.08f, .16f));
            _tabs[i].AddChild(Thing("Fin", () =>
            {
                foreach (int s in new[] { -1, 1 }) Paint.Face(new Vector3(0, 0, -.1f), new Vector3(s * .26f, .03f, -.02f), new Vector3(0, 0, .12f), Up(-1f), s > 0 ? Teal : Gold);
                Paint.Shaft(new Vector3(0, -.1f, 0), Up(.02f), .03f, .03f, Bronze, 7);
            }));
            Use($"ToyTab{i + 1}", at * Shift(-.78f + i * .78f, 0, .85f), "", () =>
            {
                _spread[k] = !_spread[k];
                Sfx.Play(_spread[k] ? "glass_unfold" : "glass_fold", _tabs[k].GlobalPosition, -8f, 1.3f);
            }, () => _flight < 0f && !Did(id), 1.25f).Says = () => _spread[k] ? Lang.Key("Fold the tab") : Lang.Key("Spread the tab");
            GetNode<Knob>($"ToyTab{i + 1}").Star = new Vector3(0, 1.45f, -.6f);
            // One corner of the letter for each tab. A torn one is red.
            _corners[i] = Put(Thing("Corner", () => Paint.Block(Vector3.Zero, new Vector3(.12f, .12f, .02f), Red, rough: .002f)), at * Shift(1.62f - .1f + .1f * i, 1.52f + (i == 1 ? .1f : 0f), .14f));
            _corners[i].Visible = false;
        }
        Put(Thing("Letter", () => { Paint.Block(Vector3.Zero, new Vector3(.34f, .24f, .012f), Bone, rough: .002f); Signs.Draw(Paint, "feather", new Vector3(0, .12f, .01f), .16f, Red, Bronze); }), at * Shift(1.62f, 1.45f, .13f));
        _toy = Put(new Node3D { Name = "Toy" }, at * new Transform3D(Basis.Identity, ToyWay[0]));
        _toy.AddChild(Thing("Body", () =>
        {
            Paint.Beam(new Vector3(0, 0, .2f), new Vector3(0, .02f, -.26f), .05f, .05f, Pine);
            Paint.Face(new Vector3(0, .02f, .12f), new Vector3(0, .02f, .26f), new Vector3(0, .16f, .27f), Vector3.Right * 9f, Red);
        }));
        for (int i = 0; i < 2; i++)
        {
            int s = i == 0 ? -1 : 1;
            _toy.AddChild(_wings[i] = new Node3D { Name = s < 0 ? "Left" : "Right" });
            _wings[i].AddChild(Thing("Wing", () =>
            {
                Paint.Face(new Vector3(0, .02f, -.16f), new Vector3(s * .5f, .05f, .02f), new Vector3(0, .02f, .1f), Up(-1f), s > 0 ? Teal : Gold);
                Paint.Shaft(new Vector3(0, .02f, -.16f), new Vector3(s * .5f, .05f, .02f), .012f, .01f, Tar, 4);
            }));
        }
        _toyLine = Put(new Cord(Lime, .008f), Transform3D.Identity);
        _reel = Put(Thing("Reel", () =>
        {
            foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .12f, 0, 0), new Vector3(s * .15f, 0, 0), .13f, .13f, Bronze, 12);
            Paint.Shaft(new Vector3(-.12f, 0, 0), new Vector3(.12f, 0, 0), .09f, .09f, Lime, 10);
        }), at * Shift(-1.62f, 1.05f, 0));
        Put(new Lever { Name = "ToyCrank", Does = Lang.Key("Let the glider fly"), When = () => _flight < 0f && !Did(id), Done = Launch, Near = 1.35f }, at * Shift(-1.9f, 0, .5f));
        Look("ToyLook", at * Shift(.4f, 0, 1.6f), ModelLook, 1.7f);
        Post(id, 184.4f, 502.4f, 20f, "yard");
        // The post stands on the paving of the terrace.
        GetNode<Node3D>("Post_b4").Position = new Vector3(184.6f, 66.12f, 500.6f);
        if (Did(id)) (_spread[0], _spread[1], _spread[2]) = (true, false, true);
        _toy.Transform = Pose(0f);
        FitOut();
    }

    private Transform3D Pose(float t)
    {
        var here = Along(ToyWay, t);
        var run = Along(ToyWay, Min(1f, t + .02f)) - Along(ToyWay, Max(0f, t - .02f));
        var ahead = run.LengthSquared() > 1e-6f ? run.Normalized() : Vector3.Forward;
        // Its nose looks along the way. On the lift it flies almost upright.
        var up = Abs(ahead.Y) > .95f ? Vector3.Back : Vector3.Up;
        return _toyAt * new Transform3D(Basis.LookingAt(ahead, up), here);
    }

    private void Launch()
    {
        if (!Did("trail_b1")) { Tell(NoReel); return; }
        _flight = 0f;
        _fail = !_spread[0] ? 1 : _spread[1] ? 2 : !_spread[2] ? 3 : 0;
        foreach (var corner in _corners) corner.Visible = false;
        Sfx.Play("glide_open", _toy.GlobalPosition, -8f, 1.6f);
    }

    /// <summary>Where on its way each kind of failure happens.</summary>
    private static float Break(int leg) => leg switch { 1 => .13f, 2 => .47f, _ => .68f };

    private void TickModel(float dt)
    {
        if (!Close(_toyAt.Origin, 70f)) return;
        for (int i = 0; i < 3; i++)
        {
            var tab = _tabs[i];
            float now = tab.Scale.X;
            tab.Scale = new Vector3(Lerp(now, _spread[i] ? 1f : .22f, 1f - Exp(-10f * dt)), 1f, 1f);
        }
        if (_flight < 0f && Did("trail_b4") && (_toyRest -= dt) <= 0f)
        {
            // From now on it shows the way again and again.
            (_flight, _fail, _toyRest) = (0f, 0, 9f);
        }
        if (_flight >= 0f)
        {
            _flight += dt / 6.5f;
            float t = _flight;
            int leg = t < .4f ? 0 : t < .62f ? 1 : 2;
            _wing = Lerp(_wing, _spread[leg] ? 1f : .15f, 1f - Exp(-9f * dt));
            float edge = _fail > 0 ? Break(_fail) : 2f;
            if (t < edge) _toy.Transform = Pose(t);
            else
            {
                // It falls out of the wind and is wound back on its line.
                float u = Min(1f, (t - edge) / .34f);
                var from = Pose(edge).Origin;
                var home = Pose(0f).Origin;
                var p = u < .4f ? from + Up(-3.4f * Sin(u / .4f * Pi / 2f)) : (from - Up(3.4f)).Lerp(home, (u - .4f) / .6f);
                _toy.Transform = new Transform3D(_toyAt.Basis * new Basis(Vector3.Right, -1.1f * Sin(u * Pi)) * new Basis(Vector3.Back, Sin(u * 14f) * .5f * (1f - u)), p);
                if (u >= 1f)
                {
                    _flight = -1f;
                    _corners[_fail - 1].Visible = true;
                    Sfx.Play("glass_fold", home, -6f, .8f);
                    Tell(_fail == 1 ? TornFirst : _fail == 2 ? TornSecond : TornThird);
                }
            }
            if (_fail == 0 && t >= 1f)
            {
                _flight = -1f;
                _toy.Transform = Pose(0f);
                if (!Did("trail_b4")) Solve("trail_b4", _toy.GlobalPosition + Up(.3f), CameBack);
            }
        }
        for (int i = 0; i < 2; i++) _wings[i].Rotation = new Vector3(0, 0, (i == 0 ? 1f : -1f) * -1.35f * (1f - _wing));
        _toyLine.Visible = Did("trail_b1");
        if (_toyLine.Visible) _toyLine.Span(_toyAt * new Vector3(-1.62f, 1.18f, -.1f), _toy.GlobalPosition);
    }

    // ---- B5: the foot of the crane ---------------------------------------------------------------------------------
    private readonly Lashing[] _lines = new Lashing[2];
    private Node3D _stone, _floor, _cam;
    private Hoist _hoist;
    private float _drop, _open;

    private void FalseBottom()
    {
        const string id = "trail_b5";
        bool done = Did(id);
        // From the plank in the end post to the mark at the rail runs one straight line, and both lashings stand on it.
        Vector3 plank = On(208.4f, 690.4f), recall = On(220.2f, 691.6f), throw_ = On(214.2f, 684.6f);
        var way = (recall - plank) with { Y = 0f };
        var along = way.Normalized();
        float yaw = Atan2(along.X, along.Z);
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), plank);
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -.5f, -.2f), new Vector3(1.9f, 3.1f, .3f), Pine, rough: .01f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * 1.02f, -.6f, -.2f), new Vector3(.26f, 3.5f, .42f), Tar, rough: .01f);
        Paint.Firm = false;
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, Pi / 2f), plank + along * -.03f + Up(1.45f));
        Paint.Ring(Vector3.Zero, .66f, .09f, Bone, 24);
        Paint.Ring(Up(.004f), .36f, .09f, Bone, 18);
        Paint.Ring(Up(.004f), .11f, .11f, Red, 10);
        // Where to stand: once for the throw, once for the way home.
        foreach (var (p, n) in new[] { (throw_, 1), (recall, 2) })
        {
            Paint.At = new Transform3D(new Basis(Vector3.Up, n == 1 ? Atan2((plank - throw_).X, (plank - throw_).Z) : yaw + Pi), p + Up(.02f));
            Paint.Firm = true;
            Paint.Shaft(Up(-.5f), Up(.1f), .85f, .8f, Slate, 16);
            Paint.Firm = false;
            Paint.Ring(Up(.11f), .74f, .07f, n == 1 ? Gold : Teal, 22);
            foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * .16f, .1f, .02f), new Vector3(.16f, .015f, .4f), Bone, rough: .002f);
            for (int i = 0; i < n; i++) Paint.Block(new Vector3((i - (n - 1) / 2f) * .16f, .1f, .48f), new Vector3(.06f, .015f, .18f), n == 1 ? Gold : Teal, rough: .001f);
        }
        // The rail behind the second mark, with the fork of the trail cut into it.
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw + Pi), recall + along * 1.1f);
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * 1.1f, -.5f, 0), new Vector3(.2f, 1.6f, .2f), Tar, rough: .008f);
        Paint.Block(new Vector3(0, .8f, 0), new Vector3(2.6f, .3f, .14f), Pine, rough: .006f);
        Paint.Firm = false;
        Signs.Draw(Paint, "feather", new Vector3(0, .95f, .08f), .28f, Gold, Gold);

        // The two gallows with the lines, one with a stone on it, one with the box of the winch.
        for (int i = 0; i < 2; i++)
        {
            var foot = plank + way * (i == 0 ? .34f : .62f);
            foot = On(foot.X, foot.Z);
            var here = new Transform3D(new Basis(Vector3.Up, yaw), foot);
            Paint.At = here;
            Paint.Firm = true;
            foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * 1.7f, -.7f, 0), new Vector3(s * 1.7f, 4.9f, 0), .13f, .1f, Tar, 8);
            Paint.Beam(new Vector3(-2.6f, 4.8f, 0), new Vector3(2.6f, 4.8f, 0), .2f, .22f, Tar);
            Paint.Firm = false;
            // One stripe of tar over both gallows: the way home of the axe.
            foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(-.12f, 4.93f, s * .15f), new Vector3(.12f, 4.93f, s * .15f), .3f, .02f, Gold, Vector3.Back);
            int k = i;
            _lines[i] = Put(new Lashing { Name = $"CraneLine{i + 1}", Sleeved = true, High = 4.7f, Cut = done }, here);
            _lines[i].Parted += () => Parted_(k);
        }
        // The stone hangs beside the first line, the box stands beside the second.
        var first = plank + way * .34f;
        var second = plank + way * .62f;
        var aside = along.Cross(Vector3.Up);
        var hang = On((first + aside * 2.3f).X, (first + aside * 2.3f).Z);
        _stone = Put(Thing("CraneStone", () =>
        {
            Paint.Block(Vector3.Zero, new Vector3(.8f, .85f, .8f), Slate, taper: .1f);
            Paint.Ring3(Up(.95f), Vector3.Back, .13f, .03f, Iron, 10);
        }, 160f), new Transform3D(new Basis(Vector3.Up, yaw), hang + Up(3.2f)));
        var box = On((second + aside * 2.4f).X, (second + aside * 2.4f).Z);
        Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), box);
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) Paint.Block(new Vector3(s * .62f, -.5f, e * .5f), new Vector3(.12f, 1.55f, .12f), Tar, rough: .004f);
        Paint.Block(new Vector3(0, 1.02f, 0), new Vector3(1.4f, .9f, 1.15f), Pine, rough: .008f);
        Paint.Firm = false;
        foreach (float y in new[] { 1.1f, 1.72f }) Paint.Block(new Vector3(0, y, 0), new Vector3(1.44f, .08f, 1.19f), Iron, rough: .003f);
        Paint.Shaft(new Vector3(-.9f, 1.5f, 0), new Vector3(.9f, 1.5f, 0), .07f, .07f, Bronze, 8);
        Flush("CraneFoot", 240f, false, "wood");
        _floor = Put(new Node3D { Name = "FalseFloor" }, new Transform3D(new Basis(Vector3.Up, yaw), box + new Basis(Vector3.Up, yaw) * new Vector3(-.6f, 1f, 0)));
        _floor.AddChild(Thing("Flap", () => Paint.Block(new Vector3(.6f, -.05f, 0), new Vector3(1.2f, .05f, 1f), Plank, rough: .004f)));
        _cam = Put(Thing("Cam", Cam), new Transform3D(new Basis(Vector3.Up, yaw + .4f), box + Up(.08f)));
        _cam.Visible = false;
        (_drop, _open) = done ? (1f, 1f) : (0f, 0f);
        var look = throw_ + along * -2.2f;
        Look("CraneLook", new Transform3D(Basis.Identity, On(look.X, look.Z)), CraneLook, 2f);
        Post(id, 216.8f, 683.4f, 190f, "yard");
        BaggageHoist();
    }

    /// <summary>A disc of brass with a nose.</summary>
    private void Cam()
    {
        Paint.Shaft(Vector3.Zero, Up(.06f), .15f, .15f, Bronze, 14);
        Paint.Face(new Vector3(-.1f, .06f, .11f), new Vector3(.1f, .06f, .11f), new Vector3(.02f, .06f, .3f), Up(-1f), Gold);
        Paint.Shaft(Up(.06f), Up(.075f), .05f, .05f, Tar, 8);
    }

    private void Parted_(int i)
    {
        if (!_lines.All(l => l.Cut)) { Tell(OneLine); return; }
        _cam.Visible = true;
        Solve("trail_b5", _cam.GlobalPosition + Up(.8f), FalseFloor);
    }

    private void TickCrane(float dt)
    {
        if (_lines[0] == null || !Close(_lines[0].GlobalPosition, 60f)) return;
        // The stone falls with the first line that parts, the floor with the second.
        bool one = _lines.Any(l => l.Cut), both = _lines.All(l => l.Cut);
        float before = _drop;
        if (one && _drop < 1f) _drop = Min(1f, _drop + dt * (1f + _drop * 5f));
        if (_drop >= 1f && before < 1f)
        {
            Sfx.Play("slam", _stone.GlobalPosition, -3f, .9f);
            Fx.Dust(this, _stone.GlobalPosition, 1.2f);
        }
        var at = _stone.Position;
        _stone.Position = at with { Y = On(at.X, at.Z).Y + 3.2f * (1f - _drop) - .12f * _drop };
        _open = MoveToward(_open, both ? 1f : 0f, dt * 3f);
        _floor.Rotation = new Vector3(_floor.Rotation.X, _floor.Rotation.Y, -1.4f * _open);
    }

    /// <summary>With a cam to spare, the crane carries somebody down to the shore under the cliff, and up again.</summary>
    private void BaggageHoist()
    {
        if (_hoist != null || !Did("trail_b4") || !Did("trail_b5")) return;
        const float x = 217.4f, zLow = 716f, zHigh = 700.4f, top = 74.3f;
        // At the bottom it lies on the highest corner of the ground.
        float low = 0f;
        for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++) low = Max(low, On(x + i * 1.45f, zLow + k * 1.45f).Y + .32f);
        Paint.At = Transform3D.Identity;
        // The landing at the edge of the plateau, and the mast over it.
        Paint.Firm = true;
        for (int i = 0; i < 11; i++) Paint.Block(new Vector3(x, top - .16f, zHigh - 1.75f - i * .52f), new Vector3(3.1f, .15f, .5f), Plank * Paint.Range(.84f, 1.08f), rough: .004f);
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Shaft(new Vector3(x + s * 1.75f, On(x, zHigh - 3f).Y - 3f, zHigh - 2.6f), new Vector3(x + s * 1.75f, top + 4.6f, zHigh - 2.6f), .17f, .13f, Tar, 8);
            Paint.Beam(new Vector3(x + s * 1.75f, top + 1.4f, zHigh - 2.6f), new Vector3(x + s * 1.5f, top + 4.4f, zHigh + .6f), .13f, .14f, Pine);
        }
        Paint.Beam(new Vector3(x - 2.1f, top + 4.5f, zHigh - 2.6f), new Vector3(x + 2.1f, top + 4.5f, zHigh - 2.6f), .2f, .22f, Tar);
        Paint.Beam(new Vector3(x - 1.8f, top + 4.4f, zHigh + .6f), new Vector3(x + 1.8f, top + 4.4f, zHigh + .6f), .16f, .18f, Tar);
        Paint.Firm = false;
        // The cable down to a block of stone at the foot.
        Paint.Shaft(new Vector3(x - 1.75f, top + 4.4f, zHigh + .6f), new Vector3(x - 2.3f, low + 3.4f, zLow + 1.6f), .045f, .045f, Tar, 5);
        Paint.Firm = true;
        Paint.Block(new Vector3(x - 2.4f, low - 1.4f, zLow + 1.8f), new Vector3(1.5f, 4.8f, .8f), Grey, taper: .12f, rough: .03f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(x + s * 1.2f, low - 1.6f, zLow), new Vector3(.4f, 1.3f, 2.6f), Grey, rough: .02f);
        Flush("HoistHead", 460f, false, "wood");
        for (int i = 0; i < 9; i++) Paint.Block(new Vector3(-1.3f + i * .325f, -.14f, 0), new Vector3(.31f, .14f, 2.8f), Plank * Paint.Range(.84f, 1.08f), rough: .003f);
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Beam(new Vector3(s * 1.38f, .95f, -1.3f), new Vector3(s * 1.38f, .95f, 1.3f), .07f, .08f, Pine);
            foreach (float z in new[] { -1.3f, 1.3f }) Paint.Shaft(new Vector3(s * 1.38f, -.1f, z), new Vector3(0, 3.05f, 0), .035f, .035f, Rope, 5);
        }
        var deck = Paint.Bake(Material);
        Paint.Block(Vector3.Zero, new Vector3(.9f, 1f, .9f), Slate, taper: .1f);
        var stone = Paint.Bake(Material);
        _hoist = Put(new Hoist
        {
            Name = "BaggageHoist", Rise = top - low, Lean = new Vector3(0, 0, zHigh - zLow), Seconds = 26f, Even = .8f, Deck = deck, Stone = stone, Half = 1.45f, Walls = 1f,
            Weight = new Vector3(2.7f, .6f, 1.2f), LowerStone = new Vector3(2.7f, 0, -.9f), UpperStone = new Vector3(2.4f, top - low, zHigh - zLow - 3.4f),
        }, new Transform3D(Basis.Identity, new Vector3(x, low, zLow)));
    }

    // ---- B6: the mail kite of the forecourt -----------------------------------------------------------------------
    private Transform3D _mailAt;
    private Node3D _kite, _stoneBag, _letterBag, _mailReel, _mailCam, _mailLine;
    private Cord _kiteLine;
    private bool _stones = true, _letters = true, _out;
    private float _kiteWay = -1f, _bob;
    private int _load;
    private bool _homeward;
    private Updraft _mailWind;
    private const float Court = 55.06f;
    private static readonly Vector3 KiteRest = new(260.55f, 57.1f, 647.7f), Slit = new(262.3f, 58.5f, 647.75f), Perch = new(269.6f, 51.6f, 657.2f), Balcony = new(269.4f, 49.5f, 657.4f);

    private string Missing()
    {
        if (!Did("trail_b1")) return PartReel;
        if (!Any("trail_b2", "trail_b3")) return PartLine;
        return Any("trail_b4", "trail_b5") ? "" : PartCam;
    }

    private void BagWithNoAddress()
    {
        const string id = "trail_b6";
        // The stand, close to the wall: between it and the house leads the way to the door. One reads it with the wall behind it.
        var at = _mailAt = new Transform3D(new Basis(Vector3.Up, -Pi / 2f), new Vector3(260.55f, Court, 647.7f));
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(new Vector3(0, 0, -.15f), new Vector3(2.5f, .8f, .55f), Pine, rough: .006f);
        Paint.Block(new Vector3(0, .8f, -.15f), new Vector3(2.7f, .07f, .7f), Plank, rough: .004f);
        Paint.Firm = false;
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .3f, .8f, -.3f), new Vector3(s * .3f, 1.75f, -.3f), .04f, .03f, Tar, 6);
        // Weights, in studs: the kite, its bags, and what the sail can carry.
        Paint.Block(new Vector3(0, .28f, .13f), new Vector3(.62f, .4f, .03f), Lime, rough: .003f);
        for (int i = 0; i < 3; i++) Paint.Shaft(new Vector3(-.17f + i * .17f, .48f, .145f), new Vector3(-.17f + i * .17f, .48f, .17f), .05f, .03f, Gold, 8);
        // The frame on the wall: sill, lintel, and a ribbon between them.
        Paint.At = Transform3D.Identity;
        Paint.Firm = true;
        foreach (float z in new[] { 646.75f, 648.75f }) Paint.Block(new Vector3(262.3f, Court, z), new Vector3(.24f, 4.9f, .24f), Tar, rough: .006f);
        Paint.Beam(new Vector3(262.3f, 57.35f, 646.7f), new Vector3(262.3f, 57.35f, 648.8f), .3f, .2f, Pine);
        Paint.Beam(new Vector3(262.3f, 59.85f, 646.5f), new Vector3(262.3f, 59.85f, 649f), .36f, .26f, Pine);
        // The step over the wall from which one leaps after it.
        for (int i = 0; i < 4; i++) Paint.Block(new Vector3(260.32f + i * .42f, Court - .02f, 644.8f), new Vector3(.44f, .27f + .27f * i, 1.5f), Grey * (i % 2 == 0 ? .94f : 1f), rough: .008f);
        Paint.Block(new Vector3(262.95f, Court + 1.12f, 644.8f), new Vector3(1.9f, .12f, 1.5f), Plank, rough: .006f);
        Paint.Beam(new Vector3(262.6f, Court - .9f, 645.3f), new Vector3(263.7f, Court + 1.1f, 645.3f), .14f, .16f, Tar);
        Paint.Beam(new Vector3(262.6f, Court - .9f, 644.3f), new Vector3(263.7f, Court + 1.1f, 644.3f), .14f, .16f, Tar);
        Paint.Firm = false;
        for (int i = 0; i < 12; i++) Paint.Beam(new Vector3(262.3f, 58.5f, 646.87f + i * .147f), new Vector3(262.3f, 58.5f, 646.87f + (i + 1) * .147f), .05f, .12f, i % 2 == 0 ? Red : Chalk);
        foreach (int s in new[] { -1, 1 }) Paint.Tri(new Vector3(263.7f, Court + 1.25f, 644.8f + s * .1f), new Vector3(263.0f, Court + 1.25f, 644.8f + s * .62f), new Vector3(263.15f, Court + 1.25f, 644.8f + s * .1f), s > 0 ? Teal : Gold);
        Flush("MailFrame", 260f, false);
        // The platform on the other side, on long legs over the ledge.
        Paint.Firm = true;
        for (int i = 0; i < 7; i++) Paint.Block(Balcony + new Vector3(-1.5f + i * .5f, -.14f, 0), new Vector3(.48f, .14f, 3.2f), Plank * Paint.Range(.84f, 1.08f), rough: .004f);
        foreach (int s in new[] { -1, 1 })
            foreach (int e in new[] { -1, 1 })
            {
                var top = Balcony + new Vector3(s * 1.5f, -.14f, e * 1.4f);
                Paint.Shaft(On(top.X, top.Z) - Up(.8f), top, .14f, .12f, Tar, 7);
                if (e > 0) Paint.Beam(On(top.X, top.Z) + Up(.6f), Balcony + new Vector3(s * 1.5f, -.4f, -1.3f), .1f, .1f, Pine);
            }
        foreach (var (a, b) in new[] { (new Vector3(1.6f, .95f, -1.5f), new Vector3(1.6f, .95f, 1.6f)), (new Vector3(1.6f, .95f, 1.6f), new Vector3(-1.6f, .95f, 1.6f)) })
        {
            Paint.Beam(Balcony + a, Balcony + b, .09f, .1f, Pine);
            foreach (var p in new[] { a, b }) Paint.Shaft(Balcony + p with { Y = -.1f }, Balcony + p, .05f, .05f, Tar, 6);
        }
        Paint.Firm = false;
        Paint.Ring(Balcony + new Vector3(-.2f, .012f, -.2f), 1.1f, .1f, Chalk, 26);
        Paint.Block(Balcony + new Vector3(1.1f, 0, .9f), new Vector3(.24f, .95f, .24f), Tar, rough: .004f);
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(Balcony + new Vector3(1.1f, .86f, .9f), Balcony + new Vector3(1.1f + s * .22f, .96f, .9f), .035f, .025f, Bronze, 6);
        Flush("MailPlatform", 300f, false, "wood");

        _kite = Put(new Node3D { Name = "MailKite" }, new Transform3D(Basis.Identity, KiteRest));
        _kite.AddChild(Thing("Sail", () => Sail(Paint), 260f));
        Node3D Bag(Color col, int studs, string sign, float z) => Thing("Bag", () =>
        {
            Paint.Shaft(new Vector3(0, -.08f, z), new Vector3(0, .5f, z * .4f), .014f, .014f, Rope, 4);
            Paint.Boulder(new Vector3(0, -.36f, z), .25f, col, 1.1f, 0f, 4, 8);
            Paint.Shaft(new Vector3(0, -.16f, z), new Vector3(0, -.06f, z), .09f, .12f, Rope, 8);
            for (int i = 0; i < studs; i++) Paint.Shaft(new Vector3(-.23f, -.38f, z + (i - (studs - 1) / 2f) * .13f), new Vector3(-.28f, -.38f, z + (i - (studs - 1) / 2f) * .13f), .045f, .028f, Gold, 8);
            Paint.At = new Transform3D(new Basis(Vector3.Up, -Pi / 2f), new Vector3(-.24f, -.24f, z));
            if (sign != "") Signs.Draw(Paint, sign, Vector3.Zero, .16f, Red, Tar);
        }, 200f);
        _kite.AddChild(_stoneBag = Bag(Paint("8d8f8c"), 2, "", -.42f));
        _kite.AddChild(_letterBag = Bag(Lime * .92f, 1, "feather", .42f));
        _kiteLine = Put(new Cord(Red, .016f), Transform3D.Identity);
        _mailReel = Put(Thing("MailReel", () =>
        {
            foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .15f, 0, 0), new Vector3(s * .18f, 0, 0), .17f, .17f, Bronze, 12);
            Paint.Shaft(new Vector3(-.15f, 0, 0), new Vector3(.15f, 0, 0), .07f, .07f, Tar, 9);
        }), at * Shift(-.95f, 1.05f, -.1f));
        _mailLine = Put(Thing("MailLine", () => { for (int i = 0; i < 6; i++) Paint.Shaft(new Vector3(-.15f + i * .05f, 0, 0), new Vector3(-.15f + (i + 1) * .05f, 0, 0), .13f, .13f, i % 2 == 0 ? Red : Chalk, 11); }), at * Shift(-.95f, 1.05f, -.1f));
        _mailCam = Put(Thing("MailCam", Cam), at * new Transform3D(new Basis(Vector3.Right, Pi / 2f), new Vector3(.95f, .98f, .18f)));
        var stoneKnob = Use("StoneBag", at * Shift(-.55f, 0, .8f), "", () => Hang(ref _stones, _stoneBag), () => KiteWaits, 1.2f);
        stoneKnob.Says = () => _stones ? Lang.Key("Take the bag of stones off") : Lang.Key("Hang the bag of stones on");
        stoneKnob.Star = new Vector3(0, 1.75f, -.5f);
        var letterKnob = Use("LetterBag", at * Shift(.55f, 0, .8f), "", () => Hang(ref _letters, _letterBag), () => KiteWaits, 1.2f);
        letterKnob.Says = () => _letters ? Lang.Key("Take the bag of letters off") : Lang.Key("Hang the bag of letters on");
        letterKnob.Star = new Vector3(0, 1.75f, -.5f);
        LeverAt("KiteLever", at * Shift(1.85f, 0, .45f), Lang.Key("Let the kite go"), SendKite, () => KiteWaits).Near = 1.35f;
        Use("Cleat", new Transform3D(Basis.Identity, Balcony + new Vector3(.45f, 0, .5f)), Lang.Key("Loose the cleat"), Loosen, () => _out && _kiteWay < 0f, 1.7f).Star = new Vector3(.65f, 1.2f, .4f);
        Look("KiteLook", at * Shift(0, 0, 1.55f), KiteLook, 1.7f);
        PostAt(id, new Transform3D(new Basis(Vector3.Up, -Pi / 2f), new Vector3(261.35f, Court, 646f)), "drum");
        if (Did(id)) (_stones, _letters) = (false, false);
        _stoneBag.Visible = _stones;
        _letterBag.Visible = _letters;
        FitOut();
        MailWind();
    }

    /// <summary>A kite of two colours with a tail. It flies towards +X.</summary>
    internal static void Sail(Painter paint)
    {
        // The sail faces the way it flies; its tail hangs behind.
        Vector3 top = new(-.35f, 1.15f, 0), low = new(.25f, -.45f, 0), left = new(-.1f, .5f, -.85f), right = new(-.1f, .5f, .85f);
        paint.Face(top, left, low, Vector3.Right * 9f, Lime);
        paint.Face(top, right, low, Vector3.Right * 9f, Red);
        paint.Shaft(top, low, .025f, .025f, Tar, 5);
        paint.Shaft(left, right, .022f, .022f, Tar, 5);
        for (int i = 0; i < 5; i++) paint.Tri(low + new Vector3(-.06f - .12f * i, -.16f - .17f * i, 0), low + new Vector3(-.2f - .12f * i, -.08f - .17f * i, .12f), low + new Vector3(-.2f - .12f * i, -.24f - .17f * i, -.12f), i % 2 == 0 ? Teal : Gold, .4f);
    }

    private bool KiteWaits => !_out && _kiteWay < 0f && !Did("trail_b6");

    private void Hang(ref bool on, Node3D bag)
    {
        on = !on;
        bag.Visible = on;
        Sfx.Play("straw_hit", bag.GlobalPosition, -8f, on ? .9f : 1.2f);
    }

    /// <summary>The parts that have been found elsewhere are where they belong.</summary>
    private void FitOut()
    {
        if (_reel != null) _reel.Visible = Did("trail_b1");
        if (_mailReel == null) return;
        _mailReel.Visible = Did("trail_b1");
        _mailLine.Visible = Any("trail_b2", "trail_b3") && Did("trail_b1");
        _mailCam.Visible = Any("trail_b4", "trail_b5");
        if (_hoist != null || !Did("trail_b4") || !Did("trail_b5")) return;
        BaggageHoist();
        Tell(HoistRuns);
    }

    /// <summary>Beyond the wall a little wind rises from now on, back up to the forecourt.</summary>
    private void MailWind()
    {
        if (_mailWind != null || !Did("trail_b6")) return;
        var foot = On(271.6f, 652.6f);
        _mailWind = Put(new Updraft { Name = "MailWind", Radius = 1.9f, Height = 62.5f - foot.Y, Speed = 7.5f, Gather = 3.5f }, new Transform3D(Basis.Identity, foot));
    }

    private void SendKite()
    {
        string lacks = Missing();
        if (lacks != "")
        {
            Sfx.Play("coffer_locked", _kite.GlobalPosition, -5f, 1f);
            Tell(Lang.T(NoParts, Lang.T(lacks)));
            return;
        }
        _load = 1 + (_stones ? 2 : 0) + (_letters ? 1 : 0);
        (_kiteWay, _homeward) = (0f, false);
        Sfx.Play("glide_open", _kite.GlobalPosition, -2f, .9f);
    }

    private void Loosen()
    {
        (_kiteWay, _homeward, _letters, _letterBag.Visible) = (0f, true, false, false);
        Sfx.Play("rope_cut", Balcony, -6f, 1.4f);
        Sfx.Play("glide_open", _kite.GlobalPosition, -2f, 1.1f);
    }

    private void TickKite(float dt)
    {
        if (!Close(KiteRest, 90f))
        {
            // Nobody waits for it: it goes home.
            if (_out || _kiteWay >= 0f) (_out, _kiteWay, _letterBag.Visible, _stoneBag.Visible) = (false, -1f, _letters, _stones);
            _kite.Position = KiteRest;
            return;
        }
        _bob += dt;
        _kiteLine.Visible = Any("trail_b2", "trail_b3") && Did("trail_b1");
        var goal = _out ? Perch : KiteRest;
        if (_kiteWay >= 0f)
        {
            float before = _kiteWay;
            _kiteWay += dt / (_homeward ? 5f : _load == 2 ? 5.5f : 3.4f);
            float t = Min(1f, _kiteWay);
            Vector3[] way = _homeward ? new[] { Perch, Perch + new Vector3(-1f, 6f, -2f), new Vector3(263.5f, 62.4f, 649f), new Vector3(260.8f, 60.4f, 647.8f), KiteRest }
                : _load switch
                {
                    2 => new[] { KiteRest, KiteRest + new Vector3(.6f, .9f, 0), Slit, new Vector3(265f, 57.4f, 651f), Perch + Up(1.2f), Perch },
                    1 => new[] { KiteRest, KiteRest + new Vector3(.5f, 2f, 0), Slit + new Vector3(-.55f, 1.35f, 0), Slit + new Vector3(-1.2f, .9f, 0), KiteRest },
                    3 => new[] { KiteRest, KiteRest + new Vector3(.5f, .3f, 0), Slit + new Vector3(-.7f, -1.05f, 0), Slit + new Vector3(-1.3f, -1.2f, 0), KiteRest },
                    _ => new[] { KiteRest, KiteRest + new Vector3(.3f, .5f, 0), KiteRest + new Vector3(.4f, .1f, 0), KiteRest },
                };
            goal = Along(way, t);
            if (_load is 1 or 3 && !_homeward && before < .5f && _kiteWay >= .5f) Sfx.Play("straw_hit", _kite.GlobalPosition, 0f, .8f);
            if (t >= 1f)
            {
                _kiteWay = -1f;
                if (_homeward)
                {
                    (_out, _homeward) = (false, false);
                    Solve("trail_b6", KiteRest + Up(.6f), MailRuns);
                    MailWind();
                }
                else if (_load == 2) { _out = true; Sfx.Play("stone_lock", Perch, 0f, 1.2f); Tell(KiteOver); }
                else Tell(_load == 4 ? TooHeavy : _load == 3 ? TooLow : TooLight);
            }
        }
        _kite.Position = goal + new Vector3(0, .05f * Sin(_bob * 2.2f), 0);
        _kite.Rotation = new Vector3(.08f * Sin(_bob * 1.7f), 0, .06f * Sin(_bob * 2.3f));
        _kiteLine.Span(_mailAt * new Vector3(-.95f, 1.1f, -.1f), _kite.GlobalPosition + _kite.GlobalBasis * new Vector3(.05f, .3f, 0));
    }
}
