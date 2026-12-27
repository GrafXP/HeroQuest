# Plays the Cliff Monastery with real inputs, on a new journey with sword and shield. After dotnet build:
#   godot --headless --path . --fixed-fps 60 --script tools/test_monastery.gd -- --only=ovens,table
# Scenarios are independent, so run several processes side by side. Without --only all run in turn.
# Every room is a leg that starts at its entrance and is played on foot; "journey" joins all legs.
extends "res://tools/test_belfry.gd"

const HOUSE := "res://scenes/CliffMonastery.tscn"
const ROOMS := ["stair", "feet", "ovens", "table", "proofing", "wash", "linen", "hall", "loft", "straw", "attic", "bells", "bellows", "freight", "tread", "cell", "practice", "bearer", "end",
    "wrong", "pits", "catch_", "climbs", "bears", "bowl", "pillars", "hands", "tricks", "defeat", "again", "owner", "travel", "winds", "resume", "journey"]
const CARRY := 22
const PUSH := 23
const FIND := 18

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
        talk = talk or arg == "--talk"
    for name in ROOMS:
        if only.is_empty() or only.has(name):
            scenario = name
            await open_house("")
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
    print("Monastery %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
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
    tower = load(HOUSE).instantiate()
    tower.call("Prepare", step, full)
    root.add_child(tower)
    current_scene = tower
    bind()
    await tick(30)

func heard() -> String: return root.get_node("Audio/Music").call("Playing") if root.has_node("Audio/Music") else "none"
func thing(name: String) -> Node3D: return tower.find_child(name, true, false)
func did(what: String) -> bool: return tower.call("Knows", what)

func press(action: String):
    for down in [true, false]:
        var e := InputEventAction.new()
        e.action = action
        e.pressed = down
        Input.parse_input_event(e)
        if down: Input.action_press(action)
        else: Input.action_release(action)
        await physics_frame
        await physics_frame

## Goes slowly to a point, and looks at another one in the end.
func stand(at_: Vector3, toward: Vector3, near := .1) -> bool:
    for i in 900:
        var far := flat(player.global_position, at_)
        if far < near: break
        look(at_)
        await tick(1, ["move_forward"] if far > .8 else ["move_forward", "walk"])
    keys([])
    look(toward)
    await tick(4)
    # A tap in that direction turns the hero.
    for i in 30:
        if player.get("Facing").dot((toward - player.global_position).slide(Vector3.UP).normalized()) > .97: break
        await tick(1, ["move_forward", "walk"])
    keys([])
    await tick(8)
    return flat(player.global_position, at_) < near + .35

func fetch(name: String, from := Vector3.INF) -> bool:
    var cargo := thing(name)
    var side := ((player.global_position if from == Vector3.INF else from) - cargo.global_position).slide(Vector3.UP).normalized()
    for attempt in 3:
        await stand(cargo.global_position + side * .85, cargo.global_position)
        if player.get("OfferedPrompt") == "Lift": break
    if not check(player.get("OfferedPrompt") == "Lift", "%s can be lifted: '%s'" % [name, player.get("OfferedPrompt")]): return false
    await press("use")
    await tick(75)
    return check(state() == CARRY and player.get("Burden") == cargo, "%s is over the head" % name)

func lay(from: Vector3, toward: Vector3) -> bool:
    var burden: Node3D = player.get("Burden")
    # The last steps lead straight towards the point.
    await stand(from + (from - toward).slide(Vector3.UP).normalized() * .5, toward, .15)
    await stand(from, toward, .1)
    await press("use")
    await tick(85)
    return check(state() == MOVE and player.get("Burden") == null and burden.get("ModeName") == "Standing", "%s is put down at %.1v, it is %s" % [burden.name, burden.global_position, burden.get("ModeName")])

## Takes hold of a block from this side and moves it so many metres, + pushes and - pulls.
func shove(name: String, side: Vector3, metres: float) -> bool:
    var block := thing(name)
    # Straight up to it, as anybody would.
    await stand(block.global_position + side * 2.3, block.global_position, .2)
    for i in 45:
        look(block.global_position)
        await tick(1, ["move_forward"])
    keys([])
    await tick(4)
    await press("use")
    await tick(14)
    if not check(state() == PUSH, "%s is in the hands, state %d, offered '%s'" % [name, state(), player.get("OfferedPrompt")]): return false
    var from := block.global_position
    for i in 1200:
        if flat(block.global_position, from) >= absf(metres) - .02: break
        look(player.global_position - side * 5)
        await tick(1, ["move_forward"] if metres > 0 else ["move_back"])
    keys([])
    await tick(10)
    await press("use")
    await tick(20)
    return check(absf(flat(block.global_position, from) - absf(metres)) < .25, "%s has moved %.1f of %.1f m" % [name, flat(block.global_position, from), metres])

## Up a strip of rock or a net, straight ahead.
func climb_up(foot: Vector3, wall: Vector3, top: float) -> bool:
    await stand(foot, wall, .15)
    for i in 1400:
        look(wall)
        if player.is_on_floor() and player.global_position.y > top - .15 and state() == MOVE: break
        await tick(1, ["move_forward"])
    keys([])
    await tick(10)
    return player.global_position.y > top - .15

# ---- the legs, from the door to the last table --------------------------------------------------------------
func leg_stair() -> bool:
    var stair := thing("HangingStair")
    check(stair.get("Place") == 1. and not stair.get("Down"), "the stair hangs in the air")
    # Standing on the plate brings it down, leaving it sends it up.
    await stand(Vector3(45.6, 12, -2.1), Vector3(40, 12, -2.1))
    check(await wait_until(func(): return stair.get("Place") == 0., 200), "the weight of the hero brings the stair down")
    await stand(Vector3(48.5, 12, -.5), Vector3(47.4, 12, 2.7))
    check(await wait_until(func(): return stair.get("Place") == 1., 200), "without him it goes up again")
    if not await fetch("StairStone"): return false
    await lay(Vector3(47, 12, -1.6), Vector3(45.7, 12, -2.1))
    check(await wait_until(func(): return stair.get("Place") == 0., 240), "a stone holds it down as well")
    await route([Vector3(44.4, 12, .8), Vector3(43.2, 12, 0), Vector3(34.4, 8, 0), Vector3(30, 8, 0)], "down the stair")
    check(absf(player.global_position.y - 8.) < .15 and did("stair"), "at the lower end, %.2f" % player.global_position.y)
    return true
func stair():
    await tick(200)
    check(heard().contains("monastery"), "the house has music: %s" % heard())
    await put(Vector3(49.6, 12.05, 0), Vector3(40, 12, 0))
    return await leg_stair()

func leg_feet() -> bool:
    await route([Vector3(28, 8, 0), Vector3(24, 8, 1)], "into the room of bare feet")
    var door := thing("FeetDoor")
    await stand(Vector3(19.6, 8, 0), Vector3(14, 8, 0))
    await tick(40)
    check(thing("FeetPlate").get("Load") == 3 and not door.get("IsOpen"), "alone the hero weighs %d" % thing("FeetPlate").get("Load"))
    if not await fetch("FeetStone"): return false
    await stand(Vector3(19.6, 8, 0), Vector3(14, 8, 0))
    check(await wait_until(func(): return door.get("IsOpen"), 120), "with a stone it is five")
    await lay(Vector3(18, 8, 2.6), Vector3(18, 8, 4))
    check(door.get("IsOpen") and did("door"), "the door stays open")
    await tick(100)
    await route([Vector3(17, 8, .6), Vector3(15, 8, 0), Vector3(11.4, 8, 0)], "to the refectory")
    return true
func feet():
    await open_house("stair")
    await put(Vector3(30, 8.05, 0), Vector3(20, 8, 0))
    return await leg_feet()

func leg_ovens() -> bool:
    await route([Vector3(11.2, 8, 7), Vector3(11, 8, 9.7), Vector3(9, 8, 9.7), Vector3(-5.6, 0, 9.7), Vector3(-9.4, 0, 9), Vector3(-9.5, 0, 13.5), Vector3(-8.6, 0, 18.4), Vector3(-10, 0, 19), Vector3(-12.2, 0, 19.4)], "down to the kitchen")
    check(absf(player.global_position.y) < .1, "on the kitchen floor, %.2f" % player.global_position.y)
    var hearth := thing("Hearth")
    if not await shove("FlourBlock", Vector3.LEFT, 7.7): return false
    check(await wait_until(func(): return thing("OvenDoor").get("IsOpen"), 120), "the block winds the door up, load %d" % hearth.get("Load"))
    # It stands in the way now. Pull it back out of the lane.
    if not await shove("FlourBlock", Vector3.LEFT, -4.4): return false
    check(thing("OvenDoor").get("IsOpen") and did("oven"), "the ratchet holds")
    await tick(60)
    await route([Vector3(-8.4, 0, 19.2), Vector3(-5.8, 0, 19.6), Vector3(-5.6, 0, 21), Vector3(0, 0, 21), Vector3(3.4, 0, 21.6)], "through the oven door")
    return true
func ovens():
    await open_house("door")
    await put(Vector3(11.2, 8.05, 0), Vector3(0, 8, 0))
    return await leg_ovens()

func leg_table() -> bool:
    var scales := thing("Abbot")
    await tick(150)
    check(scales.get("Tilt") < -.9, "the abbot's loaf holds its pan down, %.2f" % scales.get("Tilt"))
    await route([Vector3(4, 0, 23.6)], "to the shelf")
    if not await fetch("TableIron", Vector3(3.4, 0, 20)): return false
    await route([Vector3(9.6, 0, 23.8)], "around the scales")
    await stand(Vector3(9.6, 0, 22.4), Vector3(9.6, 0, 19.4), .15)
    for i in 260:
        if flat(player.global_position, Vector3(9.6, 0, 19.4)) < .2: break
        look(Vector3(9.6, 0, 19.4))
        await tick(1, ["move_forward", "walk"])
    keys([])
    check(await wait_until(func(): return scales.get("Balanced"), 420), "three and four make seven: %d against %d, tilt %.2f, hero at %.2v" % [scales.get_node("Left").get("Load"), scales.get_node("Right").get("Load"), scales.get("Tilt"), player.global_position])
    await tick(60)
    check(did("brake_kitchen") and thing("KitchenBrake").get("Released") and thing("KitchenBack").get("IsOpen"), "the brake is off and the door to the refectory opens")
    check(not thing("Hall").get("South") and thing("Hall").get("North"), "the hall sags to the south")
    for i in 60:
        look(player.global_position + Vector3(3, 0, 0))
        await tick(1, ["move_forward"])
    keys([])
    await lay(Vector3(11.4, 0, 21), Vector3(11.4, 0, 23))
    await route([Vector3(11, 0, 17), Vector3(6.6, 0, 16), Vector3(6, 0, 13), Vector3(6, 0, 8.4)], "back to the refectory")
    return true
func table():
    await open_house("oven")
    await put(Vector3(3.4, .05, 21.6), Vector3(7, 0, 21))
    return await leg_table()

func leg_wash() -> bool:
    await route([Vector3(-5, 0, 6), Vector3(-10, 0, -4), Vector3(-9, 0, -9), Vector3(-9, 0, -13), Vector3(-8.6, 0, -18.4)], "into the washhouse")
    await tick(70)
    check(thing("WashFight").get("Running") and foes().size() == 2, "two Clinkers: %d" % foes().size())
    immortal = true
    check(await brawl(2400), "both are down")
    immortal = false
    await tick(60)
    check(thing("WashFight").get("Cleared") and thing("WashGate").get("IsOpen"), "the way back is open")
    await stand(Vector3(-3.4, 0, -17), Vector3(-1.9, 0, -17), .2)
    for i in 3:
        if thing("Prop").get("Gone"): break
        await swing(thing("Prop").global_position)
    check(thing("Prop").get("Gone") and thing("Chute").get("IsOpen") and did("chute"), "the prop is gone and the door goes up")
    await tick(100)
    await route([Vector3(-3, 0, -20), Vector3(1.6, 0, -20), Vector3(4, 0, -22)], "to the linen lift")
    return true
func wash():
    await open_house("brake_kitchen")
    await put(Vector3(6, .05, 8), Vector3(-8, 0, 0))
    return await leg_wash()

func leg_linen() -> bool:
    var lift := thing("LinenLift")
    if not await fetch("LinenIron", Vector3(4.4, 0, -20)): return false
    await lay(Vector3(1.6, 0, -17.7), Vector3(1.6, 0, -16.2))
    check(lift.get_node("Basket").get("Load") == 4, "an iron lies in the basket: %d" % lift.get_node("Basket").get("Load"))
    # A tie does not lift anybody.
    await route([Vector3(4, 0, -19.4), Vector3(6.5, 0, -18.6)], "to the deck")
    await stand(Vector3(6.5, .2, -16.4), Vector3(6.5, 0, -12))
    await tick(120)
    check(lift.get("Risen") < .05, "four against four hangs still: %.2f" % lift.get("Risen"))
    await route([Vector3(6.5, 0, -19)], "off the deck")
    if not await fetch("LinenStone", Vector3(6, 0, -20)): return false
    await lay(Vector3(2.2, 0, -17.7), Vector3(2.2, 0, -16.2))
    check(lift.get_node("Basket").get("Load") == 6, "and a stone: %d" % lift.get_node("Basket").get("Load"))
    await route([Vector3(4, 0, -19.4), Vector3(6.5, 0, -18.6)], "to the deck again")
    await stand(Vector3(6.5, .2, -16.4), Vector3(6.5, 0, -12))
    check(await wait_until(func(): return lift.get("Docked"), 1200), "six lift four: %.1f" % lift.get("Risen"))
    await route([Vector3(6.5, 8, -14), Vector3(9.6, 8, -13.8)], "onto the ledge")
    await stand(Vector3(11, 8, -13.9), Vector3(11, 8, -12), .15)
    check(player.get("OfferedPrompt") == "Loosen the knot", "the knot is within reach: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    await tick(110)
    check(did("brake_laundry") and thing("LaundryBack").get("IsOpen"), "the second brake is off")
    await route([Vector3(8, 8, -14), Vector3(6.5, 8, -13.4), Vector3(6.5, 8, -9.4)], "out to the gallery")
    return true
func linen():
    await open_house("chute")
    await put(Vector3(4, .05, -22), Vector3(4, 0, -25))
    return await leg_linen()

func leg_hall() -> bool:
    var hall := thing("Hall")
    check(await wait_until(func(): return hall.get("Moving"), 200), "with somebody there to see it, the hall begins to sink")
    check(await wait_until(func(): return not hall.get("Moving"), 700) and absf(hall.global_position.y - 3.4) < .1 and thing("WestDoor").get("IsOpen") and did("hall"), "it has come down and pulled the west door up: %.1f" % hall.global_position.y)
    # Down by the stair, and under it.
    await route([Vector3(10.6, 8, -9), Vector3(11, 8, 0), Vector3(11, 8, 9.7), Vector3(9, 8, 9.7), Vector3(-5.6, 0, 9.7), Vector3(-5, 0, 3), Vector3(-8, 0, 0), Vector3(-15.6, 0, 0)], "under the hall and through the west door")
    check(absf(player.global_position.y) < .1, "at %.2f" % player.global_position.y)
    return true
func hall():
    await open_house("brake_laundry")
    await put(Vector3(6.5, 8.05, -9.2), Vector3(0, 8, 0))
    return await leg_hall()

func leg_loft() -> bool:
    await route([Vector3(-21, 0, 1.6), Vector3(-26, 0, -.6), Vector3(-29.6, 0, -1.6), Vector3(-30, 0, -3.5)], "to the block")
    if not await shove("Bench", Vector3.LEFT, 6.55): return false
    # On top of it, and from there to the strip.
    var up := false
    for attempt in 4:
        await stand(Vector3(-23.2, 0, -3.5), Vector3(-20, 0, -3.5), .2)
        for i in 700:
            look(Vector3(-15, 0, -3.5))
            var push := ["move_forward"]
            if player.is_on_floor() and state() == MOVE and i % 24 < 3 and player.global_position.y < 5.: push.append("jump")
            await tick(1, push)
            if player.is_on_floor() and player.global_position.y > 5.9 and state() == MOVE: up = true; break
        keys([])
        if up: break
    if not check(up, "over the block and up the strip: %.1f" % player.global_position.y): return false
    await route([Vector3(-18.4, 6, -2.4)], "across the loft")
    await take_glider()
    await route([Vector3(-18.6, 6, 1.4), Vector3(-20.6, 6, 3.5), Vector3(-33, 6, 3.4), Vector3(-37.4, 6, 3.4)], "over the catwalk to the straw court")
    return true

## From the rack in the sail loft, until the hero has put it away.
func take_glider():
    await stand(Vector3(-17.4, 6, -2), Vector3(-16.1, 6, -2), .2)
    check(str(player.get("OfferedPrompt")).begins_with("Take"), "the glider is within reach: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    await tick(20)
    check(state() == FIND, "it is held up, state %d" % state())
    await wait_until(func(): return state() != FIND, 700, [])
    for i in 40:
        if state() != FIND: break
        await press("use")
        await tick(10)
    check(state() == MOVE, "and put away, state %d" % state())
    check(current_scene.get_node("UI/Hud/Satchel").call("Has", "glider") and did("glider"), "the glider is in the satchel")

func loft():
    await open_house("hall")
    await put(Vector3(-15.6, .05, 0), Vector3(-25, 0, 0))
    return await leg_loft()

## Run, leap, open the glider, and come down near a point.
func leap(from: Vector3, to: Vector3) -> Vector3:
    await stand(from, to, .3)
    var opened := false
    for i in 900:
        var here := player.global_position
        look(to)
        var way := (to - here).slide(Vector3.UP)
        var push := ["move_forward"]
        if player.is_on_floor():
            if opened: break
            if not ground_ahead(way.normalized()): push.append("jump")
        elif state() == AIR and player.velocity.y < 1. and i % 4 == 0 and way.length() > 1.5: push.append("jump")
        elif state() == GLIDE and way.length() < 1.2: push = ["jump"] if i % 4 == 0 else []
        opened = opened or state() == GLIDE
        await tick(1, push)
    keys([])
    await tick(12)
    return player.global_position

func leg_straw() -> bool:
    var down := await leap(Vector3(-37.4, 6, 3.4), Vector3(-55, 0, 3.4))
    check(absf(down.y) < .2 and down.x < -51, "over to the far ledge: %.1v" % down)
    await stand(Vector3(-57.4, 0, 3.4), Vector3(-45, 0, 3))
    check(await wait_until(func(): return did("chaff"), 120), "the plate wakes the air")
    await tick(60)
    await stand(Vector3(-54, 0, 3), Vector3(-45, 0, 2.5), .3)
    check(await sail(thing("Chaff"), Vector3(-33.2, 28, 0), 3.4), "up on the chaff to the high window: %.1v" % player.global_position)
    return true
func straw():
    await open_house("glider")
    await put(Vector3(-37.2, 6.05, 3.4), Vector3(-50, 0, 3.4))
    return await leg_straw()

func leg_bells() -> bool:
    var down := await leap(Vector3(-33, 28, 0), Vector3(-15.4, 20, 0))
    check(absf(down.y - 20.) < .2 and down.x > -17, "between the bells to the rafters: %.1v" % down)
    await route([Vector3(-13, 20, 0), Vector3(-11, 20, -4), Vector3(-10.4, 20, -8.8), Vector3(-6.4, 20, -9)], "along the rafters")
    await stand(Vector3(-4.6, 20, -9.2), Vector3(-4.6, 20, -11), .15)
    check(player.get("OfferedPrompt") == "Let the hoist down", "the pin of the hoist: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    var hoist := thing("Hoist")
    check(await wait_until(func(): return hoist.get("Place") < .01, 600) and did("hoist"), "the hoist goes down to the gallery")
    return true
func bells():
    await open_house("chaff")
    await put(Vector3(-33, 28.05, 0), Vector3(-15, 20, 0))
    return await leg_bells()

func leg_bellows() -> bool:
    await route([Vector3(-9, 20, -9.4), Vector3(-9, 20, -13)], "into the bellows")
    var plume := thing("Plume")
    await stand(Vector3(-4.6, 20, -14.4), Vector3(-4.6, 20, -20))
    check(await wait_until(func(): return plume.get("Blowing"), 120), "under a foot the bellows blow")
    await stand(Vector3(-9.6, 20, -14.4), Vector3(-12, 20, -15))
    await tick(50)
    check(not plume.get("Blowing"), "and stop when it leaves")
    if not await fetch("BellowsIron"): return false
    await lay(Vector3(-6.2, 20, -14.4), Vector3(-4.8, 20, -14.4))
    check(await wait_until(func(): return plume.get("Blowing"), 120), "an iron can tread them too")
    await stand(Vector3(-3, 20, -15.6), Vector3(-2, 20, -25), .3)
    check(await sail(plume, Vector3(10.6, 26, -25.6), 3.), "through the plume to the catwalk: %.1v" % player.global_position)
    await stand(Vector3(11.1, 26, -23.4), Vector3(13, 26, -23.4), .2)
    check(player.get("OfferedPrompt") == "Pull the pin", "the pin: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    await tick(110)
    check(did("cage") and thing("FreightCage").get("IsOpen"), "the cage to the freight is open")
    await route([Vector3(11, 26, -27), Vector3(16.4, 26, -27)], "to the landing")
    return true
func bellows():
    await open_house("hoist")
    await put(Vector3(-9, 20.05, -9.2), Vector3(-9, 20, -13))
    return await leg_bellows()

## Fetches something from the row of freight and puts it down somewhere.
func carry(name: String, from: Vector3, goal: Vector3, by := []) -> bool:
    var x: float = thing(name).global_position.x
    await route([Vector3(30, 20, -28), Vector3(x, 20, -28.2)], "to %s" % name)
    if not await fetch(name, Vector3(x, 20, -20)): return false
    await route([Vector3(x, 20, -28.2), Vector3(30, 20, -28)] + by, "with %s" % name)
    return await lay(from, goal)

func leg_freight() -> bool:
    var lift := thing("FreightLift")
    var bridge := thing("BridgeTread")
    var bellow := thing("BellowsTread")
    var basket: Node3D = lift.get_node("Basket")
    await route([Vector3(17.4, 26, -32.4), Vector3(19, 26, -32.4), Vector3(30.6, 20, -32.4), Vector3(32.4, 20, -30.2), Vector3(34.2, 20, -29.6), Vector3(34.2, 20, -26.8)], "down to the freight")
    check(absf(player.global_position.y - 20.) < .12, "on the ground, %.2f" % player.global_position.y)
    # Six for the bridge, three for the bellows, nine for the basket.
    await carry("FreightIron1", Vector3(30.9, 20, -20.6), Vector3(32.2, 20, -20.4), [Vector3(32.4, 20, -25), Vector3(30.4, 20, -22)])
    await carry("FreightStone1", Vector3(33.4, 20, -19.8), Vector3(32.2, 20, -19.8), [Vector3(32.4, 20, -25), Vector3(34, 20, -22)])
    await tick(60)
    check(bridge.get("Down") and thing("HighBridge").get("Down"), "the bridge tread is down with %d" % bridge.get("Load"))
    await carry("FreightStone2", Vector3(29.6, 20, -25.6), Vector3(29.6, 20, -24.2))
    await carry("FreightJar1", Vector3(30.8, 20, -24), Vector3(29.6, 20, -24), [Vector3(31.8, 20, -25.6)])
    await tick(60)
    check(bellow.get("Down") and thing("Chimney").get("Blowing"), "the bellows tread is down with %d" % bellow.get("Load"))
    await carry("FreightIron2", Vector3(35.55, 20, -24.4), Vector3(37, 20, -24.4), [Vector3(34, 20, -26), Vector3(34, 20, -24.4)])
    await carry("FreightIron3", Vector3(35.55, 20, -23.6), Vector3(37, 20, -23.6), [Vector3(34, 20, -26), Vector3(34, 20, -23.6)])
    await carry("FreightJar2", Vector3(37.6, 20, -25.45), Vector3(37.6, 20, -24.4), [Vector3(35, 20, -26.6), Vector3(37.4, 20, -26.8)])
    await tick(30)
    check(basket.get("Load") == 9, "nine lie in the basket: %d" % basket.get("Load"))
    # Without the crown the catch does not move.
    await route([Vector3(34.6, 20, -25), Vector3(34.6, 20, -18.4)], "to the deck")
    await stand(Vector3(37, 20.2, -16.9), Vector3(37, 20, -13), .2)
    await tick(170)
    check(lift.get("Risen") < .02, "without the crown it stays: %.2f" % lift.get("Risen"))
    await route([Vector3(34.6, 20, -18), Vector3(34.6, 20, -28), Vector3(37, 20, -29.4)], "to the crown")
    if not await fetch("CrownIron", Vector3(37, 20, -29)): return false
    await route([Vector3(35, 20, -27.8), Vector3(34.6, 20, -19)], "with the crown")
    await stand(Vector3(37, 20.2, -16.9), Vector3(37, 20, -13), .15)
    check(await wait_until(func(): return lift.get("Docked"), 1200), "with it the deck goes up: %.1f, %d against %d" % [lift.get("Risen"), basket.get("Load"), lift.get_node("Platform").get("Load")])
    await route([Vector3(37, 28, -14.6), Vector3(35.8, 28, -14), Vector3(30.6, 28, -14.6)], "over the bridge")
    var scales := thing("HighScales")
    for i in 500:
        if flat(player.global_position, Vector3(27.1, 28, -14.8)) < .2: break
        look(Vector3(27.1, 28, -14.8))
        await tick(1, ["move_forward", "walk"])
    keys([])
    check(await wait_until(func(): return scales.get("Balanced"), 420), "hero and crown make seven: %d against %d" % [scales.get_node("Left").get("Load"), scales.get_node("Right").get("Load")])
    await tick(80)
    check(did("scale") and thing("FreightNet").get("Hangs") and bridge.get("Stays"), "the rig is locked and the net hangs down")
    return true
func freight():
    await open_house("cage")
    await put(Vector3(16.4, 26.05, -27), Vector3(24, 20, -24))
    return await leg_freight()

func leg_tread() -> bool:
    if state() == CARRY:
        for i in 60:
            look(player.global_position + Vector3(0, 0, -3))
            await tick(1, ["move_forward"])
        keys([])
        await tick(20)
        if state() == CARRY:
            await press("use")
            await tick(90)
    await route([Vector3(27, 28, -17)] if player.global_position.z > -16.9 else [], "to the edge", .5)
    await stand(Vector3(25, 28, -16.9), Vector3(24.4, 28, -24.5), .3)
    check(await sail(thing("Chimney"), Vector3(17.4, 34, -16.4), 3.2), "over the chimney to the last tread: %.1v" % player.global_position)
    await stand(Vector3(17, 34, -17.4), Vector3(17, 34, -12))
    check(await wait_until(func(): return thing("LastTreadDoor").get("IsOpen"), 150) and did("tread"), "the last door opens")
    await tick(100)
    await route([Vector3(17, 34, -14), Vector3(17, 34, -9)], "to the cloister")
    return true
func tread():
    await open_house("scale")
    await put(Vector3(24, 28.05, -16.9), Vector3(24.4, 28, -24))
    return await leg_tread()

func leg_practice() -> bool:
    await route([Vector3(20, 34, -9), Vector3(31.4, 28, -9), Vector3(28, 28, -5)], "down to the cloister")
    check(absf(player.global_position.y - 28.) < .15, "at %.2f" % player.global_position.y)
    var pad := thing("Pad")
    await stand(Vector3(33.4, 28, -3.6), Vector3(33.4, 28, -1.6), .2)
    await swing(pad.global_position)
    check(not pad.get("Flat"), "from below it only rattles")
    check(await strike(thing("BowlVent"), pad, func(): return thing("BowlVent").get("Blowing"), func(): return pad.get("Flat"), Vector3(26.4, 28, -3.4)), "a plunge out of the glide presses it down")
    check(thing("CourtDoor").get("IsOpen") and thing("PracticeBack").get("IsOpen") and did("pad"), "both doors open")
    return true

## Waits beside a vent until it blows, rides it, glides over the mark and plunges.
func strike(vent: Node3D, mark: Node3D, blows: Callable, over: Callable, wait: Vector3) -> bool:
    for attempt in 6:
        if over.call(): return true
        if flat(player.global_position, wait) > .5: await walk(wait, 500, .4)
        if not await wait_until(blows, 900): return false
        if await ride_and_plunge(vent, mark, over): return true
    return over.call()

func ride_and_plunge(vent: Node3D, mark: Node3D, over: Callable) -> bool:
    var high := false
    for i in 900:
        if over.call(): break
        var here := player.global_position
        var goal: Vector3 = mark.get("LockPoint")
        high = high or here.y > goal.y + 4.2
        var aim_ := goal if high else vent.global_position
        var way := (aim_ - here).slide(Vector3.UP)
        if state() == GLIDE and way.normalized().dot(player.get("Facing")) < -.5: way = player.get("Facing").cross(Vector3.UP)
        look(here + way)
        var push := ["move_forward"]
        if player.is_on_floor():
            if flat(here, vent.global_position) < 1.6: push.append("jump")
            if i > 500: break
        elif state() == AIR and player.velocity.y < 1. and i % 4 == 0: push.append("jump")
        elif state() == GLIDE and flat(here, goal) < 1.6 and here.y > goal.y + 1.4: push = ["attack"] if i % 4 == 0 else []
        await tick(1, push)
        if state() == PLUNGE:
            keys([])
            await wait_until(func(): return state() != PLUNGE, 200)
            break
    keys([])
    await tick(30)
    return over.call()
func practice():
    await open_house("tread")
    await put(Vector3(17, 34.05, -9), Vector3(28, 28, 0))
    return await leg_practice()

## Lets the warden plant the bowl on a wing, rides the vent and breaks the clasps. Returns the hearts it cost.
func beat_the_bearer(limit := 12) -> int:
    var lair := thing("Lair")
    var boss: Node3D = lair.get("Boss")
    wounds = 0
    for round_ in limit:
        if boss.get("Health") <= 0: break
        var wing := round_ % 3
        var plate: Vector3 = tower.call("WingAt", wing)
        # Around the middle to a wing, and wait there for the breath.
        await skirt(plate, [[Vector3(34, 28, 27), 4.]], 700)
        for i in 1500:
            if boss.get("Doing") == "Inhale": break
            if boss.get("Doing") == "Sweep":
                # A roll goes through the bowls.
                await tick(2, ["roll"])
                await tick(20, [])
            if flat(player.global_position, plate) > .7: await walk(plate, 60, .5)
            else: await tick(1, [])
        if boss.get("Wing") < 0: continue
        var vent: Node3D = thing("Vent%d" % (int(boss.get("Vent")) + 1))
        # Off the plate, to the side of the vent that is going to blow.
        var out := (vent.global_position - Vector3(34, 28, 27)).slide(Vector3.UP).normalized()
        await tick(2, ["roll", "move_forward"])
        var aside := vent.global_position - out * 2.2 + out.cross(Vector3.UP) * 2.4
        await skirt(aside, [[boss.global_position, 3.], [plate, 2.2]], 240)
        await wait_until(func(): return boss.get("Doing") != "Inhale" and boss.get("Doing") != "Plant", 120)
        if boss.get("Doing") != "Strain": continue
        var before: int = boss.get("Health")
        await ride_and_plunge(vent, boss, func(): return boss.get("Health") < before)
        check(boss.get("Health") < before, "clasp %d breaks (vent %d for wing %d)" % [4 - before, boss.get("Vent") + 1, wing + 1])
    return wounds

func leg_bearer() -> bool:
    await route([Vector3(37, 28, 3), Vector3(34, 28, 9), Vector3(34, 28, 13), Vector3(34, 28, 19.6)], "into the court")
    var lair := thing("Lair")
    await tick(40)
    var boss: Node3D = lair.get("Boss")
    if not check(boss != null and not boss.get("Asleep") and not thing("CourtGate").get("IsOpen"), "the first warden wakes and the gate falls shut"): return false
    immortal = true
    await wait_until(func(): return boss.get("Doing") == "Stalk", 200)
    await tick(40)
    check(heard().contains("bearer"), "with its own music: %s" % heard())
    var lost := await beat_the_bearer()
    print("    the Bearer cost %d hearts" % lost)
    if not check(boss.get("Health") <= 0, "all three clasps are broken, %d left" % boss.get("Health")): return false
    immortal = false
    check(await wait_until(func(): return did("bearer"), 700) and thing("CourtExit").get("IsOpen"), "the way to the table is free")
    check(boss.get("Doing") == "Hold", "the warden holds the roof: %s" % boss.get("Doing"))
    return true
func bearer():
    await open_house("pad")
    await put(Vector3(35.6, 28.05, 5), Vector3(34, 28, 12))
    return await leg_bearer()

func leg_end() -> bool:
    await skirt(Vector3(24, 28, 27), [[Vector3(34, 28, 27), 3.4]], 900)
    await route([Vector3(20, 28, 27), Vector3(16, 28, 26), Vector3(14.8, 28, 20), Vector3(13.2, 28, 16)], "to the last table")
    await stand(Vector3(13.2, 28, 14), Vector3(13.2, 28, 12), .2)
    check(player.get("OfferedPrompt") == "Untie the last knot", "the last knot: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    await tick(30)
    check(tower.get("Finished") and thing("Hall").get("Moving"), "the hall goes down, and the story counts a dungeon")
    await route([Vector3(14.6, 28, 17), Vector3(14.6, 28, 23.4), Vector3(10, 28, 25.4), Vector3(4.8, 28, 25.3)], "into the cage")
    await tick(260)
    await wait_until(func(): return current_scene != tower, 700)
    await tick(30)
    if not check(is_instance_valid(current_scene) and current_scene.name == "World", "the cage goes up into the daylight"): return false
    tower = current_scene
    bind()
    await tick(30)
    check(player.is_on_floor() and flat(player.global_position, Vector3(252, 55, 624)) < 6 and absf(player.global_position.y - 55.) < 1., "in the forecourt, %.1v" % player.global_position)
    return true
func end():
    await open_house("bearer")
    await put(Vector3(34, 28.05, 17), Vector3(28, 28, 27))
    return await leg_end()

# ---- side rooms ------------------------------------------------------------------------------------------------
func leg_proofing() -> bool:
    await fetch("ProofStone")
    await lay(Vector3(-19.6, 0, 18.5), Vector3(-19.6, 0, 19.4))
    check(thing("ProofPlate1").get("Down") and not thing("LoafBars").get("IsOpen"), "one plate alone does nothing")
    await fetch("ProofJar1")
    await lay(Vector3(-22.6, 0, 18.5), Vector3(-22.6, 0, 19.4))
    check(not thing("LoafBars").get("IsOpen"), "nor does a single jar")
    await fetch("ProofJar2")
    await lay(Vector3(-23.1, 0, 18.5), Vector3(-23.1, 0, 19.4))
    await tick(110)
    check(thing("LoafBars").get("IsOpen") and did("loaf"), "two jars and a stone: the bars sink, %d and %d" % [thing("ProofPlate1").get("Load"), thing("ProofPlate2").get("Load")])
    await stand(Vector3(-24.2, 0, 14.1), Vector3(-26.2, 0, 14.1), .3)
    check(player.get("OfferedPrompt") == "Open", "the coffer is within reach: '%s'" % player.get("OfferedPrompt"))
    return true
func proofing():
    await open_house("door")
    await put(Vector3(-14.5, .05, 16), Vector3(-20, 0, 16))
    await route([Vector3(-18, 0, 16), Vector3(-19.4, 0, 15)], "in")
    return await leg_proofing()

func attic():
    await open_house("chaff")
    await put(Vector3(-54, .05, 3), Vector3(-45, 0, 2.5))
    check(await sail(thing("Chaff"), Vector3(-45, 27.6, -14), 3.2), "from the chaff to the left into the attic: %.1v" % player.global_position)
    var box := thing("AtticCoffer")
    await stand(box.global_position + box.global_basis.z * 1.2, box.global_position, .25)
    check(player.get("OfferedPrompt") == "Open", "its coffer: '%s'" % player.get("OfferedPrompt"))
    await stand(Vector3(-43.4, 27.6, -17.4), Vector3(-42.6, 27.6, -18.4), .25)
    check(player.get("OfferedPrompt") == "Look at it", "the nest: '%s'" % player.get("OfferedPrompt"))
    # And back into the straw.
    await route([Vector3(-45, 27.6, -14), Vector3(-45, 27.6, -9.6)], "out again", .6)
    await tick(200)
    check(player.is_on_floor() and player.get("Hearts") == player.get("MaxHearts"), "a soft landing")
    return true

func cell():
    await open_house("scale")
    await put(Vector3(39, 28.05, -14), Vector3(44, 28, -14))
    await route([Vector3(42.4, 28, -14), Vector3(46, 28, -16.8), Vector3(48.4, 28, -18)], "into the founder's cell")
    # West first, then south, always pulling.
    if not await shove("CellBlock", Vector3.LEFT, -3.2): return false
    check(not did("bell"), "one grate open is not enough")
    if not await shove("CellBlock", Vector3.BACK, -4.): return false
    check(await wait_until(func(): return did("bell"), 120), "the bell rises")
    await tick(160)
    await route([Vector3(47, 28, -12), Vector3(42.8, 28, -13.6)], "around")
    await stand(Vector3(42.9, 28, -17.4), Vector3(44.4, 28, -17.4), .25)
    check(player.get("OfferedPrompt") == "Open", "what was under it: '%s'" % player.get("OfferedPrompt"))
    return true

# ---- what else can happen --------------------------------------------------------------------------------------
## The laundry first, a wrong load, the red stones.
func wrong():
    await open_house("door")
    await put(Vector3(4, .05, -22), Vector3(4, 0, -25))
    var lift := thing("LinenLift")
    await fetch("LinenStone", Vector3(6, 0, -20))
    await lay(Vector3(1.9, 0, -17.7), Vector3(1.9, 0, -16.2))
    check(lift.get_node("Basket").get("Load") == 2, "a stone lies in the basket")
    await route([Vector3(8, 0, -21), Vector3(10.4, 0, -23.6)], "to the red stone")
    await swing(thing("LinenReset").global_position)
    await tick(60)
    check(flat(thing("LinenStone").global_position, Vector3(6, 0, -25.6)) < .2 and lift.get_node("Basket").get("Load") == 0, "the red stone brings the goods home")
    # In the freight room, from both ends.
    await open_house("cage")
    await put(Vector3(33.4, 20.05, -29), Vector3(36, 20, -31))
    await fetch("CrownIron", Vector3(36.6, 20, -29.6))
    await tick(4, ["attack"])
    await tick(100, [])
    check(flat(thing("CrownIron").global_position, Vector3(38.2, 20, -31.6)) > .8, "the crown has been thrown")
    await stand(Vector3(34.4, 20, -30.2), Vector3(34.4, 20, -31.4), .3)
    await swing(thing("FreightReset").global_position)
    await tick(60)
    check(flat(thing("CrownIron").global_position, Vector3(38.2, 20, -31.6)) < .3, "and is back in its place")
    return true

## Nobody stays in a pit.
func pits():
    await put(Vector3(44, 12.05, 0), Vector3(38, 4, 0))
    await tick(30, ["move_forward"])
    await tick(90, [])
    check(player.is_on_floor() and player.global_position.y < 4.3, "in the pit of the stair, %.1f" % player.global_position.y)
    check(await climb_up(Vector3(41.6, 4, 2.4), Vector3(46, 4, 2.4), 12.), "red cloth shows the way out: %.1f" % player.global_position.y)
    await open_house("chute")
    await put(Vector3(3, .05, -20), Vector3(1.9, 0, -16))
    await tick(10)
    thing("LinenLift").set("Docked", true)
    await tick(5)
    player.call("Teleport", Vector3(1.9, -3, -16.2), 0.)
    await tick(120)
    check(player.is_on_floor() and player.global_position.y > -.1 and player.get("Hearts") == player.get("MaxHearts"), "out of the well without a scratch: %.1v" % player.global_position)
    await open_house("glider")
    await put(Vector3(-49, -4.9, -4), Vector3(-58, -5, -9.4))
    check(await walk(Vector3(-58.4, -5, -6.6), 600) and await walk(Vector3(-58.6, -5, -9.4), 300) and await walk(Vector3(-37.4, 6, -9.4), 900), "up the straw ramp to the first ledge: %.1f" % player.global_position.y)
    await open_house("hoist")
    await put(Vector3(4, 16.05, -20), Vector3(12.4, 16, -13.7))
    check(await walk(Vector3(12.4, 16, -15.6), 600) and await walk(Vector3(12.3, 16, -13.7), 300) and await walk(Vector3(0, 20, -13.7), 600), "up from the floor of the bellows: %.1f" % player.global_position.y)
    return true

## Every condition of the freight lift, one by one, with things put there by hand.
func catch_():
    await open_house("cage")
    var lift := thing("FreightLift")
    var put_ := func(name: String, at_: Vector3): thing(name).call("Let", at_, Vector3.ZERO, null)
    for entry in [["FreightIron2", Vector3(36.7, 20.2, -24.3)], ["FreightIron3", Vector3(37.4, 20.2, -23.7)], ["FreightJar2", Vector3(36.7, 20.2, -23.6)]]: put_.call(entry[0], entry[1])
    await put(Vector3(35, 20.05, -18), Vector3(37, 20, -17))
    await tick(60)
    check(lift.get_node("Basket").get("Load") == 9, "nine in the basket: %d" % lift.get_node("Basket").get("Load"))
    put_.call("CrownIron", Vector3(37.5, 20.4, -16.4))
    await stand(Vector3(36.8, 20.2, -17), Vector3(37, 20, -13), .25)
    await tick(170)
    check(lift.get("Risen") < .02, "both ropes are slack: %.2f" % lift.get("Risen"))
    put_.call("FreightIron1", Vector3(31.9, 20.4, -20.6))
    put_.call("FreightStone1", Vector3(32.6, 20.4, -20))
    await tick(150)
    check(thing("BridgeTread").get("Down") and lift.get("Risen") < .02, "one is still slack: %.2f" % lift.get("Risen"))
    put_.call("FreightStone2", Vector3(29.4, 20.4, -24.6))
    put_.call("FreightJar1", Vector3(29.8, 20.4, -23.9))
    check(await wait_until(func(): return lift.get("Docked"), 1300), "now it goes, with the crown on the deck: %.2f" % lift.get("Risen"))
    # A wrong turn: thrown back down, everything comes home.
    await route([Vector3(37, 28, -14.6), Vector3(38.6, 28, -14)], "onto the dock")
    await swing(thing("DockReset").global_position)
    check(await wait_until(func(): return lift.get("Risen") <= 0., 900), "the red stone above sends the deck down")
    check(flat(thing("FreightIron2").global_position, Vector3(21.8, 20, -30)) < .3 and not thing("HighBridge").get("Down"), "and the freight home")
    return true

## The walls refuse every hold, and what is too high stays too high.
func climbs():
    for spot in [[Vector3(-24, .05, -3.5), Vector3(-15, 0, -3.5), 1.6, "hall"], [Vector3(35.4, 4.05, -2), Vector3(28, 4, -2), 5.6, ""], [Vector3(-50, -4.95, 3), Vector3(-58, 0, 3), -3.2, "hall"]]:
        await open_house(spot[3])
        await put(spot[0], spot[1])
        var highest := -99.
        for i in 420:
            look(spot[1])
            await tick(1, ["move_forward", "jump"] if i % 40 < 12 else ["move_forward"])
            highest = maxf(highest, player.global_position.y)
        keys([])
        check(highest < spot[2], "no way up at %.0v: %.1f" % [spot[0], highest])
    return true

## With everything in the satchel from the start: the order of the story still holds.
## Lets the hero drop onto something and returns how high he stands then.
func drop_on(place: Vector3, high := 2.) -> float:
    await put(place + Vector3.UP * high, place + Vector3(0, 0, 5))
    await wait_until(func(): return player.is_on_floor(), 120)
    await tick(10)
    return player.global_position.y

## Bales are tied to stand on, and the pipe of the bellows is copper.
func bears():
    var straw := thing("StrawBody")
    var bales := straw.get_children().filter(func(s): return s.shape is BoxShape3D and s.shape.size.is_equal_approx(Vector3(1.5, .8, .9)))
    check(bales.size() == 13, "thirteen bales: %d" % bales.size())
    for b in [bales[0], bales[5], bales[9]]:
        var y: float = await drop_on(b.global_position)
        check(y > -4.3, "one stands on a bale at %.1v: %.2f" % [b.global_position, y])
    var y: float = await drop_on(Vector3(-6.4, 16.4, -25.35))
    return check(y > 16.6, "and on the pipe: %.2f" % y)

## Walks straight at something for a second and a half. Returns how near the hero gets to its middle.
func against(from: Vector3, middle: Vector3) -> float:
    await put(from + Vector3.UP * .05, middle)
    var near := INF
    for i in 90:
        look(middle)
        await tick(1, ["move_forward"])
        near = minf(near, flat(player.global_position, middle))
    keys([])
    return near

## The feet of all round bodies of this size.
func posts(radius: float, high: float) -> Array:
    return tower.find_children("*", "CollisionShape3D", true, false) \
        .filter(func(s): return s.shape is CylinderShape3D and absf(s.shape.radius - radius) < .001 and absf(s.shape.height - high) < .001) \
        .map(func(s): return s.global_position - Vector3.UP * high / 2.)

## The bowl full of stones is felt while it lies. It stays as long as somebody stands on it, and buries nobody.
func bowl():
    var pan := thing("Bowl")
    var at := pan.global_position
    await put(at + Vector3(4, .05, 2.4), at)
    check(await wait_until(func(): return pan.get("Lies"), 900), "it comes down")
    var near: float = await against(at + Vector3(2.4, 0, 1.6), at)
    check(near > 1.4, "one walks against it: %.2f" % near)
    var y: float = await drop_on(at)
    check(y > at.y + .9, "and stands on it: %.2f" % (y - at.y))
    await tick(480)
    check(pan.get("Lies") and absf(player.global_position.y - y) < .05, "with the hero on it, it is too heavy to go up")
    await put(at + Vector3(4, .05, 2.4), at)
    check(await wait_until(func(): return not pan.get("Lies"), 60), "without him it goes up")
    await put(at + Vector3(.3, .05, 0), at + Vector3(0, 0, 5))
    check(await wait_until(func(): return pan.get("Lies"), 900), "and comes down on him")
    await tick(80)
    var off := player.global_position - at
    check(off.y > -.2 and (flat(player.global_position, at) > 1.4 or off.y > .8), "who ends beside it: %.2v" % off)
    return check(pan.get_node("Body").collision_layer == 1, "and then it is solid again")

## The half columns round the court of the founders.
func pillars():
    await open_house("end")
    var feet_ := posts(.48, 11.)
    check(feet_.size() > 4, "half columns: %d" % feet_.size())
    for foot in feet_:
        var near: float = await against(foot + ((Vector3(34, 28, 27) - foot) * Vector3(1, 0, 1)).normalized() * 1.7, foot)
        check(near > .7, "at %.1v he stops before it: %.2f" % [foot, near])
    return true

## Whether a thing is offered to a hero who stands at this place.
func at_hand(name: String, place: Vector3) -> bool:
    await put(place + Vector3.UP * .05, thing(name).global_position)
    await tick(12)
    return player.get("OfferedNode") == thing(name)

## Hands do not go through walls, bells and bars, however near a thing is.
func hands():
    check(not await at_hand("LoafCoffer", Vector3(-24.4, 0, 14.7)), "not through the grille of the proofing room")
    check(await at_hand("LoafCoffer", Vector3(-27.2, 0, 14.1)), "but from inside")
    check(not await at_hand("HoistPin", Vector3(-4, 20, -12.3)), "not through the wall of the bellows")
    check(await at_hand("HoistPin", Vector3(-4.6, 20, -9.8)), "but on its own side")
    for a in 8:
        check(not await at_hand("CellCoffer", Vector3(44.4, 28, -17.4) + Vector3(cos(a * TAU / 8), 0, sin(a * TAU / 8)) * 1.6), "not through the bell, side %d" % a)
    await open_house("bell")
    return check(await at_hand("CellCoffer", Vector3(46, 28, -17.2)), "with the bell gone it opens")

func tricks():
    await open_house("", true)
    await put(Vector3(34.4, 28.05, 4), Vector3(34, 28, 12))
    check(not thing("CourtDoor").get("IsOpen"), "the court is shut")
    # Into the plume of the chimney before the scales are level: the last door waits for them.
    await open_house("cage", true)
    await put(Vector3(17, 34.05, -15), Vector3(17, 34, -17))
    await stand(Vector3(17, 34, -17.4), Vector3(17, 34, -12))
    await tick(120)
    check(thing("LastTread").get("Down") and not thing("LastTreadDoor").get("IsOpen") and not did("tread"), "the tread alone does not open it")
    # Arrows and blows from the ground do nothing to the warden.
    await open_house("pad", true)
    await put(Vector3(34, 28.05, 17), Vector3(34, 28, 27))
    await tick(200)
    immortal = true
    var boss: Node3D = thing("Lair").get("Boss")
    for i in 2: await shoot(func(): return boss.global_position + Vector3.UP * 3.)
    await equip(SWORD)
    await walk(boss.global_position, 200, 2.2)
    for i in 5: await swing(boss.global_position)
    check(boss.get("Health") == 3, "neither arrows nor blows from below: %d" % boss.get("Health"))
    return true

func defeat():
    await open_house("pad")
    await put(Vector3(35.6, 28.05, 5), Vector3(34, 28, 12))
    await tick(10)
    await route([Vector3(34, 28, 9), Vector3(34, 28, 13), Vector3(34, 28, 19.6)], "into the court")
    await tick(120)
    for i in 40:
        if player.get("Hearts") <= 0: break
        await tick(70, ["debug_hit"] if i % 2 == 0 else [])
    keys([])
    check(player.get("Hearts") <= 0, "the hero falls")
    await tick(260)
    check(player.get("Hearts") == player.get("MaxHearts") and flat(player.global_position, Vector3(35.6, 28, 5.4)) < 1.5, "and wakes in the cloister: %.1v" % player.global_position)
    check(thing("CourtGate").get("IsOpen") and thing("Lair").get("Boss").get("Asleep") and thing("Lair").get("Boss").get("Health") == 3, "the warden sleeps again")
    for i in 3: check(not thing("Vent%d" % (i + 1)).get("Blowing"), "vent %d is still" % (i + 1))
    await route([Vector3(34, 28, 9), Vector3(34, 28, 13), Vector3(34, 28, 19.6)], "back to the fight")
    await tick(30)
    check(not thing("Lair").get("Boss").get("Asleep"), "it wakes once more")
    return true

## Everything that was opened stays open: from the door to the court in one walk.
func again():
    await open_house("pad")
    await route([Vector3(46.6, 12, .6), Vector3(43.2, 12, 0), Vector3(34.4, 8, 0), Vector3(28, 8, 0), Vector3(22, 8, 1.8), Vector3(17, 8, 1.6), Vector3(15, 8, 0), Vector3(11.2, 8, 0), Vector3(11, 8, -6), Vector3(9, 8, -9), Vector3(4.6, 8, -8.7)], "through the open doors")
    var hoist := thing("Hoist")
    check(hoist.get("Place") < .01 or hoist.get("Place") > .99, "the hoist rests at one of its ends")
    if hoist.get("Place") > .5:
        await stand(Vector3(5.2, 8, -9.2), thing("Hoist").global_position + Vector3(2.5, 0, -2.1), .3)
        await swing(hoist.global_position + Vector3(2.5, 0, -2.1))
        await wait_until(func(): return hoist.get("Place") < .01, 600)
    await stand(Vector3(2.4, 8, -8.3), Vector3(0, 8, -8.3), .3)
    check(await wait_until(func(): return hoist.get("Place") > .99, 700), "up to the rafters")
    await route([Vector3(5.4, 20, -8.6), Vector3(10.6, 20, -8.4), Vector3(11.2, 20, 4), Vector3(11.2, 20, 8.7), Vector3(16, 20, 8.9), Vector3(30.6, 28, 9), Vector3(32.4, 28, 9), Vector3(34, 28, 10), Vector3(34, 28, 13)], "and by the stair of the cloister to the court")
    check(absf(player.global_position.y - 28.) < .1, "at %.1f" % player.global_position.y)
    # After the end: the warden is still there, and so is the way out.
    await open_house("end")
    await put(Vector3(34, 28.05, 13.6), Vector3(34, 28, 27))
    check(thing("Lair").get("Boss") == null and tower.find_children("Bearer*", "CharacterBody3D", true, false).size() == 1, "the warden stands in the court")
    await tick(60)
    check(get_nodes_in_group("boss").is_empty(), "and fights nobody")
    var roof: Vector3 = thing("Bearer").get_node("Keystone").global_position
    check(flat(roof, Vector3(34, 28, 27)) < .2 and roof.y > 32. and roof.y < 34., "it still holds the roof: %.1v" % roof)
    await route([Vector3(34, 28, 17)], "in")
    await skirt(Vector3(24, 28, 27), [[Vector3(34, 28, 27), 3.4]], 900)
    await route([Vector3(20, 28, 27), Vector3(16, 28, 26), Vector3(10, 28, 25.4), Vector3(4.8, 28, 25.3)], "to the cage")
    check(await wait_until(func(): return thing("Cage").get("Moving"), 200), "it still goes up")
    return true

## Not by name alone: the hero carries a node called Glider as well.
func on_rack() -> bool: return tower.get_node_or_null("SailLoft/Glider") != null

## Whoever starts with everything finds the glider and the bird all the same, once. The empty rack blocks nobody.
func owner():
    await open_house("hall", true)
    check(current_scene.get_node("UI/Hud/Satchel").call("Has", "glider") and not did("glider"), "the hero owns a glider from the start")
    var bird := thing("Bird")
    if not check(on_rack() and bird != null, "the glider hangs on the rack all the same, and the bird sleeps"): return true
    var nest := bird.global_position
    await put(Vector3(-18.4, 6.05, -2.4), Vector3(-16.1, 6, -2))
    await tick(60)
    check(bird.global_position.is_equal_approx(nest), "the bird waits for the glider to be taken")
    await take_glider()
    await tick(60)
    check(not on_rack(), "the rack is empty")
    check(is_instance_valid(bird) and bird.global_position.distance_to(nest) > 1., "the bird flies ahead")
    # Out of the house and in again, without a new beginning.
    current_scene.free()
    root.get_node("GameInput").call("Settle")
    tower = load(HOUSE).instantiate()
    root.add_child(tower)
    current_scene = tower
    bind()
    await tick(30)
    check(not on_rack() and thing("Bird") == null, "both stay gone on the next visit")
    await put(Vector3(-18, 6.05, 2), Vector3(-26, 6, 3.4))
    await route([Vector3(-20.6, 6, 3.5), Vector3(-33, 6, 3.4), Vector3(-37.4, 6, 3.4)], "on to the straw court")
    return true

## From the island through the broken door, and back again.
func travel():
    current_scene.free()
    root.get_node("GameInput").call("Settle")
    var land: Node = load("res://scenes/World.tscn").instantiate()
    root.add_child(land)
    current_scene = land
    tower = land
    land.get_node("Threats").set("Active", false)
    bind()
    await tick(20)
    player.call("Teleport", Vector3(256, 55.1, 636), PI / 2)
    await tick(20)
    await walk(Vector3(251, 55, 634), 300, .4)
    await walk(Vector3(247.4, 55, 633.6), 300, .4)
    for i in 500:
        if not is_instance_valid(player) or current_scene != land: break
        look(Vector3(243.6, 55, 634.9))
        await tick(1, ["move_forward"])
    keys([])
    await tick(40)
    if not check(is_instance_valid(current_scene) and current_scene.name == "CliffMonastery", "through the broken door into the house"): return true
    tower = current_scene
    bind()
    await tick(20)
    check(flat(player.global_position, Vector3(49.6, 12, 0)) < 1.5 and player.get("Facing").x < -.9, "inside the door, looking in: %.1v" % player.global_position)
    await walk(Vector3(54, 12, 0), 300, .3)
    await tick(90)
    if not check(is_instance_valid(current_scene) and current_scene.name == "World", "and out again"): return true
    tower = current_scene
    bind()
    await tick(30)
    check(flat(player.global_position, Vector3(246, 55, 634.4)) < 4 and player.get("Facing").x > .7 and player.is_on_floor(), "in the hall of the gatehouse, looking out: %.1v" % player.global_position)
    return true

func island(step: String):
    current_scene.free()
    root.get_node("GameInput").call("Settle")
    tower = load(HOUSE).instantiate()
    tower.call("Prepare", step, false)
    tower.free()
    var land: Node = load("res://scenes/World.tscn").instantiate()
    root.add_child(land)
    current_scene = land
    tower = land
    land.get_node("Threats").set("Active", false)
    land.get_node("DayNight").set("Hour", 10.)
    bind()
    await tick(20)

## What the house gives back: five winds along the cliffs. Before, there are none.
func winds():
    await island("bearer")
    check(tower.get_node_or_null("HighCliffs/WindCourt") == null, "before the end the air is still")
    await island("end")
    for name in ["WindMeadow", "WindLedge", "WindCourt", "WindRidge", "WindGorge"]:
        var wind: Node3D = tower.get_node("HighCliffs/" + name)
        var foot := wind.global_position + Vector3.UP * (30. if name in ["WindGorge", "WindRidge"] else 5.)
        # With all the breath again.
        player.call("Respawn")
        await tick(10)
        player.call("Teleport", foot, 0.)
        await tick(3)
        await wait_until(func(): return state() == AIR, 20)
        await tick(8)
        for k in 3:
            if state() == GLIDE: break
            await tick(3, ["jump"])
            await tick(3, [])
        var top := player.global_position.y
        for i in 420:
            top = maxf(top, player.global_position.y)
            if state() != GLIDE: break
            # Against the flight: slow, and the wind keeps the glider in the middle.
            look(player.global_position - player.get("Facing") * 5)
            await tick(1, ["move_forward"])
        keys([])
        check(top > wind.global_position.y + float(wind.get("Height")) * .7, "%s carries a glider %.0f of %.0f m up" % [name, top - wind.global_position.y, wind.get("Height")])
    return true

## Whoever stops playing inside goes on inside, at the same place, with everything opened.
func resume():
    await open_house("hall")
    player.call("Teleport", Vector3(30, 9, 0), 0.)
    await tick(60)
    var stopped := player.global_position
    root.get_node("GameInput").call("Settle")
    var bag := current_scene.get_node("UI/Hud/Satchel")
    check(bag.call("Keep"), "the journey is on the disk")
    current_scene.free()
    var menu: Node = load("res://scenes/MainMenu.tscn").instantiate()
    root.add_child(menu)
    current_scene = menu
    await tick(20)
    var card: Button = menu.find_child("GoOn", true, false)
    if not check(card != null, "the menu offers to go on"): return true
    card.pressed.emit()
    await tick(3)
    (menu.find_child("Slot1", true, false) as Button).pressed.emit()
    await wait_until(func(): return is_instance_valid(current_scene) and current_scene.scene_file_path == HOUSE, 900)
    tower = current_scene
    bind()
    await tick(30)
    check(player.global_position.distance_to(stopped) < .1 and player.is_on_floor() and did("hall"), "at the same place: %.1v" % player.global_position)
    return true

## With "--saving" the long ways through the houses are played like this: after every leg the player saves, leaves for
## the menu and goes on. The hero has to stand at the same place, and everything that follows has to work from there.
var saving := OS.get_cmdline_user_args().has("--saving")

func come_back(leg: String) -> bool:
    if not saving: return true
    keys([])
    await wait_until(func(): return state() == MOVE and player.is_on_floor(), 400)
    await tick(20)
    var scene := current_scene.scene_file_path
    var before := player.global_position
    var facing: Vector3 = player.get("Facing")
    if not check(current_scene.get_node("UI/Hud/Satchel").call("Keep"), "after %s: saved" % leg): return false
    current_scene.free()
    root.get_node("GameInput").call("Settle")
    var menu: Node = load("res://scenes/MainMenu.tscn").instantiate()
    root.add_child(menu)
    current_scene = menu
    await tick(5)
    (menu.find_child("GoOn", true, false) as Button).pressed.emit()
    await tick(3)
    (menu.find_child("Slot1", true, false) as Button).pressed.emit()
    if not check(await wait_until(func(): return is_instance_valid(current_scene) and current_scene.scene_file_path == scene, 900), "after %s: back in %s" % [leg, scene]): return false
    tower = current_scene
    bind()
    await tick(40)
    var off := player.global_position.distance_to(before)
    if talk: print("  after %s: %.2f m off, at %.1v" % [leg, off, player.global_position])
    return check(off < .3 and player.get("Facing").dot(facing) > .98 and state() == MOVE, "after %s the hero stands where the player stopped: %.1v, was %.1v" % [leg, player.global_position, before])

## The whole house in one go, without the side rooms.
func journey():
    for leg in ["stair", "feet", "ovens", "table", "wash", "linen", "hall", "loft", "straw", "bells", "bellows", "freight", "tread", "practice", "bearer", "end"]:
        if not check(await call("leg_" + leg) == true, "leg " + leg): return true
        await come_back(leg)
        if talk: print("  after %s: %d minutes of play" % [leg, Engine.get_physics_frames() / 3600])
    return true
