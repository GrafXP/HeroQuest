using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>
/// The long table in the meadow. Four of wood sit on the bench, and each of them came on another road. The pictures from
/// the four crossings say who sits beside whom, and any two of them are enough. The fifth place is on the other side.
/// </summary>
public partial class LongWayHome
{
    // [texts]
    private const string TableLook = "A long table, and four of wood on a bench: a baker, a herder, a pilot, a miner. On the other side stands one stool in front of one bowl. In the middle lies a loaf over two boards, with an ear of wheat on one side and a hoof on the other. Whoever shares it sits side by side. Behind the bench hang four frames.";
    private const string TooEarly = "The stool does not fold out. {0} of the four frames have a picture, and with fewer than two nobody knows who sat where.";
    private const string LoafTorn = "The stool folds up again. The loaf does not reach from the baker to the herder.";
    private const string PictureWrong = "The stool folds up again. They do not sit as one of the pictures behind them shows it.";
    private const string AllHome = "The stool holds. Knives and spoons click together in the middle of the table, and they are a map: four roads around a hole, and they all end here. Over your heads a roof of cloth unfolds. Nobody says anything, and the soup is hot.";
    private const string LeavesLook = "Four leaves of brass lie folded in the table, one for each road. They only open when all four of them lead here.";
    private const string HandLight = "The four leaves stand up and are a lantern. It throws the shadow of a hand that waves, like the one on the old tickets of the ferry. At all eight camps somebody sees it and lights one as well.";
    // [/texts]

    private Transform3D _tableAt;
    private Swapper _guests;
    private readonly Node3D[] _pictures = new Node3D[4];
    private Node3D _shelter, _leaves, _cutlery, _ironWheel, _handLamp, _stool, _halfLoafL, _halfLoafR;
    private readonly List<Node3D> _campLamps = new();
    private float _unfolded, _stoolOut;
    private const int Baker = 0, Herder = 1, Pilot = 2, Miner = 3;
    private const string LampKey = "trail_j5_lantern";
    private static readonly string[] Roads = { "trail_j1", "trail_j2", "trail_j3", "trail_j4" };
    private static float SeatX(int i) => -1.8f + i * 1.2f;
    private static bool LampLit => GameState.Taken.ContainsKey(LampKey);

    /// <summary>Whether they sit as the picture of this crossing shows it.</summary>
    private static bool Agrees(int road, int[] seats)
    {
        int At(int who) => Array.IndexOf(seats, who);
        return road switch
        {
            0 => At(Baker) == 0 && At(Miner) == 3,
            1 => At(Herder) + 1 == At(Pilot),
            2 => At(Herder) + 2 == At(Miner),
            _ => At(Pilot) + 1 == At(Miner),
        };
    }

    private void ExtraPlace()
    {
        const string id = "trail_j5";
        bool done = Did(id);
        // The stool is in the south. Whoever sits on it looks over the others to the hole in the middle of the land.
        var at = _tableAt = Facing(574.6f, 815f, 0f);
        Paint.At = at;
        Paint.Firm = true;
        foreach (float x in new[] { -2.3f, 0f, 2.3f }) foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(x, -.4f, s * .42f), new Vector3(x, .78f, s * .2f), .12f, .12f, Tar, Vector3.Right);
        for (int i = 0; i < 4; i++) Paint.Block(new Vector3(0, .78f, -.39f + i * .26f), new Vector3(5.6f, .09f, .25f), Pine * Paint.Range(.9f, 1.08f), rough: .006f);
        Paint.Block(new Vector3(0, .42f, -1.15f), new Vector3(5.6f, .09f, .42f), Plank, rough: .006f);
        foreach (float x in new[] { -2.4f, 0f, 2.4f }) Paint.Block(new Vector3(x, -.4f, -1.15f), new Vector3(.14f, .82f, .34f), Tar, rough: .006f);
        // The frames for the four pictures, behind the bench.
        foreach (float x in new[] { -2.95f, -.05f, 2.95f }) Paint.Shaft(new Vector3(x, -.4f, -2f), new Vector3(x, 2.75f, -2f), .08f, .07f, Tar, 7);
        Paint.Firm = false;
        foreach (float y in new[] { 1.72f, 2.62f }) Paint.Beam(new Vector3(-3.05f, y, -2f), new Vector3(3.05f, y, -2f), .09f, .1f, Tar);
        for (int i = 0; i < 4; i++) Paint.Block(new Vector3(FrameX(i), 1.77f, -2f), new Vector3(1.36f, .8f, .04f), Tar * 1.5f, rough: .003f);
        // Bowls, one in front of each, and one on the other side.
        for (int i = 0; i < 4; i++) Bowl(new Vector3(SeatX(i), .87f, -.26f));
        Bowl(new Vector3(0, .87f, .3f));
        // The two boards the loaf lies across.
        foreach (int s in new[] { -1, 1 })
        {
            Paint.Block(new Vector3(s * .29f, .87f, -.02f), new Vector3(.52f, .03f, .3f), Plank * 1.15f, rough: .003f);
            Paint.At = at * new Transform3D(new Basis(Vector3.Right, -Pi / 2f), new Vector3(s * .43f, .902f, .05f));
            Signs.Draw(Paint, s < 0 ? "wheat" : "hoof", Vector3.Zero, .2f, Tar, Rust);
            Paint.At = at;
        }
        Flush("LongTable", 260f, false, "wood");
        foreach (int s in new[] { -1, 1 })
        {
            var half = Put(Thing("HalfLoaf", () => { Paint.Boulder(new Vector3(s * .11f, .05f, 0), .15f, Paint("c08a4a"), .62f, 0f, 3, 9); for (int i = 0; i < 2; i++) Paint.Beam(new Vector3(s * (.05f + i * .09f), .13f, -.07f), new Vector3(s * (.09f + i * .09f), .13f, .07f), .025f, .02f, Flour); }), at * Shift(0, .9f, -.06f));
            if (s < 0) _halfLoafL = half; else _halfLoafR = half;
        }
        for (int i = 0; i < 4; i++) _pictures[i] = Put(Thing("RoadPicture", () => RoadPicture(i), 140f), at * Shift(FrameX(i), 2.17f, -1.97f));
        _guests = Put(new Swapper
        {
            Name = "Guests", Things = Enumerable.Range(0, 4).Select(i => (Node3D)Thing("Guest", () => Guest(i), 200f)).ToArray(), Holds = done ? new[] { Baker, Herder, Pilot, Miner } : new[] { Miner, Baker, Pilot, Herder }, Near = 1.05f, Raise = .28f,
            Reach = new Vector3(0, -.51f, 2.1f), Sound = "stone_stop", Places = Enumerable.Range(0, 4).Select(i => Shift(SeatX(i), .51f, -1.12f)).ToArray(), When = () => !Did(id), Changed = () => _stoolOut = 0f,
        }, at);
        for (int i = 0; i < 4; i++) _guests.GetNode<Knob>($"Place{i + 1}").Star = new Vector3(0, 1.75f, -2f);
        _stool = Put(Thing("FoldingStool", () => { Paint.Block(Up(.42f), new Vector3(.46f, .06f, .4f), Plank, rough: .003f); foreach (int s in new[] { -1, 1 }) { Paint.Beam(new Vector3(s * .17f, 0, -.17f), new Vector3(s * .17f, .42f, .15f), .05f, .05f, Tar, Vector3.Right); Paint.Beam(new Vector3(s * .13f, 0, .17f), new Vector3(s * .13f, .42f, -.15f), .05f, .05f, Tar, Vector3.Right); } }), at);
        Use("SitDown", at * Shift(0, 0, 1.95f), Lang.Key("Sit down"), SitWithThem, () => Hero is { Seated: false }, .85f).Star = new Vector3(0, .95f, -.35f);
        Look("TableLook", at * Shift(-2.9f, 0, 1.7f), TableLook, 1.3f);
        // What a finished round brings.
        _cutlery = Put(Thing("CutleryMap", () =>
        {
            Paint.Ring(new Vector3(.95f, 0, .1f), .1f, .1f, Tar, 14);
            Paint.Ring(new Vector3(.95f, .002f, .1f), .12f, .02f, Bronze, 16);
            for (int i = 0; i < 4; i++) { var d = Radial(i * Pi / 2f + .5f); Paint.Beam(new Vector3(.95f, .008f, .1f) + d * .12f, new Vector3(.95f, .008f, .1f) + d * .34f, .03f, .012f, Bone); Paint.Shaft(new Vector3(.95f, .002f, .1f) + d * .36f, new Vector3(.95f, .014f, .1f) + d * .36f, .035f, .035f, new[] { Red, Teal, Gold, Bronze }[i], 8); }
        }), at * Shift(0, .875f, 0));
        _shelter = Put(new Node3D { Name = "TableRoof" }, at);
        _shelter.AddChild(Thing("Cloth", () =>
        {
            foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * 3.3f, -.4f, e * 1.9f - .2f), new Vector3(s * 3.3f, 3.1f + (e < 0 ? .35f : 0f), e * 1.9f - .2f), .07f, .06f, Tar, 7);
            for (int i = 0; i < 11; i++)
                for (int k = 0; k < 4; k++)
                {
                    Vector3 P(int a, int b) => new(-3.4f + a * 6.8f / 11f, 3.45f - .09f * b - .22f * Sin(b * Pi / 4f) - .05f * (a % 2), -2.2f + b * 1.0f);
                    Paint.Quad(P(i, k), P(i + 1, k), P(i + 1, k + 1), P(i, k + 1), i % 2 == 0 ? Bone : new[] { Red, Teal, Gold * .9f, Bronze }[i / 2 % 4], .25f);
                }
        }, 320f));
        foreach (int s in new[] { -1, 1 })
        {
            VaultKit.Make("Lantern", _shelter, new Vector3(s * 1.7f, 3.05f, -.2f)).Scale = Vector3.One * .7f;
            VaultKit.Light(_shelter, new Vector3(s * 1.7f, 2.5f, -.1f), VaultKit.Flame, 5.5f, 1.3f);
        }
        _ironWheel = Put(Thing("IronWheel", () => { Paint.Ring3(Vector3.Zero, Vector3.Back, .42f, .05f, Iron, 22); for (int i = 0; i < 5; i++) Paint.Beam(Vector3.Zero, new Vector3(Cos(i * Tau / 5f) * .4f, Sin(i * Tau / 5f) * .4f, 0), .05f, .04f, Iron); }), at * new Transform3D(new Basis(Vector3.Up, .5f) * new Basis(Vector3.Right, -.25f), new Vector3(3.5f, .42f, .7f)));
        // The four leaves, and what they become.
        _leaves = Put(Thing("FoldedLeaves", () => { for (int i = 0; i < 4; i++) Paint.Block(new Vector3(-.08f + (i % 2) * .16f, .002f, -.08f + (i / 2) * .16f), new Vector3(.15f, .014f, .15f), i is 0 or 3 ? Bronze : Gold * .85f, rough: .001f); Paint.At = new Transform3D(new Basis(Vector3.Right, -Pi / 2f), Up(.02f)); Signs.Draw(Paint, "wavehand", Vector3.Zero, .2f, Tar, Tar); }), at * Shift(-.95f, .875f, .1f));
        Put(new Knob { Name = "LeavesLook", Late = true, Star = null, Near = 1f, Does = Lang.Key("Look at it"), When = () => Did(id) && !LampLit, Done = () => Tell(LeavesLook) }, at * Shift(-1.1f, 0, 1f));
        _handLamp = Put(new Node3D { Name = "HandLantern" }, at * Shift(-.95f, .88f, .1f));
        _handLamp.AddChild(HandLantern(1f));
        LeverAt("LeavesLever", at * Shift(2.9f, 0, 1.5f), Lang.Key("Swing the leaves up"), LightTheHand, () => Did(id) && Roads.All(Did) && !LampLit).Near = 1.4f;
        PostAt(id, Facing(570.6f, 817.4f, 20f));
        foreach (var (name, yaw, spot) in new (string, float, Vector3)[]
        {
            ("Home fire", 28.6f, new(-3.4f, 0, 1.4f)), ("Pilgrims' rest", 125f, new(-4.4f, 0, -.7f)), ("Moor fire", -90f, new(-4.4f, 0, -.7f)), ("Edge camp", 143f, new(-4.4f, 0, -.7f)), ("Ferry house", 86f, new(-4.4f, 0, -.7f)),
            ("Woodcutters' camp", 30f, new(-4.4f, 0, -.7f)), ("Miners' hut", -34f, new(-4.4f, 0, -.7f)), ("Salt huts", -115f, new(-4.4f, 0, -.7f)),
        })
        {
            var camp = new Transform3D(new Basis(Vector3.Up, DegToRad(yaw)), Land.Camp(name));
            var foot = camp * spot;
            var lamp = Put(new Node3D { Name = "CampLantern" + _campLamps.Count }, camp with { Origin = On(foot.X, foot.Z) });
            lamp.AddChild(Thing("Post", () => { Paint.Shaft(Up(-.4f), Up(1.5f), .07f, .06f, Tar, 7); Paint.Block(Up(1.5f), new Vector3(.34f, .06f, .34f), Pine, rough: .003f); }, 200f));
            var light = HandLantern(.8f);
            light.Position = Up(1.56f);
            lamp.AddChild(light);
            _campLamps.Add(lamp);
        }
        if (done) (_unfolded, _stoolOut) = (1f, 1f);
        OutfitTable();
        PoseTable(1f);
    }

    private static float FrameX(int i) => -2.2f + i * 1.46f + (i > 1 ? .03f : 0f);

    private void Bowl(Vector3 at)
    {
        Paint.Shaft(at, at + Up(.09f), .1f, .17f, Clay, 14);
        Paint.Shaft(at + Up(.085f), at + Up(.09f), .15f, .15f, Paint("b98a3c"), 14);
    }

    /// <summary>The picture from one of the crossings: who sits where, on the bench as one sees it from the stool.</summary>
    private void RoadPicture(int road)
    {
        Paint.Block(new Vector3(0, -.36f, 0), new Vector3(1.26f, .72f, .02f), Bone, rough: .002f);
        void Draw(string what, float x, Color a) => Signs.Draw(Paint, what, new Vector3(x, .07f, .014f), .3f, a, Tar);
        switch (road)
        {
            case 0: Draw("loaf", -.45f, Bronze); Draw("empty", -.15f, Tar); Draw("empty", .15f, Tar); Draw("mitten", .45f, Red); break;
            case 1: Draw("hoof", -.17f, Bronze); Draw("keel", .17f, Teal); break;
            case 2: Draw("hoof", -.32f, Bronze); Draw("empty", 0f, Tar); Draw("mitten", .32f, Red); break;
            default: Draw("keel", -.17f, Teal); Draw("mitten", .17f, Red); break;
        }
        // A bench that goes on where the picture does not say more. Only the first one shows both of its ends.
        float half = road == 0 ? .6f : .55f;
        Paint.Beam(new Vector3(-half, -.18f, .014f), new Vector3(half, -.18f, .014f), .04f, .01f, Tar, Vector3.Up);
        if (road == 0) foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * .55f, -.18f, .014f), new Vector3(s * .55f, -.3f, .014f), .04f, .01f, Tar, Vector3.Right);
        else foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 2; i++) Paint.Shaft(new Vector3(s * (.58f + i * .035f - .02f), -.18f, .014f), new Vector3(s * (.58f + i * .035f - .02f), -.18f, .02f), .01f, .01f, Tar, 5);
    }

    /// <summary>One of the four of wood, sitting, with the sign of the trade on the chest.</summary>
    private void Guest(int who)
    {
        var coat = new[] { Flour, Paint("7c8a4a"), Blue, Slate }[who];
        var skin = Paint("d9a878");
        Paint.Block(new Vector3(0, 0, 0), new Vector3(.5f, .16f, .44f), Tar, taper: .05f, rough: .006f);
        foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * .12f, .08f, .12f), new Vector3(s * .13f, .06f, .4f), .15f, .14f, coat * .7f, Vector3.Right);
        Paint.Block(new Vector3(0, .14f, 0), new Vector3(.46f, .56f, .32f), coat, taper: .22f, rough: .006f);
        foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * .24f, .62f, 0), new Vector3(s * .2f, .4f, .34f), .11f, .11f, coat * .9f, Vector3.Right);
        Paint.Boulder(new Vector3(0, .92f, 0), .19f, skin, 1f, 0f, 4, 10);
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .07f, .94f, .16f), new Vector3(s * .07f, .94f, .195f), .022f, .02f, Tar, 6);
        switch (who)
        {
            case Baker:
                Paint.Shaft(Up(1.05f), Up(1.13f), .18f, .18f, Flour, 12);
                Paint.Shaft(Up(1.13f), Up(1.32f), .2f, .25f, Flour, 12);
                break;
            case Herder:
                Paint.Shaft(Up(1.03f), Up(1.07f), .34f, .32f, Paint("b9954f"), 14);
                Paint.Shaft(Up(1.07f), Up(1.24f), .19f, .15f, Paint("b9954f"), 12);
                Paint.Shaft(new Vector3(.32f, .05f, .3f), new Vector3(.34f, 1.3f, .2f), .025f, .025f, Pine, 6);
                break;
            case Pilot:
                Paint.Shaft(Up(1.04f), Up(1.14f), .2f, .23f, Blue * .7f, 12);
                Paint.Block(new Vector3(0, 1.03f, .2f), new Vector3(.26f, .03f, .14f), Tar, rough: .001f);
                Paint.Boulder(new Vector3(0, .82f, .1f), .13f, Bone, .8f, 0f, 2, 7);
                break;
            default:
                Paint.Boulder(Up(1.02f), .215f, Iron, .75f, 0f, 3, 10);
                Paint.Shaft(new Vector3(0, 1.08f, .17f), new Vector3(0, 1.08f, .24f), .055f, .06f, Gold, 9);
                break;
        }
        Paint.Shaft(new Vector3(0, .47f, .13f), new Vector3(0, .47f, .175f), .15f, .15f, Pine, 14);
        Signs.Draw(Paint, new[] { "loaf", "hoof", "keel", "mitten" }[who], new Vector3(0, .47f, .18f), .22f, Tar, who == Miner ? Red : Rust);
    }

    /// <summary>Four panes, and on each of them a hand that waves.</summary>
    private Node3D HandLantern(float size)
    {
        var lamp = Thing("Lantern", () =>
        {
            Paint.Block(Up(0f), new Vector3(.3f, .03f, .3f), Bronze, rough: .001f);
            Paint.Block(Up(.4f), new Vector3(.32f, .04f, .32f), Bronze, taper: .3f, rough: .001f);
            foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) Paint.Beam(new Vector3(s * .13f, .02f, e * .13f), new Vector3(s * .13f, .41f, e * .13f), .025f, .025f, Bronze);
            var before = Paint.At;
            for (int i = 0; i < 4; i++) { Paint.At = before * new Transform3D(new Basis(Vector3.Up, i * Pi / 2f), Vector3.Zero); Signs.Draw(Paint, "wavehand", new Vector3(0, .21f, .125f), .24f, Tar, Tar, false, .01f); }
            Paint.At = before;
        }, 200f);
        lamp.Scale = Vector3.One * size;
        lamp.AddChild(new MeshInstance3D { Name = "Glow", Mesh = new BoxMesh { Size = new Vector3(.22f, .34f, .22f), Material = new StandardMaterial3D { AlbedoColor = new Color("ffdf9a"), EmissionEnabled = true, Emission = new Color("ffc766"), EmissionEnergyMultiplier = 1.5f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded } }, Position = Up(.215f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 260f });
        VaultKit.Light(lamp, Up(.5f), new Color("ffd08a"), 4.6f, 1.2f);
        return lamp;
    }

    private void SitWithThem()
    {
        if (Hero is not { } hero) return;
        var seat = _tableAt * new Vector3(0, SeatHeight, 1.5f);
        float yaw = _tableAt.Basis.GetEuler().Y + Pi;
        if (Did("trail_j5")) { hero.SitAt(seat, yaw, 1f, () => { }); return; }
        int frames = Roads.Count(Did);
        var seats = _guests.Holds;
        string wrong = frames < 2 ? Lang.T(TooEarly, frames)
            : _guests.Held >= 0 || Abs(Array.IndexOf(seats, Baker) - Array.IndexOf(seats, Herder)) != 1 ? LoafTorn
            : Enumerable.Range(0, 4).Any(i => Did(Roads[i]) && !Agrees(i, seats)) ? PictureWrong : "";
        if (wrong != "") { Sfx.Play("coffer_locked", seat, -6f, 1.3f); Tell(wrong); return; }
        _stoolOut = 1f;
        hero.SitAt(seat, yaw, 1.6f, () =>
        {
            Solve("trail_j5", _tableAt * new Vector3(0, 1.3f, 0), AllHome);
            Sfx.Play("glide_open", _tableAt.Origin, -4f, .7f);
            OutfitTable();
        });
    }

    private const float SeatHeight = .47f;

    private void LightTheHand()
    {
        GameState.Taken[LampKey] = 1f;
        Journal.Soon();
        Music.Sting("solved");
        Sfx.Play("lamp_hood", _handLamp.GlobalPosition, 0f, 1f);
        VaultKit.Shatter(this, _handLamp.GlobalPosition + Up(.3f), new Color("ffd572"), 30, 3.4f, true);
        Tell(HandLight);
        OutfitTable();
    }

    private void OutfitTable()
    {
        if (_shelter == null) return;
        bool done = Did("trail_j5");
        for (int i = 0; i < 4; i++) _pictures[i].Visible = Did(Roads[i]);
        _cutlery.Visible = done;
        _ironWheel.Visible = Did("trail_a6");
        _handLamp.Visible = LampLit;
        _leaves.Visible = done && !LampLit;
        foreach (var lamp in _campLamps) lamp.Visible = LampLit;
        GetNode<Node3D>("LeavesLever").Visible = done && Roads.All(Did);
        foreach (var body in GetNode<Node3D>("LeavesLever").GetChildren().OfType<StaticBody3D>()) body.CollisionLayer = done && Roads.All(Did) ? Combat.Layers.World : 0;
        if (done) { var right = new[] { Baker, Herder, Pilot, Miner }; for (int i = 0; i < 4; i++) _guests.Holds[i] = right[i]; }
    }

    private void PoseTable(float ease)
    {
        bool done = Did("trail_j5");
        _unfolded = MoveToward(_unfolded, done ? 1f : 0f, ease * .06f);
        if (ease >= 1f) _unfolded = done ? 1f : 0f;
        _shelter.Visible = _unfolded > .02f;
        _shelter.Transform = _tableAt * new Transform3D(Basis.FromScale(new Vector3(1f, Max(.02f, _unfolded), 1f)), Vector3.Zero);
        // The loaf is whole as soon as those two sit side by side who share it.
        var seats = _guests.Holds;
        bool shared = _guests.Held < 0 && Abs(Array.IndexOf(seats, Baker) - Array.IndexOf(seats, Herder)) == 1;
        float gap = shared ? 0f : .1f, now = -(_tableAt.AffineInverse() * _halfLoafL.Position).X;
        now = ease >= 1f ? gap : Lerp(now, gap, ease);
        _halfLoafL.Position = _tableAt * new Vector3(-now, .9f, -.06f);
        _halfLoafR.Position = _tableAt * new Vector3(now, .9f, -.06f);
        _stool.Transform = _tableAt * new Transform3D(Basis.FromScale(new Vector3(1f, .35f + .65f * _stoolOut, 1f)), new Vector3(0, 0, 1.5f));
    }
}
