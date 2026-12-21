using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>Borrun's lair: seals the hero in, wakes him, and opens the treasure room when he falls.</summary>
public partial class BossRoom : Node3D
{
    [Export] public Vector3 Size = new(20, 6, 20);
    [Export] public Vector3 BossAt;
    [Export] public NodePath Entrance;
    [Export] public NodePath Exit;
    [Export] public string Id = "borrun";

    public Borrun Boss { get; private set; }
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
        if (Beaten) Callable.From(() => GetNodeOrNull<Gate>(Exit)?.Open()).CallDeferred();
        else Place();
    }

    private void Place()
    {
        Boss = GD.Load<PackedScene>("res://scenes/Borrun.tscn").Instantiate<Borrun>();
        Boss.Position = BossAt;
        Boss.Rotation = new Vector3(0, Mathf.Pi, 0);   // faces the entrance (+Z)
        AddChild(Boss);
    }

    private void Begin(PlayerController hero)
    {
        if (_running || Beaten) return;
        _running = true;
        if (_hero == null) hero.Respawned += Reset;
        _hero = hero;
        GetNodeOrNull<Gate>(Entrance)?.Close();
        Boss.Provoke();
        VaultDirector.Hud(this)?.Announce("Borrun", "The Wind-Eater");
        VaultDirector.Hud(this)?.ShowBoss(Boss, "Borrun, the Wind-Eater");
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
        if (_after < 3.6f) return;
        _running = false;
        Beaten = true;
        GameState.Done.Add(Id);
        foreach (var stray in GetChildren().OfType<Clinker>()) stray.QueueFree();
        GetNodeOrNull<Gate>(Entrance)?.Open();
        GetNodeOrNull<Gate>(Exit)?.Open();
        VaultDirector.Hud(this)?.ShowBoss(null, "");
        Music.Sting("boss_won");
        VaultDirector.Hud(this)?.Announce("The Wind Returns", "Borrun sleeps with an empty shell.");
    }

    /// <summary>The hero fell: put a fresh, sleeping Borrun back.</summary>
    private void Reset()
    {
        if (!_running || Boss.Fallen) return;
        _running = false;
        foreach (var node in GetChildren().Where(n => n is CharacterBody3D or WindOrb or Shockwave)) node.QueueFree();
        VaultDirector.Hud(this)?.ShowBoss(null, "");
        GetNodeOrNull<Gate>(Entrance)?.Open();
        Place();
    }
}
