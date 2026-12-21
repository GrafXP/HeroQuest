namespace HeroQuest.Audio;

/// <summary>Notices the footfalls of a looping gait. The clips start on the contact of the left foot and reach the right one halfway.</summary>
public struct Footfall
{
    private string _clip;
    private float _phase;

    /// <summary>Call every frame with the clip that is playing. beats is the number of footfalls per loop.</summary>
    public bool Lands(string clip, float phase, int beats = 2)
    {
        bool same = clip == _clip;
        int before = (int)(_phase * beats), now = (int)(phase * beats);
        (_clip, _phase) = (clip, phase);
        return same && before != now;
    }
}
