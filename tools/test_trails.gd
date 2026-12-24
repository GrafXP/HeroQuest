# The small puzzles on the open island (docs/overworld), with the keys of the player: wrong ways first, then the right one.
#   godot --headless --path . --fixed-fps 60 --script tools/test_trails.gd -- --only=loaf,sign
extends "res://tools/test_world.gd"

const PUZZLES := {
    "loaf": [], "sign": ["trail_a1"], "nohub": [], "count": ["old_oak"], "chimes": [], "bench": [], "carts": [], "toll": ["trail_a1", "trail_a2", "trail_a4", "trail_a5"], "tollbare": [],
    "finder": [], "vane": [], "shadow": [], "litlamps": ["two_lamps"], "toy": ["trail_b1"], "notoy": [], "crane": ["hanging_basket"], "hoist": ["trail_b4", "trail_b5"],
    "mail": ["trail_b1", "trail_b3", "trail_b4"], "nomail": [], "parcel": ["trail_a6", "trail_b6"], "noparcel": ["trail_b6"],
    "table": [], "circle_": [], "peat": ["trail_c1", "trail_c2"], "nopeat": ["trail_c1"], "garden": [], "late": [], "board": ["trail_c3", "trail_c5"], "noboard": ["trail_c3"],
    "casts": [], "trunk": [], "reply": ["trail_e1"], "mute": [], "hunters": [], "rings": ["trail_e1"], "norings": [], "fence": ["trail_e2", "trail_e4", "trail_e5"], "nofence": ["trail_e4"],
    "farm": ["trail_c6", "trail_e6"], "nofarm": ["trail_c6"],
    "tickets": [], "corkbell": ["trail_d1"], "nocork": [], "well": [], "minnow": ["trail_d2", "trail_d3"], "nominnow": ["trail_d3"], "gorge": ["raised_bridge"],
    "uphill": ["trail_d4", "trail_d5", "dungeon_3_mill"], "inboat": ["trail_d4", "trail_d5", "dungeon_3_mill"], "nouphill": ["trail_d4", "trail_d5"], "ferryback": ["trail_d4", "trail_d5", "trail_d6", "dungeon_3_mill"],
    "mirror": [], "chart": ["trail_g1"], "nochart": [], "shells": [], "gulls": [], "slits": [], "pilot": ["trail_g2", "trail_g4", "trail_g5"], "nopilot": ["trail_g2", "trail_g4"],
    "pans": ["trail_d6", "trail_g6"], "nopans": ["trail_g6"], "kept": ["trail_d6"],
    "again": ["old_oak", "trail_a1", "trail_a2", "trail_a3", "trail_a4", "trail_a5", "trail_a6"],
    "againc": ["trail_c1", "trail_c2", "trail_c3", "trail_c4", "trail_c5", "trail_c6"], "againe": ["trail_e1", "trail_e2", "trail_e3", "trail_e4", "trail_e5", "trail_e6", "trail_c6", "trail_j2"],
    "againd": ["trail_d1", "trail_d2", "trail_d3", "trail_d4", "trail_d5", "trail_d6", "dungeon_3_mill"], "againg": ["trail_g1", "trail_g2", "trail_g3", "trail_g4", "trail_g5", "trail_g6", "trail_d6", "trail_j3"],
    "againb": ["two_lamps", "trail_b1", "trail_b2", "trail_b3", "trail_b4", "trail_b5", "trail_b6", "trail_a6", "trail_j1"],
}
## Everything else belongs to trail A.
const SECOND := ["finder", "vane", "shadow", "litlamps", "toy", "notoy", "crane", "hoist", "mail", "nomail", "againb"]
const BOATS := ["tickets", "corkbell", "nocork", "well", "minnow", "nominnow", "gorge", "uphill", "inboat", "nouphill", "ferryback", "againd"]
const COAST := ["mirror", "chart", "nochart", "shells", "gulls", "slits", "pilot", "nopilot", "againg"]
const MOOR := ["table", "circle_", "peat", "nopeat", "garden", "late", "board", "noboard", "againc"]
const FOREST := ["casts", "trunk", "reply", "mute", "hunters", "rings", "norings", "fence", "nofence", "againe"]
var trail: Node3D

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
    for name in PUZZLES:
        if only.is_empty() or only.has(name):
            scenario = name
            story = [PUZZLES[name], true]
            await load_world()
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
            forget()
    print("Trails %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

func load_world():
    await super()
    trail = world.get_node("LettersOnTheWind" if scenario in SECOND else "TheMissingHour" if scenario in MOOR else "LastBoatAcross" if scenario in BOATS else "CoastOnTwoCharts" if scenario in COAST else "WhereTheDeerWent" if scenario in FOREST else "LongWayHome" if "parcel" in scenario or "farm" in scenario or "pans" in scenario or scenario == "kept" else "BreadForTheRoad")
    var wild := world.get_node("Wildlife")
    wild.set("Active", false)
    for animal in wild.get_children(): animal.queue_free()

func wait_until(what: Callable, limit: int) -> bool:
    for i in limit:
        if what.call(): return true
        await tick(1)
    return what.call()
func done(id: String) -> bool: return world.call("Finished", id)
func part(name: String) -> Node3D: return trail.find_child(name, true, false)

## Stand at a thing, look at it, and see what the key offers.
func stand(node: Node3D, aside := Vector3.ZERO) -> bool:
    keys([])
    var at_ := node.global_position + aside
    var d := node.global_position - at_ if aside != Vector3.ZERO else Vector3.FORWARD
    player.call("Teleport", at_ + Vector3.UP * .08, atan2(-d.x, -d.z))
    await tick(4)
    return await wait_until(func(): return player.get("OfferedNode") == node, 60)

func use(node: Node3D, aside := Vector3.ZERO) -> bool:
    if not check(node != null, "there is no such thing"): return false
    if not await stand(node, aside):
        return check(false, "at %s the key offers '%s' (%s) at %.1v" % [node.name, player.get("OfferedPrompt"), player.get("OfferedNode").name if player.get("OfferedNode") else "nothing", player.global_position])
    await press("use")
    await tick(22)
    return true
## Handles and levers are solid: one stands beside them.
func pull(name: String, aside := Vector3(0, 0, .9)) -> bool: return await use(part(name), part(name).global_basis * aside)

# ---- trail A -------------------------------------------------------------------------------------------------------
## Bricks in the door: a wrong print swings open again, the right one stays, and there is a loaf.
func loaf() -> bool:
    var bricks := part("Firebricks")
    await pull("PressDoor", Vector3.ZERO)
    check(await wait_until(func(): return not trail.get("_pressing"), 200) and not done("trail_a1"), "a wrong print")
    # half, wheat, stalk -> stalk, half, wheat
    await use(bricks.get_node("Place3"))
    await use(bricks.get_node("Place1"))
    check(Array(bricks.get("Holds")) == [0, 2, 1], "swapped: %s" % [bricks.get("Holds")])
    await use(bricks.get_node("Place2"))
    check(player.get("OfferedPrompt") == "Put it back", "in the hand: '%s'" % player.get("OfferedPrompt"))
    await use(bricks.get_node("Place3"))
    check(Array(bricks.get("Holds")) == [0, 1, 2], "in order: %s" % [bricks.get("Holds")])
    await pull("PressDoor", Vector3.ZERO)
    check(await wait_until(func(): return done("trail_a1"), 200), "solved")
    await tick(10)
    var gift := trail.get_node_or_null("trail_a1_gift") as Node3D
    if not check(gift != null, "a loaf"): return false
    await stand(gift, trail.get_node("OvenLook").global_position - gift.global_position)
    await press("use")
    await tick(20)
    check(not is_instance_valid(gift) or gift.is_queued_for_deletion(), "taken: '%s'" % player.get("OfferedPrompt"))
    return check(part("Hub").visible, "and the hub lies on the signpost")

## Without the hub nothing rolls, but the cradle can be looked at.
func nohub() -> bool:
    check(not part("Hub").visible, "no hub yet")
    return check(await use(part("NoHub")), "a word about it")

func sign() -> bool:
    var turn := func(n: int, times: int):
        for i in times: await pull("Crank%d" % n)
    await use(part("RollHub"))
    check(await wait_until(func(): return not trail.get("_rolling"), 400) and not done("trail_a2"), "off the end of the arm")
    await turn.call(3, 1)
    await use(part("RollHub"))
    check(await wait_until(func(): return not trail.get("_rolling"), 400) and not done("trail_a2"), "down the arm, but nothing opens")
    await turn.call(1, 3)
    await turn.call(2, 5)
    check(Array(trail.get("_bearing")) == [0, 3, 1], "turned: %s" % [trail.get("_bearing")])
    await tick(40)
    # The arrows point along the tracks: to the oak and to the barrow.
    for i in 2:
        var ahead: Vector3 = part("Pointer%d" % (i + 1)).global_basis.x
        var there := (Vector3(668, 0, 768) if i == 0 else Vector3(474, 0, 706)) - Vector3(547, 0, 775)
        check(ahead.angle_to(there.normalized()) < .1, "arrow %d is off by %.0f degrees" % [i + 1, rad_to_deg(ahead.angle_to(there.normalized()))])
    await use(part("RollHub"))
    check(await wait_until(func(): return done("trail_a2"), 400), "solved")
    return check(part("RampPlate").visible, "and the ramp is at the toll house")

## The chimes let the boots down, in the same visit.
func chimes() -> bool:
    check(await use(part("OakLook")), "the boots are tied up")
    for i in 3:
        world.get_node("HomeMeadows/OakLatch").call("Set", true)
    await tick(30)
    check(trail.get("_rung"), "they come down")
    check(await wait_until(func(): return trail.get("_dance") < 0., 400), "they dance")
    return check(Array(trail.get("_soles")).all(func(s): return s.visible) if trail.get("_soles") is Array else true, "six prints")

func count() -> bool:
    await use(part("OakCord"))
    check(trail.get("_dance") >= 0., "the boots dance")
    check(await wait_until(func(): return trail.get("_dance") < 0., 400), "and rest")
    for i in 3: await pull("OakStamp")
    await tick(80)
    check(not done("trail_a3"), "three stamps alone do not do it")
    for i in 3: await pull("OakStamp")
    check(trail.get("_count") == 0, "the sixth wipes: %d" % trail.get("_count"))
    for i in 4: await pull("OakCrank")
    check(trail.get("_turn") == 0, "paired: %d" % trail.get("_turn"))
    await tick(80)
    check(not done("trail_a3"), "nor the pairs alone")
    for i in 3: await pull("OakStamp")
    check(await wait_until(func(): return done("trail_a3"), 120), "solved")
    await tick(60)
    return check(part("SpacerPlate").visible, "the strip lies in the cart")

func bench() -> bool:
    var seats := part("Hollows")
    await use(seats.get_node("Place2"))
    check(player.get("Seated"), "one can sit down at once")
    await tick(150)
    await press("move_forward")
    await tick(4, ["move_forward"])
    await tick(30, [])
    check(state() == MOVE and not done("trail_a4"), "and get up again, state %d" % state())
    for pair in [[6, 4], [7, 5]]:
        await use(seats.get_node("Place%d" % pair[0]))
        await use(seats.get_node("Place%d" % pair[1]))
    check(Array(seats.get("Holds")) == [-1, -1, -1, 0, 1, -1, -1], "the jars: %s" % [seats.get("Holds")])
    await use(seats.get_node("Place1"))
    await tick(130)
    check(not done("trail_a4"), "the armrest is still in the way")
    await tick(4, ["move_forward"])
    await tick(30, [])
    for i in 2: await pull("ArmrestCrank")
    await use(seats.get_node("Place3"))
    check(await wait_until(func(): return done("trail_a4"), 200), "solved")
    await tick(4, ["move_forward"])
    await tick(30, [])
    return check(state() == MOVE and player.is_on_floor(), "on the feet again at %.1v" % player.global_position)

func cargo(kind: int, near: Vector3) -> Node3D:
    var best: Node3D = null
    for one in get_nodes_in_group("cargo"):
        if one.get("Kind") == kind and not one.get("Fixed") and (best == null or one.global_position.distance_to(near) < best.global_position.distance_to(near)): best = one
    return best

## Lifts it, carries it here and puts it down.
func carry(thing: Node3D, from: Vector3, toward: Vector3) -> bool:
    keys([])
    var side := Vector3(.8, 0, 0)
    player.call("Teleport", thing.global_position + side + Vector3.UP * .1, 0.)
    look(thing.global_position)
    await tick(12, ["move_forward"])
    await tick(2, [])
    look(thing.global_position)
    if not check(player.get("OfferedNode") == thing, "to lift: '%s'" % player.get("OfferedPrompt")): return false
    await press("use")
    await tick(80)
    var d := toward - from
    # A few steps towards the place, so that the hero looks at it.
    player.set("global_position", from + Vector3.UP * .1)
    for i in 60:
        look(toward)
        await tick(1, ["move_forward"])
        if flat(player.global_position, toward) < .95: break
    await tick(8, [])
    await press("use")
    await tick(80)
    return check(thing.global_position.distance_to(toward) < 1., "put down at %.2v, wanted %.2v" % [thing.global_position, toward])

func carts() -> bool:
    var bank: Transform3D = trail.get("_bank")
    var low: Node3D = trail.get("_up")
    var high: Node3D = trail.get("_down")
    var iron := cargo(4, bank.origin)
    var stone := cargo(2, bank.origin)
    await pull("CartLeverLow")
    check(trail.get("_run") == 0, "the catch holds")
    # Thrown down the cliff, it comes back.
    var home := iron.global_position
    iron.global_position = bank * Vector3(-14, 6, 0)
    iron.call("Fall")
    check(await wait_until(func(): return iron.global_position.y < home.y - 4., 300), "down the cliff: %.1v" % iron.global_position)
    check(await wait_until(func(): return iron.global_position.distance_to(home) < .3, 500), "and back again: %.1v" % iron.global_position)
    # The stone alone is too light for the catch.
    await carry(stone, high.global_position + bank.basis * Vector3(1.9, 0, .1), high.global_position)
    await tick(20)
    await stand(part("CartLeverTop"), part("CartLeverTop").global_basis * Vector3(0, 0, .9))
    check(high.get("Load") == 2, "two on the upper cart: %d" % high.get("Load"))
    await pull("CartLeverTop")
    check(trail.get("_run") == 0, "and it still holds")
    await carry(iron, high.global_position + bank.basis * Vector3(1.9, 0, -.1), high.global_position + bank.basis * Vector3(-.2, 0, 0))
    await tick(20)
    await stand(part("CartLeverTop"), part("CartLeverTop").global_basis * Vector3(0, 0, .9))
    check(high.get("Load") == 6, "six: %d" % high.get("Load"))
    await pull("CartLeverTop")
    check(await wait_until(func(): return trail.get("_run") == 3, 300), "much too fast")
    check(await wait_until(func(): return trail.get("_run") == 0, 500) and not done("trail_a5"), "and back again")
    await tick(20)
    check(high.get("Load") == 6 and low.get("Load") == 1, "with everything on them: %d and %d" % [high.get("Load"), low.get("Load")])
    await carry(stone, low.global_position + bank.basis * Vector3(-1.9, -.62, .2), low.global_position + bank.basis * Vector3(.0, 0, .1))
    await tick(20)
    check(high.get("Load") == 4 and low.get("Load") == 3, "four against three: %d and %d" % [high.get("Load"), low.get("Load")])
    await pull("CartLeverLow")
    check(await wait_until(func(): return done("trail_a5"), 900), "solved")
    check(part("BrakeShoe").visible, "the shoe is at the toll house")
    # On foot from the camp up the steps to the box.
    var to := func(x: float, z: float) -> Vector3: return bank * Vector3(x, 0, z)
    var a: Vector3 = to.call(12.6, 8.)
    await put(a.x, a.z, to.call(13.1, 3))
    await walk(to.call(13.1, 6.4), 300, .3)
    await walk(to.call(13.1, 1.2), 400, .4)
    return check(absf(player.global_position.y - (bank * Vector3(0, 4.05, 0)).y) < .2, "up the steps: %.1v" % player.global_position)

func toll() -> bool:
    var at_: Transform3D = trail.get("_toll")
    var cart: Node3D = trail.get("_cart")
    var iron := cargo(4, at_.origin)
    var way := func() -> float: return trail.get("_along")
    var stage := func() -> int: return trail.get("_stage")
    # Empty it goes as far as the first bar and waits there.
    await pull("CartRelease", Vector3(0, 0, .8))
    check(await wait_until(func(): return way.call() > -2.65, 400), "to the first bar")
    await tick(60)
    check(stage.call() == 1, "which stays shut, stage %d" % stage.call())
    await pull("CartRelease", Vector3(0, 0, .8))
    check(await wait_until(func(): return stage.call() == 0, 300), "wound back")
    await carry(iron, at_ * Vector3(1.5, .46, -7.3), cart.global_position + at_.basis * Vector3(.3, 0, .55))
    await tick(20)
    check(cart.get("Load") == 4, "iron on board: %d" % cart.get("Load"))
    await pull("CartRelease", Vector3(0, 0, .8))
    # Along the walk beside it, and on.
    await walk(at_ * Vector3(1.6, 0, -4), 300, .3)
    check(await wait_until(func(): return way.call() > -2.65, 400), "at the first bar with the iron")
    await tick(40)
    check(stage.call() == 1, "four is not enough")
    await walk(at_ * Vector3(1.6, 0, -2.9), 200, .25)
    await walk(at_ * Vector3(.2, 0, -3.1), 200, .3)
    check(await wait_until(func(): return stage.call() == 2, 200), "seven: load %d at %.1v" % [trail.get("TollLoad"), at_.affine_inverse() * player.global_position])
    check(await wait_until(func(): return way.call() > 2.15, 500), "to the second bar")
    var here := at_.affine_inverse() * player.global_position
    check(absf(here.x) < .9 and here.y > .4, "the hero came along: %.1v" % here)
    await tick(50)
    check(stage.call() == 2, "seven is too much here")
    await walk(at_ * Vector3(1.7, 0, 2), 200, .3)
    check(await wait_until(func(): return stage.call() == 3, 200), "four: %d" % trail.get("TollLoad"))
    await stand(part("CartBrake"), part("CartBrake").global_basis * Vector3(0, 0, .8))
    check(await wait_until(func(): return way.call() > 7.7, 900), "it rocks")
    await press("use")
    check(stage.call() == 3 and not done("trail_a6"), "too late")
    check(await wait_until(func(): return absf(way.call() - 6.6) < .3 and trail.get("_pinch") <= 0., 900), "in the hollow")
    await press("use")
    await tick(4)
    if not check(done("trail_a6"), "solved, at %.1f" % way.call()): return false
    return check(await wait_until(func(): return not part("Drum").visible, 1300), "the drum has arrived")

## Nothing has been found yet: the ramp, the seats and the shoe are missing, and everything says so.
func tollbare() -> bool:
    var at_: Transform3D = trail.get("_toll")
    check(not part("RampPlate").visible and not part("SpacerPlate").visible and not part("BrakeShoe").visible, "three things are missing")
    await pull("CartRelease", Vector3(0, 0, .8))
    await tick(80)
    check(trail.get("_stage") == 0, "it does not get over the kerb")
    await walk(at_ * Vector3(1.5, 0, -7.6), 200, .25)
    await walk(at_ * Vector3(.0, 0, -7.9), 200, .3)
    await tick(40)
    return check(trail.get("TollLoad") == 1, "on board the hero counts as one: %d at %.1v" % [trail.get("TollLoad"), at_.affine_inverse() * player.global_position])

## After a rest everything is as it was left.
func again() -> bool:
    var at_: Transform3D = trail.get("_toll")
    check(absf(part("OvenDoor").rotation.y) > 3.1, "the oven door is shut")
    check(not part("Hub").visible and not part("Drum").visible, "hub and drum are gone")
    check(trail.get("_way") == 1. and trail.get("_stage") == 4, "carts %.1f, toll %d" % [trail.get("_way"), trail.get("_stage")])
    for post in get_nodes_in_group("trail_post"): if post.get("Emblem") == "fork": check(post.get("Awake"), "%s shines" % post.name)
    # Through the weighbridge on foot.
    var start := at_ * Vector3(1.7, 0, -9.8)
    await put(start.x, start.z, at_ * Vector3(1.7, 0, 0))
    var a := at_ * Vector3(4.6, 0, -7.4)
    await put(a.x, a.z, at_ * Vector3(1.7, 0, -7.4))
    for p in [[1.7, -7.4], [1.7, 7.4], [5.2, 7.6]]: await walk(at_ * Vector3(p[0], 0, p[1]), 500, .5)
    var here := at_.affine_inverse() * player.global_position
    return check(flat(here, Vector3(5.2, 0, 7.6)) < 1., "along the walk and down: %.1v" % here)

# ---- trail B -------------------------------------------------------------------------------------------------------
func finder() -> bool:
    await pull("FinderPin", Vector3.ZERO)
    check(not done("trail_b1"), "the pin is stuck")
    for i in 2: await pull("FinderSlide", Vector3.ZERO)
    check(trail.get("_notch") == 3, "pushed to %d" % trail.get("_notch"))
    await pull("FinderPin", Vector3.ZERO)
    check(not done("trail_b1"), "still upside down")
    await pull("FinderFlip", Vector3.ZERO)
    await tick(60)
    # The rings lie over the three pictures: the frame stands at its notch, the right way up.
    check(absf(trail.get("_slide").position.x - .42) < .01 and absf(trail.get("_cloth").rotation.x) < .02, "frame at %.2f, turned %.2f" % [trail.get("_slide").position.x, trail.get("_cloth").rotation.x])
    await pull("FinderPin", Vector3.ZERO)
    check(done("trail_b1"), "solved")
    var box: Node3D = world.get_node("Finds/RidgeCoffer")
    player.call("Teleport", box.global_position + box.global_basis.z * 1.2 + Vector3.UP * .4, 0.)
    await tick(40)
    return check(player.get("OfferedPrompt") == "Open", "the old chest can still be opened: '%s'" % player.get("OfferedPrompt"))

func vane() -> bool:
    var top: Transform3D = trail.get("_skerry")
    await pull("VaneCrank")
    await pull("VanePin", Vector3(0, 0, .8))
    check(not trail.get("_pinned") and trail.get("_aim") == 0, "it springs back: %d" % trail.get("_aim"))
    for i in 3: await pull("VaneCrank")
    await tick(50)
    # The fork points at the empty socket.
    var ahead: Vector3 = part("SeventhVane").global_basis.x
    check(ahead.angle_to(Vector3(cos(3 * TAU / 7 + .3), 0, sin(3 * TAU / 7 + .3))) < .05, "the fork points into the gap")
    await pull("VanePin", Vector3(0, 0, .8))
    check(trail.get("_pinned") and part("ClothTail").visible, "a cloth in the plume")
    # Into the vent, and up.
    var vent := top * Vector3(-2.6, 0, 0)
    await put(vent.x + 2.4, vent.z, vent)
    for i in 1500:
        if done("trail_b2"): break
        look(vent if flat(player.global_position, vent) > .5 else player.global_position + player.get("Facing"))
        await tick(1, ["move_forward", "jump"] if state() in [MOVE, AIR] and i % 5 < 2 else ["move_forward"])
    keys([])
    return check(done("trail_b2"), "solved at %.1v" % player.global_position)

## A shot at the feather, with the bow.
func shoot_feather(name: String):
    var feather := part(name)
    await equip(BOW)
    await shoot(feather.global_position)
    await tick(50)

func litlamps() -> bool:
    check(await wait_until(func(): return trail.get("_lit"), 60) == false, "from far away nothing happens")
    await stand(part("MaskLever"), part("MaskLever").global_basis * Vector3(0, 0, .8))
    check(trail.get("_lit"), "the lamps have been lit long ago")
    await use(part("PullRing"))
    check(not done("trail_b3"), "the ring is stuck")
    for i in 3: await pull("MaskLever", Vector3(0, 0, .8))
    check(trail.get("_farSlide") == 3, "the heads: %d" % trail.get("_farSlide"))
    var shots := 0
    while trail.get("_nearTurn") != 4 and shots < 8:
        await put(281.4, 566.6, part("MaskFeather").global_position)
        await shoot_feather("MaskFeather")
        shots += 1
    check(trail.get("_nearTurn") == 4 and shots <= 4, "the wing: %d after %d shots" % [trail.get("_nearTurn"), shots])
    await tick(60)
    var near: Node3D = trail.get("_near")
    var far: Node3D = trail.get("_far")
    check(Vector2(near.position.x - far.position.x, near.position.y - far.position.y).length() < .03, "one head: %.2v and %.2v" % [near.position, far.position])
    await use(part("PullRing"))
    return check(done("trail_b3"), "solved")

## With cold lamps there is nothing to read.
func shadow() -> bool:
    await stand(part("WallLook"))
    check(not trail.get("_lit") and not trail.get("_near").visible, "no shadow")
    check(player.get("OfferedPrompt") == "Look at it", "'%s'" % player.get("OfferedPrompt"))
    for i in 2: world.get_node("HighCliffs/Lamp%d" % (i + 1)).call("Ignite")
    await tick(90)
    return check(trail.get("_lit") and trail.get("_near").visible, "both lamps burn, and there are shadows")

func notoy() -> bool:
    check(not part("Reel").visible, "no reel")
    await pull("ToyCrank", Vector3(0, 0, .8))
    return check(trail.get("_flight") < 0., "it does not fly")

func toy() -> bool:
    check(part("Reel").visible, "the reel is on the stand")
    var fly := func(): 
        await pull("ToyCrank", Vector3(0, 0, .8))
        await wait_until(func(): return trail.get("_flight") < 0., 900)
    await fly.call()
    check(not done("trail_b4") and trail.get("_fail") == 1, "torn at the first: %d" % trail.get("_fail"))
    await pull("ToyTab1", Vector3.ZERO)
    await fly.call()
    check(trail.get("_fail") == 2, "at the second: %d" % trail.get("_fail"))
    await pull("ToyTab2", Vector3.ZERO)
    await fly.call()
    check(trail.get("_fail") == 3, "at the third: %d" % trail.get("_fail"))
    await pull("ToyTab3", Vector3.ZERO)
    await fly.call()
    check(done("trail_b4"), "solved")
    # The run-up for the great leap is free.
    player.call("Teleport", Vector3(190, 66.3, 505), PI / 2)
    await tick(10)
    await walk(Vector3(180, 0, 505), 400, .6)
    return check(flat(player.global_position, Vector3(180, 0, 505)) < 1., "to the tongue: %.1v" % player.global_position)

func recall():
    await tick(2, ["throw_weapon"])
    for i in 260:
        await tick(1, [])
        if not player.get("WeaponAway"): break
    await tick(30)

## From the rail it only rings against the iron. From the plank, called home through both lines, they part.
func crane() -> bool:
    var lines := [part("CraneLine1"), part("CraneLine2")]
    var plank := Vector3(208.4, 0, 690.4)
    plank.y = world.call("HeightAt", plank.x, plank.z) + 1.45
    await put(220.2, 691.6, plank)
    await hurl(AXE, plank)
    check(not lines[0].get("Cut") and not lines[1].get("Cut"), "iron on this side")
    await put(214.2, 684.6, plank)
    await equip(AXE)
    for i in 40:
        var d: Vector3 = plank - player.get("EyePosition")
        camera.call("SetYaw", atan2(-d.x, -d.z))
        camera.call("SetPitch", atan2(d.y, Vector2(d.x, d.z).length()))
        await tick(1, ["throw_weapon"])
    await tick(60, [])
    check(player.get("WeaponAway"), "it sticks in the plank")
    await route([[218, 687], [220.2, 691.6]], "to the second mark", .35)
    await recall()
    check(lines[0].get("Cut") and lines[1].get("Cut"), "both lines: %s, %s" % [lines[0].get("Cut"), lines[1].get("Cut")])
    return check(done("trail_b5"), "solved")

## With both cams the crane carries somebody to the shore and back.
func hoist() -> bool:
    var lift := part("BaggageHoist")
    var deck: Node3D = lift.get_node("Deck")
    if not check(lift != null, "it is there"): return false
    player.call("Teleport", Vector3(217.8, 0, 689.4) + Vector3.UP * (world.call("HeightAt", 217.8, 689.4) + .2), 0.)
    await tick(20)
    await route([[217.4, 692.6], [217.4, 697.2]], "onto the landing", .4)
    check(absf(player.global_position.y - 74.3) < .25, "on its planks: %.1v" % player.global_position)
    # It waits below: the stone calls it.
    lift.call("Go", true)
    check(await wait_until(func(): return not lift.get("Moving"), 2200) and lift.get("Place") > .99, "up it comes")
    await walk(Vector3(217.4, 0, 700.4), 300, .4)
    check(await wait_until(func(): return lift.get("Moving"), 200), "it feels the hero")
    var worst := 0.
    for i in 2200:
        await tick(1)
        worst = maxf(worst, absf(player.global_position.y - deck.global_position.y))
        if not lift.get("Moving"): break
    check(worst < .3 and lift.get("Place") < .01, "down with it, at most %.2f m apart" % worst)
    await walk(Vector3(217.4, 0, 720.4), 300, .5)
    return check(player.is_on_floor() and player.global_position.z > 719.5, "off at the shore: %.1v" % player.global_position)

func nomail() -> bool:
    await pull("KiteLever", Vector3(0, 0, .8))
    return check(trail.get("_kiteWay") < 0., "without its parts it stays")

func mail() -> bool:
    var fly := func():
        await pull("KiteLever", Vector3(0, 0, .8))
        await wait_until(func(): return trail.get("_kiteWay") < 0., 900)
    await fly.call()
    check(trail.get("_load") == 4 and not trail.get("_out"), "four: too heavy")
    await pull("LetterBag", Vector3.ZERO)
    await fly.call()
    check(trail.get("_load") == 3 and not trail.get("_out"), "three: too low")
    await pull("StoneBag", Vector3.ZERO)
    await fly.call()
    check(trail.get("_load") == 1 and not trail.get("_out"), "one: too light")
    await pull("LetterBag", Vector3.ZERO)
    await fly.call()
    check(trail.get("_load") == 2 and trail.get("_out"), "two: over it goes")
    # Up the step, over the wall and after it.
    await tick(5)
    player.call("Teleport", Vector3(259.6, 55.2, 644.8), 0.)
    await tick(10)
    await walk(Vector3(262.6, 0, 644.8), 300, .35)
    check(player.global_position.y > 55.9, "on the plank: %.1v" % player.global_position)
    var goal := Vector3(269.4, 49.5, 657.4)
    check(await fly_to(goal, 1.6), "a landing on the platform: %.1v, state %d" % [player.global_position, state()])
    check(player.global_position.y > 49., "on it, not under it: %.1v" % player.global_position)
    await stand(part("Cleat"))
    await press("use")
    check(await wait_until(func(): return done("trail_b6"), 500), "solved")
    # And back up with the wind.
    await tick(20)
    var wind := part("MailWind")
    return check(await ride_up(wind.global_position, 58.5, Vector3(259.4, 55, 645)), "up to the forecourt again: %.1v, state %d" % [player.global_position, state()])

## Runs, leaps, opens the glider and lets go above the goal.
func fly_to(goal: Vector3, near: float) -> bool:
    var up := false
    for i in 900:
        var here := player.global_position
        var far := flat(here, goal)
        look(goal)
        var push := ["move_forward"]
        if player.is_on_floor():
            if up: break
            if i > 4 and i % 12 < 2: push.append("jump")
        else:
            up = true
            if state() == AIR and player.velocity.y < 0. and far > near + 1. and i % 4 == 0: push.append("jump")
            elif state() == GLIDE and far < near * .6: push = ["jump"] if i % 4 == 0 else []
            elif far < near * .6: push = []
        await tick(1, push)
    keys([])
    await tick(20)
    return player.is_on_floor() and flat(player.global_position, goal) < near + .6

## Into a rising wind, up to this height, and over to the goal.
func ride_up(wind: Vector3, height: float, goal: Vector3) -> bool:
    var up := false
    for i in 2400:
        var here := player.global_position
        up = up or here.y > height
        var to := goal if up else wind
        var push := ["move_forward"]
        if player.is_on_floor():
            if up: break
            if i % 14 < 2: push.append("jump")
        elif state() == AIR and i % 4 == 0 and not (up and flat(here, goal) < 1.5): push.append("jump")
        elif state() == GLIDE and up and flat(here, goal) < 1.2: push = ["jump"] if i % 4 == 0 else []
        if not up and flat(here, wind) < .7: look(here + player.get("Facing"))
        else: look(to)
        await tick(1, push)
    keys([])
    await tick(30)
    return player.is_on_floor() and flat(player.global_position, goal) < 5. and absf(player.global_position.y - goal.y) < 3.

# ---- the crossing ---------------------------------------------------------------------------------------------------
func noparcel() -> bool:
    check(not trail.get("_drum").visible, "no drum yet")
    await pull("CartLeverTop", Vector3(0, 0, .85))
    await tick(60)
    return check(trail.get("_way") == 0., "the cart stays")

func parcel() -> bool:
    check(trail.get("_drum").visible, "the drum is on the axle")
    var way := func() -> float: return trail.get("_way")
    # Over the peg: nothing rises.
    await pull("PegLever", Vector3(0, 0, .85))
    check(trail.get("_over"), "over the peg")
    await pull("CartLeverTop", Vector3(0, 0, .85))
    check(await wait_until(func(): return way.call() == 1., 400), "down it rolls")
    await tick(60)
    check(trail.get("_raised") == 0., "and the loop stays in the grass")
    await pull("CartLeverLow", Vector3(0, 0, .85))
    check(await wait_until(func(): return way.call() == 0., 400), "and up again")
    await pull("PegLever", Vector3(0, 0, .85))
    await pull("CartLeverTop", Vector3(0, 0, .85))
    check(await wait_until(func(): return trail.get("_raised") > .98, 500), "under the peg the loop rises: %.2f" % trail.get("_raised"))
    # Up the back of the ramp, over its floor, and through.
    var loop: Vector3 = part("Loop").global_position
    await put(363.8, 665.6, Vector3(363.8, 0, 660))
    var ground := player.global_position.y
    for i in 1500:
        look(Vector3(363.8, 0, 650))
        await tick(1, ["move_forward"])
        if player.is_on_floor() and player.global_position.y > ground + 7.5: break
    keys([])
    check(player.global_position.y > ground + 7.5, "on the ramp: %.1v, state %d" % [player.global_position, state()])
    await tick(20)
    var bag := false
    for i in 700:
        var here := player.global_position
        look(Vector3(loop.x, 0, loop.z - 8))
        var push := ["move_forward"]
        if player.is_on_floor():
            if here.y < ground + 3.: break
            if here.z < 661.6: push.append("jump")
        elif state() == AIR and player.velocity.y < 0. and i % 4 == 0 and here.y > ground + 2.: push.append("jump")
        await tick(1, push)
        bag = bag or trail.get("_free")
    keys([])
    check(bag, "through the loop, and the bag is free: %.1v" % player.global_position)
    # The low groove lets it sink. Then once more, and over the peg.
    await tick(100)
    await pull("CartLeverLow", Vector3(0, 0, .85))
    check(await wait_until(func(): return way.call() == 0., 500) and not done("trail_j1"), "back the low way: nothing")
    await pull("CartLeverTop", Vector3(0, 0, .85))
    await wait_until(func(): return trail.get("_raised") > .98, 500)
    await tick(20)
    await pull("PegLever", Vector3(0, 0, .85))
    await tick(40)
    check(trail.get("_raised") > .98, "the loop stays up while the line is laid over: %.2f" % trail.get("_raised"))
    await pull("CartLeverLow", Vector3(0, 0, .85))
    check(await wait_until(func(): return done("trail_j1"), 500), "solved")
    await tick(10)
    var wind := part("CliffWind")
    return check(await ride_up(wind.global_position, 53.5, Vector3(347, 51, 652)), "with the wind up the cliff: %.1v, state %d" % [player.global_position, state()])

func againb() -> bool:
    check(trail.get("_upright") and trail.get("_notch") == 3 and trail.get("_pinned"), "frame and vane")
    check(part("BaggageHoist") != null and part("MailWind") != null, "hoist and wind")
    check(not trail.get("_letterBag").visible and not trail.get("_stoneBag").visible, "the kite is empty")
    var home: Node3D = world.get_node("LongWayHome")
    check(home.get("_letter").visible and home.find_child("CliffWind", true, false) != null, "the letter, and the wind at the cliff")
    for post in get_nodes_in_group("trail_post"): if post.get("Emblem") == "feather": check(post.get("Awake"), "%s shines" % post.name)
    # The toy glider shows its way by itself.
    player.call("Teleport", Vector3(189, 66.3, 504), 0.)
    return check(await wait_until(func(): return trail.get("_flight") > 0., 700), "the toy flies again")

# ---- trail C -------------------------------------------------------------------------------------------------------
func table() -> bool:
    # Noon stands over the table, and the cup on the left: in the light.
    await pull("PressCup", Vector3.ZERO)
    check(not trail.get("_marks")[0].visible, "in the light it leaves no mark")
    for i in 3:
        while trail.get("_cupAt") != 2 - trail.get("_hour"):
            await pull("MoveCup", Vector3.ZERO)
            await tick(20)
        await tick(30)
        await pull("PressCup", Vector3.ZERO)
        await tick(30)
        if i < 2: await pull("MoveSun", Vector3.ZERO)
    return check(done("trail_c1"), "solved")

func circle_() -> bool:
    await pull("Peg3", Vector3.ZERO)
    check(not done("trail_c2"), "the right peg alone does nothing")
    for i in 9: await pull("DialCrank")
    check(trail.get("_shift") == 0, "turned: %d" % trail.get("_shift"))
    await tick(50)
    # Every small stone stands before its big one: the three low ones too.
    await pull("Peg8", Vector3.ZERO)
    check(not done("trail_c2"), "a wrong peg springs back")
    await pull("Peg3", Vector3.ZERO)
    check(done("trail_c2"), "solved")
    await tick(120)
    return check(part("ThreeSlits").global_position.y > trail.get("_circle").origin.y - .1, "the frame has risen: %.2f" % part("ThreeSlits").global_position.y)

func nopeat() -> bool:
    check(part("Band").visible and not part("SlitFrame").visible, "the strip hangs there, the slits are missing")
    await stand(part("TurnStrip"))
    return check(player.get("OfferedPrompt") == "Look at it", "nothing to turn: '%s'" % player.get("OfferedPrompt"))

func peat() -> bool:
    await pull("FoldStrip", Vector3.ZERO)
    await tick(40)
    check(not trail.get("_bootShape").visible, "folded the wrong way: no picture")
    await pull("PressHeel", Vector3.ZERO)
    await pull("PressToe", Vector3.ZERO)
    check(not done("trail_c3"), "and nothing to print")
    await pull("FoldStrip", Vector3.ZERO)
    await pull("TurnStrip", Vector3.ZERO)
    for i in 3: await pull("SlideStrip", Vector3.ZERO)
    await pull("FoldStrip", Vector3.ZERO)
    await tick(60)
    check(trail.get("_bootShape").visible, "a boot: slide %d, turned %s" % [trail.get("_slide"), trail.get("_turned")])
    await pull("PressToe", Vector3.ZERO)
    check(not done("trail_c3"), "toe first")
    await tick(110)
    await pull("PressHeel", Vector3.ZERO)
    await pull("PressToe", Vector3.ZERO)
    return check(done("trail_c3"), "solved")

## The dry line gives way to an axe. Then the rollers.
func garden() -> bool:
    var tie: Node3D = part("BedTie")
    await stand(part("Roll1"))
    check(player.get("OfferedNode") != part("Roll1"), "under the lid nothing turns")
    await equip(AXE)
    for i in 6:
        if tie.get("Cut"): break
        var side: Vector3 = trail.get("_bedAt").basis * Vector3(0, 0, 1.1)
        player.call("Teleport", tie.global_position + side + Vector3.UP * .1, 0.)
        look(tie.global_position)
        await tick(5, ["move_forward"])
        await tick(2, ["attack"])
        await tick(50, [])
    check(tie.get("Cut"), "the tie is cut")
    await tick(90)
    await pull("LidLever", Vector3(0, 0, .85))
    check(await wait_until(func(): return not trail.get("_pressingBed"), 300) and not done("trail_c4"), "a wrong print")
    var want := [0, 1, 3]
    for r in 3:
        while trail.get("_faces")[r] != want[r]: await pull("Roll%d" % (r + 1), Vector3.ZERO)
    check(Array(trail.get("_faces")) == want, "rolled: %s" % [trail.get("_faces")])
    await pull("LidLever", Vector3(0, 0, .85))
    return check(await wait_until(func(): return done("trail_c4"), 300), "solved")

## One throw through all three sleeves, as soon as the middle one hangs right.
func late() -> bool:
    var spot: Vector3 = trail.get("_laneAt")
    var last: Vector3 = part("Sleeve3").global_position
    var throw_ := func():
        player.call("Teleport", spot + Vector3.UP * .1, 0.)
        await tick(20)
        await hurl(SPEAR, last)
    await throw_.call()
    check(not done("trail_c5"), "one of them hangs too low")
    for i in 3: await pull("SledWindlass")
    check(trail.get("_haul") == 3, "hauled: %d" % trail.get("_haul"))
    await tick(120)
    for i in 3:
        if done("trail_c5"): break
        await throw_.call()
    check(done("trail_c5"), "solved, %d struck" % trail.get("_lane").get("Struck"))
    await tick(260)
    return check(part("LateStone").global_position.y > world.call("HeightAt", 275., 243.) - .2, "the late stone is up")

func slab(i: int) -> Vector3: return trail.get("_boardAt") * Vector3((i % 3 - 1) * 1.42, 0, (i / 3 - 1) * 1.42)
func noboard() -> bool:
    player.call("Teleport", slab(5) + Vector3.UP * .1, 0.)
    await tick(30)
    return check(trail.get("_walked") == 0, "without the second piece the slabs hold: %d" % trail.get("_walked"))

func board() -> bool:
    var stone := cargo(2, slab(5))
    player.call("Teleport", slab(8) + Vector3(0, .1, 0), 0.)
    await tick(20)
    # A wrong turn on the way: everything comes up again.
    await route([[slab(5).x, slab(5).z], [slab(4).x, slab(4).z], [slab(1).x, slab(1).z]], "a wrong way", .15)
    await tick(10)
    check(trail.get("_walked") == 0, "back again: %d" % trail.get("_walked"))
    await route([[slab(5).x + 3.2, slab(5).z]], "off the board", .3)
    await route([[slab(5).x, slab(5).z], [slab(4).x, slab(4).z], [slab(3).x, slab(3).z], [slab(6).x, slab(6).z]], "the right way", .15)
    await tick(10)
    check(trail.get("_walked") == 4, "all four are down: %d" % trail.get("_walked"))
    await stand(part("SpringRing"))
    await tick(50)
    await press("use")
    await tick(10)
    check(not done("trail_c6") and trail.get("_walked") == 0, "without a weight the last one comes up")
    # With the stone in the hands, and put down on the last slab.
    player.call("Teleport", stone.global_position + Vector3(.8, .1, 0), 0.)
    look(stone.global_position)
    await tick(10, ["move_forward"])
    await tick(4, [])
    await press("use")
    await tick(80)
    check(state() == 22, "carrying, state %d" % state())
    await route([[slab(5).x + 3.4, slab(5).z]], "to the east side", .5)
    await route([[slab(5).x, slab(5).z], [slab(4).x, slab(4).z], [slab(3).x, slab(3).z]], "with the stone", .3)
    look(slab(6))
    await tick(6, ["move_forward"])
    await tick(10, [])
    await press("use")
    await tick(90)
    check(trail.get("_walked") == 4, "the stone counts as the last step: %d, stone at %.1v" % [trail.get("_walked"), stone.global_position - slab(6)])
    await stand(part("SpringRing"))
    await tick(60)
    await press("use")
    await tick(10)
    return check(done("trail_c6") and part("BogShutters").visible, "solved, and the shutters stand in the bog")

func againc() -> bool:
    check(trail.get("_plate").visible and part("BogShutters").visible and part("Spring").visible, "plate, shutters, spring")
    check(trail.get("_lidTurn") < -1.5 and trail.get("_walked") == 4, "lid open, board down")
    for post in get_nodes_in_group("trail_post"): if post.get("Emblem") == "hour": check(post.get("Awake"), "%s shines" % post.name)
    return true

# ---- trail E -------------------------------------------------------------------------------------------------------
func casts() -> bool:
    var row := part("Casts")
    await use(row.get_node("Place1"))
    await use(row.get_node("Place3"))
    check(not done("trail_e1"), "not yet: %s" % [row.get("Holds")])
    await use(row.get_node("Place2"))
    await use(row.get_node("Place3"))
    await tick(60)
    check(Array(row.get("Holds")) == [1, 0, 2], "in order: %s" % [row.get("Holds")])
    return check(done("trail_e1"), "solved")

func trunk() -> bool:
    await use(part("TrunkArm"))
    check(not done("trail_e2"), "the bolt holds")
    # Up on the tower.
    await stand(part("AntlerCrank"), part("AntlerCrank").global_basis * Vector3(0, 0, .9))
    check(player.global_position.y > 37., "on the roof: %.1v" % player.global_position)
    for i in 3: await pull("AntlerCrank")
    check(trail.get("_tine") == 1, "the antler: %d" % trail.get("_tine"))
    await tick(60)
    var tine: Vector3 = -part("Antler").global_basis.z
    var there := (part("FalseTrunk").global_position - part("Antler").global_position).slide(Vector3.UP).normalized()
    check(tine.angle_to(there) < .05, "it points at the false one")
    await use(part("TrunkArm"))
    check(done("trail_e2"), "solved")
    return check(await wait_until(func(): return part("FalseTrunk").rotation.y > 1.7, 200), "the screen swings away")

func mute() -> bool:
    await pull("Voice1", Vector3(0, 0, .8))
    return check(trail.get("_reply").size() == 0 if trail.get("_reply") is Array else true, "no calls, no voice")

## The bell asks over the river. The answer is the way home.
func reply() -> bool:
    await pull("Voice1", Vector3(0, 0, .8))
    check(not trail.get("_awake"), "nobody has asked")
    var bell: Node3D = world.get_node("MillWater/EchoBell")
    await put(772.4, 336.6, bell.global_position)
    await equip(BOW)
    await shoot(bell.global_position)
    check(await wait_until(func(): return trail.get("_awake"), 500), "the wall has heard the bell")
    for v in [2, 1, 3]: await pull("Voice%d" % v, Vector3(0, 0, .8))
    await tick(90)
    check(not done("trail_e3"), "the question is not the answer")
    for v in [1, 2, 3]: await pull("Voice%d" % v, Vector3(0, 0, .8))
    return check(done("trail_e3"), "solved")

## Whoever just pushes is seen. Whoever waits for the lid gets by.
func hunters() -> bool:
    await stand(part("PushDeer"), Vector3(0, 0, .8))
    var way := func() -> float: return trail.get("_preyWay")
    var seen := false
    for i in 900:
        if trail.get("_fled") > 0.:
            seen = true
            break
        if player.get("OfferedPrompt") == "Push the deer on" and i % 8 == 0: await press("use")
        else: await tick(1)
    check(seen, "in a hurry it is seen")
    check(await wait_until(func(): return way.call() == 0. and trail.get("_fled") <= 0., 300), "and runs back")
    for stop in 5:
        # Just after the lid has fallen.
        check(await wait_until(func(): return trail.call("Watches", stop), 400), "the eye %d opens" % (stop + 1))
        await wait_until(func(): return not trail.call("Watches", stop), 400)
        await tick(4)
        await press("use")
        check(await wait_until(func(): return way.call() == stop + 1. or trail.get("_fled") > 0., 200) and trail.get("_fled") <= 0., "past the eye %d" % (stop + 1))
        await tick(3)
    return check(done("trail_e4"), "solved")

func norings() -> bool:
    await stand(part("Cleats").get_node("Place1"))
    return check(player.get("OfferedPrompt") == "Look at it", "the box is shut: '%s'" % player.get("OfferedPrompt"))

func rings() -> bool:
    var cleats := part("Cleats")
    var spot: Vector3 = trail.get("_knotsAt")
    var last: Vector3 = trail.get("_level")[2]
    var throw_ := func():
        player.call("Teleport", spot + Vector3.UP * .1, 0.)
        await tick(20)
        await hurl(SPEAR, last)
    await throw_.call()
    check(not done("trail_e5"), "they hang at different heights")
    for pair in [[1, 3], [2, 3]]:
        await use(cleats.get_node("Place%d" % pair[0]))
        await use(cleats.get_node("Place%d" % pair[1]))
    check(Array(cleats.get("Holds")) == [2, 0, 1], "tied: %s" % [cleats.get("Holds")])
    await tick(140)
    for i in 3:
        if done("trail_e5"): break
        await throw_.call()
    return check(done("trail_e5"), "solved, %d struck" % trail.get("_rings").get("Struck"))

func nofence() -> bool:
    check(part("BranchScreen").visible and part("FenceBolt").visible, "a screen, and a bolt")
    await stand(part("FenceWalk"), part("FenceWalk").global_basis * Vector3(0, 0, .8))
    return check(player.get("OfferedPrompt") in ["Look at it", ""], "the lever is behind the screen: '%s'" % player.get("OfferedPrompt"))

func fence() -> bool:
    var walk := func():
        await pull("FenceWalk", Vector3(0, 0, .8))
        await wait_until(func(): return not trail.get("_walks"), 600)
        await tick(5)
    var turn_to := func(wish: int): while trail.get("_wish") != wish: await pull("FenceHandle")
    await turn_to.call(1)
    await walk.call()
    check(trail.get("_doeAt") == 0, "the big gate first: nobody moves")
    await turn_to.call(2)
    await walk.call()
    check(trail.get("_calfAt") == 1, "the little one is in")
    await walk.call()
    check(trail.get("_calfAt") == 2 and not done("trail_e6"), "and out, alone")
    await turn_to.call(0)
    await walk.call()
    check(trail.get("_calfAt") == 0, "back again")
    for wish in [2, 1, 2]:
        await turn_to.call(wish)
        await walk.call()
    return check(done("trail_e6"), "solved: calf %d, doe %d" % [trail.get("_calfAt"), trail.get("_doeAt")])

func againe() -> bool:
    check(trail.get("_template").visible and trail.get("_doeAt") == 2, "template and walkers")
    check(absf(part("FalseTrunk").rotation.y - 1.75) < .01 and not part("BranchScreen").visible, "the screen is open")
    var home: Node3D = world.get_node("LongWayHome")
    check(home.get("_relief").visible and home.get("_swing_") == 1., "the farm: board and plank")
    for post in get_nodes_in_group("trail_post"): if post.get("Emblem") == "split": check(post.get("Awake"), "%s shines" % post.name)
    return true

# ---- the farm --------------------------------------------------------------------------------------------------------
func nofarm() -> bool:
    check(part("Tracing").visible and not part("FarmDoe").visible, "a drawing, and nobody to walk")
    await stand(part("CalfFirst"), part("CalfFirst").global_basis * Vector3(0, 0, .8))
    return check(player.get("OfferedNode") != part("CalfFirst"), "nobody to send: '%s'" % player.get("OfferedPrompt"))

func farm() -> bool:
    var send := func(name: String):
        await pull(name, Vector3(0, 0, .8))
        await wait_until(func(): return trail.get("_march") == 0, 1500)
        await tick(5)
    var lay := func(what: String, from: int, to: int):
        await use(part(what).get_node("Place%d" % from))
        await use(part(what).get_node("Place%d" % to))
    await send.call("CalfFirst")
    check(trail.get("_end") == 0, "into the mud")
    for i in 3: await pull("PlanCrank")
    check(trail.get("_plan") == 0 and part("DryWay").visible, "the drawing: %d" % trail.get("_plan"))
    await send.call("CalfFirst")
    check(trail.get("_end") == 1, "the calf has nothing to walk on: %d" % trail.get("_end"))
    await lay.call("Planks", 4, 3)
    await send.call("CalfFirst")
    check(trail.get("_end") == 2, "the plank stays: %d" % trail.get("_end"))
    await lay.call("Staffs", 4, 3)
    await send.call("DoeFirst")
    check(trail.get("_end") == 4 and not done("trail_j2"), "the doe first: %d" % trail.get("_end"))
    await pull("CalfFirst", Vector3(0, 0, .8))
    check(await wait_until(func(): return done("trail_j2"), 1800), "solved: calf %.2f, doe %.2f, plank %.2f" % [trail.get("_calfWay"), trail.get("_doeWay"), trail.get("_swing_")])
    # Over the field on foot, into the yard of the farm.
    var f: Transform3D = trail.get("_field")
    for p in [Vector3(0, 0, 8.5), Vector3(2.7, 0, 4), Vector3(2.7, 0, .4), Vector3(2.7, 0, -3.6), Vector3(0, 0, -5), Vector3(-.4, 0, -11.4)]: await walk(f * p, 500, .5)
    return check(flat(player.global_position, f * Vector3(-.4, 0, -11.4)) < 1.2, "through the field into the farm: %.1v" % (f.affine_inverse() * player.global_position))

# ---- trail D -------------------------------------------------------------------------------------------------------
func tickets() -> bool:
    var row := part("Tickets")
    var run := func():
        await pull("TicketCrank")
        await wait_until(func(): return trail.get("_loopRun") < 0., 300)
    await run.call()
    check(not done("trail_d1"), "a hand waves")
    # 2 0 3 1 -> 0 1 2 3, and the second one the right way round.
    for pair in [[1, 2], [2, 4], [3, 4]]:
        await use(row.get_node("Place%d" % pair[0]))
        await use(row.get_node("Place%d" % pair[1]))
    check(Array(row.get("Holds")) == [0, 1, 2, 3], "in order: %s" % [row.get("Holds")])
    await run.call()
    check(not done("trail_d1"), "the hand still waves")
    await use(row.get_node("Place2"))
    await pull("TurnTicket", Vector3.ZERO)
    await use(row.get_node("Place2"))
    await run.call()
    check(done("trail_d1"), "solved")
    return check(part("Handle").visible, "the handle is at the chapel")

func nocork() -> bool:
    world.call("Ebb", true)
    await tick(10)
    await stand(part("CorkWinch"))
    return check(player.get("OfferedPrompt") == "Look at it", "a winch without a handle: '%s'" % player.get("OfferedPrompt"))

func corkbell() -> bool:
    # With a full lake all of it lies under water.
    player.call("Teleport", part("CorkWinch").global_position + Vector3.UP * 4.4, 0.)
    await tick(60)
    check(player.get("OfferedPrompt") == "" and state() == SWIM, "swimming over it: '%s', state %d" % [player.get("OfferedPrompt"), state()])
    world.call("Ebb", true)
    await tick(20)
    await pull("BellCord3", Vector3.ZERO)
    check(not done("trail_d2"), "the cord is slack")
    for i in 6: await pull("CorkWinch", Vector3.ZERO)
    check(trail.get("_rise") == 6, "the cork: %d" % trail.get("_rise"))
    await tick(120)
    check(absf(part("Cork").global_position.y - 12.) < .15, "at the old level of the lake: %.2f" % part("Cork").global_position.y)
    await tick(40)
    await pull("BellCord2", Vector3.ZERO)
    check(not done("trail_d2"), "the wrong cord")
    await tick(40)
    await pull("BellCord3", Vector3.ZERO)
    check(done("trail_d2"), "solved")
    # Through between the cords and into the tower.
    await put(794, 603.4, Vector3(794, 0, 609))
    return check(await walk(Vector3(794, 0, 609.4), 300, .5), "and the way into the tower is free: %.1v" % player.global_position)

func well() -> bool:
    world.call("Ebb", true)
    await tick(10)
    await pull("TurnHead", Vector3.ZERO)
    check(trail.get("_heading") == 1, "it only turns at the ring")
    for i in 3: await pull("LowerBucket", Vector3.ZERO)
    await pull("HaulBucket", Vector3.ZERO)
    check(await wait_until(func(): return not trail.get("_hauling"), 400) and not done("trail_d3"), "nothing useful in it")
    for i in 2: await pull("LowerBucket", Vector3.ZERO)
    await pull("TurnHead", Vector3.ZERO)
    check(trail.get("_heading") == 2, "towards the miller: %d" % trail.get("_heading"))
    await tick(60)
    var ahead: Vector3 = part("WellHead").global_basis.x
    check(ahead.angle_to((Vector3(823, 0, 609) - Vector3(804, 0, 600)).normalized()) < .05, "the head points to his house")
    await pull("LowerBucket", Vector3.ZERO)
    await pull("HaulBucket", Vector3.ZERO)
    check(await wait_until(func(): return done("trail_d3"), 400), "solved")
    await tick(5)
    return check(trail.get_node_or_null("trail_d3_gift") != null and part("Sieve").visible, "a loaf, and the sieve on the dam")

func nominnow() -> bool:
    await stand(part("PoolWheel1"))
    return check(player.get("OfferedPrompt") in ["", "Look at it"], "without water nothing turns: '%s'" % player.get("OfferedPrompt"))

func minnow() -> bool:
    var pools := func() -> Array: return Array(trail.get("_pools"))
    var fish := func():
        await pull("FishLever", Vector3(0, 0, .85))
        await wait_until(func(): return trail.get("_leap") < 0., 600)
    await fish.call()
    check(not done("trail_d4"), "no stair, no fish")
    for i in 3: await pull("PoolWheel3", Vector3.ZERO)
    await pull("PoolWheel2", Vector3.ZERO)
    check(pools.call() == [1, 2, 5, 4], "raised: %s" % [pools.call()])
    for i in 2: await pull("MoveSieve", Vector3.ZERO)
    check(trail.get("_under") == 2, "the sieve under the two chimneys: %d" % trail.get("_under"))
    await fish.call()
    check(not done("trail_d4"), "the third step is too high")
    for i in 2: await pull("DrainLever", Vector3(0, 0, .85))
    check(pools.call() == [1, 2, 3, 4], "a stair: %s" % [pools.call()])
    await fish.call()
    check(done("trail_d4"), "solved")
    # The way over the dam stays free.
    var dam: Transform3D = trail.get("_damAt")
    player.call("Teleport", dam * Vector3(-4.4, .1, 1.4), 0.)
    await tick(10)
    await walk(dam * Vector3(4.8, 0, 1.5), 400, .5)
    return check(flat(player.global_position, dam * Vector3(4.8, 0, 1.5)) < 1. and player.global_position.y > 12.8, "along the crest: %.1v" % player.global_position)

## The axe goes through the gap when it stands before a line.
func gorge() -> bool:
    var hub: Vector3 = trail.get("_wheelAt")
    await put(853.6, 798.6, hub)
    await equip(AXE)
    var hits := 0
    for n in 2:
        var line: Node3D = part("WheelLine%d" % (n + 1))
        var goal := Vector3(hub.x, hub.y - .15, line.global_position.z)
        for shot in 4:
            if line.get("Cut"): break
            for i in 30:
                var d: Vector3 = goal - player.get("EyePosition")
                camera.call("SetYaw", atan2(-d.x, -d.z))
                camera.call("SetPitch", atan2(d.y, Vector2(d.x, d.z).length()))
                await tick(1, ["throw_weapon"])
            # Wait for the gap: a ray to the line that meets no board.
            var space := world.get_world_3d().direct_space_state
            for i in 900:
                var from: Vector3 = player.get("EyePosition")
                var hit := space.intersect_ray(PhysicsRayQueryParameters3D.create(from, Vector3(hub.x + .3, goal.y, goal.z), 1))
                if hit.is_empty(): break
                await tick(1, ["throw_weapon"])
            await tick(8, ["throw_weapon"])
            await tick(70, [])
            hits += 1
            if player.get("WeaponAway"): await recall()
    check(part("WheelLine1").get("Cut") and part("WheelLine2").get("Cut"), "both lines, after %d throws" % hits)
    check(done("trail_d5"), "solved")
    await tick(200)
    var before: float = trail.get("_turnOf")
    await tick(30)
    return check(is_equal_approx(before, trail.get("_turnOf")), "and the wheel stands still")

## Whoever stands in the boat can lift there as well.
func inboat() -> bool:
    var slope: Transform3D = trail.get("_slope")
    var boat: Node3D = trail.get("_boat")
    var stones := []
    for one in get_nodes_in_group("cargo"):
        if one.get("Kind") == 2 and not one.get("Fixed") and one.global_position.distance_to(slope.origin) < 12.: stones.append(one)
    for i in 2: await carry(stones[i], slope * Vector3(2.2, 1.05, -.6 + i * 1.1), boat.global_position + Vector3(.35, 0, -.6 + i * 1.1))
    for spot in [Vector3(-.4, .3, 0), Vector3(.6, .3, 1.2)]:
        player.call("Teleport", boat.global_position + spot, 0.)
        await tick(40)
        check(boat.get("Boarded") and boat.get("Load") >= 5, "the hero weighs as well: %d" % boat.get("Load"))
        look(stones[0].global_position)
        await tick(2, ["move_forward"])
        await tick(10)
        await press("use")
        await tick(80)
        check(state() == 22, "lifted in the boat: state %d" % state())
        await press("use")
        await tick(80)
    return check(state() == 0, "and put down again")

func nouphill() -> bool:
    await pull("BoatLeverLow", Vector3(0, 0, .8))
    return check(trail.get("_leg") == 0, "the mill stands still, and so does the boat")

func uphill() -> bool:
    var slope: Transform3D = trail.get("_slope")
    var boat: Node3D = trail.get("_boat")
    var basket: Node3D = trail.get("_basket")
    var stones := []
    for one in get_nodes_in_group("cargo"):
        if one.get("Kind") == 2 and not one.get("Fixed") and one.global_position.distance_to(slope.origin) < 12.: stones.append(one)
    if not check(stones.size() == 2, "two stones: %d" % stones.size()): return false
    await pull("BoatLeverLow", Vector3(0, 0, .8))
    check(trail.get("_leg") == 0, "empty, it lies too high")
    for i in 2: await carry(stones[i], slope * Vector3(2.2, 1.05, -.6 + i * 1.1), boat.global_position + Vector3(.35, 0, -.6 + i * 1.1))
    # The boat needs a moment until it lies still again.
    await stand(part("BoatLeverLow"), part("BoatLeverLow").global_basis * Vector3(0, 0, .8))
    await tick(20)
    check(boat.get("Load") == 4, "four on board: %d" % boat.get("Load"))
    await press("use")
    check(await wait_until(func(): return trail.get("_leg") == 2, 900), "up to the catch")
    await pull("BoatLeverMid", Vector3(0, 0, .8))
    check(trail.get("_leg") == 2, "too deep for the upper screw")
    # One of the stones into the basket.
    var stone: Node3D = stones[0] if stones[0].global_position.z < stones[1].global_position.z else stones[1]
    player.call("Teleport", Vector3(slope.origin.x + 1.75, boat.global_position.y + .3, stone.global_position.z), 0.)
    look(stone.global_position)
    await tick(8, ["move_forward"])
    await tick(6, [])
    await press("use")
    await tick(80)
    check(state() == 22, "one stone in the hands: '%s' state %d at %.1v, stone %.1v" % [player.get("OfferedPrompt"), state(), slope.affine_inverse() * stone.global_position, slope.affine_inverse() * player.global_position])
    for i in 200:
        look(basket.global_position)
        await tick(1, ["move_forward"])
        if flat(player.global_position, basket.global_position) < .95: break
    await tick(8, [])
    await press("use")
    await tick(100)
    await stand(part("BoatLeverMid"), part("BoatLeverMid").global_basis * Vector3(0, 0, .8))
    await tick(20)
    check(boat.get("Load") == 2 and basket.get("Load") == 2, "two and two: %d, %d" % [boat.get("Load"), basket.get("Load")])
    await press("use")
    check(await wait_until(func(): return done("trail_d6"), 900), "solved")
    # Up the steps of the upper landing.
    var top := slope * Vector3(0, 0, -22)
    await put(top.x + 8.4, top.z, top)
    await walk(Vector3(top.x + 2.4, 0, top.z), 500, .4)
    return check(absf(player.global_position.y - (slope.origin.y + .62 + 5.4 + .32)) < .25, "on the upper landing: %.1v" % player.global_position)

## Later it carries whoever steps in.
func ferryback() -> bool:
    var boat: Node3D = trail.get("_boat")
    player.call("Teleport", boat.global_position + Vector3(.2, .3, 0), 0.)
    check(await wait_until(func(): return trail.get("_leg") == 6, 200), "it feels the hero")
    var worst := 0.
    for i in 1000:
        await tick(1)
        worst = maxf(worst, absf(player.global_position.y - boat.global_position.y))
        if trail.get("_climb") <= 0.: break
    check(trail.get("_climb") <= 0. and worst < .4, "down with it, %.2f m apart at most" % worst)
    await walk(boat.global_position + Vector3(2.6, 0, 0), 200, .4)
    await tick(30)
    return check(player.is_on_floor() and trail.get("_leg") == 4, "off at the lower landing: %.1v, leg %d" % [player.global_position, trail.get("_leg")])

func againd() -> bool:
    check(trail.get("_rise") == 6 and trail.get("_climb") == 1. and trail.get("_leg") == 4, "cork, boat")
    check(Array(trail.get("_pools")) == [1, 2, 3, 4], "the stair stands")
    for post in get_nodes_in_group("trail_post"): if post.get("Emblem") == "loop": check(post.get("Awake"), "%s shines" % post.name)
    return true

# ---- trail G -------------------------------------------------------------------------------------------------------
func mirror() -> bool:
    var tip := func():
        await pull("PanelLever", Vector3(0, 0, .85))
        await wait_until(func(): return not trail.get("_tipping"), 400)
    await tip.call()
    check(not done("trail_g1"), "it rests on the posts")
    for i in 5: await pull("PanelCrank")
    check(trail.get("_facing") == 0, "turned: %d" % trail.get("_facing"))
    await tip.call()
    return check(done("trail_g1") and part("Compass").visible, "solved, and a compass")

func nochart() -> bool:
    for i in [3, 6]: await pull("Fold%d" % i, Vector3.ZERO)
    await pull("NeedleLever", Vector3(0, 0, .85))
    return check(not done("trail_g2"), "without a needle nothing holds")

func chart() -> bool:
    await pull("NeedleLever", Vector3(0, 0, .85))
    check(not done("trail_g2"), "the coast is broken")
    for i in [4, 6]: await pull("Fold%d" % i, Vector3.ZERO)
    await pull("NeedleLever", Vector3(0, 0, .85))
    check(not done("trail_g2"), "one leaf too many, one too few")
    for i in [4, 3]: await pull("Fold%d" % i, Vector3.ZERO)
    await tick(60)
    # What is left runs on without a jump.
    await pull("NeedleLever", Vector3(0, 0, .85))
    return check(done("trail_g2"), "solved")

func shells() -> bool:
    var strike := func(name: String, weapon: int, times: int):
        await equip(weapon)
        for i in times:
            var patch := part(name)
            player.call("Teleport", Vector3(patch.global_position.x, 4.85, patch.global_position.z + 1.5), 0.)
            look(patch.global_position)
            await tick(6, ["move_forward"])
            await tick(2, ["attack"])
            await tick(80, [])
    await strike.call("Patch2", SWORD, 1)
    check(not trail.get("_open"), "the sword only knocks")
    await strike.call("Patch1", GREAT, 1)
    check(not trail.get("_open"), "the wrong patch is solid")
    await strike.call("Patch2", GREAT, 1)
    if not check(trail.get("_open") and part("WaveBeam").visible, "the right one falls, and the beam comes out"): return false
    for i in 3: await pull("FulcrumCrank")
    check(await wait_until(func(): return done("trail_g3"), 200), "solved: fulcrum at %d" % trail.get("_prop"))
    await put(1068.8, 697.4, Vector3(1068.8, 0, 690))
    await walk(Vector3(1068.8, 0, 689.4), 400, .4)
    return check(player.global_position.y > 4.6, "up the steps from the beach: %.1v" % player.global_position)

## The two gulls and the gap lie behind each other for one eye only.
func gulls() -> bool:
    var gap: Vector3 = trail.get("_gap")
    for k in [2, 5]:
        await pull("GullPlace%d" % (k + 1), Vector3.ZERO)
        await tick(4)
        var eye := root.get_camera_3d()
        if not check(eye.name == "Spyglass", "one looks along the rail: %s" % eye.name): return false
        var a := eye.unproject_position(part("BrassGull1").global_position)
        var b := eye.unproject_position(part("BrassGull2").global_position)
        var c := eye.unproject_position(gap)
        var far := maxf(a.distance_to(b), b.distance_to(c))
        check((far < 6.) == (k == 5), "from place %d they are %.0f points apart" % [k + 1, far])
        await tick(30, ["move_forward"])
        await tick(5, [])
        check(root.get_camera_3d().name != "Spyglass" and player.visible, "a step, and one is back")
        # Nothing stands between the eye and the gap.
        if k == 5:
            var from: Vector3 = trail.call("EyeOf", 5)
            var hit := world.get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(from + (gap - from).normalized() * .6, gap, 1))
            check(hit.is_empty(), "the way to the arch is free: %s" % [hit.get("position", "")])
    await pull("GullPlace3", Vector3.ZERO)
    await tick(30, ["move_forward"])
    await pull("VaneLever", Vector3(0, 0, .8))
    check(not done("trail_g4"), "not from there")
    await tick(130)
    await pull("GullPlace6", Vector3.ZERO)
    await tick(30, ["move_forward"])
    await tick(5, [])
    await pull("VaneLever", Vector3(0, 0, .8))
    check(done("trail_g4"), "solved")
    await put(1054.4, 443, Vector3(1054.4, 0, 450))
    await walk(Vector3(1054.2, 0, 448.4), 300, .4)
    return check(player.global_position.y > 21.5, "up the steps onto the stage: %.1v" % player.global_position)

## Through both slits one sees the hook, and only when they are set right.
func slits() -> bool:
    await pull("HookCatch", Vector3.ZERO)
    check(not done("trail_g5"), "the catch holds")
    var hook: Vector3 = trail.get("_hook")
    var from: Vector3 = trail.get("_peephole")
    for i in 3: await pull("SlideUpright", Vector3.ZERO)
    for i in 2: await pull("SlideLevel", Vector3.ZERO)
    check(trail.get("_across") == 3 and trail.get("_above") == 1, "the slits: %d, %d" % [trail.get("_across"), trail.get("_above")])
    await tick(60)
    # The line from the ring to the hook passes both boards in the middle of their slits.
    var at_: Transform3D = trail.get("_shutterAt")
    for board: Node3D in [part("UprightBoard"), part("LevelBoard")]:
        var local: Vector3 = at_.affine_inverse() * board.global_position
        var a := at_.affine_inverse() * from
        var b := at_.affine_inverse() * hook
        var p := a.lerp(b, (a.z - local.z) / (a.z - b.z))
        var off := absf(p.x - local.x) if board.name == "UprightBoard" else absf(p.y - local.y)
        check(off < .02, "%s: %.3f beside the line" % [board.name, off])
    var hit := world.get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(from + (hook - from).normalized() * 1.6, hook + Vector3(1.2, 0, 0), 1))
    check(hit.is_empty(), "nothing stands before the hook: %s" % [hit.get("position", "")])
    await pull("LookBack", Vector3.ZERO)
    await tick(4)
    check(root.get_camera_3d().name == "Spyglass", "one looks through")
    await tick(30, ["move_forward"])
    await tick(5, [])
    await pull("HookCatch", Vector3.ZERO)
    return check(done("trail_g5"), "solved")

func nopilot() -> bool:
    await stand(part("MoveStrip"))
    return check(player.get("OfferedPrompt") == "Look at it" and not part("Shallows").visible, "the strip is missing: '%s'" % player.get("OfferedPrompt"))

func pilot() -> bool:
    var shut := func():
        await pull("PressLever", Vector3(0, 0, .85))
        await wait_until(func(): return not trail.get("_closing"), 400)
    await shut.call()
    check(not done("trail_g6"), "as one sees it from the land: wrong")
    for i in 2:
        await pull("MoveStrip", Vector3.ZERO)
        await pull("MoveNotch", Vector3.ZERO)
    await shut.call()
    check(not done("trail_g6"), "the chart still lies as before")
    await pull("TurnChart", Vector3.ZERO)
    await shut.call()
    check(done("trail_g6"), "solved")
    return check(world.get_node("LongWayHome").get("_mask").visible, "the mask hangs over the pans")

func againg() -> bool:
    check(trail.get("_open") and trail.get("_prop") == 3 and trail.get("_place") == 5, "beam and vane")
    var home: Node3D = world.get_node("LongWayHome")
    check(home.get("_rubbing").visible and home.get("_dryWay").visible, "the salt works")
    for post in get_nodes_in_group("trail_post"): if post.get("Emblem") == "gull": check(post.get("Awake"), "%s shines" % post.name)
    return true

# ---- the salt works --------------------------------------------------------------------------------------------------
func nopans() -> bool:
    await stand(part("Bucket5"))
    return check(player.get("OfferedNode") != part("Bucket5"), "no water, no buckets: '%s'" % player.get("OfferedPrompt"))

func pans() -> bool:
    var lower := func():
        await pull("MaskLever", Vector3(0, 0, .85))
        await wait_until(func(): return not trail.get("_lowering"), 400)
    await lower.call()
    check(not done("trail_j3"), "the mask does not fit")
    for i in [1, 3, 5, 6, 7, 9]: await pull("Bucket%d" % i, Vector3.ZERO)
    check(trail.get("White") == 0b001100001, "three are white: %s" % String.num_int64(trail.get("White"), 2))
    await lower.call()
    check(done("trail_j3") and part("SeatRubbing").visible, "solved, and a rubbing")
    # The works can be crossed on foot.
    var at_: Transform3D = trail.get("_pans")
    await put((at_ * Vector3(2.2, 0, 10)).x, (at_ * Vector3(2.2, 0, 10)).z, at_ * Vector3(2.2, 0, 0))
    await walk(at_ * Vector3(2.2, 0, -8), 500, .6)
    return check(player.global_position.y < at_.origin.y + .6 and flat(player.global_position, at_ * Vector3(2.2, 0, -8)) < 1.2, "through the works: %.1v" % (at_.affine_inverse() * player.global_position))

## Prepared before the mask is there, the pans stay as they are.
func kept() -> bool:
    await pull("Bucket5", Vector3.ZERO)
    var now: int = trail.get("White")
    check(now != 0, "one bucket: %s" % String.num_int64(now, 2))
    leave()
    # Prepare would begin anew. So the island is built again as it is after a visit to a dungeon.
    world = load("res://scenes/World.tscn").instantiate()
    root.add_child(world)
    current_scene = world
    world.get_node("Threats").set("Active", false)
    bind()
    await tick(5)
    trail = world.get_node("LongWayHome")
    return check(trail.get("White") == now, "after coming back: %s" % String.num_int64(trail.get("White"), 2))
