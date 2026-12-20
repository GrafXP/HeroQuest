using Godot;
using HeroQuest.Core;

namespace HeroQuest.World;

/// <summary>Applies the shared cel shading to an imported model (e.g. the climbing hill).</summary>
public partial class ToonModel : Node3D
{
    /// <summary>Outline hull width in metres; 0 for terrain.</summary>
    [Export] public float OutlineWidth = 0f;

    public override void _Ready() => ToonMaterials.ApplyCreature(this, OutlineWidth);
}
