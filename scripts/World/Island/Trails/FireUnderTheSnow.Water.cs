using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Forge;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>
/// The cold half of trail F: a tube on the ledge under the summit, through which water runs uphill as long as nobody lets
/// air into it, three shutters on one cord above the icicles, and the pump in the foothills that wants both hot and cold.
/// </summary>
public partial class FireUnderTheSnow
{
    // [texts]
    private const string TubeLook = "A spring fills a basin, and a tube of glass leads out of it, up over a saddle and down on the other side. The water frozen in the old tube beside it stands higher than the basin. Three hooks hang from the tube, and its lower end is soft and bends upwards.";
    private const string NoBob = "Three hooks hang from the tube, and none of them holds anything.";
    private const string PumpLeaks = "The water climbs to the saddle, and runs out at the other end before the tube is full.";
    private const string PumpKinks = "The weight has pulled the saddle flat, and the tube is pinched. No water gets through.";
    private const string TubeFull = "The tube is full, all the way over the saddle, and not a bubble in it.";
    private const string TubeEmpty = "The tap turns, and nothing happens. There is only air in the tube.";
    private const string RunsBack = "The water stands still for a moment and runs back into the basin. The far end of the tube hangs higher than the water.";
    private const string WaterFalls = "The far end hangs lower than the basin, and the tube is full: the water climbs over the saddle all by itself, and does not stop any more. It runs down the mountain, towards the foothills in the south.";
    private const string ColdAgain = "This water too runs down to the foothills. The pump there has enough for two.";
    private const string ShutterLook = "Three brass mouths in the wind, one behind the other, and a shutter before each. One cord runs over four hooks. A clip on the wall can hold whatever the two outer shutters are doing.";
    private const string NoWeight = "Four hooks on a cord, and nothing heavy enough to pull at it.";
    private const string RowAdvice = "All three with one throw, or the ice closes again.";
    private const string MouthsSing = "The spear goes through all three, and they sing. Behind the last one the ice cracks, and water runs over the edge, down to the foothills in the south.";
    private const string PumpLook = "A pump, half buried. On its wheel three teeth are waiting, and each has a band with dots: one, three, two. A tooth only falls into its gap while the needle points at as many dots. Around the four the whole scale is black.";
    private const string NoSteam = "The valve is as cold as the snow. No steam comes from the old gallery.";
    private const string NoCold = "The tap is dry. No water comes down from the mountain.";
    private const string Vents = "The needle jumps past the three, and the cylinder lets everything go at once. It falls back to where the last tooth holds it.";
    private const string ToothNo = "The tooth meets metal and jumps out again, and the needle falls back to where the last one holds it.";
    private const string ToothIn = "The tooth falls into its gap. From here the needle does not go back any more.";
    private const string PumpRuns = "The third tooth falls in, and the wheel takes a turn by itself, and another one. The handrail grows warm, up to the hut and down to the river in the west, where a wire waits. On the lid two mittens hold hands.";
    // [/texts]

    // ---- F4: water that falls upwards ------------------------------------------------------------------------------------
    private Transform3D _siphonAt;
    private Swapper _bob;
    private MeshInstance3D[] _inTube;
    private Node3D _softEnd, _waterfall;
    private Cord _endTube, _endWater;
    private bool _tapOpen = true;
    private float _filled, _wants, _endLow, _saddleLow, _emptying;
    private static readonly Vector3[] TubeWay = { new(-1.35f, 1.25f, 0), new(-1.35f, 1.9f, 0), new(-1.05f, 2.35f, 0), new(-.55f, 2.62f, 0), new(-.05f, 2.45f, 0), new(.25f, 2.05f, 0), new(.4f, 1.65f, 0) };
    private int BobAt => _bob.Held >= 0 || !Did("trail_f3") ? -1 : Array.IndexOf(_bob.Holds, 0);

    private void UpwardWater()
    {
        const string id = "trail_f4";
        bool done = Did(id);
        // The rock shelf west of the great chimney, where the way from the lake comes in.
        var at = _siphonAt = Facing(634.3f, 111.7f, 0f);
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(new Vector3(-1.45f, -.4f, 0), new Vector3(.95f, 1.5f, .95f), Basalt, rough: .03f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(-1.45f + s * .43f, 1.1f, 0), new Vector3(.1f, .45f, .95f), Basalt * 1.15f, rough: .01f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(-1.45f, 1.1f, s * .43f), new Vector3(.95f, .45f, .1f), Basalt * 1.15f, rough: .01f);
        foreach (float x in new[] { -.75f, .85f }) Paint.Shaft(new Vector3(x, -.5f, -.35f), new Vector3(x, 3f, -.35f), .08f, .07f, Tar, 7);
        Paint.Firm = false;
        Paint.Beam(new Vector3(-.95f, 2.92f, -.35f), new Vector3(1.05f, 2.92f, -.35f), .11f, .11f, Tar);
        Paint.Block(new Vector3(-1.45f, 1.36f, 0), new Vector3(.78f, .06f, .78f), Water_, rough: .001f);
        Paint.Shaft(new Vector3(-1.75f, 1.75f, -.5f), new Vector3(-1.55f, 1.62f, -.1f), .06f, .06f, Copper, 7);
        Paint.Shaft(new Vector3(-1.54f, 1.6f, -.08f), new Vector3(-1.54f, 1.42f, -.08f), .03f, .035f, Water_, 6);
        // The old tube beside it, with the ice still in it: it stands higher than the basin.
        for (int i = 0; i + 1 < 6; i++) Paint.Shaft(TubeWay[i] + new Vector3(0, .02f, -.3f), TubeWay[i + 1] + new Vector3(0, .02f, -.3f), .05f, .05f, Ice, 7);
        // The gutter below the far end, out over the edge in the north.
        Paint.Block(new Vector3(.95f, .28f, -.7f), new Vector3(.42f, .07f, 2.7f), Pine, rough: .006f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(.95f + s * .2f, .33f, -.7f), new Vector3(.05f, .14f, 2.7f), Pine, rough: .004f);
        foreach (float z in new[] { .4f, -1.4f }) Paint.Shaft(new Vector3(.95f, -.5f, z), new Vector3(.95f, .28f, z), .06f, .05f, Tar, 6);
        for (int i = 0; i < 5; i++) Paint.Boulder(new Vector3(-2.3f + i * .3f, .02f, -1.1f - .1f * i), Paint.Range(.3f, .5f), Snow, .5f, 0f, 2, 7);
        // The hand pump at the foot of the basin.
        Paint.Shaft(new Vector3(-1.45f, .5f, .5f), new Vector3(-1.45f, 1.05f, .56f), .09f, .09f, Bronze, 9);
        Flush("Siphon", 160f, false);
        Put(Thing("Glass", () => { for (int i = 0; i + 1 < TubeWay.Length; i++) for (int s = -1; s <= 1; s += 2) Paint.Shaft(TubeWay[i] + new Vector3(0, 0, s * .055f), TubeWay[i + 1] + new Vector3(0, 0, s * .055f), .012f, .012f, Paint("dff0f2"), 4); for (int i = 1; i < TubeWay.Length; i++) Paint.Ring3(TubeWay[i], (TubeWay[i] - TubeWay[i - 1]).Normalized(), .07f, .012f, Bronze, 10); }), at);
        _inTube = Enumerable.Range(0, TubeWay.Length - 1).Select(i => Put(Thing("InTube", () => Paint.Shaft(TubeWay[i], TubeWay[i + 1], .045f, .045f, Water_, 7)), at)).ToArray();
        _endTube = Put(new Cord(Paint("dff0f2"), .055f), Transform3D.Identity);
        _endWater = Put(new Cord(Water_, .062f), Transform3D.Identity);
        _softEnd = Put(Thing("SoftEnd", () => Paint.Shaft(Up(.06f), Up(-.06f), .075f, .08f, Bronze, 10)), at);
        _waterfall = Put(Thing("SiphonFall", () => { Paint.Block(new Vector3(.95f, .36f, -.7f), new Vector3(.32f, .05f, 2.65f), Water_, rough: .001f); Paint.Shaft(new Vector3(.95f, .74f, .1f), new Vector3(.95f, .36f, .1f), .05f, .06f, Water_, 7); Paint.Beam(new Vector3(.95f, .36f, -2f), new Vector3(.95f, -4.5f, -3.1f), .3f, .06f, Water_); }, 220f), at);
        _bob = Put(new Swapper
        {
            Name = "PlumbBob", Things = new Node3D[] { Bob_() }, Holds = done ? new[] { -1, -1, 0 } : new[] { 0, -1, -1 }, Near = 1f, Raise = .1f, Reach = new Vector3(0, -1.9f, .95f), Sound = "metal_ping",
            Places = new[] { Shift(-1.05f, 1.95f, .1f), Shift(-.3f, 2.2f, .1f), Shift(.75f, 1.95f, .1f) }, When = () => Did("trail_f3") && !Did(id),
        }, at);
        for (int i = 0; i < 3; i++) _bob.GetNode<Knob>($"Place{i + 1}").Star = new Vector3(0, 1.35f, -.7f);
        Put(new Lever { Name = "TubeTap", Says = () => _tapOpen ? Lang.Key("Close the tap") : Lang.Key("Open the tap"), Done = TurnTap, When = () => !Did(id) && _emptying <= 0f, Near = 1.25f }, Along_(at, 2.05f, .35f));
        Use("TubePump", Along_(at, -1.45f, 1.1f), Lang.Key("Work the pump"), Prime, () => !Did(id) && _emptying <= 0f, 1.1f).Star = new Vector3(0, 1.25f, -.55f);
        Look("TubeLook", Along_(at, .4f, 2.1f), TubeLook, 1.4f);
        PostAt(id, Facing(637.3f, 110.7f, -10f), "gauge");
        if (done) (_filled, _wants, _tapOpen) = (1f, 1f, true);
        OutfitBobs();
        PoseSiphon(1f);
    }

    private MeshInstance3D Bob_() => Thing("Bob", () => { Paint.Shaft(Up(-.12f), Up(-.3f), .1f, .1f, Copper, 10); Paint.Shaft(Up(-.3f), Up(-.46f), .1f, .01f, Copper, 10); Paint.Shaft(Up(-.12f), Up(0f), .014f, .014f, Rope, 5); Paint.Ring3(Up(-.21f), Vector3.Up, .1f, .014f, Bronze, 12); });

    private void OutfitBobs()
    {
        if (_bob != null) _bob.Things[0].Visible = Did("trail_f3");
        if (_weight_ != null) _weight_.Things[0].Visible = Did("trail_f3");
    }

    private void Prime()
    {
        var there = _siphonAt * new Vector3(-1.45f, 1f, .5f);
        Sfx.Play("drum_turn", there, -8f, 1.8f);
        if (!Did("trail_f3")) { Tell(NoBob); return; }
        if (BobAt == 1) { Tell(PumpKinks); return; }
        if (_tapOpen) { (_wants, _emptying) = (.62f, 2.2f); Tell(PumpLeaks); return; }
        if (_wants >= 1f) return;
        _wants = 1f;
        Sfx.Play("water_rise", there, -8f, 1.4f);
        Tell(TubeFull);
    }

    private void TurnTap()
    {
        _tapOpen = !_tapOpen;
        if (!_tapOpen) return;
        if (_wants < 1f) { Tell(Did("trail_f3") ? TubeEmpty : NoBob); return; }
        if (BobAt == 2) { Sfx.Play("water_fall", _softEnd.GlobalPosition, -2f, 1.2f); Solve("trail_f4", _softEnd.GlobalPosition, Did("trail_f5") ? ColdAgain : WaterFalls); return; }
        (_emptying, _wants) = (1.6f, 0f);
        Sfx.Play("water_out", _siphonAt * new Vector3(-1.4f, 1.4f, 0), -6f, 1.3f);
        Tell(RunsBack);
    }

    private void TickSiphon(float dt)
    {
        if (_emptying > 0f && (_emptying -= dt) <= 1f && _tapOpen) _wants = 0f;
        // Taken off the hook, or hung over the saddle, a full tube does not stay full.
        if (!Did("trail_f4") && BobAt == 1 && _wants > 0f) _wants = 0f;
        PoseSiphon(1f - Exp(-6f * dt));
    }

    private void PoseSiphon(float ease)
    {
        bool done = Did("trail_f4");
        _filled = MoveToward(_filled, _wants, ease * .12f);
        _endLow = Lerp(_endLow, done || BobAt == 2 ? 1f : 0f, ease);
        for (int i = 0; i < _inTube.Length; i++) _inTube[i].Visible = _filled > (i + .5f) / (_inTube.Length + 1f);
        Vector3 from = TubeWay[^1], tip = new(.95f, Lerp(1.95f, .82f, _endLow), .1f);
        _endTube.Span(_siphonAt * from, _siphonAt * tip);
        _endWater.Span(_siphonAt * from, _siphonAt * from.Lerp(tip, Clamp(_filled * 7f - 6f, 0f, 1f)));
        _softEnd.Transform = _siphonAt * new Transform3D(new Basis(Vector3.Back, Lerp(-2.2f, 0f, _endLow)), tip);
        if (_bob.Held < 0) _bob.Places[2] = Shift(.95f, Lerp(1.95f, .82f, _endLow) + .02f, .16f);
        _waterfall.Visible = done;
    }

    // ---- F5: three silent icicles ------------------------------------------------------------------------------------------
    private Transform3D _shutAt;
    private RingRow _mouths;
    private Swapper _weight_;
    private readonly Node3D[] _shutters = new Node3D[3];
    private readonly StaticBody3D[] _boards = new StaticBody3D[3];
    private readonly float[] _up = new float[3];
    private readonly bool[] _kept = new bool[3];
    private readonly Vector3[] _mouthAt = new Vector3[3];
    private Node3D _clip, _spill;
    private bool _clipped;
    private Cord _pull;
    /// <summary>What the weight pulls up on each of the hooks. The fourth one hangs behind the pulley.</summary>
    private static readonly int[][] Pulls = { new[] { 0 }, new[] { 0, 2 }, new[] { 2 }, new[] { 1 }, Array.Empty<int>() };

    private bool Wants(int shutter)
    {
        if (_clipped && shutter != 1) return _kept[shutter];
        int hook = _weight_.Held >= 0 || !Did("trail_f3") ? 4 : Array.IndexOf(_weight_.Holds, 0);
        return Pulls[hook].Contains(shutter);
    }

    private void SilentIcicles()
    {
        const string id = "trail_f5";
        bool done = Did(id);
        // On the ledge between the lookout and the row of icicles. The spear flies north along the rock.
        const float x = 716.8f;
        var stand = On(x, 127.4f);
        var from = stand + Up(1.5f);
        for (int i = 0; i < 3; i++) _mouthAt[i] = from + new Vector3(0, .13f * (8f + 4.2f * i) + .35f * (i + 1) * (3 - i) / 6f, -8f - 4.2f * i);
        Paint.At = Transform3D.Identity;
        foreach (var mouth in _mouthAt)
        {
            foreach (int s in new[] { -1, 1 })
            {
                var foot = On(mouth.X + s * 1.35f, mouth.Z);
                Paint.Firm = true;
                Paint.Shaft(foot - Up(.6f), new Vector3(mouth.X + s * 1.35f, mouth.Y + 3.5f, mouth.Z), .1f, .08f, Tar, 7);
                Paint.Firm = false;
                // A long leg leans on the rock beside it, wherever a strut reaches it.
                foreach (float down in new[] { 1.8f, 5.2f })
                    for (float off = .3f; off < 3f && mouth.Y - down > foot.Y + 1.5f; off += .1f)
                        if (On(mouth.X + s * (1.35f - off), mouth.Z) is var rock && rock.Y > mouth.Y - down - off)
                        {
                            Paint.Shaft(new Vector3(mouth.X + s * 1.35f, mouth.Y - down, mouth.Z), rock - Up(.15f), .07f, .07f, Tar, 6);
                            break;
                        }
                // The shutter slides between two rails.
                foreach (float z in new[] { .32f, .48f }) Paint.Shaft(mouth + new Vector3(s * 1.17f, -1.15f, z), mouth + new Vector3(s * 1.17f, 3.5f, z), .025f, .025f, Iron, 5);
                foreach (float y in new[] { -1.05f, 1.2f, 3.4f }) Paint.Shaft(mouth + new Vector3(s * 1.35f, y, 0), mouth + new Vector3(s * 1.19f, y, .5f), .03f, .03f, Iron, 5);
            }
            Paint.Beam(mouth + new Vector3(-1.6f, 3.42f, 0), mouth + new Vector3(1.6f, 3.42f, 0), .13f, .13f, Tar);
            for (int k = 0; k < 9; k++) Paint.Shaft(mouth + new Vector3(-1.3f + k * .33f, 3.36f, 0), mouth + new Vector3(-1.3f + k * .33f, 3.36f - Paint.Range(.15f, .5f), 0), .035f, 0f, Ice, 5);
        }
        Paint.At = new Transform3D(Basis.Identity, stand);
        Paint.Block(Up(-.12f), new Vector3(1.4f, .16f, 1.1f), Slate, rough: .02f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * .17f, .05f, 0), new Vector3(.17f, .012f, .4f), Bone, rough: .002f);
        for (int i = 0; i < 3; i++) Paint.Ring(new Vector3(0, .055f, -.32f - i * .1f), .05f, .02f, Copper, 10);
        // The board with the cord, against the rock.
        var at = _shutAt = Facing(714.7f, 125.6f, 90f);
        Paint.At = at;
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * 1.7f, -.6f, -.1f), new Vector3(s * 1.7f, 2.5f, -.1f), .08f, .07f, Tar, 7);
        Paint.Block(new Vector3(0, 1.1f, -.12f), new Vector3(3.5f, 1.35f, .07f), Pine, rough: .005f);
        for (int i = 0; i < 4; i++)
        {
            // Over each hook the picture of what it pulls: a white square is a shutter that goes up.
            float hx = HookX(i);
            Paint.Shaft(new Vector3(hx, 2.02f, -.08f), new Vector3(hx, 2.02f, .1f), .03f, .03f, Iron, 6);
            Paint.Ring3(new Vector3(hx, 2.02f, -.04f), Vector3.Back, .1f, .02f, i == 3 ? Copper : Bronze, 12);
            for (int k = 0; k < 3; k++) { bool up = Pulls[i].Contains(k); Paint.Block(new Vector3(hx - .16f + k * .16f, up ? 2.24f : 2.18f, -.07f), new Vector3(.12f, .13f, .02f), up ? Bone : Tar, rough: .001f); }
        }
        Flush("ShutterRow", 260f);
        var rings = new RingTarget[3];
        for (int i = 0; i < 3; i++)
        {
            rings[i] = Put(new RingTarget { Name = $"Mouth{i + 1}" }, new Transform3D(Basis.Identity, _mouthAt[i]));
            _boards[i] = Put(new StaticBody3D { Name = $"Shutter{i + 1}", CollisionLayer = Layers.World, CollisionMask = 0 }, new Transform3D(Basis.Identity, _mouthAt[i] + Vector3.Back * .4f));
            _boards[i].AddToGroup("noclimb");
            VaultKit.Box(_boards[i], new Vector3(2.4f, 2.3f, .1f), Vector3.Zero);
            _boards[i].AddChild(_shutters[i] = Thing("Shutter", () => { for (int k = 0; k < 6; k++) Paint.Block(new Vector3(-1f + k * .4f, -1.15f, 0), new Vector3(.39f, 2.3f, .07f), Plank * Paint.Range(.8f, 1f), rough: .006f); foreach (float y in new[] { -.7f, .7f }) Paint.Block(new Vector3(0, y, .05f), new Vector3(2.4f, .14f, .04f), Iron, rough: .002f); }, 200f));
        }
        _mouths = new RingRow { Name = "MouthRow", Rings = rings, When = () => !Did(id) && _up.All(u => u > .9f), Advice = RowAdvice, Done = done };
        AddChild(_mouths);
        _mouths.Pierced += () => { Solve(id, _mouthAt[1], Did("trail_f4") ? ColdAgain : MouthsSing); OutfitShutters(); };
        _weight_ = Put(new Swapper
        {
            Name = "ShutterBob", Things = new Node3D[] { Bob_() }, Holds = done ? new[] { -1, -1, -1, 0, -1 } : new[] { -1, -1, -1, -1, 0 }, Near = .85f, Raise = .1f, Reach = new Vector3(0, -1.9f, .9f), Sound = "metal_ping",
            Places = Enumerable.Range(0, 5).Select(i => Shift(i == 4 ? 2.15f : HookX(i), i == 4 ? .95f : 1.98f, .1f)).ToArray(), When = () => Did("trail_f3") && !Did(id),
        }, at);
        for (int i = 0; i < 5; i++)
        {
            var knob = _weight_.GetNode<Knob>($"Place{i + 1}");
            knob.Position = at.AffineInverse() * Along_(at, i == 4 ? 2.15f : HookX(i), 1f).Origin;
            knob.Star = _weight_.Places[i].Origin - knob.Position + new Vector3(0, .3f, .1f);
        }
        Paint.At = at;
        Paint.Shaft(new Vector3(2.15f, -.3f, 0), new Vector3(2.15f, 1.02f, 0), .06f, .05f, Tar, 6);
        Paint.Beam(new Vector3(2.15f, .98f, 0), new Vector3(2.15f, .98f, .16f), .04f, .04f, Iron);
        Flush("BobPeg", 90f);
        _clip = Put(Thing("CordClip", () => { Paint.Beam(new Vector3(0, .12f, 0), new Vector3(0, -.16f, .02f), .09f, .05f, Copper); Paint.Shaft(new Vector3(0, .12f, -.03f), new Vector3(0, .12f, .06f), .05f, .05f, Iron, 8); }), at);
        Use("ClipCord", Along_(at, -2.2f, .85f), "", () =>
        {
            for (int i = 0; i < 3; i++) if (i != 1) _kept[i] = Wants(i);
            _clipped = !_clipped;
            Sfx.Play("metal_set", _clip.GlobalPosition, -8f, 1.4f);
        }, () => !Did(id), .95f).Says = () => _clipped ? Lang.Key("Open the clip") : Lang.Key("Clip the cord");
        GetNode<Knob>("ClipCord").Star = new Vector3(.3f, 1.65f, -.6f);
        _spill = Put(Thing("IceSpill", () => { Paint.Beam(Vector3.Zero, new Vector3(1.4f, -.2f, -1.6f), .5f, .07f, Water_); Paint.Beam(new Vector3(1.4f, -.2f, -1.6f), new Vector3(3.4f, -11f, -2.2f), .5f, .07f, Water_); }, 260f), new Transform3D(Basis.Identity, On(_mouthAt[2].X + .4f, _mouthAt[2].Z - 1.6f) + Up(.12f)));
        Look("ShutterLook", Along_(at, 0, 2f), ShutterLook, 1.1f);
        PostAt(id, Facing(719.6f, 129f, -20f), "gauge");
        OutfitShutters();
        OutfitBobs();
        PoseShutters(1f);
    }

    private static float HookX(int i) => -1.26f + i * .84f;

    private void OutfitShutters()
    {
        bool done = Did("trail_f5");
        _spill.Visible = done;
        if (!done) return;
        (_clipped, _kept[0], _kept[2]) = (true, true, true);
    }

    private void PoseShutters(float ease)
    {
        for (int i = 0; i < 3; i++)
        {
            bool open = Did("trail_f5") || Wants(i);
            bool was = _up[i] > .9f;
            _up[i] = MoveToward(_up[i], open ? 1f : 0f, ease * .3f);
            if (ease >= 1f) _up[i] = open ? 1f : 0f;
            if (was != _up[i] > .9f && ease < 1f) Sfx.Play("rope_brake", _mouthAt[i], -2f, 1.2f);
            _boards[i].Position = _mouthAt[i] + new Vector3(0, 2.3f * _up[i], .4f);
        }
        _clip.Transform = _shutAt * new Transform3D(new Basis(Vector3.Back, _clipped ? 0f : 1.1f), new Vector3(-1.62f, 1.95f, .02f));
    }

    // ---- F6: hot enough to carry -------------------------------------------------------------------------------------------
    private Transform3D _pumpAt;
    private Node3D _needle, _flywheel, _holding;
    private readonly Node3D[] _teeth = new Node3D[3];
    private CpuParticles3D _pumpSteam;
    private int _notch, _seated;
    private float _turning, _shudder;
    private static readonly int[] Bands = { 1, 3, 2 };
    /// <summary>Where the needle comes to rest when the pressure is gone.</summary>
    private int Anchor => _seated == 0 ? 0 : Bands[_seated - 1];
    private static bool HasSteam => Did("trail_f2");
    private static bool HasCold => Any("trail_f4", "trail_f5");

    private void HotEnough()
    {
        const string id = "trail_f6";
        bool done = Did(id);
        var at = _pumpAt = Facing(550f, 284f, 0f);
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -.5f, -.5f), new Vector3(3.6f, .72f, 1.9f), Basalt, rough: .03f);
        Paint.Shaft(new Vector3(-1.05f, .2f, -.5f), new Vector3(-1.05f, 1.95f, -.5f), .5f, .5f, Copper.Lerp(Verdigris, .35f), 14);
        Paint.Shaft(new Vector3(-1.05f, 1.95f, -.5f), new Vector3(-1.05f, 2.2f, -.5f), .5f, .2f, Copper, 14);
        foreach (float y in new[] { .5f, 1.6f }) Paint.Ring3(new Vector3(-1.05f, y, -.5f), Vector3.Up, .52f, .05f, Bronze, 18);
        // The board with the scale, on its two posts.
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(.65f + s * .85f, -.2f, -.75f), new Vector3(.65f + s * .85f, 2.75f, -.75f), .08f, .07f, Tar, 7);
        Paint.Firm = false;
        Paint.Block(new Vector3(.65f, 1.75f, -.7f), new Vector3(1.75f, 1.05f, .07f), Pine, rough: .004f);
        for (int i = 0; i <= 4; i++)
        {
            float a = Pi - i * Pi / 4f;
            var d = new Vector3(Cos(a), Sin(a), 0);
            var c = Dial;
            Paint.Beam(c + d * .5f, c + d * .62f, .05f, .02f, i == 4 ? Soot : Bone, d.Cross(Vector3.Back));
            // As many dots as the notch is worth. Around the four everything is black.
            if (i == 4) Paint.Shaft(c + d * .74f - Vector3.Back * .01f, c + d * .74f + Vector3.Back * .01f, .13f, .13f, Soot, 9);
            for (int k = 0; k < i; k++) Paint.Shaft(c + d * .72f + new Vector3((k - (i - 1) / 2f) * .07f, Abs(d.Y) < .3f ? .02f : .06f, .005f), c + d * .72f + new Vector3((k - (i - 1) / 2f) * .07f, Abs(d.Y) < .3f ? .02f : .06f, .02f), .026f, .026f, i == 4 ? Red : Bone, 6);
        }
        Paint.Shaft(Dial - Vector3.Back * .01f, Dial + Vector3.Back * .04f, .06f, .06f, Bronze, 10);
        for (int i = 0; i < 6; i++) Paint.Boulder(new Vector3(-2f + i * .8f, -.05f, -1.5f), Paint.Range(.3f, .5f), Grey, .6f, .6f, 2, 7);
        // Both pipes: the warm one from the west, the cold one from the mountain.
        Paint.Shaft(new Vector3(-1.05f, .5f, -.95f), new Vector3(-3.2f, .1f, -1.9f), .1f, .1f, Copper, 8);
        Paint.Shaft(new Vector3(-1.05f, 1.1f, -.95f), new Vector3(-.4f, .1f, -2.6f), .1f, .1f, Paint("6f8d99"), 8);
        Flush("BuriedPump", 200f, false);
        _needle = Put(Thing("PumpNeedle", () => { Paint.Beam(new Vector3(-.12f, 0, 0), new Vector3(.5f, 0, 0), .045f, .02f, Red, Vector3.Up); }), at);
        _flywheel = Put(new Node3D { Name = "Flywheel" }, at * Shift(.65f, .95f, -.35f));
        _flywheel.AddChild(Thing("Wheel", () =>
        {
            Paint.Ring3(Vector3.Zero, Vector3.Back, .62f, .07f, Iron, 26);
            for (int i = 0; i < 6; i++) Paint.Beam(Vector3.Zero, new Vector3(Cos(i * Tau / 6f) * .6f, Sin(i * Tau / 6f) * .6f, 0), .06f, .05f, Iron);
            Paint.Shaft(new Vector3(0, 0, -.12f), new Vector3(0, 0, .1f), .11f, .11f, Bronze, 12);
        }, 160f));
        // It is round: its body need not turn with it.
        var rim = Put(new StaticBody3D { Name = "FlywheelBody", CollisionLayer = Layers.World, CollisionMask = 0 }, at * new Transform3D(new Basis(Vector3.Right, Pi / 2f), new Vector3(.65f, .95f, -.35f)));
        rim.AddToGroup("noclimb");
        VaultKit.Cylinder(rim, .66f, .2f, -.1f);
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            _teeth[i] = Put(Thing("Tooth", () =>
            {
                Paint.Block(Up(-.12f), new Vector3(.24f, .4f, .16f), Bronze, taper: .25f, rough: .004f);
                Paint.Block(Up(.28f), new Vector3(.3f, .16f, .18f), Bone, rough: .003f);
                for (int n = 0; n < Bands[k]; n++) Paint.Shaft(new Vector3((n - (Bands[k] - 1) / 2f) * .085f, .36f, .09f), new Vector3((n - (Bands[k] - 1) / 2f) * .085f, .36f, .11f), .03f, .03f, Red, 8);
            }), at);
        }
        _holding = Put(Thing("HeldMittens", () => { Paint.Block(new Vector3(0, -.3f, 0), new Vector3(1.1f, .62f, .04f), Bronze, rough: .003f); Signs.Draw(Paint, "mitten", new Vector3(-.22f, .02f, .03f), .42f, Red, Bone); Signs.Draw(Paint, "mitten", new Vector3(.22f, .02f, .03f), .42f, Teal, Bone, true); }), at * new Transform3D(new Basis(Vector3.Right, -.2f), new Vector3(-1.05f, 1.35f, .05f)));
        LeverAt("SteamLever", Along_(at, -1.55f, 1f), Lang.Key("Let steam in"), LetSteam, () => !Did(id)).Near = 1.2f;
        LeverAt("ColdLever", Along_(at, -.35f, 1f), Lang.Key("Let cold water in"), LetCold, () => !Did(id)).Near = 1.2f;
        LeverAt("ToothLever", Along_(at, .85f, 1f), Lang.Key("Let the tooth fall"), Seat, () => !Did(id)).Near = 1.2f;
        Look("PumpLook", at * Shift(1.7f, 0, 2.1f), PumpLook, 1.6f);
        Post(id, 553f, 285.4f, 10f, "rivet");
        _pumpSteam = Mist("PumpSteam", at * new Vector3(-1.05f, 2.3f, -.5f), .2f, 16, 1.6f, 200f);
        if (done) (_notch, _seated) = (2, 3);
        OutfitPump();
        PosePump(1f);
    }

    private static readonly Vector3 Dial = new(.65f, 1.95f, -.63f);

    private void OutfitPump()
    {
        _pumpSteam.Emitting = HasSteam;
        _holding.Visible = Did("trail_f6");
    }

    private void LetSteam()
    {
        if (!HasSteam) { Tell(NoSteam); return; }
        Sfx.Play("vent_wake", _pumpAt * new Vector3(-1f, 1f, 0), -6f, 1.3f);
        _notch += 2;
        if (_notch <= 3) return;
        _notch = Anchor;
        _shudder = 1f;
        Sfx.Play("vent_wake", _pumpAt * new Vector3(-1f, 2f, 0), 0f, .8f);
        Fx.Dust(this, _pumpAt * new Vector3(-1f, 2.2f, -.4f), 1f);
        Tell(Vents);
    }

    private void LetCold()
    {
        if (!HasCold) { Tell(NoCold); return; }
        Sfx.Play("metal_quench", _pumpAt * new Vector3(-1f, 1f, 0), -8f, 1.2f);
        _notch = Max(0, _notch - 1);
    }

    private void Seat()
    {
        var there = _pumpAt * new Vector3(.65f, 1f, -.2f);
        if (_notch != Bands[_seated])
        {
            _notch = Anchor;
            _shudder = .6f;
            Sfx.Play("coffer_locked", there, -4f, .9f);
            Tell(ToothNo);
            return;
        }
        _seated++;
        Sfx.Play("stone_lock", there, -2f, 1.2f);
        if (_seated < 3) { Tell(ToothIn); return; }
        Solve("trail_f6", there, PumpRuns);
        OutfitPump();
    }

    private void TickPump(float dt)
    {
        _shudder = MoveToward(_shudder, 0f, dt);
        _turning = Lerp(_turning, Did("trail_f6") ? 1.6f : 0f, 1f - Exp(-dt));
        _flywheel.RotateObjectLocal(Vector3.Back, _turning * dt);
        PosePump(1f - Exp(-8f * dt));
    }

    private void PosePump(float ease)
    {
        float want = Pi - _notch * Pi / 4f + .1f * _shudder * Sin(_time * 40f);
        float now = (_pumpAt.Basis.Inverse() * _needle.Basis).GetEuler().Z;
        if (now < -.2f) now += Tau;
        _needle.Transform = _pumpAt * new Transform3D(new Basis(Vector3.Back, Lerp(now, want, ease)), Dial + Vector3.Back * .05f);
        for (int i = 0; i < 3; i++)
        {
            var goal = _pumpAt * Shift(.2f + i * .45f, i < _seated ? .42f : .78f, .12f);
            _teeth[i].Transform = ease >= 1f ? goal : _teeth[i].Transform.InterpolateWith(goal, ease);
        }
    }
}
