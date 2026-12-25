# Plays the Lighthouse with real inputs, on a journey that has come from the Cliff Monastery with sword, shield and glider. After dotnet build:
#   godot --headless --path . --fixed-fps 60 --script tools/test_lighthouse.gd -- --only=stair,well
# Scenarios are independent, so run several processes side by side. Without --only all run in turn.
# Every room is a leg that starts at its entrance and is played on foot; "journey" joins all legs.
extends "res://tools/test_monastery.gd"

const TOWER := "res://scenes/Lighthouse.tscn"
const DECKS := ["stair", "shop", "horn", "walk_", "stores", "butts", "corner", "pilot", "loft_", "chart", "wick", "warden", "boat", "choir", "bunk", "horizon", "bell",
    "hands", "nook", "level", "pillars", "states", "break_chart", "shortcuts", "falls", "apart", "slip", "defeat_", "again_", "gift", "pipes", "doors", "beam_", "whole"]

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
        talk = talk or arg == "--talk"
    for name in DECKS:
        if only.is_empty() or only.has(name):
            scenario = name
            await open_house("")
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
    print("Lighthouse %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

## The house as it is after a step of the story, "" for the beginning.
func open_house(step: String, full := false):
    keys([])
    immortal = false
    if current_scene:
        current_scene.free()
        root.get_node("GameInput").call("Settle")
    tower = load(TOWER).instantiate()
    tower.call("Prepare", step, full)
    root.add_child(tower)
    current_scene = tower
    bind()
    await tick(30)

func lit(name: String) -> bool: return thing(name).get("On")
func letters() -> String: return tower.get("Letters")

## Walks to a handle and turns it.
func turn(name: String, side := Vector3.ZERO) -> bool:
    var handle := thing(name)
    var from := side if side != Vector3.ZERO else (player.global_position - handle.global_position).slide(Vector3.UP).normalized() * 1.05
    await stand(handle.global_position + from, handle.global_position, .15)
    if not check(str(player.get("OfferedPrompt")) == str(handle.get("Does")), "%s is within reach: '%s'" % [name, player.get("OfferedPrompt")]): return false
    await press("use")
    await tick(50)
    return true

## Shoots a feather, from where the hero stands. Down says how it has to be afterwards.
func pluck(name: String, done: Callable, tries := 4) -> bool:
    for i in tries:
        await shoot(func(): return thing(name).global_position + Vector3.UP * .08)
        if await wait_until(done, 70): return true
    return false

func fly(from: Vector3, to: Vector3, what: String, near := 2.6) -> bool:
    var down := await leap(from, to)
    return check(absf(down.y - to.y) < .3 and flat(down, to) < near, "%s: %.1v" % [what, down])

# ---- the upper deck ------------------------------------------------------------------------------------------
func leg_stair() -> bool:
    var stair := thing("ShellStair")
    check(not stair.get("Down") and not thing("StairDoor").get("IsOpen"), "the stair hangs in the air and the door is shut")
    await route([Vector3(0, 7, -45), Vector3(1.6, 7, -41), Vector3(2.4, 7, -39)], "onto the landing")
    if not await turn("StairCrank"): return false
    check(await wait_until(func(): return did("stair"), 200), "the ray falls into the shell and its teeth close")
    check(await wait_until(func(): return stair.get("Place") == 0., 400), "the stair comes down")
    await route([Vector3(0, 7, -37.6), Vector3(0, 6, -34), Vector3(0, 0, -21), Vector3(0, 0, -15), Vector3(0, 0, -10.6)], "down and into the well")
    return check(absf(player.global_position.y) < .1, "on the ring: %.2f" % player.global_position.y)
func stair():
    return await leg_stair()

## Around the ring of the well, along its outer side.
func ring_way(to: Vector3) -> bool:
    for i in 900:
        var here := player.global_position
        if flat(here, to) < .5: break
        var a := atan2(here.z, here.x)
        var left := angle_difference(a, atan2(to.z, to.x))
        var goal := to if absf(left) < .2 else Vector3(cos(a + .22 * signf(left)), 0, sin(a + .22 * signf(left))) * 10.3
        look(goal)
        await tick(1, ["move_forward"])
    keys([])
    return check(flat(player.global_position, to) < .6, "around the ring to %.1v" % to)

func leg_shop() -> bool:
    var way := thing("WellBridge")
    var seen := {}
    for i in 520:
        seen[way.get("Firm")] = true
        await tick(1)
    check(seen.size() == 2, "the screen lets the bridge come and go")
    await ring_way(Vector3(10.4, 0, 0))
    await route([Vector3(14, 0, 0), Vector3(17.6, 0, 0), Vector3(21.4, 0, 1.6)], "into the prism shop")
    if not await turn("ForkCrank", Vector3(0, 0, 1.05)): return false
    check(await wait_until(func(): return did("fork") and thing("ShopDoor").get("IsOpen"), 120), "the prism splits the ray and the door opens")
    seen.clear()
    await tick(90)
    for i in 520:
        seen[way.get("Firm")] = true
        await tick(1)
    check(seen.size() == 1 and way.get("Firm"), "now the bridge stays")
    await route([Vector3(27, 0, 3), Vector3(30, 0, -4.8), Vector3(34.6, 0, -5)], "through the new door")
    return true
func shop():
    await open_house("stair")
    await put(Vector3(0, .05, -10.4), Vector3(0, 0, 0))
    return await leg_shop()

func leg_horn() -> bool:
    if not await fly(Vector3(35.6, 0, -2.6), Vector3(55.4, -7, 2.6), "past the sail to the far side"): return false
    await route([Vector3(57, -7, 3.4)], "to the mirror")
    if not await turn("HornCrank", Vector3(0, 0, 1.05)): return false
    check(await wait_until(func(): return did("horn"), 200), "the ray goes back under the ledge")
    check(thing("WalkLamp").get("Lit"), "and wakes the lamp in the south")
    await route([Vector3(60, -7, 6), Vector3(60, -7, 11.6), Vector3(58.6, -7, 12.5), Vector3(46, 0, 12.5), Vector3(40.4, 0, 12.6)], "up the stair to the keeper's walk")
    return true
func horn():
    await open_house("fork")
    await put(Vector3(34.4, .05, -5), Vector3(45, 0, 0))
    return await leg_horn()

func leg_walk_() -> bool:
    var way := thing("WalkBridge")
    await tick(60)
    check(way.get("Firm") and not did("lift"), "the bridge home lies there from the beginning")
    # A Whistler guards the far landing. Without a bow one has to go there.
    immortal = true
    for i in 3:
        await route([Vector3(37, 0, 18), Vector3(32.4, 0, 18), Vector3(19, 0, 18)], "over to the guard")
        if player.global_position.x < 21 and await brawl(1500): break
    check(foes().is_empty(), "the guard is gone")
    await tick(60)
    immortal = false
    # Whoever was blown off the bridge at the last moment stands on the near side already.
    await route(([Vector3(19, 0, 18), Vector3(33.4, 0, 18)] if player.global_position.x < 30. else []) + [Vector3(36.6, 0, 19), Vector3(36.6, 0, 22)], "back and to the rod")
    if not await turn("WalkCrank"): return false
    check(await wait_until(func(): return did("lift"), 260), "below the bridge the ray reaches the catch")
    check(not way.get("On"), "and the bridge has gone")
    check(not thing("Ship").get("Held") and tower.find_child("ShipPane", true, false) == null, "the ship is free")
    await turn("WalkCrank")
    check(await wait_until(func(): return way.get("Firm"), 200), "back in its first place the rod brings the bridge back")
    await route([Vector3(35, 0, 18), Vector3(32.4, 0, 18), Vector3(18.6, 0, 18), Vector3(14, 0, 18), Vector3(1, 0, 18), Vector3(0, 0, 15), Vector3(0, 0, 10.4)], "over the bridge and home")
    return true
func walk_():
    await open_house("horn")
    await put(Vector3(40.4, .05, 12.6), Vector3(36, 0, 14))
    return await leg_walk_()

func leg_stores() -> bool:
    await ring_way(Vector3(9.6, 0, 1))
    await stand(Vector3(9.4, 0, 0), Vector3(0, 0, 0), .2)
    await route([Vector3(6, 0, 0), Vector3(.2, 0, 0)], "over the light to the ship", .3)
    check(await wait_until(func(): return player.global_position.y < -21.8 and player.is_on_floor(), 700), "the ship sinks through the glass: %.1f" % player.global_position.y)
    await tick(40)
    check(not thing("ButtsDoor").get("IsOpen"), "the door is shut")
    await route([Vector3(2.4, -22, -1.4), Vector3(.6, -22, -3.6)], "to the rack")
    await stand(Vector3(.3, -22, -4.7), Vector3(.3, -22, -6), .2)
    check(str(player.get("OfferedPrompt")).begins_with("Take"), "the bow is within reach: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    await tick(20)
    check(state() == FIND, "it is held up, state %d" % state())
    for i in 60:
        if state() != FIND: break
        await press("use")
        await tick(10)
    check(did("bow") and current_scene.get_node("UI/Hud/Satchel").call("Has", "bow"), "the bow is in the satchel")
    await tick(20)
    check(thing("ButtsDoor").get("IsOpen") and player.get("Arrows") == 30, "the door opens, and the quiver is full: %d" % player.get("Arrows"))
    await route([Vector3(4, -22, -3), Vector3(7, -22, 0), Vector3(12.4, -22, 0)], "to the butts")
    return true
func stores():
    await open_house("lift")
    await put(Vector3(0, .05, 10.4), Vector3(4, 0, 9))
    return await leg_stores()

func leg_butts() -> bool:
    await stand(Vector3(14.4, -22, 0), Vector3(24, -22, 0), .2)
    for i in 3: check(await pluck("Feather%d" % (i + 1), func(): return thing("Feather%d" % (i + 1)).get("Down")), "feather %d is set" % (i + 1))
    check(did("butts") and thing("ButtsGrille").get("IsOpen"), "the grille sinks")
    await tick(110)
    await route([Vector3(20, -22, 1), Vector3(27, -22, 0), Vector3(36, -22, 0), Vector3(39.9, -22, .6)], "to the far door")
    return true
func butts():
    await open_house("bow")
    await put(Vector3(12.4, -21.95, 0), Vector3(24, -22, 0))
    return await leg_butts()

func leg_corner() -> bool:
    await route([Vector3(42, -22, 1.6), Vector3(45, -22, 2)], "before the cage")
    await stand(Vector3(44.97, -22, 1.4), Vector3(44.97, -22, -5), .12)
    check(await pluck("CornerFeather", func(): return thing("CornerFeather").get("Down")), "through the gap beside the hinge")
    check(await wait_until(func(): return did("corner") and thing("CornerDoor").get("IsOpen"), 260), "light comes around the corner and opens the door")
    await tick(60)
    await route([Vector3(48, -22, 3.6), Vector3(48, -22, 8.4), Vector3(46, -22, 13), Vector3(46, -22, 18.6)], "on to the gallery")
    return true
func corner():
    await open_house("butts")
    await put(Vector3(40.2, -21.95, .6), Vector3(46, -22, 1))
    return await leg_corner()

func leg_pilot() -> bool:
    if not await fly(Vector3(51.8, -22, 19.4), Vector3(52, -28, 36.6), "down to the helm", 2.9): return false
    await stand(Vector3(51.2, -28, 37.2), Vector3(52, -28, 48), .4)
    check(await pluck("PilotFeather", func(): return thing("PilotMirror").get("Stop") == 1), "the mirror on the far wall turns")
    check(await wait_until(func(): return did("landing") and thing("HelmLanding").get("Firm"), 260), "the landing folds out")
    check(not did("pilot"), "the stair is still dark")
    check(tower.find_child("LoftShrike", true, false) == null, "next door nobody has noticed the hero")
    check(await pluck("PilotFeather", func(): return thing("PilotMirror").get("Stop") == 0), "and it turns back")
    check(await wait_until(func(): return did("pilot") and thing("PilotStair").get("Firm"), 260), "the hood has gone, and the light makes a stair")
    await tick(40)
    await route([Vector3(50, -28, 36.4), Vector3(47.4, -28, 36), Vector3(44, -28, 36), Vector3(43.7, -28, 34.2), Vector3(43.7, -32, 25.6), Vector3(43.4, -32, 24), Vector3(39.4, -32, 24)], "over the landing, down the stair and out")
    return true
func pilot():
    await open_house("corner")
    await put(Vector3(46, -21.95, 18.6), Vector3(52, -22, 20))
    return await leg_pilot()

func leg_loft_() -> bool:
    check(not thing("NetDoor").get("IsOpen"), "the door behind the nets is shut")
    await route([Vector3(33, -32, 24.6)], "in")
    var bird := tower.find_child("LoftShrike", true, false)
    if not check(bird != null, "the Shrike comes down from its beam"): return false
    immortal = true
    for i in 14:
        if did("shrike"): break
        await walk(Vector3(33, -32, 23), 300, 1.)
        # It drifts to a stop, hangs in the air and cries before it dives: that is when to let go.
        await shoot_when(func(): return bird.get("LockPoint") if is_instance_valid(bird) else player.global_position + Vector3.FORWARD * 8, func(): return not is_instance_valid(bird) or bird.get("Flight") in [1, 3], 900, 26)
        await tick(10)
    check(did("shrike"), "the Shrike is down")
    immortal = false
    check(await wait_until(func(): return thing("NetDoor").get("IsOpen"), 120), "and the way is free")
    await tick(90)
    await route([Vector3(24, -32, 23.6), Vector3(18.5, -32, 20), Vector3(18.5, -32, 13), Vector3(18.4, -32, 9), Vector3(13, -32, 9)], "to the chart")
    return true
func loft_():
    await open_house("pilot")
    await put(Vector3(39.4, -31.95, 24), Vector3(30, -32, 24))
    return await leg_loft_()

# ---- the chart ----------------------------------------------------------------------------------------------
func leg_chart() -> bool:
    check(letters() == "////" and lit("Bell"), "all four send the light up, and the bell above is lit: %s" % letters())
    await route([Vector3(8, -32, 9), Vector3(-1, -32, 8.6)], "to the crank")
    if not await turn("ChartCrank"): return false
    check(letters() == "\\\\//", "the upper pair is turned: %s" % letters())
    await tick(40)
    check(not lit("Bell") and not did("drain"), "the bell is dark")
    # Home first: from here the gate opens.
    await route([Vector3(-11, -32, 8.6)], "to the gate")
    if not await turn("HomeCrank"): return false
    check(did("way") and thing("HomeGate").get("IsOpen"), "the way home is open")
    await route([Vector3(-6, -32, 9), Vector3(10.6, -32, 9), Vector3(13, -32, 11), Vector3(13, -32, 13.4), Vector3(9.8, -32, 13.5), Vector3(-10, -44, 13.5), Vector3(-12.6, -44, 12), Vector3(-9, -44, 8)], "down the stair")
    await stand(Vector3(-3, -44, 6.2), Vector3(0, -44, -8), .3)
    check(await pluck("ChartFeatherCD", func(): return letters() == "\\\\\\\\"), "the lower pair is turned: %s" % letters())
    check(await wait_until(func(): return did("drain"), 260), "the ray reaches the shell in the deep")
    check(await wait_until(func(): return thing("SleeveDoor").get("IsOpen"), 60), "the sleeve runs dry and a door opens")
    await tick(200)
    await route([Vector3(-9, -44, 8.6), Vector3(-13, -44, 9), Vector3(-18, -44, 9), Vector3(-19, -44, 3)], "behind the glass")
    await stand(Vector3(-18.4, -44, -1.4), Vector3(-10, -44, -6.6), .3)
    check(await pluck("ChartFeatherBC", func(): return letters() == "\\//\\"), "the hidden feather turns B and C: %s" % letters())
    await stand(Vector3(-17.6, -44, 1.2), Vector3(0, -44, -8.6), .3)
    check(await pluck("ChartFeatherCD", func(): return letters() == "\\/\\/"), "and once more C and D: %s" % letters())
    check(await wait_until(func(): return did("lens"), 300), "the ray climbs the far side and turns the lens")
    check(thing("WickEntry").get("IsOpen") and thing("HorizonDoor").get("IsOpen"), "the ways on are open")
    await tick(90)
    await route([Vector3(-20, -44, 4), Vector3(-23, -44, 11), Vector3(-23, -44, 15.6)], "to the wick room")
    return true
func chart():
    await open_house("shrike")
    await put(Vector3(13, -31.95, 9), Vector3(5, -32, 9))
    return await leg_chart()

func leg_wick() -> bool:
    var mask := thing("Mask")
    await route([Vector3(-23, -44, 17.4)], "in")
    await stand(Vector3(-22.4, -44, 20), Vector3(-17, -44, 20), .3)
    await shoot(mask.global_position + Vector3.UP * 3.)
    check(not mask.get("Broken"), "blind glass turns the arrow")
    var done := false
    for i in 8:
        # Loose when the open side of the hood comes around.
        await stand(Vector3(-22.4, -44, 20), Vector3(-28, -44, 20), .3)
        await shoot_when(func(): return thing("WickFeather").global_position, func(): return hood_open())
        if not await wait_until(func(): return mask.get("Clear"), 50): continue
        await shoot(mask.global_position + Vector3.UP * 3.)
        if await wait_until(func(): return did("wick"), 40): done = true; break
        await tick(200)
    if not check(done, "feather, light, wick"): return false
    await tick(100)
    await route([Vector3(-23, -44, 24), Vector3(-23, -44, 27.4)], "to the lens")
    return true
func wick():
    await open_house("lens")
    await put(Vector3(-23, -43.95, 15.6), Vector3(-23, -44, 20))
    return await leg_wick()

## Whether nothing stands before the feather in the turning hood a moment from now.
func hood_open() -> bool:
    var eye: Vector3 = player.get("EyePosition")
    var ray := PhysicsRayQueryParameters3D.create(eye, thing("WickFeather").global_position, 1)
    return player.get_world_3d().direct_space_state.intersect_ray(ray).is_empty()

## Draws the bow, and lets go as soon as something is true.
func shoot_when(target: Callable, now: Callable, limit := 700, steady := 6):
    if player.get("Arrows") < 3: await restock()
    await equip(BOW)
    keys(["block"])
    var ready := 0
    for i in limit:
        var to: Vector3 = target.call()
        aim(to, 4.5 * pow(to.distance_to(player.get("EyePosition")) / 54.0, 2))
        await tick(1, ["block", "attack"] if i > 14 else ["block"])
        if player.get("DrawAmount") < 1. or i < 60: continue
        ready = ready + 1 if now.call() else 0
        if ready > steady: break
    await tick(2, ["block"])
    await tick(30, [])

# ---- the warden ---------------------------------------------------------------------------------------------
## Keeps away, jumps the band, and shoots the feather that opens the next post, then the wick.
func duel(limit: int, wrong := false) -> bool:
    var boss: Node3D = thing("Lair").get("Boss")
    var middle := Vector3(-23, -44, 42)
    var armed := -1
    for i in limit:
        if not is_instance_valid(boss) or boss.get("Health") <= 0: return true
        var mode: String = boss.get("Doing")
        var broken: int = 3 - boss.get("Health")
        var next: int = boss.get("Next")
        if mode == "Clear":
            await shoot(func(): return boss.get("LockPoint") - Vector3.UP * .1)
            armed = -1
        elif mode == "Rest" and armed != next and next >= 0:
            var feather := next if broken < 2 or wrong else (next + 5) % 6
            await shoot(func(): return tower.call("QuillAt", feather))
            if tower.call("Armed", next): armed = next
            elif wrong: armed = next
        elif mode in ["Band", "Sweep"]:
            var beam: Node3D = boss.get_node("Band")
            var press := []
            if beam.visible and player.is_on_floor():
                # The band comes closer: jump just before it is here.
                var line := beam.global_basis.y.normalized()
                var off := (player.global_position - beam.global_position).slide(Vector3.UP)
                var far := absf(off.dot(line.cross(Vector3.UP).normalized()))
                if far < 3.2: press = ["jump"]
            await tick(1, press)
        elif mode in ["Glint", "Dart"]:
            # Two steps to the side, again and again: across the way of the darts.
            var way := (boss.global_position - player.global_position).slide(Vector3.UP).normalized().cross(Vector3.UP)
            look(player.global_position + (way if (player.global_position - middle).dot(way) < 2. or i % 90 > 45 else -way) * 5.)
            await tick(1, ["move_forward"])
        else:
            look(middle)
            await tick(1, ["move_forward"] if flat(player.global_position, middle) > 2. else [])
    return false

func leg_warden() -> bool:
    await route([Vector3(-23, -44, 31), Vector3(-23, -44, 35), Vector3(-23, -44, 40.4)], "into the chamber")
    check(not thing("LensGate").get("IsOpen"), "the gate falls shut")
    var boss: Node3D = thing("Lair").get("Boss")
    check(await wait_until(func(): return boss.get("Doing") == "Rest", 400), "it gets up")
    wounds = 0
    immortal = true
    await shoot(func(): return boss.get("LockPoint"))
    check(boss.get("Health") == 3, "the blind hood turns every arrow")
    check(await duel(9000), "three shutters fall")
    immortal = false
    check(await wait_until(func(): return did("warden"), 600), "the hood is off, after %d hits taken" % wounds)
    check(thing("LensExit").get("IsOpen"), "the way out opens")
    await tick(120)
    return true
func warden():
    await open_house("wick")
    await put(Vector3(-23, -43.95, 27.4), Vector3(-23, -44, 34))
    return await leg_warden()

func leg_boat() -> bool:
    await route([Vector3(-23, -44, 46), Vector3(-23, -44, 53), Vector3(-23, -44, 58.6), Vector3(-24.6, -44, 60)], "out of the chamber")
    if not await turn("GreatCrank"): return false
    check(tower.get("Finished"), "the second dungeon is done")
    await tick(200)
    await route([Vector3(-21, -44, 59.6), Vector3(-19.8, -44, 60.4), Vector3(-19.8, -42.6, 64.4), Vector3(-19.8, -42.6, 66), Vector3(-23, -42.6, 66)], "aboard", .35)
    check(await wait_until(func(): return not is_instance_valid(current_scene) or current_scene.name == "World", 900), "the boat rises into the tower")
    tower = current_scene
    bind()
    await tick(30)
    return check(flat(player.global_position, Vector3(72, 22, 505)) < 4.5 and player.is_on_floor(), "beside the stair of the tower: %.1v" % player.global_position)
func boat():
    await open_house("warden")
    await put(Vector3(-23, -43.95, 44), Vector3(-23, -44, 50))
    return await leg_boat()

# ---- side rooms ---------------------------------------------------------------------------------------------
func choir():
    await open_house("horn")
    await put(Vector3(58, -6.95, -8), Vector3(58, -7, -12))
    await route([Vector3(58, -7, -11.4)], "in")
    if not await turn("ChoirCrank"): return false
    await tick(40)
    check(lit("ChoirShell1") and lit("ChoirShell2") and not did("choir"), "two shells sing")
    await route([Vector3(58, -7, -8), Vector3(59.6, -7, -3.6)], "to the horn")
    if not await turn("HornValve"): return false
    check(await wait_until(func(): return did("choir"), 200), "the horn swings the light onto the third")
    await tick(130)
    await put(Vector3(55.4, -6.95, -17.6), Vector3(52, -7, -17.6))
    await stand(Vector3(54, -7, -17.6), Vector3(52, -7, -17.6), .2)
    return check(player.get("OfferedPrompt") == "Open", "a coffer has come up: '%s'" % player.get("OfferedPrompt"))

func bunk():
    await open_house("landing")
    await put(Vector3(43.8, -27.95, 40), Vector3(38, -28, 40))
    await route([Vector3(40, -28, 40)], "in")
    await stand(Vector3(40.1, -28, 42.6), Vector3(34, -28, 42.6), .06)
    # Standing, the holes are not in line.
    await shoot(thing("BunkFeather").global_position)
    check(not did("bunk"), "not from here")
    await tick(2, ["crouch"])
    await tick(30, [])
    for i in 5:
        if did("bunk"): break
        await stand(Vector3(40.1, -28, 42.6), Vector3(34, -28, 42.6), .06)
        await shoot(thing("BunkFeather").global_position + Vector3.UP * (.05 * (i % 3)))
        await tick(20)
    check(did("bunk"), "but from the height of the bunk")
    await tick(2, ["crouch"])
    await tick(100, [])
    await route([Vector3(40.2, -28, 41), Vector3(40, -28, 39.8), Vector3(36, -28, 39.8)], "around the boards")
    await stand(Vector3(34.6, -28, 39.5), Vector3(34.6, -28, 38), .2)
    return check(player.get("OfferedPrompt") == "Open", "the drawer has come out: '%s'" % player.get("OfferedPrompt"))

func horizon():
    await open_house("lens")
    await put(Vector3(-28, -43.95, 0), Vector3(-34, -44, 0))
    await route([Vector3(-33, -44, 0), Vector3(-35.4, -44, 2.4)], "in")
    if not await turn("HorizonCrank"): return false
    check(await wait_until(func(): return did("horizon"), 200), "the moon shines on the canvas")
    await tick(110)
    await route([Vector3(-34, -44, -1.4), Vector3(-34, -44, -5.4), Vector3(-35.6, -44, -5.4), Vector3(-39.4, -42, -5.4)], "up the stair behind it")
    await stand(Vector3(-39.7, -42, -5.3), Vector3(-41, -42, -5.3), .15)
    return check(player.get("OfferedPrompt") == "Open", "a coffer at the top: '%s'" % player.get("OfferedPrompt"))

# ---- trying to break it -------------------------------------------------------------------------------------
## The bell of the well tells whether the chart has been touched.
func bell():
    await open_house("shrike")
    check(lit("Bell") and tower.get_node("Beams").call("Lights", Vector3(-6, 2, -4)), "the column of light stands in the well")
    await open_house("lens")
    check(not lit("Bell") and lit("EastEye"), "later it goes to the eye instead")
    return true

## Every order of the three pairs, after the sleeve has drained, still leads to the eye within a few moves.
func states():
    await open_house("shrike")
    var moves := {"ab": [0, 1], "cd": [2, 3], "bc": [1, 2]}
    var ends := {}
    var queue := ["////"]
    var from := {"////": ""}
    while not queue.is_empty():
        var at_: String = queue.pop_front()
        for move in ["ab", "cd"]:
            var next := flipped(at_, moves[move])
            if from.has(next): continue
            from[next] = at_
            queue.append(next)
    check(from.size() == 4 and from.has("\\\\\\\\"), "before the drain there are four settings, one of them reaches the deep")
    from = {"\\\\\\\\": 0}
    queue = ["\\\\\\\\"]
    while not queue.is_empty():
        var at_: String = queue.pop_front()
        for move in moves:
            var next := flipped(at_, moves[move])
            if from.has(next): continue
            from[next] = from[at_] + 1
            queue.append(next)
    check(from.size() == 8 and from.get("\\/\\/") == 2, "after it eight, and the eye is two shots away: %d, %s" % [from.size(), from.get("\\/\\/")])
    # What the ray really does in each of the sixteen settings.
    var chart_ := ["MirrorA", "MirrorB", "MirrorC", "MirrorD"].map(func(n): return thing(n))
    for k in 16:
        for i in 4: chart_[i].call("Go", (k >> i) & 1, true)
        await tick(20)
        var a := not (k & 1); var b := not (k & 2); var c := not (k & 4); var d := not (k & 8)
        var beams := tower.get_node("Beams")
        ends[letters()] = [lit("Bell"), beams.call("Lights", Vector3(6, -48, -4)), beams.call("Lights", Vector3(12, -31, -4))]
        # In one of them the ray goes all the way round, meets A from behind, and leaves by the top after all.
        check(ends[letters()] == [a or not c and d and not b, not a and not c and not d, not a and not c and d and b], "%s sends the light where the chart says: %s" % [letters(), ends[letters()]])
    return true

func flipped(text: String, which: Array) -> String:
    var out := text
    for i in which: out[i] = "/" if out[i] == "\\" else "\\"
    return out

## CD before AB, a mess, the red stone, and leaving in between.
func break_chart():
    await open_house("shrike")
    await put(Vector3(-3, -43.95, 6.2), Vector3(0, -44, -8))
    player.call("TakeArrows", 30)
    check(await pluck("ChartFeatherCD", func(): return letters() == "//\\\\"), "the lower pair first: %s" % letters())
    check(lit("Bell"), "nothing that is lit has changed")
    await stand(Vector3(8.6, -44, 8), Vector3(8.6, -44, 6.4), .3)
    await equip(SWORD)
    await swing(thing("ChartReset").global_position)
    await tick(40)
    check(letters() == "////", "the red stone puts it back: %s" % letters())
    await open_house("drain")
    check(letters() == "\\\\\\\\" and tower.find_child("Sleeve", true, false) == null and thing("SleeveDoor").get("IsOpen"), "after the drain it stays dry: %s" % letters())
    await put(Vector3(-17.4, -43.95, 5), Vector3(-17.4, -44, 3.6))
    await turn("ReturnChain")
    check(letters() == "//\\\\", "the chain behind the glass turns the upper pair as well: %s" % letters())
    # A blade does not turn a feather, and before the drain the hidden one is out of reach.
    await open_house("way")
    await put(Vector3(-3, -43.95, 6.2), Vector3(-10, -44, -6))
    await shoot(thing("ChartFeatherBC").global_position)
    await tick(30)
    check(letters() == "////", "the water holds the arrow: %s" % letters())
    return true

## With everything in the satchel from the start the order of the house still holds.
func shortcuts():
    await open_house("", true)
    for name in ["StairDoor", "ShopDoor", "ButtsDoor", "ButtsGrille", "CornerDoor", "PilotDoor", "NetDoor", "HomeGate", "SleeveDoor", "WickEntry", "HorizonDoor", "LensDoor", "LensExit"]: check(not thing(name).get("IsOpen"), "%s is shut" % name)
    check(thing("Ship").get("Held") and not thing("WalkLamp").get("Lit"), "the ship is held, the south is dark")
    # Down the stair well without the stair: the door is shut, and the wall can be climbed.
    await put(Vector3(-3, 7.05, -37), Vector3(-3, 0, -20))
    await leap(Vector3(-3, 7, -37), Vector3(-3, 0, -24))
    check(player.global_position.y < .2, "at the bottom of the salt stair: %.1f" % player.global_position.y)
    await stand(Vector3(-5.2, 0, -34.4), Vector3(-5.2, 0, -36), .2)
    for i in 700:
        look(Vector3(-5.2, 0, -40))
        await tick(1, ["move_forward", "jump"] if player.is_on_floor() and state() == MOVE and i % 24 < 3 and player.global_position.y < 6 else ["move_forward"])
        if player.is_on_floor() and player.global_position.y > 6.9: break
    keys([])
    return check(player.global_position.y > 6.9, "and back up on the rock: %.1f" % player.global_position.y)

## Whoever falls comes back by a short way, unhurt.
## What waits under the floor or behind a wall is not to be had from here.
func hands():
    for a in 8:
        check(not await at_hand("ChoirCoffer", Vector3(52.6, -7, -17.6) + Vector3(cos(a * TAU / 8), 0, sin(a * TAU / 8)) * 1.1), "not through the floor, side %d" % a)
    check(not await at_hand("BunkCoffer", Vector3(36.1, -28, 37.5)) and not await at_hand("BunkCoffer", Vector3(34.6, -28, 38.1)), "not through the wall")
    await open_house("bunk")
    check(await at_hand("BunkCoffer", Vector3(34.6, -28, 39.2)), "out of the wall it opens")
    return check(await at_hand("ChoirCoffer", Vector3(54, -7, -17.6)), "and so does the other one")

## The lift home rests on the floor and not in it, and a kerb holds the water under the ship.
func level():
    await open_house("way")
    var deck: Node3D = thing("HomeHoist").get_node("Deck")
    check(deck.global_position.y > -31.99 and deck.global_position.y < -31.94, "the deck lies %.3f above the floor" % (deck.global_position.y + 32.))
    await open_house("lens")
    for s in [-1, 1]:
        var y: float = await drop_on(Vector3(-22, -43.6, 66 + s * 3.1), 1.4)
        check(absf(y + 43.42) < .06, "the kerb is higher than the water: %.2f" % y)
    return true

## The half columns of the lens chamber, and the six posts of its lamps.
func pillars():
    await open_house("end")
    var feet_ := posts(.4, 10.6)
    check(feet_.size() == 4, "half columns: %d" % feet_.size())
    for i in 6: feet_.append(thing("Post%d" % (i + 1)).global_transform * Vector3(0, 0, -2.35))
    for foot in feet_:
        var near: float = await against(foot + ((Vector3(-23, foot.y, 42) - foot) * Vector3(1, 0, 1)).normalized() * 1.7, foot)
        check(near > .6, "at %.1v he stops before it: %.2f" % [foot, near])
    return true

## Whoever jumps in behind the jar in the corner gets down to the floor and out again. Closer to the corner nothing there would
## be a floor: a hero caught like that frees himself.
func nook():
    var jar: Node3D
    for u in get_nodes_in_group("usable"): if u is Node3D and u.global_position.distance_to(Vector3(61.9, -7, -7.8)) < .2: jar = u
    if not check(jar != null, "the jar stands by the horn"): return false
    for close in [false, true]:
        if close: jar.global_position = Vector3(62.3, -7, -8.2)
        for i in 6:
            await put(Vector3(62.7 - .04 * (i % 3), -5.4, -8.7 + .04 * (i / 2)), Vector3(60, -7, -6))
            var hung := 0
            for k in 150:
                await tick(1)
                hung = 0 if player.is_on_floor() else hung + 1
            check(hung == 0, "drop %d%s: he stands, %.2v" % [i, " with the jar in the corner" if close else "", player.global_position])
            for k in 40: look(Vector3(60, -7, -6)); await tick(1, ["move_forward", "jump"] if k in range(8, 16) else ["move_forward"])
            keys([])
            check(flat(player.global_position, Vector3(62.7, 0, -8.7)) > 1., "and walks away: %.2v" % player.global_position)
    return true

func falls():
    await open_house("stair")
    await put(Vector3(0, .05, -9.6), Vector3(0, 0, 0))
    for i in 120: look(Vector3.ZERO); await tick(1, ["move_forward", "jump"] if i == 6 else ["move_forward"])
    keys([])
    await tick(30)
    check(absf(player.global_position.y + 4.) < .1, "the glass of the well bears: %.2f" % player.global_position.y)
    var net := Vector3(cos(2.36), 0, sin(2.36))
    await route([net * 5.6], "to the net")
    for i in 600:
        look(net * 14.)
        await tick(1, ["move_forward", "jump"] if player.is_on_floor() and state() == MOVE and i % 24 < 3 and player.global_position.y < -1 else ["move_forward"])
        if player.is_on_floor() and player.global_position.y > -.1 and state() == MOVE: break
    keys([])
    check(absf(player.global_position.y) < .1, "up the net to the ring: %.2f" % player.global_position.y)
    for spot in [["fork", Vector3(36.2, .05, 0), Vector3(45, -12, 0)], ["horn", Vector3(33.6, .05, 24.6), Vector3(26, -9, 25)], ["corner", Vector3(52, -21.95, 20.4), Vector3(52, -36, 26)], ["shrike", Vector3(0, -43.95, 4.6), Vector3(0, -50, -2)]]:
        await open_house(spot[0])
        await put(spot[1] + (spot[1] - spot[2]).slide(Vector3.UP).normalized() * .6, spot[2])
        var hearts: int = player.get("Hearts")
        # Over the rail, without the glider.
        player.call("Teleport", spot[2] + Vector3.UP * 6., 0.)
        check(await wait_until(func(): return player.is_on_floor() and state() == MOVE, 400) and player.get("Hearts") == hearts, "%s: back on firm ground without a scratch, %.1v" % [spot[0], player.global_position])
    return true

## No room reaches into another one. Their walls are only drawn from inside, so nobody would see it.
func apart():
    var space := tower.get_world_3d().direct_space_state
    var point := PhysicsPointQueryParameters3D.new()
    point.collision_mask = 1
    var found := {}
    for room in tower.get_children():
        var walls := room.get_node_or_null("Walls") as MeshInstance3D
        if walls == null: continue
        var box := walls.global_transform * walls.get_aabb()
        box = box.grow(-.7)
        var steps := Vector3i((box.size / 1.1).ceil())
        for i in steps.x: for j in steps.y: for k in steps.z:
            point.position = box.position + Vector3(i, j, k) * 1.1
            var hits := space.intersect_point(point, 6)
            if hits.any(func(h): return room.is_ancestor_of(h.collider)): continue
            for h in hits:
                var other: Node = h.collider
                while other.get_parent() != tower and other != tower: other = other.get_parent()
                var pair := "%s in %s" % [other.name, room.name]
                found[pair] = found.get(pair, 0) + 1
    # The shaft over the last quay is a part of its own room's box, and so are the necks of the round rooms.
    for pair in found: if talk: print("    %s: %d" % [pair, found[pair]])
    var bad := found.keys().filter(func(p): return found[p] > 3)
    check(bad.is_empty(), "rooms keep apart: %s" % ", ".join(bad))
    return true

## The band can be jumped, the darts can be blocked, and both hurt whoever does nothing.
func slip():
    await open_house("wick")
    await put(Vector3(-23, -43.95, 33), Vector3(-23, -44, 42))
    await route([Vector3(-23, -44, 38)], "in")
    var boss: Node3D = thing("Lair").get("Boss")
    immortal = true
    await wait_until(func(): return boss.get("Doing") == "Glint", 900)
    wounds = 0
    await wait_until(func(): return boss.get("Doing") == "Walk", 700)
    check(wounds >= 2, "darts and band hit a hero who stands still: %d" % wounds)
    wounds = 0
    var hit := 0
    for round_ in 3:
        await wait_until(func(): return boss.get("Doing") == "Glint", 900)
        await equip(SWORD)
        wounds = 0
        while boss.get("Doing") in ["Glint", "Dart"]:
            look(boss.global_position)
            await tick(1, ["block"])
        hit += wounds
    check(hit == 0, "a shield stops the darts: %d" % hit)
    keys([])
    return true

func defeat_():
    await open_house("wick")
    await put(Vector3(-23, -43.95, 24), Vector3(-23, -44, 30))
    await route([Vector3(-23, -44, 31), Vector3(-23, -44, 38)], "in")
    await tick(200)
    for i in 60:
        if player.get("Hearts") <= 0: break
        await tick(70, ["debug_hit"] if i % 2 == 0 else [])
    keys([])
    check(player.get("Hearts") <= 0, "the hero falls")
    await tick(260)
    check(player.get("Hearts") == player.get("MaxHearts") and flat(player.global_position, Vector3(-23, -44, 23)) < 1.6, "and wakes in the wick room: %.1v" % player.global_position)
    check(thing("LensGate").get("IsOpen") and thing("Lair").get("Boss").get("Asleep") and thing("Lair").get("Boss").get("Health") == 3 and not tower.get("Linked"), "the warden kneels again")
    return true

## Everything that was opened stays open, from the lid to the chamber.
func again_():
    await open_house("wick")
    await route([Vector3(0, 7, -45), Vector3(0, 7, -37.6), Vector3(0, 6, -34), Vector3(0, 0, -21), Vector3(0, 0, -10.6)], "down the stair")
    await ring_way(Vector3(-10.4, 0, 0))
    await route([Vector3(-14, 0, 0), Vector3(-18, 0, 1), Vector3(-20, 0, 5.6)], "to the shaft")
    var hoist := thing("HomeHoist")
    if hoist.get("Place") < .5:
        await swing(hoist.get_node("UpperStone").global_position)
        await wait_until(func(): return hoist.get("Place") > .99, 700)
    await stand(Vector3(-20, 0, 8.8), Vector3(-20, 0, 12), .3)
    check(await wait_until(func(): return hoist.get("Place") < .01, 800), "down to the chart in one ride")
    await route([Vector3(-18, -32, 9), Vector3(-13, -32, 9), Vector3(10.6, -32, 9), Vector3(13, -32, 11), Vector3(13, -32, 13.4), Vector3(-10, -44, 13.5), Vector3(-12.6, -44, 11), Vector3(-13, -44, 9), Vector3(-18, -44, 9), Vector3(-23, -44, 11), Vector3(-23, -44, 24), Vector3(-23, -44, 27.4)], "to the lens chamber")
    await open_house("end")
    await put(Vector3(-23, -43.95, 34), Vector3(-23, -44, 42))
    check(thing("Lair").get("Boss") == null and tower.find_children("Lamplighter*", "CharacterBody3D", true, false).size() == 1 and get_nodes_in_group("boss").is_empty(), "the warden stands at a post and fights nobody")
    check(not thing("LampHood").is_visible_in_tree(), "without the hood")
    return true

## Whoever starts with everything finds the bow all the same, once.
func gift():
    await open_house("lift", true)
    check(current_scene.get_node("UI/Hud/Satchel").call("Has", "bow") and not did("bow"), "the hero owns a bow from the start")
    check(tower.get_node_or_null("DryMagazine/Bow") != null and not thing("ButtsDoor").get("IsOpen"), "it stands in the rack all the same, and the door waits for it")
    await put(Vector3(.3, -21.95, -3.4), Vector3(.3, -22, -6))
    await stand(Vector3(.3, -22, -4.7), Vector3(.3, -22, -6), .2)
    await press("use")
    for i in 60:
        await tick(10)
        if state() != FIND: break
        await press("use")
    await tick(20)
    check(did("bow") and tower.get_node_or_null("DryMagazine/Bow") == null and thing("ButtsDoor").get("IsOpen"), "taken: the rack is empty and the door opens")
    current_scene.free()
    root.get_node("GameInput").call("Settle")
    tower = load(TOWER).instantiate()
    root.add_child(tower)
    current_scene = tower
    bind()
    await tick(30)
    return check(tower.get_node_or_null("DryMagazine/Bow") == null and thing("ButtsDoor").get("IsOpen"), "and so it stays")

## In the last act the feather of the post itself is the wrong one.
func pipes():
    await open_house("wick")
    await put(Vector3(-23, -43.95, 33), Vector3(-23, -44, 42))
    await route([Vector3(-23, -44, 38)], "in")
    var boss: Node3D = thing("Lair").get("Boss")
    await wait_until(func(): return boss.get("Doing") == "Rest", 500)
    immortal = true
    check(tower.call("Fed", 2) == 2 and tower.call("Fed", 5) == 5, "at first every feather opens its own post")
    tower.call("Link", true)
    check(tower.call("Fed", 2) == 3 and tower.call("Fed", 5) == 0, "then the one beside it, all around")
    await shoot(func(): return tower.call("QuillAt", 2))
    check(tower.call("Armed", 3) and not tower.call("Armed", 2), "an arrow into the third lights the fourth")
    return true

## From the island through the lid, and back again.
func doors():
    current_scene.free()
    root.get_node("GameInput").call("Settle")
    var land: Node = load("res://scenes/World.tscn").instantiate()
    root.add_child(land)
    current_scene = land
    tower = land
    land.get_node("Threats").set("Active", false)
    bind()
    await tick(20)
    var lid := thing("TowerLid")
    await put(Vector3(75, 22.65, 505), Vector3(72, 22, 505))
    check(not lid.get("Open"), "the lid is shut")
    for i in 9:
        if lid.get("Open"): break
        await stand(Vector3(74.7, 22.6, 505), Vector3(72, 22.6, 505), .25)
        if player.get("OfferedPrompt") != "Turn the ray": break
        await press("use")
        await tick(50)
    if not check(lid.get("Open"), "both halves of the ray meet: '%s'" % player.get("OfferedPrompt")): return true
    await tick(170)
    for i in 500:
        if not is_instance_valid(player) or current_scene != land: break
        look(Vector3(72, 22, 505))
        await tick(1, ["move_forward"])
    keys([])
    await tick(40)
    if not check(is_instance_valid(current_scene) and current_scene.name == "Lighthouse", "down the hole into the house"): return true
    tower = current_scene
    bind()
    await tick(20)
    check(flat(player.global_position, Vector3(0, 7, -49)) < 1.5 and player.get("Facing").z > .9, "under the lid, looking in: %.1v" % player.global_position)
    await walk(Vector3(0, 7, -56), 300, .3)
    await tick(90)
    if not check(is_instance_valid(current_scene) and current_scene.name == "World", "and out again"): return true
    tower = current_scene
    bind()
    await tick(30)
    check(flat(player.global_position, Vector3(75.3, 22, 506.4)) < 1.5 and player.is_on_floor(), "in the tower: %.1v" % player.global_position)
    check(thing("TowerLid").get("Open"), "the lid stays open")
    return true

## Before the first warden has let go, a cord holds the lid. Afterwards the beam turns over the sea.
func beam_():
    current_scene.free()
    root.get_node("GameInput").call("Settle")
    for step in ["", "end"]:
        tower = load(TOWER).instantiate()
        tower.call("Prepare", step, false)
        tower.free()
        var land: Node = load("res://scenes/World.tscn").instantiate()
        root.add_child(land)
        current_scene = land
        tower = land
        land.get_node("Threats").set("Active", false)
        bind()
        await tick(20)
        var ray := tower.find_child("SeaBeam", true, false)
        check((ray != null) == (step == "end"), "the great lamp %s" % ("shines" if step == "end" else "is dark"))
        if step == "end": break
        current_scene.free()
        root.get_node("GameInput").call("Settle")
    return true

## The whole house in one go, without the side rooms.
func whole():
    for leg in ["stair", "shop", "horn", "walk_", "stores", "butts", "corner", "pilot", "loft_", "chart", "wick", "warden", "boat"]:
        if not check(await call("leg_" + leg) == true, "leg " + leg): return true
        await come_back(leg)
        if talk: print("  after %s: %d minutes of play" % [leg, Engine.get_physics_frames() / 3600])
    return true
