using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Foes;
using HeroQuest.Lighthouse;
using HeroQuest.Monastery;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Crypt;

// 11 Scribes' gallery, 12 Paper theatre, 13 Walk of names, 14 Last procession, and the stairs before and after them.
public partial class OvergrownCrypt
{
    // [texts]
    private const string DeskWords = "Every page begins with the same five leaves. Whoever wrote here practised them until they were right.";
    private const string DrumWords = "Two drums, one behind the other, and in each a comb of five slits. What the first lets through, the second can still stop.";
    // [/texts]

    /// <summary>A Weaver, a window behind plaster, and five leaves. Through the north wall one gets back to the trunk.</summary>
    private void ScribesGallery()
    {
        const float line = 30f, sill = Scribe + 1.1f;
        _m.Open("ScribesGallery");
        _m.Shell(-12, 12, Scribe, -5, 10, 36, Lime, new Hole[] { new('S', -9, 3, Scribe, 4), new('N', 0, 3, Scribe, 4), new('W', line, 3, Scribe, 4), new('E', line, 3, sill, 2.8f) });
        _m.Frame(V(-9, Scribe, 36), Pi);
        _m.Frame(V(0, Scribe, 10), 0, sign: Moss_);
        _m.Frame(V(-12, Scribe, line), Pi / 2f, sign: Robe);
        var room = _m.Room;
        bool woken = Did("weaver");
        Foe spider = null;
        VaultKit.Trigger(room, new BoxShape3D { Size = V(20, 4, 18) }, V(0, Scribe + 2f, 22)).BodyEntered += _ =>
        {
            if (woken) return;
            woken = true;
            Callable.From(() =>
            {
                spider = Foe.Put(room, "weaver", V(-2, Scribe + 5.5f, 19), Pi);
                spider.Name = "ScribeWeaver";
                Sfx.Play("root_shrink", V(-2, -7, 19), 0f, .7f);
            }).CallDeferred();
        };
        _watch += () => { if (spider != null && (!IsInstanceValid(spider) || spider.Health <= 0)) { spider = null; Mark("weaver"); } };

        // Behind the plaster in the east lies a window with a lamp. Its ray crosses the hall to the bud over the far door.
        Ray("ScribeLamp", V(15.6f, Scribe + 2.5f, line), Vector3.Left);
        var leaves = _m.Put(new Node3D { Name = "FloorLeaves", Visible = Did("window") }, Vector3.Zero);
        for (int i = 0; i < Leaf.All; i++)
        {
            int kind = i;
            leaves.AddChild(new MeshInstance3D
            {
                Mesh = _m.Loose(() => Leaf.Draw(Paint, kind, Vector3.Zero, .95f, Colors.White)), MaterialOverride = Leaf.Glass(i, true), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Transform = new Transform3D(new Basis(Vector3.Up, -Pi / 2f) * new Basis(Vector3.Right, -Pi / 2f), V(8.4f - i * 3.4f, Scribe + .02f, line - 3.4f)),
            });
        }
        Wall("WindowWall", V(12.3f, sill, line), Pi / 2f, "window", () =>
        {
            leaves.Visible = true;
            Music.Sting("solved");
            Overlay.Whisper("Behind the plaster was a window. Its light lays five leaves on the floor: oak, fern, ivy, thorn, willow.");
        }, new Vector2(3f, 2.8f));
        Curtain("ScribeCurtain", V(-11.6f, Scribe, line), Pi / 2f, V(0, 2.5f, .6f), Vector3.Back);
        Wall("KnockWall", V(0, Scribe, 10.5f), 0, "knock", () =>
        {
            GetNode<Gate>("HollowTrunk/TrunkDoor11").Open();
            Overlay.Whisper("Behind the wall lies the hollow trunk. The stair goes up from here to the well.");
        });
        // Desks at the long wall, and shelves full of rolled bark.
        for (int i = 0; i < 4; i++)
        {
            var desk = V(10.4f, Scribe, 13f + i * 3.2f);
            Paint.At = new Transform3D(new Basis(Vector3.Up, -Pi / 2f), desk);
            Paint.Block(V(0, .7f, 0), V(1.8f, .1f, 1.1f), Mason.Oak, rough: .008f);
            foreach (int s in new[] { -1, 1 }) Paint.Block(V(s * .76f, 0, 0), V(.12f, .72f, .9f), Tar, rough: .005f);
            Paint.Block(V(.1f, .8f, .05f), V(.7f, .02f, .5f), Cream, .12f, rough: 0f);
            Leaf.Draw(Paint, i, V(.1f, .83f, .05f), .001f, Night);
            Paint.Shaft(V(-.6f, .8f, -.3f), V(-.6f, .92f, -.3f), .07f, .05f, Night, 8);
            Paint.At = Transform3D.Identity;
            _m.Solid(desk, V(1.1f, .82f, 1.8f));
        }
        _m.Put(new Sight { Name = "DeskSight", Words = DeskWords, Near = 2f }, V(9.2f, Scribe + .3f, 17.8f));
        foreach (float z in new[] { 14f, 19f, 24f })
        {
            for (int k = 0; k < 4; k++) { Paint.Block(V(-11.5f, Scribe + .2f + k * .8f, z), V(.9f, .1f, 3.4f), Mason.Oak * .85f, rough: .006f); for (int i = 0; i < 9; i++) if (Paint.Range(0, 1) < .74f) Paint.Shaft(V(-11.8f, Scribe + .42f + k * .8f, z - 1.4f + i * .35f), V(-11.2f, Scribe + .42f + k * .8f, z - 1.4f + i * .35f), .12f, .12f, Cream * Paint.Range(.6f, .95f), 7); }
            foreach (int s in new[] { -1, 1 }) Paint.Block(V(-11.5f, Scribe, z + s * 1.75f), V(.9f, 3.4f, .12f), Tar, rough: .005f);
            _m.Solid(V(-11.5f, Scribe, z), V(.9f, 3.4f, 3.6f));
        }
        Lamps((V(5, Scribe + 3.8f, 10), Vector3.Back), (V(-5, Scribe + 3.8f, 10), Vector3.Back), (V(-4, Scribe + 3.8f, 36), Vector3.Forward), (V(6, Scribe + 3.8f, 36), Vector3.Forward), (V(12, Scribe + 4.4f, 24), Vector3.Left));
        Ribs(-12, 12, 10, 36, -5, 6, true);
        for (int i = 0; i < 6; i++) Root(Bark, .2f, .04f, V(-11f + i * 4.4f, -5, 35.8f), V(-10.6f + i * 4.4f, -7.6f, 35.7f), V(-11f + i * 4.4f, -9.6f - (i % 2), 35.8f));
        Jug(V(11, Scribe, 34.8f), true);
        Jug(V(-11, Scribe, 35));
        Rest("ScribeRest", V(-9, Scribe, 34), 0, V(4, 3, 3));
        _m.Close();
        _m.Open("WindowAlcove");
        _m.Shell(13, 16, sill, sill + 3.4f, line - 1.5f, line + 1.5f, Rough, new Hole[] { new('W', line, 3, sill, 2.8f) }, Surface.Stone);
        _m.Close();

        _m.Open("StageStair");
        _m.Shell(-24, -13, Stage, -8, 27, 33, Rough, new Hole[] { new('E', 30, 3, Scribe, 4), new('W', 30, 3, Stage, 4) }, Surface.Stone);
        _m.Ledge(-15.4f, -13, 27, 33, Stage, Scribe, sides: "W");
        _m.Stair(V(-22.4f, Stage, 30), V(-15.4f, Scribe, 30), 6f);
        Lamps((V(-19, -11.4f, 27), Vector3.Back), (V(-19, -11.4f, 33), Vector3.Forward));
        for (int i = 0; i < 2; i++) Leaf.Plate(Paint, new Transform3D(new Basis(Vector3.Up, 0), V(-16.4f - i * 4f, -10.6f - i * 1.6f, 27.06f)), i * 2, .5f);
        _m.Close();
    }

    // ---- the theatre -------------------------------------------------------------------------------------------------
    private LeafSet _leaves;
    private LeafPipes _pipes;
    private const float PitDeep = 4f, Gap = 9f;

    /// <summary>What a gap needs: a light near curtain, a dark span, a light far curtain.</summary>
    public static readonly (int Near, int Span, int Far)[] Needs = { (Leaf.Oak, Leaf.Fern, Leaf.Ivy), (Leaf.Fern, Leaf.Ivy, Leaf.Thorn), (Leaf.Ivy, Leaf.Thorn, Leaf.Willow) };

    /// <summary>
    /// One lantern, two drums, five leaves. Their light runs in pipes of glass through three halls, and in each a different
    /// shadow has to carry the hero. Nothing else in this house is asked three times.
    /// </summary>
    private void Theatre()
    {
        // Whoever comes back finds the drums as he left them at the last gap.
        var (f, r) = Did("leaf3") ? (2, 0) : Did("leaf2") ? (1, 1) : Did("leaf1") ? (2, 2) : (0, 0);
        _leaves = new LeafSet(f, r);
        _watch += () => _leaves.Tick(1f / Engine.PhysicsTicksPerSecond);
        _pipes = new LeafPipes { Name = "Pipes", Set_ = _leaves };
        PaperTheatre();
        WalkOfNames();
        LastProcession();
        AddChild(_pipes);
    }

    /// <summary>
    /// A hall is a landing, a gap with a floor of moss below it, and a bank that lies higher. o: the middle of the near
    /// edge; d: the way ahead. lane: on which side the wooden bridge hangs that comes down for good once somebody has
    /// arrived. wall: where the pipes run, as metres to the side. rest: where the hero comes back to, and rack: where the
    /// arrows stand, both in metres from the back of the landing.
    /// </summary>
    private void Crossing(int n, Vector3 o, Vector3 d, int lane, float landing, float bank, float rest = 3f, float rack = 1f)
    {
        var e = d.Cross(Vector3.Up);
        Vector3 P(float s, float y, float t) => o + d * s + e * t + Up(y);
        float yaw = Atan2(d.X, d.Z);                    // the frame of an arch whose +Z looks ahead
        bool alongX = Abs(d.X) > .5f;
        void Mass(float s0, float s1, float t0, float t1, float y0, float y1, bool rim, string ahead)
        {
            Vector3 a = P(s0, y0, t0), b = P(s1, y1, t1);
            string Side(Vector3 way) => way.X > .5f ? "E" : way.X < -.5f ? "W" : way.Z > .5f ? "S" : "N";
            string sides = string.Concat(ahead.Select(c => c switch { '>' => Side(d), '<' => Side(-d), '+' => Side(e), _ => Side(-e) }));
            _m.Ledge(Min(a.X, b.X), Max(a.X, b.X), Min(a.Z, b.Z), Max(a.Z, b.Z), a.Y, b.Y, rim: rim, sides: sides);
        }
        Mass(-landing, 0, -7, 7, -PitDeep, 0, true, ">");
        Mass(Gap, Gap + bank, -7, 7, -PitDeep, Step, false, "<>");
        // Back up from the moss: a stair on the other side of the lane.
        float stairs = -lane * 5.6f;
        _m.Stair(P(7.6f, -PitDeep, stairs), P(0, 0, stairs), 2.4f);
        for (int i = 0; i < 9; i++) Tuft(P(Paint.Range(1f, 8.4f), -PitDeep, Paint.Range(-3.6f, 3.6f)), Paint.Range(.3f, .7f));

        // Bars at both edges, an arch in the middle, and fins of bars out over the gap so that nobody steps around it.
        void Grille(float s, float y, float from, float to) { if (to - from > .3f) Bars(P(s, y, (from + to) / 2f), to - from, 5f, alongX); }
        foreach (var (s, y, near) in new[] { (-.25f, 0f, true), (Gap + .25f, Step, false) })
        {
            float open0 = lane * 5.7f - 1.1f, open1 = lane * 5.7f + 1.1f, up0 = stairs - 1.25f, up1 = stairs + 1.25f;
            var free = near ? new[] { (open0, open1), (up0, up1), (-1.95f, 1.95f) } : new[] { (open0, open1), (-1.95f, 1.95f) };
            float at = -7f;
            foreach (var (from, to) in free.OrderBy(x => x.Item1)) { Grille(s, y, at, from); at = to; }
            Grille(s, y, at, 7f);
            foreach (int k in new[] { -1, 1 }) { var q = P(s, y, k * 1.75f); _m.Pillar(q.X, q.Z, q.Y, q.Y + 4.1f, .44f, true); }
            Paint.Beam(P(s, y + 4.25f, -2.3f), P(s, y + 4.25f, 2.3f), .5f, .5f, Dressed);
        }
        // The fins reach from bank to bank, between posts that stand on the ground of the pit.
        foreach (int k in new[] { -1, 1 })
        {
            Bars(P(Gap / 2f, -1.3f, k * 4.1f), Gap, 6f, !alongX);
            foreach (float s in new[] { .07f, Gap - .07f }) Paint.Shaft(P(s, -PitDeep, k * 4.1f), P(s, 4.78f, k * 4.1f), .085f, .085f, Mason.Iron, 8);
        }

        // The three roots, each at a pipe of its own.
        var (first, middle, last) = Needs[n - 1];
        float dir = Atan2(-d.X, -d.Z);
        Vector3 Local(Vector3 w, Vector3 at, float turn) => (w - at).Rotated(Vector3.Up, -turn);
        void Glass(string name, Vector3 threshold, int leaf, float y)
        {
            // The bud hangs over the arch, on the side from which one comes, and its leaf beside it.
            var bud = threshold - d * .55f + Up(y);
            Curtain(name, threshold, yaw, Local(bud, threshold, yaw), Local(-d, Vector3.Zero, yaw), fed: () => _leaves.Lit(leaf));
            Leaf.Plate(Paint, new Transform3D(new Basis(Vector3.Up, dir), bud - d * .1f + Up(.95f)), leaf, .46f);
        }
        Glass($"NearCurtain{n}", P(-.25f, 0, 0), first, 4.3f);
        Glass($"FarCurtain{n}", P(Gap + .25f, Step, 0), last, 4.3f);
        var low = P(Gap - .3f, Step - 1.15f, 2.7f);
        var root = P(-.1f, 0, 0);
        float across = Atan2(-d.Z, d.X);
        _m.Put(new RootSpan { Name = $"Span{n}", To = V(Gap + .15f, Step, 0), BudAt = Local(low, root, across), BudLooks = Local(-d, Vector3.Zero, across), Fed = () => _leaves.Lit(middle) }, root, across);
        Leaf.Plate(Paint, new Transform3D(new Basis(Vector3.Up, dir), low + e * 1.05f - d * .02f), middle, .4f);

        // Pipes: five along the wall, and three that branch off to the buds.
        float side = -lane * 6.72f;
        float High(int leaf) => 8.1f - .42f * leaf;
        for (int leaf = 0; leaf < Leaf.All; leaf++) _pipes.Run(leaf, .1f, P(-landing + (n == 1 ? 6.5f : .1f), High(leaf), side), P(Gap + bank - .1f, High(leaf), side));
        foreach (var (leaf, s, t, y) in new[] { (first, -.8f, 0f, 5.0f), (last, Gap - .3f, 0f, Step + 5.0f), (middle, Gap - .3f, 2.7f, Step - .7f) })
        {
            float bend = s + (leaf == middle ? -.35f : 0f);
            _pipes.Run(leaf, .075f, P(bend, High(leaf), side), P(bend, High(leaf), t), P(bend, y + .3f, t), P(s, y, t));
        }

        // The bridge that stays. It stands upright on the far bank until a foot has been there.
        bool there = Did($"leaf{n}");
        float run = Sqrt(Gap * Gap + Step * Step) + .2f;
        var planks = _m.Loose(() =>
        {
            for (int i = 0; i < 17; i++) Paint.Block(V((i + .5f) * run / 17f, -.14f, 0), V(run / 17f - .02f, .14f, 1.8f), Mason.Oak * Paint.Range(.84f, 1.1f), rough: .006f);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(V(0, -.24f, s * .76f), V(run, -.24f, s * .76f), .18f, .24f, Tar);
        });
        var hull = new List<Vector3>();
        foreach (int s in new[] { -1, 1 }) hull.AddRange(new[] { V(0, 0, s * .9f), V(run, 0, s * .9f), V(0, -.3f, s * .9f), V(run, -.3f, s * .9f) });
        var tilt = _m.Put(new Node3D { Name = $"BridgeHinge{n}" }, P(Gap + .05f, Step, lane * 5.7f));
        tilt.Basis = new Basis(Vector3.Up, Atan2(d.Z, -d.X)) * new Basis(Vector3.Back, -Atan2(Step, Gap));
        var bridge = new WeightBridge { Name = $"StageBridge{n}", Model = planks, Hull = hull.ToArray(), Raised = 1.2f, Long = run, Wide = 1.8f, StartDown = there };
        tilt.AddChild(bridge);
        var arrived = P(Gap + 2.6f, Step + 1.6f, 0);
        VaultKit.Trigger(_m.Room, new BoxShape3D { Size = alongX ? V(3, 3, 13) : V(13, 3, 3) }, arrived).BodyEntered += _ =>
        {
            if (Did($"leaf{n}")) return;
            Mark($"leaf{n}");
            _turns = 0;
            bridge.Set(true);
            Music.Sting("solved");
            Overlay.Whisper(n == 1 ? "Beside the bars a bridge comes down, and it stays down. Nobody has to go back through the leaves." : n == 2 ? "The second bridge comes down. One gap is left." : "The third bridge comes down. The five have let the hero through.");
        };
        Rest($"StageRest{n}", P(-landing + rest, 0, 0), dir, V(5, 3, 5));
        Rest($"StageEnd{n}", P(Gap + 2.8f, Step, 0), dir, V(4, 3, 4));
        _m.Put(new ArrowRack { Name = $"StageRack{n}", Fills = 30 }, P(-landing + rack, 0, lane * 6f));
    }

    private int _turns;

    /// <summary>Whoever has turned the drums ten times at the same gap hears the rule once more.</summary>
    private void Tried(int n)
    {
        if (Did($"leaf{n}") || ++_turns % 10 != 0) return;
        Overlay.Whisper("An arch wants its leaf in the light. The bridge between them wants its own in the dark.");
    }

    /// <summary>The wheel for the front drum, the feather for the rear one, and a board that shows what they do.</summary>
    private void Controls(int n, Vector3 wheel, Vector3 feather, float looks, Vector3 board, float boardLooks, float size, Func<bool> free = null)
    {
        Crank($"FrontWheel{n}", wheel, Lang.Key("Turn the front drum"), () => { _leaves.TurnFront(); Sfx.Play("drum_turn", wheel + Up(1f)); Tried(n); });
        var plume = Plume($"RearFeather{n}", feather, looks, () => { _leaves.TurnRear(); Sfx.Play("drum_turn", feather, 0f, 1.12f); Tried(n); }, foot: Stage);
        plume.When = free;
        _m.Put(new LeafBoard { Name = $"LeafBoard{n}", Set_ = _leaves, Size = size }, board, boardLooks);
    }

    private void PaperTheatre()
    {
        _m.Open("PaperTheatre");
        _m.Shell(-50, -25, Stage - PitDeep, -8, 23, 37, Lime, new Hole[] { new('E', 30, 3, Stage, 4), new('W', 30, 3, Stage + Step, 4) }, floor: Surface.Straw, floorTint: Moss_, level: Stage);
        _m.Frame(V(-25, Stage, 30), -Pi / 2f);
        _m.Frame(V(-50, Stage + Step, 30), Pi / 2f, sign: Robe);
        Crossing(1, V(-33.5f, Stage, 30), Vector3.Left, 1, 8.5f, 7.5f);
        // The lantern and its drums along the south wall. Their light goes the same way as the hero.
        var drums = _m.Put(new LeafDrums { Name = "LeafDrums", Set_ = _leaves, Size = .82f }, V(-26.4f, Stage + 1.3f, 35.2f), Pi / 2f);
        _m.Solid(V(-28.6f, Stage, 35.4f), V(6.4f, 2.6f, 3.2f));
        for (int leaf = 0; leaf < Leaf.All; leaf++)
        {
            float z = 35.2f - (leaf - 2) * .54f * .82f, x = -26.4f + LeafDrums.Lens * .82f - .4f;
            _pipes.Run(leaf, .075f, V(x, Stage + 1.3f, z), V(x - .3f - .16f * leaf, Stage + 1.3f, z), V(x - .3f - .16f * leaf, Stage + 8.1f - .42f * leaf, z), V(x - .3f - .16f * leaf, Stage + 8.1f - .42f * leaf, 36.72f));
        }
        // The rear drum has been tied fast. Only an axe helps.
        if (!Did("tie"))
        {
            var tie = _m.Put(new RopeTie { Name = "DrumTie", Reach = V(1.6f, 3.6f, 2.9f), Called = Lang.Key("Old Rope") }, V(-31.6f, Stage, 32.2f));
            bool done = false;
            _watch += () => { if (!done && tie.Cut) { done = true; Mark("tie"); _leaves.TurnRear(); Sfx.Play("drum_turn", V(-29, Stage + 1f, 35)); Overlay.Whisper("The rear drum turns by itself, one face further, and stops. A feather above it shivers."); } };
        }
        Controls(1, V(-28f, Stage, 32.4f), V(-25.4f, Stage + 3.2f, 26.4f), -Pi / 2f, V(-29.2f, Stage + 5.1f, 36.86f), Pi, 1f, () => Did("tie"));
        _m.Put(new Sight { Name = "DrumSight", Words = DrumWords, Near = 2f }, V(-29.6f, Stage + .3f, 32.8f));
        Lamps((V(-27, Stage + 4f, 23), Vector3.Back), (V(-46, Stage + Step + 3.8f, 23), Vector3.Back), (V(-46, Stage + Step + 3.8f, 37), Vector3.Forward));
        Ribs(-50, -25, 23, 37, -8, 6);
        _m.Shine(V(-38, -8.4f, 27), V(-38, Stage - PitDeep, 30), 40f, 4f, new Color(.95f, 1f, .84f), 2f);
        Jug(V(-49, Stage + Step, 24), true);
        _m.Close();
    }

    private void WalkOfNames()
    {
        _m.Open("WalkOfNames");
        _m.Shell(-65, -51, Stage - PitDeep, -8, 11, 38, Lime, new Hole[] { new('E', 30, 3, Stage + Step, 4), new('E', 15, 3, Stage + Step, 4) }, floor: Surface.Straw, floorTint: Moss_, level: Stage);
        _m.Frame(V(-51, Stage + Step, 30), -Pi / 2f);
        _m.Frame(V(-51, Stage + Step, 15), -Pi / 2f, sign: Robe);
        Crossing(2, V(-58, Stage, 26), Vector3.Forward, -1, 12f, 6f);
        // Down from the door to the landing.
        _m.Ledge(-54, -51, 28.4f, 31.8f, Stage, Stage + Step, sides: "WNS");
        _m.Stair(V(-56.8f, Stage, 30.1f), V(-54, Stage + Step, 30.1f), 3.4f);
        Controls(2, V(-58.6f, Stage, 34.6f), V(-60.8f, Stage + 3f, 37.3f), Pi, V(-56.4f, Stage + 3f, 37.86f), Pi, 1f);
        // Names, cut into the wall, one line below the other.
        for (int i = 0; i < 9; i++) for (int k = 0; k < 7; k++) { float z = 12.4f + k * .74f; if (Paint.Range(0, 1) < .86f) Paint.Block(V(-64.94f, Stage + Step + .8f + i * .42f, z), V(.04f, .08f, Paint.Range(.3f, .62f)), Night, rough: 0f); }
        Lamps((V(-65, Stage + 4f, 33), Vector3.Right), (V(-51, Stage + 4.8f, 35), Vector3.Left), (V(-65, Stage + Step + 3.8f, 16), Vector3.Right), (V(-56, Stage + Step + 3.8f, 11), Vector3.Back));
        Ribs(-65, -51, 11, 38, -8, 6, true);
        _m.Shine(V(-58, -8.4f, 24), V(-58, Stage - PitDeep, 22), 40f, 4f, new Color(.95f, 1f, .84f), 2f);
        Jug(V(-64, Stage, 35.2f));
        Jug(V(-64, Stage + Step, 12), true);
        _m.Close();
    }

    private void LastProcession()
    {
        const float low = Stage - 1.1f;
        _m.Open("LastProcession");
        _m.Shell(-50, -25, Stage - PitDeep, -8, 8, 22, Lime, new Hole[] { new('W', 15, 3, Stage + Step, 4), new('E', 15, 3, low, 4) }, floor: Surface.Straw, floorTint: Moss_, level: Stage);
        _m.Frame(V(-50, Stage + Step, 15), Pi / 2f);
        _m.Frame(V(-25, low, 15), -Pi / 2f, sign: Robe);
        // The stair from the door takes up the back of this landing, and the box of the last feather its corner.
        Crossing(3, V(-41.5f, Stage, 15), Vector3.Right, -1, 8.5f, 3.2f, rest: 7f, rack: 4.6f);
        _m.Ledge(-50, -47.2f, 13.3f, 16.7f, Stage, Stage + Step, sides: "ENS");
        _m.Stair(V(-44.4f, Stage, 15), V(-47.2f, Stage + Step, 15), 3.4f);
        // Behind the far arch the floor goes down to the last stair.
        _m.Ledge(-29.3f, -25, 8, 22, Stage - PitDeep, low, sides: "");
        _m.Stair(V(-25.2f, low, 15), V(-29.3f, Stage + Step, 15), 3.6f);
        foreach (int s in new[] { -1, 1 }) _m.Rail(V(-29.4f, Stage + Step, 15 + s * 2f), V(-29.4f, Stage + Step, 15 + s * 6.8f));
        // The last feather sits in a box of stone, and its lid has been scored.
        var box = V(-49.4f, Stage + 2.2f, 10.2f);
        foreach (int s in new[] { -1, 1 }) _m.Box(-50, -48.2f, Stage + 1.1f, Stage + 3.6f, box.Z + s * 1.05f - .15f, box.Z + s * 1.05f + .15f, Surface.Stone, Rough, "Walls", "NSET");
        _m.Box(-50, -48.2f, Stage + 3.4f, Stage + 3.7f, box.Z - 1.2f, box.Z + 1.2f, Surface.Stone, Rough, "Walls", "NSETB");
        _m.Box(-50, -48.2f, Stage, Stage + 1.3f, box.Z - 1.2f, box.Z + 1.2f, Surface.Stone, Rough, "Walls", "NSET");
        Wall("CapWall", V(-48.4f, Stage + 1.3f, box.Z), Pi / 2f, "cap", null, new Vector2(1.8f, 2.1f));
        Controls(3, V(-46.4f, Stage, 11.6f), box, Pi / 2f, V(-45.6f, Stage + 3.4f, 21.86f), Pi, 1f, () => Did("cap"));
        // Five of them walk ahead.
        for (int i = 0; i < 5; i++) Guard(V(-27.2f, low, i < 2 ? 9f + i * 2.3f : 14.2f + (i - 1) * 2.3f), Pi / 2f, i, 3f);
        Lamps((V(-46, Stage + 4f, 8), Vector3.Back), (V(-27, Stage + 4f, 8), Vector3.Back), (V(-27, Stage + 4f, 22), Vector3.Forward));
        Ribs(-50, -25, 8, 22, -8, 6);
        _m.Shine(V(-37, -8.4f, 12), V(-37, Stage - PitDeep, 15), 40f, 4f, new Color(.95f, 1f, .84f), 2f);
        Jug(V(-49, Stage, 21), true);
        _m.Close();
    }

    private void BurialStair()
    {
        const float low = Stage - 1.1f;
        _m.Open("BurialStair");
        _m.Shell(-24, -13.5f, Bed, -12, 12, 18, Rough, new Hole[] { new('W', 15, 3, low, 4), new('N', -15.5f, 3, Bed, 4) }, Surface.Stone);
        _m.Ledge(-24, -23.2f, 12, 18, Bed, low, sides: "E");
        _m.Stair(V(-18.2f, Bed, 15), V(-23.2f, low, 15), 6f);
        Lamps((V(-20, -15.4f, 18), Vector3.Forward), (V(-13.5f, Bed + 3.4f, 16), Vector3.Left));
        _m.Close();
        _m.Open("BurialWalk");
        _m.Shell(-17, -14, Bed, Bed + 4.4f, 7.5f, 11, Rough, new Hole[] { new('N', -15.5f, 3, Bed, 4), new('S', -15.5f, 3, Bed, 4) }, Surface.Stone);
        _m.Close();
    }
}
