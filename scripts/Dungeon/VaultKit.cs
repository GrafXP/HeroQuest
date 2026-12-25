using System.Collections.Generic;
using Godot;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>
/// Builds the dungeon props from assets/props/vault.glb and belfry.glb (art/blender/build_vault_props.py
/// and build_belfry_props.py).
/// Meshes and materials are shared, so a prop costs one node.
/// </summary>
public static class VaultKit
{
    public static readonly Color Breath = new("5cffe6"), Flame = new("ffa04a");

    private static readonly HashSet<string> Outlined = new()
    {
        "Urn", "VaneSail", "VaneBase", "WheelPost", "WheelRotor", "DriftStone", "ResetStone", "Tablet", "Guardian",
        "Heart", "HeartVessel", "BreathVessel", "Brazier",
        "Bell", "BellPost", "RopePost", "Gong", "GongDisc", "Gargoyle", "Bob", "ArrowRack", "Tongue", "SunSeal", "Lantern",
    };
    private static Dictionary<string, Mesh> _meshes;
    private static readonly Dictionary<string, ShaderMaterial> Paints = new();

    /// <summary>Add a prop by its name in vault.glb.</summary>
    public static MeshInstance3D Make(string prop, Node parent, Vector3 position = default, float yaw = 0f)
    {
        var node = new MeshInstance3D
        {
            Name = prop, Mesh = MeshOf(prop), Position = position, Rotation = new Vector3(0, yaw, 0),
        };
        parent.AddChild(node);
        return node;
    }

    public static Mesh MeshOf(string prop)
    {
        if (_meshes == null)
        {
            _meshes = new Dictionary<string, Mesh>();
            foreach (string file in new[] { "vault", "belfry" })
            {
                var kit = GD.Load<PackedScene>($"res://assets/props/{file}.glb").Instantiate();
                foreach (MeshInstance3D node in kit.FindChildren("*", "MeshInstance3D", true, false))
                {
                    for (int i = 0; i < node.Mesh.GetSurfaceCount(); i++)
                        if (node.Mesh.SurfaceGetMaterial(i) is StandardMaterial3D source)
                            node.Mesh.SurfaceSetMaterial(i, Paint(source, Outlined.Contains(node.Name)));
                    _meshes[node.Name] = node.Mesh;
                }
                kit.Free();
            }
        }
        return _meshes[prop];
    }

    private static ShaderMaterial Paint(StandardMaterial3D source, bool outlined)
    {
        string name = source.ResourceName;
        string key = outlined ? name + "+" : name;
        if (Paints.TryGetValue(key, out var paint))
            return paint;
        paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/vault_prop.gdshader") };
        paint.SetShaderParameter("pigment", source.AlbedoColor);
        paint.SetShaderParameter("polish", source.Metallic * 2f);
        bool lit = name is "Core" or "Ember" or "Jade" or "Heart" or "Hour";
        paint.SetShaderParameter("glow", name switch { "Core" => 1.5f, "Ember" => 2.2f, "Heart" => .55f, "Jade" => .22f, "Hour" => .3f, _ => 0f });
        if (name == "Jade") paint.SetShaderParameter("wake_glow", 1.5f);
        if (name.StartsWith("Leaf")) paint.SetShaderParameter("sway", .16f);
        if (outlined && !lit) paint.NextPass = ToonMaterials.CreateOutline(.011f, new Color("1a1626"));
        return Paints[key] = paint;
    }

    /// <summary>The same paint for a plain mesh made in code.</summary>
    public static ShaderMaterial Pigment(Color color, float glow = 0f, float polish = 0f)
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/vault_prop.gdshader") };
        paint.SetShaderParameter("pigment", color);
        paint.SetShaderParameter("glow", glow);
        paint.SetShaderParameter("polish", polish);
        return paint;
    }

    /// <summary>Recolour the "Core" and "Jade" parts of one prop without touching its siblings.</summary>
    public static ShaderMaterial OwnGlow(MeshInstance3D prop, string material)
    {
        for (int i = 0; i < prop.Mesh.GetSurfaceCount(); i++)
        {
            if (prop.Mesh.SurfaceGetMaterial(i) is not ShaderMaterial shared || !(IsPaint(shared, material) || IsPaint(shared, material + "+")))
                continue;
            var own = (ShaderMaterial)shared.Duplicate();
            prop.SetSurfaceOverrideMaterial(i, own);
            return own;
        }
        return null;
    }

    private static bool IsPaint(ShaderMaterial paint, string key) => Paints.TryGetValue(key, out var p) && p == paint;

    public static CollisionShape3D Box(Node parent, Vector3 size, Vector3 center)
    {
        var shape = new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = center };
        parent.AddChild(shape);
        return shape;
    }

    public static CollisionShape3D Cylinder(Node parent, float radius, float height, float y = 0f)
    {
        var shape = new CollisionShape3D
        {
            Shape = new CylinderShape3D { Radius = radius, Height = height }, Position = Vector3.Up * (y + height / 2f),
        };
        parent.AddChild(shape);
        return shape;
    }

    /// <summary>Something that moves away and comes back: air on its way, and solid where it rests, but not before the hero has left its place.</summary>
    public static void Harden(CollisionObject3D body, bool solid)
    {
        if (!solid) body.CollisionLayer = 0;
        if (!solid || body.CollisionLayer != 0 || !body.IsInsideTree()) return;
        var space = body.GetWorld3D().DirectSpaceState;
        foreach (var part in body.GetChildren())
            if (part is CollisionShape3D shape && space.IntersectShape(new PhysicsShapeQueryParameters3D { Shape = shape.Shape, Transform = shape.GlobalTransform, CollisionMask = Layers.Player }, 1).Count > 0) return;
        body.CollisionLayer = Layers.World;
    }

    /// <summary>A trigger volume that only sees the hero.</summary>
    public static Area3D Trigger(Node parent, Shape3D shape, Vector3 center)
    {
        var area = new Area3D { CollisionLayer = 0, CollisionMask = Layers.Player, Monitorable = false };
        area.AddChild(new CollisionShape3D { Shape = shape, Position = center });
        parent.AddChild(area);
        return area;
    }

    public static OmniLight3D Light(Node parent, Vector3 position, Color color, float range, float energy)
    {
        var light = new OmniLight3D
        {
            Position = position, LightColor = color, OmniRange = range, LightEnergy = energy, OmniAttenuation = 1.2f,
            DistanceFadeEnabled = true, DistanceFadeBegin = 42f, DistanceFadeLength = 10f,
        };
        parent.AddChild(light);
        return light;
    }

    public static ShaderMaterial Wind() => new() { Shader = GD.Load<Shader>("res://shaders/wind.gdshader") };

    /// <summary>A burst of shards, e.g. a broken urn or an orb hitting a wall.</summary>
    public static void Shatter(Node parent, Vector3 position, Color color, int amount = 18, float speed = 4f, bool glowing = false)
    {
        var material = new StandardMaterial3D
        {
            AlbedoColor = color, ShadingMode = glowing ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerPixel,
        };
        var shrink = new Curve();
        shrink.AddPoint(new Vector2(0, 1f));
        shrink.AddPoint(new Vector2(.6f, .8f));
        shrink.AddPoint(new Vector2(1, 0f));
        var burst = new CpuParticles3D
        {
            TopLevel = true, OneShot = true, Emitting = false, Amount = amount, Lifetime = .8f, Explosiveness = 1f,
            Mesh = new BoxMesh { Size = new Vector3(.13f, .04f, .1f), Material = material },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = .22f,
            Direction = Vector3.Up, Spread = 80f, InitialVelocityMin = speed * .4f, InitialVelocityMax = speed,
            Gravity = Vector3.Down * (glowing ? 1f : 12f), AngularVelocityMin = -500f, AngularVelocityMax = 500f, AngleMax = 360f,
            ScaleAmountMin = .5f, ScaleAmountMax = 1.4f, ScaleAmountCurve = shrink,
        };
        parent.AddChild(burst);
        burst.GlobalPosition = position;
        burst.Emitting = true;
        burst.Finished += burst.QueueFree;
    }
}
