using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Forge;
using HeroQuest.Mill;
using HeroQuest.Player;
using HeroQuest.Weights;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>The garden over the root cellar, the late stone, and the board on the hill that reads like a day.</summary>
public partial class TheMissingHour
{
    // [texts]
    private const string BedShut = "A lid of oak over a bed, tied down with a dry line. White roots stick out under its edge.";
    private const string BedLook = "Three rollers with onions in them. On the inside of the lid are the stains of their roots. It is hinged at the back, so what is near the hinge down here is near the hinge up there.";
    private const string BedWrong = "The roots do not meet the stains. The lid swings open again.";
    private const string HookTile = "The roots print a hook: three squares in a row, and one that turns the corner. The tile comes out of the lid.";
    private const string HookAgain = "The same hook as on the other tile. This one stays here.";
    private const string LaneLook = "Three sleeves of bronze under a stretched string. Two of them touch it. The middle one hangs too low, behind the edge of a stone, and what one sees in the puddle is only its picture.";
    private const string LaneAdvice = "The middle sleeve does not touch the string. The sled is tied to it.";
    private const string LateRises = "A third stone rings, late, from under the turf. It rises, and on its face is a hook.";
    private const string BoardLocked = "Nine slabs, and none of them gives way. In the frame beside them two places are empty: one for a boot, one for a tile.";
    private const string BoardLook = "Three suns that rise in the north, three that set in the south. In the middle row there is only a chipped cup, on the right.";
    private const string BoardBack = "The slabs come up again, one after the other.";
    private const string LidHeld = "The lid over the spring does not move. Something under the board still holds it down.";
    private const string LastSlab = "The last slab goes down, and somewhere water runs. As soon as you step off, it comes up again.";
    private const string Shutters = "The spring breaks free and runs down the hill. Far below, old shutters rise from the bog, one after the other, and mark a dry way through it.";
    // [/texts]

    // ---- C4: the garden under the floor ---------------------------------------------------------------------------
    private Transform3D _bedAt;
    private Lashing _tie;
    private Node3D _tile;
    private AnimatableBody3D _lid;
    private readonly Node3D[] _rollers = new Node3D[3];
    private readonly int[] _faces = { 2, 3, 0 };
    private static readonly int[] RightFaces = { 0, 1, 3 };
    /// <summary>Which of the three places of a roller bear an onion, for each of its four faces.</summary>
    private static readonly bool[][] Onions = { new[] { true, false, false }, new[] { true, true, true }, new[] { false, true, false }, new[] { false, false, false } };
    private float _lidTurn;
    private bool _pressingBed;
    private const float LidOpen = -(Pi / 2f + .28f);

    private void GardenUnderTheFloor()
    {
        const string id = "trail_c4";
        bool done = Did(id);
        var at = _bedAt = Facing(300f, 300.5f, -90f, .25f);
        Paint.At = at;
        Paint.Firm = true;
        // A frame of old boards on the slope over the cellar.
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * 1.16f, -.9f, 0), new Vector3(.12f, 1.36f, 2.2f), Tar, rough: .01f);
        foreach (float z in new[] { -1.06f, 1.06f }) Paint.Block(new Vector3(0, -.9f, z), new Vector3(2.4f, 1.36f, .12f), Tar, rough: .01f);
        Paint.Block(new Vector3(0, -.9f, 0), new Vector3(2.2f, 1.1f, 2f), Peat, rough: .02f);
        // The post with the arm that the line runs to.
        Paint.Shaft(new Vector3(-1.65f, -.9f, .9f), new Vector3(-1.65f, 3.1f, .9f), .12f, .1f, Tar, 8);
        Paint.Beam(new Vector3(-1.75f, 3f, .85f), new Vector3(-.95f, 3f, 1.4f), .13f, .14f, Tar);
        Paint.Firm = false;
        for (int i = 0; i < 11; i++) Paint.Shaft(new Vector3(-1.05f + i * .21f, .2f, -.98f), new Vector3(-1.05f + i * .21f, .2f, .98f), .016f, .016f, Iron, 4);
        Flush("OnionBed", 130f, false, "wood");
        for (int r = 0; r < 3; r++)
        {
            _rollers[r] = Put(new Node3D { Name = $"Roller{r + 1}" }, at * Shift(0, .32f, RollerAt(r)));
            _rollers[r].AddChild(Thing("Roller", () =>
            {
                Paint.Shaft(new Vector3(-1.05f, 0, 0), new Vector3(1.05f, 0, 0), .13f, .13f, Pine, 8);
                for (int f = 0; f < 4; f++)
                    for (int c = 0; c < 3; c++)
                    {
                        // Face f lies on top when the roller has been turned f quarters.
                        var out_ = new Vector3(0, Cos(f * Pi / 2f), Sin(f * Pi / 2f));
                        var p = new Vector3(-.65f + c * .65f, 0, 0) + out_ * .13f;
                        if (!Onions[f][c]) { Paint.Shaft(p - out_ * .02f, p + out_ * .012f, .05f, .05f, Tar, 8); continue; }
                        Paint.Boulder(p + out_ * .07f, .11f, Straw, .95f, 0f, 3, 8);
                        for (int k = 0; k < 4; k++) Paint.Shaft(p + out_ * .15f, p + out_ * .24f + new Vector3(Cos(k * 1.7f) * .06f, 0, 0) + out_.Cross(Vector3.Right) * Sin(k * 1.7f) * .06f, .012f, .004f, Bone, 4);
                    }
            }));
            int n = r;
            var side = at * new Vector3(1.75f, 0, RollerAt(r));
            var crank = Use($"Roll{r + 1}", new Transform3D(at.Basis, On(side.X, side.Z) + Up(.05f)), Lang.Key("Turn the roller"), () => { _faces[n] = (_faces[n] + 1) % 4; Sfx.Play("stone_slide", _rollers[n].GlobalPosition, -10f, 1.5f); }, () => _tie.Cut && !_pressingBed && !Did(id), 1.25f);
            crank.Star = at.Basis.Inverse() * (at * new Vector3(1.35f, .85f, RollerAt(r)) - crank.Position);
            Paint.At = at;
            Paint.Shaft(new Vector3(1.05f, .32f, RollerAt(r)), new Vector3(1.38f, .32f, RollerAt(r)), .04f, .04f, Bronze, 7);
            Paint.Beam(new Vector3(1.36f, .32f, RollerAt(r)), new Vector3(1.36f, .56f, RollerAt(r)), .05f, .04f, Bronze, Vector3.Right);
            Paint.Shaft(new Vector3(1.36f, .55f, RollerAt(r)), new Vector3(1.52f, .55f, RollerAt(r)), .035f, .035f, Wood, 7);
        }
        Flush("RollerCranks", 70f);
        _lid = Put(new AnimatableBody3D { Name = "BedLid", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = false }, at * Shift(0, .62f, -1.08f));
        _lid.AddToGroup("noclimb");
        _lid.AddToGroup("wood");
        VaultKit.Box(_lid, new Vector3(2.42f, .11f, 2.12f), new Vector3(0, .055f, 1.06f));
        _lid.AddChild(Thing("Lid", () =>
        {
            for (int i = 0; i < 6; i++) Paint.Block(new Vector3(-1.01f + i * .404f, 0, 1.06f), new Vector3(.4f, .07f, 2.12f), Paint("6b5a46") * Paint.Range(.85f, 1.1f), rough: .006f);
            foreach (float z in new[] { .3f, 1.8f }) Paint.Block(new Vector3(0, .06f, z), new Vector3(2.44f, .05f, .14f), Iron, rough: .003f);
            // Its inside: stains where roots have been, in the same distance from the hinge as the rollers.
            Paint.At = new Transform3D(new Basis(Vector3.Right, Vector3.Back, Vector3.Down), new Vector3(0, -.006f, 0));
            for (int r = 0; r < 3; r++)
            {
                float y = RollerAt(r) + 1.08f;
                Paint.Block(new Vector3(0, y - .27f, -.004f), new Vector3(2.1f, .54f, .008f), Lime * (r % 2 == 0 ? .95f : .8f), rough: .001f);
                for (int c = 0; c < 3; c++)
                {
                    float x = -.65f + c * .65f;
                    if (!Onions[RightFaces[r]][c]) { Paint.Ring3(new Vector3(x, y, .004f), Vector3.Back, .09f, .006f, Tar, 10); continue; }
                    Paint.Shaft(new Vector3(x, y, 0), new Vector3(x, y, .008f), .12f, .12f, Peat, 10);
                    for (int k = 0; k < 5; k++) Paint.Beam(new Vector3(x, y, .008f), new Vector3(x + Cos(k * 1.26f) * .19f, y + Sin(k * 1.26f) * .19f, .008f), .022f, .006f, Peat, new Vector3(-Sin(k * 1.26f), Cos(k * 1.26f), 0));
                }
            }
        }));
        _tile = Put(Thing("HookTile", HookPicture), at * new Transform3D(new Basis(Vector3.Right, -.5f), new Vector3(0, .1f, 1.2f)));
        _tile.Visible = done;
        _tie = Put(new Lashing { Name = "BedTie", High = 3f, Cut = done }, at * Shift(-1f, -.02f, 1.35f));
        _tie.Parted += () => { Sfx.Play("glass_unfold", at.Origin, -2f, .7f); };
        var lever = at * new Vector3(-1.75f, 0, -.35f);
        LeverAt("LidLever", new Transform3D(at.Basis * new Basis(Vector3.Up, -Pi / 2f), On(lever.X, lever.Z)), Lang.Key("Close the lid"), CloseLid, () => _tie.Cut && !_pressingBed && !Did(id)).Near = 1.35f;
        var look = at * new Vector3(.3f, 0, 2f);
        Put(new Knob { Name = "BedLook", Late = true, Star = null, Near = 1.9f, Does = Lang.Key("Look at it"), Done = () => Tell(_tie.Cut ? BedLook : BedShut) }, new Transform3D(Basis.Identity, On(look.X, look.Z)));
        Post(id, 296.6f, 303.4f, -70f, "board");
        if (done) RightFaces.CopyTo(_faces, 0);
        _lidTurn = done ? LidOpen : 0f;
        PoseBed(1f, 1f);
    }

    /// <summary>From the hinge to the front: the third one is nearest to the hero.</summary>
    private static float RollerAt(int r) => -.62f + r * .62f;

    private void HookPicture()
    {
        Paint.Block(new Vector3(0, -.24f, 0), new Vector3(.62f, .48f, .035f), Bronze, rough: .002f);
        Signs.Draw(Paint, "hook", new Vector3(0, 0, .02f), .55f, Tar, Tar);
    }

    private void CloseLid()
    {
        _pressingBed = true;
        bool right = _faces.SequenceEqual(RightFaces);
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(v => _lidTurn = v), LidOpen, -.05f, .7f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() => { Sfx.Play("stone_stop", _bedAt.Origin, -3f, 1.2f); Fx.Dust(this, _bedAt * new Vector3(0, .6f, 1f), .7f); }));
        tween.TweenInterval(.5f);
        tween.TweenMethod(Callable.From<float>(v => _lidTurn = v), -.05f, LidOpen, .8f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(() =>
        {
            _pressingBed = false;
            if (!right) { Tell(BedWrong); return; }
            _tile.Visible = true;
            Solve("trail_c4", _bedAt * new Vector3(0, .8f, .6f), Did("trail_c5") ? HookAgain : HookTile);
            Gift("trail_c4", "berries", _bedAt * new Vector3(.75f, .47f, 1.02f));
        }));
    }

    private void PoseBed(float ease, float dt)
    {
        if (_tie.Cut && !_pressingBed) _lidTurn = MoveToward(_lidTurn, LidOpen, dt * 2.6f);
        VaultKit.Harden(_lid, !_pressingBed && (!_tie.Cut || _lidTurn <= LidOpen));
        _lid.Basis = _bedAt.Basis * new Basis(Vector3.Right, _lidTurn);
        for (int r = 0; r < 3; r++)
        {
            float now = (_bedAt.Basis.Inverse() * _rollers[r].Basis).GetEuler().X;
            var goal = new Basis(Vector3.Right, -_faces[r] * Pi / 2f);
            _rollers[r].Basis = _bedAt.Basis * new Basis((_bedAt.Basis.Inverse() * _rollers[r].Basis).Orthonormalized().GetRotationQuaternion().Slerp(goal.GetRotationQuaternion(), ease));
        }
    }

    // ---- C5: the late stone ---------------------------------------------------------------------------------------
    private Vector3 _laneAt, _middle;
    private RingRow _lane;
    private Node3D _sled, _late;
    private int _haul;
    private const int RightHaul = 3;
    private static float HaulAt(int k) => -1.65f + .55f * k;

    private void LateStone()
    {
        const string id = "trail_c5";
        bool done = Did(id);
        const float x = 280f;
        // A low step in the south. The spear flies uphill, to the north.
        _laneAt = On(x, 260f) + Up(.45f);
        Paint.At = new Transform3D(Basis.Identity, _laneAt);
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -1.2f, 0), new Vector3(2.2f, 1.2f, 1.7f), Slate, rough: .02f);
        Paint.Block(new Vector3(0, -1.2f, 1.15f), new Vector3(1.8f, .95f, .7f), Slate * .9f, rough: .02f);
        Paint.Firm = false;
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * .17f, .004f, 0), new Vector3(.17f, .012f, .4f), Bone, rough: .002f);
        for (int i = 0; i < 3; i++) Paint.Ring(new Vector3(0, .01f, -.42f - i * .12f), .06f, .02f, Violet, 10);
        var from = _laneAt + Up(1.45f);
        var far = On(x, 241f);
        var to = far + Up(2f);
        var spots = new Vector3[3];
        for (int i = 0; i < 3; i++)
        {
            float t = (9f + 5f * i) / 19f;
            spots[i] = from.Lerp(to, t) + Up(.55f * t * (1f - t));
        }
        // The posts of the first and the last sleeve, and the stone lip before the middle one.
        foreach (int i in new[] { 0, 2 })
        {
            var foot = On(spots[i].X, spots[i].Z);
            foreach (int s in new[] { -1, 1 }) { Paint.At = Transform3D.Identity; Paint.Firm = true; Paint.Shaft(foot + new Vector3(s * 1.3f, -.5f, 0), foot + new Vector3(s * 1.3f, spots[i].Y - foot.Y + 1.2f, 0), .1f, .08f, Tar, 7); Paint.Firm = false; Paint.Shaft(spots[i] + new Vector3(s * 1.3f, 0, 0), spots[i] + new Vector3(s * 1.02f, 0, 0), .04f, .04f, Iron, 6); }
        }
        _middle = spots[1];
        var lip = On(x, spots[1].Z);
        Paint.At = new Transform3D(Basis.Identity, lip);
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * 1.45f, -.5f, 0), new Vector3(s * 1.45f, spots[1].Y - lip.Y + 2.1f, 0), .12f, .1f, Tar, 8);
        Paint.Beam(new Vector3(-1.7f, spots[1].Y - lip.Y + 2f, 0), new Vector3(1.7f, spots[1].Y - lip.Y + 2f, 0), .16f, .16f, Tar);
        Paint.Block(new Vector3(0, -.5f, 1.15f), new Vector3(3.2f, .5f + spots[1].Y - lip.Y - 1.1f, .5f), Grey, taper: .1f, rough: .04f);
        Paint.Firm = false;
        // The string over their tops, from post to post.
        Paint.At = Transform3D.Identity;
        for (int i = 0; i < 2; i++) for (int k = 0; k < 6; k++) Paint.Shaft(spots[i].Lerp(spots[i + 1], k / 6f) + Up(1.3f), spots[i].Lerp(spots[i + 1], (k + 1) / 6f) + Up(1.3f), .016f, .016f, k % 2 == 0 ? Red : Chalk, 4);
        // The puddle, and in it the picture of a sleeve that is not there.
        Paint.At = new Transform3D(Basis.Identity, On(x + 2.3f, spots[1].Z + 2.6f) + Up(.05f));
        Paint.Ring(Vector3.Zero, 1.15f, 1.15f, Paint("3d5561"), 22);
        for (int i = 0; i < 18; i++) Paint.Beam(new Vector3(Cos(i * Tau / 18f) * .7f, .012f, Sin(i * Tau / 18f) * .42f), new Vector3(Cos((i + 1) * Tau / 18f) * .7f, .012f, Sin((i + 1) * Tau / 18f) * .42f), .07f, .004f, Bronze * .8f);
        // The rails of the sled, from the windlass up the slope.
        var rails = new[] { On(x + 3.1f, 250.4f), On(x + 5.6f, 243.4f) };
        Paint.At = Transform3D.Identity;
        foreach (int s in new[] { -1, 1 })
            for (int i = 0; i < 7; i++)
            {
                Vector3 P(int k) { var p = rails[0].Lerp(rails[1], k / 7f); return On(p.X, p.Z) + new Vector3(s * .42f, .08f, s * .15f); }
                Paint.Beam(P(i), P(i + 1), .09f, .08f, Tar);
            }
        // Two standing stones that ring together. The third one is late.
        foreach (float z in new[] { 238.4f, 240.4f }) { Paint.At = new Transform3D(new Basis(Vector3.Up, .3f), On(x - 3.6f - (z - 238.4f) * .5f, z)); Paint.Firm = true; Paint.Menhir(Vector3.Zero, new Vector3(1.1f, 3.2f, .7f), .2f, Grey, .05f, .6f); Paint.Firm = false; }
        Flush("SpearLane", 260f);

        var rings = new RingTarget[3];
        for (int i = 0; i < 3; i++) rings[i] = Put(new RingTarget { Name = $"Sleeve{i + 1}" }, new Transform3D(Basis.Identity, spots[i]));
        _lane = new RingRow { Name = "SleeveRow", Rings = rings, When = () => _haul == RightHaul && !Did(id), Advice = LaneAdvice, Done = done };
        AddChild(_lane);
        _lane.Pierced += () => Solve("trail_c5", _late.GlobalPosition + Up(1.5f), Did("trail_c4") ? HookAgain : LateRises);
        _sled = Put(Thing("TurfSled", () =>
        {
            Paint.Block(new Vector3(0, .1f, 0), new Vector3(1.1f, .1f, 1.3f), Pine, rough: .01f);
            for (int i = 0; i < 6; i++) Paint.Block(new Vector3(-.28f + (i % 2) * .56f, .2f + (i / 4) * .24f, -.4f + (i % 4 / 2) * .7f), new Vector3(.52f, .24f, .62f), Peat * Paint.Range(.9f, 1.2f), rough: .03f);
            Paint.Boulder(new Vector3(0, .5f, 0), .42f, Turf, .5f, 0f, 2, 7, true);
        }, 160f), Transform3D.Identity);
        Paint.At = Transform3D.Identity;
        var windlass = new Handle { Name = "SledWindlass", Does = Lang.Key("Haul the sled"), When = () => !Did(id) };
        windlass.Turned += () => _haul = (_haul + 1) % 5;
        Put(windlass, new Transform3D(Basis.Identity, On(x + 3.4f, 253f)));
        _late = Put(Thing("LateStone", () =>
        {
            Paint.Menhir(Up(-.6f), new Vector3(1.2f, 3.4f, .8f), 0f, Pale_, .03f, .7f);
            Paint.At = Shift(0, 1.5f, .45f);
            HookPicture();
        }, 260f), new Transform3D(new Basis(Vector3.Up, .35f), On(x - 5f, 243f)));
        var look = On(x + 1.7f, 261.6f);
        Look("LaneLook", new Transform3D(Basis.Identity, look), LaneLook, 1.8f);
        Post(id, x - 2.6f, 261.6f, 10f, "board");
        if (done) _haul = RightHaul;
        PoseLane(1f);
    }

    private static readonly Color Pale_ = Paint("cfc7ae"), Violet = Paint("6350b8");

    private void PoseLane(float ease)
    {
        var ring = _lane.Rings[1];
        ring.Position = new Vector3(_middle.X, Lerp(ring.Position.Y, _middle.Y + HaulAt(_haul), ease * .6f), _middle.Z);
        Vector3 a = On(283.1f, 250.4f), b = On(285.6f, 243.4f);
        float t = .92f - _haul * .2f;
        var sled = a.Lerp(b, t);
        _sled.Transform = new Transform3D(new Basis(Vector3.Up, Atan2((b - a).X, (b - a).Z)), _sled.Position == Vector3.Zero ? On(sled.X, sled.Z) : _sled.Position.Lerp(On(sled.X, sled.Z), ease * .6f));
        var foot = On(275f, 243f);
        float up = Did("trail_c5") ? 0f : -2.7f;
        _late.Position = new Vector3(foot.X, Lerp(_late.Position.Y, foot.Y + up, ease * .15f), foot.Z);
        if (ease >= 1f) _late.Position = foot + Up(up);
    }

    // ---- C6: the hour with no sun -----------------------------------------------------------------------------------
    private Transform3D _boardAt;
    private readonly Node3D[] _slabs = new Node3D[9];
    private Node3D _bootPlate, _hookPlate, _springLid, _water, _shutters;
    private Cargo _weight;
    private int _walked, _last = -1;
    private float _off, _held;
    private const float Pitch = 1.42f;
    /// <summary>Middle right, middle, middle left, and south.</summary>
    private static readonly int[] Way = { 5, 4, 3, 6 };
    private bool Fitted => Did("trail_c3") && Any("trail_c4", "trail_c5");

    private void HourWithNoSun()
    {
        const string id = "trail_c6";
        bool done = Did(id);
        var ground = On(353.4f, 338.6f);
        float top = ground.Y;
        for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++) top = Max(top, On(353.4f + i * 2.4f, 338.6f + k * 2.4f).Y);
        var at = _boardAt = new Transform3D(Basis.Identity, new Vector3(353.4f, top + .3f, 338.6f));
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(Up(-1.5f), new Vector3(4.7f, 1.38f, 4.7f), Slate, rough: .02f);
        for (int i = 0; i < 4; i++)
        {
            float p = -2.13f + i * 1.42f;
            Paint.Block(new Vector3(p, -.2f, 0), new Vector3(.12f, .2f, 4.5f), Grey, rough: .006f);
            Paint.Block(new Vector3(0, -.2f, p), new Vector3(4.5f, .2f, .12f), Grey, rough: .006f);
        }
        // Steps on every side. On the higher ones they lie under the turf.
        for (int i = 0; i < 4; i++) { Paint.At = at * new Transform3D(new Basis(Vector3.Up, i * Pi / 2f), Vector3.Zero); for (int k = 0; k < 4; k++) Paint.Block(new Vector3(0, -1.9f, 2.58f + k * .42f), new Vector3(3.2f - k * .1f, 1.65f - k * .27f, .46f), Slate * (.92f - .04f * k), rough: .01f); }
        Paint.At = at;
        // The frame with the two missing pieces, on the north side, where one reads it with the board in front of it.
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * 1.1f, -1f, -3.4f), new Vector3(s * 1.1f, 1.9f, -3.4f), .09f, .08f, Tar, 7);
        Paint.Firm = false;
        Paint.Block(new Vector3(0, .85f, -3.42f), new Vector3(2.3f, .95f, .08f), Pine, rough: .005f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * .54f, 1.02f, -3.37f), new Vector3(.86f, .62f, .02f), Tar, rough: .002f);
        // The spring in the south-east, under its lid.
        Paint.Ring(new Vector3(2.6f, On(356f, 342.4f).Y - at.Origin.Y + .06f, 3.8f), .9f, .3f, Grey, 18);
        for (int i = 0; i < 10; i++) Paint.Boulder(new Vector3(2.6f, On(356f, 342.4f).Y - at.Origin.Y, 3.8f) + Radial(i * Tau / 10f) * .85f, .24f, Grey * Paint.Range(.8f, 1.05f), .7f, .4f, 2, 6);
        Flush("DayBoard", 200f, false);
        for (int i = 0; i < 9; i++)
        {
            int k = i;
            _slabs[i] = Put(Thing("Slab", () =>
            {
                Paint.Block(Up(-.12f), new Vector3(1.28f, .12f, 1.28f), Grey * Paint.Range(.86f, 1.04f), rough: .006f);
                // One reads it from the south.
                Paint.At = new Transform3D(new Basis(Vector3.Right, -Pi / 2f), Up(.004f));
                if (k < 3) Signs.Draw(Paint, "sunrise", Vector3.Zero, .8f, Gold, Bronze);
                else if (k > 5) Signs.Draw(Paint, "sunset", Vector3.Zero, .8f, Copper, Bronze);
                else if (k == 5) Signs.Draw(Paint, "cup", Vector3.Zero, .7f, Copper, Copper);
            }), at * Shift((i % 3 - 1) * Pitch, 0, (i / 3 - 1) * Pitch));
        }
        var body = Put(new StaticBody3D { Name = "SlabFloor", CollisionLayer = Combat.Layers.World, CollisionMask = 0 }, at);
        body.AddToGroup("noclimb");
        VaultKit.Box(body, new Vector3(4.5f, .3f, 4.5f), Up(-.17f));
        _bootPlate = Put(Thing("BootPiece", () => Signs.Draw(Paint, "boot", Vector3.Zero, .62f, Gold, Bronze)), at * Shift(-.54f, 1.33f, -3.34f));
        _hookPlate = Put(Thing("HookPiece", () => Signs.Draw(Paint, "hook", Vector3.Zero, .62f, Gold, Gold)), at * Shift(.54f, 1.33f, -3.34f));
        var spring = On(356f, 342.4f);
        _springLid = Put(Thing("SpringLid", () => { Paint.Shaft(Up(0), Up(.1f), .72f, .7f, Pine, 14); Paint.Ring3(new Vector3(0, .16f, 0), Vector3.Back, .13f, .025f, Iron, 10); }), new Transform3D(Basis.Identity, spring + Up(.1f)));
        _water = Put(Thing("Spring", () =>
        {
            Paint.Ring(Vector3.Zero, .62f, .62f, Paint("4f8fa0"), 18);
            // A brook down the hill to the west, where the bog lies.
            for (int i = 0; i < 26; i++)
            {
                Vector3 P(int n) { float x = 355.2f - n * .8f, z = 342.8f + n * .42f + .5f * Sin(n * .8f); return On(x, z) - spring + Up(-.02f); }
                Vector3 a = P(i), b = P(i + 1), w = (b - a).Cross(Vector3.Up).Normalized() * .24f;
                Paint.Quad(a - w, a + w, b + w, b - w, Paint(i % 2 == 0 ? "5a9aaa" : "4f8fa0"), .05f);
            }
        }, 160f), new Transform3D(Basis.Identity, spring + Up(.08f)));
        _water.Visible = done;
        if (!done) _weight = Load(Weights.Load.Stone, On(357.4f, 341.4f) + Up(.06f), at.Origin, 12f);
        Use("SpringRing", new Transform3D(Basis.Identity, spring + new Vector3(.2f, .05f, 1.05f)), Lang.Key("Pull the lid up"), PullLid, () => !Did(id), 1.4f).Star = new Vector3(-.2f, .75f, -1f);
        Put(new Knob { Name = "BoardLook", Late = true, Star = null, Near = 2f, Does = Lang.Key("Look at it"), Done = () => Tell(Fitted ? BoardLook : BoardLocked) }, at * Shift(0, -.2f, 3.4f));
        Post(id, 350.2f, 342f, -20f, "farm");
        _shutters = Put(Thing("BogShutters", BogShutters, 380f), Transform3D.Identity);
        _shutters.Visible = done;
        if (done) (_walked, _springLid.Position) = (4, spring + new Vector3(1.2f, .2f, .3f));
        OutfitBoard();
        PoseBoard(1f);
    }

    /// <summary>Posts with a small shutter beside every firm place in the bog, from the camp to the cellar.</summary>
    private void BogShutters()
    {
        var bog = Land.Moor;
        foreach (var (x, z, turn) in new[] { (261.6f, 377.6f, 0f), (269.6f, 374.8f, .4f), (260.9f, 369.4f, -.3f), (268.2f, 362f, .2f), (258.5f, 354.6f, .1f), (267.4f, 349.4f, .5f), (276.6f, 340.4f, 0f), (284.6f, 340f, -.4f), (287f, 327.2f, .3f), (275.4f, 316.8f, .1f), (284.4f, 312.6f, -.2f) })
        {
            Paint.At = new Transform3D(new Basis(Vector3.Up, turn), new Vector3(x, 11.2f, z));
            Paint.Shaft(Up(-1.6f), Up(1.75f), .08f, .065f, Tar, 7);
            foreach (int s in new[] { -1, 1 })
            {
                Paint.Block(new Vector3(s * .3f, .95f, 0), new Vector3(.44f, .7f, .05f), s > 0 ? Teal : Red, rough: .006f);
                for (int i = 0; i < 4; i++) Paint.Block(new Vector3(s * .3f, 1.02f + i * .15f, .03f), new Vector3(.36f, .04f, .03f), Bone, rough: .002f);
            }
            Paint.Shaft(Up(1.75f), Up(1.9f), .1f, .03f, Gold, 7);
        }
    }

    private void OutfitBoard()
    {
        _bootPlate.Visible = Did("trail_c3");
        _hookPlate.Visible = Any("trail_c4", "trail_c5");
    }

    private Vector3 SlabAt(int i) => _boardAt * new Vector3((i % 3 - 1) * Pitch, 0, (i / 3 - 1) * Pitch);

    /// <summary>The slab under a foot, or -1. The rims between them count for nothing.</summary>
    private int SlabUnder(Vector3 p, float reach = .56f)
    {
        var at = _boardAt.AffineInverse() * p;
        if (at.Y is < -.4f or > 1.2f) return -1;
        int c = RoundToInt(at.X / Pitch), r = RoundToInt(at.Z / Pitch);
        if (Abs(c) > 1 || Abs(r) > 1 || Abs(at.X - c * Pitch) > reach || Abs(at.Z - r * Pitch) > reach) return -1;
        return (r + 1) * 3 + c + 1;
    }

    private void TickBoard(float dt, PlayerController hero)
    {
        PoseBoard(1f - Exp(-9f * dt));
        if (Did("trail_c6") || !Fitted) return;
        int stone = _weight is { Held: false } ? SlabUnder(_weight.GlobalPosition, .71f) : -1;
        int foot = hero.IsOnFloor() ? SlabUnder(hero.GlobalPosition) : -1;
        if (foot >= 0 && foot != _last)
        {
            _last = foot;
            Step(foot);
        }
        if (_walked == 3 && stone == Way[3]) Step(stone);
        if (_walked == 0) return;
        // The way holds as long as somebody is on it. The last slab wants a weight that stays.
        bool stays = _walked == 4 ? foot == Way[3] || stone == Way[3] : foot >= 0 || !hero.IsOnFloor() || SlabNear(hero.GlobalPosition);
        _off = stays ? 0f : _off + dt;
        if (_off < (_walked == 4 ? .5f : .9f)) return;
        Back();
    }

    private bool SlabNear(Vector3 p) { var at = _boardAt.AffineInverse() * p; return Abs(at.X) < 2.4f && Abs(at.Z) < 2.4f; }

    private void Step(int slab)
    {
        if (_walked > 0 && slab == Way[_walked - 1]) return;
        if (_walked < 4 && slab == Way[_walked])
        {
            _walked++;
            Sfx.Play("stone_knock", SlabAt(slab), -4f, .8f + .15f * _walked);
            if (_walked == 4) { Sfx.Play("water_rise", SlabAt(slab), -8f, 1.2f); Tell(LastSlab); }
            return;
        }
        if (_walked > 0) Back();
    }

    private void Back()
    {
        (_walked, _off, _last) = (0, 0f, -1);
        Sfx.Play("stone_return", _boardAt.Origin, -4f, 1.3f);
        Tell(BoardBack);
    }

    private void PullLid()
    {
        if (_walked < 4)
        {
            Sfx.Play("coffer_locked", _springLid.GlobalPosition, -5f, .8f);
            Tell(Fitted ? LidHeld : BoardLocked);
            return;
        }
        _water.Visible = _shutters.Visible = true;
        Sfx.Play("splash", _springLid.GlobalPosition, -2f, 1f);
        CreateTween().TweenProperty(_springLid, "position", _springLid.Position + new Vector3(1.2f, .1f, .3f), .5f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        Sfx.Play("road_rise", new Vector3(278f, 12f, 345f), 0f, 1.1f);
        _shutters.Position = Up(-2.4f);
        CreateTween().TweenProperty(_shutters, "position:y", 0f, 3.2f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        Solve("trail_c6", _springLid.GlobalPosition + Up(.7f), Shutters);
    }

    private void PoseBoard(float ease)
    {
        for (int i = 0; i < 9; i++)
        {
            int step = System.Array.IndexOf(Way, i);
            bool down = step >= 0 && step < _walked;
            var goal = SlabAt(i) + Up(down ? -.05f : .012f);
            _slabs[i].Position = _slabs[i].Position.Lerp(goal, ease);
        }
    }
}
