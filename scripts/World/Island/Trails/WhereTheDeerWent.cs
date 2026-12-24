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
/// Trail E. A herdsman has followed a doe and her calf through Rootwood and has built wooden ones to remember the way: the
/// casts at the woodcutters' camp, the false trunk below the watchtower, the answering wall at the river vault or the
/// rings in the east wood, the five hunters on the beach. All of it leads to an old fence above the river.
/// </summary>
public partial class WhereTheDeerWent : Trail
{
    // [texts]
    private const string Title = "Where the Deer Went";
    private const string CastLook = "Three casts of clay and three places for them: footprints close together, footprints far apart, and three scratches. The tracks they were taken from still run through the mud over there.";
    private const string MudLook = "Hardened mud. A small hoof with long leaps, a big one with short steps right beside it: the little one was running. The round marks only stand where a trunk has been scratched.";
    private const string CastsFit = "A small gate opens under the branch. Two calls of reed lie behind it, one for a calf and one for a doe, and the cast of a little hoof hangs on a cord.";
    private const string TowerLook = "Five pale trunks stand down there in a row. If you walk along the wall, four of them stay together, and one moves between the others. It must be closer. The antler on the ledge can be turned.";
    private const string AntlerSet = "The long tine of the antler points right at it. Down there a bolt snaps back.";
    private const string RealTree = "A dead tree, with real roots. It does not move.";
    private const string ArmBolted = "This trunk is a post on a hinge, with a screen of branches on its arm. A bolt holds it, and a wire runs from the bolt up to the tower.";
    private const string ScreenOpen = "The post turns, and the screen of branches with it. Behind it one can see down the hill to an old fence, and a lever that was hidden until now.";
    private const string WallMute = "A wall with two mouths of leather, a big one and a small one, and three levers. The mouths are empty. Something has to be put into them that makes a sound.";
    private const string WallSleeps = "The levers move, and nothing answers. Nobody has asked anything yet. Over the river hangs a bell.";
    private const string WallAsks = "The bell has woken the wall: a big voice, a small voice, both together. It keeps the three pictures and waits for an answer. Beside it is painted how a calf leads its mother home.";
    private const string WallNo = "The pictures of the answer fall down again. That was not the way home.";
    private const string WallYes = "Small, big, both. The calf goes first. Far away in the south-east a bolt slides back.";
    private const string AlreadyOpen = "It is the same bolt as before, and it is open already.";
    // [/texts]

    protected override string Name_ => Title;
    protected override string[] Steps => new[] { "trail_e1", "trail_e2", "trail_e3", "trail_e4", "trail_e5", "trail_e6" };
    protected override string Emblem => "split";
    private static readonly Color Mud = Paint("5d4a35"), Leaf = Paint("6f8f3f"), Withy = Paint("8a6b43"), Birch = Paint("d9d3c0"), Coat = Paint("b07a45"), Cream = Paint("ecdfc2");

    protected override void Raise()
    {
        LittleHoof();
        MovingTree();
        ReplyToTheBell();
        FiveHunters();
        KnotsInTheWind();
        FenceForTheSmall();
    }

    /// <summary>A deer cut out of boards. It looks along -X. k = 1 is a grown one; a small one has spots.</summary>
    internal static void WoodenDeer(Painter paint, float k, bool antlers = false)
    {
        bool fawn = k < .7f;
        var coat = fawn ? Coat * 1.18f : Coat;
        paint.Block(new Vector3(0, .78f, 0) * k, new Vector3(1.15f, .46f, .3f) * k, coat, rough: .012f);
        paint.Block(new Vector3(.05f, .72f, 0) * k, new Vector3(.85f, .1f, .26f) * k, Cream, rough: .006f);
        foreach (var (x, z) in new[] { (-.45f, -.1f), (-.42f, .1f), (.44f, -.1f), (.47f, .1f) }) paint.Beam(new Vector3(x, .82f, z) * k, new Vector3(x - .03f, 0, z) * k, .09f * k, .1f * k, coat * .85f, Vector3.Back);
        paint.Beam(new Vector3(-.5f, 1.08f, 0) * k, new Vector3(-.82f, 1.62f, 0) * k, .2f * k, .18f * k, coat, Vector3.Back);
        paint.Beam(new Vector3(-.72f, 1.62f, 0) * k, new Vector3(-1.14f, 1.52f, 0) * k, .2f * k, .2f * k, coat, Vector3.Back);
        paint.Block(new Vector3(-1.15f, 1.45f, 0) * k, new Vector3(.07f, .12f, .12f) * k, Tar, rough: .002f);
        foreach (int s in new[] { -1, 1 })
        {
            paint.Shaft(new Vector3(-.92f, 1.63f, s * .1f) * k, new Vector3(-.92f, 1.63f, s * .115f) * k, .03f * k, .03f * k, Tar, 7);
            paint.Beam(new Vector3(-.7f, 1.7f, s * .09f) * k, new Vector3(-.58f, 1.84f, s * .2f) * k, .1f * k, .03f * k, coat, Vector3.Up);
            if (!antlers) continue;
            Vector3 a = new Vector3(-.76f, 1.72f, s * .06f) * k, b = new Vector3(-.62f, 2.1f, s * .24f) * k, c = new Vector3(-.78f, 2.4f, s * .34f) * k;
            paint.Shaft(a, b, .035f * k, .03f * k, Bone, 6);
            paint.Shaft(b, c, .03f * k, .012f * k, Bone, 6);
            paint.Shaft(a.Lerp(b, .5f), a.Lerp(b, .5f) + new Vector3(-.24f, .14f, s * .02f) * k, .024f * k, .008f * k, Bone, 5);
            paint.Shaft(b, b + new Vector3(.18f, .2f, s * .06f) * k, .024f * k, .008f * k, Bone, 5);
        }
        paint.Beam(new Vector3(.57f, 1.18f, 0) * k, new Vector3(.68f, 1.02f, 0) * k, .1f * k, .06f * k, Cream, Vector3.Back);
        if (fawn) for (int i = 0; i < 6; i++) foreach (int s in new[] { -1, 1 }) paint.Shaft(new Vector3(-.3f + i * .13f, 1.06f + .07f * (i % 2), s * .15f) * k, new Vector3(-.3f + i * .13f, 1.06f + .07f * (i % 2), s * .165f) * k, .03f * k, .03f * k, Cream, 6);
    }

    /// <summary>The print of a hoof on something that lies flat. It points to -X.</summary>
    private void HoofPrint(Vector3 at, float size, float yaw, Color col)
    {
        var before = Paint.At;
        Paint.At = before * new Transform3D(new Basis(Vector3.Up, yaw + Pi / 2f) * new Basis(Vector3.Right, -Pi / 2f), at);
        Signs.Draw(Paint, "hoof", Vector3.Zero, size, col, col, false, .012f);
        Paint.At = before;
    }

    // ---- E1: the little hoof ------------------------------------------------------------------------------------
    private Transform3D _castAt;
    private Swapper _casts;
    private Node3D _hatch;
    private float _agree;
    private static readonly int[] RightCasts = { 1, 0, 2 };

    private void LittleHoof()
    {
        const string id = "trail_e1";
        bool done = Did(id);
        // It looks back to the fire of the woodcutters.
        var at = _castAt = Facing(895.4f, 323.4f, -90f);
        Paint.At = at;
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * 1.4f, -.4f, 0), new Vector3(s * 1.4f, 2.05f, 0), .1f, .08f, Tar, 7);
        Paint.Block(new Vector3(0, .62f, 0), new Vector3(2.7f, 1.25f, .09f), Pine, rough: .006f);
        Paint.Block(new Vector3(0, .6f, .12f), new Vector3(2.7f, .07f, .3f), Plank, rough: .004f);
        Paint.Firm = false;
        for (int i = 0; i < 9; i++) Paint.Beam(new Vector3(-1.6f + i * .4f, 1.95f, .3f), new Vector3(-1.6f + i * .4f, 2.25f, -.3f), .41f, .05f, Withy * Paint.Range(.85f, 1.1f), Vector3.Right);
        // Over each place it says whose track belongs there: close steps, wide leaps, scratches.
        for (int i = 0; i < 3; i++)
        {
            float x = -.86f + i * .86f;
            Paint.Block(new Vector3(x, 1.42f, .05f), new Vector3(.72f, .34f, .03f), Lime, rough: .002f);
            Paint.Block(new Vector3(x, .68f, .06f), new Vector3(.6f, .62f, .02f), Tar, rough: .002f);
            if (i == 2) { Signs.Draw(Paint, "scratch", new Vector3(x, 1.59f, .07f), .28f, Red, Red); continue; }
            float step = i == 0 ? .12f : .27f;
            for (int k = 0; k < (i == 0 ? 5 : 3); k++) { float u = x + (k - (i == 0 ? 2 : 1)) * step; Paint.Shaft(new Vector3(u, 1.55f + .08f * (k % 2), .06f), new Vector3(u, 1.55f + .08f * (k % 2), .078f), .035f, .035f, Tar, 8); }
        }
        // The fallen branch, and the gate under it.
        Paint.Firm = true;
        Paint.Shaft(new Vector3(1.9f, .1f, -.7f), new Vector3(5f, .5f, -1.7f), .3f, .16f, Wood, 8);
        Paint.Shaft(new Vector3(3.6f, .4f, -1.25f), new Vector3(4.3f, 1.4f, -.8f), .12f, .03f, Wood, 6);
        foreach (float x in new[] { 2.1f, 3.1f }) Paint.Shaft(new Vector3(x, -.3f, -.2f), new Vector3(x, .85f, -.2f), .06f, .05f, Withy, 6);
        Paint.Firm = false;
        for (int i = 0; i < 7; i++) Paint.Clump(new Vector3(3.4f + i * .26f, .8f + .1f * (i % 3), -1.3f), .34f, Leaf * Paint.Range(.8f, 1.15f), 6);
        // What lies behind the gate: two calls, made of reed.
        foreach (var (x, k) in new[] { (2.42f, 1f), (2.78f, .62f) }) { Paint.Shaft(new Vector3(x, .08f, -.42f), new Vector3(x, .08f + .4f * k, -.46f), .035f, .05f * k + .02f, Lime, 8); Paint.Ring3(new Vector3(x, .3f * k + .05f, -.44f), Vector3.Up, .05f, .012f, Red, 8); }
        Flush("CastBoard", 130f, true, "wood");

        // The mud with the tracks: seven metres long, on the way back to the camp.
        Vector3 G(float x, float z, float lift) { var p = at * new Vector3(x, 0, z); return at.AffineInverse() * (On(p.X, p.Z) + Up(lift)); }
        Paint.At = at;
        for (int i = 0; i < 14; i++)
            for (int j = 0; j < 4; j++)
            {
                float x = -4.6f + i * .56f, z = 2.7f + j * .55f, e = i is 0 or 13 || j is 0 or 3 ? .12f : 0f;
                Paint.Quad(G(x + e * Paint.Range(-1f, 1f), z, .02f), G(x + .57f, z + e * Paint.Range(-1f, 1f), .02f), G(x + .57f, z + .56f, .02f), G(x, z + .56f, .02f), Mud * Paint.Range(.88f, 1.06f));
            }
        var dark = Mud * .5f;
        for (int i = 0; i < 12; i++) HoofPrint(G(-4.2f + i * .62f, 3.35f + .14f * (i % 2), .035f), .27f, 0f, dark);
        for (int i = 0; i < 5; i++) foreach (int s in new[] { 0, 1 }) HoofPrint(G(-3.9f + i * 1.62f + s * .24f, 4.02f + .13f * s, .035f), .16f, 0f, dark);
        foreach (float x in new[] { -3.4f, -.5f, 2.2f })
        {
            // A round mark, and beside it a stump that has been scratched.
            Paint.Shaft(G(x, 4.62f, .025f), G(x, 4.62f, .035f), .07f, .07f, dark, 9);
            Paint.At = at * new Transform3D(Basis.Identity, G(x + .1f, 5.25f, 0));
            Paint.Firm = true;
            Paint.Shaft(Up(-.3f), Up(.75f), .24f, .2f, Wood, 9);
            Paint.Firm = false;
            Paint.Shaft(Up(.75f), Up(.76f), .18f, .18f, Lime, 9);
            Paint.At *= new Transform3D(new Basis(Vector3.Up, Pi), new Vector3(0, .42f, -.225f));
            Signs.Draw(Paint, "scratch", Vector3.Zero, .3f, Lime, Lime);
            Paint.At = at;
        }
        Flush("HardMud", 90f);

        var things = new Node3D[3];
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            things[i] = Thing("Cast", () =>
            {
                Paint.Block(Vector3.Zero, new Vector3(.5f, .52f, .07f), Clay * 1.1f, rough: .006f);
                if (k < 2) Signs.Draw(Paint, "hoof", new Vector3(0, .26f, .04f), k == 0 ? .24f : .42f, Lime, Lime);
                else { Paint.Shaft(new Vector3(0, .26f, .03f), new Vector3(0, .26f, .05f), .1f, .1f, Lime, 12); Paint.Shaft(new Vector3(0, .26f, .05f), new Vector3(0, .26f, .055f), .06f, .06f, Clay, 10); }
            });
        }
        _casts = Put(new Swapper
        {
            Name = "Casts", Things = things, Holds = done ? (int[])RightCasts.Clone() : new[] { 0, 2, 1 }, Near = 1.3f, Raise = .14f, Reach = new Vector3(0, -.7f, .85f), When = () => !Did(id),
            Places = new[] { Shift(-.86f, .7f, .13f), Shift(0, .7f, .13f), Shift(.86f, .7f, .13f) },
        }, at);
        _hatch = Put(new Node3D { Name = "LowGate" }, at * Shift(2.12f, .05f, -.16f));
        _hatch.AddChild(Thing("Leaf", () =>
        {
            for (int i = 0; i < 5; i++) Paint.Shaft(new Vector3(.1f + i * .19f, 0, 0), new Vector3(.1f + i * .19f, .72f, 0), .03f, .025f, Withy, 6);
            for (int j = 0; j < 3; j++) for (int i = 0; i < 5; i++) Paint.Beam(new Vector3(i * .19f, .14f + j * .22f, (i + j) % 2 * .05f - .025f), new Vector3((i + 1) * .19f, .14f + j * .22f, (i + j + 1) % 2 * .05f - .025f), .02f, .07f, Withy * 1.15f);
        }));
        if (done) _hatch.Rotation = new Vector3(0, _hatch.Rotation.Y - 1.9f, 0);
        var mud = at * new Vector3(-.4f, 0, 2.3f);
        Look("CastLook", at * Shift(0, 0, 1.6f), CastLook, 1.7f);
        Look("MudLook", new Transform3D(Basis.Identity, On(mud.X, mud.Z) + (at * new Vector3(0, 0, 1.6f) - at.Origin)), MudLook, 1.6f);
        var post = at * new Vector3(-2.3f, 0, .3f);
        Post(id, post.X, post.Z, -90f, "tower", "flaps");
    }

    // ---- E2: the moving tree ------------------------------------------------------------------------------------------
    private Transform3D _ledgeAt;
    private Node3D _antler, _screen;
    private int _tine = 3;
    private const int False_ = 1;
    /// <summary>The five trunks, from the tower in the east: four in a row, and one that stands closer.</summary>
    private static readonly Vector2[] Trunks = { new(911.4f, 402.6f), new(920f, 394.9f), new(909.2f, 392f), new(909.8f, 386.6f), new(911.4f, 381.4f) };

    private void MovingTree()
    {
        const string id = "trail_e2";
        bool done = Did(id);
        var house = new Transform3D(new Basis(Vector3.Up, DegToRad(7f)), Land.Landmark("Watchtower"));
        var at = _ledgeAt = house * new Transform3D(new Basis(Vector3.Up, Pi / 2f), new Vector3(-2.55f, 12.19f, 0));
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(Vector3.Zero, new Vector3(2.4f, .82f, .5f), Pine, rough: .006f);
        Paint.Firm = false;
        Paint.At = at * new Transform3D(new Basis(Vector3.Right, -.5f), new Vector3(0, .88f, .12f));
        Paint.Block(new Vector3(0, -.24f, -.03f), new Vector3(2.4f, .62f, .05f), Plank, rough: .003f);
        // Two pictures of the same row, seen through one slit of the wall and through the other.
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Block(new Vector3(s * .6f, -.2f, .0f), new Vector3(1.02f, .52f, .012f), Lime, rough: .002f);
            for (int i = 0; i < 5; i++)
            {
                float x = s * .6f + (i - 2) * .19f + (i == False_ ? s * .13f : 0f);
                Paint.Beam(new Vector3(x, -.15f, .012f), new Vector3(x + .01f * i, i == False_ ? .29f : .2f, .012f), i == False_ ? .05f : .035f, .012f, i == False_ ? Tar : Slate, Vector3.Right);
            }
        }
        Flush("AntlerLedge", 120f, false);
        // The trunks. Four are rooted, one stands on a hinge.
        for (int i = 0; i < 5; i++)
        {
            if (i == False_) continue;
            Paint.At = new Transform3D(new Basis(Vector3.Up, i * 1.1f), On(Trunks[i].X, Trunks[i].Y));
            Paint.Firm = true;
            PaleTrunk(i);
            Paint.Firm = false;
            int k = i;
            Put(new Knob { Name = $"Trunk{i + 1}", Late = true, Near = 1.6f, Star = null, Does = Lang.Key("Look at it"), Done = () => Tell(RealTree) }, new Transform3D(Basis.Identity, On(Trunks[k].X + .9f, Trunks[k].Y)));
        }
        Flush("PaleTrunks", 420f, false, "wood");
        var foot = On(Trunks[False_].X, Trunks[False_].Y);
        _screen = Put(new Node3D { Name = "FalseTrunk" }, new Transform3D(Basis.Identity, foot));
        _screen.AddChild(Thing("Trunk", () => { PaleTrunk(7); Paint.Shaft(Up(.05f), Up(.3f), .42f, .4f, Iron, 12); }, 420f));
        _screen.AddChild(Thing("Screen", () =>
        {
            // An arm with a hurdle of branches, across the old way down the hill.
            Paint.Beam(new Vector3(0, 1.7f, 0), new Vector3(0, 1.7f, 3.6f), .1f, .12f, Tar);
            Paint.Beam(new Vector3(0, .4f, 0), new Vector3(0, .4f, 3.6f), .1f, .12f, Tar);
            for (int i = 0; i < 12; i++) Paint.Shaft(new Vector3(.03f * (i % 2), .15f, .35f + i * .28f), new Vector3(.03f, 2.1f + .3f * (i * 5 % 3), .35f + i * .28f), .04f, .02f, Withy, 6);
            for (int i = 0; i < 16; i++) Paint.Clump(new Vector3(.05f, .6f + 1.6f * ((i * 7) % 5) / 5f, .4f + i * .2f), .36f, Leaf * Paint.Range(.8f, 1.2f), 6);
        }, 260f));
        var body = new StaticBody3D { CollisionLayer = Combat.Layers.World, CollisionMask = 0 };
        body.AddToGroup("noclimb");
        _screen.AddChild(body);
        VaultKit.Cylinder(body, .42f, 6f);
        VaultKit.Box(body, new Vector3(.3f, 2.2f, 3.4f), new Vector3(0, 1.1f, 2f));
        // The wire from its bolt up to the tower.
        Paint.At = Transform3D.Identity;
        Paint.Shaft(foot + new Vector3(.3f, .9f, 0), at * new Vector3(0, .5f, -.3f), .012f, .012f, Tar, 4);
        Flush("BoltWire", 200f);

        _antler = Put(new Node3D { Name = "Antler" }, at * Shift(0, 1.35f, -.12f));
        _antler.AddChild(Thing("Horn", () =>
        {
            // The long tine points along -Z, away from whoever stands here.
            Paint.Shaft(Up(-.5f), Up(.02f), .03f, .04f, Bronze, 7);
            Paint.Shaft(new Vector3(0, 0, .3f), new Vector3(0, .05f, -.55f), .045f, .014f, Bone, 7);
            foreach (int s in new[] { -1, 1 }) { Paint.Shaft(new Vector3(0, .01f, .1f), new Vector3(s * .22f, .2f, -.06f), .03f, .01f, Bone, 6); Paint.Shaft(new Vector3(0, .02f, -.15f), new Vector3(s * .16f, .19f, -.3f), .024f, .008f, Bone, 6); }
        }));
        var turn = new Handle { Name = "AntlerCrank", Does = Lang.Key("Turn the antler"), When = () => !Did(id), Near = 1.6f };
        turn.Turned += () =>
        {
            _tine = (_tine + 1) % 5;
            if (_tine != False_) return;
            Sfx.Play("stone_lock", _screen.Position + Up(1f), 2f, 1.3f);
            Tell(AntlerSet);
        };
        Put(turn, at * Shift(1.75f, 0, .35f));
        Look("TowerLook", at * Shift(-.3f, 0, .95f), TowerLook, 1.5f);
        Put(new Knob { Name = "TrunkArm", Near = 1.9f, Does = Lang.Key("Swing the arm"), When = () => !Did(id), Star = Up(1.2f), Done = SwingArm }, new Transform3D(Basis.Identity, On(foot.X + 1.1f, foot.Z - .2f)));
        PostAt(id, at * new Transform3D(new Basis(Vector3.Up, .5f), new Vector3(-1.75f, 0, .4f)), "trunks", "fence");
        if (done) (_tine, _screen.Rotation) = (False_, new Vector3(0, 1.75f, 0));
        PoseAntler(1f);
    }

    private void PaleTrunk(int seed)
    {
        float lean = .12f * Sin(seed * 2.1f);
        Vector3 a = new(lean, 3.2f, .1f), b = new(lean * 2.4f, 6.2f + .3f * Sin(seed * 1.7f), -.15f);
        Paint.Shaft(Up(-.6f), a, .27f, .2f, Birch, 9);
        Paint.Shaft(a, b, .2f, .09f, Birch, 8);
        for (int i = 0; i < 9; i++) { float y = .7f + i * .6f, t = seed + i * 2.3f; Paint.Block(new Vector3(lean * y / 3.2f, y, 0) + Radial(t) * .2f, new Vector3(.18f, .05f, .1f), Tar, -t, rough: .004f); }
        foreach (var (y, t, far) in new[] { (3.9f, seed * 1.3f, 1.3f), (4.8f, seed * 1.3f + 2.4f, 1f), (5.4f, seed * 1.3f + 4.4f, .7f) }) Paint.Shaft(a.Lerp(b, (y - 3.2f) / 3f), a.Lerp(b, (y - 3.2f) / 3f) + Radial(t) * far + Up(far * .7f), .07f, .015f, Birch * .95f, 6);
    }

    private void PoseAntler(float ease)
    {
        var target = Trunks[_tine];
        var here = _antler.Position;
        var way = new Vector3(target.X - here.X, 0, target.Y - here.Z);
        float goal = Atan2(-way.X, -way.Z);
        _antler.Basis = new Basis(Vector3.Up, LerpAngle(_antler.Basis.GetEuler().Y, goal, ease));
    }

    private void SwingArm()
    {
        if (_tine != False_)
        {
            Sfx.Play("coffer_locked", _screen.Position + Up(1f), -4f, .8f);
            Tell(ArmBolted);
            return;
        }
        Sfx.Play("gate_open", _screen.Position + Up(1f), -2f, .8f);
        CreateTween().TweenProperty(_screen, "rotation:y", 1.75f, 1.6f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
        Solve("trail_e2", _screen.Position + Up(1.6f), ScreenOpen);
        OutfitFence();
    }

    // ---- E3: a reply too small for the bell --------------------------------------------------------------------------
    private Transform3D _answerAt;
    private readonly Node3D[] _flaps = new Node3D[2];
    private readonly Node3D[,] _asked = new Node3D[3, 3], _said = new Node3D[3, 3];
    private readonly float[] _flapUp = new float[2];
    private readonly System.Collections.Generic.List<int> _reply = new();
    private Node3D _reeds;
    private bool _awake;
    private float _ask = -1f, _wrong;
    private int _heardOf;
    /// <summary>0 is the small voice, 1 the big one, 2 both.</summary>
    private static readonly int[] Question = { 1, 0, 2 }, Answer = { 0, 1, 2 };

    private void ReplyToTheBell()
    {
        const string id = "trail_e3";
        bool done = Did(id);
        // North of the vault, beside the way one has to run when the bell opens it. It hangs in the north-east, in plain sight.
        var at = _answerAt = Facing(768.5f, 328.5f, 0f);
        Paint.At = at;
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * 1.85f, -.5f, -.1f), new Vector3(.4f, 3.8f, .5f), Grey, taper: .06f, rough: .03f);
        Paint.Block(new Vector3(0, -.4f, -.12f), new Vector3(3.4f, 3.4f, .22f), Slate, rough: .012f);
        Paint.Block(new Vector3(0, 3f, -.1f), new Vector3(4.4f, .3f, .62f), Grey, rough: .03f);
        Paint.Firm = false;
        // The pictures hang above the levers.
        var face = at * Shift(0, .52f, 0);
        Paint.At = face;
        foreach (var (x, r) in new[] { (-.82f, .46f), (.82f, .28f) }) { Paint.Ring3(new Vector3(x, 1.75f, .02f), Vector3.Back, r + .03f, .045f, Bronze, 22); Paint.Shaft(new Vector3(x, 1.75f, -.02f), new Vector3(x, 1.75f, .005f), r, r, Paint("0e1114"), 18); }
        // Two rows with three windows each: what was asked, and what is answered.
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < 3; i++) Paint.Block(new Vector3(-.5f + i * .5f, .82f - row * .44f, .0f), new Vector3(.42f, .38f, .02f), row == 0 ? Tar : Iron, rough: .002f);
        Paint.Block(new Vector3(1.18f, .4f, .0f), new Vector3(.76f, .72f, .025f), Lime, rough: .002f);
        Signs.Draw(Paint, "family", new Vector3(1.18f, .76f, .02f), .62f, Coat, Bone * .7f);
        Paint.Beam(new Vector3(1.4f, .47f, .025f), new Vector3(.92f, .47f, .025f), .03f, .01f, Red, Vector3.Up);
        Paint.Tri(new Vector3(.84f, .47f, .03f), new Vector3(.95f, .53f, .03f), new Vector3(.95f, .41f, .03f), Red);
        Flush("AnsweringWall", 180f, false);
        for (int i = 0; i < 2; i++)
        {
            float r = i == 0 ? .28f : .46f;
            _flaps[i] = Put(new Node3D { Name = i == 0 ? "SmallFlap" : "BigFlap" }, face * Shift(i == 0 ? .82f : -.82f, 1.75f + r, .05f));
            _flaps[i].AddChild(Thing("Leather", () => { Paint.Shaft(new Vector3(0, -r, 0), new Vector3(0, -r, .035f), r * .96f, r * .92f, Paint("7a4a30"), 18); for (int k = 0; k < 10; k++) Paint.Shaft(new Vector3(Cos(k * Tau / 10f) * r * .82f, -r + Sin(k * Tau / 10f) * r * .82f, .03f), new Vector3(Cos(k * Tau / 10f) * r * .82f, -r + Sin(k * Tau / 10f) * r * .82f, .05f), .018f, .014f, Gold, 6); }));
        }
        _reeds = Put(Thing("Reeds", () =>
        {
            foreach (var (x, k) in new[] { (-.82f, 1f), (.82f, .6f) }) for (int i = -1; i <= 1; i++) Paint.Shaft(new Vector3(x + i * .1f * k, 1.75f, 0), new Vector3(x + i * .13f * k, 1.75f - .1f * k, .14f * k + .02f), .04f * k, .055f * k, Lime, 7);
        }), face);
        for (int i = 0; i < 3; i++)
            for (int v = 0; v < 3; v++)
            {
                string sign = v switch { 0 => "calf", 1 => "doe", _ => "family" };
                _asked[i, v] = Put(Thing("Asked", () => Signs.Draw(Paint, sign, Vector3.Zero, .36f, Lime, Gold)), face * Shift(-.5f + i * .5f, 1.01f, .02f));
                _said[i, v] = Put(Thing("Said", () => Signs.Draw(Paint, sign, Vector3.Zero, .36f, Gold, Bone)), face * Shift(-.5f + i * .5f, .57f, .02f));
            }
        for (int i = 0; i < 3; i++)
        {
            int v = i;
            var spot = at * new Vector3(v switch { 0 => 1.15f, 1 => -1.15f, _ => 0f }, 0, .75f);
            var lever = LeverAt($"Voice{i + 1}", new Transform3D(at.Basis, On(spot.X, spot.Z)), v switch { 0 => Lang.Key("Sound the small call"), 1 => Lang.Key("Sound the big call"), _ => Lang.Key("Sound both calls") }, () => Say(v), () => !Did(id) && !Asking && _wrong <= 0f);
            lever.Near = 1.2f;
        }
        Put(new Knob { Name = "WallLook", Late = true, Star = null, Near = 2f, Does = Lang.Key("Look at it"), Done = () => Tell(!Did("trail_e1") ? WallMute : _awake ? WallAsks : WallSleeps) }, at * Shift(0, 0, 2.2f));
        var rack = at * new Vector3(-3f, 0, .6f);
        Put(new ArrowRack { Fills = 30 }, new Transform3D(at.Basis, On(rack.X, rack.Z)));
        Post(id, 772f, 329.6f, 0f, "fence");
        if (GetNodeOrNull<Chime>("../MillWater/EchoBell") is { } bell) bell.Struck += BellAsks;
        if (done) { _awake = true; foreach (int v in Answer) _reply.Add(v); }
        PoseWall(1f);
    }

    private bool Asking => _heardOf < 3 && _ask > -1f;

    private void BellAsks()
    {
        if (Did("trail_e3") || !Did("trail_e1") || !Close(_answerAt.Origin, 80f)) return;
        (_ask, _heardOf) = (-.9f, 0);
        _reply.Clear();
    }

    private void Voice(int v)
    {
        if (v != 1) { _flapUp[0] = 1f; Sfx.Play("deer_call", _flaps[0].GlobalPosition, -2f, 1.7f); }
        if (v != 0) { _flapUp[1] = 1f; Sfx.Play("deer_call", _flaps[1].GlobalPosition, 0f, .8f); }
    }

    private void Say(int v)
    {
        if (!Did("trail_e1")) { Sfx.Play("vault_air", _answerAt.Origin + Up(1.6f), -14f, 1.6f); Tell(WallMute); return; }
        Voice(v);
        if (!_awake) { Tell(WallSleeps); return; }
        _reply.Add(v);
        if (_reply.Count < 3) return;
        if (_reply.SequenceEqual(Answer))
        {
            Solve("trail_e3", _answerAt * new Vector3(0, 1.8f, .4f), Did("trail_e5") ? AlreadyOpen : WallYes);
            OutfitFence();
        }
        else _wrong = 1.1f;
    }

    private void PoseWall(float ease)
    {
        for (int i = 0; i < 2; i++) _flaps[i].Rotation = new Vector3(Lerp(_flaps[i].Rotation.X, _flapUp[i] > .25f ? -1.5f : 0f, ease), 0, 0);
        _reeds.Visible = Did("trail_e1");
        for (int i = 0; i < 3; i++)
            for (int v = 0; v < 3; v++)
            {
                _asked[i, v].Visible = Question[i] == v && (_awake || i < _heardOf);
                _said[i, v].Visible = i < _reply.Count && _reply[i] == v;
            }
    }

    private void TickWall(float dt)
    {
        for (int i = 0; i < 2; i++) _flapUp[i] = MoveToward(_flapUp[i], 0f, dt * 1.5f);
        if (Asking)
        {
            // The question, one voice after the other. The first comes when the bell has rung out a little.
            if ((_ask += dt) >= 0f)
            {
                Voice(Question[_heardOf++]);
                _ask = _heardOf < 3 ? -.95f : -1f;
                if (_heardOf == 3) { _awake = true; Tell(WallAsks); }
            }
        }
        if (_wrong > 0f && (_wrong -= dt) <= 0f)
        {
            _reply.Clear();
            Sfx.Play("stone_return", _answerAt.Origin + Up(.6f), -6f, 1.5f);
            Tell(WallNo);
        }
        PoseWall(1f - Exp(-14f * dt));
    }

    protected override void Heard(string id)
    {
        if (id is "trail_e1" or "trail_e2" or "trail_e3" or "trail_e4" or "trail_e5") OutfitFence();
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta, ease = 1f - Exp(-8f * dt);
        if (Hero is not { } hero) return;
        var here = hero.GlobalPosition;
        if (here.DistanceTo(_castAt.Origin) < 40f && !Did("trail_e1"))
        {
            _agree = _casts.Held < 0 && _casts.Holds.SequenceEqual(RightCasts) ? _agree + dt : 0f;
            if (_agree > .6f)
            {
                Sfx.Play("gate_open", _hatch.GlobalPosition, -6f, 1.4f);
                CreateTween().TweenProperty(_hatch, "rotation:y", _hatch.Rotation.Y - 1.9f, .8f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
                Solve("trail_e1", _castAt * new Vector3(0, 1.4f, .4f), CastsFit);
            }
        }
        if (here.DistanceTo(_ledgeAt.Origin) < 40f) PoseAntler(ease);
        if (here.DistanceTo(_answerAt.Origin) < 90f) TickWall(dt);
        TickHunters(dt, here);
        if (here.DistanceTo(_knotsAt) < 60f) PoseRings(ease);
        TickFence(dt, here);
    }
}
