using Godot;
using HeroQuest.Combat;

namespace HeroQuest.Player;

/// <summary>
/// Runs right before the limb TwoBoneIK3D while climbing. The climb clips are authored
/// against a flat wall; this reads the animated hand and boot positions, casts them onto the
/// real rock along the wall normal and moves the IK targets (plus elbow/knee poles) there,
/// so hands and boots touch bumpy or slanted surfaces instead of sinking into them.
/// </summary>
public partial class ClimbContact : SkeletonModifier3D
{
    private readonly record struct Limb(string End, string Root, float Clearance, int Side, bool Arm);

    private static readonly Limb[] Limbs =
    {
        new("LeftHand", "LeftUpperArm", 0.09f, 1, true),
        new("RightHand", "RightUpperArm", 0.09f, -1, true),
        new("LeftFoot", "LeftUpperLeg", 0.11f, 1, false),
        new("RightFoot", "RightUpperLeg", 0.11f, -1, false),
    };

    /// <summary>0 = animation only, 1 = limbs fully placed on the surface.</summary>
    public float Weight { get; set; }
    public Vector3 WallNormal { get; set; } = Vector3.Back;
    /// <summary>The hero's right along the wall (world space).</summary>
    public Vector3 WallRight { get; set; } = Vector3.Right;

    public Node3D[] Targets { get; } = new Node3D[4];
    public Node3D[] Poles { get; } = new Node3D[4];
    private readonly int[] _end = new int[4], _root = new int[4];

    public override void _Ready()
    {
        for (int i = 0; i < 4; i++)
        {
            Targets[i] = new Node3D { Name = Limbs[i].End + "Target", TopLevel = true };
            Poles[i] = new Node3D { Name = Limbs[i].End + "Pole", TopLevel = true };
            AddChild(Targets[i]);
            AddChild(Poles[i]);
        }
    }

    public static (string Root, string Middle, string End)[] Chains =>
        new[]
        {
            ("LeftUpperArm", "LeftLowerArm", "LeftHand"), ("RightUpperArm", "RightLowerArm", "RightHand"),
            ("LeftUpperLeg", "LeftLowerLeg", "LeftFoot"), ("RightUpperLeg", "RightLowerLeg", "RightFoot"),
        };

    public override void _ProcessModificationWithDelta(double delta)
    {
        var skeleton = GetSkeleton();
        if (skeleton == null)
            return;
        var toWorld = skeleton.GlobalTransform;
        var space = skeleton.GetWorld3D().DirectSpaceState;
        var n = WallNormal;
        for (int i = 0; i < 4; i++)
        {
            var limb = Limbs[i];
            if (_end[i] == 0)
            {
                _end[i] = skeleton.FindBone(limb.End) + 1;
                _root[i] = skeleton.FindBone(limb.Root) + 1;
            }
            if (_end[i] <= 0 || _root[i] <= 0)
                continue;
            // This modifier runs first, so these are the animated (pre-IK) positions.
            var animated = toWorld * skeleton.GetBoneGlobalPose(_end[i] - 1).Origin;
            var root = toWorld * skeleton.GetBoneGlobalPose(_root[i] - 1).Origin;
            var target = animated;
            if (Weight > 0.001f)
            {
                var ray = PhysicsRayQueryParameters3D.Create(animated + n * 0.45f, animated - n * 0.6f, Layers.World);
                var hit = space.IntersectRay(ray);
                if (hit.Count > 0)
                    target = animated.Lerp((Vector3)hit["position"] + n * limb.Clearance, Weight);
            }
            Targets[i].GlobalPosition = target;
            // Elbows out and down, knees out and away from the rock.
            var outward = -WallRight * limb.Side;
            Poles[i].GlobalPosition = limb.Arm
                ? root + outward * 0.5f + n * 0.25f + Vector3.Down * 0.35f
                : root + outward * 0.3f + n * 0.6f + Vector3.Down * 0.2f;
        }
    }
}
