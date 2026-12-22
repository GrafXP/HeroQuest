using Godot;
using HeroQuest.Audio;

namespace HeroQuest.Dungeon;

/// <summary>
/// Whatever hangs below this node is not there until something sets it. It waits until the hero is a few
/// steps away: a portal that opened around him would carry him off before he has seen it.
/// </summary>
public partial class Reveal : Node3D, IMechanism
{
    [Export] public float Clear = 3.5f;
    public bool Shown { get; private set; }
    private bool _due;

    public override void _Ready()
    {
        Visible = false;
        ProcessMode = ProcessModeEnum.Disabled;   // also takes its bodies and triggers out of the world
    }

    public void Set(bool on)
    {
        if (!on || _due) return;
        _due = true;
        Appear();
    }

    private void Appear()
    {
        if (!IsInsideTree()) return;
        if (DungeonDirector.Hero(this) is { } hero && hero.GlobalPosition.DistanceTo(GlobalPosition) < Clear)
        {
            GetTree().CreateTimer(.25, processAlways: false).Timeout += Appear;
            return;
        }
        Shown = true;
        Visible = true;
        ProcessMode = ProcessModeEnum.Inherit;
        Sfx.Play("seed_reveal", GlobalPosition + Vector3.Up);
        VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * 1.2f, VaultKit.Breath, 26, 5f, true);
    }
}
