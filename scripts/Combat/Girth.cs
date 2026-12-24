using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace HeroQuest.Combat;

/// <summary>
/// How much room the body of an enemy takes, as it stands at this moment. The shapes with which enemies walk are thin
/// pillars; heads, bent backs and bellies reach out of them. This measures the model itself: for every bone of the body
/// the outermost points of its skin. Arms, claws and weapons do not count, they are meant to reach the hero.
/// </summary>
public sealed class Girth
{
    /// <summary>By model. The points are worked out in the background, which takes some hundredths of a second.</summary>
    private static readonly Dictionary<string, Task<(int Bone, Vector3[] Points)[]>> Known = new();
    private static readonly string[] Trunk = { "hips", "spine", "chest", "back", "neck", "head", "mantle", "crown", "stem", "mane", "jaw", "hump", "belly", "skirt", "bell", "yoke" };
    private static readonly string[] Whole = { "top", "low", "rear", "throat" };
    /// <summary>Half as wide as the hero, on both sides of the line to him.</summary>
    private const float Lane = .34f;

    private readonly Skeleton3D _bones;
    private readonly (int Bone, Vector3[] Points)[] _parts;

    private Girth(Skeleton3D bones, (int, Vector3[])[] parts) => (_bones, _parts) = (bones, parts);

    private static readonly HashSet<ulong> Met = new();

    /// <summary>Begins to measure the kind of this enemy unless it is known already. True if that took any work.</summary>
    public static bool Learn(Node3D enemy)
    {
        if (!Met.Add(enemy.GetInstanceId())) return false;
        int known = Known.Count;
        Of(enemy, out _);
        return Known.Count > known;
    }

    /// <summary>The measure of this enemy. Null if it has no bones, or if it is not worked out yet: then ready is false.</summary>
    public static Girth Of(Node3D enemy, out bool ready)
    {
        ready = true;
        var bones = enemy.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().FirstOrDefault();
        if (bones == null) return null;
        var meshes = bones.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => m.Mesh is ArrayMesh && m.Skin != null).ToArray();
        if (meshes.Length == 0) return null;
        string key = meshes[0].Mesh.ResourcePath + bones.GetBoneCount();
        if (!Known.TryGetValue(key, out var parts))
        {
            ulong from = Time.GetTicksUsec();
            var skins = meshes.SelectMany(mesh => Read(bones, mesh)).ToArray();
            Known[key] = parts = Task.Run(() => Measure(skins));
            Took = Mathf.Max(Took, (Time.GetTicksUsec() - from) / 1000f);
        }
        ready = parts.IsCompleted;
        return !parts.IsCompletedSuccessfully || parts.Result.Length == 0 ? null : new Girth(bones, parts.Result);
    }

    /// <summary>The longest time that a measurement has held up the game so far, in milliseconds. For the tests.</summary>
    public static float Took { get; private set; }

    private static bool Counts(string bone)
    {
        bone = bone.ToLowerInvariant();
        // The upper parts of an insect's legs belong to its body: nobody stands between them.
        return Whole.Contains(bone) || Trunk.Any(bone.StartsWith) || bone.StartsWith("up") && bone.Length <= 4;
    }

    /// <summary>One surface of a model: its corners, the four bones that move each of them, and how those are bound. Bones that do not count are -1.</summary>
    private sealed record Hide(Vector3[] At, int[] Who, float[] Much, int[] Bone, Transform3D[] Pose);

    private static IEnumerable<Hide> Read(Skeleton3D bones, MeshInstance3D mesh)
    {
        var binds = mesh.Skin;
        int count = binds.GetBindCount();
        var bone = new int[count];
        var pose = new Transform3D[count];
        for (int i = 0; i < count; i++)
        {
            int known = binds.GetBindBone(i) is >= 0 and var given ? given : bones.FindBone(binds.GetBindName(i));
            bone[i] = known >= 0 && Counts(bones.GetBoneName(known)) ? known : -1;
            pose[i] = binds.GetBindPose(i);
        }
        for (int s = 0; s < mesh.Mesh.GetSurfaceCount(); s++)
        {
            var data = mesh.Mesh.SurfaceGetArrays(s);
            var hide = new Hide(data[(int)Mesh.ArrayType.Vertex].AsVector3Array(), data[(int)Mesh.ArrayType.Bones].AsInt32Array(), data[(int)Mesh.ArrayType.Weights].AsFloat32Array(), bone, pose);
            if (hide.At.Length > 0 && hide.Who.Length >= hide.At.Length) yield return hide;
        }
    }

    /// <summary>Of every bone only the points that stick out in one of 26 directions. Nothing in here touches the scene.</summary>
    private static (int, Vector3[])[] Measure(Hide[] hides)
    {
        var skin = new Dictionary<int, List<Vector3>>();
        foreach (var hide in hides)
        {
            int each = hide.Who.Length / hide.At.Length;
            for (int v = 0; v < hide.At.Length; v++)
            {
                int best = 0;
                for (int k = 1; k < each; k++) if (hide.Much[v * each + k] > hide.Much[v * each + best]) best = k;
                int bind = hide.Who[v * each + best];
                if (bind >= hide.Bone.Length || hide.Bone[bind] < 0) continue;
                if (!skin.TryGetValue(hide.Bone[bind], out var list)) skin[hide.Bone[bind]] = list = new List<Vector3>();
                list.Add(hide.Pose[bind] * hide.At[v]);
            }
        }
        var ways = new List<Vector3>();
        for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) if (x != 0 || y != 0 || z != 0) ways.Add(new Vector3(x, y, z).Normalized());
        return skin.Select(p =>
        {
            var middle = p.Value.Aggregate(Vector3.Zero, (a, b) => a + b) / p.Value.Count;
            // A horn or a tuft does not make a body wider: a little less than the very tips.
            return (p.Key, ways.Select(w => p.Value.MaxBy(q => q.Dot(w))).Distinct().Select(q => middle + (q - middle) * .9f).ToArray());
        }).ToArray();
    }

    /// <summary>How far the body reaches from the middle of the enemy in this direction, between the hero's feet and his head.</summary>
    public float Reach(Vector3 middle, Vector3 way, float feet)
    {
        var frame = _bones.GlobalTransform;
        var side = new Vector3(way.Z, 0, -way.X);
        float far = 0f;
        foreach (var (bone, points) in _parts)
        {
            var pose = frame * _bones.GetBoneGlobalPose(bone);
            foreach (var point in points)
            {
                var p = pose * point - middle;
                float high = p.Y + middle.Y - feet;
                if (high < .1f || high > 1.72f || Mathf.Abs(p.Dot(side)) > Lane) continue;
                far = Mathf.Max(far, p.Dot(way));
            }
        }
        return far;
    }
}
