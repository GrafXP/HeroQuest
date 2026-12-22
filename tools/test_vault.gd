# Plays the Breathless Vault with real inputs. After dotnet build:
#   godot --headless --path . --fixed-fps 60 --script tools/test_vault.gd -- --only=drift
# Scenarios are independent, so run several processes side by side. Without --only all run in turn.
extends SceneTree

const VAULT = "res://scenes/BreathlessVault.tscn"
var player: CharacterBody3D
var camera: Node3D
var vault: Node3D
var held := []
var scenario := ""
var checks := 0
var failures := 0
var immortal := false

func _initialize():
    run.call_deferred()

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="):
            only = Array(arg.trim_prefix("--only=").split(","))
    for name in ["drift", "lattice", "vestibule", "climb", "exhale", "pit", "west", "east", "well", "monsters", "boss_charge",
            "boss_orb", "boss_plunge", "boss_duel", "defeat", "travel", "journey"]:
        if only.is_empty() or only.has(name):
            scenario = name
            await load_vault()
            # A script error aborts a scenario without failing any check.
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
    print("Vault %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    # Release the scene and its players before the engine shuts down.
    if current_scene:
        current_scene.free()
    if root.has_node("Audio"):
        root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

# ---- driving --------------------------------------------------------------------------------
func load_vault():
    keys([])
    immortal = false
    if current_scene:
        # Nothing carries over from the scenario before: Borrun lives again, and the vessels are back in their places.
        current_scene.get_node("UI/Hud/Satchel").call("Begin", true)
        current_scene.free()
        root.get_node("GameInput").call("Settle")
    vault = load(VAULT).instantiate()
    root.add_child(vault)
    current_scene = vault
    bind()
    await tick(10)

func bind():
    player = get_first_node_in_group("player")
    camera = player.get_node("CameraRig")

func check(ok: bool, message: String):
    checks += 1
    if not ok:
        failures += 1
        push_error("%s / %s at %v, state %d, hearts %d" % [scenario, message, player.global_position, player.get("Current"), player.get("Hearts")])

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
            player.call("Heal", 9)
        await physics_frame

func put(at: Vector3, toward: Vector3):
    keys([])
    player.call("Teleport", at, yaw(toward - at))
    await tick(8)

func yaw(d: Vector3) -> float:
    return atan2(-d.x, -d.z)

func look(at: Vector3):
    camera.call("SetYaw", yaw(at - player.global_position))

func flat(a: Vector3, b: Vector3) -> float:
    return Vector2(a.x - b.x, a.z - b.z).length()

func walk(to: Vector3, limit := 400, near := .5, extra := []) -> bool:
    for i in limit:
        if flat(player.global_position, to) < near:
            keys([])
            return true
        look(to)
        await tick(1, ["move_forward"] + extra)
    return false

func swing():
    await tick(2, ["attack"])
    await tick(34, [])

## Stand `gap` metres away from a target on the given side and strike it once.
func strike(target: Vector3, side: Vector3, gap := 1.75):
    await put(target + side * gap, target)
    await swing()

func at(path: String) -> Node:
    return vault.get_node(path)

func foes() -> Array:
    return get_nodes_in_group("enemies").filter(is_near)

func is_near(foe: Node3D) -> bool:
    var d := foe.global_position - player.global_position
    # Not those on the floor below, they cannot be reached.
    return foe.get("Health") > 0 and d.length() < 20 and absf(d.y) < 4 and not foe.is_in_group("boss")

## Fight whatever is near: raise the shield against leaps and orbs, step in and slash.
func brawl(limit: int) -> bool:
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

# ---- puzzles --------------------------------------------------------------------------------
func drift():
    var floor_ := at("WestWing/DriftFloor")
    var gate := at("WestWing/DriftGate")
    var origin: Vector3 = floor_.global_position
    var cell := func(c: Vector2i) -> Vector3: return origin + Vector3((c.x - 3) * 2, 0, (c.y - 3) * 2)
    check(not gate.get("IsOpen"), "gate starts shut")
    # A wrong shove, then the red stone puts everything back.
    await strike(cell.call(Vector2i(4, 5)), Vector3.LEFT)
    await tick(40)
    check(floor_.call("StoneCell", 1) == Vector2i(6, 5), "stone slides to the rim, got %s" % floor_.call("StoneCell", 1))
    await strike(origin + floor_.get("ResetAt"), Vector3.LEFT, 1.4)
    check(floor_.call("StoneCell", 1) == Vector2i(4, 5), "reset stone")
    # Which stone, struck from which side.
    for move in [[0, Vector3.FORWARD], [1, Vector3.FORWARD], [1, Vector3.RIGHT], [0, Vector3.BACK], [1, Vector3.BACK]]:
        check(not floor_.get("Solved"), "solved too early")
        await strike(cell.call(floor_.call("StoneCell", move[0])), move[1])
        await tick(50)
    check(floor_.get("Solved") and gate.get("IsOpen"), "five shoves solve it")
    await tick(110)
    await put(Vector3(-31, 0, 0), Vector3(-40, 0, 0))
    check(await walk(Vector3(-44, 0, 0)), "walk through the open gate")
    return true

func lattice():
    var puzzle := at("EastWing/WindLattice")
    var gate := at("EastWing/LatticeGate")
    await tick(200)
    check(puzzle.get("Turning") == 1 and not puzzle.get("Solved"), "one wheel turns at the start, got %d" % puzzle.get("Turning"))
    for i in [2, 3, 4]:
        check(not gate.get("IsOpen"), "opened too early")
        await strike(puzzle.call("Vane", i).global_position, Vector3.LEFT if i != 3 else Vector3.BACK, 1.5)
    await tick(260)
    check(puzzle.get("Turning") == 3 and puzzle.get("Solved") and gate.get("IsOpen"), "three blows solve it, %d turning" % puzzle.get("Turning"))
    # Around the last sail, with the wind at the back.
    await put(Vector3(29.5, 0, -1.6), Vector3(40, 0, -1.6))
    await walk(Vector3(32.6, 0, -1.4), 200)
    check(await walk(Vector3(38.5, 0, 0)), "walk through the open gate")
    return true

# ---- rooms ----------------------------------------------------------------------------------
func vestibule():
    immortal = true
    await put(Vector3(0, 0, 35), Vector3(0, 0, 20))
    check(await walk(Vector3(0, 0, 27)), "enter the ambush")
    await tick(70)
    check(not at("Entrance/VestibuleIn").get("IsOpen") and foes().size() == 3, "gate shut on three Clinkers, got %d" % foes().size())
    check(await brawl(1500), "defeat the Clinkers")
    await tick(120)
    check(at("Vestibule/VestibuleOut").get("IsOpen") and at("Entrance/VestibuleIn").get("IsOpen"), "both gates open")
    check(await walk(Vector3(0, 0, 11)), "reach the well")
    # The crawl hole
    await put(Vector3(6.6, 0, 24), Vector3(12, 0, 24))
    await tick(2, ["crouch"])
    await tick(20, [])
    check(await walk(Vector3(11.4, 0, 24), 700), "crawl into the nook")
    return true

func climb():
    immortal = true
    await put(Vector3(-45.2, 0, 5), Vector3(-36, 0, 5))
    await tick(620, ["move_forward"])
    keys([])
    await tick(30)
    check(absf(player.global_position.y - 4.5) < .1, "first pitch ends on the rest ledge")
    await put(Vector3(-42.2, 4.5, -5), Vector3(-36, 4.5, -5))
    await tick(620, ["move_forward"])
    keys([])
    await tick(30)
    check(absf(player.global_position.y - 9) < .1, "second pitch ends on the top")
    # Dressed stone must not be climbable.
    await put(Vector3(-44.4, 0, -5), Vector3(-36, 0, -5))
    await tick(150, ["move_forward"])
    check(player.global_position.y < .1, "climbed dressed stone")
    return true

func hop(from: Vector3, vent: Node3D, to: Vector3, on_foot := false) -> bool:
    if on_foot:
        await walk(from, 300, .3)
    else:
        await put(from, vent.global_position)
    # Wait for the start of a breath.
    if vent.get("OffTime") > 0:
        while vent.get("Blowing"): await tick(1)
        while not vent.get("Blowing"): await tick(1)
    var aim := vent.global_position
    var opened := false
    var folded := false
    for i in 420:
        look(aim)
        var press := ["move_forward"]
        var state: int = player.get("Current")
        if flat(player.global_position, vent.global_position) < 1.2:
            aim = to
        if player.is_on_floor() and flat(player.global_position, from) > .4 and not opened and flat(player.global_position, from) < 4:
            press.append("jump")
        elif state == 1 and player.velocity.y < 1.5 and not folded:   # Air: open the glider near the top of the jump
            press.append("jump")
            opened = true
        elif state == 14 and flat(player.global_position, to) < 1.2:   # Glide: fold it over the target
            press = ["jump"]
            folded = true
        await tick(1, press)
        if opened and player.is_on_floor() and flat(player.global_position, to) < 3.4:
            keys([])
            return absf(player.global_position.y - to.y) < .3
    return false

func exhale():
    immortal = true
    for foe in get_nodes_in_group("enemies"):
        foe.queue_free()
    check(await hop(Vector3(39.4, 0, 7), at("EastWing/VentA"), Vector3(53, 2, 7)), "glide to the low island")
    check(await hop(Vector3(53, 2, 6), at("EastWing/VentB"), Vector3(53, 5, -7)), "glide to the high island")
    check(await hop(Vector3(52, 5, -7), at("EastWing/VentC"), Vector3(38.5, 9, -7)), "glide to the last ledge")
    await tick(20)
    check(await walk(Vector3(31, 9, -6.5)), "walk into the east hall")
    return true

func pit():
    await put(Vector3(38.6, 0, 3), Vector3(48, 0, 3))
    await tick(5)
    await tick(75, ["move_forward"])
    keys([])
    await tick(120)
    check(player.get("Hearts") == 4 and player.is_on_floor() and absf(player.global_position.y) < .2, "back on the ledge minus one heart")
    return true

func seed_fight(room: String, breath: String, out: String, start: Vector3, center: Vector3, balcony: Vector3):
    immortal = true
    await put(start, center)
    await walk(center, 300, 3.0)
    await tick(110)
    check(at(room).get("Running") and foes().size() >= 3, "fight begins, %d foes" % foes().size())
    check(not at(breath).get("Revealed"), "breath still sealed")
    check(await brawl(2600), "defeat the guards")
    await tick(90)
    check(at(breath).get("Revealed"), "breath revealed")
    await walk(at(breath).global_position, 400, 1.3)
    await tick(110)
    check(at(breath).get("Taken") and vault.get("Seeds") == 1 and at(out).get("IsOpen"), "breath taken, way out open")
    # Around the pedestal and out over the well.
    await walk(at(breath).global_position + Vector3(0, 0, 2.2), 200)
    await walk(Vector3(at(breath).global_position.x * .87, 9, 1.2), 200)
    check(await walk(balcony, 400), "reach the gallery over the well")

func west():
    await seed_fight("WestWing/WestFight", "WestWing/WestBreath", "WestWing/HallOut", Vector3(-38.5, 9, 0), Vector3(-26, 9, 0), Vector3(-12, 9, 0))
    return true

func east():
    await seed_fight("EastWing/EastFight", "EastWing/EastBreath", "EastWing/HallOut", Vector3(38.5, 9, -6.5), Vector3(26, 9, -3), Vector3(12, 9, 0))
    return true

func ride(to: Vector3, on_foot := false) -> bool:
    if on_foot:
        await walk(Vector3(0, 0, 1.5), 500, .4)
        look(Vector3.ZERO)
    else:
        await put(Vector3(0, .3, 1.5), Vector3.ZERO)
    await tick(14, ["jump"])
    await tick(4, [])
    await tick(3, ["jump"])
    for i in 800:
        var aim := to if player.global_position.y > to.y + 3.4 or flat(player.global_position, Vector3.ZERO) > 4 else Vector3.ZERO
        var way := (aim - player.global_position).slide(Vector3.UP).normalized()
        # Pulling straight back only brakes the glider: bank around instead.
        if player.get("Current") == 14 and way.dot(player.get("Facing")) < -.6:
            way = player.get("Facing").cross(Vector3.UP)
        camera.call("SetYaw", yaw(way))
        await tick(1, ["move_forward"] if player.get("Current") in [11, 13, 14] else [])   # glide, or pull up on the rim
        if player.is_on_floor() and i > 40:
            break
    keys([])
    await tick(10)
    return absf(player.global_position.y - to.y) < .2

func well():
    var iris := at("Well/Iris")
    await put(Vector3(0, 0, 9), Vector3.ZERO)
    await tick(60)
    check(not iris.get("IsOpen") and not at("Well/NorthGate").get("IsOpen"), "well starts asleep")
    vault.call("SeedTaken")
    await tick(60)
    check(not iris.get("IsOpen"), "one breath is not enough")
    vault.call("SeedTaken")
    await tick(300)
    check(iris.get("IsOpen") and at("Well/NorthGate").get("IsOpen") and vault.get("Awake"), "two breaths wake the well")
    check(await ride(Vector3(0, 12, -11)), "ride the wind to the north gallery")
    check(await walk(Vector3(0, 12, -19)), "enter the shrine")
    var before: float = player.get("MaxStamina")
    check(await ride(Vector3(0, 12, 17.5)), "ride the wind to the hidden niche")
    await walk(Vector3(0, 12, 20), 200, .8)
    await tick(10)
    check(player.get("MaxStamina") == before + 20, "breath vessel")
    return true

# ---- monsters -------------------------------------------------------------------------------
func arena_foe(scene: String, distance: float) -> Node3D:
    await put(Vector3(-25, 9, 6), Vector3(-25, 9, -6))
    if vault.has_node("WestWing/WestFight"):
        at("WestWing/WestFight").queue_free()
    var foe: Node3D = load(scene).instantiate()
    foe.position = player.global_position + Vector3(0, .1, -distance)
    vault.add_child(foe)
    foe.call("Provoke")
    return foe

func hold_guard(foe: Node3D, limit: int, done: Callable) -> bool:
    for i in limit:
        if is_instance_valid(foe):
            look(foe.global_position)
        await tick(1, ["block"])
        if done.call():
            return true
    return false

func monsters():
    var clinker = await arena_foe("res://scenes/Clinker.tscn", 5.0)
    check(await hold_guard(clinker, 700, func(): return clinker.get("Current") == 5), "a raised shield flips the Clinker")
    check(player.get("Hearts") == 5, "the shield took the leap")
    await walk(clinker.global_position, 120, 1.5)
    await swing()
    check(clinker.get("Health") <= 0, "one light blow finishes it")
    await tick(300)
    check(not is_instance_valid(clinker), "it is gone")
    var whistler = await arena_foe("res://scenes/Whistler.tscn", 7.0)
    check(await hold_guard(whistler, 900, func(): return whistler.get("Current") == 5), "a returned orb grounds the Whistler")
    check(whistler.get("Health") == 1 and player.get("Hearts") == 5, "reflected damage")
    await load_vault()
    var open = await arena_foe("res://scenes/Whistler.tscn", 7.0)
    for i in 900:
        look(open.global_position)
        await tick(1, [])
        if player.get("Hearts") < 5:
            break
    check(player.get("Hearts") == 4, "an unguarded orb hurts")
    return true

# ---- the boss -------------------------------------------------------------------------------
func wake_borrun() -> Node3D:
    await put(Vector3(0, 12, -31.5), Vector3(0, 12, -50))
    await walk(Vector3(0, 12, -36.5), 200)
    var boss: Node3D = at("North/Lair").get("Boss")
    check(boss.get("Current") != 0 and not at("North/LairIn").get("IsOpen"), "Borrun wakes and the gate shuts")
    # His hide turns the blade while the shell is shut.
    return boss

func until(boss: Node3D, states: Array, limit: int, actions := []) -> bool:
    for i in limit:
        if states.has(boss.get("Current")):
            return true
        look(boss.global_position)
        await tick(1, actions)
    return false

func boss_charge():
    immortal = true
    var boss := await wake_borrun()
    check(await until(boss, [2], 300), "starts to stalk")
    var full: int = boss.get("Health")
    boss.set("Yaw", 0.0)
    await put(boss.global_position + Vector3(0, 0, 3.2), boss.global_position)
    await swing()
    check(boss.get("Health") == full, "sword glances off the closed shell")
    # Stay far away in front of a wall, sidestep the charge.
    for attempt in 6:
        await put(Vector3(-14, 12, -47), Vector3(0, 12, -47))
        if not await until(boss, [4], 900):
            continue
        if not await until(boss, [5], 200):
            continue
        for i in 200:
            if [6, 7].has(boss.get("Current")) or boss.get("Current") == 2: break
            await tick(1, ["move_right"])
        if [6, 7].has(boss.get("Current")): break
    check([6, 7].has(boss.get("Current")), "a dodged charge ends in the wall")
    await tick(30)
    await put(boss.global_position + Vector3(0, 0, 2.6), boss.global_position)
    await swing()
    check(boss.get("Health") < full, "the open shell can be hurt")
    check(await until(boss, [2], 600), "gets up again")
    return true

func boss_orb():
    immortal = true
    var boss := await wake_borrun()
    var full: int = boss.get("Health")
    var stunned := false
    for i in 3000:
        if boss.get("Current") == 6:
            stunned = true
            break
        # Keep to the middle distance and hold the shield up while he breathes.
        look(boss.global_position)
        var d := flat(player.global_position, boss.global_position)
        var state: int = boss.get("Current")
        if state == 9 or state == 10:
            await tick(1, ["block"])
        elif state == 5:
            await tick(1, ["move_right", "sprint"])
        else:
            await tick(1, ["move_back"] if d < 8 else [])
        if state == 4 or state == 5:
            full = boss.get("Health")
    check(stunned and boss.get("Health") <= full, "an orb sent back into his maw opens the shell")
    return true

func boss_plunge():
    immortal = true
    var boss := await wake_borrun()
    check(await until(boss, [2], 300), "starts to stalk")
    # Provoke a stomp at close range, then use the vents he cracked open.
    var vents := get_nodes_in_group("arena_vents")
    var stomped := false
    for i in 1500:
        look(boss.global_position)
        await tick(1, ["move_forward"] if flat(player.global_position, boss.global_position) > 4.2 else [])
        if vents[0].get("Blowing"):
            stomped = true
            break
    check(stomped, "the stomp wakes the vents")
    var full: int = boss.get("Health")
    var best: Node3D = vents[0]
    for vent in vents:
        if flat(vent.global_position, boss.global_position) < flat(best.global_position, boss.global_position):
            best = vent
    await put(best.global_position + Vector3(0, .1, 0), boss.global_position)
    await tick(14, ["jump"])
    await tick(4, [])
    await tick(2, ["jump"])
    await tick(2, [])
    var rose := false
    for i in 400:
        rose = rose or player.global_position.y > 18
        look(boss.global_position if rose else best.global_position)
        if rose and flat(player.global_position, boss.global_position) < 2.0:
            await tick(3, ["attack"])
            break
        await tick(1, ["move_forward"])
    check(rose, "the vent lifts the hero")
    await tick(50, [])
    check(boss.get("Health") <= full - 6 and [6, 7].has(boss.get("Current")), "a plunge onto the core opens the shell, health %d" % boss.get("Health"))
    # He shakes the hero off when he gets up.
    check(await until(boss, [8], 500), "recovers")
    await tick(60)
    check(flat(player.global_position, boss.global_position) > 1.6, "hero thrown clear")
    return true

func boss_duel():
    # Openings are tested above. Here: the second half of the fight and what follows it.
    immortal = true
    var boss := await wake_borrun()
    await until(boss, [2], 300)
    var broods := 0
    for i in 40:
        if boss.get("Health") <= 0:
            break
        boss.call("Open")
        await tick(26)
        await put(boss.global_position + Vector3(0, 0, 2.7), boss.global_position)
        for k in 8:
            look(boss.global_position)
            await tick(2, ["attack"])
            await tick(12, [])
        await until(boss, [2, 11], 600)
        broods = maxi(broods, foes().size())
        await brawl(500)
    check(boss.get("Health") <= 0, "Borrun falls")
    check(broods == 2, "he coughs up two Clinkers at half health, got %d" % broods)
    await tick(420)
    check(at("North/LairOut").get("IsOpen") and at("North/LairIn").get("IsOpen"), "treasure room opens")
    var hearts: int = player.get("MaxHearts")
    await put(Vector3(0, 12, -62), Vector3(0, 12, -70))
    await walk(Vector3(0, 12, -70.4), 400, .7)
    await tick(5)
    check(player.get("MaxHearts") == hearts + 1 and player.get("Hearts") == hearts + 1, "heart vessel")
    return true

func defeat():
    await put(Vector3(0, 12, -18), Vector3(0, 12, -30))   # passes the checkpoint in the shrine
    await tick(10)
    var boss := await wake_borrun()
    await until(boss, [2], 300)
    # Borrun joins in, and a blow in the moment of safety after another one does not count.
    for i in 40:
        if player.get("Hearts") == 0: break
        await tick(2, ["debug_hit"])
        await tick(30, [])
    check(player.get("Hearts") == 0, "hero falls")
    await tick(260)
    var fresh: Node3D = at("North/Lair").get("Boss")
    check(player.get("Hearts") == 5 and player.global_position.distance_to(Vector3(0, 12, -19.4)) < 1.5, "returns at the shrine")
    check(at("North/LairIn").get("IsOpen") and fresh != boss and fresh.get("Current") == 0, "a fresh Borrun sleeps behind an open gate")
    check(await walk(Vector3(0, 12, -36.5), 700), "walk back in")
    await tick(20)
    check(fresh.get("Current") != 0, "the fight starts again")
    return true

func travel():
    var hearts: int = player.get("MaxHearts")
    await put(Vector3(0, 12, -73.6), Vector3(0, 12, -80))
    await tick(60, ["move_forward"])
    keys([])
    await tick(60)
    vault = current_scene
    check(vault != null and vault.name == "TestRoom", "the wind leads back to the highlands")
    bind()
    await tick(30)
    var arrival := vault.find_child("VaultGate", true, false) as Node3D
    check(arrival != null and flat(player.global_position, arrival.global_position) < 1.5, "arrive at the vault's gate")
    check(player.get("MaxHearts") == hearts, "hearts carry over")
    if arrival:
        await walk(arrival.get_parent().get_node("WayIn").global_position, 300, .3)
        await tick(90)
        vault = current_scene
        check(vault != null and vault.name == "BreathlessVault", "and back down again")
        bind()
    return true

# ---- the whole dungeon on foot --------------------------------------------------------------
func route(points: Array, what: String) -> bool:
    for point in points:
        if not await walk(point, 700, .45):
            check(false, "%s: stuck on the way to %v" % [what, point])
            return false
    check(true, what)
    return true

func strike_on_foot(target: Vector3, side: Vector3, around: Array, gap := 1.75):
    for point in around:
        await walk(point, 500, .35)
    await walk(target + side * gap, 300, .16)
    await tick(6, [])
    look(target)
    await tick(2, ["move_forward", "attack"])
    await tick(40, [])

## Stops at the first broken leg: everything after it would fail too.
func journey():
    immortal = true
    await route([Vector3(0, 4, 46), Vector3(0, 0, 35.5), Vector3(0, 0, 27)], "down the stairs")
    if failures: return true
    await tick(70)
    check(await brawl(1800), "vestibule cleared")
    if failures: return true
    await tick(110)
    await route([Vector3(0, 0, 19), Vector3(0, 0, 11), Vector3(-5, 0, 4.4), Vector3(-9, 0, 0), Vector3(-18, 0, 0)], "through the well into the west wing")
    if failures: return true
    # Drift floor
    var floor_ := at("WestWing/DriftFloor")
    var c := func(x: int, z: int) -> Vector3: return floor_.global_position + Vector3((x - 3) * 2, 0, (z - 3) * 2)
    await strike_on_foot(c.call(1, 4), Vector3.FORWARD, [Vector3(-23, 0, 0), Vector3(-26.8, 0, -.6)])
    await strike_on_foot(c.call(4, 5), Vector3.FORWARD, [Vector3(-25, 0, .6)])
    await strike_on_foot(c.call(4, 6), Vector3.RIGHT, [Vector3(-21, 0, 3)])
    await strike_on_foot(c.call(1, 6), Vector3.BACK, [Vector3(-21, 0, 8), Vector3(-24.4, 0, 8)])
    await tick(30)
    await strike_on_foot(c.call(2, 6), Vector3.BACK, [Vector3(-27, 0, 8)])
    await tick(150)
    check(floor_.get("Solved"), "drift floor solved on foot")
    if failures: return true
    await route([Vector3(-24.6, 0, 7.6), Vector3(-24.6, 0, 1), Vector3(-31, 0, .4), Vector3(-37, 0, 0), Vector3(-45, 0, 0)], "into the root shaft")
    if failures: return true
    await brawl(900)
    await route([Vector3(-45, 0, 5)], "to the foot of the rock")
    if failures: return true
    look(player.global_position + Vector3.RIGHT)
    await tick(620, ["move_forward"])
    await route([Vector3(-42, 4.5, 3), Vector3(-42, 4.5, -5)], "along the rest ledge")
    if failures: return true
    look(player.global_position + Vector3.RIGHT)
    await tick(620, ["move_forward"])
    check(player.global_position.y > 8.9, "top of the shaft")
    if failures: return true
    await route([Vector3(-39, 9, -1), Vector3(-38, 9, 0), Vector3(-28, 9, 0)], "into the west hall")
    if failures: return true
    await tick(100)
    check(await brawl(2600), "west hall cleared")
    if failures: return true
    await tick(80)
    await route([Vector3(-21.6, 9, 0)], "to the west breath")
    if failures: return true
    await tick(120)
    check(vault.get("Seeds") == 1, "first breath")
    if failures: return true
    await route([Vector3(-20.5, 9, 2.4), Vector3(-17.6, 9, 1), Vector3(-15, 9, 0), Vector3(-9.6, 9, 0)], "out onto the gallery and down")
    if failures: return true
    await tick(90)
    # Lattice
    await route([Vector3(-6, 0, 4.4), Vector3(0, 0, 5), Vector3(6, 0, 4.4), Vector3(9, 0, 0), Vector3(18, 0, 0)], "across the well into the east wing")
    if failures: return true
    var puzzle := at("EastWing/WindLattice")
    var vane := func(i: int) -> Vector3: return puzzle.call("Vane", i).global_position
    await strike_on_foot(vane.call(4), Vector3.LEFT, [], 1.5)
    await strike_on_foot(vane.call(3), Vector3.BACK, [Vector3(23.2, 0, -2.6)], 1.5)
    await strike_on_foot(vane.call(2), Vector3.LEFT, [Vector3(26.4, 0, -4.4), Vector3(28.6, 0, -4.4)], 1.5)
    await tick(300)
    check(puzzle.get("Solved"), "lattice solved on foot")
    if failures: return true
    await route([Vector3(28.6, 0, -4.4), Vector3(28.6, 0, -1.5), Vector3(32.6, 0, -1.4), Vector3(38.5, 0, 0)], "through the wind-blown gate")
    if failures: return true
    # The long exhale. First return the Whistler's orbs from the low island.
    check(await hop(Vector3(39.4, 0, 7), at("EastWing/VentA"), Vector3(53, 2, 7), true), "low island")
    if failures: return true
    var perch := at("EastWing/PerchWhistler")
    for i in 2400:
        if not is_instance_valid(perch) or perch.get("Health") <= 0:
            break
        look(perch.global_position)
        await tick(1, ["block"])
    check(not is_instance_valid(perch) or perch.get("Health") <= 0, "Whistler felled by its own orbs")
    if failures: return true
    check(await hop(Vector3(53, 2, 6), at("EastWing/VentB"), Vector3(53, 5, -7), true), "high island")
    if failures: return true
    check(await hop(Vector3(52, 5, -7), at("EastWing/VentC"), Vector3(38.5, 9, -7), true), "last ledge")
    if failures: return true
    await route([Vector3(37.6, 9, -6.5), Vector3(28, 9, -5)], "into the east hall")
    if failures: return true
    await tick(100)
    check(await brawl(3000), "east hall cleared")
    if failures: return true
    await tick(80)
    await route([Vector3(21.6, 9, 0)], "to the east breath")
    if failures: return true
    await tick(120)
    check(vault.get("Seeds") == 2, "second breath")
    if failures: return true
    await route([Vector3(20.5, 9, 2.4), Vector3(17.6, 9, 1), Vector3(15, 9, 0), Vector3(12.4, 9, 0)], "out onto the east gallery")
    if failures: return true
    await tick(280)
    check(at("Well/Iris").get("IsOpen"), "the well wakes in view")
    if failures: return true
    await route([Vector3(9.4, 9, 2)], "back down")
    if failures: return true
    await tick(90)
    check(await ride(Vector3(0, 12, -11), true), "up to the north gallery")
    if failures: return true
    await route([Vector3(0, 12, -13), Vector3(0, 12, -19), Vector3(0, 12, -27), Vector3(0, 12, -36.5)], "through the shrine to the lair")
    if failures: return true
    # The boss, opened by nothing but dodged charges and returned orbs.
    var boss: Node3D = at("North/Lair").get("Boss")
    var ticks := 0
    while boss.get("Health") > 0 and ticks < 14000:
        ticks += 1
        var state: int = boss.get("Current")
        var d := flat(player.global_position, boss.global_position)
        look(boss.global_position)
        if state == 6 or state == 7:
            if d > 3.1:
                await tick(1, ["move_forward", "sprint"])
            else:
                await tick(2, ["attack"])
                await tick(11, [])
                ticks += 12
        elif state == 9 or state == 10:
            await tick(1, ["block"])
        elif state == 5 or state == 4 and boss.get("StateTime") > .9:
            await tick(1, ["move_right", "sprint"])
        else:
            await tick(1, ["move_back"] if d < 9 else [])
    print("Borrun fell after %.0f s" % (ticks / 60.0))
    check(boss.get("Health") <= 0, "Borrun beaten, %d health left" % boss.get("Health"))
    if failures: return true
    await tick(420)
    await brawl(300)
    await route([Vector3(0, 12, -36), Vector3(6, 12, -58), Vector3(0, 12, -62), Vector3(0, 12, -68), Vector3(0, 12, -72)], "into the treasure room")
    if failures: return true
    check(player.get("MaxHearts") == 6, "heart vessel")
    if failures: return true
    await walk(Vector3(0, 12, -76.4), 200, .3)
    await tick(90)
    check(current_scene != null and current_scene.name == "TestRoom", "out into the daylight")
    if failures: return true
    return true
