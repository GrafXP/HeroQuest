using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Player;
using static HeroQuest.World.Painter;

namespace HeroQuest.World;

/// <summary>
/// For the test meadow: turning it moves the time on by three hours. The clock stands still there until somebody
/// has touched the dial. Its shadow is a real one.
/// </summary>
public partial class Sundial : StaticBody3D, IHittable, INamed, IUsable
{
    public string Label => "Sundial";
    public string Prompt => "Turn the hour";
    public Vector3 Spot => GlobalPosition;
    public float Range => 2.5f;

    public override void _Ready()
    {
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("noclimb");
        AddToGroup("hittable");
        AddToGroup(IUsable.Group);
        var paint = new Painter(12);
        Color stone = Paint("a49f90"), pale = Paint("cfc7ae"), ink = Paint("142133");
        paint.Block(Vector3.Zero, new Vector3(1.05f, .22f, 1.05f), stone);
        paint.Shaft(Up(.2f), Up(.86f), .3f, .24f, stone, 8);
        paint.Shaft(Up(.84f), Up(1f), .46f, .6f, pale, 16);
        paint.Ring(Up(1.005f), .55f, .55f, ink, 24);
        paint.Ring(Up(1.01f), .55f, .05f, Gold, 24);
        for (int i = 0; i < 9; i++)
        {
            // The marks lie in the north, where the shadow falls.
            var d = Radial(-Mathf.Pi * (i + .5f) / 9f);
            var w = d.Cross(Vector3.Up) * .014f;
            paint.Quad(d * .36f - w + Up(1.012f), d * .36f + w + Up(1.012f), d * .47f + w + Up(1.012f), d * .47f - w + Up(1.012f), i == 4 ? Gold : Chalk);
        }
        paint.Face(new Vector3(-.018f, 1f, .26f), new Vector3(-.018f, 1f, -.1f), new Vector3(-.018f, 1.42f, -.1f), new Vector3(1, 1, 0), Bronze);
        paint.Face(new Vector3(.018f, 1f, .26f), new Vector3(.018f, 1f, -.1f), new Vector3(.018f, 1.42f, -.1f), new Vector3(-1, 1, 0), Bronze);
        paint.Beam(new Vector3(0, 1f, .26f), new Vector3(0, 1.42f, -.1f), .036f, .03f, Gold);
        AddChild(new MeshInstance3D { Mesh = paint.Bake(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") }) });
        VaultKit.Cylinder(this, .55f, 1.02f);
    }

    public bool CanUse(PlayerController hero) => DayNight.Of(this) is { Skipping: false };
    public void Use(PlayerController hero) => Turn();

    public bool TakeHit(in HitInfo hit)
    {
        Turn();
        return true;
    }

    private void Turn()
    {
        if (DayNight.Of(this) is not { Skipping: false } clock) return;
        clock.Running = true;
        Sfx.Play("vane_turn", GlobalPosition + Vector3.Up);
        clock.SkipTo(Mathf.Round(clock.Hour / 3f + .51f) * 3f + (Mathf.PosMod(clock.Hour, 3f) > 2.5f ? 3f : 0f), 2f);
    }
}
