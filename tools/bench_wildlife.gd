# godot --path . --resolution 1600x900 --disable-vsync --script tools/bench_wildlife.gd
extends "res://tools/test_world.gd"

func measure(label: String):
    for i in 90: await process_frame
    var times := PackedInt64Array()
    var start := Time.get_ticks_usec()
    var previous := start
    for i in 480:
        await process_frame
        var now := Time.get_ticks_usec()
        times.append(now - previous)
        previous = now
    times.sort()
    var ms := (previous - start) * .001 / times.size()
    print("%s (%d animals) %.2f ms / %.1f fps, p95 %.2f ms, %d draws, %d triangles" % [
        label, get_nodes_in_group("animals").size(), ms, 1000. / ms, times[ceili(.95 * times.size()) - 1] * .001,
        RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME),
        RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_PRIMITIVES_IN_FRAME)])

func grid(i: int) -> Vector3:
    return Vector3((i % 9 - 4) * 2.2, floori(i / 9.) * 1.3 - .65, 0)

func run():
    # Put three of every species in frame, close enough for ink and full-rate animation.
    var stage := Node3D.new()
    root.add_child(stage)
    var wild = load("res://scripts/Wild/Wildlife.cs").new()
    wild.set("Active", false)
    stage.add_child(wild)
    var sun := DirectionalLight3D.new()
    sun.rotation_degrees = Vector3(-40, -25, 0)
    sun.shadow_enabled = true
    sun.directional_shadow_max_distance = 32
    stage.add_child(sun)
    var eye := Camera3D.new()
    eye.position = Vector3(0, 4, 10)
    stage.add_child(eye)
    eye.look_at(Vector3(0, 4, 0))
    eye.make_current()
    await physics_frame
    var kinds: Array = wild.get("Kinds")
    for i in kinds.size() * 3:
        var at_ := grid(i)
        var a: Node3D = wild.call("Call", kinds[i % kinds.size()], at_, 1)
        a.global_position = at_
        a.call("AtOnce")
    for i in 3: await physics_frame
    # Freeze AI only. The animation players keep running.
    var index := 0
    for a in get_nodes_in_group("animals"):
        a.set_physics_process(false)
        a.global_position = grid(index)
        a.get_child(1).basis = Basis(Vector3.UP, -2.15)
        var anim: AnimationPlayer = a.find_children("*", "AnimationPlayer", true, false)[0]
        anim.play("Idle", 0)
        anim.seek(index * .021, true)
        index += 1
    await measure("Close")
    stage.free()

    await load_world()
    world.get_node("DayNight").set("Running", false)
    await tick(120)
    await measure("Meadow")
    player.call("Teleport", Vector3(880, 10.8, 540), PI)
    await tick(150)
    await measure("Lake")
    await put(640, 822, Vector3(628, 0, 855))
    await tick(150)
    await measure("Beach")
    leave()
    if root.has_node("Audio"): root.get_node("Audio").free()
    await process_frame
    quit()
