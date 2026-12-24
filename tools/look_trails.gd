# Pictures of the small puzzles at work. The hero comes along, out of sight, because they rest while nobody is near.
#   godot --path . --resolution 1280x720 --script tools/look_trails.gd -- --to=<folder> --done=two_lamps "LettersOnTheWind:_nearTurn=4,_farSlide=3|282.6,565.6,33,-90,-2"
# A picture is x,z,height above the sea,yaw (0 = north, 90 = west),pitch. In front of it, up to a |, a trail and what is to be
# set in it, or called without arguments: name(), or used by the hero: @Name. Behind another | the seconds to wait first.
extends SceneTree

func _initialize(): run.call_deferred()

func run():
    root.unfocusable = true
    root.position = DisplayServer.screen_get_position(DisplayServer.get_primary_screen()) + (DisplayServer.screen_get_size(DisplayServer.get_primary_screen()) - root.size) / 2
    var folder := ""
    var views := []
    var hour := 15.76
    var world = load("res://scenes/World.tscn").instantiate()
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--to="): folder = arg.substr(5)
        elif arg.begins_with("--hour="): hour = float(arg.substr(7))
        elif arg.begins_with("--done="): world.call("Prepare", PackedStringArray(arg.substr(7).split(",")), true)
        elif not arg.begins_with("--"): views.append(arg)
    root.add_child(world)
    current_scene = world
    world.get_node("DayNight").set("Running", false)
    world.get_node("DayNight").set("Hour", hour)
    world.get_node("Threats").set("Active", false)
    # --low: after the dam has been opened.
    if "--low" in OS.get_cmdline_user_args(): world.call("Ebb", true)
    var hero: Node3D = get_first_node_in_group("player")
    for i in 24: await physics_frame
    # --hud: with everything that is written on the picture.
    if not "--hud" in OS.get_cmdline_user_args():
        for layer in world.find_children("*", "CanvasLayer", true, false): layer.visible = false
    var eye := Camera3D.new()
    eye.fov = 62
    eye.near = .08
    eye.far = 2400
    root.add_child(eye)
    for k in views.size():
        var parts: PackedStringArray = views[k].split("|")
        var orders := ""
        if ":" in parts[0]:
            orders = parts[0]
            parts.remove_at(0)
        var at: Array = Array(parts[0].split(",")).map(func(v): return float(v))
        var turn := deg_to_rad(at[3])
        var spot := Vector3(at[0], at[2], at[1])
        # A little behind the picture, on whatever is there.
        hero.visible = true
        hero.call("Teleport", spot + Vector3(sin(turn), 0, cos(turn)) * .8 + Vector3.DOWN * .6, turn)
        for i in 20: await physics_frame
        if orders:
            var trail: Node = world.get_node(orders.get_slice(":", 0))
            for order in orders.get_slice(":", 1).split(","):
                if order.begins_with("@"): trail.get_node(order.substr(1)).call("Use", hero)
                elif order.ends_with("()"): trail.call(order.trim_suffix("()"))
                else: trail.set(order.get_slice("=", 0), str_to_var(order.get_slice("=", 1)))
        var wait := float(parts[1]) if parts.size() > 1 else .8
        for i in int(wait * 60): await physics_frame
        hero.visible = false
        eye.position = spot
        eye.rotation = Vector3(deg_to_rad(at[4]), turn, 0)
        # With "own" at the end the picture is what the hero sees, for example through a sight.
        if parts.size() < 3: eye.make_current()
        for i in 12: await process_frame
        root.get_texture().get_image().save_jpg("%s/%02d.jpg" % [folder, k], .9)
    quit()
