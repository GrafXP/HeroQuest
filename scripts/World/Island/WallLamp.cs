using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;

namespace HeroQuest.World.Island;

/// <summary>An old lamp high on a wall. The spark of an arrow is enough to light it.</summary>
public partial class WallLamp : StaticBody3D, IHittable, INamed, IBurns
{
    public IMechanism Target;
    public bool Lit { get; private set; }
    public string Label => "Cold Lamp";
    public bool CanBurn => !Lit;
    public Vector3 Tinder => GlobalPosition;
    public float Touch => 1.1f;
    public void Ignite() => TakeHit(default);
    private OmniLight3D _light;
    private ShaderMaterial _glass;
    private float _time;

    private void Glow(Color color, float glow)
    {
        _glass?.SetShaderParameter("pigment", color);
        _glass?.SetShaderParameter("glow", glow);
    }

    public override void _Ready()
    {
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("noclimb");
        AddToGroup("hittable");
        AddToGroup(IBurns.Group);
        var lantern = VaultKit.Make("Lantern", this, Vector3.Up * .95f);
        lantern.Scale = Vector3.One * 1.9f;
        // The prop burns. This one has been out for a long time.
        _glass = VaultKit.OwnGlow(lantern, "Ember");
        Glow(new Color("3b4650"), 0f);
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = .72f } });
        SetProcess(false);
    }

    public bool TakeHit(in HitInfo hit)
    {
        Sfx.Play("switch_strike", GlobalPosition);
        if (Lit) return true;
        Lit = true;
        Glow(new Color("ffb45e"), 2.4f);
        VaultKit.Shatter(GetParent(), GlobalPosition, VaultKit.Flame, 16, 3f, true);
        _light = VaultKit.Light(this, Vector3.Down * .2f, VaultKit.Flame, 13f, 3f);
        AddChild(new Campfire { Size = .5f, Smoke = false, Position = Vector3.Down * .35f });
        SetProcess(true);
        Target?.Set(true);
        return true;
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _light.LightEnergy = 3f * (1f + .1f * Mathf.Sin(_time * 9f) + .08f * Mathf.Sin(_time * 14.3f));
    }
}
