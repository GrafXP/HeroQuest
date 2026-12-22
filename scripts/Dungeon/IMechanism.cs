namespace HeroQuest.Dungeon;

/// <summary>Something a switch can set going: a gate, a drawbridge, a machine.</summary>
public interface IMechanism
{
    void Set(bool on);
}
