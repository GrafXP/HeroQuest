using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>A floating treasure: a heart to heal, or a vessel that raises a maximum for good.</summary>
public partial class Pickup : Node3D
{
    public enum Treasure { Heart, HeartVessel, BreathVessel, Arrows }

    [Export] public Treasure Kind = Treasure.Heart;
    /// <summary>Set for one-time treasures, so they stay taken when the scene is entered again.</summary>
    [Export] public string Id = "";

    private MeshInstance3D _mesh;
    private float _time;
    private bool _taken;
    private bool Small => Kind is Treasure.Heart or Treasure.Arrows;

    public static void Drop(Node parent, Vector3 position, Treasure kind = Treasure.Heart)
    {
        var drop = new Pickup { Kind = kind };
        parent.AddChild(drop);
        drop.GlobalPosition = position;
    }

    public override void _Ready()
    {
        if (Id != "" && GameState.Done.Contains(Id)) { _taken = true; QueueFree(); return; }
        if (Kind == Treasure.Arrows)
        {
            _mesh = Player.WeaponKit.Make("Quiver", this);
            _mesh.Rotation = new Vector3(Mathf.Pi / 2f, 0, 0);
        }
        else _mesh = VaultKit.Make(Kind.ToString(), this, Vector3.Up * (Small ? .5f : 1.5f));
        if (!Small)
            VaultKit.Light(this, Vector3.Up * 1.8f, Kind == Treasure.HeartVessel ? new Color("ff8a7a") : VaultKit.Breath, 6f, 1.6f);
        VaultKit.Trigger(this, new SphereShape3D { Radius = Small ? .7f : 1.1f }, Vector3.Up * .8f).BodyEntered += Take;
    }

    public override void _Process(double delta)
    {
        if (_taken) return;
        _time += (float)delta;
        _mesh.Rotation = new Vector3(Kind == Treasure.Arrows ? Mathf.Pi / 2f : 0f, _time * 2f, 0);
        _mesh.Position = _mesh.Position with { Y = (Kind == Treasure.Arrows ? .75f : Small ? .5f : 1.5f) + .08f * Mathf.Sin(_time * 3f) };
    }

    private void Take(Node3D body)
    {
        if (_taken || body is not PlayerController player || player.Hearts <= 0) return;
        _taken = true;
        if (Id != "") GameState.Finish(Id);
        var hud = DungeonDirector.Hud(this);
        if (!Small) Music.Sting("treasure");
        switch (Kind)
        {
            case Treasure.Heart:
                player.Heal(1);
                Sfx.Ui("heart");
                break;
            case Treasure.Arrows:
                player.TakeArrows(8);
                Sfx.Ui("arrows");
                break;
            case Treasure.HeartVessel:
                Satchel.Add("heart_vessel");
                GameState.BonusHearts++;
                player.MaxHearts++;
                player.Heal(player.MaxHearts);
                hud?.Announce("Heart Vessel", "You can bear one more wound.", false);
                break;
            case Treasure.BreathVessel:
                Satchel.Add("breath_vessel");
                GameState.BonusStamina += 20f;
                player.MaxStamina += 20f;
                hud?.Announce("Breath Vessel", "Your stamina runs deeper.", false);
                break;
        }
        VaultKit.Shatter(GetParent(), GlobalPosition + Vector3.Up * .8f, Kind is Treasure.BreathVessel or Treasure.Arrows ? VaultKit.Breath : new Color("ff6a6a"), 14, 3f, true);
        var tween = CreateTween();
        tween.TweenProperty(_mesh, "scale", Vector3.One * .01f, .25f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(QueueFree));
    }
}
