using Godot;

namespace HeroQuest.Core;

/// <summary>
/// Converts imported/plain StandardMaterial3Ds to a cel-shaded look (toon diffuse + specular,
/// rim light) and adds an inverted-hull outline pass. Works on skinned meshes too.
/// </summary>
public static class ToonMaterials
{
    /// <summary>Share palette materials across the hero's three skinned meshes.</summary>
    public static void ApplyHero(Node model)
    {
        var shader = GD.Load<Shader>("res://shaders/hero.gdshader");
        var ink = new Color("23192b");
        var silhouette = Ink(0.0045f, ink);
        var fine = Ink(0.002f, ink);
        var palette = new System.Collections.Generic.Dictionary<string, ShaderMaterial>();
        foreach (MeshInstance3D mesh in model.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (mesh.Mesh == null)
                continue;
            for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                if (mesh.Mesh.SurfaceGetMaterial(i) is not StandardMaterial3D source)
                    continue;
                string name = source.ResourceName;
                if (!palette.TryGetValue(name, out var paint))
                {
                    paint = new ShaderMaterial { Shader = shader };
                    paint.SetShaderParameter("pigment", source.AlbedoColor);
                    paint.SetShaderParameter("polish", source.Metallic * 1.65f);
                    paint.SetShaderParameter("hair", name is "Hair" or "Copper" or "Chestnut" ? 1f : 0f);
                    paint.SetShaderParameter("softness", name is "Skin" or "Blush" ? 1f : 0f);
                    paint.SetShaderParameter("glow", name switch
                    {
                        "Crystal" => 1.5f, "Edge" => 0.65f, "EyeWhite" or "Iris" => 0.42f, _ => 0f,
                    });
                    // Thin inlays and the small facial features must stay free of hulls.
                    paint.NextPass = name switch
                    {
                        "Pants" or "Tunic" or "Teal" or "Boots" or "Hair" or "Scarf" => silhouette,
                        "Skin" or "Leather" or "Chestnut" or "Copper" or "Enamel" or "Garnet" or "Edge" => fine,
                        _ => null,
                    };
                    palette.Add(name, paint);
                }
                mesh.SetSurfaceOverrideMaterial(i, paint);
            }
        }
    }

    /// <summary>
    /// Same cel shading as the hero for other characters: one shared paint per material name,
    /// an outline hull on everything except the glowing materials (eyes, crystals).
    /// </summary>
    public static void ApplyCreature(Node model, float outlineWidth = 0.006f, params string[] glowing)
    {
        var shader = GD.Load<Shader>("res://shaders/hero.gdshader");
        var hull = outlineWidth > 0f ? CreateOutline(outlineWidth, new Color("23192b")) : null;
        var palette = new System.Collections.Generic.Dictionary<string, ShaderMaterial>();
        foreach (MeshInstance3D mesh in model.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (mesh.Mesh == null)
                continue;
            for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                if (mesh.Mesh.SurfaceGetMaterial(i) is not StandardMaterial3D source)
                    continue;
                string name = source.ResourceName;
                if (!palette.TryGetValue(name, out var paint))
                {
                    bool glow = System.Array.IndexOf(glowing, name) >= 0;
                    paint = new ShaderMaterial { Shader = shader };
                    paint.SetShaderParameter("pigment", source.AlbedoColor);
                    paint.SetShaderParameter("polish", source.Metallic * 1.65f);
                    paint.SetShaderParameter("glow", glow ? 1.6f : 0f);
                    paint.NextPass = glow ? null : hull;
                    palette.Add(name, paint);
                }
                mesh.SetSurfaceOverrideMaterial(i, paint);
            }
        }
    }

    /// <summary>The hero's own outline. It can fade with him, see PlayerAnimator.SetVeil.</summary>
    private static ShaderMaterial Ink(float width, Color color)
    {
        var line = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/hero_ink.gdshader") };
        line.SetShaderParameter("ink", color);
        line.SetShaderParameter("width", width);
        return line;
    }

    public static StandardMaterial3D CreateOutline(float width, Color color) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode = BaseMaterial3D.CullModeEnum.Front,
        Grow = true,
        GrowAmount = width,
        AlbedoColor = color,
        DisableReceiveShadows = true,
    };

    public static void Apply(Node root, float outlineWidth = 0.011f, float rim = 0.3f)
    {
        var outline = CreateOutline(outlineWidth, new Color(0.10f, 0.07f, 0.07f));
        foreach (var node in root.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)node;
            if (mi.Mesh == null)
                continue;
            for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
            {
                if (mi.GetActiveMaterial(i) is not StandardMaterial3D src)
                    continue;
                var m = (StandardMaterial3D)src.Duplicate();
                m.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.Toon;
                m.SpecularMode = BaseMaterial3D.SpecularModeEnum.Toon;
                m.RimEnabled = true;
                m.Rim = rim;
                m.RimTint = 0.75f;
                if (m.Metallic < 0.5f)
                    m.Roughness = Mathf.Max(m.Roughness, 0.7f);
                m.NextPass = outline;
                mi.SetSurfaceOverrideMaterial(i, m);
            }
        }
    }
}
