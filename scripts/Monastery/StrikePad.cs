using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Weights;
using HeroQuest.World;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.Monastery;

/// <summary>
/// A padded boss of brass on a pillar. Only a blow from above presses it down for good: a plunge. From below it rattles.
/// </summary>
public partial class StrikePad : StaticBody3D, IHittable, ILockable, INamed
{
    public float High = 3.2f;
    public bool Flat;
    public event System.Action Pressed;
    public Vector3 LockPoint => GlobalPosition + Vector3.Up * (High + .3f);
    public bool CanLock => !Flat;
    public string Label => "Pad";
    private Node3D _pad;
    private bool _told;

    public override void _Ready()
    {
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("noclimb");
        AddToGroup("hittable");
        AddToGroup("lockable");
        var paint = new Painter(75);
        for (float y = 0; y < High - .5f; y += .55f) paint.Block(Up(y), new Vector3(1.5f, .53f, 1.5f), Mason.Pale * paint.Range(.76f, .98f), rough: .014f);
        paint.Block(Up(High - .5f), new Vector3(1.86f, .3f, 1.86f), Mason.Slate, rough: .01f);
        var look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        AddChild(new MeshInstance3D { Mesh = paint.Bake(look) });
        AddChild(_pad = new Node3D { Position = Up(High - .2f) });
        paint.Shaft(Vector3.Zero, Up(.34f), .86f, .8f, Mason.Red, 20);
        paint.Shaft(Up(.34f), Up(.46f), .8f, .3f, Mason.Red * 1.1f, 20);
        paint.Shaft(Up(.42f), Up(.54f), .34f, .24f, Gold, 14);
        for (int i = 0; i < 10; i++) paint.Shaft(Radial(i * Tau / 10f) * .8f + Up(.2f), Radial(i * Tau / 10f) * .9f + Up(.2f), .06f, .035f, Gold, 7);
        _pad.AddChild(new MeshInstance3D { Mesh = paint.Bake(look) });
        VaultKit.Box(this, new Vector3(1.7f, High, 1.7f), Up(High / 2f));
        if (Flat) _pad.Scale = new Vector3(1.1f, .25f, 1.1f);
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (Flat) return false;
        bool above = hit.Falling && hit.Origin.Y > GlobalPosition.Y + High - 1.1f;
        if (!above)
        {
            Sfx.Play("clang", GlobalPosition + Up(High), -4f, 1.2f);
            var shake = CreateTween();
            foreach (float a in new[] { .05f, -.04f, .02f, 0f }) shake.TweenProperty(_pad, "rotation:x", a, .05f);
            if (!_told) DungeonDirector.Hud(this)?.Whisper("The pad only rattles. The blow has to come from above.");
            _told = true;
            return true;
        }
        Flat = true;
        RemoveFromGroup("lockable");
        Sfx.Play("stone_lock", GlobalPosition + Up(High), 3f);
        Sfx.Play("slam", GlobalPosition + Up(High));
        VaultKit.Shatter(GetParent(), GlobalPosition + Up(High + .4f), new Color("ffd572"), 20, 5f, true);
        DungeonDirector.Rumble(this, .2f, 30f);
        CreateTween().TweenProperty(_pad, "scale", new Vector3(1.1f, .25f, 1.1f), .25f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        Pressed?.Invoke();
        return true;
    }
}
