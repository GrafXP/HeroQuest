# Run after dotnet build with godot --headless --path . --fixed-fps 60 --script tools/test_traversal.gd
# Add -- --sweep to sample every half metre across the west cliff.
extends SceneTree

const HERO = preload("res://scenes/Player.tscn")
const HILL = preload("res://assets/props/hill.glb")
const FORWARD = ["move_forward"]
# PlayerController.State is exposed as an integer by C#.
const STATES = ["Move", "Air", "Land", "Roll", "Attack", "Charge", "Spin", "JumpAttack",
    "Block", "Hit", "Viewer", "Climb", "ClimbJump", "Mantle", "Glide", "Dead"]

var player: CharacterBody3D
var scene: Node3D
var anim: AnimationPlayer
var held := []
var states := PackedStringArray()
var check_shape := PhysicsShapeQueryParameters3D.new()
var overlaps := 0
var stalled := 0
var longest_stall := 0
var checks := 0
var failures := 0
var scenario := ""

func _initialize():
    run.call_deferred()

func box(at: Vector3, size: Vector3, tilt := 0.) -> StaticBody3D:
    var body := StaticBody3D.new()
    var col := CollisionShape3D.new()
    col.shape = BoxShape3D.new()
    col.shape.size = size
    body.add_child(col)
    body.position = at
    body.rotation_degrees.x = tilt
    scene.add_child(body)
    return body

func setup():
    scene = Node3D.new()
    root.add_child(scene)
    current_scene = scene
    box(Vector3(0, -.5, 0), Vector3(140, 1, 140))
    var hill = HILL.instantiate()
    hill.position = Vector3(48, 0, -8)
    scene.add_child(hill)
    box(Vector3(0, 8, -2), Vector3(10, 16, 4))
    box(Vector3(10, 1.5, -2), Vector3(5, 3, 4))
    box(Vector3(20, 1.5, -2), Vector3(5, 3, 4))
    box(Vector3(20, 4.3, -2), Vector3(5, .35, 4))
    box(Vector3(-10, 1.5, -2), Vector3(5, 3, 4)).add_to_group("noclimb")
    box(Vector3(-20, .14, -2), Vector3(5, .28, 4))
    box(Vector3(-50, .36, -2), Vector3(5, .72, 4))
    box(Vector3(-40, 0, 0) - Vector3.BACK.rotated(Vector3.RIGHT, deg_to_rad(-55)), Vector3(6, 28, 2), -55)
    # 65-degree face, front plane through (x, 0, 0), receding toward -Z
    box(Vector3(-30, 0, 0) - Vector3.BACK.rotated(Vector3.RIGHT, deg_to_rad(-25)), Vector3(6, 28, 2), -25)
    # Leave 2.5 cm tolerance around the standing capsule for solver contacts.
    var shape := CapsuleShape3D.new()
    shape.radius = .275
    shape.height = 1.65
    check_shape.shape = shape
    check_shape.collision_mask = 1

func keys(actions: Array):
    for action in held:
        if not actions.has(action):
            Input.action_release(action)
    for action in actions:
        if not held.has(action):
            Input.action_press(action)
    held = actions

func reset(label: String, at := Vector3(0, 0, 2), yaw := 0., stamina := 100.):
    keys([])
    if player:
        check(overlaps == 0, "capsule inside geometry for %d ticks" % overlaps)
        player.free()
    scenario = label
    states.clear()
    overlaps = 0
    stalled = 0
    longest_stall = 0
    player = HERO.instantiate()
    player.set("MaxStamina", stamina)
    player.position = at
    scene.add_child(player)
    player.call("Teleport", at, deg_to_rad(yaw))
    anim = player.find_children("*", "AnimationPlayer", true, false)[0]

func state() -> String:
    return STATES[player.get("Current")]

func stamina() -> float:
    return player.get("Stamina")

func check(ok: bool, message: String):
    checks += 1
    if not ok:
        failures += 1
        push_error("%s / %s at %v, %.1f stamina, %s, %s" % [scenario, message, player.position,
            stamina(), anim.current_animation, "->".join(states.slice(-12))])

func drive(ticks: int, actions: Array = []):
    keys(actions)
    for i in range(ticks):
        var previous_y := player.position.y
        await physics_frame
        var current := state()
        if current == "Climb" and actions == FORWARD and player.position.y - previous_y < .001:
            stalled += 1
            longest_stall = maxi(longest_stall, stalled)
        else:
            stalled = 0
        if states.is_empty() or states[-1] != current:
            states.append(current)
        check_shape.transform.origin = player.position + Vector3.UP * .85
        var space := player.get_world_3d().direct_space_state
        if not space.intersect_shape(check_shape, 1).is_empty():
            overlaps += 1

func movement():
    reset("wall")
    await drive(100, FORWARD)
    check(state() == "Climb" and absf(player.position.z - .36) < .015, "chest gap")
    var y := player.position.y
    await drive(60, FORWARD)
    check(absf(player.position.y - y - .8) < .02, "upward speed")
    var at := player.position
    var energy := stamina()
    await drive(90)
    check(at.distance_to(player.position) < .01 and stamina() == energy, "idle drift or drain")
    check(anim.current_animation == "ClimbIdle", "idle animation")
    for x in [1, -1, 0]:
        for dy in [1, 0, -1]:
            if x == 0 and dy == 0:
                continue
            var actions := []
            var clip := "Climb"
            if dy != 0:
                actions.append("move_forward" if dy > 0 else "move_back")
                clip += "Up" if dy > 0 else "Down"
            if x != 0:
                actions.append("move_right" if x > 0 else "move_left")
                clip += "Right" if x > 0 else "Left"
            at = player.position
            await drive(30, actions)
            var expected := Vector3(x, dy, 0).normalized() * Vector3(.7, .8, 0) * .5
            check((player.position - at).distance_to(expected) < .025, clip + " speed")
            check(state() == "Climb" and anim.current_animation == clip, clip + " animation")
    await drive(165, ["move_back"])
    check(state() == "Move" and player.is_on_floor() and states.count("Climb") == 1, "down to ground")

    reset("steep slope", Vector3(-30, 0, 2))
    await drive(100, FORWARD)
    at = player.position
    await drive(120, FORWARD)
    check(state() == "Climb" and absf(at.distance_to(player.position) - 1.6) < .06, "65 degree speed")
    at = player.position
    await drive(120)
    check(at.distance_to(player.position) < .025, "sliding at rest")
    reset("walkable slope", Vector3(-40, 0, 2))
    await drive(70, FORWARD)
    check(player.position.y > 1 and not states.has("Climb"), "walk up ramp")
    reset("ordinary stair", Vector3(-20, 0, 2))
    await drive(45, FORWARD)
    check(absf(player.position.y - .28) < .02 and not states.has("Mantle"), "step normally")
    reset("excluded surface", Vector3(-10, 0, 2))
    await drive(75, FORWARD)
    check(state() == "Move" and not states.has("Climb") and not states.has("Mantle"), "noclimb")
    reset("glider into wall", Vector3(0, 6, 3))
    await drive(14)
    await drive(3, ["jump"])
    await drive(65, FORWARD)
    check(states.has("Glide") and state() == "Climb" and player.position.y > 3, "airborne grab")

func actions():
    reset("leaps")
    await drive(140, FORWARD)
    var at := player.position
    var energy := stamina()
    await drive(30, ["jump"])
    check(states.has("ClimbJump") and state() == "Climb" and player.position.y > at.y + 1, "jump and catch")
    check(absf(energy - stamina() - 20) < .1, "jump cost")
    await drive(6)
    await drive(25, ["jump", "move_left"])
    check(player.position.x < -1 and state() == "Climb", "side leap")
    await drive(6)
    await drive(15, ["jump", "move_back"])
    check(state() == "Air" and player.position.z > 1, "kick away")

    reset("release during leap")
    await drive(100, FORWARD)
    await drive(6, ["jump"])
    await drive(4, ["roll"])
    check(states.has("ClimbJump") and state() == "Air", "cancel jump")
    reset("drop at base")
    await drive(35, FORWARD)
    await drive(90, ["roll", "move_forward"])
    check(state() == "Move" and states.count("Climb") == 1 and not states.has("Roll"), "drop without roll or regrab")
    await drive(6)
    await drive(30, FORWARD)
    check(state() == "Climb", "grab again on fresh input")

    reset("low stamina", Vector3(0, 0, 2), 0, 12)
    await drive(65, FORWARD)
    energy = stamina()
    await drive(24, ["jump"])
    check(not states.has("ClimbJump") and stamina() == energy, "no partial jump")
    await drive(260, FORWARD)
    check(states.count("Climb") == 1 and state() == "Move", "no repeated grabs after exhaustion")
    await drive(10)
    await drive(40, FORWARD)
    check(state() == "Climb", "recovery")

    reset("damage")
    await drive(130, FORWARD)
    await drive(100, ["debug_hit"])
    check(states.has("Hit") and state() == "Move" and player.is_on_floor(), "fall after hit")
    reset("respawn")
    await drive(110, FORWARD)
    await drive(10, ["debug_respawn"])
    check(state() == "Move" and player.position.distance_to(Vector3(0, 0, 2)) < .01, "clean reset")

func edges():
    reset("clear ledge", Vector3(10, 0, 2))
    await drive(140, FORWARD)
    check(state() == "Mantle" and anim.current_animation == "ClimbTop", "pull-up clip")
    await drive(60)
    check(state() == "Move" and player.is_on_floor() and absf(player.position.y - 3.) < .02, "land on shelf")
    check(states.count("Air") <= 1, "spurious fall after pull-up")
    reset("low ledge", Vector3(-50, 0, 2))
    await drive(50, FORWARD)
    await drive(50)
    check(states.has("Mantle") and absf(player.position.y - .72) < .02 and player.is_on_floor(), "low pull-up")
    reset("low ceiling", Vector3(20, 0, 2))
    await drive(220, FORWARD)
    var at := player.position
    var energy := stamina()
    await drive(60, FORWARD)
    check(state() == "Climb" and not states.has("Mantle"), "refuse obstructed pull-up")
    check(player.position.distance_to(at) < .01 and stamina() == energy, "hold below blocked lip")
    await drive(40, ["move_back"])
    check(player.position.y < at.y - .4, "back down")
    reset("end of wall", Vector3(4.6, 0, 2))
    await drive(120, FORWARD)
    await drive(100, ["move_right"])
    check(state() == "Climb" and absf(player.position.x - 5.) < .025, "keep last grip")
    await drive(60, ["move_left"])
    check(state() == "Climb" and player.position.x < 4.4, "reverse at edge")

func seams():
    for n in [0, 2, 4]:
        var x := float(n * 6 - 12)
        var overhang := float(n) * .05
        box(Vector3(x, 1, 16), Vector3(4, 2, 2))
        box(Vector3(x, 3, 16 + overhang), Vector3(4, 2, 2))
        box(Vector3(x, 5, 16), Vector3(4, 2, 2))
        reset("seam %s" % overhang, Vector3(x, 0, 19))
        await drive(110, FORWARD)
        await drive(24)
        for i in range(95):
            await drive(4, FORWARD)
            if player.is_on_floor() and player.position.y > 5.99:
                break
        check(player.is_on_floor() and player.position.y > 5.99, "resume across seams")
        check(longest_stall < 4, "stuck during ascent")

func hill(from: Vector3, yaw: float, jump_tick := 0):
    reset("hill from %v at %d degrees" % [from, yaw], from, yaw)
    if jump_tick > 0:
        await drive(jump_tick, FORWARD)
        await drive(3, ["move_forward", "jump"])
        if jump_tick == 114:
            check(state() == "ClimbJump", "demo jump")
    for i in range(130 - floori(jump_tick / 10.)):
        await drive(10, FORWARD)
        if (state() == "Move" and player.position.y > 11) or player.get("Exhausted"):
            break
    check(state() == "Move" and player.position.y > 11 and player.is_on_floor(), "summit within 22 s")
    check(states.has("Climb") and states.has("Mantle") and states.size() < 32, "climb and pull up")
    check(not player.get("Exhausted"), "ran out of stamina")
    check(longest_stall < 4, "stuck during ascent for %d ticks" % longest_stall)

func course(label: String, at: Vector3, height: float, yaw := 0.):
    keys([])
    scenario = label
    stalled = 0
    longest_stall = 0
    player.call("Respawn")
    player.call("Teleport", at, deg_to_rad(yaw))
    overlaps = 0
    states.clear()
    await drive(4)
    for i in range(180):
        await drive(4, FORWARD)
        if state() == "Move" and player.position.y > height - .03 and player.is_on_floor():
            break
    check(absf(player.position.y - height) < .03 and player.is_on_floor(), "reach the top")
    check(overlaps == 0, "capsule inside geometry")
    check(longest_stall < 4, "stuck during ascent for %d ticks" % longest_stall)

func test_room():
    keys([])
    check(overlaps == 0, "capsule inside geometry")
    scene.free()
    root.get_node("GameInput").call("Settle")
    scene = load("res://scenes/TestRoom.tscn").instantiate()
    root.add_child(scene)
    current_scene = scene
    player = scene.get_node("Player")
    anim = player.find_children("*", "AnimationPlayer", true, false)[0]
    await physics_frame
    await physics_frame
    await course("tower", Vector3(22, 0, 19.5), 4.7)
    await course("tower side", Vector3(17, 0, 14.5), 4.7, -90)
    await course("corridor", Vector3(-13, 0, -19), 3., -90)
    await course("corridor pillar", Vector3(-14, 0, -14), 3.)
    await course("55 degree ramp", Vector3(-26, 0, -3), 2.)
    var heights := [.2, .35, .5, .75, 1., 1.25, 1.5, 2.]
    for i in range(heights.size()):
        await course("block %s" % heights[i], Vector3(-10.5 + 3 * i, 0, -9), heights[i])
    await pillars()
    await beams()

func pillars():
    var index := 0
    for column in scene.get_node("Valley").get_children():
        if not str(column.name).begins_with("TemplePillar"): continue
        index += 1
        var center: Vector3 = column.global_position
        # Measure the top of the stonework independently of the pillar mesh.
        var ray := PhysicsRayQueryParameters3D.create(center + Vector3.UP * 10, center, 1)
        var hit := player.get_world_3d().direct_space_state.intersect_ray(ray)
        check(not hit.is_empty(), "missing pillar collision at " + str(center))
        if hit.is_empty():
            continue
        var crown: float = hit.position.y
        var yaw := 0. if center.y == 0 else 180.
        var pos := center + Vector3.BACK.rotated(Vector3.UP, deg_to_rad(yaw)) * 2
        await course(str(column.name), pos, crown, yaw)
        check(states.has("Climb") and states.has("Mantle"), "climb the shaft and pull up")
    check(index == 15, "all generated pillars present")

func beams():
    for side in [1, -1]:
        scenario = "below beam %d" % side
        keys([])
        player.call("Respawn")
        player.call("Teleport", Vector3(2. * side, 0, -18), deg_to_rad(-90. * side))
        states.clear()
        overlaps = 0
        await drive(6)
        await drive(460, FORWARD)
        var energy := stamina()
        var held_at := player.position
        await drive(60, FORWARD)
        check(state() == "Climb" and energy == stamina() and held_at.distance_to(player.position) < .02, "hold")
        check(anim.current_animation == "ClimbIdle", "idle against obstruction")
        await drive(110, ["move_right"])
        for i in range(90):
            await drive(4, FORWARD)
            if state() == "Move" and player.position.y > 7: break
        check(player.is_on_floor() and player.position.y > 7, "traverse and climb")
        check(overlaps == 0, "inside beam")
    for z in [-18, -33, -48]:
        scenario = "beam crossing at z = %d" % z
        keys([])
        overlaps = 0
        var half_span := 4. if z == -18 else 5.4
        player.call("Teleport", Vector3(.4 - half_span, 8.13, z), deg_to_rad(-90))
        states.clear()
        await drive(6)
        await drive(roundi(half_span * 24) - 6, FORWARD)
        await drive(12)
        check(overlaps == 0, "inside beam during crossing")
        check(player.position.x > half_span - 1. and player.position.y > 8 and player.is_on_floor(), "walk across")
    keys([])

func run():
    setup()
    await physics_frame
    await movement()
    await actions()
    await edges()
    await seams()
    await hill(Vector3(38.8, 0, -11.2), -109)
    await hill(Vector3(38.8, 0, -11.2), -109, 114)
    var sweep := OS.get_cmdline_user_args().has("--sweep")
    for half_meter in range(-27, -3):
        if sweep or half_meter in [-24, -16, -12, -6]:
            await hill(Vector3(30, 0, half_meter * .5), -90)
    if sweep:
        # Vary approach angle while aiming at the same bands on the cliff.
        # Tap jump partway through, including while passing the boulders.
        for yaw in [-110, -100, -90, -80, -70]:
            for z in range(-12, -4):
                var start_z := z - 9 * tan(deg_to_rad(-90. - yaw))
                await hill(Vector3(30, 0, start_z), yaw, 250)
    print("Hill approaches completed %d" % (66 if sweep else 6))
    await test_room()
    print("Traversal checks %d, failures %d" % [checks, failures])
    quit(1 if failures else 0)
