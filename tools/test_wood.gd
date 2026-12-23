# Rootwood: the crypt that is bound shut, the way above the crowns, the roots that fear the light, the three knots.
#   godot --headless --path . --fixed-fps 60 --script tools/test_wood.gd -- --only=crypt,canopy
extends "res://tools/test_world.gd"

const PLACES := ["crypt", "canopy", "road_", "roots", "knots", "coffers"]
var wood: Node3D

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
    print("Wood %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

func load_world():
    await super()
    wood = world.get_node("Rootwood")
    # Bears live here, and they do not wait until a test is over.
    var wild := world.get_node("Wildlife")
    wild.set("Active", false)
    for animal in wild.get_children(): animal.queue_free()

## Round a stair: from one angle to another, so many metres off its axis.
func around(axis: Vector3, radius: float, from: float, to: float, what: String) -> bool:
    var steps := int(absf(to - from) / .22) + 1
    for i in steps + 1:
        var a := lerpf(from, to, i / float(steps))
        if not await walk(axis + Vector3(cos(a), 0, sin(a)) * radius, 240, .45): return check(false, "%s: stuck at %.1f rad" % [what, a])
    return check(true, what)

# ---- scenarios ----------------------------------------------------------------------------------------
## A sword bounces off, the axe parts the four roots, and the stair leads down to the greatsword.
func crypt() -> bool:
    var door: Node3D = wood.get_node("CryptDoor")
    await put(988, 272, door.global_position)
    await route([[988, 265.2]], "up to the door", .5)
    check(player.is_on_floor() and absf(player.global_position.y - 35.2) < .3, "level ground in front of it, %.2f" % player.global_position.y)
    await equip(SWORD)
    for i in 3:
        look(door.global_position)
        await tick(2, ["attack"])
        await tick(45, [])
    check(door.get("Left") == 4, "the sword does nothing: %d roots" % door.get("Left"))
    await equip(GREAT)
    await tick(2, ["attack"])
    await tick(70, [])
    check(door.get("Left") == 4, "nor does the greatsword")
    await equip(AXE)
    for i in 12:
        if door.get("Left") == 0: break
        var next: Node3D
        for k in 4:
            var one: Node3D = door.get_node("Root%d" % (k + 1))
            if not one.get("Cut"): next = one
        await walk(Vector3(988 + (i % 3 - 1) * .7, 0, 264.4), 120, .3)
        look(door.global_position + Vector3((i % 3 - 1) * .5, 0, 0))
        await tick(2, ["attack"])
        await tick(60, [])
    check(door.get("Left") == 0, "the axe parts them: %d left" % door.get("Left"))
    await tick(200)
    await route([[988, 262], [988, 258], [988, 254.6]], "in", .5)
    check(absf(player.global_position.y - 35.2) < .25, "on the landing, %.2f" % player.global_position.y)
    var middle := Vector3(988, 0, 250)
    await around(middle, 3.1, PI / 2 + .15, PI / 2 + 5.2, "down the winding stair")
    check(absf(player.global_position.y - 30.65) < .3, "at the bottom, %.2f" % player.global_position.y)
    await around(middle, 3.1, PI / 2 + 5.2, PI / 2 + TAU, "across to the pale roots")
    var deep: Node3D = wood.get_node("DeepRoots")
    check(player.get("OfferedPrompt") == "Look at it", "one can look at them: '%s'" % player.get("OfferedPrompt"))
    await equip(SWORD)
    await press("torch")
    await tick(70)
    await tick(70, ["block"])
    keys([])
    check(player.get("TorchLit") and deep.get("Place") > .2 and not deep.get("Open"), "they shrink from the torch, but do not give way: %.2f" % deep.get("Place"))
    await around(middle, 3.1, PI / 2 + TAU, PI / 2 + TAU + 1.0, "under the stair to the sword")
    await tick(10)
    check(world.get_node_or_null("Finds/Find_greatsword") == null or str(player.get("OfferedPrompt")).begins_with("Take"), "the greatsword is within reach: '%s'" % player.get("OfferedPrompt"))
    # Up again, and it stays open.
    await around(middle, 3.1, PI / 2 + TAU + 1.0, PI / 2 + 5.3, "back to the foot of the stair")
    await around(middle, 3.1, PI / 2 + 5.2, PI / 2 + .1, "up again")
    check(absf(player.global_position.y - 35.2) < .3, "on the landing, %.2f" % player.global_position.y)
    await load_world()
    check(wood.get_node("CryptDoor").get("Open"), "it stays open")
    # The mound is closed above.
    player.call("Teleport", Vector3(988, 45, 256.5), 0.)
    await tick(60)
    check(player.global_position.y > 38., "nobody falls through the mound: %.1f" % player.global_position.y)
    return true

## From the camp up the first tree, over the bridges to the Elder Root, and down its stair to the mound.
func canopy() -> bool:
    var decks := [Vector3(889, 40.6, 314), Vector3(906, 43, 300), Vector3(931, 47.5, 281), Vector3(958, 52.5, 263), Vector3(988, 57, 250)]
    var toward := atan2(decks[1].z - decks[0].z, decks[1].x - decks[0].x)
    var end := toward + 3.5
    var low: Vector3 = decks[0] + Vector3(cos(end - 7.4), 0, sin(end - 7.4)) * 2.2
    var before: Vector3 = decks[0] + Vector3(cos(end - 7.75), 0, sin(end - 7.75)) * 2.6
    await put(before.x, before.z, low)
    await around(decks[0], 2.2, end - 7.4, end + .3, "up the first tree")
    check(absf(player.global_position.y - 40.6) < .25, "on its deck, %.2f" % player.global_position.y)
    for i in 4:
        var a: Vector3 = decks[i]
        var b: Vector3 = decks[i + 1]
        var way := ((b - a) * Vector3(1, 0, 1)).normalized()
        # Around the trunk to the side of the bridge.
        var here := atan2(player.global_position.z - a.z, player.global_position.x - a.x)
        var there := atan2(way.z, way.x)
        await around(a, 2.3 if i != 0 else 2.2, here, here + angle_difference(here, there) if i != 0 else end + .3 + fposmod(there - end - .3, TAU), "around tree %d" % (i + 1))
        var lowest := 1e9
        var goal: Vector3 = b - way * (4.4 if i == 3 else 2.4)
        for k in 900:
            if flat(player.global_position, goal) < .5: break
            look(goal)
            await tick(1, ["move_forward"])
            lowest = minf(lowest, player.global_position.y)
        keys([])
        check(flat(player.global_position, goal) < .7 and lowest > a.y - 2.2, "over bridge %d, lowest %.1f" % [i + 1, lowest])
    check(absf(player.global_position.y - 57.) < .3, "at the Elder Root, %.1f m above the sea" % player.global_position.y)
    # Its stair ends at 1.2 rad.
    var c: Vector3 = decks[4]
    var here := atan2(player.global_position.z - c.z, player.global_position.x - c.x)
    await around(c, 3.8, here, here - fposmod(here - 1.35, TAU), "around the trunk")
    await around(c, 3.7, 1.3, 1.2 - 7.75, "down the great stair")
    await tick(20)
    check(player.is_on_floor() and player.global_position.y < 46.5, "on the mound, %.1f" % player.global_position.y)
    return true

## The road from the river to the crypt is still open, and the slide leads down to it.
func road_() -> bool:
    await put(846, 386, Vector3(866, 0, 369))
    await route([[866, 369], [884, 353], [900, 338], [918, 325], [936, 311], [950, 300], [963, 287], [975, 277], [986, 270]], "through the wood", 1.6)
    await put(868, 326.6, Vector3(850, 0, 332))
    await route([[861, 328.8], [848, 333]], "down the slide", 1.4)
    return true

## Pale roots: shut in the dark, open for a torch, shut again, and kept open by a fire.
func roots() -> bool:
    var curtain: Node3D = wood.get_node("GiantRoots")
    var pot: Node3D = wood.get_node("GiantBrazier")
    var up := Vector3(1022.5, 0, 290)
    await put(999, 298, up)
    await route([[1002.4, 296.9]], "to the opening", .4)
    await tick(50, ["move_forward"])
    keys([])
    check(flat(player.global_position, Vector3(1002, 0, 297)) < 3. and curtain.get("Place") < .05, "the roots are shut: %.2f" % curtain.get("Place"))
    await equip(AXE)
    look(curtain.global_position)
    await tick(2, ["attack"])
    await tick(60, [])
    check(curtain.get("Place") < .05, "an axe does not help")
    await equip(SWORD)
    await press("torch")
    await tick(130)
    check(player.get("TorchLit") and curtain.get("Open"), "the torch makes them draw back: %.2f" % curtain.get("Place"))
    await route([[1008, 295], [1015, 292.6], [1021.5, 290.4], [1026, 289]], "up through the giant", .7)
    check(player.global_position.y > 42., "on the ridge, %.1f" % player.global_position.y)
    await tick(60)
    check(curtain.get("Place") < .05, "behind the hero they close again: %.2f" % curtain.get("Place"))
    await press("torch")
    await tick(60)
    pot.call("Ignite")
    await tick(150)
    check(curtain.get("Open"), "a fire beside them keeps them open")
    await route([[1021.5, 290.4], [1015, 292.6], [1008, 295], [1001, 297.4]], "and down again without a torch", .7)
    check(player.global_position.y < 31.5, "at the lower end, %.1f" % player.global_position.y)
    return true

## One throw through all three, from the stone with the hooves. From elsewhere they do not line up.
func knots() -> bool:
    var row: Node3D = wood.get_node("KnotRow")
    var last: Vector3 = row.get_node("Knot3").global_position
    var first: Vector3 = row.get_node("Knot1").global_position
    await put(1041, 297.6, first)
    await shoot(first)
    check(not row.get("Broken") and row.get("Struck") == 0, "arrows do not count")
    await put(1046, 296, last)
    await hurl(SPEAR, last)
    check(not row.get("Broken"), "from the side one does not reach them all: %d" % row.get("Struck"))
    for i in 3:
        if row.get("Broken"): break
        await put(1041, 297.6, first)
        await hurl(SPEAR, last)
        print("    throw %d went through %d" % [i + 1, row.get("Struck")])
    check(row.get("Broken") and row.get("Struck") == 3, "from the stone one throw goes through: %d" % row.get("Struck"))
    await tick(260)
    var gift: Node3D = row.get_node_or_null("KnotTreasure")
    if not check(gift != null, "the fist opens"): return true
    var most: int = player.get("MaxHearts")
    await put(1060, 317, gift.global_position)
    await walk(gift.global_position, 400, .4)
    await tick(30)
    check(player.get("MaxHearts") == most + 1, "one more heart")
    await load_world()
    check(wood.get_node("KnotRow").get("Broken") and not wood.get_node("KnotRow").has_node("Knot1"), "it stays open")
    return true

func coffers() -> bool:
    wood.get_node("GiantBrazier").call("Ignite")
    for name in ["NestCoffer", "GiantCoffer", "HunterCoffer"]:
        var box: Node3D = wood.get_node(name)
        player.call("Teleport", box.global_position + box.global_basis.z * 1.2 + Vector3.UP * .5, 0.)
        await tick(45)
        check(player.is_on_floor() and player.get("OfferedPrompt") == "Open", "%s can be opened: '%s'" % [name, player.get("OfferedPrompt")])
    return true
