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
/// The crossing on the bank of the river to the Sink. From the peaks comes heat, from the hole a knock: two, a gap, and
/// one. Together they join a wire that broke when the old road did. Hot metal reaches over the gap, a rivet holds it, and
/// what is held may cool down.
/// </summary>
public partial class LongWayHome
{
    // [texts]
    private const string WireLook = "Two sleeves of iron, and between them a gap that is a hand too wide. The outer one can be heated, and iron grows when it is hot. Beside it a comb with four pins: a pin that is up passes a knock on, and one that finds no knock gets caught.";
    private const string NoHeat = "The valve is cold. Nothing warm comes down from the peaks yet.";
    private const string NoKnock = "The comb runs once around, and nobody knocks. From the ravine one only hears the water.";
    private const string PawlSlips = "The pawl slides off. The sleeve does not reach over the gap.";
    private const string PawlHolds = "The hot sleeve reaches over the gap, and the pawl falls in behind it.";
    private const string NoGuide = "The knocks push the inner sleeve into the gap, and it slides back out. Nothing holds it there.";
    private const string PinCaught = "A pin gets caught, the inner sleeve stops, and the rivet falls beside the hole, into its tray.";
    private const string HolesMoved = "The iron has cooled down, and the two holes no longer lie on top of each other. The rivet stays in its tray.";
    private const string RivetIn = "Two knocks push the inner sleeve in, and the last one drives the rivet through both holes. It sits, red and loose.";
    private const string StillHot = "The water boils away before it cools anything. As long as steam comes in, this will not do.";
    private const string ShrinksBack = "The sleeve cools down and shrinks, the pawl jumps out, and the gap is there again.";
    private const string WireWhole = "The iron shrinks around the rivet and holds. The wire hums, from the peaks to the ravine and on to the long table. A tray slides out with two enamel mugs, side by side: a keel on the left one, a mitten on the right one.";
    // [/texts]

    private Transform3D _wireAt;
    private Node3D _outer, _innerSleeve, _rivet_, _pawl, _comb, _mugs, _hammer;
    private readonly Node3D[] _pins = new Node3D[4];
    private readonly bool[] _pinUp = new bool[4];
    private static readonly bool[] Answer = { true, true, false, true };
    private CpuParticles3D _wireSteam;
    private bool _steamOn, _pawlIn, _riveted, _coldOn;
    private float _heat, _knocking = -1f, _inner, _reach_;
    private int _beat;
    private Action _ends;

    private void WarmEndOfTheWire()
    {
        const string id = "trail_j4";
        bool done = Did(id);
        var at = _wireAt = Facing(455.6f, 369f, 0f);
        Paint.At = at;
        Paint.Firm = true;
        foreach (float x in new[] { -2.2f, -.9f, 1.3f, 2.4f }) Paint.Block(new Vector3(x, -.6f, -.4f), new Vector3(.42f, 1.5f, .6f), Grey, rough: .02f);
        // The mast on which the wire comes in from the north and goes on to the south.
        Paint.Shaft(new Vector3(-3f, -.6f, -.9f), new Vector3(-3f, 4.4f, -.9f), .13f, .1f, Tar, 8);
        Paint.Firm = false;
        Paint.Beam(new Vector3(-3.6f, 4.2f, -.9f), new Vector3(-2.4f, 4.2f, -.9f), .1f, .1f, Tar);
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(-3f + s * .5f, 4.25f, -.9f), new Vector3(-3f + s * .5f, 4.45f, -.9f), .06f, .05f, Bone, 8);
        foreach (int s in new[] { -1, 1 }) { var last = new Vector3(-3f + s * .5f, 4.45f, -.9f); for (int k = 1; k <= 10; k++) { var p = new Vector3(-3f + s * (.5f + 1.1f * k), 4.45f - .28f * Sin(k * Pi / 10f) * 2f + .04f * k, -.9f - .5f * k); Paint.Shaft(last, p, .018f, .018f, Iron, 4); last = p; } }
        // The fixed half on the left, with a flange, and the bed both sleeves lie in.
        Paint.Beam(new Vector3(-2.5f, .82f, -.4f), new Vector3(2.7f, .82f, -.4f), .34f, .1f, Iron);
        Paint.Shaft(new Vector3(-2.5f, 1.15f, -.4f), new Vector3(-1.75f, 1.15f, -.4f), .34f, .34f, Iron, 14);
        foreach (float x in new[] { -2.45f, -1.78f }) Paint.Shaft(new Vector3(x - .04f, 1.15f, -.4f), new Vector3(x + .04f, 1.15f, -.4f), .42f, .42f, Rust, 14);
        Paint.Shaft(new Vector3(1f, 1.15f, -.4f), new Vector3(1.2f, 1.15f, -.4f), .4f, .4f, Rust, 14);
        // Two pipes: steam from the north-east, cold water out of the river.
        Paint.Shaft(new Vector3(-2.1f, 1.45f, -.5f), new Vector3(-2.1f, 2.1f, -.7f), .08f, .08f, Bronze, 8);
        Paint.Shaft(new Vector3(-2.1f, 2.1f, -.7f), new Vector3(-1.4f, 2.2f, -2.6f), .08f, .08f, Bronze, 8);
        var river = at * new Vector3(1.4f, 0, -2.4f);
        Paint.Shaft(new Vector3(.2f, .82f, -.45f), new Vector3(1.4f, On(river.X, river.Z).Y - at.Origin.Y - .25f, -2.4f), .07f, .07f, Blue, 8);
        // A little gallows for the hammer that drives the rivet.
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(.15f + s * .42f, .8f, -.62f), new Vector3(.15f + s * .42f, 2.35f, -.62f), .045f, .04f, Tar, 6);
        Paint.Beam(new Vector3(-.4f, 2.32f, -.62f), new Vector3(.7f, 2.32f, -.62f), .07f, .07f, Tar);
        Paint.Block(new Vector3(.62f, .92f, -.02f), new Vector3(.34f, .05f, .2f), Bronze, rough: .002f);
        // The comb: a rack with four slots, and under each of them what comes from the ravine is written in chalk.
        Paint.Firm = true;
        Paint.Block(new Vector3(3.9f, -.5f, -.35f), new Vector3(1.7f, 1.4f, .5f), Pine, rough: .006f);
        Paint.Firm = false;
        Paint.Block(new Vector3(3.9f, .9f, -.35f), new Vector3(1.8f, .06f, .6f), Iron, rough: .003f);
        for (int i = 0; i < 4; i++) Paint.Block(new Vector3(PinX(i), .95f, -.3f), new Vector3(.16f, .03f, .16f), Tar, rough: .001f);
        Paint.Shaft(new Vector3(3f, 1.35f, -.45f), new Vector3(2.7f, 1.2f, -.4f), .04f, .04f, Iron, 6);
        Flush("WireBench", 200f, false);

        _outer = Put(Thing("OuterSleeve", () => { Paint.Shaft(Vector3.Zero, new Vector3(1.75f, 0, 0), .3f, .3f, Colors.White, 14); foreach (float x in new[] { .1f, 1.68f }) Paint.Shaft(new Vector3(x - .05f, 0, 0), new Vector3(x + .05f, 0, 0), .34f, .34f, Colors.White * .8f, 14); }), at);
        _skinOf = new StandardMaterial3D { AlbedoColor = new Color("5a5f69"), Roughness = .8f, EmissionEnabled = true, Emission = new Color("ff4708"), EmissionEnergyMultiplier = 0f };
        ((MeshInstance3D)_outer).MaterialOverride = _skinOf;
        _innerSleeve = Put(Thing("InnerSleeve", () => { Paint.Shaft(Vector3.Zero, new Vector3(-1.5f, 0, 0), .2f, .2f, Bronze, 12); Paint.Shaft(new Vector3(-1.42f, 0, 0), new Vector3(-1.5f, 0, 0), .23f, .23f, Gold, 12); }), at);
        _rivet_ = Put(Thing("Rivet", () => { Paint.Shaft(Up(-.5f), Up(.06f), .055f, .06f, Rust, 9); Paint.Shaft(Up(.06f), Up(.14f), .12f, .09f, Rust, 10); }), at);
        _hammer = Put(Thing("RivetHammer", () => { Paint.Shaft(Up(0f), Up(.5f), .02f, .02f, Rope, 5); Paint.Block(Up(-.22f), new Vector3(.26f, .24f, .26f), Iron, rough: .004f); }), at);
        _pawl = Put(Thing("WirePawl", () => { Paint.Beam(Vector3.Zero, new Vector3(.34f, -.02f, 0), .1f, .08f, Bronze, Vector3.Up); Paint.Beam(new Vector3(.34f, .03f, 0), new Vector3(.34f, -.12f, 0), .08f, .08f, Bronze, Vector3.Right); }), at);
        for (int i = 0; i < 4; i++)
        {
            int k = i;
            _pins[i] = Put(Thing("CombPin", () => { Paint.Shaft(Up(-.3f), Up(.2f), .035f, .035f, Bronze, 8); Paint.Shaft(Up(.2f), Up(.27f), .06f, .06f, Red, 8); }), at);
            Use($"Pin{i + 1}", Along_(at, PinX(i), .6f), "", () => { _pinUp[k] = !_pinUp[k]; Sfx.Play("metal_set", _pins[k].GlobalPosition, -10f, _pinUp[k] ? 1.5f : 1.2f); }, () => _knocking < 0f && !Did(id), .62f).Says = () => _pinUp[k] ? Lang.Key("Push the pin down") : Lang.Key("Pull the pin up");
            GetNode<Knob>($"Pin{i + 1}").Star = new Vector3(0, 1.55f, -.85f);
        }
        _comb = Put(Thing("CombSlide", () => { Paint.Shaft(new Vector3(-.06f, 0, 0), new Vector3(.06f, 0, 0), .06f, .06f, Gold, 8); }), at);
        LeverAt("WireSteam", Along_(at, -2.2f, .75f), "", () =>
        {
            if (!Did("trail_f6")) { Tell(NoHeat); return; }
            (_steamOn, _coldOn) = (!_steamOn, false);
            Sfx.Play(_steamOn ? "vent_wake" : "dolphin_blow", _wireAt * new Vector3(-2f, 1.3f, -.4f), -6f, 1.1f);
        }, Busy).Says = () => _steamOn ? Lang.Key("Shut the steam off") : Lang.Key("Let steam in");
        LeverAt("PawlLever", Along_(at, -1.05f, .75f), Lang.Key("Let the pawl fall"), SetPawl, () => Busy() && !_pawlIn);
        LeverAt("ColdTap", Along_(at, .15f, .75f), Lang.Key("Let cold water in"), Quench, Busy);
        LeverAt("KnockLever", Along_(at, 1.75f, .75f), Lang.Key("Let the knocks in"), LetKnock, Busy);
        foreach (string lever in new[] { "WireSteam", "PawlLever", "ColdTap", "KnockLever" }) GetNode<Lever>(lever).Near = 1.15f;
        Look("WireLook", at * Shift(-.5f, 0, 2.1f), WireLook, 1.4f);
        _mugs = Put(Thing("TwoMugs", () =>
        {
            Paint.Block(new Vector3(0, 0, 0), new Vector3(1.05f, .05f, .5f), Pine, rough: .003f);
            foreach (int s in new[] { -1, 1 })
            {
                Paint.Shaft(new Vector3(s * .2f, .05f, 0), new Vector3(s * .2f, .4f, 0), .19f, .19f, Bone, 16);
                Paint.Shaft(new Vector3(s * .2f, .4f, 0), new Vector3(s * .2f, .405f, 0), .16f, .16f, Tar, 16);
                Paint.Ring3(new Vector3(s * .42f, .23f, 0), Vector3.Back, .1f, .022f, Bone, 12);
                Signs.Draw(Paint, s < 0 ? "keel" : "mitten", new Vector3(s * .2f, .22f, .195f), .24f, s < 0 ? Teal : Red, s < 0 ? Red : Tar);
            }
        }), at);
        PostAt(id, Facing(450.4f, 370.6f, 10f), "table");
        _wireSteam = Mist("WireSteam_", at * new Vector3(-1.6f, 1.6f, -.4f), .25f, 14, 1.3f, 160f);
        if (done) { (_riveted, _pawlIn, _inner, _reach_, _heat) = (true, true, 1f, 1f, 0f); for (int i = 0; i < 4; i++) _pinUp[i] = Answer[i]; }
        PoseWire(1f);
    }

    private StandardMaterial3D _skinOf;
    private static float PinX(int i) => 3.3f + i * .4f;
    private bool Busy() => _knocking < 0f && !Did("trail_j4");

    private void SetPawl()
    {
        var there = _pawl.GlobalPosition;
        if (_heat < .93f) { Sfx.Play("coffer_locked", there, -4f, 1.2f); Tell(PawlSlips); return; }
        _pawlIn = true;
        Sfx.Play("stone_lock", there, -4f, 1.4f);
        Tell(PawlHolds);
    }

    private void LetKnock()
    {
        if (!Did("trail_h6")) { Tell(NoKnock); return; }
        if (_riveted) return;
        (_knocking, _beat) = (0f, 0);
        // The pins say how far it goes. What goes wrong is told when it is over.
        bool clean = Enumerable.Range(0, 4).All(i => _pinUp[i] == Answer[i]);
        _ends = !_pawlIn ? () => Tell(NoGuide) : !clean ? () => Tell(PinCaught) : _heat < .8f ? () => Tell(HolesMoved) : () =>
        {
            _riveted = true;
            Sfx.Play("anvil_ring", _rivet_.GlobalPosition, 0f, 1.1f);
            Tell(RivetIn);
        };
    }

    private void Quench()
    {
        var there = _wireAt * new Vector3(-.4f, 1.3f, -.4f);
        if (_steamOn) { Sfx.Play("metal_quench", there, -2f, 1.2f); Fx.Dust(this, there, .8f); Tell(StillHot); return; }
        if (_heat < .05f && !_pawlIn) { Sfx.Play("water_out", there, -10f, 1.3f); return; }
        _coldOn = true;
        Sfx.Play("metal_quench", there, 0f, .9f);
    }

    private void TickWire(float dt)
    {
        bool done = Did("trail_j4");
        // Left alone it stays warm for a good while: nobody has to hurry.
        _heat = MoveToward(_heat, _steamOn && !done ? 1f : 0f, dt * (_steamOn ? .45f : _coldOn ? .8f : .012f));
        if (_coldOn && _heat <= .02f && !done)
        {
            _coldOn = false;
            if (_riveted)
            {
                Sfx.Play("gong_great", _wireAt.Origin, -10f, 1.8f);
                Solve("trail_j4", _rivet_.GlobalPosition, WireWhole);
            }
            else if (_pawlIn) { _pawlIn = false; Sfx.Play("coffer_locked", _pawl.GlobalPosition, 0f, 1f); Tell(ShrinksBack); }
        }
        if (_knocking >= 0f)
        {
            _knocking += dt / .42f;
            while (_beat < 4 && _knocking > _beat + .5f)
            {
                if (Answer[_beat]) Sfx.Play("stone_knock", _wireAt * new Vector3(PinX(_beat), 1f, -.3f), 0f, _pinUp[_beat] ? 1.3f : .8f);
                _beat++;
            }
            if (_knocking > 5f) { _knocking = -1f; _ends?.Invoke(); _ends = null; }
        }
        PoseWire(1f - Exp(-9f * dt));
    }

    private void PoseWire(float ease)
    {
        bool done = Did("trail_j4");
        _skinOf.EmissionEnergyMultiplier = .75f * _heat;
        _skinOf.AlbedoColor = new Color("5a5f69").Lerp(new Color("6a2413"), _heat);
        _reach_ = Lerp(_reach_, _pawlIn ? 1f : _heat, ease);
        // The gap lies between -.0 and 1: cold, the sleeve ends before it.
        _outer.Transform = _wireAt * new Transform3D(Basis.FromScale(new Vector3(1f + .5f * _reach_, 1f, 1f)), new Vector3(-1.75f, 1.15f, -.4f));
        float want = _riveted ? 1f : _knocking >= 0f ? Clamp(_beat * .3f, 0f, _pawlIn ? .9f : .6f) : 0f;
        _inner = Lerp(_inner, want, ease * .7f);
        _innerSleeve.Transform = _wireAt * Shift(Lerp(2.6f, 1.45f, _inner), 1.15f, -.4f);
        _rivet_.Transform = _riveted ? _wireAt * Shift(.15f, 1.42f, -.4f) : _wireAt * new Transform3D(new Basis(Vector3.Back, 1.5f), new Vector3(.75f, 1.02f, -.02f));
        float swing = _knocking >= 0f && _beat >= 4 ? Max(0f, Sin((_knocking - 3.5f) * 2.4f)) : 0f;
        _hammer.Transform = _wireAt * Shift(.15f, 2.02f - .42f * swing, -.45f);
        _pawl.Transform = _wireAt * new Transform3D(new Basis(Vector3.Back, _pawlIn ? 0f : .7f), new Vector3(-1.05f + (_pawlIn ? .1f : 0f), 1.6f, -.4f));
        for (int i = 0; i < 4; i++)
        {
            var was = _wireAt.AffineInverse() * _pins[i].Position;
            float goal = _pinUp[i] ? 1.22f : 1.0f;
            _pins[i].Transform = _wireAt * Shift(PinX(i), ease >= 1f ? goal : Lerp(was.Y, goal, ease), -.3f);
        }
        _comb.Transform = _wireAt * Shift(PinX(0) - .3f + .4f * Clamp(_knocking < 0f ? 0f : _knocking, 0f, 4.2f), 1.32f, -.42f);
        _mugs.Transform = _wireAt * Shift(-.4f, .62f, done ? .15f : -.6f);
        _mugs.Visible = done;
        _wireSteam.Emitting = _steamOn && !done;
    }
}
