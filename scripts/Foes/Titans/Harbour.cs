using System.Collections.Generic;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;

namespace HeroQuest.Foes;

/// <summary>
/// The Harbourmaster: a wreck on the beach that has legs. Left claw, right claw, both, and then they are stuck in the
/// sand. After that it pulls itself into the wreck and sends three jets of water over the beach. They always start on
/// the hero's left. Rocks stop them, and so does a jump at the right moment.
/// </summary>
public partial class Harbour : Titan
{
    // [texts]
    public override string Epithet => "who still collects his toll";
    public override string Farewell => "The beach is a beach again.";
    // [/texts]
    public override string Trophy => "harbour_lamp";
    public override Pickup.Treasure Vessel => Pickup.Treasure.BreathVessel;
    public override string Theme => "keeper";
    public override Vector3 LockPoint => Look.Bone("Head");

    private static readonly Verse Claws = new(0f, 11f, 1.6f, "ClawL", "ClawR", "Both"), Jets = new(0f, 60f, 1.2f, "Hide", "Hidden");
    private const float Long = 27f, Wide = 62f, High = .8f;
    private Node3D _jet;
    private bool _wet;

    /// <summary>Seconds for one jet from left to right, and between the starts of two of them.</summary>
    private float Sweep => Stage > 0 ? 1.75f : 2.3f;
    private const float Every = 2.6f, Before = .7f;

    protected override void Anatomy()
    {
        Limb("ClawL", 1.35f, 1f);
        Limb("ClawR", 1.35f, 1f);
        Limb("Head", 1.3f, 1f);
        Limb("Hips", 2.3f, .5f);
        Limb("Back", 2.6f, 0f);
    }

    protected override float ShareOf(Part part, in HitInfo hit) => Now is { Clip: "Hide" or "Hidden" } ? 0f : base.ShareOf(part, hit);

    protected override Verse Choose(float far) => Verses % 2 == 1 ? Jets : far <= Claws.Far ? Claws : null;

    protected override Vector3 Target(Blow blow) => blow.Clip switch
    {
        "ClawL" or "ClawR" => Look.Bone(blow.Clip) with { Y = GlobalPosition.Y } + Facing * .8f,
        _ => base.Target(blow),
    };

    protected override void During(Blow blow, float t, float dt)
    {
        if (blow.Clip != "Hidden") return;
        if (t < Before) { Face(ToHero, dt, 3f); return; }
        float now = (t - Before) % Every;
        int round = (int)((t - Before) / Every);
        if (round > 2 || now > Sweep) { Dry(); return; }
        if (_jet == null)
        {
            _wet = false;
            Sfx.Play("whistler_shoot", LockPoint, 4f, .5f);
            Sfx.Play("splash", LockPoint, 2f, .7f);
            GetParent().AddChild(_jet = Beam());
        }
        // Seen from the hero, from the left to the right.
        float turn = Mathf.Lerp(-Wide, Wide, now / Sweep);
        var way = Facing.Rotated(Vector3.Up, Mathf.DegToRad(turn));
        var from = GlobalPosition + way * (Kind.Radius + .6f) + Vector3.Up * High;
        // Along the ground: the beach is not even.
        var ahead = GlobalPosition + way * 14f;
        if (World.Island.Land.Current is { } land) way = (way + Vector3.Up * Mathf.Clamp((land.HeightAt(ahead.X, ahead.Z) + High - from.Y) / 14f, -.25f, .25f)).Normalized();
        var ray = PhysicsRayQueryParameters3D.Create(from, from + way * Long, Layers.World, new() { GetRid() });
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(ray);
        float far = hit.Count > 0 ? from.DistanceTo((Vector3)hit["position"]) : Long;
        _jet.GlobalTransform = new Transform3D(Basis.LookingAt(way, Vector3.Up) * Basis.FromScale(new Vector3(1f, 1f, far)), from);
        if (Mathf.PosMod(t, .07f) < dt) VaultKit.Shatter(GetParent(), from + way * far, new Color("c9f4ff"), 7, 4f, true);
        if (_wet || !HeroAlive || Hero.Evading) return;
        var d = Hero.GlobalPosition - from;
        float along = d.Dot(way);
        if (along < 0f || along > far + .4f) return;
        var at = from + way * along;
        if (Flat(Hero.GlobalPosition - at).Length() > .7f || Hero.GlobalPosition.Y > at.Y + .45f || Hero.GlobalPosition.Y < at.Y - 1.9f) return;
        _wet = true;
        Smite(1, 11f, true, Hero.GlobalPosition - Flat(way) * 2f);
    }

    protected override void Ends(Blow blow) => Dry();

    private void Dry()
    {
        _jet?.QueueFree();
        _jet = null;
    }

    private static Mesh _water;
    /// <summary>One metre long: it is stretched to the length it needs.</summary>
    private static Node3D Beam()
    {
        _water ??= new CylinderMesh
        {
            TopRadius = .5f, BottomRadius = .26f, Height = 1f, RadialSegments = 10, Rings = 1, CapTop = false, CapBottom = false,
            Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(.72f, .95f, 1f, .72f), CullMode = BaseMaterial3D.CullModeEnum.Disabled },
        };
        var root = new Node3D { Name = "Jet" };
        root.AddChild(new MeshInstance3D { Mesh = _water, Position = new Vector3(0, 0, -.5f), RotationDegrees = new Vector3(-90, 0, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        root.AddChild(new MeshInstance3D { Mesh = _water, Position = new Vector3(0, 0, -.5f), RotationDegrees = new Vector3(-90, 0, 0), Scale = new Vector3(.5f, 1f, .5f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        return root;
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        if (_jet != null && IsInstanceValid(_jet)) _jet.QueueFree();
    }
}
