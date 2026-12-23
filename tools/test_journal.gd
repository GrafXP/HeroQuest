# Saving, the volume and the language, played through the menus with real inputs. After dotnet build:
#   godot --headless --path . --fixed-fps 60 --script tools/test_journal.gd -- --only=keep,parting
# Scenarios are independent, so run several processes side by side. Every process saves into an empty folder of its own.
# "first" and "second" belong together and need two processes, one after the other, with the same -- --saves=<empty folder>.
extends "res://tools/test_mechanics.gd"

const PAGES := ["keep", "parting", "anew", "damaged", "coffer", "painting", "sound", "loud", "tongues"]
const MENU := "res://scenes/MainMenu.tscn"
const ISLAND := "res://scenes/World.tscn"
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
                for file in ["journey.json", "journey.old.json", "journey.new.json"]:
                    if FileAccess.file_exists(saves.path_join(file)): DirAccess.remove_absolute(saves.path_join(file))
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

func card(name: String) -> Button: return current_scene.find_child(name, true, false)

## Forget everything that is not on the disk, as if the game had been closed, and open the menu.
func again():
    forget()
    player = null
    await open(MENU)

func enter(name: String) -> bool:
    card(name).pressed.emit()
    if not check(await arrive(ISLAND, 900), "%s leads to the island" % name): return false
    world = current_scene
    clock_ = world.get_node("DayNight")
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
    check(card("GoOn") == null and root.gui_get_focus_owner().name == "Journey", "nothing to go on with")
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
    # Whatever is found on the way is kept within a minute.
    bag().call("Put", "jerky", 1)
    await tick(60 * 61)
    check(page()["Food"].size() == 3, "and so does a minute of play")
    return true

## A new journey takes the place of the old one only when it is chosen twice.
func anew() -> bool:
    await again()
    if not await enter("Journey"): return true
    await take("Finds/Find_torch")
    await again()
    var line: String = card("Journey").get("Line")
    await press("ui_down")
    await press("ui_accept")
    await tick(4)
    await press("ui_accept")
    await tick(60)
    check(current_scene.scene_file_path == MENU and card("Journey").get("Line").contains("Day 1 will be lost"), "it asks first, even after a double click")
    await press("ui_down")
    await press("ui_up")
    check(card("Journey").get("Line") == line, "looking elsewhere takes it back")
    await press("ui_accept")
    await tick(60)
    check(current_scene.scene_file_path == MENU and "torch" in page()["Gear"], "it asks again, and the old journey is still there")
    await press("ui_accept")
    check(await arrive(ISLAND, 900), "now it begins")
    world = current_scene
    bind()
    await tick(20)
    check(page()["Gear"] == ["sword"] and not bag().call("Has", "torch"), "from the beginning")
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
    check(card("GoOn") != null, "half a file: the one before it helps out")
    if not await enter("GoOn"): return true
    check(bag().call("Has", "torch"), "with the torch")
    check("torch" in page()["Gear"], "and the latest is whole again")
    scrawl("journey.json", "")
    scrawl("journey.old.json", "\u0001\u0002 no")
    await again()
    check(card("GoOn") == null and root.gui_get_focus_owner().name == "Journey", "both gone: only a new journey is left")
    scrawl("journey.json", whole.replace("\"Version\": 1", "\"Version\": 99"))
    await again()
    check(card("GoOn") == null, "a file from the future is left alone")
    scrawl("journey.json", whole.replace("\"torch\"", "\"torch\", \"trombone\"").replace("\"Food\": []", "\"Food\": [{\"Id\": \"soup\", \"Count\": 2}, {\"Id\": \"apple\", \"Count\": 1}]"))
    await again()
    if not await enter("GoOn"): return true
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
        var line := "Day {0} will be lost. Choose again to begin anew"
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
    player.call("Remark", "A new day.")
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
    await press("ui_down")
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
