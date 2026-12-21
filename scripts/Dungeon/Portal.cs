using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>Leads to another scene. Arrival names the ArrivalPoint to appear at.</summary>
public partial class Portal : Node3D
{
    [Export(PropertyHint.File, "*.tscn")] public string Scene = "";
    [Export] public string Arrival = "";
    [Export] public Vector3 Size = new(3, 4, 1);

    private bool _leaving;
    private float _fade;
    private ColorRect _curtain;

    public override void _Ready()
    {
        VaultKit.Trigger(this, new BoxShape3D { Size = Size }, Vector3.Up * Size.Y / 2f).BodyEntered += body =>
        {
            if (body is PlayerController { Hearts: > 0 }) Leave();
        };
        SetProcess(false);
    }

    public void Leave()
    {
        if (_leaving) return;
        _leaving = true;
        Sfx.Ui("portal");
        var layer = new CanvasLayer { Layer = 20 };
        AddChild(layer);
        _curtain = new ColorRect { Color = new Color(.02f, .05f, .07f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _curtain.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(_curtain);
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        _fade += (float)delta * 1.8f;
        _curtain.Color = _curtain.Color with { A = Mathf.Min(1f, _fade) };
        if (_fade < 1.1f) return;
        SetProcess(false);
        GameState.Arrival = Arrival;
        GetTree().ChangeSceneToFile(Scene);
    }
}
