# Plays the Drowned Mill with real inputs, on a journey with sword, shield, glider and bow. After dotnet build:
#   godot --headless --path . --fixed-fps 60 --script tools/test_drowned_mill.gd -- --only=stream,wharf
# Scenarios are independent, so run several processes side by side. Without --only all run in turn.
# Every room is a leg that starts at its entrance and is played on foot; "whole" joins all legs.
extends "res://tools/test_lighthouse.gd"

const MILL := "res://scenes/DrownedMill.tscn"
const FLOORS := ["plug", "stream", "strainer", "wharf", "coat", "ropes", "blind", "double", "home", "winding", "demo", "tanks", "runners", "winch", "tow", "court", "ferry", "eel", "cubby", "ghost",
    "hands", "pipes_", "moat", "pillars", "sums", "signs", "lock", "refuse", "drops", "apart", "stands", "sinks", "later", "axe_", "grate", "cord_", "whole"]
const SWIM := 20

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
        talk = talk or arg == "--talk"
    for name in FLOORS:
        if only.is_empty() or only.has(name):
            scenario = name
            await open_house("")
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
    print("Drowned mill %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

func open_house(step: String, full := false):
    keys([])
    immortal = false
    if current_scene:
        current_scene.free()
        root.get_node("GameInput").call("Settle")
    tower = load(MILL).instantiate()
    tower.call("Prepare", step, full)
    root.add_child(tower)
    current_scene = tower
    bind()
    await tick(30)

func cut(name: String) -> bool: return thing(name).get("Cut")

## Strikes a vane with an arrow until something is true.
func strike_vane(name: String, done: Callable, limit := 90) -> bool:
    for i in 4:
        await shoot(func(): return thing(name).global_position)
        if await wait_until(done, limit): return true
    return false

## Throws the axe at a point, walks to another place and calls it home.
func homewards(at_: Vector3, from: Vector3, back: Vector3, now := Callable()) -> void:
    await stand(from, at_, .12)
    await equip(AXE)
    if now.is_valid(): await hurl_when(at_, now)
    else: await hurl(AXE, at_)
    await stand(back, at_, .12)
    await recall()
    await tick(20)

func hurl_when(target: Vector3, now: Callable):
    for i in 700:
        aim(target)
        await tick(1, ["throw_weapon"])
        if i > 40 and now.call(): break
    await tick(10, [])
    await wait_until(func(): return not player.get("WeaponAway") or get_first_node_in_group("thrown").get("Stuck"), 150)
    await tick(12, [])

func climb_to(height: float, toward: Vector3, limit := 700) -> bool:
    for i in limit:
        look(toward)
        await tick(1, ["move_forward", "jump"] if player.is_on_floor() and state() == MOVE and i % 24 < 3 else ["move_forward"])
        if player.is_on_floor() and player.global_position.y > height - .15 and state() == MOVE: break
    keys([])
    return player.global_position.y > height - .15

# ---- the races ------------------------------------------------------------------------------------------------
func leg_plug() -> bool:
    check(thing("Well").get("Level") > 5., "the stair is under water: %.1f" % thing("Well").get("Level"))
    check(await wait_until(func(): return did("stair"), 900), "and comes dry")
    await route([Vector3(0, 8, -63), Vector3(0, 0, -47.4), Vector3(0, 0, -43.4)], "down to the stream")
    return check(absf(player.global_position.y) < .1, "at %.2f" % player.global_position.y)
func plug():
    return await leg_plug()

func leg_stream() -> bool:
    check(not thing("RaceDoor").get("IsOpen"), "the door is shut")
    # In, across, and out on the other side.
    for i in 900:
        look(Vector3(player.global_position.x - 1.2, 0, -20))
        await tick(1, ["move_forward", "sprint"] + (["jump"] if state() == SWIM and i % 20 < 3 and player.global_position.z > -30.4 else []))
        if player.is_on_floor() and player.global_position.z > -28.6 and player.global_position.y > -.1: break
    keys([])
    check(player.get("Swims") > 0 and player.global_position.z > -29.2 and player.global_position.y > -.1, "swum across: %.1v" % player.global_position)
    await tick(30)
    await stand(Vector3(0, 0, -26.4), Vector3(-9, 0, -31), .3)
    check(await strike_vane("StreamVane", func(): return did("stream")), "the vane turns")
    check(await wait_until(func(): return thing("RaceDoor").get("IsOpen"), 200), "the wheel lifts the door")
    await tick(110)
    await route([Vector3(0, 0, -24), Vector3(0, 0, -19.6)], "into the great race")
    return true
func stream():
    await open_house("stair")
    await put(Vector3(0, .05, -43), Vector3(0, 0, -36))
    return await leg_stream()

func leg_strainer() -> bool:
    await route([Vector3(-14, 0, -18.4), Vector3(-28, 0, -18), Vector3(-33.6, 0, -18), Vector3(-48, 0, -21), Vector3(-50, 0, -24), Vector3(-50, 0, -29.4)], "past the lock to the strainer")
    check(not thing("Ferry").get("Here"), "there is no ferry yet")
    immortal = true
    await wait_until(func(): return not foes().is_empty(), 60)
    check(foes().size() == 2, "two Spouters: %d" % foes().size())
    await brawl_shells()
    immortal = false
    await route([Vector3(-48.6, 0, -36), Vector3(-47.8, 0, -38.6)], "to the crank")
    if not await turn("ScreenCrank"): return false
    check(did("ferry") and thing("Ferry").get("Here"), "the screen goes up and the ferry drifts out")
    await route([Vector3(-48.6, 0, -36), Vector3(-50, 0, -30), Vector3(-50, 0, -24), Vector3(-47, 0, -19.4)], "back to the lock")
    return true
func strainer():
    await open_house("stream")
    await put(Vector3(0, .05, -19.6), Vector3(-10, 0, -18))
    return await leg_strainer()

## Arrows, whenever they are open.
func brawl_shells():
    for i in 24:
        var near := foes()
        if near.is_empty(): return
        var foe: Node3D = near[0]
        await shoot(func(): return foe.get("LockPoint") if is_instance_valid(foe) else player.global_position + Vector3.FORWARD * 6)

func leg_wharf() -> bool:
    var ferry := thing("Ferry")
    await wait_until(func(): return not ferry.get("Moving"), 900)
    await stand(Vector3(-47, 0, -18.4), Vector3(-48, 0, -12), .3)
    check(ferry.get("Flooded") and not ferry.get("AtEast"), "high water, and the ferry under the beam")
    # In high water it does not move.
    await shoot(func(): return thing("HaulVane").global_position)
    await tick(60)
    check(not ferry.get("AtEast") and not ferry.get("Moving"), "it only knocks against the gate")
    check(await strike_vane("DrainVane", func(): return not ferry.get("Flooded")), "the water goes")
    await wait_until(func(): return thing("Lock").get("Still"), 600)
    check(await strike_vane("HaulVane", func(): return ferry.get("AtEast")), "now it goes east")
    await wait_until(func(): return not ferry.get("Moving"), 1200)
    check(await strike_vane("FillVane", func(): return ferry.get("Flooded")), "and up")
    check(await wait_until(func(): return ferry.get("Docked"), 600), "its deck lies level with the bank")
    await route([Vector3(-37.6, 0, -18), Vector3(-37.6, 0, -14.6), Vector3(-36, 0, -11)], "aboard")
    for i in 200:
        look(Vector3(-36, 0, -2))
        await tick(1, ["move_forward", "jump"] if player.is_on_floor() and i % 20 < 3 else ["move_forward"])
        if player.is_on_floor() and player.global_position.z > -7.2: break
    keys([])
    check(absf(player.global_position.y - 1.2) < .1, "over the boxes to the quay: %.1v" % player.global_position)
    await route([Vector3(-33.6, 1.2, -1), Vector3(-32.6, 1.2, 1), Vector3(-32.8, 1.2, 2.6), Vector3(-44.6, 9, 2.6), Vector3(-46, 9, -.6)], "up to the loft")
    if not await fly(Vector3(-47.4, 9, -2.6), Vector3(-62.2, 1.2, -2.4), "down to the clutch", 2.4): return false
    if not await turn("ClutchCrank"): return false
    await tick(100)
    await route([Vector3(-64.6, 1.2, -2.4), Vector3(-65.4, 1.2, -1), Vector3(-69, 1.2, -1)], "to the coat")
    return check(did("clutch"), "the clutch holds")
func wharf():
    await open_house("ferry")
    await put(Vector3(-47, .05, -19.4), Vector3(-48, 0, -12))
    return await leg_wharf()

# ---- the lines --------------------------------------------------------------------------------------------------
func leg_coat() -> bool:
    check(not thing("RopeDoor").get("IsOpen"), "the way on is shut")
    await route([Vector3(-76, 1.2, 0)], "in")
    await stand(Vector3(-80.1, 1.2, 0), Vector3(-81.4, 1.2, 0), .2)
    check(str(player.get("OfferedPrompt")).begins_with("Take"), "the axe is within reach: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    await tick(20)
    check(state() == FIND, "it is held up, state %d" % state())
    for i in 60:
        if state() != FIND: break
        await press("use")
        await tick(10)
    check(did("axe") and current_scene.get_node("UI/Hud/Satchel").call("Has", "axe"), "the axe is in the satchel")
    await tick(110)
    check(thing("RopeDoor").get("IsOpen"), "the door opens")
    await route([Vector3(-77, 1.2, 2), Vector3(-77, 1.2, 8)], "to the ropewalk")
    return true
func coat():
    await open_house("clutch")
    await put(Vector3(-69, 1.25, -1), Vector3(-80, 1, 0))
    return await leg_coat()

func leg_ropes() -> bool:
    # By hand.
    await stand(Vector3(-79.4, 1.2, 9.4), Vector3(-80.4, 1.2, 10.4), .15)
    await equip(AXE)
    await swing(thing("Mooring").global_position)
    if not check(cut("Mooring") and thing("MooringGate").get("IsOpen"), "one blow parts the mooring"): return false
    await tick(110)
    await route([Vector3(-77, 1.2, 10.6), Vector3(-77, 1.2, 14.4), Vector3(-74.4, 1.2, 16)], "to the gap")
    # By throwing.
    await stand(Vector3(-74.4, 1.2, 17.4), Vector3(-74.4, 1.2, 29), .15)
    await hurl(AXE, thing("SpanLine").global_position + Vector3.UP * 1.6)
    await recall()
    if not check(cut("SpanLine"), "across nine metres"): return false
    check(await wait_until(func(): return thing("Span").get("Place") == 0., 400), "the span falls")
    await route([Vector3(-78.6, 1.2, 17), Vector3(-78.6, 1.2, 29.4)], "over it")
    # Straight at it there is iron.
    await stand(Vector3(-77.3, 1.2, 29.2), Vector3(-77.3, 1.2, 33.8), .15)
    await hurl(AXE, thing("SleeveLine").global_position + Vector3.UP * 1.5)
    await recall()
    await tick(20)
    check(not cut("SleeveLine"), "iron turns the axe, both ways")
    await homewards(Vector3(-73.4, 3., 37.9), Vector3(-73.4, 1.2, 30.4), Vector3(-81.2, 1.2, 29.6))
    if not check(cut("SleeveLine") and thing("BlindDoor").get("IsOpen"), "from behind it parts"): return false
    await tick(110)
    await route([Vector3(-76, 1.2, 30), Vector3(-71, 1.2, 30), Vector3(-67, 1.2, 30)], "on")
    return true
func ropes():
    await open_house("axe")
    await put(Vector3(-77, 1.25, 8), Vector3(-77, 1, 12))
    return await leg_ropes()

func leg_blind() -> bool:
    var lift := thing("RiggerLift")
    await homewards(Vector3(-58, 3., 40.9), Vector3(-58, 1.2, 28.4), Vector3(-50, 1.2, 28.4))
    if not check(cut("RiggerLine") and not lift.get("Held"), "the hidden line parts on the way home"): return false
    check(not cut("SailLine"), "the other one is still there")
    await tick(30)
    await stand(Vector3(-44.5, 1.2, 29.7), Vector3(-44.5, 1.2, 24), .25)
    check(await wait_until(func(): return lift.get("Place") > .99, 600), "up to the loft: %.1f" % player.global_position.y)
    await route([Vector3(-44.5, 9, 27), Vector3(-44.5, 9, 23.6)], "to the lashings")
    return true
func blind():
    await open_house("sleeve")
    await put(Vector3(-67, 1.25, 30), Vector3(-58, 1, 30))
    return await leg_blind()

func leg_double() -> bool:
    await homewards(Vector3(-50, 10.8, 11.6), Vector3(-50, 9, 23.2), Vector3(-42, 9, 23.2))
    check(cut("Lashing1") and cut("Lashing2") and did("lashing"), "two lines on one way: %s %s" % [cut("Lashing1"), cut("Lashing2")])
    check(await wait_until(func(): return thing("LoftBridge").get("Place") == 0., 400), "the bridge comes down")
    for i in 2: check(absf(thing("Lashing%d" % (i + 1)).get_node("Sleeve").position.y + .24) < .01, "the sleeve has slid down onto the bollard")
    await route([Vector3(-38, 9, 22.4), Vector3(-38, 9, 10.4), Vector3(-46, 9, 9.6), Vector3(-46, 9, 6), Vector3(-46, 9, .6)], "over it, back to the wharf")
    return true
func double():
    await open_house("rigger")
    await put(Vector3(-44.5, 9.05, 23.6), Vector3(-50, 9, 12))
    return await leg_double()

func leg_home() -> bool:
    await route([Vector3(-45, 9, 2.6), Vector3(-32.8, 1.2, 2.6), Vector3(-33.6, 1.2, -2), Vector3(-37.4, 1.2, -6.6)], "down to the quay")
    await route([Vector3(-37.4, 0, -9.4), Vector3(-37.4, 0, -14), Vector3(-37.4, 0, -18), Vector3(-29, 0, -18), Vector3(-10, 0, -18.4), Vector3(-7.4, 0, -17.2)], "over the ferry to the great race")
    # Now there is an axe for the tarred line.
    await stand(Vector3(-7.2, 0, -16.7), Vector3(-7.2, 0, -15.6), .12)
    await equip(AXE)
    await swing(thing("RaceLine").global_position)
    if not check(cut("RaceLine"), "the line parts"): return false
    check(await wait_until(func(): return thing("RaceBridge").get("Place") == 0., 400), "and the bridge falls")
    await route([Vector3(-4, 0, -15.4), Vector3(-4, 1.2, -4.6), Vector3(-4, 1.2, 3), Vector3(-4, 1.2, 7)], "over the race")
    return true
func home():
    await open_house("lashing")
    await put(Vector3(-46, 9.05, .6), Vector3(-40, 9, 2.6))
    return await leg_home()

# ---- the tanks ----------------------------------------------------------------------------------------------------
func leg_winding() -> bool:
    immortal = true
    await route([Vector3(-3, 1.2, 10)], "in")
    await wait_until(func(): return not foes().is_empty(), 60)
    check(foes().size() == 1, "somebody still winds his chain")
    await equip(GREAT if current_scene.get_node("UI/Hud/Satchel").call("Has", "greatsword") else AXE)
    for i in 1600:
        var near := foes()
        if near.is_empty(): break
        look(near[0].global_position)
        if flat(near[0].global_position, player.global_position) > 1.9: await tick(1, ["move_forward"])
        else:
            await tick(2, ["move_forward", "attack"])
            await tick(12, [])
    keys([])
    check(foes().is_empty(), "no longer")
    immortal = false
    await tick(40)
    await route([Vector3(3, 1.2, 22), Vector3(6.4, 1.2, 24.4)], "to the brake")
    await stand(Vector3(6.4, 1.2, 25.6), Vector3(6.4, 1.2, 27), .15)
    await press("use")
    check(did("brake"), "the pump is released")
    await tick(190)
    await route([Vector3(3, 1.2, 24), Vector3(0, 1.2, 25.6), Vector3(0, 1.2, 30)], "to the measuring loft")
    return true
func winding():
    await open_house("race")
    await put(Vector3(-4, 1.25, 7), Vector3(0, 1, 18))
    return await leg_winding()

func leg_demo() -> bool:
    await route([Vector3(.4, 1.2, 33)], "in")
    if not await turn("ModelCrank"): return false
    check(await wait_until(func(): return thing("TankDoor").get("IsOpen"), 400), "two stay behind, and a door opens")
    await tick(100)
    await route([Vector3(0, 1.2, 38), Vector3(0, 1.2, 43)], "to the tanks")
    return true
func demo():
    await open_house("brake")
    await put(Vector3(0, 1.25, 30), Vector3(0, 1, 34))
    return await leg_demo()

func measured() -> String: return tower.get("Measured")

## One stroke: from this tank into that one.
func pour(from: int, to: int, board: String) -> bool:
    for i in 3:
        if measured().ends_with("from %d" % from): break
        if not await turn("Source" + board): return false
    var before := measured()
    if not await strike_vane("VaneTo%d%s" % [to, board], func(): return measured() != before): return false
    if not await wait_until(func(): return ["Tank8", "Tank5", "Tank3"].all(func(n): return thing(n).get("Still")), 700): return false
    await tick(3)
    return true

func leg_tanks() -> bool:
    check(measured() == "800 from 8", "eight, and nothing: %s" % measured())
    # First the outlet: it is lashed shut.
    await homewards(Vector3(19.9, 3., 44.4), Vector3(10.8, 1.2, 44.4), Vector3(11.2, 1.2, 50.6))
    if not check(did("outlet"), "the outlet of the small tank is free"): return false
    await route([Vector3(8, 1.2, 46), Vector3(5, 1.2, 45)], "to the wheel")
    check(await pour(8, 5, "Low") and measured().begins_with("350"), "eight into five: %s" % measured())
    await stand(Vector3(5, 1.2, 45), Vector3(5, 1.2, 50), .5)
    check(await pour(5, 3, "Low") and measured().begins_with("323"), "five into three: %s" % measured())
    check(did("float") and not thing("TankLift").get("Held"), "the lift is free")
    await route([Vector3(0, 1.2, 43), Vector3(-6, 1.2, 43.4), Vector3(-8.6, 1.2, 44.6)], "to the lift")
    await stand(Vector3(-8.6, 1.2, 47), Vector3(0, 1.2, 47), .25)
    check(await wait_until(func(): return thing("TankLift").get("Place") > .99, 500), "up to the gallery: %.1f" % player.global_position.y)
    await route([Vector3(-5.6, 6.2, 47), Vector3(2, 6.2, 46.8)], "along it")
    for move in [[3, 8, "620"], [5, 3, "602"], [8, 5, "152"], [5, 3, "143"], [3, 8, "440"]]:
        await stand(Vector3(2.6, 6.2, 46.8), Vector3(2.6, 6.2, 52), .6)
        if not check(await pour(move[0], move[1], "High") and measured().begins_with(move[2]), "%d into %d: %s" % [move[0], move[1], measured()]): return false
    check(did("split"), "four and four")
    await tick(60)
    await route([Vector3(0, 6.2, 48), Vector3(0, 6.2, 54), Vector3(0, 6.2, 62), Vector3(0, 6.2, 69), Vector3(0, 6.2, 74)], "over both boats")
    return true
func tanks():
    await open_house("demo")
    await put(Vector3(0, 1.25, 43), Vector3(0, 1, 50))
    return await leg_tanks()

func leg_runners() -> bool:
    await route([Vector3(0, 6.2, 76), Vector3(0, 6.2, 80.8)], "between the stones")
    await shoot(func(): return thing("RunnerVane").global_position)
    await tick(20)
    check(not did("runners"), "the vane does not turn while they run")
    if not await turn("RunnerClutch"): return false
    await stand(Vector3(0, 6.2, 81), Vector3(-9, 6.2, 87), .4)
    check(await strike_vane("RunnerVane", func(): return did("runners")), "locked, it does")
    check(thing("WinchDoor").get("IsOpen") and thing("TowDoor").get("IsOpen") and thing("WinchGate").get("IsOpen"), "both ways are open")
    await tick(100)
    await route([Vector3(-6, 6.2, 84.4), Vector3(-13, 6.2, 84), Vector3(-17.4, 6.2, 84)], "to the towpath")
    return true
func runners():
    await open_house("split")
    await put(Vector3(0, 6.25, 74), Vector3(0, 6, 80))
    return await leg_runners()

func winch():
    await open_house("runners")
    await put(Vector3(17, 6.25, 80), Vector3(30, 6, 80))
    await route([Vector3(29, 6.2, 80), Vector3(34.5, 6.2, 80), Vector3(34.5, 6.2, 75.3)], "aboard", .3)
    check(await wait_until(func(): return thing("Winch").get("Place") > .99, 1200) and player.global_position.y < .3, "all the way to the great race: %.1v" % player.global_position)
    await tick(20)
    await route([Vector3(34.5, 0, -16), Vector3(33.6, 0, -18), Vector3(27, 0, -18)], "through its gate")
    # And back: it waits here, and carries once more.
    await route([Vector3(33.6, 0, -18), Vector3(34.5, 0, -16.4), Vector3(34.5, 0, -13.3)], "aboard again", .3)
    return check(await wait_until(func(): return thing("Winch").get("Place") < .01, 1200) and player.global_position.y > 6., "and back again: %.1v" % player.global_position)

func leg_tow() -> bool:
    await route([Vector3(-18.6, 6.2, 84.6)], "in")
    var wheel := thing("GapWheel")
    for i in 5:
        if cut("TowLine"): break
        await homewards(Vector3(-17.6, 8.95, 72.1), Vector3(-17.6, 6.2, 86), Vector3(-23.4, 6.2, 86), func(): return wheel.get("Open"))
    if not check(cut("TowLine"), "through the gap, and home through the line"): return false
    check(await wait_until(func(): return thing("TowArm").get("Place") == 0., 400), "the arm comes down")
    await route([Vector3(-23.4, 6.2, 84), Vector3(-33.6, 6.2, 84), Vector3(-37.6, 6.2, 84)], "over it")
    return true
func tow():
    await open_house("runners")
    await put(Vector3(-17.4, 6.25, 84), Vector3(-24, 6, 84))
    return await leg_tow()

# ---- the warden -------------------------------------------------------------------------------------------------------
const COURT := Vector3(-55, 6.2, 84)

func around(a: float, r: float) -> Vector3: return COURT + Vector3(cos(a), 0, sin(a)) * r

## Runs along the shore to a place, never through the moat and never into a pier.
func shore(to: Vector3, limit := 500, stop := Callable()) -> bool:
    for i in limit:
        if stop.is_valid() and stop.call(): keys([]); return false
        var here := player.global_position
        if flat(here, to) < .6: await tick(1, []); return true
        var off := here - COURT
        var a := atan2(off.z, off.x)
        var left := angle_difference(a, atan2(to.z - COURT.z, to.x - COURT.x))
        var goal := to if absf(left) < .12 else around(a + .2 * signf(left), 9.)
        look(goal)
        await tick(1, ["move_forward", "sprint"])
    keys([])
    return false

func fight(limit: int) -> bool:
    var boss: Node3D = thing("Lair").get("Boss")
    for i in limit:
        if not is_instance_valid(boss) or boss.get("Health") <= 0: return true
        var mode: String = boss.get("Doing")
        var broken: int = 3 - boss.get("Health")
        if mode == "Ebb":
            # Any vane that turns now. Then throw past him, and call from in front of him.
            var pier := -1
            for k in 3:
                if boss.call("Takes", k) and (pier < 0 or flat(player.global_position, around(PI / 6 + k * TAU / 3, 13)) < flat(player.global_position, around(PI / 6 + pier * TAU / 3, 13))): pier = k
            if pier >= 0: await shoot(func(): return thing("CourtVane%d" % (pier + 1)).global_position)
            continue
        if mode == "Strain":
            await tick(40)
            var face: Vector3 = boss.get("Facing")
            var a := atan2(face.z, face.x)
            var away := func(): return boss.get("Doing") != "Strain"
            # Past his shoulder into the wall behind him, then right in front of him, and home it comes.
            await shore(around(a + .5, 9.4), 260, away)
            if not away.call(): await hurl(AXE, around(a + PI + .16, 16) + Vector3.UP * 2.2)
            await shore(around(a + .16, 9.4), 120, away)
            await recall()
            await tick(6)
            continue
        if mode in ["Leap", "Dumped"]:
            await equip(AXE)
            var to := boss.global_position
            if flat(player.global_position, to) > 2.: await shore(to + (player.global_position - to).slide(Vector3.UP).normalized() * 1.4, 40)
            look(to)
            await tick(2, ["move_forward", "attack"])
            await tick(8, [])
            continue
        if mode in ["Foam", "Flood"]:
            # Out of the fan: a third of the way around is always dry.
            var off := player.global_position - COURT
            var fan := atan2(-boss.get_node("Fan").global_basis.x.z, 1.) if false else Vector2(boss.get_node("Fan").global_basis.x.x, boss.get_node("Fan").global_basis.x.z).angle()
            var side := signf(angle_difference(fan, atan2(off.z, off.x)))
            await shore(around(fan + (side if side != 0. else 1.) * 1.35, 9.6), 6)
            continue
        if mode in ["RowLeft", "RowRight"]:
            # The oar comes down on one half. The other half stays dry.
            var face: Vector3 = boss.get("Facing")
            var way := face.cross(Vector3.UP) * (1. if mode == "RowLeft" else -1.)
            look(player.global_position + way * 5.)
            await tick(1, ["move_forward", "sprint"])
            continue
        look(boss.global_position)
        await tick(1, [])
    return false

func leg_court() -> bool:
    await route([Vector3(-39, 6.2, 84), Vector3(-42.6, 6.2, 84), Vector3(-45.4, 6.2, 84)], "into the court")
    await tick(10)
    check(not thing("CourtGate").get("IsOpen"), "the gate falls shut")
    var boss: Node3D = thing("Lair").get("Boss")
    check(await wait_until(func(): return boss.get("Doing") == "Rest", 400), "he wakes")
    wounds = 0
    immortal = true
    await shoot(func(): return boss.get("LockPoint"))
    check(boss.get("Health") == 3, "the coat turns every arrow")
    check(await fight(9000), "three clasps")
    immortal = false
    check(await wait_until(func(): return did("warden"), 600), "the gates stand open, after %d hits taken" % wounds)
    check(thing("CourtExit").get("IsOpen"), "the way out opens")
    await tick(120)
    return true
func court():
    await open_house("arm")
    await put(Vector3(-37.6, 6.25, 84), Vector3(-50, 6, 84))
    return await leg_court()

func leg_ferry() -> bool:
    if flat(player.global_position, COURT) < 15.: await shore(around(PI, 12), 900)
    await route([Vector3(-70, 6.2, 84), Vector3(-76, 6.2, 84), Vector3(-84.6, 6.2, 85)], "out of the court")
    if not await turn("LastLever"): return false
    check(tower.get("Finished"), "the third dungeon is done")
    await tick(120)
    await route([Vector3(-82, 6.2, 84), Vector3(-83, 6.3, 80)], "onto the grain lift", .35)
    check(await wait_until(func(): return not is_instance_valid(current_scene) or current_scene.name == "World", 900), "up into the mill")
    tower = current_scene
    bind()
    await tick(40)
    return check(flat(player.global_position, Vector3(870, 7.8, 596)) < 6. and player.is_on_floor(), "in the hall: %.1v" % player.global_position)
func ferry():
    await open_house("warden")
    await put(Vector3(-66, 6.25, 84), Vector3(-70, 6, 84))
    return await leg_ferry()

# ---- side rooms -----------------------------------------------------------------------------------------------------------
func eel():
    await open_house("ferry")
    await put(Vector3(-63, .05, -33), Vector3(-72, 0, -35))
    # Against the stream nobody gets there.
    await route([Vector3(-65.2, 0, -35.5)], "to the bank")
    for i in 520:
        look(Vector3(-79, 0, -35.5))
        await tick(1, ["move_forward", "sprint"])
        if player.global_position.x < -76.4: break
    keys([])
    check(player.global_position.x > -76.4, "too strong for a swimmer: %.1f" % player.global_position.x)
    await tick(400)
    await put(Vector3(-64, .05, -38), Vector3(-68, 3, -43))
    check(await strike_vane("EelVane", func(): return thing("EelStream").get("Flow").x < 0.), "the stream turns around")
    await route([Vector3(-65.2, 0, -35.5)], "to the bank again")
    check(await climb_to(1.7, Vector3(-90, 0, -35.5), 1500), "it carries the hero to the rungs, and up: %.1v" % player.global_position)
    await stand(Vector3(-79.4, 1.7, -31), Vector3(-80.6, 1.7, -31), .2)
    return check(player.get("OfferedPrompt") == "Open", "a creel full of fish: '%s'" % player.get("OfferedPrompt"))

func cubby():
    await open_house("sleeve")
    await put(Vector3(-62, 1.25, 29.6), Vector3(-58, 1, 40))
    await homewards(Vector3(-58, 3., 40.9), Vector3(-58, 1.2, 28.4), Vector3(-66, 1.2, 28.4))
    if not check(cut("SailLine") and not cut("RiggerLine"), "from the other mark it finds the other line"): return false
    await tick(80)
    await route([Vector3(-56, 1.2, 30), Vector3(-51.6, 1.2, 27.4), Vector3(-53.4, 1.2, 27.2), Vector3(-62.6, 5.2, 27.2), Vector3(-64.2, 5.2, 26.6), Vector3(-64.2, 5.2, 22), Vector3(-58.6, 5.2, 18.6)], "up the sail")
    await stand(Vector3(-58.5, 5.2, 17.7), Vector3(-58.2, 5.2, 16.4), .2)
    return check(player.get("OfferedPrompt") == "Open", "bread in the cubby: '%s'" % player.get("OfferedPrompt"))

func ghost():
    await open_house("float")
    await put(Vector3(3, 6.25, 46.8), Vector3(3, 6, 52))
    check(await pour(8, 5, "High"), "the middle tank fills")
    await tick(140)
    if not await fly(Vector3(-6.4, 6.2, 47.4), Vector3(-18, 2.9, 62.2), "past the tanks to the balcony", 3.): return false
    await equip(SWORD)
    await stand(Vector3(-17.2, 2.9, 63.4), Vector3(-18, 2.9, 64.6), .3)
    await swing(thing("Ghost").global_position)
    check(did("ghost"), "it was only flour")
    await tick(80)
    await stand(Vector3(-17.4, 2.9, 66.4), Vector3(-18.8, 2.9, 66.4), .2)
    return check(player.get("OfferedPrompt") == "Open", "and honey: '%s'" % player.get("OfferedPrompt"))

# ---- trying to break it -----------------------------------------------------------------------------------------------------
## The honey waits under the planks, and the pin of the pump behind a wall.
func hands():
    for p in [Vector3(-17.6, 2.9, 67), Vector3(-18.8, 2.9, 66.4), Vector3(-18, 2.9, 65.6)]: check(not await at_hand("GhostCoffer", p), "not through the planks: %.1v" % p)
    check(not await at_hand("PumpBrake", Vector3(7, 1.2, 28.3)), "not through the wall of the loft")
    return check(await at_hand("PumpBrake", Vector3(6.4, 1.2, 25.4)), "but on its own side")

## The pipes between the tanks are no higher than a step, and the eel baskets bear.
func pipes_():
    for way in [[Vector3(6.5, 1.2, 53.6), Vector3(6.5, 1.2, 58.6)], [Vector3(6.5, 1.2, 63.2), Vector3(6.5, 1.2, 58.8)]]:
        await put(way[0] + Vector3.UP * .05, way[1])
        var top := 0.
        for i in 120:
            look(way[1])
            await tick(1, ["move_forward"])
            top = maxf(top, player.global_position.y)
            if flat(player.global_position, way[1]) < .4: break
        keys([])
        check(flat(player.global_position, way[1]) < .6 and top > 1.45, "over the pipe without a jump: %.2f, highest %.2f" % [flat(player.global_position, way[1]), top])
    for p in [Vector3(-80.8, 2.8, -41), Vector3(-80.2, 2.8, -39.4), Vector3(-62.4, 1.1, -42)]:
        var y: float = await drop_on(p, 1.)
        check(absf(y - p.y) < .1, "on a basket: %.2f" % y)
    return true

## The half columns of the flooded court. And where a line was cut long ago, its sleeve stands on the bollard.
func pillars():
    await open_house("end")
    var feet_ := posts(.42, 10.6)
    check(feet_.size() == 8, "half columns: %d" % feet_.size())
    for foot in feet_:
        var near: float = await against(foot + ((COURT - foot) * Vector3(1, 0, 1)).normalized() * 1.7, foot)
        check(near > .65, "at %.1v he stops before it: %.2f" % [foot, near])
    var cut_ := tower.find_children("Sleeve", "MeshInstance3D", true, false).filter(func(s): return s.get_parent().get("Cut"))
    check(cut_.size() > 4 and cut_.all(func(s): return s.position.y < -.2), "sleeves of cut lines: %d" % cut_.size())
    return true

## The moat under the warden's floor has a wall all the way round, and one climbs out of it.
func moat():
    await open_house("arm")
    immortal = true
    for i in 24:
        var a := (i + .5) * TAU / 24
        await put(around(a, 6.) - Vector3.UP * (2.8 if i % 2 else 1.4), around(a, 20.))
        var far := 0.
        for k in 80:
            look(around(a, 20.))
            await tick(1, ["move_forward"])
            if player.global_position.y < COURT.y - .4: far = maxf(far, flat(player.global_position, COURT))
        keys([])
        check(far < 7.8, "swimming outwards at %d degrees: %.2f" % [roundi(rad_to_deg(a)), far])
        check(await wait_until(func(): look(around(a, 20.)); return player.is_on_floor() and player.global_position.y > COURT.y - .1, 300, ["move_forward"]), "and up onto the floor: %.1v" % player.global_position)
    return true

## The pump on paper: how many settings there are, and how few strokes it takes.
func sums():
    var caps := [8, 5, 3]
    var from := {[8, 0, 0]: 0}
    var queue := [[8, 0, 0]]
    while not queue.is_empty():
        var now: Array = queue.pop_front()
        for a in 3: for b in 3:
            if a == b: continue
            var much := mini(now[a], caps[b] - now[b])
            if much == 0: continue
            var next: Array = now.duplicate()
            next[a] -= much
            next[b] += much
            if from.has(next): continue
            from[next] = from[now] + 1
            queue.append(next)
    check(from.size() == 16 and from[[4, 4, 0]] == 7, "sixteen settings, four and four in seven strokes: %d, %s" % [from.size(), from.get([4, 4, 0])])
    # From every one of them the way there is still open.
    var worst := 0
    for start in from:
        var steps := {start: 0}
        var line := [start]
        while not line.is_empty():
            var now: Array = line.pop_front()
            for a in 3: for b in 3:
                if a == b: continue
                var much := mini(now[a], caps[b] - now[b])
                var next: Array = now.duplicate()
                next[a] -= much
                next[b] += much
                if much == 0 or steps.has(next): continue
                steps[next] = steps[now] + 1
                line.append(next)
        worst = maxi(worst, steps.get([4, 4, 0], 99))
    check(worst < 99, "nobody can pour himself into a corner: %d strokes at most" % worst)
    # The small tank first counts as well, and resetting afterwards leaves the lift free.
    await open_house("outlet")
    await put(Vector3(2, 1.25, 45), Vector3(2, 1, 50))
    check(await pour(8, 3, "Low") and did("float"), "eight into three frees the lift, too: %s" % measured())
    await stand(Vector3(7.4, 1.2, 44.8), Vector3(7.4, 1.2, 43.2), .25)
    await equip(SWORD)
    await swing(thing("ResetLow").global_position)
    await tick(30)
    return check(measured() == "800 from 8" and not thing("TankLift").get("Held"), "the red stone pours everything back: %s" % measured())

## Everything in the hall of the tanks says what it does: the boards, the wheel, the question mark, and a target that does nothing.
func signs():
    var shows := func(board: String) -> Array: return [3, 5, 8].map(func(n): return thing("PlateTo%d%s" % [n, board]).get("Shows"))
    await open_house("demo")
    var hud: Control = get_first_node_in_group("overlay")
    await put(Vector3(0, 1.25, 38), Vector3(0, 1, 50))
    check(not hud.get("Near"), "no gauge next door")
    await put(Vector3(0, 1.25, 43), Vector3(0, 1, 50))
    check(hud.get("Near"), "the gauge comes with the hall")
    for board in ["Low", "High"]: check(shows.call(board) == ["8>3", "8>5", "8"], "%s: every target says from where to where: %s" % [board, shows.call(board)])
    check(thing("SourceLowBoard").get("Shows") == "8>" and thing("Tank8").get("Chosen") and not thing("Tank5").get("Chosen"), "the wheel and the tank show the source")
    # The note: only on request, then the hint, then away.
    var note := thing("TankNoteLow")
    check(note.get("Stage") == 0, "it does not open by itself")
    await stand(note.global_position + Vector3(.2, 0, 1.1), note.global_position, .2)
    for step in [["Look at it", 1], ["Get a hint", 2], ["Put the note away", 0], ["Look at it", 1]]:
        check(str(player.get("OfferedPrompt")) == step[0], "the key says '%s', not '%s'" % [step[0], player.get("OfferedPrompt")])
        await press("use")
        await tick(24)
        check(note.get("Stage") == step[1], "stage %d" % step[1])
    check(note.get("Missing").size() == 2, "outlet and lift are still missing: %s" % [note.get("Missing")])
    await stand(Vector3(1.4, 1.2, 45), Vector3(1.4, 1.2, 50), .3)
    check(note.get("Stage") == 0, "and it closes behind the hero")
    # A target that does nothing says why.
    var refuse := func(vane: String, why: String):
        var before := measured()
        await shoot(func(): return thing(vane).global_position)
        await tick(30)
        check(measured() == before and str(hud.get("_text")).contains(why), "%s: '%s'" % [vane, hud.get("_text")])
    await refuse.call("VaneTo8Low", "this very tank")
    if not check(await pour(8, 5, "Low"), "eight into five: %s" % measured()): return false
    check(shows.call("Low") == ["8>3", "8>5 dark", "8"], "five is full: %s" % [shows.call("Low")])
    await stand(Vector3(1.4, 1.2, 45), Vector3(1.4, 1.2, 50), .3)
    await refuse.call("VaneTo5Low", "full to the brim")
    # The wheel says to which tank it turns. The outlet of the small one is still shut.
    check(str(thing("SourceLow").get("Does")).ends_with("tank 5"), "next is five: %s" % thing("SourceLow").get("Does"))
    if not await turn("SourceLow"): return false
    check(measured() == "350 from 5" and str(thing("SourceLow").get("Does")).ends_with("tank 8"), "and then eight again: %s" % thing("SourceLow").get("Does"))
    check(shows.call("High") == ["5>3", "5", "5>8"] and thing("SourceHighBoard").get("Shows") == "5>", "the boards follow: %s" % [shows.call("High")])
    # All of it is on the disk.
    OS.delay_msec(150)
    var file := FileAccess.get_file_as_string(str(current_scene.get_node("UI/Hud/Satchel").get("Saves")).path_join("journey.json"))
    return check(JSON.parse_string(file)["Left"].get("mill_lower_tanks") == "3,5,0,1", "the journey knows the water: %s" % [JSON.parse_string(file)["Left"]])

## Every order in which the three vanes of the lock can be struck. The ferry never leaves the lock, and it always can be brought up.
func lock():
    for order in ["FHD", "DHF", "HDF", "DFH", "HFD", "DHFHD", "FDHHF"]:
        await open_house("ferry")
        var ferry_ := thing("Ferry")
        for what in order:
            await tick(20)
            match what:
                "F": ferry_.call("Fill", true)
                "D": ferry_.call("Fill", false)
                "H": ferry_.call("Haul")
            await wait_until(func(): return thing("Lock").get("Still") and not ferry_.get("Moving"), 1400)
            var hull: Node3D = ferry_.get_node("Hull")
            if not ferry_.get("AtEast"): check(hull.global_position.y < -1.6, "%s: under the beam it stays down, %.2f" % [order, hull.global_position.y])
        if ferry_.get("AtEast") and ferry_.get("Flooded"): check(ferry_.get("Docked"), "%s: it lies at the quay" % order)
        # Whatever happened, three strokes bring it there.
        ferry_.call("Fill", false)
        await wait_until(func(): return thing("Lock").get("Still"), 900)
        if not ferry_.get("AtEast"): ferry_.call("Haul")
        await wait_until(func(): return not ferry_.get("Moving"), 1400)
        ferry_.call("Fill", true)
        check(await wait_until(func(): return ferry_.get("Docked"), 900), "%s: and it can always be brought up" % order)
    return true

## Arrows fray, a sword slides off, and iron is iron.
func refuse():
    await open_house("stream", true)
    await put(Vector3(-7.2, .05, -17.2), Vector3(-7.2, 0, -15.6))
    await stand(Vector3(-7.2, 0, -16.8), Vector3(-7.2, 0, -15.6), .15)
    await equip(SWORD)
    await swing(thing("RaceLine").global_position)
    check(not cut("RaceLine"), "a sword slides off")
    await put(Vector3(-7.2, .05, -20.4), Vector3(-7.2, 0, -15.6))
    await shoot(thing("RaceLine").global_position + Vector3.UP * 1.4)
    check(not cut("RaceLine"), "an arrow only frays it")
    for name in ["RaceDoor", "CoatDoor", "RopeDoor", "MooringGate", "BlindDoor", "LoftDoor", "TankDoor", "WinchDoor", "WinchGate", "TowDoor", "CourtExit"]: check(thing(name).get("IsOpen") == (name == "RaceDoor"), "%s" % name)
    # Without a bridge nobody gets over the race: the far bank is too high to climb.
    await put(Vector3(4, .05, -14.8), Vector3(4, 0, -5))
    var highest := -9.
    for i in 700:
        look(Vector3(player.global_position.x - 3, 0, player.global_position.z + 3))
        await tick(1, ["move_forward", "jump"] if i % 30 < 3 else ["move_forward"])
        if player.global_position.z > -7: highest = maxf(highest, player.global_position.y)
    keys([])
    return check(player.global_position.z < -5.9 and highest < .4, "the far bank stays out of reach: %.1v, %.1f" % [player.global_position, highest])

## Whoever falls comes back by a short way, unhurt.
func drops():
    for spot in [["clutch", Vector3(-52, 6, -2)], ["mooring", Vector3(-77, 5, 23)], ["rigger", Vector3(-46, 12, 16)], ["split", Vector3(34.5, 5, 30)], ["runners", Vector3(-28, 9, 80)]]:
        await open_house(spot[0])
        if spot[0] == "clutch": await put(Vector3(-34.4, .05, -19), Vector3(-40, 0, -19))
        elif spot[0] == "mooring": await put(Vector3(-77, 1.25, 15.6), Vector3(-77, 1, 20))
        elif spot[0] == "rigger": await put(Vector3(-46, 9.05, 23), Vector3(-46, 9, 16))
        elif spot[0] == "split": await put(Vector3(0, 6.25, 74), Vector3(0, 6, 80))
        else: await put(Vector3(-20, 6.25, 84), Vector3(-28, 6, 84))
        await tick(20)
        var hearts: int = player.get("Hearts")
        player.call("Teleport", spot[1], 0.)
        check(await wait_until(func(): return player.is_on_floor() and state() == MOVE and flat(player.global_position, spot[1]) > 3., 500) and player.get("Hearts") == hearts, "%s: back on firm ground, %.1v" % [spot[0], player.global_position])
    # Out of the race and out of the lock there are rungs.
    for spot in [["stream", Vector3(6, -1.5, -11), Vector3(6, 0, -20), 0.], ["ferry", Vector3(-40.4, -2., -13), Vector3(-40.4, 0, -22), 0.]]:
        await open_house(spot[0])
        player.call("Teleport", spot[1], 0.)
        await tick(30)
        var up := false
        for attempt in 3:
            for i in 700:
                look(Vector3(spot[2].x + (spot[2].x - player.global_position.x) * 2.4, 0, spot[2].z) if player.global_position.z > -13.6 else player.global_position + Vector3.FORWARD)
                await tick(1, ["move_forward", "sprint", "jump"] if i % 24 < 3 and state() == SWIM else ["move_forward", "sprint"])
                if player.is_on_floor() and player.global_position.y > -.1: up = true; break
            if up: break
        keys([])
        check(up, "%s: up the rungs to the bank, %.1v" % [spot[0], player.global_position])
    return true

## His back is the only way in, and only for what comes home.
func stands():
    await open_house("arm")
    await put(Vector3(-42.6, 6.25, 84), Vector3(-50, 6, 84))
    await route([Vector3(-45.4, 6.2, 84)], "in")
    var boss: Node3D = thing("Lair").get("Boss")
    immortal = true
    await wait_until(func(): return boss.get("Doing") == "Foam", 1500)
    # On a pier the flood breaks.
    player.call("Teleport", around(PI / 6, 12.4) + Vector3.UP * 1.05, 0.)
    wounds = 0
    await wait_until(func(): return boss.get("Doing") == "Ebb", 600)
    check(wounds == 0 and tower.call("OnPier", player.global_position), "dry on the pier: %d" % wounds)
    check(boss.call("Takes", 0) and boss.call("Takes", 1) and boss.call("Takes", 2), "every vane turns while the water runs off")
    boss.call("Brace", 0)
    await tick(60)
    check(boss.get("Doing") == "Strain", "the harness locks")
    await stand(around(PI / 6 + .5, 9.4), COURT, .5)
    await hurl(AXE, boss.get("LockPoint"))
    await recall()
    check(boss.get("Health") == 3 and boss.get("Doing") == "Strain", "from the front the coat turns the axe, there and back")
    return true

func sinks():
    await open_house("arm")
    await put(Vector3(-34, 6.25, 84), Vector3(-40, 6, 84))
    await route([Vector3(-38, 6.2, 84), Vector3(-44.6, 6.2, 84)], "in")
    await tick(200)
    for i in 60:
        if player.get("Hearts") <= 0: break
        await tick(70, ["debug_hit"] if i % 2 == 0 else [])
    keys([])
    check(player.get("Hearts") <= 0, "the hero falls")
    await tick(260)
    check(player.get("Hearts") == player.get("MaxHearts") and flat(player.global_position, Vector3(-34, 6.2, 84)) < 1.6, "and wakes on the towpath: %.1v" % player.global_position)
    check(thing("CourtGate").get("IsOpen") and thing("Lair").get("Boss").get("Asleep") and thing("Lair").get("Boss").get("Health") == 3, "the warden hangs in his harness again")
    return true

## Everything that was opened stays open, and the boats hold.
func later():
    await open_house("runners")
    check(measured() == "440 from 8" and thing("Tank8").get("Level") == 4., "four and four: %s" % measured())
    check(thing("Ferry").get("Docked") and thing("RaceBridge").get("Down") and thing("Span").get("Down") and thing("LoftBridge").get("Down"), "ferry and bridges stay")
    await route([Vector3(0, 8, -63), Vector3(0, 0, -47.4), Vector3(0, 0, -41)], "down the dry stair")
    await put(Vector3(-4, .05, -17), Vector3(-4, 0, 0))
    await route([Vector3(-4, 0, -15.4), Vector3(-4, 1.2, -4.6), Vector3(-4, 1.2, 6.6), Vector3(0, 1.2, 25.6), Vector3(0, 1.2, 38), Vector3(0, 1.2, 43), Vector3(-6, 1.2, 43.4), Vector3(-8.6, 1.2, 44.6), Vector3(-8.6, 1.2, 47)], "through the open doors", .4)
    await wait_until(func(): return thing("TankLift").get("Place") > .99, 500)
    await route([Vector3(-5.6, 6.2, 47), Vector3(0, 6.2, 48), Vector3(0, 6.2, 62), Vector3(0, 6.2, 74)], "over the boats again")
    await open_house("end")
    check(thing("Lair").get("Boss") == null and tower.find_children("Ferryman*", "CharacterBody3D", true, false).size() == 1 and get_nodes_in_group("boss").is_empty(), "the warden stands on his island and fights nobody")
    return true

## Whoever starts with everything finds the axe all the same, once.
func axe_():
    await open_house("clutch", true)
    check(current_scene.get_node("UI/Hud/Satchel").call("Has", "axe") and not did("axe"), "the hero owns an axe from the start")
    check(tower.get_node_or_null("SixthCoat/Axe") != null and not thing("RopeDoor").get("IsOpen"), "it hangs in the coat all the same")
    await put(Vector3(-79, 1.25, 0), Vector3(-81.4, 1, 0))
    await stand(Vector3(-80.1, 1.2, 0), Vector3(-81.4, 1.2, 0), .2)
    await press("use")
    for i in 60:
        await tick(10)
        if state() != FIND: break
        await press("use")
    await tick(30)
    check(did("axe") and tower.get_node_or_null("SixthCoat/Axe") == null and thing("RopeDoor").get("IsOpen"), "taken: the hook is empty and the door opens")
    current_scene.free()
    root.get_node("GameInput").call("Settle")
    tower = load(MILL).instantiate()
    root.add_child(tower)
    current_scene = tower
    bind()
    await tick(30)
    return check(tower.get_node_or_null("SixthCoat/Axe") == null and thing("RopeDoor").get("IsOpen"), "and so it stays")

## From the hall of the mill through the grate, and back again.
func grate():
    current_scene.free()
    root.get_node("GameInput").call("Settle")
    var land: Node = load("res://scenes/World.tscn").instantiate()
    root.add_child(land)
    current_scene = land
    tower = land
    land.get_node("Threats").set("Active", false)
    land.get_node("MillWater").call("Ebb", true) if land.has_node("MillWater") and land.get_node("MillWater").has_method("Ebb") else land.call("Ebb", true)
    bind()
    await tick(20)
    var plug_ := thing("MillPlug")
    var hole: Vector3 = plug_.global_position
    await put(hole + Vector3(-2.6, .1, .2), hole)
    await stand(hole + Vector3(-2.4, 0, 0), hole, .25)
    check(not plug_.get("Open") and player.get("OfferedPrompt") == "Turn the plug", "a plug beside the grate: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    check(await wait_until(func(): return plug_.get("Open"), 60), "it turns")
    await tick(260)
    for i in 500:
        if not is_instance_valid(player) or current_scene != land: break
        look(hole)
        await tick(1, ["move_forward"])
    keys([])
    await tick(40)
    if not check(is_instance_valid(current_scene) and current_scene.name == "DrownedMill", "down the hole into the house"): return true
    tower = current_scene
    bind()
    await tick(20)
    check(flat(player.global_position, Vector3(0, 8, -67)) < 1.5 and player.get("Facing").z > .9, "at the head of the stair: %.1v" % player.global_position)
    await walk(Vector3(0, 8, -73), 300, .3)
    await tick(90)
    if not check(is_instance_valid(current_scene) and current_scene.name == "World", "and out again"): return true
    tower = current_scene
    bind()
    await tick(30)
    check(flat(player.global_position, hole) < 5. and player.is_on_floor(), "in the hall of the mill: %.1v" % player.global_position)
    check(thing("MillPlug").get("Open"), "the grate stays up")
    return true

## Until the second warden has let go, a cord holds the plug. After the third the wheel turns.
func cord_():
    for step in ["lighthouse", "", "end"]:
        current_scene.free()
        root.get_node("GameInput").call("Settle")
        var house: Node = load(TOWER if step == "lighthouse" else MILL).instantiate()
        house.call("Prepare", "" if step == "lighthouse" else step, false)
        house.free()
        var land: Node = load("res://scenes/World.tscn").instantiate()
        root.add_child(land)
        current_scene = land
        tower = land
        land.get_node("Threats").set("Active", false)
        land.call("Ebb", true)
        bind()
        await tick(20)
        var plug_ := thing("MillPlug")
        var hole: Vector3 = plug_.global_position
        await put(hole + Vector3(-2.6, .1, .2), hole)
        await stand(hole + Vector3(-2.4, 0, 0), hole, .25)
        check(player.get("OfferedPrompt") == ("Look at it" if step == "lighthouse" else "Turn the plug"), "%s: '%s'" % [step, player.get("OfferedPrompt")])
        if step == "lighthouse":
            await press("use")
            await tick(40)
            check(not plug_.get("Open"), "the cord holds")
        var wheel: Node3D = land.find_child("MillWheel", true, false)
        var before := wheel.transform
        await tick(30)
        check((wheel.transform != before) == (step == "end"), "%s: the wheel %s" % [step, "turns" if step == "end" else "stands"])
    return true

## The whole house in one go, without the side rooms.
func whole():
    for leg in ["plug", "stream", "strainer", "wharf", "coat", "ropes", "blind", "double", "home", "winding", "demo", "tanks", "runners", "tow", "court", "ferry"]:
        if not check(await call("leg_" + leg) == true, "leg " + leg): return true
        await come_back(leg)
        if talk: print("  after %s: %d minutes of play" % [leg, Engine.get_physics_frames() / 3600])
    return true
