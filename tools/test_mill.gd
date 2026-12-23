# Mill Water: the ferry, the switch in the lake, the village that comes out when the water goes, the mill, the dam,
# and the two secrets by the rivers.
#   godot --headless --path . --fixed-fps 60 --script tools/test_mill.gd -- --only=ferry,flood
extends "res://tools/test_world.gd"

const PLACES := ["ferry", "tower", "weir", "flood", "lane", "hall", "miller", "echo", "raised", "dwellers"]
const FIND := 16
var mill: Node3D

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
    print("Mill %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

func load_world():
    await super()
    mill = world.get_node("MillWater")

func level() -> float: return world.call("WaterAt", 850., 612.)      # over the bed of the old river
func drop(at_: Vector3):
    keys([])
    player.call("Teleport", at_, 0.)
    await tick(25)

# ---- scenarios ----------------------------------------------------------------------------------------
## Both ways on the ferry. It can be called, and nobody gets wet.
func ferry() -> bool:
    var raft: Node3D = mill.get_node("Ferry")
    var deck: Node3D = raft.get_node("Deck")
    await put(744, 618.5, Vector3(744, 0, 600))
    await route([[744, 610], [744, 599]], "out on the pier", .5)
    await route([[744.6, 597], [744.5, 594.8]], "over the gangplank", .5)
    check(player.is_on_floor() and player.global_position.y > 12.3 and flat(player.global_position, deck.global_position) < 1.6, "one step from the pier onto the raft")
    for way in 2:
        await walk(deck.global_transform * Vector3(-.5, 0, 0), 200, .3)
        await tick(12)
        check(player.get("OfferedPrompt") == "Turn the windlass", "the windlass offers itself: '%s'" % player.get("OfferedPrompt"))
        await press("use")
        var slips := 0
        var frames := 0
        for i in 3600:
            await tick(1)
            frames += 1
            if not player.is_on_floor(): slips += 1
            if not raft.get("Moving"): break
        check(absf(raft.get("Place") - (1. if way == 0 else 0.)) < .001 and slips < 15, "ride %d: %.0f s, %d ticks without footing" % [way + 1, frames / 60., slips])
        check(frames < 60 * 45, "it does not take forever")
    check(player.get("Swims") == 0, "and dry feet")
    # Over to the mill once more, ashore there, and the bell calls it back on the other side.
    await press("use")
    for i in 3600:
        await tick(1)
        if not raft.get("Moving"): break
    await route([[880.2, 572], [880.2, 581]], "ashore at the mill", .6)
    check(player.is_on_floor() and player.get("Swims") == 0, "on the island")
    await put(743.4, 601)
    player.call("Teleport", Vector3(743.6, 12.8, 601.6), 0.)
    await tick(30)
    check(player.get("OfferedPrompt") == "Call the ferry", "the bell offers itself: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    check(raft.get("Moving"), "it comes")
    return true

## A swimmer finds a hold at the tower of the chapel, and sees the switch from there.
func tower() -> bool:
    await put(757, 606, Vector3(794, 0, 609))
    var start: float = player.get("Stamina")
    for i in 2600:
        look(Vector3(794, 0, 609))
        await tick(1, ["move_forward"])
        if player.is_on_floor() and state() == MOVE and flat(player.global_position, Vector3(794, 0, 609)) < 3.: break
    keys([])
    await tick(20)
    check(player.get("Drowned") == 0 and player.is_on_floor() and absf(player.global_position.y - 13.2) < .4, "up among the bells, at %.1f m" % player.global_position.y)
    var eye: Vector3 = player.get("EyePosition")
    var disc: Vector3 = mill.get_node("LakeSwitch").global_position
    await walk(Vector3(794, 0, 607.7), 100, .3)
    var hit := player.get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(player.get("EyePosition"), disc, 1))
    check(hit and hit.collider == mill.get_node("LakeSwitch"), "a clear view of the switch, %.0f m" % eye.distance_to(disc))
    return true

## Across the dam from shore to shore.
func weir() -> bool:
    var frame: Transform3D = Transform3D(Basis(Vector3.UP, deg_to_rad(-21.042)), Vector3(880.5, 0, 679.7))
    var path := []
    for u in [-19.5, -15.8, -8., 0., 8., 15.8, 19.5]:
        var p := frame * Vector3(u, 0, 0)
        path.append([p.x, p.z])
    for way in 2:
        await put(path[0][0], path[0][1])
        await route(path, "over the dam, way %d" % (way + 1), .8)
        check(player.get("Swims") == 0, "without a bath")
        path.reverse()
    # The water pours over it, and stands high on one side only.
    var above := frame * Vector3(0, 0, -5)
    var below_ := frame * Vector3(0, 0, 7)
    check(absf(world.call("WaterAt", above.x, above.z) - 12.) < .02 and absf(world.call("WaterAt", below_.x, below_.z) - 6.6) < .2, "%.1f m above and %.1f m below it" % [world.call("WaterAt", above.x, above.z), world.call("WaterAt", below_.x, below_.z)])
    check(mill.get_node("Spill").visible and not mill.get_node("Race").visible, "over the crest, not through the gate")
    return true

## From the end of the pier: a blade does nothing, an arrow opens the dam, and it stays open.
func flood() -> bool:
    var disc: Node3D = mill.get_node("LakeSwitch")
    var sluice: Node3D = mill.get_node("Sluice")
    var raft: Node3D = mill.get_node("Ferry")
    await put(744, 618.5, Vector3(744, 0, 600))
    await route([[744, 598.8]], "to the end of the pier", .5)
    check(absf(level() - 12.) < .01 and mill.get_node("Spill").visible, "the lake is full: %.2f" % level())
    for i in 6:
        if disc.get("Struck"): break
        await shoot(disc.global_position)
    check(disc.get("Struck") and sluice.get("Open"), "an arrow reaches the switch, %.0f m away" % player.global_position.distance_to(disc.global_position))
    await tick(60 * 27)
    check(absf(level() - 7.) < .01, "the lake has fallen to %.2f" % level())
    check(not mill.get_node("Spill").visible and mill.get_node("Race").visible and sluice.get_node("Gate").position.y > 3.8, "the gate is up and the crest is dry")
    check(raft.get("Aground") and absf(raft.get_node("Deck").global_position.y - 12.) > 2., "the ferry lies on the ground, at %.1f m" % raft.get_node("Deck").global_position.y)
    var skiff: Node3D = world.get_node("Camps/Skiff")
    check(absf(skiff.global_position.y - world.call("HeightAt", skiff.global_position.x, skiff.global_position.z)) < .05, "and so does the skiff")
    check(world.call("WaterAt", 800., 590.) < -900., "no water on the road")
    await load_world()
    check(absf(level() - 7.) < .01 and mill.get_node("Sluice").get("Open") and mill.get_node("LakeSwitch").get("Struck"), "whoever comes back finds it like that")
    check(mill.get_node("Ferry").get("Aground") and not mill.get_node("Spill").visible, "ferry and dam as well")
    return true

## On foot along the drowned road, from the shore to the door of the mill, and into the chapel.
func lane() -> bool:
    world.call("Ebb", true)
    await tick(5)
    await put(722, 581, Vector3(760, 0, 585))
    var from := Engine.get_physics_frames()
    await route([[735, 581.3], [750, 583.2], [764, 586], [784, 588.3], [806, 590], [828, 594], [842, 595.8], [856, 596]], "the road through the village")
    check((Engine.get_physics_frames() - from) / 60. < 40. and player.get("Swims") == 0, "dry, in %.0f s" % ((Engine.get_physics_frames() - from) / 60.))
    await put(794, 602.6, Vector3(794, 0, 609))
    await route([[794, 605.6], [794, 609], [794, 613], [794, 616.6]], "through the tower to the altar", .5)
    check(player.get("OfferedPrompt") == "Look at it", "the altar can be read: '%s'" % player.get("OfferedPrompt"))
    var box: Node3D = mill.get_node("ChapelCoffer")
    player.call("Teleport", box.global_position + box.global_basis.z * 1.25 + Vector3.UP * .3, 0.)
    await tick(40)
    check(player.get("OfferedPrompt") == "Open", "the coffer beside it: '%s'" % player.get("OfferedPrompt"))
    box = mill.get_node("BargeCoffer")
    player.call("Teleport", box.global_position + box.global_basis.z * 1.1 + Vector3.UP * .5, 0.)
    await tick(40)
    check(player.is_on_floor() and player.get("OfferedPrompt") == "Open", "and the one in the barge: '%s', state %d" % [player.get("OfferedPrompt"), state()])
    # Down to the river from the north, and through it.
    await put(850, 500, Vector3(854, 0, 520))
    await route([[854, 514], [853, 524]], "down the bed of the northern river", 1.5)
    check(player.get("Under") > .1 and player.get("Under") < .9, "water runs there, %.2f m" % player.get("Under"))
    return true

## The door of the mill: shut as long as the lake leans on it. Behind it the axe, the stairs and the garden.
func hall() -> bool:
    var door: Node3D = mill.get_node("MillDoor")
    check(not door.call("CanUse", player), "nobody opens it against the lake")
    world.call("Ebb", true)
    await tick(5)
    await put(858, 596, door.global_position)
    await route([[861.8, 596]], "up to the door", .4)
    await tick(30, ["move_forward"])
    check(player.global_position.x < 863., "it is shut")
    keys([])
    await tick(10)
    check(player.get("OfferedPrompt") == "Push it open", "one can open it: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    await tick(170)
    await route([[864.6, 596], [866.6, 598.2], [872, 598.2]], "into the hall", .6)
    check(absf(player.global_position.y - 7.85) < .2, "on its floor, %.2f" % player.global_position.y)
    # The stairs, once around the works, and out of the back door.
    await route([[866.4, 598.2], [865, 594], [865, 591.7]], "to the stairs", .5)
    await route([[869, 591.6], [873.2, 591.6], [874.4, 591.4]], "up the stairs", .5)
    check(absf(player.global_position.y - 13.2) < .2, "upstairs, %.2f" % player.global_position.y)
    await route([[874.6, 596], [878, 596], [882, 596]], "out into the garden", .5)
    check(player.is_on_floor() and player.global_position.y > 12.9, "in the garden, %.2f" % player.global_position.y)
    return true

## With the lake full, one gets in from the garden and swims in the hall, but the axe stays out of reach.
func miller() -> bool:
    await put(884, 596, Vector3(870, 0, 596))
    await route([[878, 596], [874.7, 596]], "in through the back door", .5)
    check(absf(player.global_position.y - 13.2) < .2, "on the upper floor, %.2f" % player.global_position.y)
    var box: Node3D = world.get_node("Finds/MillCoffer")
    await walk(box.global_position + box.global_basis.z * 1.25, 300, .3)
    await tick(10)
    check(player.get("OfferedPrompt") == "Open", "the coffer of the miller: '%s'" % player.get("OfferedPrompt"))
    await drop(Vector3(871, 12.6, 594.3))
    await tick(60)
    check(state() == SWIM, "a leap through the hole ends in the water: state %d" % state())
    for i in 200:
        look(Vector3(873.9, 0, 594.8))
        await tick(1, ["move_forward"])
    keys([])
    await tick(20)
    check(player.get("OfferedPrompt") != "Look at it" and not str(player.get("OfferedPrompt")).begins_with("Take"), "nothing down there can be reached: '%s'" % player.get("OfferedPrompt"))
    # Out again by the stairs.
    for i in 900:
        look(Vector3(868, 0, 591.6) if player.global_position.x < 867.2 or player.global_position.z > 592.4 and player.global_position.y < 11.5 else Vector3(874.4, 0, 591.5))
        await tick(1, ["move_forward"])
        if player.global_position.y > 13. and player.is_on_floor(): break
    keys([])
    check(player.global_position.y > 13. and player.get("Drowned") == 0, "the stairs lead out of the water, at %.1f" % player.global_position.y)
    return true

## The bell opens the vault, its echo closes it. Whoever runs gets in.
func echo() -> bool:
    var bell: Node3D = mill.get_node("EchoBell")
    var gate: Node3D = mill.get_node("EchoGate")
    var stand := Vector3(777, 0, 331)
    await put(stand.x, stand.z, bell.global_position)
    for i in 5:
        if bell.get("Rung"): break
        await shoot(bell.global_position)
    check(bell.get("Rung") and gate.get("IsOpen"), "an arrow rings it, and the vault opens")
    await tick(60 * 11)
    check(not gate.get("IsOpen") and not gate.get("Won"), "the echo ends, and it closes")
    for i in 5:
        if gate.get("IsOpen"): break
        await shoot(bell.global_position)
    check(gate.get("IsOpen"), "it opens again")
    var most: int = player.get("MaxHearts")
    for p in [[768, 336], [757.5, 337], [756, 344], [762.5, 344]]:
        for i in 600:
            if flat(player.global_position, Vector3(p[0], 0, p[1])) < .8: break
            look(Vector3(p[0], 0, p[1]))
            await tick(1, ["move_forward", "sprint"])
    keys([])
    check(gate.get("Won"), "who runs gets in, with %.1f s to spare" % gate.get("Left"))
    await tick(40)
    check(player.get("MaxHearts") == most + 1, "one more heart")
    await tick(60 * 10)
    check(gate.get("IsOpen"), "and it stays open")
    await route([[756, 344]], "out again", .8)
    return true

## The rock in the gorge: too smooth to climb, too high to glide. The axe lets its bridge fall.
func raised() -> bool:
    var tie: Node3D = mill.get_node("RaisedTie")
    var bridge: Node3D = mill.get_node("RaisedBridge")
    await put(847.5, 806, Vector3(856, 0, 806))
    await route([[850, 806], [856.6, 806]], "up the stairs", .4)
    check(absf(player.global_position.y - 20.25) < .15, "on the platform, %.2f" % player.global_position.y)
    # A leap with the glider from here falls short.
    var top: float = mill.get_node("StackTreasure").global_position.y
    look(Vector3(871, 0, 806))
    var reached := false
    await tick(12, ["move_forward", "sprint"])
    await tick(8, ["move_forward", "sprint", "jump"])
    await tick(6, ["move_forward"])
    await tick(4, ["move_forward", "jump"])
    for i in 300:
        look(Vector3(871, 0, 806))
        await tick(1, ["move_forward"])
        if player.global_position.y > top - .6 and flat(player.global_position, Vector3(871, 0, 806)) < 4.5: reached = true
        if player.is_on_floor() or state() == SWIM: break
    keys([])
    check(not reached and player.global_position.y < top - 3., "no glider gets there: down at %.1f" % player.global_position.y)
    await put(850, 806)
    await route([[856.8, 806.4]], "back to the platform", .4)
    await shoot(tie.global_position + Vector3.UP * .8)
    check(not tie.get("Cut"), "an arrow does not part the rope")
    for i in 5:
        if tie.get("Cut"): break
        await hurl(AXE, tie.global_position + Vector3.UP * .9)
    check(tie.get("Cut") and bridge.get("IsDown"), "the axe does")
    await tick(150)
    var most: float = player.get("MaxStamina")
    await route([[859.5, 806], [863, 806], [867.6, 806], [871.6, 805.9]], "over the bridge", .5)
    check(player.global_position.y > top - .3, "on the rock, %.1f" % player.global_position.y)
    await tick(30)
    check(player.get("MaxStamina") > most, "a deep breath")
    await load_world()
    check(mill.get_node("RaisedBridge").get("IsDown") and not mill.has_node("RaisedTie"), "it stays down")
    return true

## When the lake falls, whoever lives in it finds another place in the water that is left.
func dwellers() -> bool:
    var wild := world.get_node("Wildlife")
    var before := []
    for i in wild.get("HomeCount"):
        if wild.call("HomeKind", i) in ["duck", "trout", "pike"]: before.append([i, wild.call("HomeAt", i)])
    await put(850, 660)
    world.call("Ebb", false)
    await tick(60 * 22)
    var lake_ := 0
    for entry in before:
        var was: Vector3 = entry[1]
        if absf(world.call("HeightAt", was.x, was.z) - was.y) > 30. or was.x < 735 or was.x > 1005 or was.z < 506 or was.z > 684: continue
        lake_ += 1
        var now: Vector3 = wild.call("HomeAt", entry[0])
        var at_: float = world.call("WaterAt", now.x, now.z)
        check(at_ > -900. and at_ - world.call("HeightAt", now.x, now.z) > .5 and absf(now.y - at_) < .8, "%s moves from %.0v to %.0v" % [wild.call("HomeKind", entry[0]), was, now])
    check(lake_ > 2, "%d homes in the lake" % lake_)
    var stranded := 0
    for animal in wild.get_children():
        if not animal is Node3D or not animal.get("Kind"): continue
        var p: Vector3 = animal.global_position
        if p.y > world.call("HeightAt", p.x, p.z) + 3. and world.call("WaterAt", p.x, p.z) < 0. and str(animal.name).to_lower().contains("fish"): stranded += 1
    check(stranded == 0, "no fish in the air")
    return true
