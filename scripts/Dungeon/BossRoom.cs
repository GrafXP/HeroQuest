using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>A boss's lair: seals the hero in, wakes the boss, and opens the way on when it falls.</summary>
public partial class BossRoom : Node3D
{
    [Export(PropertyHint.File, "*.tscn")] public string Scene = "res://scenes/Borrun.tscn";
    [Export] public Vector3 Size = new(20, 6, 20);
    [Export] public Vector3 BossAt;
    /// <summary>Which way the boss looks while it sleeps. 180 faces an entrance in the south.</summary>
    [Export] public float BossYaw = 180f;
    [Export] public NodePath Entrance;
    [Export] public NodePath Exit;
    /// <summary>Appears when the boss has fallen.</summary>
    [Export] public NodePath Reward;
    [Export] public string Id = "borrun";

    public Boss Boss { get; private set; }
    public bool Beaten { get; private set; }
    private bool _running;
    private PlayerController _hero;
    private float _after;

    public override void _Ready()
    {
        VaultKit.Trigger(this, new BoxShape3D { Size = Size }, Vector3.Up * Size.Y / 2f).BodyEntered += body =>
        {
            if (body is PlayerController { Hearts: > 0 } player) Begin(player);
        };
        Beaten = GameState.Done.Contains(Id);
        if (Beaten) Callable.From(Unlock).CallDeferred();
        else Place();
    }

    private void Place()
    {
        Boss = GD.Load<PackedScene>(Scene).Instantiate<Boss>();
        Boss.Position = BossAt;
        Boss.Rotation = new Vector3(0, Mathf.DegToRad(BossYaw), 0);
        AddChild(Boss);
    }

    private void Unlock()
    {
        GetNodeOrNull<Gate>(Exit)?.Open();
        (GetNodeOrNull(Reward) as IMechanism)?.Set(true);
    }

    private void Begin(PlayerController hero)
    {
        if (_running || Beaten) return;
        _running = true;
        if (_hero == null) hero.Respawned += Reset;
        _hero = hero;
        GetNodeOrNull<Gate>(Entrance)?.Close();
        Boss.Provoke();
        DungeonDirector.Hud(this)?.Announce(Boss.Title, Boss.Epithet);
        DungeonDirector.Hud(this)?.ShowBoss(Boss, Boss.FullName);
    }

    public override void _ExitTree()
    {
        if (_hero != null) _hero.Respawned -= Reset;
        _hero = null;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_running || !Boss.Fallen) return;
        _after += (float)delta;
        if (_after < Boss.DeathTime) return;
        _running = false;
        Beaten = true;
        GameState.Done.Add(Id);
        foreach (var stray in GetChildren().OfType<Creature>().Where(c => c != Boss)) stray.QueueFree();
        GetNodeOrNull<Gate>(Entrance)?.Open();
        Unlock();
        DungeonDirector.Hud(this)?.ShowBoss(null, "");
        Music.Sting("boss_won");
        DungeonDirector.Hud(this)?.Announce(Boss.Farewell.Title, Boss.Farewell.Text);
    }

    /// <summary>The hero fell: put a fresh, sleeping boss back.</summary>
    private void Reset()
    {
        if (!_running || Boss.Fallen) return;
        _running = false;
        foreach (var node in GetChildren().Where(n => n is Creature or WindOrb or Shockwave)) node.QueueFree();
        DungeonDirector.Hud(this)?.ShowBoss(null, "");
        GetNodeOrNull<Gate>(Entrance)?.Open();
        Place();
    }
}
