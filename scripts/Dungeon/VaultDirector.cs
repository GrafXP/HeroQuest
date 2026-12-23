using Godot;
using HeroQuest.Audio;

namespace HeroQuest.Dungeon;

/// <summary>Root of the Breathless Vault. Counts the returned breaths and wakes the well.</summary>
public partial class VaultDirector : DungeonDirector
{
    [Export] public NodePath Iris;
    [Export] public NodePath NorthGate;
    /// <summary>The well wakes when the hero carries both breaths this close to it, so the moment is seen.</summary>
    [Export] public float WakeRange = 13.5f;

    public int Seeds { get; private set; }
    public bool Awake { get; private set; }

    public VaultDirector() => (Title, Subtitle) = (Core.Lang.Key("The Breathless Vault"), Core.Lang.Key("Something down here swallowed the wind."));

    public static VaultDirector Of(Node node) => Any(node) as VaultDirector;

    public void SeedTaken()
    {
        Seeds++;
        Music.Sting("breath_taken");
        Overlay.Seeds = Seeds;
        WakeTarget = Seeds * .3f;
        Overlay.Announce("A Stolen Breath", Seeds == 1 ? "One more is missing. The well stirs." : "Both are yours. Return to the well.");
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (Awake || Seeds < 2 || Hero(this) is not { } hero || GetNodeOrNull<WellIris>(Iris) is not { } iris) return;
        var d = hero.GlobalPosition - iris.GlobalPosition;
        if (new Vector2(d.X, d.Z).Length() > WakeRange) return;
        Awake = true;
        WakeTarget = 1f;
        iris.Open();
        GetNodeOrNull<Gate>(NorthGate)?.Open();
        Overlay.Announce("The Well Breathes", "Ride the wind to the northern gallery.");
    }
}
