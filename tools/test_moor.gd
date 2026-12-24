# The Grey Moor: the bog that gives way, the road through it, the root cellar, the row of stones, the peat cut and the seat.
#   godot --headless --path . --fixed-fps 60 --script tools/test_moor.gd -- --only=sinks,road_
extends "res://tools/test_world.gd"

const PLACES := ["ways", "sinks", "holds", "weak", "dash", "road_", "stays", "cellar", "row", "evening", "peat", "pine", "mist", "nobody", "jumps", "glide_"]
var moor: Node3D
var bog: Node3D

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
    for name in PLACES:
        if only.is_empty() or only.has(name):
            scenario = name
            await load_world()
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
            forget()
    print("Moor %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

func load_world():
    await super()
    moor = world.get_node("GreyMoor")
    bog = moor.get_node("Bog")
    var wild := world.get_node("Wildlife")
    wild.set("Active", false)
    for animal in wild.get_children(): animal.queue_free()

func plan() -> Dictionary: return JSON.parse_string(FileAccess.get_file_as_string("res://assets/world/island.json")).moor
func depth() -> float: return bog.get("Sink")
func tuft(i: int) -> Vector3: return Vector3(plan().tufts[i][0], 0, plan().tufts[i][1])
func road(i: int) -> Vector3: return Vector3(plan().road[i][0], 0, plan().road[i][1])

func wait_until(what: Callable, limit: int) -> bool:
    for i in limit:
        if what.call(): return true
        await tick(1)
    return what.call()

## Over the moss to a place, as fast as legs go. False if it swallows the hero.
func hop(to: Vector3, off := .6, limit := 260) -> bool:
    var before: int = bog.get("Swallowed")
    for i in limit:
        if bog.get("Swallowed") > before: break
        if flat(player.global_position, to) < off: break
        look(to)
        await tick(1, ["move_forward"])
    keys([])
    return bog.get("Swallowed") == before and flat(player.global_position, to) < off + .3

func rest_on(what: String) -> bool:
    await tick(70)
    return check(depth() < .08 and state() == MOVE, "%s holds, %.2f m deep" % [what, depth()])

# ---- scenarios ----------------------------------------------------------------------------------------
## The road at the foot of the rock is as it was, and from the fire a path leads to the bog. Another one leads away from it.
func ways() -> bool:
    await put(238, 404, Vector3(247, 0, 366))
    await route([[243, 385], [247, 366], [251, 340], [254.6, 318], [256, 300], [266, 281], [282, 262], [300, 246]], "along the old road", .8)
    await put(249, 390, Vector3(256, 0, 385))
    await route([[256, 385], [262.4, 380.6]], "from the fire to the bog", .5)
    check(player.get("OfferedPrompt") == "Look at it", "the end of the road: '%s'" % player.get("OfferedPrompt"))
    await put(283, 310.6, Vector3(286, 0, 304))
    await route([[285.6, 304], [289, 297.4], [289.6, 292.4]], "up to the cellar", .5)
    await put(268.6, 245.4, Vector3(264, 0, 252))
    await route([[264.6, 252], [262.6, 258.6], [260.8, 264.6], [257.4, 270.4], [252.4, 272.4]], "up the step of rock", .5)
    return check(absf(player.global_position.y - 26.3) < .3, "at the row, %.1f" % player.global_position.y)

## Whoever stands still goes under. That costs a heart, but never the last one.
func sinks() -> bool:
    var hearts: int = player.get("Hearts")
    await put(262.4, 380.6, Vector3(266, 0, 374))
    var shore := player.global_position
    await hop(Vector3(264.6, 0, 375.4), .4)
    check(depth() > .2 and depth() < .8, "the moss gives, %.2f m" % depth())
    var ticks := 0
    while bog.get("Swallowed") == 0 and ticks < 400:
        await tick(1)
        ticks += 1
    check(ticks > 45 and ticks < 200, "after %d ticks it lets go" % ticks)
    check(await wait_until(func(): return state() == MOVE, 500), "the hero wakes up")
    check(flat(player.global_position, shore) < 3. and player.get("Hearts") == hearts - 1, "on the bank, with %d of %d hearts" % [player.get("Hearts"), hearts])
    for i in 9:
        if player.get("Hearts") <= 1: break
        player.call("FallBack", 1)
        await tick(60)
    await put(262.4, 380.6, Vector3(266, 0, 374))
    var again: int = bog.get("Swallowed")
    await hop(Vector3(264.6, 0, 375.4), .4)
    await wait_until(func(): return bog.get("Swallowed") > again, 400)
    await wait_until(func(): return state() == MOVE, 500)
    # Black water does not even wait that long.
    check(player.get("Hearts") == 1, "never the last heart: %d" % player.get("Hearts"))
    await put(272.6, 377.6, Vector3(274, 0, 371))
    again = bog.get("Swallowed")
    ticks = 0
    for i in 240:
        look(Vector3(274.6, 0, 369.4))
        await tick(1, ["move_forward"])
        if bog.call("Soft", player.global_position.x, player.global_position.z) > 2.5: ticks += 1
        if bog.get("Swallowed") > again: break
    return check(ticks < 95 and bog.get("Swallowed") > again, "black water: %d ticks" % ticks)

## Where white grass grows one can stand for as long as one likes.
func holds() -> bool:
    for i in plan().tufts.size():
        var at := tuft(i)
        await put(at.x, at.z, at + Vector3.FORWARD)
        player.call("Teleport", Vector3(at.x, 11.3, at.z), 0.)
        await tick(420)
        check(depth() < .06 and absf(player.global_position.y - 11.17) < .1 and state() == MOVE, "tuft %d: %.2f m deep at %.2f" % [i + 1, depth(), player.global_position.y])
    return true

## Grey tufts hold for a moment, and later again.
func weak() -> bool:
    var at := Vector3(plan().weak[0][0], 11.3, plan().weak[0][1])
    player.call("Teleport", at, 0.)
    await tick(60)
    check(depth() < .06, "for a second it holds")
    await tick(75)
    check(depth() > .1, "then it gives, %.2f" % depth())
    await put(262.4, 380.6, Vector3(266, 0, 374))
    await tick(240)
    player.call("Teleport", at, 0.)
    await tick(60)
    return check(depth() < .06, "after a while it holds again")

## Nobody runs from the bank to the first isle, and nobody from the third isle to the other bank.
func dash() -> bool:
    for leg in [[Vector3(262.4, 0, 380.6), road(1), "bank to first isle"], [Vector3(283.4, 0, 324), Vector3(283, 0, 311), "third isle to bank"]]:
        await put(leg[0].x, leg[0].z, leg[1])
        var before: int = bog.get("Swallowed")
        for i in 300:
            look(leg[1])
            await tick(1, ["move_forward", "sprint"])
            if bog.get("Swallowed") > before or flat(player.global_position, leg[1]) < 1.5: break
        check(bog.get("Swallowed") > before, "%s: swallowed at %.1v" % [leg[2], player.global_position])
        await wait_until(func(): return state() == MOVE, 500)
    return true

## From tuft to tuft to the first windlass, and so on to the other bank. Each one brings a stretch of the road back.
func road_() -> bool:
    await put(263.6, 380.2, tuft(0))
    if not check(await hop(tuft(0)), "to the first tufts, %.2f" % depth()): return true
    await rest_on("the first")
    if not check(await hop(tuft(1)), "to the second, %.2f" % depth()): return true
    await rest_on("the second")
    if not check(await hop(road(1), .9), "onto the first isle, %.2f" % depth()): return true
    if not await crank(0): return true
    await along(road(1), road(0), "back on dry logs")
    await along(road(0), road(1), "and out again")
    for step in [tuft(2), tuft(3)]:
        if not check(await hop(step), "on to %.1v, %.2f" % [step, depth()]): return true
        await rest_on("it")
    if not check(await hop(Vector3(275, 0, 346.6), .7), "onto the isle with the hut, %.2f" % depth()): return true
    if not await crank(1): return true
    # The coffer in the hut.
    await route([[279.4, 349.6], [279.1, 345.6], [278.8, 343.7]], "into the hut", .4)
    await tick(10)
    check(player.get("OfferedPrompt") == "Open", "the coffer: '%s'" % player.get("OfferedPrompt"))
    # Along the fallen pine, then to the tufts at its tip.
    await route([[279.3, 348.6], [284.4, 347], [283.6, 341.2], [284.6, 339.3], [288.8, 332.1]], "around the hut and along the pine", .5)
    check(depth() < .1, "the trunk carries, %.2f" % depth())
    if not check(await hop(tuft(4), .7), "over the pine, %.2f" % depth()): return true
    await rest_on("the tufts behind the pine")
    if not check(await hop(road(3), .9), "onto the third isle"): return true
    if not await crank(2): return true
    var grey := Vector3(plan().weak[0][0], 0, plan().weak[0][1])
    if not check(await hop(grey, .7), "over the grey tufts, %.2f" % depth()): return true
    if not check(await hop(tuft(5)), "and on, %.2f" % depth()): return true
    await rest_on("the last one")
    if not check(await hop(Vector3(276.6, 0, 309.6), .7), "onto the other bank, %.2f" % depth()): return true
    if not await crank(3): return true
    check(moor.get("RoadStands"), "the road stands")
    for i in 4:
        if i == 2: await route([[284, 340.4], [284.8, 346]], "around the hut", .6)
        await along(road(4 - i) if i != 2 else Vector3(275.4, 0, 350.4), road(3 - i) if i != 1 else Vector3(281.7, 0, 339.4), "home, stretch %d" % (4 - i))
    return check(bog.get("Swallowed") == 0, "and nobody got wet")

func crank(i: int) -> bool:
    var line: Node3D = moor.get_node("Road%d" % (i + 1))
    var windlass: Node3D = line.get("Handle")
    var before: float = (line.get("Logs") as Node3D).global_position.y
    var from := road(i + 1)
    await walk(windlass.global_position + (from - windlass.global_position).slide(Vector3.UP).normalized() * .9, 300, .35)
    look(windlass.global_position)
    await tick(12)
    if not check(player.get("OfferedPrompt") == "Raise the road", "windlass %d: '%s'" % [i + 1, player.get("OfferedPrompt")]): return false
    await press("use")
    await tick(330)
    var now: float = (line.get("Logs") as Node3D).global_position.y
    return check(line.get("Up") and now - before > 1.5, "stretch %d has come up, %.2f m" % [i + 1, now - before])

## Along the logs: nothing gives way.
func along(from: Vector3, to: Vector3, what: String) -> bool:
    var deep := 0.
    var worst := 99.
    await walk(from, 500, 1.)
    for i in 600:
        if flat(player.global_position, to) < 1.6: break
        look(to)
        await tick(1, ["move_forward"])
        deep = maxf(deep, depth())
        worst = minf(worst, player.global_position.y)
    keys([])
    return check(flat(player.global_position, to) < 1.8 and worst > 11.05, "%s: lowest %.2f at %.1v" % [what, worst, player.global_position])

func stays() -> bool:
    story = [["moor_road_1", "moor_road_2", "moor_road_3", "moor_road_4", "root_cellar", "moor_row"], true]
    await load_world()
    check(moor.get("RoadStands"), "the road stands from the beginning")
    await put(262.6, 381.4, road(1))
    for i in 4:
        if i == 2: await route([[284.8, 346], [284, 340.4]], "around the hut", .6)
        await along(road(i) if i != 2 else Vector3(281.7, 0, 339.4), road(i + 1) if i != 1 else Vector3(277.4, 0, 349.4), "stretch %d" % (i + 1))
    check(moor.get_node("CellarDoor").get("Open") and moor.get_node("StoneRow").get("Broken"), "the cellar is open, the stones have answered")
    await put(289.4, 292, Vector3(293, 0, 292))
    await route([[294.6, 292], [297.4, 292], [300.6, 292.4]], "into the cellar", .5)

    return true

## The thorn only gives way to the axe. Behind the door: jars, notches, and a deep breath.
func cellar() -> bool:
    var door := moor.get_node("CellarDoor")
    await put(289.4, 292, Vector3(293, 0, 292))
    await route([[291.4, 292]], "to the door", .3)
    await equip(SWORD)
    for i in 3:
        look(Vector3(293, 20.6, 292))
        await tick(2, ["attack"])
        await tick(45, [])
    check(door.get("Left") == 3, "the sword does nothing")
    await equip(AXE)
    for i in 14:
        if door.get("Left") == 0: break
        look(Vector3(293, 20.6, 292))
        await tick(2, ["attack"])
        await tick(70, [])
    check(door.get("Left") == 0, "the axe parts all three, %d left" % door.get("Left"))
    await tick(200)
    var breath: float = player.get("MaxStamina")
    await route([[294.6, 292], [297.4, 292.4], [300.9, 292.2]], "in", .5)
    check(absf(player.global_position.y - 19.6) < .25, "level floor, %.2f" % player.global_position.y)
    await tick(150)
    check(player.get("MaxStamina") > breath, "a Breath Vessel: %.0f to %.0f" % [breath, player.get("MaxStamina")])
    for i in 40:
        if state() == MOVE: break
        await press("use")
        await tick(10)
    # Nobody falls through the turf above.
    player.call("Teleport", Vector3(298.5, 28, 292), 0.)
    await tick(120)
    return check(player.global_position.y > 23., "the turf carries: %.1f" % player.global_position.y)

## From the marked place one throw goes through all three holes. From beside it, it does not.
func row() -> bool:
    var stones := moor.get_node("StoneRow")
    var at := Vector3(plan().row[0], plan().row[1], plan().row[2])
    var hole: Vector3 = stones.get_node("Hole1").global_position
    await put(at.x, at.z + 3.2, hole)
    await walk(at + Vector3(0, 0, 3.2), 200, .2)
    await hurl(SPEAR, hole)
    check(not stones.get("Broken") and stones.get("Struck") < 3, "from beside the line: %d" % stones.get("Struck"))
    await walk(at, 300, .15)
    look(hole)
    await tick(10)
    for i in 3:
        if stones.get("Broken"): break
        await hurl(SPEAR, hole)
    check(stones.get("Broken"), "all three with one throw, %d" % stones.get("Struck"))
    await tick(260)
    var hearts: int = player.get("MaxHearts")
    var gift: Node3D = stones.get_node("RowTreasure")
    await walk(gift.global_position + Vector3(2.4, 0, 0), 400, .5)
    await walk(gift.global_position, 200, .5)
    await tick(120)
    return check(player.get("MaxHearts") == hearts + 1, "a Heart Vessel: %d to %d" % [hearts, player.get("MaxHearts")])

## The sun really stands behind the holes at that hour, and at noon it does not.
func evening() -> bool:
    var stones := moor.get_node("StoneRow")
    var clock_ := world.get_node("DayNight")
    clock_.set("Running", false)
    clock_.set("Hour", 12.)
    await tick(10)
    check(stones.get("Shine") < .01, "nothing at noon")
    clock_.set("Hour", plan().hour)
    await tick(10)
    check(stones.get("Shine") > .9, "a ray in the evening")
    var sun := (world.get_node("Sun") as DirectionalLight3D).global_basis.z.normalized()
    var line: Vector3 = (stones.get_node("Hole3").global_position - stones.get_node("Hole1").global_position).normalized()
    check(sun.angle_to(line) < deg_to_rad(1.5), "the sun stands %.1f degrees off the line" % rad_to_deg(sun.angle_to(line)))
    # Nothing but air lies in the ray.
    var from: Vector3 = stones.get("Spot") + line * .5
    var ray := PhysicsRayQueryParameters3D.create(from, from + line * 60., 1)
    var hit := world.get_world_3d().direct_space_state.intersect_ray(ray)
    return check(hit.is_empty(), "its way is free: %s" % [hit.get("position", "")])

func peat() -> bool:
    await put(299.4, 344, Vector3(302, 0, 344))
    var foot := player.global_position.y
    await put(311, 346, Vector3(312, 0, 350))
    check(player.global_position.y > foot + 4., "steps in the peat, %.1f over the bog" % (player.global_position.y - foot))
    var box: Node3D = moor.get_node("PeatCoffer")
    player.call("Teleport", box.global_position + box.global_basis.z * 1.25 + Vector3.UP * .5, 0.)
    await tick(50)
    return check(player.is_on_floor() and player.get("OfferedPrompt") == "Open", "the coffer behind the wall of peat: '%s'" % player.get("OfferedPrompt"))

func pine() -> bool:
    await put(200, 353.4, Vector3(190, 0, 360))
    await tick(10)
    check(player.get("OfferedPrompt") == "Look at it", "the bench: '%s'" % player.get("OfferedPrompt"))
    var box: Node3D = moor.get_node("PineCoffer")
    player.call("Teleport", box.global_position + box.global_basis.z * 1.25 + Vector3.UP * .5, 0.)
    await tick(50)
    return check(player.is_on_floor() and player.get("OfferedPrompt") == "Open", "the coffer under the pine: '%s'" % player.get("OfferedPrompt"))

## Thick at night, thin at noon, and thinner once the lamps burn.
func mist() -> bool:
    var haze := moor.get_node("MoorMist")
    var clock_ := world.get_node("DayNight")
    clock_.set("Running", false)
    await put(262.4, 380.6, Vector3(266, 0, 374))
    var seen := {}
    for hour in [12., 23.]:
        clock_.set("Hour", hour)
        await tick(20)
        seen[hour] = haze.get("Thick")
    check(seen[23.] > .9 and seen[12.] < .3, "noon %.2f, night %.2f" % [seen[12.], seen[23.]])
    story = [["moor_road_1", "moor_road_2", "moor_road_3", "moor_road_4"], true]
    await load_world()
    world.get_node("DayNight").set("Hour", 23.)
    await tick(20)

    return check(moor.get_node("MoorMist").get("Thick") < .5, "with the lamps %.2f" % moor.get_node("MoorMist").get("Thick"))

## No enemy and no animal has its home in the bog.
func nobody() -> bool:
    var wild := world.get_node("Wildlife")
    var fish := 0
    for i in wild.get("HomeCount"):
        var at: Vector3 = wild.call("HomeAt", i)
        if at.x > 253 and at.x < 302 and at.z > 311 and at.z < 379 and world.call("WaterAt", at.x, at.z) > world.call("HeightAt", at.x, at.z) + .5: fish += 1
    check(fish == 0, "%d homes under the moss" % fish)
    var foes := 0
    for hold in world.get_node("Threats").get_children():
        if hold is Node3D and world.call("WaterAt", hold.global_position.x, hold.global_position.z) > hold.global_position.y + .4: foes += 1
    return check(foes == 0, "%d enemies in the water" % foes)

## Jumping does not cheat the moss.
func jumps() -> bool:
    await put(262.4, 380.6, road(1))
    var before: int = bog.get("Swallowed")
    for i in 420:
        look(road(1))
        await tick(1, ["move_forward", "sprint", "jump"] if i % 3 == 0 else ["move_forward", "sprint"])
        if bog.get("Swallowed") > before or flat(player.global_position, road(1)) < 2.2: break
    return check(bog.get("Swallowed") > before, "swallowed at %.1v, %.1f m from the isle" % [player.global_position, flat(player.global_position, road(1))])

## From the step of rock one may glide to the hut.
func glide_() -> bool:
    await put(240, 323, Vector3(280, 0, 345))
    var opened := false
    for i in 900:
        look(Vector3(280, 0, 349))
        var push := ["move_forward"]
        if player.is_on_floor() and player.global_position.y < 16.: break
        if state() == AIR and i % 4 == 0 and player.velocity.y < 1.: push.append("jump")
        opened = opened or state() == GLIDE
        if state() == GLIDE and flat(player.global_position, Vector3(280, 0, 347)) < 3. and i % 4 == 0: push = ["jump"]
        await tick(1, push)
    keys([])
    await tick(60)
    check(opened, "on the wing")
    return check(flat(player.global_position, Vector3(280, 0, 345)) < 7.5 and bog.get("Swallowed") == 0, "down at %.1v" % player.global_position)
