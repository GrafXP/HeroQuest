# Takes pictures of the rooms of the Cliff Monastery and prints frame times. After dotnet build:
#   godot --path . --resolution 1600x900 --disable-vsync --script tools/look_monastery.gd -- --to=<folder> stair refectory court
# Without names it takes all of them. "--done" shows the house after the story has passed through it.
extends SceneTree

# Eye, and the point it looks at.
const VIEWS := {
    "stair": [Vector3(50.5, 14.2, 1.6), Vector3(38, 9.5, -.6)], "stairback": [Vector3(29.4, 9.8, -2.4), Vector3(44, 12, 1)], "feet": [Vector3(26, 10, 3.6), Vector3(15, 9, -.8)],
    "refectory": [Vector3(12, 9.9, 1.2), Vector3(-10, 8.6, -1.5)], "below": [Vector3(11.5, 1.8, 7.4), Vector3(-9, 8, -5)], "rafters": [Vector3(-11.6, 22, 9.6), Vector3(6, 12, -6)], "west": [Vector3(-3, 1.8, 7), Vector3(-13.5, 5, 0)],
    "ovens": [Vector3(-9.4, 2.2, 13), Vector3(-4, 1.2, 23)], "lane": [Vector3(-13, 2, 19.4), Vector3(0, 1.4, 21.4)], "table": [Vector3(3, 2.3, 23.4), Vector3(10.4, 1.7, 17.6)], "frieze": [Vector3(7.6, 2.4, 15), Vector3(7.6, 3.4, 27)], "proofing": [Vector3(-17.8, 2.4, 14.6), Vector3(-24, .8, 18)],
    "wash": [Vector3(-9, 2.2, -13), Vector3(-7, 1.4, -24)], "linen": [Vector3(1, 2.4, -22.4), Vector3(7.4, 3.6, -15)], "ledge": [Vector3(1, 9.9, -13), Vector3(9, 8.4, -16)],
    "undertable": [Vector3(-16, 1.8, 2.6), Vector3(-26, 2.4, -3)], "strip": [Vector3(-28, 2.4, 1.4), Vector3(-19, 4.4, -3.4)], "rack": [Vector3(-20, 8.2, 2.4), Vector3(-15, 7.4, -.6)],
    "court10": [Vector3(-36.4, 8.4, 5.6), Vector3(-52, 1, 2)], "up": [Vector3(-52, -3, 9), Vector3(-42, 20, 0)], "attic": [Vector3(-45, 29.6, -13), Vector3(-43, 28.6, -20)], "bells": [Vector3(-33, 30.4, .8), Vector3(-17, 22, -.4)],
    "bellows": [Vector3(-12.6, 22, -13), Vector3(0, 20, -28)], "bellowsfar": [Vector3(11.6, 28.4, -32), Vector3(-6, 19, -18)],
    "treasury": [Vector3(15.4, 28.6, -25), Vector3(34, 23, -21)], "freight": [Vector3(26, 22.4, -21), Vector3(38, 23, -19)], "scales": [Vector3(34, 30.4, -13), Vector3(24, 29, -15.4)], "chimney": [Vector3(15, 36, -19.6), Vector3(27, 28, -22)], "crown": [Vector3(35, 21.8, -27.6), Vector3(38.6, 21, -32)],
    "founder": [Vector3(42, 30.4, -13), Vector3(48, 28.6, -18.6)],
    "practice": [Vector3(15.4, 36, -9.4), Vector3(28, 30, 2)], "practicelow": [Vector3(38, 30, 7), Vector3(22, 30, -2)], "warden": [Vector3(33, 31.4, -2.6), Vector3(40, 33, -1.4)],
    "held": [Vector3(27, 30.2, 20), Vector3(34, 31.4, 27)], "court": [Vector3(34, 30.6, 16), Vector3(34, 31, 29)], "courtside": [Vector3(43.5, 33, 33), Vector3(33, 30.6, 26)], "last": [Vector3(15.8, 30.4, 27.4), Vector3(7, 29, 17)], "window": [Vector3(9.4, 30.4, 16), Vector3(4, 27, 2)], "cage": [Vector3(10.4, 30, 24.4), Vector3(3.4, 29.4, 25.4)],
}

func _initialize(): run.call_deferred()

func run():
    var to := "."
    var wanted := []
    var done := false
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--to="): to = arg.trim_prefix("--to=")
        elif arg == "--done": done = true
        elif not arg.begins_with("--"): wanted.append(arg)
    if wanted.is_empty(): wanted = VIEWS.keys()
    root.position = DisplayServer.screen_get_position(DisplayServer.get_primary_screen()) + (DisplayServer.screen_get_size(DisplayServer.get_primary_screen()) - root.size) / 2
    var house: Node3D = load("res://scenes/CliffMonastery.tscn").instantiate()
    house.call("Prepare", "bell" if done else "", false)
    var clock := Time.get_ticks_msec()
    root.add_child(house)
    current_scene = house
    print("built in %d ms" % (Time.get_ticks_msec() - clock))
    var hero: Node3D = get_first_node_in_group("player")
    hero.visible = false
    for layer in house.find_children("*", "CanvasLayer", true, false): layer.visible = false
    var eye := Camera3D.new()
    eye.fov = 62.
    house.add_child(eye)
    # The machines settle, and the hero stands where nothing moves.
    for i in 40: await process_frame
    for name in wanted:
        eye.look_at_from_position(VIEWS[name][0], VIEWS[name][1])
        # Machines rest while nobody is near, so the hero is where the camera is.
        hero.process_mode = Node.PROCESS_MODE_DISABLED
        hero.global_position = VIEWS[name][0] - Vector3.UP * 1.5
        eye.make_current()
        for i in 45: await process_frame
        var from := Time.get_ticks_usec()
        for i in 40: await process_frame
        var each := (Time.get_ticks_usec() - from) / 40000.
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_jpg("%s/%s.jpg" % [to, name], .9)
        print("%-12s %.1f ms  %d draw calls, %d k triangles" % [name, each, RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME), RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_PRIMITIVES_IN_FRAME) / 1000])
    house.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    await process_frame
    quit()
