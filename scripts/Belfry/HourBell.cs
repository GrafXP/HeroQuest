using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>
/// A bell that turns the whole tower to its hour. Some take any blow, great bronze only speaks to
/// a greatsword, and a bell in a cage can only be reached by a thrown weapon on its way home.
/// </summary>
public partial class HourBell : StaticBody3D, IHittable, INamed
{
    public enum Touch { Any, Greatsword, Returning }

    [Export] public Hour Hour;
    [Export] public Touch Needs;
    [Export] public float Size = 1f;
    /// <summary>0 stands on a post. Otherwise the length of the chain it hangs from; the node is the crown of the bell.</summary>
    [Export] public float Chain;

    public int Rings { get; private set; }
    public string Label => $"Bell of {Hour}";
    private Node3D _pivot;
    private ShaderMaterial[] _glow;
    private float _swing, _time, _deaf;
    private Vector3 _axis = Vector3.Right;

    public override void _Ready()
    {
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("noclimb");
        AddToGroup("hittable");
        AddToGroup("hour_bells");
        float crown = 0f;
        if (Chain <= 0f)
        {
            VaultKit.Make("BellPost", this);
            VaultKit.Cylinder(this, .16f, 2.3f).Position += new Vector3(0, 0, -.62f);
            crown = 2.12f;
        }
        _pivot = new Node3D { Position = Vector3.Up * crown };
        AddChild(_pivot);
        if (Chain > 0f)
            for (float y = 0f; y < Chain; y += .5f)
                VaultKit.Make("Chain", this, Vector3.Up * (y + .1f));
        var bell = VaultKit.Make("Bell", _pivot);
        bell.Scale = Vector3.One * Size;
        var front = Hours.Sign(_pivot, Hour, new Vector3(0, -.52f, .335f) * Size, 0f, .5f * Size);
        var back = Hours.Sign(_pivot, Hour, new Vector3(0, -.52f, -.335f) * Size, Mathf.Pi, .5f * Size);
        _glow = new[] { Hours.Paint(bell, Hour, 0f), Hours.Paint(front, Hour, 0f), Hours.Paint(back, Hour, 0f) };
        VaultKit.Cylinder(this, .5f * Size, 1.02f * Size, crown - 1.02f * Size);
        if (Needs == Touch.Returning)
        {
            var cage = VaultKit.Make("BellCage", this);
            cage.Position = Vector3.Up * (crown - 2.12f);
            VaultKit.Box(this, new Vector3(1.7f, 2.9f, 1.7f), Vector3.Up * (crown - 2.12f + 1.45f));
        }
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (_deaf > 0f) return false;
        _deaf = .45f;
        var at = _pivot.GlobalPosition + Vector3.Down * .5f * Size;
        bool reached = Needs switch
        {
            Touch.Greatsword => hit.Weapon == WeaponId.Greatsword,
            Touch.Returning => hit.Through(this),
            _ => true,
        };
        if (!reached)
        {
            _swing = Mathf.Max(_swing, .06f);
            Sfx.Play(Needs == Touch.Returning ? "clang" : "bell_dumb", at);
            DungeonDirector.Hud(this)?.Whisper(Needs == Touch.Returning
                ? "The cage turns every blow aimed at it. But a weapon called home does not go around walls."
                : "The great bronze barely hums. It wants more weight behind the blow.");
            return false;
        }
        _axis = hit.Direction.LengthSquared() > .01f ? Vector3.Up.Cross(hit.Direction).Normalized() : Vector3.Right;
        _swing = 1f;
        _time = 0f;
        if (BelfryDirector.Of(this) is { } tower && !tower.Ring(Hour))
        {
            Sfx.Play("bell_dumb", at);
            tower.Say(this);
            return true;
        }
        Rings++;
        Sfx.Play("bell_" + Hour.ToString().ToLowerInvariant(), at, Size > 1.5f ? 3f : 0f, Size > 1.5f ? .75f : 1f);
        VaultKit.Shatter(GetParent(), at, Hour.Tint(), 10, 3f, true);
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        _deaf = Mathf.Max(0f, _deaf - dt);
        _swing = Mathf.MoveToward(_swing, 0f, dt * .3f * Mathf.Max(.25f, _swing));
        // A great bell is slow, a small one quick.
        _pivot.Basis = new Basis(_axis, .55f / Mathf.Sqrt(Size) * _swing * Mathf.Sin(_time * 5.4f / Mathf.Sqrt(Size)));
        var tower = BelfryDirector.Of(this);
        if (tower == null) return;
        bool known = tower.Knows(Hour);
        float glow = !known ? 0f : tower.Now == Hour ? 1.7f : .45f;
        foreach (var paint in _glow)
        {
            paint?.SetShaderParameter("glow", glow + _swing * (known ? 1.5f : 0f));
            paint?.SetShaderParameter("pigment", known ? Hour.Tint() : Hours.Dead);
        }
    }
}
