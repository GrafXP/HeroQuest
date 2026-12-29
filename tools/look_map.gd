# Pictures of the travel book, in both languages. Opens a window for a few seconds.
#   godot --path . --resolution 1600x900 --script tools/look_map.gd -- --to=<folder> [--lang=de] [--low]
extends SceneTree

func _initialize(): run.call_deferred()

func tap(action: String):
    for down in [true, false]:
        var e := InputEventAction.new()
        e.action = action
        e.pressed = down
        Input.parse_input_event(e)
        await physics_frame
        await physics_frame

func snap(path: String):
    for i in 12: await process_frame
    root.get_texture().get_image().save_jpg(path, .92)

func run():
    root.unfocusable = true
    root.position = DisplayServer.screen_get_position(DisplayServer.get_primary_screen()) + (DisplayServer.screen_get_size(DisplayServer.get_primary_screen()) - root.size) / 2
    var folder := ""
    for arg in OS.get_cmdline_user_args(): if arg.begins_with("--to="): folder = arg.substr(5)
    var done := ["dungeon_1_monastery", "home_barrow", "trail_a1", "trail_a2", "camp_smoke", "titan_weft"]
    if "--low" in OS.get_cmdline_user_args(): done.append("lake_fallen")
    var world = load("res://scenes/World.tscn").instantiate()
    world.call("Prepare", PackedStringArray(done), true)
    root.add_child(world)
    current_scene = world
    world.get_node("Threats").set("Active", false)
    var hero: Node3D = get_first_node_in_group("player")
    var scout: Node = world.get_node("Scout")
    # A walk through the south and the west.
    for id in ["fire_home", "trail_a3", "trail_a4", "secret_oak", "mark_wreck", "fire_pilgrims", "trail_a5", "trail_a6", "trail_j1", "fire_edge", "trail_h1", "view_west", "trail_b1", "trail_b2", "secret_skerry", "secret_lamps", "camp_rock", "fire_ferry", "trail_d1", "mark_pier", "trail_c1", "trail_c2", "trail_a1"]:
        hero.call("Teleport", scout.call("WhereIs", id) + Vector3(1.4, .3, 0), .8)
        for i in 18: await physics_frame
        if id == "mark_pier": await snap(folder + "/note.jpg")
        # Two of the question marks are read, all others are not.
        if id in ["trail_a1", "trail_a4"]: world.find_child("Sign_" + id.substr(6), true, false).call("Use", hero)
    # What stands in the texts of the game itself.
    for words in [["BreadForTheRoad", ["BadPrint", "GoodPrint", "Ramp"]]]:
        var code := FileAccess.get_file_as_string("res://scripts/World/Island/Trails/%s.cs" % words[0])
        for name in words[1]: world.get_node(words[0]).call("Tell", code.get_slice('const string %s = "' % name, 1).get_slice('";', 0))
    for i in 30: await physics_frame
    var book: Node = world.get_node("UI/Hud/TravelBook")
    await tap("map")
    await snap(folder + "/map_near.jpg")
    var view: Node = book.find_child("MapView", true, false)
    view.call("Closer", .05)
    view.set("size", view.get("size"))
    await snap(folder + "/map_all.jpg")
    view.call("Closer", 5.)
    view.call("LookAt", Vector2(scout.call("WhereIs", "trail_a5").x, scout.call("WhereIs", "trail_a5").z))
    await snap(folder + "/map_place.jpg")
    view.call("LookAt", Vector2(scout.call("WhereIs", "trail_a4").x, scout.call("WhereIs", "trail_a4").z))
    await snap(folder + "/map_read.jpg")
    await tap("quest_log")
    await snap(folder + "/log.jpg")
    quit()
