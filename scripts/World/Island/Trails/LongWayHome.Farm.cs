using System;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>The crossing at the old farm: a doe, a calf and one plank for two ditches.</summary>
public partial class LongWayHome
{
    // [texts]
    private const string FarmLook = "A wet field with two ditches in front of the farm. At its edge stands a board with the plan of it, and a farm gate painted on its upper rim.";
    private const string NoTracing = "The plan is bare. Whatever once lay on it has left three nail holes, five, five and three wide.";
    private const string NoWalkers = "The plan shows a boot, a way through the wet. But nobody is here who could walk it.";
    private const string TracksLook = "Long steps go straight over the first ditch. Short ones turn aside before it, look for a way across, and vanish in a pipe at the second ditch. Long legs do not fit into a pipe.";
    private const string InTheMud = "They walk into the mud up to their knees, and back again. The way on the plan does not lead from the gate.";
    private const string CalfStuck = "The little one stands at the first ditch where its track ends, and there is nothing to walk on.";
    private const string PlankStays = "The little one gets over the plank and through the pipe. The plank stays where it is, and the doe stands before the second ditch.";
    private const string DoeFirst = "The doe steps over the first ditch and stands before the second. Without her the little one does not go, and both turn back.";
    private const string BothOver = "The little one goes first. Behind it the plank swings around the staff and lies over the second ditch, and the doe follows. In front of the farm a board has come up: a hoof and a boat on one bench, the hoof on the left.";
    // [/texts]

    private Transform3D _field;
    private Node3D _tracing, _plank, _staff, _smallOne, _bigOne, _prints, _lane, _relief;
    private Swapper _planks, _staffs;
    private int _plan = 1, _march;                  // 0 still, 1 the calf first, 2 the doe first, 3 home again
    private float _calfWay, _doeWay, _swing_, _hold;
    private int _end;                               // how far they get: see March
    private const float Bank = .34f;
    private static readonly float[] Fords = { -2.7f, 0f, 2.7f };
    private const int RightFord = 2;

    /// <summary>The calf turns aside to the third ford. Its way ends in the yard of the farm.</summary>
    private static readonly Vector3[] CalfWay = { new(.9f, Bank, 5.1f), new(1.1f, Bank, 3.9f), new(2.7f, Bank, 3.3f), new(2.7f, Bank + .1f, 2.2f), new(2.7f, Bank, .8f), new(1.2f, Bank, -.3f), new(1.2f, .06f, -1.6f), new(1.2f, Bank, -3.2f), new(.9f, Bank, -4.9f) };
    private static readonly Vector3[] DoeWay = { new(-.5f, Bank, 5.3f), new(-.5f, Bank, 3.6f), new(-.5f, Bank, 1.2f), new(-.2f, Bank, .5f), new(2.4f, Bank, -.1f), new(2.7f, Bank + .1f, -1.7f), new(2.4f, Bank, -3.3f), new(-.6f, Bank, -4.9f) };

    private bool HasPlan => Did("trail_c6");
    private bool HasDeer => Did("trail_e6");

    private void LastToCross()
    {
        const string id = "trail_j2";
        bool done = Did(id);
        // In front of the farm gate, which looks south. The farm is behind the field, on local -Z.
        var farm = new Transform3D(new Basis(Vector3.Up, DegToRad(16f)), Land.Landmark("Old farm"));
        var at = _field = farm * Shift(.4f, 0, 11.4f);
        var wet = Paint("4b4a38");
        Paint.At = at;
        // Mud between three low banks of earth, held by boards.
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -.3f, .1f), new Vector3(9f, .36f, 11.2f), wet, rough: .02f);
        Paint.Firm = false;
        for (int i = 0; i < 26; i++) Paint.Ring(new Vector3(Paint.Range(-4.1f, 4.1f), .075f, i % 2 == 0 ? Paint.Range(1.4f, 2.9f) : Paint.Range(-2.6f, -1f)), Paint.Range(.12f, .34f), .4f, Paint("5f7378"), 9);
        Paint.Firm = true;
        foreach (var (z0, z1) in new[] { (3.1f, 5.7f), (-.8f, 1.2f), (-5.5f, -2.8f) })
        {
            Paint.Block(new Vector3(0, -.3f, (z0 + z1) / 2f), new Vector3(8.8f, Bank + .3f, z1 - z0), Paint("6c7a45"), rough: .02f);
            foreach (float z in new[] { z0, z1 }) Paint.Beam(new Vector3(-4.45f, Bank - .12f, z), new Vector3(4.45f, Bank - .12f, z), .1f, .24f, Tar);
        }
        Paint.Firm = false;
        // The pipe through the second ditch, where only something small gets through.
        Paint.Firm = true;
        for (int i = 0; i < 10; i++) { float a = i * Tau / 10f, b = a + Tau / 10f; Paint.Quad(new Vector3(1.2f + Cos(a) * .42f, .34f + Sin(a) * .42f, -.9f), new Vector3(1.2f + Cos(b) * .42f, .34f + Sin(b) * .42f, -.9f), new Vector3(1.2f + Cos(b) * .42f, .34f + Sin(b) * .42f, -2.75f), new Vector3(1.2f + Cos(a) * .42f, .34f + Sin(a) * .42f, -2.75f), Grey * Paint.Range(.7f, .95f)); }
        Paint.Firm = false;
        // Three fords, marked on the banks, and three sockets for a staff on the middle one.
        foreach (float x in Fords)
        {
            foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(x + s * .52f, 0, 3.2f), new Vector3(x + s * .52f, Bank + .3f, 3.2f), .05f, .04f, Pine, 6);
            Paint.Ring(new Vector3(x, Bank + .012f, .35f), .13f, .05f, Bronze, 14);
            Paint.Ring(new Vector3(x, Bank + .01f, .35f), .08f, .08f, Tar, 12);
        }
        Flush("WetField", 200f, false);
        // The board with the plan, at the south-east corner.
        Paint.At = at * Shift(-3.4f, 0, 7.5f);
        Paint.Firm = true;
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .75f, -.4f, 0), new Vector3(s * .75f, 1.95f, 0), .07f, .06f, Tar, 7);
        Paint.Firm = false;
        Paint.Block(new Vector3(0, .62f, -.04f), new Vector3(1.6f, 1.3f, .07f), Pine, rough: .004f);
        Paint.Block(new Vector3(0, .68f, .0f), new Vector3(1.18f, 1.04f, .02f), Lime, rough: .002f);
        foreach (float y in new[] { 1f, 1.4f }) Paint.Beam(new Vector3(-.56f, y, .016f), new Vector3(.56f, y, .016f), .11f, .01f, wet, Vector3.Up);
        Signs.Draw(Paint, "farm", new Vector3(.27f, 1.84f, .0f), .24f, Red, Red);
        foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(.27f + s * .14f, 1.73f, .02f), new Vector3(.27f + s * .06f, 1.73f, .02f), .03f, .02f, Red, Vector3.Up);
        Flush("FieldPlan", 120f);
        _tracing = Put(Thing("Tracing", () =>
        {
            // Lies on the plan and turns about its middle. The heel is the way in at the farm.
            Paint.Shaft(new Vector3(0, 0, -.004f), new Vector3(0, 0, .004f), .5f, .5f, new Color(Teal, 1f) * .55f, 20);
            Paint.At = new Transform3D(new Basis(Vector3.Back, Pi / 2f), Vector3.Zero);
            Signs.Draw(Paint, "boot", new Vector3(.0f, -.22f, .012f), .92f, Bone, Gold);
        }), at * Shift(-3.4f, 1.2f, 7.525f));
        var crank = new Handle { Name = "PlanCrank", Does = Lang.Key("Turn the drawing"), Near = 1.5f, When = () => HasPlan && _march == 0 && !Did(id) };
        crank.Turned += () => _plan = (_plan + 1) % 4;
        var spot = at * new Vector3(-2.1f, 0, 7.9f);
        Put(crank, new Transform3D(at.Basis, On(spot.X, spot.Z)));

        // The tracks on the banks.
        _prints = Put(Thing("FieldPrints", () =>
        {
            void Print(Vector3 p, float size, float yaw) { var before = Paint.At; Paint.At = before * new Transform3D(new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, -Pi / 2f), p); Signs.Draw(Paint, "hoof", Vector3.Zero, size, Tar, Tar, false, .012f); Paint.At = before; }
            for (int i = 0; i < 3; i++) Print(new Vector3(-.5f + .1f * (i % 2), Bank + .015f, 5.2f - i * .95f), .34f, 0f);
            Print(new Vector3(-.45f, Bank + .015f, .75f), .34f, 0f);
            for (int i = 0; i < 4; i++) Print(new Vector3(.4f + i * .72f, Bank + .015f, -.15f + .1f * (i % 2)), .34f, -1.5f);
            for (int i = 0; i < 4; i++) Print(new Vector3(1f + .05f * (i % 2), Bank + .015f, 5.3f - i * .42f), .19f, 0f);
            for (int i = 0; i < 4; i++) Print(new Vector3(1.25f + i * .38f, Bank + .015f, 3.7f + .07f * (i % 2)), .19f, -1.4f);
            for (int i = 0; i < 4; i++) Print(new Vector3(2.5f - i * .4f, Bank + .015f, .75f - i * .3f), .19f, .7f);
        }, 80f), at);
        // The dry way, which shows itself when the drawing lies right.
        _lane = Put(Thing("DryWay", () => { for (int i = 0; i < 7; i++) foreach (float x in new[] { -4.1f, 4.1f }) Paint.Shaft(new Vector3(x, Bank, 5.2f - i * 1.68f), new Vector3(x, Bank + .5f, 5.2f - i * 1.68f), .05f, .04f, i % 2 == 0 ? Red : Bone, 6); }, 120f), at);
        // The plank and the staff, and where they can go.
        _planks = Put(new Swapper
        {
            Name = "Planks", Holds = new[] { -1, -1, -1, 0 }, Near = 1.5f, Raise = .3f, When = () => HasDeer && _march == 0 && !Did(id), Sound = "stone_knock",
            Things = new[] { Thing("FieldPlank", () => { Paint.Block(new Vector3(0, 0, 0), new Vector3(.8f, .08f, 2.7f), Plank, rough: .008f); foreach (float z in new[] { -1f, 1f }) Paint.Block(new Vector3(0, .075f, z), new Vector3(.76f, .04f, .12f), Pine, rough: .004f); Paint.Ring(new Vector3(0, .085f, -1.2f), .1f, .04f, Bronze, 12); }, 160f) },
            Places = Fords.Select(x => Shift(x, Bank, 1.95f)).Append(Turn(4f, Bank, 6.6f, Pi / 2f)).ToArray(), Reach = new Vector3(0, 0, 1.75f),
            TakeIt = Lang.Key("Take the plank"), PutIt = Lang.Key("Lay the plank here"), BackIt = Lang.Key("Lay it down again"),
        }, at);
        _staffs = Put(new Swapper
        {
            Name = "Staffs", Holds = new[] { -1, -1, -1, 0 }, Near = 1.1f, Raise = .3f, When = () => HasDeer && _march == 0 && !Did(id) && _planks.Held < 0, Sound = "stone_lock",
            Things = new[] { Thing("FieldStaff", () => { Paint.Shaft(Up(-.2f), Up(1.35f), .035f, .03f, Pine, 7); for (int i = 0; i < 5; i++) { float a = -.4f + i * .7f, b = a + .7f; Paint.Shaft(new Vector3(.13f + Cos(Pi - a) * .13f, 1.35f + Sin(a) * .13f, 0), new Vector3(.13f + Cos(Pi - b) * .13f, 1.35f + Sin(b) * .13f, 0), .032f, .03f, Pine, 6); } Paint.Shaft(Up(.9f), Up(1.05f), .042f, .042f, Red, 7); }, 120f) },
            Places = Fords.Select(x => Shift(x, Bank + .02f, .35f)).Append(Shift(2.3f, Bank, 6.4f)).ToArray(), Reach = new Vector3(0, 0, .55f),
            TakeIt = Lang.Key("Take the staff"), PutIt = Lang.Key("Put the staff in here"), BackIt = Lang.Key("Put it back"),
        }, at);
        _smallOne = Put(new Node3D { Name = "FarmCalf" }, at);
        _smallOne.AddChild(Thing("Calf", () => WhereTheDeerWent.WoodenDeer(Paint, .55f), 200f));
        _bigOne = Put(new Node3D { Name = "FarmDoe" }, at);
        _bigOne.AddChild(Thing("Doe", () => WhereTheDeerWent.WoodenDeer(Paint, .98f), 200f));
        foreach (var (name, x, small) in new[] { ("CalfFirst", 1.15f, true), ("DoeFirst", -1.05f, false) })
        {
            bool first = small;
            var lever = LeverAt(name, at * Shift(x, 0, 6.7f), small ? Lang.Key("Send the calf first") : Lang.Key("Send the doe first"), () => March(first), () => HasPlan && HasDeer && _march == 0 && !Did(id));
            lever.Near = 1.25f;
        }
        Put(new Knob { Name = "FarmLook", Late = true, Star = null, Near = 1.9f, Does = Lang.Key("Look at it"), Done = () => Tell(!HasPlan ? NoTracing : !HasDeer ? NoWalkers : FarmLook) }, at * Shift(-3.4f, 0, 8.6f));
        Put(new Knob { Name = "TracksLook", Late = true, Star = null, Near = 2.1f, Does = Lang.Key("Look at it"), When = () => HasDeer, Done = () => Tell(TracksLook) }, at * Shift(0, .2f, 4.6f));
        // The board that comes loose in the farm: who sat beside whom.
        _relief = Put(Thing("SeatBoard", () =>
        {
            Paint.Block(new Vector3(0, 0, -.05f), new Vector3(1.5f, .85f, .06f), Pine, rough: .004f);
            Paint.Beam(new Vector3(-.6f, .2f, .0f), new Vector3(.6f, .2f, .0f), .07f, .03f, Tar, Vector3.Up);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * .5f, .2f, .0f), new Vector3(s * .5f, .06f, .0f), .05f, .03f, Tar, Vector3.Right);
            Signs.Draw(Paint, "hoof", new Vector3(-.28f, .48f, .0f), .42f, Bronze, Bronze);
            Signs.Draw(Paint, "keel", new Vector3(.28f, .46f, .0f), .42f, Teal, Red);
        }, 120f), at * new Transform3D(new Basis(Vector3.Right, -.12f), new Vector3(-2.6f, .5f, -5.9f)));
        Paint.At = at * Shift(-2.6f, 0, -6f);
        foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .6f, -.3f, 0), new Vector3(s * .6f, 1.5f, 0), .05f, .045f, Tar, 6);
        Flush("SeatPosts", 90f);
        var post = at * new Vector3(-5.2f, 0, 6.6f);
        Post(id, post.X, post.Z, 16f, "table");
        if (done) (_plan, _calfWay, _doeWay, _swing_) = (0, 1f, 1f, 1f);
        if (done) (_planks.Holds[RightFord], _planks.Holds[3], _staffs.Holds[RightFord], _staffs.Holds[3]) = (0, -1, 0, -1);
        OutfitFarm();
        PoseFarm(1f);
    }

    private void OutfitFarm()
    {
        if (_tracing == null) return;
        _tracing.Visible = HasPlan;
        foreach (var node in new Node3D[] { _prints, _planks, _staffs, _smallOne, _bigOne }) node.Visible = HasDeer;
        _relief.Visible = Did("trail_j2");
    }

    private bool PlanFits => _plan == 0;

    /// <summary>How far they come. 0: into the mud. 1: the calf to the first ditch. 2: the calf over, the doe to the second. 3: both. 4: the doe alone.</summary>
    private void March(bool calfFirst)
    {
        bool plank = _planks.Holds[RightFord] == 0, staff = _staffs.Holds[RightFord] == 0;
        _march = calfFirst ? 1 : 2;
        _end = !PlanFits ? 0 : !calfFirst ? 4 : !plank ? 1 : !staff ? 2 : 3;
        Sfx.Play("wheel_spin", _bigOne.GlobalPosition, -6f, .9f);
    }

    private static Vector3 OnWay(Vector3[] way, float t)
    {
        t = Clamp(t, 0f, 1f) * (way.Length - 1);
        int i = Min(way.Length - 2, (int)t);
        return way[i].Lerp(way[i + 1], t - i);
    }

    private void Place(Node3D deer, Vector3[] way, float t)
    {
        var here = OnWay(way, t);
        var run = (OnWay(way, t + .03f) - OnWay(way, t - .03f)) with { Y = 0f };
        // It looks along -X as it was carved.
        float yaw = Atan2(run.Z, -run.X);
        deer.Transform = _field * new Transform3D(new Basis(Vector3.Up, yaw), here + Up(.02f * Abs(Sin(t * 60f))));
    }

    private void PoseFarm(float ease)
    {
        _tracing.Basis = _field.Basis * new Basis(Vector3.Back, LerpAngle((_field.Basis.Inverse() * _tracing.Basis).GetEuler().Z, _plan * Pi / 2f, ease));
        _lane.Visible = HasPlan && PlanFits;
        Place(_smallOne, CalfWay, _calfWay);
        Place(_bigOne, DoeWay, _doeWay);
        _planks.Frozen = _swing_ > 0f;
        if (_swing_ <= 0f) return;
        // The plank turns about the staff, half around, from the first ditch to the second.
        var pivot = new Vector3(Fords[RightFord], Bank + .04f * Sin(_swing_ * Pi) * 6f, .35f);
        float a = SmoothStep(0f, 1f, _swing_) * Pi;
        _planks.Things[0].Transform = new Transform3D(new Basis(Vector3.Up, a), pivot + new Basis(Vector3.Up, a) * new Vector3(0, 0, 1.6f));
    }

    private void TickFarm(float dt)
    {
        if (!Close(_field.Origin, 60f))
        {
            if (_march != 0 && !Did("trail_j2")) (_march, _calfWay, _doeWay, _swing_) = (0, 0f, 0f, 0f);
            return;
        }
        float ease = 1f - Exp(-8f * dt);
        const float calfSpeed = .17f, doeSpeed = .2f;
        switch (_march)
        {
            case 1:
                float calfGoal = _end switch { 0 => .1f, 1 => .27f, _ => 1f };
                _calfWay = MoveToward(_calfWay, calfGoal, dt * calfSpeed);
                if (_end >= 2)
                {
                    if (_end == 3 && _calfWay > .55f) _swing_ = MoveToward(_swing_, 1f, dt / 1.8f);
                    // The doe comes after it, as far as she can.
                    if (_calfWay > .4f) _doeWay = MoveToward(_doeWay, _end == 3 ? _swing_ >= 1f ? 1f : .55f : .55f, dt * doeSpeed);
                }
                if (_calfWay < calfGoal || _end == 3 && _doeWay < 1f || _end == 2 && _doeWay < .55f) break;
                if (_end == 3)
                {
                    _march = 0;
                    Solve("trail_j2", _bigOne.GlobalPosition + Up(1.6f), BothOver);
                    OutfitFarm();
                    break;
                }
                Halt(_end switch { 0 => InTheMud, 1 => CalfStuck, _ => PlankStays });
                break;
            case 2:
                float doeGoal = _end == 0 ? .1f : .55f;
                _doeWay = MoveToward(_doeWay, doeGoal, dt * doeSpeed);
                if (_doeWay == doeGoal) Halt(_end == 0 ? InTheMud : DoeFirst);
                break;
            case 3:
                if ((_hold -= dt) > 0f) break;
                _calfWay = MoveToward(_calfWay, 0f, dt * .4f);
                _doeWay = MoveToward(_doeWay, 0f, dt * .4f);
                if (_calfWay == 0f && _doeWay == 0f) _march = 0;
                break;
        }
        PoseFarm(ease);
    }

    private void Halt(string words)
    {
        (_march, _hold) = (3, 1.3f);
        Sfx.Play("deer_call", _smallOne.GlobalPosition, -5f, 1.5f);
        Tell(words);
    }
}
