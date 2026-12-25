using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Foes;
using HeroQuest.Mill;
using HeroQuest.Monastery;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.Monastery.Mason;
using static HeroQuest.World.Painter;

namespace HeroQuest.Forge;

// The hot side: 06 Coke ovens, 07 Split flue.
public partial class ForgeInTheSnow
{
    // [texts]
    private const string PilotWords = "A small fire lights the big one. This one has gone out. Beside it a pair of bellows with a flint in its beak.";
    private const string FlueWords = "Two tarred lines hold a plate over the gutter. One can be seen from here. The other runs down behind the chimney, and iron covers it on the side that looks this way.";
    // [/texts]

    /// <summary>06: three Cinderlings between low walls, and a pilot light that has gone out.</summary>
    private void CokeOvens()
    {
        _m.Open("CokeOvens");
        _m.Shell(2, 21, Coke, 9, 14, 34, White, new Hole[] { new('N', 12, 3, Hall, 4), new('E', 28, 3, Coke, 4) }, floor: Surface.Stone, floorTint: Cinder, level: Coke);
        _m.Frame(V(12, Hall, 14), 0, sign: Ember);
        _m.Frame(V(21, Coke, 28), -Pi / 2f);
        _m.Ledge(9, 15, 14, 17, Coke, Hall, tint: Flag);
        _m.Stair(V(12, Coke, 23), V(12, Hall, 17), 3f, tint: Rough);
        bool lit = Did("oven");
        var gate = Door("OvenGate", V(21.5f, Coke, 28), true, lit);
        // Low walls to stand behind, and five ovens in the west and the south.
        foreach (float z in new[] { 20.4f, 25.6f, 30.4f })
        {
            for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) Paint.Block(V(3.4f + i * 1.1f + .4f * (j % 2), Coke + j * .62f, z), V(1.08f, .62f, .7f), Basalt * Paint.Range(.8f, 1.05f), rough: .02f);
            _m.Solid(V(5.2f, Coke, z), V(4.7f, 1.25f, .7f));
        }
        var mouths = new System.Collections.Generic.List<(ShaderMaterial Look, OmniLight3D Light)>();
        void Oven(Vector3 at, float yaw)
        {
            Paint.At = new Transform3D(new Basis(Vector3.Up, yaw), at);
            Paint.Firm = true;
            for (int i = 0; i < 9; i++) { float a = Pi * (i + .5f) / 9f; Paint.Beam(V(Cos(a) * .8f, 1f + Sin(a) * .8f, .1f), V(Cos(a) * 1.3f, 1f + Sin(a) * 1.3f, .1f), .46f, .5f, Brick * Paint.Range(.8f, 1.05f), Vector3.Back); }
            foreach (int s in new[] { -1, 1 }) Paint.Block(V(s * 1.05f, 0, .1f), V(.5f, 1.05f, .5f), Brick * .9f, rough: .012f);
            Paint.Block(V(0, 0, .16f), V(2.6f, .3f, .7f), Basalt, rough: .012f);
            Paint.Firm = false;
            Paint.At = Transform3D.Identity;
            var look = VaultKit.Pigment(new Color("ff8a3a"), lit ? 1.9f : .06f);
            var turn = new Basis(Vector3.Up, yaw);
            _m.Put(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .84f, BottomRadius = .84f, Height = .05f, RadialSegments = 18, Material = look }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, at + Up(1.02f) + turn * Vector3.Back * .06f).Basis = turn * new Basis(Vector3.Right, Pi / 2f);
            mouths.Add((look, VaultKit.Light(_m.Room, at + Up(1.3f) + turn * Vector3.Back * 1.1f, VaultKit.Flame, 8f, lit ? 2f : 0f)));
        }
        Oven(V(2.06f, Coke, 23), Pi / 2f);
        Oven(V(2.06f, Coke, 28), Pi / 2f);
        Oven(V(6f, Coke, 33.94f), Pi);
        Oven(V(10f, Coke, 33.94f), Pi);
        Oven(V(14f, Coke, 33.94f), Pi);
        if (!Did("coke"))
        {
            var pack = new[] { Foe.Put(_m.Room, "cinderling", V(5, Coke + .05f, 23), Pi / 2f), Foe.Put(_m.Room, "cinderling", V(6, Coke + .05f, 28), Pi / 2f), Foe.Put(_m.Room, "cinderling", V(17.6f, Coke + .05f, 24), -Pi / 2f) };
            _watch += () => { if (pack != null && pack.All(f => !IsInstanceValid(f) || f.Health <= 0)) { pack = null; Mark("coke"); } };
        }
        // The pilot: a torch lights it, or the bellows beside it.
        var pilot = _m.Put(new VaultProp { Name = "Pilot", Prop = "Brazier", Cold = !lit, LightRange = 10f }, V(18.6f, Coke, 32.2f));
        void Fire()
        {
            if (Did("oven")) return;
            Mark("oven");
            foreach (var (look, light) in mouths)
            {
                var glow = CreateTween();
                glow.TweenInterval(GD.Randf() * .8f);
                glow.TweenMethod(Callable.From<float>(g => { look.SetShaderParameter("glow", g); light.LightEnergy = g; }), .06f, 1.9f, 1.4f);
            }
            Sfx.Play("vent_wake", V(8, Coke, 32), 4f, .6f);
            Music.Sting("solved");
            gate.Open();
        }
        pilot.Lit += Fire;
        Crank("PilotBellows", V(16.4f, Coke, 32.4f), Lang.Key("Work the bellows"), () => pilot.Ignite()).When = () => !Did("oven");
        Paint.Block(V(17.4f, Coke, 32.9f), V(.5f, .5f, .8f), Leather, .3f, .2f, .02f);
        if (!lit) _m.Put(new Sight { Name = "PilotSight", Words = PilotWords, Near = 1.7f }, V(17.6f, Coke + .3f, 31f));
        // Heaps of coke, a shovel, carts of iron.
        foreach (var (x, z, r) in new[] { (19.4f, 16.4f, 1.3f), (3.6f, 16f, 1.4f), (19.6f, 21.6f, .9f) }) { for (int i = 0; i < 12; i++) Paint.Boulder(V(x, Coke, z) + Radial(i * 2.4f) * r * Sqrt(i / 12f) + Up(.5f * (1f - i / 12f)), Paint.Range(.2f, .42f), Coal * Paint.Range(.9f, 1.6f), .8f, 0f, 2, 6, true); _m.Solid(V(x, Coke, z), r * .95f, .28f); _m.Solid(V(x, Coke, z), r * .55f, .56f); }
        for (int i = 0; i < 3; i++) Paint.Beam(V(2, 8.6f, 18f + i * 6f), V(21, 8.6f, 18f + i * 6f), .5f, .6f, Tar);
        Pipe(Mason.Copper, .26f, V(3, 7.6f, 33), V(20, 7.6f, 33), V(20, 7.6f, 28));
        // It comes out of the wall and leaves through the ceiling, and hangs from iron straps in between.
        Paint.Shaft(V(2, 7.6f, 33), V(3, 7.6f, 33), .26f, .26f, Mason.Copper * .95f, 10);
        Paint.Shaft(V(20, 7.32f, 28), V(20, 9, 28), .27f, .27f, Mason.Copper * .95f, 10);
        foreach (var (p, q) in new[] { (V(2, 7.6f, 33), V(2.12f, 7.6f, 33)), (V(20, 8.88f, 28), V(20, 9, 28)), (V(20, 7.9f, 28), V(20, 8.05f, 28)) }) Paint.Shaft(p, q, .36f, .36f, Mason.Iron, 10);
        foreach (var (at, roof, along) in new[] { (V(5.6f, 7.6f, 33), 9f, Vector3.Right), (V(10, 7.6f, 33), 9f, Vector3.Right), (V(14.4f, 7.6f, 33), 9f, Vector3.Right), (V(18.4f, 7.6f, 33), 9f, Vector3.Right), (V(20, 7.6f, 30), 8.3f, Vector3.Back) })
        {
            Paint.Ring3(at, along, .3f, .035f, Mason.Iron, 12);
            Paint.Shaft(at + Up(.3f), at with { Y = roof }, .03f, .03f, Mason.Iron, 5);
        }
        Lamps((V(2, 2.6f, 18), Vector3.Right), (V(21, 2.8f, 18), Vector3.Left), (V(21, 2.6f, 24.4f), Vector3.Left));
        Pall(V(16.6f, 6.6f, 14.06f), 0, 1.6f, 3.4f, Paint("8a3d24"));
        _m.Put(new ArrowRack { Fills = 30 }, V(9.8f, Hall, 14.8f));
        Jug(V(14.4f, Hall, 14.8f), true);
        Jug(V(20, Coke, 30.4f), true);
        Rest("OvenRest", V(12, Hall, 15.6f), Pi, V(5, 3, 2.6f));
        _m.Close();
    }

    /// <summary>07: two lines, one behind a chimney. The axe comes home through walls, and through whatever is in its way.</summary>
    private void SplitFlue()
    {
        _m.Open("SplitFlue");
        _m.Shell(22, 44, Coke, 10, 19, 38, White, new Hole[] { new('W', 28, 3, Coke, 4), new('N', 26, 3, Hall, 4) }, floor: Surface.Stone, floorTint: Cinder, level: Coke);
        _m.Frame(V(22, Coke, 28), Pi / 2f);
        _m.Frame(V(26, Hall, 19), 0, sign: Ember);
        _m.Shell(24.3f, 27.7f, Hall, 5.8f, 14, 18, Rough, new Hole[] { new('N', 26, 3, Hall, 4), new('S', 26, 3, Hall, 4) }, Surface.Stone);
        _m.Ledge(22, 30.4f, 19, 22.4f, Coke, Hall, tint: Flag);
        _m.Stair(V(28.8f, Coke, 28.2f), V(28.8f, Hall, 22.4f), 3f, tint: Rough);
        // The eastern half belongs to the machines. Bars keep feet out and let blades pass.
        const float fence = 36f;
        Bars(V(fence, Coke, 28.5f), 19f, 3.4f, true);
        Stack(V(33.4f, Coke, 32f), 1.4f, 11.6f);
        bool near = Did("neartie"), hot = Did("hot");
        var first = _m.Put(new Lashing { Name = "NearTie", High = 7.6f, Cut = near }, V(39.6f, Coke, 25.4f), -Pi / 2f);
        var second = _m.Put(new Lashing { Name = "FarTie", Sleeved = true, High = 7.6f, Cut = hot }, V(38.8f, Coke, 32f), -Pi / 2f);
        // The plate hangs over the gutter. With both lines gone it tips.
        var plate = _m.Put(new Node3D { Name = "FluePlate" }, V(40.6f, 6.2f, 28.7f));
        plate.AddChild(new MeshInstance3D { Mesh = _m.Loose(() => { Paint.Block(V(0, 0, 0), V(3.4f, .22f, 7.6f), Mason.Iron, rough: .01f); foreach (int s in new[] { -1, 1 }) Paint.Block(V(0, .2f, s * 3.7f), V(3.4f, .5f, .2f), Mason.Iron, rough: .008f); Paint.Block(V(1.6f, .2f, 0), V(.2f, .5f, 7.4f), Mason.Iron, rough: .008f); }) });
        var pool = new MeshInstance3D { Mesh = new BoxMesh { Size = V(3f, .1f, 7f) }, Position = V(0, .3f, 0), MaterialOverride = VaultKit.Pigment(VaultKit.Flame, 2.2f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = !hot };
        plate.AddChild(pool);
        VaultKit.Light(_m.Room, V(40.6f, 7.8f, 28.7f), VaultKit.Flame, 11f, 2f);
        var stream = new Casting { Name = "FlueStream", Way = V(-.94f, 0, -.34f).Normalized(), Seconds = 2.6f, Now = hot ? Casting.State.Molten : Casting.State.Empty, Shape = _m.Loose(() =>
        {
            Vector3[] line = { V(38.6f, 5.7f, 28.7f), V(35f, 5.3f, 24f), V(28f, 4.8f, 21.2f), V(24.6f, 4.6f, 20.4f), V(24.4f, 4.5f, 19.1f) };
            for (int i = 0; i + 1 < line.Length; i++) Paint.Beam(line[i], line[i + 1], .42f, .14f, Colors.White);
        }) };
        _m.Put(stream, Vector3.Zero);
        Vector3[] gutter = { V(38.8f, 5.5f, 28.8f), V(35f, 5.1f, 24f), V(28f, 4.6f, 21.2f), V(24.6f, 4.4f, 20.4f), V(24.4f, 4.3f, 19.1f) };
        for (int i = 0; i + 1 < gutter.Length; i++)
        {
            Paint.Beam(gutter[i], gutter[i + 1], .7f, .12f, Mason.Iron);
            var side = (gutter[i + 1] - gutter[i]).Cross(Vector3.Up).Normalized() * .34f;
            foreach (int s in new[] { -1, 1 }) Paint.Beam(gutter[i] + side * s + Up(.14f), gutter[i + 1] + side * s + Up(.14f), .1f, .3f, Mason.Iron);
            Paint.Shaft(gutter[i], gutter[i] with { Y = 10f }, .04f, .04f, Mason.Iron, 5);
        }
        plate.Rotation = new Vector3(0, 0, hot ? .5f : 0f);
        void Tip()
        {
            if (!first.Cut || !second.Cut) { if (first.Cut) Mark("neartie"); Overlay.Whisper(first.Cut ? "One of two. The plate hangs askew, and the metal in it leans against the rim." : "One of two. The nearer line still holds the plate."); return; }
            Mark("neartie");
            Mark("hot");
            var tip = CreateTween();
            tip.TweenProperty(plate, "rotation:z", .5f, .8f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
            tip.TweenCallback(Callable.From(() => { pool.Visible = false; stream.Pour(); }));
            tip.TweenInterval(1.6f);
            tip.TweenCallback(Callable.From(() => { Overlay.Whisper("Bright metal runs along the gutter, through the wall, and into the second bucket."); Filled(false); }));
        }
        first.Parted += Tip;
        second.Parted += Tip;
        _m.Put(new Sight { Name = "FlueSight", Words = FlueWords, Near = 2.2f }, V(34.4f, Coke + .3f, 28.6f));
        // Two marks on the floor: here one throws, there one calls.
        foreach (var (x, z) in new[] { (28f, 36.6f), (28.6f, 32f) }) { Paint.Ring(V(x, Coke + .015f, z), .7f, .1f, Bronze, 24); Paint.Ring(V(x, Coke + .015f, z), .3f, .3f, z > 34f ? Ember : Robe, 16); }
        for (float z = 20; z < 38; z += 1.02f) Paint.Block(V(43.94f, Coke, z), V(.14f, 4.4f, .96f), Mason.Oak * Paint.Range(.7f, .92f), rough: .012f);
        for (int i = 0; i < 9; i++) Paint.Boulder(V(38f + (i * 1.7f) % 5f, Coke, 21f + (i * 3.1f) % 15f), Paint.Range(.2f, .5f), Coal * 1.4f, .6f, 0f, 2, 7);
        Lamps((V(22, 2.6f, 33), Vector3.Right), (V(33, 2.8f, 38), Vector3.Forward), (V(22, 5f, 24.4f), Vector3.Right));
        Pall(V(22.06f, 7.4f, 34), Pi / 2f, 1.6f, 4f, Paint("8a3d24"));
        Jug(V(23, Coke, 37), true);
        Jug(V(34.8f, Coke, 37));
        Rest("FlueRest", V(24.4f, Coke, 30), -Pi / 2f, V(4, 3, 6));
        _m.Close();
    }
}
