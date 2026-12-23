using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.World.Island;

/// <summary>The front door of the mill. For a long time a whole lake has leaned against it. Its leaves turn inwards, towards -Z.</summary>
public partial class MillDoor : Node3D, IUsable
{
    private const string Id = "mill_door";
    public Mesh Left, Right;
    public float Width = 2.6f, Height = 3.1f;
    public bool Open { get; private set; }
    public string Prompt => "Push it open";
    public Vector3 Spot => GlobalPosition;
    public float Range => 2f;
    private readonly AnimatableBody3D[] _leaves = new AnimatableBody3D[2];

    public override void _Ready()
    {
        AddToGroup(IUsable.Group);
        Open = GameState.Done.Contains(Id);
        for (int i = 0; i < 2; i++)
        {
            int side = i == 0 ? -1 : 1;
            var leaf = _leaves[i] = new AnimatableBody3D { Name = i == 0 ? "LeftLeaf" : "RightLeaf", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = false, Position = new Vector3(side * Width / 2f, 0, 0) };
            leaf.AddToGroup("noclimb");
            VaultKit.Box(leaf, new Vector3(Width / 2f, Height, .18f), new Vector3(-side * Width / 4f, Height / 2f, 0));
            leaf.AddChild(new MeshInstance3D { Mesh = i == 0 ? Left : Right });
            leaf.Rotation = new Vector3(0, Open ? Wide(i) : 0f, 0);
            AddChild(leaf);
        }
    }

    private static float Wide(int i) => i == 0 ? 1.75f : -1.75f;

    /// <summary>Nobody opens a door against five metres of water.</summary>
    public bool CanUse(PlayerController hero) => !Open && (!Water.At(GlobalPosition, out var wet) || wet.Level < GlobalPosition.Y + .4f);

    public void Use(PlayerController hero)
    {
        Open = true;
        GameState.Finish(Id);
        Sfx.Play("gate_open", GlobalPosition + Vector3.Up, 0f, .85f);
        for (int i = 0; i < 2; i++)
        {
            var swing = CreateTween();
            swing.SetProcessMode(Tween.TweenProcessMode.Physics);
            swing.TweenProperty(_leaves[i], "rotation:y", Wide(i), 2.4f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        }
        // What was still standing behind it runs out over the threshold.
        var gush = CreateTween();
        gush.TweenInterval(.7f);
        gush.TweenCallback(Callable.From(() =>
        {
            Sfx.Play("splash", GlobalPosition, 0f, .8f);
            for (int k = -1; k <= 1; k++) VaultKit.Shatter(GetParent(), GlobalPosition + GlobalBasis * new Vector3(k * .6f, .3f, .4f), new Color("9fd3dc"), 22, 4.5f);
        }));
    }
}
