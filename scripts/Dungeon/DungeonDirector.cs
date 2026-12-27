using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>
/// Root of a dungeon scene: title card, overlay and the glow of the carvings (global shader
/// parameter vault_wake). The static helpers give the rooms the hero and the overlay.
/// </summary>
public abstract partial class DungeonDirector : Node3D
{
    [Export] public string Title = "";
    [Export] public string Subtitle = "";

    protected VaultHud Overlay { get; private set; }
    /// <summary>Glow of the carvings to fade to, 0..1.</summary>
    protected float WakeTarget;
    private float _wake, _titleIn = .8f;

    protected virtual VaultHud MakeHud() => new();
    protected virtual string EntrySting => "vault_entered";

    public static DungeonDirector Any(Node node) => node.IsInsideTree() ? node.GetTree().GetFirstNodeInGroup("vault") as DungeonDirector : null;
    /// <summary>The overlay of whatever place this is, dungeon or island. Null in the test meadow.</summary>
    public static VaultHud Hud(Node node) => node.IsInsideTree() ? node.GetTree().GetFirstNodeInGroup(VaultHud.Group) as VaultHud : null;
    public static PlayerController Hero(Node node) => node.IsInsideTree() ? node.GetTree().GetFirstNodeInGroup(Core.Groups.Player) as PlayerController : null;

    /// <summary>
    /// Where the hero begins, when all rooms are built. Whoever comes through a door is placed by its ArrivalPoint. A
    /// journey goes on where it stopped. Everybody else stands at the entrance.
    /// </summary>
    protected void Welcome(Vector3 entrance, float yaw)
    {
        if (GameState.Arrival != null || Hero(this) is not { } hero || hero.GoOn(SceneFilePath)) return;
        hero.SetCheckpoint(entrance, yaw);
        hero.Teleport(entrance, yaw);
    }

    /// <summary>Camera shake that fades with distance.</summary>
    public static void Rumble(Node3D source, float amount, float range)
    {
        if (Hero(source) is not { } hero) return;
        float k = 1f - hero.GlobalPosition.DistanceTo(source.GlobalPosition) / range;
        if (k > 0f) hero.Rumble(amount * k);
    }

    public override void _EnterTree() => AddToGroup("vault");

    public override void _Ready()
    {
        var layer = new CanvasLayer { Layer = 2 };
        AddChild(layer);
        layer.AddChild(Overlay = MakeHud());
        SetWake(0f);
        // Whoever stands inside has found it, by whatever way.
        if (World.Island.Atlas.Titled(Title) is { } place) Chronicle.Discover(place.Id, new Vector3(place.X, place.Y ?? 0f, place.Z), false);
    }

    public override void _ExitTree() => SetWake(0f);

    private void SetWake(float value)
    {
        _wake = value;
        RenderingServer.GlobalShaderParameterSet("vault_wake", value);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (_titleIn > 0f && (_titleIn -= dt) <= 0f)
        {
            Overlay.Announce(Title, Subtitle);
            Music.Sting(EntrySting);
        }
        if (!Mathf.IsEqualApprox(_wake, WakeTarget)) SetWake(Mathf.MoveToward(_wake, WakeTarget, dt * .5f));
    }
}
