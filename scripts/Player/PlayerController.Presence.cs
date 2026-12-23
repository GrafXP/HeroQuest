using Godot;
using HeroQuest.World;

namespace HeroQuest.Player;

/// <summary>How much of the hero there is to see and to hear. Animals look and listen for it.</summary>
public partial class PlayerController
{
    /// <summary>1 for somebody who walks upright. Less for sneaking and standing still, more for running and fighting.</summary>
    public float Presence
    {
        get
        {
            float speed = HorizontalSpeed;
            float loud = Current switch
            {
                State.Attack or State.Spin or State.JumpAttack or State.Roll or State.Land => 1.35f,
                State.Swim => speed > SwimSpeed * 1.2f ? .95f : .42f,
                State.Glide => .7f,
                State.Aim => speed < .3f ? .5f : .7f,
                _ => _crouched ? speed < .3f ? .3f : .45f : speed < .3f ? .72f : speed < WalkSpeed + .4f ? .85f : speed < RunSpeed + .6f ? 1.1f : 1.4f,
            };
            if (TorchLit) loud *= 1.25f;
            // The dark hides those who carry no light.
            return loud * Mathf.Lerp(TorchLit ? 1f : .72f, 1f, DayNight.LightAt(this));
        }
    }
}
