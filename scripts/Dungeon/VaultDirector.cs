using Godot;
using HeroQuest.Audio;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>
/// Root of the vault scene. Counts the returned breaths, wakes the well and lights the carvings
/// (global shader parameter vault_wake). Static helpers give the rooms the hero and the overlay.
/// </summary>
public partial class VaultDirector : Node3D
{
    [Export] public string Title = "The Breathless Vault";
    [Export] public string Subtitle = "Something down here swallowed the wind.";
    [Export] public NodePath Iris;
    [Export] public NodePath NorthGate;
    /// <summary>The well wakes when the hero carries both breaths this close to it, so the moment is seen.</summary>
    [Export] public float WakeRange = 13.5f;

    public int Seeds { get; private set; }
    public bool Awake { get; private set; }
    private VaultHud _hud;
    private float _wake, _wakeTarget, _titleIn = .8f;

    public static VaultDirector Of(Node node) => node.IsInsideTree() ? node.GetTree().GetFirstNodeInGroup("vault") as VaultDirector : null;
    public static VaultHud Hud(Node node) => Of(node)?._hud;
    public static PlayerController Hero(Node node) => node.IsInsideTree() ? node.GetTree().GetFirstNodeInGroup("player") as PlayerController : null;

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
        _hud = new VaultHud();
        layer.AddChild(_hud);
        SetWake(0f);
    }

    public override void _ExitTree() => SetWake(0f);

    private void SetWake(float value)
    {
        _wake = value;
        RenderingServer.GlobalShaderParameterSet("vault_wake", value);
    }

    public void SeedTaken()
    {
        Seeds++;
        Music.Sting("breath_taken");
        _hud.Seeds = Seeds;
        _wakeTarget = Seeds * .3f;
        _hud.Announce("A Stolen Breath", Seeds == 1 ? "One more is missing. The well stirs." : "Both are yours. Return to the well.");
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (_titleIn > 0f && (_titleIn -= dt) <= 0f)
        {
            _hud.Announce(Title, Subtitle);
            Music.Sting("vault_entered");
        }
        if (!Mathf.IsEqualApprox(_wake, _wakeTarget)) SetWake(Mathf.MoveToward(_wake, _wakeTarget, dt * .5f));
        if (Awake || Seeds < 2 || Hero(this) is not { } hero || GetNodeOrNull<WellIris>(Iris) is not { } iris) return;
        var d = hero.GlobalPosition - iris.GlobalPosition;
        if (new Vector2(d.X, d.Z).Length() > WakeRange) return;
        Awake = true;
        _wakeTarget = 1f;
        iris.Open();
        GetNodeOrNull<Gate>(NorthGate)?.Open();
        _hud.Announce("The Well Breathes", "Ride the wind to the northern gallery.");
    }
}
