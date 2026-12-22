using Godot;
using HeroQuest.Audio;
using HeroQuest.World;

namespace HeroQuest.Dungeon;

/// <summary>The stone flower over the great vent. Its eight petals fold up once both breaths have returned.</summary>
public partial class WellIris : Node3D
{
    [Export] public float Height = 17f;

    public bool IsOpen { get; private set; }
    private readonly Node3D[] _petals = new Node3D[8];
    private StaticBody3D _lid;
    private Updraft _draft;
    private OmniLight3D _light;

    public override void _Ready()
    {
        AddToGroup("noclimb");
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.Tau / 8f;
            var arm = new Node3D { Rotation = new Vector3(0, a, 0) };
            AddChild(arm);
            _petals[i] = VaultKit.Make("IrisPetal", arm, new Vector3(0, 0, 3f));
        }
        VaultKit.Make("VentRing", this, Vector3.Up * -.01f).Scale = new Vector3(3.05f, 1.6f, 3.05f);
        _lid = new StaticBody3D { CollisionLayer = Combat.Layers.World, CollisionMask = 0 };
        AddChild(_lid);
        VaultKit.Cylinder(_lid, 3f, .2f);
        _draft = new Updraft { Name = "Draft", Radius = 3f, Height = Height, Speed = 9f, Gather = 6f, Active = false };
        AddChild(_draft);
        _light = VaultKit.Light(this, Vector3.Up * 1.5f, VaultKit.Breath, 14f, 0f);
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        Sfx.Play("iris_open", GlobalPosition + Vector3.Up);
        DungeonDirector.Rumble(this, .3f, 60f);
        var tween = CreateTween().SetParallel();
        for (int i = 0; i < 8; i++)
            tween.TweenProperty(_petals[i], "rotation:x", Mathf.DegToRad(118f), 1.8f).SetDelay(.09f * i)
                .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(_light, "light_energy", 4f, 2f).SetDelay(.6f);
        tween.Chain().TweenCallback(Callable.From(() =>
        {
            // The grate below still carries weight: the hero can stand in the wind.
            _draft.SetActive(true);
            DungeonDirector.Rumble(this, .2f, 60f);
        }));
    }
}
