# Weapons with real inputs. After dotnet build:
#   godot --headless --path . --fixed-fps 60 --script tools/test_weapons.gd -- --only=bow,throw
# Scenarios are independent, so run several processes side by side.
extends SceneTree

const HERO = preload("res://scenes/Player.tscn")
const DUMMY = preload("res://scenes/TrainingDummy.tscn")
const SWORD = 0
const GREAT = 1
const SPEAR = 2
const AXE = 3
const BOW = 4
const STATE = {move = 0, attack = 4, block = 8, viewer = 10, climb = 11, glide = 14, aim = 16}

var player: CharacterBody3D
var camera: Node3D
var skeleton: Skeleton3D
var anim: AnimationPlayer
var world: Node3D
var held := []
var scenario := ""
var checks := 0
var failures := 0

func _initialize():
    run.call_deferred()

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="):
            only = Array(arg.trim_prefix("--only=").split(","))
    for name in ["combos", "grips", "sheathe", "switching", "throw", "recall", "bow", "archery", "plunge", "stow", "guard", "viewer", "vault"]:
        if only.is_empty() or only.has(name):
            scenario = name
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
    print("Weapons %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    # The last bow shot can leave a whole arena of audio playing. Give the
    # real-time mixer a chance to release it before the fixed-fps test exits.
    if current_scene:
        current_scene.free()
    if root.has_node("Audio"):
        root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

func keys(actions: Array):
    for action in held:
        if not actions.has(action):
            Input.action_release(action)
    for action in actions:
        if not held.has(action):
            Input.action_press(action)
    held = actions

func tick(count: int, actions = null):
    if actions != null:
        keys(actions)
    for i in count:
        await physics_frame

func check(ok: bool, message: String):
    checks += 1
    if not ok:
        failures += 1
        push_error("%s / %s (state %d, clip %s)" % [scenario, message, player.get("Current") if is_instance_valid(player) else -1, anim.assigned_animation if is_instance_valid(anim) else ""])

func block_of_stone(at: Vector3, size: Vector3):
    var body := StaticBody3D.new()
    var shape := CollisionShape3D.new()
    shape.shape = BoxShape3D.new()
    shape.shape.size = size
    body.add_child(shape)
    body.position = at
    world.add_child(body)
    return body

func reset(weapon := SWORD):
    keys([])
    if world:
        world.free()
    world = Node3D.new()
    root.add_child(world)
    current_scene = world
    block_of_stone(Vector3(0, -.5, 0), Vector3(160, 1, 160))
    player = HERO.instantiate()
    world.add_child(player)
    camera = player.get_node("CameraRig")
    skeleton = player.find_children("*", "Skeleton3D", true, false)[0]
    anim = player.find_children("*", "AnimationPlayer", true, false)[0]
    await tick(8)
    await choose(weapon)

func choose(weapon: int):
    await tick(2, ["weapon_%d" % (weapon + 1)])
    await tick(42, [])

func dummy(at: Vector3) -> Node3D:
    var d := DUMMY.instantiate()
    d.position = at
    world.add_child(d)
    return d

func weapon_id() -> int:
    return player.get("_weapon")

func bone(name: String) -> Transform3D:
    return skeleton.global_transform * skeleton.get_bone_global_pose(skeleton.find_bone(name))

# ---- melee ----------------------------------------------------------------------------------
func combos():
    # clips, damage of the three blows, distance covered
    var plans := {GREAT: [["Great1", "Great2", "Great3"], [3, 3, 5], 2.0], SPEAR: [["Spear1", "Spear2", "Spear3"], [1, 2, 4], 1.85], AXE: [["Axe1", "Axe2", "Axe3"], [2, 2, 4], 1.9]}
    for id in plans:
        await reset(id)
        var seen := PackedStringArray()
        var d := dummy(Vector3(0, 0, -3.0))
        d.set("MaxHealth", 40)
        d.set("_health", 40)
        var health := [40]
        for i in 260:
            var clip := anim.assigned_animation
            if player.get("Current") == STATE.attack and (seen.is_empty() or seen[-1] != clip):
                seen.append(clip)
            if d.get("Health") != health[-1]:
                health.append(d.get("Health"))
            await tick(1, ["attack"] if i % 14 < 2 and seen.size() < 3 else [])
        check(Array(seen) == plans[id][0], "three different swings, got %s" % seen)
        var dealt := range(1, health.size()).map(func(i): return health[i - 1] - health[i])
        check(dealt == plans[id][1], "one hit per swing, got %s" % str(dealt))
        check(player.get("Current") == STATE.move, "recovers")
        # Again without anything in the way, to measure the footwork.
        await reset(id)
        var finished := false
        for i in 260:
            finished = finished or anim.assigned_animation == plans[id][0][2]
            await tick(1, ["attack"] if i % 14 < 2 and not finished else [])
        check(absf(-player.position.z - plans[id][2]) < .06, "lunges add up to %.2f m, got %.2f" % [plans[id][2], -player.position.z])
    # Holding the button still charges a spin.
    for id in [GREAT, SPEAR, AXE]:
        await reset(id)
        var near := dummy(Vector3(1.6, 0, .4))
        await tick(110, ["attack"])
        check(anim.assigned_animation == "ChargeLoop", "holding charges, weapon %d" % id)
        await tick(60, [])
        check(near.get("Health") < 8, "spin reaches the side, weapon %d" % id)
    return true

## Distance of the left fist from the line of the weapon in the right one, in metres. The sockets
## follow the final pose; reading the bones directly would leave out the upper-body layer.
func left_gap(sockets := false) -> float:
    var w: Transform3D = skeleton.get_node("WeaponSocket").global_transform if sockets else bone("WeaponR")
    var l: Transform3D = skeleton.get_node("BowSocket").global_transform if sockets else bone("LeftHand")
    var fist := l * Vector3(0, .05, 0)
    var along := w.basis.y.normalized()
    var d := fist - w.origin
    return (d - along * d.dot(along)).length()

func grips():
    # Seconds of each clip in which both hands must hold on.
    var held_at := {"Great1": [0, 1.2], "Great2": [0, 1.2], "Great3": [0, 1.6], "Spear1": [0, .73], "Spear2": [.25, .6], "Spear3": [.62, 1.4],
        "GreatPlunge": [0, 1.2], "SpearPlunge": [0, 1.2]}
    await reset()
    for clip in held_at:
        var worst := 0.0
        var length: float = anim.get_animation(clip).length
        player.get("Animator").call("EndUpper")
        anim.play(clip, 0)
        for i in 60:
            var t: float = snappedf(lerpf(held_at[clip][0], minf(held_at[clip][1], length), i / 59.0), 1.0 / 30)   # whole frames
            anim.seek(t, true)
            skeleton.force_update_all_bone_transforms()
            worst = maxf(worst, left_gap())
        check(worst < .035, "%s: left fist strays %.1f cm from the haft" % [clip, worst * 100])
    # The layered stances, over the strafe and guard cycles.
    for id in [GREAT, SPEAR]:
        await reset(id)
        dummy(Vector3(0, 0, -5))
        await tick(4, ["lock_on"])
        for way in ["", "move_left", "move_right", "move_back", "block"]:
            await tick(30, [way] if way else [])
            var worst := 0.0
            for i in 30:
                await process_frame
                worst = maxf(worst, left_gap(true))
            check(worst < .035, "weapon %d %s: left fist strays %.1f cm" % [id, way, worst * 100])
            var point: Vector3 = skeleton.get_node("WeaponSocket").global_basis.y.normalized()
            if way != "block":
                check(point.slide(Vector3.UP).normalized().dot(Vector3.FORWARD) > .75, "weapon %d %s: points at the target, %.2v" % [id, way, point])
    return true

func guard():
    for id in [SWORD, GREAT, SPEAR, AXE]:
        await reset(id)
        await tick(20, ["block"])
        await tick(2, ["block", "debug_hit"])
        check(anim.assigned_animation == "BlockImpact" and player.get("Hearts") == 5, "weapon %d blocks" % id)
    return true

func plunge():
    var damage := {SWORD: 4, GREAT: 7, SPEAR: 7, AXE: 6}
    for id in damage:
        await reset(id)
        var d := dummy(Vector3(0, 0, -1.5))
        d.set("_health", 30)
        await tick(12, ["jump"])
        await tick(3, ["attack"])
        await tick(100, [])
        var dealt: int = 30 - d.get("Health")
        check(dealt > 0 and dealt <= damage[id], "weapon %d plunge deals %d" % [id, dealt])
        check(player.is_on_floor() and player.get("Current") == STATE.move, "weapon %d recovers" % id)
    return true

# ---- handling -------------------------------------------------------------------------------
func sheathe():
    for id in 5:
        await reset(id)
        check(player.get("Drawn"), "starts armed")
        await tick(40, ["move_forward"])
        await tick(2, ["move_forward", "sheathe"])
        var slowest := INF
        for i in 60:
            await tick(1, ["move_forward"])
            slowest = minf(slowest, player.get("HorizontalSpeed"))
        check(not player.get("Drawn"), "weapon %d on the back" % id)
        check(slowest > 4.9, "keeps running while sheathing, %.1f m/s" % slowest)
        check(anim.assigned_animation == "Run", "legs keep running")
        await tick(2, ["sheathe"])
        await tick(20, [])
        check(player.get("Drawn"), "weapon %d drawn again" % id)
    # Attack from the back: draws, then strikes by itself.
    for id in [SWORD, GREAT, SPEAR, AXE]:
        await reset(id)
        await tick(2, ["sheathe"])
        await tick(50, [])
        await tick(2, ["attack"])
        check(player.get("Current") == STATE.move, "no swing with empty hands")
        await tick(24, [])
        check(player.get("Current") == STATE.attack and player.get("Drawn"), "weapon %d drawn into the first swing" % id)
    # A roll in the middle of drawing does not lose the weapon.
    await reset(AXE)
    await tick(2, ["sheathe"])
    await tick(50, [])
    await tick(2, ["sheathe"])
    await tick(4, [])
    await tick(2, ["roll"])
    await tick(60, [])
    check(player.get("Drawn") and player.get("Current") == STATE.move, "drawn after the roll")
    return true

func switching():
    await reset()
    for id in [1, 2, 3, 4, 0]:
        await tick(2, ["weapon_next"])
        await tick(40, [])
        check(weapon_name() == NAMES[id] and player.get("Drawn"), "cycle to %s, got %s" % [NAMES[id], weapon_name()])
    await tick(2, ["weapon_prev"])
    await tick(40, [])
    check(weapon_name() == "Bow", "cycle back")
    # Chosen in the middle of a swing: waits for the end of it.
    await choose(SWORD)
    await tick(2, ["attack"])
    await tick(6, [])
    await tick(2, ["weapon_3"])
    check(weapon_name() == NAMES[SWORD] and player.get("Current") == STATE.attack, "swing continues")
    await tick(70, [])
    check(weapon_name() == NAMES[SPEAR], "then switches")
    # The choice survives a change of scene.
    await reset_keep()
    check(weapon_name() == NAMES[SPEAR], "remembered in the next scene")
    return true

const NAMES = ["Sword & Shield", "Greatsword", "Spear", "Axe & Shield", "Bow"]

func weapon_name() -> String:
    # The medallion shows it; the record itself is not visible to scripts.
    return NAMES[player.get("_weapon")]

func reset_keep():
    keys([])
    world.free()
    world = Node3D.new()
    root.add_child(world)
    current_scene = world
    block_of_stone(Vector3(0, -.5, 0), Vector3(60, 1, 60))
    player = HERO.instantiate()
    world.add_child(player)
    camera = player.get_node("CameraRig")
    anim = player.find_children("*", "AnimationPlayer", true, false)[0]
    await tick(8)

func stow():
    # Climbing and gliding with every weapon, armed or not.
    for id in 5:
        await reset(id)
        block_of_stone(Vector3(0, 2.5, -3), Vector3(6, 5, 2))
        await tick(80, ["move_forward"])
        check(player.get("Current") == STATE.climb, "weapon %d: climbs" % id)
        var back := visible_parts("Pack")
        check(back.size() >= 2 and visible_parts("WeaponSocket").is_empty(), "weapon %d: everything on the back, %s" % [id, back])
        await tick(2, ["roll"])
        await tick(60, [])
        check(player.get("Drawn") and player.get("Current") == STATE.move, "weapon %d: back in hand" % id)
    return true

func visible_parts(socket: String) -> Array:
    return skeleton.get_node(socket).get_children().filter(func(n): return n.visible and (n is MeshInstance3D or n.get_child_count() > 3)).map(func(n): return n.name)

# ---- throwing -------------------------------------------------------------------------------
func throw():
    var damage := {SWORD: 3, GREAT: 5, SPEAR: 4, AXE: 4}
    for id in damage:
        await reset(id)
        var d := dummy(Vector3(0, 0, -9))
        d.set("_health", 60)
        await tick(3, ["lock_on"])
        await tick(2, ["throw_weapon"])
        await tick(34, [])
        check(player.get("WeaponAway"), "weapon %d in the air" % id)
        var clip := anim.assigned_animation
        await tick(30, [])
        var dealt: int = 60 - d.get("Health")
        check(dealt == damage[id] or dealt == damage[id] + 2, "weapon %d thrown for %d" % [id, dealt])
        if id == SPEAR:
            await tick(2, ["throw_weapon"])
        await tick(90, [])
        check(not player.get("WeaponAway") and player.get("Drawn"), "weapon %d is back" % id)
        check(d.get("Health") >= 60 - dealt - (2 if id == SPEAR else 0), "not hit twice")
    # Hold to aim, turn the view, let go.
    await reset(AXE)
    await tick(60, ["throw_weapon"])
    check(player.get("AimingThrow") and not player.get("WeaponAway"), "wound up while held")
    camera.call("SetYaw", deg_to_rad(40.0))
    await tick(20, ["throw_weapon"])
    check(player.get("Facing").dot(Vector3.FORWARD.rotated(Vector3.UP, deg_to_rad(40.0))) > .98, "turns with the view")
    await tick(12, [])
    check(player.get("WeaponAway"), "leaves the hand on release")
    # A spear goes through one enemy into the next.
    await reset(SPEAR)
    var first := dummy(Vector3(0, 0, -6))
    var second := dummy(Vector3(0, 0, -9))
    await tick(3, ["lock_on"])
    await tick(2, ["throw_weapon"])
    await tick(60, [])
    check(first.get("Health") < 8 and second.get("Health") < 8, "spear pierces, %d and %d left" % [first.get("Health"), second.get("Health")])
    return true

func recall():
    for id in [SWORD, GREAT, SPEAR, AXE]:
        await reset(id)
        block_of_stone(Vector3(0, 3, -12), Vector3(20, 6, 1))
        camera.call("SetPitch", 0.0)
        await tick(2, ["throw_weapon"])
        await tick(80, [])
        var thrown: Node3D = get_first_node_in_group("thrown")
        check(thrown != null and thrown.get("Stuck"), "weapon %d sticks in the wall" % id)
        if thrown:
            check(absf(thrown.global_position.z + 11.5) < 1.4, "weapon %d stuck at the face, z %.1f" % [id, thrown.global_position.z])
        # Walk behind a pillar: it comes back through stone. Attack calls it too.
        block_of_stone(Vector3(0, 2, -4), Vector3(8, 4, 1))
        await tick(2, ["attack"])
        check(player.get("Current") == STATE.move, "no swing without a weapon")
        await tick(70, [])
        check(not player.get("WeaponAway") and player.get("Drawn"), "weapon %d recalled" % id)
    # Pick it up by walking there.
    await reset(AXE)
    block_of_stone(Vector3(0, 3, -7), Vector3(20, 6, 1))
    await tick(2, ["throw_weapon"])
    await tick(60, [])
    check(player.get("WeaponAway"), "away")
    await tick(75, ["move_forward"])
    check(not player.get("WeaponAway"), "picked up on foot")
    # Choosing another weapon, or dying, brings it home at once.
    await reset(AXE)
    await tick(2, ["throw_weapon"])
    await tick(26, [])
    await choose(SPEAR)
    check(not player.get("WeaponAway") and get_nodes_in_group("thrown").is_empty(), "no weapon left behind after switching")
    # Once while it is still being wound up, once in flight.
    for wait in [20, 34]:
        await tick(2, ["throw_weapon"])
        await tick(wait, [])
        player.call("Respawn")
        await tick(30)
        check(not player.get("WeaponAway") and player.get("Drawn") and get_nodes_in_group("thrown").is_empty(), "back after a respawn, %d ticks in" % wait)
    return true

# ---- bow ------------------------------------------------------------------------------------
func shoot(draw: float) -> Node3D:
    keys(["block", "attack"])
    for i in 200:
        await tick(1)
        if player.get("DrawAmount") >= draw:
            break
    await tick(2, ["block"])
    var arrows := get_nodes_in_group("arrows")
    return arrows[-1] if arrows else null

func bow():
    await reset(BOW)
    var arrows: int = player.get("Arrows")
    await tick(30, ["block"])
    check(player.get("Current") == STATE.aim and player.get("FirstPersonAmount") == 1.0, "aims in first person")
    check(camera.get_node("Pitch/SpringArm/Camera").global_position.distance_to(player.global_position + Vector3(0, 1.58, 0)) < .05, "camera at the eyes")
    var body: MeshInstance3D = player.find_children("HeroBody", "MeshInstance3D", true, false)[0]
    check(body.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY, "own body hidden, shadow kept")
    check(camera.get("View").visible, "bow in view")
    # Where the marker says, there it lands.
    block_of_stone(Vector3(0, 10, -40), Vector3(60, 30, 1))
    for pitch in [0.0, 6.0, 14.0]:
        for draw in [.4, 1.0]:
            camera.call("SetPitch", deg_to_rad(pitch))
            keys(["block", "attack"])
            while player.get("DrawAmount") < draw:
                await tick(1)
            var plan: Array = predicted()
            await tick(2, ["block"])
            var arrow: Node3D = get_nodes_in_group("arrows")[-1]
            await tick(150)
            check(arrow.global_position.distance_to(plan[0]) < .3, "draw %.1f at %d degrees lands %.2f m off the marker" % [draw, pitch, arrow.global_position.distance_to(plan[0])])
    check(player.get("Arrows") == arrows - 6, "six arrows spent, %d left" % player.get("Arrows"))
    # Moves while aiming, and lowers the bow on release.
    var x := player.position.x
    await tick(60, ["block", "move_right"])
    check(player.position.x - x > 1.4 and player.get("HorizontalSpeed") < 2.1, "side-steps slowly")
    await tick(40, [])
    check(player.get("Current") == STATE.move and body.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_ON and player.get("FirstPersonAmount") == 0.0, "back to third person")
    # A quick tap still shoots, without holding aim.
    var before: int = player.get("Arrows")
    await tick(2, ["attack"])
    await tick(50, [])
    check(player.get("Arrows") == before - 1, "a tap looses a short shot")
    # Getting hit lowers the bow.
    await tick(60, [])
    await tick(30, ["block"])
    await tick(2, ["debug_hit"])
    await tick(30, [])
    check(player.get("Current") != STATE.aim and player.get("FirstPersonAmount") == 0.0, "a hit breaks the aim")
    # Nothing to shoot with an empty quiver.
    await tick(70, [])
    player.set("Arrows", 0)
    await tick(70, ["block", "attack"])
    check(player.get("DrawAmount") == 0.0 and get_nodes_in_group("arrows").size() < 9, "empty quiver")
    check(player.call("TakeArrows", 8) and player.get("Arrows") == 8, "refilled")
    return true

## The numbers behind the aiming marker.
func predicted() -> Array:
    var camera3d: Camera3D = camera.get_node("Pitch/SpringArm/Camera")
    var draw: float = player.get("DrawAmount")
    var way := -camera3d.global_basis.z
    var right := way.cross(Vector3.UP).normalized()
    var origin := camera3d.global_position + way * .35 - right.cross(way) * .05
    var velocity := way * lerpf(20, 54, draw)
    var from := origin
    var space := player.get_world_3d().direct_space_state
    for i in range(1, 100):
        var t := i / 30.0
        var to := origin + velocity * t + Vector3.DOWN * 4.5 * t * t
        var hit := space.intersect_ray(PhysicsRayQueryParameters3D.create(from, to, 1))
        if hit:
            return [hit.position]
        from = to
    return [from]

func archery():
    # Damage grows with the draw and doubles above the chest.
    var plans := [[.25, 1.2, 1], [.6, 1.2, 2], [1.0, 1.2, 3], [1.0, 1.62, 6]]
    for plan in plans:
        await reset(BOW)
        var d := dummy(Vector3(0, 0, -7))
        d.set("_health", 40)
        await tick(30, ["block"])
        var eye: Vector3 = player.get("EyePosition")
        # Aim a little high to make up for the drop.
        var speed := lerpf(20, 54, plan[0])
        var drop: float = 4.5 * pow(6.6 / speed, 2)
        camera.call("SetPitch", atan2(plan[1] + drop - eye.y + .05, 6.7))
        await shoot(plan[0])
        await tick(40, ["block"])
        check(40 - d.get("Health") == plan[2], "draw %.2f at %.1f m height deals %d, wanted %d" % [plan[0], plan[1], 40 - d.get("Health"), plan[2]])
    # Arrows in the ground can be collected.
    await reset(BOW)
    camera.call("SetPitch", deg_to_rad(-25))
    await tick(30, ["block"])
    camera.call("SetPitch", deg_to_rad(-25))
    await shoot(.3)
    await tick(60, [])
    var left: int = player.get("Arrows")
    await tick(90, ["move_forward"])
    check(player.get("Arrows") == left + 1, "arrow collected on foot")
    # Locked on: raising the bow looks straight at the enemy.
    await reset(BOW)
    var side := dummy(Vector3(-5, 0, -5))
    await tick(3, ["lock_on"])
    await tick(10, [])
    await tick(20, ["block"])
    var to: Vector3 = side.get("LockPoint") - player.get("EyePosition")
    check((-camera.get_node("Pitch/SpringArm/Camera").global_basis.z).angle_to(to) < .06, "the aim starts on the locked enemy")
    return true

# ---- everything else ------------------------------------------------------------------------
func viewer():
    await reset()
    var clips := anim.get_animation_list()
    check(clips.size() >= 108, "%d clips" % clips.size())
    await tick(2, ["debug_anim_viewer"])
    for i in clips.size():
        await tick(2, ["debug_next_anim"])
        await tick(2, [])
    check(player.get("Current") == STATE.viewer, "all clips preview")
    await tick(2, ["debug_anim_viewer"])
    await tick(5, [])
    check(player.get("Current") == STATE.move and visible_parts("WeaponSocket").size() == 0 and player.get("Drawn"), "the sword is back after the viewer")
    return true

func vault():
    # The dungeon answers to arrows and thrown weapons too.
    keys([])
    if world:
        world.free()
    world = load("res://scenes/BreathlessVault.tscn").instantiate()
    root.add_child(world)
    current_scene = world
    player = get_first_node_in_group("player")
    camera = player.get_node("CameraRig")
    skeleton = player.find_children("*", "Skeleton3D", true, false)[0]
    anim = player.find_children("*", "AnimationPlayer", true, false)[0]
    await tick(8)
    var vane: Node3D = world.get_node("EastWing/WindLattice").call("Vane", 4)
    var lean: int = vane.get("Lean")
    player.call("Teleport", Vector3(18, 0, 1.4), -PI / 2)
    await choose(BOW)
    await tick(30, ["block"])
    var eye: Vector3 = player.get("EyePosition")
    var to := vane.global_position + Vector3(0, 1.5, 0) - eye
    camera.call("SetYaw", atan2(-to.x, -to.z))
    camera.call("SetPitch", atan2(to.y + .1, to.slide(Vector3.UP).length()))
    await shoot(1.0)
    await tick(40, [])
    check(vane.get("Lean") != lean, "an arrow swings a sail")
    # Down Borrun's throat while he inhales.
    player.call("Teleport", Vector3(0, 12, -36.5), 0.0)
    await tick(200, [])
    var boss: Node3D = world.get_node("North/Lair").get("Boss")
    boss.set("_turn", 1)
    var opened := false
    for i in 1500:
        player.call("Heal", 9)
        var state: int = boss.get("Current")
        if state == 6 or state == 7:
            opened = true
            break
        to = boss.get("LockPoint") - player.get("EyePosition") if player.get("Current") == STATE.aim else boss.global_position - player.global_position
        camera.call("SetYaw", atan2(-to.x, -to.z))
        camera.call("SetPitch", atan2(to.y + .15, to.slide(Vector3.UP).length()))
        var inhaling: bool = state == 9 or state == 10
        var ready: bool = player.get("DrawAmount") > .7
        await tick(1, ["block", "attack"] if not (inhaling and ready) else ["block"])
        boss.set("_turn", 1)
    check(opened, "an arrow down his throat opens the shell")
    return true
