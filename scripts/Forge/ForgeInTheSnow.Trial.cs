using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Mill;
using HeroQuest.Monastery;
using HeroQuest.Weights;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Forge;

// The trial: 08 Anvil at the rail, 09 Rings in wool, 10 Crooked ranks, 11 Smokestack, 20 Old quiver, and the flue down to 12.
public partial class ForgeInTheSnow
{
    // [texts]
    private const string AnvilWords = "The warden turns the spear in both hands, once, and lays it on the anvil with the haft towards you. On loan, says the gesture. Try it.";
    private const string RanksWords = "Three rings, and the middle one stands on a cart beside its rail. From the step, one sees which way it has to go.";
    private const string StackWords = "Warm air stands in the shaft like a pillar. It ends halfway up, where a damper lies across it. On the damper hangs a feather.";
    // [/texts]

    private RingTarget Ring(string name, Vector3 at, float yaw, float chain = 0f, float post = 0f, bool wool = false) => _m.Put(new RingTarget { Name = name, Chain = chain, Post = post, Wool = wool }, at, yaw);

    private RingRow Row(string name, bool done, string advice, params RingTarget[] rings)
    {
        var row = new RingRow { Name = name, Rings = rings, Done = done, Advice = advice };
        _m.Put(row, Vector3.Zero);
        if (done) foreach (var ring in rings) ring.Keep();
        return row;
    }

    /// <summary>08: the first time that somebody is there. The Smith lays the spear on the anvil.</summary>
    private void AnvilAtTheRail()
    {
        _m.Open("AnvilAtTheRail");
        _m.Shell(-8, 7, Hall, 9.4f, -7, 7, White, new Hole[] { new('E', 0, 3, Hall, 4), new('W', 0, 3, Hall, 4) }, floorTint: Flag);
        _m.Frame(V(7, Hall, 0), -Pi / 2f);
        _m.Frame(V(-8, Hall, 0), Pi / 2f, sign: Robe);
        bool taken = Did("spear") || Did("loose");
        var gate = Door("LaneGate", V(-8.5f, Hall, 0), true, taken);
        var anvil = V(-.6f, Hall, -2.2f);
        Paint.Shaft(anvil, anvil + Up(.62f), .55f, .46f, Mason.Oak * .8f, 12);
        Paint.Block(anvil + Up(.62f), V(.7f, .3f, .5f), Mason.Iron * 1.2f, rough: .006f);
        Paint.Block(anvil + Up(.9f), V(1.7f, .3f, .62f), Mason.Iron * 1.35f, rough: .006f, taper: -.06f);
        Paint.Shaft(anvil + V(.8f, 1.06f, 0), anvil + V(1.45f, 1.12f, 0), .2f, .03f, Mason.Iron * 1.3f, 10);
        _m.Solid(anvil, V(1.7f, 1.2f, .7f));
        // It lies across the anvil, with the haft towards the door.
        _m.Put(new Keepsake { Name = "Spear", Id = "spear", Event = Prefix + "spear", Lift = 0f, Floats = false }, anvil + V(.75f, 1.27f, -.1f)).Rotation = new Vector3(0, .16f, Pi / 2f);
        Keeper("AnvilSmith", V(-.6f, Hall, -4.3f), 0, "Offer", () => !Did("warden") && !Did("wool"));
        _m.Put(new Sight { Name = "AnvilSight", Words = AnvilWords, Near = 1.9f }, anvil + V(2.4f, .3f, .9f));
        if (!taken)
            _watch += () =>
            {
                if (gate.IsOpen || !Did("spear") || Hero(this) is not { } hero || hero.Current == Player.PlayerController.State.Find) return;
                Mark("loose");
                gate.Open();
                Music.Sting("solved");
                Overlay.Whisper("The warden nods towards the west. Something soft drops to the floor there, twice.");
            };
        // His workshop: a small hearth, hammers by size, spear heads in a row.
        Paint.Block(V(-6.6f, Hall, -5.8f), V(2.4f, .9f, 2f), Basalt, rough: .02f);
        _m.Solid(V(-6.6f, Hall, -5.8f), V(2.4f, .9f, 2f));
        Embers(V(-6.6f, Hall + .95f, -5.8f), .9f, 16);
        VaultKit.Light(_m.Room, V(-6f, Hall + 2f, -5f), VaultKit.Flame, 9f, 2.2f);
        for (int i = 0; i < 6; i++) { float x = 2f + i * .62f; Paint.Shaft(V(x, Hall + 1.3f, -6.8f), V(x, Hall + 2.2f + .1f * i, -6.8f), .03f, .03f, Mason.Pine, 6); Paint.Block(V(x, Hall + 2.2f + .1f * i, -6.8f), V(.2f + .05f * i, .16f + .03f * i, .16f), Mason.Iron * 1.2f, rough: .003f); }
        for (int i = 0; i < 5; i++) { float x = -4f + i * .8f; Paint.Face(V(x - .1f, Hall + 1.9f, 6.9f), V(x + .1f, Hall + 1.9f, 6.9f), V(x, Hall + 2.5f, 6.9f), V(x, Hall + 2f, 9f), Mason.Iron * 1.6f); Paint.Shaft(V(x, Hall + 1.6f, 6.92f), V(x, Hall + 1.95f, 6.92f), .035f, .03f, Bronze, 6); }
        Paint.Block(V(-2.4f, Hall + 1.5f, 6.9f), V(4.6f, .1f, .24f), Mason.Oak, rough: .006f);
        // He draws what he is going to make: on the wall hang five lines, and a point.
        Picture(V(3.4f, Hall + 2.6f, 6.94f), Pi, 1.3f, .9f, p =>
        {
            for (int i = 0; i < 5; i++) Disc(p, -.95f + i * .47f, 0, .17f, .01f, TheSink.Signs[i].SrgbToLinear(), 14);
            Stroke(p, -1.15f, 0, 1.15f, 0, .03f, .02f, Cream);
        });
        Lamps((V(-8, 4.8f, 4), Vector3.Right), (V(7, 4.8f, -4), Vector3.Left));
        Frostlight(V(7, 4.8f, 4), Vector3.Left);
        Pall(V(0, 8.2f, -6.94f), 0, 2f, 3.4f, Robe * .6f);
        Jug(V(5.8f, Hall, 5.8f), true);
        Jug(V(-7, Hall, 5.8f));
        Rest("AnvilRest", V(4, Hall, 0), Pi / 2f, V(4, 3, 5));
        _m.Close();
    }

    /// <summary>09: a lane, and at first only two bags of wool.</summary>
    private void RingsInWool()
    {
        _m.Open("RingsInWool");
        _m.Shell(-38, -9, Hall, 8.6f, -6, 6, White, new Hole[] { new('E', 0, 3, Hall, 4), new('W', 0, 3, Hall, 4) }, floor: Surface.PlanksX, floorTint: Mason.Oak);
        _m.Frame(V(-9, Hall, 0), -Pi / 2f);
        _m.Frame(V(-38, Hall, 0), Pi / 2f, sign: Robe);
        bool done = Did("wool");
        var gate = Door("WoolGate", V(-38.5f, Hall, 0), true, done);
        const float eye = Hall + 1.5f;
        Mark_(V(-12, Hall, -2.6f), Vector3.Left);
        Mark_(V(-12, Hall, 2.8f), Vector3.Left);
        var two = Row("TwoBags", done, Lang.Key("Both of them with one throw. Aim at the middle of the first and do not lift the point."), Ring("Bag1", V(-17.6f, eye, -2.6f), Pi / 2f, post: 1.5f, wool: true), Ring("Bag2", V(-22.6f, eye, -2.6f), Pi / 2f, post: 1.5f, wool: true));
        var three = Row("ThreeBags", done, Lang.Key("Three of them hang in one line. Whoever stands on the mark sees only the first."), Ring("Bag3", V(-18.6f, eye, 2.8f), Pi / 2f, 5.4f, wool: true), Ring("Bag4", V(-24.6f, eye, 2.8f), Pi / 2f, 5.4f, wool: true), Ring("Bag5", V(-30.6f, eye, 2.8f), Pi / 2f, 5.4f, wool: true));
        void Pass()
        {
            if (!two.Done || !three.Done) { Sfx.Play("bell_small", V(-20, eye, 0), 0f, .8f); return; }
            Mark("wool");
            gate.Open();
            Music.Sting("solved");
        }
        two.Pierced += Pass;
        three.Pierced += Pass;
        // Wool on the walls, so that a point that misses finds something soft.
        foreach (int s in new[] { -1, 1 })
            for (int i = 0; i < 12; i++) for (int j = 0; j < 2; j++) Paint.Block(V(-15.4f - i * 1.9f, Hall + .2f + j * 1.5f, s * 5.86f), V(1.84f, 1.44f, .3f), Paint("cfc3a8") * Paint.Range(.78f, .98f), rough: .05f);
        for (int s = -1; s <= 1; s += 2) for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) Paint.Block(V(-37.84f, Hall + .2f + j * 1.5f, s * (2.9f + i * 1.9f)), V(.3f, 1.44f, 1.84f), Paint("cfc3a8") * Paint.Range(.78f, .98f), rough: .05f);
        for (int i = 0; i < 6; i++) Paint.Beam(V(-11f - i * 5f, 8.2f, -6), V(-11f - i * 5f, 8.2f, 6), .4f, .5f, Tar);
        for (int i = 0; i < 4; i++) _m.Sconce(V(-13f - i * 7f, 4.6f, i % 2 == 0 ? -6 : 6), i % 2 == 0 ? Vector3.Back : Vector3.Forward, 10f, 1.6f);
        Jug(V(-10, Hall, 5));
        Jug(V(-36.6f, Hall, 5), true);
        Rest("LaneRest", V(-10.6f, Hall, 0), Pi / 2f, V(3, 3, 8));
        _m.Close();
    }

    /// <summary>10: three rings that are not in line. The middle one has to be pushed.</summary>
    private void CrookedRanks()
    {
        _m.Open("CrookedRanks");
        _m.Shell(-58, -39, Hall, 10, -18, 6, White, new Hole[] { new('E', 0, 3, Hall, 4), new('N', -48.5f, 3, Hall, 4) }, floorTint: Flag);
        _m.Frame(V(-39, Hall, 0), -Pi / 2f);
        _m.Frame(V(-48.5f, Hall, -18), 0, sign: Robe);
        const float line = -11f, step = 1.2f, high = Hall + step + 1.48f;
        bool done = Did("ranks");
        _m.Ledge(-42.6f, -39, -13, -9, Hall, Hall + step, tint: Flag);
        _m.Stair(V(-40.8f, Hall, -6.4f), V(-40.8f, Hall + step, -9f), 2.6f, tint: Rough);
        Mark_(V(-40.8f, Hall + step, line), Vector3.Left, 1.2f);
        var cart = _m.Put(new PushBlock { Name = "RankCart", Size = 1.4f }, V(-51.8f, Hall + .02f, done ? line : -5.8f));
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Beam(V(-51.8f + s * .92f, Hall + .17f, -12.6f), V(-51.8f + s * .92f, Hall + .17f, -4f), .3f, .34f, Mason.Iron);
            _m.Solid(V(-51.8f + s * .92f, Hall, -8.3f), V(.3f, .36f, 8.6f));
        }
        Paint.Block(V(-51.8f, Hall, line - 1.08f), V(1.6f, .7f, .7f), Mason.Iron * 1.2f, rough: .01f);
        _m.Solid(V(-51.8f, Hall, line - 1.08f), V(1.6f, .7f, .7f));
        Paint.Quad(V(-51.1f, Hall + .015f, line - .06f), V(-50.9f, Hall + .015f, line - .06f), V(-50.9f, Hall + .015f, line + .06f), V(-51.1f, Hall + .015f, line + .06f), Robe);
        var middle = new RingTarget { Name = "Rank2", Post = high - Hall - 1.4f, Position = Up(high - Hall - .02f), Rotation = new Vector3(0, Pi / 2f, 0) };
        cart.AddChild(middle);
        var row = Row("Ranks", done, Lang.Key("The point flies straight. As long as one of them stands beside the line, nobody hits all three."), Ring("Rank1", V(-46.6f, high, line), Pi / 2f, 10f - high), middle, Ring("Rank3", V(-56.6f, high, line), Pi / 2f, 10f - high));
        row.Pierced += () =>
        {
            Mark("ranks");
            _low.SetActive(true);
            Music.Sting("solved");
            Overlay.Whisper("Overhead a flap falls open, and in the shaft next door the air begins to climb.");
        };
        _m.Put(new Sight { Name = "RanksSight", Words = RanksWords, Near = 2f }, V(-43.6f, Hall + .3f, -8f));
        for (int i = 0; i < 4; i++) Paint.Beam(V(-58, 9.6f, -15f + i * 6f), V(-39, 9.6f, -15f + i * 6f), .44f, .54f, Tar);
        for (int j = 0; j < 3; j++) for (int i = 0; i < 4; i++) Paint.Block(V(-57.84f, Hall + .2f + j * 1.5f, -14f + i * 1.9f), V(.3f, 1.44f, 1.84f), Paint("cfc3a8") * Paint.Range(.78f, .98f), rough: .05f);
        Lamps((V(-58, 5, 2), Vector3.Right), (V(-44, 5, 6), Vector3.Forward), (V(-39, 5.6f, -16), Vector3.Left));
        Frostlight(V(-55, 5, -18), Vector3.Back);
        Pall(V(-52, 8.4f, 5.94f), Pi, 1.8f, 4f, Robe * .6f);
        Jug(V(-57, Hall, 5), true);
        Jug(V(-40, Hall, 5));
        Rest("RanksRest", V(-41, Hall, 0), Pi / 2f, V(3, 3, 6));
        _m.Close();
    }

    private Updraft _low, _high;
    private static readonly Vector3 Shaft = new(-48.5f, Hall, -29);
    private const float ShaftR = 8f, ShelfA = 9f, ShelfB = 17f, Niche_ = 12.6f;

    /// <summary>11: a shaft full of warm air, two shelves, and three rings that only line up from the upper one.</summary>
    private void Smokestack()
    {
        _m.Open("Smokestack");
        Neck(Shaft, ShaftR, 1, 2f);
        Neck(Shaft + Up(ShelfB), ShaftR, 0, 1.5f, .1f);

        const float tall = 27f;
        Drum(Shaft, ShaftR, tall, new[] { (Pi / 2f, 3.4f, 0f, 4.6f), (0f, 3.4f, ShelfB, 4.4f), (-Pi / 2f, 3.4f, Niche_, 4.4f) }, Brick, Brick * .82f, 40, 2.6f);
        _m.Box(Shaft.X - 9, Shaft.X + 9, Hall - 1f, Hall, Shaft.Z - 9, Shaft.Z + 9, Surface.Stone, Coal, "Floors", "T");
        _m.Box(Shaft.X - 9, Shaft.X + 9, Hall + tall, Hall + tall + 1f, Shaft.Z - 9, Shaft.Z + 9, Surface.Boards, Night, "Walls", "B");
        Paint.Ring(Shaft + Up(.02f), 3f, 3f, Night, 36);
        Paint.Ring(Shaft + Up(.03f), 3.1f, .24f, Bronze, 40);
        for (int i = 0; i < 7; i++) Paint.Beam(Shaft + V(-3f + i, .04f, -Sqrt(Max(.1f, 9f - (i - 3f) * (i - 3f)))), Shaft + V(-3f + i, .04f, Sqrt(Max(.1f, 9f - (i - 3f) * (i - 3f)))), .1f, .06f, Mason.Iron);
        Round(Shaft + Up(ShelfA), 4.7f, ShaftR + .1f, .5f, Flag, Pi - .95f, Pi + .95f);
        Round(Shaft + Up(ShelfB), 4.7f, ShaftR + .1f, .5f, Flag, -1.15f, 1.15f);
        foreach (var (y, from, to) in new[] { (ShelfA, Pi - .8f, Pi + .8f), (ShelfB, -1f, 1f) })
            for (int i = 0; i < 5; i++) { float a = Lerp(from, to, i / 4f); Paint.Beam(Shaft + Radial(a) * ShaftR + Up(y - 1.9f), Shaft + Radial(a) * 5.2f + Up(y - .5f), .22f, .26f, Mason.Iron); }
        bool ranks = Did("ranks"), open = Did("damper"), done = Did("stack");
        _low = _m.Put(new Updraft { Name = "LowWind", Radius = 3f, Height = 11.4f, Speed = 8f, Gather = 5f, Active = ranks && !open }, Shaft + Up(.1f));
        _high = _m.Put(new Updraft { Name = "HighWind", Radius = 3f, Height = 20.4f, Speed = 8.5f, Gather = 5f, Active = open }, Shaft + Up(.1f));
        // The damper lies across the shaft and folds away when its feather is struck.
        var flap = _m.Put(new Node3D { Name = "Damper" }, Shaft + V(3.2f, 13.6f, 0));
        flap.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { for (int i = 0; i < 12; i++) { float a = i * Tau / 12f, b = (i + 1) * Tau / 12f; Paint.Face(V(-3.2f, 0, 0), V(-3.2f + Cos(a) * 3.1f, 0, Sin(a) * 3.1f), V(-3.2f + Cos(b) * 3.1f, 0, Sin(b) * 3.1f), V(-3.2f, -1f, 0), Mason.Iron * (i % 2 == 0 ? 1.1f : .9f)); Paint.Face(V(-3.2f, -.1f, 0), V(-3.2f + Cos(a) * 3.1f, -.1f, Sin(a) * 3.1f), V(-3.2f + Cos(b) * 3.1f, -.1f, Sin(b) * 3.1f), V(-3.2f, 1f, 0), Mason.Iron * .8f); } Paint.Shaft(V(-.1f, 0, -1.6f), V(-.1f, 0, 1.6f), .12f, .12f, Bronze, 8); }) });
        flap.Rotation = new Vector3(0, 0, open ? -1.4f : 0f);
        Paint.Beam(Shaft + V(ShaftR, 13.6f, 0), Shaft + V(3.2f, 13.6f, 0), .2f, .2f, Mason.Iron);
        Plume("DamperFeather", Shaft + V(7.2f, 12.2f, 0), -Pi / 2f, () =>
        {
            Mark("damper");
            CreateTween().TweenProperty(flap, "rotation:z", -1.4f, .8f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
            _low.SetActive(false);
            _high.SetActive(true);
            Sfx.Play("gate_open", Shaft + Up(13f), 0f, .8f);
        }, 1.35f, true, open);
        // Three rings on one line, seen from the upper shelf.
        Vector3 from_ = Shaft + V(5.9f, ShelfB + 1.5f, 0), way = V(-1f, -.4f, 0).Normalized();
        RingTarget Hung(int i, float s)
        {
            var at = from_ + way * s;
            var ring = Ring($"Stack{i}", at, Pi / 2f, Hall + tall - at.Y);
            return ring;
        }
        var row = Row("StackRow", done, Lang.Key("From here they stand behind one another, one lower than the next. Follow the line down, and throw along it."), Hung(1, 4.4f), Hung(2, 8.2f), Hung(3, 12f));
        Mark_(Shaft + V(6.2f, ShelfB, 0), Vector3.Left, .6f);
        var gate = Door("FlueGate", Shaft + V(ShaftR + .6f, ShelfB, 0), true, done);
        row.Pierced += () => { Mark("stack"); gate.Open(); Music.Sting("solved"); };
        _m.Put(new Sight { Name = "StackSight", Words = StackWords, Near = 2.2f }, Shaft + V(0, .3f, 5.4f));
        _m.Put(new ArrowRack { Fills = 30 }, Shaft + Radial(Pi + .7f) * 7.2f + Up(ShelfA), Pi / 2f);
        _m.Put(new ArrowRack { Fills = 30 }, Shaft + Radial(Pi / 2f + .8f) * 7.2f);
        foreach (var (a, y) in new[] { (.9f, 3.4f), (2.4f, 3.4f), (Pi - .5f, 12.4f), (Pi + .5f, 12.4f), (.6f, 20.4f), (-.6f, 20.4f), (2.2f, 17f), (-2.2f, 17f), (-1.1f, 15f) }) _m.Sconce(Shaft + Radial(a) * ShaftR + Up(y), -Radial(a), 11f, 1.7f);
        _m.Shine(Shaft + V(1, tall - .4f, 1), Shaft, 24f, 10f, new Color(1f, .8f, .55f), 2.4f);
        Rest("StackRest", Shaft + V(0, 0, 6.4f), 0, V(4, 3, 3));
        Rest("StackShelf", Shaft + Radial(Pi) * 6.6f + Up(ShelfA), -Pi / 2f, V(3, 3, 6));
        Rest("StackTop", Shaft + V(6.6f, ShelfB, 0), Pi / 2f, V(3, 3, 6));
        _m.Close();
    }

    /// <summary>20: a niche above the pillar of air. Somebody has hung his quiver away for good.</summary>
    private void OldQuiver()
    {
        _m.Open("OldQuiver");
        float y = Hall + Niche_, x = Shaft.X;
        _m.Shell(x - 4.5f, x + 4.5f, y, y + 6f, -48, -39, Rough, new Hole[] { new('S', x, 3, y, 4) }, Surface.Stone, floorTint: Cinder);
        // The passage from the smokestack: a floor, two sides that reach behind the round wall, a ceiling a little below its
        // stones, and the wall of the niche as one sees it from here.
        const float high = 4.36f;
        _m.Box(x - 1.7f, x + 1.7f, y - 1f, y, -38.5f, -36.6f, Surface.Stone, Flag, "Floors", "TSEWB");
        foreach (int s in new[] { -1, 1 })
        {
            _m.Box(x + (s < 0 ? -2.6f : 1.7f), x + (s < 0 ? -1.7f : 2.6f), y - 1f, y + high, -38.5f, -37f, Surface.Stone, Rough, "Walls", s < 0 ? "ES" : "WS");
            _m.Box(x + (s < 0 ? -1.7f : 1.5f), x + (s < 0 ? -1.5f : 1.7f), y, y + high, -39, -38.5f, Surface.Stone, Rough, "", "S");
        }
        _m.Box(x - 1.5f, x + 1.5f, y + 4f, y + high, -39, -38.5f, Surface.Stone, Rough, "", "S");
        _m.Box(x - 1.7f, x + 1.7f, y + high, y + high + .3f, -38.5f, -37.02f, Surface.Stone, Rough, "Walls", "SB");
        _m.Frame(V(x, y, -39), Pi);
        bool cut = Did("quiver");
        // Bars, and behind them a line in a sleeve. The wall behind it is wood.
        Bars(V(x - 2.7f, y, -42.6f), 3.6f, 3.6f, false);
        Bars(V(x + 3.3f, y, -42.6f), 2.4f, 3.6f, false);
        var gate = Door("QuiverGate", V(x + .6f, y, -42.6f), false, cut, Gate.Make.Grille);
        Paint.Block(V(x, y + 4f, -42.6f), V(9f, 2f, .3f), Basalt, rough: .01f);
        _m.Solid(V(x, y + 4f, -42.6f), V(9f, 2f, .3f));
        var tie = _m.Put(new Lashing { Name = "QuiverTie", Sleeved = true, High = 5.8f, Cut = cut }, V(x - 2.6f, y, -45));
        for (int i = 0; i < 9; i++) Paint.Block(V(x - 4f + i, y, -47.94f), V(.96f, 5.9f, .14f), Mason.Oak * Paint.Range(.7f, .95f), rough: .012f);
        tie.Parted += () => { Mark("quiver"); gate.Open(); Sfx.Play("chain_run", V(x, y + 3, -45), -6f, 1.3f); };
        _m.Put(new Coffer { Name = "QuiverCoffer", Id = Prefix + "coffer_quiver", Arrows = 30, Holds = new[] { "bread:2", "sunwort" } }, V(x + 2.6f, y, -46.4f));
        Paint.Shaft(V(x + 1f, y + 1.6f, -47.7f), V(x + 1.2f, y + 2.6f, -47.7f), .16f, .2f, Leather, 9);
        for (int i = 0; i < 5; i++) Paint.Shaft(V(x + 1.14f + i * .05f, y + 2.5f, -47.7f), V(x + 1.2f + i * .06f, y + 3f, -47.66f), .014f, .014f, Mason.Pine, 4);
        _m.Sconce(V(x + 4.5f, y + 2.8f, -44.6f), Vector3.Left, 8f, 1.5f);
        _m.Sconce(V(x - 4.5f, y + 2.8f, -41), Vector3.Right, 8f, 1.4f);
        Rest("QuiverRest", V(x, y, -40.4f), 0, V(4, 3, 2.4f));
        _m.Close();
    }

    /// <summary>The old flue leads from the upper shelf down below the whole house. Whoever likes glides.</summary>
    private void OldFlue()
    {
        _m.Open("OldFlue");
        const float top = Hall + ShelfB, z = -29f;
        _m.Shell(-38, 1, Shop, top + 5f, z - 2f, z + 2f, Rough, new Hole[] { new('W', z, 3, top, 4), new('E', z, 3, Shop, 4) }, Surface.Stone, floorTint: Cinder);
        _m.Ledge(-38, -35.4f, z - 2f, z + 2f, Shop, top, tint: Flag);

        // Three flights with a landing between them.
        float[] xs = { -35.4f, -24.6f, -22.6f, -11.8f, -9.8f, 1f }, ys = { top, Lerp(top, Shop, 1 / 3f), Lerp(top, Shop, 1 / 3f), Lerp(top, Shop, 2 / 3f), Lerp(top, Shop, 2 / 3f), Shop };
        for (int i = 0; i < 6; i += 2) _m.Stair(V(xs[i + 1] - (i == 4 ? 1f : 0f), ys[i + 1], z), V(xs[i], ys[i], z), 3.9f, tint: Rough);
        for (int i = 1; i < 5; i += 2) _m.Ledge(xs[i] - .05f, xs[i + 1] + .05f, z - 2f, z + 2f, Shop, ys[i], tint: Flag);
        for (int i = 0; i < 9; i++) { float t = i / 8f, x = Lerp(-34f, -2f, t), y = Lerp(top, Shop, t) + 3.4f; _m.Sconce(V(x, y, i % 2 == 0 ? z - 2f : z + 2f), i % 2 == 0 ? Vector3.Back : Vector3.Forward, 10f, 1.5f); }
        for (int i = 0; i < 30; i++) { float x = Paint.Range(-37f, 0f); Paint.Block(V(x, Lerp(top, Shop, (x + 35.4f) / 36.4f) + Paint.Range(4f, 8f), i % 2 == 0 ? z - 1.96f : z + 1.96f), V(Paint.Range(.8f, 2f), Paint.Range(.5f, 1.6f), .06f), Coal, rough: .03f); }
        _m.Close();
        // Where the soot has come down.
        _m.Open("SootRoom");
        _m.Shell(2, 17, Shop, -2, -31, -20.5f, Rough, new Hole[] { new('W', z, 3, Shop, 4), new('S', 14, 3, Shop, 4) }, Surface.Stone, floor: Surface.Stone, floorTint: Cinder);
        _m.Shell(12.3f, 15.7f, Shop, Shop + 4.6f, -19.5f, -16, Rough, new Hole[] { new('N', 14, 3, Shop, 4), new('S', 14, 3, Shop, 4) }, Surface.Stone);
        _m.Frame(V(2, Shop, z), Pi / 2f);
        _m.Frame(V(14, Shop, -20.5f), Pi, sign: Robe);
        foreach (var (x, zz, r) in new[] { (15f, -29f, 1.8f), (4f, -22.6f, 1.5f), (15.8f, -25f, 1f) }) for (int i = 0; i < 12; i++) Paint.Boulder(V(x, Shop, zz) + Radial(i * 2.4f) * r * Sqrt(i / 12f) + Up(.6f * (1f - i / 12f)), Paint.Range(.25f, .55f), Coal * Paint.Range(.9f, 1.5f), .8f, 0f, 2, 6, true);
        for (int i = 0; i < 3; i++) _m.Pillar(6f + i * 3.6f, -24.4f, Shop, -2, .7f, true);
        Lamps((V(2, -4.6f, -24), Vector3.Right), (V(17, -4.6f, -23), Vector3.Left), (V(9, -4.6f, -31), Vector3.Back));
        Jug(V(3, Shop, -30), true);
        Jug(V(16, Shop, -21.6f));
        _m.Put(new ArrowRack { Fills = 30 }, V(2.8f, Shop, -25), Pi / 2f);
        Rest("SootRest", V(5, Shop, -28), Pi, V(4, 3, 4));
        _m.Close();
    }
}
