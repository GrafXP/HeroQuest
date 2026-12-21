using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;

namespace HeroQuest.Dungeon;

/// <summary>Places one prop of the vault kit, with collision and fire where it needs them.</summary>
public partial class VaultProp : Node3D
{
    /// <summary>A mesh name in vault.glb, or "Column" for a full column of the given Height.</summary>
    [Export] public string Prop = "Column";
    [Export] public float Height = 7f;
    [Export] public bool Solid = true;
    [Export] public float LightEnergy = 1.7f;
    [Export] public float LightRange = 9f;

    private OmniLight3D _light;
    private float _time;

    public override void _Ready()
    {
        AddToGroup("noclimb");
        SetProcess(false);
        if (Prop == "Column")
        {
            VaultKit.Make("ColumnBase", this);
            VaultKit.Make("ColumnShaft", this, Vector3.Up).Scale = new Vector3(1, Height - 2f, 1);
            VaultKit.Make("ColumnCap", this, Vector3.Up * (Height - 1f));
            Body(.62f, Height);
            return;
        }
        var mesh = VaultKit.Make(Prop, this);
        switch (Prop)
        {
            case "Brazier":
                Body(.42f, 1.1f);
                Ignite();
                break;
            case "Guardian": Body(.75f, 3.2f); break;
            case "Rubble": Body(.8f, .7f); break;
            case "Vines": mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; break;
        }
    }

    private void Body(float radius, float height)
    {
        if (!Solid) return;
        var body = new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0 };
        AddChild(body);
        VaultKit.Cylinder(body, radius, height);
    }

    private void Ignite()
    {
        SetProcess(true);
        _time = GD.Randf() * 10f;
        SoundLoop.On(this, "fire", 1f, Vector3.Up * 1.2f).Pitch = .94f + .12f * GD.Randf();
        _light = VaultKit.Light(this, Vector3.Up * 1.75f, VaultKit.Flame, LightRange, LightEnergy);
        var heat = new Gradient();
        heat.SetColor(0, new Color("ffd34a"));
        heat.SetColor(1, new Color("a8200c"));
        heat.AddPoint(.4f, new Color("ff7a1c"));
        var shrink = new Curve();
        shrink.AddPoint(new Vector2(0, 1f));
        shrink.AddPoint(new Vector2(1, 0f));
        var ember = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true };
        AddChild(new CpuParticles3D
        {
            Position = Vector3.Up * 1.1f, Amount = 22, Lifetime = .75f, ColorRamp = heat, ScaleAmountCurve = shrink,
            Mesh = new SphereMesh { Radius = .13f, Height = .56f, RadialSegments = 6, Rings = 3, Material = ember },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = .22f,
            Direction = Vector3.Up, Spread = 12f, Gravity = Vector3.Up * 1.4f, InitialVelocityMin = .5f, InitialVelocityMax = 1.2f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 60f,
        });
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _light.LightEnergy = LightEnergy * (1f + .09f * Mathf.Sin(_time * 9f) + .07f * Mathf.Sin(_time * 14.3f + 1f));
    }
}
