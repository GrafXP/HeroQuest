# Takes pictures of the rooms of the last dungeon, Beneath the Land, and prints frame times. After dotnet build:
#   godot --path . --resolution 1600x900 --disable-vsync --script tools/look_beneath.gd -- --to=<folder> rim shaft palm
# Without names it takes all of them. "--step=cold" shows the house after a step of the story, see BeneathTheLand.Steps.
extends SceneTree

# Eye, and the point it looks at.
const VIEWS := {
    "lashes": [Vector3(-5.6, 3.4, 53), Vector3(2, .4, 45)], "lashdark": [Vector3(1.6, 2, 49.4), Vector3(6.4, .4, 45)], "bath": [Vector3(5.6, 3.6, 38), Vector3(-2.6, .6, 33)], "bathprint": [Vector3(-1.2, 1.8, 37.6), Vector3(-3.6, .7, 35.2)], "bath2": [Vector3(-5.6, 3.4, 29), Vector3(3, .6, 23)],
    "rim": [Vector3(2.6, 3.4, 14.6), Vector3(-1, 2.6, 0)], "rimwide": [Vector3(-12, 7, 8), Vector3(4, 2, -4)], "hollow": [Vector3(2, 2.4, 9.8), Vector3(-.6, -12, -2)], "gallery": [Vector3(-18, 3.4, -22), Vector3(2, 2, -25)],
    "stair": [Vector3(-21.8, 3.6, 6.6), Vector3(-29, -2, -2)], "stairfar": [Vector3(-36, 3.4, -6), Vector3(-30, -2, 3)], "passenger": [Vector3(-39.4, 4, 6.6), Vector3(-48, 1.6, 0)], "loft": [Vector3(-52.6, 9.6, -6.6), Vector3(-44, 7.4, 5)],
    "organ": [Vector3(-47, 9, -10.4), Vector3(-50, .4, -34)], "balcony": [Vector3(-40, .8, -31.6), Vector3(-54, .2, -35.6)], "note": [Vector3(-62, 1, -29.2), Vector3(-66, .4, -37)], "spout": [Vector3(-26, 1.4, -22.4), Vector3(-31, -.4, -33)],
    "orchard": [Vector3(39.6, 3.8, 7.6), Vector3(27, 1.4, -3.6)], "orchardback": [Vector3(22, 3.4, 7.6), Vector3(38, 1.4, -4)], "sun": [Vector3(43, 4, 8), Vector3(56, 2.4, -3)], "sunfar": [Vector3(61, 5, 7.6), Vector3(47, 1, -2)],
    "bell": [Vector3(60.6, 5.2, -11.6), Vector3(51.6, 2.6, -21)], "bellfloor": [Vector3(45, -.6, -11.4), Vector3(53, 1.6, -21)], "rootroom": [Vector3(46, 7.4, -30), Vector3(49.6, 5.4, -37)], "hot": [Vector3(42, .4, -22.6), Vector3(30, -1.6, -36)], "hotback": [Vector3(23, 1.6, -36.6), Vector3(38, -1.8, -28)],
    "ladles": [Vector3(5.4, -16.2, 6), Vector3(-1, -18.4, -5)], "copy": [Vector3(-3, -17.4, -5.4), Vector3(.6, -17, 8)], "shaft": [Vector3(10.6, -15.4, -15), Vector3(-3, -20, -34)], "shaftgantry": [Vector3(-14, -7.4, -18), Vector3(0, -19, -40)], "gantry": [Vector3(-12.4, -7.6, -40.4), Vector3(-9, -9, -24)], "far": [Vector3(12.6, -15.6, -50.6), Vector3(-3, -21.6, -32)], "pit": [Vector3(13, -26.4, -40), Vector3(-6, -30.4, -31)], "fingers": [Vector3(14, -26.6, -34.6), Vector3(0, -28.4, -34)], "service": [Vector3(17, -28.4, -5), Vector3(20, -30.6, -30)], "table": [Vector3(24.6, -29, -26.6), Vector3(37, -29.6, -20)],
    "mirror": [Vector3(-33.4, -32.6, -27.6), Vector3(-42, -35.2, -36)], "palm": [Vector3(-46, -30.4, 8.6), Vector3(-38, -34.4, -8)], "palmhigh": [Vector3(-41, -23, 9), Vector3(-40, -36, -6)], "palmnorth": [Vector3(-31, -32, -14.6), Vector3(-42, -35, 2)], "seats": [Vector3(-32, -32, 19), Vector3(-42, -34.4, 29)], "seatlift": [Vector3(-11, 3.6, 46), Vector3(-26, 1, 41)],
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
    var house: Node3D = load("res://scenes/BeneathTheLand.tscn").instantiate()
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
