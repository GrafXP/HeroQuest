using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.World;
using HeroQuest.World.Island;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Foes;

/// <summary>
/// The camps of the enemies and the lairs of the giants: what stands there. The ground was made level for them by
/// tools/gen_world.py (STRONGHOLDS and LAIRS in docs/world_plan.py). Who lives there is said here as well, Threats
/// brings them.
/// </summary>
public partial class Strongholds : Section
{
    private static readonly Color Tar = Paint("3a2f33"), Bone = Paint("e6dcc2"), Pelt = Paint("7c5a40"), PeltDark = Paint("5f4335"), Rag = Paint("a83a2c"),
        Grey = Paint("8d8f8c"), Silk = Paint("ddd8cb"), Slag = Paint("383a42"), Ember = Paint("ff7a2a"), Plank = Paint("6d5a4a"), Pale = Paint("b9b7ad");

    // [texts]
    /// <summary>Everybody's name for a place, and the line that is said when it has been cleared for the first time.</summary>
    private static readonly Dictionary<string, (string Name, string Line)> Names = new()
    {
        ["smoke"] = ("Smoke Hollow", "The fire belongs to whoever is left."),
        ["drum"] = ("Drum Meadow", "For the first time in weeks one can hear the lake."),
        ["hall"] = ("The Warchief's Hall", "The antlers above the gate are only antlers."),
        ["graves"] = ("The Open Graves", "Everybody lies where he belongs."),
        ["pools"] = ("Black Pools", "The water is still. That is all it ever was."),
        ["wood"] = ("Hanging Wood", "Some of the cocoons are old. Some are not."),
        ["boats"] = ("Stranded Boats", "Nobody waits for this crew any more."),
        ["slag"] = ("Slag Yard", "The heaps go cold."),
        ["rock"] = ("Shrike Rock", "The sky above it is empty."),
        ["watch"] = ("The Empty Watch", "Relieved, after all this time."),
    };
    // [/texts]

    /// <summary>In English.</summary>
    public static string NameOf(string id) => Names[id].Name;

    private Threats Threats => Island.Threats;
    private Transform3D _at;
    /// <summary>The fire of the camp that is being built. Whoever clears it may rest there.</summary>
    private Campfire _fire;

    protected override void Raise()
    {
        Smoke(380, 822, -70f);
        Drums(1001, 614, 150f);
        Hall(1060, 380, 60f);
        Graves(314, 272, 200f);
        Pools(285, 435, 0f);
        Wood(905, 243, 160f);
        Boats(1045, 711, 100f);
        SlagYard(668, 228, 180f);
        Rock(331, 601, -40f);
        Watch(458, 466, -120f);
        Lairs();
    }

    // ---- pieces ----------------------------------------------------------------------------------------------
    private Transform3D Local(float x, float z, float turn = 0f)
    {
        var at = _at * new Vector3(x, 0, z);
        return new Transform3D(_at.Basis * new Basis(Vector3.Up, DegToRad(turn)), at with { Y = Land.HeightAt(at.X, at.Z) });
    }

    private void Begin(float x, float z, float yaw) => _at = Stand(x, z, yaw);

    /// <summary>One of the camps: its people, and the coffer that opens when the last one has fallen.</summary>
    private void Camp(string id, Transform3D coffer, string[] holds, int arrows, params (string Kind, float X, float Z, float Turn, bool Posted)[] folk)
    {
        var members = Array.ConvertAll(folk, f =>
        {
            var spot = Local(f.X, f.Z, f.Turn);
            return new Threats.Member(f.Kind, spot.Origin, spot.Basis.GetEuler().Y, f.Posted);
        });
        var (name, line) = Names[id];
        var hold = new Threats.Hold { Key = "camp_" + id, At = _at.Origin, Members = members, Regrow = 3f, Title = name, Line = line };
        Threats.Holds.Add(hold);
        if (_fire != null) _fire.Guard = () => Threats.Standing(hold);
        _fire = null;
        Put(new Coffer { Name = id + "Spoils", Id = "coffer_camp_" + id, Holds = holds, Arrows = arrows, Guard = () => Threats.Standing(hold) }, coffer);
    }

    /// <summary>Hides over crooked poles, with a way in towards -Z.</summary>
    private void Tent(Transform3D at, float size, Color hide)
    {
        Paint.At = at;
        Paint.Firm = true;
        var tip = Up(2.4f * size);
        for (int i = 0; i < 7; i++)
        {
            float a = i * Tau / 7f - Pi / 2f + Pi / 7f;
            var foot = Radial(a) * 1.6f * size - Up(.25f);
            Paint.Shaft(foot, tip + (tip - foot).Normalized() * .55f * size, .065f * size, .04f, Tar, 5);
            if (i == 6) continue;
            var next = Radial(a + Tau / 7f) * 1.6f * size - Up(.25f);
            Paint.Tri(foot, next, tip, hide * Paint.Range(.82f, 1.12f));
        }
        Paint.Firm = false;
        for (int i = 0; i < 3; i++) Paint.Block(new Vector3((i - 1) * .55f * size, .02f, .2f * i), new Vector3(.5f, .12f, .9f) * size, PeltDark * Paint.Range(.9f, 1.3f), i * .4f);
    }

    /// <summary>Sharpened stakes in an arc, from one angle to another, leaning outwards.</summary>
    private void Stakes(float radius, float from, float to, Color wood, float tall = 1.9f)
    {
        int count = Max(2, (int)(Abs(to - from) / 360f * Tau * radius / .62f));
        for (int i = 0; i <= count; i++)
        {
            float a = DegToRad(Lerp(from, to, i / (float)count));
            var way = Radial(a);
            Paint.At = Local(way.X * radius, way.Z * radius);
            Paint.Firm = true;
            float high = tall * Paint.Range(.78f, 1.12f);
            Paint.Shaft(-way * .1f - Up(.45f), way * .22f + Up(high), .115f, .1f, wood * Paint.Range(.8f, 1.15f), 5);
            Paint.Firm = false;
            Paint.Shaft(way * .22f + Up(high), way * .28f + Up(high + .34f), .1f, 0f, Bone * .8f, 5);
        }
    }

    /// <summary>A pole with a skull, antlers and rags. big is its height.</summary>
    private void Totem(Transform3D at, float big)
    {
        Paint.At = at;
        Paint.Firm = true;
        Paint.Shaft(Up(-.4f), Up(big), .13f, .08f, Tar, 6);
        Paint.Firm = false;
        Paint.Boulder(new Vector3(0, big + .1f, -.05f), .24f, Bone, 1.1f, 0f, 3, 7, true);
        Paint.Block(new Vector3(0, big - .2f, -.24f), new Vector3(.2f, .2f, .26f), Bone * .9f, taper: .2f, rough: .01f);
        foreach (int side in new[] { -1, 1 })
        {
            Paint.Boulder(new Vector3(side * .09f, big + .12f, -.24f), .055f, Tar, 1f, 0f, 2, 6, true);
            Vector3 a = new(side * .13f, big + .24f, 0), b = new(side * .5f, big + .62f, .05f), c = new(side * .62f, big + 1.15f, -.05f);
            Paint.Shaft(a, b, .05f, .04f, Bone * .85f, 5);
            Paint.Shaft(b, c, .04f, .008f, Bone * .85f, 5);
            Paint.Shaft(b, b + new Vector3(side * .34f, .16f, 0), .03f, .006f, Bone * .85f, 5);
            for (int j = 0; j < 4; j++)
                Paint.Quad(new Vector3(side * .1f, big - .25f - j * .2f, .02f), new Vector3(side * (.42f - j * .05f), big - .3f - j * .22f, .03f), new Vector3(side * (.37f - j * .05f), big - .52f - j * .22f, .02f), new Vector3(side * .1f, big - .45f - j * .2f, .02f), Rag * Paint.Range(.7f, 1.05f), .35f);
        }
    }

    private void Bones(float x, float z, float spread, int count)
    {
        for (int i = 0; i < count; i++)
        {
            var p = Radial(i * 2.4f) * Paint.Range(.2f, spread);
            Paint.At = Local(x + p.X, z + p.Z, i * 77f);
            Paint.Shaft(new Vector3(-.24f, .05f, 0), new Vector3(.24f, .08f, 0), .03f, .03f, Bone, 5);
            Paint.Crown(new Vector3(.25f, .08f, 0), .055f, Bone, .8f);
            Paint.Crown(new Vector3(-.25f, .05f, 0), .055f, Bone, .8f);
        }
    }

    /// <summary>A frame with something that hangs to dry.</summary>
    private void Rack(Transform3D at)
    {
        Paint.At = at;
        Paint.Firm = true;
        foreach (int side in new[] { -1, 1 })
        {
            Paint.Shaft(new Vector3(side * 1.1f, -.3f, -.25f), new Vector3(side * 1.05f, 1.75f, .06f), .06f, .05f, Tar, 5);
            Paint.Shaft(new Vector3(side * 1.1f, -.3f, .25f), new Vector3(side * 1.05f, 1.75f, -.06f), .06f, .05f, Tar, 5);
        }
        Paint.Shaft(new Vector3(-1.35f, 1.68f, 0), new Vector3(1.35f, 1.68f, 0), .05f, .05f, Tar, 5);
        Paint.Firm = false;
        for (int i = 0; i < 5; i++)
        {
            float x = -.8f + i * .4f;
            Paint.Quad(new Vector3(x - .13f, 1.64f, .02f), new Vector3(x + .13f, 1.64f, .02f), new Vector3(x + .09f, 1.05f - .1f * (i % 2), 0), new Vector3(x - .1f, 1.0f - .1f * (i % 2), 0), Paint("8f3f31") * Paint.Range(.75f, 1.15f), .2f);
        }
    }

    private void Cage(Transform3D at)
    {
        Paint.At = at;
        Paint.Firm = true;
        Paint.Block(Up(0f), new Vector3(1.7f, .14f, 1.4f), Plank);
        Paint.Block(Up(1.45f), new Vector3(1.7f, .12f, 1.4f), Plank);
        for (int i = 0; i < 6; i++)
            foreach (int side in new[] { -1, 1 })
            {
                Paint.Shaft(new Vector3(-.78f + i * .31f, .1f, side * .62f), new Vector3(-.78f + i * .31f, 1.5f, side * .62f), .035f, .035f, Tar, 5);
                if (i is > 0 and < 5) Paint.Shaft(new Vector3(side * .78f, .1f, -.62f + i * .25f), new Vector3(side * .78f, 1.5f, -.62f + i * .25f), .035f, .035f, Tar, 5);
            }
        Paint.Firm = false;
    }

    // ---- camps -------------------------------------------------------------------------------------------------
    private void Smoke(float x, float z, float yaw)
    {
        Begin(x, z, yaw);
        _fire = Hearth(Local(0, 0), .95f);
        Tent(Local(-4.6f, 3.4f, 40f), 1.05f, Pelt);
        Tent(Local(4.4f, 4f, -35f), 1.15f, PeltDark);
        Rack(Local(4.6f, -1.6f, 80f));
        Stakes(9f, 35f, 150f, Tar);
        Stakes(9f, 200f, 232f, Tar);
        Totem(Local(-2.6f, -8.4f), 2.9f);
        Bones(2f, -3f, 2.4f, 6);
        Flush("SmokeHollow", 280f);
        Put(new Urn(), Local(-6.6f, 1f));
        Camp("smoke", Local(0f, 6.2f, 180f), new[] { "bread:2", "hide:1" }, 10,
            ("gnarling", -2.4f, -1.6f, 40f, false), ("gnarling", 2.2f, -1.9f, -30f, false), ("gnarling", -2.2f, 1.9f, 160f, false), ("gnarling", 3.1f, 1.2f, 100f, false),
            ("slinger", 5.6f, -4.6f, -20f, true), ("bulwark", -1.6f, -5.6f, 0f, true));
    }

    private void Drums(float x, float z, float yaw)
    {
        Begin(x, z, yaw);
        _fire = Hearth(Local(0, 0), 1f);
        Tent(Local(-5.4f, 2.6f, 60f), 1.1f, Pelt);
        Tent(Local(0f, 6.4f, 0f), 1.35f, PeltDark);
        Tent(Local(5.6f, 2.4f, -60f), 1.1f, Pelt);
        // The great drum of the camp: a hide over half a boat.
        Paint.At = Local(-3.6f, -4.4f, 30f);
        Paint.Firm = true;
        Paint.Shaft(Up(-.2f), Up(.8f), .95f, 1.15f, Paint("6b3a2a"), 12);
        Paint.Firm = false;
        Paint.Shaft(Up(.8f), Up(.84f), 1.16f, 1.12f, Paint("d9c39a"), 12);
        for (int i = 0; i < 12; i++) Paint.Shaft(Radial(i * Tau / 12f) * 1.15f + Up(.8f), Radial((i + .5f) * Tau / 12f) * 1f + Up(.06f), .02f, .02f, Bone, 4);
        Stakes(10.4f, 20f, 160f, Tar);
        Totem(Local(3.4f, -8.8f), 3.2f);
        Totem(Local(-3.4f, -8.8f), 3.2f);
        Rack(Local(6.8f, -2.2f, 95f));
        Bones(1f, -4f, 3f, 8);
        Flush("DrumMeadow", 300f);
        Camp("drum", Local(2.6f, 7.4f, 180f), new[] { "honey:2", "jerky:2", "hide:1" }, 15,
            ("gnarling", -2.2f, -2f, 30f, false), ("gnarling", 2.4f, -1.8f, -30f, false), ("gnarling", 2f, 2.2f, 190f, false), ("gnarling", -2.4f, 2f, 150f, false),
            ("drummer", -3.4f, -2.2f, 10f, true), ("slinger", 6.4f, -5f, -10f, true), ("slinger", -7f, -4.4f, 10f, true), ("bulwark", 0f, -7.2f, 0f, true));
    }

    private void Hall(float x, float z, float yaw)
    {
        Begin(x, z, yaw);
        _fire = Hearth(Local(0, -1.5f), 1.3f);
        // A long roof on posts, open in front, with a seat of roots under it.
        Paint.At = Local(0, 7.2f);
        Paint.Firm = true;
        foreach (int side in new[] { -1, 1 })
            for (int i = 0; i < 4; i++) Paint.Shaft(new Vector3(side * 3.6f, -.4f, -2.4f + i * 1.7f), new Vector3(side * 3.4f, 2.5f, -2.4f + i * 1.7f), .17f, .14f, Tar, 6);
        for (int i = 0; i < 4; i++) Paint.Shaft(new Vector3(0, 2.4f, -2.6f + i * 1.75f), new Vector3(0, 4.5f, -2.6f + i * 1.75f), .12f, .1f, Tar, 6);
        foreach (int side in new[] { -1, 1 })
            for (int i = 0; i < 6; i++)
                Paint.Quad(new Vector3(0, 4.6f - .1f * (i % 2), -3f + i), new Vector3(0, 4.55f - .1f * ((i + 1) % 2), -2f + i), new Vector3(side * 4.3f, 2f - .16f * ((i + 1) % 2), -2f + i), new Vector3(side * 4.3f, 2f - .16f * (i % 2), -3f + i), (i % 2 == 0 ? Pelt : PeltDark) * Paint.Range(.85f, 1.1f));
        Paint.Block(new Vector3(0, 0, 1.9f), new Vector3(1.9f, .7f, 1.2f), Paint("4d3a30"), rough: .06f);
        Paint.Block(new Vector3(0, .5f, 2.5f), new Vector3(2f, 1.9f, .3f), Paint("4d3a30"), rough: .08f);
        Paint.Firm = false;
        foreach (int side in new[] { -1, 1 })
            for (int i = 0; i < 3; i++) Paint.Shaft(new Vector3(side * .7f, 2.1f, 2.5f), new Vector3(side * (1.1f + i * .45f), 3f + .5f * (2 - i), 2.4f), .07f, .012f, Bone, 5);
        // The gate.
        Paint.At = Local(0, -11.6f);
        Paint.Firm = true;
        foreach (int side in new[] { -1, 1 }) Paint.Shaft(new Vector3(side * 2.1f, -.5f, 0), new Vector3(side * 1.9f, 4.2f, 0), .24f, .18f, Tar, 7);
        Paint.Shaft(new Vector3(-2.5f, 4.05f, 0), new Vector3(2.5f, 4.05f, 0), .18f, .18f, Tar, 7);
        Paint.Firm = false;
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 a = new(side * .3f, 4.2f, 0), b = new(side * 1.3f, 5.1f, 0), c = new(side * 1.7f, 6.3f, .1f);
            Paint.Shaft(a, b, .12f, .09f, Bone, 6);
            Paint.Shaft(b, c, .09f, .015f, Bone, 6);
            Paint.Shaft(b, b + new Vector3(side * .9f, .25f, 0), .07f, .012f, Bone, 5);
            Paint.Shaft(a.Lerp(b, .5f), a.Lerp(b, .5f) + new Vector3(side * .1f, .85f, 0), .06f, .01f, Bone, 5);
        }
        // All around, except for the gate.
        Stakes(12f, 284f, 616f, Tar, 2.4f);
        Tent(Local(-7f, 3f, 70f), 1.15f, Pelt);
        Tent(Local(7f, 3f, -70f), 1.15f, Pelt);
        Cage(Local(-7.4f, -3.4f, 25f));
        Rack(Local(7.4f, -3.4f, 100f));
        Totem(Local(3.8f, -5f), 2.7f);
        Totem(Local(-3.8f, -5f), 2.7f);
        Bones(0f, -5f, 3.4f, 9);
        Flush("ChiefsHall", 340f);
        Camp("hall", Local(-2.6f, 9.2f, 180f), new[] { "hide:2", "roast:2", "honey:1" }, 25,
            ("chief", 0f, 4.6f, 0f, true), ("bulwark", -2.6f, -9.6f, 0f, true), ("bulwark", 2.6f, -9.6f, 0f, true), ("drummer", 4.4f, 2.8f, 20f, true),
            ("slinger", -8.6f, -6.4f, 10f, true), ("slinger", 8.6f, -6.4f, -10f, true), ("gnarling", -2.4f, -3.4f, 60f, false), ("gnarling", 2.6f, -3f, -60f, false), ("gnarling", 0f, 1.6f, 180f, false));
    }

    private void Graves(float x, float z, float yaw)
    {
        Begin(x, z, yaw);
        // Slabs pushed aside, and the dark below them.
        foreach (var (px, pz, turn) in new[] { (-4.8f, 2.6f, 20f), (0f, 5.2f, 0f), (4.9f, 2.4f, -24f), (-5.6f, -3.2f, 70f), (5.8f, -3f, -65f) })
        {
            Paint.At = Local(px, pz, turn);
            Paint.Block(new Vector3(0, -.02f, 0), new Vector3(1.1f, .06f, 2.3f), Paint("171a1f"), rough: .004f);
            Paint.Firm = true;
            foreach (int side in new[] { -1, 1 }) Paint.Block(new Vector3(side * .72f, -.15f, 0), new Vector3(.32f, .45f, 2.7f), Grey * Paint.Range(.85f, 1.1f));
            Paint.Block(new Vector3(0, -.15f, 1.35f), new Vector3(1.7f, .5f, .3f), Grey);
            Paint.Block(new Vector3(1.55f, -.12f, .2f), new Vector3(1.25f, .22f, 2.4f), Pale, .3f, rough: .05f);
            Paint.Menhir(new Vector3(0, 0, 1.95f), new Vector3(1f, Paint.Range(1.7f, 2.6f), .4f), 0f, Grey, .16f);
            Paint.Firm = false;
        }
        // A cross-slab table in the middle, older than the graves.
        Paint.At = Local(0, -.6f);
        Paint.Firm = true;
        foreach (int side in new[] { -1, 1 }) Paint.Menhir(new Vector3(side * 1.1f, 0, 0), new Vector3(.55f, 1.25f, 1.2f), 0f, Grey, .03f);
        Paint.Block(Up(1.1f), new Vector3(3.6f, .42f, 1.9f), Pale, rough: .08f);
        Paint.Firm = false;
        for (int i = 0; i < 4; i++)
        {
            var p = Radial(i * 1.7f) * (8f + i % 2);
            Paint.At = Local(p.X, p.Z);
            Paint.Firm = true;
            Paint.Menhir(Vector3.Zero, new Vector3(.9f, Paint.Range(1.4f, 2.8f), .6f), i, Grey, .22f);
            Paint.Firm = false;
        }
        Bones(-1f, 2.4f, 4f, 9);
        Flush("OpenGraves", 300f);
        Put(new Urn(), new Transform3D(Basis.Identity, Land.On(308.5f, 266.9f)));
        Camp("graves", Local(0f, 8f, 180f), new[] { "sunwort:2", "ringcap:1" }, 15,
            ("knight", -4.8f, .4f, 10f, true), ("knight", 4.8f, .2f, -10f, true), ("knight", 0f, 3.2f, 0f, true),
            ("bogling", -7f, -5.6f, 0f, false), ("bogling", 7f, -5.6f, 0f, false), ("lantern", 0f, -5f, 0f, false));
    }

    private void Pools(float x, float z, float yaw)
    {
        Begin(x, z, yaw);
        foreach (var (px, pz, r) in new[] { (-4f, 1.6f, 2.3f), (3.4f, 3.6f, 1.9f), (2.6f, -3.8f, 1.6f), (-2.8f, -4.6f, 1.2f) })
        {
            Paint.At = Local(px, pz);
            // Black water in a rim of trodden mud.
            Paint.Ring(Up(.045f), r * .86f, r * .86f, Paint("12201f"), 22);
            for (int i = 0; i < 16; i++) Paint.Boulder(Radial(i * Tau / 16f) * r * Paint.Range(.9f, 1.02f) + Up(-.05f), .34f, Paint("3e3a2c") * Paint.Range(.8f, 1.2f), .42f, .4f, 2, 6);
            for (int i = 0; i < 9; i++)
            {
                var d = Radial(i * 2.4f) * r * Paint.Range(.92f, 1.18f);
                Paint.Shaft(d, d + new Vector3(Paint.Range(-.2f, .2f), Paint.Range(.7f, 1.4f), Paint.Range(-.2f, .2f)), .025f, .008f, Paint("7f8a45"), 4);
            }
        }
        foreach (var (px, pz) in new[] { (-7.6f, 5f), (7.4f, -1f), (.4f, 8.4f) })
        {
            Paint.At = Local(px, pz, px * 40f);
            Paint.Firm = true;
            Paint.Snag(0);
            Paint.Firm = false;
        }
        Paint.At = Local(6.2f, 7f, 40f);
        Paint.Firm = true;
        Paint.Block(Up(-.1f), new Vector3(1.4f, .5f, 3.4f), Plank * .7f, rough: .12f);
        Paint.Firm = false;
        Flush("BlackPools", 260f);
        Camp("pools", Local(.4f, 5.6f, 180f), new[] { "ringcap:2", "nightbulb:1" }, 10,
            ("bogling", -3.4f, -1.6f, 0f, false), ("bogling", 1f, -1f, 0f, false), ("bogling", 5.4f, .6f, 0f, false), ("bogling", -1f, 3f, 0f, false), ("bogling", -5.8f, 4.6f, 0f, false), ("bogling", .2f, -6.4f, 0f, false),
            ("lantern", 3f, 7f, 0f, false), ("lantern", -6f, -4f, 0f, false));
    }

    private void Wood(float x, float z, float yaw)
    {
        Begin(x, z, yaw);
        Vector3[] tops = new Vector3[6];
        for (int i = 0; i < 6; i++)
        {
            var p = Radial(i * Tau / 6f + .3f) * 8.4f;
            var at = Local(p.X, p.Z, i * 60f);
            Paint.At = at;
            tops[i] = Dead(6.6f + i % 2, at);
        }
        Webs(tops);
        for (int i = 0; i < 7; i++) { var p = Radial(i * 2.4f) * (3.4f + i * .55f); Cocoon(Local(p.X, p.Z, i * 50f), Paint.Range(.8f, 1.25f), i % 3 != 0 ? 0f : 3.4f, tops); }
        Flush("HangingWood", 280f);
        Camp("wood", Local(0f, 5.4f, 180f), new[] { "berries:3", "hide:1" }, 20,
            ("weaver", -2.6f, 1.6f, 0f, true), ("weaver", 3f, 2.2f, 0f, true),
            ("spiderling", -4f, -3f, 0f, false), ("spiderling", -1.4f, -4f, 0f, false), ("spiderling", 1.4f, -4f, 0f, false), ("spiderling", 4f, -3f, 0f, false), ("spiderling", -5.6f, 1f, 0f, false), ("spiderling", 5.6f, 1f, 0f, false));
    }

    /// <summary>A tall dead tree with a few claws. Returns its top in the space of the island.</summary>
    private Vector3 Dead(float tall, Transform3D at)
    {
        var bark = Paint("5b4c48");
        var top = new Vector3(Paint.Range(-.5f, .5f), tall, Paint.Range(-1.4f, -.4f));
        var bend = top * .5f + new Vector3(0, 0, .5f);
        Paint.Firm = true;
        Paint.Shaft(Up(-.6f), bend, .48f, .3f, bark, 7);
        Paint.Shaft(bend - Up(.1f), top, .31f, .12f, bark, 7);
        Paint.Firm = false;
        for (int i = 0; i < 6; i++)
        {
            var from = bend.Lerp(top, i * .17f);
            var way = Radial(i * 2.4f + 1f);
            var mid = from + way * Paint.Range(.7f, 1.4f) + Up(.35f);
            Paint.Shaft(from, mid, .13f, .07f, bark, 5);
            Paint.Shaft(mid, mid + way * .9f - Up(.35f), .07f, .015f, bark, 4);
        }
        for (int i = 0; i < 5; i++) Paint.Shaft(Up(.5f), Radial(i * 1.26f) * 1.3f - Up(.35f), .22f, .05f, bark, 5);
        return at * top;
    }

    /// <summary>Threads between treetops, in three sagging rows.</summary>
    private void Webs(Vector3[] tops)
    {
        Paint.At = Transform3D.Identity;
        for (int i = 0; i < tops.Length; i++)
        {
            Vector3 a = tops[i], b = tops[(i + 1) % tops.Length];
            for (int row = 0; row < 3; row++)
            {
                Vector3 On(float t) => a.Lerp(b, t) - Vector3.Up * (row * .9f + Sin(t * Pi) * (1.1f + row * .5f));
                for (int k = 0; k < 6; k++)
                {
                    Paint.Shaft(On(k / 6f), On((k + 1) / 6f), .028f, .028f, Silk, 4);
                    if (row < 2 && k > 0) { float t = k / 6f; Paint.Shaft(On(t), a.Lerp(b, t) - Vector3.Up * ((row + 1) * .9f + Sin(t * Pi) * (1.1f + (row + 1) * .5f)), .018f, .018f, Silk, 4); }
                }
            }
        }
    }

    /// <summary>
    /// Somebody or something, wrapped up. hang: metres above the ground, on a thread whose knot is held by strands from three
    /// of the treetops.
    /// </summary>
    private void Cocoon(Transform3D at, float size, float hang, Vector3[] tops)
    {
        Paint.At = at;
        var foot = Up(hang);
        var tilt = hang > 0f ? Vector3.Zero : new Vector3(Paint.Range(-.3f, .3f), 0, .4f);
        Paint.Firm = hang <= 0f;
        Paint.Shaft(foot - Up(hang > 0f ? 0f : .2f), foot + (Up(.6f) + tilt * .4f) * size, .16f * size, .38f * size, Silk * .92f, 8);
        Paint.Shaft(foot + (Up(.6f) + tilt * .4f) * size, foot + (Up(1.35f) + tilt) * size, .38f * size, .3f * size, Silk, 8);
        Paint.Shaft(foot + (Up(1.35f) + tilt) * size, foot + (Up(1.85f) + tilt * 1.3f) * size, .3f * size, .06f, Silk * .95f, 8);
        Paint.Firm = false;
        for (int i = 0; i < 5; i++) Paint.Ring(foot + (Up(.35f + i * .27f) + tilt * (.25f + i * .2f)) * size, (.36f - Abs(i - 2) * .05f) * size, .04f, Paint("f3f0e6"), 9);
        if (hang <= 0f) return;
        // The two nearest trees, and the one that pulls the other way.
        var end = at * (foot + Up(1.8f * size));
        Vector3 To(Vector3 top) => (top - end) with { Y = 0 };
        var near = tops.OrderBy(t => To(t).Length()).Take(2).ToArray();
        var held = near.Append(tops.MinBy(t => To(t).Normalized().Dot((To(near[0]) + To(near[1])).Normalized()))).ToArray();
        var knot = end with { Y = Min(end.Y + 1.6f, held.Min(t => t.Y) - .4f) };
        Paint.At = Transform3D.Identity;
        Paint.Shaft(end, knot, .02f, .02f, Silk, 4);
        foreach (var top in held) Paint.Shaft(knot, top, .024f, .024f, Silk, 4);
    }

    private void Boats(float x, float z, float yaw)
    {
        Begin(x, z, yaw);
        Hull(Local(-4.4f, 2.6f, 35f), 1f, true);
        Hull(Local(4.6f, 3.4f, -50f), .85f, false);
        _fire = Hearth(Local(0, 0), .8f);
        // A mast in the sand, with what is left of the sail.
        Paint.At = Local(1.4f, 6.6f, 10f);
        Paint.Firm = true;
        Paint.Shaft(Up(-.6f), new Vector3(.7f, 6.4f, 0), .17f, .1f, Plank, 7);
        Paint.Shaft(new Vector3(-1.4f, 4.9f, 0), new Vector3(2.6f, 5.5f, 0), .08f, .07f, Plank, 6);
        Paint.Firm = false;
        for (int i = 0; i < 6; i++) Paint.Quad(new Vector3(-1.2f + i * .6f, 4.88f + i * .09f, 0), new Vector3(-.6f + i * .6f, 4.97f + i * .09f, 0), new Vector3(-.7f + i * .6f, 3.4f - .5f * (i % 3), .2f), new Vector3(-1.2f + i * .6f, 3.6f - .5f * ((i + 1) % 3), .2f), Paint("b9ad93") * Paint.Range(.8f, 1.05f), .3f);
        // Pots and nets.
        foreach (var (px, pz) in new[] { (6.8f, -1.4f), (7.4f, -.2f), (-6.8f, -2f) })
        {
            Paint.At = Local(px, pz, px * 30f);
            Paint.Firm = true;
            Paint.Block(Up(0), new Vector3(.8f, .6f, .6f), Plank, rough: .04f);
            Paint.Firm = false;
            Paint.Ring(Up(.62f), .3f, .06f, Tar, 10);
        }
        Bones(-1f, -4f, 3f, 5);
        Flush("StrandedBoats", 300f);
        Put(new Urn(), Local(-1.8f, 6f));
        Camp("boats", Local(-2f, 7.6f, 180f), new[] { "fish:3", "honey:1" }, 20,
            ("deckhand", -2.6f, -3f, 0f, false), ("deckhand", 3f, -2.6f, 0f, false), ("deckhand", 0f, 4f, 0f, true),
            ("jelly", -7f, -4.6f, 0f, false), ("jelly", 6.6f, -5.6f, 0f, false), ("spouter", 7.6f, 4.6f, 60f, true), ("spouter", -7.6f, 5.4f, -60f, true));
    }

    /// <summary>A small boat, upright and broken, or keel up.</summary>
    private void Hull(Transform3D at, float size, bool over)
    {
        Paint.At = over ? at * new Transform3D(new Basis(Vector3.Forward, Pi) * new Basis(Vector3.Right, .06f), Up(1.05f * size)) : at * new Transform3D(new Basis(Vector3.Forward, .38f), Up(.05f));
        Paint.Firm = true;
        Vector3 Rib(int i, float t, int side)
        {
            float along = i / 6f * 2f - 1f, wide = Sqrt(Max(0f, 1f - along * along * .92f));
            return new Vector3(side * Sin(t * 1.5f) * 1.05f * wide, .1f + (1f - Cos(t * 1.5f)) * 1.05f + along * along * .35f, along * 2.7f) * size;
        }
        for (int i = 0; i < 6; i++)
            foreach (int side in new[] { -1, 1 })
                for (int k = 0; k < 3; k++)
                {
                    if (!over && i == 4 && k > 0 && side == 1) continue;       // the hole that ended it
                    Paint.Quad(Rib(i, k / 3f, side), Rib(i + 1, k / 3f, side), Rib(i + 1, (k + 1) / 3f, side), Rib(i, (k + 1) / 3f, side), (k == 2 ? Paint("3f6a68") : Plank) * Paint.Range(.8f, 1.12f));
                }
        Paint.Firm = false;
        for (int i = 0; i <= 6; i++)
            foreach (int side in new[] { -1, 1 }) Paint.Shaft(Rib(i, .05f, side), Rib(i, 1f, side), .05f, .045f, Tar, 5);
    }

    private void SlagYard(float x, float z, float yaw)
    {
        Begin(x, z, yaw);
        foreach (var (px, pz, r) in new[] { (-6.2f, 4.2f, 2.4f), (5.8f, 5f, 2.8f), (7.4f, -2.8f, 1.7f), (-7.6f, -2f, 1.8f) })
        {
            Paint.At = Local(px, pz);
            Paint.Firm = true;
            Paint.Boulder(Vector3.Zero, r, Slag, .62f, 0f, 4, 9);
            Paint.Firm = false;
            for (int i = 0; i < 9; i++)
            {
                var d = Radial(i * 2.4f) * r * Paint.Range(.55f, .95f);
                Paint.Boulder(d + Up(r * Paint.Range(.12f, .5f)), .16f, i % 3 == 0 ? Ember : Slag * 1.3f, .8f, 0f, 2, 6);
            }
        }
        // A furnace that has burst.
        Paint.At = Local(0, 6.4f);
        Paint.Firm = true;
        for (int i = 0; i < 11; i++)
        {
            float a = i * Tau / 11f;
            if (i is 8 or 9) continue;
            Paint.Block(Radial(a) * 1.55f - Up(.3f), new Vector3(.95f, Paint.Range(1.9f, 3.6f), .5f), Paint("6e4c44") * Paint.Range(.85f, 1.1f), -a + Pi / 2f, .1f);
        }
        Paint.Firm = false;
        Paint.Ring(Up(.05f), 1.2f, 1.2f, Ember * .8f, 16);
        // Rails that end, and a cart.
        Paint.At = Local(-1.4f, -4.6f, 12f);
        foreach (int side in new[] { -1, 1 }) Paint.Beam(new Vector3(side * .5f, .1f, -3f), new Vector3(side * .5f, .1f, 3f), .08f, .1f, Paint("4f545c"));
        for (int i = 0; i < 6; i++) Paint.Block(new Vector3(0, -.02f, -2.6f + i), new Vector3(1.6f, .1f, .24f), Plank);
        Paint.Firm = true;
        Paint.Block(new Vector3(0, .32f, 1f), new Vector3(1.15f, .85f, 1.7f), Paint("5a4a48"), 0f, -.16f, .02f);
        Paint.Firm = false;
        foreach (int side in new[] { -1, 1 })
            foreach (float along in new[] { .5f, 1.5f }) Paint.Shaft(new Vector3(side * .46f, .26f, along), new Vector3(side * .58f, .26f, along), .24f, .24f, Tar, 10);
        Flush("SlagYard", 320f);
        VaultKit.Light(this, Local(0, 6.4f).Origin + Vector3.Up * 1f, VaultKit.Flame, 7f, 1.6f);
        Camp("slag", Local(3f, 7.4f, 180f), new[] { "roast:1", "sunwort:2", "hide:1" }, 20,
            ("golem", 0f, 2f, 0f, true), ("rimeback", -5f, -4.4f, 0f, false),
            ("cinderling", 3f, -1.6f, 0f, false), ("cinderling", 4.4f, .4f, 0f, false), ("cinderling", 2.2f, .8f, 0f, false), ("cinderling", -3.4f, .6f, 0f, false), ("cinderling", -2.6f, -1.8f, 0f, false));
    }

    private void Rock(float x, float z, float yaw)
    {
        Begin(x, z, yaw);
        // Tall splinters with what the birds have put on them for later.
        for (int i = 0; i < 7; i++)
        {
            var p = Radial(i * Tau / 7f + .4f) * (5.6f + i % 2 * 1.6f);
            Paint.At = Local(p.X, p.Z, i * 60f);
            Paint.Firm = true;
            float tall = 3f + 1.4f * (i % 3);
            Paint.Menhir(Vector3.Zero, new Vector3(1.5f, tall, 1.1f), i, Pale, .12f, .25f);
            Paint.Firm = false;
            if (i % 2 == 0)
            {
                Paint.Shaft(Up(tall * .97f), Up(tall + .9f), .06f, .01f, Tar, 5);
                for (int k = 0; k < 4; k++) Paint.Shaft(new Vector3(0, tall + .15f + k * .13f, 0), new Vector3(k % 2 == 0 ? .3f : -.3f, tall + .28f + k * .13f, .08f), .028f, .012f, Bone, 5);
            }
        }
        Nest(Local(0, 1f), 1.5f);
        Bones(0f, -2.6f, 3.4f, 12);
        Flush("ShrikeRock", 280f);
        Camp("rock", Local(1.2f, 4.4f, 180f), new[] { "berries:2", "honey:1" }, 30,
            ("shrike", 0f, 1f, 0f, false), ("shrike", -4f, -3f, 0f, false), ("shrike", 4.6f, -1f, 0f, false));
    }

    /// <summary>A ring of branches, thrown together.</summary>
    private void Nest(Transform3D at, float size)
    {
        Paint.At = at;
        for (int i = 0; i < 64; i++)
        {
            float a = i * 2.39996f, r = (1f + .16f * Sin(i * 1.7f)) * size;
            var way = Radial(a);
            var along = way.Cross(Vector3.Up);
            var middle = way * r + Up((.1f + .4f * (i % 5) / 5f) * size);
            Paint.Firm = i < 22;
            Paint.Shaft(middle - along * .75f * size + way * Paint.Range(-.2f, .2f), middle + along * .75f * size + Up(Paint.Range(-.1f, .24f)), .07f * size, .035f * size, Paint("5e4a3a") * Paint.Range(.7f, 1.3f), 5);
        }
        Paint.Firm = false;
        Paint.Ring(Up(.08f), .95f * size, .95f * size, Paint("a7905f"), 14);
    }

    private void Watch(float x, float z, float yaw)
    {
        Begin(x, z, yaw);
        // Six pillars, as many as the night had hours, and five of them broken.
        for (int i = 0; i < 6; i++)
        {
            var p = Radial(i * Tau / 6f) * 7.4f;
            Paint.At = Local(p.X, p.Z, -i * 60f);
            Paint.Firm = true;
            float tall = i == 1 ? 5.4f : Paint.Range(1.2f, 3.4f);
            Paint.Block(Up(-.3f), new Vector3(1.5f, .6f, 1.5f), Paint("5d5b66"));
            Paint.Shaft(Up(.2f), Up(tall), .52f, .46f, Paint("757380"), 9);
            if (i == 1) Paint.Block(Up(tall), new Vector3(1.4f, .4f, 1.4f), Paint("5d5b66"));
            else Paint.Shaft(new Vector3(1.4f, .3f, .4f), new Vector3(1.9f, .38f, 2.6f), .46f, .42f, Paint("6c6a76"), 9);
            Paint.Firm = false;
        }
        Paint.At = Local(0, 0);
        Paint.Ring(Up(.05f), 3.1f, .4f, Paint("757380"), 40);
        Paint.Ring(Up(.05f), 1.6f, .22f, Paint("9a94b8"), 30);
        for (int i = 0; i < 6; i++) Paint.Beam(Radial(i * Tau / 6f) * 1.7f + Up(.05f), Radial(i * Tau / 6f) * 2.9f + Up(.05f), .16f, .05f, Paint("9a94b8"));
        Paint.Firm = true;
        Paint.Block(Up(-.2f), new Vector3(1.2f, .9f, 1.2f), Paint("4a4854"), .4f);
        Paint.Firm = false;
        VaultKit.Light(this, _at.Origin + Vector3.Up * 1.4f, new Color("8f86d8"), 6f, 1.1f);
        Flush("EmptyWatch", 300f);
        Camp("watch", Local(0f, 4.6f, 180f), new[] { "nightbulb:2", "ringcap:1" }, 20,
            ("sentinel", -3.6f, -1f, 0f, true), ("sentinel", 3.6f, -1f, 0f, true), ("lantern", 0f, 3.4f, 0f, false));
    }

    // ---- lairs ---------------------------------------------------------------------------------------------------------
    private void Lairs()
    {
        // A hill on flat ground, and rocks that a rolling hill can hit.
        Begin(894, 487, 0f);
        Rocks(new[] { (-15f, -12f, 2.3f), (16f, -10f, 2.6f), (20f, 9f, 2.2f), (-19f, 8f, 2.7f), (-3f, 21f, 2.4f), (3f, -21f, 2.2f) }, Grey, .6f);
        Flush("BarrowLair", 320f);
        Threats.Giant("barrowback", _at.Origin, 30f, _at.Origin);

        Begin(1012, 113, 0f);
        var tops = new Vector3[9];
        for (int i = 0; i < 9; i++)
        {
            var p = Radial(i * Tau / 9f) * 17.5f;
            var at = Local(p.X, p.Z, -i * 40f - 90f);
            Paint.At = at;
            tops[i] = Dead(10.5f + i % 3, at);
            // They still have crowns, dark ones that lean over the clearing. Nobody sees from outside who hangs there.
            foreach (var (way, big, high) in new[] { (new Vector3(0, 0, -2.6f), 3.9f, 11.6f), (new Vector3(3.6f, 0, -.4f), 3.1f, 10.4f), (new Vector3(-3.4f, 0, 1f), 3f, 9.6f) })
                Paint.Crown(way + Up(high + i % 3), big, Paint(i % 2 == 0 ? "3d5a34" : "2f4a30"), .62f);
        }
        // And a roof in the middle, on the longest branches.
        Paint.At = Local(0, 0);
        for (int i = 0; i < 8; i++)
        {
            var p = Radial(i * 2.4f) * (i == 0 ? 0f : 4f + i * .75f);
            Paint.Crown(p + Up(15.2f - i * .3f), 4.2f, Paint(i % 2 == 0 ? "3d5a34" : "2f4a30"), .5f);
            Paint.At = Transform3D.Identity;
            Paint.Shaft(Local(p.X, p.Z).Origin + Up(14.8f - i * .3f), tops[i], .16f, .1f, Paint("5b4c48"), 5);
            Paint.At = Local(0, 0);
        }
        Webs(tops);
        for (int i = 0; i < 9; i++) { var p = Radial(i * Tau / 9f + .35f) * (14.6f + i % 2); Cocoon(Local(p.X, p.Z, i * 50f), Paint.Range(.9f, 1.5f), i % 4 == 0 ? 4.4f : 0f, tops); }
        Bones(0f, 0f, 9f, 12);
        Flush("WeftLair", 320f);
        Threats.Giant("weft", _at.Origin, 90f, _at.Origin);

        Begin(975, 843, 0f);
        Rocks(new[] { (-11f, -5f, 1.7f), (10f, -7f, 1.9f), (-6f, -14f, 1.6f), (14f, 5f, 1.7f), (3f, -13f, 1.5f) }, Paint("9a9284"), .15f);
        Hull(Local(-13f, 4f, 70f), .9f, true);
        Bones(2f, -6f, 6f, 7);
        Flush("HarbourLair", 320f);
        // Its face to the sea: from the land it is a wreck.
        Threats.Giant("harbour", _at.Origin, 180f, _at.Origin);

        // Eight stones, and one place in the circle where the ninth one sleeps.
        Begin(230, 239, 0f);
        for (int i = 1; i < 9; i++)
        {
            var p = Radial(i * Tau / 9f + Pi / 2f) * 17f;
            Paint.At = Local(p.X, p.Z, -i * 40f);
            Paint.Firm = true;
            Paint.Menhir(Vector3.Zero, new Vector3(1.9f, Paint.Range(4.2f, 5.6f), 1.1f), 0f, Grey, .06f, .6f);
            Paint.Firm = false;
        }
        Paint.At = Local(0, 0);
        Paint.Firm = true;
        Paint.Block(Up(-.2f), new Vector3(2.6f, .55f, 1.7f), Pale, .4f, rough: .07f);
        Paint.Firm = false;
        Flush("NinthLair", 340f);
        Threats.Giant("ninth", Local(0, 17f).Origin, 0f, _at.Origin);

        Begin(480, 209, 0f);
        for (int i = 0; i < 15; i++)
        {
            var p = Radial(i * Tau / 15f) * Paint.Range(11.4f, 12.6f);
            Paint.At = Local(p.X, p.Z);
            Paint.Boulder(Vector3.Zero, Paint.Range(.35f, .8f), Slag, .7f, 0f, 2, 7);
            Paint.Boulder(Up(.12f), .3f, Ember, .5f, 0f, 2, 6);
        }
        Rocks(new[] { (-16f, 3f, 1.8f), (15f, -6f, 2f), (4f, 17f, 1.7f) }, Slag * 1.4f, 0f);
        Bones(2f, 1f, 7f, 10);
        Flush("SkarnLair", 320f);
        VaultKit.Light(this, _at.Origin + Vector3.Up * .8f, VaultKit.Flame, 13f, .9f);
        Threats.Giant("skarn", _at.Origin, 0f, _at.Origin);

        Begin(172, 682, 0f);
        Nest(Local(0, 0), 3.1f);
        for (int i = 0; i < 9; i++)     // ribs, and not from sheep
        {
            Paint.At = Local(5.2f, -4.6f, 25f);
            foreach (int side in new[] { -1, 1 })
            {
                float z = i * .42f, big = 1f - Abs(i - 4) * .11f;
                Paint.Shaft(new Vector3(0, .12f, z), new Vector3(side * .85f * big, .75f * big, z), .06f, .055f, Bone, 5);
                Paint.Shaft(new Vector3(side * .85f * big, .75f * big, z), new Vector3(side * .45f * big, 1.55f * big, z + .05f), .055f, .02f, Bone, 5);
            }
        }
        Bones(-3f, 5f, 4f, 9);
        Rocks(new[] { (-9f, -8f, 1.6f), (10f, 7f, 1.8f) }, Pale, .3f);
        Flush("GaleLair", 320f);
        Threats.Giant("galewing", _at.Origin, 0f, _at.Origin);
    }

    private void Rocks((float X, float Z, float R)[] rocks, Color stone, float moss)
    {
        foreach (var (x, z, r) in rocks)
        {
            Paint.At = Local(x, z, x * 31f);
            Paint.Firm = true;
            Paint.Boulder(Up(r * .25f), r, stone, 1.05f, moss, 4, 9);
            Paint.Boulder(new Vector3(r * 1.1f, 0, .3f), r * .4f, stone, .8f, moss, 2, 7);
            Paint.Firm = false;
        }
    }
}
