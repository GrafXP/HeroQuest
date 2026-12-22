using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>Stands upright in front of its doorway until its ropes are cut. The node is the hinge; lowered, it reaches along local -Z.</summary>
public partial class Drawbridge : Node3D, IMechanism
{
    [Export] public float Length = 10f;
    [Export] public float Width = 3.6f;

    public bool IsDown { get; private set; }
    private AnimatableBody3D _deck;

    public override void _Ready()
    {
        AddToGroup("noclimb");
        _deck = new AnimatableBody3D { CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = false, Rotation = new Vector3(Mathf.Pi / 2f, 0, 0) };
        AddChild(_deck);
        VaultKit.Box(_deck, new Vector3(Width, .35f, Length), new Vector3(0, -.175f, -Length / 2f));
        var plank = new[] { VaultKit.Pigment(new Color("7a5232")), VaultKit.Pigment(new Color("5f3e27")) };
        var iron = VaultKit.Pigment(new Color("4a4b59"), polish: .5f);
        var brass = VaultKit.Pigment(new Color("d99a3a"), polish: .9f);
        void Part(Vector3 size, Vector3 at, Material paint) =>
            _deck.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = paint }, Position = at });
        int planks = Mathf.RoundToInt(Length / .5f);
        float each = Length / planks;
        for (int i = 0; i < planks; i++)
            Part(new Vector3(Width - .1f, .22f + .03f * (i % 3), each - .03f), new Vector3(0, -.14f, -(i + .5f) * each), plank[i % 2]);
        foreach (float s in new[] { -1f, 1f })
        {
            Part(new Vector3(.24f, .4f, Length), new Vector3(s * (Width / 2f - .1f), -.17f, -Length / 2f), iron);
            for (float z = .6f; z < Length; z += 1.8f)
                Part(new Vector3(.3f, .12f, .3f), new Vector3(s * (Width / 2f - .1f), .05f, -z), brass);
        }
        foreach (float z in new[] { .25f, Length * .5f, Length - .25f })
            Part(new Vector3(Width, .12f, .3f), new Vector3(0, -.32f, -z), iron);
    }

    public void Set(bool on)
    {
        if (!on || IsDown) return;
        IsDown = true;
        var tween = CreateTween();
        tween.SetProcessMode(Tween.TweenProcessMode.Physics);
        tween.TweenProperty(_deck, "rotation:x", 0f, 1.7f).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
        // The first contact comes at 4/11 of a bounce curve.
        var land = CreateTween();
        land.TweenInterval(1.7f * 4f / 11f);
        land.TweenCallback(Callable.From(() =>
        {
            var tip = ToGlobal(new Vector3(0, 0, -Length));
            Sfx.Play("bridge_fall", tip);
            Fx.Dust(GetParent(), tip, 2.2f);
            DungeonDirector.Rumble(this, .3f, 40f);
        }));
    }
}
