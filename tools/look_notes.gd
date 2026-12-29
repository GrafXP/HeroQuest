# Pictures of the puzzles with their notes and marks, as the player sees them. Opens a window for a few seconds.
#   godot --path . --resolution 1600x900 --script tools/look_notes.gd -- --to=<folder> --lang=de [--done=trail_a1,...] [--bare] a1 c5:2 ...
# At the question mark of a puzzle, and behind a colon how often the key is pressed there: a1 only shows the marks. --bare: only with sword, glider and bow.
extends SceneTree

func _initialize(): run.call_deferred()

func run():
    root.unfocusable = true
    root.position = DisplayServer.screen_get_position(DisplayServer.get_primary_screen()) + (DisplayServer.screen_get_size(DisplayServer.get_primary_screen()) - root.size) / 2
    var folder := ""
    var done := []
    var which := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--to="): folder = arg.substr(5)
        elif arg.begins_with("--done="): done = arg.substr(7).split(",")
        elif not arg.begins_with("--"): which.append(arg)
    var bare := "--bare" in OS.get_cmdline_user_args()
    var world = load("res://scenes/World.tscn").instantiate()
    world.call("Prepare", PackedStringArray(done), not bare)
    root.add_child(world)
    current_scene = world
    world.get_node("DayNight").set("Running", false)
    world.get_node("DayNight").set("Hour", 11.)
    world.get_node("Threats").set("Active", false)
    var hero: Node3D = get_first_node_in_group("player")
    if bare: for tool in ["glider", "bow"]: world.get_node("UI/Hud/Satchel").call("Put", tool, 1)
    var readers: Array = world.find_children("*", "Node3D", true, false).filter(func(n): return n.get("Id") != null and n.has_method("Use") and str(n.name).begins_with("Sign_"))
    for pick in which:
        var id: String = "trail_" + pick.get_slice(":", 0)
        for n in readers:
            if n.get("Id") != id: continue
            var front: Vector3 = n.global_basis.z.normalized()
            # It takes its place when somebody comes near.
            for i in 2:
                hero.call("Teleport", n.global_position + Vector3.UP * .3, atan2(front.x, front.z))
                for k in 60: await physics_frame
            for i in int(pick.get_slice(":", 1)) if ":" in pick else 0:
                n.call("Use", hero)
                for k in 30: await physics_frame
            for i in 30: await process_frame
            root.get_texture().get_image().save_jpg("%s/%s.jpg" % [folder, pick.replace(":", "_")], .92)
            break
    quit()
