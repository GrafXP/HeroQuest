using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;

namespace HeroQuest.Dungeon;

/// <summary>
/// A stone singer in the wall. While its hour rules it spits wind orbs at whoever it sees. Its
/// own breath, thrown back by a shield, is the only thing that ever fills its throat; then it
/// falls quiet for good and sets Target going.
/// </summary>
public partial class Gargoyle : StaticBody3D, IHittable, ILockable, INamed
{
    /// <summary>Awake in this Hour (0 Dusk, 1 Dawn, 2 Noon), or always at -1.</summary>
    [Export] public int Hour = -1;
    [Export] public float Range = 19f;
    [Export] public float OrbSpeed = 9f;
    [Export] public NodePath Target;

    private const float Rest = 2.3f, Breath = .9f;
    public bool Quiet { get; private set; }
    public bool Awake => !Quiet && (Hour < 0 || BelfryDirector.Of(this)?.Now == (Hour)Hour);
    public string Label => "Stone Singer";
    public Vector3 LockPoint => ToGlobal(new Vector3(0, 1.72f, .75f));
    public bool CanLock => Awake;
    private float _time;
    private ShaderMaterial _glow;
    private bool _drew;

    public override void _Ready()
    {
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        foreach (var group in new[] { "noclimb", "hittable", "lockable", "enemies" }) AddToGroup(group);
        var mesh = VaultKit.Make("Gargoyle", this);
        _glow = VaultKit.OwnGlow(mesh, "Hour");
        if (Hour >= 0)
        {
            _glow?.SetShaderParameter("pigment", ((Hour)Hour).Tint());
            Hours.Paint(Hours.Sign(this, (Hour)Hour, new Vector3(0, .62f, .56f), 0f, .7f), (Hour)Hour, .7f);
        }
        VaultKit.Box(this, new Vector3(1.1f, 2.5f, 1f), new Vector3(0, 1.25f, 0));
        // Out of phase, so a row of them does not shoot at once.
        _time = (Position.X * 1.7f + Position.Z * .9f) % Rest;
        if (_time < 0f) _time += Rest;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        bool sees = Awake && DungeonDirector.Hero(this) is { Hearts: > 0 } hero && hero.GlobalPosition.DistanceTo(GlobalPosition) < Range && Clear(hero);
        _time = sees ? _time + dt : Mathf.Min(_time, Rest);
        float charge = Mathf.Clamp((_time - Rest) / Breath, 0f, 1f);
        _glow?.SetShaderParameter("glow", Quiet ? 1.4f : Awake ? .5f + 2.2f * charge : .02f);
        if (!_drew && charge > 0f)
        {
            _drew = true;
            Sfx.Play("whistler_inhale", LockPoint, -2f, .7f);
        }
        if (_time < Rest + Breath) return;
        (_time, _drew) = (0f, false);
        Sfx.Play("whistler_shoot", LockPoint, 0f, .7f);
        WindOrb.Fire(this, LockPoint + GlobalBasis.Z * .35f, DungeonDirector.Hero(this).GlobalPosition + Vector3.Up * 1.05f, OrbSpeed);
    }

    private bool Clear(Player.PlayerController hero)
    {
        var ray = PhysicsRayQueryParameters3D.Create(LockPoint, hero.GlobalPosition + Vector3.Up * 1.1f, Layers.World, new() { GetRid() });
        return GetWorld3D().DirectSpaceState.IntersectRay(ray).Count == 0;
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (Quiet) return false;
        if (!hit.Reflected)
        {
            Sfx.Play("clang", LockPoint, -3f, .8f);
            DungeonDirector.Hud(this)?.Whisper("Stone lips, stone lungs. It only knows its own breath.");
            return false;
        }
        Quiet = true;
        RemoveFromGroup("lockable");
        Sfx.Play("seed_reveal", LockPoint, 0f, .8f);
        VaultKit.Shatter(GetParent(), LockPoint, VaultKit.Breath, 24, 5f, true);
        (GetNodeOrNull(Target) as IMechanism)?.Set(true);
        return true;
    }
}
