using System;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Weights;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island.Trails;

/// <summary>How the cart got over the hill, and what it weighed at the toll house.</summary>
public partial class BreadForTheRoad
{
    // [texts]
    private const string CartLook = "Two carts on one rope. The mark on the wheel lets it turn by one tooth, and no more. A jug stands in the lower cart.";
    private const string CatchHeld = "The catch at the upper cart does not let go. Four studs are set into it.";
    private const string TooFast = "Up it goes, much too fast, and the jug flies into the net. The wheel should turn by one tooth only.";
    private const string Balanced = "The carts tremble and stay where they are.";
    private const string Shoe = "The upper cart has pushed a box open. In it lies the shoe of a brake, hardly worn.";
    private const string TollLook = "Seven studs at the way in, four at the way out. On the wall there is a drawing: a cart, and beside it three pairs of feet that walk away.";
    private const string Kerb = "The cart bumps against the kerb and rolls back. A ramp is missing here, and there is flour on the kerb.";
    private const string OneBoot = "The board has three marks for boots. Only one of them goes down under you.";
    private const string NoShoe = "The brake squeals along the wheel and does not hold. Its shoe is gone.";
    private const string Missed = "The brake bites, but the wheel has rolled on. It has to stand in the hollow.";
    private const string Paid = "The toll is paid. The house lets go of an iron drum, and it runs off along the wire, over the road and under the cliffs.";
    // [/texts]

    /// <summary>As many golden studs as it weighs, in rows of four, on something that faces +Z.</summary>
    private void Studs(int count, Vector3 at, float gap = .13f)
    {
        int rows = (count + 3) / 4;
        for (int i = 0; i < count; i++)
        {
            int row = i / 4, here = Min(4, count - row * 4);
            var p = at + new Vector3((i % 4 - (here - 1) / 2f) * gap, ((rows - 1) / 2f - row) * gap, 0);
            Paint.Shaft(p, p + Vector3.Back * .03f, .045f, .028f, Gold, 8);
        }
    }

    /// <summary>A flat cart with a low rim, painted around the middle of its floor.</summary>
    private Deck CartDeck(string name, Vector2 half, Color side, Transform3D at, Action more = null)
    {
        var deck = new Deck { Name = name, Half = half };
        deck.AddChild(Thing(name + "Look", () =>
        {
            int n = RoundToInt(half.Y * 2f / .3f);
            for (int i = 0; i < n; i++) Paint.Block(new Vector3(0, -.09f, -half.Y + (i + .5f) * half.Y * 2f / n), new Vector3(half.X * 2f, .09f, half.Y * 2f / n - .02f), Plank * Paint.Range(.85f, 1.1f), rough: .003f);
            foreach (int s in new[] { -1, 1 })
            {
                Paint.Beam(new Vector3(-half.X, -.1f, s * half.Y), new Vector3(half.X, -.1f, s * half.Y), .07f, .17f, side);
                Paint.Beam(new Vector3(s * half.X, -.1f, -half.Y), new Vector3(s * half.X, -.1f, half.Y), .07f, .17f, side);
            }
            more?.Invoke();
        }, 160f));
        // Its parent is a frame, so that it can be moved along local axes.
        var frame = Put(new Node3D { Name = name + "Frame" }, at);
        frame.AddChild(deck);
        return deck;
    }

    private void Wheels(float x, float z, float r, float low, bool alongX)
    {
        foreach (int i in new[] { -1, 1 })
            foreach (int s in new[] { -1, 1 })
            {
                var hub = alongX ? new Vector3(i * x, low, s * z) : new Vector3(s * x, low, i * z);
                var axis = alongX ? Vector3.Back : Vector3.Right;
                Paint.Ring3(hub, axis, r, .035f, Iron, 14);
                Paint.Shaft(hub - axis * .06f, hub + axis * .06f, .06f, .06f, Bronze, 7);
                for (int k = 0; k < 3; k++)
                {
                    float a = k * Pi / 3f;
                    var d = alongX ? new Vector3(Cos(a), Sin(a), 0) : new Vector3(0, Sin(a), Cos(a));
                    Paint.Shaft(hub - d * r, hub + d * r, .02f, .02f, Tar, 4);
                }
            }
    }

    // ---- A5: two carts on one rope ------------------------------------------------------------------------------
    private Transform3D _bank;
    private Deck _down, _up;
    private Node3D _sheave, _jug, _catch, _lid;
    private Cord[] _ropes;
    private float _way, _speed, _jugFly = -1f, _hold;
    private int _run;                       // 0 still, 1 the right way, 2 too fast, 3 back again
    private const float Lane = 1.05f, Long = 10.6f, Low = .62f, High = 4.05f;

    private void ClimbingCart()
    {
        const string id = "trail_a5";
        // +X goes up the bank to the west, +Z looks to the camp in the north.
        var at = _bank = Facing(345.6f, 701f, 180f);
        Vector3 Way(float t) => new(Long * t, Lerp(Low, High, t), 0);
        float Ground(float x, float z) { var p = at * new Vector3(x, 0, z); return On(p.X, p.Z).Y - at.Origin.Y; }
        Paint.At = at;
        Paint.Firm = true;
        for (int i = 0; i <= 8; i++)
        {
            // Trestles under the four rails.
            var p = Way(i / 8f);
            foreach (int s in new[] { -1, 1 })
            {
                float foot = Ground(p.X, s * Lane) - .4f;
                foreach (int e in new[] { -1, 1 }) Paint.Shaft(new Vector3(p.X, foot, s * Lane + e * .45f), new Vector3(p.X, p.Y - .36f, s * Lane + e * .45f), .08f, .07f, Tar, 6);
                Paint.Beam(new Vector3(p.X, p.Y - .4f, s * Lane - .62f), new Vector3(p.X, p.Y - .4f, s * Lane + .62f), .14f, .12f, Pine);
            }
        }
        foreach (int s in new[] { -1, 1 })
            foreach (int e in new[] { -1, 1 })
                Paint.Beam(Way(-.07f) + new Vector3(0, -.31f, s * Lane + e * .45f), Way(1.07f) + new Vector3(0, -.31f, s * Lane + e * .45f), .09f, .08f, Iron);
        // The landing at the top, and steps up to it from the way.
        for (int i = 0; i < 9; i++) Paint.Block(new Vector3(11.78f + i * .32f, High - .16f, 0), new Vector3(.31f, .13f, 4.3f), Plank * Paint.Range(.85f, 1.1f), rough: .004f);
        foreach (float x in new[] { 11.8f, 14.2f })
            foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(x, Ground(x, s * 1.9f) - .4f, s * 1.9f), new Vector3(x, High - .16f, s * 1.9f), .12f, .1f, Tar, 7);
        Steps_(at * new Transform3D(Basis.Identity, new Vector3(13.1f, High - .03f, 2.15f)), 1.7f);
        // The wheel at the top lies flat between two posts.
        Paint.At = at;
        Paint.Firm = true;
        Paint.Shaft(new Vector3(12.05f, High - .3f, 0), new Vector3(12.05f, High + .62f, 0), .16f, .13f, Tar, 9);
        // The catch beside the upper cart. Four studs: it wants to feel that much.
        Paint.Block(new Vector3(11.45f, High - .2f, Lane + .98f), new Vector3(.22f, .95f, .5f), Iron, rough: .006f);
        Paint.Firm = false;
        Paint.At = at * new Transform3D(Basis.Identity, new Vector3(11.45f, High + .42f, Lane + 1.235f));
        Studs(4, Vector3.Zero, .1f);
        Paint.At = at * new Transform3D(new Basis(Vector3.Up, Pi / 2f), new Vector3(11.57f, High + .42f, Lane + .98f));
        Studs(4, Vector3.Zero, .1f);
        // A net beside the lower half.
        Paint.At = at;
        foreach (float x in new[] { 3.4f, 5.8f }) Paint.Shaft(new Vector3(x, Ground(x, -3.2f) - .3f, -3.3f), new Vector3(x, Way(.45f).Y + .9f, -3.3f), .07f, .06f, Tar, 6);
        for (int i = 0; i <= 8; i++)
        {
            float x = 3.4f + i * .3f, y = Way(.45f).Y;
            Paint.Shaft(new Vector3(x, y + .85f, -3.3f), new Vector3(x, y - .75f, -2.4f), .014f, .014f, Rope, 4);
            if (i < 6) Paint.Shaft(new Vector3(3.4f, y + .85f - .3f * i, -3.3f + .17f * i), new Vector3(5.8f, y + .85f - .3f * i, -3.3f + .17f * i), .014f, .014f, Rope, 4);
        }
        Flush("CartBank", 260f, false, "wood");

        var box = at * new Vector3(13.9f, High, -Lane);
        Paint.At = new Transform3D(at.Basis, box);
        Paint.Firm = true;
        Paint.Block(Vector3.Zero, new Vector3(.8f, .5f, .9f), Pine, rough: .006f);
        Paint.Firm = false;
        foreach (float z in new[] { -.3f, .3f }) Paint.Block(new Vector3(0, -.01f, z), new Vector3(.84f, .53f, .08f), Iron, rough: .003f);
        // The brake shoe shows when the lid is open.
        Paint.Block(new Vector3(0, .5f, 0), new Vector3(.62f, .02f, .7f), Tar, rough: .002f);
        for (int i = 0; i < 6; i++)
        {
            float a = .5f + i * .36f, b = a + .36f;
            Paint.Beam(new Vector3(Cos(a) * .24f, .55f, Sin(a) * .24f - .12f), new Vector3(Cos(b) * .24f, .55f, Sin(b) * .24f - .12f), .1f, .08f, Iron);
        }
        Flush("ShoeBox", 90f);
        _lid = Put(new Node3D { Name = "ShoeLid" }, new Transform3D(at.Basis, box + at.Basis * new Vector3(.4f, .52f, 0)));
        _lid.AddChild(Thing("Lid", () =>
        {
            Paint.Block(new Vector3(-.4f, .02f, 0), new Vector3(.84f, .07f, .94f), Plank, rough: .004f);
            foreach (float z in new[] { -.3f, .3f }) Paint.Block(new Vector3(-.4f, .03f, z), new Vector3(.86f, .08f, .09f), Iron, rough: .003f);
        }));

        _down = CartDeck("UpperCart", new Vector2(.85f, .72f), Red, at, () => Wheels(.55f, .5f, .17f, -.18f, true));
        _up = CartDeck("LowerCart", new Vector2(.85f, .72f), Blue, at, () => Wheels(.55f, .5f, .17f, -.18f, true));
        _up.Built = 1;
        _jug = Thing("Jug", () =>
        {
            float[] high = { 0f, .1f, .27f, .42f, .5f, .58f }, wide = { .13f, .19f, .23f, .17f, .1f, .13f };
            for (int i = 0; i < 5; i++) Paint.Shaft(Up(high[i]), Up(high[i + 1]), wide[i], wide[i + 1], Clay * (i == 2 ? 1.1f : .9f), 11);
            for (int s = 0; s < 4; s++) { var d = Radial(s * Pi / 2f); Paint.Shaft(d * .22f + Up(.27f), d * .255f + Up(.27f), .04f, .024f, Gold, 8); }
        });
        _up.AddChild(_jug);
        _jug.Position = JugPlace;
        _ropes = new[] { Put(new Cord(Rope), at), Put(new Cord(Rope), at) };
        _sheave = Put(new Node3D { Name = "Sheave" }, at * Shift(12.05f, High + .56f, 0));
        _sheave.AddChild(Thing("Wheel", () =>
        {
            Paint.Ring3(Vector3.Zero, Vector3.Up, Lane, .07f, Iron, 30);
            for (int i = 0; i < 3; i++) Paint.Beam(Radial(i * Pi / 3f) * -Lane, Radial(i * Pi / 3f) * Lane, .09f, .07f, Pine);
            for (int i = 0; i < 24; i++) Paint.Block(Radial(i * Tau / 24f) * (Lane + .08f) - Up(.05f), new Vector3(.1f, .1f, .1f), Iron, -i * Tau / 24f, rough: .002f);
            // The chalk mark: one tooth wide.
            Paint.Block(Radial(.13f) * (Lane - .02f) + Up(.06f), new Vector3(.2f, .02f, .3f), Chalk, -.13f, rough: .002f);
            Paint.Shaft(Up(-.12f), Up(.14f), .17f, .14f, Bronze, 10);
        }, 160f));
        if (Did(id))
        {
            _way = 1f;
            _lid.Rotation = at.Basis.GetEuler() + new Vector3(0, 0, -1.9f);
            foreach (var (x, y, z, kind) in new[] { (0f, Low, Lane, Weights.Load.Iron), (Long, High, -Lane + .28f, Weights.Load.Stone) })
                Put(new Cargo { Kind = kind, Fixed = true }, at * Shift(x, y + .02f, z));
        }
        else
            foreach (var (x, z, kind) in new[] { (-1.6f, 2.9f, Weights.Load.Iron), (-.3f, 3.3f, Weights.Load.Stone) })
            {
                var p = at * new Vector3(x, 0, z);
                Load(kind, On(p.X, p.Z) + Up(.06f), at * new Vector3(6f, 0, 0), 15f);
            }
        PlaceCarts();
        LeverAt("CartLeverTop", at * Shift(13.2f, High, -1.7f) * new Transform3D(new Basis(Vector3.Up, Pi), Vector3.Zero), Lang.Key("Let the carts go"), LetGo, () => _run == 0 && !Did(id));
        var low = at * new Vector3(-1.5f, 0, .2f);
        LeverAt("CartLeverLow", new Transform3D(at.Basis * new Basis(Vector3.Up, -Pi / 2f), On(low.X, low.Z)), Lang.Key("Let the carts go"), LetGo, () => _run == 0 && !Did(id));
        var look = at * new Vector3(1.3f, 0, 2.6f);
        Look("CartLook", new Transform3D(Basis.Identity, On(look.X, look.Z)), CartLook);
        var post = at * new Vector3(-2.6f, 0, 2.2f);
        Post(id, post.X, post.Z, 200f, "toll");
        Gift(id, "honey", at * new Vector3(12.4f, High + .02f, 1.6f));
    }

    private static readonly Vector3 JugPlace = new(-.52f, 0f, -.4f);

    private void LetGo()
    {
        int top = _down.Load, low = _up.Load;
        if (top < 4)
        {
            Sfx.Play("clang", _down.GlobalPosition, -8f, .8f);
            Tell(CatchHeld);
            return;
        }
        if (top - low < 1)
        {
            Sfx.Play("rope_brake", _sheave.GlobalPosition, -6f, .8f);
            Tell(Balanced);
            return;
        }
        (_run, _speed) = (top - low == 1 ? 1 : 2, 0f);
        Sfx.Play("wheel_spin", _sheave.GlobalPosition, -3f, _run == 1 ? .8f : 1.3f);
    }

    private void PlaceCarts()
    {
        float t = _way;
        _down.MoveTo(new Vector3(Long * (1f - t), Lerp(High, Low, t), Lane));
        _up.MoveTo(new Vector3(Long * t, Lerp(Low, High, t), -Lane));
        for (int i = 0; i < 2; i++)
        {
            var cart = i == 0 ? _down : _up;
            _ropes[i].Span(cart.Position + new Vector3(.8f, .1f, 0), new Vector3(12.05f, High + .56f, i == 0 ? Lane : -Lane));
        }
        _sheave.Basis = _bank.Basis * new Basis(Vector3.Up, -t * Long / Lane);
    }

    private void TickCarts(float dt)
    {
        if (_run == 0 && !Close(_bank * new Vector3(5f, 1f, 0), 40f)) return;
        _down.Weigh(dt);
        _up.Weigh(dt);
        if (_jugFly >= 0f)
        {
            // In a high arc into the net.
            _jugFly += dt * 1.3f;
            var net = new Vector3(4.6f, Lerp(Low, High, .45f) + .1f, -2.95f);
            float t = Min(1f, _jugFly);
            _jug.GlobalPosition = _bank * (_jugFrom.Lerp(net, t) + Up(5f * t * (1f - t)));
            _jug.Rotation = new Vector3(t * 7f, 0, t * 4f);
        }
        if (_run == 0) return;
        if (_run == 3)
        {
            if ((_hold -= dt) > 0f) return;
            _way = MoveToward(_way, 0f, dt / 2.6f);
            PlaceCarts();
            if (_way > 0f) return;
            (_run, _jugFly) = (0, -1f);
            (_jug.Position, _jug.Rotation) = (JugPlace, Vector3.Zero);
            Fx.Dust(this, _jug.GlobalPosition, .4f);
            Sfx.Play("item_take", _jug.GlobalPosition, -10f, 1.2f);
            return;
        }
        float most = _run == 1 ? .24f : 1.15f;
        _speed = MoveToward(_speed, _way > .86f && _run == 1 ? .07f : most, dt * (_run == 1 ? .14f : 1.4f));
        _way = Min(1f, _way + _speed * dt);
        PlaceCarts();
        if (_run == 2 && _way > .42f && _jugFly < 0f)
        {
            _jugFrom = _bank.AffineInverse() * _jug.GlobalPosition;
            _jugFly = 0f;
            Sfx.Play("throw_whirl", _jug.GlobalPosition, -4f, 1.2f);
        }
        if (_way < 1f) return;
        if (_run == 2)
        {
            (_run, _hold) = (3, 1.1f);
            Sfx.Play("stone_stop", _up.GlobalPosition, 0f, 1f);
            Tell(TooFast);
            return;
        }
        _run = 0;
        Sfx.Play("stone_lock", _up.GlobalPosition, -2f, .9f);
        CreateTween().TweenProperty(_lid, "rotation:z", -1.9f, .5f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        Solve("trail_a5", _lid.GlobalPosition + Up(.4f), Shoe);
        Gift("trail_a5", "honey", _bank * new Vector3(12.4f, High + .02f, 1.6f));
        foreach (var node in GetTree().GetNodesInGroup(Cargo.Group))
            if (node is Cargo cargo && (cargo.On == _down || cargo.On == _up)) cargo.RemoveFromGroup(IUsable.Group);
    }

    private Vector3 _jugFrom;

    // ---- A6: the weighbridge at the toll house ---------------------------------------------------------------------
    private Transform3D _toll;
    private Deck _cart;
    private Node3D[] _bars, _marks;
    private Node3D _drum, _rampPlate, _spacerPlate, _shoePlate;
    private Lever _brake;
    private Vector3[] _wire;
    private float _along = Start, _tollWait, _swing, _drumWay = -1f, _pinch;
    private int _stage;                     // 0 at the start, 1 to the first bar, 2 to the second, 3 in the hollow, 4 paid, 5 being wound back
    private bool _oneBoot;
    private const float Start = -7.6f, First = -2.6f, Second = 2.2f, Hollow = 6.6f, Floor_ = .46f;

    private int TollLoad => _cart.Load - (_cart.Boarded && !Any("trail_a3", "trail_a4") ? 2 : 0);
    private bool Ramped => Did("trail_a2");

    private void LastToll()
    {
        const string id = "trail_a6";
        // The frame of the ruin. The track runs beside it, away from the road, towards the cliffs.
        var house = new Transform3D(new Basis(Vector3.Up, DegToRad(-32f)), Land.Landmark("Toll house"));
        var at = _toll = house * Shift(7.4f, 0, 0);
        Paint.At = at;
        // A bed of stone with two rails.
        Paint.Firm = true;
        for (int i = 0; i < 12; i++) Paint.Block(new Vector3(0, -.5f, -8.6f + i * 1.6f), new Vector3(2.1f, .56f, 1.59f), (i % 3 == 1 ? Slate : Grey) * Paint.Range(.8f, .98f), rough: .012f);
        // The kerb at which a cart without a ramp has to stop.
        Paint.Block(new Vector3(0, -.2f, -6.2f), new Vector3(1.9f, .42f, .24f), Slate, rough: .012f);
        // The walk beside it, as high as the floor of the cart.
        for (int i = 0; i < 28; i++) Paint.Block(new Vector3(1.72f, Floor_ - .13f, -8.35f + i * .62f), new Vector3(1.5f, .13f, .6f), Plank * Paint.Range(.84f, 1.1f), rough: .004f);
        for (int i = 0; i < 6; i++) foreach (float x in new[] { 1.15f, 2.3f }) Paint.Block(new Vector3(x, -.4f, -8.1f + i * 3.3f), new Vector3(.2f, .75f, .2f), Tar, rough: .006f);
        Steps_(at * new Transform3D(new Basis(Vector3.Up, Pi / 2f), new Vector3(2.47f, Floor_, -7.4f)), 1.8f);
        Steps_(at * new Transform3D(new Basis(Vector3.Up, Pi / 2f), new Vector3(2.47f, Floor_, 7.6f)), 1.8f);
        Paint.At = at;
        Paint.Firm = false;
        foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * .5f, .1f, -6f), new Vector3(s * .5f, .1f, 9.6f), .09f, .09f, Iron);
        // The hollow in which the wheels come to rest, between two marks of chalk.
        foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(0, .062f, Hollow + s * .85f), new Vector3(1.9f, .012f, .1f), Chalk, rough: .002f);
        Paint.Firm = true;
        Paint.Block(new Vector3(0, -.2f, 9.8f), new Vector3(1.7f, 1f, .4f), Tar, rough: .01f);
        // The roof over the scales.
        foreach (float z in new[] { -3f, 3f }) foreach (float x in new[] { -1.35f, 2.75f }) Paint.Shaft(new Vector3(x, -.4f, z), new Vector3(x, 3.5f, z), .13f, .11f, Tar, 8);
        foreach (float z in new[] { -3f, 0f, 3f })
        {
            Paint.Beam(new Vector3(-1.7f, 3.45f, z), new Vector3(3.1f, 3.45f, z), .16f, .2f, Pine);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(.7f + s * 2.6f, 3.4f, z), new Vector3(.7f, 4.75f, z), .14f, .16f, Pine);
        }
        foreach (int s in new[] { -1, 1 })
            for (int row = 0; row < 5; row++)
                for (int i = 0; i < 11; i++)
                {
                    if ((row * 7 + i * 3 + s) % 17 == 0) continue;
                    float t = row / 5f, u = (row + 1.15f) / 5f;
                    Vector3 P(float k) => new(.7f + s * 2.75f * (1f - k), Lerp(3.42f, 4.9f, k) + .08f, -3.5f + i * .7f);
                    Paint.Beam(P(t), P(u), .68f, .07f, Paint("9c4932") * Paint.Range(.78f, 1.1f), Vector3.Back);
                }
        Paint.Firm = false;
        // What each of the bars wants, on a board above it.
        foreach (var (z, want) in new[] { (First + 1.55f, 7), (Second + 1.55f, 4) })
        {
            Paint.At = at * new Transform3D(new Basis(Vector3.Up, Pi), new Vector3(0, 2.62f, z - .07f));
            Paint.Block(new Vector3(0, -.32f, -.05f), new Vector3(.95f, .64f, .06f), Pine, rough: .004f);
            Studs(want, Vector3.Zero, .19f);
            Paint.At = at;
            foreach (int s in new[] { -1, 1 }) Paint.Shaft(new Vector3(s * .4f, 2.9f, z), new Vector3(s * .4f, 3.5f, z), .02f, .02f, Rope, 4);
        }
        // A drawing on the last post: they came with three pairs of feet, and those feet went away beside the cart.
        Paint.At = at * new Transform3D(new Basis(Vector3.Up, Pi / 2f), new Vector3(-1.2f, 1.9f, 0));
        Paint.Block(new Vector3(0, -.55f, -.06f), new Vector3(1.9f, 1.1f, .06f), Lime, rough: .004f);
        Signs.Draw(Paint, "cart", new Vector3(-.5f, .02f, .0f), .75f, Paint("4b3a2f"), Red);
        for (int i = 0; i < 3; i++)
            for (int k = 0; k < 2; k++) Paint.Block(new Vector3(.18f + i * .26f + k * .1f, -.3f + i * .12f + k * .06f, 0), new Vector3(i == 2 ? .05f : .07f, i == 2 ? .1f : .16f, .02f), Paint("4b3a2f"), rough: .001f);
        Paint.At = at;
        foreach (float z in new[] { -.7f, .7f }) Paint.Shaft(new Vector3(-1.3f, 1.2f, z), new Vector3(-1.3f, 3.4f, z), .05f, .05f, Tar, 6);
        // The gallows at the end, where the drum hangs until the toll is paid.
        Paint.Firm = true;
        Paint.Shaft(new Vector3(-1.5f, -.4f, 8.4f), new Vector3(-1.5f, 4.5f, 8.4f), .15f, .12f, Tar, 8);
        Paint.Beam(new Vector3(-1.7f, 4.4f, 8.4f), new Vector3(1.1f, 4.4f, 8.4f), .16f, .18f, Tar);
        Paint.Firm = false;
        Paint.Beam(new Vector3(-1.5f, 3.4f, 8.4f), new Vector3(-.4f, 4.35f, 8.4f), .1f, .12f, Tar);
        Flush("Weighbridge", 300f, false, "wood");

        // The wire to the cliffs, from post to post.
        var end = LongWayHome.DrumPlace(Land);
        var from = at * new Vector3(0, 4.15f, 8.4f);
        const int spans = 6;
        _wire = new Vector3[spans + 1];
        _wire[0] = from;
        _wire[spans] = end + Up(3.6f);
        for (int i = 1; i < spans; i++)
        {
            var p = from.Lerp(end, i / (float)spans);
            _wire[i] = On(p.X, p.Z) + Up(4.4f);
            Paint.Firm = true;
            Paint.Shaft(On(p.X, p.Z) - Up(.5f), _wire[i] + Up(.25f), .13f, .1f, Tar, 8);
            Paint.Firm = false;
            var side = (end - from).Cross(Vector3.Up).Normalized();
            Paint.Beam(_wire[i] + Up(.12f), _wire[i] + Up(.12f) + side * .75f, .1f, .1f, Tar);
            Paint.Beam(_wire[i] - Up(.5f), _wire[i] + Up(.08f) + side * .55f, .06f, .07f, Tar);
        }
        for (int i = 0; i < spans; i++)
            for (int k = 0; k < 6; k++) Paint.Shaft(OnWire((i + k / 6f) / spans), OnWire((i + (k + 1) / 6f) / spans), .022f, .022f, Paint("2f343d"), 4);
        Flush("DrumWire", 300f);

        _bars = new Node3D[2];
        for (int i = 0; i < 2; i++)
        {
            _bars[i] = Put(new Node3D { Name = $"Bar{i + 1}" }, at * Shift(-1.15f, .95f, (i == 0 ? First : Second) + 1.55f));
            _bars[i].AddChild(Thing("Bar", () =>
            {
                for (int k = 0; k < 5; k++) Paint.Beam(new Vector3(k * .42f, 0, 0), new Vector3((k + 1) * .42f, 0, 0), .1f, .12f, k % 2 == 0 ? Red : Chalk);
                Paint.Shaft(new Vector3(-.35f, -.12f, 0), new Vector3(-.35f, .16f, 0), .2f, .16f, Iron, 8);
                Paint.Shaft(new Vector3(0, 0, -.12f), new Vector3(0, 0, .12f), .09f, .09f, Bronze, 8);
            }, 160f));
        }
        _cart = CartDeck("TollCart", new Vector2(.86f, 1.05f), Red, at, () =>
        {
            Wheels(.55f, .62f, .2f, -.19f, false);
            // A box at the front for the iron.
            Paint.Beam(new Vector3(-.8f, .1f, .12f), new Vector3(.8f, .1f, .12f), .05f, .08f, Tar);
        });
        _marks = new Node3D[3];
        for (int i = 0; i < 3; i++)
        {
            _marks[i] = Thing("BootMark", () =>
            {
                float k = i == 2 ? .72f : 1f;
                Paint.Block(new Vector3(0, -.03f, 0), new Vector3(.36f, .05f, .44f), Bronze * .8f, rough: .002f);
                foreach (int s in new[] { -1, 1 }) Paint.Block(new Vector3(s * .08f, .02f, 0), new Vector3(.1f, .012f, .28f) * k, Tar, s * .08f, rough: .001f);
            });
            _cart.AddChild(_marks[i]);
        }
        _spacerPlate = Thing("SpacerPlate", () => Paint.Block(new Vector3(0, -.005f, -.82f), new Vector3(1.5f, .02f, .12f), Gold, rough: .001f));
        _cart.AddChild(_spacerPlate);
        _rampPlate = Put(Thing("RampPlate", () =>
        {
            Paint.Beam(new Vector3(0, .06f, -.95f), new Vector3(0, .24f, 0), 1.3f, .07f, Plank, Vector3.Right);
            foreach (int s in new[] { -1, 1 }) Paint.Beam(new Vector3(s * .5f, .1f, -.95f), new Vector3(s * .5f, .28f, 0), .1f, .03f, Paint("2a2521"), Vector3.Right);
        }), at * Shift(0, 0, -6.3f));
        _drum = Put(Thing("Drum", IronDrum, 300f), new Transform3D(at.Basis, from));
        if (!Did(id)) Load(Weights.Load.Iron, at * new Vector3(3.5f, .08f, -8.9f), at.Origin, 16f);
        Put(new Lever { Name = "CartRelease", Does = "", Says = () => _stage == 0 ? Lang.Key("Let the cart go") : Lang.Key("Wind the cart back"), Done = Release, When = () => _stage is not 4 and not 5 }, at * Turn(2.1f, Floor_, -8.3f, -Pi / 2f));
        _brake = LeverAt("CartBrake", at * Turn(2.1f, Floor_, 6.2f, -Pi / 2f), Lang.Key("Pull the brake"), Brake, () => _stage == 3);
        _shoePlate = Thing("BrakeShoe", () => Paint.Block(new Vector3(-.36f, .1f, 0), new Vector3(.16f, .3f, .24f), Bronze, rough: .003f));
        _brake.AddChild(_shoePlate);
        Look("TollLook", at * Shift(.95f, Floor_, 0), TollLook);
        var post = at * new Vector3(4.4f, 0, -7.2f);
        Post(id, post.X, post.Z, 70f, "drum");
        if (Did(id))
        {
            (_stage, _along) = (4, Hollow);
            Put(new Cargo { Kind = Weights.Load.Iron, Fixed = true }, at * Shift(-.35f, Floor_ + .02f, Hollow + .6f));
            _drum.GlobalPosition = Vector3.Zero;
            _drum.Visible = false;
        }
        Outfit();
        PlaceCart(1f);
    }

    /// <summary>A reel of iron with line on it, hanging below the hook at its origin.</summary>
    internal static void IronDrum(Painter paint)
    {
        paint.Shaft(new Vector3(0, -.1f, 0), new Vector3(0, .08f, 0), .1f, .1f, Bronze, 8);
        paint.Shaft(new Vector3(0, -.62f, 0), new Vector3(0, -.1f, 0), .025f, .025f, Iron, 6);
        foreach (int s in new[] { -1, 1 })
        {
            paint.Shaft(new Vector3(s * .42f, -1f, 0), new Vector3(s * .47f, -1f, 0), .44f, .44f, Iron, 16);
            paint.Beam(new Vector3(s * .5f, -1f, 0), new Vector3(0, -.58f, 0), .06f, .06f, Iron, Vector3.Back);
            paint.Shaft(new Vector3(s * .47f, -1f, 0), new Vector3(s * .56f, -1f, 0), .07f, .07f, Bronze, 8);
        }
        for (int i = 0; i < 9; i++) paint.Shaft(new Vector3(-.42f + i * .093f, -1f, 0), new Vector3(-.42f + (i + .9f) * .093f, -1f, 0), .31f, .3f, (i % 2 == 0 ? Rope : Red) * 1f, 14);
    }
    private void IronDrum() => IronDrum(Paint);

    /// <summary>A point of the sagging wire, 0 at the toll house and 1 at the cliffs.</summary>
    private Vector3 OnWire(float t)
    {
        int n = _wire.Length - 1, i = Min(n - 1, (int)(t * n));
        float f = t * n - i;
        return _wire[i].Lerp(_wire[i + 1], f) - Up(1.1f * f * (1f - f));
    }

    /// <summary>The parts that have been found elsewhere are where they belong.</summary>
    private void Outfit()
    {
        if (_cart == null) return;
        _rampPlate.Visible = Did("trail_a2");
        _spacerPlate.Visible = Any("trail_a3", "trail_a4");
        _shoePlate.Visible = Did("trail_a5");
    }

    private void Release()
    {
        if (_stage != 0)
        {
            _stage = 5;
            Sfx.Play("drum_turn", _cart.GlobalPosition, -6f, 1.1f);
            return;
        }
        if (!Ramped)
        {
            Sfx.Play("stone_stop", _cart.GlobalPosition, -5f, 1.1f);
            var tween = CreateTween();
            tween.TweenMethod(Callable.From<float>(t => _along = Start + .34f * Sin(t * Pi)), 0f, 1f, .9f);
            Tell(Kerb);
            return;
        }
        (_stage, _tollWait, _oneBoot) = (1, 0f, false);
        Sfx.Play("wheel_spin", _cart.GlobalPosition, -6f, .7f);
    }

    private void Brake()
    {
        _brake.On = false;
        if (!Did("trail_a5"))
        {
            Sfx.Play("rope_brake", _cart.GlobalPosition, 0f, 1.5f);
            Tell(NoShoe);
            return;
        }
        if (Abs(_along - Hollow) > .85f)
        {
            Sfx.Play("rope_brake", _cart.GlobalPosition, -4f, 1.2f);
            _pinch = .35f;
            Tell(Missed);
            return;
        }
        _stage = 4;
        _brake.On = true;
        Sfx.Play("stone_lock", _cart.GlobalPosition, 0f, .8f);
        _drumWay = 0f;
        foreach (var node in GetTree().GetNodesInGroup(Cargo.Group)) if (node is Cargo cargo && cargo.On == _cart) cargo.RemoveFromGroup(IUsable.Group);
        Solve("trail_a6", _drum.GlobalPosition - Up(1f), Paid);
    }

    private void PlaceCart(float ease)
    {
        float lift = _along < -5.9f ? Lerp(-.0f, .0f, 0f) : 0f;
        _cart.MoveTo(new Vector3(0, Floor_ + lift, _along));
        for (int i = 0; i < 2; i++)
        {
            bool open = _stage == 4 || _stage == 5 || i == 0 && _stage >= 2 || i == 1 && _stage >= 3;
            var now = _bars[i].Rotation;
            _bars[i].Basis = _toll.Basis * new Basis(Vector3.Back, Lerp((_toll.Basis.Inverse() * _bars[i].Basis).GetEuler().Z, open ? 1.35f : 0f, ease));
        }
        bool three = Any("trail_a3", "trail_a4");
        for (int i = 0; i < 3; i++)
        {
            bool pressed = _cart.Boarded && (three || i == 1);
            var goal = new Vector3(-.5f + i * .5f, pressed ? -.03f : .015f, -.45f);
            _marks[i].Position = ease >= 1f ? goal : _marks[i].Position.Lerp(goal, ease);
        }
    }

    private void TickToll(float dt)
    {
        if (_drumWay >= 0f)
        {
            // Off it goes, over the road and the trees.
            _drumWay = Min(1f, _drumWay + dt / 16f * SmoothStep(0f, .12f, _drumWay + .02f));
            _drum.GlobalPosition = OnWire(_drumWay);
            if (_drumWay >= 1f)
            {
                (_drumWay, _drum.Visible) = (-1f, false);
                foreach (var node in GetParent().GetChildren()) if (node is LongWayHome home) home.DrumArrives();
            }
        }
        if (!Close(_toll.Origin, 45f))
        {
            if (_stage is 1 or 2 or 3 or 5) (_stage, _along) = (0, Start);
            return;
        }
        _cart.Weigh(dt);
        int load = TollLoad;
        if (_cart.Boarded && _stage is 0 or 1 && !_oneBoot && _cart.Sure && _cart.Boarded && !Any("trail_a3", "trail_a4"))
        {
            _oneBoot = true;
            Tell(OneBoot);
        }
        switch (_stage)
        {
            case 1 or 2:
                float goal = _stage == 1 ? First : Second;
                float before = _along;
                _along = MoveToward(_along, goal, dt * 1.35f);
                if (_along != goal) break;
                if (before != goal) Sfx.Play(_stage == 1 ? "stone_knock" : "bell_small", _cart.GlobalPosition + Up(1f), _stage == 1 ? -3f : 2f, _stage == 1 ? .8f : 1.2f);
                // At seven the first bar opens, at four the second.
                if (load != (_stage == 1 ? 7 : 4) || !_cart.Sure) { _tollWait = 0f; break; }
                if ((_tollWait += dt) < .45f) break;
                _tollWait = 0f;
                Sfx.Play("gate_open", _bars[_stage - 1].GlobalPosition, -5f, 1.2f);
                _stage++;
                _swing = 0f;
                if (_stage == 3) _swing = -1f;
                break;
            case 3:
                // Down into the hollow, and there it rocks until somebody holds it.
                if (_pinch > 0f) { _pinch -= dt; break; }
                if (_swing < 0f)
                {
                    _along = MoveToward(_along, Hollow - 1.6f, dt * 1.6f);
                    if (_along >= Hollow - 1.6f) _swing = 0f;
                    break;
                }
                _swing += dt;
                _along = Hollow - 1.6f * Cos(_swing * 1.05f);
                break;
            case 5:
                _along = MoveToward(_along, Start, dt * 2.4f);
                if (_along == Start) (_stage, _oneBoot) = (0, false);
                break;
        }
        PlaceCart(1f - Exp(-7f * dt));
    }
}
