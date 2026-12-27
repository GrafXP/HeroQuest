using Godot;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.World.Island;

/// <summary>Something worth a second look: a painting, a grate, a grave. The hero says what there is to see.</summary>
public partial class Sight : Node3D, IUsable
{
    /// <summary>In English, from a table of texts.</summary>
    public string Words = "";
    public float Near = 1.9f;
    public string Prompt => "Look at it";
    public Vector3 Spot => GlobalPosition;
    public float Range => Near;
    /// <summary>Until it has been read once it comes before everything else in reach. For the words that explain the levers around them.</summary>
    public bool First;
    public bool Minor => true;
    public bool Urgent => First;
    public bool NeedsHands => false;
    /// <summary>What lies below the lake shows nothing of itself.</summary>
    public bool CanUse(PlayerController hero) => Water.LevelAt(GlobalPosition) < GlobalPosition.Y + .3f;
    public override void _Ready() => AddToGroup(IUsable.Group);
    public void Use(PlayerController hero)
    {
        First = false;
        DungeonDirector.Hud(this)?.Whisper(Words, this);
    }
}
