using Godot;

namespace HeroQuest.Dungeon;

/// <summary>The hours the tower can stand at. Midnight only counts in the long peal.</summary>
public enum Hour { Dusk, Dawn, Noon, Midnight }

/// <summary>Colours and signs of the hours. Every sign has its own shape, so colour is never the only clue.</summary>
public static class Hours
{
    public static readonly Color[] Tints = { new("c47bff"), new("ffae3d"), new("7fe9ff"), new("dfe6ff") };
    public static readonly Color Dead = new("4c4a55");

    public static Color Tint(this Hour hour) => Tints[(int)hour];

    /// <summary>Give the "Hour" parts of a prop this hour's colour. Returns the paint, to change its glow later.</summary>
    public static ShaderMaterial Paint(MeshInstance3D prop, Hour hour, float glow)
    {
        var paint = VaultKit.OwnGlow(prop, "Hour");
        paint?.SetShaderParameter("pigment", hour.Tint());
        paint?.SetShaderParameter("glow", glow);
        return paint;
    }

    /// <summary>A round plaque with the sign of the hour, facing local +Z.</summary>
    public static MeshInstance3D Sign(Node parent, Hour hour, Vector3 at, float yaw = 0f, float size = 1f)
    {
        var sign = VaultKit.Make("Glyph" + hour, parent, at, yaw);
        sign.Scale = Vector3.One * size;
        return sign;
    }
}
