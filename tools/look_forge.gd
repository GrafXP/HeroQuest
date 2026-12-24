# Takes pictures of the rooms of the Forge in the Snow and prints frame times. After dotnet build:
#   godot --path . --resolution 1600x900 --disable-vsync --script tools/look_forge.gd -- --to=<folder> hall bed court
# Without names it takes all of them. "--step=cast" shows the house after a step of the story, see ForgeInTheSnow.Steps.
extends SceneTree

# Eye, and the point it looks at.
const VIEWS := {
    "fire": [Vector3(58.6, 3, 3.4), Vector3(50, 1.4, -2.4)], "firedoor": [Vector3(53, 2.2, 2.6), Vector3(46, 1.8, -.4)], "step": [Vector3(44, 3.2, 5.4), Vector3(35.6, .4, -.6)],
    "hall": [Vector3(28.6, 5, 4.4), Vector3(10, 4.4, -2)], "hallback": [Vector3(9.4, 6, 3), Vector3(28, 2.6, -4)], "cage": [Vector3(24, 4.6, 3), Vector3(17.4, 1.6, 10)],
    "quarry": [Vector3(10.6, 4.6, -15), Vector3(12, 2.6, -31)], "quarrywall": [Vector3(7.6, 5, -22), Vector3(17, 3.6, -29.6)], "engine": [Vector3(23, 10.4, -25), Vector3(38, 7.6, -34)], "enginefar": [Vector3(43, 11, -36), Vector3(27, 6.8, -27)], "blue": [Vector3(46, 11.6, -28.4), Vector3(53, 10.6, -33.6)],
    "ovens": [Vector3(13.6, 4, 15.4), Vector3(7, -1, 29)], "pilot": [Vector3(12.4, .8, 26), Vector3(18, -.6, 32)], "flue": [Vector3(23.4, 2, 24.6), Vector3(39, .4, 31)],
    "anvil": [Vector3(5.8, 4, 4), Vector3(-1, 2.4, -3.4)], "anvilnear": [Vector3(.9, 3.5, .7), Vector3(-.7, 2.5, -2.6)], "lane": [Vector3(-10, 4, 1.4), Vector3(-26, 2.4, -.4)], "ranks": [Vector3(-39.6, 5.6, -7), Vector3(-53, 3.2, -11)], "ranksroom": [Vector3(-57, 6.4, 4.6), Vector3(-46, 2.2, -11)],
    "stack": [Vector3(-48, 4, -22), Vector3(-49, 16, -30)], "stackshelf": [Vector3(-55.4, 13, -28), Vector3(-42, 13, -29.4)], "stacktop": [Vector3(-41.4, 20.6, -28.6), Vector3(-56, 14.6, -29)], "quiver": [Vector3(-46, 17, -39.8), Vector3(-49.6, 14.8, -46)], "fluedown": [Vector3(-36.6, 21, -28.4), Vector3(-20, 10, -29.4)],
    "shop": [Vector3(12, -4, 2.6), Vector3(22, -8, -6)], "shopcage": [Vector3(25, -4.6, 3), Vector3(16.6, -7, 9)], "foundry": [Vector3(7.4, -4.6, 2), Vector3(-6, -12.6, -3)], "bed": [Vector3(3.4, -8.4, 7.4), Vector3(-4.4, -13.4, -3)], "row": [Vector3(7.2, -5.4, -14), Vector3(-8, -6.6, -15.4)], "pit": [Vector3(-9.4, -6.4, 9), Vector3(-23, -11.6, -5)], "rejects": [Vector3(3, -9, 15.8), Vector3(-4, -11.4, 23)],
    "walk": [Vector3(-28, -7.4, 1.6), Vector3(-44, -9.8, -2.6)], "court": [Vector3(-52.6, -4.4, -8), Vector3(-69, -10.4, -1)], "courtstep": [Vector3(-52.6, -6.4, 10.4), Vector3(-78, -9, 6.6)], "courtrow": [Vector3(-53, -8.2, -13), Vector3(-72, -9.6, -16.4)], "smith": [Vector3(-63.4, -9, -.6), Vector3(-68, -9.2, -2)], "cup": [Vector3(-87, -8, -5.4), Vector3(-95, -10, 0)],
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
    var house: Node3D = load("res://scenes/ForgeInTheSnow.tscn").instantiate()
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
