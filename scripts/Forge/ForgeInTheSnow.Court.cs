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

namespace HeroQuest.Forge;

// 17 White line, 18 Second cup.
public partial class ForgeInTheSnow
{
    // [texts]
    private const string SecondWords = "He has put his hammer away. On the table stands a second cup, and this time it is clear for whom.";
    private const string CollarWords = "Three collars of iron lie in a row beside the anvil. The haft they sat on is bare, and exactly as thick as a hole in the pier at the Sink.";
    // [/texts]

    /// <summary>The middle of the court, and what is laid into its floor.</summary>
    public static readonly Vector3 Court = new(-68f, Walk, -2f);
    public const float Stone = 3.6f, Moat = 9.6f, Dais = 2.2f, CourtHalf = 17f;
    /// <summary>Where the warden kneels in the third exchange, and where the hero stands.</summary>
    public static readonly Vector3 Kneels = new(-81.2f, Walk, 7.27f), Step = new(-54.2f, Walk + Dais, 8f);
    /// <summary>The four quarters of iron around the stone; the top of the step; the floor around it.</summary>
    public readonly MeltPatch[] Quarters = new MeltPatch[4];
    public MeltPatch StepIron, FloorIron;
    public readonly Feather[] Shutters = new Feather[4];
    /// <summary>Three plates in the floor, and the row that one of them brings into line.</summary>
    public readonly Vector3[] Plates = new Vector3[3];
    public RingRow Cuffs, Nest;
    public RingTarget HammerEye;
    private readonly float[] _chill = new float[4];
    private readonly ShaderMaterial[] _plateLook = new ShaderMaterial[3];
    private RingTarget _cart;
    private readonly RingTarget[] _nest = new RingTarget[4];
    /// <summary>Seconds that the middle cuff stays in line.</summary>
    public float InLine;
    /// <summary>The plate that is waiting for a blow, or -1.</summary>
    public int Armed = -1;
    /// <summary>The four rings of the last exchange hang down.</summary>
    public bool Lowered;
    private Smith Warden => GetNodeOrNull<BossRoom>("WhiteLine/Lair")?.Boss is Smith { Fallen: false } boss && IsInstanceValid(boss) ? boss : null;

    /// <summary>17: a square court under a violet light. A white line, an island of stone, and iron all around it.</summary>
    private void WhiteLine()
    {
        _m.Open("WhiteLine");
        float x0 = Court.X - CourtHalf, x1 = Court.X + CourtHalf, z0 = Court.Z - CourtHalf, z1 = Court.Z + CourtHalf;
        _m.Shell(x0, x1, Walk, -1.2f, z0, z1, White, new Hole[] { new('E', Court.Z, 3, Walk, 4), new('W', Court.Z, 3, Walk, 4) }, floorTint: Basalt);
        _m.Frame(V(x1, Walk, Court.Z), -Pi / 2f);
        _m.Frame(V(x0, Walk, Court.Z), Pi / 2f, sign: Robe);
        bool won = Did("warden");
        Mesh Sector(float r0, float r1, float a0, float a1) => _m.Loose(() =>
        {
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                float a = Lerp(a0, a1, i / (float)n), b = Lerp(a0, a1, (i + 1f) / n);
                for (int k = 0; k < 3; k++) { float p = Lerp(r0, r1, k / 3f), q = Lerp(r0, r1, (k + 1) / 3f); Paint.Quad(Radial(a) * p, Radial(b) * p, Radial(b) * q, Radial(a) * q, Colors.White); }
            }
        });
        for (int i = 0; i < 4; i++)
        {
            float a0 = i * Pi / 2f, a1 = a0 + Pi / 2f;
            int me = i;
            Quarters[i] = _m.Put(new MeltPatch { Name = $"Quarter{i + 1}", Shape = Sector(Stone, Moat, a0 + .015f, a1 - .015f), Covers = p => { float r = new Vector2(p.X, p.Z).Length(), t = PosMod(Atan2(p.Z, p.X), Tau); return r > Stone + .1f && r < Moat - .1f && t >= a0 && t < a1; } }, Court + Up(.03f));
            // Over every quarter hangs a hood full of snow, and on the wall its feather.
            float m = (a0 + a1) / 2f;
            var hood = Court + Radial(m) * 6.6f + Up(8f);
            _m.Put(new Blast { Name = $"CourtHood{i + 1}", Cold = true, On = () => _chill[me] > 0f, Aims = new[] { V(0, -8f, 0) }, Wide = 2.6f, Size = 1.5f }, hood);
            Paint.Shaft(hood + Up(1.2f), hood with { Y = -1.2f }, .2f, .2f, Mason.Iron, 9);
            bool east = Cos(m) > 0f;
            // The one over the step hangs further along the wall: at the mark up there the camera needs the place.
            Shutters[i] = Plume($"Shutter{i + 1}", V(east ? x1 - .5f : x0 + .5f, Walk + 4.6f, Court.Z + (i == 0 ? 12.4f : Sign(Sin(m)) * 9.4f)), east ? -Pi / 2f : Pi / 2f, () => { }, 1.5f);
            Shutters[i].Struck += () =>
            {
                _chill[me] = 1.6f;
                Sfx.Play("snow_fall", hood, 2f, 1.2f);
                if (Quarters[me].Chill()) Sfx.Play("metal_quench", Court + Radial(m) * 6f);
            };
            Pipe(Paint("8fb2c4"), .13f, Shutters[i].Position + V(0, 1.4f, 0), Shutters[i].Position with { Y = -2.2f }, hood with { Y = -2.2f });
        }
        // The island: a flat stone, and around the iron a ring of brass.
        Paint.Shaft(Court - Up(.2f), Court + Up(.05f), Stone, Stone - .05f, Dressed * .8f, 40);
        Paint.Ring(Court + Up(.056f), Stone - .1f, .16f, Bronze, 48);
        Paint.Ring(Court + Up(.02f), Moat + .24f, .24f, Bronze, 72);
        Paint.Ring(Court + Up(.06f), 1.5f, 1.5f, Night, 26);
        Paint.Ring(Court + Up(.064f), 1.4f, .1f, Gold, 26);
        // The white line that he has drawn, right across.
        Paint.Quad(V(x1 - 2.6f, Walk + .016f, z0 + .4f), V(x1 - 2.4f, Walk + .016f, z0 + .4f), V(x1 - 2.4f, Walk + .016f, Court.Z + 5.6f), V(x1 - 2.6f, Walk + .016f, Court.Z + 5.6f), Cream);

        // Three plates outside of the ring. Only one waits at a time.
        for (int i = 0; i < 3; i++)
        {
            float a = Pi * .5f + i * Tau / 3f + .42f;
            Plates[i] = Court + Radial(a) * 12.3f;
            Paint.Ring(Plates[i] + Up(.02f), 1.25f, .22f, Mason.Iron * 1.3f, 30);
            Paint.Ring(Plates[i] + Up(.018f), 1.05f, 1.05f, Night, 26);
            _plateLook[i] = VaultKit.Pigment(TheSink.Signs[4], .05f);
            _m.Put(new MeshInstance3D { Name = $"Plate{i + 1}", Mesh = new CylinderMesh { TopRadius = .62f, BottomRadius = .7f, Height = .06f, RadialSegments = 24, Material = _plateLook[i] }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, Plates[i] + Up(.03f));
        }
        // The row of cuffs along the north wall. The middle one rides on a carriage, beside the line.
        float eye = Walk + 1.5f, line = z0 + 2.2f;
        _cart = Ring("Cuff2", V(-69f, eye, line + 3.2f), Pi / 2f, post: 1.5f);
        Cuffs = Row("Cuffs", won, Lang.Key("The middle ring has to stand between the others. It only stays there for a moment."), Ring("Cuff1", V(-61.5f, eye, line), Pi / 2f, post: 1.5f), _cart, Ring("Cuff3", V(-76.5f, eye, line), Pi / 2f, post: 1.5f));
        Cuffs.When = () => InLine > 0f && Warden?.Stage == 1;
        Mark_(V(-54.4f, Walk, line), Vector3.Left);
        foreach (int s in new[] { -1, 1 }) Paint.Beam(V(-69f + s * .5f, Walk + .02f, line - .4f), V(-69f + s * .5f, Walk + .02f, line + 3.8f), .1f, .08f, Mason.Iron * 1.2f);
        for (int i = 0; i < 3; i++) Pipe(Mason.Iron, .05f, Plates[i] + V(0, .02f, -1.2f), V(Plates[i].X, Walk + .02f, line + 4.6f + i * .3f), V(-69f, Walk + .02f, line + 3.6f));

        // The step in the south-east, and the four rings that come down for the last exchange.
        _m.Ledge(-56.6f, -51.8f, 5.4f, 10.6f, Walk, Walk + Dais, tint: Flag);
        _m.Stair(V(-54.2f, Walk, .8f), V(-54.2f, Walk + Dais, 5.4f), 3f, tint: Rough);
        StepIron = _m.Put(new MeltPatch { Name = "StepIron", Shape = _m.Loose(() => { for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { float a = -2.2f + i * 1.1f, b = -2.4f + j * 1.2f; Paint.Quad(V(a, 0, b), V(a + 1.08f, 0, b), V(a + 1.08f, 0, b + 1.18f), V(a, 0, b + 1.18f), Colors.White); } }), Covers = p => Abs(p.X) < 2.2f && Abs(p.Z) < 2.4f }, V(-54.2f, Walk + Dais + .03f, 8f));
        // The iron in the floor of the south half, around the step and its stair.
        bool Floor(Vector3 p) => p.X is > -76f and < -51.4f && p.Z is > .4f and < 14.6f && !(p.X > -57f && p.Z > .2f && p.Z < 11f);
        FloorIron = _m.Put(new MeltPatch { Name = "FloorIron", Shape = _m.Loose(() =>
        {
            for (float x = -76f; x < -51.4f; x += 1.2f) for (float z = .4f; z < 14.5f; z += 1.2f)
            {
                var q = V(x + .6f, 0, z + .6f);
                if (!Floor(q) || Flat2(q - Court) < Moat + .9f) continue;
                Paint.Quad(V(x, 0, z), V(x + 1.18f, 0, z), V(x + 1.18f, 0, z + 1.18f), V(x, 0, z + 1.18f), Colors.White);
            }
        }), Covers = p => Floor(p) && Flat2(p - Court) > Moat + .4f }, V(0, Walk + .028f, 0));
        FloorIron.Covers = p => Floor(p with { Y = 0 }) && Flat2(p - Court) > Moat + .4f;
        float aim = Walk + Dais + 1.5f;
        for (int i = 0; i < 4; i++) _nest[i] = Ring($"Nest{i + 1}", V(-60.4f - i * 5f, aim + 5f, 8f), Pi / 2f, 3f);
        HammerEye = Ring("HammerEye", V(Kneels.X + 1.12f, Walk + 3.73f, 8f), Pi / 2f);
        HammerEye.Visible = false;
        Nest = Row("NestRow", won, Lang.Key("Four rings and the eye of the hammer. From the middle of the step they lie inside one another."), _nest[0], _nest[1], _nest[2], _nest[3], HammerEye);
        Nest.When = () => Lowered && Warden?.Kneeling == true;
        Mark_(V(-53.4f, Walk + Dais, 8f), Vector3.Left, .7f);

        Cuffs.Pierced += () => Warden?.Lose();
        Nest.Pierced += () => Warden?.Lose();
        _watch += Court_;
        _m.Put(new BossRoom { Name = "Lair", Scene = "res://scenes/Smith.tscn", Size = V(31, 7, 31), BossAt = Up(.05f), BossYaw = -90f, Entrance = "../../TemperWalk/CourtGate", Exit = "../CourtExit", Id = Prefix + "warden" }, Court);
        Door("CourtExit", V(x0 - .5f, Walk, Court.Z), true, false);

        // Pillars in the corners, blades on the walls, and a violet light from above.
        // In the north-east there is none: whoever throws from the mark there needs room behind him for the view.
        foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) if (a < 0 || b > 0) _m.Pillar(Court.X + a * 15.6f, Court.Z + b * 15.6f, Walk, -1.2f, 1.3f, true);
        for (int i = 0; i < 6; i++) Paint.Beam(V(x0, -1.7f, z0 + 3f + i * 5.6f), V(x1, -1.7f, z0 + 3f + i * 5.6f), .6f, .7f, Tar);
        foreach (var (at, to, energy) in new[] { (V(-68, -1.6f, -2), Court, 13f), (V(-78, -1.6f, 8), V(-80, Walk, 8), 7f), (V(-58, -1.6f, -12), V(-60, Walk, -15), 7f), (V(-56, -1.6f, 9), V(-55, Walk, 8), 7f) }) _m.Shine(at, to, 42f, energy, new Color(.72f, .64f, 1f), 2f);
        for (int i = 0; i < 4; i++) { float z = Court.Z - 12.5f + i * 8.4f; if (Abs(z - Court.Z) > 2.5f) { _m.Sconce(V(x0, Walk + 4.4f, z), Vector3.Right, 12f, 1.7f); _m.Sconce(V(x1, Walk + 4.4f, z + (i == 3 ? 1.6f : 0f)), Vector3.Left, 12f, 1.7f); } }
        for (int i = 0; i < 4; i++) { float x = Court.X - 12f + i * 8f; _m.Sconce(V(x, Walk + 4.4f, z1), Vector3.Forward, 12f, 1.7f); Pall(V(x + 4f, -2.6f, z0 + .06f), 0, 1.9f, 4.4f, Robe * .6f); }
        for (int i = 0; i < 3; i++) _m.Put(new Urn { Heart = true }, V(x1 - 1.2f, Walk, Court.Z - 5f - i * 1.6f));
        _m.Put(new Urn { Heart = true }, V(x0 + 1.4f, Walk, Court.Z + 5f));
        foreach (var (x, z, yaw) in new[] { (x1 - 1f, Court.Z - 11.6f, -Pi / 2f), (x0 + 1f, Court.Z - 6f, Pi / 2f), (-66f, z1 - 1f, Pi) }) _m.Put(new ArrowRack { Fills = 30 }, V(x, Walk, z), yaw);
        _m.Close();
    }

    private static float Flat2(Vector3 v) => new Vector2(v.X, v.Z).Length();

    /// <summary>What moves in the court whether the warden acts or not.</summary>
    private void Court_()
    {
        float dt = 1f / Engine.PhysicsTicksPerSecond;
        for (int i = 0; i < 4; i++) _chill[i] -= dt;
        for (int i = 0; i < 3; i++) _plateLook[i].SetShaderParameter("glow", i == Armed && InLine <= 0f ? 1.8f + .8f * Sin(Time.GetTicksMsec() * .006f) : .05f);
        bool was = InLine > 0f;
        InLine = Max(0f, InLine - dt);
        if (was && InLine <= 0f) Sfx.Play("stone_slide", _cart.GlobalPosition, -2f, 1.4f);
        float line = Court.Z - CourtHalf + 2.2f, want = InLine > .35f ? line : line + 3.2f;
        _cart.Position = _cart.Position with { Z = MoveToward(_cart.Position.Z, want, dt * 7f) };
        float aim = Walk + Dais + 1.5f;
        foreach (var ring in _nest) ring.Position = ring.Position with { Y = MoveToward(ring.Position.Y, Lowered ? aim : aim + 5f, dt * 4f) };
    }

    /// <summary>Everything in the court goes back to where it was before the first exchange.</summary>
    public void ClearCourt()
    {
        foreach (var patch in Quarters) patch.Chill();
        StepIron.Chill();
        FloorIron.Chill();
        (InLine, Armed, Lowered) = (0f, -1, false);
        if (Did("warden")) return;
        Cuffs.Again();
        Nest.Again();
    }

    /// <summary>The iron goes dull. In the last lesson the rings stay where they are.</summary>
    public void ClearCourtFor(bool last)
    {
        ClearCourt();
        Lowered = last;
    }

    /// <summary>Whether glowing iron lies under this point of the court.</summary>
    public bool Scorches(Vector3 feet) => Quarters.Any(q => q.Burns(feet)) || StepIron.Burns(feet) || FloorIron.Burns(feet);

    /// <summary>18: the furnace door towards the mountain, a table, two stools. The spear is his for good now.</summary>
    private void SecondCup()
    {
        _m.Open("SecondCup");
        _m.Shell(-100, -86, Walk, -4.4f, -9, 5, White, new Hole[] { new('E', -2, 3, Walk, 4), new('W', -2, 3, Walk, 4) }, floorTint: Flag);
        _m.Frame(V(-86, Walk, -2), -Pi / 2f);
        _m.Frame(V(-100, Walk, -2), Pi / 2f, sign: Snow);
        Keeper("CupSmith", V(-94f, Walk, 1.4f), Pi, "Sit", () => Did("warden")).Collars = false;
        var table = V(-93f, Walk, -.6f);
        Paint.Block(table + Up(.72f), V(2.4f, .12f, 1.3f), Mason.Oak, rough: .008f);
        foreach (int s in new[] { -1, 1 }) Paint.Block(table + V(s * .95f, 0, 0), V(.16f, .74f, 1.1f), Tar, rough: .006f);
        _m.Solid(table, V(2.4f, .84f, 1.3f));
        Paint.Block(V(-94f, Walk, 1.5f), V(.8f, .5f, .8f), Mason.Oak * .8f, rough: .01f);
        _m.Solid(V(-94f, Walk, 1.5f), V(.8f, .5f, .8f));
        Paint.Shaft(table + V(.5f, .84f, -.2f), table + V(.5f, 1.02f, -.2f), .075f, .1f, Dressed, 10);
        Paint.Shaft(table + V(.5f, 1.015f, -.2f), table + V(.5f, 1.02f, -.2f), .085f, .085f, Leather * .6f, 10);
        Mist_(table + V(.5f, 1.1f, -.2f), .04f, 6, .34f);
        _upDoor = Door("ThawDoor", V(-100.5f, Walk, -2), true, Over);
        _m.Put(new Portal { Name = "WayUp", Scene = Outside, Arrival = "ForgePass", Size = V(1f, 3, 3) }, V(-102f, Walk, -2));
        _m.Shell(-102.8f, -101, Walk, Walk + 4.4f, -3.8f, -.2f, Rough, new Hole[] { new('E', -2, 3, Walk, 4) }, Surface.Stone);
        _m.Put(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(3.6f, 4.4f), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(.86f, .94f, 1f) * 1.3f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V(-102.7f, Walk + 2.2f, -2), Pi / 2f);
        _m.Put(new Spot3 { Name = "Cup", Does = Lang.Key("Drink"), When = () => Did("warden") && !Over, Done = () =>
        {
            // From now on the spear belongs to whoever has passed.
            Satchel.Add("spear");
            GameState.Done.Add(Prefix + "spear");
            GameState.Finish(Story);
            Hero(this)?.Heal(20);
            _upDoor.Open();
            Music.Sting("breath_taken");
            Sfx.Play("vent_wake", V(-100, Walk, -2), 6f, .5f);
            Hero(this)?.Rumble(.3f);
            Overlay.Announce("The Forge Burns", "The spear is yours. He nods to the door, where water has begun to drip, and does not say what he would do.");
        } }, table + V(.5f, .5f, -.95f));
        _m.Put(new Sight { Name = "SecondSight", Words = SecondWords, Near = 1.8f }, table + V(-1.2f, .3f, -1.4f));
        for (int i = 0; i < 3; i++) Paint.Ring3(V(-88.4f + i * .55f, Walk + .1f, 3.6f), Vector3.Up, .2f, .06f, Mason.Iron * 1.6f, 14);
        _m.Put(new Sight { Name = "CollarSight", Words = CollarWords, Near = 1.6f }, V(-88f, Walk + .3f, 2.8f));
        Paint.Block(V(-87.4f, Walk, 3.8f), V(1f, .9f, 1f), Mason.Iron, rough: .01f);
        _m.Solid(V(-87.4f, Walk, 3.8f), V(1f, .9f, 1f));
        // Water drips from the frame of the door, and the snow before it is grey.
        Drops(V(-99.88f, Walk + 4.06f, -3.4f), V(-99.88f, Walk + 4.06f, -.6f), 12, .7f);
        for (int i = 0; i < 5; i++) Drift(V(-99f, Walk, -7.6f + i * 2.8f), Paint.Range(.3f, .7f));
        Picture(V(-93f, Walk + 3f, -8.94f), 0, 2.2f, 1.2f, p =>
        {
            // Five lights around a dark place. The last one is just going out.
            Disc(p, 0, -.1f, .62f, .01f, Night, 30);
            for (int i = 0; i < 5; i++) { float a = Pi / 2f + i * Tau / 5f; Stroke(p, Cos(a) * .5f, -.1f + Sin(a) * .5f, Cos(a) * .82f, -.1f + Sin(a) * .82f, .04f, .02f, Mason.Iron * 1.4f); Disc(p, Cos(a) * .92f, -.1f + Sin(a) * .92f, .13f, .02f, TheSink.Signs[i].SrgbToLinear() * (i == 4 ? .5f : .2f), 14); }
        });
        Lamps((V(-86, -7.4f, 2.6f), Vector3.Left), (V(-96, -7.4f, 5), Vector3.Forward), (V(-90, -7.4f, -9), Vector3.Back));
        Jug(V(-87, Walk, -8), true);
        Rest("CupRest", V(-88f, Walk, -2), Pi / 2f, V(3, 3, 5));
        _m.Close();
    }

    private Gate _upDoor;
}
