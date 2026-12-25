using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Lighthouse;
using HeroQuest.Monastery;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Crypt;

// 15 Back of the carving, 21 Unmarked niche, 16 Gardener's rest, 17 Root crown, 18 The other side.
public partial class OvergrownCrypt
{
    // [texts]
    private const string FrontWords = "Five guards with their weapons drawn. The stone cutter has given all of them the same face: they are afraid.";
    private const string ShieldWords = "The back of the carving. The shields go on here, and every one of them is held towards the inside.";
    private const string BirdWords = "A bird of stone, its beak open by the width of a leaf. Above it five signs, and the middle one is worn from touching.";
    private const string CircleWords = "Five guards in a circle, shields up, and all of them look at the place where I stand. What they held in had the shape of a man.";
    // [/texts]

    /// <summary>From the front it shows five who attack. From behind one sees what they are holding.</summary>
    private void BackOfTheCarving()
    {
        _m.Open("BackOfTheCarving");
        _m.Shell(-30, -10, Bed, -13, -9, 6.5f, Lime, new Hole[] { new('S', -15.5f, 3, Bed, 4), new('E', 0, 3, Bed, 4), new('W', -3, 3, Bed, 4), new('N', -25, 3, Bed, 4) });
        _m.Frame(V(-15.5f, Bed, 6.5f), Pi);
        _m.Frame(V(-10, Bed, 0), -Pi / 2f, sign: Moss_);
        _m.Frame(V(-30, Bed, -3), Pi / 2f, sign: Robe);
        _m.Frame(V(-25, Bed, -9), 0);
        // The carving stands across the room. Its frame has broken out in the north.
        _m.Box(-21.6f, -20.4f, Bed, -13, -4.6f, 6.5f, Surface.Stone, Dressed, "Walls", "EWN");
        for (int i = 0; i < 6; i++) Paint.Block(V(-21f + Paint.Range(-.8f, .8f), Bed, -5.2f - i * .55f), V(.7f, .3f + .1f * (i % 3), .6f), Dressed * Paint.Range(.6f, .9f), i, rough: .04f);
        Relief(V(-20.38f, Bed + .5f, 1f), Pi / 2f, true, 1f);
        Relief(V(-21.62f, Bed + .5f, 1f), -Pi / 2f, false, 1f);
        _m.Put(new Sight { Name = "FrontSight", Words = FrontWords, Near = 2.4f }, V(-18.8f, Bed + .3f, 1));
        var on = Door("RestDoor", V(-30.5f, Bed, -3), true, Did("backing"));
        _m.Put(new Sight { Name = "ShieldSight", Words = ShieldWords, Near = 2.4f }, V(-23.6f, Bed + (Did("backing") ? .3f : -4f), 1));
        Wall("BackWall", V(-21.9f, Bed, 1f), Pi / 2f, "backing", () =>
        {
            on.Open();
            GetNode<Sight>("BackOfTheCarving/ShieldSight").Position = V(-23.6f, Bed + .3f, 1);
            Music.Sting("solved");
            Overlay.Whisper("Behind the plaster the shields go on. A bolt that ran through the wall has come loose with it.");
        }, new Vector2(9.4f, 4.2f));
        Crank("LatchCrank", V(-12f, Bed, 3.4f), Lang.Key("Open the hollow trunk"), () => { Mark("latch"); GetNode<Gate>("HollowTrunk/TrunkDoor15").Open(); Music.Sting("solved"); }).When = () => !Did("latch");
        Lamps((V(-16, Bed + 3.6f, -9), Vector3.Back), (V(-10, Bed + 3.6f, 5), Vector3.Left), (V(-27, Bed + 3.6f, 6.5f), Vector3.Forward), (V(-30, Bed + 3.6f, 2), Vector3.Right));
        _m.Shine(V(-13, -13.2f, 1), V(-20.4f, Bed + 2f, 1), 36f, 7f, new Color(1f, .97f, .84f), 2.2f);
        Ribs(-30, -10, -9, 6.5f, -13, 5);
        for (int i = 0; i < 4; i++) Root(Bark, .24f, .05f, V(-29f + i * 5f, -13, 6.2f), V(-28.4f + i * 5f, -16, 6.1f), V(-29f + i * 5f, -18.6f, 6.2f));
        Jug(V(-11, Bed, -8));
        Jug(V(-29, Bed, 5.6f), true);
        Rest("CarvingRest", V(-15.5f, Bed, 4.4f), 0, V(4, 3, 3));
        _m.Close();
    }

    /// <summary>
    /// Five figures side by side on a wall. From the front they hold weapons; from behind one sees the inner halves of
    /// their shields and what they lean against. +Z of the frame looks at the reader.
    /// </summary>
    private void Relief(Vector3 foot, float yaw, bool front, float k)
    {
        var at = new Transform3D(new Basis(Vector3.Up, yaw).Scaled(Vector3.One * k), foot);
        for (int i = 0; i < 5; i++)
        {
            Paint.At = at;
            float x = (i - 2) * 1.78f * (front ? 1f : -1f);
            var tint = Dressed * (front ? .74f : .66f);
            Paint.Block(V(x, 0, -.02f), V(1.1f, 2.1f, .3f), tint, taper: .3f, rough: .01f);
            Paint.Boulder(V(x, 2.46f, .06f), .33f, tint * 1.05f, 1.1f, 0f, 3, 9, true);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(V(x + s * .42f, 1.8f, .1f), V(x + s * (front ? .74f : .5f), front ? 2.3f : 1.1f, .26f), .2f, .2f, tint);
            if (front)
            {
                // A blade in every hand, and in the middle of each breast its sign.
                Paint.Beam(V(x + .74f, 2.2f, .3f), V(x + .9f, 3.5f, .3f), .1f, .06f, Paint("8f8a7c"));
                Paint.Beam(V(x + .58f, 2.34f, .3f), V(x + .98f, 2.28f, .3f), .08f, .08f, Brass);
            }
            else
            {
                Paint.Block(V(x, .5f, .2f), V(1.5f, 1.9f, .14f), Paint("8a4a34") * (i % 2 == 0 ? 1f : .86f), rough: .006f);
                Paint.Beam(V(x - .5f, 1.45f, .3f), V(x + .5f, 1.45f, .3f), .16f, .05f, Mason.Iron);
                Paint.Beam(V(x, .7f, .3f), V(x, 2.2f, .3f), .12f, .05f, Mason.Iron);
            }
            Paint.At = at * new Transform3D(new Basis(Vector3.Right, Pi / 2f), V(x, front ? 1.45f : 2.06f, front ? .17f : .3f));
            Paint.Ring(Vector3.Zero, .24f, .24f, Night, 14);
            Paint.Ring(Up(.01f), .18f, .18f, TheSink.Signs[i].SrgbToLinear() * .9f, 12);
        }
        Paint.At = at;
        Paint.Block(V(0, -.24f, .04f), V(9.6f, .24f, .5f), Slate, rough: .01f);
        Paint.Block(V(0, 3.7f, .04f), V(9.6f, .3f, .4f), Slate, rough: .01f);
        Paint.At = Transform3D.Identity;
    }

    /// <summary>21: the drums once more, as small as a music box, and a feather that covers the willow.</summary>
    private void UnmarkedNiche()
    {
        _m.Open("UnmarkedNiche");
        _m.Shell(-29, -15, Bed, Bed + 7f, -24, -10, Lime, new Hole[] { new('S', -25, 3, Bed, 4) });
        _m.Frame(V(-25, Bed, -10), Pi);
        var set = new LeafSet(0, 1);
        _watch += () => set.Tick(1f / Engine.PhysicsTicksPerSecond);
        // The small theatre on a table.
        var table = V(-21.6f, Bed, -21.4f);
        Paint.Block(table, V(4.6f, .9f, 1.7f), Dressed * .85f, rough: .015f);
        _m.Solid(table, V(4.6f, .9f, 1.7f));
        _m.Put(new LeafDrums { Name = "SmallDrums", Set_ = set, Size = .42f }, table + V(1.3f, 1.55f, -.1f), Pi / 2f);
        _m.Put(new LeafBoard { Name = "SmallBoard", Set_ = set, Size = .8f }, V(-21.6f, Bed + 3.7f, -23.9f));
        Crank("SmallFront", V(-24.4f, Bed, -18.8f), Lang.Key("Turn the front drum"), () => { set.TurnFront(); Sfx.Play("drum_turn", table + Up(1f), -4f, 1.6f); }).When = () => !Did("niche");
        Crank("SmallRear", V(-21.6f, Bed, -18.8f), Lang.Key("Turn the rear drum"), () => { set.TurnRear(); Sfx.Play("drum_turn", table + Up(1f), -4f, 1.8f); }).When = () => !Did("niche");
        // The bird: its tail feather slides over the last slit.
        var bird = V(-17.2f, Bed, -21.6f);
        Paint.Shaft(bird, bird + Up(1.3f), .5f, .4f, Dressed * .8f, 12);
        _m.Solid(bird, .55f, 1.4f);
        Paint.Boulder(bird + V(0, 1.95f, 0), .62f, Paint("b0a689"), 1.05f, 0f, 4, 12, true);
        Paint.Boulder(bird + V(0, 2.62f, .36f), .36f, Paint("b8ae92"), 1f, 0f, 4, 10, true);
        foreach (int s in new[] { -1, 1 }) { Paint.Shaft(bird + V(s * .16f, 2.72f, .62f), bird + V(s * .16f, 2.72f, .7f), .06f, .05f, Night, 8); Paint.Beam(bird + V(s * .5f, 2.2f, .1f), bird + V(s * .3f, 1.5f, -.7f), .5f, .12f, Paint("9c9278")); }
        Paint.Face(bird + V(-.14f, 2.66f, .66f), bird + V(.14f, 2.66f, .66f), bird + V(0, 2.6f, 1.06f), bird + Up(2f), Brass);
        var beak = _m.Put(new Node3D { Name = "Beak" }, bird + V(0, 2.54f, .62f));
        beak.Rotation = new Vector3(Did("niche") ? .8f : .1f, 0, 0);
        beak.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { Paint.Face(V(-.13f, 0, 0), V(.13f, 0, 0), V(0, -.02f, .36f), Up(1f), Brass * .8f); Paint.Face(V(-.13f, 0, 0), V(.13f, 0, 0), V(0, -.02f, .36f), -Up(1f), Brass * .7f); }) });
        var quill = _m.Put(new Node3D { Name = "Quill" }, bird + V(-.4f, 1.7f, -.4f));
        quill.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { Paint.Beam(Vector3.Zero, V(-1.7f, 0, 0), .06f, .05f, Brass); Leaf.Draw(Paint, Leaf.Willow, V(-1.9f, 0, .06f), .4f, Cream); }) });
        Crank("SmallQuill", V(-18.9f, Bed, -18.8f), Lang.Key("Push the feather"), () =>
        {
            set.Cover(set.Covered < 0 ? Leaf.Willow : -1);
            quill.CreateTween().TweenProperty(quill, "position:x", bird.X - (set.Covered < 0 ? .4f : 1.1f), .5f);
            Sfx.Play("feather_ring", quill.GlobalPosition, -6f, 1.3f);
        }).When = () => !Did("niche");
        var coffer = _m.Put(new Coffer { Name = "NicheCoffer", Id = "coffer_crypt_niche", Holds = new[] { "honey:2" } }, bird + V(0, Did("niche") ? 0f : -2f, 1.7f));
        // Five small birds in its shadow.
        for (int i = 0; i < 5; i++) { var p = bird + V(1f + .2f * (i % 2), .12f, -1.2f + i * .46f); Paint.Boulder(p, .13f, Paint(new[] { "b0a689", "9c9278" }[i % 2]), 1f, 0f, 2, 7, true); Paint.Boulder(p + V(-.08f, .15f, .04f), .08f, Paint("b8ae92"), 1f, 0f, 2, 6, true); }
        _m.Put(new Sight { Name = "BirdSight", Words = BirdWords, Near = 2f }, bird + V(.6f, .4f, 1.2f));
        for (int i = 0; i < Leaf.All; i++) Leaf.Plate(Paint, new Transform3D(new Basis(Vector3.Up, -Pi / 2f), V(-15.04f, Bed + 4.2f, -23f + i * 1.2f)), i, i == 2 ? .36f : .28f);
        set.Changed += () =>
        {
            if (Did("niche") || set.Letters != "C") return;
            Mark("niche");
            beak.CreateTween().TweenProperty(beak, "rotation:x", .8f, .5f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            coffer.CreateTween().TweenProperty(coffer, "position:y", Bed, .9f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            Music.Sting("solved");
            Overlay.Whisper("Only the ivy is lit. The stone bird opens its beak, and the floor below it gives back what it was hiding.");
        };
        Lamps((V(-29, Bed + 3.6f, -17), Vector3.Right), (V(-15, Bed + 3.4f, -14), Vector3.Left));
        Ribs(-29, -15, -24, -10, Bed + 7f, 4);
        Jug(V(-28, Bed, -23), true);
        Jug(V(-16, Bed, -11));
        _m.Close();
    }

    /// <summary>
    /// A fist of stone sits on the bud of the last span. Light frees the fist from its roots, and the greatsword the bud
    /// from the fist. Then the light has to go again.
    /// </summary>
    private void GardenersRest()
    {
        const float pit = Bed - 3f, edge = -40f, bank = -47f;
        _m.Open("GardenersRest");
        _m.Shell(-54, -31, pit, -11, -9, 6.5f, Lime, new Hole[] { new('E', -3, 3, Bed, 4), new('N', -50, 3, Crown, 4) }, floor: Surface.Straw, floorTint: Moss_, level: Bed);
        _m.Ledge(edge, -31, -9, 6.5f, pit, Bed, sides: "W");
        _m.Ledge(-54, bank, -9, 6.5f, pit, Crown, rim: false, sides: "E");
        _m.Stair(V(-46.2f, pit, 5f), V(edge, Bed, 5f), 2.8f);
        MossFloor(bank, edge, -8, 3, pit);
        _m.Frame(V(-31, Bed, -3), -Pi / 2f);
        _m.Frame(V(-50, Crown, -9), 0, sign: Robe);
        var fist = V(-38.6f, Bed, 1.4f);
        var lamp = _m.Put(new HoodLamp { Name = "RestLamp", Way = Vector3.Left, Foot = 1.7f, Hooded = true }, V(-32.4f, Bed + 1.7f, fist.Z));
        Plume("RestFeather", V(-31.8f, Bed + 3.4f, fist.Z + 1.7f), -Pi / 2f, lamp.Toggle, foot: Bed);
        var wrap = _m.Put(new RootWrap { Name = "RestWrap", R = 1.1f, High = 2.5f, BudAt = V(1.45f, 1.7f, 0), BudLooks = Vector3.Right }, fist);
        bool broken = Did("fist");
        if (broken) { wrap.Bound = () => true; wrap.Bud.Hidden = true; }
        var span = _m.Put(new RootSpan { Name = "RestSpan", To = V(edge - bank + .3f, Step, 0), BudAt = V(-1.4f, 1.7f, -(fist.Z + 3f)).Rotated(Vector3.Up, 0f), BudLooks = Vector3.Left, Bound = () => !Did("fist") }, V(edge + .15f, Bed, -3f), Pi);
        // The bud of the span sits inside the fist. Its frame is turned around, so what lies east has a negative x.
        if (!broken)
        {
            var glove = _m.Put(new StoneGlove { Name = "RestFist", Wrap = wrap, Size = 1.05f }, fist, Pi / 2f);
            span.Bud.Hidden = true;
            glove.Shattered += () =>
            {
                Mark("fist");
                (span.Bud.Hidden, wrap.Bud.Hidden) = (false, true);
                wrap.Bound = () => true;
                Music.Sting("solved");
                Overlay.Whisper("There was a bud under the stone. It feels the lamp, and stays where it is.");
            };
        }
        _m.Put(new Coffer { Name = "RestCoffer", Id = "coffer_crypt_rest", Holds = new[] { "apple:3" } }, V(-52.8f, Crown, 5f), Pi / 2f);
        _m.Put(new ArrowRack { Name = "RestRack", Fills = 30 }, V(-32.2f, Bed, -8f));
        _m.Put(new ArrowRack { Name = "CrownRack", Fills = 30 }, V(-53f, Crown, -7.6f));
        // Garden tools, and beds with nothing in them.
        for (int i = 0; i < 3; i++) { var p = V(-36.4f + i * 1.9f, Bed, -8.6f); Paint.Shaft(p, p + V(.1f, 2.1f, -.24f), .04f, .04f, Mason.Pine, 6); if (i == 0) Paint.Block(p + V(0, -.02f, .02f), V(.34f, .5f, .05f), Mason.Iron, rough: .004f); else Paint.Beam(p + V(-.25f, .06f, 0), p + V(.25f, .06f, 0), .06f, .16f, Mason.Iron); }
        Lamps((V(-34, Bed + 3.6f, 6.5f), Vector3.Forward), (V(-54, Crown + 3.6f, -5), Vector3.Right), (V(-42, Bed + 3f, -9), Vector3.Back));
        Ribs(-54, -31, -9, 6.5f, -11, 6);
        Jug(V(-32, Bed, 5.6f), true);
        foreach (float z in new[] { -1f, .2f }) Jug(V(-53, Crown, z), true);
        Rest("RestRest", V(-34, Bed, -3), Pi / 2f, V(4, 3, 5));
        Rest("CrownRest", V(-50, Crown, -6), 0, V(5, 3, 4));
        _m.Close();
    }

    // ---- the root crown ----------------------------------------------------------------------------------------------
    public static readonly Vector3 Middle = new(-50, Crown, -32);
    /// <summary>The wall, the inner edge of the walk, the edge of the island, and how much higher that is.</summary>
    public const float Ring = 20f, Walk = 14.5f, Isle = 7.5f, IsleHigh = 2f, Moat = 3f;
    public const int Hands = 3;
    /// <summary>In which direction a hand lies, seen from the middle.</summary>
    public static float HandTurn(int i) => .2f + i * Tau / 3f;
    /// <summary>Where the feather for a hand is. That of the last one is on the other side.</summary>
    public static float FeatherTurn(int i) => i == 2 ? HandTurn(2) + Pi : HandTurn(i) + .13f;

    public CrownPost[] Posts { get; } = new CrownPost[Hands];
    private Gardener Warden => GetNodeOrNull<BossRoom>("RootCrown/Lair")?.Boss as Gardener;

    private void RootCrown()
    {
        _m.Open("RootCrown");
        Neck(Middle, Ring, 1, 2f, .5f);
        Neck(Middle, Ring, 2, 2f, .5f);
        Drum(Middle, Ring, 14f, new[] { (Pi / 2f, 3.4f, 0f, 4.6f), (Pi, 3.4f, 0f, 4.6f) }, Paint("a89d82"), Paint("8f866e"), 56, 1.7f);
        Round(Middle, Walk, Ring + .5f, 1f, Flag, parts: 56);
        _m.Slab(Middle.X - Ring, Middle.X + Ring, Middle.Z - Ring, Middle.Z + Ring, Crown - Moat, 1f, Surface.Straw, Moss_);
        // The two edges of the moat. The one of the island gives no hold.
        for (int i = 0; i < 48; i++)
        {
            float a = (i + .5f) * Tau / 48f;
            Paint.Block(Middle + Radial(a) * (Walk + .15f) - Up(Moat), V(.5f, Moat - .02f, 2f), Foot1 * Paint.Range(.8f, 1.1f), -a, rough: .015f);
            var body = _m.Put(new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0 }, Middle + Radial(a) * (Walk + .4f), -a);
            body.AddToGroup("noclimb");
            VaultKit.Box(body, V(.7f, Moat - 1f, 2f), -Up(1f + (Moat - 1f) / 2f));
        }
        var isle = _m.Put(new StaticBody3D { Name = "Isle", CollisionLayer = Layers.World, CollisionMask = 0 }, Middle);
        isle.AddToGroup("noclimb");
        isle.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = Isle, Height = Moat + IsleHigh }, Position = Up((IsleHigh - Moat) / 2f) });
        for (int i = 0; i < 26; i++)
        {
            float a = i * Tau / 26f;
            for (int k = 0; k < 6; k++) Paint.Block(Middle + Radial(a + .06f * (k % 2)) * (Isle - .34f) + Up(-Moat + k * (Moat + IsleHigh - .06f) / 6f), V(.8f, (Moat + IsleHigh) / 6f, Tau * Isle / 26f * 1.03f), Dressed * Paint.Range(.62f, .84f), -a - .06f * (k % 2), rough: .02f);
        }
        Paint.Shaft(Middle + Up(IsleHigh - .3f), Middle + Up(IsleHigh), Isle - .1f, Isle - .1f, Paint("5a4a3a"), 40);
        Paint.Ring(Middle + Up(IsleHigh + .012f), Isle - .1f, .4f, Brass, 48);
        Paint.Ring(Middle + Up(IsleHigh + .016f), 2.9f, 2.9f, Night, 30);
        Paint.Ring(Middle + Up(.012f), Walk + .55f, .16f, Cream, 72);
        Paint.Ring(Middle + Up(.012f), Ring - .5f, .2f, Brass, 80);
        for (int i = 0; i < 20; i++) { float a = i * 2.4f; Tuft(Middle + Radial(a) * Paint.Range(8.4f, 13.6f) - Up(Moat), Paint.Range(.4f, .9f)); }
        // Two ramps lead back up from the moss. They run along the wall of the walk.
        foreach (float a0 in new[] { HandTurn(0) + 1.2f, HandTurn(1) + 1.35f })
        {
            const int steps = 16;
            const float turn = .52f;
            var ramp = _m.Put(new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0 }, Middle);
            ramp.AddToGroup("noclimb");
            for (int k = 0; k < steps; k++)
            {
                float t0 = k / (float)steps, t1 = (k + 1f) / steps, a = a0 + turn * t0, b = a0 + turn * t1;
                var hull = new System.Collections.Generic.List<Vector3>();
                foreach (var (t, y) in new[] { (a, t0), (b, t1) }) foreach (float r in new[] { Walk - 2.3f, Walk + .5f }) { hull.Add(Radial(t) * r + Up(-Moat + Moat * y)); hull.Add(Radial(t) * r - Up(Moat + .1f)); }
                ramp.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = hull.ToArray() } });
                Paint.Block(Middle + Radial((a + b) / 2f) * (Walk - .95f) - Up(Moat), V(2.7f, Moat * t1, turn / steps * (Walk + .6f) * 1.05f), Dressed * Paint.Range(.66f, .86f), -(a + b) / 2f, rough: .01f);
            }
            // A last slab leads onto the walk.
            float end = a0 + turn;
            var landing = _m.Put(new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0 }, Middle + Radial(end + .08f) * (Walk - .9f), -(end + .08f));
            landing.AddToGroup("noclimb");
            VaultKit.Box(landing, V(2.9f, Moat, 2.6f), -Up(Moat / 2f));
            Paint.Block(Middle + Radial(end + .08f) * (Walk - .9f) - Up(Moat), V(2.8f, Moat - .01f, 2.6f), Dressed * .8f, -(end + .08f), rough: .012f);
        }
        bool won = Did("warden");
        for (int i = 0; i < Hands; i++) Posts[i] = Post(i, won);
        foreach (float a in new[] { HandTurn(0) - .6f, HandTurn(1) + .62f, HandTurn(2) + .5f }) _m.Put(new ArrowRack { Fills = 30 }, Middle + Radial(a) * (Ring - .8f));
        for (int i = 0; i < 8; i++) { float a = .75f + i * Tau / 8f; if (Abs(AngleDifference(a, Pi / 2f)) < .2f || Abs(AngleDifference(a, Pi)) < .2f) continue; _m.Put(new Urn { Heart = i % 3 == 0 }, Middle + Radial(a) * (Ring - .9f)); }

        // Roots as thick as trees come down from the ceiling, spread out over the walls and end above the walk.
        for (int i = 0; i < 14; i++)
        {
            float a = (i + .5f) * Tau / 14f;
            var top = Middle + Up(14f);
            Root(i % 2 == 0 ? Old : Bark, .55f, .12f, top + Radial(a) * 3f, top + Radial(a + .1f) * 10f - Up(.8f), top + Radial(a) * (Ring - .5f) - Up(1.8f), top + Radial(a - .04f) * (Ring - .2f) - Up(5f), top + Radial(a + .05f) * (Ring - .1f) - Up(8f));
        }
        _m.Box(Middle.X - Ring - 1f, Middle.X + Ring + 1f, Crown + 14f, Crown + 15f, Middle.Z - Ring - 1f, Middle.Z + Ring + 1f, Surface.Boards, Tar, "Walls", "B");
        Door("CrownGate", Middle + V(0, 0, Ring + 1f), false, true);
        Door("CrownExit", Middle + V(-Ring - 1f, 0, 0), true, false);
        _m.Put(new BossRoom { Name = "Lair", Scene = "res://scenes/Gardener.tscn", Size = V(37, 7, 37), BossAt = Up(IsleHigh), BossYaw = 180f, Entrance = "../CrownGate", Exit = "../CrownExit", Id = Prefix + "warden" }, Middle);
        if (won)
            // Only the chain is left, and the hole into which it goes.
            for (int i = 0; i < 3; i++) for (int k = 0; k < 9; k++) { float a = HandTurn(i); var p = Middle + Radial(a) * (5.4f - k * .58f) + Up(IsleHigh + .08f); var u = Radial(a) * .24f; var v = (k % 2 == 0 ? Vector3.Up * .1f : Radial(a + Pi / 2f) * .13f); foreach (int s in new[] { -1, 1 }) Paint.Shaft(p - u + v * s, p + u + v * s, .05f, .05f, Mason.Iron, 6); }
        for (int i = 0; i < 7; i++) { float a = .62f + i * Tau / 7f; _m.Sconce(Middle + Radial(a) * (Ring - .1f) + Up(4.6f), -Radial(a), 11f, 1.7f); }
        _m.Shine(Middle + V(3, 13.4f, 2), Middle + Up(2f), 34f, 11f, new Color(1f, .95f, .8f), 2.2f);
        _m.Shine(Middle + V(-9, 13.4f, 8), Middle + V(-13, 0, 10), 32f, 6f, new Color(.9f, 1f, .84f), 1.7f);
        _m.Shine(Middle + V(9, 13.4f, -8), Middle + V(13, 0, -10), 32f, 6f, new Color(.9f, 1f, .84f), 1.7f);
        for (int i = 0; i < 4; i++) { float a = 1.15f + i * 1.31f; Pall(Middle + Radial(a) * (Ring - .06f) + Up(10.6f), Atan2(-Cos(a), -Sin(a)), 1.8f, 5.4f, Vermilion); }
        _m.Close();
    }

    /// <summary>One hand of the warden: the stone glove on the island, a span to it, and the lamp that can only light one of the two.</summary>
    private CrownPost Post(int i, bool won)
    {
        float a = HandTurn(i);
        var out_ = Radial(a);
        var side = Radial(a + Pi / 2f);
        var post = new CrownPost { Name = $"Post{i + 1}", Index = i };
        var glove = Middle + out_ * 5.2f + Up(IsleHigh);
        post.High = glove + out_ * .95f + Up(1.9f);
        post.Low = Middle + out_ * (Walk + .5f) + side * 1.95f + Up(.75f);
        post.Lamp = Ray($"CrownLamp{i + 1}", Middle + out_ * (Ring - .8f) + side * .9f + Up(5.2f), Vector3.Down);
        // The bracket of the lamp, high enough to walk below it.
        Paint.Beam(Middle + out_ * (Ring + .1f) + side * .9f + Up(5.6f), post.Lamp.Position + Up(.1f), .16f, .16f, Mason.Iron);
        post.Wrap = _m.Put(new RootWrap { Name = $"HighRoots{i + 1}", R = 1.15f, High = 2.7f, BudAt = (post.High - glove).Rotated(Vector3.Up, 0f), BudLooks = post.Lamp.Position - post.High, Bound = () => won || post.Glove.Broken }, glove);
        post.Glove = _m.Put(new StoneGlove { Name = $"Glove{i + 1}", Wrap = post.Wrap, Size = 1.12f, Chain = V(0, -.6f, -3f) }, glove, Atan2(out_.X, out_.Z));
        if (won) post.Glove.Remove();
        var foot = Middle + out_ * (Walk + .2f);
        float across = Atan2(out_.Z, -out_.X);
        Vector3 L(Vector3 w) => w.Rotated(Vector3.Up, -across);
        post.Span = _m.Put(new RootSpan { Name = $"CrownSpan{i + 1}", To = V(Walk - Isle + .45f, IsleHigh, 0), Wide = 2.6f, BudAt = L(post.Low - foot), BudLooks = L(post.Lamp.Position - post.Low) }, foot, across);
        Paint.Shaft(post.Low with { Y = Crown }, post.Low - Up(.3f), .16f, .12f, RootPale, 8);
        // The feather that turns it. For the last hand it hangs on the far side of the crown, and a pipe leads around the wall.
        float at = FeatherTurn(i);
        var plume = Middle + Radial(at) * (Ring - .7f) + Up(3.2f);
        post.Feather = _m.Put(new Feather { Name = $"CrownFeather{i + 1}", Size = 1.35f }, plume, Atan2(-Cos(at), -Sin(at)));
        Paint.Beam(Middle + Radial(at) * (Ring + .1f) + Up(2.3f), plume - Up(.9f), .14f, .14f, Mason.Iron);
        if (i == 2)
        {
            var glass = new Painter(761);
            const int n = 40;
            Vector3 G(int k) => Middle + Radial(Lerp(at, at - Pi, k / (float)n)) * (Ring - .25f) + Up(6.6f);
            for (int k = 0; k < n; k++) glass.Shaft(G(k), G(k + 1), .11f, .11f, Colors.White, 7);
            glass.Shaft(plume + Up(.8f), G(0), .1f, .1f, Colors.White, 7);
            glass.Shaft(G(n), post.Lamp.Position + Up(.4f), .1f, .1f, Colors.White, 7);
            post.Pipe = _m.Put(new MeshInstance3D { Name = "IvyPipe", Mesh = glass.Bake(Look), MaterialOverride = Leaf.Glass(Leaf.Ivy, false), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, Vector3.Zero);
            foreach (float t in new[] { at, at - Pi }) Leaf.Plate(Paint, new Transform3D(new Basis(Vector3.Up, Atan2(-Cos(t), -Sin(t))), Middle + Radial(t) * (Ring - .1f) + Up(7.7f)), Leaf.Ivy, .5f);
        }
        if (i == 1 && !won)
        {
            // Its lamp leaks: a second ray falls on the low bud whatever the lamp does. An axe drops the shutter.
            post.Leak = Ray("CrownLeak", post.Lamp.Position - Up(.45f), post.Low - post.Lamp.Position + Up(.45f), true);
            var bolt = Middle + Radial(a - .16f) * (Ring - 1.5f);
            post.Tie = _m.Put(new RopeTie { Name = "CrownTie", Reach = post.Lamp.Position - bolt, Called = Lang.Key("Old Rope") }, bolt);
        }
        int me = i;
        post.Feather.When = () => Warden is { } boss ? boss.Takes(me) : won;
        post.Feather.Struck += () => { post.Turn(); Warden?.Bare(me); };
        post.Glove.Shattered += () => Warden?.Lose(me);
        _m.Put(post, Vector3.Zero);
        return post;
    }

    // ---- the end -----------------------------------------------------------------------------------------------------
    /// <summary>
    /// A stair winds around a pillar, and while the hero climbs, the upper half of the carving on it turns. At the top both
    /// halves meet.
    /// </summary>
    private void TheOtherSide()
    {
        const float r = 9.5f, high = 8.4f, pillar = 3.5f;
        var c = V(-85, Crown, -32);
        _m.Open("TheOtherSide");
        Neck(c, r, 0, 2.6f);
        Drum(c, r, 14f, new[] { (0f, 3.4f, 0f, 4.6f), (0f, 3.4f, high, 4.4f) }, Paint("a89d82"), Paint("8f866e"), 40, 1.7f);
        _m.Box(c.X - r - 1f, c.X + r + 1f, Crown - 1f, Crown, c.Z - r - 1f, c.Z + r + 1f, Surface.Flags, Flag, "Floors", "T");
        _m.Box(c.X - r - 1f, c.X + r + 1f, Crown + 14f, Crown + 15f, c.Z - r - 1f, c.Z + r + 1f, Surface.Boards, Tar, "Walls", "B");
        // One whole turn from the door, and the landing above it.
        const float r0 = pillar + 1.7f, r1 = r - .05f, from = .34f, to = Tau - .5f;
        var stair = _m.Put(new StaticBody3D { Name = "RingStair", CollisionLayer = Layers.World, CollisionMask = 0 }, c);
        stair.AddToGroup("noclimb");
        void Tread(float a0, float a1, float y0, float y1, float thick)
        {
            var hull = new System.Collections.Generic.List<Vector3>();
            foreach (var (t, y) in new[] { (a0, y0), (a1, y1) }) foreach (float q in new[] { r0, r1 + .2f }) { hull.Add(Radial(t) * q + Up(y)); hull.Add(Radial(t) * q + Up(Max(-.1f, y - thick))); }
            stair.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = hull.ToArray() } });
        }
        for (int i = 0; i < 32; i++) Tread(Lerp(from, to, i / 32f), Lerp(from, to, (i + 1f) / 32f), high * i / 32f, high * (i + 1f) / 32f, .5f);
        for (int i = 0; i < 4; i++) Tread(to + (.84f) * i / 4f - .005f, to + .84f * (i + 1) / 4f + .005f, high, high, .5f);
        int steps = RoundToInt(high / .19f);
        for (int i = 0; i < steps; i++)
        {
            float t = (i + .5f) / steps, a = Lerp(from, to, t), y = high * t;
            Paint.Beam(c + Radial(a) * r0 + Up(y - .16f), c + Radial(a) * r1 + Up(y - .16f), (to - from) / steps * r * 1.02f, .34f, Dressed * Paint.Range(.7f, .9f), Radial(a).Cross(Vector3.Up));
            if (i % 5 == 0) { float b = Lerp(from, to, Min(1f, (i + 5.5f) / steps)), yb = high * Min(1f, (i + 5.5f) / steps); Paint.Shaft(c + Radial(a) * (r0 + .1f) + Up(y - .1f), c + Radial(a) * (r0 + .1f) + Up(y + .95f), .05f, .045f, Mason.Iron, 6); Paint.Shaft(c + Radial(a) * (r0 + .1f) + Up(y + .92f), c + Radial(b) * (r0 + .1f) + Up(yb + .92f), .035f, .035f, Mason.Rope, 5); }
        }
        for (int i = 0; i < 6; i++) Paint.Beam(c + Radial(to + .07f + i * .14f) * r0 + Up(high - .17f), c + Radial(to + .07f + i * .14f) * r1 + Up(high - .17f), 1.35f, .36f, Dressed * Paint.Range(.76f, .92f), Radial(to + .07f + i * .14f).Cross(Vector3.Up));
        Paint.Shaft(c + Radial(to + .9f) * (r0 + .1f) + Up(high), c + Radial(to + .9f) * (r0 + .1f) + Up(high + 1f), .06f, .05f, Mason.Iron, 6);

        // The pillar. Its lower half stands, its upper half turns; the guards stand on both.
        _m.Solid(c, pillar, 13.9f);
        const float cut = 9.4f, foot = 6.6f;
        Paint.Shaft(c, c + Up(foot), pillar, pillar - .1f, Dressed * .7f, 30);
        Paint.Shaft(c + Up(12.6f), c + Up(14f), pillar - .1f, pillar + .5f, Dressed * .7f, 30);
        // Roots wind up its foot, to where the shields begin.
        for (int i = 0; i < 9; i++)
        {
            float a = i * Tau / 9f, turn = i % 2 == 0 ? .5f : -.4f, top = 4.2f + 1.9f * PosMod(i * .37f, 1f);
            Root(i % 3 == 0 ? RootPale * .8f : Bark, .24f, .05f, c + Radial(a) * (pillar + 1.1f) - Up(.2f), c + Radial(a + turn * .2f) * (pillar + .12f) + Up(.7f), c + Radial(a + turn * .6f) * (pillar + .04f) + Up(top * .55f), c + Radial(a + turn) * (pillar + .02f) + Up(top));
        }
        void Half(Transform3D at, bool upper)
        {
            // Five guards around the drum, face outwards, shields before them. cut goes through their breasts.
            for (int i = 0; i < 5; i++)
            {
                float a = i * Tau / 5f + .3f;
                Paint.At = at * new Transform3D(new Basis(Vector3.Up, Pi / 2f - a), Radial(a) * (pillar - .16f));
                var tint = Dressed * (.86f + .05f * (i % 2));
                var sign = TheSink.Signs[i].SrgbToLinear();
                if (!upper)
                {
                    Paint.Block(V(0, foot, .1f), V(1.9f, cut - foot - .02f, .5f), tint, taper: .2f, rough: .012f);
                    Paint.Block(V(0, foot + .5f, .5f), V(1.7f, cut - foot - .52f, .16f), Paint("8a4a34"), rough: .006f);
                    foreach (int s in new[] { -1, 1 }) Paint.Block(V(s * .82f, foot + .5f, .54f), V(.1f, cut - foot - .52f, .2f), Brass, rough: .004f);
                    for (int k = 0; k < 5; k++) { float t0 = Pi + k * Pi / 5f, t1 = Pi + (k + 1) * Pi / 5f; Paint.Face(V(0, cut - .02f, .6f), V(Cos(t0) * .55f, cut - .02f + Sin(t0) * .55f, .6f), V(Cos(t1) * .55f, cut - .02f + Sin(t1) * .55f, .6f), Vector3.Zero, sign); }
                }
                else
                {
                    Paint.Block(V(0, cut, .1f), V(1.5f, 1.2f, .5f), tint, taper: .34f, rough: .012f);
                    Paint.Block(V(0, cut, .5f), V(1.7f, .5f, .16f), Paint("8a4a34"), rough: .006f);
                    foreach (int s in new[] { -1, 1 }) Paint.Block(V(s * .82f, cut, .54f), V(.1f, .5f, .2f), Brass, rough: .004f);
                    for (int k = 0; k < 5; k++) { float t0 = k * Pi / 5f, t1 = (k + 1) * Pi / 5f; Paint.Face(V(0, cut + .01f, .6f), V(Cos(t0) * .55f, cut + .01f + Sin(t0) * .55f, .6f), V(Cos(t1) * .55f, cut + .01f + Sin(t1) * .55f, .6f), Vector3.Zero, sign); }
                    Paint.Boulder(V(0, cut + 1.6f, .3f), .48f, tint, 1.1f, 0f, 4, 12, true);
                    Paint.Face(V(-.27f, cut + 1.86f, .74f), V(.27f, cut + 1.86f, .74f), V(0, cut + 1.24f, .8f), Vector3.Zero, Cream);
                    Paint.Face(V(-.27f, cut + 1.86f, .74f), V(0, cut + 1.24f, .8f), V(0, cut + 1.5f, .3f), Vector3.Zero, Cream * .8f);
                    Paint.Face(V(.27f, cut + 1.86f, .74f), V(0, cut + 1.24f, .8f), V(0, cut + 1.5f, .3f), Vector3.Zero, Cream * .8f);
                    for (int k = 0; k < 14; k++) Paint.Shaft(V(Cos(k * Tau / 14f) * .62f, cut + 1.62f + Sin(k * Tau / 14f) * .62f, .12f), V(Cos((k + 1) * Tau / 14f) * .62f, cut + 1.62f + Sin((k + 1) * Tau / 14f) * .62f, .12f), .045f, .045f, Gold, 5);
                }
                Paint.At = Transform3D.Identity;
            }
        }
        Paint.Shaft(c + Up(foot), c + Up(cut - .03f), pillar - .24f, pillar - .24f, Dressed * .62f, 30);
        Half(new Transform3D(Basis.Identity, c), false);
        var upper = _m.Put(new Node3D { Name = "UpperHalf" }, c);
        upper.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { Paint.Shaft(Up(cut + .03f), Up(12.6f), pillar - .24f, pillar - .24f, Dressed * .66f, 30); Half(Transform3D.Identity, true); }) });
        float turned = Over ? 1f : 0f;
        _watch += () =>
        {
            if (Hero(this) is not { } hero) return;
            var off = hero.GlobalPosition - c;
            if (Abs(off.X) > r + 1f || Abs(off.Z) > r + 1f) return;
            // As far as he has climbed. It never turns back.
            float now = Clamp(off.Y / (high - .1f), 0f, 1f);
            if (now > turned) turned = MoveToward(turned, now, .8f / Engine.PhysicsTicksPerSecond);
            upper.Rotation = new Vector3(0, 2.2f * (1f - turned), 0);
            if (Over || turned < 1f || !hero.IsOnFloor()) return;
            GameState.Finish(Story);
            _upDoor.Open();
            Music.Sting("breath_taken");
            Sfx.Play("stone_lock", c + Up(cut));
            Hero(this).Rumble(.4f);
            Sfx.Play("sink_fall", c + Up(4f));
            Overlay.Announce("They Look Inwards", "Both halves meet. Five guards, and their shields are turned towards what they guard.");
        };
        // Out: through a door over the entrance, onto the old road.
        float land = to + .42f;
        var gate = c + Radial(0f) * (r + .5f) + Up(high);
        _upDoor = Door("RoadDoor", gate + V(.6f, 0, 0), true, Over);
        // Between the round wall and the frame of this door: two sides that reach behind the round wall, a ceiling a little below
        // its stones, and the wall of the way out as one sees it from the landing.
        const float over = 4.36f;
        float back = c.X + r - .2f, face = c.X + r + .5f, sill = Crown + high;
        foreach (int s in new[] { -1, 1 })
        {
            _m.Box(back, face, sill - .5f, sill + over, c.Z + (s < 0 ? -2.7f : 1.7f), c.Z + (s < 0 ? -1.7f : 2.7f), Surface.Stone, Rough, "Walls", s < 0 ? "WS" : "WN");
            _m.Box(face, face + .5f, sill, sill + over, c.Z + (s < 0 ? -1.7f : 1.5f), c.Z + (s < 0 ? -1.5f : 1.7f), Surface.Stone, Rough, "", "W");
        }
        _m.Box(face, face + .5f, sill + 4f, sill + over, c.Z - 1.5f, c.Z + 1.5f, Surface.Stone, Rough, "", "W");
        _m.Box(back + .22f, face, sill + over, sill + over + .3f, c.Z - 1.7f, c.Z + 1.7f, Surface.Stone, Rough, "Walls", "WB");
        _m.Put(new Portal { Name = "WayUp", Scene = Outside, Arrival = "CryptRoad", Size = V(1f, 3, 3) }, gate + V(2f, 0, 0));
        _m.Shell(c.X + r + 1f, c.X + r + 2.8f, Crown + high, Crown + high + 4.4f, c.Z - 1.8f, c.Z + 1.8f, Rough, new Hole[] { new('W', c.Z, 3, Crown + high, 4) }, Surface.Stone);
        _m.Put(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(3.6f, 4.4f), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(.86f, 1f, .78f) * 1.2f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, gate + V(2.25f, 2.2f, 0), -Pi / 2f);
        _m.Put(new Sight { Name = "CircleSight", Words = CircleWords, Near = 2.2f }, c + Radial(land - .5f) * (r0 + 1.2f) + Up(high + .3f));
        Lamps((c + Radial(1.2f) * (r - .1f) + Up(5.4f), -Radial(1.2f)), (c + Radial(2.9f) * (r - .1f) + Up(7.6f), -Radial(2.9f)), (c + Radial(4.6f) * (r - .1f) + Up(10f), -Radial(4.6f)), (c + Radial(5.9f) * (r - .1f) + Up(12f), -Radial(5.9f)));
        _m.Shine(c + V(5, 13.6f, 5), c + V(6, high, 0), 36f, 7f, new Color(.95f, 1f, .84f), 2f);
        Jug(c + V(-4.6f, 0, 6.6f), true);
        Rest("SideRest", c + V(r - 1.6f, 0, 0), Pi / 2f, V(3, 3, 3));
        _m.Close();
    }

    private Gate _upDoor;
}

/// <summary>What belongs to one hand of the Gardener: its lamp, two buds in its light, the glove, the span and the feather.</summary>
public partial class CrownPost : Node3D
{
    /// <summary>Seconds a lamp stays turned up.</summary>
    public const float Rest = 13f;
    public int Index;
    public PilotLamp Lamp, Leak;
    public RootWrap Wrap;
    public RootSpan Span;
    public StoneGlove Glove;
    public Feather Feather;
    public RopeTie Tie;
    public MeshInstance3D Pipe;
    /// <summary>Where the two buds are.</summary>
    public Vector3 Low, High;
    /// <summary>Seconds until the lamp falls back.</summary>
    public float Left { get; private set; }
    public bool Raised => Left > 0f;
    private float _place;
    private OmniLight3D _petals;

    public override void _Ready()
    {
        _petals = VaultKit.Light(this, High + Up(.6f), new Color("ff6a4a"), 6f, 0f);
        Pose();
    }

    public void Turn()
    {
        Left = Rest;
        Sfx.Play("lamp_hood", Lamp.GlobalPosition, 0f, 1.2f);
        if (Pipe != null) Pipe.MaterialOverride = Leaf.Glass(Leaf.Ivy, true);
    }

    public void Fall()
    {
        Left = 0f;
        Sfx.Play("lamp_hood", Lamp.GlobalPosition, 0f, .8f);
        if (Pipe != null) Pipe.MaterialOverride = Leaf.Glass(Leaf.Ivy, false);
    }

    /// <summary>Marks the hand that has just struck.</summary>
    public void Mark(bool on) => _petals.LightEnergy = on ? 2.4f : 0f;

    private void Pose()
    {
        var way = (Low - Lamp.Position).Normalized().Slerp((High - Lamp.Position).Normalized(), _place);
        Lamp.Way = way;
        // The housing was built looking down.
        Lamp.Basis = Light.Toward(way) * Light.Toward(Vector3.Down).Inverse();
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (Left > 0f && (Left -= dt) <= 0f) Fall();
        if (Leak != null) Leak.Lit = Tie is not { Cut: true };
        // Without the hand there is nothing left on which the bud could sit.
        Wrap.Bud.Hidden = Glove.Broken;
        float want = Raised ? 1f : 0f;
        if (_place == want) return;
        _place = MoveToward(_place, want, dt * 2.6f);
        Pose();
    }
}
