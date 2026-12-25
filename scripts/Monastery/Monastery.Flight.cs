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

// 08 Under the table, 09 Sail loft, 10 Straw court, 11 Window of bells, 19 Swifts' attic, 12 Bellows.
public partial class Monastery
{
    // [texts]
    private const string NestWords = "Nestlings, fast asleep. The nest is lined with threads of teal cloth, the kind the wardens wear.";
    private const string RackWords = "Five pegs. Four of them have been empty for a long time.";
    // [/texts]

    /// <summary>Under the lowered hall and into the wall: a block, a wall that begins too high, and the glider above.</summary>
    private void UnderTheTable()
    {
        const float loft = 6f;
        _m.Open("SailLoft");
        _m.Shell(-34, -14, 0, 13, -5, 5, Lime, new Hole[] { new('E', 0, 3, 0, 4), new('E', 0, 6, 7.2f, 4), new('W', 3.4f, 2.6f, loft, 3.4f) });
        _m.Frame(V(-14, 0, 0), -Pi / 2f);
        _m.Frame(V(-34, loft, 3.4f), Pi / 2f, 2.6f, 3.4f);
        _m.Gallery(-20, -14, -5, 5, loft, Surface.PlanksX, "W");
        _m.Gallery(-34, -20, 2.1f, 5, loft, Surface.PlanksX, "N");
        _m.Rail(V(-20.1f, loft, -2f), V(-20.1f, loft, 2f));
        _m.Rail(V(-33.8f, loft, 2.2f), V(-20.2f, loft, 2.2f));
        foreach (float x in new[] { -31f, -26f }) Paint.Beam(V(x, loft - 2.4f, 5), V(x, loft - .5f, 2.4f), .22f, .26f, Tar);
        // The pier that carries the loft. Its rock begins higher than anybody can jump.
        _m.Box(-20, -18.9f, 0, loft - .34f, -4.9f, -2.1f, Surface.Stone, Grey, "Walls", "NSEW");
        _m.Holds(V(-20, 2.95f, -3.5f), Vector3.Left, 2.3f, loft - 2.95f);
        _m.Pillar(-19.4f, 4.4f, 0, loft - .5f);
        _m.Put(new PushBlock { Name = "Bench" }, V(-27.4f, .02f, -3.5f));
        foreach (int s in new[] { -1, 1 }) Paint.Beam(V(-28.6f, .02f, -3.5f + s * .86f), V(-20.1f, .02f, -3.5f + s * .86f), .1f, .06f, Copper);

        // The rack at the window. It can be seen from every floor of the refectory.
        Bars(V(-14.5f, 7.2f, 0), 6f, 4f, true);
        foreach (float z in new[] { -2.6f, 2.6f }) Paint.Block(V(-15.1f, loft, z), V(.24f, 3f, .24f), Oak, rough: .006f);
        Paint.Beam(V(-15.1f, loft + 2.9f, -2.8f), V(-15.1f, loft + 2.9f, 2.8f), .2f, .22f, Tar);
        for (int i = 0; i < 5; i++)
        {
            float z = -2f + i;
            Paint.Shaft(V(-15.2f, loft + 2.75f, z), V(-15.55f, loft + 2.88f, z), .05f, .04f, Copper, 6);
            Paint.Ring(V(-15.1f, loft + .012f, z), .3f, .3f, TheSink.Signs[i].SrgbToLinear() * (i == 0 ? 1f : .5f), 12);
        }
        // It hangs here until it is taken from this rack, also for a hero who starts with everything.
        _m.Put(new Keepsake { Name = "Glider", Id = "glider", Event = "monastery_glider", Lift = 1.1f }, V(-16.1f, loft, -2f));
        _m.Put(new Sight { Name = "RackSight", Words = RackWords, Near = 1.7f }, V(-16f, loft + .2f, 1.4f));
        var bird = _m.Put(new PaperBird { Name = "Bird", Way = new[] { V(-19, loft + 1.9f, 2.4f), V(-27, loft + 2.2f, 3.4f), V(-34.2f, loft + 1.8f, 3.4f), V(-39, loft + 2.4f, 3f), V(-46, 6f, 3f), V(-54, 2f, 3.4f) } }, V(-15.2f, loft + 2.98f, -1f), Pi / 2f);
        _wings = () => { if (IsInstanceValid(bird)) bird.Wake(); };
        _woken = Did("glider");
        if (_woken) bird.QueueFree();
        Rest("LoftRest", V(-17.4f, loft, 2.6f), Pi / 2f, V(5, 3, 5));

        // Sails that were never finished.
        for (int k = 0; k < 3; k++)
        {
            float x = -31.5f + k * 4f;
            Paint.Beam(V(x, 10.6f, -4.9f), V(x, 10.6f, 1.6f), .12f, .12f, Oak);
            foreach (float z in new[] { -4.2f, .9f }) { Paint.Shaft(V(x, 10.6f, z), V(x, 13, z), .025f, .025f, Rope, 5); Paint.Ring3(V(x, 10.6f, z), Vector3.Back, .1f, .025f, Rope, 8); }
            for (int i = 0; i < 4; i++) { float z = -4.4f + i * 1.45f, d = 3.4f - Abs(i - 1.5f) * .7f; Paint.Quad(V(x, 10.5f, z), V(x, 10.5f, z + 1.4f), V(x + .16f, 10.5f - d, z + 1.3f), V(x + .16f, 10.5f - d - .3f, z + .1f), k == 1 ? Chalk : Teal * (1f + .12f * i), .5f); }
        }
        Crate(V(-32.8f, 0, -4f), 1.2f, .2f);
        Crate(V(-32.6f, 0, 3.6f), 1f, -.1f);
        Barrel(V(-15.2f, 0, -4.2f), .9f);
        Sack(V(-15f, 0, 4.2f));
        foreach (var at in new[] { V(-31.4f, 0, -4.2f), V(-17.6f, loft, -4.3f), V(-15.4f, loft, 4.3f) }) _m.Put(new Urn(), at);
        _m.Window(V(-27f, 7.4f, -4.98f), 0, 1.7f, 3.8f);
        _m.Shine(V(-27, 10.6f, -4.4f), V(-22, 0, 3), 42f, 4.6f);
        _m.Sconce(V(-24, 3.2f, 5), Vector3.Forward, 7.5f, 1.4f);
        _m.Sconce(V(-14, 3.2f, -3.6f), Vector3.Left, 7f, 1.3f);
        _m.Lantern(V(-17.6f, loft + 4f, 0), 3f, 9f, 1.8f);
        for (int i = 0; i < 6; i++) Paint.Beam(V(-32.6f + i * 3.4f, 12.75f, -5), V(-32.6f + i * 3.4f, 12.75f, 5), .3f, .4f, Tar);
        _m.Close();
    }

    private System.Action _wings;
    private bool _woken;

    public override void _Process(double delta)
    {
        // The bird waits until the hero has put the find away.
        if (_woken || Hero(this) is not { } hero || !Did("glider") || hero.Current == Player.PlayerController.State.Find) return;
        _woken = true;
        _wings?.Invoke();
    }

    /// <summary>First across, with height to spare. Then up on the chaff that rises from the threshing floor.</summary>
    private void StrawCourt()
    {
        const float floor = -5f;
        _m.Open("StrawCourt");
        _m.Shell(-60, -35, floor, 37, -11, 11, Lime, new Hole[] { new('E', 3.4f, 2.6f, 6, 3.4f), new('E', 0, 5, Loft, 5.5f), new('N', -45, 4.4f, 27.6f, 4.2f) }, floor: Surface.Straw, floorTint: Mason.Straw, level: 0);
        _m.Frame(V(-35, 6, 3.4f), -Pi / 2f, 2.6f, 3.4f);
        _m.Ledge(-39, -35, -11, 7, floor, 6, sides: "NSW");
        _m.Ledge(-60, -51, -1, 8, floor, 0, sides: "NSE");
        _m.Stair(V(-58, floor, -9.4f), V(-39, 6, -9.4f), 3f);
        _m.Rail(V(-38.9f, 6, -7.7f), V(-38.9f, 6, .4f));
        // A step over the edge, where one jumps.
        Paint.Block(V(-39.3f, 5.82f, 3.4f), V(1.2f, .22f, 2.6f), Oak, rough: .004f);
        _m.Solid(V(-39.3f, 5.8f, 3.4f), V(1.2f, .2f, 2.6f));
        _m.Banner(V(-59.95f, 9.4f, 3.4f), Pi / 2f, 2.6f, 6f, Teal);
        Paint.Seal(V(-54.6f, .012f, 3.4f), 1.9f, true);

        var air = _m.Put(new PulseVent { Name = "Chaff", Radius = 3.2f, Height = 37.5f, Speed = 8.5f, Gather = 5.5f, Asleep = !Did("chaff") }, V(-45, floor, 2.5f));
        var plate = _m.Put(new WeighPlate { Name = "ChaffPlate", Needs = 3, Stays = true, Pressed = Did("chaff") }, V(-57.4f, 0, 3.4f));
        var fan = Whirl(V(-45, floor + 1f, 2.5f));
        fan.Emitting = Did("chaff");
        plate.Moved += down => { if (!down) return; Mark("chaff"); air.Set(true); fan.Emitting = true; Sfx.Play("iris_open", V(-45, 0, 2.5f), -6f); };
        _m.Line(Copper, .05f, 0f, V(-56f, .05f, 3.4f), V(-51f, .05f, 3.4f), V(-50.95f, floor + .1f, 3.4f), V(-48.4f, floor + .1f, 3f));
        // Bales and heaps to fall into.
        for (int i = 0; i < 13; i++)
        {
            float x = Paint.Range(-49.5f, -40.5f), z = i % 2 == 0 ? Paint.Range(7f, 10f) : Paint.Range(-6.4f, -4f);
            float yaw = Paint.Range(-.4f, .4f);
            Paint.Block(V(x, floor, z), V(1.5f, .8f, .9f), Mason.Straw * Paint.Range(.8f, 1.06f), yaw, rough: .04f);
            _m.Solid(V(x, floor, z), V(1.5f, .8f, .9f), yaw, "Straw");
            foreach (float k in new[] { -.4f, .4f }) Paint.Block(V(x, floor - .01f, z) + new Basis(Vector3.Up, yaw) * V(k, 0, 0), V(.06f, .84f, .94f), Rope, yaw, rough: .01f);
        }
        for (int i = 0; i < 9; i++) { float a = Paint.Range(0, Tau), r = Paint.Range(3.8f, 5.4f); Paint.Boulder(V(-45, floor, 2.5f) + Radial(a) * r * V(.8f, 0, 1f), Paint.Range(.6f, 1.1f), Mason.Straw * Paint.Range(.85f, 1.1f), .45f, 0f, 3, 9); }
        // A slow net of beams high above, and swallows' nests.
        for (int i = 0; i < 5; i++) Paint.Beam(V(-58f + i * 5.6f, 36.4f, -11), V(-58f + i * 5.6f, 36.4f, 11), .4f, .6f, Tar);
        foreach (float z in new[] { -4f, 4f }) _m.Window(V(-59.98f, 22f, z * 1.4f), Pi / 2f, 1.8f, 6f);
        _m.Window(V(-52f, 14f, 10.98f), Pi, 1.6f, 5f);
        _m.Window(V(-43f, 14f, 10.98f), Pi, 1.6f, 5f);
        _m.Shine(V(-58.6f, 27f, 4f), V(-43, -4, 0), 28f, 8f, fog: 2.2f);
        _m.Shine(V(-46.5f, 35.4f, -6f), V(-46, 0, 2), 34f, 7f, fog: 2.4f);
        _m.Sconce(V(-35, 9.4f, -3f), Vector3.Left, 8f, 1.4f);
        _m.Sconce(V(-60, 3.4f, 7f), Vector3.Right, 8f, 1.4f);
        _m.Sconce(V(-49f, 1f, -11), Vector3.Back, 8f, 1.2f);
        _m.Frame(V(-35, Loft, 0), -Pi / 2f, 5f, 5.5f, Teal);
        _m.Frame(V(-45, 27.6f, -11), 0, 4.4f, 4.2f);
        foreach (var at in new[] { V(-36f, 6, -5.6f), V(-59.2f, 0, 0f), V(-59.2f, 0, 7.2f) }) _m.Put(new Urn(), at);
        _m.Close();
    }

    /// <summary>Straw that dances in rising air.</summary>
    private CpuParticles3D Whirl(Vector3 at)
    {
        var fade = new Gradient();
        fade.SetColor(0, new Color(.95f, .76f, .38f));
        fade.SetColor(1, new Color(.86f, .66f, .3f, 0f));
        return _m.Put(new CpuParticles3D
        {
            Name = "Straws", Amount = 160, Lifetime = 4.4f, Mesh = new BoxMesh { Size = new Vector3(.03f, .3f, .03f), Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha } },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring, EmissionRingAxis = Vector3.Up, EmissionRingRadius = 2.9f, EmissionRingInnerRadius = .3f, EmissionRingHeight = .5f, Direction = Vector3.Up, Spread = 9f, Gravity = Vector3.Zero,
            InitialVelocityMin = 5.5f, InitialVelocityMax = 9f, TangentialAccelMin = .5f, TangentialAccelMax = 2.4f, RadialAccelMin = -.7f, RadialAccelMax = -.2f, AngleMax = 360f, AngularVelocityMin = -200f, AngularVelocityMax = 200f, ColorRamp = fade,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        }, at);
    }

    /// <summary>+ Through a gap in the wall, to the left above the chaff.</summary>
    private void SwiftsAttic()
    {
        const float y = 27.6f;
        _m.Open("Attic");
        _m.Shell(-51, -39, y, 33.4f, -21, -12, Lime, new Hole[] { new('S', -45, 4.4f, y, 4.2f) }, floor: Surface.PlanksX, floorTint: Oak);
        _m.Put(new Coffer { Name = "AtticCoffer", Id = "monastery_attic_coffer", Holds = new[] { "honey:2", "sunwort" }, Arrows = 0 }, V(-49.2f, y, -19.8f), .5f);
        // The nest: twigs, five little heads, and threads of a cape.
        var nest = V(-41.6f, y + .9f, -19.2f);
        Crate(V(-41.6f, y, -19.2f), .9f, .3f);
        for (int i = 0; i < 26; i++) { float a = i * 2.4f; Paint.Shaft(nest + Radial(a) * .5f + Up(.06f + i % 4 * .06f), nest + Radial(a + 1.1f) * .52f + Up(.1f + i % 3 * .07f), .035f, .02f, Oak * Paint.Range(.7f, 1.2f), 5); }
        for (int i = 0; i < 9; i++) { float a = i * 1.9f; Paint.Tri(nest + Radial(a) * .3f + Up(.24f), nest + Radial(a + .3f) * .56f + Up(.3f), nest + Radial(a + .2f) * .62f + Up(-.04f), Teal * 1.3f, .2f); }
        for (int i = 0; i < 4; i++) { var at = nest + Radial(i * Tau / 4f + .4f) * .2f + Up(.26f); Paint.Boulder(at, .11f, Ink * 2f, 1f, 0f, 2, 7, true); Paint.Shaft(at + Radial(i * 1.7f) * .08f, at + Radial(i * 1.7f) * .17f, .03f, 0f, Gold, 5); }
        _m.Put(new Sight { Name = "Nest", Words = NestWords, Near = 2f }, V(-42.6f, y + .1f, -18.4f));
        for (int i = 0; i < 6; i++) { float x = -50f + i * 2f; Paint.Beam(V(x, 33.2f, -21), V(x, 29.6f, -12.2f), .24f, .26f, Tar); }
        for (int i = 0; i < 8; i++) Paint.Boulder(V(Paint.Range(-50, -40), y, Paint.Range(-20.6f, -14)), Paint.Range(.3f, .7f), Mason.Straw * Paint.Range(.8f, 1.1f), .4f, 0f, 2, 8);
        _m.Window(V(-46f, 29.4f, -20.98f), 0, 1.4f, 2.4f);
        _m.Shine(V(-46, 31.6f, -20.4f), V(-44, y, -14), 44f, 3.6f);
        _m.Lantern(V(-45, 31.4f, -16f), 1.8f, 8f, 1.4f);
        _m.Close();
    }

    /// <summary>Between two bells and down to the rafters. The great table is a long way below by now.</summary>
    private void WindowOfBells()
    {
        const float floor = 17f;
        _m.Open("Bells");
        _m.Shell(-34, -14, floor, 36, -5, 5, Lime, new Hole[] { new('W', 0, 5, Loft, 5.5f), new('E', 0, 5, Rafters, 6) });
        _m.Gallery(-34, -31.6f, -5, 5, Loft, Surface.PlanksZ, "E");
        _m.Ledge(-16.6f, -14, -5, 5, floor, Rafters, sides: "W");
        _m.Stair(V(-22.6f, floor, 0), V(-16.6f, Rafters, 0), 5f);
        _m.Frame(V(-14, Rafters, 0), -Pi / 2f, 5f, 6f);
        foreach (int s in new[] { -1, 1 })
        {
            var at = V(-24.6f, 27.4f, s * 2.9f);
            _m.Put(new Chime { Name = s < 0 ? "BellNorth" : "BellSouth", Rope = 4.4f, Size = 1.7f, Voice = s < 0 ? "bell_dawn" : "bell_dusk", Pitch = 1.1f, Repeats = true }, at);
            // Whoever brushes past makes it sing.
            var bell = (Chime)_m.Room.GetNode(s < 0 ? "BellNorth" : "BellSouth");
            VaultKit.Trigger(_m.Room, new SphereShape3D { Radius = 1.7f }, at).BodyEntered += _ => bell.TakeHit(default);
        }
        Paint.Beam(V(-24.6f, 32f, -5), V(-24.6f, 32f, 5), .5f, .5f, Oak);
        for (int i = 0; i < 5; i++) Paint.Beam(V(-32.4f + i * 4f, 35.7f, -5), V(-32.4f + i * 4f, 35.7f, 5), .3f, .4f, Tar);
        foreach (int s in new[] { -1, 1 })
        {
            _m.Window(V(-20f, 25f, s * 4.98f), s < 0 ? 0 : Pi, 1.6f, 5f);
            _m.Banner(V(-29.4f, 27f, s * 4.95f), s < 0 ? 0 : Pi, 1.5f, 6f, s < 0 ? Teal : Red);
        }
        _m.Shine(V(-20, 29.6f, 4.4f), V(-24, floor, -3), 36f, 6f, fog: 2f);
        _m.Sconce(V(-14, 24.6f, 3.6f), Vector3.Left, 8f, 1.3f);
        _m.Sconce(V(-31, 21f, -5), Vector3.Back, 8f, 1.2f);
        foreach (var at in new[] { V(-33f, floor, -4f), V(-32.8f, floor, 4f) }) _m.Put(new Urn(), at);
        _m.Close();
    }

    /// <summary>The plate wants somebody on it, and the plume wants somebody in it. An iron can be one of the two.</summary>
    private void Bellows()
    {
        const float floor = 16f, walk = 26f;
        _m.Open("Bellows");
        _m.Shell(-14, 13, floor, 36, -34, -12, Lime, new Hole[] { new('S', -9, 3, Rafters, 4), new('E', -27, 3, walk, 4) }, level: Rafters);
        _m.Frame(V(-9, Rafters, -12), Pi);
        _m.Frame(V(13, walk, -27), -Pi / 2f);
        _m.Ledge(-14, 2, -17, -12, floor, Rafters, sides: "NE");
        _m.Stair(V(12, floor, -13.7f), V(2, Rafters, -13.7f), 3f);
        _m.Gallery(8.6f, 13, -34, -21, walk, Surface.PlanksZ, "SW");
        _m.Rail(V(8.7f, walk, -21.1f), V(12.8f, walk, -21.1f));
        foreach (float z in new[] { -32f, -27.5f, -23f }) Paint.Beam(V(13, walk - 3.2f, z), V(8.9f, walk - .5f, z), .28f, .32f, Tar);

        var air = _m.Put(new PulseVent { Name = "Plume", Radius = 3f, Height = 17f, Speed = 8f, Gather = 5f, Asleep = true }, V(-2, floor, -25));
        var fan = Whirl(V(-2, floor + .6f, -25));
        (fan.Emitting, fan.Lifetime, fan.Amount) = (false, 2f, 60);
        var plate = _m.Put(new WeighPlate { Name = "BellowsPlate", Needs = 3 }, V(-4.6f, Rafters, -14.4f));
        // The bellows themselves: a lid of leather and wood that goes down with the plate.
        var lid = new Node3D { Name = "Lid" };
        lid.AddChild(new MeshInstance3D
        {
            Mesh = _m.Loose(() =>
            {
                for (int i = 0; i < 4; i++) Paint.Block(Up(i * .42f), V(4.4f - i * .16f, .4f, 3.4f - i * .16f), i % 2 == 0 ? Paint("7a4a33") : Paint("5b382a"), taper: i % 2 == 0 ? -.05f : .05f, rough: .02f);
                Paint.Block(Up(1.66f), V(4.5f, .2f, 3.5f), Oak, rough: .01f);
                foreach (int s in new[] { -1, 1 }) Paint.Beam(V(s * 1.2f, 1.9f, -1.8f), V(s * 1.2f, 1.9f, 1.8f), .24f, .14f, Copper);
            }),
        });
        _m.Put(lid, V(-10.6f, floor, -26));
        _m.Solid(V(-10.6f, floor, -26), V(4.4f, 1.5f, 3.4f));
        Paint.Firm = true;
        Paint.Shaft(V(-8.2f, floor + .5f, -25.6f), V(-4.6f, floor + .3f, -25.1f), .42f, .34f, Copper, 12);
        Paint.Firm = false;
        plate.Moved += down =>
        {
            air.Set(down);
            fan.Emitting = down;
            lid.CreateTween().TweenProperty(lid, "scale:y", down ? .45f : 1f, down ? .5f : 1.4f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        };
        _m.Line(Copper, .045f, 0f, V(-6f, Rafters + .05f, -14.4f), V(-10.6f, Rafters + .05f, -14.4f), V(-10.6f, Rafters + .05f, -17f), V(-10.6f, floor + 1.9f, -24.4f));
        Load("BellowsIron", Weights.Load.Iron, V(-12.4f, Rafters, -15.4f));
        Reset("BellowsReset", V(.8f, Rafters, -16f), () => Return("BellowsIron"));

        var cage = Door("FreightCage", V(13.5f, walk, -27), true, Did("cage"), Gate.Make.Grille);
        var pin = _m.Put(new Brake { Name = "CagePin", Released = Did("cage") }, V(12.95f, walk, -23.4f), -Pi / 2f);
        pin.Let += () => { Mark("cage"); cage.Open(); };
        Rest("BellowsRest", V(-9, Rafters, -14), 0, V(4, 3, 4));
        _m.Put(new Tablet { Name = "BellowsWord", Text = "One treads, one flies. The brothers were never fewer than two." }, V(-12.9f, Rafters, -13f), Pi / 4f);

        for (int i = 0; i < 6; i++) Paint.Beam(V(-12.4f + i * 4.6f, 35.6f, -34), V(-12.4f + i * 4.6f, 35.6f, -12), .36f, .5f, Tar);
        _m.Window(V(-7f, 26f, -33.98f), 0, 1.8f, 5.4f);
        _m.Window(V(2f, 26f, -33.98f), 0, 1.8f, 5.4f);
        _m.Shine(V(-6, 31, -33f), V(-3, floor, -20), 34f, 6.5f, fog: 2.2f);
        _m.Sconce(V(-14, 23.4f, -14.4f), Vector3.Right, 8f, 1.4f);
        _m.Sconce(V(13, walk + 3.2f, -31), Vector3.Left, 8f, 1.4f);
        _m.Sconce(V(6, 19.4f, -12), Vector3.Forward, 8f, 1.2f);
        _m.Banner(V(-13.95f, 32f, -25), Pi / 2f, 2.2f, 7f, Teal);
        foreach (var at in new[] { V(12.2f, walk, -33.2f), V(12.2f, floor, -20f), V(-13.2f, floor, -18.4f) }) _m.Put(new Urn(), at);
        for (int i = 0; i < 7; i++) Barrel(V(Paint.Range(4, 11), floor, Paint.Range(-33, -29)), Paint.Range(.8f, 1.1f));
        _m.Close();
    }
}
