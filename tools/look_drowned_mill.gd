# Takes pictures of the rooms of the Drowned Mill and prints frame times. After dotnet build:
#   godot --path . --resolution 1600x900 --disable-vsync --script tools/look_drowned_mill.gd -- --to=<folder> wharf tanks court
# Without names it takes all of them. "--step=arm" shows the house after a step of the story, see DrownedMill.Steps.
extends SceneTree

# Eye, and the point it looks at.
const VIEWS := {
    "plug": [Vector3(-3.4, 10, -68.6), Vector3(1, 6.4, -56)], "pluglow": [Vector3(4.6, 2.2, -47.4), Vector3(-2, 4.4, -62)],
    "stream": [Vector3(5.6, 2.6, -43.6), Vector3(-4, -.4, -30)], "streamback": [Vector3(7, 2.4, -24.4), Vector3(-6, 0, -36)],
    "race": [Vector3(-18, 3.4, -20.6), Vector3(4, 0, -8)], "raceeast": [Vector3(26, 3, -16), Vector3(-4, 1, -9)], "racesouth": [Vector3(-14, 3.4, 2.6), Vector3(2, 0, -14)],
    "strainer": [Vector3(-51, 2.8, -28.4), Vector3(-51, .8, -42)], "eel": [Vector3(-63, 2.6, -29), Vector3(-76, 1, -39)], "eelhigh": [Vector3(-79, 4, -29.4), Vector3(-68, -.4, -38)],
    "wharf": [Vector3(-38, 3, -23), Vector3(-52, .4, -8)], "wharfwest": [Vector3(-62, 5, -20.6), Vector3(-42, 0, -6)], "wharfloft": [Vector3(-36, 11.6, 2.6), Vector3(-58, 2, -8)], "wharfquay": [Vector3(-35, 3.2, 2.4), Vector3(-46, 3, -14)],
    "coat": [Vector3(-68.6, 3.2, 2.2), Vector3(-80, 1.8, -1.4)], "coataxe": [Vector3(-78.4, 2.8, 1.6), Vector3(-81.6, 2.1, -.2)],
    "ropes": [Vector3(-73, 3.6, 8), Vector3(-78, 2, 24)], "ropesend": [Vector3(-75.4, 3, 28.4), Vector3(-77, 2, 37)], "ropesback": [Vector3(-83, 5, 36), Vector3(-75, 1, 14)],
    "blind": [Vector3(-67, 3.4, 27.4), Vector3(-52, 1.8, 37)], "blindeast": [Vector3(-52, 2.8, 27.2), Vector3(-60, 2, 38)], "cubby": [Vector3(-57.4, 7.6, 24), Vector3(-63.6, 5.8, 17)],
    "double": [Vector3(-39.4, 11.4, 24), Vector3(-50, 9.6, 12)], "doublesouth": [Vector3(-52.6, 11.6, 10), Vector3(-42, 8.6, 22)],
    "winding": [Vector3(-8, 3.6, 7), Vector3(4, 2.4, 24)], "demo": [Vector3(5, 3, 29.4), Vector3(-1, 2, 37)],
    "tanks": [Vector3(6, 2.8, 42.2), Vector3(-2, 4.4, 58)], "tankshigh": [Vector3(5.6, 8.2, 45), Vector3(-2, 5.8, 60)], "tankswest": [Vector3(-18, 6, 45), Vector3(2, 4, 60)], "tankseast": [Vector3(18.4, 3.4, 68), Vector3(0, 4, 52)], "outlet": [Vector3(9.4, 3, 51.4), Vector3(18, 2, 44)], "ghost": [Vector3(-13.6, 5, 60.6), Vector3(-18.4, 3.6, 65)],
    "runners": [Vector3(8, 8.6, 74), Vector3(-6, 8, 85)], "winch": [Vector3(28, 8.6, 82), Vector3(35, 6, 74)], "shaft": [Vector3(34.5, 4.8, 62), Vector3(34.5, 1, -10)],
    "tow": [Vector3(-16, 8.8, 86.6), Vector3(-24, 7, 76)], "towside": [Vector3(-34, 9, 86.4), Vector3(-18, 7.6, 76)],
    "court": [Vector3(-39, 9.6, 84), Vector3(-58, 7.4, 84)], "courtside": [Vector3(-48, 8.2, 97), Vector3(-58, 8, 80)], "courtlow": [Vector3(-46, 7.6, 88), Vector3(-56, 8.6, 83)],
    "last": [Vector3(-75.4, 8.8, 86), Vector3(-88, 7.6, 84)], "lift": [Vector3(-77, 8.6, 88), Vector3(-83, 8.4, 79)],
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
    var house: Node3D = load("res://scenes/DrownedMill.tscn").instantiate()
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
