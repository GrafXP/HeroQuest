# Plays the island and the menus with real inputs. After dotnet build:
#   godot --headless --path . --fixed-fps 60 --script tools/test_world.gd -- --only=ground,water
# Scenarios are independent, so run several processes side by side. Without --only all run in turn.
extends SceneTree

const SCENARIOS = ["ground", "paths", "bridges", "water", "wreck", "barrow", "oak", "dens", "fire", "camps", "landmarks", "ascent", "lift", "holds", "small", "ridge", "crossing", "lighthouse", "lamps", "basket", "skerry", "whistlers", "sink", "wardens", "descent", "chains", "seals", "breath", "detail", "menu", "pause"]
enum {SWORD, GREAT, SPEAR, AXE, BOW}
enum {MOVE, AIR, LAND, ROLL, ATTACK, CHARGE, SPIN, PLUNGE, BLOCK, HIT, VIEWER, CLIMB, CLIMBJUMP, MANTLE, GLIDE, DEAD, AIM}
const SWIM := 19
const DROWN := 20
const WASH := 21

var player: CharacterBody3D
var camera: Node3D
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
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
    for name in SCENARIOS:
        if only.is_empty() or only.has(name):
            scenario = name
            if name not in ["menu", "pause"]: await load_world()
            # A script error aborts a scenario without failing any check.
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
            forget()
    print("World %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

# ---- driving --------------------------------------------------------------------------------
## Nobody inherits the satchel, the hearts or the last fire of the scenario before.
func forget():
    var bag := current_scene.get_node_or_null("UI/Hud/Satchel") if current_scene else null
    if bag: bag.call("Begin", true)

func leave():
    if current_scene: current_scene.free()
    root.get_node("GameInput").call("Settle")

var threats := false
## What has happened before the island is opened the next time, and whether the hero has everything: [["id", ...], true]
var story := []

func load_world():
    keys([])
    leave()
    world = load("res://scenes/World.tscn").instantiate()
    if story: world.call("Prepare", PackedStringArray(story[0]), story[1])
    story = []
    root.add_child(world)
    current_scene = world
    # Every scenario starts by day.
    world.get_node("DayNight").set("Hour", 10.)
    # Enemies have a suite of their own (test_foes.gd). Here nobody disturbs.
    world.get_node("Threats").set("Active", threats)
    bind()
    await tick(5)

func bind():
    player = get_first_node_in_group("player")
    camera = player.get_node("CameraRig")

func check(ok: bool, message: String) -> bool:
    checks += 1
    if not ok:
        failures += 1
        var where := " at %.1v, state %d" % [player.global_position, player.get("Current")] if is_instance_valid(player) else ""
        push_error("%s: %s%s" % [scenario, message, where])
    return ok

func keys(actions: Array):
    for action in held:
        if not actions.has(action): Input.action_release(action)
    for action in actions:
        if not held.has(action): Input.action_press(action)
    held = actions

func tick(count: int, actions = null):
    if actions != null: keys(actions)
    for i in count: await physics_frame

func put(x: float, z: float, toward := Vector3.INF):
    keys([])
    var at_ := on(x, z)
    var d := (toward - at_) if toward != Vector3.INF else Vector3.FORWARD
    player.call("Teleport", at_ + Vector3.UP * .05, atan2(-d.x, -d.z))
    await tick(3)

func on(x: float, z: float) -> Vector3: return Vector3(x, world.call("HeightAt", x, z), z)
func look(at_: Vector3):
    var d := at_ - player.global_position
    camera.call("SetYaw", atan2(-d.x, -d.z))
func flat(a: Vector3, b: Vector3) -> float: return Vector2(a.x - b.x, a.z - b.z).length()
func state() -> int: return player.get("Current")

func walk(to: Vector3, limit := 400, near := .5, extra := []) -> bool:
    for i in limit:
        if flat(player.global_position, to) < near:
            keys([])
            return true
        look(to)
        await tick(1, ["move_forward"] + extra)
    keys([])
    return false

func route(points: Array, what: String, near := 1.2) -> bool:
    for p in points:
        if not await walk(Vector3(p[0], 0, p[1]), 3000, near): return check(false, "%s: stuck on the way to %s" % [what, p])
    return check(true, what)

func equip(weapon: int):
    if player.get("_weapon") != weapon or not player.get("Drawn"):
        await tick(2, ["weapon_%d" % (weapon + 1)])
        await tick(44, [])

func shoot(target: Vector3):
    await equip(BOW)
    keys(["block"])
    for i in 200:
        var d: Vector3 = target + Vector3.UP * 4.5 * pow(target.distance_to(player.get("EyePosition")) / 54., 2) - player.get("EyePosition")
        camera.call("SetYaw", atan2(-d.x, -d.z))
        camera.call("SetPitch", atan2(d.y, Vector2(d.x, d.z).length()))
        await tick(1, ["block", "attack"] if i > 14 else ["block"])
        if player.get("DrawAmount") >= 1. and i > 60: break
    await tick(2, ["block"])
    await tick(70, [])

func press(action: String):
    for down in [true, false]:
        var e := InputEventAction.new()
        e.action = action
        e.pressed = down
        Input.parse_input_event(e)
        await tick(2)

# ---- scenarios --------------------------------------------------------------------------------
## The numbers, the picture and the body of the ground agree.
func ground() -> bool:
    var space := player.get_world_3d().direct_space_state
    var rng := RandomNumberGenerator.new()
    rng.seed = 5
    var worst := 0.
    var hits := 0
    for i in 6000:
        var x := rng.randf_range(150, 1140)
        var z := rng.randf_range(60, 920)
        var y: float = world.call("HeightAt", x, z)
        if y < -6.5: continue
        var query := PhysicsRayQueryParameters3D.create(Vector3(x, y + .5, z), Vector3(x, y - 1.5, z), 1)
        var hit := space.intersect_ray(query)
        if hit.is_empty():
            check(false, "hole in the ground at %.1f, %.1f" % [x, z])
            continue
        if not hit.collider.is_in_group("island_ground"): continue
        hits += 1
        worst = max(worst, absf(hit.position.y - y))
    check(hits > 4000, "enough ground was tested: %d" % hits)
    check(worst < .03, "ground and body differ by %.3f m" % worst)
    check(player.is_on_floor() and flat(player.global_position, Vector3(540, 0, 790)) < .2, "the hero stands at the start")
    return true

## Every path of the first region can be walked, in the time the plan says.
func paths() -> bool:
    await put(540, 790)
    var from := Engine.get_physics_frames()
    await route([[516, 778], [492, 766], [460, 756], [430, 742], [400, 722], [374, 707]], "start to the foot of the cliffs")
    var seconds := (Engine.get_physics_frames() - from) / 60.
    check(seconds < 45, "it takes %.0f s" % seconds)
    check(world.get("RegionName") in ["HomeMeadows", "HighCliffs"], "region %s" % world.get("RegionName"))
    await put(540, 790)
    await route([[562, 768], [584, 740], [596, 706], [600, 670], [594, 630], [586, 600]], "start to the Sink road")
    await put(600, 700)
    await route([[650, 716], [700, 730], [740, 741], [780, 750]], "the eastern path")
    await put(226, 436)
    await route([[238, 404], [247, 366], [256, 300], [300, 246], [372, 254], [446, 258], [515, 276]], "from the moor to the forge road")
    check(player.get("Swims") == 0, "no path leads through deep water")
    return true

func bridges() -> bool:
    for i in world.get("BridgeCount"):
        var ends: PackedVector3Array = world.call("BridgeEnds", i)
        var along := (ends[1] - ends[0])
        along.y = 0
        along = along.normalized()
        for way in 2:
            var a := ends[way] - along * (3. if way == 0 else -3.)
            var b := ends[1 - way] + along * (3. if way == 0 else -3.)
            await put(a.x, a.z, b)
            var lowest := 1e9
            for step in 1500:
                if flat(player.global_position, b) < 1.: break
                look(b)
                await tick(1, ["move_forward"])
                lowest = min(lowest, player.global_position.y)
            keys([])
            check(flat(player.global_position, b) < 1.2, "bridge %d can be crossed from side %d" % [i, way])
            check(lowest > ends[2].y + .2, "bridge %d stays dry, lowest %.1f over the water" % [i, lowest - ends[2].y])
    check(player.get("Swims") == 0, "nobody fell in")
    return true

## Deep water brings the hero back, shallow water does not.
func water() -> bool:
    # Without animals: crabs pinch, and dolphins carry swimmers ashore for nothing.
    var wild_ := world.get_node("Wildlife")
    wild_.process_mode = Node.PROCESS_MODE_DISABLED
    for animal in wild_.get_children(): animal.queue_free()
    # From the eastern shore of the Quiet Bay straight into it.
    await put(676, 862, Vector3(600, 0, 862))
    var shore := player.global_position
    var hearts: int = player.get("Hearts")
    var furthest := 0.
    for i in 4000:
        # Out into the bay, then around in circles until the strength is gone.
        look(player.global_position + Vector3(-10, 0, 0).rotated(Vector3.UP, maxf(0., i - 700) * .004))
        await tick(1, ["move_forward"])
        furthest = maxf(furthest, flat(shore, player.global_position))
        if player.get("Drowned") > 0: break
    keys([])
    check(furthest > 15 and player.get("Swims") == 1, "a swim, up to %.0f m from the shore" % furthest)
    check(player.get("Drowned") == 1, "without strength the sea carries the hero back")
    await tick(150)
    check(world.call("HeightAt", player.global_position.x, player.global_position.z) > 0. and flat(shore, player.global_position) < 40, "to the dry land they came from")
    check(player.is_on_floor() and state() == MOVE, "standing")
    check(player.get("Hearts") == hearts - 1, "it costs a heart: %d of %d" % [player.get("Hearts"), hearts])
    # A fall into the lake from above does not hurt.
    player.call("Teleport", Vector3(840, 40, 560), 0.)
    for i in 300:
        await tick(1)
        if player.get("Swims") > 1: break
    await tick(120)
    check(state() == SWIM and absf(player.global_position.y - 10.75) < .1 and player.get("Hearts") == hearts - 1, "a soft fall into the lake: state %d at %.2f" % [state(), player.global_position.y])
    return true

func wreck() -> bool:
    await put(596, 838)
    await walk(Vector3(602, 0, 852), 900, 2.5)
    check(flat(player.global_position, Vector3(602, 0, 852)) < 3., "the hero can wade out to the wreck")
    check(player.get("Swims") == 0, "without being carried back")
    # The jetty: a jump over each gap, dry to its end.
    await put(634.6, 822.9)
    var end := Vector3(622.6, 0, 844.8)
    for i in 700:
        if flat(player.global_position, end) < 1.: break
        look(end)
        var ahead: Vector3 = player.global_position + (end - player.global_position) * Vector3(1, 0, 1) / maxf(.1, flat(end, player.global_position)) * .55
        var hit := player.get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(ahead + Vector3.UP * .4, ahead + Vector3.DOWN * .6, 1))
        await tick(1, ["move_forward", "jump"] if hit.is_empty() and player.is_on_floor() else ["move_forward"])
    keys([])
    check(flat(player.global_position, end) < 1.2 and player.global_position.y > .8, "the jetty leads to its end")
    return true

func barrow() -> bool:
    var wall := world.get_node("HomeMeadows/BarrowSeal")
    var gift := world.get_node("HomeMeadows/BarrowTreasure")
    var middle: Vector3 = gift.global_position
    await put(474, 727, middle)
    await route([[474, 716.3]], "up to the wall", .6)
    await tick(20, ["move_forward"])
    check(player.global_position.z > 714.5, "the wall holds")
    await equip(SWORD)
    await tick(2, ["attack"])
    await tick(60, [])
    check(is_instance_valid(wall), "a sword does not break it")
    await equip(GREAT)
    for i in 6:
        if not is_instance_valid(wall): break
        look(middle)
        await tick(2, ["attack"])
        await tick(70, [])
    check(not is_instance_valid(wall), "the greatsword does")
    var most: int = player.get("MaxHearts")
    await walk(Vector3(474, 0, 706.6), 500, .5)
    await tick(30)
    check(not is_instance_valid(gift), "the treasure is within reach")
    check(player.get("MaxHearts") == most + 1, "one more heart")
    # On the roof: grass, not a hole.
    await put(474, 700)
    player.call("Teleport", Vector3(474, middle.y + 7, 706), 0.)
    await tick(90)
    check(player.global_position.y > middle.y + 4., "the mound is closed above, hero at %.1f over the floor" % (player.global_position.y - middle.y))
    await route([[474, 712.6]], "over the passage", .6)
    check(player.global_position.y > middle.y + 2.6, "and above the passage")
    return true

func oak() -> bool:
    var gift := world.get_node("HomeMeadows/OakGift")
    check(not gift.visible, "the treasure is hidden")
    for i in 3:
        var chime: Node3D = world.get_node("HomeMeadows/Chime%d" % (i + 1))
        var out: Vector3 = (chime.global_position - world.get_node("HomeMeadows/OakGift").global_position) * Vector3(1, 0, 1)
        var root_at := Vector3(668, 0, 768)
        out = ((chime.global_position - root_at) * Vector3(1, 0, 1)).normalized()
        var stand := root_at + out * 21.
        await put(stand.x, stand.z, root_at)
        for shot in 4:
            if chime.get("Rung"): break
            await shoot(chime.global_position)
        check(chime.get("Rung"), "chime %d sings, %.1f m above the ground" % [i + 1, chime.global_position.y - world.call("HeightAt", chime.global_position.x, chime.global_position.z)])
    await tick(60)
    check(gift.visible, "all three bring out the treasure")
    var most: float = player.get("MaxStamina")
    await put(668, 786)
    await walk(gift.global_position, 600, .5)
    await tick(30)
    check(player.get("MaxStamina") > most, "more breath")
    return true

func dens() -> bool:
    var den := world.get_node("HomeMeadows/TolldenFoes")
    await tick(40)
    check(den.get("Awake") == 0 and den.get_child_count() == 0, "nobody is there while the hero is far")
    await put(446, 705)
    await tick(50)
    check(den.get("Awake") == 2, "two wake when he comes near: %d" % den.get("Awake"))
    var foe: Node3D = den.get_child(0)
    check(absf(foe.global_position.y - world.call("HeightAt", foe.global_position.x, foe.global_position.z)) < .3, "they stand on the ground")
    # Once a Gnarl hunts the hero, hiding behind a tent does not help: it finds a way around.
    var frame := Transform3D(Basis(Vector3.UP, deg_to_rad(35)), on(446, 660))
    for tent in [Vector3(-3.6, 0, 2.6), Vector3(3.9, 0, 1.9)]:
        var hide: Vector3 = frame * (tent * 1.55)
        var foe_: Node3D = den.get_child(0)
        foe_.global_position = frame * (tent * .3) + Vector3.UP * .1
        var bait: Vector3 = frame * (tent * .3 + Vector3(0, 0, -3))
        await put(bait.x, bait.z)
        for i in 120:
            await tick(1)
            if foe_.get("Current") == 2: break
        await put(hide.x, hide.z)
        player.call("Heal", 5)
        for i in 900:
            await tick(1)
            if player.get("Hearts") < 5: break
        check(player.get("Hearts") < 5, "a Gnarl comes around the tent at %.1v" % (frame * tent))
    await put(540, 790)
    await tick(60)
    check(den.get("Awake") == 0, "and are gone when he leaves")
    await put(446, 705)
    await tick(50)
    check(den.get("Awake") == 2, "but return with him")
    return true

func fire() -> bool:
    await put(506, 830)
    await route([[507, 822.5]], "to the fire", 1.6)
    await tick(10)
    await put(540, 760)
    player.call("FallBack", 1)
    await tick(5)
    check(flat(player.global_position, Vector3(506, 0, 820)) < 4., "who falls wakes at the Home fire")
    await tick(80)
    check(root.get_node("Audio/Music").call("Playing").contains("highland"), "the highland tune plays: %s" % root.get_node("Audio/Music").call("Playing"))
    return true

func camps() -> bool:
    for id in ["Pilgrims", "Moor", "Edge", "Ferry", "Woodcutters", "Miners", "Salt"]:
        var rest: Node3D = world.get_node("Camps/" + id + "Rest")
        var target := rest.global_position
        var approach := target + rest.global_basis.z * 4.5
        await put(approach.x, approach.z, target)
        check(await walk(target, 180), id + " can be approached on foot")
        await tick(12, [])
        await put(540, 760)
        player.call("FallBack", 0)
        await tick(45)
        check(flat(player.global_position, target) < .55 and player.is_on_floor(), id + " returns to firm ground")
    await put(744, 616.5)
    await route([[744, 609], [744, 598]], "to the end of the ferry landing", .75)
    check(player.global_position.y > 12.35 and player.get("Swims") == 0, "the pier stays above the lake")
    return true

func landmarks() -> bool:
    var sites: Node = world.get_node("Landmarks")
    for id in ["MoorCircle", "HuntingStones", "Watchtower", "OldFarm", "TollHouse", "Beacon", "SaltWorks", "SeaArch", "Lookout0", "Lookout1", "Lookout2", "Lookout4"]:
        var mesh: MeshInstance3D = sites.get_node(id)
        var body: StaticBody3D = sites.get_node(id + "Body")
        check(mesh.mesh.get_surface_count() > 0 and body.get_child_count() > 0, id + " has scenery and collision")
    for point in [[204, 598], [690, 132], [1096, 262], [1040, 846]]:
        await put(point[0], point[1])
        await tick(15)
        check(player.is_on_floor() and flat(player.global_position, on(point[0], point[1])) < .6, "level footing at %s" % [point])
    return true

# ---- the high cliffs ------------------------------------------------------------------------------
## Forward against the rock until the hero stands on something at this height.
func climb(toward: Vector3, height: float, what: String) -> bool:
    var from: float = player.global_position.y
    var hung := 0.
    var weakest := 100.
    for i in 2400:
        look(toward)
        await tick(1, ["move_forward"])
        weakest = minf(weakest, player.get("Stamina"))
        if state() in [CLIMB, CLIMBJUMP]: hung = maxf(hung, player.global_position.y - from)
        if player.global_position.y > height - .4 and player.is_on_floor() and state() == MOVE: break
    keys([])
    await tick(20)
    check(player.global_position.y > height - .6, "%s: from %.1f m to %.1f m, wanted %.1f" % [what, from, player.global_position.y, height])
    check(hung > (height - from) * .6, "%s has to be climbed, hands were needed up to %.1f m" % [what, hung])
    check(weakest > 3. and weakest < 80., "%s on one breath, %.0f stamina left" % [what, weakest])
    await tick(170)
    return true

func ascent() -> bool:
    await put(376, 704, Vector3(350, 0, 700))
    await walk(Vector3(366.5, 0, 701.5), 500, .8)
    await climb(Vector3(340, 0, 701), 30.5, "first ledge")
    await climb(Vector3(340, 0, 699), 39., "Pilgrims' rest")
    await route([[343, 688], [326, 672], [300, 657], [281, 653]], "across the wooded step")
    await climb(Vector3(240, 0, 654), 43.5, "second ledge")
    await climb(Vector3(240, 0, 655), 55., "forecourt")
    await route([[257, 648], [255, 636], [250.4, 635]], "through the broken door", .8)
    check(player.global_position.y > 54.9 and player.is_on_floor(), "the hall has a floor")
    await tick(20, ["move_forward"])
    await route([[250, 639.4], [246.6, 639.2], [245.6, 636.4]], "around the scales to the fallen stairs", .9)
    check(world.get("RegionName") == "HighCliffs", "the region is known: %s" % world.get("RegionName"))
    return true

func ride(what: String, up: bool):
    var lift: Node3D = world.get_node("HighCliffs/Lift")
    await tick(75, [])
    check(lift.get("Moving"), "%s: the lift feels the weight" % what)
    var slips := 0
    for i in 1300:
        await tick(1)
        if not player.is_on_floor(): slips += 1
        if not lift.get("Moving"): break
    check(absf(lift.get("Place") - (1. if up else 0.)) < .01 and slips < 20, "%s: a quiet ride, %d ticks without footing" % [what, slips])
    await tick(80)
    check(not lift.get("Moving"), "%s: it waits until the hero steps off" % what)

func lift() -> bool:
    await put(256, 629, Vector3(256, 0, 623))
    await route([[256, 623.4]], "onto the platform", .35)
    await ride("up", true)
    await route([[256, 618], [256, 613]], "over the walkway to the landing", .6)
    check(player.global_position.y > 105.8, "at the upper landing")
    # The platform is called back from above while the hero is away.
    await route([[248, 612.5], [240, 617], [234.4, 621], [228.4, 623.6]], "up to the crown", .8)
    check(player.global_position.y > 112.7, "on the crown")
    await route([[234.4, 621], [240, 617], [248, 612.5], [256, 613], [256, 618], [256, 623.4]], "back to the lift", .45)
    await ride("down", false)
    await route([[256, 629]], "off the platform", .6)
    check(absf(player.global_position.y - 55.1) < .3, "in the forecourt")
    # Struck from below it goes up empty, struck again it comes back.
    var stone := world.get_node("HighCliffs/Lift/LowerStone") as Node3D
    await walk(stone.global_position + Vector3(0, 0, 1.1), 200, .3)
    var machine: Node3D = world.get_node("HighCliffs/Lift")
    check(machine.get("Place") < .01 and not machine.get("Moving"), "it stays below")
    return true

## What is solid on the way down through a point, seen from far above it.
func under(p: Vector3, high := 8.) -> Dictionary:
    return world.get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(p + Vector3.UP * high, p + Vector3.DOWN * 40., 1))

## Roofs carry, statues have heads, and the stones around the Sink are more than paint.
func holds() -> bool:
    for roof in [["the hoist's roof", Vector3(256, 111.8, 623)], ["the headframe's", Vector3(595.2, 161.9, 187.4)], ["the dam's", Vector3(881.5, 19.4, 681)], ["the shaft head's", Vector3(249.2, 57.7, 624.8)],
        ["the refectory's gable", Vector3(244.6, 84.7, 640.6)], ["the small one on the ledge", Vector3(266.8, 45.7, 650.5)]]:
        player.call("Teleport", roof[1] + Vector3.UP * 4.5, 0.)
        await tick(75)
        check(player.is_on_floor() and player.global_position.y > roof[1].y, "%s carries: %.1v" % [roof[0], player.global_position])
    for head in [Vector3(572, 49.4, 404.5), Vector3(637.2, 43.9, 456.4), Vector3(609.6, 45.9, 530.1), Vector3(533.6, 48.6, 531.9), Vector3(502.9, 50.6, 455.8)]:
        var hit := under(head)
        check(hit and str(hit.collider.name).begins_with("Warden") and absf(hit.position.y - head.y) < 1.8, "a warden's hood at %.1v: %s" % [head, hit.get("position")])
    var slabs := 0
    for s in [Vector3(633.5, 32.2, 505.5), Vector3(554.4, 34.8, 552.6), Vector3(555.9, 34.6, 398.7), Vector3(520.2, 33.4, 413.7), Vector3(588.8, 36.2, 410.6)]:
        if under(s, 6.).get("position", Vector3.ZERO).y > on(s.x, s.z).y + .7: slabs += 1
    check(slabs == 5, "leaning slabs that stand in the way: %d of 5" % slabs)
    for s in [Vector3(873.5, 14.5, 492.7), Vector3(878.1, 14.3, 477.6), Vector3(908.3, 14.4, 474.9)]:
        check(under(s, 3.).get("position", Vector3.ZERO).y > on(s.x, s.z).y + .4, "the stone at the foot of the rock, %.1v" % s)
    # The last links of a chain bear as long as it hangs.
    var seal := world.get_node("TheSink/GreatSeal")
    for i in 5:
        var body: StaticBody3D = world.get_node("TheSink/ChainHold%d" % (i + 1))
        check(body.collision_layer == 1 and body.get_child_count() > 0, "chain %d can be felt in %d places" % [i + 1, body.get_child_count()])
    seal.call("Set", true)
    await tick(420)
    for i in 5: check(world.get_node("TheSink/ChainHold%d" % (i + 1)).collision_layer == 0, "and nothing is left of chain %d once it has fallen" % (i + 1))
    return true

## Small things that were only paint once: how high the hero stands who drops onto them.
func small() -> bool:
    for one in [["the hatch beside the road", Vector3(938.6, 30.2, 302.6)], ["the lid of the bed", Vector3(299.6, 24.36, 300.6)], ["the pipe in the ditch", Vector3(726, 15.57, 380.6)],
        ["the hearth in the great chimney", Vector3(641, 143.62, 116)], ["the pyre", Vector3(786, 43.92, 194)], ["the plinth in the barrow", Vector3(475.35, 14.26, 704.85)], ["the one in the cellar", Vector3(522, 11., 441.1)],
        ["the fallen cart", Vector3(560, -43.79, 495)], ["the laid table", Vector3(629.6, 30.27, 447.6)], ["the flywheel", Vector3(550, 22.11, 283.6)],
        ["the pan of the scales", Vector3(248, 56.96, 638.5)],
        ["chimney 1", Vector3(242, 87.84, 644)], ["chimney 2", Vector3(243.6, 74.22, 649)], ["chimney 3", Vector3(238.6, 100.84, 643)]]:
        player.call("Teleport", one[1] + Vector3.UP * .9, 0.)
        await tick(60)
        check(player.is_on_floor() and absf(player.global_position.y - one[1].y) < .2, "%s carries: %.2f, not %.2f" % [one[0], one[1].y, player.global_position.y])
    for beam in [Vector3(771.6, 7.8, 571.6), Vector3(813.6, 7.8, 575.6)]:
        var high := []
        for i in 25: high.append(under(beam + Vector3((i % 5 - 2) * .1, 0, (i / 5 - 2) * .1), 3.).get("position", Vector3.ZERO).y - beam.y)
        check(high.max() > .5, "beams in a drowned house at %.1v: %.2f" % [beam, high.max()])
    check(under(Vector3(277.15, 13.77, 342.6), .4).get("position", Vector3.ZERO).y > 13.6, "the bunks in the hut on the moor")
    check(under(Vector3(246.1, 66.48, 625), .5).get("position", Vector3.ZERO).y > 66.3, "a flower box on a balcony")
    # The hopper of the mill is full, and between it and the great gear there is no room for anybody.
    var hopper := Vector3(869, 15.35, 595.6)
    check(absf(under(hopper, .8).get("position", Vector3.ZERO).y - hopper.y) < .1 and under(hopper, 3.).get("position", Vector3.ZERO).y > hopper.y + 1., "the hopper and the gear over it")
    return true

func ridge() -> bool:
    await put(228, 621, Vector3(226, 0, 610))
    await route([[226, 616], [214, 607], [209, 600], [203.4, 591], [210, 580], [214.6, 568], [209, 552], [204, 541]], "down the ridge", 1.1)
    await route([[198.5, 526.5], [193, 513.4], [188, 506]], "over the saddle to the terrace", 1.)
    check(absf(player.global_position.y - 66.1) < .4, "on the terrace")
    return true

## Look at the goal. When it lies behind, bank around: pulling straight back only brakes the glider.
func bank(goal: Vector3):
    var way := ((goal - player.global_position) * Vector3(1, 0, 1)).normalized()
    var ahead: Vector3 = player.get("Facing")
    if way.dot(ahead) < -.5: way = ahead.cross(Vector3.UP)
    look(player.global_position + way)

## Run, leap, open the glider and steer. Returns where the hero lands.
func glide(run_to: Vector3, target: Vector3, limit := 1800) -> bool:
    for i in 200:
        look(run_to)
        await tick(1, ["move_forward", "sprint"])
        if flat(player.global_position, run_to) < .6: break
    await tick(3, ["move_forward", "jump"])
    await tick(14, ["move_forward"])
    await tick(2, ["move_forward", "jump"])
    var opened := false
    for i in limit:
        look(target)
        opened = opened or state() == GLIDE
        # Over the goal: let go.
        if state() == GLIDE and flat(player.global_position, target) < 3.: await tick(2, ["move_forward", "roll"])
        else: await tick(1, ["move_forward"] if flat(player.global_position, target) > 1.5 else [])
        if player.is_on_floor() and i > 30: break
    keys([])
    await tick(30)
    return check(opened, "the glider opens")

func crossing() -> bool:
    await put(190, 505, Vector3(70, 0, 505))
    await tick(120)
    await glide(Vector3(179.6, 0, 505), Vector3(84, 0, 505))
    check(player.global_position.y > 21.8 and flat(player.global_position, Vector3(72, 0, 505)) < 16, "the hero lands on the rock")
    check(player.get("Stamina") > 0. and player.get("Swims") == 0, "with %.0f stamina to spare" % player.get("Stamina"))
    # Too low is lost: the rock gives no hold, the sea carries back.
    await put(188, 505, Vector3(70, 0, 505))
    await tick(60)
    player.call("Teleport", Vector3(94, 9, 505), PI / 2.)
    # Around the whole rock, always pushing against it.
    var highest := -9.
    for i in 1500:
        look(Vector3(72, 0, 505) + (player.global_position - Vector3(72, 0, 505)).slide(Vector3.UP).rotated(Vector3.UP, .9) * .8)
        await tick(1, ["move_forward"] + (["jump"] if i % 90 == 0 else []))
        if player.get("Drowned") > 0: break
        if player.get("Swims") > 0: highest = maxf(highest, player.global_position.y)
    keys([])
    check(player.get("Swims") > 0 and highest < 1., "nobody climbs the smooth rock out of the water: %.1f m at most" % highest)
    return true

func lighthouse() -> bool:
    var foot := Vector3(72, 0, 505)
    await put(85, 505, foot)
    await route([[79.6, 505], [76.4, 505]], "through the door", .5)
    check(player.global_position.y > 22.5, "in the hall")
    # Up the stairs, 3.2 turns to the left around the well.
    await route([[73, 508.2], [70.2, 507.9]], "across the hall to the foot of the stairs", .4)
    var a := 2.6
    var top := 2.7 + 200 * .1
    while a < top + .12:
        a += .16
        var step := foot + Vector3(cos(a), 0, sin(a)) * 3.55
        if not await walk(step, 90, .4):
            check(false, "stuck on the stairs at %.1f of %.1f" % [a, top])
            return true
    check(player.global_position.y > 64.3, "in the lamp room, %.1f m" % player.global_position.y)
    var home := -.335
    # Around the lamp to the open bay, and out to the gap in the rail.
    var here := atan2(player.global_position.z - foot.z, player.global_position.x - foot.x)
    var turn := wrapf(home - here, -PI, PI)
    for k in 9:
        var b: float = here + turn * (k + 1) / 9.
        await walk(foot + Vector3(cos(b), 0, sin(b)) * 1.95, 90, .45)
    await walk(foot + Vector3(cos(home), 0, sin(home)) * 5.6, 200, .4)
    check(player.global_position.y > 64.3 and flat(player.global_position, foot) > 5., "on the gallery")
    await tick(120)
    await glide(foot + Vector3(cos(home), 0, sin(home)) * 6.9, Vector3(188, 0, 464.5))
    check(player.global_position.x > 172 and player.global_position.y > .5 and player.get("Swims") == 0, "back on the shore with %.0f stamina" % player.get("Stamina"))
    return true

func lamps() -> bool:
    var gate := world.get_node("HighCliffs/LampGate")
    check(not gate.get("IsOpen"), "the shrine is shut")
    await put(290, 572, Vector3(270, 0, 572))
    for i in 2:
        var lamp: Node3D = world.get_node("HighCliffs/Lamp%d" % (i + 1))
        for shot in 4:
            if lamp.get("Lit"): break
            await shoot(lamp.global_position)
        check(lamp.get("Lit"), "lamp %d burns" % (i + 1))
    check(gate.get("IsOpen"), "the slab rises")
    await tick(120)
    var most: int = player.get("MaxHearts")
    await route([[278, 572], [274, 572], [269.6, 572]], "into the shrine", .5)
    await tick(30)
    check(player.get("MaxHearts") == most + 1, "a heart vessel waits inside")
    return true

func basket() -> bool:
    var tie: Node3D = world.get_node("HighCliffs/BasketTie")
    var thing: Node3D = world.get_node("HighCliffs/Basket")
    await put(213.5, 693.6, tie.global_position)
    await equip(SWORD)
    await tick(2, ["attack"])
    await tick(60, [])
    check(not tie.get("Cut"), "a sword does not part the rope")
    await equip(AXE)
    for i in 4:
        if tie.get("Cut"): break
        look(tie.global_position)
        await tick(2, ["attack"])
        await tick(70, [])
    check(tie.get("Cut") and thing.get("Fallen"), "the axe does, and the basket falls")
    await tick(150)
    var gift := world.get_node_or_null("HighCliffs/BasketTreasure") as Node3D
    if not check(gift != null, "it leaves a treasure"): return true
    check(absf(gift.global_position.y - world.call("HeightAt", gift.global_position.x, gift.global_position.z)) < .3, "on the ground")
    var most: float = player.get("MaxStamina")
    await put(209, 721, gift.global_position)
    await walk(gift.global_position, 300, .4)
    await tick(30)
    check(player.get("MaxStamina") > most, "which can be taken")
    return true

func skerry() -> bool:
    # From the southern cliffs down to the rock in the sea.
    await put(168, 684, Vector3(112, 0, 706))
    await tick(60)
    var edge := Vector3(112, 0, 706) + (Vector3(168, 0, 684) - Vector3(112, 0, 706)) * .82
    await glide(edge, Vector3(114.4, 0, 706))
    check(flat(player.global_position, Vector3(112, 0, 706)) < 7 and player.global_position.y > 13.5, "the hero reaches the skerry")
    var most: int = player.get("MaxHearts")
    await walk(Vector3(114.4, 0, 706), 300, .4)
    await tick(140)
    check(player.get("MaxHearts") == most + 1, "a heart vessel stands on it")
    # The blowhole carries back up.
    await walk(Vector3(110.8, 0, 706), 300, .5)
    await tick(3, ["jump"])
    await tick(12, [])
    await tick(2, ["jump"])
    var highest := 0.
    for i in 420:
        # Pull back against the flight: slow, and the wind keeps the glider in the middle.
        camera.call("SetYaw", atan2(-player.get("Facing").x, -player.get("Facing").z))
        await tick(1, ["move_back"])
        highest = maxf(highest, player.global_position.y)
        if highest > 36.: break
    check(highest > 34., "the blowhole lifts to %.0f m" % highest)
    for i in 1500:
        bank(Vector3(170, 0, 740))
        await tick(1, ["move_forward"])
        if player.is_on_floor(): break
    keys([])
    await tick(20)
    check(player.global_position.x > 150 and player.get("Swims") == 0, "and the hero gets home from there")
    return true

func whistlers() -> bool:
    var den := world.get_node("HighCliffs/WhistlerFoes")
    await put(292, 500)
    await tick(60)
    check(den.get("Awake") == 2, "two Whistlers wake: %d" % den.get("Awake"))
    return true

func sink() -> bool:
    check(world.call("HeightAt", 572, 478) < -40, "it is deep")
    player.call("Teleport", Vector3(572, -45, 480), 0.)
    await tick(120)
    check(absf(player.global_position.y + 45.7) < .3 and player.is_on_floor() and state() == MOVE, "the hero can stand on the great seal, %.1f" % player.global_position.y)
    check(world.get("RegionName") == "Sink", "the region is known")
    check(player.get("Swims") == 0, "there is no sea in it")
    check(world.get_node("TheSink/FloorFoes").get("Awake") == 2, "two Clinkers guard it")
    # Off the seal, over the pavement, all the way around.
    for i in 17:
        var a := i * TAU / 16.
        await walk(Vector3(572 + cos(a) * 12.2, 0, 478 + sin(a) * 12.2), 500, .8, ["sprint"])
        player.call("Heal", 5)
    check(player.global_position.y > -46.3, "the pavement around it has no holes, %.1f" % player.global_position.y)
    return true

func hollow() -> Dictionary:
    return JSON.parse_string(FileAccess.get_file_as_string("res://assets/world/island.json")).hollow

## What stands on the rim: five statues, the pier, the planks over the crack in the road.
func wardens() -> bool:
    var middle := Vector3(572, 0, 478)
    for i in 5:
        var w: Array = hollow().wardens[i]
        var at_ := Vector3(w[0], w[2], w[1])
        var out_ := ((at_ - middle) * Vector3(1, 0, 1)).normalized()
        await put(at_.x + out_.x * 9., at_.z + out_.z * 9., at_)
        for k in 70: await tick(1, ["move_forward"])
        check(flat(player.global_position, at_) > 1.8, "warden %d is solid" % (i + 1))
        var word: Node3D = world.get_node("TheSink/Word%d" % (i + 1))
        await put(word.global_position.x + word.global_basis.z.x * 1.4, word.global_position.z + word.global_basis.z.z * 1.4, word.global_position)
        await tick(20)
        check(player.is_on_floor() and state() == MOVE and flat(player.global_position, word.global_position) < 2.2, "its words can be read from firm ground")
    await put(565, 402, Vector3(566, 0, 409))
    await route([[566.5, 409], [572, 412], [572, 420], [570.8, 424]], "onto the pier")
    await route([[570.8, 440], [572, 450]], "below the seals to its end", .7)
    check(player.global_position.y > 35., "the pier carries the hero, %.1f" % player.global_position.y)
    await put(577, 569, Vector3(592, 0, 573))
    var low := 1e9
    for i in 240:
        look(Vector3(597, 0, 575))
        await tick(1, ["move_forward"])
        low = minf(low, player.global_position.y - maxf(world.call("HeightAt", player.global_position.x, player.global_position.z), 0.))
        if player.global_position.x > 594: break
    check(player.global_position.x > 593 and state() == MOVE, "the planks lead over the crack in the road")
    await put(637, 428, Vector3(640, 0, 420))
    await tick(40)
    check(world.get_node("TheSink/EdgeFoes").get("Awake") == 2, "Clinkers at the edge")
    return true

## The whole way down on foot, and up again where hands are needed.
func descent() -> bool:
    var places := hollow()
    var upper: Array = places.ledges[0]
    var lower: Array = places.ledges[1]
    var follow := func(points: Array, from: int, to: int, what: String):
        for i in range(from, to, 2):
            var p: Array = points[i]
            if not await walk(Vector3(p[0], 0, p[2]), 400, .9):
                check(false, "%s: stuck at %s" % [what, p])
                return
            player.call("Heal", 5)
            if absf(player.global_position.y - p[1]) > 1.6:
                check(false, "%s: off the ledge at %s" % [what, p])
                return
        check(true, what)
    var start: Array = upper[0]
    await put(start[0] - 2.4, start[2] + 2.6, Vector3(upper[2][0], 0, upper[2][2]))
    await follow.call(upper, 0, upper.size(), "down the upper ledge")
    check(player.get("Swims") == 0, "past the water with dry feet")
    # Into the cellar behind the fall.
    var c: Array = places.cellar
    var cellar := Vector3(c[0], c[1], c[2])
    var into := ((cellar - Vector3(572, 0, 478)) * Vector3(1, 0, 1)).normalized()
    player.call("Teleport", cellar + Vector3.UP * .1, 0.)
    await tick(10)
    await walk(cellar + into * 5, 300, .5)
    await walk(cellar + into * 8.4, 300, .5)
    check(absf(player.global_position.y - cellar.y) < .4 and flat(player.global_position, cellar) > 7.5, "the cellar lies open")
    check(world.get_node("TheSink/VeilCellarBody") != null, "and has walls")
    # Where the ledge breaks off, one lets go and lands on the lower one.
    var brink: Array = upper[-1]
    var landing: Array = lower[1]
    player.call("Teleport", Vector3(brink[0], brink[1] + .1, brink[2]), 0.)
    await tick(10)
    for i in 400:
        look(Vector3(landing[0], 0, landing[2]))
        await tick(1, ["move_forward"] if flat(player.global_position, Vector3(landing[0], 0, landing[2])) > .6 else [])
        if player.is_on_floor() and player.global_position.y < landing[1] + 2.: break
    keys([])
    await tick(60)
    check(absf(player.global_position.y - landing[1]) < 1.6, "the hero lands on the lower ledge, %.1f" % player.global_position.y)
    var hung := false
    for i in 1500:
        look(Vector3(brink[0], 0, brink[2]) + (Vector3(brink[0], 0, brink[2]) - Vector3(572, 0, 478)).normalized() * 3.)
        await tick(1, ["move_forward"])
        hung = hung or state() == CLIMB
        if player.global_position.y > brink[1] - .6 and player.is_on_floor() and state() == MOVE: break
    keys([])
    check(hung and player.global_position.y > brink[1] - .9, "and climbs back up on one breath, %.1f of %.1f" % [player.global_position.y, brink[1]])
    player.call("Teleport", Vector3(landing[0], landing[1] + .2, landing[2]), 0.)
    await tick(20)
    await follow.call(lower, 1, lower.size(), "down the lower ledge")
    await route([[575, 489]], "to the great seal", 1.)
    await tick(300)
    for den in ["LedgeFoes", "FloorFoes"]:
        for foe in world.get_node("TheSink/" + den).get_children():
            check(foe.global_position.y > world.call("HeightAt", foe.global_position.x, foe.global_position.z) - .3 and foe.global_position.y < -20., "%s keeps its footing at %.1v" % [den, foe.global_position])
    check(player.global_position.y < -45.5 and player.get("Swims") == 0, "at the bottom, %.1f" % player.global_position.y)
    return true

func hurl(weapon: int, target: Vector3):
    await equip(weapon)
    for i in 40:
        var d: Vector3 = target - player.get("EyePosition")
        camera.call("SetYaw", atan2(-d.x, -d.z))
        camera.call("SetPitch", atan2(d.y, Vector2(d.x, d.z).length()))
        await tick(1, ["throw_weapon"])
    await tick(80, [])
    if player.get("WeaponAway"):
        await tick(2, ["throw_weapon"])
        for i in 200:
            await tick(1, [])
            if not player.get("WeaponAway"): break
    await tick(30)

## Every warden who has been relieved lets go of his chain, as soon as the hero is back on the island.
func chains() -> bool:
    var lid: Node3D = world.get_node("TheSink/GreatSeal")
    await tick(500)
    check(lid.get("Holding") == 5, "whoever only walks around finds all five: %d" % lid.get("Holding"))
    var done := []
    var stories := ["dungeon_1_monastery", "dungeon_2_lighthouse", "dungeon_3_mill", "dungeon_4_crypt", "dungeon_5_forge"]
    for i in 5:
        done.append(stories[i])
        story = [done.duplicate(), false]
        await load_world()
        lid = world.get_node("TheSink/GreatSeal")
        var eye: Node3D = world.get_node("TheSink/Eye%d" % (i + 1))
        var fallen: Node3D = world.get_node("TheSink/Fallen%d" % (i + 1))
        check(lid.get("Holding") == 5 - i and eye.visible and not fallen.visible and lid.has_node("Chain%d" % (i + 1)), "%d: it still hangs when the hero comes out, %d" % [i + 1, lid.get("Holding")])
        await tick(430)
        check(lid.get("Holding") == 4 - i and not eye.visible and fallen.visible and not lid.has_node("Chain%d" % (i + 1)), "%d: it has fallen, %d still hold" % [i + 1, lid.get("Holding")])
        if i > 0:
            var foot: StaticBody3D = world.get_node("TheSink/ChainFoot%dBody" % (i + 1))
            check(foot.collision_layer == 0 and not world.get_node("TheSink/ChainFoot%d" % (i + 1)).visible, "%d: and its end is gone" % (i + 1))
        done.append("chain_%d" % (i + 1))
    check(not lid.get("Loose"), "the stone itself still holds: the seals do that")
    await load_world()
    lid = world.get_node("TheSink/GreatSeal")
    check(lid.get("Holding") == 0 and not world.get_node("TheSink/Eye2").visible and world.get_node("TheSink/Fallen4").visible, "they do not fall twice")
    player.call("Teleport", Vector3(572, -45.6, 478), 0.)
    await tick(150)
    check(lid.get("Place") < .01, "nobody is carried down yet")
    # Somebody goes on with a journey from before the chains: they fall one after the other.
    story = [stories.slice(0, 3), false]
    await load_world()
    await tick(760)
    check(world.get_node("TheSink/GreatSeal").get("Holding") == 2, "three at once, one after the other: %d still hold" % world.get_node("TheSink/GreatSeal").get("Holding"))
    # The last throw brings down whatever is left.
    story = [["dungeon_1_monastery", "chain_1"], true]
    await load_world()
    lid = world.get_node("TheSink/GreatSeal")
    var first: Vector3 = world.get_node("TheSink/SealRow/Seal1").global_position
    await put(572, 411.6, first)
    await tick(30)
    await hurl(SPEAR, first + Vector3.DOWN * .5)
    await tick(500)
    check(lid.get("Loose") and lid.get("Holding") == 0 and world.get_node("TheSink/Fallen5").visible, "with the seals everything falls")
    return true

## Five seals, one throw. Then the great seal carries the hero down to the door and up again.
func seals() -> bool:
    var row: Node3D = world.get_node("TheSink/SealRow")
    var lid: Node3D = world.get_node("TheSink/GreatSeal")
    var first: Vector3 = row.get_node("Seal1").global_position
    await put(572, 411.6, first)
    await shoot(first)
    check(not row.get("Broken") and row.get("Struck") == 0, "an arrow only makes one of them sing")
    await hurl(AXE, first)
    check(not row.get("Broken") and row.get("Struck") == 0, "the axe stops at the first")
    await put(569.6, 413, first)
    await hurl(SPEAR, first + Vector3.DOWN * .5)
    check(not row.get("Broken") and row.get("Struck") > 0, "a slanting throw does not reach them all: %d" % row.get("Struck"))
    # Nothing moves as long as the chains hold.
    player.call("Teleport", Vector3(572, -45.6, 478), 0.)
    await tick(150)
    check(not lid.get("Loose") and lid.get("Place") < .01, "the great seal is held")
    await put(572, 411.6, first)
    await tick(30)
    await hurl(SPEAR, first + Vector3.DOWN * .5)
    check(row.get("Broken") and row.get("Struck") == 5, "one straight throw goes through all five: %d" % row.get("Struck"))
    await tick(520)
    check(lid.get("Loose") and lid.get_child_count() < 6 and not world.get_node("TheSink/Eye3").visible, "the chains have fallen")
    # Down.
    player.call("Teleport", Vector3(572, -45.6, 484), 0.)
    await tick(100)
    check(not lid.get("Moving"), "it waits until someone stands on the eye")
    await route([[572, 478.2]], "onto the eye", .4)
    await tick(75)
    check(lid.get("Moving"), "it sinks")
    var slips := 0
    for i in 700:
        await tick(1)
        if not player.is_on_floor(): slips += 1
        if not lid.get("Moving"): break
    check(player.global_position.y < -62 and slips < 20, "down to %.1f m, %d ticks without footing" % [player.global_position.y, slips])
    await route([[572, 470.6]], "to the door", .5)
    check(player.is_on_floor(), "in front of the door")
    await route([[572, 478.2]], "back to the eye", .4)
    await tick(75)
    for i in 700:
        await tick(1)
        if not lid.get("Moving"): break
    check(absf(player.global_position.y + 45.7) < .3, "and up again, %.1f" % player.global_position.y)
    # Whoever comes back later finds it open.
    await load_world()
    check(world.get_node("TheSink/SealRow").get("Broken") and world.get_node("TheSink/GreatSeal").get("Loose") and not world.get_node("TheSink/Eye1").visible, "it stays open")
    return true

## The Sink breathes out, and a glider rides on it over the rim.
func breath() -> bool:
    var wind: Node3D = world.get_node("TheSink/Breath")
    player.call("Teleport", Vector3(572, -45.6, 474), 0.)
    var waited := 0
    while wind.get("Rising") and waited < 1500: await tick(1); waited += 1
    while not wind.get("Rising") and waited < 3000: await tick(1); waited += 1
    check(waited < 1500, "it breathes, after %.0f s" % (waited / 60.))
    await tick(3, ["jump"])
    await tick(12, [])
    await tick(2, ["jump"])
    var highest := -99.
    for i in 1100:
        # Pulling back keeps the glider slow and in the middle.
        camera.call("SetYaw", atan2(-player.get("Facing").x, -player.get("Facing").z))
        await tick(1, ["move_back"])
        highest = maxf(highest, player.global_position.y)
        if highest > 53.: break
    check(highest > 52., "the breath carries the hero to %.0f m, the rim lies at 28 to 37" % highest)
    for i in 1500:
        bank(Vector3(640, 0, 505))
        await tick(1, ["move_forward"])
        if player.is_on_floor(): break
    keys([])
    await tick(20)
    check(player.global_position.y > 20., "and out of the hole, %.1f" % player.global_position.y)
    return true

## Grass and tiles follow the camera.
func detail() -> bool:
    check(world.get("BuildTime") < 4000, "built in %.0f ms" % world.get("BuildTime"))
    var near_: int = world.get("GrassCount")
    check(near_ > 12000, "grass around the start: %d" % near_)
    # Lists that are sorted anew must not be blended, or trees flash up in the wrong places on fast screens.
    for list in world.find_children("*", "MultiMeshInstance3D", true, false):
        if list.is_physics_interpolated(): check(false, "%s is blended between physics steps" % list.get_path())
    for spot in [[720, 720], [330, 330], [900, 300], [960, 800]]:
        await put(spot[0], spot[1])
        for i in 60: await process_frame
        var shown: PackedInt32Array = world.get("TilesShown")
        check(shown[0] >= 9 and shown[0] <= 30, "fine tiles near %s: %s" % [spot, shown])
        check(world.get("GrassCount") > 1500, "grass at %s: %d" % [spot, world.get("GrassCount")])
    return true

# ---- menus --------------------------------------------------------------------------------------
func open(scene: String):
    leave()
    var node: Node = load(scene).instantiate()
    root.add_child(node)
    current_scene = node
    await tick(5)

func arrive(scene: String, limit := 400) -> bool:
    for i in limit:
        await tick(1)
        if current_scene and current_scene.scene_file_path == scene: return true
    return false

func menu() -> bool:
    # After a visit to the island one can go on there: that card comes first then.
    for choice in [["Journey", 0, "res://scenes/World.tscn"], ["World", 2, "res://scenes/World.tscn"], ["TestArea", 3, "res://scenes/TestRoom.tscn"], ["Arena", 4, "res://scenes/Arena.tscn"]]:
        await open("res://scenes/MainMenu.tscn")
        check(root.gui_get_focus_owner() != null and root.gui_get_focus_owner().name == ("Journey" if choice[1] == 0 else "GoOn"), "the journey is chosen first")
        for i in choice[1]: await press("ui_down")
        check(root.gui_get_focus_owner().name == choice[0], "down leads to %s" % choice[0])
        await press("ui_accept")
        check(await arrive(choice[2]), "%s opens" % choice[2])
        await tick(20)
        bind()
        check(player != null and player.is_on_floor(), "with the hero in it")
    return true

func pause() -> bool:
    await open("res://scenes/World.tscn")
    world = current_scene
    bind()
    await tick(20)
    var card := get_first_node_in_group("overlay")
    card.call("Announce", "One", "two", true)
    await tick(4)
    check(card.get("Announcing"), "a title card is shown")
    await press("debug_help")
    check(not card.get("Announcing"), "not beside the list of the keys")
    await tick(400)
    await press("debug_help")
    check(card.get("Announcing"), "but when that is closed")
    await press("pause")
    check(paused, "Esc stops the game")
    check(not card.get("Announcing"), "and hides the card")
    var at_ := player.global_position
    await tick(20, ["move_forward"])
    keys([])
    check(player.global_position.distance_to(at_) < .01, "the hero stands still")
    await press("pause")
    check(not paused, "Esc again goes on")
    check(card.get("Announcing"), "and the card is back")
    await tick(20, ["move_forward"])
    keys([])
    check(player.global_position.distance_to(at_) > .5, "and walks")
    await press("pause")
    for i in 2: await press("ui_down")
    await press("ui_accept")
    check(await arrive("res://scenes/MainMenu.tscn"), "back to the main menu")
    check(not paused, "which is not paused")
    player = null
    return true
