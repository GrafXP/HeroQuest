using System.Collections.Generic;
using Godot;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.Audio;

/// <summary>
/// Chooses the music. It watches the scene instead of being told: the area, enemies that are
/// after the hero, the state of the vault and of Borrun. Short pieces for moments come from
/// Music.Sting. The pieces are written in art/audio/score.py.
/// </summary>
public partial class Music : Node
{
    /// <summary>Seconds the battle music goes on after the hero has got away.</summary>
    private const float Calm = 4f;
    /// <summary>Enemies further away than this do not call for battle music.</summary>
    private const float Earshot = 32f;

    /// <summary>One piece on its own player, with fades.</summary>
    private sealed class Deck
    {
        public readonly AudioStreamPlayer Player;
        public float Want, In = 1f, Out = 2f, Level;
        /// <summary>Keeps its place while it is silent.</summary>
        public bool Resumes;
        /// <summary>Has a piece going, audible or waiting. A paused player does not count itself as playing.</summary>
        public bool Busy => _held || Player.Playing;
        private bool _held;
        private readonly float _db;

        public Deck(Node parent, AudioStream stream, float db = 0f)
        {
            _db = db;
            Player = new AudioStreamPlayer { Stream = stream, Bus = "Music", VolumeDb = -80f };
            parent.AddChild(Player);
        }

        public void Tick(float dt, float duck)
        {
            Level = Mathf.MoveToward(Level, Want, dt / Mathf.Max(.01f, Want > Level ? In : Out));
            if (Level <= .001f)
            {
                if (!Resumes && Busy) Stop();
                else if (Player.Playing) Player.StreamPaused = _held = true;
                return;
            }
            if (_held) Player.StreamPaused = _held = false;
            Player.VolumeDb = _db + Mathf.LinearToDb(Level * duck);
        }

        public void Start()
        {
            Player.StreamPaused = _held = false;
            Player.Play();
        }

        private void Stop()
        {
            Player.StreamPaused = _held = false;
            Player.Stop();
        }
    }

    /// <summary>Something is after the hero.</summary>
    public static bool Fighting => IsInstanceValid(_it) && (_it._fighting || _it._giant != null);
    private static Music _it;

    private Deck _highland, _battle, _vault, _borrun;
    private static readonly string[] Stings = { "fight_won", "boss_won", "breath_taken", "solved", "treasure", "defeat", "vault_entered" };
    private readonly Dictionary<string, AudioStream> _shelf = new();
    private readonly Deck[] _stings = new Deck[2];
    private readonly string[] _stingNames = { "", "" };
    private AudioStreamSynchronized _vaultLayers, _borrunLayers;
    private readonly float[] _vaultLevels = { 0f, 0f, 0f };
    private float _rage;
    private int _sting;

    private readonly HashSet<ulong> _foes = new();
    private bool _fighting, _mourning;
    private float _fightTime, _calm, _scout, _rest = 1.4f, _duck = 1f;
    private Borrun _giant;
    private ulong _heroId;
    private Area _area;

    /// <summary>Everything stays loaded: a fanfare must not wait for the disk.</summary>
    private AudioStream Load(string name, bool loop)
    {
        var stream = GD.Load<AudioStreamOggVorbis>($"res://assets/audio/music/{name}.ogg");
        stream.Loop = loop;
        return _shelf[name] = stream;
    }

    private AudioStreamSynchronized Layers(params string[] names)
    {
        var layers = new AudioStreamSynchronized { StreamCount = names.Length };
        for (int i = 0; i < names.Length; i++)
        {
            layers.SetSyncStream(i, Load(names[i], true));
            layers.SetSyncStreamVolume(i, i == 0 ? 0f : -60f);
        }
        return layers;
    }

    public override void _Ready()
    {
        _it = this;
        _highland = new Deck(this, Load("highland", false)) { Resumes = true, In = .65f, Out = .85f };
        _battle = new Deck(this, Load("battle", true)) { In = .6f };
        _vault = new Deck(this, _vaultLayers = Layers("vault_deep", "vault_breath", "vault_awake")) { Resumes = true, In = 5f, Out = 1.5f };
        _borrun = new Deck(this, _borrunLayers = Layers("borrun_giant", "borrun_rage")) { In = .1f, Out = 1.2f };
        foreach (string name in Stings) Load(name, false);
        for (int i = 0; i < 2; i++) _stings[i] = new Deck(this, null) { In = .01f, Out = .5f };
    }

    public override void _ExitTree()
    {
        if (_it == this) _it = null;
    }

    /// <summary>A short piece for a moment. Everything else steps back while it plays.</summary>
    public static void Sting(string name)
    {
        if (!IsInstanceValid(_it)) return;
        _it._stings[_it._sting].Want = 0f;
        var deck = _it._stings[_it._sting = 1 - _it._sting];
        deck.Player.Stream = _it._shelf[_it._stingNames[_it._sting] = name];
        (deck.Want, deck.Level) = (1f, 1f);
        deck.Start();
    }

    /// <summary>What is playing, for the tests.</summary>
    public string Playing()
    {
        var names = new List<string>();
        if (_highland.Player.Playing && _highland.Level > .01f) names.Add("highland");
        if (_battle.Player.Playing && _battle.Level > .01f) names.Add("battle");
        if (_vault.Player.Playing && _vault.Level > .01f)
            for (int i = 0; i < 3; i++)
                if (_vaultLevels[i] > .01f) names.Add($"vault{i}");
        if (_borrun.Player.Playing && _borrun.Level > .01f) names.Add(_rage > .01f ? "rage" : "borrun");
        for (int i = 0; i < 2; i++)
            if (_stings[i].Player.Playing && _stings[i].Want > 0f) names.Add(_stingNames[i]);
        return string.Join(",", names);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        var hero = GetTree().GetFirstNodeInGroup("player") as PlayerController;
        var area = Ambience.AreaOf(GetTree());
        ulong id = hero?.GetInstanceId() ?? 0;
        if (id != _heroId || area != _area)
        {
            // Another scene: whoever was hunting stayed behind.
            (_heroId, _fighting, _giant, _mourning) = (id, false, null, false);
            _foes.Clear();
            if (area != _area)
            {
                _highland.Resumes = area == Area.Highland;
                if (_highland.Resumes) _rest = 1.4f;
                if (_area != Area.Nowhere) _stings[_sting].Want = 0f;
            }
            _area = area;
        }
        bool down = hero is { Hearts: <= 0 };
        if (down != _mourning && hero != null)
        {
            _mourning = down;
            if (down) Sting("defeat");
            else _stings[_sting].Want = 0f;
            (_fighting, _giant) = (false, null);
            _foes.Clear();
        }
        if (hero != null && !down)
        {
            _fightTime += dt;
            if ((_scout -= dt) <= 0f)
            {
                _scout = .15f;
                Scout(hero);
            }
        }
        Choose(dt, down || hero == null);

        bool sting = false;
        foreach (var deck in _stings)
        {
            // Bring the score back under the tail, even for a short victory cadence.
            if (deck.Want > 0f && deck.Player.Playing)
            {
                double length = deck.Player.Stream.GetLength();
                sting |= deck.Player.GetPlaybackPosition() < length - Mathf.Min(2.4, length * .35);
            }
            else deck.Want = 0f;
            deck.Tick(dt, 1f);
        }
        _duck = Mathf.MoveToward(_duck, sting ? .2f : 1f, dt / (sting ? .22f : 2.2f));
        _highland.Tick(dt, _duck);
        _battle.Tick(dt, _duck);
        _vault.Tick(dt, _duck);
        _borrun.Tick(dt, _duck);
    }

    private void Scout(PlayerController hero)
    {
        bool hunted = false;
        _giant = null;
        foreach (var node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is Borrun giant)
            {
                if (giant.Current != Borrun.Mode.Asleep && !giant.Fallen) _giant = giant;
                continue;
            }
            // The Clinkers he calls belong to his fight. They leave when he falls.
            if (node.GetParent() is BossRoom) continue;
            if (node is not IProvokable { Hostile: true } || ((Node3D)node).GlobalPosition.DistanceTo(hero.GlobalPosition) > Earshot) continue;
            hunted = true;
            _foes.Add(node.GetInstanceId());
        }
        if (_giant != null)
        {
            _fighting = false;
            _foes.Clear();
            return;
        }
        if (hunted)
        {
            if (!_fighting)
            {
                _fighting = true;
                _fightTime = 0f;
                // A second enemy can notice us while the first encounter is fading.
                if (!_battle.Busy) _battle.Start();
                if (_stingNames[_sting] == "fight_won") _stings[_sting].Want = 0f;
            }
            _calm = Calm;
            return;
        }
        if (!_fighting) return;
        int standing = 0;
        foreach (ulong foe in _foes)
            if (InstanceFromId(foe) is IHasHealth { Health: > 0 }) standing++;
        _calm -= .15f;
        if (standing > 0 && _calm > 0f) return;
        // Everyone is down, or the hero has got away. A scuffle with one Clinker is no victory.
        if (standing == 0 && (_fightTime > 6f || _foes.Count > 1)) Sting("fight_won");
        _battle.Out = standing == 0 ? .9f : 3.5f;
        _fighting = false;
        _foes.Clear();
    }

    private void Choose(float dt, bool silence)
    {
        bool giant = _giant != null && _giant.Current != Borrun.Mode.Roar;
        if (giant && _borrun.Want == 0f) _borrun.Start();
        _borrun.Want = giant && !silence ? 1f : 0f;
        _battle.Want = _fighting && !silence ? 1f : 0f;
        bool free = !silence && !_fighting && _giant == null;
        _borrun.Out = silence ? .8f : 1.2f;
        if (silence) _battle.Out = .8f;

        // The highland tune plays once through, then leaves the meadow to the wind for a while.
        bool roam = free && _area == Area.Highland;
        if (roam && !_highland.Busy && (_rest -= dt) <= 0f)
        {
            _rest = Mathf.Lerp(25f, 45f, GD.Randf());
            _highland.Start();
        }
        _highland.Want = roam && _highland.Busy ? 1f : 0f;

        var director = _area == Area.Vault ? GetTree().GetFirstNodeInGroup("vault") as VaultDirector : null;
        if (director != null && free && !_vault.Busy) _vault.Start();
        _vault.Want = director != null && free ? 1f : 0f;
        if (director != null)
        {
            bool awake = director.Awake;
            // On its own the lowest layer may be a little louder.
            Fade(_vaultLayers, 0, ref _vaultLevels[0], awake || director.Seeds > 1 ? 1f : director.Seeds == 1 ? 1.25f : 1.6f, dt / 5f);
            Fade(_vaultLayers, 1, ref _vaultLevels[1], awake ? 1f : director.Seeds * .5f, dt / 6f);
            Fade(_vaultLayers, 2, ref _vaultLevels[2], awake ? 1f : 0f, dt / 5f);
        }
        Fade(_borrunLayers, 1, ref _rage, giant && _giant.Enraged ? 1f : 0f, _borrun.Player.Playing ? dt / 1.5f : 1f);
    }

    private static void Fade(AudioStreamSynchronized layers, int layer, ref float level, float want, float step)
    {
        if (Mathf.IsEqualApprox(level, want)) return;
        level = Mathf.MoveToward(level, want, step);
        layers.SetSyncStreamVolume(layer, level <= .001f ? -60f : Mathf.LinearToDb(level));
    }
}
