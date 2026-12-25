using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Dungeon;
using HeroQuest.Weights;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Monastery;

// 13 Treasury, 14 High scales, 20 Bell founder's cell.
public partial class Monastery
{
    private static readonly string[] Freight = { "FreightIron1", "FreightIron2", "FreightIron3", "FreightStone1", "FreightStone2", "FreightJar1", "FreightJar2", "CrownIron" };
    private WeighPlate _bridgeTread, _bellowsTread;
    private CounterLift _freight;
    private float _refused;

    /// <summary>
    /// One consignment for two plates and a basket, and the crowned iron rides along. Eighteen studs lie about: six for
    /// the bridge, three for the bellows, nine for the basket, which has to outweigh the deck (1), the hero (3) and the crown (4).
    /// </summary>
    private void Treasury()
    {
        const float x0 = 14, x1 = 40, z0 = -34, z1 = -12, landing = 26f, top = 34f;
        bool done = Did("scale");
        _m.Open("Treasury");
        _m.Shell(x0, x1, Rafters, 46, z0, z1, Lime, new Hole[] { new('W', -27, 3, landing, 4), new('S', 17, 3, top, 4), new('E', -14, 2.6f, Loft, 3.4f) }, ground: false);
        _m.Slab(x0 - .5f, x1 + .5f, z0 - .5f, z1 + .5f, Rafters, 1f, Surface.Flags, Pale, new Pit(35.85f, 38.15f, -25.15f, -22.85f));
        _m.Shell(35.85f, 38.15f, 10.2f, Rafters - 1f, -25.15f, -22.85f, Slate, System.Array.Empty<Hole>(), Surface.Stone, roof: false);
        _m.Put(new Abyss { Name = "Well", Size = V(2.3f, 1, 2.3f), Price = 0 }, V(37, 14.4f, -24));
        _m.Frame(V(x0, landing, -27), Pi / 2f);
        _m.Frame(V(17, top, z1), Pi, sign: Gold);
        _m.Frame(V(x1, Loft, -14), -Pi / 2f, 2.6f, 3.4f);

        // The landing from which everything can be seen, and its stair.
        _m.Ledge(x0, 19, z0, -23, Rafters, landing, sides: "ES");
        _m.Stair(V(30, Rafters, -32.4f), V(19, landing, -32.4f), 3f);
        _m.Rail(V(18.9f, landing, -30.8f), V(18.9f, landing, -23.1f));
        _m.Rail(V(18.9f, landing, -23.1f), V(14.2f, landing, -23.1f));
        Rest("TreasuryRest", V(16.4f, landing, -27), -Pi / 2f, V(4, 3, 5));
        // Above: the dock of the lift, the island with the scales, a chimney with a vent, and a gallery under the last door.
        _m.Ledge(35.5f, x1, -15.7f, z1, Rafters, Loft, sides: "NW");
        _m.Ledge(21.5f, 30, -17.5f, z1, Rafters, Loft, sides: "NEW");
        const float mouth = Loft - 1f, stack = 24.4f;
        _m.Box(stack - 2.5f, stack + 2.5f, Rafters, mouth, -27, -22, Surface.Stone, Tile * .9f, "Walls", "NSEWT", Surface.Flags, Slate);
        foreach (float y in new[] { mouth - .6f, Rafters }) Paint.Block(V(stack, y, -24.5f), V(5.3f, .4f, 5.3f), Slate, rough: .012f);
        _m.Gallery(x0, 20, -21, z1, top, Surface.PlanksX, "NE");
        _m.Rail(V(14.2f, top, -20.9f), V(17.4f, top, -20.9f));
        foreach (float z in new[] { -20f, -16f, -12.4f }) Paint.Beam(V(x0, top - 3.4f, z), V(19.6f, top - .5f, z), .28f, .32f, Tar);

        // The bridge from the dock to the scales hangs on a hinge at the island.
        const float run = 5.5f;
        var planks = _m.Loose(() =>
        {
            for (int i = 0; i < 12; i++) Paint.Block(V((i + .5f) * run / 12f, -.14f, 0), V(run / 12f - .02f, .13f, 2.2f), Oak * Paint.Range(.86f, 1.08f), rough: .006f);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(V(0, -.24f, s * .95f), V(run, -.24f, s * .95f), .2f, .24f, Tar);
        });
        var hull = new List<Vector3>();
        foreach (int s in new[] { -1, 1 }) hull.AddRange(new[] { V(0, 0, s * 1.1f), V(run, 0, s * 1.1f), V(0, -.36f, s * 1.1f), V(run, -.36f, s * 1.1f) });
        var bridge = _m.Put(new WeightBridge { Name = "HighBridge", Model = planks, Hull = hull.ToArray(), Raised = 1.32f, Long = run, Wide = 2.2f, StartDown = done }, V(30, Loft, -14));
        var air = _m.Put(new PulseVent { Name = "Chimney", Radius = 2.4f, Height = 14f, Speed = 8f, Gather = 5f, Asleep = !done }, V(stack, mouth, -24.5f));

        _bridgeTread = _m.Put(new WeighPlate { Name = "BridgeTread", Needs = 6, Pressed = done }, V(32.2f, Rafters, -20.2f));
        _bellowsTread = _m.Put(new WeighPlate { Name = "BellowsTread", Needs = 3, Pressed = done }, V(29.6f, Rafters, -24.4f));
        _bridgeTread.Moved += bridge.Set;
        _bellowsTread.Moved += air.Set;
        // White ropes lead from the plates to what they move, and a black one runs over the lift.
        _m.Line(Chalk, .05f, 0f, V(32.2f, Rafters + .05f, -18.8f), V(32.2f, Rafters + .05f, -17.3f), V(30.2f, Rafters + .05f, -17.3f), V(30.2f, Loft - .4f, -17.3f), V(30.1f, Loft - .3f, -15.3f));
        _m.Line(Chalk, .05f, 0f, V(28.2f, Rafters + .05f, -24.4f), V(27f, Rafters + .05f, -24.4f), V(27f, Loft - 1.1f, -24.4f));

        _freight = _m.Put(new CounterLift
        {
            Name = "FreightLift", Low = V(37, Rafters + .18f, -16.8f), High = V(37, Rafters + .02f, -24), Roomy = 1.02f, Travel = Loft - Rafters - .18f, Wheels = 34f, Pawl = true, Docked = done,
            Unbound = () => _bridgeTread.Down && _bellowsTread.Down && CrownAboard,
        }, Vector3.Zero);
        _m.Line(Iron, .07f, 0f, V(37, 34.5f, -24), V(37, 34.5f, -16.8f));
        Paint.Beam(V(37, 34.9f, z0), V(37, 34.9f, z1), .5f, .5f, Oak);
        Crown(V(37, 33.2f, -20.4f), .7f, Vector3.Left);
        // A line around everything on the ground that belongs to the lift.
        foreach (var at in new[] { V(37, Rafters + .012f, -24), V(37, Rafters + .012f, -16.8f) }) Paint.Ring(at, 1.75f, .1f, Copper, 32, .2f);

        // The consignment, in a row.
        foreach (var (name, kind, x) in new[] { ("FreightIron1", Weights.Load.Iron, 20.6f), ("FreightIron2", Weights.Load.Iron, 21.8f), ("FreightIron3", Weights.Load.Iron, 23f), ("FreightStone1", Weights.Load.Stone, 24.3f), ("FreightStone2", Weights.Load.Stone, 25.5f), ("FreightJar1", Weights.Load.Jar, 26.7f), ("FreightJar2", Weights.Load.Jar, 27.7f) })
            Load(name, kind, V(x, Rafters + .1f, -30f));
        Paint.Block(V(24.2f, Rafters, -30.05f), V(8.6f, .1f, 1.3f), Oak, rough: .008f);
        _m.Solid(V(24.2f, Rafters, -30.05f), V(8.6f, .1f, 1.3f));
        // The crown has a recess of its own.
        var seat = V(38.2f, Rafters, -31.6f);
        Paint.Shaft(seat, seat + Up(.42f), .72f, .6f, Pale * .86f, 10);
        Paint.Ring(seat + Up(.425f), .54f, .08f, Gold, 24);
        _m.Solid(seat, .6f, .42f);
        Load("CrownIron", Weights.Load.Iron, seat + Up(.42f), true);
        Crown(V(39.94f, Rafters + 2.6f, -31.6f), 1f, Vector3.Left);

        // What the freight was, as shapes on the wall: everything that lies here, and nothing more.
        Picture(V(27, Rafters + 3.4f, z0 + .04f), 0, 3.6f, .9f, p =>
        {
            float x = -3.1f;
            for (int i = 0; i < 3; i++, x += 1f) { Paint.Quad(p(x - .3f, -.4f, .01f), p(x + .3f, -.4f, .01f), p(x + .22f, .14f, .01f), p(x - .22f, .14f, .01f), Slate * 1.5f); Stroke(p, x - .1f, .24f, x + .1f, .24f, .08f, .01f, Slate * 1.5f); }
            for (int i = 0; i < 2; i++, x += .95f) Paint.Quad(p(x - .28f, -.4f, .01f), p(x + .28f, -.4f, .01f), p(x + .28f, .14f, .01f), p(x - .28f, .14f, .01f), Pale);
            for (int i = 0; i < 2; i++, x += .8f) { Disc(p, x, -.14f, .26f, .01f, Paint("c98a5a")); Stroke(p, x - .1f, .16f, x + .1f, .16f, .14f, .01f, Paint("c98a5a")); }
            for (int i = 0; i < 18; i++) Disc(p, -3.1f + i * .365f, -.66f, .055f, .012f, Gold, 7);
        });
        _m.Put(new Tablet { Name = "FreightWord", Text = "Nothing stays behind and nothing is left over. The crown goes up with whoever carries it, and not alone." }, V(32.4f, Rafters, -33.1f), 0);

        // The high scales. The loaf weighs seven.
        var scales = _m.Put(new Scales { Name = "HighScales", Loaf = 7, Settled = done }, V(25, Loft, -14.8f));
        for (int i = 0; i < 4; i++) _m.Box(28.05f + i * .4f, 28.45f + i * .4f, Loft, Loft + 1.2f - i * .3f, -15.5f, -14.1f, Surface.Stone, Pale, "Floors", "NSEWT");
        Crown(V(25, Loft + 4.6f, -14.6f), .55f, Vector3.Forward);
        var net = _m.Put(new RopeNet { Name = "FreightNet", High = Loft - Rafters, Hangs = done }, V(28.4f, Rafters, -17.5f), Pi);
        scales.Even += () =>
        {
            Mark("scale");
            foreach (var plate in new[] { _bridgeTread, _bellowsTread }) plate.Stays = true;
            bridge.Set(true);
            air.Set(true);
            net.Set(true);
            Overlay.Whisper("The hand on the scales stands level and stays. Below, two cages fall shut over the plates.");
        };
        void Home()
        {
            if (Did("scale")) return;
            Return(Freight);
            _freight.Return();
        }
        Reset("FreightReset", V(34.4f, Rafters, -31.4f), Home);
        Reset("DockReset", V(39.2f, Loft, -12.8f), Home);

        // The last tread, on the gallery. The door believes both, the scales and the tread.
        var last = Door("LastTreadDoor", V(17, top, z1 + .5f), false, Did("tread"));
        var tread = _m.Put(new WeighPlate { Name = "LastTread", Needs = 3, Pressed = Did("tread") }, V(17, top, -17.4f));
        tread.Moved += down =>
        {
            if (!down || Did("tread")) return;
            if (!Did("scale")) { Overlay.Whisper("The tread goes down, but the door is waiting for the scales as well."); return; }
            Mark("tread");
            tread.Stays = true;
            last.Open();
            Music.Sting("solved");
        };
        _m.Line(Copper, .045f, 0f, V(17, top + .05f, -15.9f), V(17, top + .05f, -12.4f));

        foreach (var (x, z) in new[] { (15f, -13f), (15.2f, -21.6f), (39.2f, -20.4f) }) Barrel(V(x, Rafters, z));
        Crate(V(16.6f, Rafters, -13f), 1.2f, .1f);
        Crate(V(16.4f, Rafters + 1.2f, -13.1f), .9f, .4f);
        Crate(V(39.2f, Rafters, -28f), 1.1f, -.1f);
        foreach (var at in new[] { V(15, landing, -33f), V(39.4f, Loft, -15f), V(14.8f, top, -20.2f), V(22.2f, Loft, -12.7f) }) _m.Put(new Urn(), at);
        for (int i = 0; i < 6; i++) Paint.Beam(V(15.6f + i * 4.6f, 45.6f, z0), V(15.6f + i * 4.6f, 45.6f, z1), .4f, .55f, Tar);
        foreach (float x in new[] { 22f, 28f, 34f }) _m.Window(V(x, 35f, z0 + .02f), 0, 1.9f, 6.4f);
        _m.Shine(V(22, 41, -33f), V(29, Rafters, -22), 32f, 8f, fog: 2.2f);
        _m.Shine(V(34, 41, -33f), V(31, Rafters, -20), 32f, 8f, fog: 2.2f);
        _m.Sconce(V(x1, Rafters + 3.4f, -29), Vector3.Left, 8f, 1.5f);
        _m.Sconce(V(x1, Rafters + 3.4f, -20.4f), Vector3.Left, 8f, 1.4f);
        _m.Sconce(V(31.6f, Loft + 3f, z1), Vector3.Forward, 9f, 1.5f);
        _m.Sconce(V(x0, top + 3f, -19), Vector3.Right, 8f, 1.4f);
        _m.Sconce(V(18, Rafters + 3f, z1), Vector3.Forward, 8f, 1.2f);
        _m.Banner(V(33f, 43.6f, z1 - .05f), Pi, 2.4f, 8f, Red);
        _m.Banner(V(26f, 43.6f, z1 - .05f), Pi, 2.4f, 8f, Teal);
        _m.Close();
    }

    /// <summary>The crowned iron lies on the deck, or in the hands of whoever stands there.</summary>
    private bool CrownAboard => _freight.Platform.Crowned || _freight.Platform.Boarded && Hero(this)?.Burden is { Crowned: true };

    /// <summary>Tells what the catch of the freight lift is waiting for, once somebody stands on it for a while.</summary>
    private void Catch(float dt)
    {
        if (_freight == null || _freight.Docked || _freight.Risen > 0f || !_freight.Platform.Boarded) { _refused = 0f; return; }
        float before = _refused;
        _refused += dt;
        if (before >= 2.4f || _refused < 2.4f) return;
        Sfx.Play("coffer_locked", _freight.Platform.GlobalPosition + Up(1f));
        if (!CrownAboard) Overlay.Whisper("The catch does not move. A crown is cut into it, just below the hooks.");
        else if (!_bridgeTread.Down || !_bellowsTread.Down) Overlay.Whisper("The catch hangs on two white ropes. One of them is still slack.");
        else if (_freight.Basket.Load <= _freight.Platform.Load + CounterLift.Own) Overlay.Whisper("The catch is open, but the basket is no heavier than the deck.");
    }

    /// <summary>A crown on a wall or a beam. out_ points at whoever looks.</summary>
    private void Crown(Vector3 at, float size, Vector3 out_)
    {
        var side = Vector3.Up.Cross(out_).Normalized();
        Vector3 P(float x, float y, float lift) => at + side * x * size + Up(y * size) + out_ * lift;
        void Tri(float ax, float ay, float bx, float by, float cx, float cy, float lift, Color col) => Paint.Face(P(ax, ay, lift), P(bx, by, lift), P(cx, cy, lift), at - out_, col);
        Tri(-.6f, -.45f, .6f, -.45f, .6f, .6f, .02f, Ink);
        Tri(-.6f, -.45f, .6f, .6f, -.6f, .6f, .02f, Ink);
        for (int i = 0; i < 3; i++) Tri(-.42f + i * .28f, -.12f, -.14f + i * .28f, -.12f, -.28f + i * .28f + (i - 1) * .06f, .44f, .04f, Gold);
        Tri(-.42f, -.3f, .42f, -.3f, .42f, -.08f, .045f, Gold);
        Tri(-.42f, -.3f, .42f, -.08f, -.42f, -.08f, .045f, Gold);
    }

    /// <summary>+ Air finds another way when a block moves from one grate to the next. It lifts a bell.</summary>
    private void FoundersCell()
    {
        const float y = Loft;
        bool done = Did("bell");
        _m.Open("Founder");
        _m.Shell(41, 52, y, 35, -21, -9, Lime, new Hole[] { new('W', -14, 2.6f, y, 3.4f) });
        _m.Frame(V(41, y, -14), Pi / 2f, 2.6f, 3.4f);
        Vector3 from = V(50.4f, y, -19.4f), to = V(47.2f, y, -15.4f);
        var first = _m.Put(new AirGrate { Name = "FirstGrate" }, from);
        var second = _m.Put(new AirGrate { Name = "SecondGrate" }, to);
        _m.Put(new PushBlock { Name = "CellBlock" }, (done ? to : from) + Up(.05f));
        _m.Line(Copper, .09f, 0f, from + V(-1f, .04f, 0), V(44.4f, y + .04f, -19.4f), V(44.4f, y + .04f, -18.4f));
        _m.Line(Copper, .09f, 0f, to + V(-1f, .04f, 0), V(44.4f, y + .04f, -15.4f), V(44.4f, y + .04f, -16.4f));
        var bell = VaultKit.Make("Bell", _m.Room, V(44.4f, y + 2.45f, -17.4f));
        bell.Scale = Vector3.One * 2f;
        var body = _m.Put(new StaticBody3D { Name = "BellBody", CollisionLayer = Combat.Layers.World, CollisionMask = 0 }, V(44.4f, y, -17.4f));
        body.AddToGroup("noclimb");
        VaultKit.Cylinder(body, 1.15f, 2.6f);
        var gift = new Coffer { Name = "CellCoffer", Id = "monastery_cell_coffer", Holds = new[] { "honey", "ringcap:2" } };
        _m.Put(gift, V(44.4f, y, -17.4f), -Pi / 2f);
        void Lift(bool now)
        {
            body.CollisionLayer = 0;
            if (now) { bell.Position += Up(2.6f); return; }
            bell.CreateTween().TweenProperty(bell, "position:y", bell.Position.Y + 2.6f, 2.4f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        }
        if (done) Lift(true);
        else _cell = () =>
        {
            if (first.Covered || !second.Covered) return;
            _cell = null;
            Mark("bell");
            Lift(false);
            Sfx.Play("bell_dawn", bell.GlobalPosition, 0f, .8f);
            Music.Sting("solved");
        };
        // Five small hands in the clay of a mould.
        Paint.Block(V(51.5f, y, -12.4f), V(.5f, 2.4f, 3.4f), Paint("a8734c"), rough: .03f);
        _m.Solid(V(51.5f, y, -12.4f), V(.5f, 2.4f, 3.4f));
        for (int i = 0; i < 5; i++)
        {
            var palm = V(51.22f, y + 1.1f + (i % 2) * .5f, -13.6f + i * .6f);
            Paint.Shaft(palm, palm + V(-.02f, 0, 0), .1f, .1f, Paint("5e3a28"), 9);
            for (int k = 0; k < 5; k++) { float a = -1f + k * .5f; Paint.Shaft(palm + V(-.01f, 0, 0), palm + V(-.01f, Cos(a) * .19f, Sin(a) * .19f), .026f, .02f, Paint("5e3a28"), 5); }
        }
        _m.Put(new Sight { Name = "Hands", Words = HandWords, Near = 1.8f }, V(50.4f, y + .2f, -12.4f));
        // Moulds, a crucible, small bells on a line.
        Paint.Shaft(V(42.4f, y, -20f), V(42.4f, y + 1f, -20f), .8f, .66f, Paint("a8734c"), 14);
        Paint.Shaft(V(42.4f, y + 1f, -20f), V(42.4f, y + 1.3f, -20f), .66f, .2f, Paint("a8734c"), 14);
        _m.Solid(V(42.4f, y, -20f), .8f, 1.2f);
        for (int i = 0; i < 6; i++) VaultKit.Make("Bell", _m.Room, V(43f + i * 1.5f, y + 5.2f, -9.6f)).Scale = Vector3.One * (.3f + .07f * i);
        Paint.Beam(V(41.4f, y + 5.4f, -9.6f), V(51.8f, y + 5.4f, -9.6f), .14f, .14f, Oak);
        // Its ends sit in iron sockets in the walls.
        foreach (var (end, wall) in new[] { (41.5f, 41f), (51.7f, 52f) }) Paint.Shaft(V(end, y + 5.4f, -9.6f), V(wall, y + 5.4f, -9.6f), .12f, .12f, Mason.Iron, 8);
        _m.Window(V(51.98f, y + 2.6f, -17f), -Pi / 2f, 1.5f, 3f);
        _m.Shine(V(51.4f, y + 5.4f, -17f), V(44, y, -15), 42f, 4f);
        _m.Lantern(V(46.4f, y + 5.2f, -12.4f), 1.6f, 9f, 1.6f);
        Barrel(V(51.2f, y, -9.8f));
        _m.Close();
    }

    private System.Action _cell;
}
