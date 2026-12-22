using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;

namespace HeroQuest.Dungeon;

/// <summary>A carved stone. Its text shows at the bottom of the screen while the hero stands near it.</summary>
public partial class Tablet : Node3D
{
    [Export(PropertyHint.MultilineText)] public string Text = "";
    [Export] public float Range = 2.6f;

    public override void _Ready()
    {
        AddToGroup("noclimb");
        VaultKit.Make("Tablet", this);
        var body = new StaticBody3D { CollisionLayer = Layers.World, CollisionMask = 0 };
        AddChild(body);
        VaultKit.Box(body, new Vector3(1f, 1.45f, .55f), Vector3.Up * .72f);
        var area = VaultKit.Trigger(this, new CylinderShape3D { Radius = Range, Height = 3f }, Vector3.Up * 1.5f);
        area.BodyEntered += _ =>
        {
            DungeonDirector.Hud(this)?.Read(this, Text);
            Sfx.Ui("tablet");
        };
        area.BodyExited += _ => DungeonDirector.Hud(this)?.Read(this, null);
    }
}
