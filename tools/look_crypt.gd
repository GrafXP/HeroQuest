# Takes pictures of the rooms of the Overgrown Crypt and prints frame times. After dotnet build:
#   godot --path . --resolution 1600x900 --disable-vsync --script tools/look_crypt.gd -- --to=<folder> train theatre crown
# Without names it takes all of them. "--step=fist" shows the house after a step of the story, see OvergrownCrypt.Steps.
extends SceneTree

# Eye, and the point it looks at.
const VIEWS := {
    "cut": [Vector3(-2.4, 7.2, -65), Vector3(.6, 3, -52)], "sucker": [Vector3(2.4, .9, -49.6), Vector3(-.4, .8, -43)],
    "taper": [Vector3(-6.6, 1.4, -38), Vector3(1.4, .2, -31)], "well": [Vector3(-3.4, 1.2, -28.4), Vector3(1.4, -.6, -18)], "wellback": [Vector3(-8, 2.8, -10.8), Vector3(2, -1.4, -24)],
    "trunk": [Vector3(1.6, 2.2, -6), Vector3(-1.4, -4, 5)], "trunkup": [Vector3(3, -19.4, 4), Vector3(-1, -6, -4)],
    "garden": [Vector3(-13.4, 3.4, -11), Vector3(-26, 1.6, -18)], "gardenbed": [Vector3(-28.8, 7, -11.6), Vector3(-31.4, 4.6, -20)],
    "nest": [Vector3(13, 3.6, -11.6), Vector3(29, 1.8, -20)], "nestend": [Vector3(24, 3, -18), Vector3(34, 2.6, -18)],
    "train": [Vector3(35.8, 3.4, -13), Vector3(49, 1, -22)], "trainback": [Vector3(58.4, 5.4, -12), Vector3(45, 1, -22)], "trainpit": [Vector3(50, -2.6, -12), Vector3(43, .6, -24)],
    "stairdown": [Vector3(57, 4, -4), Vector3(40, -4, -6.6)], "listen": [Vector3(12, -3.8, -6.4), Vector3(22, -5, 6)],
    "grave": [Vector3(15.6, -3, 10.6), Vector3(25, -6.4, 19)], "gravesword": [Vector3(21.4, -5, 14), Vector3(24.4, -6, 18)],
    "bench": [Vector3(35.8, -3.6, 10), Vector3(41, -5, 19)], "benchlamp": [Vector3(43, -3.6, 24), Vector3(48, -5, 10)],
    "ash": [Vector3(53.6, -3, 30), Vector3(38, -5, 42)], "ashlamp": [Vector3(38, -4, 37.6), Vector3(52, -5, 41.6)], "ashpit": [Vector3(33, -4.4, 35), Vector3(19, -6.6, 41)], "name": [Vector3(57, -3.6, 31), Vector3(66, -6, 39)],
    "scribes": [Vector3(-6, -10, 34.6), Vector3(4, -12.6, 18)], "scribeleaves": [Vector3(-10, -9, 26), Vector3(8, -13.6, 29)],
    "theatre": [Vector3(-25.6, -13.4, 25), Vector3(-37, -15, 33)], "drums": [Vector3(-32, -14.6, 29.4), Vector3(-27.6, -15.6, 36)], "theatrefar": [Vector3(-48.6, -12.6, 25), Vector3(-34, -16, 32)],
    "names": [Vector3(-53, -13.2, 36.6), Vector3(-60, -15.6, 22)], "namesfar": [Vector3(-63, -12.6, 12.4), Vector3(-56, -16, 26)],
    "last": [Vector3(-49, -13, 20.6), Vector3(-36, -15.6, 12)], "lastend": [Vector3(-32, -13, 9.4), Vector3(-26, -17, 17)],
    "carving": [Vector3(-11, -17.6, -7), Vector3(-20.4, -19, 2)], "carvingback": [Vector3(-29, -17.8, -7.6), Vector3(-21.6, -19.4, 1.6)], "niche": [Vector3(-26, -17.6, -11.4), Vector3(-20.6, -19.4, -22)],
    "rest": [Vector3(-32, -17.4, -8), Vector3(-43, -20.4, 1)], "restfist": [Vector3(-34, -18.6, -2), Vector3(-39, -19.8, 1.6)],
    "crown": [Vector3(-46.4, -15, -14), Vector3(-50.6, -17.4, -32)], "crownwalk": [Vector3(-33, -16.6, -24), Vector3(-46, -17.8, -33)], "crownhand": [Vector3(-33.6, -15.4, -26), Vector3(-44, -17, -31.4)], "crownlow": [Vector3(-49, -18, -15), Vector3(-50, -15.6, -32)], "crownwest": [Vector3(-66, -14, -42), Vector3(-48, -18, -28)],
    "side": [Vector3(-78.4, -14.6, -26.6), Vector3(-85, -11.6, -32)], "sidetop": [Vector3(-77.6, -9, -34.6), Vector3(-85.4, -10.4, -31)],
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
    var house: Node3D = load("res://scenes/OvergrownCrypt.tscn").instantiate()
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
