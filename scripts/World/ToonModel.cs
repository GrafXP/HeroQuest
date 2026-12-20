using Godot;

namespace HeroQuest.World;

/// <summary>Keep the cliff material boundaries from Blender and add world-space detail.</summary>
public partial class ToonModel : Node3D
{
    public override void _Ready()
    {
        var shader = GD.Load<Shader>("res://shaders/proto_grid.gdshader");
        foreach (MeshInstance3D mesh in FindChildren("*", "MeshInstance3D", true, false))
        {
            if (mesh.Mesh == null) continue;
            for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                if (mesh.Mesh.SurfaceGetMaterial(i) is not StandardMaterial3D src) continue;
                var m = new ShaderMaterial { Shader = shader };
                m.SetShaderParameter("surface", src.ResourceName.StartsWith("Rock") ? 3 : 4);
                m.SetShaderParameter("base_color", new Color(src.ResourceName == "RockDark" ? "636977" : "899198"));
                mesh.SetSurfaceOverrideMaterial(i, m);
            }
        }
    }
}
