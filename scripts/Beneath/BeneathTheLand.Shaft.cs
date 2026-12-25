using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Crypt;
using HeroQuest.Dungeon;
using HeroQuest.Forge;
using HeroQuest.Lighthouse;
using HeroQuest.Mill;
using HeroQuest.Monastery;
using HeroQuest.Player;
using HeroQuest.Weights;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Beneath;

// Below the cage: 12 The two ladles, the shaft with 13 The false floor, 14 A hand cast in iron, 15 The sixth weight and 16 Locked fingers, the lift back, and 22 The unheld end.
public partial class BeneathTheLand
{
    // [texts]
    private const string LadleWords = "A form of clay on a chain, and the chain goes to the gate. Over it hang two ladles: the red stone tips the hot one, the blue stone the cold one. They never listen to both.";
    private const string GloveWords = "A hand is cut into the wall, as long as a boat, with three studs in its palm. Beside it two wet heels, and three studs under those.";
    private const string TroughWords = "The trough for the iron hangs over the shaft, and a root has wound itself around its rope. The root has a bud, and the bud looks for the light.";
    private const string HandWords = "Six studs. The hand of iron lights three of them. In the free corner two footprints are carved.";
    private const string FingerWords = "Five gold rings, and they only stand in one line while six weigh down the plate. From down here one sees them from the side, like closed eyes.";
    private const string TableWords = "Behind the cloth, painted on the bare rock: five people at the round table from the monastery. They are laughing. Nobody holds a chain. At the sixth place stands a honeycomb, for whoever comes late.";
    // [/texts]

    /// <summary>12: iron stays what it has become, even when the step that poured it has long dried.</summary>
    private void TwoLadles()
    {
        _m.Open("TwoLadles");
        var c = Up(Ladle);
        _m.Box(-10, 10, Ladle - 1f, Ladle, -10, 10, Surface.Flags, Flag, "Floors", "T");
        Neck(c, HoleR, 3, 4f);
        Neck(c, HoleR, 0, 6f);
        // A copy of the door through which one came, on the side where there is none.
        Paint.At = new Transform3D(new Basis(Vector3.Up, Pi), c + V(0, 0, 8.72f));
        Paint.Block(V(0, 0, -.16f), V(4.6f, 6.4f, .5f), Dusk * 1.3f, rough: .02f);
        foreach (int s in new[] { -1, 1 }) { Paint.Block(V(s * 1.02f, .1f, .02f), V(1.96f, 5.8f, .2f), Paint("4f4a63"), rough: .01f); for (int k = 0; k < 5; k++) Paint.Block(V(s * 1.02f, .3f + k * 1.2f, .1f), V(1.9f, .12f, .1f), Bronze * .75f, rough: .003f); }
        for (int i = 0; i < 28; i++) { float a = i * Tau / 28f, b = (i + 1) * Tau / 28f; Paint.Tri(V(0, 3.4f, .16f), V(Cos(a) * 1.4f, 3.4f + Sin(a) * 1.4f, .16f), V(Cos(b) * 1.4f, 3.4f + Sin(b) * 1.4f, .16f), Night); Paint.Beam(V(Cos(a) * 1.4f, 3.4f + Sin(a) * 1.4f, .17f), V(Cos(b) * 1.4f, 3.4f + Sin(b) * 1.4f, .17f), .1f, .06f, Gold); }
        // On this side the eye is open.
        for (int i = 0; i < 14; i++) { float x0 = -1.05f + i * .15f, x1 = x0 + .15f; float E(float x) => .5f * (1f - x * x / 1.1f); foreach (int s in new[] { -1, 1 }) Paint.Beam(V(x0, 3.4f + s * E(x0), .19f), V(x1, 3.4f + s * E(x1), .19f), .08f, .06f, Bone); }
        for (int i = 0; i < 16; i++) { float a = i * Tau / 16f, b = (i + 1) * Tau / 16f; Paint.Tri(V(0, 3.4f, .2f), V(Cos(a) * .4f, 3.4f + Sin(a) * .4f, .2f), V(Cos(b) * .4f, 3.4f + Sin(b) * .4f, .2f), Sign(4).SrgbToLinear()); }
        Paint.At = Transform3D.Identity;
        bool cast = Did("link"), freed = Did("shell");
        var gate = Door("LinkGate", V(0, Ladle, -13.5f), false, freed);
        var hot = Wet("LadleHot", c + V(5.2f, 0, 1.6f), Hot, 4);
        var cold = Wet("LadleCold", c + V(-5.2f, 0, 1.6f), Cold, 2);
        var bed = c + V(0, 0, -5.4f);
        Line(hot, Hot, c + V(5.2f, 0, .2f), c + V(5.2f, 0, -5.4f), c + V(1.5f, 0, -5.4f));
        Line(cold, Cold, c + V(-5.2f, 0, .2f), c + V(-5.2f, 0, -5.4f), c + V(-1.5f, 0, -5.4f));
        // The link: a ring as thick as a leg, upright in its form.
        var link = _m.Put(new Casting
        {
            Name = "LinkCast", Way = Vector3.Up, Seconds = 2.4f, Cools = 1.8f, Now = cast ? Casting.State.Firm : Casting.State.Empty,
            Shape = _m.Loose(() => { for (int i = 0; i < 18; i++) { float a = i * Tau / 18f, b = (i + 1) * Tau / 18f; Paint.Shaft(V(Cos(a) * .52f, Sin(a) * .62f, 0), V(Cos(b) * .52f, Sin(b) * .62f, 0), .16f, .16f, Colors.White, 9); } }),
        }, bed + Up(.86f));
        var shell = _m.Put(new ClayShell { Name = "LinkShell", Size = V(1.9f, 1.75f, 1.1f), Broken = freed, When = () => Did("link") }, bed);
        Paint.Block(bed, V(2.4f, .12f, 1.6f), Mason.Slate * .8f, rough: .01f);
        // The chain runs from the link over two wheels to a weight, and that hangs over the gate.
        void Chain(Vector3 a, Vector3 b) { float run = a.DistanceTo(b); int n = RoundToInt(run / .34f); for (int i = 0; i < n; i++) Paint.Ring3(a.Lerp(b, (i + .5f) / n), i % 2 == 0 ? Vector3.Right : Vector3.Back, .15f, .045f, Mason.Iron * 1.3f, 9); }
        Chain(bed + Up(1.6f), bed + Up(6.4f));
        _m.Wheel(bed + Up(6.6f), Vector3.Right, .5f);
        Chain(bed + V(0, 6.9f, -.2f), bed + V(0, 6.9f, -3f));
        // Both ladles hang from a bar across the shaft.
        Paint.Shaft(V(-7.7f, bed.Y + 14.98f, bed.Z + .1f), V(7.7f, bed.Y + 14.98f, bed.Z + .1f), .24f, .24f, Mason.Iron, 10);
        foreach (var (stone, s, tint) in new[] { (hot, 1, Hot), (cold, -1, Cold) })
        {
            var ladle = _m.Put(new Node3D { Name = s > 0 ? "HotLadle" : "ColdLadle" }, bed + V(s * 1.55f, 4.2f, .1f));
            ladle.AddChild(new MeshInstance3D { Mesh = _m.Loose(() =>
            {
                Paint.Shaft(Vector3.Down * .7f, Up(.35f), .42f, .66f, s > 0 ? Paint("4a3a42") : Paint("3f5c6a"), 14);
                Paint.Ring3(Up(.35f), Vector3.Up, .68f, .07f, Bronze, 20);
                Paint.Beam(V(-s * .5f, .4f, 0), V(-s * .85f, .36f, 0), .24f, .1f, Bronze);
                Paint.Shaft(V(0, .3f, -.7f), V(0, .3f, .7f), .07f, .07f, Mason.Iron, 7);
            }) });
            ladle.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .58f, BottomRadius = .58f, Height = .04f, RadialSegments = 18, Material = s > 0 ? VaultKit.Pigment(VaultKit.Flame, 2.2f) : VaultKit.Pigment(new Color("6fd3e6"), .7f, 1f) }, Position = Up(.24f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            foreach (int k in new[] { -1, 1 }) Paint.Shaft(bed + V(s * 1.55f, 4.5f, .1f + k * .72f), bed + V(s * 1.55f, 15f, .1f + k * .2f), .035f, .035f, Mason.Iron, 5);
            var jet = _m.Put(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .09f, BottomRadius = .13f, Height = 3f, RadialSegments = 8, Material = s > 0 ? VaultKit.Pigment(VaultKit.Flame, 2.6f) : FallingWater }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }, bed + V(s * .45f, 3f, 0));
            _watch += () =>
            {
                float want = stone.Pressed && !Did("shell") ? s * .7f : 0f;
                ladle.Rotation = new Vector3(0, 0, MoveToward(ladle.Rotation.Z, want, Step_ * 1.4f));
                jet.Visible = Abs(ladle.Rotation.Z) > .6f;
            };
        }
        bool told = false;
        _watch += () =>
        {
            if (Did("link")) return;
            if (hot.Pressed && link.Now == Casting.State.Empty) link.Pour();
            // Iron that has not reached the end runs back as soon as nobody tips the ladle any more.
            if (!hot.Pressed && link.Now == Casting.State.Molten && !link.Full) { link.Drain(); if (!told) { told = true; Overlay.Whisper("The form is not full yet, and the iron runs back. It wants a moment."); } }
            if (cold.Pressed && link.Now == Casting.State.Molten) link.Quench();
        };
        link.Firmed += () => { Mark("link"); Overlay.Whisper("The water stops, and the iron stays. It holds the chain now, inside of its clay."); };
        shell.Shattered += () => { Solve("shell", gate); Sfx.Play("chain_run", bed + Up(4f), 0f, .9f); };
        if (!freed) _m.Put(new Sight { Name = "LadleSight", Words = LadleWords, Near = 1.9f }, bed + V(-1.2f, .3f, 1.7f));
        _m.Put(new Rinse { Name = "LadleBasin" }, c + V(-6.4f, 0, -2.6f));
        for (int i = 0; i < 5; i++) { float a = 1.05f + i * .52f; Glimmer(c + Radial(a) * HoleR + Up(3.4f), -Radial(a)); }
        Glimmer(c + Radial(-2.3f) * HoleR + Up(3.6f), -Radial(-2.3f), Cold);
        Glimmer(c + Radial(-.84f) * HoleR + Up(3.6f), -Radial(-.84f), Hot);
        foreach (float y in new[] { 8f, 14f }) for (int i = 0; i < 4; i++) { float a = i * Tau / 4f + y; Glimmer(c + Radial(a) * HoleR + Up(y), -Radial(a), null, 9f, 1f); }
        Jug(c + Radial(2.2f) * 7.6f, true);
        Jug(c + Radial(.8f) * 7.6f, true);
        Rest("LadleRest", c + V(0, 0, 3f), 0, V(6, 3, 5));
        _m.Close();
    }

    private const float HallTop = -3f, West = -15f, East = 15f, NearEdge = -27f, FarEdge = -41f;
    private Gate _palmGate;

    /// <summary>13 to 16: five wet stones around one shaft. Every one of them takes something away from the one before, so something solid has to stay behind.</summary>
    private void TheShaft()
    {
        _m.Open("TheShaft");
        const float z0 = -52, z1 = -14, line = -34f, eye = Pit + 4.9f;
        _m.Shell(West, East, Pit, HallTop, z0, z1, Stone, new Hole[] { new('S', 0, 3, Ladle, 4), new('W', line, 3, Pit, 4), new('E', -30, 3, Pit, 4) }, floorTint: Flag, level: Ladle);
        _m.Frame(V(0, Ladle, z1), Pi);
        _m.Frame(V(West, Pit, line), Pi / 2f, sign: Sign(4).SrgbToLinear());
        _m.Frame(V(East, Pit, -30), -Pi / 2f);
        _m.Ledge(West, East, NearEdge, z1, Pit, Ladle, tint: Flag);
        _m.Ledge(West, East, z0, FarEdge, Pit, Ladle, tint: Flag);
        // Out of the pit again: twice six metres, with a shelf between them.
        _m.Ledge(8.6f, East, NearEdge - 1.6f, NearEdge, Pit, Pit + 6f, tint: Flag);
        _m.Holds(V(9.9f, Pit, NearEdge - 1.6f), Vector3.Forward, 2.2f, 5.9f);
        _m.Holds(V(13.6f, Pit + 6f, NearEdge), Vector3.Forward, 2.2f, 5.9f);
        // The gantry along the west wall.
        _m.Ledge(West, -11, -41, -17, Gantry - .5f, Gantry, Surface.PlanksZ, Mason.Oak, rim: true);
        for (int i = 0; i < 7; i++) Paint.Beam(V(-11.2f, Gantry - .6f, -18f - i * 3.7f), V(West, Gantry - 3f, -18f - i * 3.7f), .3f, .34f, Tar);

        // ---- 13: a wind, a mirror, a ladder
        var wing = Wet("WingStep", V(5.4f, Ladle, -17.4f), Sign(0), 0);
        var draft = _m.Put(new Updraft { Name = "WingWind", Radius = 2.4f, Height = 13.4f, Speed = 8f, Gather = 5f, Active = false }, V(-7.4f, Ladle + .1f, -20.4f));
        Paint.Ring(V(-7.4f, Ladle + .02f, -20.4f), 2.5f, .2f, Bronze, 36);
        for (int i = 0; i < 6; i++) Paint.Beam(V(-9.4f + i * .8f, Ladle + .03f, -20.4f - Sqrt(Max(.1f, 5f - Pow(-2f + i * .8f, 2)))), V(-9.4f + i * .8f, Ladle + .03f, -20.4f + Sqrt(Max(.1f, 5f - Pow(-2f + i * .8f, 2)))), .1f, .06f, Mason.Iron);
        Line(wing, Sign(0), V(4f, Ladle, -17.4f), V(-4.9f, Ladle, -17.4f), V(-4.9f, Ladle, -20.2f));
        wing.Moved += down => draft.SetActive(down);
        bool mirrored = Did("mirror"), laddered = Did("ladder"), lowered = Did("trough");
        var turner = V(-12.4f, Gantry + 3.4f, -17.6f);
        Vector3 bridgeBud = V(-3.4f, Ladle - .7f, -40.4f), way = bridgeBud - turner, wrapBud = turner + way * .36f, guard = turner + way * .62f;
        var lamp = _m.Put(new HoodLamp { Name = "LeafLamp", Way = Vector3.Left, Hooded = true, Foot = 0f }, V(13.8f, turner.Y, turner.Z));
        Paint.Beam(V(East, turner.Y - .4f, turner.Z), V(13.8f, turner.Y - .1f, turner.Z), .2f, .2f, Mason.Iron);
        var mirror = _m.Put(new Mirror { Name = "LeafMirror", Faces = new[] { Light.Between(Vector3.Left, V(.3f, 1, .1f)), Light.Between(Vector3.Left, way) }, Size = .8f }, turner);
        if (mirrored) mirror.Go(1, true);
        Paint.Shaft(V(turner.X, HallTop, turner.Z), turner + Up(.9f), .07f, .07f, Mason.Iron, 6);
        Cradle(mirror, Vector3.Up);
        Plume("LeafFeather", V(-4f, Gantry + 1.6f, z0 + .35f), 0, () =>
        {
            Mark("mirror");
            mirror.Go(1);
            Overlay.Whisper("The mirror over the gantry turns, and looks down into the shaft now. It still has nothing to throw there.");
        }, 1.4f, true, mirrored);
        Paint.Block(V(-4f, Gantry + .2f, z0 + .1f), V(1.6f, .4f, .5f), Dressed * .7f, rough: .01f);
        var ladder = _m.Put(new RopeLadder { Name = "GantryLadder", High = -Ladle + Gantry, Down = laddered }, V(-10.95f, Ladle, -24.4f), Pi / 2f);
        _m.Box(-11.4f, -11f, Ladle, Gantry - .5f, -25.6f, -23.2f, Surface.Stone, Rough, "Walls", "NSEW");
        _m.Put(new Spot3 { Name = "LadderKick", Does = Lang.Key("Kick the ladder down"), When = () => !Did("ladder"), Done = () => { Mark("ladder"); ladder.Drop(); } }, V(-11.7f, Gantry, -24.4f));

        // ---- 14: a light, a root around a rope, and a trough
        var leaf = Wet("LeafStep", V(-13.2f, Gantry, -36.6f), Sign(3), 3);
        leaf.Moved += down => lamp.Hood(!down);
        Line(leaf, Sign(3), V(-14.4f, Gantry, -36.6f), V(-14.8f, Gantry, -36.6f), V(-14.8f, Gantry, -18f), V(-14.8f, turner.Y, -18f));
        var post = V(wrapBud.X + .2f, Gantry, wrapBud.Z - .9f);
        // A bracket out from the gantry, on which the rope of the trough is belayed.
        _m.Box(-11.1f, post.X + .7f, Gantry - .4f, Gantry, post.Z - .7f, post.Z + .7f, Surface.PlanksX, Mason.Oak, "Wood", "NSETB");
        Bars(V(-10.9f, Gantry, post.Z), 1.6f, 2.6f, true);
        var tie = _m.Put(new Lashing { Name = "TroughTie", Sleeved = true, High = 7f, Cut = lowered }, post, -Pi / 2f - .5f);
        var wrap = _m.Put(new RootWrap { Name = "TroughRoot", R = .5f, High = 2.6f, BudAt = wrapBud - post, BudLooks = -way.Normalized(), Bound = () => Did("trough") }, post);
        _watch += () => { if (!tie.Cut) tie.CollisionLayer = wrap.Bare ? Combat.Layers.Hittable : 0u; };
        // The rear plank: wood, in which an axe stays.
        var plank = V(-6.6f, Gantry + .2f, post.Z - 4.6f);
        for (int i = 0; i < 4; i++) Paint.Block(plank + V(-.9f + i * .6f, 0, 0), V(.56f, 2.4f, .24f), Mason.Pine * Paint.Range(.75f, 1f), rough: .008f);
        _m.Solid(plank, V(2.4f, 2.4f, .24f));
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(plank + V(s * .9f, 2.4f, 0), V(plank.X + s * .9f, HallTop, plank.Z), .04f, .04f, Mason.Iron, 5);
        Paint.Ring3(plank + V(0, 1.4f, .16f), Vector3.Back, .5f, .05f, Mason.Red, 20);
        // The trough. It hangs askew as long as it is held, and then lies down between the spout and the bed.
        Vector3 spout = V(-9f, -13.6f, z1 - .6f), into = V(-9f, Ladle - .1f, line + 1.2f);
        var run_ = into - spout;
        var trough = _m.Put(new Node3D { Name = "Trough" }, spout);
        var channel = _m.Loose(() =>
        {
            float length = run_.Length();
            Paint.Block(V(0, -.2f, -length / 2f), V(1.1f, .14f, length), Mason.Iron * 1.2f, rough: .01f);
            foreach (int s in new[] { -1, 1 }) Paint.Block(V(s * .5f, -.1f, -length / 2f), V(.12f, .5f, length), Mason.Iron, rough: .01f);
            for (float z = 1f; z < length; z += 2.6f) Paint.Block(V(0, -.3f, -z), V(1.4f, .16f, .3f), Bronze * .7f, rough: .006f);
        });
        trough.AddChild(new MeshInstance3D { Mesh = channel });
        float flat = Asin(run_.Y / run_.Length());
        float Angle(bool down) => down ? flat : .34f;
        trough.Rotation = new Vector3(Angle(lowered), 0, 0);
        // Its splash guard comes down into the ray, and the bridge below is in the shade again.
        var shield = _m.Put(new Node3D { Name = "TroughGuard" }, guard + (lowered ? Vector3.Zero : Up(9f)));
        shield.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { Paint.Block(V(0, -1.1f, 0), V(2.6f, 2.2f, .16f), Mason.Iron * 1.2f, rough: .02f); foreach (int s in new[] { -1, 1 }) Paint.Beam(V(s * 1.2f, -1.2f, 0), V(s * 1.2f, 1.2f, 0), .16f, .24f, Bronze * .8f); foreach (int s in new[] { -1, 1 }) Paint.Shaft(V(s * 1.1f, 1f, 0), V(s * 1.1f, 9f, 0), .035f, .035f, Mason.Iron, 5); }) });
        _m.Put(new LightStop { Name = "GuardStop", Girth = 1f, Shut = () => Did("trough") }, guard);
        tie.Parted += () =>
        {
            Solve("trough");
            var fall = CreateTween().SetParallel();
            fall.TweenProperty(trough, "rotation:x", Angle(true), 1f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
            fall.TweenProperty(shield, "position", guard, .9f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
            Sfx.Play("bridge_fall", spout, 2f, .9f);
            Rumble(this, .2f, 60f);
            Overlay.Whisper("The trough drops into its bearings, from the spout to the bed. Its guard stands in the light, and the bridge below is in the shade again.");
        };
        // The bridge from the near bank to the far one.
        var span = V(-1f, Ladle, NearEdge + .05f);
        _m.Put(new RootSpan { Name = "ShaftSpan", To = V(0, 0, FarEdge - NearEdge - .1f), Wide = 3f, BudAt = bridgeBud - span, BudLooks = -way.Normalized() }, span);

        // ---- 15: hot, cold, and a hand
        var flame = Wet("FlameStep", V(9f, Ladle, -23.6f), Sign(4), 4);
        var wave = Wet("WaveStep", V(6f, Ladle, -45.4f), Sign(2), 2);
        var bedAt = V(-9f, Ladle - 1.5f, line);
        Line(flame, Sign(4), V(9f, Ladle, -25), V(9f, Ladle, -26.4f), V(-9f, Ladle, -26.4f), V(-9f, Ladle, -14.2f));
        Line(wave, Sign(2), V(4.6f, Ladle, -45.4f), V(-9f, Ladle, -45.4f), V(-9f, Ladle, -41.1f));
        bool cast = Did("hand"), tipped = Did("tipped");
        // The bed is held by two arms from the wall, and is open towards the chute.
        var bed = _m.Put(new Node3D { Name = "HandBed" }, bedAt);
        bed.AddChild(new MeshInstance3D { Mesh = _m.Loose(() =>
        {
            Paint.Block(Vector3.Down * .3f, V(3.6f, .3f, 4.6f), Paint("7d5a48"), rough: .02f);
            foreach (int s in new[] { -1, 1 }) Paint.Block(V(s * 1.7f, 0, 0), V(.3f, .8f, 4.6f), Paint("8d6450") * Paint.Range(.85f, 1.05f), rough: .02f);
            Paint.Block(V(0, 0, -2.2f), V(3.6f, .8f, .3f), Paint("8d6450"), rough: .02f);
            foreach (float z in new[] { -1.6f, 1.6f }) Paint.Beam(V(-1.8f, -.4f, z), V(1.8f, -.4f, z), .3f, .3f, Mason.Iron);
        }) });
        foreach (float z in new[] { -1.6f, 1.6f }) { Paint.Beam(V(West, bedAt.Y - .5f, line + z), bedAt + V(1.8f, -.6f, z), .3f, .36f, Mason.Iron); Paint.Beam(V(West, bedAt.Y - 3.2f, line + z), bedAt + V(.6f, -.8f, z), .24f, .28f, Mason.Iron); }
        var hand = new Casting
        {
            Name = "HandCast", Way = Vector3.Forward, Seconds = 4.4f, Cools = 2.6f, Now = tipped ? Casting.State.Empty : cast ? Casting.State.Firm : Casting.State.Empty, Position = Up(.12f), Shape = _m.Loose(() => IronHand(Colors.White)),
        };
        bed.AddChild(hand);
        var river = _m.Put(new Casting { Name = "TroughStream", Way = Vector3.Forward, Seconds = 1f, Shape = _m.Loose(() => Paint.Beam(spout + Up(.12f), into + V(0, .2f, 0), .7f, .12f, Colors.White)) }, Vector3.Zero);
        var gush = _m.Put(new MeshInstance3D { Name = "SpoutGush", Mesh = new CylinderMesh { TopRadius = .16f, BottomRadius = .26f, Height = 18f, RadialSegments = 10, Material = VaultKit.Pigment(VaultKit.Flame, 2.4f) }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }, spout + V(0, -9.4f, -.9f));
        var rain = _m.Put(new MeshInstance3D { Name = "WaveRain", Mesh = new BoxMesh { Size = V(3f, 6.6f, .3f), Material = FallingWater }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }, bedAt + V(0, 3.6f, 0));
        Paint.Beam(V(-10.8f, bedAt.Y + 7f, line), V(-7.2f, bedAt.Y + 7f, line), .4f, .4f, Bronze * .8f);
        Paint.Beam(V(West, bedAt.Y + 7.2f, line), V(-10.6f, bedAt.Y + 7.1f, line), .4f, .4f, Bronze * .7f);
        Paint.Ring3(spout + Vector3.Back * .5f, Vector3.Back, .7f, .16f, Brickish, 20);
        _watch += () =>
        {
            bool runs = flame.Pressed, joined = Did("trough");
            gush.Visible = runs && !joined;
            rain.Visible = wave.Pressed && !Did("tipped");
            if (Did("hand")) { if (river.Now == Casting.State.Molten) river.Drain(); return; }
            if (runs && joined)
            {
                if (river.Now == Casting.State.Empty) river.Pour();
                if (river.Full && hand.Now == Casting.State.Empty) hand.Pour();
            }
            else
            {
                if (river.Now == Casting.State.Molten) river.Drain();
                if (hand.Now == Casting.State.Molten && !hand.Full && !wave.Pressed) hand.Drain();
            }
            // Too early, and the half hand runs back into the furnace.
            if (wave.Pressed && hand.Now == Casting.State.Molten) hand.Quench();
        };
        bool toldFill = false;
        _watch += () => { if (!toldFill && !Did("hand") && hand.Now == Casting.State.Molten && hand.Full) { toldFill = true; Sfx.Play("stone_lock", bedAt, 0f, 1.2f); Overlay.Whisper("Five fingertips are full, and a pawl falls over the mouth of the form. Now it may lose its fire."); } };
        hand.Firmed += () => { Mark("hand"); Overlay.Whisper("The steam clears. A hand lies in the bed, grey and whole."); };
        // The chute, and the plate below it.
        var plateAt = V(-8.6f, Pit, -29.4f);
        Vector3 chute = V(-9f, bedAt.Y - .4f, line + 2.4f), below = plateAt + V(-.6f, 1f, -.7f);
        Paint.Beam(chute, below, 2.6f, .16f, Mason.Iron * 1.1f, Vector3.Right);
        foreach (int s in new[] { -1, 1 }) Paint.Beam(chute + V(s * 1.3f, .2f, 0), below + V(s * 1.3f, .2f, 0), .12f, .5f, Mason.Iron, Vector3.Right);
        var plate = _m.Put(new WeighPlate { Name = "SixPlate", Needs = 6, Size = 4f }, plateAt);
        plate.Bears = tipped ? 3 : 0;
        var solid = _m.Put(new Node3D { Name = "IronHand", Visible = tipped }, plateAt + V(-.8f, .3f, .1f));
        solid.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => IronHand(Paint("5a5866"))) });
        for (int i = 0; i < 3; i++) solid.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = .1f, Height = .16f }, MaterialOverride = VaultKit.Pigment(new Color("ffd572"), 1.4f), Position = V(-.4f + i * .4f, .52f, .9f) });
        var palmStep = _m.Put(new WetStone { Name = "PalmStep", Bare = true, Size = 1.6f, Tint = Violet }, plateAt + V(1.1f, .17f, .9f));
        _watch += () => { plate.Bears = (Did("tipped") ? 3 : 0) + (palmStep.Kept ? WetStone.Heavy : 0); palmStep.Position = palmStep.Position with { Y = plate.Top.Y + .012f }; };
        Crank("BedCrank", V(-5.6f, Ladle, -42.6f), Lang.Key("Tip the bed"), () =>
        {
            if (Did("tipped")) return;
            if (!Did("hand")) { Sfx.Play("coffer_locked", V(-5.6f, Ladle + 1, -42.6f)); Overlay.Whisper("The bed gives a little and falls back. There is nothing solid in it yet."); return; }
            Mark("tipped");
            var tip = CreateTween();
            tip.TweenProperty(bed, "rotation:x", .6f, .9f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tip.TweenCallback(Callable.From(() => { hand.Visible = false; solid.Visible = true; solid.Position = chute + Up(.3f); Sfx.Play("stone_slide", chute, 3f, .8f); }));
            tip.TweenProperty(solid, "position", plateAt + V(-.8f, .3f, .1f), .8f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            tip.TweenCallback(Callable.From(() => { Sfx.Play("slam", plateAt, 2f, .8f); Rumble(this, .2f, 50f); Music.Sting("solved"); Overlay.Whisper("Down in the pit the hand lies on the plate, and three of six studs light up."); }));
        });
        if (tipped) { bed.Rotation = new Vector3(.6f, 0, 0); hand.Visible = false; }

        // ---- 16: five rings that only stand in line under six
        bool pierced = Did("five");
        _palmGate = Door("PalmGate", V(West - .5f, Pit, line), true, pierced);
        var lift = _m.Put(new Updraft { Name = "SideWind", Radius = 1.9f, Height = 8.4f, Speed = 7f, Gather = 5f }, V(12f, Pit + .1f, -38.8f));
        Paint.Ring(V(12f, Pit + .02f, -38.8f), 2f, .16f, Bronze, 32);
        _m.Ledge(9.4f, East, -36.6f, -31.4f, Pit, eye - 1.5f, tint: Flag, rim: false);
        Mark_(V(11.2f, eye - 1.5f, line), Vector3.Left);
        var rings = new RingTarget[5];
        var frame = new Node3D[4];
        for (int i = 0; i < 4; i++)
        {
            float x = 5.4f - i * 4.2f;
            frame[i] = _m.Put(new Node3D { Name = $"Finger{i + 1}" }, V(x, eye, line + (pierced ? 0f : (i % 2 == 0 ? 2.1f : -2.1f))));
            frame[i].AddChild(rings[i] = new RingTarget { Name = $"FingerRing{i + 1}", Post = 4.7f, Rotation = new Vector3(0, Pi / 2f, 0) });
            Paint.Block(V(x, Pit, line), V(.5f, .1f, 5.6f), Mason.Iron, rough: .006f);
        }
        rings[4] = _m.Put(new RingTarget { Name = "FingerRing5" }, V(West + .5f, eye + .3f, line), Pi / 2f);
        var row = _m.Put(new RingRow { Name = "FingerRow", Rings = rings, Done = pierced, When = () => plate.Down, Advice = Lang.Key("Four of them only come into line while six weigh on the plate. Leave your step there, and throw from the block.") }, Vector3.Zero);
        if (pierced) foreach (var ring in rings) ring.Keep();
        float held = pierced ? 1f : 0f;
        _watch += () =>
        {
            float want = plate.Down || Did("five") ? 1f : 0f;
            if (held == want) return;
            if (held is 0f or 1f) Sfx.Play("chain_run", V(0, Pit + 3f, line), -6f, want > held ? 1.2f : .9f);
            held = MoveToward(held, want, Step_ * .8f);
            float k = held * held * (3f - 2f * held);
            for (int i = 0; i < 4; i++) frame[i].Position = frame[i].Position with { Z = line + (i % 2 == 0 ? 2.1f : -2.1f) * (1f - k) };
        };
        row.Pierced += () =>
        {
            Solve("five", _palmGate);
            _service.Open();
            Overlay.Whisper("Five fingers let go. In the west a gate goes up, and in the east a chain begins to run.");
        };
        _m.Put(new Sight { Name = "FingerSight", Words = FingerWords, Near = 2.2f }, V(3f, Pit + .3f, -30.4f));
        _m.Put(new Sight { Name = "HandSight", Words = HandWords, Near = 2f }, plateAt + V(3.2f, .3f, 0));
        if (!lowered) _m.Put(new Sight { Name = "TroughSight", Words = TroughWords, Near = 1.9f }, V(-12.4f, Gantry + .3f, -29.6f));
        _m.Put(new Sight { Name = "GloveSight", Words = GloveWords, Near = 2.2f }, V(12.6f, Ladle + .3f, -16.4f));
        _m.Put(new Rinse { Name = "GantryBasin" }, V(-14.2f, Gantry, -20.4f));
        _m.Put(new ArrowRack { Fills = 30 }, V(-14.4f, Gantry, -33.4f), Pi / 2f);
        // The hand that is missing here, cut into the east wall: three studs, two heels.
        Picture(V(14.94f, Ladle + 3.4f, -18.6f), -Pi / 2f, 2.4f, 1.7f, p =>
        {
            Disc(p, -1.1f, -.5f, .62f, .01f, Bone, 20);
            for (int i = 0; i < 4; i++) Stroke(p, -1.5f + i * .3f, -.1f, -1.66f + i * .42f, 1.05f - .2f * Abs(i - 1.5f), .24f, .012f, Bone);
            Stroke(p, -.6f, -.6f, .02f, .1f, .24f, .012f, Bone);
            for (int i = 0; i < 3; i++) Disc(p, -1.35f + i * .26f, -.55f, .09f, .02f, Gold, 10);
            foreach (int s in new[] { -1, 1 }) { Disc(p, 1.1f + s * .22f, -.5f, .17f, .012f, Violet.SrgbToLinear()); Disc(p, 1.1f + s * .22f, -.1f, .15f, .012f, Violet.SrgbToLinear()); Disc(p, 1.1f + s * .21f, .16f, .17f, .012f, Violet.SrgbToLinear()); }
            for (int i = 0; i < 3; i++) Disc(p, .84f + i * .26f, .7f, .09f, .02f, Gold, 10);
        });
        for (int i = 0; i < 5; i++) Pall(i, V(-8f + i * 4f, -5f, z0 + .06f), 0, 1.9f, 4.6f);
        Stalactites(-14, 14, -50, -16, HallTop, 34, 4.2f);
        Tendril(.4f, V(15, -8f, -44), V(12.6f, -12f, -43), V(13.6f, -16f, -42), V(12.8f, Ladle, -43.4f));
        Tendril(.34f, V(-1f, Ladle - 1.4f, -27.1f), V(-1.6f, Ladle - 4f, -27.8f), V(-.6f, Ladle - 7f, -27.2f), V(-1.4f, Pit, -28f));
        foreach (float y in new[] { Ladle + 3.8f, Gantry + 2f }) foreach (float z in new[] { -18f, -31f, -47f }) Glimmer(V(East, y, z), Vector3.Left, null, 12f, 1.6f);
        foreach (float z in new[] { -20f, -30f, -40f }) Glimmer(V(West, Gantry + 3f, z), Vector3.Right, null, 11f, 1.5f);
        Glimmer(V(West, Ladle + 3.6f, -19f), Vector3.Right, null, 11f, 1.5f);
        Glimmer(V(West, Ladle + 3.6f, -46f), Vector3.Right, null, 11f, 1.5f);
        foreach (float x in new[] { -4f, 4f }) { Glimmer(V(x, Pit + 4f, NearEdge), Vector3.Forward, null, 12f, 1.6f); Glimmer(V(x, Pit + 4f, FarEdge), Vector3.Back, null, 12f, 1.6f); }
        Glimmer(V(West, Pit + 6.4f, -38.4f), Vector3.Right, Violet, 10f, 1.4f);
        _m.Shine(V(2, HallTop - .3f, -34), V(0, Pit, -34), 30f, 8f, new Color("b9b2ff"), 2f);
        Jug(V(13.6f, Ladle, -25.6f), true);
        Jug(V(-13.6f, Ladle, -50.6f), true);
        Jug(V(13.6f, Ladle, -50.6f));
        Jug(V(-13.6f, Pit, -40f), true);
        Jug(V(2f, Pit, -40f));
        Rest("ShaftRest", V(0, Ladle, -16.4f), 0, V(5, 3, 3));
        Rest("GantryRest", V(-13f, Gantry, -22.6f), 0, V(4, 3, 5));
        Rest("FarRest", V(-1f, Ladle, -44.4f), 0, V(6, 3, 5));
        Rest("PitRest", V(4f, Pit, -33.4f), Pi / 2f, V(8, 3, 5));
        _m.Close();
    }

    /// <summary>A hand as long as a boat, on its back, fingers along -Z.</summary>
    private void IronHand(Color col)
    {
        Paint.Boulder(V(0, .1f, .8f), 1.05f, col, .42f, 0f, 5, 14, true);
        Paint.Block(V(0, -.24f, .7f), V(1.8f, .5f, 1.5f), col, taper: .12f, rough: .02f);
        for (int i = 0; i < 4; i++)
        {
            float x = -.72f + i * .48f, tip = i switch { 0 => -1.5f, 1 => -1.95f, 2 => -1.85f, _ => -1.3f };
            Paint.Shaft(V(x * .92f, .06f, .1f), V(x, .16f, Lerp(.1f, tip, .52f)), .23f, .2f, col, 9);
            Paint.Shaft(V(x, .16f, Lerp(.1f, tip, .5f)), V(x * 1.02f, .1f, tip), .2f, .15f, col, 9);
            Paint.Boulder(V(x * 1.02f, .1f, tip), .16f, col, 1f, 0f, 3, 8, true);
        }
        Paint.Shaft(V(.8f, .04f, 1.1f), V(1.3f, .14f, .3f), .26f, .2f, col, 9);
        Paint.Shaft(V(1.3f, .14f, .32f), V(1.34f, .12f, -.3f), .2f, .15f, col, 9);
        Paint.Shaft(V(0, .06f, 1.4f), V(0, .04f, 2.05f), .56f, .5f, col, 12);
    }

    private Gate _service;

    /// <summary>The lift from the pit back to the ladles, and the way to it.</summary>
    private void ServiceWay()
    {
        _m.Open("ServiceWay");
        bool open = Did("five");
        _m.Shell(16, 22, Pit, Pit + 5, -34, -4, Rough, new Hole[] { new('W', -30, 3, Pit, 4), new('S', 19, 3, Pit, 4), new('E', -20, 3, Pit, 4) }, Surface.Stone, floorTint: Flag);
        _service = Door("ServiceGate", V(15.5f, Pit, -30), true, open);
        _m.Frame(V(19, Pit, -4), Pi);
        _m.Frame(V(22, Pit, -20), -Pi / 2f);
        _m.Shell(16, 22, Pit, -14, -3, 3, Rough, new Hole[] { new('N', 19, 3, Pit, 4), new('W', 0, 3, Ladle, 4) }, Surface.Stone, floorTint: Flag, level: Pit);
        // A ledge in front of the upper door, beside the lift.
        _m.Ledge(16, 17.3f, -3, 3, Ladle - .5f, Ladle, tint: Flag);
        _m.Put(new Hoist
        {
            Name = "ServiceLift", Rise = Ladle - Pit, Seconds = 9f, Wheel = 4.6f, Weight = V(0, 0, 1.95f), LowerStone = V(-2.2f, 0, -2.2f), UpperStone = V(-2.3f, Ladle - Pit, 2.2f), Half = 1.3f, Raised = false, Even = .5f,
            Deck = _m.Loose(() => { Paint.Block(Vector3.Down * .3f, V(2.6f, .28f, 2.6f), Mason.Iron * 1.2f, rough: .01f); Paint.Ring(Up(.01f), 1f, .08f, Bronze, 28); foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Paint.Shaft(V(s * 1.2f, 0, k * 1.2f), V(0, 2.9f, 0), .045f, .045f, Mason.Iron, 6); }),
            Stone = _m.Loose(() => { Paint.Block(Vector3.Zero, V(.9f, 1.6f, .7f), Dressed * .7f, rough: .02f); Paint.Ring3(Up(1.7f), Vector3.Back, .16f, .05f, Mason.Iron, 14); }),
        }, V(18.7f, Pit, 0));
        for (int i = 0; i < 5; i++) Glimmer(V(i % 2 == 0 ? 16 : 22, Pit + 3f, -31f + i * 6.4f), i % 2 == 0 ? Vector3.Right : Vector3.Left);
        Glimmer(V(22, Ladle + 3f, 0), Vector3.Left);
        Glimmer(V(22, Pit + 3.4f, 1f), Vector3.Left);
        Stalactites(17, 21, -33, -5, Pit + 5, 14, .9f);
        Jug(V(21, Pit, -33), true);
        Jug(V(17, Pit, -5));
        _m.Close();
    }

    /// <summary>22: a cloth that one can only take down from behind, and what the five looked like.</summary>
    private void UnheldEnd()
    {
        _m.Open("UnheldEnd");
        _m.Shell(23, 38, Pit, Pit + 7, -28, -12, Rough, new Hole[] { new('W', -20, 3, Pit, 4) }, Surface.Stone, floorTint: Dusk * 1.6f);
        bool cut = Did("unheld");
        // Bars across the room. The cloth hangs behind them, and its line has iron in front.
        Bars(V(31, Pit, -17.55f), 11.1f, 3.6f, true);
        Bars(V(31, Pit, -27.05f), 1.9f, 3.6f, true);
        Paint.Beam(V(31, Pit + 4.1f, -28), V(31, Pit + 4.1f, -12), .3f, .24f, Mason.Iron);
        var gate = Door("ClothGate", V(31, Pit, -24.6f), true, cut, Gate.Make.Grille);
        var tie = _m.Put(new Lashing { Name = "ClothTie", Sleeved = true, High = 6.6f, Cut = cut }, V(33.4f, Pit, -17.8f), -Pi / 2f);
        for (int i = 0; i < 4; i++) Paint.Block(V(36.4f, Pit, -13.4f - i * .66f), V(.2f, 3.4f, .62f), Mason.Pine * Paint.Range(.75f, 1f), rough: .008f);
        _m.Solid(V(36.4f, Pit, -14.4f), V(.2f, 3.4f, 2.7f));
        Paint.Ring3(V(36.26f, Pit + 1.6f, -14.4f), Vector3.Right, .5f, .05f, Mason.Red, 20);
        foreach (var (p, col) in new[] { (V(25.6f, Pit, -14.4f), Hot), (V(26f, Pit, -26.4f), Cold) }) { Paint.Ring(p + Up(.015f), .7f, .1f, Bronze, 24); Paint.Ring(p + Up(.015f), .3f, .3f, col.SrgbToLinear(), 16); }
        // The painting on the east wall, and the cloth before it.
        Paint.At = new Transform3D(new Basis(Vector3.Up, -Pi / 2f), V(37.94f, Pit + 2.4f, -21.6f));
        Paint.Quad(V(-4f, -1.8f, .02f), V(4f, -1.8f, .02f), V(4f, 2f, .02f), V(-4f, 2f, .02f), Paint("2e3a52"));
        for (int i = 0; i < 26; i++) { float a = i * Tau / 26f, b = (i + 1) * Tau / 26f; Paint.Tri(V(0, -.7f, .05f), V(Cos(a) * 1.7f, -.7f + Sin(a) * .55f, .05f), V(Cos(b) * 1.7f, -.7f + Sin(b) * .55f, .05f), Mason.Oak * 1.1f); }
        for (int i = 0; i < 6; i++)
        {
            // Five people, and a place that is free.
            float x = i < 5 ? -3.1f + i * 1.45f : 2.9f, y = i is 0 or 4 ? -.55f : -.1f;
            var robe = i < 5 ? Sign(i).SrgbToLinear() : Bone;
            if (i == 5) { Paint.Block(V(x, -1.55f, .04f), V(.6f, .5f, .05f), Mason.Oak, rough: 0f); for (int k = 0; k < 7; k++) { var d = k == 0 ? Vector3.Zero : V(Cos(k * Tau / 6f), Sin(k * Tau / 6f), 0) * .15f; Paint.Shaft(V(x, -.82f, .06f) + d, V(x, -.82f, .1f) + d, .08f, .08f, Gold, 6); } continue; }
            Paint.Tri(V(x - .62f, y - .9f, .03f), V(x + .62f, y - .9f, .03f), V(x, y + .75f, .03f), robe * .8f);
            for (int k = 0; k < 14; k++) { float a = k * Tau / 14f, b = (k + 1) * Tau / 14f; Paint.Tri(V(x, y + .85f, .04f), V(x + Cos(a) * .3f, y + .85f + Sin(a) * .34f, .04f), V(x + Cos(b) * .3f, y + .85f + Sin(b) * .34f, .04f), Paint("e2b48c")); }
            foreach (int s in new[] { -1, 1 }) Paint.Beam(V(x + s * .16f, y + .92f, .06f), V(x + s * .06f, y + .95f, .06f), .035f, .02f, Night);
            for (int k = 0; k < 5; k++) { float u = -.13f + k * .052f; Paint.Beam(V(x + u, y + .74f + u * u * 3f, .06f), V(x + u + .052f, y + .74f + (u + .052f) * (u + .052f) * 3f, .06f), .035f, .02f, Mason.Red); }
        }
        Paint.At = Transform3D.Identity;
        var cloth = _m.Put(new Node3D { Name = "Shroud", Visible = !cut }, V(37.7f, Pit + 4.6f, -21.6f));
        cloth.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { for (int i = 0; i < 24; i++) { float a = -4.2f + i * .35f, b = a + .35f; Paint.Quad(V(-.12f * Sin(a * 4f) - .1f, 0, a), V(-.12f * Sin(b * 4f) - .1f, 0, b), V(-.16f * Sin(b * 4f + .4f) - .1f, -4.2f, b), V(-.16f * Sin(a * 4f + .4f) - .1f, -4.2f, a), Paint("8d8aa0") * (i % 2 == 0 ? 1f : .86f)); } }) });
        _m.Put(new Sight { Name = "TableSight", Words = TableWords, Near = 2.6f }, V(35.6f, Pit + .3f, -21.6f));
        void Serve() => PutLate("UnheldEnd", new Coffer { Name = "TableCoffer", Id = Prefix + "coffer_table", Holds = new[] { "honey:2", "bread:2", "sunwort" } }, V(36.4f, Pit, -25.6f), -Pi / 2f);
        if (cut) Serve();
        tie.Parted += () =>
        {
            Mark("unheld");
            gate.Open();
            Music.Sting("treasure");
            var fall = CreateTween();
            fall.TweenProperty(cloth, "scale:y", .05f, .8f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            fall.TweenCallback(Callable.From(cloth.Hide));
            Serve();
        };
        VaultKit.Light(_m.Room, V(35, Pit + 4.4f, -21.6f), new Color("ffd9a0"), 9f, cut ? 2f : 1.6f);
        Glimmer(V(23, Pit + 3.4f, -26), Vector3.Right);
        Glimmer(V(23, Pit + 3.4f, -14), Vector3.Right);
        Glimmer(V(33, Pit + 4.6f, -12), Vector3.Forward);
        Stalactites(24, 30, -27, -13, Pit + 7, 12, 1.4f);
        Jug(V(24, Pit, -27), true);
        Rest("UnheldRest", V(24.6f, Pit, -20), -Pi / 2f, V(2.6f, 3, 5));
        _m.Close();
    }
}
