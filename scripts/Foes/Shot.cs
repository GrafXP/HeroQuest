using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.World;
using static HeroQuest.World.Painter;

namespace HeroQuest.Foes;

/// <summary>
/// Whatever an enemy throws, spits or beats out of its wings. A stone and a light can be sent back: the stone with a
/// raised shield, the light with a blade.
/// </summary>
public partial class Shot : Node3D
{
    private sealed record Make(float Radius, float Fall, float Life, int Damage, float Knock, Color Tone, bool Glows, float Spin);
    private static readonly Dictionary<Missile, Make> Makes = new()
    {
        [Missile.Stone] = new(.16f, 9f, 3f, 1, 3f, new Color("8b8a8d"), false, 9f),
        [Missile.Thorn] = new(.14f, 1.5f, 1.4f, 1, 2f, new Color("e0d2a0"), false, 0f),
        [Missile.Web] = new(.34f, 6f, 2.2f, 0, 0f, new Color("eceade"), false, 5f),
        [Missile.Water] = new(.24f, 3f, 1.8f, 1, 6f, new Color("9fe4f2"), true, 6f),
        [Missile.Light] = new(.26f, 0f, 6f, 1, 3f, new Color("b8ffc4"), true, 3f),
        [Missile.Ember] = new(.3f, 7f, 3f, 1, 4f, new Color("ff8a2a"), true, 7f),
        [Missile.Feather] = new(.22f, 0f, 2.2f, 1, 4f, new Color("dfe3da"), false, 14f),
        [Missile.Boulder] = new(1.25f, 11f, 5f, 2, 11f, new Color("8d8c86"), false, 4f),
    };
    private static readonly Dictionary<Missile, Mesh> Meshes = new();

    public Vector3 Velocity;
    public Missile Sort { get; private set; }
    public bool Returned { get; private set; }
    private Make _make;
    private Foe _from;
    private MeshInstance3D _mesh;
    private float _age;
    private Area3D _area;

    /// <summary>Straight at a point, or in an arc that ends there.</summary>
    public static Shot Fly(Foe from, Missile sort, Vector3 at, Vector3 to, float speed, float turn = 0f)
    {
        var make = Makes[sort];
        var way = to - at;
        float flat = new Vector2(way.X, way.Z).Length(), time = Mathf.Max(.12f, flat / speed);
        var velocity = new Vector3(way.X, 0, way.Z).Normalized().Rotated(Vector3.Up, Mathf.DegToRad(turn)) * speed;
        velocity.Y = way.Y / time + make.Fall * time / 2f;
        var shot = new Shot { Sort = sort, _make = make, _from = from, Velocity = velocity };
        from.GetParent().AddChild(shot);
        shot.GlobalPosition = at;
        shot.ResetPhysicsInterpolation();
        return shot;
    }

    public override void _Ready()
    {
        AddToGroup("shots");
        AddChild(_mesh = new MeshInstance3D { Mesh = Look(Sort), CastShadow = Sort == Missile.Boulder ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off });
        if (_make.Glows) VaultKit.Light(this, Vector3.Zero, _make.Tone, 4f, 1.1f);
        if (Sort != Missile.Light) return;
        // A blade can strike it.
        AddChild(_area = new Struck { Shot = this, CollisionLayer = Layers.Hittable, CollisionMask = 0, Monitoring = false });
        _area.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = .5f } });
    }

    private sealed partial class Struck : Area3D, IHittable, INamed
    {
        public Shot Shot;
        public string Label => IsInstanceValid(Shot._from) ? Shot._from.Label : "";
        public bool TakeHit(in HitInfo hit) => !hit.Ranged && Shot.Return(1.9f);
    }

    private static Mesh Look(Missile sort)
    {
        if (Meshes.TryGetValue(sort, out var mesh)) return mesh;
        var paint = new Painter(400 + (int)sort);
        var make = Makes[sort];
        var tone = make.Tone.SrgbToLinear();
        switch (sort)
        {
            case Missile.Thorn: paint.Shaft(new Vector3(0, 0, .22f), new Vector3(0, 0, -.32f), .045f, 0f, tone, 5); break;
            case Missile.Feather:
                paint.Shaft(new Vector3(0, 0, .5f), new Vector3(0, 0, -.7f), .035f, .012f, tone * .7f, 5);
                paint.Quad(new Vector3(-.17f, 0, .35f), new Vector3(.17f, 0, .35f), new Vector3(.05f, 0, -.68f), new Vector3(-.05f, 0, -.68f), tone);
                break;
            case Missile.Web:
                for (int i = 0; i < 9; i++) { var d = new Vector3(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 1.7f), Mathf.Sin(i * 2.4f)).Normalized() * .34f; paint.Shaft(-d, d, .03f, .012f, tone, 4); }
                paint.Boulder(Vector3.Zero, .2f, tone, 1f, 0f, 2, 7, true);
                break;
            case Missile.Boulder: paint.Boulder(Vector3.Zero, 1.25f, tone, .86f, .3f, 3, 8, true); break;
            default: paint.Boulder(Vector3.Zero, make.Radius, tone, 1f, 0f, 2, 7, true); break;
        }
        Material look = make.Glows
            ? new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = make.Tone.Lerp(Colors.White, .45f) }
            : new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
        return Meshes[sort] = paint.Bake(look);
    }

    /// <summary>Back to whoever sent it.</summary>
    private bool Return(float faster)
    {
        if (Returned || !IsInstanceValid(_from) || _from.Fallen) return false;
        Returned = true;
        _age = 0f;
        Velocity = (_from.LockPoint - GlobalPosition).Normalized() * Mathf.Max(12f, Velocity.Length() * faster);
        Sfx.Play("orb_return", GlobalPosition, -2f, 1.2f);
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _age += dt;
        if (Returned && IsInstanceValid(_from) && !_from.Fallen) Velocity = (_from.LockPoint - GlobalPosition).Normalized() * Velocity.Length();
        else if (!Returned) Velocity += Vector3.Down * _make.Fall * dt;
        // The light follows, but it turns slowly.
        var hero = DungeonDirector.Hero(this);
        if (Sort == Missile.Light && !Returned && hero is { Hearts: > 0 }) Velocity = Velocity.MoveToward((hero.GlobalPosition + Vector3.Up * 1.1f - GlobalPosition).Normalized() * Velocity.Length(), 7f * dt).Normalized() * Velocity.Length();
        var at = GlobalPosition;
        var to = at + Velocity * dt;
        if (_make.Spin > 0f) _mesh.RotateX(-_make.Spin * dt);
        if (Velocity.LengthSquared() > .01f && _make.Spin is 0f or 14f) LookAt(to + Velocity, Mathf.Abs(Velocity.Normalized().Y) > .98f ? Vector3.Right : Vector3.Up);
        var ray = PhysicsRayQueryParameters3D.Create(at, to + Velocity.Normalized() * _make.Radius, Layers.World);
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(ray);
        if (hit.Count > 0) { GlobalPosition = (Vector3)hit["position"]; Burst(true); return; }
        if (_age > _make.Life) { Burst(false); return; }
        GlobalPosition = to;
        if (Returned) { if (IsInstanceValid(_from) && _from.LockPoint.DistanceTo(to) < _from.Kind.Radius + .6f) { _from.TakeHit(new HitInfo { Source = hero, Origin = at, Direction = (Velocity with { Y = 0f }).Normalized(), Damage = 3, Knockback = 5f, Heavy = true, Ranged = true, Reflected = true, Point = to }); Burst(true); } return; }
        if (hero is not { Hearts: > 0 }) return;
        var feet = hero.GlobalPosition;
        var near = new Vector3(feet.X, Mathf.Clamp(to.Y, feet.Y + .2f, feet.Y + (hero.Crouched ? 1f : 1.6f)), feet.Z);
        if (near.DistanceTo(to) > _make.Radius + .34f || hero.Evading) return;
        var origin = feet - (Velocity with { Y = 0f }).Normalized() * 2f;
        bool guarded = hero.Guards(origin);
        if (Sort == Missile.Web) { if (!guarded) hero.Snare(3.2f); Burst(true); return; }
        if (guarded && Sort is Missile.Stone or Missile.Light && guarded && Return(1.25f)) { Sfx.Play("block", feet + Vector3.Up); return; }
        hero.ReceiveHit(new HitInfo { Source = IsInstanceValid(_from) ? _from : this, Origin = origin, Direction = (Velocity with { Y = 0f }).Normalized(), Damage = _make.Damage, Knockback = _make.Knock, Heavy = Sort == Missile.Boulder });
        Burst(true);
    }

    private void Burst(bool struck)
    {
        if (struck)
        {
            var (sound, db, pitch) = Sort switch { Missile.Water => ("splash", -4f, 1.3f), Missile.Web => ("step_grass", -2f, .7f), Missile.Light => ("orb_burst", -6f, 1.5f), Missile.Ember => ("torch_light", -2f, 1.1f), Missile.Boulder => ("wall_break", 4f, .8f), _ => ("stone_knock", -8f, 1.4f) };
            Sfx.Play(sound, GlobalPosition, db, pitch);
            VaultKit.Shatter(GetParent(), GlobalPosition, _make.Tone, Sort == Missile.Boulder ? 40 : 9, Sort == Missile.Boulder ? 7f : 3f, _make.Glows);
            if (Sort == Missile.Boulder)
            {
                Fx.Dust(GetParent(), GlobalPosition, 2.4f);
                DungeonDirector.Rumble(this, .2f, 26f);
                if (DungeonDirector.Hero(this) is { Hearts: > 0, Evading: false } hero && hero.GlobalPosition.DistanceTo(GlobalPosition) < 2.6f)
                    hero.ReceiveHit(new HitInfo { Source = this, Origin = GlobalPosition, Direction = (hero.GlobalPosition - GlobalPosition with { Y = hero.GlobalPosition.Y }).Normalized(), Damage = 1, Knockback = 8f, Heavy = true });
            }
        }
        QueueFree();
    }
}
