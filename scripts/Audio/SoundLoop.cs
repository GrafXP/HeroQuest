using Godot;

namespace HeroQuest.Audio;

/// <summary>
/// A sound that lasts: a fire, a vent, a sliding stone. It hangs on its source; Level (0..1) fades
/// it in and out, and it only plays while it can be heard.
/// </summary>
public partial class SoundLoop : AudioStreamPlayer3D
{
    /// <summary>Loudness to fade to.</summary>
    public float Level;
    /// <summary>Playback speed to glide to.</summary>
    public float Pitch = 1f;
    /// <summary>Metres above the source over which the sound stretches, for columns of air.</summary>
    public float Column;

    private string _name;
    private SoundBank.Sound _sound;
    private float _now, _fade;
    private Vector3 _base;

    public static SoundLoop On(Node3D source, string name, float level = 1f, Vector3 at = default, float fade = .2f)
    {
        var loop = new SoundLoop { _name = name, _sound = SoundBank.All[name], _base = at, Position = at, Level = level, _fade = fade, Bus = "Sfx" };
        loop.AddToGroup(Sfx.PlaybackGroup);
        source.AddChild(loop);
        return loop;
    }

    public override void _Process(double delta)
    {
        // The recordings arrive with the first hero, which may be after this node.
        if (Stream == null && (Stream = Sfx.Stream(_name)) == null) return;
        float dt = (float)delta;
        _now = Mathf.MoveToward(_now, Level, dt / _fade);
        PitchScale = Mathf.Max(.05f, Mathf.MoveToward(PitchScale, Pitch, dt * 2f));
        var ear = GetViewport().GetCamera3D();
        if (Column > 0f && ear != null)
            GlobalPosition = GetParent<Node3D>().GlobalPosition + _base + Vector3.Up * Mathf.Clamp(ear.GlobalPosition.Y - GetParent<Node3D>().GlobalPosition.Y, 0f, Column);
        Sfx.Place(this, _sound, Mathf.LinearToDb(Mathf.Max(_now, .001f)));
        // Out of earshot it stands still. Its loudness is down to nothing there, so this makes no click.
        if (_now <= .001f || ear != null && ear.GlobalPosition.DistanceTo(GlobalPosition) > MaxDistance)
        {
            if (Playing) Stop();
            return;
        }
        if (!Playing) Play(GD.Randf() * (float)Stream.GetLength());
    }
}
