using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>
/// Trail G. The pilot of the wreck has drawn the coast the way the water shows it. A panel over a trough, a chart that has
/// to be folded, the shells on an old wall or two slits on the white rock, and a sight along two gulls: at the headland
/// all of it becomes one picture, the mask of the salt works.
/// </summary>
public partial class CoastOnTwoCharts : Trail
{
    // [texts]
    private const string Title = "A Coast on Two Charts";
    private const string TroughLook = "A round panel from the deck of the wreck hangs face down over a trough. One only sees what is on it in the water: a coast, and two bright nail holes. Two posts of a small jetty stand in the trough.";
    private const string PanelRests = "The panel comes down on the posts and tips. The holes are somewhere else.";
    private const string PanelFits = "Both posts go through the holes, and the panel lies flat. A drawer slides out at the side. In it lies a compass with a long brass needle, and its rose is painted the wrong way round.";
    private const string ChartLook = "A long chart, folded many times. Its coast is broken in several places, as if two pieces of another shore had been glued in between. Beside it hangs a slot for a long needle.";
    private const string NoNeedle = "Something long and thin belongs into the slot, to hold the folds together.";
    private const string CoastBroken = "The needle does not go through. The line of the coast still jumps.";
    private const string CoastWhole = "The needle goes through all the folds. The coast runs on without a break, the ship on it is whole, and on the back somebody has drawn a wall by the sea and a white rock with two shutters.";
    private const string ShellLook = "Two old breakwaters, and a wall between them with three patches of mortar. The left one is almost whole, the right one half fallen. Shells still stick to both, on each as high as the water once stood there. The wall must be as old as the older one.";
    private const string SolidPatch = "It sounds dull. Behind this patch there is only wall.";
    private const string HollowBlow = "Something rattles behind it. That wants a heavier blade.";
    private const string BeamOut = "The patch falls in, and a beam swings out. A stone hangs on its landward end, and on the other end a wave is carved. It hangs crooked.";
    private const string BeamLevel = "The beam lies level, and its wave is as high as the shells. A strip of slate slides out of the wall, with two shallow rocks marked on it, one at each end.";
    private const string StripAgain = "The same strip once more, with the two rocks at its ends. This one stays here.";
    // [/texts]

    protected override string Name_ => Title;
    protected override string[] Steps => new[] { "trail_g1", "trail_g2", "trail_g3", "trail_g4", "trail_g5", "trail_g6" };
    protected override string Emblem => "gull";
    private static readonly Color Drift = Paint("a79c88"), Salt = Paint("eef0ea"), Shell = Paint("e8dcc6"), Sea = Paint("2f7f95"), Lichen = Paint("b9a23f"), Weathered = Paint("9a8a72");

    protected override void Raise()
    {
        BoatOnTheCeiling();
        BrokenHorizon();
        WetSide();
        FourWings();
        BackDoor();
        SeenTwice();
    }

    // ---- G1: the boat on the ceiling -------------------------------------------------------------------------------------
    private Transform3D _troughAt;
    private Node3D _panel, _mirror, _compass;
    private int _facing = 3;
    private float _low;
    private bool _tipping;
    /// <summary>Where the two posts stand in the trough, and where the holes are in the panel.</summary>
    private static readonly Vector3[] Posts = { Radial(-.9f) * .43f, Radial(1.7f) * .24f };
    private const float Surface = .66f, Lifted = 1.62f;

    private void BoatOnTheCeiling()
    {
        const string id = "trail_g1";
        bool done = Did(id);
        // On the beach, with the wreck behind it.
        var at = _troughAt = Facing(594.6f, 841.8f, -135f);
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(Up(-.4f), new Vector3(2f, .62f, 1.5f), Weathered, rough: .01f);
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Block(new Vector3(s * .94f, .2f, 0), new Vector3(.12f, .56f, 1.5f), Plank, rough: .008f);
            Paint.Block(new Vector3(0, .2f, s * .69f), new Vector3(1.8f, .56f, .12f), Plank, rough: .008f);
            Paint.Shaft(new Vector3(s * 1.1f, -.4f, -.5f), new Vector3(s * 1.1f, 2.5f, -.5f), .09f, .075f, Tar, 7);
        }
        Paint.Firm = false;
        Paint.Beam(new Vector3(-1.3f, 2.42f, -.5f), new Vector3(1.3f, 2.42f, -.5f), .13f, .14f, Tar);
        Paint.Beam(new Vector3(0, 2.42f, -.55f), new Vector3(0, 2.42f, .12f), .11f, .12f, Tar);
        foreach (var post in Posts) { Paint.Shaft(post + Up(.3f), post + Up(.9f), .035f, .03f, Tar, 7); Paint.Shaft(post + Up(.9f), post + Up(.93f), .045f, .02f, Red, 7); }
        // Planks of the little jetty between them.
        Paint.Beam(Posts[0] + Up(.74f), Posts[1] + Up(.74f), .12f, .025f, Pine);
        Flush("MirrorTrough", 120f);
        void Underside(bool mirrored)
        {
            // A scratched coast, a boat whose sail hangs below its keel, and the two holes.
            var ink = mirrored ? Bone : Tar;
            for (int i = 0; i < 26; i++)
            {
                Vector3 C(int k) { float a = k * Tau / 26f; return Radial(a) * (.36f + .07f * Sin(a * 3f + 1f) + .04f * Sin(a * 7f)); }
                if (i is > 17 and < 21) continue;
                Paint.Beam(C(i), C(i + 1), .02f, .012f, ink);
            }
            foreach (var hole in Posts) { Paint.Ring(hole + Up(mirrored ? .008f : -.008f), .06f, .06f, mirrored ? Gold : Paint("0d1114"), 12); Paint.Ring(hole + Up(mirrored ? .012f : -.012f), .085f, .022f, ink, 12); }
        }
        _panel = Put(new Node3D { Name = "DeckPanel" }, at * Shift(0, Lifted, .1f));
        _panel.AddChild(Thing("Panel", () =>
        {
            Paint.Shaft(Up(0), Up(.05f), .58f, .58f, Weathered, 24);
            for (int i = 0; i < 4; i++) Paint.Beam(new Vector3(-.5f, .06f, -.36f + i * .24f), new Vector3(.5f, .06f, -.36f + i * .24f), .03f, .02f, Tar);
            Paint.Shaft(Up(.05f), Up(.62f), .03f, .03f, Iron, 7);
            Paint.At = Shift(0, -.004f, 0);
            Underside(false);
        }));
        // What the water shows of it. It lies just under the surface and turns with the panel.
        _mirror = Put(new Node3D { Name = "Mirror" }, at * Shift(0, Surface - .05f, .1f));
        _mirror.AddChild(Thing("Reflection", () => { Paint.Shaft(Up(-.03f), Vector3.Zero, .56f, .56f, Weathered * .45f, 24); Paint.At = Shift(0, .004f, 0); Underside(true); }));
        var wet = new StandardMaterial3D { AlbedoColor = new Color(.16f, .42f, .5f, .42f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = .08f, Metallic = .25f };
        Put(new MeshInstance3D { Name = "TroughWater", Mesh = new PlaneMesh { Size = new Vector2(1.8f, 1.3f), Material = wet }, VisibilityRangeEnd = 80f }, at * Shift(0, Surface, 0));
        Put(Thing("TroughBed", () => Paint.Block(new Vector3(0, .2f, 0), new Vector3(1.8f, .06f, 1.3f), Sea * .5f, rough: .01f)), at);
        _compass = Put(Thing("Compass", () =>
        {
            Paint.Block(new Vector3(0, -.03f, 0), new Vector3(.44f, .05f, .44f), Pine, rough: .003f);
            Paint.Shaft(Up(.02f), Up(.06f), .17f, .17f, Bronze, 18);
            Paint.Ring(Up(.065f), .15f, .15f, Bone, 18);
            Paint.Beam(new Vector3(-.02f, .075f, .13f), new Vector3(.02f, .075f, -.13f), .02f, .012f, Red);
        }), at * Shift(1.0f, .42f, .2f));
        var crank = new Handle { Name = "PanelCrank", Does = Lang.Key("Turn the panel"), Near = 1.4f, When = () => !_tipping && !Did(id) };
        crank.Turned += () => _facing = (_facing + 1) % 8;
        var spot = at * new Vector3(1.75f, 0, .9f);
        Put(crank, new Transform3D(at.Basis, On(spot.X, spot.Z)));
        spot = at * new Vector3(-1.75f, 0, .9f);
        LeverAt("PanelLever", new Transform3D(at.Basis, On(spot.X, spot.Z)), Lang.Key("Let the panel down"), TipPanel, () => !_tipping && !Did(id)).Near = 1.4f;
        Look("TroughLook", at * Shift(0, 0, 1.5f), TroughLook, 1.8f);
        spot = at * new Vector3(-2.7f, 0, .2f);
        Post(id, spot.X, spot.Z, -135f, "fold");
        if (done) (_facing, _low) = (0, 1f);
        _compass.Visible = done;
        PosePanel(1f);
    }

    private void TipPanel()
    {
        _tipping = true;
        bool right = _facing == 0;
        Sfx.Play("chain_run", _panel.GlobalPosition, -10f, 1.5f);
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(v => _low = v), 0f, right ? 1f : .86f, .8f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() => { Sfx.Play(right ? "stone_lock" : "stone_knock", _panel.GlobalPosition, -2f, right ? .9f : 1.2f); Sfx.Play("splash_small", _panel.GlobalPosition, -8f, 1f); }));
        tween.TweenInterval(.6f);
        if (right)
        {
            tween.TweenCallback(Callable.From(() => { _tipping = false; _compass.Visible = true; Solve("trail_g1", _compass.GlobalPosition + Up(.3f), PanelFits); OutfitChart(); }));
            return;
        }
        tween.TweenMethod(Callable.From<float>(v => _low = v), .86f, 0f, .8f);
        tween.TweenCallback(Callable.From(() => { _tipping = false; Tell(PanelRests); }));
    }

    private void PosePanel(float ease)
    {
        float yaw = LerpAngle((_troughAt.Basis.Inverse() * _mirror.Basis).GetEuler().Y, -_facing * Pi / 4f, ease);
        var turn = new Basis(Vector3.Up, yaw);
        // On the posts it lies crooked, unless they find the holes.
        float tilt = _facing != 0 && _low > .8f ? .16f : 0f;
        _panel.Transform = _troughAt * new Transform3D(new Basis(Vector3.Right, tilt) * turn, new Vector3(0, Lerp(Lifted, .8f, _low), .1f));
        _mirror.Transform = _troughAt * new Transform3D(turn, new Vector3(0, Surface - .05f, .1f));
    }

    // ---- G2: when the horizon breaks --------------------------------------------------------------------------------------------
    private Transform3D _chartAt;
    private readonly Node3D[] _leaves = new Node3D[7];
    private readonly bool[] _tucked = new bool[7];
    private readonly float[] _leafX = new float[7], _leafTurn = new float[7];
    private Node3D _needle;
    private const float Leaf_ = .46f;
    /// <summary>The coast on every leaf, from its left edge to its right. Two leaves belong to another shore.</summary>
    private static readonly (float From, float To)[] Coasts = { (.02f, .2f), (.2f, .06f), (.3f, .14f), (.06f, .27f), (.27f, -.02f), (.14f, .28f), (-.02f, .1f) };
    private static readonly bool[] Foreign = { false, false, true, false, false, true, false };

    private void BrokenHorizon()
    {
        const string id = "trail_g2";
        bool done = Did(id);
        // Beside the bench of the southern lookout. Behind it lie the bay and the sea.
        var at = _chartAt = Facing(738.6f, 876.2f, 180f);
        Paint.At = at;
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * 1.75f, -.5f, 0), new Vector3(s * 1.75f, 2.05f, 0), .1f, .085f, Tar, 7);
        Paint.Block(new Vector3(0, .55f, -.12f), new Vector3(3.5f, .1f, .34f), Pine, rough: .005f);
        Paint.Block(new Vector3(0, .65f, -.2f), new Vector3(3.5f, 1.2f, .07f), Plank, rough: .006f);
        Paint.Firm = false;
        Paint.Beam(new Vector3(-1.95f, 1.98f, -.05f), new Vector3(1.95f, 1.98f, -.05f), .12f, .1f, Tar);
        Flush("ChartBoard", 120f);
        for (int i = 0; i < 7; i++)
        {
            int k = i;
            _leaves[i] = Put(new Node3D { Name = $"Leaf{i + 1}" }, at);
            _leaves[i].AddChild(Thing("Leaf", () =>
            {
                var (a, b) = Coasts[k];
                Paint.Block(new Vector3(0, -.45f, 0), new Vector3(Leaf_, .9f, .012f), Lime * (Foreign[k] ? .92f : 1f), rough: .002f);
                foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * Leaf_ / 2f, -.45f, .004f), new Vector3(.012f, .9f, .012f), Hemp, rough: .001f);
                var behind = Vector3.Forward * 9f;
                // Land above, water below, and the line between them.
                Vector3 P(float x, float y, float z) => new(x * Leaf_, y, z);
                Paint.Face(P(-.5f, a, .009f), P(.5f, b, .009f), P(.5f, .44f, .009f), behind, Paint("b7b07a"));
                Paint.Face(P(-.5f, a, .009f), P(.5f, .44f, .009f), P(-.5f, .44f, .009f), behind, Paint("b7b07a"));
                Paint.Beam(P(-.5f, a, .014f), P(.5f, b, .014f), .03f, .012f, Tar, Vector3.Up);
                // The course of a ship runs along the bottom. On the leaves from elsewhere it runs at another height.
                float y0 = Foreign[k] ? -.1f : -.24f;
                for (int n = 0; n < 4; n++) Paint.Beam(P(-.44f + n * .25f, y0, .012f), P(-.3f + n * .25f, y0, .012f), .022f, .008f, Red, Vector3.Up);
                if (k is 1 or 3) { float x = k == 1 ? .5f : -.5f; int s = k == 1 ? -1 : 1; Paint.Face(P(x, -.16f, .016f), P(x + s * .34f, -.12f, .016f), P(x + s * .2f, -.26f, .016f), behind, Wood); Paint.Face(P(x, -.16f, .016f), P(x + s * .2f, -.26f, .016f), P(x, -.26f, .016f), behind, Wood); if (s > 0) Paint.Face(P(x, .0f, .017f), P(x + .3f, -.13f, .017f), P(x, -.13f, .017f), behind, Red); }
                if (Foreign[k]) Signs.Draw(Paint, "fish", new Vector3(0, -.3f, .012f), .17f, Sea, Sea);
            }));
            if (i is 0 or 6) continue;
            var knob = Use($"Fold{i + 1}", at, "", () => { _tucked[k] = !_tucked[k]; Sfx.Play("page_turn", at * Up(1.2f), -4f, _tucked[k] ? 1.1f : .9f); }, () => !Did(id), 1.15f);
            knob.Says = () => _tucked[k] ? Lang.Key("Unfold it again") : Lang.Key("Fold this leaf away");
            knob.Position = at * new Vector3((i - 3) * Leaf_, 0, .85f);
            knob.Star = new Vector3(0, 1.88f, -.75f);
        }
        _needle = Put(Thing("BrassNeedle", () => { Paint.Shaft(new Vector3(-1.75f, 0, 0), new Vector3(1.6f, 0, 0), .014f, .006f, Gold, 6); Paint.Ring3(new Vector3(-1.8f, 0, 0), Vector3.Back, .05f, .012f, Gold, 10); }), at * Shift(-.05f, .8f, .06f));
        LeverAt("NeedleLever", at * Turn(2.35f, 0, .5f, 0), Lang.Key("Push the needle through"), PushNeedle, () => !Did(id)).Near = 1.4f;
        Look("ChartLook", at * Shift(0, 0, 1.7f), ChartLook, 1.7f);
        var post = at * new Vector3(-2.8f, 0, .3f);
        Post(id, post.X, post.Z, 180f, "shells", "slits");
        if (done) for (int i = 0; i < 7; i++) _tucked[i] = Foreign[i];
        OutfitChart();
        PoseChart(1f);
    }

    private void OutfitChart() { if (_needle != null) _needle.Visible = Did("trail_g2"); }

    private void PushNeedle()
    {
        if (!Did("trail_g1")) { Sfx.Play("coffer_locked", _chartAt * Up(1f), -6f, 1.2f); Tell(NoNeedle); return; }
        if (!_tucked.SequenceEqual(Foreign)) { Sfx.Play("glass_fold", _chartAt * Up(1f), -4f, 1.3f); Tell(CoastBroken); return; }
        Solve("trail_g2", _chartAt * new Vector3(0, 1.3f, .3f), CoastWhole);
        OutfitChart();
        OutfitTable();
    }

    private void PoseChart(float ease)
    {
        // A leaf that is folded away stands on edge behind the others, and they close up.
        int seen = _tucked.Count(t => !t);
        float x = -(seen - 1) / 2f * Leaf_;
        for (int i = 0; i < 7; i++)
        {
            float goal = _tucked[i] ? x - Leaf_ / 2f : x;
            if (!_tucked[i]) x += Leaf_;
            _leafX[i] = Lerp(_leafX[i], goal, ease);
            _leafTurn[i] = Lerp(_leafTurn[i], _tucked[i] ? 1f : 0f, ease);
            _leaves[i].Transform = _chartAt * new Transform3D(new Basis(Vector3.Up, _leafTurn[i] * 1.45f), new Vector3(_leafX[i], 1.3f, .02f - _leafTurn[i] * .1f));
            _leaves[i].Visible = _leafTurn[i] < .92f;
        }
    }

    // ---- G3: the wet side of a wall --------------------------------------------------------------------------------------------------
    private Transform3D _shellAt;
    private readonly ShellPatch[] _patches = new ShellPatch[3];
    private Node3D _beam, _fulcrum, _strip;
    private int _prop;
    private float _level_, _outward;
    private bool _open;
    private const int Hollow = 1, RightProp = 3;
    /// <summary>The middles of the three patches, over the terrace. The shells of the older pier reach as high as the second.</summary>
    private static readonly float[] PatchHigh = { .85f, 1.5f, 2.15f };

    private void WetSide()
    {
        const string id = "trail_g3";
        bool done = Did(id);
        // A terrace on the slope above the beach. The wall has its back to the hill and looks at the water.
        var at = _shellAt = new Transform3D(Basis.Identity, new Vector3(1070.6f, 4.75f, 687.6f));
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -2.6f, .9f), new Vector3(8.4f, 2.6f, 4.6f), Slate, rough: .02f);
        Masonry(new Vector3(-2.7f, -.2f, -.5f), new Vector3(2.7f, -.2f, -.5f), 3.1f, .7f, Grey);
        // The younger pier on the left, whole; the older one on the right, half fallen.
        Paint.Block(new Vector3(-3.4f, -.6f, -.1f), new Vector3(1.15f, 3.9f, 1.9f), Paint("b9b4a4"), taper: .06f, rough: .03f);
        Paint.Block(new Vector3(3.4f, -.6f, -.1f), new Vector3(1.15f, 2.75f, 1.9f), Paint("8d8a80"), .05f, .1f, .07f);
        Paint.Block(new Vector3(3.55f, 2.05f, -.4f), new Vector3(.7f, .55f, .9f), Paint("8d8a80"), .3f, .12f, .08f);
        foreach (var (x, y, z, r) in new[] { (4.5f, .1f, 1.2f, .34f), (3.9f, .1f, 1.9f, .26f), (4.6f, .05f, .3f, .3f) }) Paint.Boulder(new Vector3(x, y, z), r, Paint("8d8a80"), .8f, .2f, 2, 6);
        Paint.Firm = false;
        // Shells on both piers, as high as the water once stood there. Lichen where it never came.
        foreach (var (x, high) in new[] { (-3.4f, .85f), (3.4f, 1.5f) })
            for (int i = 0; i < 34; i++)
            {
                float y = .1f + (high - .1f) * Sqrt((i + .5f) / 34f), u = Paint.Range(-.46f, .46f);
                Paint.Boulder(new Vector3(x + u, y, .87f - .01f * y), Paint.Range(.045f, .075f), Shell * Paint.Range(.86f, 1.05f), .8f, 0f, 2, 6);
            }
        foreach (var (x, high) in new[] { (-3.4f, .85f), (3.4f, 1.5f) })
        {
            for (int i = 0; i < 8; i++) Paint.Block(new Vector3(x - .46f + i * .13f, high + .02f, .86f), new Vector3(.12f, .035f, .03f), Bone, rough: .004f);
            for (int i = 0; i < 9; i++) Paint.Shaft(new Vector3(x + Paint.Range(-.4f, .4f), high + Paint.Range(.25f, x < 0 ? 2f : .5f), .82f), new Vector3(x + Paint.Range(-.4f, .4f), high + Paint.Range(.25f, x < 0 ? 2f : .5f), .83f), .07f, .06f, Lichen, 7);
        }
        // The steps down to the beach, and up to it from the west.
        Steps_(at * Shift(-1.8f, 0, 3.2f), 2f);
        Flush("ShellWall", 220f, false);
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            _patches[i] = new ShellPatch { Name = $"Patch{i + 1}", Weak = i == Hollow, Broken = done && i == Hollow, Solid = () => Tell(SolidPatch), Knocks = () => Tell(HollowBlow), Fell = PatchFalls };
            Put(_patches[i], at * Shift(-1.75f + i * 1.75f, PatchHigh[i], -.1f));
        }
        // The beam behind the second patch, over a fulcrum that can be moved.
        _beam = Put(new Node3D { Name = "WaveBeam" }, at * Shift(0, PatchHigh[Hollow], .1f));
        _beam.AddChild(Thing("Beam", () =>
        {
            Paint.Beam(new Vector3(-1.3f, 0, 0), new Vector3(1.3f, 0, 0), .16f, .13f, Drift, Vector3.Back);
            Paint.Shaft(new Vector3(-1.2f, 0, 0), new Vector3(-1.2f, -.42f, 0), .015f, .015f, Rope, 4);
            Paint.Boulder(new Vector3(-1.2f, -.6f, 0), .21f, Slate, .95f, 0f, 3, 8);
            for (int i = 0; i < 12; i++) Paint.Beam(new Vector3(.45f + i * .065f, .05f * Sin(i * 1.1f), .09f), new Vector3(.45f + (i + 1) * .065f, .05f * Sin((i + 1) * 1.1f), .09f), .035f, .03f, Teal, Vector3.Up);
        }, 120f));
        _fulcrum = Put(Thing("Fulcrum", () => { Paint.Face(new Vector3(-.14f, -.36f, .1f), new Vector3(.14f, -.36f, .1f), new Vector3(0, -.07f, .1f), Vector3.Forward * 9f, Bronze); Paint.Beam(new Vector3(-.14f, -.36f, 0), new Vector3(0, -.08f, 0), .2f, .04f, Bronze, Vector3.Back); Paint.Beam(new Vector3(.14f, -.36f, 0), new Vector3(0, -.08f, 0), .2f, .04f, Bronze, Vector3.Back); }), at);
        _strip = Put(Thing("DepthStrip", DepthStrip), at * new Transform3D(new Basis(Vector3.Right, -.3f), new Vector3(1.75f, .62f, .1f)));
        _strip.Visible = done;
        var crank = new Handle { Name = "FulcrumCrank", Does = Lang.Key("Move the fulcrum"), Near = 1.6f, When = () => _open && !Did(id) };
        crank.Turned += () => { _prop = (_prop + 1) % 5; _level_ = 0f; };
        Put(crank, at * Shift(2.3f, 0, 2.2f));
        Look("ShellLook", at * Shift(1.4f, 0, 2.2f), ShellLook, 2f);
        PostAt(id, at * Shift(-3.4f, 0, 2.3f), "mask");
        if (done) (_open, _prop, _outward) = (true, RightProp, 1f);
        PoseBeam(1f);
    }

    /// <summary>A slate with a shallow rock at both ends.</summary>
    private void DepthStrip()
    {
        Paint.Block(new Vector3(0, -.09f, 0), new Vector3(1.05f, .18f, .03f), Paint("49606e"), rough: .002f);
        foreach (int s in new[] { -1, 1 }) { Paint.Shaft(new Vector3(s * .37f, 0, .012f), new Vector3(s * .37f, 0, .03f), .07f, .06f, Bone, 10); for (int i = 0; i < 6; i++) Paint.Shaft(new Vector3(s * .37f + Cos(i * Tau / 6f) * .1f, Sin(i * Tau / 6f) * .07f, .016f), new Vector3(s * .37f + Cos(i * Tau / 6f) * .1f, Sin(i * Tau / 6f) * .07f, .022f), .012f, .012f, Bone, 5); }
    }

    private void PatchFalls()
    {
        _open = true;
        Tell(BeamOut);
    }

    private void PoseBeam(float ease)
    {
        _outward = MoveToward(_outward, _open ? 1f : 0f, ease * .3f);
        _beam.Visible = _fulcrum.Visible = _open;
        // The stone pulls one end down as long as the fulcrum is too far away from it.
        float x = -.95f + _prop * .28f, tilt = Did("trail_g3") ? 0f : (_prop - RightProp) * -.17f;
        var beam = _shellAt.AffineInverse() * _beam.Transform;
        _beam.Transform = _shellAt * new Transform3D(new Basis(Vector3.Back, Lerp(beam.Basis.GetEuler().Z, tilt, ease)), new Vector3(0, PatchHigh[Hollow], Lerp(-.45f, .32f, _outward)));
        var prop = _shellAt.AffineInverse() * _fulcrum.Position;
        _fulcrum.Position = _shellAt * new Vector3(Lerp(prop.X, x, ease), PatchHigh[Hollow], Lerp(-.45f, .32f, _outward));
    }

    private void TickBeam(float dt)
    {
        PoseBeam(1f - Exp(-7f * dt));
        if (!_open || Did("trail_g3") || _prop != RightProp) { _level_ = 0f; return; }
        if ((_level_ += dt) < 1f) return;
        _strip.Visible = true;
        Sfx.Play("stone_slide", _strip.GlobalPosition, -4f, 1.4f);
        Solve("trail_g3", _beam.GlobalPosition + Vector3.Back * .5f, Did("trail_g5") ? StripAgain : BeamLevel);
        OutfitTable();
    }

    protected override void Heard(string id)
    {
        if (id == "trail_g1") OutfitChart();
        if (id is "trail_g2" or "trail_g3" or "trail_g4" or "trail_g5") OutfitTable();
        if (id == "trail_g4") _pennant.Visible = true;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta, ease = 1f - Exp(-8f * dt);
        if (Hero is not { } hero) return;
        var here = hero.GlobalPosition;
        if (here.DistanceTo(_troughAt.Origin) < 40f) PosePanel(ease);
        if (here.DistanceTo(_chartAt.Origin) < 40f) PoseChart(ease);
        if (here.DistanceTo(_shellAt.Origin) < 40f) TickBeam(dt);
        if (here.DistanceTo(_stageAt) < 40f) PoseVanes(ease);
        if (here.DistanceTo(_shutterAt.Origin) < 40f) PoseSlits(ease);
        if (here.DistanceTo(_tableAt.Origin) < 40f) PoseTable(ease);
    }
}

/// <summary>A patch of mortar in an old wall. One of them is hollow, and gives way to a heavy blade.</summary>
public partial class ShellPatch : StaticBody3D, IHittable, INamed
{
    public string Label => "Patch of Mortar";
    public bool Weak, Broken;
    public Action Solid, Knocks, Fell;
    private Node3D _mesh;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask) = (Layers.World | Layers.Hittable, 0);
        AddToGroup("noclimb");
        AddToGroup("hittable");
        var paint = new Painter(77);
        var pale = Paint("c9bfa8");
        for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) paint.Block(new Vector3(-.36f + i * .36f, -.36f + j * .36f, 0), new Vector3(.35f, .35f, .16f), pale * paint.Range(.86f, 1.06f), rough: .02f);
        for (int i = 0; i < 6; i++) paint.Beam(new Vector3(-.4f + i * .14f, -.2f + .3f * Sin(i * 2f), .09f), new Vector3(-.3f + i * .14f, .05f + .25f * Sin(i * 1.7f), .09f), .02f, .012f, Paint("4a443c"), Vector3.Right);
        AddChild(_mesh = new MeshInstance3D { Mesh = paint.Bake(House.Look), VisibilityRangeEnd = 160f });
        VaultKit.Box(this, new Vector3(1.1f, .74f, .3f), Vector3.Zero);
        if (Broken) Gone();
    }

    private void Gone() => (_mesh.Visible, CollisionLayer) = (false, 0);
    /// <summary>As if nobody had ever struck it.</summary>
    public void Mend() => (Broken, _mesh.Visible, CollisionLayer) = (false, true, Layers.World | Layers.Hittable);

    public bool TakeHit(in HitInfo hit)
    {
        // A wide swing reaches the neighbour as well. Only the patch the hero stands before is meant.
        if (Broken || DungeonDirector.Hero(this) is { } hero && Abs(ToLocal(hero.GlobalPosition).X) > .95f) return false;
        Sfx.Play(Weak ? "stone_knock" : "arrow_stone", GlobalPosition, 0f, Weak ? .8f : 1f);
        if (hit.Weapon != WeaponId.Greatsword) { (Weak ? Knocks : Solid)?.Invoke(); return true; }
        Fx.Dust(GetParent(), GlobalPosition, 1f);
        if (!Weak) { Solid?.Invoke(); return true; }
        Broken = true;
        Sfx.Play("wall_break", GlobalPosition);
        for (int i = 0; i < 2; i++) VaultKit.Shatter(GetParent(), GlobalPosition, new Color(i == 0 ? "c9bfa8" : "8a8375"), 20, 4.5f);
        DungeonDirector.Rumble(this, .15f, 20f);
        Gone();
        Fell?.Invoke();
        return true;
    }
}
