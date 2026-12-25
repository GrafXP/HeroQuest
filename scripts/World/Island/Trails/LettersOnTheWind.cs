using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Lighthouse;
using HeroQuest.Player;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>
/// Trail B. The monks sent their letters by kite. A viewfinder at the west lookout, a vane on the skerry or the shadows at
/// the lamp shrine, a toy glider at the launch terrace or the foot of the old crane: together they make the mail line of
/// the forecourt work again.
/// </summary>
public partial class LettersOnTheWind : Trail
{
    // [texts]
    private const string Title = "Letters on the Wind";
    private const string FinderLook = "A frame with three rings. Beside each of them a picture is stitched into the threads: a tower, a lamp, a bell. All three stand on their heads.";
    private const string PinStuck = "The pin does not move. Half a feather is carved into the frame, the other half into the rail, and they do not meet.";
    private const string PinOut = "The feather is whole, and the pin comes out. A reel falls into your hand. On its drum somebody has drawn a rock in the sea, and two lamps on a wall.";
    private const string VaneLook = "Seven notches around the foot of the vane, for seven stones. Six of the stones are there. The birds all look the same way.";
    private const string VaneSpring = "The vane springs back. The wind does not catch in it.";
    private const string VaneSet = "The fork stands in the gap, and the wind goes through it. High up in the plume a strip of cloth begins to flutter.";
    private const string TailCaught = "The cloth comes away in your hand, and far over your head a striped line runs out towards the monastery.";
    private const string DarkWall = "A white wall that faces the cliff. The dark outlines on it are waiting for a light. Up there hang two cold lamps.";
    private const string ShadowLook = "Two lamps, and one bird with two heads and three wings. Something in front of the lamps throws these shadows.";
    private const string RingStuck = "The ring does not give. The wing above it points somewhere else.";
    private const string RingOut = "The ring gives way. A striped line runs out of the wall, over the edge of the shrine and up to the monastery.";
    // [/texts]

    protected override string Name_ => Title;
    protected override string[] Steps => new[] { "trail_b1", "trail_b2", "trail_b3", "trail_b4", "trail_b5", "trail_b6" };
    protected override string Emblem => "feather";

    protected override void Raise()
    {
        ReadingUpsideDown();
        MissingStone();
        OneShadow();
        LetterThatCameBack();
        FalseBottom();
        BagWithNoAddress();
    }

    // ---- B1: the viewfinder at the west lookout -----------------------------------------------------------------
    private Transform3D _finderAt;
    private Node3D _slide, _cloth, _pin;
    private int _notch = 1;
    private bool _upright;
    private const int RightNotch = 3;
    private static float NotchAt(int k) => -.84f + .42f * k;
    /// <summary>What the three rings look for, seen from the middle of the frame, when it hangs the right way up.</summary>
    private static readonly (string Sign, float X, float Y)[] Rings = { ("spire", -.4f, .14f), ("lamp", .02f, -.13f), ("bell", .4f, .2f) };

    private void ReadingUpsideDown()
    {
        const string id = "trail_b1";
        var at = _finderAt = Facing(201.7f, 599.3f, 90f);
        Paint.At = at;
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * 1.5f, -.6f, 0), new Vector3(.22f, 2.5f, .26f), Tar, rough: .008f);
        Paint.Block(new Vector3(0, .42f, 0), new Vector3(3.2f, .12f, .34f), Pine, rough: .005f);
        Paint.Block(new Vector3(0, .54f, -.08f), new Vector3(2.8f, 1.12f, .07f), Paint("37424d"), rough: .004f);
        Paint.Firm = false;
        Paint.Beam(new Vector3(-1.6f, 1.8f, .02f), new Vector3(1.6f, 1.8f, .02f), .12f, .1f, Pine);
        // The coast as one sees it from here, carved into the board: the sea, the needle with the tower, the lamp, the bell.
        Vector3 On_(float x, float y, float z = 0f) => new(x, 1.1f + y, -.04f + z);
        float[] ridge = { -1.38f, .12f, -1.1f, .02f, -.86f, -.2f, -.3f, -.24f, .2f, -.22f, .52f, -.02f, .9f, -.04f, 1.12f, .16f, 1.38f, .3f };
        for (int i = 0; i + 3 < ridge.Length; i += 2)
            Paint.Face(On_(ridge[i], ridge[i + 1]), On_(ridge[i + 2], ridge[i + 3]), On_(ridge[i], -.5f), Vector3.Forward * 9f, Paint("55636c"));
        for (int i = 0; i + 3 < ridge.Length; i += 2)
            Paint.Face(On_(ridge[i + 2], ridge[i + 3]), On_(ridge[i + 2], -.5f), On_(ridge[i], -.5f), Vector3.Forward * 9f, Paint("55636c"));
        for (int i = 0; i < 9; i++) Paint.Beam(On_(-1.3f + i * .3f, -.42f + .02f * Sin(i * 2f), .01f), On_(-1.1f + i * .3f, -.42f + .02f * Sin(i * 2f + 1), .01f), .018f, .012f, Teal, Vector3.Up);
        float middle = NotchAt(RightNotch);
        foreach (var (sign, x, y) in Rings) Signs.Draw(Paint, sign, On_(middle + x, y, .012f), .24f, Gold, Bronze);
        // Others of the same kind, where no frame fits them all.
        foreach (var (sign, x, y) in new[] { ("bell", -.78f, .16f), ("lamp", -.42f, .1f), ("spire", -1.18f, -.12f), ("lamp", 1.22f, -.2f) }) Signs.Draw(Paint, sign, On_(x, y, .012f), .24f, Lime * .9f, Bronze);
        // Five notches, and half a feather at one of them.
        for (int i = 0; i < 5; i++) Paint.Block(new Vector3(NotchAt(i), .53f, .13f), new Vector3(.05f, .04f, .07f), i == RightNotch ? Gold : Iron, rough: .001f);
        Half(new Vector3(middle, .47f, .18f), true);
        Flush("Viewfinder", 120f);

        var frame = Put(new Node3D { Name = "FinderFrame" }, at);
        frame.AddChild(_slide = new Node3D { Name = "Slide" });
        _slide.AddChild(Thing("Yoke", () =>
        {
            foreach (int s in new[] { -1, 1 })
            {
                Paint.Beam(new Vector3(s * .68f, .56f, .12f), new Vector3(s * .68f, 1.86f, .12f), .06f, .06f, Iron, Vector3.Right);
                Paint.Shaft(new Vector3(s * .68f, 1.1f, .12f), new Vector3(s * .56f, 1.1f, .12f), .04f, .04f, Bronze, 7);
            }
            Paint.Beam(new Vector3(-.68f, .58f, .12f), new Vector3(.68f, .58f, .12f), .07f, .06f, Iron);
            Half(new Vector3(0, .62f, .16f), false);
        }));
        _slide.AddChild(_cloth = new Node3D { Name = "Cloth", Position = new Vector3(0, 1.1f, .1f) });
        _cloth.AddChild(Thing("Frame", () =>
        {
            foreach (int s in new[] { -1, 1 })
            {
                Paint.Beam(new Vector3(-.58f, s * .42f, 0), new Vector3(.58f, s * .42f, 0), .06f, .05f, Pine, Vector3.Up);
                Paint.Beam(new Vector3(s * .56f, -.42f, 0), new Vector3(s * .56f, .42f, 0), .06f, .05f, Pine, Vector3.Right);
            }
            foreach (var (sign, x, y) in Rings)
            {
                Paint.Ring3(new Vector3(x, y, 0), Vector3.Back, .16f, .014f, Red, 18);
                // Threads from the ring to the frame.
                foreach (var d in new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) })
                {
                    var n = d.Normalized();
                    float far = Min(((d.X > 0 ? .56f : -.56f) - x) / n.X, ((d.Y > 0 ? .42f : -.42f) - y) / n.Y);
                    if (far > .17f) Paint.Shaft(new Vector3(x, y, 0) + new Vector3(n.X, n.Y, 0) * .16f, new Vector3(x, y, 0) + new Vector3(n.X, n.Y, 0) * far, .006f, .006f, Lime, 4);
                }
                // Its picture on a patch of cloth beside it.
                float side = y > 0 ? -.29f : .3f;
                Paint.Block(new Vector3(x, y + side - .1f, 0), new Vector3(.2f, .2f, .012f), Lime, rough: .002f);
                Signs.Draw(Paint, sign, new Vector3(x, y + side, .008f), .17f, Red, Tar);
                Paint.At = new Transform3D(new Basis(Vector3.Up, Pi), Vector3.Zero);
                Signs.Draw(Paint, sign, new Vector3(-x, y + side, .008f), .17f, Red, Tar, true);
                Paint.At = Transform3D.Identity;
            }
        }));
        _pin = Put(Thing("Pin", () =>
        {
            Paint.Shaft(Vector3.Zero, new Vector3(-.3f, 0, 0), .025f, .025f, Bronze, 7);
            Paint.Ring3(new Vector3(-.36f, 0, 0), Vector3.Back, .07f, .016f, Gold, 12);
        }), at * Shift(-1.42f, .7f, .2f));
        Use("FinderFlip", at * Shift(1.4f, 0, .7f), Lang.Key("Turn the frame over"), () => { _upright = !_upright; Sfx.Play("glass_unfold", at * Up(1f), -8f, 1.4f); }, () => !Did(id), 1.2f).Star = new Vector3(-.2f, 1.98f, -.55f);
        Use("FinderSlide", at * Shift(.1f, 0, .75f), Lang.Key("Push the frame along"), () => { _notch = (_notch + 1) % 5; Sfx.Play("stone_slide", at * Up(1f), -12f, 1.8f); }, () => !Did(id), 1.2f).Star = new Vector3(0, 1.98f, -.6f);
        Use("FinderPin", at * Shift(-1.2f, 0, .75f), Lang.Key("Pull the pin"), PullPin, () => !Did(id), 1.25f).Star = new Vector3(-.5f, 1.05f, -.5f);
        // The slope leaves no room in front of the frame that is not in reach of a lever. So the words come first, and later they
        // can still be read from its left end. They do not reach as far as the coffer behind it.
        Look("FinderLook", at * Shift(-.6f, 0, 1.1f), FinderLook, 2.3f).First = true;
        Post(id, 201.4f, 596.2f, 70f, "skerry", "lamp");
        if (Did(id)) (_notch, _upright) = (RightNotch, true);
        _pin.Visible = !Did(id);
        // A pennant where the path over the ridge begins.
        PoseFinder(1f);
        Pennants();
    }

    /// <summary>One half of the feather that marks this trail, cut along its quill.</summary>
    private void Half(Vector3 at, bool lower)
    {
        int s = lower ? -1 : 1;
        Paint.Beam(at + new Vector3(-.12f, 0, 0), at + new Vector3(.13f, 0, 0), .014f, .012f, Bone, Vector3.Up);
        for (int i = 0; i < 6; i++)
        {
            float x = -.08f + i * .036f, w = .075f * Sin(Pi * (.2f + .7f * i / 5f));
            Paint.Beam(at + new Vector3(x, 0, 0), at + new Vector3(x + .03f, s * w, 0), .02f, .01f, i % 2 == 0 ? Bone : Red, Vector3.Right);
        }
    }

    private void PullPin()
    {
        if (!_upright || _notch != RightNotch)
        {
            Sfx.Play("coffer_locked", _pin.GlobalPosition, -6f, 1.2f);
            Tell(PinStuck);
            return;
        }
        Sfx.Play("glass_unfold", _pin.GlobalPosition, -2f, 1.2f);
        var tween = CreateTween();
        tween.TweenProperty(_pin, "position", _pin.Position + _finderAt.Basis * new Vector3(-.5f, 0, .1f), .35f);
        tween.TweenCallback(Callable.From(() => { _pin.Visible = false; }));
        Solve("trail_b1", _finderAt * new Vector3(NotchAt(RightNotch), 1.1f, .3f), PinOut);
    }

    private void PoseFinder(float ease)
    {
        _slide.Position = new Vector3(Lerp(_slide.Position.X, NotchAt(_notch), ease), 0, 0);
        _cloth.Rotation = new Vector3(Lerp(_cloth.Rotation.X, _upright ? 0f : Pi, ease), 0, 0);
    }

    private Node3D _pennants;
    /// <summary>Small flags show the wind at the head of the bridge, once somebody knows how to read them.</summary>
    private void Pennants()
    {
        _pennants = Put(Thing("RidgePennants", () =>
        {
            foreach (var (x, z) in new[] { (202.6f, 588.6f), (209.4f, 556.4f) })
            {
                var p = On(x, z);
                Paint.Shaft(p - Up(.4f), p + Up(3.4f), .06f, .04f, Tar, 6);
                Paint.Tri(p + Up(3.3f), p + Up(2.95f), p + new Vector3(-1.1f, 3.1f, -.35f), Teal, .5f);
                Paint.Tri(p + Up(2.9f), p + Up(2.62f), p + new Vector3(-.8f, 2.72f, -.25f), Gold, .5f);
            }
        }, 260f), Transform3D.Identity);
        _pennants.Visible = Did("trail_b1");
    }

    // ---- B2: the skerry --------------------------------------------------------------------------------------------
    private Transform3D _skerry;
    private Node3D _vane, _tail;
    private int _aim, _misses;
    private bool _pinned;
    private float _flutter;
    private const int Gap = 3;
    /// <summary>Where the seven stones stand around the middle of the skerry. See HighCliffs.Skerry.</summary>
    private static float StoneAt(int i) => i * Tau / 7f + .3f;

    private void MissingStone()
    {
        const string id = "trail_b2";
        var top = On(112f, 706f);
        var at = _skerry = new Transform3D(Basis.Identity, top);
        Paint.At = at;
        Paint.Firm = true;
        Paint.Shaft(Up(-.3f), Up(.2f), .36f, .3f, Slate, 14);
        Paint.Shaft(Up(.2f), Up(1.2f), .1f, .08f, Bronze, 9);
        Paint.Firm = false;
        for (int i = 0; i < 7; i++)
        {
            // A notch for every stone, and the socket in which one is missing.
            var d = Radial(StoneAt(i));
            Paint.Shaft(d * .3f + Up(.2f), d * .3f + Up(.26f), .035f, .03f, i == Gap ? Tar : Gold, 7);
        }
        var socket = Radial(StoneAt(Gap)) * 5.3f;
        Paint.At = at * new Transform3D(new Basis(Vector3.Up, -StoneAt(Gap)), socket);
        Paint.Block(Up(-.22f), new Vector3(1.2f, .26f, 1.6f), Slate * .7f, rough: .02f);
        Paint.Block(Up(.0f), new Vector3(.8f, .05f, 1.15f), Paint("1c2228"), rough: .004f);
        // Three carved birds on poles. All of them look into the gap.
        foreach (int i in new[] { 0, 1, 5 })
        {
            var p = Radial(StoneAt(i) + .45f) * 4.6f;
            var look = (socket - p) with { Y = 0f };
            Paint.At = at * new Transform3D(new Basis(Vector3.Up, Atan2(look.X, look.Z)), p);
            Paint.Firm = true;
            Paint.Shaft(Up(-.3f), Up(1.3f), .08f, .06f, Tar, 7);
            Paint.Firm = false;
            Paint.Boulder(new Vector3(0, 1.45f, 0), .2f, Bone, .85f, 0f, 3, 8);
            Paint.Boulder(new Vector3(0, 1.66f, .17f), .1f, Bone, .95f, 0f, 3, 7);
            Paint.Shaft(new Vector3(0, 1.65f, .25f), new Vector3(0, 1.62f, .4f), .03f, .008f, Gold, 5);
            Paint.Face(new Vector3(0, 1.5f, -.12f), new Vector3(-.1f, 1.45f, -.42f), new Vector3(.1f, 1.45f, -.42f), Up(-1f), Slate);
        }
        Flush("SeventhStone", 200f);

        _vane = Put(new Node3D { Name = "SeventhVane" }, at * Shift(0, 1.2f, 0));
        _vane.AddChild(Thing("Vane", () =>
        {
            // The arm points along +X and ends in a fork as wide as the gap looks from here.
            Paint.Shaft(new Vector3(-.5f, .06f, 0), new Vector3(.7f, .06f, 0), .035f, .03f, Bronze, 7);
            foreach (int s in new[] { -1, 1 })
            {
                Paint.Shaft(new Vector3(.68f, .06f, 0), new Vector3(.86f, .1f, s * .17f), .03f, .028f, Bronze, 6);
                Paint.Shaft(new Vector3(.86f, .1f, s * .17f), new Vector3(.92f, .55f, s * .19f), .028f, .012f, Gold, 6);
            }
            Paint.Quad(new Vector3(-.5f, .32f, 0), new Vector3(-.95f, .4f, 0), new Vector3(-.95f, -.22f, 0), new Vector3(-.5f, -.14f, 0), Red);
            Paint.Shaft(Up(-.08f), Up(.16f), .09f, .07f, Gold, 9);
        }, 160f));
        var crank = new Handle { Name = "VaneCrank", Does = Lang.Key("Turn the vane"), Near = 1.4f, When = () => !_pinned && !Did(id) };
        crank.Turned += () => { _aim = (_aim + 1) % 7; if (_aim == Gap) Sfx.Play("stone_lock", _vane.GlobalPosition, -8f, 1.6f); };
        var spot = at * new Vector3(.2f, 0, 2.1f);
        Put(crank, new Transform3D(Basis.Identity, On(spot.X, spot.Z)));
        spot = at * new Vector3(.2f, 0, -2.1f);
        LeverAt("VanePin", new Transform3D(new Basis(Vector3.Up, Pi), On(spot.X, spot.Z)), Lang.Key("Fix the vane"), PinVane, () => !_pinned && !Did(id)).Near = 1.4f;
        Put(new Sight { Name = "VaneLook", Words = VaneLook, Near = 1.5f }, at * Shift(0, 0, .8f));
        // The strip of cloth in the plume. It floats where somebody who rides the wind comes by.
        _tail = Put(new Node3D { Name = "ClothTail" }, at * Shift(-2.6f, 9f, 0));
        for (int i = 0; i < 7; i++)
        {
            int k = i;
            _tail.AddChild(Thing("Strip", () => Paint.Quad(new Vector3(-.16f, 0, 0), new Vector3(.16f, 0, 0), new Vector3(.15f - k * .008f, -.52f, 0), new Vector3(-.15f + k * .008f, -.52f, 0), k % 2 == 0 ? Red : Chalk, .2f), 200f));
        }
        _pinned = Did(id);
        if (_pinned) _aim = Gap;
        _tail.Visible = false;
        Post(id, 114.8f, 710.2f, 160f, "yard");
        PoseVane(1f);
    }

    private void PinVane()
    {
        if (_aim != Gap)
        {
            Sfx.Play("vane_turn", _vane.GlobalPosition, -2f, 1.7f);
            _aim = (_aim + 6) % 7;
            Tell(VaneSpring);
            return;
        }
        _pinned = true;
        _tail.Visible = true;
        Sfx.Play("vent_wake", _vane.GlobalPosition, -3f, 1.2f);
        VaultKit.Shatter(this, _tail.GlobalPosition, new Color("ffd572"), 14, 3f, true);
        Tell(VaneSet);
    }

    private void PoseVane(float ease) =>
        _vane.Basis = new Basis(Vector3.Up, LerpAngle(_vane.Basis.GetEuler().Y, -StoneAt(_aim), ease));

    private void TickTail(float dt)
    {
        if (!_tail.Visible) return;
        _flutter += dt;
        var at = Vector3.Zero;
        for (int i = 0; i < _tail.GetChildCount(); i++)
        {
            float lean = Sin(_flutter * 3.4f - i * .8f) * .5f, turn = Sin(_flutter * 1.3f - i * .3f) * .7f;
            var piece = _tail.GetChild<Node3D>(i);
            piece.Transform = new Transform3D(new Basis(Vector3.Up, turn) * new Basis(Vector3.Right, lean), at);
            at = piece.Transform * new Vector3(0, -.5f, 0);
        }
        if (Did("trail_b2")) { if (_flutter > 3f) _tail.Visible = false; else _tail.Position += Up(dt * 9f); return; }
        // After every miss it comes down a little.
        _tail.Position = _skerry * new Vector3(-2.6f, 9f - Min(_misses, 4) * 1.1f, 0);
        if (Hero is not { } hero) return;
        var d = hero.GlobalPosition + Up(1.6f) - (_tail.GlobalPosition - Up(1.6f));
        bool flying = hero.Current == PlayerController.State.Glide;
        if (flying && (d with { Y = 0f }).Length() < 1.9f && Abs(d.Y) < 2.4f)
        {
            _flutter = 0f;
            Sfx.Play("glass_unfold", _tail.GlobalPosition, 0f, .8f);
            Solve("trail_b2", _tail.GlobalPosition, TailCaught);
            return;
        }
        if (_rode && hero.IsOnFloor()) _misses++;
        _rode = flying && d.Y > -6f || _rode && !hero.IsOnFloor();
    }

    private bool _rode;

    // ---- B3: two lamps, one shadow ----------------------------------------------------------------------------------
    private Transform3D _wall;
    private Node3D _near, _far, _ring;
    private Feather _feather;
    private readonly WallLamp[] _lamps = new WallLamp[2];
    private int _nearTurn = 1, _farSlide;
    private bool _lit;
    private float _shade;
    private const int RightTurn = 4, RightSlide = 3;

    private void OneShadow()
    {
        const string id = "trail_b3";
        // The wall faces the cliff. Whoever reads it has the lamps in the back.
        var at = _wall = Facing(287.6f, 565.6f, -90f);
        float foot = -.6f;
        Paint.At = at;
        Paint.Firm = true;
        Masonry(new Vector3(-3.6f, foot, -.3f), new Vector3(3.6f, foot, -.3f), 4.7f, .5f, Grey);
        Paint.Block(new Vector3(0, foot + 4.6f, -.3f), new Vector3(7.5f, .22f, .8f), Slate, rough: .02f);
        Paint.Block(new Vector3(0, .25f, .0f), new Vector3(6.6f, 3.6f, .08f), Flour, rough: .006f);
        Paint.Firm = false;
        // The outlines somebody has scratched into it, for the days on which the lamps are too weak.
        Bird(new Vector3(0, 2.55f, .055f), 3, 0f, Paint("cfc4a8"), .02f);
        foreach (float x in new[] { -2.9f, 2.9f }) Paint.Block(new Vector3(x, .2f, .1f), new Vector3(.5f, .5f, .4f), Slate, rough: .02f);
        // The floor under it, with a ring where the last wing points to.
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -.55f, 1.1f), new Vector3(3f, .62f, 1.9f), Slate, rough: .012f);
        Paint.Firm = false;
        Paint.Block(new Vector3(0, .05f, .55f), new Vector3(.12f, .03f, .7f), Bronze, rough: .002f);
        Paint.Ring(new Vector3(0, .085f, 1.05f), .3f, .06f, Bronze, 20);
        Flush("ShadowWall", 160f);

        var black = new StandardMaterial3D { AlbedoColor = new Color(.05f, .07f, .12f, .55f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        MeshInstance3D Shadow(string name, int wings) { var mesh = Thing(name, () => Bird(Vector3.Zero, wings, 0f, Tar, .004f)); mesh.MaterialOverride = black; mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; return mesh; }
        var frame = Put(new Node3D { Name = "Shadows" }, at);
        frame.AddChild(_far = Shadow("FarShadow", 2));
        frame.AddChild(_near = Shadow("NearShadow", 1));

        var lamps = GetNodeOrNull<Node3D>("../HighCliffs");
        for (int i = 0; i < 2; i++) _lamps[i] = lamps?.GetNodeOrNull<WallLamp>($"Lamp{i + 1}");
        // The feather hangs on the cliff below the nearer lamp.
        float high = _wall.Origin.Y + 4.6f;
        float cliff = 286f;
        while (cliff > 262f && Land.HeightAt(cliff, 567.6f) < high) cliff -= .1f;
        var perch = new Vector3(cliff + 1.1f, high, 567.6f);
        Paint.At = Transform3D.Identity;
        Paint.Beam(perch + new Vector3(-1.8f, -.85f, 0), perch + new Vector3(.1f, -.85f, 0), .24f, .22f, Tar);
        Paint.Beam(perch + new Vector3(-1.5f, -1.7f, 0), perch + new Vector3(-.2f, -.95f, 0), .16f, .18f, Tar);
        Flush("FeatherBracket", 200f);
        _feather = Put(new Feather { Name = "MaskFeather", Size = 1.3f, When = () => _lit && !Did(id) }, new Transform3D(new Basis(Vector3.Up, Pi / 2f), perch));
        _feather.Struck += () => _nearTurn = (_nearTurn + 1) % 6;
        LeverAt("MaskLever", at * Turn(2.1f, -.0f, 1.9f, 0f), Lang.Key("Slide the far mask"), () => { _farSlide = (_farSlide + 1) % 5; Sfx.Play("glass_fold", at * Up(2f), -6f, 1f); }, () => _lit && !Did(id));
        _ring = Put(Thing("FloorRing", () => Paint.Ring3(new Vector3(0, .02f, .16f), Vector3.Up, .16f, .03f, Gold, 14)), at * Shift(0, .09f, .9f));
        Use("PullRing", at * Shift(0, .05f, 1.4f), Lang.Key("Pull the ring"), PullRing, () => !Did(id), 1.3f).Star = new Vector3(0, .6f, -.3f);
        Put(new Knob { Name = "WallLook", Late = true, Star = null, Near = 1.9f, Says = () => Lang.Key("Look at it"), Done = () => Tell(_lit ? ShadowLook : DarkWall) }, at * Shift(-1.6f, 0, 1.7f));
        var rack = at * new Vector3(-3.9f, 0, 2.2f);
        // The hill slopes, so the barrel stands on a round stone.
        var stone = On(rack.X, rack.Z);
        for (int i = 0; i < 8; i++) stone.Y = Max(stone.Y, On(stone.X + Cos(i * Pi / 4f) * .5f, stone.Z + Sin(i * Pi / 4f) * .5f).Y);
        Detail("RackStone", 160f, () => { Paint.At = Transform3D.Identity; Paint.Firm = true; Paint.Shaft(stone - Up(.6f), stone + Up(.02f), .7f, .6f, Paint("7d7a74"), 11); });
        Put(new ArrowRack { Fills = 30 }, new Transform3D(at.Basis, stone + Up(.02f)));
        Post(id, 283.8f, 560.8f, -110f, "yard");
        if (Did(id)) (_nearTurn, _farSlide) = (RightTurn, RightSlide);
        _shade = 0f;
        StripedLines();
        PoseShadows(1f);
    }

    /// <summary>The shadow of a bird: a round head and one, two or three wings. The first one hangs straight down.</summary>
    private void Bird(Vector3 at, int wings, float turn, Color col, float deep)
    {
        void Wing(float a, float far)
        {
            var d = new Vector3(Sin(a), -Cos(a), 0);
            var e = new Vector3(d.Y, -d.X, 0);
            var behind = Vector3.Forward * 9f;
            Vector3 P(float along, float aside) => at + d * along + e * aside + Vector3.Back * deep;
            var edge = new[] { P(.3f, -.12f), P(far * .5f, -.4f), P(far, -.16f), P(far * .96f, .04f), P(far * .82f, .12f), P(far * .7f, .22f), P(far * .5f, .24f), P(.3f, .13f) };
            for (int i = 1; i + 1 < edge.Length; i++) Paint.Face(edge[0], edge[i], edge[i + 1], behind, col);
        }
        Paint.Shaft(at, at + Vector3.Back * deep, .36f, .36f, col, 18);
        if (wings != 2) Wing(turn, 1.75f);
        if (wings >= 2) foreach (int s in new[] { -1, 1 }) Wing(turn + s * 1.95f, 2.1f);
    }

    private static float SlideAt(int k) => (k - RightSlide) * .62f;

    private void PoseShadows(float ease)
    {
        // The near mask turns about the head of its bird. The far one slides, and rises a little as it goes.
        float x = SlideAt(_farSlide);
        var goal = new Vector3(x, 2.55f + .12f * Abs(x), .084f);
        _far.Position = _far.Position.Lerp(goal, ease);
        _near.Transform = new Transform3D(new Basis(Vector3.Back, LerpAngle(_near.Basis.GetEuler().Z, (_nearTurn - RightTurn) * Pi / 3f, ease)), new Vector3(0, 2.55f, .092f));
        _shade = MoveToward(_shade, _lit ? 1f : 0f, ease >= 1f ? 1f : ease * .3f);
        foreach (var shadow in new[] { _far, _near })
        {
            shadow.Visible = _shade > .01f;
            ((MeshInstance3D)shadow).Transparency = 1f - _shade;
        }
    }

    private bool LampsLit => Any("two_lamps", "trail_b3") || _lamps[0] is { Lit: true } && _lamps[1] is { Lit: true };

    private void PullRing()
    {
        var spot = _ring.GlobalPosition;
        if (!_lit || _nearTurn != RightTurn || _farSlide != RightSlide)
        {
            Sfx.Play("coffer_locked", spot, -5f, .9f);
            Tell(_lit ? RingStuck : DarkWall);
            return;
        }
        var tween = CreateTween();
        tween.TweenProperty(_ring, "position", _ring.Position + _wall.Basis * new Vector3(0, .35f, .5f), .4f);
        tween.TweenProperty(_ring, "position", _ring.Position, .5f);
        Sfx.Play("drum_turn", spot, -2f, 1.2f);
        Solve("trail_b3", spot + Up(.6f), RingOut);
    }

    // ---- the striped line, as soon as one of the two spools has let it go -----------------------------------------------
    private Node3D _stripes;
    private void StripedLines()
    {
        _stripes = Put(new Node3D { Name = "StripedLine" }, Transform3D.Identity);
        RefreshLines();
    }

    private void RefreshLines()
    {
        foreach (var node in _stripes.GetChildren()) node.QueueFree();
        var end = new Vector3(260.6f, 58.6f, 651.6f);
        void Line(Vector3 from, Vector3 to, float sag)
        {
            _stripes.AddChild(Thing("Line", () =>
            {
                const int n = 46;
                Vector3 P(int i) { float t = i / (float)n; return from.Lerp(to, t) - Up(sag * 4f * t * (1f - t)); }
                for (int i = 0; i < n; i++) Paint.Shaft(P(i), P(i + 1), .03f, .03f, i % 2 == 0 ? Red : Chalk, 4);
            }, 300f));
        }
        if (Did("trail_b3")) Line(_wall * new Vector3(3.2f, 4.3f, -.3f), end, 3f);
        // From the skerry it runs up to the old crane, and from there over the plateau.
        if (Did("trail_b2")) Line(_skerry * Up(1.9f), new Vector3(207.8f, On(208f, 698.6f).Y + 5f, 712f), 7f);
    }

    protected override void Heard(string id)
    {
        if (id == "trail_b1") _pennants.Visible = true;
        if (id is "trail_b2" or "trail_b3") RefreshLines();
        FitOut();
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (Hero is not { } hero) return;
        var here = hero.GlobalPosition;
        if (here.DistanceTo(_finderAt.Origin) < 40f) PoseFinder(1f - Exp(-8f * dt));
        if (here.DistanceTo(_skerry.Origin) < 70f)
        {
            PoseVane(1f - Exp(-9f * dt));
            TickTail(dt);
        }
        if (here.DistanceTo(_wall.Origin) < 60f)
        {
            _lit = LampsLit;
            PoseShadows(1f - Exp(-7f * dt));
        }
        TickModel(dt);
        TickCrane(dt);
        TickKite(dt);
    }
}
