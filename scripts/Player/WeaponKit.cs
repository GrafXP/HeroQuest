using System.Collections.Generic;
using Godot;
using HeroQuest.Core;

namespace HeroQuest.Player;

/// <summary>Weapon meshes from assets/props/weapons.glb (art/blender/arsenal.py), painted like the hero.</summary>
public static class WeaponKit
{
    private static Dictionary<string, (Mesh Mesh, Material[] Paint)> _parts;

    /// <summary>A copy of one part. In the part's frame the weapon runs along +Z and the fingers point to -X (+X for the bow hand).</summary>
    public static MeshInstance3D Make(string part, Node parent)
    {
        _parts ??= Load();
        var (mesh, paint) = _parts[part];
        var copy = new MeshInstance3D { Name = part, Mesh = mesh };
        for (int i = 0; i < paint.Length; i++) copy.SetSurfaceOverrideMaterial(i, paint[i]);
        parent?.AddChild(copy);
        return copy;
    }

    private static Dictionary<string, (Mesh, Material[])> Load()
    {
        var parts = new Dictionary<string, (Mesh, Material[])>();
        var library = GD.Load<PackedScene>("res://assets/props/weapons.glb").Instantiate();
        ToonMaterials.ApplyHero(library);
        foreach (var node in library.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mesh = (MeshInstance3D)node;
            var paint = new Material[mesh.Mesh.GetSurfaceCount()];
            for (int i = 0; i < paint.Length; i++) paint[i] = mesh.GetSurfaceOverrideMaterial(i);
            parts[mesh.Name] = (mesh.Mesh, paint);
        }
        library.Free();
        return parts;
    }

    /// <summary>A static copy of a mesh with its painted surfaces.</summary>
    public static MeshInstance3D Copy(MeshInstance3D source)
    {
        var copy = new MeshInstance3D { Mesh = source.Mesh };
        for (int i = 0; i < source.Mesh.GetSurfaceCount(); i++)
            copy.SetSurfaceOverrideMaterial(i, source.GetSurfaceOverrideMaterial(i));
        return copy;
    }

    /// <summary>Orientation of a part from where its haft and the fingers of the fist should point.</summary>
    public static Basis Frame(Vector3 haft, Vector3 fingers)
    {
        var z = haft.Normalized();
        var x = -(fingers - z * fingers.Dot(z)).Normalized();
        return new Basis(x, z.Cross(x), z);
    }

    /// <summary>Repaint for first person: drawn in front of the world and without ink hulls.</summary>
    public static void MakeForeground(Node root)
    {
        var shader = GD.Load<Shader>("res://shaders/viewmodel.gdshader");
        var paints = new Dictionary<Material, ShaderMaterial>();
        foreach (var node in root.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mesh = (MeshInstance3D)node;
            mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            for (int i = 0; mesh.Mesh != null && i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                if (mesh.GetSurfaceOverrideMaterial(i) is not ShaderMaterial paint) continue;
                if (!paints.TryGetValue(paint, out var front))
                {
                    front = (ShaderMaterial)paint.Duplicate();
                    front.Shader = shader;
                    front.NextPass = null;
                    paints[paint] = front;
                }
                mesh.SetSurfaceOverrideMaterial(i, front);
            }
        }
    }
}
