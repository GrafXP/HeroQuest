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
    internal const string PlaybackGroup = "inventory_audio";
    private const float InventoryDb = -8f;
    /// <summary>Physics frames in which the same sound does not start twice.</summary>
    private const ulong Gap = 3;

    private sealed class Entry
    {
        public SoundBank.Sound Sound;
        public AudioStream[] Takes;
        public int Count;
        public ulong ReadyAt;
        private int _remaining;

        // Draw without replacement, moving each played take to the back.
        // On refill the last one played sits at index zero. Skip it on the first draw.
        public AudioStream Draw()
        {
            if (Takes.Length == 1) return Takes[0];
            int first = _remaining == 0 && Count > 0 ? 1 : 0;
            if (_remaining == 0) _remaining = Takes.Length;
            int i = System.Random.Shared.Next(first, _remaining);
            int end = --_remaining;
            (Takes[i], Takes[end]) = (Takes[end], Takes[i]);
            return Takes[end];
        }
    }

    private static Sfx _it;
    private readonly Dictionary<string, Entry> _entries = new();
    private readonly List<(AudioStreamPlayer3D Player, string[] Name)> _voices = new();
    private readonly List<AudioStreamPlayer> _flat = new();
    private int _next, _nextFlat;
    private Tween _mixFade;
    private int _worldBus;

    /// <summary>Called by the hero of every scene. The first call sets everything up.</summary>
    public static void Wake(SceneTree tree)
    {
        if (IsInstanceValid(_it)) return;
        _it = new Sfx { Name = "Audio" };
        tree.Root.CallDeferred(Node.MethodName.AddChild, _it);
    }

    public override void _Ready()
    {
        Loudness.Load();
        AddToGroup(PlaybackGroup);
        _worldBus = AudioServer.GetBusIndex("World");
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
        if (_mixFade != null) AudioServer.SetBusVolumeDb(_worldBus, 0f);
        if (_it == this) _it = null;
    }

    /// <summary>Keep the audio tree and loops attached to the scenery running while the satchel pauses gameplay. db: how much quieter they are.</summary>
    public static void InventoryMix(bool open, float db = InventoryDb)
    {
        if (!IsInstanceValid(_it) || !_it.IsInsideTree()) return;
        var mode = open ? ProcessModeEnum.Always : ProcessModeEnum.Inherit;
        _it.GetTree().SetGroup(PlaybackGroup, PropertyName.ProcessMode, (int)mode);
        // Fade the shared send from its current value, including when the menu is toggled mid-fade.
        int bus = _it._worldBus;
        _it._mixFade?.Kill();
        _it._mixFade = _it.CreateTween().SetPauseMode(Tween.TweenPauseMode.Process).SetIgnoreTimeScale();
        _it._mixFade.TweenMethod(Callable.From<float>(now => AudioServer.SetBusVolumeDb(bus, now)),
            AudioServer.GetBusVolumeDb(bus), open ? db : 0f, open ? .16 : .25);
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
        var take = entry.Draw();
        entry.Count++;
        return (take, entry.Sound, 1f + (System.Random.Shared.NextSingle() * 2f - 1f) * entry.Sound.Vary);
    }
}
