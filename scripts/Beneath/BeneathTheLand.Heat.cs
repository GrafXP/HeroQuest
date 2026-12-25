using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Crypt;
using HeroQuest.Dungeon;
using HeroQuest.Foes;
using HeroQuest.Forge;
using HeroQuest.Lighthouse;
using HeroQuest.Mill;
using HeroQuest.Monastery;
using HeroQuest.Player;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Beneath;

// The heat: 08 Last orchard, 09 The sunken sun, 10 Bell of glass, 11 Hot spout, 21 Root of the bell.
public partial class BeneathTheLand
{
    // [texts]
    private const string OrchardWords = "Somebody has planted trees here, in rows, where no sun ever was. They have waited for it all the same.";
    private const string SunWords = "The mirror sends the ray into a prism, and the prism splits it: one half goes up to the curtain, the other half down to the bridge. On the lower way stands a slate, and it has swung aside.";
    private const string BellWords = "A bell of glass, as tall as a house. A single root in the roof holds it. The ray goes past it, by an arm's length.";
    private const string FeedWords = "Bellows as big as a cart, tied down with a tarred line. They only stay flat as long as somebody stands on the tread, and the lever for the iron is at the other end of the room.";
    // [/texts]

    /// <summary>08: three hounds around a lamp, and a wall with a crack behind it.</summary>
    private void LastOrchard()
    {
        _m.Open("LastOrchard");
        _m.Shell(21, 41, 0, 9, -9, 9, Stone, new Hole[] { new('W', 0, 3, 0, 4), new('E', 0, 3, 0, 4), new('E', -6, 1.2f, 1.6f, 1.4f) }, floorTint: Paint("4a4248"), floor: Surface.Straw);
        _m.Frame(V(21, 0, 0), Pi / 2f);
        _m.Frame(V(41, 0, 0), -Pi / 2f, sign: Hot.SrgbToLinear());
        bool fought = Did("hounds"), lit = Did("orchard");
        var way = Door("OrchardGate", V(41.5f, 0, 0), true, fought);
        // The lamp stands before a wall of its own.
        foreach (int s in new[] { -1, 1 }) { Paint.Block(V(24.6f, 0, -6f + s * 1.75f), V(.9f, 4.2f, .7f), Dressed * .8f, rough: .02f); _m.Solid(V(24.6f, 0, -6f + s * 1.75f), V(.9f, 4.2f, .7f)); }
        Paint.Block(V(24.6f, 3.4f, -6f), V(.9f, .9f, 4.4f), Dressed * .7f, rough: .02f);
        _m.Solid(V(24.6f, 3.4f, -6f), V(.8f, 5.6f, 4.2f));
        _m.Solid(V(22.8f, 0, -3.9f), V(3.4f, 9f, .5f));
        _m.Solid(V(22.8f, 0, -8.6f), V(3.4f, 9f, .9f));
        for (int i = 0; i < 6; i++) Paint.Block(V(22.7f, i * 1.5f, -3.9f), V(3.5f, 1.46f, .5f), Rough * Paint.Range(.8f, 1.1f), rough: .02f);
        for (int i = 0; i < 4; i++) Paint.Block(V(24.6f, 4.3f + i * 1.2f, -6f), V(.8f, 1.18f, 4.6f), Rough * Paint.Range(.8f, 1.1f), rough: .02f);
        var ray = _m.Put(new PilotLamp { Name = "SunkenLamp", Way = Vector3.Right, Lit = lit }, V(22.6f, 2.3f, -6f));
        if (!lit)
        {
            var wall = _m.Put(new Scored { Name = "OrchardWall", Size = new Vector2(2.8f, 3.4f), Thick = .5f }, V(24.6f, 0, -6f), Pi / 2f);
            wall.Broken += () => { Mark("orchard"); ray.Lit = true; Music.Sting("solved"); Overlay.Whisper("Behind the wall somebody has kept a lamp. Its ray goes over the dead trees and through a window that you had not noticed."); };
        }
        _m.Put(new VaultProp { Name = "OrchardFire", Prop = "Brazier", LightRange = 11f }, V(27.4f, 0, -3.6f));
        if (!fought)
        {
            Foe[] pack = null;
            bool woken = false;
            _watch += () =>
            {
                if (Did("hounds") || Hero(this) is not { } hero) return;
                bool inside = hero.GlobalPosition.X is > 22.4f and < 41f && Abs(hero.GlobalPosition.Z) < 9f && hero.GlobalPosition.Y is > -1f and < 9f && hero.Hearts > 0;
                if (!inside) { if (pack != null && hero.GlobalPosition.X < 20f) { foreach (var f in pack) if (IsInstanceValid(f)) f.QueueFree(); (pack, woken) = (null, false); } return; }
                pack ??= new[] { V(36, .05f, -4.6f), V(37.4f, .05f, 1f), V(35.4f, .05f, 5.8f) }.Select(p => Foe.Put(GetNode("LastOrchard"), "gloomhound", p, Pi / 2f)).ToArray();
                if (!woken && hero.GlobalPosition.X > 24.4f) { woken = true; foreach (var f in pack) f.Provoke(); }
                if (pack.Any(f => IsInstanceValid(f) && f.Health > 0)) return;
                Solve("hounds", way);
                Overlay.Whisper("It is quiet. The wall behind the lamp has a mark on it: a sword, and a crack.");
            };
        }
        // Dead trees in rows, bound to posts that somebody has cut for them.
        foreach (var (x, z) in new[] { (28.6f, 6.4f), (32.6f, 6.6f), (36.6f, 6.4f), (30.8f, 3.2f), (34.8f, 3.4f), (31f, -8f), (35f, -7.9f), (38.8f, -8.1f), (33f, -3f), (37.2f, -2.9f) })
        {
            float h = Paint.Range(3.4f, 4.6f);
            var foot = V(x, 0, z);
            var lean = V(Paint.Range(-.4f, .4f), h, Paint.Range(-.4f, .4f));
            if (z is < -2f and > -4f) h *= .5f;
            Paint.Shaft(foot, foot + lean * .5f, .24f, .17f, Paint("5a5160") * Paint.Range(.8f, 1.1f), 7);
            if (z is not (< -2f and > -4f))
            {
                Paint.Shaft(foot + lean * .5f, foot + lean, .17f, .09f, Paint("5a5160"), 7);
                for (int i = 0; i < 6; i++) { float a = i * 1.1f + x; var from = foot + lean * (.5f + .08f * i); var tip = from + Radial(a) * Paint.Range(.8f, 1.5f) + Up(Paint.Range(.3f, 1f)); Paint.Shaft(from, tip, .07f, .02f, Paint("6a6070"), 5); Paint.Shaft(tip, tip + Radial(a + .7f) * .5f + Up(.2f), .025f, .008f, Paint("6a6070"), 4); }
            }
            _m.Solid(foot, .24f, 2.2f);
            Paint.Shaft(foot + V(.4f, 0, .1f), foot + V(.34f, 1.5f, .1f), .05f, .04f, Mason.Pine * .7f, 5);
            for (int i = 0; i < 4; i++) Paint.Boulder(foot + Radial(i * 1.7f) * .4f, .2f, Paint("4a4248"), .5f, 0f, 2, 6);
        }
        _m.Put(new Sight { Name = "OrchardSight", Words = OrchardWords, Near = 1.8f }, V(29.8f, .3f, 4.6f));
        Tendril(.3f, V(41, 7f, 6), V(39.6f, 5.6f, 6.4f), V(40.4f, 3f, 7), V(39.8f, .2f, 7.4f));
        Tendril(.24f, V(30, 9f, 9), V(30.6f, 6.6f, 8.2f), V(29.8f, 4.4f, 8.7f));
        Stalactites(26, 40, -8, 8, 9, 14, 1.2f);
        Glimmers((V(21, 3.6f, 5), Vector3.Right), (V(33, 3.8f, 9), Vector3.Forward), (V(41, 3.6f, 4.6f), Vector3.Left), (V(33, 4.4f, -9), Vector3.Back));
        Jug(V(22, 0, 8), true);
        Jug(V(40, 0, 8), true);
        Jug(V(40, 0, -8));
        Rest("OrchardRest", V(22.4f, 0, 0), -Pi / 2f, V(2.6f, 3, 5));
        _m.Close();
    }

    private static readonly Vector3 Prism = new(50, 2.4f, 5), CurtainBud = new(58, 6.4f, -8.6f), SpanBud = new(53.5f, .35f, 1.4f);
    /// <summary>The upper half of the split ray goes on through a window into the room of the bell.</summary>
    private static readonly Vector3 BellMirrorAt = Prism + (CurtainBud - Prism) * (17.6f / 13.6f);

    /// <summary>09: one ray for a curtain and a bridge. The lower half of it has to be taken away again.</summary>
    private void SunkenSun()
    {
        _m.Open("SunkenSun");
        const float x0 = 42, x1 = 62, near = 47, far = 54, up = 1.6f, deep = -9f;
        _m.Shell(x0, x1, deep, 10, -9, 9, Stone, new Hole[] { new('W', 0, 3, 0, 4), new('W', -6, 1.2f, 1.6f, 1.4f), new('N', 58, 3, up, 4), new('N', 58, 3.4f, 6.05f, 1.6f) }, floor: Surface.Stone, floorTint: Night, level: 0f);
        _m.Frame(V(x0, 0, 0), Pi / 2f);
        _m.Frame(V(58, up, -9), 0, sign: Hot.SrgbToLinear());
        _m.Ledge(x0, near, -9, 9, deep, 0f, tint: Flag);
        _m.Ledge(far, x1, -9, 9, deep, up, tint: Flag, rim: false);
        Deep(V((near + far) / 2f, deep + 1.4f, 0), V(far - near, 2.4f, 18));
        var mirror = _m.Put(new Mirror { Name = "SunMirror", Faces = new[] { Light.Between(Vector3.Right, V(0, 1, 0)), Light.Between(Vector3.Right, V(0, .1f, 11f)) }, Size = .9f }, V(50, 2.3f, -6));
        // Whoever has been behind the curtain finds the mirror as he has left it. Otherwise he would be locked in there.
        if (Did("sun")) mirror.Go(1, true);
        else _watch += () => { if (!Did("sun") && Hero(this) is { } hero && hero.GlobalPosition is { X: > 54f and < 62f, Y: > 0f and < 12f, Z: < -9.6f and > -14f }) Mark("sun"); };
        Paint.Shaft(V(50, deep, -6), V(50, 1.2f, -6), .4f, .22f, Dressed * .7f, 10);
        Cradle(mirror, Vector3.Down);
        Paint.Shaft(V(50, deep, 5), V(50, 1.7f, 5), .4f, .22f, Dressed * .7f, 10);
        var fork = _m.Put(new Fork { Name = "SunPrism", Ways = new[] { (CurtainBud - Prism).Normalized(), (SpanBud - Prism).Normalized() } }, Prism);
        fork.Set(true, true);
        Crank("SunCrank", V(45.4f, 0, -5.4f), Lang.Key("Turn the mirror"), mirror.Turn);
        var shade = Wet("ShadeStep", V(44.6f, 0, 4.4f), Hot, 1);
        Line(shade, Hot, V(46, 0, 4.4f), V(46.96f, 0, 4.4f));
        // A slate on an arm, that swings into the lower half of the ray.
        var stopAt = Prism.Lerp(SpanBud, .5f);
        var arm = _m.Put(new Node3D { Name = "ShadeArm" }, V(47.3f, stopAt.Y, 5.4f));
        var plate = _m.Loose(() =>
        {
            Paint.Beam(Vector3.Zero, V(3.4f, 0, 0), .12f, .12f, Bronze);
            Paint.Shaft(V(3.9f, 0, -.05f), V(3.9f, 0, .05f), .82f, .82f, Mason.Slate * .8f, 22);
            Paint.Ring3(V(3.9f, 0, 0), Vector3.Back, .82f, .06f, Bronze, 22);
            Paint.Shaft(Vector3.Down * .5f, Up(.5f), .14f, .14f, Mason.Iron, 9);
        });
        arm.AddChild(new MeshInstance3D { Mesh = plate });
        Paint.Block(V(47.15f, stopAt.Y - 1.6f, 5.4f), V(.5f, 2.2f, .5f), Dressed * .7f, rough: .01f);
        var stop = _m.Put(new LightStop { Name = "ShadeStop", Girth = .7f }, stopAt);
        float shut = Atan2(-(stopAt.Z - 5.4f), stopAt.X - 47.3f), swing = 1.15f;
        float now = swing;
        stop.Shut = () => now < .12f;
        arm.Rotation = new Vector3(0, shut + swing, 0);
        _watch += () =>
        {
            float want = shade.Pressed ? 0f : swing;
            if (now == want) return;
            now = MoveToward(now, want, Step_ * 1.4f);
            arm.Rotation = new Vector3(0, shut + now, 0);
            if (now == want) Sfx.Play("mirror_turn", arm.GlobalPosition, -4f, .8f);
        };
        _m.Put(new RootCurtain { Name = "SunCurtain", Width = 3f, Height = 4f, BudAt = CurtainBud - V(58, up, -8.86f), BudLooks = (Prism - CurtainBud).Normalized() }, V(58, up, -8.86f));
        var span = _m.Put(new RootSpan { Name = "SunSpan", To = V(far - near + .1f, up, 0), Wide = 3f, BudAt = SpanBud - V(near - .05f, 0, -1.6f), BudLooks = (Prism - SpanBud).Normalized() }, V(near - .05f, 0, -1.6f));
        Paint.Shaft(SpanBud + V(.55f, -.3f, -.2f), SpanBud - (Prism - SpanBud).Normalized() * .4f, .12f, .16f, Root * .8f, 7);
        _m.Put(new Sight { Name = "SunSight", Words = SunWords, Near = 2f }, V(46f, .3f, 1.2f));
        // The sun itself: a disc of hammered gold on the east wall, half sunk in the floor.
        Paint.At = new Transform3D(new Basis(Vector3.Up, -Pi / 2f), V(61.94f, up, 3f));
        for (int i = 0; i < 18; i++) { float a = Pi * i / 18f, b = Pi * (i + 1) / 18f; Paint.Tri(V(0, 0, .05f), V(Cos(a) * 2.6f, Sin(a) * 2.6f, .05f), V(Cos(b) * 2.6f, Sin(b) * 2.6f, .05f), Gold * (i % 2 == 0 ? .8f : .7f)); }
        for (int i = 0; i < 9; i++) { float a = Pi * (i + .5f) / 9f; var d = V(Cos(a), Sin(a), 0); var n = V(-Sin(a), Cos(a), 0) * .16f; Paint.Tri(d * 2.9f + n + V(0, 0, .05f), d * 2.9f - n + V(0, 0, .05f), d * 4.1f + V(0, 0, .05f), Bronze); }
        Paint.At = Transform3D.Identity;
        VaultKit.Light(_m.Room, V(60, up + 1.6f, 3f), new Color("ffd08a"), 8f, 1.3f);
        Tendril(.3f, V(62, 9f, -5), V(60.8f, 8f, -5.6f), V(61.4f, 5f, -6), V(60.6f, up, -5.4f));
        Stalactites(43, 61, -8, 8, 10, 22, 2f);
        Glimmers((V(42, 3.8f, 5), Vector3.Right), (V(45, 4f, 9), Vector3.Forward), (V(62, 5f, -2f), Vector3.Left), (V(57, 5.4f, 9), Vector3.Forward), (V(45, 4.4f, -9), Vector3.Back));
        Glimmer(V(50.5f, -4f, 9), Vector3.Forward, Hot, 9f, 1.2f);
        Jug(V(43, 0, 8), true);
        Jug(V(61, up, 8));
        Jug(V(61, up, -8), true);
        Rest("SunRest", V(43.4f, 0, 0), -Pi / 2f, V(2.6f, 3, 5));
        Rest("SunFar", V(58, up, -5f), 0, V(5, 3, 4));
        _m.Close();
    }

    private static readonly Vector3 BellAt = new(52.6f, Sunk, -19.6f);

    /// <summary>10: the light lets the bell fall, and only somebody who falls as well gets through its crown.</summary>
    private void BellOfGlass()
    {
        _m.Open("BellOfGlass");
        const float x0 = 44, x1 = 62, z0 = -28, z1 = -10, ledge = 1.6f, top = 12f;
        _m.Shell(x0, x1, Sunk, top, z0, z1, Stone, new Hole[] { new('S', 58, 3, ledge, 4), new('S', 58, 3.4f, 6.05f, 1.6f), new('W', -24, 3, Sunk, 4), new('N', 48.6f, 3, 4.6f, 4) }, floorTint: Flag, level: Sunk);
        _m.Frame(V(58, ledge, z1), Pi);
        _m.Frame(V(x0, Sunk, -24), Pi / 2f, sign: Hot.SrgbToLinear());
        _m.Frame(V(48.6f, 4.6f, z0), 0);
        _m.Ledge(54, x1, -14, z1, Sunk, ledge, tint: Flag);
        _m.Ledge(56.2f, x1, z0, -14, Sunk, ledge, tint: Flag);
        _m.Stair(V(47.4f, Sunk, -12), V(54f, ledge, -12), 3.4f, tint: Rough);
        bool fallen = Did("bellroot"), broken = Did("bell");
        var gate = Door("BellGate", V(x0 - .5f, Sunk, -24), true, broken);
        // The ray comes in through the window over the door and meets a mirror with three stops.
        var from = (BellMirrorAt - Prism).Normalized();
        Vector3 bud = V(BellAt.X, top - 1.1f, BellAt.Z), face = BellAt + Up(2.6f), pilot = V(x0 + .4f, 1.6f, -18.4f);
        var mirror = _m.Put(new Mirror { Name = "BellMirror", Size = .8f, Faces = new[] { Light.Between(from, V(-.2f, -.1f, -1f)), Light.Between(from, bud - BellMirrorAt), Light.Between(from, face - BellMirrorAt) } }, BellMirrorAt);
        Paint.Shaft(BellMirrorAt + V(0, .9f, 0), V(BellMirrorAt.X, top, BellMirrorAt.Z), .07f, .07f, Mason.Iron, 6);
        if (fallen) mirror.Go(2, true);
        // The shell of the bell is dull until it breaks. After that its lining sends the ray on.
        var lining = _m.Put(new Mirror { Name = "BellLining", Size = .7f, Faces = new[] { Light.Between(face - BellMirrorAt, pilot - face) }, Visible = broken, Idle = !broken }, face);
        var dull = _m.Put(new LightStop { Name = "BellShell", Girth = 2.2f, Shut = () => true, Idle = broken }, BellAt + Up(2f));
        var root = _m.Put(new RootWrap { Name = "BellRoot", R = .55f, High = 1.7f, BudAt = bud - V(BellAt.X, top - 2.4f, BellAt.Z), BudLooks = (BellMirrorAt - bud).Normalized(), Bound = () => Did("bellroot") }, V(BellAt.X, top - 2.4f, BellAt.Z));
        var bell = _m.Put(new GlassBell { Name = "Bell", Drop = 4.8f, Fallen = fallen, Broken = broken }, BellAt);
        _watch += () =>
        {
            if (Did("bellroot") || !root.Bare) return;
            Mark("bellroot");
            bell.Release();
        };
        bell.Landed += () => { mirror.Go(2); Overlay.Whisper("It stands. Its chain has pulled the mirror down with it, and the light lies on dull glass."); };
        bell.Shattered += () =>
        {
            lining.Visible = true;
            (lining.Idle, dull.Idle) = (false, true);
            Mark("bell");
            Music.Sting("solved");
        };
        var eye = _m.Put(new Scallop { Name = "PilotEye", Needs = .6f, StartOn = broken }, pilot, Pi / 2f);
        eye.Changed += on => { if (on && Did("bell") && !gate.IsOpen) { gate.Open(); Sfx.Play("vent_wake", V(42, 0, -24), 3f, .6f); Overlay.Whisper("The lining of the bell is polished silver. The ray jumps over to the wall, and on the other side a fire goes up."); } };
        // The feather hangs behind a grating, in the north wall.
        foreach (int s in new[] { -1, 1 }) Paint.Block(V(58.6f + s * 1.3f, ledge, -27.6f), V(.5f, 3.6f, .8f), Dressed * .7f, rough: .014f);
        Bars(V(58.6f, ledge + .9f, -26.8f), 2.2f, 2.6f, false);
        Paint.Block(V(58.6f, ledge, -27.4f), V(2.8f, .9f, 1.2f), Dressed * .7f, rough: .014f);
        _m.Solid(V(58.6f, ledge, -27.4f), V(3f, .9f, 1.2f));
        foreach (int s in new[] { -1, 1 }) _m.Solid(V(58.6f + s * 1.3f, ledge, -27.6f), V(.5f, 3.6f, .8f));
        Plume("BellFeather", V(58.6f, ledge + 2.1f, -27.15f), 0, () =>
        {
            if (Did("bellroot")) return;
            mirror.Go(1);
        }, 1.1f, true, fallen);
        if (!broken) _m.Put(new Sight { Name = "BellSight", Words = BellWords, Near = 2.2f }, V(56.4f, ledge + .3f, -13f));
        // The stand of the bell: a ring with claws.
        Paint.Ring(BellAt + Up(.02f), 2.9f, .5f, Bronze * .8f, 40);
        for (int i = 0; i < 8; i++) { var d = Radial(i * Tau / 8f); Paint.Block(BellAt + d * 2.75f, V(.4f, .5f, .4f), Bronze * .7f, -i * Tau / 8f, .3f, .01f); }
        Tendril(.34f, V(44, 11.4f, -26), V(47, 11.2f, -23), V(50, 11.6f, -21), V(52.4f, 11.6f, -19.8f));
        Tendril(.3f, V(62, 11f, -17), V(58, 11.5f, -18), V(54, 11.4f, -19), V(52.8f, 11.7f, -19.6f));
        Stalactites(45, 61, -27, -11, top, 18, 1.4f);
        Glimmers((V(62, 5.4f, -20), Vector3.Left), (V(62, 5.4f, -25.4f), Vector3.Left), (V(44, 1.6f, -13), Vector3.Right), (V(51, .8f, -28), Vector3.Back), (V(44, .8f, -27), Vector3.Right));
        Jug(V(45, Sunk, -11), true);
        Jug(V(61, ledge, -11));
        Jug(V(55, Sunk, -27));
        _m.Put(new ArrowRack { Fills = 30 }, V(60.6f, ledge, -14f), -Pi / 2f);
        Rest("BellRest", V(58, ledge, -11.6f), 0, V(5, 3, 2.6f));
        Rest("BellFloor", V(46, Sunk, -24), Pi / 2f, V(3, 3, 5));
        _m.Close();
    }

    /// <summary>21: with the hood shut it is dark in the empty bell, and the roots come through.</summary>
    private void RootOfTheBell()
    {
        _m.Open("RootOfTheBell");
        const float y = 4.6f;
        _m.Shell(44, 54, y, y + 5f, -38, -29, Rough, new Hole[] { new('S', 48.6f, 3, y, 4) }, Surface.Stone, floorTint: Dusk * 1.4f);
        _m.Frame(V(48.6f, y, -29), Pi);
        // A step in front of the door, and nothing below it.
        _m.Ledge(46.8f, 50.4f, -28, -25.8f, y - .5f, y, tint: Flag, rim: false);
        foreach (int s in new[] { -1, 1 }) Paint.Beam(V(48.6f + s * 1.4f, y - 2.4f, -28), V(48.6f + s * 1.4f, y - .5f, -26.2f), .3f, .3f, Mason.Iron);
        // The bud of the bridge lies where the ray meets the lining.
        var way = V(50.35f, y, -26.9f) - V(56.25f, 1.6f, -26.9f);
        _m.Put(new RootSpan { Name = "BellSpan", To = way, Wide = 2.4f, BudAt = BellMirrorAt.Lerp(BellAt + Up(2.6f), .8f) - V(56.25f, 1.6f, -26.9f), BudLooks = (BellMirrorAt - BellAt).Normalized(), Bound = () => !Did("bell") }, V(56.25f, 1.6f, -26.9f));
        var bud = BellMirrorAt.Lerp(BellAt + Up(2.6f), .8f);
        Tendril(.16f, V(56.6f, 1.2f, bud.Z - .6f), V(55.8f, .9f, bud.Z - .3f), bud + (bud - BellMirrorAt).Normalized() * .45f);
        var hood = _m.Put(new LightStop { Name = "BellHood", Girth = .7f }, BellMirrorAt + (Prism - BellMirrorAt).Normalized() * 1.3f);
        var flap = _m.Put(new Node3D { Name = "HoodFlap" }, BellMirrorAt + (Prism - BellMirrorAt).Normalized() * 1.3f);
        flap.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { Paint.Shaft(V(0, 0, -.05f), V(0, 0, .05f), .7f, .7f, Paint("8e3b2e"), 20); Paint.Ring3(Vector3.Zero, Vector3.Back, .7f, .05f, Gold, 20); }) });
        bool shut = false;
        flap.Rotation = new Vector3(-1.4f, 0, 0);
        hood.Shut = () => shut;
        var crank = Crank("HoodCrank", V(60.8f, 1.6f, -12.6f), Lang.Key("Shut the hood"), () =>
        {
            shut = !shut;
            flap.CreateTween().TweenProperty(flap, "rotation:x", shut ? 0f : -1.4f, .5f);
        });
        crank.When = () => Did("bell");
        _m.Put(new HiddenFind { Name = "RootFind", What = "ringcap:2", When = () => !Did("root"), Found = () => { Mark("root"); Music.Sting("treasure"); } }, V(49f, y, -36f));
        // A pane in the floor of the island: one looks up from here through a well, and sees a star.
        Paint.Ring3(V(49, y + 4.9f, -34), Vector3.Up, 1.3f, .16f, Bronze, 24);
        _m.Put(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 1.2f, BottomRadius = 1.2f, Height = .04f, RadialSegments = 24, Material = VaultKit.Pigment(new Color("9fc4ff"), 1.8f) }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V(49, y + 4.9f, -34));
        _m.Shine(V(49, y + 4.6f, -34), V(49, y, -34.6f), 30f, 4f, new Color("a9c8ff"), 2.4f);
        for (int i = 0; i < 9; i++) { var p = V(49, y, -35) + Radial(i * 2.4f) * (1.2f + .2f * i); Paint.Shaft(p, p + Up(.18f), .05f, .04f, Root, 6); Paint.Shaft(p + Up(.16f), p + Up(.28f), .15f, .02f, Paint("a5603c"), 9); }
        Tendril(.26f, V(44, y + 4, -37), V(46, y + 2.4f, -36.6f), V(47, y + .4f, -37), V(50, y + .1f, -37.4f));
        Glimmer(V(54, y + 2.8f, -33), Vector3.Left);
        Glimmer(V(44, y + 2.8f, -31.6f), Vector3.Right);
        Jug(V(53, y, -37), true);
        Rest("RootRest", V(48.6f, y, -30.6f), 0, V(4, 3, 2.4f));
        _m.Close();
    }

    /// <summary>11: bellows that somebody has to stand on, and a lever that somebody else has to pull.</summary>
    private void HotSpout()
    {
        _m.Open("HotSpout");
        const float x0 = 21, x1 = 43, z0 = -38, z1 = -21;
        _m.Shell(x0, x1, Sunk, 8.4f, z0, z1, Stone, new Hole[] { new('E', -24, 3, Sunk, 4), new('W', -24, 3, 0, 4) }, floorTint: Flag, level: Sunk);
        _m.Frame(V(x1, Sunk, -24), -Pi / 2f);
        _m.Frame(V(x0, 0, -24), Pi / 2f, sign: Hot.SrgbToLinear());
        _m.Ledge(x0, 23, -26, -22, Sunk, 0f, tint: Flag);
        _m.Stair(V(27.8f, Sunk, -24), V(23f, 0, -24), 3.6f, tint: Rough);
        bool cut = Did("bellows"), done = Did("hot");
        var step = Wet("FeedStep", V(39.4f, Sunk, -31f), Hot, 4);
        var tie = _m.Put(new Lashing { Name = "BellowsTie", High = 6f, Cut = cut }, V(35.4f, Sunk, -34.4f), 0);
        tie.Parted += () => { Mark("bellows"); Overlay.Whisper("The bellows open with a groan, as far as the ceiling lets them."); };
        // The bellows stand between furnace and wall. They lie flat while something treads on them.
        var bag = _m.Put(new Node3D { Name = "FeedBellows" }, V(37.6f, Sunk + .5f, -35.6f));
        bag.AddChild(new MeshInstance3D { Mesh = _m.Loose(() =>
        {
            for (int i = 0; i < 9; i++) Paint.Block(Up(i * .3f), V(3f - .24f * (i % 2), .28f, 3f - .24f * (i % 2)), Paint("6a4534") * (i % 2 == 0 ? 1f : .7f), rough: .02f);
            Paint.Block(Up(2.7f), V(3.2f, .2f, 3.2f), Mason.Oak, rough: .01f);
            Paint.Ring3(Up(2.95f), Vector3.Right, .3f, .07f, Mason.Iron, 14);
        }) });
        Paint.Block(V(37.6f, Sunk, -35.6f), V(3.4f, .5f, 3.4f), Mason.Oak * .7f, rough: .01f);
        _m.Solid(V(37.6f, Sunk, -35.6f), V(3.3f, 1.4f, 3.3f));
        // The furnace, and its mouth.
        for (int j = 0; j < 9; j++) for (int i = 0; i < 12; i++) { float a = Pi + (i + (j % 2) * .5f) * Pi / 11f; if (Abs(a - Pi * 1.5f) < .3f && j is > 0 and < 4) continue; var p = V(31f, Sunk + j * .7f, -38f) - V(Cos(a), 0, Sin(a)) * (2.7f - .1f * j); Paint.Block(p, V(.4f, .69f, .84f), Brickish * Paint.Range(.7f, 1.05f), a, rough: .014f); }
        _m.Solid(V(31f, Sunk, -38f), 2.7f, 6f);
        var glow = VaultKit.Pigment(VaultKit.Flame, done ? 2.2f : .3f);
        _m.Put(new MeshInstance3D { Mesh = new SphereMesh { Radius = .9f, Height = 1.8f, Material = glow }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V(31f, Sunk + 1.8f, -35.9f)).Scale = V(1, 1, .3f);
        var fire = VaultKit.Light(_m.Room, V(31f, Sunk + 2f, -34.4f), VaultKit.Flame, 12f, done ? 2.6f : 1f);
        Paint.Beam(V(36f, Sunk + 1f, -35.8f), V(33.2f, Sunk + 1f, -36.4f), .4f, .4f, Mason.Copper);
        // The iron goes over the hall in a gutter that ends in the wall.
        var stream = _m.Put(new Casting
        {
            Name = "FeedStream", Way = V(-1, 0, .3f).Normalized(), Seconds = 2.4f, Now = done ? Casting.State.Molten : Casting.State.Empty,
            Shape = _m.Loose(() => { Vector3[] line = { V(30f, 4.2f, -35.4f), V(26f, 4f, -33f), V(23.4f, 3.8f, -30f), V(21.2f, 3.7f, -29.4f) }; for (int i = 0; i < 3; i++) Paint.Beam(line[i], line[i + 1], .42f, .14f, Colors.White); }),
        }, Vector3.Zero);
        Vector3[] gutter = { V(30.4f, 4f, -35.7f), V(26f, 3.8f, -33f), V(23.4f, 3.6f, -30f), V(21.1f, 3.5f, -29.3f) };
        for (int i = 0; i < 3; i++)
        {
            Paint.Beam(gutter[i], gutter[i + 1], .7f, .12f, Mason.Iron);
            var side = (gutter[i + 1] - gutter[i]).Cross(Vector3.Up).Normalized() * .34f;
            foreach (int s in new[] { -1, 1 }) Paint.Beam(gutter[i] + side * s + Up(.14f), gutter[i + 1] + side * s + Up(.14f), .1f, .3f, Mason.Iron);
            Paint.Shaft(gutter[i], gutter[i] with { Y = 8.4f }, .04f, .04f, Mason.Iron, 5);
        }
        Crank("FeedLever", V(25.4f, Sunk, -34.6f), Lang.Key("Pull the lever"), () =>
        {
            if (Did("hot")) return;
            if (!Did("bellows")) { Sfx.Play("coffer_locked", V(25.4f, Sunk + 1, -34.6f)); Overlay.Whisper("The lever moves, and nothing comes. The bellows are still tied down, and the fire has no breath."); return; }
            if (!step.Pressed) { Sfx.Play("vent_wake", V(31, Sunk + 1, -36), -6f, .7f); Overlay.Whisper("The fire takes one breath and falls together. Somebody has to stand on the tread while you are here."); return; }
            Mark("hot");
            glow.SetShaderParameter("glow", 2.2f);
            fire.LightEnergy = 2.6f;
            Sfx.Play("vent_wake", V(31, Sunk + 1, -36), 4f, .6f);
            stream.Pour();
            Music.Sting("solved");
            Overlay.Whisper("Bright iron runs through the wall. A gate of clay goes up and is baked fast in its frame.");
            Filled(true);
        }).When = () => !Did("hot");
        Line(step, Hot, V(39.4f, Sunk, -32.4f), V(39.4f, Sunk, -34f));
        float squeeze = cut ? 1f : .35f;
        _watch += () =>
        {
            float want = !Did("bellows") ? .35f : step.Pressed || Did("hot") ? .3f : 1f;
            squeeze = MoveToward(squeeze, want, Step_ * 1.2f);
            bag.Scale = V(1, squeeze, 1);
        };
        if (!done) _m.Put(new Sight { Name = "FeedSight", Words = FeedWords, Near = 2.2f }, V(37.6f, Sunk + .3f, -32.6f));
        _m.Put(new Rinse { Name = "FeedBasin" }, V(41.4f, Sunk, -36.6f));
        foreach (var (x, z, r) in new[] { (24f, -36.6f, 1.1f), (41.8f, -22.6f, .9f), (33.4f, -22.4f, 1f) }) for (int i = 0; i < 10; i++) Paint.Boulder(V(x, Sunk, z) + Radial(i * 2.4f) * r * Sqrt(i / 10f) + Up(.4f * (1f - i / 10f)), Paint.Range(.2f, .42f), Paint("2c2830") * Paint.Range(.9f, 1.4f), .6f, 0f, 2, 7);
        Stalactites(23, 42, -30, -22, 8.4f, 14, 1.2f);
        Glimmers((V(43, .8f, -28), Vector3.Left), (V(36, 1f, -21), Vector3.Forward), (V(21, .8f, -33), Vector3.Right), (V(30, 1.4f, -21), Vector3.Forward));
        Jug(V(39.8f, Sunk, -21.9f), true);
        Jug(V(22, Sunk, -37));
        Rest("FeedRest", V(41.4f, Sunk, -24), Pi / 2f, V(2.6f, 3, 5));
        _m.Close();
    }
}

/// <summary>A provision that lies in a hidden place, and is taken with both hands.</summary>
public partial class HiddenFind : Node3D, World.IUsable
{
    public string What = "";
    public Func<bool> When = () => true;
    public Action Found;
    public string Prompt => Core.Lang.T("Take   {0}", Items.Of(What.Split(':')[0]).Name);
    public Vector3 Spot => GlobalPosition;
    public float Range => 1.9f;
    public bool CanUse(PlayerController hero) => When();
    private Node3D _model;
    private float _time;

    public override void _Ready()
    {
        AddToGroup(World.IUsable.Group);
        AddChild(_model = ItemModels.Make(What.Split(':')[0]));
        _model.Position = Up(.7f);
        _model.Visible = When();
        VaultKit.Light(this, Up(1.2f), new Color("ffe2a1"), 4f, When() ? 1.2f : 0f);
    }

    public void Use(PlayerController hero)
    {
        var parts = What.Split(':');
        Satchel.Add(parts[0], parts.Length > 1 ? int.Parse(parts[1]) : 1);
        Sfx.Ui("item_take");
        Found?.Invoke();
        hero.Heal(20);
        QueueFree();
    }

    public override void _Process(double delta) => _model.Rotation = new Vector3(0, _time += (float)delta * .8f, 0);
}
