using System.Collections.Generic;
using Godot;

namespace HeroQuest.Audio;

/// <summary>
/// Plays the sounds of the game: Sfx.Play("slam", position) from anywhere. Lives under the root
/// as "Audio", together with the music and the ambience, so sounds survive a change of scene and
/// whoever made them. Buses and effects are in default_bus_layout.tres (Audio tab of the editor).
/// </summary>
public partial class Sfx : Node
{
    private const int Voices = 36, FlatVoices = 10;
    /// <summary>Physics frames in which the same sound does not start twice.</summary>
    private const ulong Gap = 3;

    private sealed class Entry
    {
        public SoundBank.Sound Sound;
        public AudioStream[] Takes;
        public int Last = -1, Count;
        public ulong ReadyAt;
    }

    private static Sfx _it;
    private readonly Dictionary<string, Entry> _entries = new();
    private readonly List<(AudioStreamPlayer3D Player, string[] Name)> _voices = new();
    private readonly List<AudioStreamPlayer> _flat = new();
    private int _next, _nextFlat;

    /// <summary>Called by the hero of every scene. The first call sets everything up.</summary>
    public static void Wake(SceneTree tree)
    {
        if (IsInstanceValid(_it)) return;
        _it = new Sfx { Name = "Audio" };
        tree.Root.CallDeferred(Node.MethodName.AddChild, _it);
    }

    public override void _Ready()
    {
        foreach (var (name, sound) in SoundBank.All)
        {
            var takes = new AudioStream[sound.Takes];
            for (int i = 0; i < takes.Length; i++) takes[i] = GD.Load<AudioStream>(SoundBank.File(name, i));
            _entries.Add(name, new Entry { Sound = sound, Takes = takes });
        }
        for (int i = 0; i < Voices; i++)
        {
            var voice = new AudioStreamPlayer3D { Bus = "Sfx", PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
            AddChild(voice);
            _voices.Add((voice, new string[1]));
        }
        for (int i = 0; i < FlatVoices; i++)
        {
            var voice = new AudioStreamPlayer { Bus = "Interface" };
            AddChild(voice);
            _flat.Add(voice);
        }
        AddChild(new Ambience { Name = "Ambience" });
        AddChild(new Music { Name = "Music" });
    }

    public override void _ExitTree()
    {
        if (_it == this) _it = null;
    }

    /// <summary>A sound in the world. db and pitch adjust this one play, skip starts further into the recording.</summary>
    public static void Play(string name, Vector3 at, float db = 0f, float pitch = 1f, float skip = 0f)
    {
        if (TooFar(name, at) || Pick(name) is not { } picked) return;
        // Round robin, preferring voices that have finished.
        int slot = _it._next;
        for (int i = 0; i < Voices; i++)
        {
            int k = (_it._next + i) % Voices;
            if (_it._voices[k].Player.Playing) continue;
            slot = k;
            break;
        }
        _it._next = (slot + 1) % Voices;
        var (voice, label) = _it._voices[slot];
        label[0] = name;
        voice.Stream = picked.Stream;
        voice.GlobalPosition = at;
        Place(voice, picked.Sound, db);
        voice.PitchScale = pitch * picked.Pitch;
        voice.Play(skip);
    }

    /// <summary>A sound without a place: the interface and the hero's own state.</summary>
    public static void Ui(string name, float db = 0f, float pitch = 1f)
    {
        if (Pick(name) is not { } picked) return;
        var voice = _it._flat[_it._nextFlat = (_it._nextFlat + 1) % FlatVoices];
        voice.Stream = picked.Stream;
        voice.VolumeDb = picked.Sound.Db + db;
        voice.PitchScale = pitch * picked.Pitch;
        voice.Play();
    }

    /// <summary>End a sound early: a bow that is let go, a charge that is given up.</summary>
    public static void Hush(string name)
    {
        if (!IsInstanceValid(_it)) return;
        foreach (var (voice, label) in _it._voices)
            if (label[0] == name && voice.Playing) voice.Stop();
    }

    /// <summary>How often a sound has started, for the tests.</summary>
    public int CountOf(string name) => _entries.TryGetValue(name, out var entry) ? entry.Count : -1;

    /// <summary>The full level holds up to Near metres; MaxDb keeps the inverse distance law from going above it.</summary>
    internal static void Place(AudioStreamPlayer3D voice, SoundBank.Sound sound, float db)
    {
        voice.VolumeDb = voice.MaxDb = Mathf.Min(3f, sound.Db + db);
        voice.UnitSize = sound.Near;
        voice.MaxDistance = Reach(sound);
        voice.PanningStrength = .8f;
        voice.AttenuationFilterCutoffHz = 6000f;
    }

    /// <summary>Vents and gates work on in rooms far away. They should not use up voices.</summary>
    private static bool TooFar(string name, Vector3 at) => IsInstanceValid(_it) && _it.IsInsideTree() && _it._entries.TryGetValue(name, out var entry)
        && _it.GetViewport().GetCamera3D() is { } ear && ear.GlobalPosition.DistanceTo(at) > Reach(entry.Sound);

    /// <summary>Metres after which a sound is gone.</summary>
    private static float Reach(SoundBank.Sound sound) => 16f + sound.Near * 5f;

    internal static AudioStream Stream(string name) => IsInstanceValid(_it) && _it._entries.TryGetValue(name, out var entry) ? entry.Takes[0] : null;

    private static (AudioStream Stream, SoundBank.Sound Sound, float Pitch)? Pick(string name)
    {
        if (!IsInstanceValid(_it) || !_it.IsInsideTree()) return null;
        if (!_it._entries.TryGetValue(name, out var entry))
        {
            GD.PushError($"Sfx: no sound called {name}");
            return null;
        }
        ulong now = Engine.GetPhysicsFrames();
        if (now < entry.ReadyAt) return null;
        entry.ReadyAt = now + Gap;
        entry.Count++;
        int count = entry.Takes.Length;
        // Never the same take twice in a row.
        entry.Last = count == 1 ? 0 : entry.Last < 0 ? (int)(GD.Randi() % count) : (entry.Last + 1 + (int)(GD.Randi() % (count - 1))) % count;
        return (entry.Takes[entry.Last], entry.Sound, 1f + (GD.Randf() * 2f - 1f) * entry.Sound.Vary);
    }
}
