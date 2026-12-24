using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.World.Island;

/// <summary>
/// An opening that somebody has filled up with bricks. The greatsword breaks it in two blows, everything else only
/// makes the mortar trickle. If there is a fire behind it, its light comes through the joints. It stays broken.
/// </summary>
public partial class BrickWall : StaticBody3D, IHittable, INamed
{
    public string Id = "";
    /// <summary>One mesh for every brick, and where it sits.</summary>
    public Mesh[] Bricks;
    public Vector3[] Where;
    public Vector2 Size = new(3.6f, 4f);
    /// <summary>The colour of the light behind it. Black: nothing shines there.</summary>
    public Color Glow = Colors.Black;

    /// <summary>The blow that breaks it.</summary>
    public System.Action Fell;
    public Color Dust = new("96594a");

    public bool Broken { get; private set; }
    public string Label => "Brick Wall";
    private float _left = 4f, _time;
    private readonly System.Collections.Generic.List<MeshInstance3D> _bricks = new();
    private MeshInstance3D _light;
    private ShaderMaterial _fire;
    private OmniLight3D _spill;
    private bool _told;

    public override void _Ready()
    {
        AddToGroup("noclimb");
        AddToGroup("hittable");
        (CollisionLayer, CollisionMask) = (Layers.World | Layers.Hittable, 0);
        Broken = GameState.Done.Contains(Id);
        if (Glow != Colors.Black)
        {
            _fire = VaultKit.Pigment(Glow, 2.4f);
            AddChild(_light = new MeshInstance3D { Mesh = new QuadMesh { Size = Size, Material = _fire }, Position = new Vector3(0, Size.Y / 2f, -.12f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            _spill = VaultKit.Light(this, new Vector3(0, 1.5f, 1.3f), Glow, 9f, 1.7f);
        }
        if (Broken) { Rubble(); return; }
        for (int i = 0; i < Bricks.Length; i++)
        {
            var brick = new MeshInstance3D { Mesh = Bricks[i], Position = Where[i], VisibilityRangeEnd = 260f };
            AddChild(brick);
            _bricks.Add(brick);
        }
        VaultKit.Box(this, new Vector3(Size.X, Size.Y, .45f), Vector3.Up * Size.Y / 2f);
    }

    /// <summary>What is left: the lowest row, half of it, and bricks to both sides.</summary>
    private void Rubble()
    {
        CollisionLayer = 0;
        if (_light != null) _light.Visible = false;
        if (_spill != null) _spill.Visible = false;
        var dice = new RandomNumberGenerator { Seed = 11 };
        for (int i = 0; i < 16 && i < Bricks.Length; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            AddChild(new MeshInstance3D
            {
                Mesh = Bricks[i], Position = new Vector3(side * dice.RandfRange(.95f, 1.5f), dice.RandfRange(-.02f, .12f), dice.RandfRange(-1.6f, 1.2f)),
                Rotation = new Vector3(dice.RandfRange(-.3f, .3f), dice.RandfRange(0f, 6f), dice.RandfRange(-.3f, .3f)), VisibilityRangeEnd = 120f,
            });
        }
        SetProcess(false);
    }

    public bool TakeHit(in HitInfo hit)
    {
        if (Broken) return false;
        var at = GlobalPosition + Vector3.Up * 1.5f;
        if (hit.Weapon != WeaponId.Greatsword)
        {
            Sfx.Play("arrow_stone", at);
            if (!_told) DungeonDirector.Hud(this)?.Whisper("Mortar trickles from the joints. This wall wants a heavier blow.");
            _told = true;
            return false;
        }
        _left -= hit.Damage;
        Fx.Dust(GetParent(), at, 1.6f);
        VaultKit.Shatter(GetParent(), at, Dust, 26, 5f);
        DungeonDirector.Rumble(this, .22f, 20f);
        if (_left > 0f)
        {
            Sfx.Play("wall_break", at, -5f, 1.25f);
            foreach (var brick in _bricks) brick.Position += new Vector3((float)GD.RandRange(-.03, .03), 0, -(float)GD.RandRange(0, .11));
            return true;
        }
        Broken = true;
        GameState.Finish(Id);
        Fell?.Invoke();
        Sfx.Play("wall_break", at);
        for (int i = 0; i < 4; i++) VaultKit.Shatter(GetParent(), at + new Vector3((i - 1.5f) * .6f, .4f, 0), new Color(i % 2 == 0 ? "7c4a3e" : "6f6a62"), 24, 6f);
        // The bricks fly into the tunnel.
        foreach (var brick in _bricks)
        {
            var away = new Vector3((float)GD.RandRange(-1.4, 1.4), 0, -(float)GD.RandRange(.6, 3.4));
            var fly = brick.CreateTween().SetParallel();
            float time = .4f + brick.Position.Y * .1f;
            fly.TweenProperty(brick, "position:x", brick.Position.X + away.X, time);
            fly.TweenProperty(brick, "position:z", away.Z, time);
            fly.TweenProperty(brick, "position:y", 0f, time).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            fly.TweenProperty(brick, "rotation", new Vector3((float)GD.RandRange(-4, 4), (float)GD.RandRange(-3, 3), 0), time);
            fly.Chain().TweenProperty(brick, "scale", Vector3.One * .01f, .5f).SetDelay(1.4f);
            fly.Chain().TweenCallback(Callable.From(brick.QueueFree));
        }
        SetDeferred(PropertyName.CollisionLayer, 0u);
        var later = CreateTween();
        later.TweenInterval(.9f);
        later.TweenCallback(Callable.From(() => { Music.Sting("solved"); Rubble(); }));
        return true;
    }

    /// <summary>The fire behind the wall is a real one.</summary>
    public override void _Process(double delta)
    {
        if (_fire == null) return;
        _time += (float)delta;
        float flicker = 1f + .13f * Mathf.Sin(_time * 7.3f) + .09f * Mathf.Sin(_time * 12.7f) + .16f * Mathf.Sin(_time * 1.1f);
        _fire.SetShaderParameter("glow", 2.3f * flicker);
        _spill.LightEnergy = 1.7f * flicker;
    }
}
