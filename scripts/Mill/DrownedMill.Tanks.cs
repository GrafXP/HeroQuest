using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Foes;
using HeroQuest.Monastery;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Mill;

// 11 Winding house, 12 Measuring loft, 13 Eight measures, 14 Two empty boats, 21 Flour ghost, 15 Paired runners, and the winch back to 03.
public partial class DrownedMill
{
    // [texts]
    private const string ChalkWords = "A drawing in chalk, half wiped away: the small tank, with two measures in it, and an arrow at the empty stripe.";
    private const string BoatsWords = "Two halves of a ferry. Between them, at the fourth stripe, a line of brass runs through both tanks.";
    private const string TankName = "Eight measures";
    private const string TankMood = "Somebody has sawn a ferry in two. Each half floats by itself, and neither of them gets anywhere.";
    private const string TankTask = "Bring both halves of the ferry up to the golden line: 4 measures of water in tank 8, and 4 in tank 5. Turn the wheel to choose the tank from which the pump draws. That tank shines. Then shoot the target of the tank into which the water has to go. The pump never stops halfway: it runs until the one is empty or the other is full. The red stone starts over.";
    private const string TankHint = "4 cannot be measured in one go. But a full tank 5 is only 1 too much. Pour from it into tank 3 at a moment when just 1 more fits in there. So first 2 measures have to be waiting in tank 3. And where do 2 come from? The model next door has shown it: 5 poured into 3 leaves 2 behind.";
    private const string NeedOutlet = "The outlet of tank 3: it is lashed shut, behind the bars on the left, and the pump cannot draw from there. Throw the axe from the amber boot prints into the rings, go to the blue boot prints and call it back.";
    private const string NeedLift = "The lift up to the ferry: it is locked, and comes free when tank 3 has been full to the brim once.";
    private static readonly string[] DrawFrom = { "Let the pump draw from tank 8", "Let the pump draw from tank 5", "Let the pump draw from tank 3" };
    private const string SameTank = "The pump draws from this very tank. Shoot another target, or choose another tank at the wheel.";
    private const string EmptyTank = "The tank from which the pump draws is empty. Choose another one at the wheel.";
    private const string FullTank = "This tank is full to the brim. Nothing more goes in.";
    private const string StartOver = "The water runs back. All 8 measures are in tank 8 again.";
    // [/texts]

    /// <summary>One of those who stayed too long still winds his chain.</summary>
    private void WindingHouse()
    {
        _m.Open("WindingHouse");
        _m.Shell(-12, 12, Quay, 11, 5, 27, Lime, new Hole[] { new('N', -4, 3, Quay, 4), new('S', 0, 3, Quay, 4) });
        _m.Frame(V(-4, Quay, 5), 0);
        _m.Frame(V(0, Quay, 27), Pi, sign: Pond);
        var door = Door("LoftDoor", V(0, Quay, 27.5f), false, Did("brake"));
        var room = _m.Room;
        bool woken = Did("brake");
        VaultKit.Trigger(room, new BoxShape3D { Size = V(22, 4, 17) }, V(0, Quay + 2f, 17.4f)).BodyEntered += _ =>
        {
            if (woken) return;
            woken = true;
            Callable.From(() => Foe.Put(room, "deckhand", V(0, Quay + .05f, 20.4f), Pi).Name = "WindingDeckhand").CallDeferred();
        };
        var brake = _m.Put(new Brake { Name = "PumpBrake", Does = Lang.Key("Release the pump"), Sign = Pond, Released = Did("brake") }, V(6.4f, Quay, 27), Pi);
        brake.Let += () =>
        {
            Mark("brake");
            Sfx.Play("water_rise", V(0, Quay, 34), 0f);
            var lift = CreateTween();
            lift.TweenInterval(1f);
            lift.TweenCallback(Callable.From(() => { door.Open(); Music.Sting("solved"); }));
        };
        // Two drums of chain as high as the hero.
        foreach (int s in new[] { -1, 1 })
        {
            var at = V(s * 9.6f, Quay + 1.9f, 23.6f);
            for (int i = 0; i < 9; i++) Paint.Shaft(at + V(0, 0, -1.3f + i * .29f), at + V(0, 0, -1.05f + i * .29f), 1.25f, 1.25f, Mason.Iron * (i % 2 == 0 ? 1.2f : .85f), 16);
            // A dark core below the chain, and the axle it turns on, from one support to the other.
            Paint.Shaft(at + V(0, 0, -1.45f), at + V(0, 0, 1.45f), 1.16f, 1.16f, Mason.Iron * .45f, 16);
            Paint.Shaft(at + V(0, 0, -1.98f), at + V(0, 0, 1.98f), .2f, .2f, Mason.Iron, 10);
            foreach (int e in new[] { -1, 1 }) { Paint.Shaft(at + V(0, 0, e * 1.4f), at + V(0, 0, e * 1.6f), 1.7f, 1.7f, Mason.Oak, 18); Paint.Block(at + V(0, -1.9f, e * 1.75f), V(1.6f, 2.2f, .24f), Tar_, taper: .3f, rough: .006f); }
            _m.Solid(at - Up(1.9f), V(3.4f, 3.6f, 3.8f));
        }
        for (int i = 0; i < 4; i++) { float a = i * Tau / 4f + .6f; Paint.Ring(V(0, Quay + .012f, 16.6f), 7.4f - i * .12f, .05f, Mason.Iron, 60); }
        foreach (float x in new[] { -12f, 12f }) foreach (float z in new[] { 9f, 18f }) _m.Sconce(V(x, Quay + 3.6f, z), x < 0 ? Vector3.Right : Vector3.Left, 9f, 1.5f);
        _m.Window(V(-11.98f, 5.4f, 13.5f), Pi / 2f, 1.8f, 4f);
        _m.Shine(V(-11, 9.6f, 13.5f), V(2, Quay, 17), 34f, 6f, new Color(1f, .9f, .7f), 2.2f);
        for (int i = 0; i < 5; i++) Paint.Beam(V(-12, 10.7f, 7f + i * 4.6f), V(12, 10.7f, 7f + i * 4.6f), .4f, .55f, Tar_);
        Pennant(V(-6.6f, 9.4f, 26.95f), Pi, 1.6f, 5f, Amber);
        foreach (var (x, z) in new[] { (10.8f, 6.2f), (-10.8f, 6.2f) }) Barrel(V(x, Quay, z));
        Jug(V(9.6f, Quay, 6f), true);
        Jug(V(-9.6f, Quay, 6f), true);
        Rest("WindingRest", V(-4, Quay, 7.4f), Pi, V(5, 3, 3));
        _m.Close();
    }

    /// <summary>The rule of the pump, on a table: it never stops halfway.</summary>
    private void MeasuringLoft()
    {
        _m.Open("MeasuringLoft");
        _m.Shell(-12, 12, Quay, 9, 28, 40, Lime, new Hole[] { new('N', 0, 3, Quay, 4), new('S', 0, 3, Quay, 4) }, floor: Surface.PlanksX, floorTint: Mason.Oak * 1.1f);
        _m.Frame(V(0, Quay, 28), 0);
        _m.Frame(V(0, Quay, 40), Pi, sign: Amber);
        var door = Door("TankDoor", V(0, Quay, 40.5f), false, Did("demo"));
        var table = V(5.6f, Quay, 34);
        Paint.Block(table + Up(.8f), V(5.4f, .14f, 2f), Mason.Oak, rough: .008f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(table + V(s * 2.3f, 0, 0), V(.26f, .82f, 1.6f), Tar_, rough: .006f);
        _m.Solid(table, V(5.4f, .94f, 2f));
        bool done = Did("demo");
        var five = _m.Put(new Tank { Name = "Model5", Holds = 5, Half = .6f, Step = .3f, Solid = false, Speed = 1.6f }, table + V(-1.3f, .96f, 0));
        var three = _m.Put(new Tank { Name = "Model3", Holds = 3, Half = .6f, Step = .3f, Solid = false, Speed = 1.6f }, table + V(.9f, .96f, 0));
        five.Go(done ? 2 : 5, true);
        three.Go(done ? 3 : 0, true);
        Pipe_(table + V(-.65f, 1.02f, 0), table + V(.25f, 1.02f, 0));
        var scoop = _m.Put(new Node3D { Name = "Scoop", Rotation = new Vector3(0, 0, done ? -.8f : 0f) }, table + V(2.2f, 1.7f, 0));
        scoop.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { Paint.Beam(V(-.6f, 0, 0), V(.5f, 0, 0), .06f, .06f, Brass); Paint.Shaft(V(.5f, -.22f, 0), V(.5f, .02f, 0), .12f, .2f, Gold, 12); }) });
        var crank = Crank("ModelCrank", table + V(-3.4f, 0, 0), Lang.Key("Work the pump"), () =>
        {
            five.Go(2);
            three.Go(3);
            Mark("demo");
            Sfx.Play("water_rise", table + Up(1f), -4f, 1.4f);
            var tip = CreateTween();
            tip.TweenInterval(2.1f);
            tip.TweenProperty(scoop, "rotation:z", -.8f, .7f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
            tip.TweenCallback(Callable.From(() =>
            {
                door.Open();
                Music.Sting("solved");
                Overlay.Whisper("Five into three: the small tank is full, and two measures stay behind. The pump never stops halfway.");
            }));
        });
        crank.When = () => !Did("demo");
        // Measures of all sizes on the wall.
        for (int i = 0; i < 8; i++) { float h = .3f + .16f * i; Paint.Shaft(V(-10.4f + i * .95f, Quay + 1.1f, 39.4f), V(-10.4f + i * .95f, Quay + 1.1f + h, 39.4f), .16f + .02f * i, .18f + .02f * i, i % 2 == 0 ? Brass : Mason.Iron, 12); }
        Paint.Block(V(-7f, Quay + .96f, 39.4f), V(8.4f, .12f, .8f), Mason.Oak, rough: .006f);
        foreach (float x in new[] { -10.8f, -3.2f }) Paint.Block(V(x, Quay, 39.4f), V(.2f, 1f, .7f), Tar_, rough: .004f);
        _m.Solid(V(-7f, Quay, 39.4f), V(8.4f, 1.1f, .8f));
        foreach (var (at, out_) in new[] { (V(-12, Quay + 3.4f, 31), Vector3.Right), (V(12, Quay + 3.4f, 37.4f), Vector3.Left), (V(5, Quay + 3.6f, 28), Vector3.Back) }) _m.Sconce(at, out_, 8.5f, 1.4f);
        _m.Lantern(table + Up(4.4f), 2.4f, 8f, 1.6f);
        for (int i = 0; i < 4; i++) Paint.Beam(V(-10f + i * 6.6f, 8.7f, 28), V(-10f + i * 6.6f, 8.7f, 40), .34f, .5f, Tar_);
        Sack(V(-10.8f, Quay, 29.2f));
        Sack(V(-9.9f, Quay, 29f), .85f);
        Jug(V(10.9f, Quay, 29));
        _m.Close();
    }

    private void Pipe_(Vector3 a, Vector3 b) { Paint.Shaft(a, b, .05f, .05f, Brass, 8); foreach (var p in new[] { a, b }) Paint.Shaft(p - V(.04f, 0, 0), p + V(.04f, 0, 0), .09f, .09f, Gold, 10); }

    // ---- eight measures ------------------------------------------------------------------------------------------
    private Pump _pump;
    private readonly OmniLight3D[] _pointer = new OmniLight3D[3];
    private Hoist _tankLift;
    /// <summary>So much higher than the floor lies a deck at its lower stop. At the same height the two would flicker.</summary>
    private const float Lip = .03f;

    /// <summary>For the tests: what is in the three tanks, and from which the pump draws.</summary>
    public string Measured => $"{_pump.Now[0]}{_pump.Now[1]}{_pump.Now[2]} from {_pump.Tanks[_pump.Source].Holds}";

    /// <summary>
    /// Three tanks for eight, five and three measures, and a pump that only knows whole strokes. Two halves of a ferry
    /// float on the larger ones. At four measures each they lie at the height of the gallery.
    /// </summary>
    private void EightMeasures()
    {
        const float roof = 16f;
        _m.Open("EightMeasures");
        _m.Shell(-20, 20, Quay, roof, 41, 71, Lime, new Hole[] { new('N', 0, 3, Quay, 4), new('S', 0, 3, Cross, 4) });
        _m.Frame(V(0, Quay, 41), 0);
        _m.Frame(V(0, Cross, 71), Pi, sign: Amber);
        bool split = Did("split"), outlet = Did("outlet");
        var eight = _m.Put(new Tank { Name = "Tank8", Holds = 8, Goal = 4, Boat = true, Door = 5f }, V(0, Quay, 54));
        var five = _m.Put(new Tank { Name = "Tank5", Holds = 5, Goal = 4, Boat = true }, V(0, Quay, 62.5f));
        var three = _m.Put(new Tank { Name = "Tank3", Holds = 3 }, V(13, Quay, 57));
        _pump = split ? new Pump(new[] { eight, five, three }, 4, 4, 0) { Done = true } : new Pump(new[] { eight, five, three }, 8, 0, 0);
        _pump.Shut[2] = !outlet;
        if (split) eight.Part();
        // Whoever stopped in the middle finds the water as it was.
        else if (GameState.Left.TryGetValue(Prefix + "tanks", out string left)) _pump.Recall(left);
        ((MillHud)Overlay).Pump = _pump;
        // The line of brass at the fourth stripe goes on over the sills.
        // Each ends where the gallery and the decks begin: two boards in the same place would flicker.
        foreach (var (z0, z1, sides) in new[] { (49.7f, 50.15f, "SEWTB"), (57.97f, 58.53f, "NSEWTB"), (66.35f, 66.8f, "NEWTB") }) _m.Box(-1.6f, 1.6f, Cross - .3f, Cross, z0, z1, Surface.Stone, Brass, "Floors", sides);

        // The upper gallery, 14, and the landing before the far door.
        _m.Gallery(-7, 7, 44, 49.7f, Cross, Surface.PlanksX, "NSEW");
        foreach (float x in new[] { -6.4f, 6.4f }) foreach (float z in new[] { 44.6f, 49.2f }) _m.Pillar(x, z, Quay, Cross - .5f, .4f);
        _m.Rail(V(-6.8f, Cross, 49.5f), V(-1.8f, Cross, 49.5f));
        _m.Rail(V(1.8f, Cross, 49.5f), V(6.8f, Cross, 49.5f));
        _m.Rail(V(-6.8f, Cross, 44.2f), V(6.8f, Cross, 44.2f));
        _m.Ledge(-6, 6, 66.8f, 71, Quay, Cross, rim: false, sides: "NEW");
        var deck = _m.Loose(() =>
        {
            for (int i = 0; i < 6; i++) Paint.Beam(V(-1.5f, -.06f, -1.25f + i * .5f), V(1.5f, -.06f, -1.25f + i * .5f), .48f, .12f, Mason.Pine * Paint.Range(.8f, 1.05f));
            foreach (int s in new[] { -1, 1 }) { Paint.Beam(V(s * 1.4f, -.2f, -1.5f), V(s * 1.4f, -.2f, 1.5f), .2f, .2f, Tar_); foreach (int e in new[] { -1, 1 }) Paint.Shaft(V(s * 1.42f, -.1f, e * 1.42f), Up(2.95f), .035f, .035f, Mason.Rope, 4); }
        });
        var stone = _m.Loose(() => { Paint.Shaft(Vector3.Zero, Up(1.2f), .5f, .5f, Slate, 12); Paint.Shaft(Up(1.2f), Up(2.05f), .06f, .06f, Mason.Iron, 6); });
        _tankLift = _m.Put(new Hoist { Name = "TankLift", Rise = Cross - Quay - Lip, Seconds = 4f, Wheel = 5f, Weight = V(-2.6f, .1f, 0), LowerStone = V(2.3f, -Lip, -3.7f), UpperStone = V(2.4f, Cross - Quay - Lip, -2f), Deck = deck, Stone = stone, Held = !Did("float") }, V(-8.6f, Quay + Lip, 47));

        // The pump: a wheel says where it draws from, three vanes where it goes to.
        for (int i = 0; i < 3; i++) _pointer[i] = VaultKit.Light(_m.Room, V(i == 2 ? 13 : 0, i == 0 ? 10.6f : i == 1 ? 7.8f : 5.6f, i == 0 ? 54 : i == 1 ? 62.5f : 57), new Color("6fc3d8"), 6f, 0f);
        // Both boards have the same three, from left to right: below the edge of the gallery, and on posts above its rail.
        void Vaned(string board, Vector3 at, int tank)
        {
            int holds = _pump.Tanks[tank].Holds;
            var tone = _pump.Tanks[tank].Tone.SrgbToLinear();
            var vane = _m.Put(new Vane { Name = $"VaneTo{holds}{board}", Springs = true, Size = .8f, Tint = tone * .8f, When = () => _pump.Can(tank) }, at, Pi);
            vane.Struck += () => Stroke(tank);
            vane.Refused += () => Refuse(tank);
            Paint.Ring3(at, Vector3.Back, .69f, .05f, tone);
            bool low = board == "Low";
            if (low) Paint.Shaft(at + Up(.7f), at with { Y = Cross - .4f }, .07f, .07f, Mason.Iron, 7);
            else Paint.Shaft(at with { Y = Cross }, at - Up(.7f), .1f, .08f, Mason.Iron, 8);
            // A board with words for everybody: from which tank into which. An iron strap holds it to the ring.
            var plate = at + Up(low ? -1.14f : 1.26f);
            Paint.Block(plate - Up(.33f), V(1.9f, .66f, .06f), Tar_, rough: .004f);
            foreach (int s in new[] { -1, 1 })
            {
                Paint.Beam(plate + V(-.99f, s * .33f, 0), plate + V(.99f, s * .33f, 0), .1f, .06f, tone * .8f);
                Paint.Beam(plate + V(s * .3f, low ? .3f : -.3f, .02f), at + V(s * .3f, low ? -.6f : .6f, .02f), .05f, .04f, Mason.Iron);
            }
            _m.Put(new Plate { Name = $"PlateTo{holds}{board}", Pump = _pump, To = tank }, plate, Pi);
        }
        for (int i = 0; i < 3; i++)
        {
            Vaned("Low", V(new[] { -4.2f, 0f, 4.2f }[i], 4.4f, 49.3f), i);
            Vaned("High", V(new[] { -5.4f, -3.3f, 3.3f }[i], 8.1f, 49.85f), i);
        }
        foreach (var (name, at) in new[] { ("SourceLow", V(4.6f, Quay, 43.2f)), ("SourceHigh", V(4.4f, Cross, 46.4f)) })
        {
            var crank = Crank(name, at, DrawFrom[_pump.Coming], () => { _pump.Next(); Keep(); Sfx.Play("stone_knock", at, -6f, 1.3f); });
            crank.When = () => !_pump.Done;
            // The key says to which tank it would turn.
            _watch += () => crank.Does = DrawFrom[_pump.Coming];
            // On the wall behind it, for whoever stands at the wheel: from where the pump draws now.
            var board = V(at.X, at.Y + 2.75f, 41.04f);
            Paint.Block(board - Up(.55f), V(2f, 1.1f, .08f), Tar_, rough: .004f);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(board + V(-1.04f, s * .55f, 0), board + V(1.04f, s * .55f, 0), .12f, .1f, Brass);
            _m.Put(new Plate { Name = name + "Board", Pump = _pump, High = .74f }, board);
        }
        // Below and above somebody can ask what all this is about.
        foreach (var (name, at) in new[] { ("TankNoteLow", V(-2.6f, Quay, 42.3f)), ("TankNoteHigh", V(2.6f, Cross, 44.9f)) })
        {
            Paint.Shaft(at, at + Up(.1f), .3f, .26f, Slate, 10);
            Paint.Shaft(at + Up(.08f), at + Up(1.02f), .07f, .06f, Mason.Oak, 8);
            Paint.At = new Transform3D(new Basis(Vector3.Up, Pi) * new Basis(Vector3.Right, -.7f), at + Up(1.06f));
            Paint.Block(V(0, -.24f, 0), V(.66f, .48f, .05f), Tar_, rough: .004f);
            Paint.Block(V(0, -.2f, .02f), V(.56f, .4f, .03f), Cream, rough: .002f);
            foreach (var (n, x) in new[] { (3, -.17f), (5, 0f), (8, .17f) }) Digits.Draw(Paint, n, new Transform3D(Basis.Identity, V(x, 0, .045f)), .2f, Tar_, .13f, .01f);
            Paint.At = Transform3D.Identity;
            _m.Solid(at, .2f, 1.2f);
            _m.Put(new Notice
            {
                Name = name, Head = TankName, Mood = TankMood, Task = TankTask, Hint = TankHint, When = () => !_pump.Done,
                Needs = () => new[] { Did("outlet") ? null : NeedOutlet, Did("float") ? null : NeedLift }.Where(need => need != null).ToArray(),
            }, at);
        }
        foreach (var (name, at) in new[] { ("ResetLow", V(7.4f, Quay, 43.2f)), ("ResetHigh", V(5.8f, Cross, 48.6f)) })
        {
            var reset = _m.Put(new StrikeStone { Name = name }, at);
            reset.Struck += () =>
            {
                if (_pump.Done) return;
                _pump.Set(8, 0, 0);
                Keep();
                Sfx.Play("water_fall", V(0, Quay, 56));
                Overlay.Whisper(StartOver, keep: false);
            };
            Paint.Ring(at + Up(.012f), .8f, .1f, Mason.Red, 28, .25f);
        }
        // Pipes along the floor join all three. They are let into it, no higher than a step, so that nobody has to jump.
        const float sunk = Quay + .08f;
        foreach (var (a, b) in new[] { (V(4.2f, sunk, 56), V(8.8f, sunk, 56)), (V(4.2f, sunk, 61), V(10.6f, sunk, 61)), (V(-4.4f, sunk, 56), V(-4.4f, sunk, 61)) })
        {
            Paint.Shaft(a, b, .24f, .24f, Brass, 12);
            _m.Solid(((a + b) / 2f) with { Y = Quay }, V(Abs(b.X - a.X) + .38f, .31f, Abs(b.Z - a.Z) + .38f));
        }

        // The outlet of the small tank is lashed shut. Its line wears iron towards the room.
        Bars(V(13.4f, Quay, 46.8f), 11.4f, 6f, true);
        Timber(V(19.96f, Quay + 1.75f, 44.4f), -Pi / 2f);
        Boots(V(10.8f, Quay, 44.4f), -Pi / 2f, 1);
        Boots(V(11.2f, Quay, 50.6f), -Pi / 2f - .6f, 2);
        Line("OutletLine", V(15.6f, Quay, 47.5f), -Pi / 2f, "outlet", () =>
        {
            _pump.Shut[2] = false;
            Music.Sting("solved");
            Overlay.Whisper("The outlet of the small tank swings open. Now the pump can draw from all three.");
        }, true, 8f);
        Paint.Shaft(V(15.6f, Quay + .3f, 47.6f), V(15.6f, Quay + .3f, 53), .2f, .2f, Brass, 10);

        // A bailer hangs one stripe below the lip of the middle tank, and behind it somebody has done the sum.
        Paint.Beam(V(4.6f, Quay + 5.2f, 62.5f), V(5.6f, Quay + 5.2f, 62.5f), .08f, .08f, Mason.Iron);
        Paint.Shaft(V(5.4f, Quay + 4f, 62.5f), V(5.4f, Quay + 5.2f, 62.5f), .02f, .02f, Mason.Rope, 4);
        Paint.Shaft(V(5.4f, Quay + 3.7f, 62.5f), V(5.4f, Quay + 4f, 62.5f), .16f, .22f, Gold, 12);
        Picture(V(19.9f, Quay + 2.6f, 62), -Pi / 2f, 1.6f, 1.2f, p =>
        {
            foreach (var (x, y) in new[] { (-.6f, -.8f), (.6f, -.8f) }) Stroke(p, x, y, x, .7f, .05f, .012f, Cream);
            Stroke(p, -.6f, -.8f, .6f, -.8f, .05f, .012f, Cream);
            for (int i = 1; i < 3; i++) Stroke(p, -.6f, -.8f + i * .5f, .6f, -.8f + i * .5f, .03f, .012f, Cream * .8f);
            for (int i = 0; i < 7; i++) Stroke(p, -.5f + i * .16f, -.7f, -.4f + i * .16f, .1f, .03f, .014f, Pond * 1.6f);
            Stroke(p, 1.3f, .45f, .75f, .45f, .05f, .014f, Amber);
            foreach (int s in new[] { -1, 1 }) Stroke(p, .95f, .45f + s * .16f, .75f, .45f, .05f, .014f, Amber);
        });
        _m.Put(new Sight { Name = "ChalkSight", Words = ChalkWords, Near = 2f }, V(18.4f, Quay + .3f, 62));
        _m.Put(new Sight { Name = "BoatsSight", Words = BoatsWords, Near = 1.8f }, V(-3.4f, Cross + .3f, 48.8f));

        // 21: whoever has been left alone with the flour.
        _m.Ledge(-20, -16, 60, 68, Quay, 2.9f, Surface.PlanksX, Mason.Oak * 1.1f, rim: false, sides: "NSE");
        _ghost = _m.Put(new FlourGhost { Name = "Ghost", Torn = Did("ghost") }, V(-18f, 2.9f, 64.6f), Pi / 2f);
        var honey = _m.Put(new Coffer { Name = "GhostCoffer", Id = "coffer_mill_ghost", Holds = new[] { "honey:2" } }, V(-18.8f, Did("ghost") ? 2.9f : 1.7f, 66.4f), Pi / 2f);
        _ghost.Burst += () => { Mark("ghost"); CreateTween().TweenProperty(honey, "position:y", 2.9f, .9f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out); Music.Sting("solved"); };

        _watch += Measure;
        foreach (float x in new[] { -20f, 20f }) foreach (float z in new[] { 49f, 67.4f }) _m.Sconce(V(x, Quay + 4f, z), x < 0 ? Vector3.Right : Vector3.Left, 9f, 1.5f);
        foreach (float x in new[] { -9f, 9f }) { _m.Sconce(V(x, Quay + 4f, 41), Vector3.Back, 9f, 1.4f); _m.Sconce(V(x, Cross + 4f, 71), Vector3.Forward, 9f, 1.4f); }
        foreach (float z in new[] { 50f, 58f, 66f }) _m.Window(V(-19.98f, 7.4f, z), Pi / 2f, 1.8f, 4.6f);
        _m.Shine(V(-19, 13, 52), V(0, Quay + 4f, 55), 32f, 7f, new Color(1f, .9f, .7f), 2.2f);
        _m.Shine(V(-19, 13, 64), V(1, Quay + 3f, 62), 32f, 7f, new Color(1f, .9f, .7f), 2.2f);
        for (int i = 0; i < 6; i++) Paint.Beam(V(-20, roof - .4f, 43.6f + i * 5f), V(20, roof - .4f, 43.6f + i * 5f), .5f, .7f, Tar_);
        Pennant(V(-12, 14, 70.95f), Pi, 2f, 7f, Pond);
        Pennant(V(12, 14, 70.95f), Pi, 2f, 7f, Amber);
        _m.Put(new ArrowRack { Fills = 30 }, V(-4.6f, Quay, 42.2f));
        _m.Put(new ArrowRack { Fills = 30 }, V(-1.8f, Cross, 44.9f));
        foreach (var (x, z) in new[] { (18.6f, 69.4f), (17.6f, 69.8f), (-17.4f, 42.6f) }) Sack(V(x, Quay, z));
        Jug(V(-18.8f, Quay, 43), true);
        Jug(V(18.8f, Quay, 68));
        Rest("TankRest", V(0, Quay, 43), Pi, V(6, 3, 3));
        Rest("BoatsRest", V(0, Cross, 46.6f), Pi, V(8, 3, 4));
        _m.Close();
    }

    private FlourGhost _ghost;

    private void Stroke(int tank)
    {
        if (_pump.Stroke(tank) == 0) return;
        Keep();
        Sfx.Play("water_rise", _pump.Tanks[tank].GlobalPosition + Up(1f), 0f);
    }

    /// <summary>A target that does nothing says why. While the water still runs, everybody can see that.</summary>
    private void Refuse(int tank)
    {
        if (_pump.Done || !_pump.Still) return;
        Overlay.Whisper(tank == _pump.Source ? SameTank : _pump.Now[_pump.Source] == 0 ? EmptyTank : FullTank, keep: false);
    }

    /// <summary>The journey remembers how much is in which tank.</summary>
    private void Keep()
    {
        GameState.Left[Prefix + "tanks"] = _pump.Written;
        Journal.Soon();
    }

    /// <summary>Watches what has been poured, until both boats lie level.</summary>
    private void Measure()
    {
        float dt = 1f / Engine.PhysicsTicksPerSecond;
        for (int i = 0; i < 3; i++)
        {
            _pump.Tanks[i].Chosen = !_pump.Done && _pump.Source == i;
            _pointer[i].LightEnergy = MoveToward(_pointer[i].LightEnergy, _pump.Tanks[i].Chosen ? 2.4f : 0f, dt * 6f);
        }
        if (Hero(this) is { } hero) ((MillHud)Overlay).Near = hero.GlobalPosition is { X: > -20f and < 20f, Z: > 41f and < 71f };
        if (!_pump.Still) return;
        if (_pump.Now[2] == 3 && !Did("float"))
        {
            Mark("float");
            _tankLift.Held = false;
            Music.Sting("solved");
            Overlay.Whisper("A float at the lip of the small tank has tipped a catch. The lift in the corner is free, and it stays free.");
        }
        if (_pump.Now[1] == 5) _ghost.Rise();
        if (_pump.Done || _pump.Now[0] != 4 || _pump.Now[1] != 4) return;
        _pump.Done = true;
        GameState.Left.Remove(Prefix + "tanks");
        Mark("split");
        _pump.Tanks[0].Part();
        Music.Sting("breath_taken");
        Sfx.Play("bridge_fall", V(0, Cross, 58), 0f, 1.1f);
        DungeonDirector.Rumble(this, .14f, 50f);
        Overlay.Whisper("Four and four. The pins fall into place, and out of two halves becomes one ferry.");
    }

    // ---- 15 and the way back --------------------------------------------------------------------------------------
    /// <summary>Two millstones that have turned against each other for a hundred years.</summary>
    private void PairedRunners()
    {
        _m.Open("PairedRunners");
        _m.Shell(-14, 14, Cross, 15, 72, 88, Lime, new Hole[] { new('N', 0, 3, Cross, 4), new('E', 80, 3, Cross, 4), new('W', 84, 3, Cross, 4) }, floor: Surface.PlanksX, floorTint: Mason.Oak * 1.1f);
        _m.Frame(V(0, Cross, 72), 0);
        _m.Frame(V(14, Cross, 80), -Pi / 2f, sign: Pond);
        _m.Frame(V(-14, Cross, 84), Pi / 2f, sign: Amber);
        var home = Door("WinchDoor", V(14.5f, Cross, 80), true, Did("runners"));
        var on = Door("TowDoor", V(-14.5f, Cross, 84), true, Did("runners"));
        var stones = new Node3D[2];
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -5.6f : 5.6f;
            Paint.Shaft(V(x, Cross, 79.4f), V(x, Cross + .7f, 79.4f), 2.7f, 2.6f, Mason.Oak, 24);
            Paint.Shaft(V(x, Cross + .7f, 79.4f), V(x, Cross + .8f, 79.4f), 2.75f, 2.75f, Mason.Iron, 24);
            _m.Solid(V(x, Cross, 79.4f), 2.6f, 1.6f);
            stones[i] = _m.Put(new Node3D { Name = $"Runner{i + 1}" }, V(x, Cross + .8f, 79.4f));
            stones[i].AddChild(new MeshInstance3D { Mesh = _m.Loose(() =>
            {
                Paint.Shaft(Vector3.Zero, Up(.7f), 2.35f, 2.3f, Mason.Pale * .9f, 26);
                for (int k = 0; k < 8; k++) Paint.Beam(Radial(k * Tau / 8f) * .6f + Up(.72f), Radial(k * Tau / 8f + .3f) * 2.2f + Up(.72f), .1f, .05f, Slate);
                Paint.Shaft(Up(.6f), Up(.95f), .4f, .34f, Mason.Iron, 12);
            }) });
            Paint.Shaft(V(x, Cross + 1.6f, 79.4f), V(x, 14.6f, 79.4f), .16f, .16f, Mason.Iron, 9);
        }
        float left = Did("runners") ? 1f : -1f, speed = 0f;
        bool locked = Did("runners");
        _watch += () =>
        {
            float dt = 1f / Engine.PhysicsTicksPerSecond;
            speed = MoveToward(speed, locked && !Did("runners") ? 0f : 1f, dt * .8f);
            left = MoveToward(left, Did("runners") ? 1f : -1f, dt * .9f);
            stones[0].RotateY(-1.1f * speed * dt * left);
            stones[1].RotateY(1.1f * speed * dt);
        };
        var clutch = Crank("RunnerClutch", V(0, Cross, 82.6f), Lang.Key("Lock the stones"), () => { locked = true; Sfx.Play("stone_stop", V(0, Cross, 80), 0f, .7f); DungeonDirector.Rumble(this, .1f, 30f); });
        clutch.When = () => !locked;
        var vane = Paddle("RunnerVane", V(-9.4f, 10.4f, 87.6f), Pi, () =>
        {
            Mark("runners");
            home.Open();
            on.Open();
            if (GetNodeOrNull<Gate>("GreatRace/WinchGate") is { } gate) gate.Open();
            Music.Sting("solved");
            Overlay.Whisper("Both stones turn inwards now, as they were meant to. In the east a winch pays out its rope, all the way back to the great race.");
        }, stays: true, turned: Did("runners"));
        vane.When = () => locked;
        Paint.Beam(V(-9.4f, 10.4f, 88), V(-9.4f, 10.4f, 87.7f), .16f, .16f, Mason.Iron);
        _m.Put(new ArrowRack { Fills = 30 }, V(12.6f, Cross, 86.6f));
        foreach (var (at, out_) in new[] { (V(-14, Cross + 3.4f, 76), Vector3.Right), (V(14, Cross + 3.4f, 75), Vector3.Left), (V(5, Cross + 3.6f, 88), Vector3.Forward), (V(-4, Cross + 3.6f, 88), Vector3.Forward) }) _m.Sconce(at, out_, 9f, 1.5f);
        for (int i = 0; i < 4; i++) Paint.Beam(V(-14, 14.7f, 74f + i * 4.2f), V(14, 14.7f, 74f + i * 4.2f), .4f, .55f, Tar_);
        Pennant(V(10, 13.2f, 87.95f), Pi, 1.6f, 5f, Amber);
        foreach (var (x, z, k) in new[] { (12.8f, 73.2f, 1f), (11.8f, 73f, .9f), (-12.8f, 73.2f, 1f) }) Sack(V(x, Cross, z), k);
        Jug(V(-12.8f, Cross, 87), true);
        Rest("RunnerRest", V(0, Cross, 74), Pi, V(6, 3, 3));
        _m.Close();
    }

    /// <summary>A long shaft beside all the tanks, from the stones to the great race.</summary>
    private void WinchShaft()
    {
        _m.Open("WinchWalk");
        _m.Shell(15, 30, Cross, Cross + 4.6f, 77.5f, 82.5f, Lime, new Hole[] { new('W', 80, 3, Cross, 4), new('E', 80, 3, Cross, 4) });
        _m.Sconce(V(22, Cross + 3f, 82.5f), Vector3.Forward, 7f, 1.3f);
        Coil(V(28.6f, Cross, 78.4f), .6f);
        _m.Close();
        _m.Open("WinchShaft");
        _m.Shell(31, 38, -4, 13, -22, 86, Rough, new Hole[] { new('W', 80, 3, Cross, 4), new('W', -18, 3, 0, 4) }, Surface.Stone, level: -4);
        _m.Ledge(31, 38, 77, 86, -4, Cross, sides: "N");
        _m.Ledge(31, 38, -22, -15, -4, 0, sides: "S");
        Deep(V(34.5f, -2.8f, 31), V(7, 2, 92));
        Pool_(31, 38, -15, 77, -3.2f);
        _m.Put(new Winch { Name = "Winch", From = V(34.5f, Cross, 75.3f), To = V(34.5f, 0, -13.3f), Seconds = 13f, AtEnd = false }, Vector3.Zero);
        foreach (var (name, at, end) in new[] { ("WinchCallSouth", V(37, Cross, 78.4f), false), ("WinchCallNorth", V(37, 0, -16.4f), true) })
        {
            var stone = _m.Put(new StrikeStone { Name = name }, at);
            stone.Struck += () => _m_Winch?.Go(end);
        }
        for (int i = 0; i < 9; i++) _m.Sconce(V(i % 2 == 0 ? 31 : 38, 5f + .4f * i, -8f + i * 10f), i % 2 == 0 ? Vector3.Right : Vector3.Left, 9f, 1.3f);
        for (int i = 0; i < 20; i++) Paint.Beam(V(31, 12.6f, -20f + i * 5.4f), V(38, 12.6f, -20f + i * 5.4f), .4f, .55f, Tar_);
        _m.Close();
        _m_Winch = GetNode<Winch>("WinchShaft/Winch");
    }

    private Winch _m_Winch;
}

/// <summary>A scarecrow in flour sacks that rises like a ghost when the tank beside it fills. One blow, and it is honey.</summary>
public partial class FlourGhost : StaticBody3D, IHittable, INamed
{
    public string Label => "Sack";
    public bool Torn;
    public event Action Burst;
    private Node3D _body;
    private float _up, _time;
    private bool _rises;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask) = (Layers.Hittable, 0);
        AddToGroup("hittable");
        var paint = new Painter(579);
        Color cloth = Paint("e8dfc6"), dark = Paint("3a3028");
        AddChild(_body = new Node3D());
        paint.Shaft(Up(-.2f), Up(1.9f), .05f, .05f, Mason.Oak, 6);
        paint.Beam(new Vector3(-.8f, 1.35f, 0), new Vector3(.8f, 1.35f, 0), .07f, .07f, Mason.Oak);
        for (int i = 0; i < 14; i++)
        {
            float a = i * Tau / 14f, b = (i + 1) * Tau / 14f;
            Vector3 P(float t, float y, float r) => new(Cos(t) * r, y + .07f * Sin(t * 5f) * (y < .5f ? 1f : 0f), Sin(t) * r * .8f);
            foreach (var (y0, r0, y1, r1) in new[] { (.2f, .62f, .9f, .46f), (.9f, .46f, 1.5f, .3f), (1.5f, .3f, 1.62f, .16f) }) paint.Quad(P(a, y0, r0), P(b, y0, r0), P(b, y1, r1), P(a, y1, r1), cloth * (i % 2 == 0 ? 1f : .92f), .05f);
        }
        paint.Boulder(Up(1.86f), .28f, cloth, 1f, 0f, 4, 10, true);
        foreach (int s in new[] { -1, 1 }) { paint.Shaft(new Vector3(s * .1f, 1.92f, .25f), new Vector3(s * .1f, 1.92f, .29f), .05f, .045f, dark, 8); for (int i = 0; i < 4; i++) paint.Quad(new Vector3(s * (.3f + i * .13f), 1.38f, 0), new Vector3(s * (.43f + i * .13f), 1.38f, 0), new Vector3(s * (.43f + i * .13f), .95f - .06f * (i % 2), .05f), new Vector3(s * (.3f + i * .13f), .98f, .05f), cloth * .94f, .3f); }
        _body.AddChild(new MeshInstance3D { Mesh = paint.Bake(House.Look) });
        VaultKit.Box(this, new Vector3(1.4f, 2f, .9f), Up(1.1f));
        if (Torn) { _body.Visible = false; CollisionLayer = 0; }
        Pose();
    }

    public void Rise()
    {
        if (_rises || Torn) return;
        _rises = true;
        Sfx.Play("lamp_clear", GlobalPosition + Up(1.5f), -6f, .7f);
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (Torn) return false;
        Torn = true;
        CollisionLayer = 0;
        _body.Visible = false;
        Sfx.Play("straw_hit", GlobalPosition + Up(1f), 3f);
        for (int i = 0; i < 3; i++) Fx.Dust(GetParent(), GlobalPosition + Up(.4f + i * .6f), 1.6f);
        VaultKit.Shatter(GetParent(), GlobalPosition + Up(1.2f), new Color("efe8d2"), 30, 4f);
        Burst?.Invoke();
        return true;
    }

    private void Pose() => _body.Position = Up(-1.15f * (1f - _up) + (_up > .99f ? .05f * Sin(_time * 1.7f) : 0f));

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        _up = MoveToward(_up, _rises ? 1f : 0f, (float)delta * .5f);
        Pose();
    }
}
