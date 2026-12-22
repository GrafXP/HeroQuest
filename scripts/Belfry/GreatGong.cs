using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>A bronze gong as tall as a man. A greatsword makes it sound, and that starts every machine of the group Wakes.</summary>
public partial class GreatGong : StaticBody3D, IHittable, INamed
{
    [Export] public string Wakes = "";

    public bool Sounded { get; private set; }
    public string Label => "Great Gong";
    private MeshInstance3D _disc;
    private ShaderMaterial _glow;
    private float _swing, _time;

    public override void _Ready()
    {
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("noclimb");
        AddToGroup("hittable");
        VaultKit.Make("Gong", this);
        _disc = VaultKit.Make("GongDisc", this, Vector3.Up * 3.05f);
        _glow = VaultKit.OwnGlow(_disc, "Hour");
        _glow?.SetShaderParameter("pigment", new Color("ff9a3d"));
        VaultKit.Box(this, new Vector3(2.7f, 3.2f, .5f), Vector3.Up * 1.6f);
    }

    public bool TakeHit(in HitInfo hit)
    {
        var at = GlobalPosition + Vector3.Up * 1.7f;
        if (hit.Weapon != WeaponId.Greatsword)
        {
            _swing = Mathf.Max(_swing, .12f);
            Sfx.Play("bell_dumb", at);
            DungeonDirector.Hud(this)?.Whisper("The gong takes the blow with a shrug. The heaviest blade you carry might wake it.");
            return false;
        }
        (_swing, _time) = (1f, 0f);
        Sfx.Play("gong_great", at);
        DungeonDirector.Rumble(this, .2f, 30f);
        VaultKit.Shatter(GetParent(), at, new Color("ffb45e"), 18, 5f, true);
        if (!Sounded)
        {
            Sounded = true;
            foreach (var node in GetTree().GetNodesInGroup(Wakes)) (node as IMechanism)?.Set(true);
        }
        return true;
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _swing = Mathf.MoveToward(_swing, 0f, (float)delta * .45f);
        _disc.Rotation = new Vector3(.34f * _swing * Mathf.Sin(_time * 6f), 0, 0);
        _glow?.SetShaderParameter("glow", (Sounded ? .9f : .1f) + 2f * _swing);
    }
}
