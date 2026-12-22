using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.Dungeon;

/// <summary>Loose masonry in front of an opening. The greatsword brings it down, in two blows or one great one.</summary>
public partial class CrackedWall : StaticBody3D, IHittable, INamed
{
    /// <summary>The mesh is a 2 x 2 m panel standing on the node.</summary>
    [Export] public Vector2 Size = new(2.4f, 2f);

    public string Label => "Cracked Wall";
    private float _left = 4f;
    private MeshInstance3D _mesh;

    public override void _Ready()
    {
        CollisionLayer = Layers.World | Layers.Hittable;
        CollisionMask = 0;
        AddToGroup("noclimb");
        AddToGroup("hittable");
        _mesh = VaultKit.Make("CrackedWall", this);
        _mesh.Scale = new Vector3(Size.X / 2f, Size.Y / 2f, 1f);
        VaultKit.Box(this, new Vector3(Size.X, Size.Y, .5f), Vector3.Up * Size.Y / 2f);
    }

    public bool TakeHit(in HitInfo hit)
    {
        var at = GlobalPosition + Vector3.Up * Size.Y / 2f;
        if (hit.Weapon != WeaponId.Greatsword)
        {
            Sfx.Play("arrow_stone", at);
            DungeonDirector.Hud(this)?.Whisper("Mortar trickles from the cracks. This wall wants a heavier blow.");
            return false;
        }
        _left -= hit.Damage;
        Fx.Dust(GetParent(), at, 1.4f);
        VaultKit.Shatter(GetParent(), at, new Color("8a8375"), 26, 5f);
        DungeonDirector.Rumble(this, .2f, 20f);
        if (_left > 0f)
        {
            Sfx.Play("wall_break", at, -5f, 1.25f);
            var shake = CreateTween();
            for (int i = 0; i < 4; i++) shake.TweenProperty(_mesh, "position:x", (i % 2 == 0 ? .05f : -.05f) * (1f - i * .2f), .04f);
            shake.TweenProperty(_mesh, "position:x", 0f, .04f);
            return true;
        }
        Sfx.Play("wall_break", at);
        for (int i = 0; i < 3; i++) VaultKit.Shatter(GetParent(), at + new Vector3(0, .5f * (i - 1), 0), new Color("6f6a62"), 22, 6f);
        QueueFree();
        return true;
    }
}
