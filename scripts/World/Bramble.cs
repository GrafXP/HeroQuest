using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.World.Island;
using static HeroQuest.World.Painter;

namespace HeroQuest.World;

/// <summary>A dry hedge of thorns that blocks the way. Blades get caught in it, fire does not.</summary>
public partial class Bramble : StaticBody3D, IHittable, INamed, IBurns, IFire
{
    [Export] public float Width = 3f, Height = 2.2f;

    public string Label => "Thorns";
    public bool Burning { get; private set; }
    public bool CanBurn => !Burning;
    public Vector3 Hearth => GlobalPosition;
    public float Reach => 5f;
    public Vector3 Tinder => GlobalPosition + Vector3.Up * 1.1f;
    public float Touch => 1.15f + Width * .3f;

    private MeshInstance3D _thorns;
    private OmniLight3D _light;
    private float _time;
    private bool _told;

    public override void _EnterTree() => Fires.Add(this);
    public override void _ExitTree() => Fires.Remove(this);

    public override void _Ready()
    {
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("noclimb");
        AddToGroup("hittable");
        AddToGroup(IBurns.Group);
        var paint = new Painter(41 + (int)(Width * 10));
        Color wood = Paint("4d3a2f"), dry = Paint("8a6f45"), leaf = Paint("7b6a35");
        for (int i = 0; i < (int)(Width * 11); i++)
        {
            // Long arched canes from the ground on one side to the other.
            float x = paint.Range(-Width / 2f, Width / 2f), z = paint.Range(-.4f, .4f), over = paint.Range(-1.1f, 1.1f), high = paint.Range(.6f, 1f) * Height;
            var last = new Vector3(x, -.1f, z);
            for (int k = 1; k <= 5; k++)
            {
                float t = k / 5f;
                var p = new Vector3(Mathf.Clamp(x + over * t, -Width / 2f - .2f, Width / 2f + .2f), high * Mathf.Sin(t * 2.5f), z + paint.Range(-.16f, .16f) - z * t * .6f);
                paint.Shaft(last, p, .03f, .022f, i % 3 == 0 ? dry : wood, 5);
                for (int n = 0; n < 2; n++)
                {
                    var at = last.Lerp(p, paint.Range(.2f, .8f));
                    var d = new Vector3(paint.Range(-1, 1), paint.Range(-.3f, 1), paint.Range(-1, 1)).Normalized() * .13f;
                    paint.Shaft(at, at + d, .012f, 0f, dry, 3);
                }
                if (paint.Pick(3) == 0) paint.Clump(p, paint.Range(.08f, .16f), leaf * paint.Range(.7f, 1.1f), 5);
                last = p;
            }
        }
        AddChild(_thorns = new MeshInstance3D { Mesh = paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") }) });
        AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Width, Height, .8f) }, Position = Vector3.Up * Height / 2f });
        SetProcess(false);
    }

    public bool TakeHit(in HitInfo hit)
    {
        Sfx.Play("swing_light", Tinder, -4f, .7f);
        if (!_told && !Burning && DungeonDirector.Hero(this) is { } hero)
        {
            _told = true;
            hero.Remark("Dry as tinder, and tougher than the blade.", true);
        }
        return true;
    }

    public void Ignite()
    {
        if (Burning) return;
        Burning = true;
        Sfx.Play("torch_light", Tinder, 4f, .8f);
        SoundLoop.On(this, "fire", 1.6f, Vector3.Up);
        int n = Mathf.CeilToInt(Width / .9f);
        for (int i = 0; i < n; i++)
        {
            var fire = Campfire.Flames(1.25f);
            fire.Position = new Vector3((i + .5f) / n * Width - Width / 2f, .3f, 0);
            AddChild(fire);
        }
        _light = VaultKit.Light(this, Vector3.Up * 1.4f, VaultKit.Flame, 12f, 4f);
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        const float burn = 2.8f;
        float t = Mathf.Min(1f, _time / burn);
        _light.LightEnergy = 4f * (1f - t * t) * (1f + .15f * Mathf.Sin(_time * 21f));
        _thorns.Scale = new Vector3(1f, 1f - .8f * t * t, 1f - .3f * t);
        if (_time < burn) return;
        SetProcess(false);
        VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * .3f, new Color("2c2624"), 26, 2.6f);
        Fx.Dust(GetParent(), GlobalPosition + Vector3.Up * .1f, 1.5f);
        QueueFree();
    }
}
