using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;

namespace HeroQuest.Dungeon;

/// <summary>Places one prop of the vault kit, with collision and fire where it needs them.</summary>
public partial class VaultProp : Node3D, World.IFire, World.IBurns
{
    /// <summary>A mesh name in vault.glb or belfry.glb, or "Column" or "Pier" for a full column of the given Height.</summary>
    [Export] public string Prop = "Column";
    [Export] public float Height = 7f;
    [Export] public bool Solid = true;
    [Export] public float LightEnergy = 1.7f;
    [Export] public float LightRange = 9f;

    /// <summary>Scale of the mesh, for props without collision.</summary>
    [Export] public float Size = 1f;
    /// <summary>A brazier may wait for somebody with a torch.</summary>
    [Export] public bool Cold;
    /// <summary>Turns a cog, in degrees per second.</summary>
    [Export] public float Turn;

    public bool Burning => Prop == "Brazier" && !Cold;
    public Vector3 Hearth => GlobalPosition;
    public float Reach => 7.5f;
    public bool CanBurn => Prop == "Brazier" && Cold;
    public Vector3 Tinder => GlobalPosition + Vector3.Up * 1.15f;
    public float Touch => 1.1f;
    /// <summary>A cold brazier has been lit.</summary>
    public event System.Action Lit;

    private OmniLight3D _light;
    private float _time;
    private MeshInstance3D _wheel, _hand;

    /// <summary>The dials have 24 hours, noon at the top. The hand stands at the hour of the tower.</summary>
    private float HandAngle => (BelfryDirector.Of(this)?.Now ?? Hour.Dusk) switch { Hour.Noon => 0f, Hour.Dawn => Mathf.Pi / 2f, _ => -Mathf.Pi / 2f };

    public override void _Ready()
    {
        AddToGroup("noclimb");
        SetProcess(false);
        if (Prop is "Column" or "Pier")
        {
            VaultKit.Make(Prop + "Base", this);
            VaultKit.Make(Prop + "Shaft", this, Vector3.Up).Scale = new Vector3(1, Height - 2f, 1);
            VaultKit.Make(Prop + "Cap", this, Vector3.Up * (Height - 1f));
            Body(.62f, Height);
            return;
        }
        var mesh = VaultKit.Make(Prop, this);
        mesh.Scale = Vector3.One * Size;
        switch (Prop)
        {
            case "Brazier":
                Body(.42f, 1.1f);
                World.Fires.Add(this);
                if (Cold) AddToGroup(World.IBurns.Group);
                else Burn();
                break;
            case "Guardian": Body(.75f, 3.2f); break;
            case "Rubble" or "Rubble2":
                // Stones to climb over, no two of the same height.
                if (!Solid) break;
                var heap = new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0 };
                heap.AddChild(new CollisionShape3D { Shape = mesh.Mesh.CreateTrimeshShape() });
                AddChild(heap);
                break;
            case "Ringer": Body(.6f, 2.6f); break;
            case "Candles":
                SetProcess(true);
                _time = GD.Randf() * 10f;
                _light = VaultKit.Light(this, Vector3.Up * .9f, VaultKit.Flame, LightRange, LightEnergy);
                break;
            case "Lantern":
                SetProcess(true);
                _time = GD.Randf() * 10f;
                _light = VaultKit.Light(this, Vector3.Down * .6f, new Color("ffc27a"), LightRange, LightEnergy);
                break;
            case "ClockHand":
                SetProcess(true);
                _hand = mesh;
                _hand.Rotation = new Vector3(0, 0, HandAngle);
                break;
            case "Cog":
                SetProcess(Turn != 0f);
                _wheel = mesh;
                if (Turn != 0f) SoundLoop.On(this, "clockwork", 1f, default, .5f);
                break;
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

    public override void _ExitTree() => World.Fires.Remove(this);

    public void Ignite()
    {
        if (!CanBurn) return;
        Cold = false;
        Sfx.Play("torch_light", Tinder);
        VaultKit.Shatter(GetParent(), Tinder, VaultKit.Flame, 14, 3f, true);
        Burn();
        Lit?.Invoke();
    }

    private void Burn()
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
        _wheel?.RotateObjectLocal(Vector3.Back, Mathf.DegToRad(Turn) * (float)delta);
        if (_hand != null) _hand.Rotation = new Vector3(0, 0, Mathf.LerpAngle(_hand.Rotation.Z, HandAngle, 1f - Mathf.Exp(-3f * (float)delta)));
        if (_light == null) return;
        _light.LightEnergy = LightEnergy * (Prop == "Brazier" ? 1f + 1.1f * (1f - World.DayNight.LightAt(this)) : 1f) * (1f + .09f * Mathf.Sin(_time * 9f) + .07f * Mathf.Sin(_time * 14.3f + 1f));
    }
}
