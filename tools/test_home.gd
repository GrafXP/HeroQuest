# The way into the last dungeon and out of it, and what the island is like afterwards.
#   godot --headless --path . --fixed-fps 60 --script tools/test_home.gd -- --only=down,up
extends "res://tools/test_world.gd"

const WAYS := ["down", "up", "pit_", "coming", "skipped", "after_"]
const BEFORE := ["dungeon_1_monastery", "dungeon_2_lighthouse", "dungeon_3_mill", "dungeon_4_crypt", "dungeon_5_forge", "lake_fallen", "chain_1", "chain_2", "chain_3", "chain_4", "chain_5", "five_seals"]
const LAST := ["dungeon_6_land", "beneath_door", "beneath_borrower"]

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
    for name in WAYS:
        if only.is_empty() or only.has(name):
            scenario = name
            story = [BEFORE if name in ["down", "up", "pit_"] else BEFORE + LAST + (["homecoming"] if name == "after_" else []), true]
            await load_world()
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
            forget()
    print("Home %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

func wait_until(what: Callable, limit: int) -> bool:
    for i in limit:
        if what.call(): return true
        await tick(1)
    return what.call()
func lid() -> Node3D: return world.get_node("TheSink/GreatSeal")
func door() -> Node3D: return world.get_node("TheSink/SealDoor")
func home_() -> Node3D: return world.get_node("TheSink/Homecoming")
func on_eye():
    player.call("Teleport", Vector3(572, -45.6, 484), 0.)
    await tick(20)
    await route([[572, 478.2]], "onto the eye", .4)

## Down on the seal, through the door, into the dungeon.
func down() -> bool:
    check(not door().get("Open"), "the eye is shut")
    await on_eye()
    if not check(await wait_until(func(): return player.global_position.y < -62. and not lid().get("Moving"), 900), "down: %.1f" % player.global_position.y): return false
    await route([[572, 470.8]], "to the door", .4)
    if not check(await wait_until(func(): return door().get("Open"), 60) and await wait_until(func(): return door().position.y > -56.4, 400), "it goes up: %.1f" % door().position.y): return false
    await route([[572, 466.8], [572, 465.4]], "over the plate and in", .4)
    check(absf(player.global_position.y + 62.3) < .15 and player.is_on_floor(), "firm ground behind it: %.1v" % player.global_position)
    check(world.get_node("TheSink/VestibuleFloor") != null, "a landing")
    # The dark at the end of it leads on.
    var before := current_scene
    for i in 200:
        look(Vector3(572, 0, 450))
        await tick(1, ["move_forward"])
        if current_scene != before or not is_instance_valid(before): break
    keys([])
    await tick(30)
    return check(current_scene != null and current_scene.name == "BeneathTheLand", "in the last dungeon: %s" % (current_scene.name if current_scene else "nothing"))

## Out of the dungeon: the seal has gone home, and comes when it is called.
func up() -> bool:
    player.call("Teleport", Vector3(572, -62.2, 465.1), PI)
    await tick(30)
    check(absf(player.global_position.y + 62.3) < .15 and lid().get("Place") < .01, "on the landing, and the seal is far above: %.1v" % player.global_position)
    door().set("position", door().position + Vector3.UP * 6.15)
    await route([[572, 466.7]], "onto the plate", .3)
    check(await wait_until(func(): return lid().get("Moving"), 30), "it hears")
    if not check(await wait_until(func(): return lid().get("Place") > .99 and not lid().get("Moving"), 700), "and comes down"): return false
    check(player.global_position.y > -62.4, "nobody is hurt")
    await route([[572, 478.2]], "onto the eye", .4)
    if not check(await wait_until(func(): return player.global_position.y > -45.9 and not lid().get("Moving"), 900), "and up: %.1f" % player.global_position.y): return false
    return check(not home_().get("Running"), "the story is not over yet")

## Whoever steps out too early falls into the pit, is not crushed, and gets out.
func pit_() -> bool:
    player.call("Teleport", Vector3(572, -62.2, 465.1), PI)
    door().set("position", door().position + Vector3.UP * 6.15)
    await tick(20)
    await route([[572, 466.7]], "onto the plate", .3)
    await tick(30)
    for i in 160:
        look(Vector3(572, 0, 490))
        await tick(1, ["move_forward"])
        if player.global_position.y < -63.2 and player.global_position.z > 472.: break
    keys([])
    check(player.global_position.y < -63.2, "in the pit: %.1f" % player.global_position.y)
    await tick(700)
    check(player.get("Hearts") > 0 and lid().get("Place") < .97, "the seal waits above the hero: %.2f" % lid().get("Place"))
    for i in 400:
        look(Vector3(572, 0, 460))
        await tick(1, ["move_forward"] + (["jump"] if i % 40 == 30 else []))
        if player.global_position.y > -62.5 and player.is_on_floor(): break
    keys([])
    check(player.global_position.y > -62.5, "out of it again: %.1v" % player.global_position)
    return check(await wait_until(func(): return lid().get("Place") > .99, 900), "and then it comes")

## Up for the first time after the end: once around the island.
func coming() -> bool:
    check(not home_().get("Running"), "not at once")
    await on_eye() if false else player.call("Teleport", Vector3(575, -45.6, 480), 0.)
    if not check(await wait_until(func(): return home_().get("Running"), 300), "it begins"): return false
    var seen := {}
    for i in 6000:
        await tick(1)
        if not home_().get("Running"): break
        seen[home_().get("At")] = true
    check(seen.size() == 8 and not home_().get("Running"), "all of it: %s" % str(seen.keys()))
    await tick(10)
    check(root.get_camera_3d().get_path().get_concatenated_names().contains("CameraRig") and player.process_mode != Node.PROCESS_MODE_DISABLED, "the hero is back")
    var h: float = world.get_node("DayNight").get("Hour")
    check(h > 7.5 and h < 10., "a new morning: %.1f" % h)
    # Only once.
    await tick(400)
    check(not home_().get("Running"), "only once")
    var from := player.global_position
    await tick(40, ["move_forward"])
    return check(flat(player.global_position, from) > 1., "and he can walk")

func skipped() -> bool:
    player.call("Teleport", Vector3(575, -45.6, 480), 0.)
    if not check(await wait_until(func(): return home_().get("Running"), 300), "it begins"): return false
    await tick(120)
    # The key for the pause opens nothing that cannot be seen.
    var e := InputEventAction.new()
    e.action = "pause"
    e.pressed = true
    Input.parse_input_event(e)
    Input.action_press("pause")
    await tick(20)
    Input.action_release("pause")
    e = InputEventAction.new()
    e.action = "pause"
    Input.parse_input_event(e)
    check(not paused, "nothing stands still")
    return check(await wait_until(func(): return not home_().get("Running"), 150), "whoever has seen enough goes on")

## The Sink no longer breathes, but still carries a glider. The nights are only dark.
func after_() -> bool:
    check(not home_().get("Running"), "seen long ago")
    var wind := world.get_node("TheSink/Breath")
    await tick(120)
    var still := 0
    for i in 1500:
        await tick(1)
        if not wind.get("Rising"): still += 1
    check(still == 0, "a draught that never stops")
    var clock := world.get_node("DayNight")
    clock.set("Hour", 23.)
    await put(540, 760, Vector3(540, 0, 700))
    await tick(4200)
    return check(get_nodes_in_group("umbers").is_empty(), "nobody climbs out of the ground: %d" % get_nodes_in_group("umbers").size())
