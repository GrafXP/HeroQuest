using HeroQuest.Dungeon;

namespace HeroQuest.Monastery;

/// <summary>Two diamonds under the hearts show the brakes of the hanging hall, until it has come down.</summary>
public partial class MonasteryHud : VaultHud
{
    protected override void DrawEmblems(Godot.Vector2 origin)
    {
        if (Monastery.Did("hall") || Monastery.Brakes == 0) return;
        Seeds = Monastery.Brakes;
        base.DrawEmblems(origin);
    }
}
