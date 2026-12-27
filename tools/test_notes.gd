# The notes of the 53 small puzzles, and the marks at everything one can do there.
#   godot --headless --path . --fixed-fps 60 --script tools/test_notes.gd -- --only=all_,steps
extends "res://tools/test_world.gd"

const PARTS := ["all_", "marks", "signs", "needs", "steps", "neighbours", "rows"]
## With sword, glider and bow, and nothing solved: these still need a tool.
const TOOLS := {"b5": 1, "c4": 1, "c5": 2, "d5": 1, "e5": 2, "f2": 1, "f5": 2, "g3": 1}

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
    for name in PARTS:
        if only.is_empty() or only.has(name):
            scenario = name
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
            forget()
    print("Notes %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

func note() -> Node: return get_first_node_in_group("guide_card")
func beacons() -> Node: return world.get_node("Beacons")
func ids() -> Array: return Array(world.get_node("Scout").call("Places")).filter(func(id): return id.begins_with("trail_"))
func readers(id: String) -> Array:
    return world.find_children("*", "Node3D", true, false).filter(func(n): return n.has_method("Use") and n.get("Id") is String and n.get("Id") == id)

## Every puzzle has a note with three different texts, in every language, and at least two places to read it.
func all_() -> bool:
    await load_world()
    var seen := {}
    check(ids().size() == 53, "53 puzzles: %d" % ids().size())
    for id in ids():
        var page: PackedStringArray = note().call("PageOf", id)
        if not check(page.size() == 3, "%s has a note" % id): continue
        for text in page:
            check(text.length() > 20 and text.length() < 330 and not seen.has(text), "%s: %d letters: %s" % [id, text.length(), text])
            seen[text] = id
        check(readers(id).size() >= 2, "%s: read at the puzzle and at its post: %d" % [id, readers(id).size()])
    return true

## Everything one can do is marked, and belongs to a puzzle.
func marks() -> bool:
    await load_world()
    var owners: Array = Array(beacons().call("Owners"))
    print("  %d places are marked" % beacons().get("Count"))
    for id in ids():
        check(owners.has(id + ":Look"), "%s: something to read" % id)
        check(owners.has(id + ":Use") or owners.has(id + ":Aim"), "%s: something to do" % id)
    # Close by they shine, and from far away they do not.
    await put(500.3, 819.6, Vector3(500, 0, 821))
    await tick(30)
    var lit: Array = Array(beacons().call("Lit"))
    check(lit.filter(func(l): return l.begins_with("trail_a1:Use")).size() == 4, "three bricks and the door: %s" % [lit])
    await put(640., 700., Vector3(700, 0, 700))
    await tick(30)
    check(beacons().call("Lit").size() == 0, "nothing in the open field: %s" % [beacons().call("Lit")])
    return true

## At every post the key means the note, and nothing else.
func signs() -> bool:
    await load_world()
    world.call("Ebb", true)
    for id in ids():
        var sign: Node3D = readers(id).filter(func(n): return str(n.name).begins_with("Sign_"))[0]
        var post: Node3D = get_nodes_in_group("trail_post").filter(func(p): return p.get("Id") == id)[0]
        # It takes its place when somebody comes near.
        player.call("Teleport", post.global_position + Vector3.UP * 1.5, 0.)
        await tick(20)
        player.call("Teleport", sign.global_position + Vector3.UP * .15, atan2(-(post.global_position - sign.global_position).x, -(post.global_position - sign.global_position).z))
        await tick(26)
        check(player.is_on_floor() and flat(player.global_position, sign.global_position) < .5, "%s: one can stand there: %.2f m off" % [id, flat(player.global_position, sign.global_position)])
        check(player.get("OfferedNode") == sign, "%s: the key means the note: '%s' of %s" % [id, player.get("OfferedPrompt"), player.get("OfferedNode").name if player.get("OfferedNode") else "nothing"])
    return true

## What is missing: the tools, and the parts from other puzzles.
func needs() -> bool:
    story = [[], false]
    await load_world()
    var bag := world.get_node("UI/Hud/Satchel")
    for tool in ["glider", "bow"]: bag.call("Put", tool, 1)
    for id in ids():
        var tools: int = note().call("ToolsMissing", id)
        check(tools == TOOLS.get(id.substr(6), 0), "%s wants %d more tools" % [id, tools])
    for tool in ["axe", "greatsword", "spear"]: bag.call("Put", tool, 1)
    for id in ids(): check(note().call("ToolsMissing", id) == 0, "%s: with everything in the satchel no tool is missing" % id)
    # The parts: without them the machine says so, and with them it is complete.
    check(note().call("MissingOf", "trail_a6").size() == 3 and note().call("MissingOf", "trail_a6")[0].contains("ramp") and note().call("MissingOf", "trail_a6")[1].contains("3 or 4"), "the cart: %s" % [note().call("MissingOf", "trail_a6")])
    story = [["trail_a2", "trail_a4", "trail_a5"], true]
    await load_world()
    check(note().call("MissingOf", "trail_a6").size() == 0, "all three are there: %s" % [note().call("MissingOf", "trail_a6")])
    return true

## It opens by itself the first time, gives a hint when asked, and goes away.
func steps() -> bool:
    await load_world()
    var spot: Node3D = readers("trail_c1").filter(func(n): return not str(n.name).begins_with("Sign_"))[0]
    player.call("Teleport", spot.global_position + spot.global_basis.z * 3. + Vector3.UP * .3, 0.)
    await tick(60)
    check(note().get("Stage") == 1 and note().get("Id") == "trail_c1", "by itself: %d %s" % [note().get("Stage"), note().get("Id")])
    var sign: Node3D = readers("trail_c1").filter(func(n): return str(n.name).begins_with("Sign_"))[0]
    player.call("Teleport", sign.global_position + Vector3.UP * .1, 0.)
    await tick(20)
    check(player.get("OfferedPrompt") == "Get a hint", "then a hint: %s" % player.get("OfferedPrompt"))
    await press("use")
    await tick(25)
    check(note().get("Stage") == 2 and player.get("OfferedPrompt") == "Put the note away", "and away: %s" % player.get("OfferedPrompt"))
    await press("use")
    await tick(25)
    check(note().get("Stage") == 0 and player.get("OfferedPrompt") == "Look at it", "from the beginning: %s" % player.get("OfferedPrompt"))
    # Not a second time by itself.
    await put(300, 300)
    await tick(30)
    player.call("Teleport", spot.global_position + spot.global_basis.z * 3. + Vector3.UP * .3, 0.)
    await tick(60)
    check(note().get("Stage") == 0, "only once by itself")
    # Both are in the log, and what is solved needs no note.
    var log_ := []
    var scout := world.get_node("Scout")
    for i in scout.get("WordCount"): log_.append(scout.call("WordAt", i))
    check(log_.filter(func(w): return w[1] == "trail_c1").size() == 2, "task and hint are written down: %s" % [log_])
    story = [["trail_c1"], true]
    await load_world()
    spot = readers("trail_c1")[0]
    player.call("Teleport", spot.global_position + Vector3.UP * .2, 0.)
    await tick(60)
    check(note().get("Stage") == 0 and player.get("OfferedPrompt") == "", "solved: nothing to say: %s" % player.get("OfferedPrompt"))
    return true

## Straight from one puzzle to its neighbour: the note of the second one takes the place of the first.
func neighbours() -> bool:
    # Two of them lie at the bottom of the lake at first.
    story = [["lake_fallen"], true]
    await load_world()
    var places := {}
    for sign in world.find_children("Sign_*", "Node3D", true, false): places[sign.get("Id")] = sign.global_position
    var pairs := []
    for from in places:
        for to in places:
            var way: float = places[from].distance_to(places[to])
            if from < to and way > 16. and way < 28.: pairs.append([from, to])
    print("Neighbours: ", pairs)
    for pair in pairs.slice(0, 3):
        await load_world()
        for id in pair:
            player.call("Teleport", readers(id).filter(func(n): return str(n.name).begins_with("Sign_"))[0].global_position + Vector3.UP * .3, 0.)
            await tick(60)
            check(note().get("Stage") == 1 and note().get("Id") == id, "the note belongs to %s: %s" % [id, note().get("Id")])
    return check(pairs.size() > 0, "there are neighbours")

## A throw that cannot count yet says why.
func rows() -> bool:
    await load_world()
    var trail: Node = world.get_node("TheMissingHour")
    var stand: Vector3 = trail.get("_laneAt")
    var ring: Node3D = trail.get_node("Sleeve3")
    player.call("Teleport", stand + Vector3.UP * .1, 0.)
    await tick(20)
    await press("weapon_3")
    await tick(90)
    for i in 40:
        var d: Vector3 = ring.global_position - player.get("EyePosition")
        camera.call("SetYaw", atan2(-d.x, -d.z))
        camera.call("SetPitch", atan2(d.y, Vector2(d.x, d.z).length()))
        await tick(1, ["throw_weapon"])
    await tick(100, [])
    var scout := world.get_node("Scout")
    var said := false
    for i in scout.get("WordCount"): if scout.call("WordAt", i)[3].contains("the middle ring does not touch the string"): said = true
    return check(said, "it says that the middle ring hangs too low")
