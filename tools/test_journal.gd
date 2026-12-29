# Saving, the volume and the language, played through the menus with real inputs. After dotnet build:
#   godot --headless --path . --fixed-fps 60 --script tools/test_journal.gd -- --only=keep,parting
# Scenarios are independent, so run several processes side by side. Every process saves into an empty folder of its own.
# "first" and "second" belong together and need two processes, one after the other, with the same -- --saves=<empty folder>.
extends "res://tools/test_mechanics.gd"

const PAGES := ["keep", "parting", "anywhere", "inside", "gone", "tanks", "fights", "button", "entrance", "older", "anew", "slots", "copies", "damaged", "coffer", "painting", "sound", "loud", "tongues"]
const MENU := "res://scenes/MainMenu.tscn"
const ISLAND := "res://scenes/World.tscn"
const HOUSE := "res://scenes/CliffMonastery.tscn"
const MILL := "res://scenes/DrownedMill.tscn"
var saves := ""

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
    for name in PAGES + ["first", "second"]:
        if only.has(name) or only.is_empty() and name in PAGES:
            scenario = name
            await load_meadow()
            saves = bag().get("Saves")
            check(saves != "" and not saves.contains("app_userdata"), "the player's own journey is out of reach")
            if name != "second":
                for file in DirAccess.get_files_at(saves) if DirAccess.dir_exists_absolute(saves) else []:
                    if file.begins_with("journey"): DirAccess.remove_absolute(saves.path_join(file))
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
            forget()
    print("Journal %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

func page(file := "journey.json") -> Dictionary:
    # Entries go to the disk beside the game. Give the last one time to arrive.
    OS.delay_msec(120)
    var text := FileAccess.get_file_as_string(saves.path_join(file))
    return JSON.parse_string(text) if text != "" else {}

func scrawl(file: String, text: String):
    var out := FileAccess.open(saves.path_join(file), FileAccess.WRITE)
    out.store_string(text)
    out.close()

## Another journey on the disk, and nothing to fall back on. Godot writes 1.0 for a 1, which is no whole number for the game.
func alter(entry: Dictionary):
    scrawl("journey.json", RegEx.create_from_string("\\.0(?=[,}\\]])").sub(JSON.stringify(entry), "", true))
    scrawl("journey.old.json", "")

func card(name: String) -> Control: return current_scene.find_child(name, true, false)
## The menu offers to go on.
func offered() -> bool: return card("GoOn") != null and card("GoOn").visible
func bytes(file: String) -> PackedByteArray: return FileAccess.get_file_as_bytes(saves.path_join(file))

## Forget everything that is not on the disk, as if the game had been closed, and open the menu.
func again():
    forget()
    player = null
    await open(MENU)

func enter(name: String, where := ISLAND, slot := 0) -> bool:
    card(name).pressed.emit()
    if name == "GoOn":
        await tick(3)
        var chosen: Control = card("Slot%d" % slot) if slot else root.gui_get_focus_owner()
        if not check(chosen != null and chosen.name.begins_with("Slot"), "the journeys to choose from: %s" % [chosen]): return false
        chosen.pressed.emit()
    if not check(await arrive(where, 900), "%s leads to %s" % [name, where]): return false
    world = current_scene
    clock_ = world.get_node_or_null("DayNight")
    bind()
    await tick(20)
    return true

func take(name: String):
    var thing: Node3D = world.get_node(name)
    player.call("Teleport", thing.global_position + Vector3(0, .3, 0), 0.)
    await tick(40)
    await press("use")
    await tick(80)

## A find is on the disk at once. After a restart everything is as it was, and the hero stands at the last fire.
func keep() -> bool:
    await again()
    check(not offered() and root.gui_get_focus_owner().name == "Journey", "nothing to go on with")
    if not await enter("Journey"): return true
    check(page().get("Gear") == ["sword"] and page().get("Place") == "Home Meadows", "the beginning is saved")
    await take("Finds/Find_torch")
    check(state() == FIND and "torch" in page()["Gear"] and "took_torch" in page()["Done"], "the torch is on the disk while it is still held up")
    await press("use")
    await tick(50)
    bag().call("Put", "honey", 2)
    clock_.set("Hour", 11.)
    await put(508., 822., Vector3(506, 0, 820))
    await tick(20)
    await press("use")
    await tick(20)
    await press("ui_accept")
    await tick(700)
    var rested := player.global_position
    var hour: float = clock_.get("Hour")
    check(page()["Food"].size() == 1 and page()["Food"][0]["Count"] == 2 and absf(page()["Hour"] - hour) < .3, "resting saves the honey and the hour: %s, %.2f, now %.2f" % [page()["Food"], page()["Hour"], hour])
    # On the way nobody may notice it. The entry is made between two frames, so time a whole frame with and without it.
    var worst := [0, 0]
    for i in 40:
        if i % 2: bag().call("KeepSoon")
        var start := Time.get_ticks_usec()
        await process_frame
        worst[i % 2] = maxi(worst[i % 2], Time.get_ticks_usec() - start)
    var start := Time.get_ticks_usec()
    bag().call("Keep")
    print("  slowest frame %.1f ms, with an entry %.1f ms; leaving waits %.1f ms" % [worst[0] / 1000., worst[1] / 1000., (Time.get_ticks_usec() - start) / 1000.])
    # The player walks on, finds nothing more and pulls the plug.
    await put(560., 800.)
    await again()
    check(root.gui_get_focus_owner() == card("GoOn") and card("GoOn").get("Line").contains("Day 1") and card("GoOn").get("Line").contains("Home Meadows"), "the menu says where: %s" % card("GoOn").get("Line"))
    if not await enter("GoOn"): return true
    check(flat(player.global_position, rested) < 3. and player.is_on_floor(), "back at the fire: %.1v, rested at %.1v" % [player.global_position, rested])
    check(absf(clock_.get("Hour") - hour) < .3, "at the same hour")
    check(bag().call("Has", "torch") and not bag().call("Has", "glider") and bag().call("Count", "honey") == 2 and bag().get("AtHandNow") == "honey", "with what was in the satchel, and nothing else")
    check(world.get_node_or_null("Finds/Find_torch") == null, "the torch lies there no more")
    return true

## Leaving for the menu saves. A walk over the equipped island or the meadow leaves the journey alone.
func leave_by_menu():
    await press("pause")
    check(card("Menu").get("Line") != "", "the pause says that the journey is kept")
    card("Menu").pressed.emit()
    check(await arrive(MENU), "back to the menu")
    player = null
    await tick(5)

func parting() -> bool:
    await again()
    if not await enter("Journey"): return true
    bag().call("Put", "apple", 3)
    check(page()["Food"].is_empty(), "apples alone are not worth an entry")
    await leave_by_menu()
    check(page()["Food"].size() == 1, "but they are kept when the hero leaves")
    var before := FileAccess.get_file_as_string(saves.path_join("journey.json"))
    if not await enter("World"): return true
    check(bag().call("Has", "spear"), "the other island has everything")
    await press("pause")
    check(card("Menu").get("Line") == "", "and promises nothing")
    await press("pause")
    root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
    await tick(5)
    check(FileAccess.get_file_as_string(saves.path_join("journey.json")) == before, "nothing of it is written down")
    await open(MENU)
    if not await enter("GoOn"): return true
    check(not bag().call("Has", "spear") and bag().call("Count", "apple") == 3, "the journey goes on as it was")
    # The cross of the window.
    bag().call("Put", "bread", 1)
    root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
    check(page()["Food"].size() == 2, "closing the window saves too")
    # Whatever is found on the way is kept within ten seconds.
    bag().call("Put", "jerky", 1)
    await tick(60 * 11)
    check(page()["Food"].size() == 3, "and so do ten seconds of play")
    return true

## Into a dungeon on a journey, as if its rooms had been opened up to this step.
func open_house(step := "", scene := HOUSE):
    leave()
    player = null
    var house: Node = load(scene).instantiate()
    house.call("Prepare", step, false)
    root.add_child(house)
    current_scene = house
    world = house
    bind()
    await tick(30)

## Saves, closes the game, starts it again and goes on. Returns how far the hero is from where he stood.
func round_trip(where: String) -> float:
    var before := player.global_position
    check(bag().call("Keep"), "saved")
    await again()
    if not await enter("GoOn", where): return 99.
    await tick(20)
    return player.global_position.distance_to(before)

## On the island it goes on at the very place, not at the last fire: in a field, on a bridge, in the water, in mid-air.
func anywhere() -> bool:
    await again()
    if not await enter("Journey"): return true
    var fire := player.global_position
    await put(640., 700., Vector3(700, 0, 700))
    await tick(100)
    var facing: Vector3 = player.get("Facing")
    var off := await round_trip(ISLAND)
    check(off < .1 and player.get("Facing").dot(facing) > .99 and player.is_on_floor(), "in a field: %.2f m off" % off)
    check(page()["Place"] == world.get("RegionName").capitalize() or page()["Place"] != "", "the menu knows the region: %s" % page()["Place"])
    check(Vector3(page()["X"], page()["Y"], page()["Z"]).distance_to(fire) < 1., "and the last fire is still known")
    # A fall leads to the fire, as before.
    player.call("Respawn")
    await tick(5)
    check(flat(player.global_position, fire) < 1., "a defeat leads to the fire: %.1v" % player.global_position)
    # On a bridge: nothing but the bridge is under the feet.
    var ends: Array = world.call("BridgeEnds", 0)
    var middle: Vector3 = (ends[0] + ends[1]) / 2.
    player.call("Teleport", middle + Vector3.UP * 1.2, 0.)
    await tick(60)
    off = await round_trip(ISLAND)
    check(off < .1 and player.is_on_floor() and player.global_position.y > ends[2].y, "on a bridge: %.2f m off" % off)
    # High above the ground: where the feet last stood.
    var stood := player.global_position
    player.call("Teleport", stood + Vector3.UP * 14., 0.)
    await tick(12)
    check(state() == AIR, "in the air")
    await round_trip(ISLAND)
    check(player.global_position.distance_to(stood) < .1, "a fall goes on where it began: %.1v, was %.1v" % [player.global_position, stood])
    # In the sea, far enough from the beach.
    var sea := Vector3.INF
    for i in 400:
        var at_ := Vector3(540. + i, 0, 790. + i * .6)
        if world.call("WaterAt", at_.x, at_.z) > -900. and world.call("WaterAt", at_.x, at_.z) - world.call("HeightAt", at_.x, at_.z) > 3.:
            sea = at_
            break
    if not check(sea != Vector3.INF, "there is deep water"): return true
    player.call("Teleport", Vector3(sea.x, world.call("WaterAt", sea.x, sea.z) - 1.2, sea.z), 0.)
    await tick(90)
    check(state() == SWIM, "swimming at %.1v" % player.global_position)
    off = await round_trip(ISLAND)
    check(state() == SWIM and off < .4, "it goes on swimming: %.2f m off" % off)
    return true

## In a dungeon: the same house, the same place, everything opened, and the menu says which house it is.
func inside() -> bool:
    await open_house("hall")
    for spot in [Vector3(0, 0, 0), Vector3(4, 0, 2.4), Vector3(30, 8, 0)]:
        player.call("Teleport", spot + Vector3.UP * 4., PI / 2.)
        await tick(90)
        check(player.is_on_floor(), "somewhere in the house: %.1v" % player.global_position)
        var off := await round_trip(HOUSE)
        check(off < .1 and player.is_on_floor(), "%.1v: %.2f m off" % [player.global_position, off])
    check(world.call("Knows", "hall") and page()["Place"] == "The Cliff Monastery", "nothing is forgotten: %s" % page()["Place"])
    await again()
    check(card("GoOn").get("Line").contains("The Cliff Monastery"), "the menu says where: %s" % card("GoOn").get("Line"))
    if not await enter("GoOn", HOUSE): return true
    # Without a word: ten seconds later the disk knows the new place.
    player.call("Teleport", Vector3(49.6, 12.05, 0), 0.)
    await tick(60 * 11)
    check(absf(page()["At"][0] - 49.6) < .2 and page()["Scene"] == HOUSE, "and it saves itself in here too: %s" % [page()["At"]])
    # Through the door onto the island: the journey follows at once.
    var door: Node = world.find_child("WayOut", true, false)
    door.call("Leave")
    check(await arrive(ISLAND, 900), "out onto the island")
    world = current_scene
    bind()
    await tick(30)
    check(page()["Scene"] == ISLAND and page()["Place"] == "High Cliffs", "the disk knows: %s, %s" % [page()["Scene"], page()["Place"]])
    return true

## The place is no more: a lift has gone back, a gate has shut. Then the last firm ground, then the last resting place.
func gone() -> bool:
    await open_house("hall")
    player.call("Teleport", Vector3(30, 9, 0), PI / 2.)
    await tick(60)
    var firm := player.global_position
    bag().call("Keep")
    var whole := page()
    for what in [["nothing under the feet", [firm.x, firm.y + 9., firm.z, 0.], null], ["inside a wall", [firm.x, firm.y - .8, firm.z, 0.], null], ["neither of them", [0., 60., 0., 0.], [0., 61., 0., 0.]]]:
        var changed := whole.duplicate(true)
        changed["At"] = what[1]
        if what[2]: changed["Firm"] = what[2]
        await again()
        alter(changed)
        await again()
        if not await enter("GoOn", HOUSE): return true
        var goal: Vector3 = firm if what[2] == null else Vector3(whole["Back"][0], whole["Back"][1], whole["Back"][2])
        await tick(20)
        check(player.global_position.distance_to(goal) < .3 and player.is_on_floor() and player.get("Hearts") == player.get("MaxHearts"), "%s: %.1v, should be %.1v" % [what[0], player.global_position, goal])
    # A scene that is no longer in the game leads to the last fire on the island.
    var lost := whole.duplicate(true)
    lost["Scene"] = "res://scenes/Nowhere.tscn"
    await again()
    alter(lost)
    await again()
    if not await enter("GoOn"): return true
    check(flat(player.global_position, Vector3(whole["X"], 0, whole["Z"])) < 1. and player.is_on_floor(), "a house that is no more: %.1v" % player.global_position)
    return true

## Whoever stops in the middle of the puzzle with the three tanks finds the water as it was. Entries from before that was
## kept, and such that cannot be, begin with a full tank and open all the same.
func tanks() -> bool:
    await open_house("float", MILL)
    player.call("Teleport", Vector3(5.86, 1.25, 47.31), PI)
    await tick(60)
    var stood := player.global_position
    bag().call("Keep")
    var whole := page()
    check(whole.get("Left") == {}, "nothing has been poured yet: %s" % [whole.get("Left")])
    for kind in [[null, "800 from 8"], [{}, "800 from 8"], [{"mill_lower_tanks": "3,2,3,1"}, "323 from 5"], [{"mill_lower_tanks": "1,5,2,2"}, "152 from 3"], [{"mill_lower_tanks": "9,9,9,0"}, "800 from 8"],
            [{"mill_lower_tanks": "8,0"}, "800 from 8"], [{"mill_lower_tanks": "0,5,3,7"}, "800 from 8"], [{"mill_lower_tanks": "water"}, "800 from 8"], [{"mill_lower_tanks": ""}, "800 from 8"]]:
        var changed := whole.duplicate(true)
        changed.erase("Left")
        if kind[0] != null: changed["Left"] = kind[0]
        await again()
        alter(changed)
        await again()
        if not await enter("GoOn", MILL): return true
        check(world.get("Measured") == kind[1], "%s: %s" % [kind[0], world.get("Measured")])
        check(player.global_position.distance_to(stood) < .3 and player.is_on_floor(), "%s: at %.1v, stood at %.1v" % [kind[0], player.global_position, stood])
        if kind[1] != "323 from 5": continue
        # The wheel turns, the game is closed at once, and the next day it still points there.
        await stand(Vector3(4.6, 1.2, 44.3), Vector3(4.6, 1.2, 43.2))
        await tick(10)
        await press("use")
        await tick(20)
        check(page()["Left"]["mill_lower_tanks"] == "3,2,3,2", "on the disk: %s" % [page()["Left"]])
        await round_trip(MILL)
        check(world.get("Measured") == "323 from 3" and world.find_child("Tank3", true, false).get("Chosen"), "and back again: %s" % world.get("Measured"))
    return true

## Whoever stops in the middle of a fight with a warden is there again, and so is the warden, with all its strength. A
## defeat leads out of the room as always, and its door is open.
func fights() -> bool:
    for lair in [["CliffMonastery", "pad"], ["Lighthouse", "wick"], ["DrownedMill", "arm"], ["OvergrownCrypt", "fist"], ["ForgeInTheSnow", "sleeves"], ["BeneathTheLand", "polish"]]:
        var scene: String = "res://scenes/%s.tscn" % lair[0]
        await open_house(lair[1], scene)
        var room: Node3D = world.find_child("Lair", true, false)
        var gate: Node3D = room.get_node(room.get("Entrance"))
        var way := (gate.global_position - room.global_position).slide(Vector3.UP)
        # First the last resting place before the door, then in.
        var before := gate.global_position + way.normalized() * 2.5
        player.call("SetCheckpoint", before + Vector3.UP * .1, 0.)
        player.call("Teleport", (room.global_position + way.normalized() * (room.get("Size").x / 2. - 1.4)) * Vector3(1, 0, 1) + Vector3.UP * (gate.global_position.y + .3), atan2(way.x, way.z))
        await tick(60)
        check(room.get("_running") and not gate.get("IsOpen"), "%s: the fight has begun" % lair[0])
        if not check(player.is_on_floor(), "%s: on the floor" % lair[0]): continue
        var stood := player.global_position
        bag().call("Keep")
        await again()
        if not await enter("GoOn", scene): return true
        check(player.global_position.distance_to(stood) < .5, "%s: in the room again: %.1v, was %.1v" % [lair[0], player.global_position, stood])
        room = world.find_child("Lair", true, false)
        gate = room.get_node(room.get("Entrance"))
        await tick(40)
        var boss: Node = room.get("Boss")
        check(room.get("_running") and not gate.get("IsOpen") and boss.get("Health") == boss.get("MaxHealth"), "%s: it begins anew, %s of %s" % [lair[0], boss.get("Health"), boss.get("MaxHealth")])
        player.call("Respawn")
        await tick(90)
        check(flat(player.global_position, before) < 1. and not room.get("_running") and gate.get("IsOpen"), "%s: a defeat leads out, and the door is open: %.1v" % [lair[0], player.global_position])
    return true

## The card in the pause, and F5 without it.
func button() -> bool:
    await again()
    if not await enter("Journey"): return true
    await tick(30)
    bag().call("Put", "apple", 1)
    await put(560., 800.)
    await tick(30)
    await press("save_journey")
    check(page()["Food"].size() == 1 and absf(page()["At"][0] - 560.) < .2, "F5 saves on the spot: %s" % [page()["At"]])
    check(player.get("Remarked").begins_with("Saved:") and player.get("Remarked").contains("Day 1") and not paused, "and says so: %s" % player.get("Remarked"))
    bag().call("Put", "bread", 1)
    await press("pause")
    var before: String = card("Save").get("Line")
    await press("ui_down")
    check(root.gui_get_focus_owner() == card("Save"), "the card comes right after the first one")
    await press("ui_accept")
    check(page()["Food"].size() == 2 and card("Save").get("Line").begins_with("Saved:") and paused, "the card saves too: %s" % card("Save").get("Line"))
    check(card("Entrance") == null, "outside there is no entrance to go back to")
    await press("pause")
    await press("pause")
    check(card("Save").get("Line") == before, "the next time it can be pressed again")
    await press("pause")
    # Whoever only looks around has nothing to save.
    await again()
    if not await enter("World"): return true
    var text := FileAccess.get_file_as_string(saves.path_join("journey.json"))
    await press("save_journey")
    check(player.get("Remarked") == "Only a journey can be saved." and card("Save") == null, "not here: %s" % player.get("Remarked"))
    OS.delay_msec(120)
    check(FileAccess.get_file_as_string(saves.path_join("journey.json")) == text, "and the journey is untouched")
    return true

## Whoever is stuck gets out: to the door of the house, with everything that has been solved.
func entrance() -> bool:
    await open_house("hall")
    player.call("Teleport", Vector3(0, 4, 0), 0.)
    await tick(90)
    await press("pause")
    for i in 2: await press("ui_down")
    check(root.gui_get_focus_owner() == card("Entrance"), "the pause offers it")
    var old := current_scene
    player = null
    await press("ui_accept")
    await tick(60)
    world = current_scene
    bind()
    await tick(20)
    check(world != old and not paused and flat(player.global_position, Vector3(49.6, 0, 0)) < .5 and player.is_on_floor(), "at the door: %.1v" % player.global_position)
    check(world.call("Knows", "hall"), "and the hall still lies below")
    var off := await round_trip(HOUSE)
    check(off < .1, "from there the journey goes on as well: %.2f m off" % off)
    return true

## A file from before the place was kept: it goes on at the last fire.
func older() -> bool:
    await again()
    if not await enter("Journey"): return true
    await put(640., 700.)
    await tick(30)
    bag().call("Keep")
    var old := page()
    for key in ["Scene", "At", "Firm", "Back"]: old.erase(key)
    await again()
    alter(old)
    await again()
    if not await enter("GoOn"): return true
    check(flat(player.global_position, Vector3(old["X"], 0, old["Z"])) < 1. and player.is_on_floor(), "at the fire: %.1v" % player.global_position)
    return true

## A new journey goes to a place of its own. The one that is there already stays as it is, to the last byte.
func anew() -> bool:
    await again()
    if not await enter("Journey"): return true
    await take("Finds/Find_torch")
    await press("use")
    await tick(50)
    await leave_by_menu()
    var first := [bytes("journey.json"), bytes("journey.old.json")]
    check(first[0].size() > 100 and card("Journey").get("Line").begins_with("Sword and shield"), "there is one journey")
    if not await enter("Journey"): return true
    check(not bag().call("Has", "torch") and page("journey_2.json")["Gear"] == ["sword"], "the second one begins with sword and shield")
    # Everything that saves: time, a find, F5, the pause, the cross of the window.
    await take("Finds/Find_torch")
    await press("use")
    await tick(60 * 12)
    bag().call("Put", "apple", 2)
    await press("save_journey")
    check(player.get("Remarked").begins_with("Saved:"), "F5")
    await press("pause")
    check(card("Save").get("Line").begins_with("Journey 2."), "the pause says which one it is: %s" % card("Save").get("Line"))
    await press("pause")
    root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
    await leave_by_menu()
    check(page("journey_2.json")["Food"].size() == 1, "the second one is saved")
    check([bytes("journey.json"), bytes("journey.old.json")] == first, "and the first one is untouched, to the last byte")
    check(card("GoOn").get("Line") == "2 journeys are saved", "the menu counts them: %s" % card("GoOn").get("Line"))
    # An entry that is still on its way when another journey is opened goes where it belongs.
    if not await enter("GoOn", ISLAND, 2): return true
    bag().call("Put", "bread", 3)
    bag().call("KeepSoon")
    await tick(1)
    player = null
    await open(MENU)
    if not await enter("GoOn", ISLAND, 1): return true
    check(bag().call("Has", "torch") and bag().call("Count", "apple") == 0 and bag().call("Count", "bread") == 0, "in the first one there are no apples and no bread")
    check(page("journey_2.json")["Food"].size() == 2 and page()["Food"].is_empty(), "each has its own things: %s, %s" % [page("journey_2.json")["Food"], page()["Food"]])
    return true

## The page with all of them: with the keys, from the first to the last place.
func slots() -> bool:
    await again()
    for i in 6:
        if not await enter("Journey"): return true
        bag().call("Put", "apple", i % 5 + 1)
        await leave_by_menu()
        check(FileAccess.file_exists(saves.path_join("journey.json" if i == 0 else "journey_%d.json" % (i + 1))), "journey %d has a file" % (i + 1))
    var all := {}
    for file in DirAccess.get_files_at(saves): all[file] = bytes(file)
    check(card("Journey").get("Line").contains("All 6 places are taken"), "no place is left: %s" % card("Journey").get("Line"))
    await press("ui_down")
    await press("ui_accept")
    await tick(40)
    check(current_scene.scene_file_path == MENU and card("SlotsPage") != null and root.gui_get_focus_owner().name == "Slot6", "it leads to the page, to the last one played: %s" % root.gui_get_focus_owner().name)
    await press("ui_up")
    check(root.gui_get_focus_owner().name == "Slot5", "up")
    await press("ui_right")
    await press("ui_right")
    check(root.gui_get_focus_owner().name == "Delete5", "to the right of it: %s" % root.gui_get_focus_owner().name)
    await press("ui_accept")
    await press("ui_accept")
    await tick(60)
    check(FileAccess.file_exists(saves.path_join("journey_5.json")) and card("Slot5").get("Line").contains("Press Delete again"), "a double click deletes nothing: %s" % card("Slot5").get("Line"))
    await press("ui_left")
    check(card("Slot5").get("Line").contains("Day 1"), "looking elsewhere takes it back: %s" % card("Slot5").get("Line"))
    await press("ui_right")
    await press("ui_accept")
    await tick(60)
    await press("ui_accept")
    await tick(3)
    check(not FileAccess.file_exists(saves.path_join("journey_5.json")) and root.gui_get_focus_owner().name == "Slot5" and card("Slot5").get("Line").begins_with("Free"), "now its place is free")
    var gone := Array(DirAccess.get_files_at(saves.path_join("removed"))).filter(func(f): return f.ends_with("_journey_5.json"))
    check(gone.size() == 1 and FileAccess.get_file_as_bytes(saves.path_join("removed").path_join(gone[0])) == all["journey_5.json"], "but it is not lost: %s" % [gone])
    for file in all: if not file.begins_with("journey_5"): check(bytes(file) == all[file], "%s is untouched" % file)
    await press("ui_cancel")
    await tick(3)
    check(card("SlotsPage") == null and root.gui_get_focus_owner().name == "Journey" and card("GoOn").get("Line") == "5 journeys are saved", "and back: %s" % card("GoOn").get("Line"))
    # Every one of them leads to its own things.
    for i in [2, 6, 1]:
        if not await enter("GoOn", ISLAND, i): return true
        check(bag().call("Count", "apple") == (i - 1) % 5 + 1, "journey %d: %d apples" % [i, bag().call("Count", "apple")])
        await leave_by_menu()
    # In the free place, from the page.
    if not await enter("GoOn", ISLAND, 5): return true
    check(bag().call("Count", "apple") == 0 and page("journey_5.json")["Food"].is_empty(), "a new journey in the free place")
    return true

## A copy is the same journey, and from then on another one.
func copies() -> bool:
    await again()
    if not await enter("Journey"): return true
    await take("Finds/Find_torch")
    await press("use")
    await tick(50)
    await leave_by_menu()
    var first := [bytes("journey.json"), bytes("journey.old.json")]
    await press("ui_accept")
    await tick(3)
    await press("ui_right")
    check(root.gui_get_focus_owner().name == "Copy1", "beside the journey: %s" % root.gui_get_focus_owner().name)
    await press("ui_accept")
    await tick(3)
    check(root.gui_get_focus_owner().name == "Slot2" and bytes("journey_2.json") == first[0], "the same once more, in the next place")
    await press("ui_accept")
    if not check(await arrive(ISLAND, 900), "and it can be played"): return true
    world = current_scene
    bind()
    await tick(20)
    check(bag().call("Has", "torch"), "with everything from the first one")
    bag().call("Put", "honey", 2)
    await tick(60 * 11)
    await leave_by_menu()
    check(page("journey_2.json")["Food"].size() == 1 and [bytes("journey.json"), bytes("journey.old.json")] == first, "the first one has no honey, and has not changed by a byte")
    return true

## Half a file, a file from another time, things that are gone from the game.
func damaged() -> bool:
    await again()
    if not await enter("Journey"): return true
    await take("Finds/Find_torch")
    bag().call("Keep")
    await again()
    var whole := FileAccess.get_file_as_string(saves.path_join("journey.json"))
    check("torch" in page("journey.old.json")["Gear"], "the entry before is there as well")
    scrawl("journey.json", whole.left(whole.length() / 2))
    await again()
    check(offered(), "half a file: the one before it helps out")
    if not await enter("GoOn"): return true
    check(bag().call("Has", "torch"), "with the torch")
    check("torch" in page()["Gear"], "and the latest is whole again")
    scrawl("journey.json", "")
    scrawl("journey.old.json", "\u0001\u0002 no")
    await again()
    card("GoOn").pressed.emit()
    await tick(3)
    check(card("Slot1").get("Line") == "It cannot be read" and card("Copy1") == null, "both gone: %s" % card("Slot1").get("Line"))
    card("Slot1").pressed.emit()
    await tick(30)
    check(current_scene.scene_file_path == MENU, "nobody can go on there")
    var future := whole.replace("\"Version\": 1", "\"Version\": 99")
    scrawl("journey.json", future)
    await again()
    if not await enter("Journey"): return true
    check(FileAccess.get_file_as_string(saves.path_join("journey.json")) == future and page("journey_2.json")["Gear"] == ["sword"], "a file from the future is left alone: a new journey goes beside it")
    scrawl("journey.json", whole.replace("\"torch\"", "\"torch\", \"trombone\"").replace("\"Food\": []", "\"Food\": [{\"Id\": \"soup\", \"Count\": 2}, {\"Id\": \"apple\", \"Count\": 1}]"))
    await again()
    if not await enter("GoOn", ISLAND, 1): return true
    check(bag().call("Has", "torch") and not bag().call("Has", "trombone") and bag().call("Count", "apple") == 1, "what no longer exists is left out")
    await press("satchel")
    await tick(10)
    check(bag().get("Open"), "and the satchel opens")
    await press("satchel")
    return true

## Whoever stops while the lid still moves finds the coffer shut, and nothing is lost.
func coffer() -> bool:
    await again()
    if not await enter("Journey"): return true
    var box: Node3D = world.get_node("Finds/SummitCoffer")
    player.call("Teleport", box.global_position + box.global_basis.z * 1.25 + Vector3.UP * .6, 0.)
    await tick(50)
    await press("use")
    await tick(6)
    check(box.get("Open") and bag().call("Count", "honey") == 0 and bag().call("Keep"), "saved while the lid moves")
    await again()
    if not await enter("GoOn"): return true
    box = world.get_node("Finds/SummitCoffer")
    check(not box.get("Open"), "it is shut again")
    player.call("Teleport", box.global_position + box.global_basis.z * 1.25 + Vector3.UP * .6, 0.)
    await tick(50)
    await press("use")
    await tick(90)
    check(bag().call("Count", "honey") == 2, "and the honey still in it")
    check("coffer_SummitCoffer" in page()["Done"] and page()["Food"].size() > 0, "both are written down together")
    await again()
    if not await enter("GoOn"): return true
    check(world.get_node("Finds/SummitCoffer").get("Open") and bag().call("Count", "honey") == 2, "open for good, and only once")
    return true

func stand_at(wall: Node3D):
    player.call("Teleport", wall.global_position + wall.global_basis.z * 1.4, 0.)
    await tick(50)

## The same for the painting, which thinks for a while before it gives something.
func painting() -> bool:
    await again()
    if not await enter("Journey"): return true
    for i in 3: bag().call("Put", "shard_%d" % (i + 1), 1)
    var wall: Node3D = world.find_child("Mural", true, false)
    await stand_at(wall)
    if not check(player.get("OfferedPrompt") == "Set the piece in", "in front of the wall: %s, %.1v" % [player.get("OfferedPrompt"), wall.global_position]): return true
    for i in 3:
        await press("use")
        await tick(50)
    check(wall.get("Placed") == 3 and bag().call("Count", "breath_vessel") == 0 and bag().call("Keep"), "saved before the gift")
    check(player.get("OfferedPrompt") == "", "nothing to do while it speaks")
    await again()
    if not await enter("GoOn"): return true
    wall = world.find_child("Mural", true, false)
    await stand_at(wall)
    check(wall.get("Placed") == 3 and player.get("OfferedPrompt") == "Look at it", "it waits: %s" % player.get("OfferedPrompt"))
    await press("use")
    await tick(260)
    check(state() == FIND and bag().call("Count", "breath_vessel") == 1 and "mural_whole" in page()["Done"] and page()["BonusStamina"] == 20., "there it is")
    await press("use")
    await tick(60)
    check(player.get("OfferedPrompt") == "", "once and for all")
    return true

func volume(bus: String) -> float: return AudioServer.get_bus_volume_db(AudioServer.get_bus_index(bus))

func sound() -> bool:
    var mix := {}
    for bus in ["Master", "World", "Music", "Sfx", "Ambience", "Interface"]: mix[bus] = volume(bus)
    await again()
    card("Settings").grab_focus()
    await press("ui_accept")
    await tick(3)
    check(root.gui_get_focus_owner().name == "Everything" and not card("Settings").is_visible_in_tree(), "the dials take the place of the menu")
    await press("ui_right")
    check(root.gui_get_focus_owner().get("Value") == 10 and volume("Master") == mix["Master"], "louder than ten there is not")
    await press("ui_down")
    for i in 5: await press("ui_left")
    check(root.gui_get_focus_owner().name == "Music" and root.gui_get_focus_owner().get("Value") == 5, "five notches less")
    check(absf(volume("Music") - mix["Music"] + 12.) < .1, "music %.1f dB, was %.1f" % [volume("Music"), mix["Music"]])
    check(volume("Sfx") == mix["Sfx"] and volume("Master") == mix["Master"], "only the music")
    check(root.get_node("Audio/Music").call("Playing") != "", "and one hears some of it")
    await press("ui_down")
    # With the mouse: press on a notch and pull to the very left.
    var dial := card("Sounds")
    for at_ in [Vector2(300, 27), Vector2(230, 27)]:
        var e: InputEventMouse = InputEventMouseMotion.new() if at_.x < 240 else InputEventMouseButton.new()
        if e is InputEventMouseButton:
            e.button_index = MOUSE_BUTTON_LEFT
            e.pressed = true
        e.button_mask = MOUSE_BUTTON_MASK_LEFT
        e.position = dial.get_global_transform_with_canvas() * at_
        root.push_input(e, true)
        check(dial.get("Value") == (3 if at_.x > 240 else 0), "the mouse sets %d" % dial.get("Value"))
    for bus in ["Sfx", "Ambience", "Interface"]: check(AudioServer.is_bus_mute(AudioServer.get_bus_index(bus)), "%s is silent" % bus)
    var up := InputEventMouseButton.new()
    up.button_index = MOUSE_BUTTON_LEFT
    up.position = dial.get_global_transform_with_canvas() * Vector2(230, 27)
    root.push_input(up, true)
    await press("ui_cancel")
    await tick(3)
    check(root.gui_get_focus_owner() == card("Settings") and card("SettingsPage") == null, "and back")
    var text := FileAccess.get_file_as_string(saves.path_join("settings.cfg"))
    check(text.contains("Music=5") and text.contains("Sounds=0"), "it is written down: %s" % text.replace("\n", " "))
    return true

## From the pause one hears the place around, and the pause stays.
func loud() -> bool:
    await load_world()
    for i in 900:
        await tick(1)
        if root.get_node("Audio/Music").call("Playing") != "": break
    var tunes := root.get_node("Audio/Music").get_children().filter(func(p): return p is AudioStreamPlayer and p.playing)
    if not check(tunes.size() > 0, "there is music"): return true
    await press("pause")
    check(tunes[0].stream_paused, "the pause holds it")
    await press("ui_down")
    await press("ui_accept")
    await tick(20)
    check(paused and not tunes[0].stream_paused and is_zero_approx(volume("World")), "the page lets it play at full strength")
    await press("pause")
    await tick(3)
    check(paused and card("SettingsPage") == null and root.gui_get_focus_owner().name == "Settings" and tunes[0].stream_paused, "Esc leads back to the pause, not into the game")
    await press("pause")
    check(not paused, "and from there into the game")
    return true

## Every language can be chosen, changes everything at once, and is remembered.
func tongues() -> bool:
    check(TranslationServer.get_locale() == "en", "tests begin in English")
    await again()
    if not await enter("Journey"): return true
    await press("pause")
    card("Settings").grab_focus()
    await press("ui_accept")
    await tick(3)
    for i in 3: await press("ui_down")
    var choice := root.gui_get_focus_owner()
    if not check(choice.name == "Language" and choice.get("Value") == 0, "the language stands below the dials"): return true
    var seen := []
    while true:
        var tongue := TranslationServer.get_locale()
        if tongue in seen: break
        seen.append(tongue)
        # A word with parts, a plural, a word in a table, the name of a button.
        var line := "All {0} places are taken. Delete a journey first"
        check(tongue == "en" or tr("Go on") != "Go on" and tr(line) != line and tr(line).contains("{0}"), "%s speaks" % tongue)
        await press("ui_right")
        await tick(2)
    check(seen.size() >= 2 and seen[0] == "en" and "de" in seen and TranslationServer.get_locale() == "en", "once round: %s" % [seen])
    while TranslationServer.get_locale() != "de": await press("ui_accept")
    await press("ui_cancel")
    await tick(3)
    check(FileAccess.get_file_as_string(saves.path_join("settings.cfg")).contains("language=\"de\""), "it is remembered")
    await press("pause")
    # The island speaks it as well.
    await put(508., 822., Vector3(506, 0, 820))
    await tick(20)
    check(player.get("OfferedPrompt") == "Rest" and root.get_node("GameInput") != null, "the fire")
    var thing: Node3D = world.get_node("Finds/Find_torch")
    player.call("Teleport", thing.global_position + Vector3(0, .3, 0), 0.)
    await tick(40)
    check(player.get("OfferedPrompt") == "Nehmen:   Fackel", "names in prompts: %s" % player.get("OfferedPrompt"))
    player.call("Remark", "A new day.", false)
    check(player.get("Remarked") == "Ein neuer Tag.", "the hero as well: %s" % player.get("Remarked"))
    await press("pause")
    card("Menu").pressed.emit()
    await arrive(MENU)
    player = null
    await tick(5)
    check(card("GoOn").get("Line").begins_with("Tag 1") and card("GoOn").get("Line").contains("Heimwiesen"), "the saved journey: %s" % card("GoOn").get("Line"))
    # A change in this menu reaches the line that is put together from parts.
    card("Settings").pressed.emit()
    await tick(3)
    card("Language").grab_focus()
    while TranslationServer.get_locale() != "en": await press("ui_right")
    await press("ui_cancel")
    await tick(3)
    check(card("GoOn").get("Line").begins_with("Day 1"), "and back to English: %s" % card("GoOn").get("Line"))
    return true

# ---- two processes ----------------------------------------------------------------------------
func first() -> bool:
    await again()
    if not await enter("Journey"): return true
    await take("Finds/Find_torch")
    await press("use")
    await tick(50)
    await press("pause")
    for i in 2: await press("ui_down")
    await press("ui_accept")
    await tick(3)
    await press("ui_left")
    await press("ui_cancel")
    await press("pause")
    # No farewell: the process ends as if the plug had been pulled.
    print("Journal first - %d checks, %d failures" % [checks, failures])
    OS.kill(OS.get_process_id())
    return true

func second() -> bool:
    check(is_equal_approx(snappedf(volume("Master"), .1), -1.8), "the volume of the last time: %.1f dB" % volume("Master"))
    await open(MENU)
    if not check(card("GoOn") != null, "the journey is there"): return true
    if not await enter("GoOn"): return true
    check(bag().call("Has", "torch") and not bag().call("Has", "spear"), "with the torch and without the spear")
    return true
