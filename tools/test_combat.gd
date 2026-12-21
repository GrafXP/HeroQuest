# dotnet build, then godot --headless --path . --fixed-fps 60 --script tools/test_combat.gd
extends SceneTree

const HERO = preload("res://scenes/Player.tscn")
const DUMMY = preload("res://scenes/TrainingDummy.tscn")
const FORWARD = ["move_forward"]
var player: CharacterBody3D
var anim: AnimationPlayer
var skeleton: Skeleton3D
var world: Node3D
var held := []
var clips := PackedStringArray()
var scenario := ""
var checks := 0
var failures := 0
var trace := false

func _initialize():
    run.call_deferred()

func keys(actions: Array):
    for action in held:
        if not actions.has(action):
            Input.action_release(action)
    for action in actions:
        if not held.has(action):
            Input.action_press(action)
    held = actions

func floor_box(y: float, height: float):
    var body := StaticBody3D.new()
    var col := CollisionShape3D.new()
    col.shape = BoxShape3D.new()
    col.shape.size = Vector3(60, height, 60)
    body.add_child(col)
    body.position.y = y
    world.add_child(body)
    return body

func reset(label: String):
    keys([])
    if world:
        world.free()
    world = Node3D.new()
    root.add_child(world)
    current_scene = world
    floor_box(-.5, 1)
    scenario = label
    clips.clear()
    player = HERO.instantiate()
    world.add_child(player)
    anim = player.find_children("*", "AnimationPlayer", true, false)[0]
    skeleton = player.find_children("*", "Skeleton3D", true, false)[0]
    await drive(12)

func check(ok: bool, message: String):
    checks += 1
    if not ok:
        failures += 1
        push_error("%s / %s at %v, %s" % [scenario, message, player.position, " -> ".join(clips)])

func drive(ticks: int, actions: Array = []):
    keys(actions)
    for i in range(ticks):
        await physics_frame
        var clip := anim.assigned_animation
        if clips.is_empty() or clips[-1] != clip:
            clips.append(clip)
        if trace:
            var hips := skeleton.get_bone_global_pose(skeleton.find_bone("Hips")).origin
            var hand := skeleton.get_bone_pose_rotation(skeleton.find_bone("RightHand"))
            print("%s %s %.3f %.3f %.3f %.3f %s" % [scenario, clip, anim.current_animation_position,
                player.position.z, player.get("HorizontalSpeed"), hips.y, hand])

func roll_exit(gait: String, motion: Array, speed: float):
    await reset(gait)
    if gait == "CrouchWalk":
        await drive(2, ["crouch"])
    await drive(28, motion)
    await drive(2, motion + ["roll"])
    await drive(20, motion)
    var slowest := INF
    for i in range(24):
        var before := player.position
        await drive(1, motion)
        slowest = minf(slowest, before.distance_to(player.position) * 60)
    check(slowest > speed * .38, "stalled at %.2f m/s during roll exit" % slowest)
    check(anim.assigned_animation == gait, "wrong exit gait")
    check(absf(player.get("HorizontalSpeed") - speed) < .05, "wrong exit speed")
    check(clips.slice(clips.find("Roll")) == PackedStringArray(["Roll", gait]), "extra pose during recovery")

func run():
    trace = "--trace" in OS.get_cmdline_user_args()
    await roll_exit("Walk", FORWARD + ["walk"], 1.8)
    await roll_exit("Run", FORWARD, 5)
    await roll_exit("Sprint", FORWARD + ["sprint"], 7.6)
    await roll_exit("CrouchWalk", FORWARD, 1.5)

    await reset("roll chain")
    await drive(2, FORWARD + ["roll"])
    await drive(16, FORWARD)
    await drive(2, FORWARD + ["roll"])
    await drive(50, FORWARD)
    check(clips.has("RollChain") and anim.assigned_animation == "Run", "chain into run")

    await reset("roll strike")
    await drive(2, FORWARD + ["roll"])
    await drive(25, FORWARD)
    await drive(2, ["attack"])
    await drive(10)
    check(anim.assigned_animation == "CrouchAttack", "buffered attack at the low catch")
    check(player.get_node("Collision").shape.height > 1.6, "standing capsule restored")

    await reset("landing roll")
    await drive(22, FORWARD + ["jump"])
    await drive(5, FORWARD)
    await drive(3, FORWARD + ["roll"])
    await drive(63, FORWARD)
    check(clips.has("Roll") and anim.assigned_animation == "Run", "landing roll into run")

    await reset("roll guard")
    await drive(2, ["roll"])
    await drive(38, ["block"])
    check(anim.assigned_animation == "BlockIdle", "shield after catch")

    await reset("low ceiling")
    await drive(2, ["crouch"])
    await drive(15)
    floor_box(1.8, 1)
    await drive(4, ["attack"])
    await drive(20)
    check(player.get("Crouched") and not clips.has("CrouchAttack"), "stood up inside the ceiling")
    await drive(2, FORWARD + ["roll"])
    await drive(42, FORWARD)
    check(anim.assigned_animation == "CrouchWalk", "roll exit inside a tunnel")
    await drive(2, ["roll"])
    await drive(38)
    check(anim.assigned_animation == "CrouchIdle", "stationary catch under a low roof")

    for move in [FORWARD + ["walk"], FORWARD, FORWARD + ["sprint"]]:
        await reset("opener_" + move[-1])
        await drive(36, move)
        var entry_speed: float = player.get("HorizontalSpeed")
        await drive(2, move + ["attack"])
        check(anim.assigned_animation == ("Attack1" if move.has("walk") else "RunAttack"), "attack entry")
        check(player.get("HorizontalSpeed") > entry_speed * .7, "lost forward momentum")
        await drive(47, move)
        var expected := "Walk" if move.has("walk") else "Sprint" if move.has("sprint") else "Run"
        check(anim.assigned_animation == expected and clips[-2].contains("Attack"), "direct return to motion")

    await reset("turn")
    await drive(2, ["move_back", "attack"])
    check(player.get("Facing").dot(Vector3.FORWARD) > .8, "instant reversal")
    await drive(13)
    check(player.get("Facing").dot(Vector3.BACK) > .99, "missed new heading")

    await reset("combo")
    var dummy = DUMMY.instantiate()
    # Leave room for the full 1.74 m lunge without touching the dummy's collider.
    dummy.position.z = -2.5
    world.add_child(dummy)
    await drive(2, ["crouch"])
    await drive(21)
    await drive(2, ["attack"])
    check(anim.assigned_animation == "CrouchAttack" and not player.get("Crouched"), "low opener")
    check(skeleton.get_bone_global_pose(skeleton.find_bone("Hips")).origin.y < .65, "popped upright")
    await drive(17)
    await drive(2, ["attack"])
    await drive(25)
    await drive(2, ["attack"])
    await drive(83)
    check(clips.has("Attack2") and clips.has("Attack3"), "broken chain on hit-stop")
    check(player.get("HitsLanded") == 3 and dummy.get("Health") == 4, "one hit per swing")
    check(absf(player.position.z + 1.74) < .025, "lunge travel drifted during hit-stop")
    check(anim.assigned_animation == "Idle", "combo recovery")

    await reset("charge")
    await drive(72, ["attack"])
    check(clips.has("ChargeStart") and anim.assigned_animation == "ChargeLoop", "draw and coil")
    var rear = DUMMY.instantiate()
    rear.position = player.position + Vector3.BACK * 1.6
    world.add_child(rear)
    await drive(3)
    check(anim.assigned_animation == "SpinAttack", "charged release")
    await drive(10)
    check(rear.get("Health") == 8, "spin hit before the blade reached the rear")
    await drive(70)
    check(rear.get("Health") == 6, "spin missed or repeated a hit")
    check(anim.assigned_animation == "Idle", "spin recovery")

    await reset("block")
    await drive(14, ["block"])
    await drive(2, ["block", "debug_hit"])
    check(anim.assigned_animation == "BlockImpact" and player.get("Hearts") == 5, "blocked recoil")
    await drive(26, ["block"])
    await drive(3, ["block", "attack"])
    check(anim.assigned_animation == "Attack1", "attack out of guard")

    await reset("strafe")
    var target = DUMMY.instantiate()
    target.position.z = -5
    world.add_child(target)
    await drive(4, ["lock_on"])
    await drive(24, ["move_right"])
    var sideways: float = player.velocity.x
    await drive(3, ["move_right", "attack"])
    check(anim.assigned_animation == "Attack1" and player.velocity.x > sideways * .5, "strafe carry")
    await drive(46, ["move_right"])
    check(anim.assigned_animation.begins_with("StrafeRun"), "locked exit")

    await reset("duel")
    var enemy = load("res://scenes/Gnarl.tscn").instantiate()
    enemy.position.z = -2
    enemy.rotation.y = PI
    world.add_child(enemy)
    var enemy_anim: AnimationPlayer = enemy.find_children("*", "AnimationPlayer", true, false)[0]
    await drive(98, ["block"])
    check(enemy_anim.assigned_animation == "Attack" and not clips.has("BlockImpact"), "early maul impact")
    await drive(14, ["block"])
    check(clips.has("BlockImpact") and player.get("Hearts") == 5, "blocked maul")
    await drive(45, ["block"])
    check(enemy_anim.assigned_animation == "Guard", "enemy ready stance")
    await drive(2, ["block", "attack"])
    await drive(22)
    check(enemy_anim.assigned_animation == "Hit", "enemy stagger")

    await reset("plunge")
    await drive(11, ["jump"])
    await drive(3, ["attack"])
    await drive(95)
    check(clips.has("JumpAttack") and player.is_on_floor() and anim.assigned_animation == "Idle", "slam recovery")
    keys([])
    world.queue_free()
    await process_frame
    await process_frame
    print("Combat and rolling - %d checks, %d failures" % [checks, failures])
    quit(1 if failures else 0)
