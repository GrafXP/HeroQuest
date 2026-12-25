using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Crypt;
using HeroQuest.Dungeon;
using HeroQuest.Foes;
using HeroQuest.Forge;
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

// 17 No reflection, 18 The Borrower, 19 Five empty seats, and the lift back to the door.
public partial class BeneathTheLand
{
    // [texts]
    private const string PolishWords = "The floor is so smooth that everybody walks on his own soles. Only in the middle lies a stone that is wet, and shows nobody.";
    private const string SeatWords = "Five chairs around a table, and five cuts of light that fall on them. On every chair the dust lies as thick as a finger. Nobody has sat here for longer than anybody can remember.";
    private static readonly string[] Awake =
    {
        "The first light runs up and out. Somewhere far above the grass on the cliffs bends, and then the next.",
        "The second light. Over the sea a beam goes round, and finds a ferry with nobody in it, on its way home.",
        "The third light. A millstone turns, once, as if it had to remember how.",
        "The fourth light. In the wood it begins to snow seeds.",
        "The fifth light. At a table in the mountains somebody puts down his hammer, and drinks the second cup.",
    };
    // [/texts]

    /// <summary>17: a sentinel, and a likeness that does not come along.</summary>
    private void NoReflection()
    {
        _m.Open("LastStair");
        _m.Shell(-31, -16, Palm, -27, -36.4f, -31.6f, Rough, new Hole[] { new('E', -34, 3, Pit, 4), new('W', -34, 3, Palm, 4) }, Surface.Stone, floorTint: Flag, level: Palm);
        _m.Ledge(-18.4f, -16, -36.4f, -31.6f, Palm, Pit, tint: Flag);
        _m.Stair(V(-25.4f, Palm, -34), V(-18.4f, Pit, -34), 4.6f, tint: Rough);
        Glimmer(V(-20f, -28.6f, -36.4f), Vector3.Back);
        Glimmer(V(-27f, -31.6f, -31.6f), Vector3.Forward);
        Stalactites(-30, -17, -36, -32, -27, 10, 1f);
        _m.Close();

        _m.Open("NoReflection");
        const float x0 = -48, x1 = -32, z0 = -42, z1 = -26, y1 = Palm + 9f;
        _m.Shell(x0, x1, Palm, y1, z0, z1, Stone, new Hole[] { new('E', -34, 3, Palm, 4), new('S', -40, 3, Palm, 4) }, floorTint: Night, floor: Surface.Stone);
        _m.Frame(V(x1, Palm, -34), -Pi / 2f);
        _m.Frame(V(-40, Palm, z1), Pi, sign: Violet.SrgbToLinear());
        // The floor is a mirror, but not for everything.
        _m.Put(new MeshInstance3D { Mesh = new BoxMesh { Size = V(15.6f, .02f, 15.6f), Material = new StandardMaterial3D { AlbedoColor = new Color("191633"), Metallic = .7f, Roughness = .05f, EmissionEnabled = true, Emission = new Color("120f2a"), EmissionEnergyMultiplier = .6f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, V(-40, Palm + .012f, -34));
        for (int i = 0; i < 5; i++) { float a = -Pi / 2f + i * Tau / 5f; Paint.Ring(V(-40, Palm + .03f, -34) + Radial(a) * 5.6f, .8f, .07f, Sign(i).SrgbToLinear() * .8f, 28); }
        Paint.Ring(V(-40, Palm + .03f, -34), 5.6f, .06f, Bronze, 48);
        bool won = Did("polish");
        var gate = Door("MirrorGate", V(-40, Palm, z1 + .5f), false, won);
        var back = Door("MirrorEntry", V(x1 + .5f, Palm, -34), true, true);
        var stone = Wet("MirrorStep", V(-40, Palm, -34), Violet, -1, 2.4f);
        if (!won)
        {
            Foe foe = null;
            bool beaten = false;
            _watch += () =>
            {
                if (Did("polish") || Hero(this) is not { } hero) return;
                bool inside = hero.GlobalPosition.X is > x0 and < x1 - 1f && hero.GlobalPosition.Z is > z0 and < z1 && hero.GlobalPosition.Y < Palm + 6f && hero.Hearts > 0;
                if (foe == null && !beaten)
                {
                    if (!inside) return;
                    foe = Foe.Put(GetNode("NoReflection"), "sentinel", V(-44.4f, Palm + .05f, -34), -Pi / 2f);
                    foe.Provoke();
                    back.Close();
                    return;
                }
                if (!beaten)
                {
                    if (hero.Hearts <= 0 || !IsInstanceValid(foe)) { if (hero.Hearts <= 0) { if (IsInstanceValid(foe)) foe.QueueFree(); foe = null; back.Open(); return; } }
                    if (IsInstanceValid(foe) && foe.Health > 0) return;
                    beaten = true;
                    back.Open();
                    Overlay.Whisper("It falls without a sound. The floor shows the walls, the lamps and the gate. It does not show you.");
                    return;
                }
                if (!stone.Kept || hero.GlobalPosition.DistanceTo(stone.GlobalPosition) < 3.2f) return;
                Solve("polish", gate);
                Overlay.Whisper("There you are. You stand in the middle of the room, and look after yourself as you go.");
            };
        }
        _m.Put(new Sight { Name = "PolishSight", Words = PolishWords, Near = 1.9f }, V(-34f, Palm + .3f, -36.6f));
        for (int i = 0; i < 4; i++) { float x = i < 2 ? x0 + .06f : x1 - .06f, z = i % 2 == 0 ? -38.4f : -29.4f; Pall(-1, V(x, y1 - 1f, z), i < 2 ? Pi / 2f : -Pi / 2f, 1.9f, 5f); }
        Glimmers((V(x0, Palm + 3.6f, -34), Vector3.Right), (V(-44.4f, Palm + 3.6f, z0), Vector3.Back), (V(-35.6f, Palm + 3.6f, z0), Vector3.Back), (V(-45.6f, Palm + 3.6f, z1), Vector3.Forward), (V(-34.4f, Palm + 3.6f, z1), Vector3.Forward));
        _m.Shine(V(-40, y1 - .3f, -34), V(-40, Palm, -34.1f), 22f, 7f, new Color("b9b2ff"), 2.4f);
        Jug(V(-33.4f, Palm, -27.4f), true);
        Jug(V(-46.8f, Palm, -27.4f), true);
        Jug(V(-46.8f, Palm, -40.6f), true);
        _m.Put(new ArrowRack { Fills = 30 }, V(-33f, Palm, -40.8f));
        Rest("PolishRest", V(-33.6f, Palm, -34), Pi / 2f, V(2.4f, 3, 4));
        Rest("PolishDoor", V(-40, Palm, -28.4f), Pi, V(5, 3, 3));
        _m.Close();
    }

    // ---- 18: the palm --------------------------------------------------------------------------------------------------------
    /// <summary>The act in which the fight goes on after a defeat.</summary>
    public int Act;
    private static readonly Vector3 Yard = new(-40, Palm, -4);
    private const float YardR = 16f, YardTall = 15f;
    /// <summary>Where it stands in the last act, looking south. Its palm comes down on the wet stone in front of it.</summary>
    public Vector3 LoomAt => Yard + V(0, 0, -11.5f);
    public WeighPlate[] Wings { get; private set; }
    public WetStone HotStep { get; private set; }
    public WetStone ColdStep { get; private set; }
    public WetStone PrintStep { get; private set; }
    /// <summary>The plate on which it is stuck, or -1.</summary>
    public int Sits = -1;
    private readonly WetStone[] _wingSteps = new WetStone[2];
    private Lashing _spoutTie;
    private RootWrap _spoutRoot;
    private Node3D _spout, _fingers;
    private MeshInstance3D _spoutJet;
    private ShaderMaterial _jetHot;
    private RingRow _palmRow;
    private float _raised;
    private bool _bared;
    private BossRoom _lair;

    /// <summary>The plate under this place on which the hero has left a step, or -1.</summary>
    public int PlateUnder(Vector3 at)
    {
        for (int i = 0; i < 2; i++) if (_wingSteps[i].Kept && ((Wings[i].GlobalPosition - at) with { Y = 0 }).Length() < 1.7f) return i;
        return -1;
    }

    /// <summary>The floor of the palm, as an act begins.</summary>
    public void ClearPalm(int act)
    {
        if (_spoutTie == null) return;
        Sits = -1;
        _bared = act > 1;
        _palmRow.Again();
        if (act == 1 && _spoutTie.Cut) FreshTie();
        _spout.Position = V(_spout.Position.X, Palm + 6.4f, _spout.Position.Z);
        PourSpout(0);
    }

    /// <summary>A new line for a new try.</summary>
    private void FreshTie()
    {
        var (at, turn, room) = (_spoutTie.Position, _spoutTie.Rotation, _spoutTie.GetParent());
        _spoutTie.QueueFree();
        room.AddChild(_spoutTie = new Lashing { Name = "SpoutTie2", Sleeved = true, High = 8f, Position = at, Rotation = turn });
        _spoutTie.Parted += TieParted;
    }

    private void TieParted() { if (_lair.Boss is Borrower it) it.Pin(); }
    public void BareSpout() => _bared = true;

    public void DropSpout()
    {
        var fall = _spout.CreateTween();
        fall.TweenProperty(_spout, "position:y", Palm + 1.1f, .4f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        fall.TweenCallback(Callable.From(() => { Sfx.Play("slam", _spout.GlobalPosition, 4f, .7f); Hero(this)?.Rumble(.3f); }));
    }

    public void LiftSpout() => _spout.CreateTween().TweenProperty(_spout, "position:y", Palm + 6.4f, 1.2f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);

    /// <summary>What comes out of the spout: 0 nothing, 1 iron, 2 water.</summary>
    public void PourSpout(int what)
    {
        bool runs = what != 0;
        if (runs != _spoutJet.Visible) { _spoutJet.Visible = runs; if (runs) Sfx.Play(what == 1 ? "metal_pour" : "water_rise", _spout.GlobalPosition, -2f, 1.2f); }
        if (runs) _spoutJet.MaterialOverride = what == 1 ? _jetHot : FallingWater;
    }

    private void ThePalm()
    {
        _m.Open("ThePalm");
        Neck(Yard, YardR, 3, 5f);
        Neck(Yard, YardR, 1, 4f);
        Drum(Yard, YardR, YardTall, new[] { (-Pi / 2f, 3.4f, 0f, 4.6f), (Pi / 2f, 3.4f, 0f, 4.6f) }, Dusk * 1.5f, Dusk * 1.15f, 48, 2.4f);
        _m.Box(Yard.X - 17, Yard.X + 17, Palm - 1f, Palm, Yard.Z - 17, Yard.Z + 17, Surface.Stone, Dusk * 1.5f, "Floors", "T");
        _m.Box(Yard.X - 17, Yard.X + 17, Palm + YardTall, Palm + YardTall + 1f, Yard.Z - 17, Yard.Z + 17, Surface.Boards, Night, "Walls", "B");
        // An open hand, cut into the floor, from wall to wall. Its lines lead to the middle.
        void Groove(float wide, Color col, params Vector3[] p) { for (int i = 0; i + 1 < p.Length; i++) { Vector3 a = Yard + p[i] + Up(.012f), b = Yard + p[i + 1] + Up(.012f), n = (b - a).Cross(Vector3.Up).Normalized() * wide / 2f; Paint.Quad(a - n, a + n, b + n, b - n, col); } }
        foreach (float r in new[] { 15.2f, 13.2f }) Paint.Ring(Yard + Up(.01f), r, .12f, Bronze * .7f, 60);
        for (int i = 0; i < 5; i++)
        {
            float a = -Pi / 2f + (i - 2f) * .62f;
            Groove(.34f, Night, Radial(a) * 12.6f, Radial(a) * 8f, Radial(a * .9f - .15f) * 4.4f);
            var at = Yard + Radial(-Pi / 2f + i * Tau / 5f + Tau / 10f) * 11.4f;
            Paint.At = new Transform3D(new Basis(Vector3.Up, Tau / 5f * -i - Tau / 10f), at + Up(.02f));
            Paint.Ring(Vector3.Zero, 1.5f, .08f, Bronze * .8f, 32);
            TheSink.Badge(Paint, i, Up(.004f), 1.05f, Sign(i).SrgbToLinear() * .7f);
            Paint.At = Transform3D.Identity;
        }
        Groove(.26f, Night, V(-6, 0, 5), V(-2.4f, 0, 3.4f), V(2.4f, 0, 3.8f), V(6.4f, 0, 1));
        Groove(.26f, Night, V(-6.6f, 0, 1), V(-2.4f, 0, 0), V(1.6f, 0, .8f), V(5f, 0, -2.4f));
        Groove(.26f, Night, V(-2.6f, 0, 8), V(-3.4f, 0, 3), V(-2.4f, 0, -1.6f), V(.6f, 0, -4.6f));
        // A shallow ring of water along the wall.
        for (int i = 0; i < 40; i++)
        {
            float a = i * Tau / 40f;
            if (Abs(AngleDifference(a, Pi / 2f)) < .2f || Abs(AngleDifference(a, -Pi / 2f)) < .2f) continue;
            _m.Put(new MeshInstance3D { Mesh = new BoxMesh { Size = V(.7f, .02f, 2.5f), Material = Mirrorlike }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, Yard + Radial(a) * 15.55f + Up(.01f), -a);
        }
        bool over = Did("borrower");
        // First act: two plates for six, each with a wet recess, and three vents that sleep.
        Wings = new WeighPlate[2];
        for (int i = 0; i < 2; i++)
        {
            var at = Yard + V(i == 0 ? -10f : 10f, 0, -4f);
            Wings[i] = _m.Put(new WeighPlate { Name = $"WingPlate{i + 1}", Needs = 6, Size = 3f }, at);
            _wingSteps[i] = _m.Put(new WetStone { Name = $"WingStep{i + 1}", Bare = true, Size = 2.6f, Tint = Sign(0) }, at + Up(.17f));
            int k = i;
            _watch += () =>
            {
                Wings[k].Bears = (_wingSteps[k].Kept ? WetStone.Heavy : 0) + (Sits == k ? WetStone.Heavy : 0);
                _wingSteps[k].Position = _wingSteps[k].Position with { Y = Wings[k].Top.Y + .012f };
            };
        }
        foreach (var (p, i) in new[] { (V(-7.5f, 0, 2.6f), 0), (V(7.5f, 0, 2.6f), 1), (V(-5.6f, 0, -11.4f), 2) })
        {
            var vent = _m.Put(new PulseVent { Name = $"PalmVent{i + 1}", Asleep = true, Radius = 2.1f, Height = 10.5f, Speed = 8.5f, Gather = 5f }, Yard + p);
            vent.AddToGroup("arena_vents");
        }
        // Second act: a spout over the place where its hand will lie, a line that holds it up, and a hot and a cold stone.
        HotStep = Wet("PalmHot", Yard + V(7.4f, 0, 8f), Hot, 4);
        ColdStep = Wet("PalmCold", Yard + V(-7.4f, 0, 8f), Cold, 2);
        Line(HotStep, Hot, Yard + V(6f, 0, 8f), Yard + V(2.2f, 0, 4.4f), Yard + V(2.2f, 0, 3.2f));
        Line(ColdStep, Cold, Yard + V(-6f, 0, 8f), Yard + V(-.8f, 0, 4.4f), Yard + V(1.6f, 0, 3.2f));
        _spout = _m.Put(new Node3D { Name = "PalmSpout" }, Yard + V(2f, 6.4f, 2.25f));
        _spout.AddChild(new MeshInstance3D { Mesh = _m.Loose(() =>
        {
            Paint.Shaft(Up(.5f), Up(14f), .55f, .55f, Mason.Copper * .8f, 14);
            for (float y = 1.4f; y < 13f; y += 2.4f) Paint.Shaft(Up(y), Up(y + .24f), .66f, .66f, Mason.Iron, 14);
            Paint.Shaft(Up(-.35f), Up(.55f), 1.15f, .58f, Mason.Copper, 16);
            Paint.Ring3(Up(-.35f), Vector3.Up, 1.16f, .13f, Bronze, 24);
        }) });
        _jetHot = VaultKit.Pigment(VaultKit.Flame, 2.4f);
        _spout.AddChild(_spoutJet = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .5f, BottomRadius = .7f, Height = 1.1f, RadialSegments = 14 }, Position = Up(-.7f), Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        var tie = Yard + V(7.6f, 0, -10.4f);
        _spoutTie = _m.Put(new Lashing { Name = "SpoutTie", Sleeved = true, High = 8f, Cut = over }, tie, Atan2(-7.6f, 10.4f));
        _spoutTie.Parted += TieParted;
        _m.Line(Mason.Rope, .07f, .4f, tie + Up(8f), Yard + V(2f, YardTall - .4f, 2.25f));
        _spoutRoot = _m.Put(new RootWrap { Name = "SpoutRoot", R = .5f, High = 2.6f, BudAt = V(-.5f, 2.9f, .7f), BudLooks = V(-7.6f, 0, 10.4f).Normalized(), Bound = () => _bared || over }, tie);
        _watch += () => { if (!_spoutTie.Cut) _spoutTie.CollisionLayer = _spoutRoot.Bare ? Combat.Layers.Hittable : 0u; };
        var plank = Yard + V(12.4f, 0, -8.6f);
        Paint.At = new Transform3D(new Basis(Vector3.Up, Atan2(-12.4f, 8.6f)), plank);
        for (int i = 0; i < 4; i++) Paint.Block(V(-.9f + i * .6f, .1f, 0), V(.56f, 2.9f, .24f), Mason.Pine * Paint.Range(.75f, 1f), rough: .008f);
        foreach (int s in new[] { -1, 1 }) Paint.Beam(V(s * 1.1f, 0, -.7f), V(s * 1.1f, 2.8f, 0), .16f, .16f, Tar);
        Paint.Ring3(V(0, 1.6f, .16f), Vector3.Back, .5f, .05f, Mason.Red, 20);
        Paint.At = Transform3D.Identity;
        _m.Solid(plank, .9f, 2.9f);
        foreach (var (p, col) in new[] { (V(9f, 0, -.6f), Hot), (V(1.5f, 0, -12.7f), Cold) }) { Paint.Ring(Yard + p + Up(.015f), .7f, .1f, Bronze, 24); Paint.Ring(Yard + p + Up(.015f), .3f, .3f, col.SrgbToLinear(), 16); }
        // Third act: a stone for the palm, four fingers that rise out of the floor, and a step to throw from.
        PrintStep = Wet("PalmPrint", Yard + V(0, 0, -9f), Violet, -1, 2.2f);
        _m.Ledge(Yard.X - 2.6f, Yard.X + 2.6f, Yard.Z + 8.7f, Yard.Z + 12f, Palm, Palm + .5f, tint: Flag);
        _m.Ledge(Yard.X - 2.6f, Yard.X + 2.6f, Yard.Z + 8.1f, Yard.Z + 8.75f, Palm, Palm + .25f, tint: Dressed);
        foreach (int s in new[] { -1, 1 }) _m.Ledge(Yard.X + (s < 0 ? -3.2f : 2.55f), Yard.X + (s < 0 ? -2.55f : 3.2f), Yard.Z + 8.1f, Yard.Z + 12f, Palm, Palm + .25f, tint: Dressed);
        Mark_(Yard + V(0, .5f, 10.2f), Vector3.Forward);
        _fingers = _m.Put(new Node3D { Name = "Fingers" }, Yard + Up(-5f));
        var rings = new RingTarget[5];
        for (int i = 0; i < 4; i++)
        {
            float z = 5.4f - i * 3.4f;
            _fingers.AddChild(rings[i] = new RingTarget { Name = $"PalmRing{i + 1}", Post = 1.95f, Position = V(0, 1.95f, z) });
            Paint.Ring(Yard + V(0, .014f, z), .62f, .1f, Bronze, 24);
            Paint.Ring(Yard + V(0, .013f, z), .56f, .56f, Night, 24);
        }
        // The fifth is the hole in its hand. It has no skin of its own.
        rings[4] = _m.Put(new RingTarget { Name = "PalmHole", Visible = false }, Yard + V(0, 1.95f, -9f));
        _palmRow = _m.Put(new RingRow { Name = "PalmRow", Rings = rings, When = () => _lair.Boss is Borrower { Holding: true }, Advice = Lang.Key("Four rings, and behind them the hole in its palm. All five with one throw, from the step, back towards the door you came in by.") }, Vector3.Zero);
        _palmRow.Pierced += () => (_lair.Boss as Borrower)?.Pierced();
        _watch += () =>
        {
            bool up = _lair.Boss is Borrower { Act: 2, Fallen: false } && !_lair.Boss.Asleep;
            rings[4].CollisionLayer = _lair.Boss is Borrower { Holding: true } ? Combat.Layers.Hittable : 0u;
            float want = up ? 1f : 0f;
            if (_raised == want) return;
            if (_raised is 0f or 1f) Sfx.Play("stone_slide", Yard, 0f, .8f);
            _raised = MoveToward(_raised, want, Step_ * .7f);
            _fingers.Position = Yard + Up(-5f * (1f - _raised * _raised * (3f - 2f * _raised)));
        };
        var entry = Door("PalmEntry", Yard + V(0, 0, -YardR - .6f), false, true);
        var exit = Door("PalmExit", Yard + V(0, 0, YardR + .6f), false, over);
        _lair = new BossRoom { Name = "Lair", Scene = "res://scenes/Borrower.tscn", Size = V(27, 7, 27), BossYaw = 0f, Id = Prefix + "borrower", Entrance = entry.GetPath(), Exit = exit.GetPath() };
        _m.Put(_lair, Yard);
        if (!over)
            _watch += () =>
            {
                if (Did("end_seats") || !Did("borrower")) return;
                Mark("end_seats");
                _seatDoor.Open();
            };
        // Light from the five cuts comes down as far as here.
        for (int i = 0; i < 5; i++) { float a = -Pi / 2f + i * Tau / 5f + Tau / 10f; _m.Shine(Yard + Radial(a) * 9f + Up(YardTall - .4f), Yard + Radial(a) * 11f, 16f, 4.4f, Sign(i).Lerp(Colors.White, .55f), 1.8f); }
        for (int i = 0; i < 10; i++) { float a = (i + .5f) * Tau / 10f; Glimmer(Yard + Radial(a) * YardR + Up(3.8f), -Radial(a), null, 13f, 1.8f); }
        VaultKit.Light(_m.Room, Yard + Up(8.5f), new Color("cfc4f6"), 24f, 1.5f);
        Stalactites(Yard.X - 11, Yard.X + 11, Yard.Z - 11, Yard.Z + 11, Palm + YardTall, 44, 3.6f);
        foreach (float a in new[] { .5f, 2.7f, -2.6f, -.32f }) { _m.Put(new ArrowRack { Fills = 30 }, Yard + Radial(a) * 14.6f, -a + Pi / 2f); }
        foreach (float a in new[] { .75f, 2.4f, -2.2f, -.9f, 0f, Pi }) Jug(Yard + Radial(a) * 14.4f, true);
        Rest("PalmRest", Yard + V(0, 0, -18.6f), Pi, V(3, 3, 3));
        _m.Close();
    }

    // ---- 19: the table ---------------------------------------------------------------------------------------------------------
    private void FiveEmptySeats()
    {
        _m.Open("FiveEmptySeats");
        const float x0 = -51, x1 = -30, z0 = 17, z1 = 41, y1 = Palm + 10f;
        _m.Shell(x0, x1, Palm, y1, z0, z1, Stone, new Hole[] { new('N', -40, 3, Palm, 4), new('E', 37, 3, Palm, 4) }, floorTint: Flag);
        _m.Frame(V(-40, Palm, z0), 0);
        _m.Frame(V(x1, Palm, 37), -Pi / 2f);
        var c = V(-40.5f, Palm, 27.6f);
        // The round table from the monastery, a little larger, and five chairs. The sixth place has none.
        Paint.Shaft(c, c + Up(.12f), 1.3f, 1f, Mason.Slate, 16);
        Paint.Shaft(c + Up(.12f), c + Up(.82f), .4f, .5f, Mason.Oak * .8f, 12);
        Paint.Shaft(c + Up(.82f), c + Up(.98f), 2.5f, 2.5f, Mason.Oak, 30);
        Paint.Ring(c + Up(.985f), 2.44f, .12f, Bronze, 44);
        _m.Solid(c, 2.4f, .98f);
        var seats = new Vector3[5];
        var lights = new SpotLight3D[5];
        var beams = new MeshInstance3D[5];
        for (int i = 0; i < 5; i++)
        {
            float a = -Pi / 2f + (i - 2f) * Tau / 6f + Pi;
            var at = seats[i] = c + Radial(a) * 3.5f;
            Paint.At = new Transform3D(new Basis(Vector3.Up, -a - Pi / 2f), at);
            var tint = Sign(i).SrgbToLinear();
            Paint.Block(V(0, 0, 0), V(1f, .5f, .9f), Dressed * .7f, rough: .014f);
            Paint.Block(V(0, .5f, 0), V(1.04f, .1f, .96f), tint * .6f, rough: .008f);
            Paint.Block(V(0, .5f, -.44f), V(1f, 1.5f, .16f), Dressed * .8f, rough: .014f);
            Paint.At *= new Transform3D(new Basis(Vector3.Right, Pi / 2f), V(0, 1.5f, -.34f));
            TheSink.Badge(Paint, i, Vector3.Zero, .34f, tint);
            Paint.At = Transform3D.Identity;
            // The seat, and its back.
            var chair = _m.Put(new StaticBody3D { Name = $"Chair{i + 1}", CollisionLayer = Combat.Layers.World, CollisionMask = 0 }, at, -a - Pi / 2f);
            chair.AddToGroup("noclimb");
            VaultKit.Box(chair, V(1.02f, .6f, .94f), Up(.3f));
            VaultKit.Box(chair, V(1f, 1.5f, .18f), V(0, 1.25f, -.44f));
            // A bowl at every place, turned over.
            Paint.Shaft(c + Radial(a) * 1.9f + Up(.98f), c + Radial(a) * 1.9f + Up(1.12f), .24f, .1f, Bone, 12);
            var from = at + Up(y1 - Palm - .4f);
            lights[i] = _m.Shine(from, at - Radial(a) * .4f, 13f, 3f, Sign(i).Lerp(Colors.White, .5f), 2.4f);
            _m.Put(new MeshInstance3D { Mesh = new BoxMesh { Size = V(.3f, .04f, 1.7f), Material = VaultKit.Pigment(Sign(i).Lerp(Colors.White, .6f), 2.4f) }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, from + Up(.3f), -a);
        }
        Paint.Shaft(c + Radial(-Pi / 2f) * 1.9f + Up(.98f), c + Radial(-Pi / 2f) * 1.9f + Up(1.14f), .1f, .24f, Bone, 12);
        // Whoever goes around the table wakes one light after the other. Whoever walks past it hears them behind him.
        int woken = Over ? 5 : 0;
        var done = new bool[5];
        float since = 0f;
        void Wake(int i)
        {
            (done[i], since) = (true, 0f);
            Sfx.Play("seat_light", seats[i] + Up(1.4f), 0f, 1f + .12f * woken);
            Overlay.Whisper(Awake[i]);
            lights[i].CreateTween().TweenProperty(lights[i], "light_energy", 14f, 1.6f);
            VaultKit.Shatter(GetNode("FiveEmptySeats"), seats[i] + Up(1.2f), Sign(i), 26, 3f, true);
            if (++woken < 5) return;
            var last = CreateTween();
            last.TweenInterval(4.4f);
            last.TweenCallback(Callable.From(Finish));
        }
        _watch += () =>
        {
            if (Over || !Did("borrower") || Hero(this) is not { } hero) return;
            // Nobody leaves this house before its story is told.
            if (hero.GlobalPosition.Z > 50.4f && hero.GlobalPosition.Y > -2f && woken > 0) { Finish(); return; }
            if (woken >= 5) return;
            bool here = hero.GlobalPosition.Y < Palm + 9f && hero.GlobalPosition.Z > z0 && hero.GlobalPosition.X < x1;
            if (here && hero.IsOnFloor() && (since > .8f || woken == 0))
                for (int i = 0; i < 5; i++) if (!done[i] && ((hero.GlobalPosition - seats[i]) with { Y = 0 }).Length() < 2.1f) { Wake(i); return; }
            since += Step_;
            if (woken == 0 ? here && hero.GlobalPosition.Z > c.Z + 3f : since > 5.4f) Wake(System.Array.IndexOf(done, false));
        };
        void Finish()
        {
            if (Over) return;
            GameState.Finish(Story);
            Hero(this)?.Heal(20);
            Music.Sting("breath_taken");
            Overlay.Announce("Nothing Walks Behind You", "Five lights go out of the roof, each in its own direction. The way up is free.");
        }
        if (Over) foreach (var light in lights) light.LightEnergy = 9f;
        _m.Put(new Sight { Name = "SeatSight", Words = SeatWords, Near = 2f }, V(-40, Palm + .3f, 20.4f));
        for (int i = 0; i < 5; i++) Pall(i, V(x0 + .06f, y1 - .8f, 20.4f + i * 4.4f), Pi / 2f, 2.2f, 5f);
        Glimmers((V(x1, Palm + 3.6f, 21), Vector3.Left), (V(x1, Palm + 3.6f, 30), Vector3.Left), (V(-46, Palm + 3.6f, z1), Vector3.Forward), (V(-35, Palm + 3.6f, z1), Vector3.Forward), (V(-46, Palm + 3.6f, z0), Vector3.Back));
        Jug(V(-50, Palm, 40), true);
        Jug(V(-31, Palm, 18), true);
        Rest("SeatRest", V(-40, Palm, 18.6f), Pi, V(4, 3, 3));
        _m.Close();

        // The lift, and the room above it, behind the west door of the first one.
        _m.Open("SeatLift");
        _m.Shell(-29, -23, Palm, 7, 34, 40, Rough, new Hole[] { new('W', 37, 3, Palm, 4), new('S', -26, 3, 0, 4) }, Surface.Stone, floorTint: Flag, level: Palm);
        _m.Shell(-29, -9, 0, 5.4f, 41, 47, Rough, new Hole[] { new('N', -26, 3, 0, 4), new('E', 44, 3, 0, 4) }, Surface.Stone, floorTint: Flag);
        _m.Frame(V(-26, 0, 41), 0);
        _m.Frame(V(-9, 0, 44), -Pi / 2f);
        _m.Ledge(-29, -23, 38.7f, 40, -.5f, 0f, tint: Flag);
        _m.Put(new Hoist
        {
            Name = "SeatHoist", Rise = -Palm, Seconds = 17f, Wheel = 5f, Weight = V(0, 0, -2.2f), LowerStone = V(-2.4f, 0, -2.2f), UpperStone = V(-2.4f, -Palm, 2.6f), Half = 1.6f, Even = .8f, Raised = false,
            Deck = _m.Loose(() => { Paint.Block(Vector3.Down * .3f, V(3.2f, .28f, 3.2f), Dressed * .7f, rough: .012f); Paint.Ring(Up(.01f), 1.4f, .1f, Bronze, 32); for (int i = 0; i < 5; i++) { float a = i * Tau / 5f; Paint.Ring(Radial(a) * .9f + Up(.012f), .24f, .24f, Sign(i).SrgbToLinear(), 16); } foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Paint.Shaft(V(s * 1.5f, 0, k * 1.5f), V(0, 2.9f, 0), .05f, .05f, Mason.Iron, 6); }),
            Stone = _m.Loose(() => { Paint.Block(Vector3.Zero, V(1.4f, 1.9f, .7f), Dressed * .7f, rough: .02f); Paint.Ring3(Up(2f), Vector3.Back, .16f, .05f, Mason.Iron, 14); }),
        }, V(-26, Palm, 37));
        for (int i = 0; i < 5; i++) Glimmer(V(-29, Palm + 4f + i * 7f, 37), Vector3.Right, Sign(i).Lerp(new Color("a99cf4"), .4f), 10f, 1.4f);
        Glimmer(V(-20, 3.4f, 41), Vector3.Back);
        Glimmer(V(-13, 3.4f, 47), Vector3.Forward);
        Jug(V(-10, 0, 46), true);
        Rest("LiftRest", V(-16, 0, 44), -Pi / 2f, V(6, 3, 5));
        _m.Close();
    }
}
