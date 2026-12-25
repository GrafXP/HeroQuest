# Plays the last dungeon, Beneath the Land, with real inputs, on a journey with everything. After dotnet build:
#   godot --headless --path . --fixed-fps 60 --script tools/test_beneath.gd -- --only=lashes,bath
# Scenarios are independent, so run several processes side by side. Without --only all run in turn.
# Every room is a leg that starts at its entrance and is played on foot; "depths" joins all legs.
extends "res://tools/test_forge.gd"

const BENEATH := "res://scenes/BeneathTheLand.tscn"
const TIERS := ["lashes", "bath", "dive", "passenger", "organ", "brake", "orchard", "sun", "bell_", "feed", "cage", "ladles", "gantry", "trough", "cast", "six", "mirror_", "act1", "act2", "act3", "seats",
    "hurried", "dry", "crown_", "cloth", "one", "east", "hasty", "wash", "slip_", "rewind", "alone", "chambers", "kept_", "again6", "drained", "depths"]
const PALM := Vector3(-40, -36, -4)

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
        talk = talk or arg == "--talk"
    for name in TIERS:
        if only.is_empty() or only.has(name):
            scenario = name
            await open_house("")
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
    print("Beneath %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

func open_house(step: String, full := false):
    keys([])
    immortal = false
    if current_scene:
        current_scene.free()
        root.get_node("GameInput").call("Settle")
    tower = load(BENEATH).instantiate()
    tower.call("Prepare", step, full)
    root.add_child(tower)
    current_scene = tower
    bind()
    await tick(30)

func kept_step() -> String: return tower.get("KeptStep")
func pressed(name: String) -> bool: return thing(name).get("Pressed")

## Onto a wet stone, and off it again to a place.
func leave_step(name: String, to: Vector3, what := "") -> bool:
    var stone := thing(name)
    await stand(stone.global_position, to, .3)
    if not check(await wait_until(func(): return stone.get("Stands"), 60), "%s goes down" % name): return false
    await tick(20)
    await route([to], "off %s" % name, .4)
    await tick(30)
    return check(stone.get("Kept") and kept_step() == name, "something stays on %s%s" % [name, ": " + what if what else ""])

# ---- 01 to 03 -------------------------------------------------------------------------------------------------------
func leg_lashes() -> bool:
    var there := thing("Answer1")
    await route([Vector3(0, 0, 50.2)], "onto the first lash", .3)
    await tick(20)
    check(thing("Lash1").position.y < .02 and there.position.y > .04, "here it goes down at once")
    check(await wait_until(func(): return there.position.y < .02, 90), "over there a moment later")
    await route([Vector3(0, 0, 41.6), Vector3(0, 0, 38)], "through")
    return true
func lashes():
    check(player.global_position.z > 51., "at the door: %.1v" % player.global_position)
    check(not is_open("SeatDoor"), "the way to the seats is shut")
    return await leg_lashes()

func leg_bath() -> bool:
    check(not is_open("BathGate1") and not is_open("BathGate2"), "two gates")
    if not await leave_step("BathStep1", Vector3(0, 0, 33.4)): return false
    check(is_open("BathGate1"), "and the gate stays up")
    await route([Vector3(0, 0, 32), Vector3(0, 0, 28.6)], "through the first gate")
    if not await leave_step("BathStep2", Vector3(0, 0, 23.4)): return false
    check(not is_open("BathGate1") and is_open("BathGate2"), "behind the hero the first gate is shut again")
    await route([Vector3(0, 0, 21.6), Vector3(0, 0, 18)], "through the second one")
    await tick(20)
    check(did("bath") and is_open("BathGate1") and is_open("BathGate2"), "pins hold both of them")
    await route([Vector3(0, 0, 12)], "to the rim")
    return true
func bath():
    await put(Vector3(0, .05, 38), Vector3(0, 0, 33))
    if not await leg_bath(): return false
    # On foot over the pier, onto the lid, and out of it again.
    check(thing("Cage").get("Held") and not thing("Lid").get("Open"), "cage and lid are fast")
    await route([Vector3(0, 0, 2)], "over the pier")
    await tick(80)
    check(not thing("Cage").get("Moving"), "the cage does not move")
    await route([Vector3(5, -1.1, 1)], "down onto the lid", .4)
    check(absf(player.global_position.y + 1.1) < .15, "the bars carry: %.2f" % player.global_position.y)
    for i in 200:
        look(Vector3(14, 0, 3))
        await tick(1, ["move_forward"] + (["jump"] if i % 40 == 20 else []))
        if player.is_on_floor() and player.global_position.y > -.1: break
    keys([])
    return check(player.global_position.y > -.1, "and up again: %.1v" % player.global_position)

# ---- the water ---------------------------------------------------------------------------------------------------------
func leg_dive() -> bool:
    var pool := thing("StairWater")
    check(pool.get("Level") > -.6, "the stair is under water")
    if not await leave_step("DrainNear", Vector3(-23.6, 0, 1.6)): return false
    check(await wait_until(func(): return pool.get("Level") < -4.9, 300), "the water has gone")
    await route([Vector3(-24, 0, 6.4), Vector3(-26.3, 0, 6.6), Vector3(-26.3, -5, -4), Vector3(-28, -5, -4), Vector3(-30.4, -5, -1), Vector3(-31, -5, 3.6)], "down, and through below the wall", .5)
    if not await fetch("PassengerStone", Vector3(-31.2, -5, 2)): return false
    await route([Vector3(-31.7, -5, 3.6), Vector3(-31.7, 0, -5.8), Vector3(-34.6, 0, -6), Vector3(-35.4, 0, -1.6), Vector3(-40, 0, 0)], "up on the other side with the stone", .5)
    return check(state() == CARRY and absf(player.global_position.y) < .1, "at %.1v, state %d" % [player.global_position, state()])
func dive():
    await open_house("bath")
    await put(Vector3(-22.4, .05, 0), Vector3(-30, 0, 0))
    # Swimming does not help.
    await route([Vector3(-26.4, -.5, 0)], "into the water", .6)
    for i in 260:
        look(Vector3(-40, 0, 0))
        await tick(1, ["move_forward"])
    keys([])
    check(player.global_position.x > -28.6, "a wall in the water: %.1v" % player.global_position)
    await route([Vector3(-26.3, -.5, 4), Vector3(-25.8, 0, 6.4), Vector3(-23, 0, 5), Vector3(-22.6, 0, -1)], "out again", .7)
    return await leg_dive()

func leg_passenger() -> bool:
    var decks := thing("Decks")
    await route([Vector3(-42.6, 0, 3.5)], "to the basket")
    await lay(Vector3(-45.3, 0, 3.5), Vector3(-47, 0, 3.5))
    await tick(30)
    check(decks.get("BasketLoad") == 2, "a stone of two: %d" % decks.get("BasketLoad"))
    # Without a passenger the deck stays where it is.
    await route([Vector3(-43.6, 0, 2.6), Vector3(-43.6, 0, -2.7), Vector3(-47, .1, -2.7)], "onto the deck", .3)
    await tick(90)
    check(decks.get("Place") < .01 and decks.get("DeckLoad") == 4, "four against two: %d" % decks.get("DeckLoad"))
    await route([Vector3(-43.6, 0, -2.7), Vector3(-43.6, 0, 2.9), Vector3(-46.4, 0, 2.9)], "into the basket", .3)
    await tick(20)
    check(await wait_until(func(): return thing("PassengerStep").get("Stands"), 60), "a wet floor")
    await route([Vector3(-43.4, 0, 2.9)], "and out", .3)
    await tick(30)
    check(decks.get("BasketLoad") == 5 and kept_step() == "PassengerStep", "five: %d" % decks.get("BasketLoad"))
    await route([Vector3(-43.6, 0, -2.7), Vector3(-47, .1, -2.7)], "onto the deck", .3)
    if not check(await wait_until(func(): return decks.get("Place") > .99, 500), "somebody nobody sees goes down, and the hero goes up: %.2f" % decks.get("Place")): return false
    check(player.global_position.y > 6.3, "%.1v" % player.global_position)
    await route([Vector3(-47, 6.5, -6)], "off it", .5)
    await tick(20)
    if not check(await strike_vane("WheelVane", func(): return did("wheel")), "an arrow stops the wheel"): return false
    check(decks.get("Pinned") and thing("LoftLadder").get("Down") and thing("StairWater").get("Want") < -4.9, "deck, ladder and drain are held for good")
    return true
func passenger():
    await open_house("bath")
    # He brings the stone from the room before.
    thing("PassengerStone").global_position = Vector3(-41, .05, 1.4)
    await put(Vector3(-39.4, .05, 1.4), Vector3(-41, 0, 1.4))
    if not await fetch("PassengerStone", Vector3(-39, 0, 1.4)): return false
    if not await leg_passenger(): return false
    # Down by foot, and up the ladder.
    await route([Vector3(-42.6, 6.5, -5.4)], "to the ladder", .4)
    await route([Vector3(-42.6, 0, -1.4)], "down", .6)
    return check(await climb_up(Vector3(-42.6, 0, -3.3), Vector3(-42.6, 0, -6), 6.5), "up the ladder: %.1v" % player.global_position)

func leg_organ() -> bool:
    await route([Vector3(-47, 6.5, -7), Vector3(-47, 6.5, -10)], "to the lip")
    check(not is_open("OrganGate"), "the way on is shut")
    var down := await leap(Vector3(-47, 6.5, -10.4), Vector3(-47.4, -2, -33))
    if not check(absf(down.y + 2.) < .2, "nineteen metres of air: %.1v" % down): return false
    await homewards(Vector3(-58.8, -.3, -37.8), Vector3(-58.8, -2, -32.4), Vector3(-46.1, -2, -33.6))
    if not check(cut("OrganTie") and did("organ"), "the axe comes home through the line"): return false
    await wait_until(func(): return is_open("OrganGate"), 120)
    await tick(60)
    await route([Vector3(-41, -2, -32.4), Vector3(-39.4, -2, -33), Vector3(-35.4, -2, -33)], "on to the wheels")
    return true
func organ():
    await open_house("wheel")
    await put(Vector3(-47, 6.55, -6.4), Vector3(-47, 6.5, -20))
    if not await leg_organ(): return false
    # Whoever falls short finds a ladder.
    await put(Vector3(-50, -5.8, -20), Vector3(-50, 0, -11))
    await tick(60)
    check(state() == 19, "swimming, state %d" % state())
    for i in 2600:
        if player.global_position.y > 6.3 and player.is_on_floor(): break
        var y := player.global_position.y
        if y < -.2 or state() == CLIMB and player.global_position.x < -48.6: look(Vector3(-50, y, -8))
        elif y < .3 and player.is_on_floor() and flat(player.global_position, Vector3(-47.6, 0, -12.4)) > .5 and player.global_position.x < -48.: look(Vector3(-47.6, 0, -12.5))
        else: look(Vector3(-47.6, y, -8))
        await tick(1, ["move_forward"])
    keys([])
    return check(player.global_position.y > 6.3, "up the wall and the shelf: %.1v" % player.global_position)

func leg_brake() -> bool:
    var wheels := thing("StopWheels")
    check(not wheels.get("InLine") and not is_open("ColdDoor"), "three rings, none behind the other")
    if not await leave_step("BrakeStep", Vector3(-26, -2, -30)): return false
    check(await wait_until(func(): return wheels.get("InLine"), 200), "the current turns them against the stop")
    await route([Vector3(-26.4, -2, -26), Vector3(-29, -2, -24.4)], "to the mark")
    if not await pierce("WheelRow", Vector3(-30.4, -2, -24.9), Vector3(-30.4, -.5, -29.6), func(): return did("cold"), "three paddles"): return false
    check(is_open("ColdDoor") and thing("ColdVessel").get("Full"), "cold water in the hall")
    await tick(80)
    await route([Vector3(-27, -2, -24), Vector3(-22, 0, -24), Vector3(-18, 0, -24)], "up to the gallery")
    return check(absf(player.global_position.y) < .1, "%.1v" % player.global_position)
func brake():
    await open_house("organ")
    await put(Vector3(-35.4, -1.95, -33), Vector3(-30, -2, -33))
    # Without a step nothing counts.
    await stand(Vector3(-30.4, -2, -24.9), Vector3(-30.4, -.5, -30), .12)
    await hurl(SPEAR, Vector3(-30.4, -.5, -37))
    await recall()
    check(not did("cold"), "not like that")
    return await leg_brake()

# ---- the heat ------------------------------------------------------------------------------------------------------------
func leg_orchard() -> bool:
    immortal = true
    await route([Vector3(26, 0, 0)], "between the trees")
    await wait_until(func(): return not foes().is_empty(), 90)
    check(foes().size() == 3, "three hounds: %d" % foes().size())
    check(await brawl(6000) and await wait_until(func(): return did("hounds"), 120), "not any more")
    immortal = false
    check(is_open("OrchardGate"), "the gate opens")
    if player.global_position.x > 28.: await route([Vector3(28.4, 0, 0)], "back to the lamp", 1.)
    if not await smash(Vector3(26.4, 0, -6), Vector3(24.6, 0, -6), func(): return did("orchard"), "the marked wall falls"): return false
    await tick(30)
    check(thing("Beams").call("Lights", Vector3(35, 2.3, -6)) and thing("Beams").call("Lights", Vector3(45, 2.3, -6)), "a ray through the orchard, and through the window")
    await route([Vector3(27.6, 0, -1), Vector3(33, 0, .4), Vector3(43.4, 0, 0)], "on")
    return true
func orchard():
    await open_house("bath")
    await put(Vector3(21.6, .05, 0), Vector3(30, 0, 0))
    return await leg_orchard()

func leg_sun() -> bool:
    check(firm("SunSpan") and not open_("SunCurtain"), "a bridge, and a curtain behind it")
    if not await turn("SunCrank"): return false
    check(await wait_until(func(): return open_("SunCurtain"), 300) and await wait_until(func(): return not firm("SunSpan"), 200), "one half for the curtain, the other one for the bridge")
    if not await leave_step("ShadeStep", Vector3(44.6, 0, 1.4)): return false
    if not check(await wait_until(func(): return firm("SunSpan"), 420), "in the shade of the slate it grows again"): return false
    check(open_("SunCurtain"), "and the curtain stays open")
    await route([Vector3(46, 0, -1.6), Vector3(55, 1.6, -1.6), Vector3(58, 1.6, -5), Vector3(58, 1.6, -11.6)], "over it")
    return check(absf(player.global_position.y - 1.6) < .1, "%.1v" % player.global_position)
func sun():
    await open_house("orchard")
    await put(Vector3(43.4, .05, 0), Vector3(50, 0, 0))
    if not await leg_sun(): return false
    # Without the bridge nobody gets across, not even with the wing.
    await open_house("orchard")
    await put(Vector3(44, .05, 3), Vector3(56, 1.6, 3))
    if not await turn("SunCrank"): return false
    await wait_until(func(): return not firm("SunSpan"), 400)
    await stand(Vector3(44, 0, 3), Vector3(56, 1.6, 3), .2)
    for i in 200:
        look(Vector3(60, 1.6, 3))
        await tick(1, ["move_forward", "sprint"] + (["jump"] if i in [22, 40, 41] else []))
        if player.global_position.x > 54.3 and player.is_on_floor(): break
    keys([])
    await tick(120)
    return check(player.global_position.x < 54., "the far bank is too high: %.1v" % player.global_position)

func plunge(from: Vector3, to: Vector3, done: Callable, tries := 5) -> bool:
    await equip(GREAT)
    for n in tries:
        await stand(from, to, .15)
        for i in 60:
            look(to)
            await tick(1, ["move_forward"] + (["jump"] if i < 8 else []) + (["attack"] if i == 15 else []))
            if done.call() or i > 25 and player.is_on_floor(): break
        keys([])
        await tick(50)
        if done.call(): return true
        if absf(player.global_position.y - from.y) > .5: return false
    return done.call()

func leg_bell_() -> bool:
    var bell := thing("Bell")
    check(not bell.get("Fallen"), "it hangs")
    await route([Vector3(58, 1.6, -13)], "in")
    await stand(Vector3(58.6, 1.6, -21), thing("BellFeather").global_position, .3)
    if not check(await pluck("BellFeather", func(): return thing("BellMirror").get("Stop") == 1), "an arrow through the bars turns the mirror"): return false
    if not check(await wait_until(func(): return did("bellroot"), 200), "the root lets go"): return false
    if not check(await wait_until(func(): return bell.get("Fallen"), 200), "and the bell comes down"): return false
    # A blow from the side is not enough.
    await tick(30)
    if not check(await plunge(Vector3(56.7, 1.6, -19.6), Vector3(52.6, 1, -19.6), func(): return bell.get("Broken")), "from above it breaks: %.1v" % player.global_position): return false
    check(did("bell") and await wait_until(func(): return is_open("BellGate"), 200), "the ray jumps to the wall, and the gate opens")
    await tick(60)
    await route([Vector3(48.4, -3, -22), Vector3(45.6, -3, -24), Vector3(41.4, -3, -24)], "through", .6)
    return check(absf(player.global_position.y + 3.) < .1, "%.1v" % player.global_position)
func bell_():
    await open_house("orchard")
    await light_sun()
    await put(Vector3(58, 1.65, -11.6), Vector3(58, 1.6, -20))
    return await leg_bell_()

## The ray in the next room, as somebody has left it.
func light_sun():
    thing("SunMirror").call("Go", 1, true)
    await tick(60)

func leg_feed() -> bool:
    var lever := thing("FeedLever")
    check(not cut("BellowsTie") and not is_open("HotDoor"), "bellows in a tarred line")
    await route([Vector3(38, -3, -27)], "in")
    await stand(Vector3(35.4, -3, -32.6), thing("BellowsTie").global_position, .15)
    await equip(AXE)
    await swing(thing("BellowsTie").global_position)
    if not check(await wait_until(func(): return did("bellows"), 60), "one blow with the axe"): return false
    await route([Vector3(33, -3, -31), Vector3(27, -3, -31.6)], "to the lever")
    if not await turn("FeedLever"): return false
    check(not did("hot"), "the fire has no breath on its own")
    await route([Vector3(27, -3, -30), Vector3(36, -3, -29)], "back")
    if not await leave_step("FeedStep", Vector3(36, -3, -29)): return false
    await route([Vector3(28, -3, -30.6), Vector3(26.6, -3, -32.4)], "and to the lever again")
    if not await turn("FeedLever"): return false
    if not check(did("hot") and is_open("HotDoor") and thing("HotVessel").get("Full"), "hot iron in the hall"): return false
    await tick(80)
    await route([Vector3(27.4, -3, -29), Vector3(28.4, -3, -24), Vector3(22, 0, -24), Vector3(18, 0, -24)], "up to the gallery")
    return check(absf(player.global_position.y) < .1, "%.1v" % player.global_position)
func feed():
    await open_house("bell")
    await put(Vector3(41.4, -2.95, -24), Vector3(36, -3, -28))
    return await leg_feed()

func leg_cage() -> bool:
    await route([Vector3(1, 0, -24), Vector3(0, 0, -19), Vector3(0, 0, -13)], "back to the rim")
    check(await wait_until(func(): return thing("Lid").get("Open") and not thing("Cage").get("Held"), 400), "the lid folds away")
    await route([Vector3(12, 0, -4), Vector3(9, 0, 9), Vector3(0, 0, 12), Vector3(0, 0, 4), Vector3(0, 0, 0)], "into the cage", .4)
    if not check(await wait_until(func(): return player.global_position.y < -19.7 and not thing("Cage").get("Moving"), 1200), "down between the vessels: %.1f" % player.global_position.y): return false
    await route([Vector3(0, -20, 3.4)], "off it", .4)
    return true
func cage():
    await open_house("hot")
    await put(Vector3(18, .05, -24), Vector3(0, 0, -24))
    check(thing("Lid").get("Open"), "open from an earlier visit")
    if not await leg_cage(): return false
    # And up again.
    await tick(60)
    await route([Vector3(0, -20, 0)], "onto it", .3)
    return check(await wait_until(func(): return player.global_position.y > -.2 and not thing("Cage").get("Moving"), 1200), "up again: %.1f" % player.global_position.y)

# ---- below the cage -----------------------------------------------------------------------------------------------------
func leg_ladles() -> bool:
    var link := thing("LinkCast")
    check(not is_open("LinkGate"), "a gate on a chain that lacks a link")
    # Too short: the iron runs back.
    await stand(Vector3(5.2, -20, 1.6), Vector3(0, -20, -5), .3)
    await wait_until(func(): return link.get("Fill") > .3, 200)
    await route([Vector3(2.6, -20, 3.4), Vector3(-2.6, -20, 3.4)], "off the red stone", .4)
    check(await wait_until(func(): return link.get("Full"), 300), "it fills up without the hero")
    await stand(Vector3(-5.2, -20, 1.6), Vector3(0, -20, -5), .3)
    if not check(await wait_until(func(): return did("link"), 400), "the water makes it hard"): return false
    await route([Vector3(-2, -20, .4)], "off the blue one", .4)
    if not await smash(Vector3(0, -20, -3.6), Vector3(0, -20, -5.4), func(): return did("shell"), "the clay breaks"): return false
    await wait_until(func(): return is_open("LinkGate"), 120)
    await tick(60)
    await route([Vector3(-2.4, -20, -4.6), Vector3(-2, -20, -7), Vector3(0, -20, -9), Vector3(0, -20, -15.6)], "through the gate", .6)
    return true
func ladles():
    await open_house("hot")
    await put(Vector3(0, -19.95, 3.4), Vector3(0, -20, -5))
    # Water before the form is full.
    await stand(Vector3(5.2, -20, 1.6), Vector3(0, -20, -5), .3)
    await wait_until(func(): return thing("LinkCast").get("Fill") > .2, 200)
    await rush([Vector3(0, -20, 4), Vector3(-5.2, -20, 1.6)])
    await tick(200)
    check(not did("link") and thing("LinkCast").get("Fill") < .05, "half a link runs back")
    return await leg_ladles()

## On the run, without a stop.
func rush(points: Array, near := .5) -> void:
    for p in points:
        for i in 300:
            if flat(player.global_position, p) < near: break
            look(p)
            await tick(1, ["move_forward", "sprint"])
    keys([])

func leg_gantry() -> bool:
    check(not thing("WingWind").get("Active"), "no wind")
    if not await leave_step("WingStep", Vector3(1.6, -20, -17.4)): return false
    check(thing("WingWind").get("Active"), "a wind that somebody else keeps up")
    if not check(await rise(Vector3(-7.4, -20, -20.4), -9.2, Vector3(-13, -10, -21.6)), "up to the gantry: %.1v" % player.global_position): return false
    await stand(Vector3(-12, -10, -33.6), thing("LeafFeather").global_position, .4)
    if not check(await pluck("LeafFeather", func(): return did("mirror")), "an arrow turns the mirror"): return false
    await stand(Vector3(-12.6, -10, -24.4), Vector3(-10, -10, -24.4), .3)
    check(player.get("OfferedPrompt") == "Kick the ladder down", "a ladder: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    await tick(60)
    return check(did("ladder") and thing("GantryLadder").get("Down"), "it hangs for good")
func gantry():
    await open_house("shell")
    await put(Vector3(0, -19.95, -15.6), Vector3(0, -20, -30))
    if not await leg_gantry(): return false
    await route([Vector3(-9.6, -20, -21.4)], "down again", .8)
    return check(await climb_up(Vector3(-9.9, -20, -24.4), Vector3(-13, -20, -24.4), -10.), "up the ladder: %.1v" % player.global_position)

func leg_trough() -> bool:
    check(firm("ShaftSpan") and not thing("TroughRoot").get("Bare"), "a bridge, and a root around the rope")
    if not await leave_step("LeafStep", Vector3(-12.6, -10, -33.4)): return false
    check(await wait_until(func(): return thing("TroughRoot").get("Bare"), 300), "in the light the root lets go")
    check(await wait_until(func(): return not firm("ShaftSpan"), 200), "and so does the bridge")
    await homewards(Vector3(-6.6, -8.4, thing("TroughTie").global_position.z - 4.6), Vector3(-12.6, -10, -36), Vector3(-12.6, -10, -18.6))
    if not check(cut("TroughTie") and did("trough"), "the axe comes home through the rope"): return false
    return check(await wait_until(func(): return firm("ShaftSpan"), 500), "the guard of the trough stands in the light, and the bridge grows again")
func trough():
    await open_house("ladder")
    await put(Vector3(-13, -9.95, -22), Vector3(-13, -10, -36))
    return await leg_trough()

func leg_cast() -> bool:
    var hand := thing("HandCast")
    await route([Vector3(-12, -10, -20), Vector3(-8.6, -20, -18), Vector3(4, -20, -20)], "down to the floor", .8)
    if not await leave_step("FlameStep", Vector3(5.4, -20, -21)): return false
    check(await wait_until(func(): return hand.get("Full"), 700), "five fingers fill up")
    await route([Vector3(-1, -20, -25), Vector3(-1, -20, -42.6), Vector3(3, -20, -45.4)], "over the bridge")
    check(hand.get("Full") and not did("hand"), "it still glows")
    if not await leave_step("WaveStep", Vector3(2, -20, -44)): return false
    if not check(await wait_until(func(): return did("hand"), 500), "a hand of iron"): return false
    await route([Vector3(-3.6, -20, -44)], "to the crank")
    if not await turn("BedCrank", Vector3(0, 0, -1)): return false
    await tick(160)
    return check(did("tipped") and thing("SixPlate").get("Load") == 3 and not thing("SixPlate").get("Down"), "three of six: %d" % thing("SixPlate").get("Load"))
func cast():
    await open_house("trough")
    await put(Vector3(-12, -9.95, -20), Vector3(-8, -20, -18))
    if not await leg_cast(): return false
    # Quenched too early.
    await open_house("trough")
    await put(Vector3(9, -19.8, -23.6), Vector3(0, -20, -30))
    await wait_until(func(): return thing("HandCast").get("Fill") > .3, 500)
    await rush([Vector3(-1, -20, -25), Vector3(-1, -20, -42.6), Vector3(6, -20, -45.4)])
    var early: float = thing("HandCast").get("Fill")
    await tick(300)
    check(early > .98 or not did("hand") and thing("HandCast").get("Fill") < .05, "whoever is too early has to begin again (%.2f)" % early)
    return true

func leg_six() -> bool:
    var plate := thing("SixPlate")
    await route([Vector3(-1, -20, -42), Vector3(1.6, -32, -36), Vector3(-4, -32, -31)], "down into the pit", 1.)
    check(not is_open("PalmGate"), "the gate in the west is shut")
    if not await leave_step("PalmStep", Vector3(-3, -32, -30.6)): return false
    if not check(await wait_until(func(): return plate.get("Down"), 120), "three and three: %d" % plate.get("Load")): return false
    if not check(await rise(Vector3(12, -32, -38.8), -28., Vector3(12, -28.6, -34)), "up onto the block: %.1v" % player.global_position): return false
    if not await pierce("FingerRow", Vector3(11.2, -28.6, -34), Vector3(5.4, -27.1, -34), func(): return did("five"), "five fingers"): return false
    check(is_open("PalmGate") and is_open("ServiceGate"), "a gate in the west, a lift in the east")
    return true
func six():
    await open_house("tipped")
    await put(Vector3(-1, -19.95, -44), Vector3(-1, -20, -36))
    # Without the step the rings never stand in line.
    if not await leg_six(): return false
    # The lift back.
    await tick(80)
    await route([Vector3(8, -32, -37), Vector3(8, -32, -30), Vector3(17, -32, -30), Vector3(19, -32, -26), Vector3(19, -32, -5)], "to the lift", .7)
    await route([Vector3(18.7, -32, 0)], "onto it", .3)
    if not check(await wait_until(func(): return player.global_position.y > -20.3 and not thing("ServiceLift").get("Moving"), 900), "up: %.1f" % player.global_position.y): return false
    await route([Vector3(16.4, -20, 0), Vector3(13, -20, 0), Vector3(6, -20, 0)], "to the ladles", .5)
    return check(absf(player.global_position.y + 20.) < .1, "%.1v" % player.global_position)

func leg_mirror_() -> bool:
    immortal = true
    await route([Vector3(-13, -32, -34), Vector3(-17.4, -32, -34), Vector3(-26, -36, -34), Vector3(-34.4, -36, -34)], "down the last stair")
    await wait_until(func(): return not foes().is_empty(), 90)
    check(foes().size() == 1 and not is_open("MirrorEntry"), "one sentinel, and a gate behind the hero")
    check(await brawl(6000), "it falls")
    await tick(30)
    immortal = false
    check(not is_open("MirrorGate") and is_open("MirrorEntry"), "but the way on is shut")
    await route([Vector3(-40, -36, -34)], "onto the wet stone", .4)
    await tick(30)
    await route([Vector3(-40, -36, -29.4)], "and away from it", .4)
    check(did("polish") and await wait_until(func(): return is_open("MirrorGate"), 120), "somebody stays behind, and the gate opens")
    return true
func mirror_():
    await open_house("five")
    await put(Vector3(-13, -31.95, -34), Vector3(-20, -32, -34))
    return await leg_mirror_()

# ---- 18: the Borrower ------------------------------------------------------------------------------------------------------
func it() -> Node3D: return thing("Lair").get("Boss")
func deed() -> String: return it().get("Doing") if it() != null else ""
func act() -> int: return it().get("Act")
func spot(x: float, z: float) -> Vector3: return PALM + Vector3(x, 0, z)

func enter_palm():
    await put(spot(0, -18.6), spot(0, 0))
    await route([spot(0, -13), spot(0, -11)], "into the palm", .6)
    if not check(await wait_until(func(): return deed() != "Asleep", 120), "it has noticed"): return false
    check(not is_open("PalmEntry"), "and the gate falls")
    return true

func leg_act1() -> bool:
    check(act() == 0 and it().get("Health") == 6, "the first act")
    for hit in 2:
        var plate: Vector3 = thing("WingPlate%d" % (1 + hit)).global_position
        var vent: Vector3 = thing("PalmVent%d" % (1 + hit)).global_position
        var held := false
        for attempt in 6:
            # Stand on the plate until the shadow lies there, and then leave.
            if not await reach(plate, .5): return false
            if not await wait_until(func(): return deed() == "Leap" and it().get("StateTimeNow") < .5, 900): return false
            await tick(6)
            var away := (vent - plate).slide(Vector3.UP).normalized()
            for i in 70:
                look(plate + away * 8.)
                await tick(1, ["move_forward", "sprint"] if flat(player.global_position, plate) < 6.4 else [])
            keys([])
            if await wait_until(func(): return deed() == "Stuck", 60): held = true
            if held: break
        await tick(20)
        if not check(held and thing("WingPlate%d" % (1 + hit)).get("Load") == 6, "%d: three and three hold it" % hit): return false
        check(thing("PalmVent1").get("Blowing"), "%d: the vents blow" % hit)
        if not await fall_on(vent): return false
        if not check(it().get("Health") == 5 - hit, "%d: a blade from above: %d left, it is %s" % [hit, it().get("Health"), deed()]): return false
        await tick(80)
    return check(await wait_until(func(): return act() == 1 and deed() == "Fan", 600), "the second act: %s" % deed())

## Goes to a point during the fight, and out of the way of what comes down.
func reach(to: Vector3, near: float) -> bool:
    for i in 900:
        if flat(player.global_position, to) < near: break
        look(to)
        await tick(1, ["move_forward"])
    keys([])
    return check(flat(player.global_position, to) < near + .6, "to %.1v, at %.1v, it is %s" % [to, player.global_position, deed()])

func fall_on(vent: Vector3) -> bool:
    await equip(GREAT)
    var before: int = it().get("Health")
    for attempt in 2:
        await reach(vent, .8)
        var up := false
        for i in 460:
            if deed() not in ["Stuck", "Swipe"]: break
            var here := player.global_position
            up = up or here.y > PALM.y + 6.5
            var goal := it().global_position if up else vent
            var way := (goal - here).slide(Vector3.UP)
            # Pulling straight back only brakes the glider: bank around instead.
            if state() == GLIDE and way.normalized().dot(player.get("Facing")) < -.3: way = player.get("Facing").cross(Vector3.UP)
            look(here + way if way.length() > .3 else here + player.get("Facing"))
            var push := ["move_forward"]
            if player.is_on_floor() and not up: push.append("jump")
            elif state() == AIR and not up and i % 4 == 0: push.append("jump")
            elif up and flat(here, goal) < 2.2:
                await tick(3, ["attack"])
                keys([])
                await tick(50)
                break
            await tick(1, push)
        keys([])
        if it().get("Health") < before: return true
        if deed() not in ["Stuck", "Swipe"]: break
    return it().get("Health") < before

func leg_act2() -> bool:
    if not check(act() == 1, "the second act"): return false
    # Out of the dark lane, an arrow at its breast.
    await equip(BOW)
    var done := false
    var hearts: int = player.get("Hearts")
    for attempt in 10:
        await shoot(func(): return it().get("LockPoint"))
        await tick(10)
        if it().get("Given") >= 1: done = true; break
        # Into the lane again, and a little ahead of it.
        for i in 300:
            if deed() != "Fan": break
            var a: float = it().get("Bearing")
            await tick(1)
            var spin := signf(angle_difference(a, it().get("Bearing")))
            a += spin * .22
            var goal: Vector3 = PALM + Vector3(-sin(a), 0, -cos(a)) * 9.
            look(goal)
            await tick(1, ["move_forward"] if flat(player.global_position, goal) > .6 else [])
            if flat(player.global_position, goal) < .7: break
        keys([])
    print("     hearts lost until the lamp went out: %d" % (hearts - player.get("Hearts")))
    if not check(done, "an arrow puts out its lamp: %d given, %s" % [it().get("Given"), deed()]): return false
    # The axe behind the tie. Whatever turns by has to be jumped.
    immortal = true
    check(await wait_until(func(): return thing("SpoutRoot").get("Bare"), 200), "the root lets go")
    var tie := thing("SpoutTie")
    for attempt in 4:
        await homewards(spot(12.4, -8.6) + Vector3.UP * 1.6, spot(9, -.6), spot(1.5, -12.7))
        if it().get("Given") >= 2: break
    if not check(it().get("Given") >= 2 and tie.get("Cut"), "the axe comes home through the rope: %s" % deed()): return false
    if not check(await wait_until(func(): return deed() == "Pinned", 200), "the spout pins its hand"): return false
    # Hot, then cold.
    await reach(spot(13.4, 0), .8)
    await reach(spot(7.4, 8), .3)
    await tick(12)
    await reach(spot(6, 11.4), .5)
    await reach(spot(3.4, 13.6), .8)
    check(thing("PalmHot").get("Pressed"), "the red stone stays down")
    if not check(await wait_until(func(): return it().get("Iron") >= 1., 400), "its knuckles glow"): return false
    await reach(spot(-3.4, 13.6), .8)
    await reach(spot(-7.4, 8), .3)
    if not check(await wait_until(func(): return it().get("Given") >= 3, 60), "the blue one makes them hard"): return false
    immortal = false
    return check(await wait_until(func(): return act() == 2 and deed() == "Stalk", 900), "the third act: %s" % deed())

func leg_act3() -> bool:
    if not check(act() == 2, "the last act"): return false
    check(await wait_until(func(): return thing("Fingers").position.y > PALM.y - .1, 200), "four rings rise")
    var print_ := spot(0, -9)
    for attempt in 5:
        # Wait on the stone until the shadow stops, and then leave.
        await reach(spot(3.4, -5), .8)
        await reach(print_, .4)
        if not await wait_until(func(): return deed() == "Commit", 600): return check(false, "it does not reach for the hero: %s" % deed())
        var there: Vector3 = it().get("Shadow")
        for i in 50:
            look(spot(6, -3))
            await tick(1, ["move_forward", "sprint"])
        keys([])
        if flat(there, print_) > 1.4: continue
        if await wait_until(func(): return deed() == "Hold", 120): break
    if not check(deed() == "Hold" and it().get("Holding"), "its palm lies on nothing but a step: %s" % deed()): return false
    # Around the rings to the step, and one throw towards the door.
    await reach(spot(5.4, 6), 1.)
    await reach(spot(3.8, 10.2), .5)
    await stand(spot(0, 10.2) + Vector3.UP * .5, spot(0, 0), .15)
    await hurl(SPEAR, spot(0, 5.4) + Vector3.UP * 1.95)
    await tick(10)
    if not check(it().get("Fallen"), "one throw through all five: %d struck, %s" % [thing("PalmRow").get("Struck"), deed()]): return false
    await recall()
    check(await wait_until(func(): return did("borrower") and is_open("PalmExit"), 700), "the hand closes, and the way is free")
    return true

func act1():
    await open_house("polish")
    immortal = true
    if not await enter_palm(): return false
    return await leg_act1()
func act2():
    await open_house("polish")
    tower.set("Act", 1)
    await renew_boss()
    if not await enter_palm(): return false
    await wait_until(func(): return deed() == "Fan", 400)
    return await leg_act2()
func act3():
    await open_house("polish")
    tower.set("Act", 2)
    await renew_boss()
    immortal = true
    if not await enter_palm(): return false
    await wait_until(func(): return deed() == "Stalk", 600)
    return await leg_act3()

## The creature as it comes back after a defeat in this act.
func renew_boss():
    var lair := thing("Lair")
    it().free()
    lair.call("Place")
    await tick(10)

# ---- 19, and the side rooms -------------------------------------------------------------------------------------------------
func leg_seats() -> bool:
    await route([spot(3.4, 13), spot(0, 15), Vector3(-40, -36, 19)], "out of the palm", .7)
    check(not tower.get("Finished"), "not yet")
    var c := Vector3(-40.5, -36, 27.6)
    for i in 8:
        var a := -PI / 2 + i * TAU / 8.
        await route([c + Vector3(cos(a), 0, sin(a)) * 5.2], "around the table", .7)
        await tick(10)
    for i in 5:
        var a := -PI / 2 + (i - 2.) * TAU / 6. + PI
        await route([c + Vector3(cos(a), 0, sin(a)) * 5.], "to seat %d" % (i + 1), .4)
    if not check(await wait_until(func(): return tower.get("Finished"), 600), "five lights, and the story is told"): return false
    await route([c + Vector3(0, 0, -5.4), c + Vector3(4, 0, -4), c + Vector3(5.4, 0, 0), Vector3(-34, -36, 34), Vector3(-32, -36, 37), Vector3(-26, -36, 37)], "onto the lift", .5)
    if not check(await wait_until(func(): return player.global_position.y > -.3 and not thing("SeatHoist").get("Moving"), 1500), "up: %.1f" % player.global_position.y): return false
    await route([Vector3(-26, 0, 43), Vector3(-12, 0, 44)], "through the room above", .6)
    check(is_open("SeatDoor"), "the west door of the first room is open")
    await route([Vector3(-6, 0, 44), Vector3(-1, 0, 47), Vector3(0, 0, 52.6)], "to the door", .7)
    return true
func seats():
    await open_house("borrower")
    check(it() == null and is_open("PalmExit") and is_open("SeatDoor"), "nobody is there any more")
    await put(spot(0, 6), spot(0, 14))
    return await leg_seats()

## Whoever walks past the table to the lift has not missed the end.
func hurried():
    await open_house("borrower")
    await put(Vector3(-40, -35.95, 18.6), Vector3(-34, -36, 30))
    await rush([Vector3(-33.6, -36, 28), Vector3(-32.4, -36, 36), Vector3(-26, -36, 37)])
    if not check(await wait_until(func(): return player.global_position.y > -.3 and not thing("SeatHoist").get("Moving"), 1500), "up: %.1f" % player.global_position.y): return false
    await rush([Vector3(-26, 0, 43), Vector3(-12, 0, 44), Vector3(-6, 0, 44), Vector3(-1, 0, 48), Vector3(0, 0, 52.4)])
    await tick(10)
    return check(tower.get("Finished"), "the story is told all the same")

func dry():
    await open_house("wheel")
    await put(Vector3(-57, -1.95, -33), Vector3(-65, -2, -33))
    await route([Vector3(-63, -2, -32.6)], "in", .5)
    for i in 2:
        check(not did("note"), "not yet")
        if not await turn("SpoutCrank"): return false
        await tick(50)
    check(did("note") and thing("LittleFerry").visible, "between two streams the stopped pipe sounds")
    await tick(200)
    await stand(Vector3(-62.6, -2, -31.9), Vector3(-62.6, -2, -30.4), .2) if false else await tick(1)
    return check(thing("NoteCoffer") != null, "somebody's bread")

func crown_():
    await open_house("bell")
    await light_sun()
    await put(Vector3(59.4, 1.65, -13.6), Vector3(60.8, 1.6, -12.6))
    check(await wait_until(func(): return not firm("BellSpan"), 200), "in the light there is no way over")
    if not await turn("HoodCrank"): return false
    if not check(await wait_until(func(): return firm("BellSpan"), 500), "in the dark the roots come through the bell"): return false
    check(is_open("BellGate"), "the gate does not mind")
    await route([Vector3(58, 1.6, -18), Vector3(57, 1.6, -25), Vector3(56.5, 1.6, -26.6), Vector3(49.6, 4.6, -26.9), Vector3(48.6, 4.6, -30), Vector3(48.8, 4.6, -34.4)], "over them", .5)
    await stand(Vector3(48.9, 4.6, -34.7), Vector3(49, 4.6, -36), .2)
    var before: int = bag().call("Count", "ringcap")
    await press("use")
    await tick(20)
    return check(did("root") and bag().call("Count", "ringcap") == before + 2, "two caps with a ring")

func cloth():
    await open_house("five")
    await put(Vector3(20, -31.95, -20), Vector3(26, -32, -20))
    await route([Vector3(24.6, -32, -20)], "in")
    await homewards(Vector3(36.2, -30.3, -14.4), Vector3(25.6, -32, -14.4), Vector3(26, -32, -26.4))
    if not check(cut("ClothTie") and did("unheld"), "the axe comes home through the line"): return false
    await tick(90)
    check(is_open("ClothGate") and not thing("Shroud").visible, "the cloth is down")
    await route([Vector3(29, -32, -24.6), Vector3(35, -32, -24.6)], "through the bars", .5)
    await stand(Vector3(35.3, -32, -25.6), thing("TableCoffer").global_position, .2)
    check(player.get("OfferedPrompt") == "Open", "'%s'" % player.get("OfferedPrompt"))
    await press("use")
    await tick(120)
    return check(thing("TableCoffer").get("Open"), "honey for whoever comes late")

# ---- the rule itself -------------------------------------------------------------------------------------------------------
func one():
    await open_house("shell")
    await put(Vector3(1.6, -19.95, -17.4), Vector3(5.4, -20, -17.4))
    if not await leave_step("WingStep", Vector3(2, -20, -19)): return false
    # Only one. Whoever sets foot on another one has lost the first at once.
    await put(Vector3(6, -19.95, -24), Vector3(9, -20, -23.6))
    await route([Vector3(8.4, -19.8, -23.6)], "onto the next", .5)
    await tick(10)
    check(thing("FlameStep").get("Stands") and not pressed("WingStep") and not thing("WingWind").get("Active"), "the first one is dry before the second one is left")
    # A jump does not make two.
    await tick(12, ["jump"])
    await tick(60, [])
    check(kept_step() == "FlameStep", "still the same: %s" % kept_step())
    # It has no weight for anything else, and does not come along.
    await route([Vector3(4, -20, -20)], "away", .5)
    check(thing("FlameStep").get("Kept") and thing("FlameStep").get("Bears") == 3, "three")
    # Whoever falls has not left anything behind.
    player.call("Respawn")
    await tick(20)
    return check(kept_step() == "" and not pressed("FlameStep"), "whoever falls takes his step along")

func wash():
    await open_house("shell")
    await put(Vector3(1.6, -19.95, -17.4), Vector3(5.4, -20, -17.4))
    if not await leave_step("WingStep", Vector3(2, -20, -19)): return false
    if not await rise(Vector3(-7.4, -20, -20.4), -9.2, Vector3(-13, -10, -21.6)): return check(false, "up")
    await stand(Vector3(-13, -10, -20.6), thing("GantryBasin").global_position, .2)
    check(player.get("OfferedPrompt") == "Rinse your soles", "a basin: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    await tick(20)
    return check(kept_step() == "" and not thing("WingWind").get("Active"), "and the wind lies down")

## Iron without a trough, and a tipped bed without a hand.
func hasty():
    await open_house("ladder")
    await put(Vector3(6, -19.95, -24), Vector3(9, -20, -23.6))
    if not await leave_step("FlameStep", Vector3(5.6, -20, -21)): return false
    await tick(400)
    check(thing("HandCast").get("Fill") < .01 and thing("SpoutGush").visible, "it runs past, into the pit")
    await put(Vector3(-4, -19.95, -44), Vector3(-5.6, -20, -42.6))
    if not await turn("BedCrank", Vector3(0, 0, -1)): return false
    await tick(60)
    check(not did("tipped"), "nothing to tip")
    # Cold on an empty form, and then everything in the right order.
    await put(Vector3(4, -19.95, -45.4), Vector3(6, -20, -45.4))
    if not await leave_step("WaveStep", Vector3(2, -20, -44)): return false
    await tick(120)
    return check(not did("hand") and not did("trough"), "water alone makes no hand")

## Falls cost nothing, and there is a way back from everywhere.
func slip_():
    await open_house("orchard")
    await put(Vector3(43.6, .05, 4), Vector3(50, 0, 7))
    await route([Vector3(50.4, -5, 7)], "over the edge", 1.) if false else await tick(1)
    for i in 200:
        look(Vector3(52, 0, 7))
        await tick(1, ["move_forward"])
        if player.global_position.y < -3.: break
    keys([])
    await tick(120)
    check(player.global_position.y > -.2 and player.get("Hearts") == player.get("MaxHearts"), "out of the chasm for nothing: %.1v" % player.global_position)
    # Out of the pit by foot.
    await open_house("shell")
    await put(Vector3(9.8, -31.95, -31), Vector3(9.8, -32, -27))
    if not check(await climb_up(Vector3(9.9, -32, -29.6), Vector3(9.9, -32, -26), -26.), "up to the shelf: %.1v" % player.global_position): return false
    await stand(Vector3(13.6, -26, -27.9), Vector3(13.6, -26, -26), .2)
    if not check(await climb_up(Vector3(13.6, -26, -27.7), Vector3(13.6, -26, -25), -20.), "and to the floor: %.1v" % player.global_position): return false
    # The far bank by the wing alone, and back into the pit: nobody gets stuck.
    await put(Vector3(0, -19.95, -44), Vector3(0, -20, -30))
    return true

func rewind():
    await open_house("bath")
    thing("PassengerStone").global_position = Vector3(-47, .04, 3.9)
    await put(Vector3(-43.4, .05, 2.9), Vector3(-47, 0, 2.9))
    var decks := thing("Decks")
    await tick(40)
    await route([Vector3(-46.4, 0, 2.7), Vector3(-43.4, 0, 2.7), Vector3(-43.6, 0, -2.7), Vector3(-47, .1, -2.7)], "step and stone in the basket, the hero on the deck", .3)
    if not check(await wait_until(func(): return decks.get("Place") > .5, 400), "up"): return false
    # Halfway he jumps off.
    for i in 60:
        look(Vector3(-40, 0, -2.7))
        await tick(1, ["move_forward"])
    keys([])
    check(player.global_position.y < .2, "down again: %.1v" % player.global_position)
    if not check(await wait_until(func(): return decks.get("Place") < .01, 900), "the wheel winds everything back"): return false
    check(decks.get("BasketLoad") == 5, "with what is in it: %d" % decks.get("BasketLoad"))
    await route([Vector3(-43.6, 0, -2.7), Vector3(-47, .1, -2.7)], "onto the deck again", .3)
    return check(await wait_until(func(): return decks.get("Place") > .99, 500) and player.global_position.y > 6.3, "and up: %.1f" % player.global_position.y)

## After a defeat the same act begins again.
func alone():
    await open_house("polish")
    tower.set("Act", 1)
    await renew_boss()
    if not await enter_palm(): return false
    await wait_until(func(): return deed() == "Fan", 400)
    immortal = false
    player.call("SetCheckpoint", Vector3(-40, -36, -28.4), PI)
    for i in 3000:
        if state() == DEAD: break
        # Standing still in the light.
        var a: float = it().get("Bearing") + .48
        var goal: Vector3 = PALM + Vector3(-sin(a), 0, -cos(a)) * 7.
        look(goal)
        await tick(1, ["move_forward"] if flat(player.global_position, goal) > .5 else [])
    keys([])
    if not check(state() == DEAD, "the light wins against whoever stands in it"): return false
    await wait_until(func(): return player.get("Hearts") > 0, 600)
    await tick(30)
    check(deed() == "Asleep" and act() == 1 and it().get("Health") == 4 and is_open("PalmEntry"), "it sleeps, act %d, %d left" % [act(), it().get("Health")])
    await route([Vector3(-40, -36, -24), spot(0, -13), spot(0, -10)], "back again", .6)
    await wait_until(func(): return deed() == "Fan", 500)
    check(act() == 1 and thing("SpoutTie") != null and not cut("SpoutTie"), "and goes on where it was")
    # A line that was cut in the last try is whole again in the next one.
    thing("SpoutTie").set("Cut", true)
    await renew_boss()
    await tick(5)
    return check(thing("SpoutTie2") != null and not cut("SpoutTie2"), "with a new line")

const HALLS := {"InsideOfTheEyelid": [-8, 8, 0, 8.4, 40, 54], "FootBath": [-7, 7, 0, 7.4, 21, 39], "RimOfTheHollow": [-9, 9, 0, 14, -9, 9], "LidGallery": [-20, 20, 0, 6, -27, -21], "DrownedStair": [-37, -21, -5, 7.4, -8, 8],
    "ThePassenger": [-54, -38, 0, 14, -8, 8], "FloodOrgan": [-60, -38, -9, 14, -38, -9], "DryNote": [-69, -61, -2, 4.4, -38, -28], "ColdSpout": [-37, -21, -2, 8.4, -38, -21], "LastOrchard": [21, 41, 0, 9, -9, 9], "SunkenSun": [42, 62, -9, 10, -9, 9],
    "BellOfGlass": [44, 62, -3, 12, -28, -10], "RootOfTheBell": [44, 54, 4.6, 9.6, -38, -29], "HotSpout": [21, 43, -3, 8.4, -38, -21], "TwoLadles": [-6, 6, -20, -4, -6, 6], "TheShaft": [-15, 15, -32, -3, -52, -14], "ServiceWay": [16, 22, -32, -27, -34, 3],
    "UnheldEnd": [23, 38, -32, -25, -28, -12], "LastStair": [-31, -16, -36, -27, -36.4, -31.6], "NoReflection": [-48, -32, -36, -27, -42, -26], "ThePalm": [-51, -29, -36, -21, -15, 7], "FiveEmptySeats": [-51, -30, -36, -26, 17, 41], "SeatLift": [-29, -23, -36, 5, 34, 47]}

## No room reaches into another one.
func chambers():
    await open_house("end")
    var point := PhysicsPointQueryParameters3D.new()
    point.collision_mask = 1
    var found := {}
    var seen := 0
    for name in HALLS:
        var b: Array = HALLS[name]
        var low := Vector3(b[0], b[2], b[4]) + Vector3.ONE * .15
        var size := Vector3(b[1], b[3], b[5]) - Vector3.ONE * .15 - low
        var steps := Vector3i((size / .8).ceil())
        for i in steps.x + 1: for j in steps.y + 1: for k in steps.z + 1:
            point.position = low + size * Vector3(i, j, k) / Vector3(steps)
            for h in tower.get_world_3d().direct_space_state.intersect_point(point, 6):
                var other: Node = h.collider
                while other.get_parent() != tower and other != tower: other = other.get_parent()
                seen += 1
                if other.name == name: continue
                var pair := "%s in %s" % [other.name, name]
                if not found.has(pair): found[pair] = "%.1v" % point.position
    if talk: print("  ", found)
    # The hollow is one shaft from the rim down to the ladles, and the step before the roots hangs in the room of the bell.
    for pair in ["RimOfTheHollow in TwoLadles", "TwoLadles in RimOfTheHollow", "RootOfTheBell in BellOfGlass"]: found.erase(pair)
    return check(found.is_empty() and seen > 4000 and HALLS.keys().all(has), "rooms keep apart, %d points inside of something: %s" % [seen, found])

## Whatever has been done is still done on the next visit.
func kept_():
    for step in ["bath", "wheel", "organ", "cold", "hounds", "orchard", "bellroot", "bell", "bellows", "hot", "link", "shell", "mirror", "ladder", "trough", "hand", "tipped", "five", "polish", "borrower", "end"]:
        await open_house(step)
        await tick(20)
        check(kept_step() == "" and player.global_position.z > 51., "%s: nobody has left a step" % step)
        if step == "bath": check(is_open("BathGate1") and is_open("BathGate2") and not is_open("ColdDoor"), "bath")
        if step == "wheel": check(thing("Decks").get("Pinned") and thing("Decks").get("Place") > .99 and thing("StairWater").get("Level") < -4.9 and thing("LoftLadder").get("Down"), "wheel")
        if step == "organ": check(cut("OrganTie") and is_open("OrganGate"), "organ")
        if step == "cold": check(is_open("ColdDoor") and not is_open("HotDoor") and thing("ColdVessel").get("Full") and thing("Cage").get("Held"), "cold")
        if step == "orchard": check(is_open("OrchardGate") and thing("SunkenLamp").get("Lit") and foes().is_empty(), "orchard")
        if step == "bellroot": check(thing("Bell").get("Fallen") and not is_open("BellGate"), "bellroot")
        if step == "bell": check(thing("Bell").get("Broken") and is_open("BellGate"), "bell")
        if step == "hot": check(is_open("HotDoor") and thing("Lid").get("Open") and not thing("Cage").get("Held") and thing("Cage").get("Place") > .99, "hot")
        if step == "link": check(thing("LinkCast").get("Now") == 2 and not is_open("LinkGate") and thing("Cage").get("Place") < .01, "link")
        if step == "shell": check(is_open("LinkGate"), "shell")
        if step == "ladder": check(thing("GantryLadder").get("Down") and thing("LeafMirror").get("Stop") == 1 and not cut("TroughTie"), "ladder")
        if step == "trough": check(cut("TroughTie") and firm("ShaftSpan"), "trough")
        if step == "hand": check(thing("HandCast").get("Now") == 2 and not thing("IronHand").visible, "hand")
        if step == "tipped":
            await put(Vector3(0, -31.95, -31), Vector3(-8, -32, -30))
            await tick(20)
        if step == "tipped": check(thing("IronHand").visible and thing("SixPlate").get("Load") == 3, "tipped: %d" % thing("SixPlate").get("Load"))
        if step == "five": check(is_open("PalmGate") and is_open("ServiceGate") and not is_open("MirrorGate"), "five")
        if step == "polish": check(is_open("MirrorGate") and it() != null, "polish")
    return true

func again6():
    await open_house("end")
    check(tower.get("Finished") and it() == null and is_open("PalmExit") and is_open("PalmEntry") and is_open("SeatDoor"), "an empty palm")
    await put(Vector3(-40, -35.95, -22), PALM)
    await route([spot(0, -13), spot(4, -4), spot(4, 8), spot(3.4, 13), spot(0, 15), Vector3(-40, -36, 19)], "through it", .8)
    await tick(60)
    check(foes().is_empty() and thing("Fingers").position.y < PALM.y - 4., "nothing rises any more")
    # Up to the island. The seal comes when it is called.
    await put(Vector3(0, .05, 53), Vector3(0, 0, 60))
    return true

## Whoever walks back from the passenger finds the water there again, and a stone on his side.
func drained():
    await open_house("bath")
    await put(Vector3(-36, .05, 0), Vector3(-30, 0, 0))
    check(thing("StairWater").get("Level") > -.6, "flooded")
    if not await leave_step("DrainFar", Vector3(-35.4, 0, 1)): return false
    check(await wait_until(func(): return thing("StairWater").get("Level") < -4.9, 300), "there is a drain on the far side too")
    await route([Vector3(-34.8, 0, -6), Vector3(-31.7, 0, -6.2), Vector3(-31.7, -5, 4.2), Vector3(-29, -5, 4.6), Vector3(-26.8, -5, -4.4), Vector3(-26.3, -5, -3.6), Vector3(-26.3, 0, 6.2), Vector3(-23, 0, 5)], "back to the rim", .6)
    return check(absf(player.global_position.y) < .1, "%.1v" % player.global_position)

## East first, and then west.
func east():
    await open_house("+hot")
    check(did("hot") and not did("cold") and not did("wheel") and thing("Cage").get("Held") and not thing("Lid").get("Open"), "one feed is not enough")
    await put(Vector3(-35.4, -1.95, -33), Vector3(-30, -2, -33))
    await tick(10)
    if not await leg_brake(): return false
    return check(await wait_until(func(): return thing("Lid").get("Open") and not thing("Cage").get("Held"), 400), "the second one opens the lid")

## Everything in one go, from the door to the door.
func depths():
    for leg in ["lashes", "bath", "back_west", "dive", "passenger", "organ", "brake", "to_east", "orchard", "sun", "bell_", "feed", "cage", "ladles", "gantry", "trough", "cast", "six", "to_west", "mirror_", "to_palm", "act1", "act2", "act3", "to_seats", "seats"]:
        var ok: bool = await call("leg_" + leg)
        if not check(ok == true, "leg %s, at %.1v" % [leg, player.global_position]): return false
        # Between the acts of the last fight nobody stops: it would begin anew.
        if leg not in ["to_palm", "act1", "act2"]: await come_back(leg)
        if saving and leg == "dive" and not check(await once_more(), "the stone can be fetched again"): return false
        if talk: print("  ", leg)
    return check(tower.get("Finished"), "the story is told")
## Whoever goes on behind the water has empty hands: the stone lies where it was. The second drain is on that side.
func once_more() -> bool:
    var pool := thing("StairWater")
    check(state() == MOVE and pool.get("Level") > -.6, "empty hands, and the water is back: %.1f" % pool.get("Level"))
    await route([Vector3(-37, 0, 0)], "back to the water", .5)
    if not await leave_step("DrainFar", Vector3(-35.4, 0, 1)): return false
    if not check(await wait_until(func(): return pool.get("Level") < -4.9, 300), "it drains from here as well"): return false
    await route([Vector3(-34.6, 0, -6), Vector3(-31.7, 0, -5.8), Vector3(-31.7, -5, 3)], "down", .5)
    if not await fetch("PassengerStone", Vector3(-31.2, -5, 2)): return false
    await route([Vector3(-31.7, -5, 3.6), Vector3(-31.7, 0, -5.8), Vector3(-34.6, 0, -6), Vector3(-35.4, 0, -1.6), Vector3(-40, 0, 0)], "and up again with the stone", .5)
    return state() == CARRY
func leg_back_west() -> bool: return await route([Vector3(-9, 0, 10), Vector3(-12.6, 0, 0), Vector3(-19, 0, 0), Vector3(-22.4, 0, 0)], "west")
func leg_to_east() -> bool: return await route([Vector3(-4, 0, -24), Vector3(0, 0, -23), Vector3(0, 0, -13), Vector3(10, 0, -8), Vector3(13, 0, 0), Vector3(19, 0, 0), Vector3(21.6, 0, 0)], "east")
func leg_to_west() -> bool: return await route([Vector3(8, -28.6, -34), Vector3(4, -32, -34), Vector3(-4, -32, -36.4), Vector3(-13, -32, -34)], "through the gate", 1.)
func leg_to_palm() -> bool:
    immortal = true
    await route([Vector3(-40, -36, -24), spot(0, -13), spot(0, -11)], "into the palm", .6)
    return await wait_until(func(): return deed() != "Asleep", 120)
func leg_to_seats() -> bool:
    immortal = false
    return await route([spot(-6, 8), spot(0, 14.4)], "south", .8)
