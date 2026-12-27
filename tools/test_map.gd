# The travel book: what gets onto the map, what gets into the log, and that both survive the end of the game.
#   godot --headless --path . --fixed-fps 60 --script tools/test_map.gd -- --only=table,finds
# Scenarios are independent, so run several processes side by side.
extends "res://tools/test_world.gd"

const PAGES := ["table", "finds", "walks", "texts", "keys_", "older", "kept", "inside", "ways_"]
const DOORS := [["CliffMonastery", "dungeon_1_monastery"], ["Lighthouse", "dungeon_2_lighthouse"], ["DrownedMill", "dungeon_3_mill"], ["OvergrownCrypt", "dungeon_4_crypt"], ["ForgeInTheSnow", "dungeon_5_forge"], ["BeneathTheLand", "dungeon_6_land"]]

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
    for name in PAGES:
        if only.is_empty() or only.has(name):
            scenario = name
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
            forget()
    print("Map %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

func scout() -> Node: return world.get_node("Scout")
func book() -> Node: return current_scene.get_node("UI/Hud/TravelBook")
func satchel_() -> Node: return current_scene.get_node("UI/Hud/Satchel")
func view() -> Node: return book().find_child("MapView", true, false)
func log_() -> Node: return book().find_child("LogPage", true, false)
func words() -> Array:
    var all := []
    for i in scout().get("WordCount"): all.append(scout().call("WordAt", i))
    return all
func has_word(chapter: String, spot: String, part: String) -> bool:
    return words().any(func(w): return w[0] == chapter and w[1] == spot and w[3].contains(part))
func beside(id: String, off := Vector3(2.5, .3, 0)):
    player.call("Teleport", scout().call("WhereIs", id) + off, 0.)
    await tick(24)

## Every place of the table is somewhere on the island, under a name of its own, and what it stands for exists.
func table() -> bool:
    # Two of the doors only stand open after what comes before them.
    story = [["dungeon_1_monastery", "dungeon_2_lighthouse", "dungeon_3_mill", "dungeon_4_crypt", "dungeon_5_forge", "lake_fallen", "lighthouse_lid", "mill_plug", "five_seals"], true]
    await load_world()
    var names := {}
    var kinds := {}
    for id in scout().call("Places"):
        var at: Vector3 = scout().call("WhereIs", id)
        check(at.is_finite() and at.x > 0 and at.x < 1200 and at.z > 0 and at.z < 1000, "%s has a place: %.0v" % [id, at])
        var name: String = scout().call("NameOf", id)
        check(name != "" and not names.has(name), "%s has a name of its own: %s" % [id, name])
        names[name] = id
        var kind: String = scout().call("KindOf", id)
        kinds[kind] = kinds.get(kind, 0) + 1
        if kind == "Puzzle":
            var post: Node3D = get_nodes_in_group("trail_post").filter(func(p): return p.get("Id") == id)[0]
            check(post.global_position.distance_to(at) < .01, "%s is at its post" % id)
    check(kinds == {"Dungeon": 6, "Puzzle": 53, "Secret": 15, "Fire": 8, "Lookout": 5, "Landmark": 24, "Hold": 10, "Giant": 6}, "all of them: %s" % kinds)
    # The camps of the hero have a fire where the table says so, and the doors of the dungeons lead into them.
    var fires := world.find_children("*", "Node3D", true, false).filter(func(n): return n.get("Camp") == true)
    for id in scout().call("Places"):
        if scout().call("KindOf", id) == "Fire": check(fires.any(func(f): return flat(f.global_position, scout().call("WhereIs", id)) < 6.), "%s burns" % id)
    var portals := world.find_children("*", "Node3D", true, false).filter(func(n): return n.get("Arrival") == "Entrance")
    check(portals.size() == 6, "six doors: %d" % portals.size())
    for door in DOORS:
        for p in portals:
            if p.get("Scene").contains(door[0]): check(p.global_position.distance_to(scout().call("WhereIs", door[1])) < 20., "%s: its door is %.0f m away" % [door[1], p.global_position.distance_to(scout().call("WhereIs", door[1]))])
    # Every event of the table is one that the game really leaves behind.
    var code := ""
    var dirs := ["res://scripts"]
    while dirs:
        var dir: String = dirs.pop_back()
        for d in DirAccess.get_directories_at(dir): dirs.append(dir + "/" + d)
        for f in DirAccess.get_files_at(dir): if f.ends_with(".cs") and f != "Atlas.cs": code += FileAccess.get_file_as_string(dir + "/" + f)
    for id in scout().call("Places"):
        var mark: String = scout().call("MarkOf", id)
        if mark == "" or scout().call("KindOf", id) in ["Hold", "Giant"]: continue
        var stem := mark.trim_suffix("_gift").trim_suffix("_heart")
        check(code.contains('"%s"' % mark) or code.contains('"%s"' % stem), "%s: the game knows %s" % [id, mark])
    check(scout().call("TrailTitles").size() == 9, "nine trails")
    for title in scout().call("TrailTitles"): check(code.contains('Title = "%s"' % title), "a trail is called %s" % title)
    return true

## One comes close, and it is on the map. What is far away is not.
func finds() -> bool:
    await load_world()
    await tick(30)
    check(scout().call("Knows", "mark_stones"), "the five stones, where it begins")
    check(not scout().call("Knows", "trail_a1") and not scout().call("Knows", "fire_home"), "nothing from further away")
    for id in scout().call("Places"):
        var kind: String = scout().call("KindOf", id)
        if kind == "Giant": continue
        await beside(id)
        if not scout().call("Knows", id): await tick(24)
        check(scout().call("Knows", id), "%s is found by whoever stands there" % id)
    for id in ["titan_barrowback", "titan_ninth"]: check(not scout().call("Knows", id), "nobody has seen %s wake up" % id)
    await press("map")
    await tick(2)
    check(view().get("Shown") >= 121, "all of it on the map: %d" % view().get("Shown"))
    await press("map")
    return true

func walks() -> bool:
    await load_world()
    await tick(30)
    var first: int = scout().get("WalkedCells")
    check(first > 20 and first < 80, "a circle around the beginning: %d" % first)
    await put(700, 600)
    await tick(30)
    var second: int = scout().get("WalkedCells")
    check(second > first + 20, "and another one: %d" % second)
    await put(705, 600)
    await tick(30)
    check(scout().get("WalkedCells") - second < 8, "nothing new there")
    return true

## Whatever is read can be read again, in its chapter.
func texts() -> bool:
    await load_world()
    await tick(150)
    check(has_word("Home Meadows", "", "The wind has not turned here") or has_word("Home Meadows", "mark_stones", "The wind has not turned here"), "the name of the region: %s" % [words()])
    # A puzzle says something. It goes to its trail, and the puzzle is found.
    await beside("trail_a1", Vector3(1.2, .2, 0))
    world.get_node("BreadForTheRoad").call("Tell", "A first test.")
    check(has_word("Bread for the Road", "trail_a1", "A first test."), "what a puzzle says")
    var count: int = scout().get("WordCount")
    world.get_node("BreadForTheRoad").call("Tell", "A first test.")
    check(scout().get("WordCount") == count, "only once")
    # Look at something with the key, as the player does.
    var rest: Node3D = world.get_node("Finds/EmptyRest")
    player.call("Teleport", rest.global_position + Vector3(0, -.3, .9), 0.)
    await tick(30)
    check(player.get("OfferedPrompt") == "Look at it", "a sight: %s" % player.get("OfferedPrompt"))
    await press("use")
    await tick(4)
    check(has_word("High Cliffs", "dungeon_1_monastery", "An empty rest, with the sign of a wing"), "what one looks at: %s" % [words()[-1]])
    # Twice as long as before.
    var hud := get_first_node_in_group("overlay")
    await tick(560)
    check(hud.get("_panel") > .9, "it stays for ten seconds")
    await tick(420)
    check(hud.get("_panel") < .1, "and not for ever")
    player.call("Remark", "Something short.", false)
    await tick(340)
    check(player.get("RemarkTime") > .35, "a remark as well")
    # In the log.
    await press("quest_log")
    await tick(2)
    check(book().get("PageName") == "Log" and log_().get("ChapterNow") == "High Cliffs", "it opens at the last one: %s" % log_().get("ChapterNow"))
    check("Bread for the Road" in log_().get("ChapterTitles") and "Home Meadows" in log_().get("ChapterTitles"), "the chapters: %s" % log_().get("ChapterTitles"))
    await press("quest_log")
    return true

func key(code: int):
    for down in [true, false]:
        var e := InputEventKey.new()
        e.physical_keycode = code
        e.pressed = down
        Input.parse_input_event(e)
        await tick(2)

func pad(button: int):
    for down in [true, false]:
        var e := InputEventJoypadButton.new()
        e.button_index = button
        e.pressed = down
        Input.parse_input_event(e)
        await tick(2)

func keys_() -> bool:
    await load_world()
    await beside("trail_a1", Vector3(1.2, .2, 0))
    world.get_node("BreadForTheRoad").call("Tell", "A first test.")
    await key(KEY_M)
    check(book().get("Open") and paused and book().get("PageName") == "Map", "M opens the map, and the game waits")
    check(flat(Vector3(view().get("HereOnLand").x, 0, view().get("HereOnLand").y), player.global_position) < .5, "the hero is on it where he is")
    var at: Vector2 = view().call("ToView", view().get("HereOnLand"))
    check(at.distance_to(view().get("size") / 2.) < 3., "in the middle: %.0v" % at)
    # Over the map with the keys, and back.
    await key(KEY_R)
    var near: float = view().get("ZoomNow")
    for i in 30: await tick(1, ["move_right"])
    keys([])
    check(view().get("Middle").x > view().get("HereOnLand").x + 40., "it moves: %.0v" % view().get("Middle"))
    await key(KEY_R)
    check(view().get("Middle").distance_to(view().get("HereOnLand")) < 1., "and R goes back to the hero")
    view().call("LookAt", Vector2(scout().call("WhereIs", "trail_a1").x, scout().call("WhereIs", "trail_a1").z))
    view().call("Closer", 3.)
    check(view().get("ZoomNow") > near, "closer")
    view().call("LookAt", Vector2(scout().call("WhereIs", "trail_a1").x, scout().call("WhereIs", "trail_a1").z))
    check(book().get("Chosen") == "trail_a1", "the puzzle under the cross: %s" % book().get("Chosen"))
    await press("ui_accept")
    check(book().get("PageName") == "Log" and log_().get("ChapterNow") == "Bread for the Road", "from there to its text")
    await key(KEY_Q)
    check(book().get("PageName") == "Map", "Q turns the page")
    await key(KEY_J)
    check(book().get("PageName") == "Log" and book().get("Open"), "J as well")
    await key(KEY_J)
    check(not book().get("Open") and not paused, "and closes the page that is open")
    # From the satchel, with a gamepad.
    await pad(JOY_BUTTON_BACK)
    check(satchel_().get("Open"), "the satchel")
    await pad(JOY_BUTTON_LEFT_STICK)
    check(not satchel_().get("Open") and book().get("Open") and paused, "and from there to the map")
    await pad(JOY_BUTTON_RIGHT_SHOULDER)
    check(book().get("PageName") == "Log", "the shoulder button turns the page")
    await pad(JOY_BUTTON_B)
    check(not book().get("Open") and not paused, "B closes it")
    await tick(10)
    check(state() == MOVE and not player.get("Crouched"), "and does nothing else")
    await press("pause")
    await key(KEY_M)
    check(not book().get("Open"), "not on top of the pause")
    await press("pause")
    return true

## A journey from before there was a map: what is done is on it.
func older() -> bool:
    story = [["trail_c1", "dungeon_1_monastery", "home_barrow", "camp_smoke", "titan_weft"], false]
    await load_world()
    for id in ["trail_c1", "dungeon_1_monastery", "secret_barrow", "camp_smoke", "titan_weft"]: check(scout().call("Knows", id), "%s is known" % id)
    check(not scout().call("Knows", "trail_c2"), "and nothing else")
    return true

## The end of the game and a new beginning.
func kept() -> bool:
    story = [[], false]
    await load_world()
    await beside("trail_a1", Vector3(1.2, .2, 0))
    world.get_node("BreadForTheRoad").call("Tell", "A first test.")
    await tick(30)
    var cells: int = scout().get("WalkedCells")
    check(satchel_().call("Keep"), "saved")
    var folder: String = satchel_().get("Saves")
    var page: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(folder + "/journey.json"))
    check(page.Found.any(func(f): return f.Id == "trail_a1") and page.Words.any(func(w): return w.Text == "A first test.") and page.Walked.length() > 100, "it is in the file")
    satchel_().call("Begin", false)
    check(scout().get("WordCount") == 0 and scout().get("WalkedCells") == 0 and not scout().call("Knows", "trail_a1"), "a new journey has an empty book")
    leave()
    var menu = load("res://scenes/MainMenu.tscn").instantiate()
    root.add_child(menu)
    current_scene = menu
    await tick(10)
    (menu.find_child("GoOn", true, false) as Button).pressed.emit()
    await tick(3)
    (menu.find_child("Slot1", true, false) as Button).pressed.emit()
    for i in 900:
        await tick(1)
        if current_scene and current_scene.scene_file_path.ends_with("World.tscn"): break
    world = current_scene
    bind()
    await tick(5)
    check(scout().call("Knows", "trail_a1") and has_word("Bread for the Road", "trail_a1", "A first test."), "whoever goes on has all of it")
    check(absi(scout().get("WalkedCells") - cells) < 12, "and the land: %d of %d" % [scout().get("WalkedCells"), cells])
    return true

## In a dungeon the map shows its door, and the log takes its texts.
func inside() -> bool:
    leave()
    world = load("res://scenes/CliffMonastery.tscn").instantiate()
    root.add_child(world)
    current_scene = world
    bind()
    await tick(90)
    await key(KEY_M)
    check(view().get("Inside") == "The Cliff Monastery" and view().get("HereOnLand").distance_to(Vector2(249, 636)) < 1., "the door of the dungeon: %s" % view().get("Inside"))
    await key(KEY_E)
    check("The Cliff Monastery" in log_().get("ChapterTitles") and log_().get("ChapterNow") == "The Cliff Monastery", "and its chapter: %s" % log_().get("ChapterTitles"))
    await key(KEY_ESCAPE)
    check(not book().get("Open") and not paused, "Esc closes the book, and nothing else opens")
    await key(KEY_I)
    check(satchel_().get("Open"), "the satchel")
    await key(KEY_ESCAPE)
    check(not satchel_().get("Open") and not paused, "Esc closes the satchel in the same way")
    return true

## The meadow is on no map, and in the arena the key is taken.
func ways_() -> bool:
    for scene in ["TestRoom", "Arena"]:
        leave()
        world = load("res://scenes/%s.tscn" % scene).instantiate()
        root.add_child(world)
        current_scene = world
        bind()
        await tick(60)
        if scene == "TestRoom":
            await key(KEY_M)
            check(book().get("Open") and view().get("HereOnLand") == Vector2.INF, "a map without the hero")
            await key(KEY_M)
        else:
            await key(KEY_M)
            check(not book().get("Open"), "M calls the enemies")
            if paused: await press("ui_cancel")
            await tick(5)
            await key(KEY_J)
            check(book().get("Open") and book().get("PageName") == "Log", "J opens the log")
            await key(KEY_E)
            check(book().get("PageName") == "Log", "and there is no map behind it")
            await key(KEY_J)
    return true
