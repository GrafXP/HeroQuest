using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>Two gulls and an arch, two shutters on the white rock, and the table of the pilot.</summary>
public partial class CoastOnTwoCharts
{
    // [texts]
    private const string RailLook = "Seven pairs of feet along a rail, and in front of it two brass gulls on posts, one close and one farther out. From one of the places both of them fly through the arch as one.";
    private const string TwoGulls = "One gull here, one gull there. They do not fly together.";
    private const string OneGull = "The two gulls are one, with four wings, right in the gap of the arch.";
    private const string VaneWrong = "The vane comes down, and its shadow falls between the gulls.";
    private const string VaneRight = "The vane comes down over a gull with four wings, and its shadow points to a pin in the rail. It turns by itself. A shallow notch is cut into its head, like a dip in a coastline. On the eastern cliff a pennant goes up.";
    private const string SlitLook = "Two boards in a frame on the edge of the rock. One has an upright slit, one a level one. Whoever looks through both sees only a small piece of the cliff over there. A little gull on top looks back at the land.";
    private const string CatchHolds = "The catch does not move. There is a hook on it, and the hook wants to see another one.";
    private const string HookSeen = "Through both slits one sees the painted hook, over there on the cliff. The catch gives way. A slate falls out of the frame, with two shallow rocks marked on it, one at each end.";
    private const string TableLacks = "A table with nine fields and a frame that folds down on it. It lacks {0}.";
    private const string LackPins = "the chart, and the pins that hold its north", LackStrip = "a strip that says where the shallows are", LackNotch = "something that marks the dip in the coast";
    private const string TableLook = "The chart shows the coast as one sees it from the land. The pilot drew it as it lies in the water. The strip belongs where the sea is, the notch where the land dips, opposite of it.";
    private const string FrameNo = "The frame prints three marks into the damp salt. The two shallows lie on dry land, or the notch in the sea. It opens again.";
    private const string FrameYes = "Three clean marks in the salt: two on the left, at the top and at the bottom, one in the middle of the right side. Behind the headland a mask of slate rises over the salt works.";
    // [/texts]

    // ---- G4: a gull with four wings ---------------------------------------------------------------------------------------------
    private Vector3 _stageAt, _gap;
    private readonly Node3D[] _brass = new Node3D[2];
    private Node3D _vane, _pennant;
    private int _place = 1;
    private float _dipped;
    private const int RightPlace = 5;
    private static readonly Vector3 Stage = new(1054.4f, 21.75f, 450.4f);
    /// <summary>The eye at each of the seven places along the rail.</summary>
    private static Vector3 EyeOf(int i) => Stage + new Vector3(.45f, 1.55f, -2.88f + i * .96f);

    private void FourWings()
    {
        const string id = "trail_g4";
        bool done = Did(id);
        _stageAt = Stage;
        // The gap under the arch, a good way above the waves.
        _gap = new Vector3(1092f, 8.6f, 446f);
        Paint.At = new Transform3D(Basis.Identity, Stage);
        Paint.Firm = true;
        for (int i = 0; i < 18; i++) Paint.Block(new Vector3(0, -.13f, -3.6f + i * .5f), new Vector3(1.9f, .13f, .48f), Drift * Paint.Range(.84f, 1.08f), rough: .005f);
        for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) { var p = new Vector3(s * .82f, 0, -3.5f + i * 2.8f); float ground = On(Stage.X + p.X, Stage.Z + p.Z).Y - Stage.Y; Paint.Shaft(p + Up(ground - .6f), p - Up(.13f), .12f, .1f, Tar, 7); }
        // The rail to the sea, and the steps in the north, where the ground is high.
        for (int i = 0; i < 9; i++) Paint.Shaft(new Vector3(.88f, -.1f, -3.6f + i * 1.07f), new Vector3(.88f, .98f, -3.6f + i * 1.07f), .05f, .045f, Tar, 6);
        Paint.Beam(new Vector3(.88f, 1f, -3.75f), new Vector3(.88f, 1f, 5.1f), .13f, .09f, Pine);
        Paint.Firm = false;
        for (int i = 0; i < 7; i++) foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(.22f, .004f, EyeOf(i).Z - Stage.Z + s * .13f), new Vector3(.32f, .012f, .13f), i % 2 == 0 ? Bone : Teal, rough: .002f);
        // The same picture on a board, for days on which the sea hides the arch.
        Signs.Draw(Paint, "arch", new Vector3(0, 0, 0), .01f, Bone, Bone);
        Paint.Firm = true;
        Steps_(new Transform3D(new Basis(Vector3.Up, Pi), Stage + new Vector3(0, 0, -3.84f)), 1.8f);
        Flush("GullStage", 200f, false, "wood");
        // The two gulls stand on the line from the sixth place to the gap.
        var eye = EyeOf(RightPlace);
        for (int i = 0; i < 2; i++)
        {
            float t = i == 0 ? .075f : .125f, k = i == 0 ? .6f : 1f;
            var p = eye.Lerp(_gap, t);
            Paint.At = Transform3D.Identity;
            Paint.Firm = true;
            Paint.Shaft(On(p.X, p.Z) - Up(.8f), p - Up(.1f * k), .07f, .045f, Tar, 7);
            Paint.Firm = false;
            int s = i == 0 ? 1 : -1;
            _brass[i] = Put(new Node3D { Name = $"BrassGull{i + 1}" }, new Transform3D(Basis.LookingAt((_gap - eye).Normalized(), Vector3.Up), p));
            _brass[i].AddChild(Thing("Gull", () =>
            {
                Paint.Boulder(new Vector3(0, 0, 0), .11f * k, Gold, .8f, 0f, 3, 8);
                Paint.Shaft(new Vector3(0, .05f * k, -.08f * k), new Vector3(0, .07f * k, -.24f * k), .035f * k, .008f, Bronze, 6);
                // The near one holds its wings up, the far one down. Together they have four.
                foreach (int w in new[] { -1, 1 }) for (int n = 0; n < 5; n++) Paint.Face(new Vector3(w * (.08f + n * .09f) * k, s * (.02f + n * .05f) * k, .05f * k), new Vector3(w * (.17f + n * .09f) * k, s * (.07f + n * .05f) * k, .05f * k), new Vector3(w * (.1f + n * .09f) * k, s * (-.08f + n * .06f) * k, .06f * k), Vector3.Forward * 9f, n % 2 == 0 ? Gold : Bronze);
            }, 160f));
        }
        Flush("GullPosts", 200f);
        // A vane that can be let down before the sight, in a frame that runs along the rail.
        _vane = Put(Thing("SightVane", () => { Paint.Beam(new Vector3(0, 0, -.3f), new Vector3(0, 0, .3f), .05f, .04f, Bronze); Paint.Shaft(new Vector3(0, -.02f, 0), new Vector3(0, .34f, 0), .02f, .016f, Bronze, 6); foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(0, .32f, 0), new Vector3(0, .42f, s * .16f), .014f, .006f, Gold, 5); }), Transform3D.Identity);
        for (int i = 0; i < 7; i++)
        {
            int k = i;
            Use($"GullPlace{i + 1}", new Transform3D(Basis.Identity, Stage + new Vector3(.2f, 0, EyeOf(i).Z - Stage.Z)), Lang.Key("Look along the gulls"), () =>
            {
                _place = k;
                // Turned so that the near gull and the arch are both in the picture. From the right place they are one.
                Vector3 from = EyeOf(k), gull = (_brass[0].GlobalPosition - from).Normalized(), arch = (_gap - from).Normalized();
                Peek(from, from + (gull + arch) * 10f, 42f);
                Tell(k == RightPlace ? OneGull : TwoGulls);
            }, null, .8f).Star = new Vector3(.68f, 1.2f, 0);
        }
        LeverAt("VaneLever", new Transform3D(new Basis(Vector3.Up, Pi / 2f), Stage + new Vector3(-.62f, 0, 4.45f)), Lang.Key("Let the vane down"), DropVane, () => !Did(id) && _dipped <= 0f).Near = 1.3f;
        Look("RailLook", new Transform3D(Basis.Identity, Stage + new Vector3(-.75f, 0, -2.6f)), RailLook, 1.1f);
        Post(id, 1051.6f, 447.4f, -90f, "slits", "mask");
        // The pennant on the pole where the leap to the white rock begins.
        _pennant = Put(Thing("LeapPennant", () => { for (int i = 0; i < 3; i++) Paint.Tri(new Vector3(0, -.45f * i, 0), new Vector3(0, -.45f * i - .38f, 0), new Vector3(-1.2f + .2f * i, -.45f * i - .19f, -.3f), i % 2 == 0 ? Red : Salt, .5f); }, 300f), new Transform3D(Basis.Identity, On(1119f, 525.6f) + Up(4.9f)));
        _pennant.Visible = done;
        if (done) (_place, _dipped) = (RightPlace, 1f);
        PoseVanes(1f);
    }

    private void DropVane()
    {
        bool right = _place == RightPlace;
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(v => _dipped = v), 0f, 1f, .5f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
        Sfx.Play("stone_knock", _vane.GlobalPosition, -4f, 1.7f);
        if (right)
        {
            _pennant.Visible = true;
            Solve("trail_g4", _vane.GlobalPosition, VaneRight);
            OutfitTable();
            return;
        }
        tween.TweenInterval(.7f);
        tween.TweenMethod(Callable.From<float>(v => _dipped = v), 1f, 0f, .5f);
        Tell(VaneWrong);
    }

    private void PoseVanes(float ease)
    {
        var goal = EyeOf(_place) + new Vector3(.45f, Lerp(.35f, -.42f, _dipped), 0);
        _vane.Position = ease >= 1f ? goal : new Vector3(goal.X, goal.Y, Lerp(_vane.Position.Z, goal.Z, ease));
    }

    // ---- G5: the sea has a back door ---------------------------------------------------------------------------------------------------
    private Transform3D _shutterAt;
    private Node3D _uprightBoard, _levelBoard, _slate;
    private int _across, _above = 4;
    private Vector3 _peephole, _hook;
    private const int RightAcross = 3, RightAbove = 1;

    private void BackDoor()
    {
        const string id = "trail_g5";
        bool done = Did(id);
        // On the western edge of the white rock. One stands on it and looks back at the cliff.
        var at = _shutterAt = new Transform3D(new Basis(Vector3.Up, Pi / 2f), new Vector3(1176.6f, 9.02f, 523.2f));
        _peephole = at * new Vector3(0, 1.55f, 1.25f);
        _hook = new Vector3(1130.2f, 25.5f, 522.2f);
        Paint.At = new Transform3D(new Basis(Vector3.Up, Pi / 2f), _hook);
        // The hook itself, as tall as a man, on boards that hang from the edge of the cliff.
        for (int i = 0; i < 6; i++) Paint.Block(new Vector3(-1.6f + i * .64f, -2.3f, -.1f), new Vector3(.62f, 4.6f, .1f), Drift * Paint.Range(.8f, 1.05f), rough: .01f);
        Signs.Draw(Paint, "anglehook", new Vector3(0, 0, .0f), 4.2f, Red, Red, false, .06f);
        // Two ropes lead over the edge to stakes on the crest. Each touches the rock where a tight rope would.
        var board = Paint.At;
        Paint.At = Transform3D.Identity;
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 low = board * new Vector3(s * 1.3f, 2.2f, -.1f), edge = low, stake = On(1125.2f, low.Z);
            float steep = float.MinValue;
            for (float x = low.X - .6f; x > stake.X + .6f; x -= .1f)
            {
                var p = On(x, low.Z) + Up(.07f);
                float slope = (p.Y - low.Y) / (low.X - x);
                if (slope > steep) (steep, edge) = (slope, p);
            }
            var knot = stake + Up(.34f);
            Paint.Shaft(low, edge, .04f, .04f, Rope, 5);
            Paint.Shaft(edge, knot, .04f, .04f, Rope, 5);
            Paint.Shaft(stake + new Vector3(.12f, -.5f, 0), stake + new Vector3(-.16f, .62f, 0), .075f, .06f, Drift, 7);
            Paint.Ring3(knot, Vector3.Up, .085f, .03f, Rope, 8);
        }
        Flush("CliffHook", 0f);
        Paint.At = at;
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * 1.55f, -.6f, .08f), new Vector3(s * 1.55f, 2.95f, .08f), .1f, .085f, Drift, 7);
        Paint.Firm = false;
        Paint.Beam(new Vector3(-1.75f, 2.9f, .08f), new Vector3(1.75f, 2.9f, .08f), .14f, .14f, Drift);
        Paint.Beam(new Vector3(-1.6f, .5f, .08f), new Vector3(1.6f, .5f, .08f), .12f, .12f, Drift);
        // The little gull on top looks back at the land.
        Paint.Boulder(new Vector3(0, 3.12f, .08f), .13f, Salt, .85f, 0f, 3, 8);
        Paint.Shaft(new Vector3(0, 3.16f, -.02f), new Vector3(0, 3.14f, -.2f), .04f, .01f, Gold, 6);
        // The sight: a ring to put one's eye to.
        Paint.Shaft(new Vector3(0, -.3f, 1.25f), new Vector3(0, 1.42f, 1.25f), .04f, .035f, Bronze, 7);
        Paint.Ring3(new Vector3(0, 1.55f, 1.25f), Vector3.Back, .12f, .018f, Bronze, 14);
        Flush("ShutterFrame", 200f);
        // Each board is wide enough that nothing else can be seen past it. Only the slit moves.
        Vector3 Cross(float z) { var eye = new Vector3(0, 1.55f, 1.25f); var to = at.AffineInverse() * _hook; return eye.Lerp(to, (eye.Z - z) / (eye.Z - to.Z)); }
        _uprightBoard = Put(new Node3D { Name = "UprightBoard" }, at);
        _uprightBoard.AddChild(Thing("Board", () => { foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) Paint.Block(new Vector3(s * (.045f + .17f + i * .34f), -1.05f, 0), new Vector3(.335f, 2.1f, .05f), Teal * Paint.Range(.86f, 1.08f), rough: .002f); }, 120f));
        _levelBoard = Put(new Node3D { Name = "LevelBoard" }, at);
        _levelBoard.AddChild(Thing("Board", () => { foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Paint.Block(new Vector3(0, s * (.045f + .17f + i * .34f) - .165f, 0), new Vector3(2.7f, .33f, .05f), Red * Paint.Range(.86f, 1.08f), rough: .002f); }, 120f));
        _uprightBase = Cross(.16f);
        _levelBase = Cross(0f);
        bool Free() => !Did(id);
        Use("SlideUpright", at * Shift(-1.1f, 0, 1.1f), Lang.Key("Push the upright slit"), () => { _across = (_across + 1) % 5; Sfx.Play("stone_slide", at * Up(1.6f), -12f, 1.8f); }, Free, 1.15f).Star = new Vector3(.2f, 2.1f, -.4f);
        Use("SlideLevel", at * Shift(1.1f, 0, 1.1f), Lang.Key("Push the level slit"), () => { _above = (_above + 1) % 5; Sfx.Play("stone_slide", at * Up(1.6f), -12f, 1.5f); }, Free, 1.15f).Star = new Vector3(-.2f, 2.1f, -.4f);
        Use("LookBack", at * Shift(0, 0, 1.75f), Lang.Key("Look through both slits"), () => Peek(_peephole, _hook, 38f), null, 1f).Star = new Vector3(0, 1.75f, -.5f);
        Use("HookCatch", at * Shift(-2.1f, 0, .6f), Lang.Key("Pull the catch"), PullCatch, Free, 1.2f).Star = new Vector3(.5f, 1.4f, -.4f);
        Paint.At = at;
        Paint.Shaft(new Vector3(-1.55f, 1.2f, .16f), new Vector3(-1.55f, 1.2f, .3f), .035f, .035f, Bronze, 7);
        Signs.Draw(Paint, "anglehook", new Vector3(-1.55f, 1.05f, .3f), .34f, Gold, Gold, false, .03f);
        Flush("HookCatchLook", 60f);
        _slate = Put(Thing("DepthStrip", DepthStrip), at * new Transform3D(new Basis(Vector3.Right, -.4f), new Vector3(0, .16f, .5f)));
        _slate.Visible = done;
        Look("SlitLook", at * Shift(1.2f, 0, 2.3f), SlitLook, 1.3f);
        Post(id, 1177.6f, 526.2f, 110f, "mask");
        if (done) (_across, _above) = (RightAcross, RightAbove);
        PoseSlits(1f);
    }

    private Vector3 _uprightBase, _levelBase;

    private void PoseSlits(float ease)
    {
        // Seen from the ring, every notch moves the slit by its own width and a half.
        var upright = _shutterAt * (_uprightBase + new Vector3((_across - RightAcross) * .15f, 0, 0));
        var level = _shutterAt * (_levelBase + new Vector3(0, (_above - RightAbove) * .14f, 0));
        _uprightBoard.Position = _uprightBoard.Position.Lerp(upright, ease);
        _levelBoard.Position = _levelBoard.Position.Lerp(level, ease);
    }

    private void PullCatch()
    {
        if (_across != RightAcross || _above != RightAbove)
        {
            Sfx.Play("coffer_locked", _shutterAt * Up(1.2f), -5f, 1.2f);
            Tell(CatchHolds);
            return;
        }
        _slate.Visible = true;
        Sfx.Play("stone_lock", _shutterAt * Up(1.2f), 0f, 1.1f);
        Solve("trail_g5", _shutterAt * new Vector3(0, 1.6f, .5f), Did("trail_g3") ? StripAgain : HookSeen);
        OutfitTable();
    }

    // ---- G6: the pilot saw it twice --------------------------------------------------------------------------------------------------------
    private Transform3D _tableAt;
    private Node3D _chart, _shallows, _notch, _press;
    private readonly Node3D[] _prints = new Node3D[3];
    private int _stripSide = 1, _notchSide = 3;     // 0 north, 1 east, 2 south, 3 west
    private bool _turnedOver, _closing;
    private float _fold;
    private const float Field = .42f, Top = .86f;

    private string TableMissing()
    {
        if (!Did("trail_g2")) return LackPins;
        if (!Any("trail_g3", "trail_g5")) return LackStrip;
        return Did("trail_g4") ? "" : LackNotch;
    }

    private void SeenTwice()
    {
        const string id = "trail_g6";
        bool done = Did(id);
        // Beside the bench of the headland. Whoever reads the table looks north, and north is up on it.
        var at = _tableAt = Facing(1034.2f, 844.4f, 0f);
        Paint.At = at;
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .85f, -.5f, e * .75f), new Vector3(s * .85f, .68f, e * .75f), .09f, .08f, Drift, 7);
        Paint.Block(new Vector3(0, .68f, 0), new Vector3(2.1f, .1f, 1.9f), Drift, rough: .01f);
        Paint.Firm = false;
        Paint.Block(new Vector3(0, .78f, 0), new Vector3(1.4f, .05f, 1.4f), Salt, rough: .004f);
        for (int i = 0; i < 4; i++) { float p = (i - 1.5f) * Field; Paint.Block(new Vector3(p, .8f, 0), new Vector3(.025f, .05f, 1.28f), Weathered, rough: .002f); Paint.Block(new Vector3(0, .8f, p), new Vector3(1.28f, .05f, .025f), Weathered, rough: .002f); }
        Paint.At = at * new Transform3D(new Basis(Vector3.Right, -Pi / 2f), new Vector3(0, .84f, -.83f));
        Signs.Draw(Paint, "north", Vector3.Zero, .2f, Red, Tar);
        Flush("PilotTable", 110f);
        // The chart: land on one side, water on the other. It can be turned over like the panel of the wreck.
        _chart = Put(new Node3D { Name = "PilotChart" }, at * Shift(0, Top, 0));
        _chart.AddChild(Thing("Sheet", () =>
        {
            foreach (int f in new[] { 1, -1 })
            {
                Vector3 P(float x, float z, float y) => new(x, f * y, z);
                var behind = new Vector3(0, -f * 9f, 0);
                Paint.Face(P(-.63f, -.63f, .004f), P(.63f, -.63f, .004f), P(.63f, .63f, .004f), behind, Sea * 1.3f);
                Paint.Face(P(-.63f, -.63f, .004f), P(.63f, .63f, .004f), P(-.63f, .63f, .004f), behind, Sea * 1.3f);
                // The land lies in the west, and dips in the middle.
                float[] shore = { -.12f, -.2f, -.38f, -.44f, -.36f, -.18f, -.1f };
                for (int i = 0; i < 6; i++)
                {
                    float z0 = -.63f + i * .21f, z1 = z0 + .21f;
                    Paint.Face(P(-.63f, z0, .008f), P(shore[i], z0, .008f), P(shore[i + 1], z1, .008f), behind, Paint("b7b07a"));
                    Paint.Face(P(-.63f, z0, .008f), P(shore[i + 1], z1, .008f), P(-.63f, z1, .008f), behind, Paint("b7b07a"));
                    Paint.Beam(P(shore[i], z0, .011f), P(shore[i + 1], z1, .011f), .025f, .006f, Tar);
                }
                foreach (float z in new[] { -.42f, .42f }) for (int i = 0; i < 6; i++) Paint.Shaft(P(.42f + Cos(i * Tau / 6f) * .1f, z + Sin(i * Tau / 6f) * .1f, .008f), P(.42f + Cos(i * Tau / 6f) * .1f, z + Sin(i * Tau / 6f) * .1f, .013f), .02f, .02f, Bone, 6);
            }
        }));
        _shallows = Put(Thing("Shallows", () => { Paint.At = new Transform3D(new Basis(Vector3.Right, -Pi / 2f), Vector3.Zero); DepthStrip(); }), at);
        _notch = Put(Thing("DipNotch", () => { foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * .17f, .02f, -.1f), new Vector3(0, .02f, .08f), .06f, .04f, Gold); Paint.Shaft(new Vector3(0, 0, .08f), new Vector3(0, .06f, .08f), .04f, .035f, Gold, 8); }), at);
        _press = Put(new Node3D { Name = "PressFrame" }, at * Shift(0, .92f, -.82f));
        _press.AddChild(Thing("Frame", () =>
        {
            foreach (int s in new[] { -1, 1 }) { Paint.Beam(new Vector3(s * .72f, 0, 0), new Vector3(s * .72f, 0, 1.6f), .07f, .06f, Bronze); }
            foreach (float z in new[] { .04f, 1.58f }) Paint.Beam(new Vector3(-.75f, 0, z), new Vector3(.75f, 0, z), .07f, .06f, Bronze);
            Paint.Shaft(new Vector3(-.15f, 0, 1.66f), new Vector3(.15f, 0, 1.66f), .03f, .03f, Wood, 7);
        }));
        for (int i = 0; i < 3; i++) _prints[i] = Put(Thing("SaltPrint", () => Paint.Shaft(Up(-.004f), Up(.02f), .13f, .13f, Tar, 14)), at * new Transform3D(Basis.Identity, new Vector3(i < 2 ? -Field : Field, .84f, i == 0 ? -Field : i == 1 ? Field : 0f)));
        bool Free() => TableMissing() == "" && !_closing && !Did(id);
        Use("MoveStrip", at * Shift(-.85f, 0, 1.55f), Lang.Key("Move the strip"), () => { _stripSide = (_stripSide + 1) % 4; Sfx.Play("stone_knock", at * Up(.9f), -10f, 1.9f); }, Free, 1.2f).Star = new Vector3(0, 1.35f, -.5f);
        Use("MoveNotch", at * Shift(.85f, 0, 1.55f), Lang.Key("Move the notch"), () => { _notchSide = (_notchSide + 1) % 4; Sfx.Play("stone_knock", at * Up(.9f), -10f, 1.6f); }, Free, 1.2f).Star = new Vector3(0, 1.35f, -.5f);
        Use("TurnChart", at * Shift(0, 0, 1.65f), Lang.Key("Turn the chart over"), () => { _turnedOver = !_turnedOver; Sfx.Play("page_turn", at * Up(.9f), -2f, .9f); }, Free, 1.1f).Star = new Vector3(0, 1.35f, -.5f);
        LeverAt("PressLever", at * Turn(1.75f, 0, 1.1f, 0), Lang.Key("Close the frame"), CloseFrame, Free).Near = 1.25f;
        Put(new Knob { Name = "TableLook", Late = true, Star = null, Near = 2f, Does = Lang.Key("Look at it"), Done = () => { string lacks = TableMissing(); Tell(lacks == "" ? TableLook : Lang.T(TableLacks, Lang.T(lacks))); } }, at * Shift(-.3f, 0, 2f));
        Post(id, 1031.6f, 845.8f, 10f, "pans");
        if (done) (_stripSide, _notchSide, _turnedOver) = (3, 1, true);
        foreach (var print in _prints) print.Visible = done;
        OutfitTable();
        PoseTable(1f);
    }

    private void OutfitTable()
    {
        if (_press == null) return;
        _chart.Visible = Did("trail_g2") && !Did("trail_g6");
        _shallows.Visible = Any("trail_g3", "trail_g5");
        _notch.Visible = Did("trail_g4");
    }

    private void CloseFrame()
    {
        _closing = true;
        bool right = _stripSide == 3 && _notchSide == 1 && _turnedOver;
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(v => _fold = v), 0f, 1f, .7f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() => { Sfx.Play("stone_stop", _tableAt * Up(.9f), -4f, 1.5f); Fx.Dust(this, _tableAt * Up(.95f), .7f); }));
        tween.TweenInterval(.5f);
        if (right) tween.TweenCallback(Callable.From(() => { foreach (var print in _prints) print.Visible = true; _chart.Visible = false; }));
        tween.TweenMethod(Callable.From<float>(v => _fold = v), 1f, 0f, .8f);
        tween.TweenCallback(Callable.From(() =>
        {
            _closing = false;
            if (right) Solve("trail_g6", _tableAt * Up(1.4f), FrameYes);
            else Tell(FrameNo);
        }));
    }

    private void PoseTable(float ease)
    {
        float Side(int side) => side switch { 0 => Pi, 1 => Pi / 2f, 2 => 0f, _ => -Pi / 2f };
        Transform3D Along(int side, float far) => _tableAt * new Transform3D(new Basis(Vector3.Up, Side(side)), new Basis(Vector3.Up, Side(side)) * new Vector3(0, 0, far) + Up(Top + .03f));
        _shallows.Transform = _shallows.Transform.InterpolateWith(Along(_stripSide, Field), ease);
        _notch.Transform = _notch.Transform.InterpolateWith(Along(_notchSide, Field + .06f), ease);
        // Turned over about the line from south to north, the land comes to the other side.
        float roll = (_tableAt.Basis.Inverse() * _chart.Basis).GetEuler().Z;
        _chart.Basis = _tableAt.Basis * new Basis(Vector3.Back, Lerp(Abs(roll), _turnedOver ? Pi : 0f, ease));
        _press.Basis = _tableAt.Basis * new Basis(Vector3.Right, Lerp(-1.35f, 0f, _fold));
    }
}
