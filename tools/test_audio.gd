# Checks that the right sounds and music start. It cannot tell whether they sound good.
#   dotnet build, then godot --headless --path . --fixed-fps 60 --script tools/test_audio.gd [-- --only=ground,duel]
extends SceneTree

const SFX = "res://assets/audio/sfx/"
const STEPS := ["step_grass", "step_earth", "step_stone", "step_wood", "step_sand", "step_snow", "step_water"]
const ROOMS = {
    "TestRoom": preload("res://scenes/TestRoom.tscn"),
    "BreathlessVault": preload("res://scenes/BreathlessVault.tscn"),
    "HourlessBelfry": preload("res://scenes/HourlessBelfry.tscn"),
}
var player: CharacterBody3D
var camera: Node3D
var level: Node3D
var audio: Node
var held := []
var scenario := ""
var checks := 0
var failures := 0

func _initialize():
    run.call_deferred()

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="):
            only = Array(arg.trim_prefix("--only=").split(","))
    for name in ["files", "ground", "moves", "inventory", "duel", "escape", "defeat", "things", "vault", "stones", "giant", "belfry", "keeper", "last_bell"]:
        if only.is_empty() or only.has(name):
            scenario = name
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
    print("Audio %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    # The dummy mixer runs in real time even at --fixed-fps. Release the players
    # and let the audio thread consume their stop requests before engine shutdown.
    if current_scene:
        current_scene.free()
    if root.has_node("Audio"):
        root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

func check(ok: bool, message: String):
    checks += 1
    if not ok:
        failures += 1
        push_error("%s / %s (music: %s)" % [scenario, message, music()])

func keys(actions: Array):
    for action in held:
        if not actions.has(action):
            Input.action_release(action)
    for action in actions:
        if not held.has(action):
            Input.action_press(action)
    held = actions

func tick(count: int, actions = null):
    if actions != null:
        keys(actions)
    for i in count:
        await physics_frame

## Tests run faster than music plays, so each one starts with fresh players unless it is about travelling.
func open(scene: String, travel := false):
    keys([])
    if current_scene:
        current_scene.free()
    if not travel and root.has_node("Audio"):
        root.get_node("Audio").free()
    root.get_node("GameInput").call("Settle")
    level = ROOMS[scene].instantiate()
    root.add_child(level)
    current_scene = level
    player = get_first_node_in_group("player")
    camera = player.get_node("CameraRig")
    await tick(10)
    audio = root.get_node("Audio")

func put(at: Vector3, toward: Vector3):
    keys([])
    var d := toward - at
    player.call("Teleport", at, atan2(-d.x, -d.z))
    camera.call("SetYaw", atan2(-d.x, -d.z))
    await tick(12)

func count(sound: String) -> int:
    var n: int = audio.call("CountOf", sound)
    if n < 0:
        push_error("no sound called " + sound)
        failures += 1
    return n

func music() -> String:
    return root.get_node("Audio/Music").call("Playing") if root.has_node("Audio/Music") else "none"

func hears(piece: String) -> bool:
    return Array(music().split(",")).has(piece)

## Wait until the piece plays (or no longer does).
func wait_for(piece: String, limit: int, playing := true) -> bool:
    for i in limit:
        if hears(piece) == playing:
            return true
        await tick(1)
    return false

func loops(node: Node, sound: String) -> bool:
    return node.find_children("*", "AudioStreamPlayer3D", true, false).any(func(p): return p.playing and p.stream and p.stream.resource_path.ends_with("/%s.wav" % sound))

# ---- files ----------------------------------------------------------------------------------
func files():
    await open("TestRoom")
    var takes := {}
    for file in DirAccess.get_files_at(SFX):
        if not file.ends_with(".wav.import"):
            continue
        var name := file.trim_suffix(".wav.import")
        var numbered := name.get_slice("_", name.get_slice_count("_") - 1).is_valid_int()
        var key := name.left(name.rfind("_")) if numbered else name
        takes[key] = takes.get(key, 0) + 1
    # Every file is in the table with all its takes. The other direction fails when the game loads them.
    var table := FileAccess.get_file_as_string("res://scripts/Audio/SoundBank.cs")
    for key in takes:
        check(table.contains('["%s"] = new(%d,' % [key, takes[key]]), "%s with %d takes is not in SoundBank" % [key, takes[key]])
        check(count(key) >= 0, "%s is known" % key)
    check(takes.size() == table.count('"] = new('), "SoundBank lists %d sounds, there are files for %d" % [table.count('"] = new('), takes.size()])
    for step in STEPS:
        check(takes.get(step, 0) >= 6, "at least six distinct takes for " + step)
    for bus in ["World", "Music", "Sfx", "Ambience", "Interface"]:
        check(AudioServer.get_bus_index(bus) > 0, "bus " + bus)
    for bus in ["Music", "Sfx", "Ambience"]:
        check(AudioServer.get_bus_send(AudioServer.get_bus_index(bus)) == "World", bus + " follows the inventory fade")
    check(AudioServer.get_bus_send(AudioServer.get_bus_index("Interface")) == "Master", "menu sounds bypass the inventory fade")
    for bed in ["wind_highland", "vault_air"]:
        var stream := load(SFX + bed + ".wav") as AudioStreamWAV
        check(stream.stereo and stream.loop_mode == AudioStreamWAV.LOOP_FORWARD, bed + " is a looping stereo bed")
    for layers in [["vault_deep", "vault_breath", "vault_awake"], ["borrun_giant", "borrun_rage"], ["belfry_dusk", "belfry_tongues", "belfry_peal"], ["keeper_hunt", "keeper_fury"],
            ["curfew_toll", "curfew_deaf", "curfew_rage"]]:
        var length := 0.0
        for layer in layers:
            var stem := load("res://assets/audio/music/%s.ogg" % layer) as AudioStreamOggVorbis
            check(stem.loop and stem.get_length() > 0.0, layer + " loops")
            if length > 0.0:
                check(absf(stem.get_length() - length) < 1.0 / 44100, layer + " stays in sync")
            length = stem.get_length()
    return true

# ---- the hero -------------------------------------------------------------------------------
func stride(at: Vector3, toward: Vector3, surface: String, extra := []):
    await put(at, toward)
    var before := {}
    for s in STEPS:
        before[s] = count(s)
    await tick(90, ["move_forward"] + extra)
    keys([])
    await tick(20)
    for s in before:
        var steps: int = count(s) - before[s]
        check(steps >= 3 and steps <= 9 if s == surface else steps <= 1, "%d %s while running on %s at %v" % [steps, s, surface, at])

func ground():
    await open("TestRoom")
    for foe in get_nodes_in_group("enemies"):
        foe.queue_free()
    await stride(Vector3(-9, .1, 26), Vector3(-9, .1, 10), "step_grass")
    await stride(Vector3(-1.2, .1, 24), Vector3(0, .1, 14), "step_earth")
    # Creeping is quieter than running but still heard, standing is silent.
    var before := count("step_grass")
    await put(Vector3(-9, .1, 26), Vector3(-9, .1, 10))
    await tick(60, [])
    check(count("step_grass") == before, "no steps while standing")
    # The pier is short enough that a full sprint takes the hero into the pond.
    var pond := Vector3(-30, 0, 31)
    var deck := Vector3(cos(deg_to_rad(20.)), 0, sin(deg_to_rad(20.)))
    await put(pond + deck * 12.9 + Vector3.UP * .4, pond)
    var planks := count("step_wood")
    var wet := count("step_water")
    await tick(56, ["move_forward"])
    check(count("step_wood") >= planks + 2 and count("step_water") == wet, "wooden steps above the pond")
    var shore := Vector3(cos(deg_to_rad(-46.)), 0, sin(deg_to_rad(-46.)))
    await put(pond + shore * 12.6 + Vector3.UP * .08, pond)
    var sand := count("step_sand")
    await tick(3, ["jump"])
    await tick(67, [])
    check(count("step_sand") == sand + 2, "jumping on the dry beach")
    await open("BreathlessVault")
    await stride(Vector3(0, .1, 8), Vector3(0, .1, 40), "step_stone")
    return true

func moves():
    await open("TestRoom")
    for foe in get_nodes_in_group("enemies"):
        foe.queue_free()
    await put(Vector3(-9, .1, 24), Vector3(-9, .1, 10))
    var plan := {"jump": ["jump", 70], "roll": ["roll", 50], "swing_light": ["attack", 60]}
    for sound in plan:
        var before := count(sound)
        var contacts := count("step_grass")
        await tick(2, ["move_forward", plan[sound][0]] if sound == "roll" else [plan[sound][0]])
        await tick(plan[sound][1], [])
        check(count(sound) == before + 1, "%s once, got %d" % [sound, count(sound) - before])
        if sound == "jump":
            check(count("step_grass") - contacts == 2, "takeoff and landing both use the grass underfoot")
    check(count("land") >= 1, "the jump ends in a landing")
    # A long fall, caught with the glider.
    var opened := count("glide_open")
    await put(Vector3(-9, 26, 24), Vector3(-9, 26, 10))
    await tick(20)
    await tick(3, ["jump"])
    await tick(60, [])
    check(count("glide_open") == opened + 1 and loops(player, "glide_wind"), "gliding rustles and rushes")
    await tick(2, ["jump"])
    var hard := count("land_hard") + count("hurt")
    await tick(260, [])
    check(player.is_on_floor() and count("land_hard") + count("hurt") > hard, "falling from the glider ends hard")
    check(not loops(player, "glide_wind"), "the rush ends on the ground")
    return true

func press(action: String):
    for down in [true, false]:
        var event := InputEventAction.new()
        event.action = action
        event.pressed = down
        Input.parse_input_event(event)
        await tick(2)

func inventory():
    await open("TestRoom")
    for foe in get_nodes_in_group("enemies"):
        foe.queue_free()
    await put(Vector3(-28, .1, 15), Vector3(-30, 0, 31))
    check(await wait_for("highland", 400), "music starts before the satchel opens")
    await tick(60)
    var music_players := audio.get_node("Music").get_children().filter(func(p): return p.playing)
    var ambience := audio.get_node("Ambience").get_children().filter(func(p): return p.playing)
    if music_players.is_empty() or ambience.is_empty(): return false
    var tune: AudioStreamPlayer = music_players[0]
    var wind: AudioStreamPlayer = ambience[0]
    check(loops(level, "brook"), "brook plays at the pond")
    var world := AudioServer.get_bus_index("World")
    var ui := AudioServer.get_bus_index("Interface")
    var initial := AudioServer.get_bus_volume_db(ui)
    await press("satchel")
    await tick(18)
    check(paused and not player.can_process(), "the inventory still pauses gameplay")
    check(tune.playing and wind.playing and not tune.stream_paused and not wind.stream_paused, "music and wind keep playing")
    check(loops(level, "brook"), "the brook keeps playing")
    check(world > 0 and AudioServer.get_bus_volume_db(world) < -2 and AudioServer.get_bus_volume_db(world) > -16, "world is quieter but audible")
    check(AudioServer.get_bus_volume_db(ui) == initial and count("satchel_open") == 1, "menu feedback stays clear")
    var position := tune.get_playback_position()
    OS.delay_msec(100) # The headless audio mixer advances in real time.
    await tick(2)
    check(tune.get_playback_position() > position, "music advances while browsing")
    await press("ui_cancel")
    await tick(24)
    check(not paused and world > 0 and is_zero_approx(AudioServer.get_bus_volume_db(world)), "closing restores the mix")
    await press("pause")
    check(paused and tune.stream_paused and wind.stream_paused, "the normal pause menu still pauses audio")
    await press("pause")
    await press("satchel")
    await press("satchel")
    await press("satchel")
    await tick(18)
    check(paused and world > 0 and is_equal_approx(AudioServer.get_bus_volume_db(world), -8.), "rapid toggling leaves one fade")
    level.free()
    await tick(24)
    check(not paused and world > 0 and is_zero_approx(AudioServer.get_bus_volume_db(world)), "leaving the scene restores the mix")
    return true

# ---- the music of the highland --------------------------------------------------------------
func gnarls() -> Array:
    return get_nodes_in_group("enemies").filter(func(e): return e.scene_file_path.ends_with("Gnarl.tscn"))

## One Gnarl on its own in the meadow.
func lone_gnarl() -> Node3D:
    await open("TestRoom")
    for foe in get_nodes_in_group("enemies"):
        foe.free()
    await put(Vector3(-9, .1, 24), Vector3(-9, .1, 10))
    var foe: Node3D = load("res://scenes/Gnarl.tscn").instantiate()
    foe.position = Vector3(-9, .1, 7)   # too far to notice the hero by itself
    level.add_child(foe)
    await tick(4)
    return foe

func duel():
    var foe := await lone_gnarl()
    check(await wait_for("highland", 400), "the meadow has a tune")
    var roars := count("gnarl_roar")
    foe.call("Provoke")
    check(await wait_for("battle", 40), "an angry Gnarl brings the battle music")
    check(await wait_for("highland", 200, false), "the tune makes way")
    check(count("gnarl_roar") == roars + 1, "it roars")
    # Let it fight for a while: long enough for a fanfare.
    for i in 1500:
        if count("gnarl_club") > 0 and i > 420:
            break
        player.call("Heal", 9)
        await tick(1)
    check(count("gnarl_swing") > 0 and count("gnarl_club") > 0, "its club whooshes and lands")
    check(hears("battle"), "music lasts as long as the fight")
    var hits := count("hit_light") + count("hit_heavy")
    for i in 60:
        if foe.get("Health") <= 0:
            break
        player.call("Heal", 9)
        await put(foe.global_position + Vector3(0, 0, 1.6), foe.global_position)
        await tick(2, ["attack"])
        await tick(26, [])
    check(foe.get("Health") <= 0 and count("gnarl_death") == 1, "it falls with a sound")
    check(count("hit_light") + count("hit_heavy") > hits, "the blows are heard")
    check(await wait_for("fight_won", 60), "a won fight ends with a fanfare")
    check(await wait_for("battle", 200, false), "the battle music ends")
    check(await wait_for("highland", 200), "the tune goes on")
    return true

func escape():
    var foe := await lone_gnarl()
    foe.call("Provoke")
    check(await wait_for("battle", 40), "battle music")
    await put(Vector3(30, .1, -30), Vector3(40, .1, -30))
    foe.global_position = Vector3(-30, .1, 30)
    await tick(120)
    check(hears("battle"), "it does not stop at once")
    check(await wait_for("battle", 600, false), "it stops when the hero got away")
    check(not hears("fight_won"), "running is not winning")
    return true

func defeat():
    var foe := await lone_gnarl()
    foe.call("Provoke")
    await wait_for("battle", 40)
    var beats := count("heartbeat")
    player.set("Hearts", 1)
    for i in 2400:
        if player.get("Hearts") <= 0:
            break
        await tick(1)
    check(player.get("Hearts") <= 0, "the Gnarl wins")
    check(count("heartbeat") > beats, "the last heart is heard beating")
    check(await wait_for("defeat", 30), "defeat has its music")
    check(await wait_for("battle", 120, false), "and the battle is over")
    for i in 900:
        if player.get("Hearts") > 0:
            break
        await tick(1)
    check(player.get("Hearts") > 0 and await wait_for("defeat", 120, false), "it ends when the hero is back")
    return true

# ---- things to find -------------------------------------------------------------------------
func things():
    await open("BreathlessVault")
    await wait_for("vault_entered", 200)
    await put(Vector3(0, .1, 8), Vector3(0, .1, 40))
    player.set("Hearts", 2)
    for kind in [[0, "heart"], [3, "arrows"]]:
        var before := count(kind[1])
        var drop = load("res://scripts/Dungeon/Pickup.cs").new()
        drop.set("Kind", kind[0])
        level.add_child(drop)
        drop.global_position = player.global_position
        await tick(12)
        check(count(kind[1]) == before + 1, "picking up %s" % kind[1])
    var vessel = load("res://scripts/Dungeon/Pickup.cs").new()
    vessel.set("Kind", 1)
    level.add_child(vessel)
    vessel.global_position = player.global_position
    await tick(12)
    check(hears("treasure"), "a vessel has a fanfare")
    var urn: Node3D = level.find_children("*", "", true, false).filter(func(n): return n.get_script() and n.get_script().resource_path.ends_with("/Urn.cs"))[0]
    var broken := count("urn_break")
    await put(urn.global_position + Vector3(0, .1, 1.5), urn.global_position)
    await tick(2, ["attack"])
    await tick(40, [])
    check(count("urn_break") > broken, "an urn breaks")
    # The straw figures and the archery range
    await open("TestRoom")
    var straw: Node3D = load("res://scenes/TrainingDummy.tscn").instantiate()
    straw.position = Vector3(-9, 0, 20)
    level.add_child(straw)
    straw.set("_health", 1)
    await put(Vector3(-9, .1, 21.6), Vector3(-9, .1, 10))
    var falls := count("dummy_fall")
    await tick(2, ["attack"])
    await tick(40, [])
    check(count("dummy_fall") == falls + 1, "a straw figure falls over")
    return true

# ---- the vault ------------------------------------------------------------------------------
func vault():
    await open("BreathlessVault")
    var reverb := AudioServer.get_bus_index("Sfx")
    check(await wait_for("vault0", 200), "the vault has its own music")
    check(not hears("highland") and not hears("vault1") and not hears("vault2"), "only the lowest layer")
    check(AudioServer.is_bus_effect_enabled(reverb, 0), "halls echo")
    check(await wait_for("vault_entered", 400), "the title has its music")
    check(loops(level, "fire"), "braziers crackle")
    level.call("SeedTaken")
    check(hears("breath_taken"), "a breath has its music")
    check(await wait_for("vault1", 200) and not hears("vault2"), "the first breath adds a layer")
    await put(Vector3(0, .1, 9), Vector3.ZERO)
    await tick(60)
    level.call("SeedTaken")
    check(await wait_for("vault2", 900), "the awake vault plays all layers")
    check(count("iris_open") == 1, "the well opens")
    check(count("gate_open") > 0, "the north gate opens")
    await tick(300)
    check(loops(level.get_node("Well"), "updraft"), "the wind blows in the well")
    await open("TestRoom", true)
    await tick(4)
    check(not hears("breath_taken"), "the vault cue ends on leaving the dungeon")
    check(not AudioServer.is_bus_effect_enabled(reverb, 0), "no echo in the meadow")
    check(await wait_for("vault0", 200, false), "the vault's music stays behind")
    check(await wait_for("highland", 500), "the meadow's tune returns")
    return true

func stones():
    await open("BreathlessVault")
    var puzzle: Node3D = level.get_node("WestWing/DriftFloor")
    var at: Vector3 = puzzle.global_position + Vector3(2, 0, 4)
    await put(at + Vector3.LEFT * 1.75, at)
    var before := count("stone_stop")
    await tick(2, ["attack"])
    await tick(24, [])
    check(count("stone_knock") > 0 and loops(puzzle, "stone_slide"), "a struck stone grinds along")
    await tick(80)
    check(count("stone_stop") == before + 1 and not loops(puzzle, "stone_slide"), "and stops")
    var wheels: Node3D = level.get_node("EastWing/WindLattice")
    var vane: Node3D = wheels.call("Vane", 2)
    await put(vane.global_position + Vector3.LEFT * 1.5, vane.global_position)
    await tick(2, ["attack"])
    await tick(40, [])
    check(count("vane_turn") == 1, "a vane turns")
    check(loops(wheels, "wheel_spin"), "a wheel whirrs")
    return true

func giant():
    await open("BreathlessVault")
    await wait_for("vault0", 200)
    await put(Vector3(0, 12.1, -31.5), Vector3(0, 12, -50))
    await tick(100, ["move_forward"])
    keys([])
    var boss: Node3D = level.get_node("North/Lair").get("Boss")
    check(count("borrun_roar") == 1 and count("gate_close") > 0, "Borrun roars and the gate falls shut")
    check(await wait_for("vault0", 200, false), "the vault falls silent")
    check(await wait_for("borrun", 300), "his music follows the roar")
    for i in 2400:
        player.call("Heal", 9)
        await tick(1)
        if count("borrun_rake") > 0 and count("borrun_stomp") + count("borrun_crash") > 0 and count("borrun_spit") > 0:
            break
    check(count("borrun_rake") > 0 and count("borrun_stomp") + count("borrun_crash") > 0 and count("borrun_spit") > 0, "his attacks are heard")
    check(not hears("battle"), "one battle music at a time")
    # One of the Clinkers he calls. It must not bring its own music when he falls.
    var helper: Node3D = load("res://scenes/Clinker.tscn").instantiate()
    helper.position = Vector3(8, .1, 0)
    helper.set("MaxHealth", 99)
    level.get_node("North/Lair").add_child(helper)
    helper.call("Provoke")
    # Down to the last third: the music gets a second layer. Then finish him with the sword.
    boss.set("Health", int(boss.get("Health") / 3))
    check(boss.get("Enraged") and await wait_for("rage", 300), "his rage is heard")
    var hits := 0
    while boss.get("Health") > 0 and hits < 80:
        player.call("Heal", 9)
        if boss.get("Current") in [6, 7]:
            await put(boss.global_position + Vector3(0, .1, 2.6), boss.global_position)
            await tick(2, ["attack"])
            await tick(24, [])
            hits += 1
        else:
            camera.call("SetYaw", atan2(player.global_position.x - boss.global_position.x, player.global_position.z - boss.global_position.z))
            await tick(1, ["block"] if boss.get("Current") in [9, 10] else [])
            hits += 1 if Engine.get_physics_frames() % 200 == 0 else 0
    check(boss.get("Health") <= 0 and count("borrun_death") == 1, "he falls with a sound")
    var played := {}
    for i in 420:
        for piece in music().split(","):
            played[piece] = true
        await tick(1)
    check(played.has("boss_won"), "the victory has its music")
    check(not played.has("battle") and not played.has("fight_won"), "and no other, got %s" % [played.keys()])
    check(not hears("rage") and not hears("borrun"), "his music ends")
    return true

# ---- the belfry -----------------------------------------------------------------------------
func belfry():
    await open("HourlessBelfry")
    level.call("Forget")
    check(await wait_for("belfry0", 200), "the tower has its own music")
    check(not hears("vault0") and not hears("highland") and not hears("belfry1"), "only the lowest layer, got %s" % music())
    check(await wait_for("belfry_entered", 400), "three bells under the title")
    # A bell without a tongue clanks, one with a tongue sounds and turns the tower.
    await put(Vector3(-11.5, 9.1, -12.2), Vector3(-13.6, 9, -13.8))
    var bell: Node3D = level.get_node("Shaft/GalleryDawn")
    var strike := func():
        await put(bell.global_position + Vector3(1.2, .1, 1.2), bell.global_position)
        await tick(2, ["attack"])
        await tick(40, [])
    await strike.call()
    check(count("bell_dumb") == 1 and count("bell_dawn") == 0, "a bell without a tongue only clanks")
    level.call("TongueTaken", 1)
    check(hears("breath_taken"), "a tongue has its fanfare")
    await strike.call()
    check(count("bell_dawn") == 1 and count("hour_turn") == 1, "then it rings and the hour turns")
    check(loops(level.get_node("Shaft"), "stone_slide"), "the lift grinds upwards")
    check(loops(level.get_node("Shaft"), "clockwork"), "the works tick behind the wall")
    check(await wait_for("belfry1", 900), "the first tongue adds a layer")
    for hour in [2, 3]: level.call("TongueTaken", hour)
    for hour in [2, 1, 0, 3]: level.call("Ring", hour)
    check(level.get("PealDone") and await wait_for("belfry2", 900), "the long peal adds the last")
    level.call("Forget")
    return true

func keeper():
    await open("HourlessBelfry")
    level.call("Forget")
    await wait_for("belfry0", 200)
    await put(Vector3(-64.5, 4.1, -17), Vector3(-64.5, 4, -24))
    await tick(6)
    var boss: Node3D = level.get_node("WestWing/Foundry").get("Boss")
    check(count("tocsin_wake") == 1, "Tocsin wakes with a sound")
    check(await wait_for("keeper", 400), "the keepers have their own music")
    check(not hears("belfry0") and not hears("battle"), "and no other")
    for i in 2400:
        player.call("Heal", 9)
        await tick(1)
        if count("tocsin_snap") > 2 and count("tocsin_toll") > 0 and count("tocsin_step") > 5: break
    check(count("tocsin_snap") > 2 and count("tocsin_toll") > 0 and count("tocsin_step") > 5, "his steps, claws and tolls are heard")
    boss.set("Health", 6)
    check(await wait_for("keeper1", 300), "his fury adds a layer")
    boss.set("Rung", 0)
    for i in 60:
        if boss.get("Health") <= 0: break
        player.call("Heal", 9)
        await tick(2, ["weapon_2"])
        await tick(40, [])
        await put(boss.global_position + Vector3(0, .1, 2.7), boss.global_position)
        await tick(2, ["attack"])
        await tick(40, [])
    check(boss.get("Health") <= 0 and count("tocsin_ring") > 0 and count("tocsin_death") == 1, "his bell rings and he falls with a sound")
    check(await wait_for("boss_won", 500), "victory")
    check(not hears("keeper1") and not hears("keeper"), "his music ends")
    level.call("Forget")
    return true

func last_bell():
    await open("HourlessBelfry")
    level.call("Forget")
    await put(Vector3(-3, 32.1, 14), Vector3(0, 32, 0))
    await tick(8)
    var boss: Node3D = level.get_node("Roof/Summit").get("Boss")
    check(count("curfew_wake") == 1, "Curfew wakes with a sound")
    check(await wait_for("curfew", 500), "its dance begins after the howl")
    for i in 3000:
        player.call("Heal", 9)
        await tick(1)
        if count("curfew_fist") > 0 and count("curfew_chain") > 0 and count("curfew_toll") > 0: break
    check(count("curfew_fist") > 0 and count("curfew_chain") > 0 and count("curfew_toll") > 0, "fists, chains and tolls")
    for hand in boss.find_children("*", "AnimatableBody3D", false, false): hand.call("Sever")
    for i in 900:
        player.call("Heal", 9)
        await tick(1)
        if hears("curfew1"): break
    check(hears("curfew1") and count("curfew_crash") == 1, "it falls, and the second act has a second layer")
    level.call("Daybreak", .1)
    boss.get_parent().free()
    check(await wait_for("curfew1", 300, false), "the dance ends")
    check(await wait_for("highland", 600), "the sun brings the tune of the highland to the roof")
    level.call("Forget")
    return true
