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
/// What both halves of the house have to say: a bird of cloth that rises through four hoops if their flaps know the knock
/// of the toll keeper, and pulls a wind up behind it. On the rim a pipe carries its cry on, against the water.
/// </summary>
public partial class BothHalvesOfAHouse
{
    // [texts]
    private const string HoopLook = "Four hoops over a nest, each with a flap. A flap that is up catches the wind and lifts what flies over it. One that lies flat lets it pass. Beside them a rail for a strip, read from the bottom to the top.";
    private const string EchoLacks = "The bird does not stir. {0}";
    private const string LacksRoom = "Up there, in the house on the rim, the cord hangs slack.";
    private const string LacksWindow = "The jaw of the bellows is missing: a window lies on its back in the rubble.";
    private const string LacksStrip = "The rail for the strip is empty, and nobody tells the flaps how to stand.";
    private const string BirdFalls = "The bird rises, loses the wind at one of the hoops, and flutters back into its nest.";
    private const string BirdFlies = "Lift, lift, pass, lift: the bird goes through all four and does not stop any more. The wind follows it, straight up out of the Sink. High over the rim it circles and waits.";
    private const string BirdMet = "The bird of cloth settles on your shoulder for the length of a breath. Then it cries, twice and once, and from the bank of the river in the northwest something wants to answer and cannot.";
    private const string PipeLook = "A pipe on dry ground, as long as a cart. On the right it opens towards the Sink, on the left towards the mountain. The water in it runs to the right. A cry from the Sink has to go to the left, and it needs a wide mouth to catch it at every bend. Three reeds show how far it comes.";
    private const string NoCry = "The skin of the drum is still. Down in the Sink nothing cries yet.";
    private const string CryOutside = "The cry breaks on the plug at the right end and stays outside.";
    private const string BackWash = "The water finds no way out. It comes back, spits leaves out of the bend, and pushes the plug in again.";
    private const string BendStuck = "The water presses against the bend, and it does not turn.";
    private const string CryLost = "The cry runs into a narrow neck and is lost. {0} of the three reeds have moved.";
    private const string CryThrough = "One reed after the other bows, against the stream. The cry goes out on the left, towards the mountain, and somewhere up the river a valve answers it: two knocks, and one.";
    // [/texts]

    // ---- H5: the echo that goes up ---------------------------------------------------------------------------------------
    private Transform3D _nestAt;
    private readonly Node3D[] _flaps = new Node3D[4], _tabs = new Node3D[4];
    private readonly bool[] _lift = new bool[4];
    private Node3D _bird, _wingL, _wingR, _echoStrip, _jaw;
    private Updraft _wind;
    private float _flight = -1f, _fall;
    private int _reached;
    private bool _aloft;
    private const float HoopLow = 1.75f, HoopStep = .95f;
    private Vector3 HighBird => new(_nestAt.Origin.X, 45f, _nestAt.Origin.Z);
    private static Vector3 HoopAt(int i) => new(.16f * (i % 2 == 0 ? -1 : 1), HoopLow + HoopStep * i, -1.1f + .1f * (i % 3 - 1));
    private string EchoMissing() => !Did("trail_h2") ? LacksRoom : !Did("trail_h4") ? LacksWindow : !Any("trail_h1", "trail_h3") ? LacksStrip : "";

    private void EchoGoesUp()
    {
        const string id = "trail_h5";
        bool done = Did(id);
        var foot = Middle + Radial(DegToRad(-70f)) * 18.6f;
        var at = _nestAt = Towards(On(foot.X, foot.Z), Middle);
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -.4f, -1.1f), new Vector3(1.5f, .75f, 1.3f), Grey * .75f, taper: .1f, rough: .03f);
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .95f, -.4f, -1.1f), new Vector3(s * .95f, HoopLow + HoopStep * 3f + .5f, -1.1f), .075f, .06f, Tar, 7);
        Paint.Firm = false;
        for (int i = 0; i < 4; i++)
        {
            var c = HoopAt(i);
            var tilt = new Vector3(.18f * Sin(i * 2f), 1f, .14f * Cos(i * 1.7f)).Normalized();
            Paint.Ring3(c, tilt, .55f, .035f, Bronze, 22);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(c + new Vector3(s * .54f, 0, 0), new Vector3(s * .95f, c.Y + .06f, -1.1f), .045f, .045f, Iron);
        }
        // A nest of twigs with an opening for the wind, and the board with the four handles.
        for (int i = 0; i < 16; i++) { float a = i * Tau / 16f; Paint.Shaft(new Vector3(Cos(a) * .42f, .4f + .05f * (i % 3), -1.1f + Sin(a) * .42f), new Vector3(Cos(a + .7f) * .44f, .47f, -1.1f + Sin(a + .7f) * .44f), .035f, .03f, Tar * 1.3f, 5); }
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * 1.75f, -.3f, 0), new Vector3(.12f, 1.2f, .12f), Tar, rough: .003f);
        Paint.Block(new Vector3(0, .72f, 0), new Vector3(3.7f, .32f, .1f), Pine, rough: .004f);
        for (int i = 0; i < 4; i++)
        {
            // As many dashes as the hoop has below it, and its own.
            for (int k = 0; k <= i; k++) Paint.Block(new Vector3(TabX(i) + .24f, .76f + k * .065f, .055f), new Vector3(.14f, .03f, .012f), Bone, rough: .001f);
        }
        // The rail for the strip, upright beside the hoops.
        foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(1.45f + s * .13f, HoopLow - .45f, -1.05f), new Vector3(1.45f + s * .13f, HoopLow + HoopStep * 3f + .45f, -1.05f), .03f, .05f, Iron, Vector3.Right);
        for (int i = 0; i < 2; i++) Paint.Beam(new Vector3(.95f, HoopLow + i * 2.4f, -1.1f), new Vector3(1.35f, HoopLow + i * 2.4f, -1.06f), .04f, .04f, Iron);
        Flush("NestStand", 200f, false);
        for (int i = 0; i < 4; i++)
        {
            int k = i;
            _flaps[i] = Put(Thing("HoopFlap", () => { Paint.Block(new Vector3(0, -.015f, .24f), new Vector3(.44f, .03f, .46f), Cloth, rough: .004f); Paint.Beam(new Vector3(-.24f, 0, 0), new Vector3(.24f, 0, 0), .035f, .035f, Bronze); Paint.Beam(new Vector3(-.2f, .01f, .45f), new Vector3(.2f, .01f, .45f), .05f, .02f, Red); }, 120f), at);
            _tabs[i] = Put(Thing("FlapTab", () => { Paint.Beam(Vector3.Zero, new Vector3(0, .2f, .05f), .06f, .04f, Bronze); Paint.Shaft(new Vector3(-.05f, .22f, .055f), new Vector3(.05f, .22f, .055f), .035f, .035f, Red, 8); }), at);
            Use($"Flap{i + 1}", Along_(at, TabX(i), .85f), "", () => { _lift[k] = !_lift[k]; Sfx.Play("glass_unfold", _flaps[k].GlobalPosition, -8f, _lift[k] ? 1.2f : .9f); }, () => _flight < 0f && !Did(id) && !_aloft, .95f).Says = () => _lift[k] ? Lang.Key("Lay the flap flat") : Lang.Key("Put the flap up");
            GetNode<Knob>($"Flap{i + 1}").Star = new Vector3(0, 1.35f, -.8f);
        }
        _echoStrip = Put(Thing("EchoStrip", () =>
        {
            Paint.Block(new Vector3(0, -.4f, -.012f), new Vector3(.2f, HoopStep * 3f + .8f, .02f), Copper, rough: .001f);
            for (int i = 0; i < 4; i++) if (Knock[i]) Paint.Shaft(new Vector3(0, HoopStep * i, -.004f), new Vector3(0, HoopStep * i, .004f), .07f, .07f, Paint("20262b"), 12);
        }, 120f), at * Shift(1.45f, HoopLow, -1.03f));
        _bird = Put(new Node3D { Name = "ClothBird" }, at);
        _bird.AddChild(Thing("Body", () => { Paint.Boulder(Vector3.Zero, .13f, Cloth, .75f, 0f, 2, 7); Paint.Face(new Vector3(0, 0, .1f), new Vector3(-.1f, 0, .36f), new Vector3(.1f, .02f, .36f), Up(-1f), Red); Paint.Shaft(new Vector3(0, .05f, -.1f), new Vector3(0, .06f, -.24f), .045f, .01f, Gold, 6); }, 260f));
        foreach (int s in new[] { -1, 1 })
        {
            var wing = Thing("Wing", () => { Paint.Face(new Vector3(0, 0, -.1f), new Vector3(s * .46f, .03f, .02f), new Vector3(0, 0, .14f), Up(-1f), Cloth); Paint.Face(new Vector3(s * .3f, .02f, -.03f), new Vector3(s * .46f, .03f, .02f), new Vector3(s * .3f, .02f, .07f), Up(-1f), Red); }, 260f);
            _bird.AddChild(wing);
            if (s < 0) _wingL = wing; else _wingR = wing;
        }
        _wind = Put(new Updraft { Name = "BirdWind", Radius = 4.4f, Height = 98f, Speed = 9.5f, Gather = 4.6f, Active = done }, at * Shift(0, .3f, -1.1f));
        Lamp(at * new Vector3(-2.05f, -.3f, .1f));
        LeverAt("BirdLever", Along_(at, -2.7f, .2f), Lang.Key("Let the bird go"), Release, () => _flight < 0f && !_aloft && !Did(id)).Near = 1.35f;
        Look("HoopLook", Along_(at, 0, 2.1f), HoopLook, 1.2f);
        PostAt(id, Towards(On((at * new Vector3(3.4f, 0, .4f)).X, (at * new Vector3(3.4f, 0, .4f)).Z), Middle), "reeds");
        if (done) { for (int i = 0; i < 4; i++) _lift[i] = Knock[i]; _aloft = true; }
        OutfitEcho();
        PoseEcho(1f);
    }

    private static float TabX(int i) => -1.35f + i * .9f;

    private void OutfitEcho()
    {
        if (_echoStrip == null) return;
        _echoStrip.Visible = Any("trail_h1", "trail_h3");
    }

    private void Release()
    {
        string lacks = EchoMissing();
        if (lacks != "") { Sfx.Play("vent_wake", _nestAt.Origin, -8f, 1.2f); Tell(Lang.T(EchoLacks, Lang.T(lacks))); return; }
        (_flight, _reached, _fall) = (0f, 0, 0f);
        Sfx.Play("vent_wake", _nestAt.Origin, 0f, .8f);
    }

    private void TickEcho(float dt, Vector3 here)
    {
        // The bird circles high above the place, so distance counts only over the map.
        if (((here - _nestAt.Origin) with { Y = 0f }).Length() > 60f) return;
        if (_flight >= 0f)
        {
            if (_fall > 0f)
            {
                if ((_fall += dt) > 1.1f) { (_flight, _fall) = (-1f, 0f); Tell(BirdFalls); }
            }
            else
            {
                _flight += dt / 1.1f;
                // At every hoop it is decided anew.
                while (_reached < 4 && _flight > _reached + 1f)
                {
                    if (_lift[_reached] != Knock[_reached]) { _fall = .01f; Sfx.Play("vesper_flap", _bird.GlobalPosition, -2f, 1.2f); break; }
                    Sfx.Play("glass_ring", _bird.GlobalPosition, -6f, .8f + .15f * _reached);
                    _reached++;
                }
                if (_reached == 4 && _flight > 4.7f)
                {
                    (_flight, _aloft) = (-1f, true);
                    _wind.SetActive(true);
                    Sfx.Play("sink_exhale", _nestAt.Origin, -2f, 1.2f);
                    Tell(BirdFlies);
                }
            }
        }
        if (_aloft && !Did("trail_h5") && here.DistanceTo(_bird.GlobalPosition) < 3.2f)
        {
            Sfx.Play("bird", _bird.GlobalPosition, 0f, .8f);
            Solve("trail_h5", _bird.GlobalPosition, BirdMet);
            OutfitPipe();
        }
        PoseEcho(1f - Exp(-8f * dt));
    }

    private void PoseEcho(float ease)
    {
        for (int i = 0; i < 4; i++)
        {
            float goal = _lift[i] ? -.95f : 0f, now = (_nestAt.Basis.Inverse() * _flaps[i].Basis).GetEuler().X;
            _flaps[i].Transform = _nestAt * new Transform3D(new Basis(Vector3.Right, ease >= 1f ? goal : Lerp(now, goal, ease)), HoopAt(i) + new Vector3(0, -.03f, .5f));
            _tabs[i].Transform = _nestAt * new Transform3D(new Basis(Vector3.Right, _lift[i] ? -.35f : 1.1f), new Vector3(TabX(i), _lift[i] ? .98f : .92f, .06f));
        }
        Vector3 at;
        var turn = _nestAt.Basis;
        if (_aloft)
        {
            // Over the rim it draws its circles. The nearest way there leads through the wind.
            float a = _time * .7f;
            var goal = HighBird + Radial(a) * 1.3f + Up(.4f * Sin(_time * 1.3f));
            // Whoever comes up to it is met halfway.
            if (!Did("trail_h5") && ease < 1f && Hero is { } hero && hero.GlobalPosition.DistanceTo(goal) < 13f) goal = hero.GlobalPosition + Up(1.7f);
            at = ease >= 1f ? goal : _bird.Position.MoveToward(goal, 14f * GetPhysicsProcessDeltaTime_);
            turn = new Basis(Vector3.Up, -a);
        }
        else
        {
            float t = Max(0f, _flight), y = t < 1f ? Lerp(.55f, HoopLow, t) : HoopLow + HoopStep * (t - 1f);
            if (_fall > 0f) y = Lerp(HoopLow + HoopStep * _reached, .55f, Min(1f, _fall));
            float x = .16f * Sin(t * Pi) * (t > 0f ? 1f : 0f);
            at = _nestAt * new Vector3(x, y, -1.1f);
        }
        _bird.Transform = new Transform3D(turn, at);
        float beat = _aloft || _flight >= 0f ? Sin(_time * (_aloft ? 7f : 15f)) * .6f : -.5f;
        _wingL.Rotation = new Vector3(0, 0, -beat);
        _wingR.Rotation = new Vector3(0, 0, beat);
    }

    private float GetPhysicsProcessDeltaTime_ => (float)GetPhysicsProcessDeltaTime();

    // ---- H6: speaking against the water ----------------------------------------------------------------------------------
    private Transform3D _pipeAt;
    private readonly Node3D[] _bends = new Node3D[2], _reeds = new Node3D[3];
    private Node3D _inPlug, _outPlug, _skin, _runs, _rail;
    private readonly int[] _mouth = { 2, 1 };
    private bool _inOpen, _outOpen;
    private float _cry = -1f, _spit;
    private int _heard;
    private const int Wide = 0;
    private static float BendX(int i) => i == 0 ? -.85f : .85f;
    private static float ReedX(int i) => 1.75f - i * 1.75f;

    private void AgainstTheWater()
    {
        const string id = "trail_h6";
        bool done = Did(id);
        var at = _pipeAt = Facing(476.6f, 425f, 0f);
        Paint.At = at;
        Paint.Firm = true;
        foreach (float x in new[] { -2.3f, 0f, 2.3f }) Paint.Block(new Vector3(x, -.4f, -.3f), new Vector3(.4f, 1.05f, .5f), Basalt, rough: .02f);
        Paint.Firm = false;
        // Straight pieces between the bends. Their upper half is open, so one sees the water.
        foreach (var (a, b) in new[] { (-2.9f, -1.2f), (-.5f, .5f), (1.2f, 2.9f) })
        {
            for (int k = 0; k < 5; k++) { float t = Pi + k * Pi / 4f; Paint.Beam(new Vector3(a, .92f + Sin(t) * .24f, -.3f + Cos(t) * .24f), new Vector3(b, .92f + Sin(t) * .24f, -.3f + Cos(t) * .24f), .2f, .03f, Copper.Lerp(Paint("5f9a86"), .1f * k), new Vector3(0, Cos(t), -Sin(t))); }
            foreach (float x in new[] { a, b }) Paint.Ring3(new Vector3(x, .92f, -.3f), Vector3.Right, .27f, .03f, Bronze, 18);
        }
        // Outwards: a mouth to the mountain in the west, a throat and a drum to the Sink in the east.
        for (int k = 0; k < 10; k++) { float a = k * Tau / 10f, b = (k + 1) * Tau / 10f; Vector3 P(float t, float r, float x) => new(x, .92f + Sin(t) * r, -.3f + Cos(t) * r); Paint.Face(P(a, .27f, 2.9f), P(b, .27f, 2.9f), P(b, .55f, 3.45f), new Vector3(3.1f, .92f, -.3f), Bronze); Paint.Face(P(a, .27f, 2.9f), P(b, .55f, 3.45f), P(a, .55f, 3.45f), new Vector3(3.1f, .92f, -.3f), Bronze); }
        // An arrow in the stone for the water.
        Paint.At = at * new Transform3D(Basis.Identity, new Vector3(0, .42f, -.03f));
        Paint.Beam(new Vector3(-.13f, 0, 0), new Vector3(.08f, 0, 0), .04f, .015f, Glass, Vector3.Up);
        Paint.Face(new Vector3(.18f, 0, .004f), new Vector3(.06f, .07f, .004f), new Vector3(.06f, -.07f, .004f), Vector3.Forward * 9f, Glass);
        Flush("SpeakingPipe", 160f, false);
        for (int i = 0; i < 2; i++)
        {
            int k = i;
            _bends[i] = Put(Thing("Bend", () =>
            {
                // A round box, and in it a horn: narrow on one side, wide on the other.
                Paint.Shaft(new Vector3(0, -.3f, 0), new Vector3(0, -.24f, 0), .37f, .37f, Bronze, 16);
                for (int n = 0; n < 8; n++) { float a = n * Tau / 8f, b = (n + 1) * Tau / 8f; Vector3 P(float t, float r, float x) => new(x, Sin(t) * r, Cos(t) * r); Paint.Face(P(a, .09f, -.32f), P(b, .09f, -.32f), P(b, .27f, .33f), Vector3.Zero, n % 2 == 0 ? Copper : Copper * .85f); Paint.Face(P(a, .09f, -.32f), P(b, .27f, .33f), P(a, .27f, .33f), Vector3.Zero, n % 2 == 0 ? Copper : Copper * .85f); }
                Paint.Ring3(new Vector3(.33f, 0, 0), Vector3.Right, .28f, .03f, Red, 16);
                Paint.Shaft(new Vector3(0, .2f, 0), new Vector3(0, .42f, 0), .04f, .05f, Iron, 7);
            }), at);
            Use($"Bend{i + 1}", Along_(at, BendX(i), .75f), Lang.Key("Turn the bend"), () =>
            {
                if (_inOpen) { Sfx.Play("splash_small", _bends[k].GlobalPosition, -4f, 1.2f); Tell(BendStuck); return; }
                _mouth[k] = (_mouth[k] + 1) % 4;
                Sfx.Play("vane_turn", _bends[k].GlobalPosition, -8f, 1.2f);
            }, () => _cry < 0f && !Did(id), 1f).Star = new Vector3(0, 1.5f, -.95f);
        }
        for (int i = 0; i < 3; i++) _reeds[i] = Put(Thing("Reed", () => { Paint.Shaft(Vector3.Zero, Up(.62f), .02f, .012f, Moss, 5); Paint.Shaft(Up(.62f), Up(.86f), .045f, .035f, Paint("7a4e34"), 7); }), at);
        _inPlug = Put(Thing("InPlug", () => { Paint.Block(Up(-.26f), new Vector3(.1f, .56f, .5f), Pine, rough: .004f); Paint.Beam(Up(.28f) - Vector3.Back * .16f, Up(.28f) + Vector3.Back * .16f, .06f, .06f, Red); }), at);
        _outPlug = Put(Thing("OutPlug", () => { Paint.Block(Up(-.26f), new Vector3(.1f, .56f, .5f), Pine, rough: .004f); Paint.Beam(Up(.28f) - Vector3.Back * .16f, Up(.28f) + Vector3.Back * .16f, .06f, .06f, Teal); }), at);
        _runs = Put(Thing("PipeWater", () => { foreach (var (a, b) in new[] { (-2.9f, -1.2f), (-.5f, .5f), (1.2f, 2.5f) }) Paint.Block(new Vector3((a + b) / 2f, .82f, -.3f), new Vector3(b - a, .05f, .4f), Glass * .8f, rough: .001f); }), at);
        Use("OutPlugKnob", Along_(at, -2.35f, .75f), "", () => { _outOpen = !_outOpen; if (!_outOpen && _inOpen) Backwash(); Sfx.Play("stone_slide", _outPlug.GlobalPosition, -8f, 1.6f); }, () => _cry < 0f && !Did(id), 1f).Says = () => _outOpen ? Lang.Key("Push the plug in") : Lang.Key("Pull the plug");
        Use("InPlugKnob", Along_(at, 2.35f, .75f), "", () => { _inOpen = !_inOpen; Sfx.Play("stone_slide", _inPlug.GlobalPosition, -8f, 1.6f); if (_inOpen && !_outOpen) Backwash(); }, () => _cry < 0f && !Did(id), 1f).Says = () => _inOpen ? Lang.Key("Push the plug in") : Lang.Key("Pull the plug");
        foreach (string plug in new[] { "OutPlugKnob", "InPlugKnob" }) GetNode<Knob>(plug).Star = new Vector3(0, 1.65f, -1.05f);
        _skin = Put(Thing("DrumSkin", () => { Paint.Shaft(new Vector3(0, 0, 0), new Vector3(.02f, 0, 0), .5f, .5f, Cloth, 18); Paint.Ring3(Vector3.Zero, Vector3.Right, .52f, .03f, Red, 18); }), at);
        LeverAt("CryLever", Along_(at, 3.75f, .7f), Lang.Key("Strike the drum"), Cry, () => _cry < 0f && !Did(id)).Near = 1.3f;
        Look("PipeLook", at * Shift(0, 0, 2.1f), PipeLook, 1.3f);
        PostAt(id, Facing(472.4f, 426.2f, 10f), "rivet");
        // A handrail along the lip, once somebody has answered.
        _rail = Put(Thing("LipRail", () =>
        {
            Paint.At = Transform3D.Identity;
            Vector3? last = null;
            for (int i = 0; i < 9; i++)
            {
                var p = On(480.4f + .25f * i, 412f + i * 2.4f);
                Paint.Shaft(p - Up(.3f), p + Up(.98f), .055f, .045f, Iron, 6);
                if (last is { } q) Paint.Shaft(q, p + Up(.98f), .05f, .05f, Copper, 7);
                last = p + Up(.98f);
            }
        }, 200f), Transform3D.Identity);
        if (done) (_inOpen, _outOpen, _mouth[0], _mouth[1]) = (true, true, Wide, Wide);
        OutfitPipe();
        PosePipe(1f);
    }

    private void OutfitPipe()
    {
        if (_rail != null) _rail.Visible = Did("trail_h6");
    }

    private void Backwash()
    {
        _inOpen = false;
        _spit = 1f;
        var there = _pipeAt * new Vector3(BendX(1), 1.1f, -.3f);
        Sfx.Play("splash", there, -4f, 1.4f);
        VaultKit.Shatter(this, there, new Color("5c7a3a"), 16, 2.6f);
        Tell(BackWash);
    }

    private void Cry()
    {
        var there = _pipeAt * new Vector3(3.4f, .95f, -.3f);
        if (!Did("trail_h5")) { Sfx.Play("bell_dumb", there, -8f, .7f); Tell(NoCry); return; }
        Sfx.Play("bird", there, 0f, .7f);
        if (!_inOpen) { Tell(CryOutside); return; }
        _cry = 0f;
        // It comes from the right: past the plug, through the right bend, through the left one.
        _heard = _mouth[1] != Wide ? 1 : _mouth[0] != Wide ? 2 : 3;
    }

    private void TickPipe(float dt)
    {
        _spit = MoveToward(_spit, 0f, dt);
        if (_cry >= 0f && (_cry += dt) > .55f * _heard + .7f)
        {
            _cry = -1f;
            if (_heard < 3) Tell(Lang.T(CryLost, _heard));
            else { Sfx.Play("stone_answer", _pipeAt * new Vector3(-3f, 1f, -.3f), 0f, .9f); Solve("trail_h6", _pipeAt * new Vector3(-2.6f, 1.4f, -.2f), CryThrough); OutfitPipe(); }
        }
        PosePipe(1f - Exp(-9f * dt));
    }

    private void PosePipe(float ease)
    {
        for (int i = 0; i < 2; i++)
        {
            float now = (_pipeAt.Basis.Inverse() * _bends[i].Basis).GetEuler().Y;
            _bends[i].Transform = _pipeAt * new Transform3D(new Basis(Vector3.Up, LerpAngle(now, _mouth[i] * Pi / 2f, ease)), new Vector3(BendX(i), .92f, -.3f));
        }
        for (int i = 0; i < 3; i++)
        {
            // Water bends them a little to the right, the cry far to the left.
            float bow = _inOpen ? -.12f + .03f * Sin(_time * 3f + i) : .02f * Sin(_time + i);
            if (_cry >= 0f && i < _heard) bow += .95f * Max(0f, 1f - Abs(_cry - .3f - .55f * i) / .32f);
            _reeds[i].Transform = _pipeAt * new Transform3D(new Basis(Vector3.Back, bow), new Vector3(ReedX(i), 1.05f, -.42f));
        }
        float Height(Node3D plug, bool open) { float was = (_pipeAt.AffineInverse() * plug.Position).Y, goal = open ? 1.55f : .95f; return ease >= 1f ? goal : Lerp(was, goal, ease); }
        _inPlug.Transform = _pipeAt * Shift(2.6f, Height(_inPlug, _inOpen), -.3f);
        _outPlug.Transform = _pipeAt * Shift(-2.6f, Height(_outPlug, _outOpen), -.3f);
        _runs.Visible = _inOpen;
        _skin.Transform = _pipeAt * new Transform3D(Basis.FromScale(new Vector3(1f, 1f, 1f) * (1f + .06f * (_cry is >= 0f and < .4f ? Sin(_cry * 60f) : 0f))), new Vector3(3.46f, .92f, -.3f));
    }
}
