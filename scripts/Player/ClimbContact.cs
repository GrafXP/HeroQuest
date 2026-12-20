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
        new("LeftFoot", "LeftUpperLeg", 0.165f, 1, false),
        new("RightFoot", "RightUpperLeg", 0.165f, -1, false),
    };

    public string Clip { get; set; } = "";
    public float Phase { get; set; }
    private static readonly float[] Offset = { 0f, .5f, .37f, .87f };
    private readonly Vector3?[] _holds = new Vector3?[4];
    public void Release() => System.Array.Clear(_holds);

    private float Clearance(int i)
    {
        // Same stance interval as climb() in build_hero.py. No holds in flight.
        if (Clip == "ClimbIdle") return 0;
        if (Clip == "ClimbJump") return Mathf.Sin(Mathf.Pi * Mathf.Min(1, Phase / .75f));
        if (!Clip.StartsWith("Climb")) return 1;
        float support = i < 2 ? .64f : .67f;
        float u = Mathf.Max(0, (Phase + Offset[i]) % 1 - support) / (1 - support);
        float reach = Mathf.Sin(Mathf.Pi * u);
        return reach * reach;
    }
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

    private static Vector3 KneePole(Vector3 hip, Vector3 ankle, Vector3 outward, Vector3 normal)
    {
        // Work in the plane of the bend, including when the wall slopes. Keep
        // the lateral component orthogonal to forward so neither leg can flip
        // back when the boot is high or crossing under the body.
        var axis = (ankle - hip).Normalized();
        var forward = (-normal).Slide(axis).Normalized();
        var outside = outward.Slide(axis).Slide(forward).Normalized();
        float flex = 1f - Mathf.SmoothStep(.33f, .76f, hip.DistanceTo(ankle));
        return hip + forward * .55f + outside * (.48f + .62f * flex);
    }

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
            float release = Clearance(i);
            var ray = PhysicsRayQueryParameters3D.Create(animated + n * .45f, animated - n * .6f, Layers.World);
            var hit = space.IntersectRay(ray);
            if (hit.Count > 0)
            {
                var contact = (Vector3)hit["position"] + n * limb.Clearance;
                var anchor = _holds[i] ?? contact;
                // Preserve the grip through body sway, yielding near ledges and on direction changes.
                float slip = Mathf.SmoothStep(.075f, .22f, anchor.DistanceTo(contact));
                anchor = anchor.Lerp(contact, slip);
                _holds[i] = release < .04f ? anchor : null;
                target = anchor.Lerp(contact + n * (limb.Arm ? .112f : .145f), release);
            }
            else _holds[i] = null;
            Targets[i].GlobalPosition = target;
            // The normal points out of the cliff. Elbows fold toward it, but
            // the knee pole belongs on the opposite side of the hip-ankle line.
            var outward = -WallRight * limb.Side;
            Poles[i].GlobalPosition = limb.Arm
                ? root + outward * 0.5f + n * 0.25f + Vector3.Down * 0.35f
                : KneePole(root, target, outward, n);
        }
    }
}
