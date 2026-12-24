# Carrying, throwing, pushing and everything that weighs, in the weighing yard of the test meadow, with real key presses.
#   godot --headless --path . --fixed-fps 60 --script tools/test_weights.gd -- --only=lift,heave
# Scenarios are independent, so run several processes side by side. Without --only all run in turn.
extends "res://tools/test_mechanics.gd"

const LOADS := ["lift", "speeds", "heave", "fragile", "stack", "let_go", "plate", "scales", "counter", "block", "hold", "urns", "reset"]
const CARRY := 22
const PUSH := 23
var weigh: Node3D

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
    for name in LOADS:
        if only.is_empty() or only.has(name):
            scenario = name
            await load_meadow()
            weigh = world.get_node("WeighYard")
            await tick(40)
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
            forget()
    print("Weights %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

## A place in the yard.
func at_(x: float, y: float, z: float) -> Vector3: return weigh.to_global(Vector3(x, y, z))
func thing(name: String) -> Node3D: return weigh.get_node(name)
func here(node: Node3D) -> Vector3: return weigh.to_local(node.global_position)

## A point beside a thing, seen from the yard, however that is turned.
func beside(node: Node3D, off: Vector3) -> Vector3: return weigh.to_global(here(node) + off)

## Goes to a thing and lifts it.
func fetch(name: String) -> bool:
    var cargo := thing(name)
    var p := here(cargo)
    await stand(at_(p.x, p.y, p.z - .85), cargo.global_position)
    await tick(10)
    if not check(player.get("OfferedPrompt") == "Lift", "%s can be lifted: '%s', %s at %.2v" % [name, player.get("OfferedPrompt"), cargo.get("ModeName"), p]): return false
    await press("use")
    await tick(75)
    return check(state() == CARRY and player.get("Burden") == cargo and cargo.get("Held"), "%s is over the head" % name)

## Puts down what is carried, from a place, looking at a point.
func lay(from: Vector3, toward: Vector3):
    var burden: Node3D = player.get("Burden")
    await face(from, toward)
    await press("use")
    await tick(80)
    check(state() == MOVE and player.get("Burden") == null and burden.get("ModeName") == "Standing", "put down at %.2v, it is %s, state %d" % [here(burden), burden.get("ModeName"), state()])

## Carries it there on foot when the way is free.
func face(from: Vector3, toward: Vector3):
    var burden = player.get("Burden")
    # The last steps lead straight towards the point, so that the hero looks at it in the end.
    var run_up := (from - toward) * Vector3(1, 0, 1)
    for goal in [from + run_up.normalized() * .55, from]:
        for i in 900:
            var far := flat(player.global_position, goal)
            if far < .08: break
            look(goal)
            await tick(1, ["move_forward"] if far > .8 else ["move_forward", "walk"])
    keys([])
    await tick(14)
    check(player.get("Burden") == burden, "nothing is lost on the way")

# ---- the hands ---------------------------------------------------------------------------------
func lift() -> bool:
    for name in ["Jar1", "Stone1", "Iron1"]:
        var cargo := thing(name)
        check(cargo.get("ModeName") == "Standing" and absf(here(cargo).y) < .05, "%s stands on the ground: %.2v" % [name, here(cargo)])
    if not await fetch("Stone2"): return true
    var stone := thing("Stone2")
    var model: Node3D = stone.get("Model")
    check(model.global_position.y > player.global_position.y + 1.6 and flat(model.global_position, player.global_position) < .35, "on the palms: %.2v above the feet" % (model.global_position - player.global_position))
    check(player.get("Weight") == 5, "the hero weighs five now")
    check(player.get("Hint").contains("{use}"), "the hands know what to do")
    check(not player.get_node("Animator").get("Torch").visible and player.get("OfferedPrompt") == "", "nothing else is offered")
    await face(at_(-5.6, 0, -5.9), at_(-5.6, 0, -2))
    check(state() == CARRY and flat(player.global_position, at_(-8.35, 0, -6.05)) > 2.5, "it comes along")
    check(flat(model.global_position, player.global_position) < .35, "and stays on the palms")
    await press("use")
    await tick(36)
    check(state() == CARRY and stone.get("ModeName") != "Held" and player.get_node("Animator").get("Current") == "SetDown", "the hands are empty, and the hero is still getting up")
    await tick(44)
    check(state() == MOVE and stone.get("ModeName") == "Standing" and flat(stone.global_position, player.global_position) < 1.1 and absf(here(stone).y) < .05, "put down in front: %.2v" % here(stone))
    check(player.get("Weight") == 3 and model.get_parent() == stone, "the hands are empty")
    var drawn: bool = player.get("Drawn")
    await tick(20)
    check(player.get("Drawn") == drawn, "the weapon is where it was")
    # Up on something else.
    if not await fetch("Jar1"): return true
    var iron := here(thing("Iron1"))
    await face(at_(-10.9, 0, -5.2), at_(-10.9, 0, 0))
    await face(at_(-10.9, 0, -2.6), at_(-10.9, 0, 0))
    await lay(at_(iron.x, 0, iron.z + .85), thing("Iron1").global_position)
    check(here(thing("Jar1")).y > .35, "a jar on the iron: %.2v" % here(thing("Jar1")))
    return true

func speeds() -> bool:
    var walked := []
    for name in ["Jar1", "Stone1", "Iron1"]:
        if not await fetch(name): return true
        camera.call("SetYaw", 0.)
        await tick(45, ["move_right"])
        var from := player.global_position
        await tick(60, ["move_right"])
        walked.append(flat(player.global_position, from))
        keys([])
        await tick(20)
        var high := player.global_position.y
        await tick(3, ["jump"])
        var top := 0.
        for i in 40:
            await tick(1, [])
            top = maxf(top, player.global_position.y - high)
        check((top > .5) == (name != "Iron1"), "%s: jumps %.2f m" % [name, top])
        check(state() == CARRY, "and keeps it")
        await press("use")
        await tick(80)
    check(walked[0] > walked[1] + .5 and walked[1] > walked[2] + .8 and walked[2] > 1.6, "the heavier, the slower: %.1v m/s" % Vector3(walked[0], walked[1], walked[2]))
    return true

func heave() -> bool:
    for name in ["Stone1", "Iron1"]:
        if not await fetch(name): return true
        await face(at_(-3, 0, -2.6), at_(5, 0, -2.6))
        var cargo := thing(name)
        await press("throw_weapon")
        await tick(12)
        check(player.get("Hint") == "", "both hands are busy")
        await tick(120)
        var far := flat(cargo.global_position, player.global_position)
        check(state() == MOVE and cargo.get("ModeName") == "Standing", "it lies still: %s" % cargo.get("ModeName"))
        check(far > (4. if name == "Stone1" else 2.4) and far < (9. if name == "Stone1" else 6.), "%s flies %.1f m" % [name, far])
        check(cargo.get("Model").rotation.length() < .01, "upright")
    # With the nose at a wall it must not end up inside or behind it.
    if not await fetch("Stone3"): return true
    await face(at_(-4.6, 0, 4.35), at_(-4.6, 0, 8))
    await press("throw_weapon")
    await tick(120)
    check(here(thing("Stone3")).z < 4.8 and here(thing("Stone3")).y < .1, "the wall throws it back: %.2v" % here(thing("Stone3")))
    # Into a dummy.
    var dummy: Node3D = load("res://scenes/TrainingDummy.tscn").instantiate()
    world.add_child(dummy)
    dummy.global_position = at_(0, 0, -5)
    if not await fetch("Stone2"): return true
    await face(at_(-3.2, 0, -5), dummy.global_position)
    var hits: int = root.get_node("Audio").call("CountOf", "straw_hit")
    await press("attack")
    await tick(90)
    check(root.get_node("Audio").call("CountOf", "straw_hit") == hits + 1, "the dummy feels it, once")
    return true

func fragile() -> bool:
    if not await fetch("Jar2"): return true
    var jar := thing("Jar2")
    var home := Vector3(-8.35, 0, -6.6)
    await face(at_(-3, 0, -2.6), at_(5, 0, -2.6))
    await press("throw_weapon")
    await tick(130)
    check(jar.get("ModeName") == "Gone" and not jar.visible, "a thrown jar breaks: %s" % jar.get("ModeName"))
    await tick(150)
    check(jar.get("ModeName") == "Standing" and here(jar).distance_to(home) < .1 and jar.visible, "another one stands in its place: %.2v" % here(jar))
    await stand(at_(-8.35, 0, -7.7), jar.global_position)
    await press("attack")
    await tick(30)
    check(jar.get("ModeName") == "Gone", "a blade breaks it as well")
    return true

## What stands on something falls when that is taken away.
func stack() -> bool:
    if not await fetch("Stone1"): return true
    await lay(at_(-6.25, 0, -5.2), thing("Stone3").global_position)
    var low := thing("Stone3")
    var high := thing("Stone1")
    check(absf(here(high).y - here(low).y - .5) < .06, "one on the other: %.2v on %.2v" % [here(high), here(low)])
    if not await fetch("Stone3"): return true
    await tick(30)
    check(high.get("ModeName") == "Standing" and here(high).y < .06, "the upper one is on the ground now: %.2v" % here(high))
    return true

func let_go() -> bool:
    if not await fetch("Stone3"): return true
    var stone := thing("Stone3")
    await press("debug_hit")
    await tick(4)
    check(state() != CARRY and player.get("Burden") == null, "a blow: the hero lets go")
    await tick(100)
    check(stone.get("ModeName") == "Standing" and flat(stone.global_position, player.global_position) < 3. and here(stone).y < .06, "it lies beside the hero: %.2v" % here(stone))
    check(stone.get("Model").get_parent() == stone, "and is whole")
    if not await fetch("Stone3"): return true
    player.call("Teleport", Vector3(-30, -1.4, 31), 0.)
    await tick(60)
    check(state() == SWIM and player.get("Burden") == null and stone.get("Model").get_parent() == stone, "nobody swims with a stone, state %d" % state())
    # Leaving the place with full hands must not break anything.
    await stand(at_(0, 0, -3), at_(0, 0, 0))
    if not await fetch("Jar1"): return true
    player.call("Respawn")
    await tick(30)
    check(state() == MOVE and player.get("Burden") == null, "back at the start with empty hands")
    return true

# ---- the machines ----------------------------------------------------------------------------------
func plate() -> bool:
    var it := thing("Plate")
    var gate := thing("Gate1")
    var p := here(it)
    check(not gate.get("IsOpen") and it.get("Load") == 0, "shut")
    await put_on(p)
    check(it.get("Load") == 3 and not it.get("Down") and not gate.get("IsOpen"), "the hero alone is too light: %d of 5" % it.get("Load"))
    if not await fetch("Stone1"): return true
    await face(at_(p.x, 0, p.z - 2.2), it.global_position)
    await walk_onto(p)
    check(it.get("Load") == 5 and it.get("Down") and gate.get("IsOpen"), "with a stone it opens: %d" % it.get("Load"))
    await tick(60, ["move_back"])
    keys([])
    await tick(60)
    check(it.get("Load") == 0 and not gate.get("IsOpen"), "and shuts again")
    await press("use")
    await tick(80)
    # Four and one do it without the hero.
    if not await fetch("Iron1"): return true
    await lay(at_(p.x - .3, 0, p.z - 1.5), beside(it, Vector3(-.3, 0, 0)))
    await tick(30)
    check(it.get("Load") == 4 and not it.get("Down"), "iron: %d" % it.get("Load"))
    if not await fetch("Jar1"): return true
    # Around the rows, not through them.
    for to in [Vector3(-10.9, 0, -7.2), Vector3(-10.9, 0, -2.2)]: await face(at_(to.x, 0, to.z), at_(to.x, 0, to.z + 2))
    await lay(at_(p.x + .4, 0, p.z - 1.5), beside(it, Vector3(.4, 0, 0)))
    await tick(80)
    check(it.get("Load") == 5 and it.get("Down") and gate.get("IsOpen"), "and a jar: %d" % it.get("Load"))
    # Now the way is free.
    await stand(at_(p.x, 0, 4), at_(p.x, 0, 8))
    await tick(90, ["move_forward"])
    keys([])
    check(here(player).z > 5.6, "into the cell: %.1v" % here(player))
    return true

func put_on(p: Vector3):
    await stand(at_(p.x, .25, p.z), at_(p.x, 0, p.z + 5))
    await tick(40)

func walk_onto(p: Vector3):
    for i in 200:
        if flat(player.global_position, at_(p.x, 0, p.z)) < .15: break
        look(at_(p.x, 0, p.z))
        await tick(1, ["move_forward", "walk"])
    keys([])
    await tick(60)

func scales() -> bool:
    var it := thing("Scales")
    var gate := thing("Gate2")
    var left: Node3D = it.get_node("Left")
    var right: Node3D = it.get_node("Right")
    await stand(at_(-1.6, 0, -2.5), it.global_position)
    await tick(150)
    check(left.get("Load") == 6 and right.get("Load") == 0 and it.get("Tilt") < -.95, "six on the left: %d, %d, %.2f" % [left.get("Load"), right.get("Load"), it.get("Tilt")])
    check(right.position.y - left.position.y > 1.1, "the empty pan hangs high")
    # The hero gets on: three against six.
    var r := here(right)
    player.call("Teleport", right.global_position + Vector3.UP * .15, 0.)
    await tick(140)
    check(right.get("Load") == 3 and it.get("Tilt") < -.9 and player.is_on_floor(), "the hero is half as heavy: %d, %.2f" % [right.get("Load"), it.get("Tilt")])
    if not await fetch("Iron2"): return true
    r = here(right)
    await lay(at_(r.x - .3, 0, r.z - 1.3), beside(right, Vector3(-.3, 0, 0)))
    await tick(150)
    check(right.get("Load") == 4 and absf(it.get("Tilt") + .667) < .08, "four: %d, %.2f" % [right.get("Load"), it.get("Tilt")])
    check(not it.get("Balanced") and not gate.get("IsOpen"), "not yet")
    if not await fetch("Stone1"): return true
    r = here(right)
    await lay(at_(r.x + .35, 0, r.z - 1.3), beside(right, Vector3(.35, 0, 0)))
    await tick(260)
    check(right.get("Load") == 6 and it.get("Balanced") and gate.get("IsOpen"), "six and six: %d, %.2f" % [right.get("Load"), it.get("Tilt")])
    for name in ["Iron2", "Stone1", "FixedIron"]:
        var cargo := thing(name)
        check(absf(cargo.global_position.y - right.global_position.y) < .05, "%s stands on its pan: %.2f" % [name, cargo.global_position.y - right.global_position.y])
    return true

func counter() -> bool:
    var it := thing("Lift")
    var platform: Node3D = it.get_node("Platform")
    var basket: Node3D = it.get_node("Basket")
    await stand(at_(10.4, 2.45, 2.4), basket.global_position)
    await tick(60)
    check(it.get("Risen") == 0. and player.is_on_floor(), "the platform waits below")
    # Up the stairs with iron, and into the basket.
    for name in ["Iron1", "Stone1"]:
        if not await fetch(name): return true
        for to in [Vector3(-3, 0, -4.4), Vector3(4.2, 0, -6.4), Vector3(10.4, 0, -5.2), Vector3(10.4, 2.4, 1.6)]: await face(at_(to.x, to.y, to.z), at_(to.x, to.y, to.z + 3))
        check(absf(here(player).y - 2.4) < .1, "upstairs with it: %.2v" % here(player))
        var side := -.35 if name == "Iron1" else .35
        await lay(at_(11.6, 2.4, 2.4 + side), beside(basket, Vector3(0, 0, side)))
        await tick(40)
        check(it.get("Risen") == 0., "the catch holds it: %d in the basket, %.2f m" % [basket.get("Load"), it.get("Risen")])
    check(basket.get("Load") == 6, "iron and a stone lie in the basket: %d" % basket.get("Load"))
    player.call("Teleport", platform.global_position + Vector3.UP * .1, 0.)
    await tick(260)
    check(platform.get("Load") == 3 and it.get("Risen") > 3.1 and player.is_on_floor(), "six against four carry the hero up: %d, %.2f m" % [platform.get("Load"), it.get("Risen")])
    # From the tower one can go on.
    await stand(at_(12.6, 5.65, 7.), at_(10.6, 5.6, 9.4))
    check(player.is_on_floor() and absf(here(player).y - 5.6) < .1, "the tower: %.2v" % here(player))
    # Nothing in the basket: the platform sinks again, with everything that weighs on it.
    for name in ["Iron1", "Stone1"]: thing(name).call("Return")
    await tick(330)
    check(basket.get("Load") == 0 and it.get("Risen") < .05, "empty, it comes back down: %.2f m" % it.get("Risen"))
    # Four and four: nothing moves, and nobody is carried.
    player.call("Teleport", platform.global_position + Vector3.UP * .1, 0.)
    var iron := thing("Iron1")
    iron.global_position = basket.global_position + Vector3.UP * .1
    iron.call("Fall")
    await tick(120)
    check(basket.get("Load") == 4 and platform.get("Load") == 3 and it.get("Risen") < .01, "even: it stays, %.2f m" % it.get("Risen"))
    return true

func block() -> bool:
    var it := thing("Block")
    var plate_ := thing("BlockPlate")
    await stand(at_(4.4, 0, -4.9), it.global_position)
    await tick(10)
    if not check(player.get("OfferedPrompt") == "Take hold", "the block: '%s'" % player.get("OfferedPrompt")): return true
    # Whoever runs into it stands against it and may take hold, wherever he meets its side.
    for aside in [0., .5, -.7]:
        await stand(at_(4.4 + aside, 0, -6.4), at_(4.4 + aside, 0, -3.6))
        var climbed := false
        for i in 90:
            look(at_(4.4 + aside, 0, 0))
            await tick(1, ["move_forward"])
            climbed = climbed or state() != MOVE
        keys([])
        check(not climbed and here(player).y < .2 and player.get("OfferedPrompt") == "Take hold", "%.1f m beside its middle: leaning on it, '%s'" % [aside, player.get("OfferedPrompt")])
    # A jump takes him up.
    await stand(at_(4.4, 0, -4.9), it.global_position)
    for i in 200:
        look(at_(4.4, 0, 0))
        await tick(1, ["move_forward", "jump"] if i < 4 else ["move_forward"])
        if i > 10 and player.is_on_floor() and here(player).y > 1.3: break
    keys([])
    check(here(player).y > 1.3, "out of a jump he climbs it, %.2f" % here(player).y)
    await stand(at_(4.4, 0, -4.9), it.global_position)
    await tick(10)
    var z := here(it).z
    await press("use")
    await tick(20)
    check(state() == PUSH and player.get("Block") == it, "both hands on it")
    look(it.global_position)
    await tick(60, ["move_forward"])
    var pushed := here(it).z - z
    check(pushed > .7 and pushed < 1.4 and state() == PUSH, "pushed %.2f m" % pushed)
    check(absf(here(it).x - 4.4) < .02 and absf(here(player).z - here(it).z + 1.2) < .1, "straight, with the hero behind it")
    check(player.get_node("Animator").get("Current") == "Push", "with a clip of its own: %s" % player.get_node("Animator").get("Current"))
    await tick(110, ["move_back"])
    check(here(it).z - z < pushed - .5 and player.get_node("Animator").get("Current") == "Pull", "and pulled back to %.2f m" % (here(it).z - z))
    await tick(20, ["move_right"])
    check(absf(here(player).x - 4.4) < .1, "never sideways")
    for i in 700:
        await tick(1, ["move_forward"])
        if plate_.get("Down"): break
    keys([])
    await tick(100)
    check(plate_.get("Load") == 8 and thing("Gate3").get("IsOpen"), "on the plate at %.2v: %d" % [here(it), plate_.get("Load")])
    await press("use")
    await tick(20)
    check(state() == MOVE and player.get("Block") == null, "let go")
    # One can stand on it.
    player.call("Teleport", it.global_position + Vector3.UP * 1.6, 0.)
    await tick(40)
    check(player.is_on_floor() and here(player).y > 1.35 and plate_.get("Load") == 11, "the hero on top counts too: %d" % plate_.get("Load"))
    return true

## A block stops at walls, and the hero never walks backwards into nothing.
func hold() -> bool:
    var it := thing("Block")
    it.global_position = at_(4.4, .02, 9.9)
    await tick(30)
    await stand(at_(4.4, 0, 11.2), it.global_position)
    await tick(10)
    await press("use")
    await tick(15)
    look(it.global_position)
    var z := here(it).z
    await tick(90, ["move_forward"])
    keys([])
    check(state() == PUSH and z - here(it).z < 1. and here(it).z > 9.3, "the wall holds it: %.2f" % here(it).z)
    await press("jump")
    await tick(5)
    check(state() == MOVE, "the jump key lets go")
    # From the stage down: the block falls, the hero stays.
    it.global_position = at_(10.4, 2.42, 2.)
    await tick(20)
    await stand(at_(10.4, 2.45, 3.6), it.global_position)
    await tick(10)
    await press("use")
    await tick(15)
    check(state() == PUSH, "hold of it on the stage")
    look(it.global_position)
    for i in 300:
        await tick(1, ["move_forward"])
        if state() != PUSH: break
    keys([])
    await tick(60)
    check(state() == MOVE and player.is_on_floor() and here(player).y > 1., "the hero lets go when it drops: %.2v" % here(player))
    check(here(it).y < 2.3 and it.is_on_floor(), "and it lies further down: %.2v" % here(it))
    return true

## The jars of the island and of the dungeons.
func urns() -> bool:
    var urn := StaticBody3D.new()
    urn.set_script(load("res://scripts/Dungeon/Urn.cs"))
    weigh.add_child(urn)
    urn = weigh.get_child(weigh.get_child_count() - 1)
    urn.global_position = at_(0, 0, -3)
    await stand(at_(0, 0, -3.9), at_(0, 0, -3))
    await tick(10)
    check(player.get("OfferedPrompt") == "Lift", "a jar like any other: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    await tick(75)
    check(state() == CARRY and not is_instance_valid(urn), "lifted")
    var jar = player.get("Burden")
    await press("attack")
    await tick(120)
    check(not is_instance_valid(jar), "broken for good")
    return true

func reset() -> bool:
    var home := here(thing("Iron2"))
    if not await fetch("Iron2"): return true
    await face(at_(-3, 0, -2.6), at_(5, 0, -2.6))
    await press("throw_weapon")
    await tick(120)
    check(here(thing("Iron2")).distance_to(home) > 4., "far away")
    await stand(at_(-4.6, 0, -6.5), thing("Reset").global_position)
    await press("attack")
    await tick(50)
    check(here(thing("Iron2")).distance_to(home) < .1 and thing("Iron2").get("ModeName") == "Standing", "and back in its row: %.2v" % here(thing("Iron2")))
    return true
