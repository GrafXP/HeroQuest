using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;

namespace HeroQuest.World.Island;

/// <summary>A basket on a crane. When its rope is cut it falls, bursts, and leaves what was in it.</summary>
public partial class HangingBasket : Node3D, IMechanism
{
    /// <summary>Height of the ground below and of the crane's tip, in world space.</summary>
    public float Ground, Tip;
    public Mesh Basket;
    public string Id = "";
    public bool Fallen { get; private set; }
    private MeshInstance3D _basket, _rope;
    private float _time;

    public override void _Ready()
    {
        if (GameState.Done.Contains(Id)) { Fallen = true; return; }
        AddChild(_basket = new MeshInstance3D { Mesh = Basket });
        float length = Tip - GlobalPosition.Y - 1.9f;
        AddChild(_rope = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = .06f, BottomRadius = .06f, Height = length, RadialSegments = 6, Rings = 1, Material = VaultKit.Pigment(new Color("c79a5b")) },
            Position = Vector3.Up * (1.9f + length / 2f),
        });
    }

    public void Set(bool on)
    {
        if (!on || Fallen) return;
        Fallen = true;
        _rope.QueueFree();
        float drop = GlobalPosition.Y - Ground;
        var fall = CreateTween();
        fall.SetProcessMode(Tween.TweenProcessMode.Physics);
        fall.TweenProperty(_basket, "position:y", -drop, Mathf.Sqrt(2f * drop / 16f)).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        fall.TweenCallback(Callable.From(() =>
        {
            var at = GlobalPosition with { Y = Ground };
            Sfx.Play("bridge_fall", at, -5f, 1.3f);
            Fx.Dust(GetParent(), at + Vector3.Up * .1f, 2f);
            for (int i = 0; i < 3; i++) VaultKit.Shatter(GetParent(), at + Vector3.Up * (.4f + .4f * i), new Color("a97c4a"), 24, 6f);
            DungeonDirector.Rumble(this, .15f, 40f);
            _basket.QueueFree();
            var gift = new Pickup { Name = "BasketTreasure", Kind = Pickup.Treasure.BreathVessel, Id = Id };
            GetParent().AddChild(gift);
            gift.GlobalPosition = at;
        }));
    }

    public override void _Process(double delta)
    {
        if (Fallen) return;
        // The wind turns it a little.
        _time += (float)delta;
        _basket.Rotation = new Vector3(.03f * Mathf.Sin(_time * .9f), .4f * Mathf.Sin(_time * .23f), .03f * Mathf.Sin(_time * .7f + 1f));
    }
}
