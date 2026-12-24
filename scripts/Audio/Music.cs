using System.Collections.Generic;
using Godot;
using HeroQuest.Combat;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.Audio;

/// <summary>
/// Chooses the music. It watches the scene instead of being told: the area, enemies that are
/// after the hero, the state of the dungeon and of its bosses. Short pieces for moments come from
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

    /// <summary>A piece in layers that run together, faded in and out one by one.</summary>
    private sealed class Score
    {
        public readonly Deck Deck;
        public readonly float[] Levels;
        private readonly AudioStreamSynchronized _layers;

        public Score(Music music, params string[] names)
        {
            _layers = new AudioStreamSynchronized { StreamCount = names.Length };
            Levels = new float[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                _layers.SetSyncStream(i, music.Load(names[i], true));
                _layers.SetSyncStreamVolume(i, i == 0 ? 0f : -60f);
            }
            Levels[0] = 1f;
            Deck = new Deck(music, _layers);
        }

        public void Fade(int layer, float want, float step)
        {
            if (Mathf.IsEqualApprox(Levels[layer], want)) return;
            Levels[layer] = Mathf.MoveToward(Levels[layer], want, step);
            _layers.SetSyncStreamVolume(layer, Levels[layer] <= .001f ? -60f : Mathf.LinearToDb(Levels[layer]));
        }

        public bool Sounds => Deck.Player.Playing && Deck.Level > .01f;
    }

    private Deck _highland, _night, _battle;
    private Score _vault, _belfry, _monastery, _lighthouse, _mill, _crypt, _forge, _beneath;
    /// <summary>By Boss.Theme. The first layer plays from the start, one more with every stage of the fight.</summary>
    private readonly Dictionary<string, Score> _themes = new();
    private static readonly string[] Stings = { "fight_won", "boss_won", "breath_taken", "solved", "treasure", "defeat", "vault_entered", "belfry_entered", "monastery_entered", "lighthouse_entered", "mill_entered", "crypt_entered", "forge_entered", "beneath_entered", "homeward" };
    private readonly Dictionary<string, AudioStream> _shelf = new();
    private readonly Deck[] _stings = new Deck[2];
    private readonly string[] _stingNames = { "", "" };
    private int _sting;

    private readonly HashSet<ulong> _foes = new();
    private bool _fighting, _mourning;
    private float _fightTime, _calm, _scout, _rest = 1.4f, _duck = 1f;
    private IGiant _giant;
    private ulong _heroId;
    private Area _area;

    /// <summary>Everything stays loaded: a fanfare must not wait for the disk.</summary>
    private AudioStream Load(string name, bool loop)
    {
        var stream = GD.Load<AudioStreamOggVorbis>($"res://assets/audio/music/{name}.ogg");
        stream.Loop = loop;
        return _shelf[name] = stream;
    }

    public override void _Ready()
    {
        _it = this;
        _highland = new Deck(this, Load("highland", false)) { Resumes = true, In = .65f, Out = .85f };
        _night = new Deck(this, Load("night", false)) { Resumes = true, In = 1.2f, Out = 1.6f };
        _battle = new Deck(this, Load("battle", true)) { In = .6f };
        _vault = new Score(this, "vault_deep", "vault_breath", "vault_awake");
        _belfry = new Score(this, "belfry_dusk", "belfry_tongues", "belfry_peal");
        _monastery = new Score(this, "monastery_house", "monastery_work", "monastery_wing");
        _lighthouse = new Score(this, "lighthouse_deep", "lighthouse_glass", "lighthouse_beam");
        _mill = new Score(this, "mill_water", "mill_wheel", "mill_turn");
        _crypt = new Score(this, "crypt_stone", "crypt_root", "crypt_leaf");
        _forge = new Score(this, "forge_frost", "forge_ember", "forge_iron");
        _beneath = new Score(this, "beneath_step", "beneath_fives", "beneath_hand");
        foreach (var place in new[] { _vault, _belfry, _monastery, _lighthouse, _mill, _crypt, _forge, _beneath }) (place.Deck.Resumes, place.Deck.In, place.Deck.Out) = (true, 5f, 1.5f);
        _themes["borrun"] = new Score(this, "borrun_giant", "borrun_rage");
        _themes["keeper"] = new Score(this, "keeper_hunt", "keeper_fury");
        _themes["curfew"] = new Score(this, "curfew_toll", "curfew_deaf", "curfew_rage");
        _themes["bearer"] = new Score(this, "bearer_yoke", "bearer_strain", "bearer_roof");
        _themes["lamplighter"] = new Score(this, "lamplighter_walk", "lamplighter_hood", "lamplighter_light");
        _themes["ferryman"] = new Score(this, "ferryman_oars", "ferryman_foam", "ferryman_flood");
        _themes["gardener"] = new Score(this, "gardener_earth", "gardener_thorn", "gardener_chain");
        _themes["smith"] = new Score(this, "smith_call", "smith_answer", "smith_line");
        _themes["borrower"] = new Score(this, "borrower_weight", "borrower_body", "borrower_hold");
        foreach (var theme in _themes.Values) (theme.Deck.In, theme.Deck.Out) = (.1f, 1.2f);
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

    /// <summary>A few bars for whoever sets the volume, unless there is music already.</summary>
    public static void Sample()
    {
        if (IsInstanceValid(_it) && _it.Playing() == "") Sting("treasure");
    }

    /// <summary>What is playing, for the tests.</summary>
    public string Playing()
    {
        var names = new List<string>();
        if (_highland.Player.Playing && _highland.Level > .01f) names.Add("highland");
        if (_night.Player.Playing && _night.Level > .01f) names.Add("night");
        if (_battle.Player.Playing && _battle.Level > .01f) names.Add("battle");
        foreach (var (name, place) in new[] { ("vault", _vault), ("belfry", _belfry), ("monastery", _monastery), ("lighthouse", _lighthouse), ("mill", _mill), ("crypt", _crypt), ("forge", _forge), ("beneath", _beneath) })
            for (int i = 0; i < place.Levels.Length && place.Sounds; i++)
                if (place.Levels[i] > .01f) names.Add($"{name}{i}");
        foreach (var (name, theme) in _themes)
            if (theme.Sounds) names.Add(name == "borrun" && theme.Levels[1] > .01f ? "rage" : theme.Levels[^1] > .01f ? name + (theme.Levels.Length - 1) : theme.Levels[1] > .01f ? name + "1" : name);
        for (int i = 0; i < 2; i++)
            if (_stings[i].Player.Playing && _stings[i].Want > 0f) names.Add(_stingNames[i]);
        return string.Join(",", names);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        var hero = GetTree().GetFirstNodeInGroup(Core.Groups.Player) as PlayerController;
        var area = Ambience.AreaOf(GetTree());
        ulong id = hero?.GetInstanceId() ?? 0;
        if (id != _heroId || area != _area)
        {
            // Another scene: whoever was hunting stayed behind.
            (_heroId, _fighting, _giant, _mourning) = (id, false, null, false);
            _foes.Clear();
            if (area != _area)
            {
                _highland.Resumes = _night.Resumes = area == Area.Highland;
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
        _night.Tick(dt, _duck);
        _battle.Tick(dt, _duck);
        _vault.Deck.Tick(dt, _duck);
        _belfry.Deck.Tick(dt, _duck);
        _monastery.Deck.Tick(dt, _duck);
        _lighthouse.Deck.Tick(dt, _duck);
        _mill.Deck.Tick(dt, _duck);
        _crypt.Deck.Tick(dt, _duck);
        _forge.Deck.Tick(dt, _duck);
        _beneath.Deck.Tick(dt, _duck);
        foreach (var theme in _themes.Values) theme.Deck.Tick(dt, _duck);
    }

    private void Scout(PlayerController hero)
    {
        bool hunted = false;
        _giant = null;
        foreach (var node in GetTree().GetNodesInGroup(Core.Groups.Enemies))
        {
            if (node is IGiant giant)
            {
                if (giant.Hostile) _giant = giant;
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
        bool giant = _giant is { Waking: false };
        foreach (var (name, theme) in _themes)
        {
            bool his = giant && _giant.Theme == name;
            if (his && theme.Deck.Want == 0f) theme.Deck.Start();
            theme.Deck.Want = his && !silence ? 1f : 0f;
            theme.Deck.Out = silence ? .8f : 1.2f;
            for (int i = 1; i < theme.Levels.Length; i++)
                theme.Fade(i, his && _giant.Stage >= i ? 1f : 0f, theme.Deck.Player.Playing ? dt / 1.5f : 1f);
        }
        _battle.Want = _fighting && !silence ? 1f : 0f;
        bool free = !silence && !_fighting && _giant == null;
        if (silence) _battle.Out = .8f;

        // The highland tune plays once through, then leaves the meadow to the wind for a while.
        // It also greets the sun on the roof of the belfry.
        var dungeon = _area == Area.Vault ? GetTree().GetFirstNodeInGroup("vault") : null;
        bool roam = free && (_area == Area.Highland || dungeon is BelfryDirector { Ended: true });
        // In the dark another one takes its place. Whichever is playing when the light changes fades and is over.
        bool dark = World.DayNight.LightAt(this) < .35f;
        var (tune, other) = dark ? (_night, _highland) : (_highland, _night);
        (tune.Resumes, tune.Out) = (_area == Area.Highland, .85f);
        (other.Resumes, other.Out, other.Want) = (false, 6f, 0f);
        if (roam && !tune.Busy && !other.Busy && (_rest -= dt) <= 0f)
        {
            _rest = dark ? Mathf.Lerp(35f, 70f, GD.Randf()) : Mathf.Lerp(25f, 45f, GD.Randf());
            tune.Start();
        }
        tune.Want = roam && tune.Busy ? 1f : 0f;

        if (dungeon is VaultDirector vault) Fill(_vault, free, vault.Awake ? 2 : vault.Seeds, 2, vault.Awake, dt);
        else Hush(_vault);
        if (dungeon is BelfryDirector { Ended: false } tower) Fill(_belfry, free, tower.Tongues, 3, tower.PealDone, dt);
        else Hush(_belfry);
        // The house works louder with every brake that is off. The wing joins in when somebody flies here again.
        if (dungeon is HeroQuest.Monastery.Monastery) Fill(_monastery, free, HeroQuest.Monastery.Monastery.Brakes, 2, HeroQuest.Monastery.Monastery.Did("chaff"), dt);
        else Hush(_monastery);
        // Glass joins in with the bow, and once more when the sleeve is dry. The last layer comes with the lens.
        if (dungeon is HeroQuest.Lighthouse.Lighthouse) Fill(_lighthouse, free, (HeroQuest.Lighthouse.Lighthouse.Did("bow") ? 1 : 0) + (HeroQuest.Lighthouse.Lighthouse.Did("drain") ? 1 : 0), 2, HeroQuest.Lighthouse.Lighthouse.Did("lens"), dt);
        else Hush(_lighthouse);
        // The wheels join in with the axe, and again with the free outlet. The last layer comes when both boats lie level.
        if (dungeon is HeroQuest.Mill.DrownedMill) Fill(_mill, free, (HeroQuest.Mill.DrownedMill.Did("axe") ? 1 : 0) + (HeroQuest.Mill.DrownedMill.Did("outlet") ? 1 : 0), 2, HeroQuest.Mill.DrownedMill.Did("split"), dt);
        else Hush(_mill);
        // What grows joins in with the greatsword, and again behind the scribes. The leaves come with the theatre.
        if (dungeon is HeroQuest.Crypt.OvergrownCrypt) Fill(_crypt, free, (HeroQuest.Crypt.OvergrownCrypt.Did("greatsword") ? 1 : 0) + (HeroQuest.Crypt.OvergrownCrypt.Did("window") ? 1 : 0), 2, HeroQuest.Crypt.OvergrownCrypt.Did("tie"), dt);
        else Hush(_crypt);
        // The fires join in with each of the two buckets, and the anvil with the spear.
        if (dungeon is HeroQuest.Forge.ForgeInTheSnow) Fill(_forge, free, (HeroQuest.Forge.ForgeInTheSnow.Did("cold") ? 1 : 0) + (HeroQuest.Forge.ForgeInTheSnow.Did("hot") ? 1 : 0), 2, HeroQuest.Forge.ForgeInTheSnow.Did("spear"), dt);
        else Hush(_forge);
        // Five houses join in with each of the two feeds, and the voices below the cage. When all is over only the first step is left.
        if (dungeon is HeroQuest.Beneath.BeneathTheLand) Fill(_beneath, free && !HeroQuest.Beneath.BeneathTheLand.Did("borrower"), (HeroQuest.Beneath.BeneathTheLand.Did("cold") ? 1 : 0) + (HeroQuest.Beneath.BeneathTheLand.Did("hot") ? 1 : 0), 2, HeroQuest.Beneath.BeneathTheLand.Did("link"), dt);
        else Hush(_beneath);
    }

    /// <summary>The music of a place: the second layer grows with what has been won, the third comes when it is awake.</summary>
    private static void Fill(Score place, bool free, int won, int of, bool awake, float dt)
    {
        if (free && !place.Deck.Busy) place.Deck.Start();
        place.Deck.Want = free ? 1f : 0f;
        // On its own the lowest layer may be a little louder.
        place.Fade(0, 1f + .6f * (1f - won / (float)of), dt / 5f);
        place.Fade(1, won / (float)of, dt / 6f);
        place.Fade(2, awake ? 1f : 0f, dt / 5f);
    }

    private static void Hush(Score place) => place.Deck.Want = 0f;
}
