using System.Collections.Generic;
using Godot;

namespace HeroQuest.Player;

/// <summary>
/// Plays the arms (and optionally the torso) of a clip over whatever the AnimationPlayer is doing.
/// Weapon carries, sheathing, throwing and drawing the bow run here, on top of the walk, run and
/// strafe cycles. Both arms hang from the same chest, so two-handed grips stay exact.
/// </summary>
public partial class UpperBody : SkeletonModifier3D
{
    public enum Mask { None, RightArm, LeftArm, Arms, Torso }

    private static readonly string[] Names =
    {
        "Spine", "Chest", "UpperChest", "Neck", "Head",
        "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand", "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand",
    };

    public AnimationPlayer Source { get; set; }
    public string Clip { get; private set; } = "";
    /// <summary>Clip seconds.</summary>
    public float Time { get; set; }
    /// <summary>Set to freeze the clip at Time (a drawn bow, a throw being aimed).</summary>
    public bool Pinned { get; set; }
    public float Speed { get; set; } = 1f;

    private Mask _mask;
    private float _blend = .15f, _fade = 1f, _fadeTime = .1f;
    private Animation _animation;
    private readonly int[] _bone = new int[Names.Length], _track = new int[Names.Length];
    private readonly float[] _weight = new float[Names.Length];
    private readonly Quaternion[] _from = new Quaternion[Names.Length], _last = new Quaternion[Names.Length];
    private readonly Dictionary<string, int[]> _tracks = new();
    private bool _bound;

    /// <summary>Start a clip, or keep it running if it already is. blend covers the change of clip and of mask.</summary>
    public void Play(string clip, Mask mask, float blend = .16f, float speed = 1f, bool restart = false)
    {
        _mask = mask;
        _blend = Mathf.Max(.01f, blend);
        Speed = speed;
        if (Clip == clip && !restart || Source == null || !Source.HasAnimation(clip)) return;
        Pinned = false;
        if (_bound) _last.CopyTo(_from, 0);
        _fade = 0f;
        _fadeTime = _blend;
        Clip = clip;
        Time = 0f;
        _animation = Source.GetAnimation(clip);
        TracksOf(clip).CopyTo(_track, 0);
    }

    /// <summary>Hand the arms back to the full-body clip.</summary>
    public void Release(float blend = .14f)
    {
        _mask = Mask.None;
        _blend = Mathf.Max(.01f, blend);
    }

    private int[] TracksOf(string clip)
    {
        if (_tracks.TryGetValue(clip, out var found)) return found;
        found = new int[Names.Length];
        System.Array.Fill(found, -1);
        var animation = Source.GetAnimation(clip);
        for (int t = 0; t < animation.GetTrackCount(); t++)
        {
            if (animation.TrackGetType(t) != Animation.TrackType.Rotation3D) continue;
            int i = System.Array.IndexOf(Names, animation.TrackGetPath(t).GetConcatenatedSubNames().ToString());
            if (i >= 0) found[i] = t;
        }
        return _tracks[clip] = found;
    }

    private bool Covers(int i) => _mask switch
    {
        Mask.Torso => true,
        Mask.Arms => i >= 5,
        Mask.RightArm => i is >= 5 and <= 8,
        Mask.LeftArm => i >= 9,
        _ => false,
    };

    public override void _ProcessModificationWithDelta(double delta)
    {
        var skeleton = GetSkeleton();
        if (skeleton == null) return;
        if (!_bound)
        {
            _bound = true;
            for (int i = 0; i < Names.Length; i++)
            {
                _bone[i] = skeleton.FindBone(Names[i]);
                _from[i] = _last[i] = skeleton.GetBonePoseRotation(_bone[i]).Normalized();
            }
        }
        float dt = (float)delta;
        if (_animation == null) return;
        if (!Pinned) Time += dt * Speed;
        float length = (float)_animation.Length;
        float at = _animation.LoopMode == Animation.LoopModeEnum.Linear ? Mathf.PosMod(Time, length) : Mathf.Clamp(Time, 0f, length);
        _fade = Mathf.Min(1f, _fade + dt / _fadeTime);
        float mix = Mathf.SmoothStep(0f, 1f, _fade);
        for (int i = 0; i < Names.Length; i++)
        {
            bool covered = Covers(i) && _track[i] >= 0;
            float before = _weight[i];
            _weight[i] = Mathf.MoveToward(before, covered ? 1f : 0f, dt / _blend);
            if (_weight[i] <= 0f) continue;
            if (_track[i] >= 0)
            {
                var pose = _animation.RotationTrackInterpolate(_track[i], at).Normalized();
                // Joining from the full-body clip: the weight already blends, no need to fade between clips.
                if (before <= 0f) _from[i] = pose;
                _last[i] = mix < 1f ? _from[i].Slerp(pose, mix).Normalized() : pose;
            }
            var under = skeleton.GetBonePoseRotation(_bone[i]).Normalized();
            skeleton.SetBonePoseRotation(_bone[i], under.Slerp(_last[i], Mathf.SmoothStep(0f, 1f, _weight[i])));
        }
    }
}
