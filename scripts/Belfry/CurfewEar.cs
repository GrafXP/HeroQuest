using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>A small gong that circles the great bell and listens. A shot shuts it for a while.</summary>
public partial class CurfewEar : StaticBody3D, IHittable, ILockable, INamed
{
    internal Curfew Bell;
    internal int Index;
    [Export] public float ShutTime = 17f;

    public bool Shut => _shut > 0f;
    public bool Abroad { get; private set; }
    public string Label => "Listening Gong";
    public Vector3 LockPoint => GlobalPosition;
    public bool CanLock => Abroad && !Shut;
    private float _shut, _out, _spin;
    private Node3D _face;
    private ShaderMaterial _disc, _sign;

    public override void _Ready()
    {
        TopLevel = true;
        CollisionMask = 0;
        CollisionLayer = 0;
        AddToGroup("hittable");
        AddToGroup("lockable");
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = .8f } });
        _face = new Node3D();
        AddChild(_face);
        var disc = VaultKit.Make("GongDisc", _face, Vector3.Up * .78f);
        disc.Scale = Vector3.One * .62f;
        _disc = VaultKit.OwnGlow(disc, "Hour");
        _disc?.SetShaderParameter("pigment", Hour.Midnight.Tint());
        _sign = Hours.Paint(Hours.Sign(_face, Hour.Midnight, new Vector3(0, 0, .12f), 0f, 1.1f), Hour.Midnight, 1f);
        Visible = false;
        GlobalPosition = Bell.GlobalPosition;
    }

    /// <summary>Fly out of the bell, or back into it.</summary>
    public void Send(bool abroad)
    {
        Abroad = abroad;
        _shut = 0f;
        Visible = true;
        CollisionLayer = abroad ? Layers.Hittable : 0;
    }

    public void Wince() => Close();

    private void Close()
    {
        _shut = ShutTime;
        _spin = 1f;
        Sfx.Play("gong_great", GlobalPosition, -4f, 1.7f);
        VaultKit.Shatter(GetParent(), GlobalPosition, Hour.Midnight.Tint(), 18, 4f, true);
        Bell.EarShut();
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (_shut > 0f && (_shut -= dt) <= 0f) Sfx.Play("bell_small", GlobalPosition, -2f, .8f);
        _out = Mathf.MoveToward(_out, Abroad ? 1f : 0f, dt * .8f);
        if (!Abroad && _out <= 0f) { Visible = false; return; }
        float angle = Index * Mathf.Tau / 3f + Bell.Clock * (Shut ? .25f : .55f);
        var way = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
        var at = Bell.GlobalPosition + Vector3.Up * (2f + 1.1f * Mathf.Sin(Bell.Clock * .9f + Index * 2.1f)) + way * 6.4f * Mathf.SmoothStep(0f, 1f, _out);
        GlobalPosition = GlobalPosition.Lerp(at, 1f - Mathf.Exp(-4f * dt));
        _spin = Mathf.MoveToward(_spin, 0f, dt * .7f);
        // An open ear is turned to the hero. A shut one hangs its head.
        var to = (Bell.Prey?.GlobalPosition ?? Bell.Floor) + Vector3.Up - GlobalPosition;
        float yaw = Mathf.Atan2(to.X, to.Z), pitch = -Mathf.Atan2(to.Y, new Vector2(to.X, to.Z).Length());
        _face.Rotation = new Vector3(Shut ? 1.2f : pitch, yaw + _spin * _spin * 14f, 0);
        float glow = Shut ? .02f : 1.5f + .5f * Mathf.Sin(Bell.Clock * 4f + Index);
        _disc?.SetShaderParameter("glow", glow * .5f);
        _sign?.SetShaderParameter("glow", glow);
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (!Abroad || Shut) return false;
        Close();
        return true;
    }
}
