using System.Collections.Generic;

namespace HeroQuest.Audio;

/// <summary>
/// How loud and how far each sound carries. The build matches the loudest 100 ms of each take
/// where peak headroom allows. Short, sharp contacts need a little more gain here.
/// </summary>
public static class SoundBank
{
    /// <param name="Takes">Number of recordings: name.wav, or name_1.wav, name_2.wav, ...</param>
    /// <param name="Db">Level at full loudness. 0 is a slam next to the hero.</param>
    /// <param name="Near">Metres within which it keeps that level. It halves with every doubling beyond.</param>
    /// <param name="Vary">Random pitch change per play, as a share.</param>
    public readonly record struct Sound(int Takes, float Db, float Near = 7f, float Vary = .04f);

    public static readonly Dictionary<string, Sound> All = new()
    {
        // The hero on foot
        ["step_grass"] = new(6, -13, Vary: .025f), ["step_earth"] = new(6, -13, Vary: .025f), ["step_stone"] = new(6, -11, Vary: .022f),
        ["step_wood"] = new(6, -12, Vary: .025f), ["step_sand"] = new(6, -14, Vary: .03f), ["step_snow"] = new(6, -13, Vary: .03f),
        ["step_water"] = new(6, -11, Vary: .035f),
        ["jump"] = new(2, -15), ["land"] = new(3, -13), ["land_hard"] = new(2, -8), ["roll"] = new(3, -12),
        ["climb_grab"] = new(4, -16, Vary: .04f), ["climb_leap"] = new(1, -12), ["mantle"] = new(1, -13),
        ["hurt"] = new(3, -4), ["heartbeat"] = new(1, -14, Vary: 0), ["exhausted"] = new(1, -11), ["fall"] = new(1, -8, Vary: 0),
        ["glide_open"] = new(1, -8), ["glide_close"] = new(1, -11), ["glide_wind"] = new(1, -17, Vary: 0),

        // Weapons
        ["swing_light"] = new(4, -10), ["swing_heavy"] = new(4, -9), ["swing_thrust"] = new(3, -11), ["swing_spin"] = new(2, -9),
        ["plunge"] = new(1, -8), ["slam"] = new(2, -1, 9), ["charge"] = new(1, -13, Vary: 0), ["charge_ready"] = new(1, -11, Vary: 0),
        ["hit_light"] = new(4, -6), ["hit_heavy"] = new(4, -3), ["hit_critical"] = new(1, -5, 14, 0), ["clang"] = new(3, -9), ["block"] = new(3, -6),
        ["draw_blade"] = new(2, -12), ["sheathe_blade"] = new(2, -13), ["draw_haft"] = new(2, -13), ["sheathe_haft"] = new(2, -13),
        ["throw_whirl"] = new(1, -9, 6, 0), ["throw_stick"] = new(2, -5, 10), ["throw_recall"] = new(1, -11), ["catch"] = new(1, -9),
        ["bow_draw"] = new(2, -14, Vary: .02f), ["bow_shoot"] = new(3, -8), ["arrow_stone"] = new(3, -9, 10), ["arrow_flesh"] = new(3, -5, 12),

        // Interface
        ["heart"] = new(1, -14, Vary: 0), ["arrows"] = new(1, -12), ["lock_on"] = new(1, -17, Vary: 0), ["lock_off"] = new(1, -19, Vary: 0),
        ["portal"] = new(1, -9, Vary: 0), ["tablet"] = new(1, -17, Vary: 0),

        // Gnarl
        ["gnarl_roar"] = new(2, -5, 10, .05f), ["gnarl_swing"] = new(2, -7), ["gnarl_club"] = new(2, -3, 8), ["gnarl_hurt"] = new(3, -9, 7, .06f),
        ["gnarl_death"] = new(1, -6, 9), ["gnarl_step"] = new(4, -12, 5, .06f),

        // Clinker
        ["clinker_step"] = new(5, -21, 4, .12f), ["clinker_coil"] = new(2, -9, 7, .06f), ["clinker_leap"] = new(2, -8, 7, .06f),
        ["clinker_flip"] = new(1, -6), ["clinker_hurt"] = new(3, -7, 7, .06f), ["clinker_death"] = new(2, -4, 8),

        // Whistler
        ["whistler_call"] = new(4, -13, 8, .05f), ["whistler_inhale"] = new(1, -8, 9), ["whistler_shoot"] = new(2, -6, 9),
        ["whistler_hurt"] = new(2, -7), ["whistler_death"] = new(1, -4, 9),
        ["orb_hum"] = new(1, -13, 4, 0), ["orb_return"] = new(1, -4, 9), ["orb_burst"] = new(2, -7, 8),

        // Borrun
        ["borrun_roar"] = new(1, -3, 16, 0), ["borrun_step"] = new(4, -10, 9), ["borrun_stomp"] = new(1, -3, 14), ["borrun_rake"] = new(2, -5, 12),
        ["borrun_charge"] = new(1, -6, 11, 0), ["borrun_crash"] = new(1, -3, 16), ["borrun_shell"] = new(1, -5, 11), ["borrun_inhale"] = new(1, -7, 12, 0),
        ["borrun_spit"] = new(2, -3, 12), ["borrun_hurt"] = new(3, -6, 11), ["borrun_death"] = new(1, -3, 18, 0),

        // Bells and machines of the belfry
        ["bell_dusk"] = new(1, -5, 20, 0), ["bell_dawn"] = new(1, -5, 20, 0), ["bell_noon"] = new(1, -5, 20, 0), ["bell_midnight"] = new(1, -5, 20, 0),
        ["bell_dumb"] = new(2, -9, 9), ["bell_small"] = new(1, -8, 12, .01f), ["hour_turn"] = new(1, -11, Vary: 0), ["rope_cut"] = new(1, -4, 12), ["bridge_fall"] = new(1, -1, 20, 0),
        ["gong_great"] = new(1, -4, 20, 0), ["wall_break"] = new(1, -2, 12), ["clockwork"] = new(1, -21, 7, 0),

        // Tocsin
        ["tocsin_step"] = new(4, -13, 8, .08f), ["tocsin_snap"] = new(2, -4, 10), ["tocsin_ring"] = new(2, -4, 13, .02f), ["tocsin_toll"] = new(1, -2, 16, .02f),
        ["tocsin_spin"] = new(1, -7, 9, 0), ["tocsin_hurt"] = new(3, -6, 11, .05f), ["tocsin_wake"] = new(1, -4, 16, 0), ["tocsin_death"] = new(1, -3, 18, 0),

        // Vesper
        ["vesper_screech"] = new(1, -4, 18, .02f), ["vesper_flap"] = new(3, -13, 9, .06f), ["vesper_dive"] = new(2, -6, 12), ["vesper_spit"] = new(2, -6, 12),
        ["vesper_hurt"] = new(3, -7, 12, .05f), ["vesper_death"] = new(1, -4, 18, 0),

        // The Verger
        ["verger_step"] = new(3, -11, 8, .05f), ["verger_swing"] = new(3, -6, 10), ["verger_guard"] = new(2, -4, 10), ["verger_slam"] = new(1, -3, 14),
        ["verger_hurt"] = new(3, -6, 11, .05f), ["verger_wake"] = new(1, -5, 16, 0), ["verger_death"] = new(1, -3, 18, 0),

        // Curfew
        ["curfew_wake"] = new(1, -2, 24, 0), ["curfew_toll"] = new(1, -3, 22, 0), ["curfew_call"] = new(1, -4, 20, .03f), ["curfew_chain"] = new(2, -10, 11), ["curfew_fist"] = new(2, -3, 16),
        ["curfew_crack"] = new(1, -3, 14), ["curfew_crash"] = new(1, -1, 26, 0), ["curfew_spin"] = new(1, -6, 13, 0), ["curfew_hurt"] = new(3, -5, 18, .04f), ["curfew_death"] = new(1, -2, 26, 0),

        // The Lighthouse, and the Lamplighter
        ["mirror_turn"] = new(2, -9, 14, .02f), ["shell_light"] = new(1, -9, 14, .01f), ["shell_lock"] = new(1, -4, 20, 0), ["glass_unfold"] = new(1, -8, 16, 0), ["glass_fold"] = new(1, -10, 14, 0), ["glass_ring"] = new(2, -6, 14, .02f),
        ["feather_ring"] = new(2, -5, 22, .02f), ["foghorn"] = new(1, -1, 40, 0),
        ["lamp_glint"] = new(2, -5, 24, 0), ["lamp_dart"] = new(2, -6, 14), ["lamp_band"] = new(1, -5, 20, 0), ["lamp_sweep"] = new(1, -4, 18, 0), ["lamp_clear"] = new(1, -4, 22, 0), ["lamp_hurt"] = new(2, -6, 16, .04f),

        // The Drowned Mill, and the Ferryman
        ["water_rise"] = new(1, -5, 22, 0), ["water_fall"] = new(1, -5, 22, 0), ["ferry_oar"] = new(2, -4, 22, .03f), ["ferry_foam"] = new(1, -4, 24, 0), ["ferry_flood"] = new(1, -2, 24, 0),
        ["ferry_strain"] = new(2, -4, 22, .03f), ["ferry_hurt"] = new(2, -4, 20, .04f),

        // The Overgrown Crypt, and the Gardener
        ["root_shrink"] = new(2, -6, 14, .04f), ["root_grow"] = new(2, -9, 12, .04f), ["root_seam"] = new(1, -4, 20, .02f), ["root_lash"] = new(1, -3, 22, .03f), ["thorn_gather"] = new(1, -5, 24, .02f), ["thorn_fan"] = new(2, -5, 24, .03f),
        ["grave_knock"] = new(1, -3, 16, 0), ["casket_fall"] = new(1, 0, 24, 0), ["drum_turn"] = new(1, -6, 14, .02f), ["lamp_hood"] = new(1, -7, 14, .02f), ["glove_break"] = new(1, 0, 26, 0), ["chain_run"] = new(1, 0, 30, 0),
        ["gard_groan"] = new(2, -4, 24, .03f), ["gard_hurt"] = new(2, -3, 24, .03f), ["gard_tired"] = new(1, -5, 22, .02f), ["sink_fall"] = new(1, -2, 90, 0),
        // Beneath the Land, and the Borrower
        ["wet_step"] = new(2, -7, 16, .03f), ["wet_settle"] = new(1, -4, 24, .02f), ["wet_dry"] = new(1, -9, 26, .02f), ["splash_small"] = new(1, -8, 10), ["flood_organ"] = new(1, 0, 60, 0), ["pipe_note"] = new(1, -6, 24, 0),
        ["great_glass"] = new(2, -4, 36, .01f), ["glass_break"] = new(1, -2, 36, .02f), ["seat_light"] = new(1, -4, 40, 0),
        ["borrower_breath"] = new(1, -15, 26, 0), ["borrower_huff"] = new(3, -5, 26, .04f), ["borrower_hurt"] = new(2, -2, 34, .03f), ["borrower_rise"] = new(1, 0, 40, 0), ["borrower_pass"] = new(2, -7, 16, .05f), ["borrower_grab"] = new(1, -2, 28, .03f), ["borrower_fall"] = new(1, 0, 50, 0),
        // The Salt Coast
        ["tide_out"] = new(1, 2, 160, 0), ["tide_run"] = new(1, -7, 40, 0), ["tide_bell"] = new(1, -2, 60, 0), ["pump_creak"] = new(1, -14, 24, 0), ["bone_hum"] = new(1, -13, 26, 0),
        // The Grey Moor
        ["step_moss"] = new(5, -11, Vary: .04f), ["bog_bubble"] = new(4, -10, 14, .06f), ["bog_swallow"] = new(1, -3, 20, 0), ["bog_hum"] = new(1, -17, 40, 0), ["road_rise"] = new(1, -1, 34, 0), ["stone_hum"] = new(1, -5, 36, 0), ["stone_answer"] = new(1, 0, 60, 0),
        // The Forge in the Snow, and the Smith
        ["blast_air"] = new(1, -13, 9, 0), ["ice_melt"] = new(2, -7, 14, .04f), ["ice_grow"] = new(2, -8, 14, .04f), ["snow_fall"] = new(1, -4, 18, .02f), ["metal_pour"] = new(1, -3, 24, .02f), ["metal_seethe"] = new(1, -16, 9, 0),
        ["metal_ping"] = new(3, -7, 24, 0), ["metal_quench"] = new(1, -3, 22, .02f), ["metal_set"] = new(1, -3, 28, 0), ["ring_pierce"] = new(1, -4, 30, 0), ["ring_row"] = new(1, -3, 40, 0), ["anvil_ring"] = new(1, -4, 30, .02f),
        ["collar_drop"] = new(1, -2, 30, 0), ["smith_hum"] = new(2, -5, 24, .02f), ["smith_huff"] = new(3, -5, 22, .04f), ["smith_laugh"] = new(1, -4, 30, 0),
        ["ice_ring"] = new(3, -5, 24, 0), ["ice_break"] = new(1, -1, 34, 0), ["rope_brake"] = new(1, -2, 40, 0),

        // Stonework and wind
        ["stone_slide"] = new(1, -9, 8, 0), ["stone_stop"] = new(2, -3, 9), ["stone_knock"] = new(2, -7), ["stone_lock"] = new(1, -5, 10), ["stone_return"] = new(1, -8, 8),
        ["vane_turn"] = new(2, -7, 8), ["wheel_spin"] = new(1, -17, 5, 0), ["gate_open"] = new(1, -3, 10), ["gate_close"] = new(1, -1, 11),
        ["iris_open"] = new(1, 0, 24, 0), ["vent_wake"] = new(2, -9, 6), ["updraft"] = new(1, -17, 4, 0),
        ["urn_break"] = new(3, -5), ["seed_hum"] = new(1, -16, 4, 0), ["seed_reveal"] = new(1, -6, 14, 0), ["switch_strike"] = new(1, -6),
        ["straw_hit"] = new(3, -5, 8), ["dummy_fall"] = new(1, -7), ["bullseye"] = new(1, -12, 60, 0),

        // Places
        ["wind_highland"] = new(1, -12, Vary: 0), ["vault_air"] = new(1, -19, Vary: 0), ["fire"] = new(1, -17, 2.5f, 0),
        ["bird"] = new(7, -10, 13, .06f), ["drip"] = new(5, -17, 5, .12f),
        ["umber_rise"] = new(1, -3, 12), ["umber_dive"] = new(1, -5, 9), ["umber_dig"] = new(3, -10, 9, .07f), ["umber_growl"] = new(3, -6, 11, .06f), ["umber_fear"] = new(2, -7, 9, .06f),
        ["umber_swipe"] = new(2, -6), ["umber_step"] = new(4, -12, 6, .08f), ["umber_hurt"] = new(3, -7, 8, .06f), ["umber_death"] = new(1, -4, 12),
        ["satchel_open"] = new(1, -15, Vary: 0), ["satchel_shut"] = new(1, -15, Vary: 0), ["page_turn"] = new(3, -18, Vary: .015f), ["satchel_put"] = new(1, -16), ["item_take"] = new(2, -13), ["eat"] = new(3, -10, 6),
        ["coffer_open"] = new(1, -6, 9), ["coffer_locked"] = new(1, -9, 7), ["torch_light"] = new(1, -8, 8), ["torch_out"] = new(1, -12, 6), ["camp_rest"] = new(1, -10, Vary: 0),
        ["crickets"] = new(1, -24, Vary: 0), ["owl"] = new(3, -13, 16, .03f), ["surf"] = new(1, -9, 15, 0), ["brook"] = new(1, -13, 6, 0), ["splash"] = new(1, -6, 10), ["waterfall"] = new(1, -6, 14, 0), ["sink_inhale"] = new(1, -5, 34, 0), ["sink_exhale"] = new(1, -2, 38, 0),
        ["plunge_water"] = new(2, -3, 16), ["swim_stroke"] = new(3, -15, 6), ["swim_kick"] = new(3, -13, 7), ["water_out"] = new(2, -12, 7), ["drown"] = new(1, -5, 9, 0),
        // The animals.
        ["deer_call"] = new(2, -8, 16), ["stag_roar"] = new(1, -7, 26), ["goat_bleat"] = new(3, -9, 16, .06f), ["wolf_howl"] = new(3, -8, 46, .03f), ["wolf_growl"] = new(3, -9, 11), ["wolf_bite"] = new(3, -7, 10), ["wolf_hurt"] = new(2, -8, 13),
        ["bear_roar"] = new(2, -2, 26, .03f), ["bear_growl"] = new(3, -7, 13), ["boar_grunt"] = new(4, -9, 10, .07f), ["boar_squeal"] = new(2, -8, 16), ["fox_bark"] = new(2, -11, 18), ["small_squeak"] = new(3, -16, 7, .08f), ["snuffle"] = new(3, -17, 5, .08f),
        ["hoof"] = new(5, -14, 8, .08f), ["paw"] = new(4, -20, 5, .08f), ["adder_hiss"] = new(2, -11, 7), ["crab_click"] = new(4, -16, 5, .08f), ["frog_croak"] = new(4, -15, 9, .06f), ["seal_bark"] = new(3, -9, 18, .05f),
        ["duck_quack"] = new(4, -11, 12, .06f), ["gull_cry"] = new(4, -12, 22, .05f), ["raven_caw"] = new(4, -11, 20, .05f), ["eagle_cry"] = new(2, -9, 42, .03f), ["heron_croak"] = new(2, -10, 16), ["wing_flap"] = new(4, -18, 7, .1f), ["flock_up"] = new(2, -9, 12),
        ["fish_leap"] = new(3, -12, 9, .07f), ["dolphin_talk"] = new(3, -13, 16), ["dolphin_blow"] = new(2, -11, 14), ["roast"] = new(1, -9, Vary: 0), ["skin"] = new(1, -11),
    };

    public static string File(string name, int take) =>
        All[name].Takes == 1 ? $"res://assets/audio/sfx/{name}.wav" : $"res://assets/audio/sfx/{name}_{take + 1}.wav";
}
