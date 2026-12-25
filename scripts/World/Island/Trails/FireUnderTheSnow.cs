using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Weights;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>
/// Trail F. The handrail of the miners once carried heat down to the hut. A pipe that breathes by itself, a vent in the
/// old gallery that has to stay shut for a while, three cups that remember the horizon, and cold water from above: in the
/// foothills a buried pump makes something of it that can be carried on. The water is in FireUnderTheSnow.Water.cs.
/// </summary>
public partial class FireUnderTheSnow : Trail
{
    // [texts]
    private const string Title = "Fire Under the Snow";
    private const string PipesLook = "Three pipes come out of the ground, and over them hangs a polished plate. Every few moments a patch on it goes blind, as if somebody breathed against it. A mitten of leather slides on a rail. On the lid of the bellows three miners are painted, and the one in the middle holds a mitten before his mouth.";
    private const string AirCircles = "Two wheels turn. The air goes down through one pipe and comes up again through the other, and it is cold.";
    private const string AirStops = "The bellows push back. The mitten is in the way, and no wheel turns.";
    private const string MittenThere = "The mitten covers this pipe.";
    private const string HoseLimp = "The hose jerks once and hangs limp. Out of this pipe comes only what the bellows blow into the other one.";
    private const string MineBreathes = "The hose fills by itself, slowly, and empties, and fills again. The mine breathed long before anybody built bellows. The handrail begins to tick, up the mountain and over to the old gallery in the west.";
    private const string VentLook = "Two vents in an old wall, one above the other. A flap hangs before the upper one, and its cord runs to a tread. The lower one is plugged with mortar. A picture beside them: steam pushes a sleeve under the lintel, below, and only then goes out at the top.";
    private const string ColdPlug = "The mortar is cold, and behind it nothing moves. No breath comes as far as this.";
    private const string PlugRattles = "The mortar rattles in its hole. Something presses from behind. That wants a heavier blade.";
    private const string LintelSags = "The plug bursts, and the steam takes the easy way: up, and out through the flap. It tears the prop away, and the lintel sinks onto its grate.";
    private const string SleeveIn = "With the flap held shut the steam has only one way. Below, a copper sleeve slides under the lintel and stays.";
    private const string SteamOut = "The flap flies open, and a white plume climbs up to the ridge. The lintel holds. Behind the lower vent there is a bench of warm stone, and in the south, in the foothills, a needle moves.";
    private const string CupsLook = "Three cups of ice on a bench. The water froze in them while they stood level, and one can still see its line. Now they lean, each in its own way. The wheels below turn two of them at once.";
    private const string CupsLean = "The lid rocks on the cups and jumps up again. Not all of the lines are level.";
    private const string CupsLevel = "Three lines, and behind them the horizon, and they are one. The lid sits. Through its two tubes one sees a shelf in the west, below the ridge, and a ledge over the icicles in the east. A plumb bob of copper has come down on both of them.";
    // [/texts]

    protected override string Name_ => Title;
    protected override string[] Steps => new[] { "trail_f1", "trail_f2", "trail_f3", "trail_f4", "trail_f5", "trail_f6" };
    protected override string Emblem => "seams";
    private static readonly Color Copper = Paint("c9773f"), Verdigris = Paint("5f9a86"), Snow = Paint("eef3fa"), Ice = Paint("a9d6e6"), Basalt = Paint("625d6b"), Leather = Paint("7a4e34"), Water_ = Paint("4fa3b8"), Soot = Paint("352e33");

    protected override void Raise()
    {
        MineBreathed();
        StayShut();
        HorizonInACup();
        UpwardWater();
        SilentIcicles();
        HotEnough();
    }

    // ---- F1: the mine breathed first -------------------------------------------------------------------------------------
    private Transform3D _pipesAt;
    private readonly Node3D[] _wheels = new Node3D[3];
    private Node3D _mitten, _fog, _looseHose, _tightHose;
    private int _cover = 3;
    private float _puff, _time, _blind;
    private const int Breathing = 1;
    private static float PipeX(int i) => (i - 1) * .95f;

    private void MineBreathed()
    {
        const string id = "trail_f1";
        bool done = Did(id);
        // Behind the hut, where the handrail comes down from the mountain.
        var at = _pipesAt = Facing(607.4f, 254.4f, 0f);
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -.3f, -.35f), new Vector3(3.5f, .42f, .8f), Basalt, rough: .02f);
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * 1.85f, -.4f, -.55f), new Vector3(s * 1.85f, 2.75f, -.55f), .09f, .075f, Tar, 7);
        Paint.Firm = false;
        Paint.Beam(new Vector3(-2.05f, 2.66f, -.55f), new Vector3(2.05f, 2.66f, -.55f), .13f, .13f, Tar);
        // The pipes cross behind the block, so nobody sees which one leads where.
        for (int i = 0; i < 3; i++)
        {
            float x = PipeX(i);
            Paint.Shaft(new Vector3(x, .1f, -.35f), new Vector3(x, .92f, -.35f), .12f, .12f, Copper.Lerp(Verdigris, .2f + .25f * i), 9);
            Paint.Shaft(new Vector3(x, .92f, -.35f), new Vector3(x, 1.12f, -.22f), .12f, .15f, Copper, 9);
            Paint.Shaft(new Vector3(x, 1.12f, -.22f), new Vector3(x, 1.15f, -.2f), .11f, .11f, Soot, 9);
            for (int k = 0; k < 7; k++) { float a = k * Tau / 7f; Paint.Shaft(new Vector3(x + Cos(a) * .15f, 1.1f, -.22f + Sin(a) * .15f), new Vector3(x + Cos(a) * .15f, 1.1f - Paint.Range(.08f, .2f), -.22f + Sin(a) * .15f), .02f, 0f, Ice, 5); }
            // A pin for its wheel.
            Paint.Beam(new Vector3(x, .7f, -.24f), new Vector3(x, .7f, -.02f), .03f, .03f, Iron);
        }
        foreach (float x in new[] { -.6f, .3f, 1.1f }) Paint.Shaft(new Vector3(x, .16f, -.72f), new Vector3(x * -.8f + .2f, .3f, -1.5f), .1f, .1f, Copper.Lerp(Verdigris, .5f), 7);
        for (int i = 0; i < 6; i++) Paint.Boulder(new Vector3(-2f + i * .8f, .02f, -1.3f - .2f * Sin(i * 2f)), Paint.Range(.28f, .5f), Snow, .5f, 0f, 2, 7);
        // The rail for the mitten, before the mouths.
        Paint.Shaft(new Vector3(-1.75f, 1.42f, -.12f), new Vector3(1.85f, 1.42f, -.12f), .025f, .025f, Iron, 6);
        // Two hangers for the plate, from the beam above it.
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * 1.05f, 2.35f, -.285f), new Vector3(s * 1.05f, 2.66f, -.53f), .03f, .03f, Iron, 6);
        // The plate, tilted towards whoever stands before it.
        Paint.At = at * new Transform3D(new Basis(Vector3.Right, .42f), new Vector3(0, 2.05f, -.42f));
        Paint.Block(Up(-.34f), new Vector3(2.6f, .68f, .05f), Bronze, rough: .003f);
        Paint.Block(new Vector3(0, -.29f, .02f), new Vector3(2.44f, .58f, .03f), Paint("b9c4c6"), rough: .002f);
        // The bellows on their stand, with the three miners on the lid.
        Paint.At = at * Shift(-2.75f, 0, .1f);
        Paint.Firm = true;
        Paint.Block(Up(-.3f), new Vector3(.7f, .82f, .9f), Pine, rough: .01f);
        Paint.Firm = false;
        Paint.Block(Up(.52f), new Vector3(.62f, .22f, .84f), Leather, taper: .1f, rough: .02f);
        Paint.Block(Up(.74f), new Vector3(.7f, .06f, .92f), Plank, rough: .004f);
        Paint.Shaft(new Vector3(.3f, .62f, -.2f), new Vector3(1.4f, .3f, -.4f), .06f, .06f, Leather, 7);
        Paint.At = at * new Transform3D(new Basis(Vector3.Right, -Pi / 2f), new Vector3(-2.75f, .81f, .1f));
        for (int i = 0; i < 3; i++) { float x = (i - 1) * .2f; Paint.Shaft(new Vector3(x, .06f, 0), new Vector3(x, .06f, .02f), .08f, .08f, Bone, 10); Paint.Block(new Vector3(x, -.2f, .005f), new Vector3(.15f, .17f, .02f), i == 1 ? Red : Slate, rough: .002f); if (i == 1) Signs.Draw(Paint, "mitten", new Vector3(x, .04f, .025f), .11f, Red, Tar); }
        Flush("MinePipes", 200f, false);

        for (int i = 0; i < 3; i++)
        {
            int k = i;
            _wheels[i] = Put(Thing("PipeWheel", () => { for (int n = 0; n < 6; n++) { float a = n * Tau / 6f; Paint.Face(Vector3.Zero, new Vector3(Cos(a) * .2f, Sin(a) * .2f, 0), new Vector3(Cos(a + .6f) * .17f, Sin(a + .6f) * .17f, .04f), Vector3.Forward * 9f, n % 2 == 0 ? Red : Bone); } }), at * Shift(PipeX(i), .7f, 0));
            Use($"Pipe{i + 1}", at * Shift(PipeX(i), 0, .75f), Lang.Key("Fit the hose here"), () => FitHose(k), () => !Did(id), .95f).Star = new Vector3(0, 1.32f, -.8f);
        }
        _mitten = Put(Thing("PipeMitten", () =>
        {
            Paint.Shaft(new Vector3(0, .05f, 0), new Vector3(0, -.04f, 0), .05f, .05f, Iron, 6);
            Signs.Draw(Paint, "mitten", new Vector3(0, -.2f, 0), .52f, Leather, Red, false, .16f);
        }), at);
        _fog = Put(Thing("BreathOnPlate", () => { for (int i = 0; i < 3; i++) Paint.Shaft(new Vector3(-.08f + i * .09f, .02f * Sin(i * 2f), 0), new Vector3(-.08f + i * .09f, .02f * Sin(i * 2f), .012f), .19f - .02f * i, .18f - .02f * i, Snow, 12); }), at);
        _looseHose = Put(Thing("LooseHose", () => Hose(new Vector3(2.2f, .06f, -.6f), new Vector3(1.9f, .05f, .5f), new Vector3(2.4f, .05f, .7f), new Vector3(2.6f, .05f, .1f))), at);
        _tightHose = Put(Thing("TightHose", () => Hose(new Vector3(2.2f, .06f, -.6f), new Vector3(1.7f, .5f, -.1f), new Vector3(.8f, 1.42f, .1f), new Vector3(0, 1.42f, -.02f), new Vector3(0, 1.16f, -.2f))), at);
        Put(new Knob { Name = "MittenRail", Does = Lang.Key("Push the mitten on"), When = () => !Did(id), Near = 1.15f, Star = new Vector3(0, 1.75f, -.8f), Done = () => { _cover = (_cover + 3) % 4; Sfx.Play("rope_brake", _mitten.GlobalPosition, -10f, 1.7f); } }, at * Shift(1.75f, 0, .7f));
        LeverAt("Bellows", at * Shift(-1.85f, 0, .65f), Lang.Key("Press the bellows"), Blow, () => !Did(id)).Near = 1.15f;
        Look("PipesLook", at * Shift(0, 0, 1.9f), PipesLook, 1.5f);
        Post(id, 603.4f, 256f, 10f, "prop");
        OutfitPipes();
        PosePipes(1f);
    }

    /// <summary>A hose through these points.</summary>
    private void Hose(params Vector3[] way)
    {
        for (int i = 0; i + 1 < way.Length; i++) { Paint.Shaft(way[i], way[i + 1], .065f, .065f, Leather, 7); Paint.Shaft(way[i + 1] - Up(.05f), way[i + 1] + Up(.05f), .08f, .08f, Bronze, 7); }
    }

    private void Blow()
    {
        Sfx.Play("dolphin_blow", _pipesAt * new Vector3(-2.7f, .7f, 0), -8f, 1.3f);
        if (_cover is 0 or 2) { Tell(AirStops); return; }
        _puff = 1f;
        Tell(AirCircles);
    }

    private void FitHose(int pipe)
    {
        var mouth = _pipesAt * new Vector3(PipeX(pipe), 1.2f, -.2f);
        if (_cover == pipe) { Sfx.Play("stone_knock", mouth, -10f, 1.6f); Tell(MittenThere); return; }
        if (pipe != Breathing) { Sfx.Play("dolphin_blow", mouth, -12f, 1.9f); Fx.Dust(this, mouth, .3f); Tell(HoseLimp); return; }
        Sfx.Play("vent_wake", mouth, -4f, .9f);
        Solve("trail_f1", mouth, MineBreathes);
        OutfitPipes();
    }

    private void OutfitPipes()
    {
        bool done = Did("trail_f1");
        _looseHose.Visible = !done;
        _tightHose.Visible = done;
        if (done) _cover = 3;
    }

    /// <summary>In and out, a little slower than a sleeper.</summary>
    private float Breath_ => Max(0f, Sin(_time * 1.25f));

    private void PosePipes(float ease)
    {
        float x = _cover == 3 ? 1.7f : PipeX(_cover);
        var mitten = _pipesAt.AffineInverse() * _mitten.Position;
        _mitten.Transform = _pipesAt * Shift(Lerp(mitten.X, x, ease), 1.42f, -.1f);
        // What the mine breathes out does not land straight above the pipe it comes from.
        float fog = Did("trail_f1") || _cover == Breathing ? 0f : Breath_;
        _blind = Lerp(_blind, fog, ease * .6f);
        _fog.Visible = _blind > .06f;
        if (_fog.Visible) _fog.Transform = _pipesAt * new Transform3D(new Basis(Vector3.Right, .42f) * Basis.FromScale(new Vector3(_blind * 1.5f, _blind, 1f)), new Vector3(-.62f, 2.08f, -.36f));
    }

    private void TickPipes(float dt)
    {
        _puff = MoveToward(_puff, 0f, dt * .5f);
        for (int i = 0; i < 3; i++) _wheels[i].RotateObjectLocal(Vector3.Back, dt * (i == Breathing ? .3f : .25f + 14f * _puff));
        PosePipes(1f - Exp(-8f * dt));
    }

    // ---- F2: the gallery that should stay shut ---------------------------------------------------------------------------
    private Transform3D _ventAt;
    private Node3D _flap, _sleeve, _lintel, _innerGlow;
    private Deck _tread;
    private ShellPatch _plug;
    private CpuParticles3D _plume, _hiss;
    private Cord _flapCord;
    private float _pushed, _sag, _pressing;
    private bool _burst, _sagged;
    private bool Weighted => _tread.Load >= 2;

    private void StayShut()
    {
        const string id = "trail_f2";
        bool done = Did(id);
        // On the outer lip of the bend below the gallery. One comes up to it from the road, in the west.
        var at = _ventAt = new Transform3D(new Basis(Vector3.Up, -Pi / 2f), new Vector3(401.25f, 52.2f, 229.3f));
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -3.6f, 0), new Vector3(6f, 3.6f, 4.4f), Basalt * .8f, rough: .04f);
        for (int i = 0; i < 6; i++) Paint.Block(new Vector3(-2.5f + i, -.02f, 0), new Vector3(.96f, .06f, 4.3f), Basalt * Paint.Range(1f, 1.3f), rough: .01f);
        Masonry(new Vector3(-2.6f, 0, -1.6f), new Vector3(2.6f, 0, -1.6f), 3.7f, .7f, Basalt, (s, h) => { float x = s - 2.6f; return Abs(x) < .62f && h is > .1f and < 1.05f || Abs(x) < .62f && h is > 1.95f and < 2.75f; });
        Paint.Firm = false;
        // Frost and an old track behind it; a stub of the copper pipe on either side.
        foreach (int s in new[] { -1, 1 }) { Paint.Shaft(new Vector3(s * 1.1f, .2f, -1.2f), new Vector3(s * 1.1f, 3f, -1.2f), .08f, .08f, Copper.Lerp(Verdigris, .4f), 7); Paint.Shaft(new Vector3(s * 1.1f, 3f, -1.2f), new Vector3(s * .6f, 3.3f, -1.2f), .08f, .08f, Copper, 7); }
        for (int i = 0; i < 7; i++) Paint.Boulder(new Vector3(-2.7f + i * .9f, 3.62f, -1.6f), Paint.Range(.25f, .45f), Snow, .4f, 0f, 2, 7);
        // The grate that catches the lintel.
        Paint.Block(new Vector3(0, 1.12f, -1.22f), new Vector3(1.7f, .07f, .16f), Iron, rough: .003f);
        // The gauge.
        Paint.Shaft(new Vector3(-1.75f, 2.2f, -1.26f), new Vector3(-1.75f, 2.2f, -1.16f), .3f, .3f, Bronze, 16);
        Paint.Shaft(new Vector3(-1.75f, 2.2f, -1.16f), new Vector3(-1.75f, 2.2f, -1.14f), .25f, .25f, Bone, 16);
        // The picture of what steam does here.
        Paint.Block(new Vector3(1.85f, 1.5f, -1.24f), new Vector3(.95f, 1.3f, .06f), Pine, rough: .004f);
        Paint.Block(new Vector3(1.85f, 1.55f, -1.2f), new Vector3(.85f, 1.2f, .02f), Bone, rough: .002f);
        void Arrow(float y, float x0, float x1, Color col) { Paint.Beam(new Vector3(1.85f + x0, y, -1.18f), new Vector3(1.85f + x1, y, -1.18f), .05f, .012f, col, Vector3.Up); Paint.Face(new Vector3(1.85f + x1 + .1f, y, -1.18f), new Vector3(1.85f + x1, y + .07f, -1.18f), new Vector3(1.85f + x1, y - .07f, -1.18f), Vector3.Forward * 9f, col); }
        foreach (float y in new[] { 1.72f, 2.32f }) { Paint.Beam(new Vector3(1.48f, y + .3f, -1.18f), new Vector3(2.22f, y + .3f, -1.18f), .07f, .012f, Slate, Vector3.Up); }
        Arrow(1.84f, -.3f, .12f, Red);
        Paint.Block(new Vector3(2.06f, 1.9f, -1.18f), new Vector3(.26f, .08f, .014f), Copper, rough: .001f);
        for (int i = 0; i < 3; i++) Paint.Shaft(new Vector3(1.56f + i * .1f, 2.02f + (i == 0 ? 0 : .02f), -1.18f), new Vector3(1.56f + i * .1f, 2.02f, -1.17f), .02f, .02f, Red, 6);
        Paint.Beam(new Vector3(1.85f, 2.38f, -1.18f), new Vector3(1.85f, 2.58f, -1.18f), .05f, .012f, Red, Vector3.Right);
        Paint.Face(new Vector3(1.85f, 2.68f, -1.18f), new Vector3(1.78f, 2.56f, -1.18f), new Vector3(1.92f, 2.56f, -1.18f), Vector3.Forward * 9f, Red);
        // The hump of the rock reaches up to its edge. One slab, worn by boots, shows where.
        Paint.Firm = true;
        Paint.Block(new Vector3(-.35f, -.5f, 2.45f), new Vector3(1.5f, .4f, .6f), Basalt * 1.25f, rough: .02f);
        Paint.Firm = false;
        Flush("VentWall", 240f, false);
        _innerGlow = Put(Thing("WarmBench", () => { Paint.Block(new Vector3(0, .1f, -1.75f), new Vector3(1.1f, .3f, .5f), Basalt * 1.3f, rough: .02f); for (int i = 0; i < 5; i++) Paint.Boulder(new Vector3(-.4f + i * .2f, .42f, -1.7f), .07f, Paint("ffb45e"), .8f, 0f, 2, 6); }), at);
        _innerGlow.Visible = false;

        _plug = new ShellPatch { Name = "LowerPlug", Weak = Did("trail_f1"), Broken = done, Solid = () => Tell(ColdPlug), Knocks = () => Tell(PlugRattles), Fell = () => { _burst = true; Sfx.Play("vent_wake", _ventAt * new Vector3(0, .6f, -1.2f), -2f, .9f); } };
        Put(_plug, at * Shift(0, .6f, -1.28f));
        _lintel = Put(Thing("Lintel", () => { Paint.Block(Vector3.Zero, new Vector3(1.7f, .42f, .5f), Slate, rough: .03f); foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * .7f, .05f, .27f), new Vector3(s * .7f, .36f, .27f), .06f, .03f, Iron); }), at);
        _sleeve = Put(Thing("CopperSleeve", () => { Paint.Shaft(new Vector3(-.75f, 0, 0), new Vector3(.75f, 0, 0), .15f, .15f, Copper, 12); foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .7f, 0, 0), new Vector3(s * .77f, 0, 0), .19f, .19f, Bronze, 12); }), at);
        _flap = Put(Thing("VentFlap", () => { Paint.Block(Up(-.86f), new Vector3(1.24f, .86f, .07f), Iron, rough: .004f); foreach (float y in new[] { -.2f, -.65f }) Paint.Block(new Vector3(0, y, .045f), new Vector3(1.24f, .08f, .03f), Copper, rough: .002f); }), at);
        _flapCord = Put(new Cord(Rope, .022f), Transform3D.Identity);
        _tread = new Deck { Name = "FlapTread", Half = new Vector2(.5f, .5f) };
        _tread.AddChild(Thing("Tread", () => { for (int i = 0; i < 4; i++) Paint.Block(new Vector3(0, -.08f, -.36f + i * .24f), new Vector3(.98f, .08f, .22f), Pine, rough: .003f); foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(-.08f + s * .16f, .0f, .3f), new Vector3(-.08f + s * .16f, .03f, .3f), .05f, .03f, Gold, 8); }));
        var frame = Put(new Node3D { Name = "TreadFrame" }, at);
        frame.AddChild(_tread);
        _tread.MoveTo(TreadAt);
        if (!done) Load(Weights.Load.Stone, at * new Vector3(-.95f, .07f, 1.45f), at.Origin, 9f);
        var crank = new Handle { Name = "PropCrank", Does = Lang.Key("Raise the lintel again"), Near = 1.4f, When = () => _sagged && !Did(id) };
        crank.Turned += Restore;
        Put(crank, at * Shift(2.3f, 0, 1.35f));
        Look("VentLook", at * Shift(.3f, 0, .8f), VentLook, 1.6f);
        PostAt(id, at * Shift(-2.5f, 0, 1.5f), "gauge");
        _plume = Mist("VentPlume", at * new Vector3(0, 3f, -1.2f), .4f, 26, 3.2f, 420f);
        _hiss = Mist("VentHiss", at * new Vector3(0, .5f, -1f), .3f, 14, 1.4f, 160f);
        if (done) (_pushed, _burst) = (1f, true);
        OutfitVent();
        PoseVent(1f);
    }

    private static readonly Vector3 TreadAt = new(1.9f, .16f, .1f);

    private void OutfitVent()
    {
        bool done = Did("trail_f2");
        _innerGlow.Visible = done;
        _plume.Emitting = done;
        _hiss.Emitting = !done && _burst && !_sagged;
        _plug.Weak = Did("trail_f1");
    }

    private void Restore()
    {
        (_sagged, _burst, _pushed) = (false, false, 0f);
        _plug.Mend();
        OutfitVent();
        Sfx.Play("stone_stop", _ventAt.Origin, -6f, 1.2f);
    }

    private void TickVent(float dt)
    {
        _tread.Weigh(dt);
        if (_burst && !_sagged && !Did("trail_f2"))
        {
            _hiss.Emitting = true;
            if (_pushed < 1f)
            {
                // The steam takes the easiest way there is.
                if (Weighted)
                {
                    if ((_pushed = MoveToward(_pushed, 1f, dt / 1.8f)) >= 1f) { Sfx.Play("stone_lock", _sleeve.GlobalPosition, -2f, 1.1f); Tell(SleeveIn); }
                }
                else if ((_pressing += dt) > .5f)
                {
                    (_sagged, _pressing) = (true, 0f);
                    _plume.Emitting = true;
                    GetTree().CreateTimer(2.5).Timeout += () => { if (IsInstanceValid(_plume) && !Did("trail_f2")) _plume.Emitting = false; };
                    Sfx.Play("wall_break", _lintel.GlobalPosition, -6f, 1.2f);
                    DungeonDirector.Rumble(this, .12f, 14f);
                    Tell(LintelSags);
                }
            }
            else if (!Weighted && (_pressing += dt) > .5f)
            {
                Sfx.Play("vent_wake", _flap.GlobalPosition, 0f, .7f);
                Solve("trail_f2", _flap.GlobalPosition + Vector3.Back * .5f, SteamOut);
                OutfitVent();
            }
            if (Weighted) _pressing = 0f;
        }
        PoseVent(1f - Exp(-7f * dt));
    }

    private void PoseVent(float ease)
    {
        _sag = Lerp(_sag, _sagged ? 1f : 0f, ease);
        _lintel.Transform = _ventAt * new Transform3D(new Basis(Vector3.Back, _sag * .06f), new Vector3(0, 1.4f - _sag * .2f, -1.24f));
        _sleeve.Transform = _ventAt * Shift(Lerp(2.5f, 0f, _pushed) * (_pushed >= 1f ? 0f : 1f), 1.24f, Lerp(-1.75f, -1.05f, Min(1f, _pushed * 2f)));
        _sleeve.Visible = _pushed > .02f;
        // Held by the cord, or blown up by what comes from behind.
        float open = Did("trail_f2") || _sagged ? 1.15f : Weighted ? 0f : _burst ? .9f : .16f + .03f * Sin(_time * 3f);
        float now = (_ventAt.Basis.Inverse() * _flap.Basis).GetEuler().X;
        _flap.Transform = _ventAt * new Transform3D(new Basis(Vector3.Right, Lerp(now, -open, ease)), new Vector3(0, 2.8f, -1.2f));
        _tread.MoveTo(TreadAt - Up(Weighted ? .08f : 0f));
        _flapCord.Span(_flap.Transform * new Vector3(.5f, -.8f, .06f), _ventAt * (TreadAt + new Vector3(.2f, Weighted ? -.08f : 0f, -.45f)));
    }

    // ---- F3: the horizon in a cup ----------------------------------------------------------------------------------------
    private Transform3D _benchAt;
    private readonly Node3D[] _cups = new Node3D[3];
    private readonly int[] _lean = { 3, 0, 0 };
    /// <summary>At which of its five places the old line of a cup lies level.</summary>
    private static readonly int[] LevelAt = { 1, 3, 2 };
    private static readonly (int A, int B)[] Geared = { (0, 1), (1, 2), (2, 0) };
    private Node3D _lid;
    private float _shut;
    private bool _trying;
    private const float LeanStep = .24f;

    private void HorizonInACup()
    {
        const string id = "trail_f3";
        bool done = Did(id);
        // On the summit. Whoever stands at the bench looks over it to the sea in the south.
        var at = _benchAt = Facing(684f, 132.8f, 180f, .42f);
        Paint.At = at;
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * 1.15f, -.5f, 0), new Vector3(.3f, 1.2f, .55f), Basalt, rough: .02f);
        Paint.Block(new Vector3(0, .7f, 0), new Vector3(3f, .12f, .7f), Slate, rough: .008f);
        Paint.Firm = false;
        foreach (int s in new[] { -1, 1 }) Paint.Boulder(new Vector3(s * 1.3f, .02f, -.2f), .36f, Snow, .5f, 0f, 2, 7);
        for (int i = 0; i < 3; i++)
        {
            // The cradle of a cup, and the wheel that turns it together with its neighbour.
            float x = CupX(i);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(x + s * .2f, .82f, -.1f), new Vector3(x + s * .06f, 1.02f, -.16f), .04f, .05f, Bronze);
            Paint.Shaft(new Vector3(WheelX(i), .52f, .32f), new Vector3(WheelX(i), .52f, .4f), .15f, .15f, Bronze, 12);
            var (a, b) = Geared[i];
            foreach (int c in new[] { a, b }) Paint.Beam(new Vector3(WheelX(i), .52f, .36f - .03f * i), new Vector3(CupX(c), .78f, .3f - .03f * i), .03f, .03f, new[] { Red, Teal, Gold }[i]);
            Paint.Shaft(new Vector3(WheelX(i), .52f, .4f), new Vector3(WheelX(i), .52f, .42f), .05f, .05f, new[] { Red, Teal, Gold }[i], 8);
        }
        Flush("CupBench", 160f, false);
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            _cups[i] = Put(new Node3D { Name = $"Cup{i + 1}" }, at * Shift(CupX(i), 1.06f, 0));
            _cups[i].AddChild(Thing("Cup", () =>
            {
                Paint.Shaft(new Vector3(0, -.2f, 0), new Vector3(0, .24f, 0), .13f, .25f, Copper, 14);
                Paint.Ring3(new Vector3(0, .24f, 0), Vector3.Up, .25f, .02f, Bronze, 18);
                Paint.Shaft(new Vector3(0, .2f, 0), new Vector3(0, .23f, 0), .23f, .23f, Ice, 14);
                Paint.Shaft(new Vector3(0, .02f, .2f), new Vector3(0, .02f, .3f), .05f, .05f, Iron, 8);
                // The line of the water: a white band around the cup, as slanted as the cup once stood.
                float slope = -(LevelAt[k] - 2) * LeanStep;
                for (int n = 0; n < 12; n++)
                {
                    float a = -.35f + n * (Pi + .7f) / 12f, b = a + (Pi + .7f) / 12f;
                    Vector3 P(float t) { var d = new Vector3(Cos(t), 0, Sin(t)) * .215f; return d + Up(.06f + Tan(slope) * d.X); }
                    Paint.Beam(P(a), P(b), .045f, .03f, Colors.White, Vector3.Up);
                }
            }));
            Use($"CupWheel{i + 1}", Along_(at, WheelX(i), .95f), Lang.Key("Turn the wheel"), () =>
            {
                foreach (int c in new[] { Geared[k].A, Geared[k].B }) _lean[c] = (_lean[c] + 1) % 5;
                Sfx.Play("drum_turn", _benchAt * new Vector3(WheelX(k), .6f, .4f), -12f, 1.9f);
            }, () => !_trying && !Did(id), 1f).Star = new Vector3(0, .86f, -.45f);
        }
        _lid = Put(Thing("CupLid", () =>
        {
            Paint.Block(Vector3.Zero, new Vector3(2.4f, .06f, .5f), Pine, rough: .004f);
            foreach (int s in new[] { -1, 1 }) { Paint.Shaft(new Vector3(s * .5f, .06f, -.1f), new Vector3(s * .9f, .34f, -.3f), .07f, .07f, Bronze, 10); Paint.Shaft(new Vector3(s * .9f, .34f, -.3f), new Vector3(s * .92f, .355f, -.31f), .055f, .055f, Soot, 10); }
            foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * 1.1f, .06f, 0), new Vector3(s * 1.1f, .9f, 0), .012f, .012f, Rope, 4);
        }), at);
        Paint.At = at;
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * 1.38f, .8f, -.3f), new Vector3(s * 1.38f, 2.6f, -.3f), .05f, .04f, Tar, 6);
        Paint.Beam(new Vector3(-1.5f, 2.55f, -.3f), new Vector3(1.5f, 2.55f, -.3f), .08f, .08f, Tar);
        Flush("LidFrame", 160f, false);
        LeverAt("LidLever", Along_(at, -2.1f, .35f), Lang.Key("Let the lid down"), TryLid, () => !_trying && !Did(id)).Near = 1.3f;
        Use("OverCups", Along_(at, 1.9f, 1.25f), Lang.Key("Look over the cups"), () => Peek(_benchAt * new Vector3(0, 1.42f, 2.1f), _benchAt * new Vector3(0, 1.08f, 0), 46f), null, 1.1f).Star = new Vector3(-.4f, 1.3f, -.9f);
        Look("CupsLook", Along_(at, 0, 1.9f), CupsLook, 1.3f);
        Post(id, 680.6f, 131f, 180f, "siphon", "icicles");
        if (done) { for (int i = 0; i < 3; i++) _lean[i] = LevelAt[i]; _shut = 1f; }
        PoseCups(1f);
    }

    private static float CupX(int i) => (i - 1) * .8f;
    private static float WheelX(int i) => i == 0 ? -.75f : i == 1 ? .1f : .95f;

    private void TryLid()
    {
        _trying = true;
        bool right = Enumerable.Range(0, 3).All(i => _lean[i] == LevelAt[i]);
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(v => _shut = v), 0f, right ? 1f : .8f, .9f);
        if (right)
        {
            tween.TweenCallback(Callable.From(() => { _trying = false; Sfx.Play("stone_stop", _lid.GlobalPosition, -6f, 1.5f); Solve("trail_f3", _lid.GlobalPosition, CupsLevel); OutfitBobs(); }));
            return;
        }
        tween.TweenCallback(Callable.From(() => { Sfx.Play("coffer_locked", _lid.GlobalPosition, -6f, 1.2f); Tell(CupsLean); }));
        tween.TweenMethod(Callable.From<float>(v => _shut = v), .8f, 0f, .6f);
        tween.TweenCallback(Callable.From(() => _trying = false));
    }

    private void PoseCups(float ease)
    {
        for (int i = 0; i < 3; i++)
        {
            float now = (_benchAt.Basis.Inverse() * _cups[i].Basis).GetEuler().Z;
            _cups[i].Basis = _benchAt.Basis * new Basis(Vector3.Back, Lerp(now, (_lean[i] - 2) * LeanStep, ease));
        }
        _lid.Transform = _benchAt * Shift(0, Lerp(2.05f, 1.36f, _shut), 0);
    }

    // ---- all of them ------------------------------------------------------------------------------------------------------
    protected override void Heard(string id)
    {
        if (id == "trail_f1") OutfitVent();
        if (id is "trail_f2" or "trail_f4" or "trail_f5") OutfitPump();
        if (id == "trail_f3") OutfitBobs();
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        if (Hero is not { } hero) return;
        var here = hero.GlobalPosition;
        if (here.DistanceTo(_pipesAt.Origin) < 40f) TickPipes(dt);
        if (here.DistanceTo(_ventAt.Origin) < 40f) TickVent(dt);
        if (here.DistanceTo(_benchAt.Origin) < 30f) PoseCups(1f - Exp(-9f * dt));
        if (here.DistanceTo(_siphonAt.Origin) < 40f) TickSiphon(dt);
        if (here.DistanceTo(_shutAt.Origin) < 40f) PoseShutters(1f - Exp(-9f * dt));
        if (here.DistanceTo(_pumpAt.Origin) < 40f) TickPump(dt);
        TickLoads(dt);
    }
}
