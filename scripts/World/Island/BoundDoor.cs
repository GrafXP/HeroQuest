using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.World.Island;

/// <summary>A stone door that brown roots hold shut. An axe parts them, one after the other. Everything else bounces off, and the root closes behind it.</summary>
public partial class BoundDoor : Node3D
{
    public string Id = "";
    /// <summary>Along each root, from the ground on one side to the frame on the other, around this node.</summary>
    public Vector3[][] Roots;
    /// <summary>Its two halves, painted around the points where they are rooted.</summary>
    public (Mesh Near, Mesh Far)[] Halves;

    /// <summary>A leaf of its own instead of the stone slab, painted around its hinge at the left, and its width and height.</summary>
    public Mesh Leaf;
    public Vector2 LeafSize;
    /// <summary>The sound of what it does when the last root is gone.</summary>
    public string Creak = "gate_open";

    public int Left { get; private set; }
    public bool Open => Left == 0;
    private Gate _gate;
    private AnimatableBody3D _leaf;
    private bool _told;

    public override void _Ready()
    {
        bool open = GameState.Done.Contains(Id);
        if (Leaf == null) AddChild(_gate = new Gate { Name = "Slab", StartOpen = open, Travel = -4.05f });
        else
        {
            AddChild(_leaf = new AnimatableBody3D { Name = "Leaf", CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = false, Position = new Vector3(-LeafSize.X / 2f, 0, 0), Rotation = new Vector3(0, open ? Wide : 0f, 0) });
            _leaf.AddToGroup("noclimb");
            _leaf.AddToGroup("wood");
            _leaf.AddChild(new MeshInstance3D { Mesh = Leaf });
            VaultKit.Box(_leaf, new Vector3(LeafSize.X, LeafSize.Y, .16f), new Vector3(LeafSize.X / 2f, LeafSize.Y / 2f, 0));
        }
        for (int i = 0; i < Roots.Length; i++)
        {
            var binding = new RootBinding { Name = $"Root{i + 1}", Door = this, Line = Roots[i], Near = Halves[i].Near, Far = Halves[i].Far, Cut = open };
            AddChild(binding);
            if (!open) Left++;
        }
    }

    private const float Wide = 1.75f;

    internal void Bounced()
    {
        if (_told) return;
        _told = true;
        DungeonDirector.Hud(this)?.Whisper("The root closes behind the blade. It would take a broad edge, and weight behind it.");
    }

    internal void Parted()
    {
        if (--Left > 0) return;
        GameState.Finish(Id);
        var wait = CreateTween();
        wait.TweenInterval(1.1f);
        wait.TweenCallback(Callable.From(() =>
        {
            Music.Sting("solved");
            DungeonDirector.Rumble(this, .12f, 40f);
            _gate?.Open();
            if (_leaf == null) return;
            Sfx.Play(Creak, _leaf.GlobalPosition + Vector3.Up, 0f, 1.2f);
            var swing = CreateTween();
            swing.SetProcessMode(Tween.TweenProcessMode.Physics);
            swing.TweenProperty(_leaf, "rotation:y", Wide, 1.5f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        }));
    }
}

/// <summary>One of them, as thick as an arm.</summary>
public partial class RootBinding : StaticBody3D, IHittable, INamed
{
    public BoundDoor Door;
    public Vector3[] Line;
    public Mesh Near, Far;
    public bool Cut;
    public string Label => "Root";
    private readonly Node3D[] _halves = new Node3D[2];

    public override void _Ready()
    {
        CollisionLayer = Cut ? 0u : Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("noclimb");
        AddToGroup("hittable");
        for (int i = 0; i < 2; i++)
        {
            AddChild(_halves[i] = new Node3D { Position = i == 0 ? Line[0] : Line[^1], Scale = Vector3.One * (Cut ? .34f : 1f) });
            _halves[i].AddChild(new MeshInstance3D { Mesh = i == 0 ? Near : Far });
        }
        if (Cut) return;
        for (int i = 0; i + 1 < Line.Length; i++)
        {
            var run = Line[i + 1] - Line[i];
            AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = .3f, Height = run.Length() + .5f }, Position = (Line[i] + Line[i + 1]) / 2f, Quaternion = new Quaternion(Vector3.Up, run.Normalized()) });
        }
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (Cut) return false;
        var middle = ToGlobal(Line[Line.Length / 2]);
        if (hit.Weapon != WeaponId.Axe)
        {
            Sfx.Play("arrow_stone", middle, -2f, .6f);
            Door.Bounced();
            return true;
        }
        Cut = true;
        SetDeferred(PropertyName.CollisionLayer, 0u);
        Sfx.Play("rope_cut", middle, 2f, .7f);
        Sfx.Play("bridge_fall", middle, -12f, 1.7f);
        VaultKit.Shatter(GetParent(), middle, new Color("8a6142"), 26, 5f);
        VaultKit.Shatter(GetParent(), middle, new Color("e2cfa4"), 14, 4f);
        // The ends whip back to where they grow.
        foreach (var half in _halves)
        {
            var tween = CreateTween().SetParallel();
            tween.TweenProperty(half, "scale", Vector3.One * .34f, .55f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(half, "rotation:z", half == _halves[0] ? .35f : -.35f, .8f).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
        }
        Door.Parted();
        return true;
    }
}
