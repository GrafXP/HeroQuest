# Takes pictures of the rooms of the Lighthouse and prints frame times. After dotnet build:
#   godot --path . --resolution 1600x900 --disable-vsync --script tools/look_lighthouse.gd -- --to=<folder> well chart lens
# Without names it takes all of them. "--step=lens" shows the house after a step of the story, see Lighthouse.Steps.
extends SceneTree

# Eye, and the point it looks at.
const VIEWS := {
    "lid": [Vector3(3.6, 9.2, -44.8), Vector3(-1, 11, -51)], "stair": [Vector3(-3, 9.6, -42), Vector3(2.4, 6.4, -24)], "stairlow": [Vector3(5.8, 2.2, -18.4), Vector3(-1, 4.6, -34)],
    "well": [Vector3(-3, 2.4, -10.6), Vector3(2, 0, 4)], "welltop": [Vector3(9.6, 2.4, 5.4), Vector3(-6, 4.6, -3)], "glass": [Vector3(-6, -2.2, 5), Vector3(2, -2, -4)],
    "shop": [Vector3(17.2, 2.6, 6.4), Vector3(26, 2, -3)], "horn": [Vector3(34.2, 2.4, -6), Vector3(56, -4, 2)], "hornback": [Vector3(61, -4.4, 6.6), Vector3(42, -2, -2)], "choir": [Vector3(61.6, -4.8, -11), Vector3(53, -4.6, -19)],
    "walk": [Vector3(40.4, 2.8, 14), Vector3(22, -1.6, 23)], "walkhome": [Vector3(17, 2.6, 13), Vector3(33, -1, 25)],
    "stores": [Vector3(7.6, -19.4, 6.4), Vector3(-3, -18.6, -6)], "storesup": [Vector3(-7, -20, 5), Vector3(2, -6, -2)], "butts": [Vector3(11.4, -19.6, 2), Vector3(32, -18.6, 0)], "corner": [Vector3(44.4, -20, 4.4), Vector3(45, -20.4, -4)], "cornerside": [Vector3(40, -19.4, 3.6), Vector3(46, -20, -4)],
    "pilot": [Vector3(47, -19.6, 18.6), Vector3(53, -27, 42)], "pilotback": [Vector3(44, -25.6, 42.6), Vector3(52, -26, 28)], "bunk": [Vector3(40.2, -26.9, 42.6), Vector3(34, -26.5, 42.6)], "loft": [Vector3(39.6, -29.6, 19), Vector3(24, -28, 29)],
    "chart": [Vector3(6, -29.4, 11), Vector3(-1, -36, -7)], "chartdesk": [Vector3(2.6, -29.7, 8.8), Vector3(2.6, -31.6, 5)], "chartlow": [Vector3(-9, -41.8, 10.4), Vector3(3, -38, -8)], "chartside": [Vector3(13.6, -41.4, 11), Vector3(-6, -37, -6)], "return": [Vector3(-24, -41.6, 5), Vector3(-12, -41.4, -5.4)], "shaft": [Vector3(-23, 2.2, -2), Vector3(-19, -3, 9)],
    "horizon": [Vector3(-32.4, -41.4, 4.6), Vector3(-37.6, -41, -4)], "wick": [Vector3(-23, -41.4, 24.6), Vector3(-26, -41.8, 17)], "wickmask": [Vector3(-26, -41.6, 16), Vector3(-17, -41, 20.6)],
    "lens": [Vector3(-23, -41.4, 31), Vector3(-22, -41, 46)], "lensside": [Vector3(-34, -39, 47), Vector3(-15, -42, 40)], "lamp": [Vector3(-17, -42, 45.4), Vector3(-12.4, -41.6, 42)], "boat": [Vector3(-16, -41, 59.4), Vector3(-25, -41.6, 65)],
}

func _initialize(): run.call_deferred()

func run():
    var to := "."
    var wanted := []
    var step := ""
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--to="): to = arg.trim_prefix("--to=")
        elif arg.begins_with("--step="): step = arg.trim_prefix("--step=")
        elif not arg.begins_with("--"): wanted.append(arg)
    if wanted.is_empty(): wanted = VIEWS.keys()
    root.unfocusable = true         # it must not take the keys away from anybody
    root.position = DisplayServer.screen_get_position(DisplayServer.get_primary_screen()) + (DisplayServer.screen_get_size(DisplayServer.get_primary_screen()) - root.size) / 2
    var house: Node3D = load("res://scenes/Lighthouse.tscn").instantiate()
    house.call("Prepare", step, false)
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
