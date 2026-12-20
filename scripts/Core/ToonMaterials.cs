using Godot;

namespace HeroQuest.Core;

/// <summary>
/// Converts imported/plain StandardMaterial3Ds to a cel-shaded look (toon diffuse + specular,
/// rim light) and adds an inverted-hull outline pass. Works on skinned meshes too.
/// </summary>
public static class ToonMaterials
{
    private static readonly string[] NoOutline = { "Eye", "EyeWhite", "Emblem" };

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
                if (System.Array.IndexOf(NoOutline, src.ResourceName) < 0)
                    m.NextPass = outline;
                mi.SetSurfaceOverrideMaterial(i, m);
            }
        }
    }
}
