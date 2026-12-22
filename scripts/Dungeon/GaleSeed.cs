using Godot;
using HeroQuest.Audio;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>One of the two stolen breaths. Sealed until Reveal is called; taking it opens the way back to the well.</summary>
public partial class GaleSeed : Node3D
{
    [Export] public NodePath ExitGate;

    public bool Revealed { get; private set; }
    public bool Taken { get; private set; }
    private MeshInstance3D _mesh;
    private OmniLight3D _light;
    private float _time;
    private SoundLoop _hum;

    public override void _Ready()
    {
        AddToGroup("noclimb");
        var pedestal = new StaticBody3D { CollisionLayer = Combat.Layers.World, CollisionMask = 0 };
        AddChild(pedestal);
        VaultKit.Make("ColumnBase", pedestal);
        VaultKit.Cylinder(pedestal, .72f, 1f);
        _mesh = VaultKit.Make("Seed", this, Vector3.Up * 1.75f);
        _mesh.Scale = Vector3.One * .01f;
        _mesh.Visible = false;
        _light = VaultKit.Light(this, Vector3.Up * 2f, VaultKit.Breath, 9f, 0f);
        _hum = SoundLoop.On(this, "seed_hum", 0f, Vector3.Up * 1.75f, .9f);
        VaultKit.Trigger(this, new CylinderShape3D { Radius = 1.7f, Height = 3f }, Vector3.Up * 1.5f).BodyEntered += body => TryTake(body);
    }

    public void Reveal()
    {
        if (Revealed) return;
        Revealed = true;
        _hum.Level = 1f;
        Sfx.Play("seed_reveal", GlobalPosition + Vector3.Up * 1.75f);
        _mesh.Visible = true;
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(_mesh, "scale", Vector3.One * 1.25f, .9f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(_light, "light_energy", 2.6f, .9f);
        VaultKit.Shatter(this, GlobalPosition + Vector3.Up * 1.8f, VaultKit.Breath, 26, 4f, true);
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        _mesh.Rotation = new Vector3(0, _time * 1.6f, 0);
        _mesh.Position = Vector3.Up * (1.75f + .1f * Mathf.Sin(_time * 2.2f));
        // The hero may already be standing at the pedestal when the seed appears.
        if (Revealed && !Taken && DungeonDirector.Hero(this) is { } player && player.GlobalPosition.DistanceTo(GlobalPosition) < 1.5f)
            TryTake(player);
    }

    private void TryTake(Node body)
    {
        if (!Revealed || Taken || body is not PlayerController player || player.Hearts <= 0) return;
        Taken = true;
        _hum.Level = 0f;
        player.Heal(player.MaxHearts);
        GetNodeOrNull<Gate>(ExitGate)?.Open();
        VaultDirector.Of(this)?.SeedTaken();
        VaultKit.Shatter(this, GlobalPosition + Vector3.Up * 1.8f, VaultKit.Breath, 40, 6f, true);
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(_mesh, "scale", Vector3.One * .01f, .4f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.In);
        tween.TweenProperty(_light, "light_energy", .5f, .8f);
    }
}
