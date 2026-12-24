# The Salt Coast: the wall in the spit, the tide behind it, the whale, the two rocks far out, the ship's bow and the salt works.
#   godot --headless --path . --fixed-fps 60 --script tools/test_salt.gd -- --only=wall,tide
extends "res://tools/test_world.gd"

const PLACES := ["ways", "still", "wall", "tide", "rest_", "whale", "floor_", "coast", "stack", "chain_", "swimmer", "bow", "works", "fishes", "stays"]
var salt: Node3D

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
    print("Salt %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

func load_world():
    await super()
    salt = world.get_node("SaltCoast")
    var wild := world.get_node("Wildlife")
    if scenario != "fishes":
        wild.set("Active", false)
        for animal in wild.get_children(): animal.queue_free()

func plan() -> Dictionary: return JSON.parse_string(FileAccess.get_file_as_string("res://assets/world/island.json")).salt
func wait_until(what: Callable, limit: int) -> bool:
    for i in limit:
        if what.call(): return true
        await tick(1)
    return what.call()
func sea() -> float: return salt.get_node("Tide").get("Level")
func wet_at(x: float, z: float) -> float: return world.call("WaterAt", x, z)
func opened(): story = [["sea_wall"], true]
func hour(h: float):
    world.get_node("DayNight").set("Running", false)
    world.get_node("DayNight").set("Hour", h)
    await tick(5)

# ---- scenarios ----------------------------------------------------------------------------------------
## From the road to the huts, between the jaws to the beach, over the spit and its wall to the headland; and up to the works.
func ways() -> bool:
    await put(987, 735, Vector3(996, 0, 740))
    await route([[996, 740], [1003.4, 744.2], [1005.8, 748.4]], "between the jaws", .4)
    look(Vector3(plan().post[0], 0, plan().post[1]))
    await tick(12)
    check(player.get("OfferedPrompt") == "Look at it", "the post: '%s'" % player.get("OfferedPrompt"))
    await put(1064, 704, Vector3(1074, 0, 711))
    await route([[1074, 711], [1081.6, 719.4], [1086, 726], [1090.2, 732.4], [1093, 742], [1090.4, 752], [1088.6, 762], [1090, 778], [1082, 795], [1071, 808], [1058, 818], [1044, 838]], "over the wall and along the spit", .9)
    await put(958, 740, Vector3(951, 0, 752))
    await route([[951, 752], [942, 769], [933, 785], [929, 792.6]], "to the salt works", .7)
    await put(1058, 545, Vector3(1076, 0, 541))
    return await route([[1076, 541], [1098, 533], [1118.4, 525.4]], "to the leap", .8) != false

## As long as the wall stands, the sea stands still at every hour, and the lagoon a little higher.
func still() -> bool:
    for h in [6.75, 12.75, 18.75]:
        await hour(h)
        check(absf(sea()) < .001 and absf(wet_at(1046, 780) - .35) < .02, "hour %.1f: sea %.2f, lagoon %.2f" % [h, sea(), wet_at(1046, 780)])
    var fence := salt.get_node("WhaleHeart")
    return check(fence.get_child_count() == 0, "nothing glitters under the water")

func at_wall(x: float, z: float) -> Vector3:
    var a := deg_to_rad(plan().gate[2])
    var along := Vector3(cos(a), 0, sin(a))
    return Vector3(plan().gate[0], 0, plan().gate[1]) + along * x + along.cross(Vector3.UP) * z

## Down the steps to the ledge. The sword does nothing, the greatsword breaks the bricks, and the sea goes out.
func wall() -> bool:
    var bricks := salt.get_node("GateWall")
    await hour(12.75)
    var up := at_wall(8.4, 1.6)
    await put(up.x, up.z, at_wall(4, 2.4))
    for p in [at_wall(7.6, 2.4), at_wall(4.2, 2.4), at_wall(0, 2.5)]: await walk(p, 300, .4)
    check(absf(player.global_position.y - .56) < .12, "on the ledge, %.2f" % player.global_position.y)
    await equip(SWORD)
    for i in 3:
        look(at_wall(0, 0))
        await tick(5, ["move_forward"])
        await tick(2, ["attack"])
        await tick(45, [])
    check(not bricks.get("Broken"), "the sword does nothing")
    await equip(GREAT)
    for i in 5:
        if bricks.get("Broken"): break
        look(at_wall(0, 0))
        await tick(5, ["move_forward"])
        await tick(2, ["attack"])
        await tick(90, [])
    check(bricks.get("Broken"), "the greatsword breaks it")
    check(await wait_until(func(): return sea() < -2.55 and salt.get_node("Tide").get("Out"), 1500), "the sea goes out, although it is noon: %.2f, lagoon %.2f" % [sea(), wet_at(1046, 780)])
    await tick(60)
    for p in [at_wall(4.2, 2.4), at_wall(7.8, 2.4), at_wall(8.2, 6)]: await walk(p, 300, .5)
    # In through the lagoon, and out through the arch onto the bottom of the sea.
    await put(at_wall(0, 9).x, at_wall(0, 9).z, at_wall(0, 0))
    for p in [at_wall(0, 4), at_wall(0, 0), at_wall(0, -6)]: await walk(p, 300, .6)
    check(flat(player.global_position, at_wall(0, -6)) < 1. and player.global_position.y < -2., "through the arch, %.1v" % player.global_position)
    # The first ebb has an end.
    check(await wait_until(func(): return sea() > -.2, 13000), "and at noon the sea comes back, %.2f" % sea())
    return check(absf(wet_at(1046, 780) - sea()) < .05, "the lagoon with it")

## Low in the morning and in the evening, high at noon and at midnight.
func tide() -> bool:
    opened()
    await load_world()
    for line in [[6.75, -2.6], [12.75, 0.], [18.75, -2.6], [.75, 0.]]:
        await hour(line[0])
        check(absf(sea() - line[1]) < .03, "hour %.2f: %.2f" % [line[0], sea()])
        check((wet_at(1046, 780) < -900.) == (line[1] < -1.), "the lagoon is %s" % ("dry" if wet_at(1046, 780) < -900. else "full"))
    # It does not jump while the clock runs.
    world.get_node("DayNight").set("Running", true)
    await hour(9.6)
    world.get_node("DayNight").set("Running", true)
    var last := sea()
    var worst := 0.
    for i in 600:
        await tick(1)
        worst = maxf(worst, absf(sea() - last))
        last = sea()
    return check(worst < .002, "at most %.4f m in a tick" % worst)

## Both hours at which one can get up from a camp fire are hours at which the lagoon is dry.
func rest_() -> bool:
    opened()
    await load_world()
    for h in [6.5, 19.5]:
        await hour(h)
        check(salt.get_node("Tide").get("Out") and wet_at(1046, 770) < -900., "hour %.1f: %.2f" % [h, sea()])
    await hour(12.)
    return check(not salt.get_node("Tide").get("Out"), "at noon it is not, %.2f" % sea())

func whale() -> bool:
    opened()
    await load_world()
    await hour(18.75)
    await put(1010, 752, Vector3(1030, 0, 756))
    await route([[1026, 752.6], [1036, 758], [1043, 757.6]], "over the bottom to the bones", .8)
    await tick(40)
    var gift := salt.get_node("WhaleHeart") as Node3D
    check(gift.get_child_count() == 1, "it lies there")
    var hearts: int = player.get("MaxHearts")
    await walk(gift.global_position + Vector3(0, 0, -2.2), 300, .5)
    await walk(gift.global_position, 300, .4)
    await tick(120)
    check(player.get("MaxHearts") == hearts + 1, "a Heart Vessel between the ribs: %d to %d at %.1v" % [hearts, player.get("MaxHearts"), player.global_position])
    for i in 40:
        if state() == MOVE: break
        await press("use")
        await tick(10)
    # Whoever stays until noon swims.
    await hour(12.75)
    await tick(120)
    check(state() == SWIM, "and then the water is back, state %d" % state())
    return check(gift.get_child_count() == 0, "nothing comes twice")

## The chest in the boat only opens when it is dry. The furrows keep their water.
func floor_() -> bool:
    opened()
    await load_world()
    var box := salt.get_node("LagoonCoffer") as Node3D
    await hour(18.75)
    player.call("Teleport", box.global_position + box.global_basis.z * 1.3 + Vector3.UP * .6, 0.)
    await tick(50)
    check(player.get("OfferedPrompt") == "Open", "the chest in the boat: '%s' at %.1v" % [player.get("OfferedPrompt"), player.global_position])
    var wet := 0
    for line in plan().furrows:
        var p: Array = line[1]
        if wet_at(p[0], p[1]) > -3.: wet += 1
    check(wet == 5, "%d of 5 furrows keep their water" % wet)
    await hour(12.75)
    await tick(40)
    return check(player.get("OfferedPrompt") != "Open", "under water it stays shut: '%s'" % player.get("OfferedPrompt"))

## The tide runs around the whole island, and nowhere does it leave a hole or a wall of water.
func coast() -> bool:
    opened()
    await load_world()
    await hour(18.75)
    for p in [[608, 868], [300, 890], [130, 500], [1100, 640]]:
        check(wet_at(p[0], p[1]) < -2.5, "%d, %d: %.2f" % [p[0], p[1], wet_at(p[0], p[1])])
    # The lake, the rivers and the bog do not care.
    check(absf(wet_at(800, 640) - 12.) < .02 and absf(wet_at(262, 372) - 11.2) < .02, "lake %.2f, bog %.2f" % [wet_at(800, 640), wet_at(262, 372)])
    # Out over the dry sand into the shallows, and back.
    await put(640, 838, Vector3(640, 0, 880))
    for i in 900:
        if state() == SWIM: break
        look(Vector3(640, 0, 920))
        await tick(1, ["move_forward"])
    check(state() == SWIM and player.global_position.y < -3., "swimming at %.1v" % player.global_position)
    for i in 900:
        if state() == MOVE and player.global_position.y > -2.: break
        look(Vector3(640, 0, 820))
        await tick(1, ["move_forward"])
    return check(state() == MOVE, "and out again at %.1v" % player.global_position)

func fly(from: Vector3, to: Vector3, what: String, near := 4.) -> bool:
    var was_up := false
    for i in 2600:
        var here := player.global_position
        var far := flat(here, to)
        look(to)
        var push := ["move_forward"]
        if player.is_on_floor():
            if was_up and far < near + 2.: break
            if not was_up and i % 20 < 3: push.append("jump")
        elif state() == AIR and player.velocity.y < 1. and i % 4 == 0 and far > near: push.append("jump")
        elif state() == GLIDE and far < 1.4: push = ["jump"] if i % 4 == 0 else []
        was_up = was_up or state() == GLIDE
        if state() == SWIM: break
        await tick(1, push)
    keys([])
    await tick(30)
    return check(player.is_on_floor() and flat(player.global_position, to) < near + 2., "%s: down at %.1v, state %d" % [what, player.global_position, state()])

## From the pole to the white rock.
func stack() -> bool:
    var rock := Vector3(plan().stack[0], 0, plan().stack[1])
    var breath: float = player.get("MaxStamina")
    await put(1115, 526.4, rock)
    check(await fly(player.global_position, rock, "to the white rock"), "")
    await walk(Vector3(rock.x + 1.2, 0, rock.z + .6), 300, .4)
    await tick(100)
    return check(player.get("MaxStamina") > breath, "a Breath Vessel: %.0f to %.0f" % [breath, player.get("MaxStamina")])

## Its breath carries on to the pilot's rock, and from there back to the land.
func chain_() -> bool:
    var rock := Vector3(plan().stack[0], 0, plan().stack[1])
    var pilot := Vector3(plan().pilot[0], 0, plan().pilot[1])
    player.call("Teleport", Vector3(rock.x + 2.6, 9.4, rock.z + 2.), 0.)
    await tick(30)
    check(await ride_on(salt.get_node("StackBreath").global_position, 33., pilot, "on to the pilot's rock"), "")
    var box: Node3D = salt.get_node("PilotCoffer")
    await walk(box.global_position + box.global_basis.z * 1.2, 300, .4)
    look(box.global_position)
    await tick(10)
    check(player.get("OfferedPrompt") == "Open", "his chest: '%s'" % player.get("OfferedPrompt"))
    await walk(pilot + Vector3(2.4, 0, 2.6), 300, .5)
    return check(await ride_on(salt.get_node("PilotBreath").global_position, 28., Vector3(1078, 0, 604), "back to the land"), "")

func ride_on(wind: Vector3, height: float, to: Vector3, what: String) -> bool:
    var up := false
    var flew := false
    for i in 3200:
        var here := player.global_position
        up = up or here.y > height
        if player.is_on_floor() and here.y < height - 12. and not flew: up = false
        var goal := to if up else wind
        var way := (goal - here).slide(Vector3.UP)
        if state() == GLIDE and way.normalized().dot(player.get("Facing")) < -.5: way = player.get("Facing").cross(Vector3.UP)
        look(here + way if way.length() > .4 else here + player.get("Facing"))
        var push := ["move_forward"]
        flew = flew or up and state() == GLIDE and flat(here, wind) > 8.
        if player.is_on_floor():
            if flew: break
            if flat(here, wind) < 2.: push.append("jump")
        elif state() == AIR and i % 4 == 0 and not (up and flat(here, to) < 1.6): push.append("jump")
        elif state() == GLIDE and up and flat(here, to) < 1.4: push = ["jump"] if i % 4 == 0 else []
        if state() == SWIM: break
        await tick(1, push)
    keys([])
    await tick(30)
    return check(player.is_on_floor() and flat(player.global_position, to) < 9., "%s: down at %.1v, state %d" % [what, player.global_position, state()])

## Nobody gets up on the white rock from the water, not even when the sea is in or out.
func swimmer() -> bool:
    for low in [false, true]:
        if low:
            opened()
            await load_world()
            await hour(18.75)
        var rock := Vector3(plan().stack[0], 0, plan().stack[1])
        player.call("Teleport", rock + Vector3(-19, .2 if not low else -2.4, 0), 0.)
        await tick(30)
        var best := -9.
        for i in 700:
            var a := i / 700. * 2.
            look(rock + Vector3(-sin(a) * 2, 0, cos(a) * 2))
            await tick(1, ["move_forward", "jump"] if i % 9 == 0 else ["move_forward"])
            best = maxf(best, player.global_position.y)
        check(flat(player.global_position, rock) > 9. and best < 3., "%s: at %.1v, highest %.1f" % ["low" if low else "high", player.global_position, best])
    return true

## Up the ladder in the bow. From its rail one sees the hand.
func bow() -> bool:
    var box: Node3D = salt.get_node("BowCoffer")
    var foot: Vector3 = box.global_position
    var at := Vector3(plan().bow[0], 0, plan().bow[1])
    var back := (at - foot).slide(Vector3.UP).normalized()
    var side := back.cross(Vector3.UP)
    # The ladder stands at local (.9, 1.5): work it out from the frame of the ship.
    var frame := Transform3D(Basis(Vector3.UP, deg_to_rad(100.)), Vector3(at.x, world.call("HeightAt", at.x, at.z), at.z))
    var start := frame * Vector3(.9, 0, 3.2)
    await put(start.x, start.z, frame * Vector3(.9, 0, 0))
    for i in 700:
        look(frame * Vector3(.9, 0, -1.6))
        await tick(1, ["move_forward"])
        if player.global_position.y > foot.y - .3 and player.is_on_floor(): break
    keys([])
    await tick(20)
    check(absf(player.global_position.y - foot.y) < .5, "on the deck, %.1f of %.1f" % [player.global_position.y, foot.y])
    await walk(box.global_position + box.global_basis.z * 1.1, 200, .4)
    look(box.global_position)
    await tick(10)
    return check(player.get("OfferedPrompt") == "Open", "the chest: '%s' at %.1v" % [player.get("OfferedPrompt"), player.global_position])

## The pump stands still until the sea breathes. The chest stands in the shed.
func works() -> bool:
    var pump: Node3D = salt.get_node("Pump")
    var before: Vector3 = (pump.get_child(0) as Node3D).rotation
    await tick(60)
    check((pump.get_child(0) as Node3D).rotation.is_equal_approx(before), "the sails stand still")
    var box: Node3D = salt.get_node("SaltCoffer")
    player.call("Teleport", box.global_position + box.global_basis.z * 1.25 + Vector3.UP * .5, 0.)
    await tick(50)
    check(player.is_on_floor() and player.get("OfferedPrompt") == "Open", "the chest in the shed: '%s'" % player.get("OfferedPrompt"))
    opened()
    await load_world()
    pump = salt.get_node("Pump")
    before = (pump.get_child(0) as Node3D).rotation
    await tick(60)
    return check(not (pump.get_child(0) as Node3D).rotation.is_equal_approx(before), "with the tide they turn")

## No fish lies on dry sand when the sea is out.
func fishes() -> bool:
    opened()
    await load_world()
    await hour(18.75)
    var wild := world.get_node("Wildlife")
    var homes := 0
    var dry := 0
    for i in wild.get("HomeCount"):
        var kind: String = wild.call("HomeKind", i)
        if kind not in ["bream", "dolphin"]: continue
        homes += 1
        var at: Vector3 = wild.call("HomeAt", i)
        if world.call("HeightAt", at.x, at.z) > -3.6: dry += 1
    return check(homes > 5 and dry == 0, "%d homes in the sea, %d of them on dry sand" % [homes, dry])

func stays() -> bool:
    opened()
    await load_world()
    check(salt.get_node("GateWall").get("Broken") and salt.get_node("Tide").get("Breathes"), "the wall stays broken, the sea breathes")
    await hour(12.75)
    return check(absf(wet_at(1046, 780)) < .03 and not (world.get_node("Waters/Lagoon") as Node3D).visible, "the lagoon is a part of the sea, %.2f" % wet_at(1046, 780))
