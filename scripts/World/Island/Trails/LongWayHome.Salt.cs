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
/// The crossing at the salt works: nine pans, nine buckets, and a mask that asks for three white ones. A bucket turns its
/// own pan and those beside it from white to wet and back. Six of the nine have to be tipped, in any order.
/// </summary>
public partial class LongWayHome
{
    // [texts]
    private const string PansDry = "Nine pans and nine buckets, and not a drop in any of them. The tank over the channel is empty. A fish on a ladder is scratched into it.";
    private const string PansLook = "A bucket turns its own pan, and the pans beside it: white ones get wet, wet ones turn white. The arrow on the beam points north.";
    private const string NoMask = "The beam over the pans has two hooks for something wide and flat. Nothing hangs on them.";
    private const string MaskWrong = "The mask comes down, and its holes do not meet the white pans. It goes up again.";
    private const string MaskRight = "Three holes, and under each of them a white pan. The crust breaks and leaves a dry way through the works. Under the mask there is a rubbing: a hoof, an empty seat, then a mitten, and an arrow that points to the right.";
    // [/texts]

    private Transform3D _pans;
    private readonly Node3D[] _crusts = new Node3D[9], _brines = new Node3D[9], _pails = new Node3D[9];
    private readonly bool[] _white = new bool[9];
    /// <summary>The white pans as bits, the first one lowest.</summary>
    private int White => Enumerable.Range(0, 9).Sum(i => _white[i] ? 1 << i : 0);
    private readonly float[] _tips = new float[9];
    private Node3D _mask, _feed, _rubbing, _dryWay;
    private float _sunk;
    private bool _lowering;
    private const string PanKey = "trail_j3_pans";
    /// <summary>The middles of the edges are white in the beginning. North-west, south-west and east are asked for.</summary>
    private static readonly int[] First = { 1, 3, 5, 7 }, Asked = { 0, 5, 6 };

    private static Vector3 PanAt(int i) => new((i % 3 - 1) * 5.2f, 0, (i / 3 - 1) * 4.3f);
    private bool HasBrine => Did("trail_d6");
    private bool HasMask => Did("trail_g6");

    private void MessageInTheSalt()
    {
        const string id = "trail_j3";
        bool done = Did(id);
        var at = _pans = new Transform3D(new Basis(Vector3.Up, DegToRad(-13f)), Land.Landmark("Salt works"));
        if (done) foreach (int i in Asked) _white[i] = true;
        else if (GameState.Taken.TryGetValue(PanKey, out float kept)) for (int i = 0; i < 9; i++) _white[i] = ((int)kept >> i & 1) == 1;
        else foreach (int i in First) _white[i] = true;
        Paint.At = at;
        for (int i = 0; i < 9; i++)
        {
            // A post with an arm and a bucket at the southern edge of every pan.
            var foot = PanAt(i) + new Vector3(1.3f, 0, 2.12f);
            Paint.Firm = true;
            Paint.Shaft(foot - Up(.4f), foot + Up(1.75f), .07f, .06f, Tar, 7);
            Paint.Firm = false;
            Paint.Beam(foot + Up(1.7f), foot + new Vector3(-.3f, 1.72f, -.75f), .07f, .08f, Tar);
        }
        // The arrow on the beam that points north, and the channel from the tank.
        Paint.At = at * new Transform3D(new Basis(Vector3.Right, -Pi / 2f), new Vector3(-.2f, 4.66f, 2.2f));
        Signs.Draw(Paint, "north", Vector3.Zero, .9f, Red, Bone, false, .05f);
        Paint.At = at;
        Vector3 G(float x, float z, float lift) { var p = at * new Vector3(x, 0, z); return at.AffineInverse() * (On(p.X, p.Z) + Up(lift)); }
        Paint.Firm = true;
        foreach (var (x, z) in new[] { (-8.6f, -7.6f), (-7.4f, -7.6f), (-8.6f, -8.8f), (-7.4f, -8.8f) }) Paint.Shaft(G(x, z, -.5f), new Vector3(x, 2.9f, z), .1f, .09f, Tar, 7);
        Paint.Firm = false;
        Paint.Shaft(new Vector3(-8f, 2.8f, -8.2f), new Vector3(-8f, 3.9f, -8.2f), 1f, 1.1f, Pine, 14);
        foreach (float y in new[] { 3f, 3.65f }) Paint.Ring3(new Vector3(-8f, y, -8.2f), Vector3.Up, 1.1f, .035f, Iron, 20);
        Vector3 C(int k) => k == 0 ? new Vector3(-7.7f, 2.7f, 5.4f) : k == 1 ? new Vector3(-7.4f, 2.7f, -6.6f) : new Vector3(7.6f, 2.45f, -6.6f);
        for (int k = 0; k < 2; k++)
        {
            var side = (C(k + 1) - C(k)).Normalized().Cross(Vector3.Up);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(C(k) + side * s * .17f, C(k + 1) + side * s * .17f, .05f, .2f, Drift_);
            Paint.Beam(C(k) - Up(.09f), C(k + 1) - Up(.09f), .34f, .04f, Drift_);
            for (int n = 0; n <= 4; n++) { var p = C(k).Lerp(C(k + 1), n / 4f); Paint.Firm = true; Paint.Shaft(G(p.X, p.Z, -.4f), p - Up(.1f), .07f, .06f, Tar, 6); Paint.Firm = false; }
        }
        // A board for the rubbing beside the levers.
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(-3.4f + s * 1.0f, -.4f, 8f), new Vector3(-3.4f + s * 1.0f, 1.75f, 8f), .06f, .05f, Tar, 6);
        Paint.Block(new Vector3(-3.4f, .8f, 7.96f), new Vector3(2.2f, .85f, .06f), Pine, rough: .004f);
        Flush("SaltPans", 260f, false);
        for (int i = 0; i < 9; i++)
        {
            int k = i;
            _crusts[i] = Put(Thing("Crust", () =>
            {
                Paint.Block(new Vector3(0, .05f, 0), new Vector3(4.08f, .14f, 3.36f), Salt_, rough: .02f);
                for (int n = 0; n < 16; n++) Paint.Boulder(new Vector3(Paint.Range(-1.8f, 1.8f), .18f, Paint.Range(-1.5f, 1.5f)), Paint.Range(.08f, .22f), Salt_ * Paint.Range(.94f, 1.04f), .5f, 0f, 2, 6);
            }, 260f), at * new Transform3D(Basis.Identity, PanAt(i)));
            _brines[i] = Put(Thing("Brine", () =>
            {
                Paint.Block(new Vector3(0, .05f, 0), new Vector3(4.08f, .1f, 3.36f), Paint("3f7f86"), rough: .001f);
                for (int n = 0; n < 5; n++) Paint.Ring(new Vector3(Paint.Range(-1.4f, 1.4f), .154f, Paint.Range(-1.1f, 1.1f)), Paint.Range(.2f, .5f), .03f, Paint("9fd0d0"), 16);
            }, 260f), at * new Transform3D(Basis.Identity, PanAt(i)));
            _pails[i] = Put(new Node3D { Name = $"Pail{i + 1}" }, at * new Transform3D(Basis.Identity, PanAt(i) + new Vector3(1f, 1.62f, 1.37f)));
            _pails[i].AddChild(Thing("Bucket", () => { Paint.Shaft(Up(-.5f), Up(-.12f), .16f, .22f, Pine, 10); Paint.Ring3(Up(-.14f), Vector3.Up, .22f, .02f, Iron, 12); foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .21f, -.14f, 0), Vector3.Zero, .012f, .012f, Iron, 4); }));
            // They lie flat in their frames. Eighteen shadows nobody would see are not worth their time.
            foreach (var flat in new[] { _crusts[i], _brines[i] }) if (flat is GeometryInstance3D look) look.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            var knob = Use($"Bucket{i + 1}", at * new Transform3D(Basis.Identity, PanAt(i) + new Vector3(.6f, 0, 2.2f)), Lang.Key("Tip the bucket"), () => TipBucket(k), () => HasBrine && _tips[k] <= 0f && !_lowering && !Did(id), 1.5f);
            knob.Star = new Vector3(.4f, 1.75f, -.8f);
        }
        _feed = Put(Thing("BrineFeed", () =>
        {
            for (int k = 0; k < 2; k++) for (int n = 0; n < 14; n++) { var side = (C(k + 1) - C(k)).Normalized().Cross(Vector3.Up) * .14f; Vector3 a = C(k).Lerp(C(k + 1), n / 14f) + Up(.02f), b = C(k).Lerp(C(k + 1), (n + 1) / 14f) + Up(.02f); Paint.Quad(a - side, a + side, b + side, b - side, Paint(n % 2 == 0 ? "5fa3ab" : "8cc6c9"), .1f); }
            Paint.Shaft(new Vector3(-8f, 3.82f, -8.2f), new Vector3(-8f, 3.84f, -8.2f), 1.0f, 1.0f, Paint("3f7f86"), 16);
        }, 200f), at);
        // The mask on the beam: nine fields, three of them open.
        _mask = Put(Thing("SlateMask", () =>
        {
            foreach (int i in Enumerable.Range(0, 9))
            {
                var p = new Vector3((i % 3 - 1) * .86f, (1 - i / 3) * .86f, 0);
                if (!Asked.Contains(i)) { Paint.Block(p - Up(.43f), new Vector3(.85f, .86f, .07f), Paint("49606e") * Paint.Range(.92f, 1.06f), rough: .003f); continue; }
                Paint.Ring3(p, Vector3.Back, .34f, .045f, Gold, 20);
                foreach (int s in new[] { -1, 1 }) { Paint.Block(p + new Vector3(s * .39f, -.43f, 0), new Vector3(.08f, .86f, .07f), Paint("49606e"), rough: .002f); Paint.Block(p + new Vector3(0, s * .4f - .03f, 0), new Vector3(.86f, .07f, .07f), Paint("49606e"), rough: .002f); }
            }
            foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .9f, 1.25f, 0), new Vector3(s * .9f, 2.1f, 0), .025f, .025f, Rope, 5);
            Signs.Draw(Paint, "north", new Vector3(0, 1.05f, .05f), .3f, Red, Bone);
        }, 260f), at);
        LeverAt("MaskLever", at * Shift(-1.1f, 0, 8f), Lang.Key("Lower the mask"), LowerMask, () => !_lowering && !Did(id)).Near = 1.4f;
        LeverAt("BrineLever", at * Shift(.8f, 0, 8f), Lang.Key("Flush the pans"), () => { for (int i = 0; i < 9; i++) _white[i] = First.Contains(i); Keep(); Sfx.Play("water_fall", at.Origin, -2f, 1f); }, () => HasBrine && !_lowering && !Did(id)).Near = 1.4f;
        Put(new Knob { Name = "PansLook", Late = true, Star = null, Near = 2.1f, Does = Lang.Key("Look at it"), Done = () => Tell(HasBrine ? PansLook : PansDry) }, at * Shift(-.1f, 0, 9.3f));
        _rubbing = Put(Thing("SeatRubbing", () =>
        {
            Paint.Block(new Vector3(0, -.36f, 0), new Vector3(2.02f, .74f, .012f), Bone, rough: .002f);
            Signs.Draw(Paint, "hoof", new Vector3(-.74f, .06f, .012f), .4f, Tar, Tar);
            Signs.Draw(Paint, "empty", new Vector3(-.24f, .06f, .012f), .4f, Tar, Tar);
            Signs.Draw(Paint, "mitten", new Vector3(.26f, .06f, .012f), .4f, Red, Tar);
            Signs.Draw(Paint, "right", new Vector3(.76f, .06f, .012f), .36f, Tar, Tar);
            Paint.Beam(new Vector3(-.95f, -.24f, .012f), new Vector3(.46f, -.24f, .012f), .04f, .01f, Tar, Vector3.Up);
        }, 90f), at * Shift(-3.4f, 1.22f, 8.05f));
        // Dry slabs that lead through the works from south to north, once the crust has broken.
        _dryWay = Put(Thing("DryWay", () => { for (int i = 0; i < 12; i++) Paint.Block(new Vector3(2.6f + .12f * Sin(i * 1.7f), .04f, 6.4f - i * 1.15f), new Vector3(.8f, .1f, .9f), Salt_ * Paint.Range(.86f, .97f), .1f * Sin(i * 2f), rough: .02f); }, 200f), at);
        Post(id, (at * new Vector3(4.8f, 0, 8.4f)).X, (at * new Vector3(4.8f, 0, 8.4f)).Z, 0f, "table");
        if (done) _sunk = 1f;
        OutfitPans();
        PosePans(1f);
    }

    private static readonly Color Drift_ = Paint("a79c88"), Salt_ = Paint("eef0ea");

    private void OutfitPans()
    {
        if (_mask == null) return;
        _feed.Visible = HasBrine;
        _mask.Visible = HasMask;
        _rubbing.Visible = _dryWay.Visible = Did("trail_j3");
    }

    private void TipBucket(int i)
    {
        _tips[i] = 1f;
        Sfx.Play("splash", _pails[i].GlobalPosition, -5f, 1.2f);
        int c = i % 3, r = i / 3;
        foreach (var (dc, dr) in new[] { (0, 0), (-1, 0), (1, 0), (0, -1), (0, 1) })
            if (c + dc is >= 0 and < 3 && r + dr is >= 0 and < 3) { int k = (r + dr) * 3 + c + dc; _white[k] = !_white[k]; Fx.Dust(this, _pans * PanAt(k) + Up(.3f), _white[k] ? .9f : .4f); }
        Keep();
    }

    /// <summary>Whoever prepares the pans before finding the mask, finds them as they were.</summary>
    private void Keep()
    {
        GameState.Taken[PanKey] = White;
        Journal.Soon();
    }

    private void LowerMask()
    {
        if (!HasMask) { Sfx.Play("coffer_locked", _pans.Origin + Up(2f), -5f, .9f); Tell(NoMask); return; }
        _lowering = true;
        bool right = Enumerable.Range(0, 9).All(i => _white[i] == Asked.Contains(i));
        var tween = CreateTween();
        Sfx.Play("chain_run", _mask.GlobalPosition, -4f, 1f);
        tween.TweenMethod(Callable.From<float>(v => _sunk = v), 0f, 1f, 1.4f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
        tween.TweenInterval(.5f);
        if (right)
        {
            tween.TweenCallback(Callable.From(() =>
            {
                _lowering = false;
                GameState.Taken.Remove(PanKey);
                Sfx.Play("wall_break", _pans.Origin, -8f, 1.4f);
                Solve("trail_j3", _mask.GlobalPosition, MaskRight);
                OutfitPans();
            }));
            return;
        }
        tween.TweenMethod(Callable.From<float>(v => _sunk = v), 1f, 0f, 1.2f);
        tween.TweenCallback(Callable.From(() => { _lowering = false; Tell(MaskWrong); }));
    }

    private void PosePans(float ease)
    {
        for (int i = 0; i < 9; i++)
        {
            _tips[i] = MoveToward(_tips[i], 0f, ease * .2f);
            _pails[i].Basis = _pans.Basis * new Basis(Vector3.Right, -1.9f * Sin(_tips[i] * Pi));
            float white = _crusts[i].Scale.Y, goal = _white[i] ? 1f : .02f, next = Lerp(white, goal, ease);
            _crusts[i].Transform = _pans * new Transform3D(Basis.FromScale(new Vector3(1f, next, 1f)), PanAt(i) + Up(.06f + .02f * next));
            _crusts[i].Visible = next > .2f;
            // Without water they lie as they always did.
            _brines[i].Visible = !_white[i] && HasBrine;
            _brines[i].Position = _pans * (PanAt(i) + Up(.12f));
        }
        _mask.Transform = _pans * new Transform3D(new Basis(Vector3.Right, -.0f), new Vector3(-.2f, Lerp(3.1f, 1.75f, _sunk), 2.42f));
    }
}
