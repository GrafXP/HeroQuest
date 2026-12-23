using Godot;
using HeroQuest.Player;

namespace HeroQuest.Audio;

public enum Area { Nowhere, Highland, Vault }

/// <summary>The sound of the place itself: wind and birds in the highland, still air and drips in the vault. Also the hero's failing heart.</summary>
public partial class Ambience : Node
{
    /// <summary>The highland scenery and the vault put themselves into these groups.</summary>
    public static Area AreaOf(SceneTree tree) =>
        tree.GetFirstNodeInGroup("vault") != null ? Area.Vault : tree.GetFirstNodeInGroup("highland") != null ? Area.Highland : Area.Nowhere;

    private readonly AudioStreamPlayer _wind = new() { Bus = "Ambience", VolumeDb = -80f }, _air = new() { Bus = "Ambience", VolumeDb = -80f }, _night = new() { Bus = "Ambience", VolumeDb = -80f };
    private Area _area = (Area)(-1);
    private float _windLevel, _airLevel, _nightLevel, _next = 2f, _beat, _gust;

    public override void _Ready()
    {
        AddChild(_wind);
        AddChild(_air);
        AddChild(_night);
        _wind.Stream = Sfx.Stream("wind_highland");
        _air.Stream = Sfx.Stream("vault_air");
        _night.Stream = Sfx.Stream("crickets");
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        var area = AreaOf(GetTree());
        if (area != _area)
        {
            _area = area;
            // Stone answers, a meadow does not.
            int sfx = AudioServer.GetBusIndex("Sfx");
            if (sfx >= 0) AudioServer.SetBusEffectEnabled(sfx, 0, area == Area.Vault);
        }
        var hero = GetTree().GetFirstNodeInGroup(Core.Groups.Player) as PlayerController;
        // The wind freshens with the height above the meadow.
        float height = hero == null ? 0f : World.Island.Land.Current != null ? Mathf.Clamp((hero.GlobalPosition.Y - 14f) / 90f, 0f, 1f) : Mathf.Clamp(hero.GlobalPosition.Y / 12f, 0f, 1f);
        _gust += dt;
        // Leave room for attack tells and for the rush of the glider.
        float space = Music.Fighting ? .42f : 1f;
        float wind = .62f + .3f * height + .08f * Mathf.Sin(_gust * .37f);
        if (hero?.Current == PlayerController.State.Glide) wind *= .55f;
        Bed(_wind, "wind_highland", ref _windLevel, area == Area.Highland ? wind * space : 0f, dt);
        Bed(_air, "vault_air", ref _airLevel, area == Area.Vault ? space : 0f, dt);
        // Crickets sing low in the grass, not on the cliffs. They fall silent when something hunts.
        float dark = 1f - World.DayNight.LightAt(this);
        Bed(_night, "crickets", ref _nightLevel, area == Area.Highland && !Music.Fighting ? dark * (1f - .85f * height) : 0f, dt);
        if (hero == null) return;

        _next -= dt;
        if (_next <= 0f && area != Area.Nowhere) _next = area == Area.Highland ? Bird(hero) : Drip(hero);

        _beat -= dt;
        if (hero.Hearts == 1 && _beat <= 0f)
        {
            _beat = 1.15f;
            Sfx.Ui("heartbeat");
        }
    }

    private static void Bed(AudioStreamPlayer player, string name, ref float level, float want, float dt)
    {
        level = Mathf.MoveToward(level, want, dt / 1.6f);
        if (level <= .001f)
        {
            if (player.Playing) player.Stop();
            return;
        }
        player.VolumeDb = SoundBank.All[name].Db + Mathf.LinearToDb(level);
        if (!player.Playing) player.Play();
    }

    private static Vector3 Around(PlayerController hero, float near, float far, float low, float high)
    {
        float a = GD.Randf() * Mathf.Tau, r = Mathf.Lerp(near, far, GD.Randf());
        return hero.GlobalPosition + new Vector3(Mathf.Cos(a) * r, Mathf.Lerp(low, high, GD.Randf()), Mathf.Sin(a) * r);
    }

    private static float Bird(PlayerController hero)
    {
        // They keep quiet while something is hunting.
        if (World.DayNight.LightAt(hero) < .4f)
        {
            if (!Music.Fighting) Sfx.Play("owl", Around(hero, 22f, 45f, 5f, 12f));
            return Mathf.Lerp(16f, 38f, GD.Randf());
        }
        if (!Music.Fighting) Sfx.Play("bird", Around(hero, 14f, 30f, 3f, 9f));
        return Mathf.Lerp(6f, 14f, GD.Randf());
    }

    private static float Drip(PlayerController hero)
    {
        if (!Music.Fighting) Sfx.Play("drip", Around(hero, 4f, 13f, 0f, 2f));
        return Mathf.Lerp(3f, 10f, GD.Randf());
    }
}
