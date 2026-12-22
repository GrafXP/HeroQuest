using Godot;
using HeroQuest.Audio;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>The torn-out tongue of an hour, on a pedestal in the shrine behind its keeper. Appears when the keeper falls.</summary>
public partial class HourTongue : Node3D, IMechanism
{
    [Export] public Hour Hour = Hour.Dawn;

    public bool Revealed { get; private set; }
    public bool Taken { get; private set; }
    private MeshInstance3D _mesh;
    private OmniLight3D _light;
    private SoundLoop _hum;
    private float _time;

    public override void _Ready()
    {
        AddToGroup("noclimb");
        var pedestal = new StaticBody3D { CollisionLayer = Combat.Layers.World, CollisionMask = 0 };
        AddChild(pedestal);
        VaultKit.Make("ColumnBase", pedestal);
        VaultKit.Cylinder(pedestal, .72f, 1f);
        _mesh = VaultKit.Make("Tongue", this, Vector3.Up * 1.95f);
        Hours.Paint(_mesh, Hour, 1.4f);
        _mesh.Visible = false;
        _light = VaultKit.Light(this, Vector3.Up * 2f, Hour.Tint(), 9f, 0f);
        _hum = SoundLoop.On(this, "seed_hum", 0f, Vector3.Up * 1.75f, .9f);
        _hum.Pitch = .8f;
        Taken = BelfryDirector.Of(this)?.Knows(Hour) == true;
    }

    public void Set(bool on)
    {
        if (!on || Revealed || Taken) return;
        Revealed = true;
        _hum.Level = 1f;
        Sfx.Play("seed_reveal", GlobalPosition + Vector3.Up * 1.75f, 0f, .85f);
        _mesh.Visible = true;
        _mesh.Scale = Vector3.One * .01f;
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(_mesh, "scale", Vector3.One, .9f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(_light, "light_energy", 2.6f, .9f);
        VaultKit.Shatter(this, GlobalPosition + Vector3.Up * 1.8f, Hour.Tint(), 26, 4f, true);
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        _mesh.Rotation = new Vector3(0, _time * 1.3f, .16f * Mathf.Sin(_time * 2f));
        _mesh.Position = Vector3.Up * (1.95f + .1f * Mathf.Sin(_time * 2.2f));
        if (!Revealed || Taken || DungeonDirector.Hero(this) is not PlayerController { Hearts: > 0 } hero) return;
        var d = hero.GlobalPosition - GlobalPosition;
        if (new Vector2(d.X, d.Z).Length() > 1.7f || Mathf.Abs(d.Y) > 2f) return;
        Taken = true;
        _hum.Level = 0f;
        hero.Heal(hero.MaxHearts);
        BelfryDirector.Of(this)?.TongueTaken(Hour);
        VaultKit.Shatter(this, GlobalPosition + Vector3.Up * 1.8f, Hour.Tint(), 40, 6f, true);
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(_mesh, "scale", Vector3.One * .01f, .4f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.In);
        tween.TweenProperty(_light, "light_energy", .5f, .8f);
    }
}
