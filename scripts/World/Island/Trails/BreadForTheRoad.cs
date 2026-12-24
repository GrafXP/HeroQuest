using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>
/// Trail A. A baker's family has left the island with a cart. The oven at the Home fire, the signpost past the starting
/// stones, the old oak or the bench at the barrow, two carts at the Pilgrims' rest: each has a part of what is needed at
/// the weighbridge of the toll house.
/// </summary>
public partial class BreadForTheRoad : Trail
{
    // [texts]
    private const string Title = "Bread for the Road";
    private const string OldPrint = "An old print in the baked ash: a whole ear, half an ear, a bare stalk. The bricks in the door bear the same three pictures.";
    private const string BadPrint = "The new print does not look like the old one above it. The door swings open again.";
    private const string GoodPrint = "The ash gives way. A warm loaf comes out, and the hub of a wheel. Someone has stencilled a signpost on the door, with one arm on the ground.";
    private const string NoHub = "Grease and flour in an empty cradle, as wide as a hand. Something round belongs here.";
    private const string HubGone = "The hub rolls off the end and into the gutter. You pick it up again.";
    private const string HubShut = "The hub rolls down to the board, and nothing opens. Two tracks lead away from here, and each of them has a stone with a picture.";
    private const string Ramp = "The pointer is a ramp, and the ramp comes off its post. The board shows a bell in a tree, and a door in a hill.";
    // [/texts]

    protected override string Name_ => Title;
    protected override string[] Steps => new[] { "trail_a1", "trail_a2", "trail_a3", "trail_a4", "trail_a5", "trail_a6" };
    protected override string Emblem => "fork";

    protected override void Raise()
    {
        UpsideDownLoaf();
        TravellingSign();
        OakCount();
        ShelterForThree();
        ClimbingCart();
        LastToll();
    }

    // ---- A1: the oven at the Home fire -----------------------------------------------------------------
    private static readonly string[] Ears = { "stalk", "half", "wheat" };
    private Node3D _door;
    private Swapper _bricks;
    private MeshInstance3D[] _prints;
    private bool _pressing;

    /// <summary>
    /// The mouth of the oven on the left, the open door on the right, like two pages of a book. The door is a press: what
    /// is on the right of it comes to the left of the print.
    /// </summary>
    private void UpsideDownLoaf()
    {
        const string id = "trail_a1";
        var at = Facing(500.3f, 821.4f, 90f);
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(new Vector3(-.4f, -.5f, -.55f), new Vector3(2.9f, 1.22f, 1.9f), Grey, rough: .02f);
        Paint.Block(new Vector3(-.4f, .68f, .12f), new Vector3(3f, .08f, .72f), Slate, rough: .006f);
        // The dome, in rings of brick, with a flue at the back.
        for (int row = 0; row < 6; row++)
        {
            float a = row / 6f * Pi / 2f, b = (row + 1) / 6f * Pi / 2f;
            for (int i = 0; i < 14; i++)
            {
                Vector3 P(float turn, float lift) => new(-.75f + Cos(turn) * Cos(lift) * 1.02f, .72f + Sin(lift) * 1.35f, -.86f + Sin(turn) * Cos(lift) * .62f);
                float t = (i + (row % 2) * .5f) * Tau / 14f, u = t + Tau / 14f;
                var tint = Brick * Paint.Range(.74f, 1.08f);
                var inside = new Vector3(-.75f, .8f, -.86f);
                Paint.Face(P(t, a), P(u, a), P(u, b), inside, tint);
                Paint.Face(P(t, a), P(u, b), P(t, b), inside, tint);
            }
        }
        Paint.Block(new Vector3(-.75f, 1.6f, -.95f), new Vector3(.5f, 1.35f, .5f), Brick * .85f, taper: .1f);
        // The page on the left: a frame of stone around the bed of ash.
        Paint.Block(new Vector3(-.75f, .74f, -.12f), new Vector3(1.62f, 1.12f, .2f), Slate, rough: .008f);
        foreach (float x in new[] { -1.62f, .06f }) Paint.Block(new Vector3(x, .74f, -.06f), new Vector3(.12f, 1.14f, .3f), Grey, rough: .01f);
        Paint.Block(new Vector3(-.78f, 1.84f, -.06f), new Vector3(1.86f, .2f, .34f), Grey, rough: .01f);
        Paint.Block(new Vector3(1.75f, -.3f, -.1f), new Vector3(.2f, 1.9f, .2f), Tar, rough: .01f);
        Paint.Firm = false;
        Paint.Beam(new Vector3(.1f, 1.7f, -.12f), new Vector3(1.75f, 1.55f, -.12f), .07f, .09f, Tar);
        Paint.Block(new Vector3(-.75f, .8f, 0), new Vector3(1.5f, .98f, .03f), Ash, rough: .004f);
        Paint.Block(new Vector3(-.75f, .82f, .012f), new Vector3(1.46f, .44f, .03f), Flour * .86f, rough: .004f);
        Paint.Block(new Vector3(-.75f, 1.275f, .02f), new Vector3(1.5f, .03f, .03f), Slate, rough: .002f);
        for (int i = 0; i < 3; i++) Signs.Draw(Paint, Ears[2 - i], new Vector3(-1.25f + i * .5f, 1.52f, .02f), .4f, Paint("3c3835"), Paint("4c4642"), true);
        // Sacks and a peel beside it.
        Paint.Boulder(new Vector3(-2.35f, .28f, -.4f), .42f, Lime * .9f, 1.05f, 0f, 4, 9);
        Paint.Boulder(new Vector3(-2.5f, .2f, .35f), .34f, Lime * .8f, .85f, 0f, 4, 9);
        Paint.Shaft(new Vector3(-1.75f, 0, .42f), new Vector3(-2.05f, 1.9f, -.55f), .03f, .03f, Wood, 6);
        Flush("BreadOven", 160f);

        // The door on its hinge. Its inside is what one sees of it as long as it stands open.
        Put(new Node3D { Name = "OvenFrame" }, at).AddChild(_door = new Node3D { Name = "OvenDoor", Position = new Vector3(.03f, .8f, .06f) });
        _door.AddChild(Thing("DoorLeaf", () =>
        {
            for (int i = 0; i < 5; i++) Paint.Block(new Vector3(.18f + i * .32f, 0, -.07f), new Vector3(.31f, 1.02f, .06f), Pine * Paint.Range(.72f, .95f), rough: .004f);
            foreach (float y in new[] { .05f, .55f, .95f }) Paint.Block(new Vector3(.8f, y, -.035f), new Vector3(1.6f, .05f, .03f), Iron, rough: .002f);
            Paint.Shaft(new Vector3(1.55f, .5f, -.02f), new Vector3(1.55f, .5f, .13f), .03f, .03f, Bronze, 6);
            Paint.Shaft(new Vector3(1.55f, .32f, .13f), new Vector3(1.55f, .72f, .13f), .035f, .035f, Bronze, 7);
        }));
        var stencil = Thing("Stencil", () =>
        {
            Paint.At = new Transform3D(new Basis(Vector3.Up, Pi), new Vector3(.8f, .5f, -.105f));
            Signs.Draw(Paint, "ramp", Vector3.Zero, .82f, Flour, Flour, true);
        });
        _door.AddChild(stencil);
        _bricks = new Swapper
        {
            Name = "Firebricks", Things = new Node3D[3], Holds = new[] { 1, 2, 0 }, Reach = new Vector3(0, -.8f, .85f), Near = 1.35f, Raise = .16f, When = () => !_pressing && !Did(id),
            Places = new[] { Shift(.27f, .08f, 0), Shift(.77f, .08f, 0), Shift(1.27f, .08f, 0) },
        };
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            _bricks.Things[i] = Thing("Brick", () =>
            {
                Paint.Block(Vector3.Zero, new Vector3(.44f, .46f, .1f), Brick, rough: .006f);
                Signs.Draw(Paint, Ears[k], new Vector3(0, .23f, .055f), .4f, Paint("f0c98a"), Paint("d9a765"));
            });
        }
        _door.AddChild(_bricks);
        _prints = new MeshInstance3D[3];
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            _prints[i] = Put(Thing("Print", () => Signs.Draw(Paint, Ears[k], Vector3.Zero, .38f, Paint("5a4c3e"), Paint("6b5a49"), true)), at * Shift(-1.25f, 1.04f, .035f));
            _prints[i].Visible = false;
        }
        Use("PressDoor", at * Shift(2f, 0, .8f), Lang.Key("Close the door"), () => Press(at), () => !_pressing && _bricks.Held < 0 && !Did(id), 1.35f).Star = new Vector3(-.4f, 1.55f, -.6f);
        Look("OvenLook", at * Shift(-1f, 0, .9f), OldPrint);
        Post(id, 499.7f, 818.4f, 90f, "ramp");
        if (Did(id)) (_door.Rotation, stencil.Visible) = (new Vector3(0, -Pi, 0), true);
        VaultKit.Light(this, at * new Vector3(-.75f, 1.2f, .8f), VaultKit.Flame, 3.4f, .7f);
        Gift(id, "bread", at * new Vector3(-1.32f, .78f, .28f));
    }

    private void Press(Transform3D at)
    {
        _pressing = true;
        bool right = _bricks.Holds[0] == 0 && _bricks.Holds[1] == 1 && _bricks.Holds[2] == 2;
        Sfx.Play("stone_slide", _door.GlobalPosition, -6f, 1.3f);
        var tween = CreateTween();
        tween.TweenProperty(_door, "rotation:y", -Pi, .75f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() =>
        {
            Sfx.Play("stone_stop", _door.GlobalPosition, -2f, 1.2f);
            Fx.Dust(this, at * new Vector3(-.75f, .9f, .3f), .8f);
            for (int i = 0; i < 3; i++)
            {
                _prints[_bricks.Holds[i]].Visible = true;
                _prints[_bricks.Holds[i]].Transform = at * Shift(-.25f - .5f * i, 1.04f, .035f);
            }
        }));
        tween.TweenInterval(.45f);
        if (right)
        {
            tween.TweenCallback(Callable.From(() =>
            {
                _pressing = false;
                Solve("trail_a1", at * new Vector3(-.75f, 1.2f, .4f), GoodPrint);
                Gift("trail_a1", "bread", at * new Vector3(-1.32f, .78f, .28f));
            }));
            return;
        }
        tween.TweenProperty(_door, "rotation:y", 0f, .8f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(() => { _pressing = false; Tell(BadPrint); }));
    }

    // ---- A2: the signpost that is a ramp ------------------------------------------------------------------
    private readonly Node3D[] _pointers = new Node3D[3];
    private readonly int[] _bearing = { 5, 6, 0 };          // eighths of a turn; for the third one 1 = down
    private Node3D _hub;
    private Node3D[] _flaps;
    private bool _rolling;
    private Transform3D _signAt;

    private static float Bearing(int k) => k * Pi / 4f;

    private void TravellingSign()
    {
        const string id = "trail_a2";
        var at = _signAt = Facing(547f, 775f, 0f);
        Paint.At = at;
        Paint.Firm = true;
        Paint.Shaft(Up(-.6f), Up(3.15f), .15f, .12f, Tar, 9);
        Paint.Block(Up(-.4f), new Vector3(.9f, .62f, .9f), Grey, .3f, .12f, .03f);
        Paint.Firm = false;
        Paint.Shaft(Up(3.1f), Up(3.42f), .17f, .02f, Bronze, 9);
        foreach (float y in new[] { 1.72f, 2.24f, 2.74f }) Paint.Shaft(Up(y - .04f), Up(y + .02f), .19f, .19f, Iron, 10);
        // Where the third pointer comes down: a peg that wheels have worn, then a slab with a groove, a gutter on both sides.
        float Floor(float x, float z) => (at.AffineInverse() * On((at * new Vector3(x, 0, z)).X, (at * new Vector3(x, 0, z)).Z)).Y;
        float bed = Max(Floor(-2.4f, 0), Floor(-4.2f, 0)) + .1f;
        Paint.Firm = true;
        Paint.Block(new Vector3(-2.32f, bed - .8f, 0), new Vector3(.36f, .98f, .74f), Grey, rough: .012f);
        Paint.Block(new Vector3(-3.4f, bed - .8f, 0), new Vector3(1.86f, .86f, 1.5f), Slate, rough: .012f);
        Paint.Firm = false;
        foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(-2.5f, bed + .08f, s * .17f), new Vector3(-3.9f, bed + .08f, s * .17f), .06f, .06f, Grey);
        Paint.Block(new Vector3(-3.95f, bed + .02f, 0), new Vector3(.5f, .06f, 1.3f), Flour * .9f, rough: .006f);
        // The two tracks that leave from here, each with a stone.
        Paint.At = Transform3D.Identity;
        Ruts(new Vector2(551f, 774.8f), new Vector2(563f, 774.2f), 1.1f, Paint("7a6242"));
        Ruts(new Vector2(543.6f, 771.8f), new Vector2(535.4f, 763.4f), 1.1f, Paint("7a6242"));
        foreach (var (x, z, turn, sign) in new[] { (553.6f, 776.9f, -90f, "oak"), (540.6f, 771.4f, 50f, "barrow") })
        {
            Paint.At = Facing(x, z, turn);
            Paint.Firm = true;
            Paint.Block(Up(-.3f), new Vector3(.72f, 1.15f, .3f), Grey, 0f, .08f, .025f);
            Paint.Firm = false;
            Signs.Draw(Paint, sign, new Vector3(0, .5f, .155f), .52f, Bone, Bronze);
        }
        Flush("CartSign", 220f);

        for (int i = 0; i < 3; i++)
        {
            int k = i;
            float y = 2.74f - .5f * i;
            _pointers[i] = Put(new Node3D { Name = $"Pointer{i + 1}" }, at * Shift(i == 2 ? -.1f : 0f, i == 2 ? 1.72f : y, 0));
            _pointers[i].AddChild(Thing("Arm", () =>
            {
                float s = k == 2 ? -1f : 1f, far = k == 2 ? 2.5f : 1.55f;
                Paint.Beam(new Vector3(s * .1f, 0, 0), new Vector3(s * far, 0, 0), k == 2 ? .42f : .07f, k == 2 ? .07f : .34f, k == 2 ? Plank : Pine, Vector3.Back);
                if (k < 2)
                {
                    foreach (int f in new[] { -1, 1 }) Paint.Face(new Vector3(far, .25f, f * .035f), new Vector3(far, -.25f, f * .035f), new Vector3(far + .34f, 0, 0), new Vector3(far, 0, -f), Pine * .92f);
                    foreach (int f in new[] { -1, 1 })
                    {
                        Paint.At = new Transform3D(new Basis(Vector3.Up, f > 0 ? 0 : Pi), new Vector3(1.02f, 0, f * .045f));
                        Signs.Draw(Paint, k == 0 ? "oak" : "barrow", Vector3.Zero, .3f, Paint("3d3128"), Red);
                    }
                    return;
                }
                foreach (int f in new[] { -1, 1 }) Paint.Beam(new Vector3(-.1f, .05f, f * .19f), new Vector3(-far, .05f, f * .19f), .04f, .06f, Tar, Vector3.Back);
                Paint.Beam(new Vector3(-.2f, -.04f, 0), new Vector3(-far, -.04f, 0), .14f, .02f, Paint("2a2521"), Vector3.Back);
                // Its picture stands on edge, so that it can be read from the way.
                Paint.At = new Transform3D(Basis.Identity, new Vector3(-1.5f, -.02f, .235f));
                Paint.Block(new Vector3(0, -.16f, -.02f), new Vector3(.4f, .36f, .03f), Pine, rough: .004f);
                Signs.Draw(Paint, "wheel", new Vector3(0, .02f, 0), .3f, Paint("3d3128"), Red);
            }, 160f));
        }
        _hub = Put(Thing("Hub", () =>
        {
            Paint.Ring3(Vector3.Zero, Vector3.Back, .17f, .035f, Iron, 14);
            Paint.Shaft(new Vector3(0, 0, -.1f), new Vector3(0, 0, .1f), .07f, .07f, Bronze, 8);
            for (int i = 0; i < 4; i++) Paint.Shaft(Vector3.Zero, new Vector3(Cos(i * Pi / 2f), Sin(i * Pi / 2f), 0) * .17f, .025f, .025f, Iron, 5);
        }), at);
        _flaps = new Node3D[2];
        for (int i = 0; i < 2; i++)
        {
            int k = i;
            _flaps[i] = Put(new Node3D { Name = $"Flap{i + 1}" }, at * Shift(-3.8f + i * .72f, bed + .1f, -.74f));
            _flaps[i].AddChild(Thing("Leaf", () =>
            {
                Paint.Block(new Vector3(0, -.03f, .27f), new Vector3(.64f, .05f, .52f), Pine, rough: .004f);
                // The picture is on the under side and shows when the flap stands up.
                Paint.At = new Transform3D(new Basis(Vector3.Right, Vector3.Back, Vector3.Down), new Vector3(0, -.04f, .27f));
                Signs.Draw(Paint, k == 0 ? "bell" : "barrow", Vector3.Zero, .46f, Paint("3d3128"), Red);
            }));
        }

        // Three small capstans turn the pointers. Rods run from them to the post.
        var does = new[] { Lang.Key("Turn the pointer"), Lang.Key("Turn the pointer"), "" };
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            var spot = at * new Vector3(1.1f + i * 1.15f, 0, 1.5f);
            var stand = new Transform3D(at.Basis, On(spot.X, spot.Z));
            var crank = new Handle { Name = $"Crank{i + 1}", Does = does[i], Near = 1.35f, When = () => !_rolling && !Did(id) };
            if (i == 2) crank.Does = Lang.Key("Tilt the pointer");
            crank.Turned += () => TurnPointer(k);
            Put(crank, stand);
            Paint.At = stand * new Transform3D(new Basis(Vector3.Right, -.9f), new Vector3(0, .5f, .3f));
            Paint.Block(new Vector3(0, -.2f, -.03f), new Vector3(.46f, .42f, .05f), Pine, rough: .004f);
            Signs.Draw(Paint, i == 0 ? "oak" : i == 1 ? "barrow" : "wheel", new Vector3(0, .01f, 0), .34f, Paint("3d3128"), Red);
        }
        Flush("CrankSigns", 60f);
        Use("RollHub", at * Shift(-.9f, 0, .95f), Lang.Key("Let the hub roll"), RollHub, () => Did("trail_a1") && !_rolling && !Did(id)).Star = new Vector3(.9f, 2.25f, -.95f);
        Put(new Knob { Name = "NoHub", Does = Lang.Key("Look at it"), Star = null, Late = true, When = () => !Did("trail_a1"), Done = () => Tell(NoHub) }, at * Shift(-.9f, 0, .95f));
        Post(id, 549.6f, 778.6f, 10f, "oak", "barrow");
        if (Did(id)) { (_bearing[0], _bearing[1], _bearing[2]) = (0, 3, 1); foreach (var flap in _flaps) flap.Rotation = new Vector3(-1.9f, 0, 0); }
        PosePointers(1f);
        _hub.Visible = Did("trail_a1") && !Did(id);
        _hub.Transform = at * Cradle;
    }

    private static readonly Transform3D Cradle = new(Basis.Identity, new Vector3(-.3f, 1.98f, 0));

    private void TurnPointer(int k)
    {
        _bearing[k] = k == 2 ? 1 - _bearing[k] : (_bearing[k] + 1) % 8;
        // A click at the right bearing. The third one clacks on its peg.
        if (k == 0 && _bearing[0] == 0 || k == 1 && _bearing[1] == 3 || k == 2 && _bearing[2] == 1) Sfx.Play("stone_lock", _pointers[k].GlobalPosition, -4f, 1.5f);
    }

    private void PosePointers(float ease)
    {
        for (int i = 0; i < 3; i++)
        {
            var goal = i == 2 ? new Vector3(0, 0, _bearing[2] == 1 ? .555f : 0f) : new Vector3(0, Bearing(_bearing[i]), 0);
            var now = _pointers[i].Rotation;
            _pointers[i].Rotation = new Vector3(0, LerpAngle(now.Y, goal.Y, ease), Lerp(now.Z, goal.Z, ease));
        }
    }

    private void RollHub()
    {
        _rolling = true;
        bool down = _bearing[2] == 1, right = down && _bearing[0] == 0 && _bearing[1] == 3;
        var arm = _pointers[2];
        Vector3 Along(float t) => arm.GlobalTransform * new Vector3(-.2f - 2.3f * t, .25f, 0);
        float floor = _flaps[0].GlobalPosition.Y + .16f;
        Sfx.Play("drum_turn", _hub.GlobalPosition, -8f, 1.6f);
        var tween = CreateTween();
        void Spin(double turn) => _hub.Basis = _signAt.Basis * new Basis(Vector3.Back, (float)turn);
        tween.TweenMethod(Callable.From<float>(t => { _hub.GlobalPosition = Along(t); Spin(t * 13f); }), 0f, 1f, down ? 1f : 1.7f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        if (!down)
        {
            var edge = Along(1f);
            var pit = _signAt * new Vector3(-2.9f, 0, 1.05f);
            tween.TweenMethod(Callable.From<float>(t => _hub.GlobalPosition = edge.Lerp(pit, t) + Up(.6f * t * (1f - t))), 0f, 1f, .5f);
            tween.TweenCallback(Callable.From(() => { Sfx.Play("stone_knock", _hub.GlobalPosition, -4f, 1.6f); }));
            tween.TweenInterval(.7f);
            tween.TweenCallback(Callable.From(() => { Home(); Tell(HubGone); }));
            return;
        }
        var from = _signAt * new Vector3(-2.45f, 0, 0);
        var stop = _signAt * new Vector3(-3.95f, 0, 0);
        tween.TweenMethod(Callable.From<float>(t => { _hub.GlobalPosition = (from.Lerp(stop, t)) with { Y = floor }; Spin(13f + t * 8f); }), 0f, 1f, .8f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(() => { Sfx.Play("stone_lock", stop, -4f, 1.2f); }));
        tween.TweenInterval(.35f);
        if (!right)
        {
            tween.TweenMethod(Callable.From<float>(t => _hub.GlobalPosition = stop.Lerp(_signAt * new Vector3(-3.4f, 0, 1.1f), t) with { Y = floor - .1f * t }), 0f, 1f, .6f);
            tween.TweenInterval(.5f);
            tween.TweenCallback(Callable.From(() => { Home(); Tell(HubShut); }));
            return;
        }
        foreach (var flap in _flaps) tween.Parallel().TweenProperty(flap, "rotation:x", -1.9f, .5f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(() =>
        {
            _rolling = false;
            Solve("trail_a2", stop + Up(.6f), Ramp);
        }));
    }

    private void Home()
    {
        _rolling = false;
        _hub.Transform = _signAt * Cradle;
        Sfx.Play("item_take", _hub.GlobalPosition, -10f, 1.3f);
    }

    protected override void Heard(string id)
    {
        if (id == "trail_a1") _hub.Visible = true;
        if (id is "trail_a2" or "trail_a3" or "trail_a4" or "trail_a5") Outfit();
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (Close(_signAt.Origin, 60f))
        {
            PosePointers(1f - Exp(-9f * dt));
            if (!_rolling && _hub.Visible && !Did("trail_a2")) _hub.GlobalPosition = _pointers[2].GlobalTransform * new Vector3(-.2f, .25f, 0);
        }
        TickLoads(dt);
        TickCount(dt);
        TickCarts(dt);
        TickToll(dt);
    }
}
