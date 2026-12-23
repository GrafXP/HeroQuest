using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Core;
using HeroQuest.Wild;

namespace HeroQuest.Foes;

/// <summary>The look of an enemy: its model, its clips, and how it comes into sight. All of them share one paint, like the animals.</summary>
public sealed class Guise
{
    private static readonly Dictionary<string, PackedScene> Models = new();
    private static readonly Dictionary<float, ShaderMaterial> Inked = new();
    private static readonly StringName Coat = "coat";
    private static ShaderMaterial _plain;

    public readonly Node3D Root = new() { Name = "Visual" };
    public string Clip { get; private set; } = "";
    /// <summary>0 not to be seen, 1 completely there. Ghosts fade by it as well.</summary>
    public float Shown { get; private set; }
    public float Want = 1f;
    /// <summary>1 while the camera is inside of it: then one looks through it.</summary>
    public float Veil;
    private float _veil;

    private readonly AnimationPlayer _anim;
    private readonly Skeleton3D _bones;
    private readonly MeshInstance3D[] _meshes;
    private readonly Kind _kind;
    private readonly ShaderMaterial _ink;
    private float _drawn = -1f, _beat, _speed = 1f;
    private bool _inked, _shaded, _smooth = true;

    /// <summary>Clips that go round. All others are played once.</summary>
    private static readonly HashSet<string> Rounds = new()
    {
        "Idle", "Walk", "Run", "Gather", "Folded", "Bare", "Upside", "Shut", "Hidden", "Asleep", "Stuck", "Hang", "Climb", "Roll", "Over", "Fly", "Hover", "Glide", "Dive", "Down", "Gone",
    };

    public Guise(Kind kind, float size)
    {
        _kind = kind;
        _plain ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/wildlife.gdshader") };
        if (!Inked.TryGetValue(kind.Outline, out _ink))
            Inked[kind.Outline] = _ink = new ShaderMaterial { Shader = _plain.Shader, NextPass = ToonMaterials.CreateOutline(kind.Outline, new Color("23192b")) };
        if (!Models.TryGetValue(kind.Id, out var scene)) Models[kind.Id] = scene = GD.Load<PackedScene>($"res://assets/characters/foes/{kind.Id}.glb");
        var model = scene.Instantiate<Node3D>();
        model.RotationDegrees = new Vector3(0, 180, 0);
        Root.Scale = Vector3.One * size;
        Root.AddChild(model);
        _anim = model.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().First();
        _bones = model.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();
        _meshes = model.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().ToArray();
        foreach (var name in _anim.GetAnimationList()) _anim.GetAnimation(name).LoopMode = Rounds.Contains(name.ToString()) ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None;
        foreach (var mesh in _meshes)
        {
            mesh.MaterialOverride = _plain;
            mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        Tint(Vector3.One);
        Root.Visible = false;
    }

    public void Tint(Vector3 tone)
    {
        foreach (var mesh in _meshes) mesh.SetInstanceShaderParameter(Coat, new Vector4(tone.X, tone.Y, tone.Z, 0f));
    }

    public bool Has(string clip) => _anim.HasAnimation(clip);
    public float LengthOf(string clip) => (float)_anim.GetAnimation(clip).Length;
    /// <summary>0..1 through the current clip.</summary>
    public float Phase => _anim.CurrentAnimationLength > 0 ? (float)(_anim.CurrentAnimationPosition / _anim.CurrentAnimationLength) : 0f;
    public Vector3 Bone(string name) => _bones.GlobalTransform * _bones.GetBoneGlobalPose(_bones.FindBone(name)).Origin;

    /// <summary>Carries a bone that no clip moves to a place in the world. much: 0 at home, 1 there.</summary>
    public void Fling(string name, Vector3 to, float much)
    {
        int bone = _bones.FindBone(name);
        if (bone < 0) return;
        // The arm it hangs on moves in every picture: its way out has to be found again each time the clip has moved.
        if (!_flings) _anim.MixerApplied += () => { if (_flung.Much > 0f) Carry(); };
        _flings = true;
        _flung = (bone, to, much);
        Carry();
    }

    private bool _flings;
    private (int Bone, Vector3 To, float Much) _flung;

    private void Carry()
    {
        var (bone, to, much) = _flung;
        var home = _bones.GetBoneRest(bone).Origin;
        var there = (_bones.GlobalTransform * _bones.GetBoneGlobalPose(_bones.GetBoneParent(bone))).AffineInverse() * to;
        _bones.SetBonePosePosition(bone, home.Lerp(there, much));
    }

    public void Play(string clip, float blend = .14f, float speed = 1f, bool restart = false)
    {
        _anim.SpeedScale = _speed = speed;
        if (Clip == clip && !restart) return;
        bool same = Clip == clip;
        // Walk and run share their contact phase. Keep the supporting foot
        // through the crossfade even when the two clips have different lengths.
        bool gait = !restart && Clip is ("Walk" or "Run") && clip is ("Walk" or "Run");
        float phase = gait ? Phase : 0f;
        Clip = clip;
        _anim.Play(clip, blend);
        if (same) _anim.Seek(0, true);
        else if (gait) _anim.Seek(phase * LengthOf(clip));
    }

    public void StartIdle(float phase)
    {
        Play("Idle", 0f);
        _anim.Seek(phase * LengthOf("Idle"));
    }

    /// <summary>Holds the picture still for a moment: a hard blow has landed.</summary>
    public void Hold(bool still) => _anim.SpeedScale = still ? 0f : _speed;

    /// <summary>At once, without fading: used when it comes out of a hiding place that hides it completely.</summary>
    public void Show(float amount)
    {
        Shown = Want = _drawn = amount;
        Root.Visible = amount > 0f;
        foreach (var mesh in _meshes) mesh.Transparency = 1f - amount;
    }

    /// <summary>Called in every physics step. The further away, the less it costs, and nobody pops up.</summary>
    public void Tick(Vector3 at, float dt, float pace = 2.4f)
    {
        float far = at.DistanceTo(Eye.At), looks = far * Eye.Zoom;
        float want = Want * (1f - Mathf.SmoothStep(_kind.Wake * .72f, _kind.Wake * .97f, looks));
        Shown = Mathf.MoveToward(Shown, want, dt * pace);
        _veil = Mathf.MoveToward(_veil, Veil, dt * 5f);
        float clear = Shown * (1f - .84f * _veil);
        if (Mathf.Abs(clear - _drawn) > .015f || clear != _drawn && clear is 0f or 1f)
        {
            _drawn = clear;
            Root.Visible = clear > 0f;
            foreach (var mesh in _meshes) mesh.Transparency = 1f - clear;
        }
        float big = Mathf.Max(1f, _kind.Height * .5f);
        bool inked = clear >= 1f && looks < (_inked ? 38f : 34f) * big, shaded = clear >= .1f && Shown >= 1f && looks < (_shaded ? 60f : 54f) * big;
        if (inked != _inked)
        {
            _inked = inked;
            foreach (var mesh in _meshes) mesh.MaterialOverride = inked ? _ink : _plain;
        }
        if (shaded != _shaded)
        {
            _shaded = shaded;
            foreach (var mesh in _meshes) mesh.CastShadow = shaded ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        }
        bool seen = Shown > 0f && (far < 18f * big || Eye.Sees(at)), smooth = seen && looks < 42f * big;
        if (smooth != _smooth)
        {
            _smooth = smooth;
            _anim.CallbackModeProcess = smooth ? AnimationMixer.AnimationCallbackModeProcess.Idle : AnimationMixer.AnimationCallbackModeProcess.Manual;
        }
        if (smooth) { _beat = 0f; return; }
        _beat = Mathf.Min(_beat + dt, 2f);
        if (_beat < (seen ? .05f : .25f)) return;
        _anim.Advance(_beat);
        _beat = 0f;
    }
}
