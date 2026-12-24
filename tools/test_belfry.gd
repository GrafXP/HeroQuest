# Plays the Hourless Belfry with real inputs. After dotnet build:
#   godot --headless --path . --fixed-fps 60 --script tools/test_belfry.gd -- --only=ropewalk
# Scenarios are independent, so run several processes side by side. Without --only all run in turn.
# Every room is a leg that starts at its entrance and is played on foot; "journey" joins all legs.
extends SceneTree

const BELFRY = "res://scenes/HourlessBelfry.tscn"
const SCENARIOS = ["hours", "ropewalk", "loft", "casting", "tocsin", "climb", "windlass", "throat", "cell", "vesper", "vesper_wings", "dovecote", "seals", "descent", "choir",
    "reliquary", "verger", "verger_tricks", "peal", "curfew_hands", "curfew_ears", "curfew_rage", "curfew", "locks", "throat_locks", "reveal", "again", "defeat", "travel", "journey"]
enum {SWORD, GREAT, SPEAR, AXE, BOW}
enum {DUSK, DAWN, NOON, MIDNIGHT}
enum {MOVE, AIR, LAND, ROLL, ATTACK, CHARGE, SPIN, PLUNGE, BLOCK, HIT, VIEWER, CLIMB, CLIMBJUMP, MANTLE, GLIDE, DEAD, AIM}

var player: CharacterBody3D
var camera: Node3D
var tower: Node3D
var held := []
var scenario := ""
var checks := 0
var failures := 0
var immortal := false
var talk := false
var wounds := 0      # hits taken while immortal

func _initialize():
    run.call_deferred()

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="):
            only = Array(arg.trim_prefix("--only=").split(","))
        talk = talk or arg == "--talk"
    for name in SCENARIOS:
        if only.is_empty() or only.has(name):
            scenario = name
            await load_tower()
            # A script error aborts a scenario without failing any check.
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
    print("Belfry %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene:
        current_scene.free()
    if root.has_node("Audio"):
        root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

# ---- driving --------------------------------------------------------------------------------
func load_tower(known := []):
    keys([])
    immortal = false
    if current_scene:
        if current_scene.has_method("Forget"):
            current_scene.call("Forget")
        current_scene.free()
        root.get_node("GameInput").call("Settle")
    tower = load(BELFRY).instantiate()
    root.add_child(tower)
    current_scene = tower
    tower.call("Forget")
    bind()
    await tick(10)
    for hour in known:
        tower.call("TongueTaken", hour)

func bind():
    player = get_first_node_in_group("player")
    camera = player.get_node("CameraRig")

func check(ok: bool, message: String) -> bool:
    checks += 1
    if not is_instance_valid(player):
        # Between two scenes nobody stands anywhere.
        if not ok: failures += 1
        if talk or not ok: print("  %s %s / %s" % ["ok    " if ok else "FAILED", scenario, message])
        return ok
    if not ok:
        failures += 1
        print("  FAILED %s / %s at %.1v, state %d, hearts %d, hour %d" % [scenario, message, player.global_position, player.get("Current"), player.get("Hearts"), tower.get("Now") if is_instance_valid(tower) and tower.has_method("Forget") else -1])
    elif talk:
        print("  ok     %s / %s at %.1v" % [scenario, message, player.global_position])
    return ok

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
        if immortal and is_instance_valid(player) and player.get("Hearts") > 0:
            wounds += player.get("MaxHearts") - player.get("Hearts")
            player.call("Heal", 9)
        await physics_frame

func put(at_: Vector3, toward: Vector3):
    keys([])
    player.call("Teleport", at_, yaw(toward - at_))
    look(toward)
    await tick(8)

func yaw(d: Vector3) -> float:
    return atan2(-d.x, -d.z)

func look(at_: Vector3):
    camera.call("SetYaw", yaw(at_ - player.global_position))

func flat(a: Vector3, b: Vector3) -> float:
    return Vector2(a.x - b.x, a.z - b.z).length()

func state() -> int:
    return player.get("Current")

func at(path: String) -> Node:
    return tower.get_node(path)

func walk(to: Vector3, limit := 400, near := .5, extra := []) -> bool:
    for i in limit:
        if flat(player.global_position, to) < near:
            keys([])
            return true
        look(to)
        await tick(1, ["move_forward"] + extra)
    keys([])
    return false

## Walk to a place, but around some circles: [middle, radius].
func skirt(to: Vector3, circles: Array, limit := 1200) -> bool:
    for i in limit:
        if flat(player.global_position, to) < .6: break
        var way := (to - player.global_position).slide(Vector3.UP).normalized()
        for circle in circles:
            var off: Vector3 = (player.global_position - circle[0]).slide(Vector3.UP)
            if off.length() > circle[1] + 1.: continue
            var out := off.normalized()
            if way.dot(out) < 0:
                way -= out * way.dot(out)
                way = way.normalized() if way.length() > .1 else out.cross(Vector3.UP)
            if off.length() < circle[1]: way = (way + out).normalized()
        look(player.global_position + way * 5)
        await tick(1, ["move_forward"])
    keys([])
    return flat(player.global_position, to) < .7

## Walk from point to point. Reports the point it could not reach.
func route(points: Array, what: String, near := .45) -> bool:
    for point in points:
        if not await walk(point, 700, near):
            return check(false, "%s: stuck on the way to %.1v" % [what, point])
    return check(true, what)

func equip(weapon: int):
    if player.get("_weapon") != weapon or not player.get("Drawn"):
        await tick(2, ["weapon_%d" % (weapon + 1)])
        await tick(44, [])

## One blow at a point, facing it.
func swing(target: Vector3):
    look(target)
    await tick(4, ["move_forward"])
    await tick(2, ["move_forward", "attack"])
    keys([])
    await settle()

func settle():
    await wait_until(func(): return state() == MOVE and player.get("HorizontalSpeed") < .3, 160)

func wait_until(test: Callable, limit := 600, actions := []) -> bool:
    for i in limit:
        if test.call():
            return true
        await tick(1, actions)
    return false

## Turn the view so that its axis goes through a point.
func aim(target: Vector3, drop := 0.0):
    var eye: Vector3 = player.get("EyePosition")
    var d := target - eye
    camera.call("SetYaw", yaw(d))
    camera.call("SetPitch", atan2(d.y + drop, Vector2(d.x, d.z).length()))

## Draw the bow fully and loose at a point, or at whatever the callable returns, with allowance for the drop.
func shoot(target) -> void:
    if player.get("Arrows") < 1: await restock()
    await equip(BOW)
    keys(["block"])
    for i in 200:
        var to: Vector3 = target.call() if target is Callable else target
        var distance := to.distance_to(player.get("EyePosition"))
        aim(to, 4.5 * pow(distance / 54.0, 2))
        await tick(1, ["block", "attack"] if i > 14 else ["block"])
        if player.get("DrawAmount") >= 1.0 and i > 60:
            break
        if state() != AIM and i > 20:
            break
    await tick(2, ["block"])
    await tick(50, [])

## An empty quiver: to the nearest barrel of arrows on this floor.
func restock():
    var racks := get_nodes_in_group("arrow_racks").filter(func(n): return absf(n.global_position.y - player.global_position.y) < 1.5)
    if racks.is_empty(): return
    racks.sort_custom(func(a, b): return flat(a.global_position, player.global_position) < flat(b.global_position, player.global_position))
    await walk(racks[0].global_position, 500, 1.4, ["sprint"])
    await tick(20)
    check(player.get("Arrows") > 0, "arrows from the barrel")

## Wind up, aim, let go. The weapon stays out until recalled.
func hurl(weapon: int, target: Vector3) -> void:
    await equip(weapon)
    for i in 40:
        aim(target)
        await tick(1, ["throw_weapon"])
    await tick(10, [])
    # Until it sticks, or has bounced back into the hand.
    await wait_until(func(): return not player.get("WeaponAway") or get_first_node_in_group("thrown").get("Stuck"), 150)
    await tick(12, [])

func recall():
    if player.get("WeaponAway"):
        await tick(2, ["throw_weapon"])
        await wait_until(func(): return not player.get("WeaponAway"), 200)
        await tick(12, [])

func ring(path: String, hour: int) -> bool:
    var bell := at(path)
    for attempt in 3:
        await shoot(bell.global_position + (Vector3.UP * 1.6 if bell.get("Chain") <= 0 else Vector3.DOWN * .55 * bell.get("Size")))
        if await wait_until(func(): return tower.get("Now") == hour, 40):
            return true
    return false

## Jump off, open the glider, ride the air of a vent and land on the far side.
func sail(vent: Node3D, to: Vector3, rise := 2.2, limit := 1300) -> bool:
    var opened := false
    var up := false
    var start := player.global_position
    for i in limit:
        var here := player.global_position
        var over := flat(here, vent.global_position)
        up = up or (opened and over < 3.4 and here.y > to.y + rise)
        var goal := to if up else vent.global_position
        var way := (goal - here).slide(Vector3.UP).normalized()
        # Pulling straight back only brakes the glider: bank around instead.
        if state() == GLIDE and way.dot(player.get("Facing")) < -.5:
            way = player.get("Facing").cross(Vector3.UP)
        camera.call("SetYaw", yaw(way))
        var press := ["move_forward"]
        if player.is_on_floor() and not opened:
            if flat(here, start) > .8 or not ground_ahead(way):
                press.append("jump")
        elif state() == GLIDE and up and flat(here, to) < 1.3 and here.y > to.y:
            press = ["jump"]
        elif state() == AIR and player.velocity.y < 1.0 and i % 4 == 0 and (not opened or flat(here, to) > 2.2):
            press.append("jump")   # a fresh press: one that is still held from the leap opens nothing
        elif player.is_on_floor() and opened and over < 3:
            opened = false   # came down on the vent itself: jump and open the glider again
        opened = opened or state() == GLIDE
        await tick(1, press)
        if opened and player.is_on_floor() and absf(here.y - to.y) < .4 and flat(here, to) < 4.5:
            keys([])
            await tick(6)
            return true
        if player.global_position.y < minf(start.y, to.y) - 14 or (opened and player.is_on_floor() and flat(here, start) < 2 and i > 200):
            break
    keys([])
    return false

func ground_ahead(way: Vector3) -> bool:
    var from := player.global_position + way * .9 + Vector3.UP * .5
    return not player.get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(from, from + Vector3.DOWN * 1.6, 1)).is_empty()

func foes() -> Array:
    return get_nodes_in_group("enemies").filter(is_near)

func is_near(foe: Node3D) -> bool:
    var d := foe.global_position - player.global_position
    return foe.get("Health") != null and foe.get("Health") > 0 and d.length() < 20 and absf(d.y) < 4 and not foe.is_in_group("boss")

## Fight whatever is near with the sword.
func brawl(limit: int) -> bool:
    await equip(SWORD)
    for i in limit:
        var near := foes()
        if near.is_empty():
            return true
        near.sort_custom(func(a, b): return flat(a.global_position, player.global_position) < flat(b.global_position, player.global_position))
        var foe: Node3D = near[0]
        look(foe.global_position)
        if flat(foe.global_position, player.global_position) > 1.9:
            await tick(1, ["move_forward"])
        else:
            await tick(2, ["move_forward", "attack"])
            await tick(10, [])
    return false

## Shoot a Whistler off its perch.
func snipe(path: String) -> bool:
    var foe := tower.get_node_or_null(path)
    for i in 6:
        if not is_instance_valid(foe) or foe.get("Health") <= 0:
            return true
        await shoot(func(): return foe.get("LockPoint") + Vector3.UP * .25 if is_instance_valid(foe) else player.global_position + Vector3.FORWARD * 9)
    return not is_instance_valid(foe) or foe.get("Health") <= 0

# ---- hours and lift -------------------------------------------------------------------------
func hours():
    await put(Vector3(0, .4, 0), Vector3(0, 0, -5))
    var lift := at("Shaft/Lift")
    check(tower.get("Now") == DUSK and absf(lift.get("Height") - .3) < .01, "the tower starts at dusk")
    await shoot(at("Shaft/GreatDawn").global_position + Vector3.DOWN * 1.6)
    await tick(60)
    check(tower.get("Now") == DUSK, "a bell without a tongue does not count")
    tower.call("TongueTaken", DAWN)
    check(await ring("Shaft/GreatDawn", DAWN), "the great dawn bell answers an arrow")
    await tick(220)
    check(absf(player.global_position.y - 9) < .15 and player.is_on_floor(), "the lift carries the hero to the first gallery")
    check(await walk(Vector3(12, 9, 0)), "over the bridge to the east gallery")
    tower.call("TongueTaken", NOON)
    await put(Vector3(0, 9.1, 0), Vector3(0, 9, -5))
    check(await ring("Shaft/GreatNoon", NOON), "noon")
    await tick(260)
    check(absf(player.global_position.y - 18) < .15 and player.is_on_floor(), "and to the second")
    check(await walk(Vector3(10, 18, -13)), "over the high bridge")
    check(await ring("Shaft/GreatDusk", DUSK), "dusk from above")
    await tick(420)
    check(absf(lift.get("Height") - .3) < .05, "the lift goes home")
    return true

# ---- west -----------------------------------------------------------------------------------
func leg_porch() -> bool:
    if not await route([Vector3(0, 4, 46), Vector3(0, 0, 36.5), Vector3(0, 0, 27)], "down into the narthex"): return false
    await tick(80)
    if not check(await brawl(2400), "narthex cleared"): return false
    await tick(120)
    return await route([Vector3(0, 0, 18), Vector3(0, 0, 11)], "into the shaft")

func leg_ropewalk() -> bool:
    if not await route([Vector3(-19, 0, 0), Vector3(-22, 0, 0)], "into the ropewalk"): return false
    check(await snipe("WestWing/RopeWhistler"), "the Whistler over the pit is shot down")
    var bridge := at("WestWing/Drawbridge")
    var near := at("WestWing/TieNear")
    await walk(Vector3(-21.7, 0, 5.4), 300, .25)
    await equip(SWORD)
    await swing(near.global_position)
    check(not near.get("Cut"), "a sword does not part the rope")
    await equip(AXE)
    await walk(Vector3(-21.7, 0, 5.4), 300, .2)
    await swing(near.global_position)
    check(near.get("Cut") and not bridge.get("IsDown"), "an axe does, one rope still holds the bridge")
    await walk(Vector3(-21.4, 0, -3), 300, .4)
    await walk(Vector3(-24.2, 0, -5), 300, .25)
    await hurl(AXE, at("WestWing/TieFar").global_position + Vector3.UP * .8)
    await recall()
    if not check(at("WestWing/TieFar").get("Cut") and bridge.get("IsDown"), "the thrown axe cuts the far rope and the bridge falls"): return false
    await tick(130)
    return await route([Vector3(-24, 0, 0), Vector3(-40.6, 0, 0)], "over the bridge into the casting floor")

func ropewalk():
    immortal = true
    await put(Vector3(-13, 0, 0), Vector3(-20, 0, 0))
    await leg_ropewalk()
    return true

func leg_loft() -> bool:
    await walk(Vector3(-22.4, 0, -6.4), 400, .25)
    if tower.get("Now") == NOON:
        check(await ring("WestWing/RopeDusk", DUSK), "dusk lowers the loft stone")
        await tick(120)
        await walk(Vector3(-22.4, 0, -6.4), 300, .25)
    if not check(await ring("WestWing/RopeNoon", NOON), "the noon bell over the pit, by bow"): return false
    await tick(160)
    check(absf(player.global_position.y - 7) < .2, "the stone lifts the hero to the loft")
    await walk(Vector3(-18.9, 7, -6.6), 300, .8)
    await tick(10)
    return check(GameDone("belfry_seal_west"), "west sun seal")

## How many seals the tower counts; ids live in C#.
func GameDone(id: String) -> bool:
    return tower.get("Seals") >= (1 if id.ends_with("west") else 1)

func loft():
    immortal = true
    tower.call("TongueTaken", DAWN)
    tower.call("TongueTaken", NOON)
    await put(Vector3(-19, 0, 0), Vector3(-25, 0, 0))
    await snipe("WestWing/RopeWhistler")
    await leg_loft()
    return true

func leg_casting() -> bool:
    check(await snipe("WestWing/CastWhistler"), "the Whistler on the far ledge is shot down")
    var gong := at("WestWing/Gong")
    var ferry := at("WestWing/Ferry")
    var hoist := at("WestWing/Hoist")
    await walk(Vector3(-42.2, 0, 4.7), 300, .25)
    await equip(SPEAR)
    await swing(gong.global_position)
    check(not gong.get("Sounded") and ferry.get("Idle"), "the gong ignores a light weapon")
    await equip(GREAT)
    await swing(gong.global_position)
    if not check(gong.get("Sounded") and not ferry.get("Idle"), "the greatsword starts the machines"): return false
    # Behind the cracked wall
    if not tower.get_node_or_null("WestWing/BreathVessel") == null:
        for i in 3:
            await walk(Vector3(-41, 0, -6.6), 400, .25)
            await swing(Vector3(-41, 0, -9))
        await tick(20)
        check(tower.get_node_or_null("WestWing/CrackedWall") == null, "the wall comes down")
        var breath: float = player.get("MaxStamina")
        await tick(2, ["crouch"])
        await tick(20, [])
        await walk(Vector3(-41, 0, -13), 700, .6)
        await tick(10)
        check(player.get("MaxStamina") == breath + 20, "breath vessel in the cell")
        await walk(Vector3(-41, 0, -7), 800, .4)
        await tick(2, ["crouch"])
        await tick(20, [])
    for attempt in 4:
        await walk(Vector3(-44.4, 0, 0), 400, .25)
        await wait_until(func(): return ferry.global_position.x > -46.75, 900)
        await tick(4)
        await wait_until(func(): return ferry.global_position.x < -46.75 or true, 1)
        await walk(Vector3(ferry.global_position.x - .3, 0, 0), 60, .3)
        await wait_until(func(): return ferry.global_position.x < -51.3, 900)
        # Past the first bob while it is far out, wait between the two, then past the second.
        await walk(Vector3(-53.3, 0, 0), 60, .15)
        await wait_until(func(): return absf(at("WestWing/BobB").get("Angle")) > .75, 300)
        await walk(Vector3(-55, 0, 0), 60, .2)
        await wait_until(func(): return absf(at("WestWing/BobA").get("Angle")) > .75, 300)
        await walk(Vector3(-56.75, 0, 0), 60, .15)
        await wait_until(func(): return hoist.global_position.y > -.21 and hoist.global_position.y < -.19 or hoist.global_position.y < -.15, 900)
        await walk(Vector3(-58.7, 0, 0), 60, .3)
        await wait_until(func(): return hoist.global_position.y > 3.75, 900)
        await walk(Vector3(-63, 4, 0), 200, .4)
        if player.global_position.y > 3.8 and player.global_position.x < -62:
            return check(true, "over the casting floor to the far ledge")
        await tick(60)
    return check(false, "over the casting floor to the far ledge")

func casting():
    immortal = true
    await put(Vector3(-40.6, 0, 0), Vector3(-50, 0, 0))
    await leg_casting()
    return true

# ---- Tocsin ---------------------------------------------------------------------------------
## Walk up to a boss and strike whenever he is close enough. Returns when he is down or time is up.
func ring_the_crab(limit: int) -> int:
    var boss: Node3D = at("WestWing/Foundry").get("Boss")
    await equip(GREAT)
    var spent := 0
    while boss.get("Health") > 0 and spent < limit:
        var mode: int = boss.get("Current")
        var d := flat(player.global_position, boss.global_position)
        look(boss.global_position)
        if mode == 6:   # spinning: keep away
            await tick(1, ["move_back", "sprint"] if d < 6 else ["move_right"])
            spent += 1
        elif d > 2.9:
            await tick(1, ["move_forward"])
            spent += 1
        else:
            await tick(2, ["attack"])
            await tick(18, [])
            spent += 20
    return spent

func leg_tocsin() -> bool:
    if not await route([Vector3(-64.5, 4, -6), Vector3(-64.5, 4, -16)], "through the gate into the foundry"): return false
    var room := at("WestWing/Foundry")
    var boss: Node3D = room.get("Boss")
    if not check(boss.get("Current") != 0 and not at("WestWing/FoundryIn").get("IsOpen"), "Tocsin wakes and the gate shuts"): return false
    var full: int = boss.get("Health")
    await wait_until(func(): return boss.get("Current") == 2, 400)
    wounds = 0
    var spent := await ring_the_crab(9000)
    print("  Tocsin: %.0f s, %d hits taken, hero %.1v, he is %d at %.1v" % [spent / 60.0, wounds, player.global_position, boss.get("Current"), boss.global_position])
    check(boss.get("Health") <= 0, "Tocsin falls, %d of %d left after %.0f s" % [boss.get("Health"), full, spent / 60.0])
    if boss.get("Health") > 0: return false
    await brawl(600)
    await wait_until(func(): return room.get("Beaten"), 500)
    await tick(110)
    if not check(at("WestWing/FoundryOut").get("IsOpen") and at("WestWing/FoundryIn").get("IsOpen"), "both gates open"): return false
    if not await route([Vector3(-64.5, 4, -18), Vector3(-54, 4, -24), Vector3(-47, 4, -24)], "into the shrine of dawn"): return false
    await walk(Vector3(-44.6, 4, -24), 120, 1.4)
    await tick(60)
    return check(tower.call("Knows", DAWN), "the tongue of dawn")

func tocsin():
    immortal = true
    await put(Vector3(-64.5, 4, 4), Vector3(-64.5, 4, 0))
    var boss: Node3D = at("WestWing/Foundry").get("Boss")
    await leg_tocsin()
    return true

func leg_climb() -> bool:
    if not await route([Vector3(-44.6, 4, -21.6), Vector3(-41.4, 4, -23.4), Vector3(-39, 4, -24), Vector3(-34, 4, -24)], "to the foot of the rock"): return false
    look(player.global_position + Vector3.RIGHT)
    await tick(760, ["move_forward"])
    keys([])
    if not check(player.global_position.y > 8.9, "up the rock"): return false
    if not await route([Vector3(-29.6, 9, -21.5), Vector3(-24, 9, -21.5), Vector3(-18, 9, -21)], "into the clerestory"): return false
    check(await brawl(1500), "the Clinkers there")
    return await route([Vector3(-10, 9, -20), Vector3(-10, 9, -13)], "out onto the first gallery")

func climb():
    immortal = true
    tower.call("TongueTaken", DAWN)
    await put(Vector3(-46, 4, -21), Vector3(-40, 4, -21))
    await leg_climb()
    return true

# ---- east -----------------------------------------------------------------------------------
func leg_lift() -> bool:
    await walk(Vector3(-4, 9, -13), 400, .5)
    await walk(Vector3(0, 9, -9), 300, .5)
    if tower.get("Now") != DAWN:
        check(await ring("Shaft/GreatDawn", DAWN), "the great dawn bell calls the lift")
    await wait_until(func(): return absf(at("Shaft/Lift").get("Height") - 9) < .05, 600)
    return await route([Vector3(0, 9, -1), Vector3(5, 9, 0), Vector3(13, 9, 0), Vector3(18.4, 9, 0)], "over the lift into the windlass loft")

func leg_windlass() -> bool:
    var puzzle := at("EastWing/WindLattice")
    # The four sails that stand wrong, each with a free place to strike from.
    for plan in [[0, Vector3(1, 0, 0)], [3, Vector3(0, 0, 1)], [2, Vector3(-1, 0, 0)], [4, Vector3(-1, 0, 0)]]:
        var vane: Vector3 = puzzle.call("Vane", plan[0]).global_position
        check(not puzzle.get("Solved"), "solved too early")
        var lean: int = puzzle.call("Vane", plan[0]).get("Lean")
        for attempt in 3:
            await equip(SWORD)
            await walk(vane + plan[1] * 1.6 + Vector3(0, 0, .0), 500, .25)
            await swing(vane)
            if puzzle.call("Vane", plan[0]).get("Lean") != lean:
                break
    await tick(320)
    if not check(puzzle.get("Solved") and at("EastWing/LatticeGate").get("IsOpen"), "four blows solve the lattice, %d turning" % puzzle.get("Turning")): return false
    return await route([Vector3(31, 9, 3), Vector3(33.6, 9, 0), Vector3(39, 9, 0)], "through the gate to the throat")

func windlass():
    immortal = true
    tower.call("TongueTaken", DAWN)
    await put(Vector3(18, 9, 0), Vector3(30, 9, 0))
    await leg_windlass()
    return true

func leg_throat() -> bool:
    await snipe("EastWing/ThroatWhistler")
    await walk(Vector3(39.6, 9, 11.6), 400, .3)
    if tower.get("Now") != DUSK:
        await equip(SWORD)
        await swing(at("EastWing/StartDusk").global_position)
        if tower.get("Now") != DUSK: await ring("EastWing/StartDusk", DUSK)
    check(tower.get("Now") == DUSK, "dusk at the edge of the throat")
    await walk(Vector3(40.6, 9, 9), 300, .3)
    if not check(await sail(at("EastWing/VentDusk"), Vector3(54, 12, 9), 1.2), "on the breath of dusk to the low island"): return false
    await walk(Vector3(52.4, 12, 8.4), 200, .3)
    if not check(await ring("EastWing/FarDawn", DAWN), "the dawn bell across the chasm"): return false
    await walk(Vector3(54, 12, 7.6), 200, .3)
    await tick(30)
    if not check(await sail(at("EastWing/VentDawn"), Vector3(54, 15, -8), 1.2), "on the breath of dawn to the high island"): return false
    var chord := at("EastWing/Chord")
    await walk(Vector3(53, 15, -8), 200, .2)
    for attempt in 4:
        await hurl(SPEAR, chord.global_position)
        await recall()
        if tower.get("Now") == DUSK: break
    if not check(tower.get("Now") == DUSK and chord.get("Chords") > 0, "one spear through three bells"): return false
    await walk(Vector3(52.4, 15, -8), 200, .2)
    if not check(await sail(at("EastWing/VentLast"), Vector3(39.5, 18, -10), 1.4), "on the last breath to the top"): return false
    return true

func throat():
    immortal = true
    tower.call("TongueTaken", DAWN)
    await put(Vector3(39, 9, 0), Vector3(50, 9, 0))
    tower.call("Ring", DAWN)
    await leg_throat()
    return true

func leg_cell() -> bool:
    # From the low island.
    if not check(await ring("EastWing/FarNoon", NOON), "the noon bell from the island"): return false
    await tick(120)
    check(at("EastWing/NoonGrille").get("IsOpen"), "noon opens the grille")
    # Glide out and drop onto the balcony.
    var target := Vector3(60, 3, 0)
    await walk(Vector3(55.8, 12, 7.2), 200, .3)
    for i in 500:
        look(target)
        var here := player.global_position
        var press := ["move_forward"] if flat(here, target) > .7 else []
        if player.is_on_floor() and here.y > 11 and not ground_ahead((target - here).slide(Vector3.UP).normalized()): press.append("jump")
        await tick(1, press)
        if player.is_on_floor() and here.y < 4: break
    if not check(absf(player.global_position.y - 3) < .2, "down to the balcony"): return false
    var seals: int = tower.get("Seals")
    await route([Vector3(61.4, 3, 1), Vector3(67.4, 3, 1)], "through the open grille")
    await tick(20)
    check(tower.get("Seals") == seals + 1, "east sun seal")
    if not await route([Vector3(65.5, 3, 1), Vector3(61, 3, .6), Vector3(59, 3, -1.6)], "back to the balcony"): return false
    var cage := at("EastWing/CagedDawn")
    # A blow at the bars does nothing. Past the bars into the wall, step in line, call it home.
    await hurl(AXE, cage.global_position + Vector3.UP * 1.5)
    await recall()
    check(tower.get("Now") == NOON, "the cage turns a throw, and the axe bounces off")
    for attempt in 3:
        await walk(Vector3(58.9, 3, -.6), 200, .2)
        await hurl(AXE, Vector3(63, 4.4, 3.7))
        await walk(Vector3(58.6, 3, 3.6), 200, .2)
        await recall()
        if tower.get("Now") == DAWN: break
    if not check(tower.get("Now") == DAWN, "called home through the cage it rings"): return false
    await walk(Vector3(58.8, 3, .5), 200, .25)
    return check(await sail(at("EastWing/VentDawn"), Vector3(54, 15, -8), 1.2), "and dawn carries the hero back up")

func cell():
    immortal = true
    tower.call("TongueTaken", DAWN)
    tower.call("TongueTaken", NOON)
    await put(Vector3(54, 12, 9), Vector3(60, 12, 0))
    await leg_cell()
    return true

# ---- Vesper ---------------------------------------------------------------------------------
## The whole fight: arrows while she flies in the open, the shield against her orbs, blades when she lies.
func hunt_the_bat(limit: int) -> int:
    var boss: Node3D = at("Roost/Lair").get("Boss")
    var spent := 0
    while boss.get("Health") > 0 and spent < limit:
        var mode: int = boss.get("Current")
        var d := flat(player.global_position, boss.global_position)
        if mode == 8 or mode == 9:      # down
            await equip(GREAT)
            look(boss.global_position)
            if flat(player.global_position, boss.global_position) > 2.3:
                await tick(1, ["move_forward", "sprint"])
                spent += 1
            else:
                await tick(2, ["attack"])
                await tick(14, [])
                spent += 16
        elif boss.get("Wrapped") or mode == 6:
            await equip(SWORD)
            look(boss.global_position)
            await tick(1, ["block"])
            spent += 1
        else:
            var before := Engine.get_physics_frames()
            await equip(BOW)
            aim(boss.get("LockPoint"), .5)
            await tick(1, ["block", "attack"] if player.get("DrawAmount") < 1 else ["block"])
            spent += Engine.get_physics_frames() - before
    return spent

func leg_vesper() -> bool:
    if not await route([Vector3(39.5, 18, -12), Vector3(39.5, 18, -21)], "into the roost"): return false
    var room := at("Roost/Lair")
    var boss: Node3D = room.get("Boss")
    if not check(boss.get("Current") != 0 and not at("Roost/RoostIn").get("IsOpen"), "Vesper wakes and the gate shuts"): return false
    var full: int = boss.get("Health")
    await wait_until(func(): return boss.get("Current") == 2, 400)
    wounds = 0
    var spent := await hunt_the_bat(12000)
    print("  Vesper: %.0f s, %d hits taken" % [spent / 60.0, wounds])
    if not check(boss.get("Health") <= 0, "Vesper falls, %d of %d left after %.0f s" % [boss.get("Health"), full, spent / 60.0]): return false
    await wait_until(func(): return room.get("Beaten"), 500)
    await tick(110)
    if not check(at("Roost/RoostOut").get("IsOpen"), "the way on opens"): return false
    if not await route([Vector3(28, 18, -30.5), Vector3(22, 18, -30.5)], "into the shrine of noon"): return false
    await walk(Vector3(17, 18, -30.5), 160, 1.4)
    await tick(60)
    check(tower.call("Knows", NOON), "the tongue of noon")
    return await route([Vector3(17, 18, -28), Vector3(11, 18, -28.4), Vector3(10, 18, -25), Vector3(10, 18, -13)], "through the cloudwalk to the second gallery")

func vesper():
    immortal = true
    tower.call("TongueTaken", DAWN)
    await put(Vector3(39.5, 18, -9), Vector3(39.5, 18, -12))
    await leg_vesper()
    return true

## Behind her wings: a plunge from a vent, then a weapon called home through her back.
func vesper_wings():
    immortal = true
    await put(Vector3(39.5, 18, -9), Vector3(39.5, 18, -12))
    await route([Vector3(39.5, 18, -21)], "into the roost")
    var boss: Node3D = at("Roost/Lair").get("Boss")
    await wait_until(func(): return boss.get("Current") == 2, 400)
    boss.set("Health", 13)
    var glanced := false
    for i in 3:
        await shoot(func(): return boss.get("LockPoint"))
        glanced = glanced or boss.get("Wrapped") and boss.get("Health") == 13
    # Wait for a howl, then ride the nearest vent and fall on her.
    var fell := false
    for attempt in 6:
        await equip(GREAT)
        if not await wait_until(func(): return boss.get("Current") == 7, 1500):
            print("    no howl: she is %d at %.1v, health %d" % [boss.get("Current"), boss.global_position, boss.get("Health")])
            break
        await tick(40)
        var vents := get_nodes_in_group("arena_vents").filter(func(v): return v.get("Blowing"))
        if talk: print("    howl, %d vents, she is %d at %.1v" % [vents.size(), boss.get("Current"), boss.global_position])
        if vents.is_empty(): continue
        vents.sort_custom(func(a, b): return flat(a.global_position, player.global_position) < flat(b.global_position, player.global_position))
        var vent: Node3D = vents[0]
        await walk(vent.global_position, 300, .6, ["sprint"])
        await tick(14, ["jump"])
        await tick(3, [])
        await tick(2, ["jump"])
        await tick(1, ["lock_on"])
        for i in 420:
            var high: bool = player.global_position.y > boss.global_position.y + 2.4
            var goal := boss.global_position if high else vent.global_position
            var way := (goal - player.global_position).slide(Vector3.UP).normalized()
            if high and flat(player.global_position, boss.global_position) < 1.3:
                await tick(3, ["attack"])
                break
            if not high and flat(player.global_position, vent.global_position) < 2.2:
                camera.call("SetYaw", yaw(player.get("Facing")))   # brake, and let the vent gather
                await tick(1, ["move_back"])
                continue
            if state() == GLIDE and way.dot(player.get("Facing")) < -.5: way = player.get("Facing").cross(Vector3.UP)
            camera.call("SetYaw", yaw(way))
            await tick(1, ["move_forward"])
            if player.is_on_floor() and i > 60: break
        if talk: print("    plunge from %.1v at %.1v, she is %d" % [player.global_position, boss.global_position, boss.get("Current")])
        await tick(50, [])
        if talk: print("    she is %d, health %d" % [boss.get("Current"), boss.get("Health")])
        if [8, 9, 11].has(boss.get("Current")):
            fell = true
            break
    check(fell and boss.get("Health") < 13, "a plunge from the vent brings her down, %d left" % boss.get("Health"))
    return true

# ---- back into older rooms -------------------------------------------------------------------
func leg_dovecote() -> bool:
    # From the lift at noon, straight across the shaft.
    var hearts: int = player.get("MaxHearts")
    await walk(Vector3(0, 18, 0), 300, .3)
    var opened := false
    for i in 500:
        look(Vector3(-19.4, 15, 0))
        var press := ["move_forward"]
        if player.is_on_floor() and not opened and not ground_ahead(Vector3.LEFT): press.append("jump")
        elif state() == AIR and not opened and player.velocity.y < 1:
            press.append("jump")
            opened = true
        await tick(1, press)
        if opened and player.is_on_floor(): break
    await walk(Vector3(-20.4, 15, 0), 200, .6)
    await tick(10)
    return check(player.get("MaxHearts") == hearts + 1, "a glide from the lift at noon finds the dovecote")

func dovecote():
    immortal = true
    tower.call("TongueTaken", NOON)
    tower.call("Ring", NOON)
    await tick(260)
    await put(Vector3(0, 18.1, -5), Vector3(0, 18, 0))
    await leg_dovecote()
    return true

func seals():
    immortal = true
    await put(Vector3(0, 0, -9), Vector3(0, 0, -16))
    await tick(60)
    check(not at("Shaft/SealGate").get("IsOpen"), "the north door stays shut without seals")
    tower.call("SealTaken", "belfry_seal_west")
    await tick(60)
    check(not at("Shaft/SealGate").get("IsOpen"), "one half is not enough")
    tower.call("SealTaken", "belfry_seal_east")
    await tick(120)
    check(at("Shaft/SealGate").get("IsOpen"), "two halves open it")
    return true

# ---- undercroft -----------------------------------------------------------------------------
func leg_descent() -> bool:
    if not await route([Vector3(0, 0, -13), Vector3(0, 0, -18)], "through the north door"): return false
    for bob in ["BobA", "BobB", "BobC"]:
        var node := at("Undercroft/" + bob)
        await walk(Vector3(0, 0, node.global_position.z + 1.5), 500, .2)
        await wait_until(func(): return absf(node.get("Angle")) > .6, 400)
        await walk(Vector3(0, 0, node.global_position.z - 1.6), 200, .3, ["sprint"])
    check(player.global_position.y < -8, "down between the bobs")
    return await route([Vector3(0, -12, -46), Vector3(9, -12, -46)], "into the silent choir")

func descent():
    immortal = true
    tower.call("SealTaken", "belfry_seal_west")
    tower.call("SealTaken", "belfry_seal_east")
    await put(Vector3(0, 0, -9), Vector3(0, 0, -16))
    await tick(130)
    await leg_descent()
    return true

func hush(singer: Node3D, from: Vector3) -> bool:
    await walk(from, 600, .4)
    await equip(SWORD)
    for i in 1500:
        look(singer.global_position)
        await tick(1, ["block"])
        if singer.get("Quiet"):
            keys([])
            return true
    return false

func leg_choir() -> bool:
    if tower.get("Now") != DUSK:
        check(await ring("Undercroft/ChoirDusk", DUSK), "dusk")
    var dusk := at("Undercroft/SingerDusk")
    if not check(await hush(dusk, Vector3(18.5, -12, -42)), "a shield gives the first singer his breath back"): return false
    check(not at("Undercroft/ChoirGate").get("IsOpen"), "one of three")
    await walk(Vector3(25.5, -12, -41), 500, .4)
    if not check(await ring("Undercroft/ChoirDawn", DAWN), "dawn hangs high, for the bow"): return false
    if not check(await hush(at("Undercroft/SingerDawn"), Vector3(20.5, -12, -41)), "the second"): return false
    var noon := at("Undercroft/ChoirNoon")
    await walk(Vector3(17, -12, -37), 500, .3)
    await equip(SWORD)
    await swing(noon.global_position)
    check(tower.get("Now") == DAWN, "the great bronze ignores a sword")
    await equip(GREAT)
    await walk(Vector3(17, -12, -36.8), 300, .3)
    await swing(noon.global_position)
    if not check(tower.get("Now") == NOON, "and rings for the greatsword"): return false
    if not check(await hush(at("Undercroft/SingerNoon"), Vector3(12, -12, -36.5)), "the third"): return false
    await tick(120)
    if not check(at("Undercroft/ChoirGate").get("IsOpen"), "the choir falls silent and the gate opens"): return false
    return await route([Vector3(24, -12, -39), Vector3(26, -12, -34), Vector3(26, -12, -29)], "into the reliquary")

func choir():
    immortal = true
    tower.call("TongueTaken", DAWN)
    tower.call("TongueTaken", NOON)
    await put(Vector3(9, -12, -46), Vector3(18, -12, -46))
    await leg_choir()
    return true

func leg_reliquary() -> bool:
    var floor_ := at("Undercroft/DriftFloor")
    var cell := func(c: Vector2i) -> Vector3: return floor_.global_position + Vector3((c.x - 3) * 2, 0, (c.y - 3) * 2)
    var bells := [["Undercroft/RelicDusk", Vector3(19.3, -12, -28)], ["Undercroft/RelicDawn", Vector3(32.7, -12, -28)], ["Undercroft/RelicNoon", Vector3(32.8, -12, -14)]]
    # Hour, stone, the side it is struck from, and a way around.
    var plan := [[DUSK, 0, Vector3.RIGHT, []], [DAWN, 0, Vector3.BACK, [Vector3(18, -12, -14)]], [DAWN, 1, Vector3.LEFT, [Vector3(18.6, -12, -22)]],
        [DUSK, 1, Vector3.RIGHT, [Vector3(34, -12, -26)]], [NOON, 0, Vector3.LEFT, [Vector3(26, -12, -13.2), Vector3(18, -12, -14.4)]]]
    for step in plan:
        check(not floor_.get("Solved"), "solved too early")
        if tower.get("Now") != step[0]:
            await ring(bells[step[0]][0], step[0])
            await tick(60)
        for point in step[3]: await walk(point, 700, .4)
        var from: Vector2i = floor_.call("StoneCell", step[1])
        for attempt in 3:
            await equip(SWORD)
            await walk(cell.call(from) + step[2] * 1.75, 700, .22)
            await swing(cell.call(from))
            await tick(60)
            if floor_.call("StoneCell", step[1]) != from: break
        if floor_.call("StoneCell", step[1]) == from: return check(false, "stone %d does not move from %s" % [step[1], from])
    await tick(60)
    if not check(floor_.get("Solved") and at("Undercroft/ReliquaryGate").get("IsOpen"), "five shoves over three hours solve it, stones at %s %s" % [floor_.call("StoneCell", 0), floor_.call("StoneCell", 1)]): return false
    await tick(100)
    if not await route([Vector3(18.2, -12, -14.2), Vector3(20, -12, -13), Vector3(20, -12, -8)], "into the vestry"): return false
    await tick(2, ["crouch"])
    await tick(20, [])
    await walk(Vector3(20, -12, -2.4), 900, .4)
    await tick(2, ["crouch"])
    await tick(20, [])
    return check(player.global_position.z > -3.4 and not player.get("Crouched"), "through the crawl")

func reliquary():
    immortal = true
    tower.call("TongueTaken", DAWN)
    tower.call("TongueTaken", NOON)
    await put(Vector3(26, -12, -29), Vector3(26, -12, -20))
    tower.call("Ring", NOON)
    await leg_reliquary()
    return true

# ---- the Verger -----------------------------------------------------------------------------
## Circle to his back, strike there and in every opening. His thrust is taken on the shield.
func fell_the_verger(limit: int) -> int:
    var boss: Node3D = at("Undercroft/Cloister").get("Boss")
    await equip(AXE)
    var spent := 0
    while boss.get("Health") > 0 and spent < limit:
        var mode: int = boss.get("Current")
        var d := flat(player.global_position, boss.global_position)
        look(boss.global_position)
        if boss.get("Exposed") or boss.get("Stuck"):
            if d > 2.1:
                await tick(1, ["move_forward", "sprint"])
                spent += 1
            else:
                await tick(2, ["attack"])
                await tick(14, [])
                spent += 16
        elif mode == 3:
            await tick(1, ["block"])
            spent += 1
        elif d > 4.6:
            await tick(1, ["move_forward"])
            spent += 1
        else:
            await tick(1, ["block"] if mode == 2 else ["move_right"])
            spent += 1
    return spent

func leg_verger() -> bool:
    if not await route([Vector3(19, -12, 0), Vector3(9, -12, 0)], "into the cloister"): return false
    var room := at("Undercroft/Cloister")
    var boss: Node3D = room.get("Boss")
    if not check(boss.get("Current") != 0 and not at("Undercroft/CloisterIn").get("IsOpen"), "the Verger rises and the gate shuts"): return false
    var full: int = boss.get("Health")
    await wait_until(func(): return boss.get("Current") == 2, 500)
    wounds = 0
    var spent := await fell_the_verger(14000)
    print("  The Verger: %.0f s, %d hits taken" % [spent / 60.0, wounds])
    if not check(boss.get("Health") <= 0, "the Verger falls, %d of %d left after %.0f s" % [boss.get("Health"), full, spent / 60.0]): return false
    await wait_until(func(): return room.get("Beaten"), 600)
    await tick(120)
    if not check(at("Undercroft/CloisterOut").get("IsOpen") and at("Shaft/CloisterLid").get("IsOpen") and at("Undercroft/CloisterWind").get("Blowing"), "shrine, lid and wind open"): return false
    if not await route([Vector3(0, -12, 12), Vector3(0, -12, 18)], "into the shrine of midnight"): return false
    await walk(Vector3(0, -12, 22.4), 160, 1.4)
    await tick(60)
    check(tower.call("Knows", MIDNIGHT), "the tongue of midnight")
    await route([Vector3(0, -12, 17), Vector3(0, -12, 12), Vector3(3, -12, 1), Vector3(10, -12, -1), Vector3(10, -12, -5.6)], "back to the wind under the lid")
    return check(await sail(at("Undercroft/CloisterWind"), Vector3(5, 0, -9.5), 1.0), "and up into the shaft")

func verger():
    immortal = true
    for hour in [DAWN, NOON]: tower.call("TongueTaken", hour)
    await put(Vector3(20.4, -12, 2), Vector3(10, -12, 0))
    await leg_verger()
    return true

## His front turns every blow; a weapon called home through his back, and a plunge from a stone, do not ask.
func verger_tricks():
    immortal = true
    await put(Vector3(20.4, -12, 0), Vector3(10, -12, 0))
    await route([Vector3(9, -12, 0)], "into the cloister")
    var boss: Node3D = at("Undercroft/Cloister").get("Boss")
    await wait_until(func(): return boss.get("Current") == 2, 500)
    var full: int = boss.get("Health")
    boss.position = Vector3(0, 0, 0)
    boss.set("Yaw", -PI / 2)
    await put(Vector3(2.1, -12, 0), Vector3(0, -12, 0))
    await equip(SWORD)
    await tick(2, ["attack"])
    await tick(20, [])
    check(boss.get("Health") == full, "the shield turns a sword from the front")
    # Thrown at him it bounces off and comes back from the front.
    await put(Vector3(8, -12, 0), Vector3(0, -12, 0))
    await hurl(SPEAR, boss.get("LockPoint"))
    await wait_until(func(): return not player.get("WeaponAway"), 240)
    check(boss.get("Health") == full, "and a spear thrown at it")
    var hurt := false
    for attempt in 5:
        await wait_until(func(): return boss.get("Current") == 2, 400)
        boss.position = Vector3(0, 0, 0)
        await put(Vector3(9, -12, 2.4), Vector3(0, -12, 2.4))
        boss.set_physics_process(false)   # he would walk into the throw
        await hurl(AXE, Vector3(-14.8, -10.4, .6))
        boss.set_physics_process(true)
        var axe: Node3D = get_first_node_in_group("thrown")
        # On the line between the axe and the hand.
        if axe: boss.position = axe.global_position.lerp(player.global_position, .6) - Vector3(0, -12, 0)
        boss.position = boss.position * Vector3(1, 0, 1)
        boss.set("Yaw", yaw(player.global_position - boss.global_position))
        await tick(2, ["throw_weapon"])
        await tick(70, [])
        if boss.get("Health") < full:
            hurt = true
            break
        await recall()
    check(hurt and boss.get("Exposed"), "called home through his back it brings him to his knees, state %d, %d left" % [boss.get("Current"), boss.get("Health")])
    await wait_until(func(): return boss.get("Current") == 2, 900)
    # A plunge from the dusk stone.
    full = boss.get("Health")
    tower.call("Ring", DUSK)
    await tick(90)
    var stone := Vector3(6, -9.6, -5)
    for attempt in 5:
        await put(stone, Vector3(6, -9.6, 0))
        boss.position = Vector3(6, 0, -1.6)
        boss.set("Yaw", PI)
        await equip(AXE)
        await tick(8, ["jump", "move_back"])
        look(Vector3(6, -12, 0))
        await tick(10, ["jump", "move_forward"])
        await tick(3, ["attack", "move_forward"])
        await tick(50, ["move_forward"])
        keys([])
        if boss.get("Health") < full: break
        tower.call("Ring", DUSK)
        await tick(60)
    check(boss.get("Health") < full, "a plunge from the stone goes over his shield, state %d" % boss.get("Current"))
    return true

# ---- the long peal --------------------------------------------------------------------------
func leg_peal() -> bool:
    await walk(Vector3(-4.6, 0, 9), 500, .4)
    check(tower.get("Rung") == 0 or tower.get("Rung") == 1, "nothing rung yet")
    check(not at("Roof/RoofLid").get("IsOpen"), "the roof is shut")
    # A wrong order does not count.
    for name in ["GreatNoon", "GreatDusk"]:
        await strike_great(name)
    check(tower.get("Rung") == 0, "a wrong order is forgotten, %d counted" % tower.get("Rung"))
    var order := ["GreatNoon", "GreatDawn", "GreatDusk", "GreatMidnight"]
    for i in 4:
        for attempt in 3:
            if tower.get("Rung") > i or tower.get("PealDone"): break
            await strike_great(order[i])
        if not check(tower.get("Rung") == i + 1, "%s is number %d, %d counted" % [order[i], i + 1, tower.get("Rung")]): return false
    check(tower.get("PealDone"), "the long peal")
    await tick(200)
    check(at("Roof/RoofLid").get("IsOpen") and at("Shaft/PealWind").get("Blowing"), "the roof opens and the shaft breathes")
    await walk(Vector3(-4.8, 0, 8), 300, .3)
    return check(await sail(at("Shaft/PealWind"), Vector3(-3, 32, 8), .6), "up the shaft onto the roof")

func strike_great(name: String):
    var bell := at("Shaft/" + name)
    # From where nothing hangs in between.
    var spots := {"GreatDusk": Vector3(-4.6, 0, 7), "GreatDawn": Vector3(2, 0, 9), "GreatNoon": Vector3(-4.6, 0, 9), "GreatMidnight": Vector3(-1.6, 0, 10.6)}
    await walk(spots[name], 400, .4)
    await shoot(bell.global_position + Vector3.DOWN * 1.7)
    await tick(30)

func peal():
    immortal = true
    for hour in [DAWN, NOON, MIDNIGHT]: tower.call("TongueTaken", hour)
    await put(Vector3(0, 0, 11), Vector3(0, 0, 0))
    await leg_peal()
    return true

# ---- the last bell --------------------------------------------------------------------------
func climb_onto_roof() -> Node3D:
    immortal = true
    for hour in [DAWN, NOON, MIDNIGHT]: tower.call("TongueTaken", hour)
    await put(Vector3(-3, 32, 14), Vector3(0, 32, 0))
    await tick(20)
    var boss: Node3D = at("Roof/Summit").get("Boss")
    check(boss.get("Current") != 0, "Curfew wakes")
    await wait_until(func(): return boss.get("Current") > 1, 500)
    return boss

## Act 0: roll away under the fists, crack a resting hand with the greatsword, cut its chain with the axe.
func break_hands(boss: Node3D, limit: int) -> int:
    var spent := 0
    while boss.get("Act") == 0 and boss.get("Current") != 5 and boss.get("Current") != 6 and spent < limit:
        var start := Engine.get_physics_frames()
        var best: Node3D = null
        for hand in boss.find_children("*", "AnimatableBody3D", false, false):
            if [3, 6].has(hand.get("Current")) and (best == null or hand.get("Current") == 6): best = hand
        if best == null:
            # Keep moving, so that the fists land beside him.
            look(at("Roof/Summit").global_position + Vector3(0, 0, 4).rotated(Vector3.UP, spent * .01) * 1.5)
            await tick(1, ["move_forward"])
        else:
            await equip(AXE if best.get("Current") == 6 else GREAT)
            look(best.global_position)
            if flat(best.global_position, player.global_position) > 2.0:
                await tick(1, ["move_forward", "sprint"])
            else:
                await tick(2, ["move_forward", "attack"])
                await tick(16, [])
        spent += Engine.get_physics_frames() - start
    return spent

## Strike the bare tongue in the mouth of the fallen bell.
func strike_heart(boss: Node3D, limit := 900):
    await equip(GREAT)
    for i in limit:
        var mode: int = boss.get("Current")
        if mode != 5 and mode != 6 or boss.get("Health") <= 0: return
        var heart: Vector3 = boss.global_position + Vector3(0, 0, -.9).rotated(Vector3.UP, boss.get("Yaw"))
        look(heart)
        if flat(heart, player.global_position) > 1.9:
            await tick(1, ["move_forward", "sprint"])
        elif mode == 6:
            await tick(2, ["move_forward", "attack"])
            await tick(14, [])
        else:
            await tick(1, [])

func curfew_hands():
    var boss := await climb_onto_roof()
    await equip(BOW)
    await shoot(func(): return boss.global_position + Vector3.UP * 2)
    check(boss.get("Health") == 60, "bronze turns arrows")
    var spent := await break_hands(boss, 9000)
    if not check([5, 6].has(boss.get("Current")), "both hands gone after %.0f s, the bell falls" % (spent / 60.0)): return true
    var full: int = boss.get("Health")
    await strike_heart(boss)
    check(boss.get("Health") < full, "its tongue can be struck, %d of %d" % [boss.get("Health"), full])
    check(boss.get("Health") >= 40, "but no act can be skipped")
    await wait_until(func(): return boss.get("Act") == 1, 900)
    check(boss.get("Act") == 1, "it rises and listens")
    return true

func shut_ears(boss: Node3D, limit: int) -> int:
    var spent := 0
    while boss.get("Act") == 1 and boss.get("Current") != 8 and spent < limit:
        var start := Engine.get_physics_frames()
        var open := boss.find_children("*", "StaticBody3D", false, false).filter(func(n): return n.get("Abroad") == true and not n.get("Shut"))
        if open.is_empty():
            await tick(1, [])
        elif flat(player.global_position, at("Roof/Summit").global_position) > 14:
            await walk(at("Roof/Summit").global_position + Vector3(0, 0, 9), 120, 1.0, ["sprint"])   # out of the corner
        else:
            var ear: Node3D = open[0]
            var last := [ear.global_position]   # a lambda copies plain values
            await shoot(func():
                var lead: Vector3 = (ear.global_position - last[0]) * 60 * ear.global_position.distance_to(player.global_position) / 54.0
                last[0] = ear.global_position
                return ear.global_position + lead)
        spent += Engine.get_physics_frames() - start
    return spent

func curfew_ears():
    var boss := await climb_onto_roof()
    boss.set("Health", 41)
    for hand in boss.find_children("*", "AnimatableBody3D", false, false): hand.call("Sever")
    await strike_heart(boss)
    await wait_until(func(): return boss.get("Act") == 1 and boss.get("Current") == 2, 900)
    if not check(boss.get("Act") == 1, "act of the ears"): return true
    # Its own voice thrown back shuts one ear.
    var heart: Node3D = boss.get_children().filter(func(n): return n.get("Bare") != null)[0]
    var full: int = boss.get("Health")
    var bared := 0
    for round_ in 6:
        var spent := await shut_ears(boss, 4000)
        if boss.get("Current") != 8: break
        bared += 1
        # Below the hanging tongue: jump and strike, or shoot it.
        await wait_until(func(): return heart.get("Bare"), 90)
        while heart.get("Bare") and boss.get("Act") == 1:
            await shoot(func(): return heart.global_position)
        if boss.get("Act") == 2: break
    check(bared > 0, "three deaf ears bare the tongue, %d times" % bared)
    check(boss.get("Act") == 2 and boss.get("Health") == 18, "act two ends at 18, got %d" % boss.get("Health"))
    return true

func curfew_rage():
    var boss := await climb_onto_roof()
    boss.set("Health", 41)
    for hand in boss.find_children("*", "AnimatableBody3D", false, false): hand.call("Sever")
    await strike_heart(boss)
    await wait_until(func(): return boss.get("Act") == 1 and boss.get("Current") == 2, 900)
    boss.set("Health", 19)
    await shut_ears(boss, 6000)
    var heart: Node3D = boss.get_children().filter(func(n): return n.get("Bare") != null)[0]
    await wait_until(func(): return heart.get("Bare"), 90)
    while heart.get("Bare") and boss.get("Act") == 1:
        await shoot(func(): return heart.global_position)
    if not check(boss.get("Act") == 2, "act of rage"): return true
    await wait_until(func(): return boss.get("Current") == 10, 400)
    return check(await spin_down(boss, 12000), "a weapon called home through the spinning bronze, again and again, ends it, %d left" % boss.get("Health")) or true

## Act 2: throw past the spinning bell into the far wall and call the weapon home when the bell is in between.
func spin_down(boss: Node3D, limit: int) -> bool:
    var spent := 0
    var waiting := 0
    while boss.get("Health") > 0 and spent < limit:
        var start := Engine.get_physics_frames()
        var mode: int = boss.get("Current")
        # An axe that sticks where the bell never gets in between is called back and thrown anew.
        waiting = waiting + 1 if player.get("WeaponAway") else 0
        if waiting > 480:
            waiting = 0
            await recall()
        if mode == 5 or mode == 6:
            await recall()
            await strike_heart(boss)
        elif mode == 9 or mode == 10 or mode == 11:
            if not player.get("WeaponAway"):
                var here: Vector3 = player.global_position - at("Roof/Summit").global_position
                var side := Vector3(-signf(here.x) * 19, 1.4, clampf(here.z, -12, 12))
                await hurl(AXE, at("Roof/Summit").global_position + side)
            var axe: Node3D = get_first_node_in_group("thrown")
            if axe and axe.get("Stuck"):
                var a := axe.global_position * Vector3(1, 0, 1)
                var h := player.global_position * Vector3(1, 0, 1)
                var b := boss.global_position * Vector3(1, 0, 1)
                var near := Geometry3D.get_closest_point_to_segment(b, a, h)
                if near.distance_to(b) < 1.4 and a.distance_to(b) > 3 and h.distance_to(b) > 3:
                    await tick(2, ["throw_weapon"])
                    await tick(30, [])
            # Keep the bell between himself and the axe.
            if axe and player.get("WeaponAway"):
                var away: Vector3 = (boss.global_position - axe.global_position).slide(Vector3.UP).normalized()
                var goal: Vector3 = boss.global_position + away * 6.5
                look(goal)
                await tick(1, ["move_forward", "sprint"] if flat(goal, player.global_position) > 1 else [])
            else:
                await tick(1, [])
        else:
            await tick(1, [])
        spent += maxi(1, Engine.get_physics_frames() - start)
    return boss.get("Health") <= 0

func leg_curfew() -> bool:
    var room := at("Roof/Summit")
    var boss: Node3D = room.get("Boss")
    await wait_until(func(): return boss.get("Current") > 1, 600)
    if not check(not at("Roof/RoofLid").get("IsOpen"), "the lid shuts behind the hero"): return false
    var started := Engine.get_physics_frames()
    wounds = 0
    for round_ in 6:
        if boss.get("Act") > 0: break
        await break_hands(boss, 9000)
        await strike_heart(boss)
        await wait_until(func(): return boss.get("Act") > 0, 400)
    if not check(boss.get("Act") == 1, "first act, %d left" % boss.get("Health")): return false
    var heart: Node3D = boss.get_children().filter(func(n): return n.get("Bare") != null)[0]
    for round_ in 10:
        if boss.get("Act") > 1: break
        await shut_ears(boss, 4000)
        await wait_until(func(): return heart.get("Bare"), 90)
        while heart.get("Bare") and boss.get("Act") == 1:
            await shoot(func(): return heart.global_position)
    if not check(boss.get("Act") == 2, "second act, %d left" % boss.get("Health")): return false
    if not check(await spin_down(boss, 14000), "Curfew falls after %.0f s, %d left" % [(Engine.get_physics_frames() - started) / 60.0, boss.get("Health")]): return false
    print("  Curfew: %.0f s, %d hits taken" % [(Engine.get_physics_frames() - started) / 60.0, wounds])
    await wait_until(func(): return room.get("Beaten"), 700)
    check(room.get("Beaten") and tower.get("Ended"), "the evening ends")
    await tick(60)
    var hearts: int = player.get("MaxHearts")
    # The shaft in the middle is open now, and in the south-east waits the way home. Around both of them.
    await skirt(Vector3(0, 32, 12), [[Vector3(0, 32, 0), 7.6], [Vector3(12, 32, 12.5), 3.2]])
    await walk(Vector3(0, 32, 12), 700, .6)
    await tick(20)
    check(player.get("MaxHearts") == hearts + 1, "heart vessel on the roof")
    await walk(Vector3(12, 32, 12.5), 700, .4)
    await tick(90)
    tower = current_scene
    return check(tower != null and tower.name == "TestRoom", "and the wind carries the hero home")

func curfew():
    immortal = true
    for hour in [DAWN, NOON, MIDNIGHT]: tower.call("TongueTaken", hour)
    await put(Vector3(-3, 32, 14), Vector3(0, 32, 0))
    await tick(20)
    await leg_curfew()
    return true

# ---- what must not work ----------------------------------------------------------------------
## Try to get somewhere early: glide straight at it from the best place, then hold on.
func leap(from: Vector3, to: Vector3) -> Vector3:
    await put(from, to)
    var way := (to - from).slide(Vector3.UP).normalized()
    var opened := false
    var best := player.global_position
    for i in 420:
        look(to)
        var press := ["move_forward", "sprint"]
        if player.is_on_floor() and not opened and not ground_ahead(way): press.append("jump")
        elif state() == AIR and not opened and player.velocity.y < 1:
            press.append("jump")
            opened = true
        await tick(1, press)
        if flat(player.global_position, to) < flat(best, to): best = player.global_position
        if opened and player.is_on_floor(): break
    keys([])
    await tick(60)
    return player.global_position

func locks():
    immortal = true
    # Without the machines nobody gets onto the far ledge of the casting floor.
    var end := await leap(Vector3(-55, 0, 0), Vector3(-64, 4, 0))
    check(end.y < 3.5 or end.x > -61.5, "casting floor: no way up without the hoist, ended at %.1v" % end)
    # Nor over the raised drawbridge.
    end = await leap(Vector3(-20, 0, 0), Vector3(-39, 0, 0))
    check(end.x > -37, "ropewalk: the raised bridge shuts the door, ended at %.1v" % end)
    # From the floor nobody reaches the galleries, from the first not the second.
    end = await leap(Vector3(0, .4, 6), Vector3(-10, 9, -13))
    check(end.y < 8, "shaft: no way up without the lift, ended at %.1v" % end)
    # In the throat no vent can be left out.
    tower.call("Ring", DUSK)
    for from in [Vector3(39, 9, 0), Vector3(54, 12, 9)]:
        for to in [Vector3(47, 11, -8), Vector3(54, 15, -8), Vector3(40, 18, -9)]:
            end = await leap(from, to)
            check(not (end.y > 14 and end.z < -5) , "throat at dusk: %.0v does not lead to %.0v, ended at %.1v" % [from, to, end])
    # Riding the first vent to its top and turning north at once.
    await put(Vector3(40.6, 9, 9), Vector3(47, 9, 9))
    await sail(at("EastWing/VentDusk"), Vector3(47, 11, -8), 3.0, 700)
    await tick(60)
    check(not (player.global_position.y > 14 and player.global_position.z < -5), "throat: the screen keeps the first breath from the last vent, ended at %.1v" % player.global_position)
    # The shaft stays shut above and below.
    check(not at("Roof/RoofLid").get("IsOpen") and not at("Shaft/CloisterLid").get("IsOpen") and not at("Shaft/SealGate").get("IsOpen"), "lids and north door shut")
    check(not at("EastWing/NoonGrille").get("IsOpen"), "the grille is shut at dusk")
    # Nothing rings that has no tongue.
    for name in ["Shaft/GreatDawn", "Shaft/GreatNoon", "Shaft/GreatMidnight", "WestWing/RopeNoon"]:
        at(name).call("_physics_process", .5)
    await put(Vector3(-22.4, 0, -6.4), Vector3(-36, 0, 5))
    await snipe("WestWing/RopeWhistler")
    await shoot(at("WestWing/RopeNoon").global_position + Vector3.DOWN * .7)
    await tick(60)
    check(tower.get("Now") == DUSK, "noon is still mute")
    return true

## Is there a straight line for an arrow between a point and a bell?
func sees(from: Vector3, path: String) -> bool:
    var bell := at(path)
    var to: Vector3 = bell.global_position + Vector3.DOWN * .6 * bell.get("Size")
    var ray := PhysicsRayQueryParameters3D.create(from, to, 1)
    var hit := player.get_world_3d().direct_space_state.intersect_ray(ray)
    return not hit.is_empty() and hit.collider == bell

## The way out does not open around the hero.
func reveal():
    immortal = true
    var out := at("Roof/WayOut")
    await put(Vector3(12, 32, 12.5), Vector3(0, 32, 0))
    at("Roof/Summit").get("Boss").set_physics_process(false)
    at("Roof/Relief").call("Set", true)
    await tick(60)
    check(not out.get("Shown") and at("Roof/Treasure").get("Shown"), "the treasure appears, the portal waits for the hero to step aside")
    await put(Vector3(5, 32, 5), Vector3(0, 32, 0))
    await tick(40)
    check(out.get("Shown") and current_scene == tower, "then it opens")
    return true

func throat_locks():
    immortal = true
    tower.call("TongueTaken", DAWN)
    # The hero arrives at dawn. The second vent blows, but the way leads over the first island.
    tower.call("Ring", DAWN)
    for from in [Vector3(41, 9, -.6), Vector3(41, 9, 5), Vector3(41, 9, 12.8)]:
        for to in [Vector3(54, 5, .5), Vector3(47, 11, -8), Vector3(56, 6, 12.8), Vector3(60, 3, 1)]:
            var end := await leap(from, to)
            check(end.x < 51 and end.y < 9.4, "throat at dawn: %.1v does not lead to %.1v, ended at %.1v" % [from, to, end])
    # From the balcony only the caged bell helps.
    for name in ["StartDusk", "FarDawn", "Chord"]:
        for x in [58.3, 60.5, 62.6]:
            for z in [-2.7, 0.0, 2.4, 4.7]:
                if name == "Chord": continue   # the chord takes a spear along its axis, and dusk is of no use down here
                check(not sees(Vector3(x, 4.6, z), "EastWing/" + name), "%s cannot be shot from the balcony at %.1f, %.1f" % [name, x, z])
    var open := 0
    for spot in [Vector3(52.2, 13.6, 7), Vector3(52.4, 13.6, 8.4), Vector3(53, 13.6, 9), Vector3(54, 13.6, 7.2), Vector3(54, 13.6, 9)]:
        open += 1 if sees(spot, "EastWing/FarDawn") else 0
    check(open >= 4, "but from the low island it can, from %d of 5 places" % open)
    check(sees(Vector3(54, 13.6, 8), "EastWing/FarNoon") and sees(Vector3(60, 4.6, -1), "EastWing/FarNoon"), "noon can be shot from the island and from the balcony")
    return true

## Everything that was won stays won when the tower is left and entered again.
func again():
    for hour in [DAWN, NOON, MIDNIGHT]: tower.call("TongueTaken", hour)
    for id in ["belfry_seal_west", "belfry_seal_east"]: tower.call("SealTaken", id)
    await put(Vector3(-4.6, 0, 9), Vector3(0, 0, 0))
    for hour in [NOON, DAWN, DUSK, MIDNIGHT]: tower.call("Ring", hour)
    check(tower.get("PealDone"), "the long peal")
    current_scene.free()
    root.get_node("GameInput").call("Settle")
    tower = load(BELFRY).instantiate()
    root.add_child(tower)
    current_scene = tower
    bind()
    await tick(30)
    check(tower.get("Tongues") == 3 and tower.get("Seals") == 2 and tower.get("PealDone"), "tongues, seals and peal are remembered")
    check(tower.get_node_or_null("WestWing/SunSeal") == null and tower.get_node_or_null("EastWing/SunSeal") == null, "no second pair of seals")
    check(at("WestWing/DawnTongue").get("Taken"), "no second tongue")
    await tick(200)
    check(at("Roof/RoofLid").get("IsOpen") and at("Shaft/PealWind").get("Blowing"), "the roof is still open")
    check(at("Roof/Summit").get("Boss") != null, "and Curfew still waits")
    return true

func defeat():
    var room := at("WestWing/Foundry")
    await put(Vector3(-64.4, 4, 3), Vector3(-64.4, 4, -10))   # passes the checkpoint on the far ledge
    await tick(10)
    var boss: Node3D = room.get("Boss")
    await route([Vector3(-64.5, 4, -6), Vector3(-64.5, 4, -16)], "into the foundry")
    await wait_until(func(): return boss.get("Current") == 2, 400)
    for i in 40:
        if player.get("Hearts") == 0: break
        await tick(2, ["debug_hit"])
        await tick(30, [])
    check(player.get("Hearts") == 0, "hero falls")
    await tick(260)
    var fresh: Node3D = room.get("Boss")
    check(player.get("Hearts") == 5 and flat(player.global_position, Vector3(-64.4, 0, 0)) < 1.5, "returns to the far ledge")
    check(at("WestWing/FoundryIn").get("IsOpen") and fresh != boss and fresh.get("Current") == 0, "a fresh Tocsin sleeps behind an open gate")
    check(await walk(Vector3(-64.5, 4, -16), 900), "walk back in")
    await tick(20)
    check(fresh.get("Current") != 0, "the fight starts again")
    # The last bell takes its hands, ears and tongue along.
    for hour in [DAWN, NOON, MIDNIGHT]: tower.call("TongueTaken", hour)
    tower.call("Start", "peal")
    await tick(200)
    await put(Vector3(-8, 0, 12), Vector3(-8, 0, 8))
    await tick(5)
    await put(Vector3(-3, 32, 14), Vector3(0, 32, 0))
    var last: Node3D = at("Roof/Summit").get("Boss")
    await wait_until(func(): return last.get("Current") > 1, 600)
    check(not at("Roof/RoofLid").get("IsOpen"), "the lid shuts")
    for i in 60:
        if player.get("Hearts") == 0: break
        await tick(2, ["debug_hit"])
        await tick(30, [])
    await tick(260)
    check(player.global_position.y < 2 and at("Roof/RoofLid").get("IsOpen"), "back at the foot of the wind, the lid open again")
    check(at("Roof/Summit").find_children("*", "AnimatableBody3D", true, false).size() == 2, "one pair of hands")
    return true

func travel():
    immortal = true
    var room: Node = load("res://scenes/TestRoom.tscn").instantiate()
    current_scene.free()
    root.get_node("GameInput").call("Settle")
    root.add_child(room)
    current_scene = room
    tower = room
    bind()
    await tick(20)
    # On foot from the spawn: the tower can be seen from there.
    await put(Vector3(-30, 0, 5), Vector3(-44, 0, 5))
    await walk(Vector3(-47.5, 0, 5), 500, .3)
    await tick(90)
    tower = current_scene
    if not check(tower != null and tower.name == "HourlessBelfry", "through the gate of the tower"): return true
    bind()
    await tick(20)
    check(flat(player.global_position, Vector3(0, 0, 53)) < 1.5, "arrives in the porch")
    return true

# ---- the whole tower on foot -----------------------------------------------------------------
func journey():
    immortal = true
    var began := Engine.get_physics_frames()
    if not await leg_porch(): return failures > 0
    if not await route([Vector3(-5, 0, 5), Vector3(-9, 0, 0), Vector3(-15, 0, 0)], "west"): return failures > 0
    if not await leg_ropewalk(): return failures > 0
    if not await leg_casting(): return failures > 0
    if not await leg_tocsin(): return failures > 0
    if not await leg_climb(): return failures > 0
    if not await leg_lift(): return failures > 0
    if not await leg_windlass(): return failures > 0
    if not await leg_throat(): return failures > 0
    if not await leg_vesper(): return failures > 0
    # Home by the lift, with a look at the dovecote on the way.
    await walk(Vector3(1, 18, -13), 500, .5)
    if tower.get("Now") != NOON and not check(await ring("Shaft/GreatNoon", NOON), "noon calls the lift"): return failures > 0
    await wait_until(func(): return absf(at("Shaft/Lift").get("Height") - 18) < .05, 700)
    await route([Vector3(0, 18, -8), Vector3(0, 18, -1)], "onto the lift")
    if not await leg_dovecote(): return failures > 0
    # West seal: noon rules, so the stone in the ropewalk already stands. Dusk first.
    await route([Vector3(-17.5, 15, 0)], "to the sill of the dovecote")
    await walk(Vector3(-12, 15, 0), 200, .5)
    await tick(120)
    if not await route([Vector3(-13, 0, 0), Vector3(-19, 0, 0)], "down and into the ropewalk"): return failures > 0
    if not await leg_loft(): return failures > 0
    # East seal: up at dawn, through the loft, into the throat.
    await walk(Vector3(-20.4, 7, -3.4), 200, .3)
    await walk(Vector3(-20, 7, -1), 100, .4)
    await tick(90)
    if not await route([Vector3(-19, 0, 0), Vector3(-9, 0, 0), Vector3(-3.6, 0, 0)], "back to the shaft"): return failures > 0
    if tower.get("Now") != DUSK: await ring("Shaft/GreatDusk", DUSK)
    await wait_until(func(): return at("Shaft/Lift").get("Height") < .32, 900)
    await walk(Vector3(0, .3, 0), 300, .4)
    if not check(await ring("Shaft/GreatDawn", DAWN), "dawn, standing on the lift"): return failures > 0
    await tick(240)
    if not await route([Vector3(5, 9, 0), Vector3(13, 9, 0), Vector3(18.4, 9, 2), Vector3(23, 9, 1.6), Vector3(31, 9, 3), Vector3(33.6, 9, 0), Vector3(39, 9, 0)], "over the lift to the throat"): return failures > 0
    await walk(Vector3(39.6, 9, 10.6), 400, .3)
    await ring("EastWing/StartDusk", DUSK)
    await walk(Vector3(40.6, 9, 9), 300, .3)
    if not check(await sail(at("EastWing/VentDusk"), Vector3(54, 12, 9), 1.2), "to the low island again"): return failures > 0
    if not await leg_cell(): return failures > 0
    # Out over the top once more, or simply down: respawn points keep the hero in the throat, so by the roost.
    if tower.get("Now") != DUSK:
        await walk(Vector3(53, 15, -8), 200, .2)
        for attempt in 4:
            await hurl(SPEAR, at("EastWing/Chord").global_position)
            await recall()
            if tower.get("Now") == DUSK: break
    await walk(Vector3(52.4, 15, -8), 200, .2)
    if not check(await sail(at("EastWing/VentLast"), Vector3(39.5, 18, -10), 1.4), "and up to the roost"): return failures > 0
    if not await route([Vector3(39.5, 18, -12), Vector3(39.5, 18, -21), Vector3(30, 18, -30.5), Vector3(22, 18, -30.5), Vector3(17, 18, -28), Vector3(11, 18, -28.4), Vector3(10, 18, -25), Vector3(10, 18, -13), Vector3(4, 18, -12)], "through the empty roost to the shaft"): return failures > 0
    await walk(Vector3(5, 18, -9), 100, .4)
    await tick(200)
    if not await leg_descent(): return failures > 0
    if not await leg_choir(): return failures > 0
    if not await leg_reliquary(): return failures > 0
    if not await leg_verger(): return failures > 0
    if not await leg_peal(): return failures > 0
    if not await leg_curfew(): return failures > 0   # an aborted leg returns nothing: do not let it pass
    print("  the whole tower on foot: %.1f min of play" % ((Engine.get_physics_frames() - began) / 3600.0))
    return true
