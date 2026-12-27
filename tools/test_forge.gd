# Plays the Forge in the Snow with real inputs, on a journey with everything but the spear. After dotnet build:
#   godot --headless --path . --fixed-fps 60 --script tools/test_forge.gd -- --only=banked,casting
# Scenarios are independent, so run several processes side by side. Without --only all run in turn.
# Every room is a leg that starts at its entrance and is played on foot; "house" joins all legs.
extends "res://tools/test_crypt.gd"

const FORGE := "res://scenes/ForgeInTheSnow.tscn"
const HEATS := ["banked", "casting", "quarry", "engine", "coke", "split", "anvil", "wool", "ranks", "stack", "flue", "shop", "bed", "bridge", "temper", "line", "cup",
    "blue", "quiver", "rejects", "burnt", "early", "stuck", "loan", "gifted", "banks", "mercy", "again_", "rooms", "downed", "kept", "thaw", "tied", "hearths", "house"]
const YARD := Vector3(-68, -11.2, -2)
const SOLUTION := ["EW", "DN", "DN", "FS", "FS", "BW", "FS", "GS", "EW", "CS", "AE", "AE", "EW", "HE"]

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
        talk = talk or arg == "--talk"
    for name in HEATS:
        if only.is_empty() or only.has(name):
            scenario = name
            await open_house("")
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
    print("Forge %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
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
    tower = load(FORGE).instantiate()
    tower.call("Prepare", step, full)
    root.add_child(tower)
    current_scene = tower
    bind()
    await tick(30)

func bag() -> Node: return current_scene.get_node("UI/Hud/Satchel")
func frozen(name: String) -> bool: return thing(name).get("Firm")
func is_open(name: String) -> bool: return thing(name).get("IsOpen")

## One throw of the spear through a row, from a mark, aimed at a point. Then it is called back.
func pierce(row: String, mark: Vector3, at_: Vector3, done: Callable, what: String) -> bool:
    for i in 3:
        await stand(mark, at_, .12)
        await hurl(SPEAR, at_)
        await recall()
        if done.call(): break
    return check(done.call(), "%s: %d with one throw" % [what, thing(row).get("Struck")])

# ---- 01 to 03 -----------------------------------------------------------------------------------------------------
## Bellows, a stool and the ovens stand in the way, and on a heap of coke one stands on the coke.
func hearths():
    var near: float = await against(Vector3(51.8, 0, -1.4), Vector3(51.8, 0, -3.6))
    check(near > .7, "one walks against the bellows: %.2f" % near)
    var y: float = await drop_on(Vector3(-94, -11.2, 1.5))
    check(absf(y + 10.7) < .05, "stands on the stool: %.2f" % y)
    for oven in [Vector3(2.06, -1.6, 23), Vector3(2.06, -1.6, 28)]:
        near = await against(oven + Vector3(2.4, 0, 1.05), oven + Vector3(0, 0, 1.05))
        check(near > .6, "walks against the jamb of an oven: %.2f" % near)
        # Whoever lives here must not push him off the sill.
        for foe in foes(): foe.queue_free()
        y = await drop_on(oven + Vector3(.36, 0, 0), 1.)
        check(absf(y + 1.3) < .05, "and stands on its sill: %.2f" % y)
    for heap in [[Vector3(19.4, -1.6, 16.4), 1.3], [Vector3(3.6, -1.6, 16), 1.4], [Vector3(19.6, -1.6, 21.6), .9]]:
        y = await drop_on(heap[0])
        check(absf(y + 1.04) < .05, "on a heap of coke: %.2f" % y)
        y = await drop_on(heap[0] + Vector3(-signf(heap[0].x - 11.) * heap[1] * .8, 0, 0))
        check(y < -1.25, "at its edge lower: %.2f" % y)
    return true

func leg_banked() -> bool:
    check(frozen("LatchIce") and not is_open("LatchGate"), "ice before the door")
    await route([Vector3(54, 0, 0), Vector3(50.2, 0, -.6), Vector3(50.2, .1, -2.6)], "onto the bellows", .25)
    check(await wait_until(func(): return thing("DoorVent").get("Blowing"), 120), "warm air")
    # Whoever steps off too early sees it grow back.
    await tick(70)
    await route([Vector3(50.2, 0, .4)], "off again", .3)
    await tick(240)
    check(frozen("LatchIce") and not did("latch"), "half a breath is not enough")
    await route([Vector3(50.2, .1, -2.6)], "and back", .25)
    if not check(await wait_until(func(): return did("latch"), 500), "the ice is gone for good"): return false
    await tick(60)
    await route([Vector3(49, 0, 0), Vector3(46, 0, 0), Vector3(43, 0, 0)], "through the door")
    return true
func banked():
    await put(Vector3(58.2, .05, 0), Vector3(50, 0, 0))
    return await leg_banked()

func leg_casting() -> bool:
    if not await turn("StepTip"): return false
    check(await wait_until(func(): return thing("FirstStep").get("Full"), 300), "the metal has run into the form")
    if not await turn("StepChute"): return false
    if not check(await wait_until(func(): return did("step"), 300), "snow makes it a stair"): return false
    await route([Vector3(40, 0, 0), Vector3(36.5, .7, 0), Vector3(33, 1.4, 0), Vector3(28, 1.4, 0)], "up over it")
    return check(absf(player.global_position.y - 1.4) < .1, "in the hall, %.2f" % player.global_position.y)
func casting():
    await open_house("latch")
    await put(Vector3(43, .05, 0), Vector3(36, 0, 0))
    return await leg_casting()

# ---- the cold side --------------------------------------------------------------------------------------------------
func leg_quarry() -> bool:
    check(not is_open("RailGate") and not is_open("ColdGate"), "rail and cold stair are shut")
    await route([Vector3(20, 1.4, -4), Vector3(12, 1.4, -6.4), Vector3(12, 1.4, -12), Vector3(12, 1.4, -16.4)], "into the quarry")
    immortal = true
    await wait_until(func(): return not foes().is_empty(), 60)
    check(foes().size() == 1, "somebody lives here: %d" % foes().size())
    check(await brawl(6000) and await wait_until(func(): return did("quarry"), 90), "not any more")
    immortal = false
    check(frozen("QuarryIce"), "ice over the holds")
    # Nobody climbs it like that.
    await stand(Vector3(14.6, 1.4, -29), Vector3(17, 1.4, -29), .2)
    await tick(150, ["move_forward"])
    check(state() != CLIMB and player.global_position.y < 2., "it does not hold")
    if not await shove("Sled", Vector3(0, 0, 1), 10.2): return false
    check(await wait_until(func(): return thing("QuarryShoe").get("Down"), 200), "the sled is heavy enough")
    check(await wait_until(func(): return not frozen("QuarryIce"), 300), "warm air takes the ice away")
    await tick(120)
    if not await climb_up(Vector3(15.4, 1.4, -29), Vector3(18, 1.4, -29), 6.4): return false
    await route([Vector3(19, 6.4, -30), Vector3(25, 6.4, -30)], "on to the engine")
    return true
func quarry():
    await open_house("step")
    await put(Vector3(28, 1.45, 0), Vector3(20, 1.4, 0))
    return await leg_quarry()

func leg_engine() -> bool:
    check(frozen("IceBridge") and frozen("BrakeIce"), "a bridge of ice, and a frozen brake")
    # The wrong order: the hood looks at the bridge.
    await route([Vector3(25, 6.5, -35.4)], "onto the tread", .25)
    check(await wait_until(func(): return not frozen("IceBridge"), 300), "the air takes the bridge away")
    await route([Vector3(25, 6.4, -31)], "off it", .3)
    check(await wait_until(func(): return frozen("IceBridge"), 400) and not did("brake"), "it grows back, and the brake is still frozen")
    await stand(Vector3(26.6, 6.4, -31.6), thing("HoodFeather").global_position, .3)
    if not check(await pluck("HoodFeather", func(): return thing("EngineVent").get("Aim") == 1), "an arrow turns the hood"): return false
    await route([Vector3(25, 6.4, -33), Vector3(25, 6.5, -35.4)], "onto the tread again", .25)
    if not check(await wait_until(func(): return did("brake"), 500), "now the brake thaws"): return false
    check(frozen("IceBridge"), "and the bridge stands")
    await route([Vector3(27.6, 6.4, -28), Vector3(32.5, 7.1, -28), Vector3(38, 7.8, -28)], "over the ice")
    check(absf(player.global_position.y - 7.8) < .12, "on the far bank, %.2f" % player.global_position.y)
    if not await turn("EngineCrank"): return false
    check(did("cold") and await wait_until(func(): return is_open("ColdGate"), 100), "snow for the first bucket, and the stair is open")
    await route([Vector3(42.8, 7.8, -25), Vector3(42.8, 7.8, -21), Vector3(28, 1.4, -21), Vector3(26, 1.4, -18), Vector3(26, 1.4, -11)], "down to the hall")
    return check(absf(player.global_position.y - 1.4) < .1, "in the hall, %.2f" % player.global_position.y)
func engine():
    await open_house("quarry")
    await put(Vector3(25, 6.45, -30), Vector3(32, 6.4, -30))
    return await leg_engine()

# ---- the hot side ---------------------------------------------------------------------------------------------------
func leg_coke() -> bool:
    await route([Vector3(20, 1.4, 4), Vector3(12, 1.4, 6.4), Vector3(12, 1.4, 12), Vector3(12, 1.4, 16)], "to the ovens")
    immortal = true
    await wait_until(func(): return not foes().is_empty(), 60)
    check(foes().size() == 3, "three of them: %d" % foes().size())
    await shoot(func(): return foes()[0].global_position + Vector3.UP * .6 if not foes().is_empty() else Vector3(12, 0, 30))
    await route([Vector3(12, 1.4, 17.2), Vector3(12, -1.6, 23.6)], "down")
    check(await brawl(5000) and await wait_until(func(): return did("coke"), 120), "burnt out")
    immortal = false
    check(not is_open("OvenGate"), "the way on is shut")
    # The fight ends anywhere. Out of the lanes between the low walls, whichever it was.
    var lanes := [18.4, 23., 28., 32.2]
    lanes.sort_custom(func(a, b): return absf(a - player.global_position.z) < absf(b - player.global_position.z))
    if player.global_position.x < 9.: await route([Vector3(player.global_position.x, -1.6, lanes[0]), Vector3(10, -1.6, lanes[0])], "out of the lane", .4)
    if not await turn("PilotBellows", Vector3(0, 0, -1.1)): return false
    if not check(did("oven") and await wait_until(func(): return is_open("OvenGate"), 100), "the ovens burn, and the gate goes up"): return false
    await route([Vector3(17.6, -1.6, 28), Vector3(24.4, -1.6, 28)], "on to the flue")
    return true
func coke():
    await open_house("step")
    await put(Vector3(28, 1.45, 0), Vector3(20, 1.4, 0))
    if not await leg_coke(): return false
    # A torch does it as well.
    await open_house("coke")
    await put(Vector3(17.4, -1.55, 28), Vector3(18.6, -1.6, 32.2))
    await stand(Vector3(18.2, -1.6, 30.6), Vector3(18.6, -1.6, 32.2), .15)
    await equip(SWORD)
    await press("torch")
    await tick(50)
    await tick(80, ["block"])
    keys([])
    return check(did("oven"), "a torch lights the pilot too")

func leg_split() -> bool:
    check(not cut("NearTie") and not cut("FarTie"), "two lines")
    await equip(AXE)
    await stand(Vector3(31.4, -1.6, 25.4), Vector3(39.6, -.4, 25.4), .2)
    await hurl(AXE, Vector3(39.6, -.2, 25.4))
    await recall()
    if not check(cut("NearTie"), "the near one parts"): return false
    # Straight at the far one there is a chimney, and iron.
    await homewards(Vector3(43.9, .2, 32), Vector3(28, -1.6, 36.6), Vector3(28.6, -1.6, 32))
    if not check(cut("FarTie") and did("hot"), "the axe comes home through the far one"): return false
    check(await wait_until(func(): return is_open("HeatGate"), 400), "metal for the second bucket")
    await route([Vector3(28.6, -1.6, 29.4), Vector3(28.8, 1.4, 22), Vector3(26, 1.4, 20.6), Vector3(26, 1.4, 11)], "up to the hall")
    return check(absf(player.global_position.y - 1.4) < .1, "in the hall, %.2f" % player.global_position.y)
func split():
    await open_house("oven")
    await put(Vector3(24.4, -1.55, 28), Vector3(34, -1.6, 28))
    return await leg_split()

# ---- the trial --------------------------------------------------------------------------------------------------------
func leg_anvil() -> bool:
    check(await wait_until(func(): return is_open("RailGate"), 500), "both buckets hang low, the rail is down")
    await route([Vector3(20, 1.4, 0), Vector3(9, 1.4, 0), Vector3(3.4, 1.4, 0)], "to the warden")
    check(thing("AnvilSmith").visible and not is_open("LaneGate"), "somebody stands at the anvil")
    await stand(Vector3(-.6, 1.4, -1.1), Vector3(-.6, 1.4, -2.2), .2)
    if not check(str(player.get("OfferedPrompt")).begins_with("Take"), "the spear is within reach: '%s'" % player.get("OfferedPrompt")): return false
    await press("use")
    for i in 60:
        await tick(10)
        if state() != FIND: break
        await press("use")
    check(did("spear") and bag().call("Has", "spear"), "on loan")
    check(await wait_until(func(): return is_open("LaneGate"), 200), "the lane is open")
    await route([Vector3(-4, 1.4, 0), Vector3(-11, 1.4, 0)], "into the lane")
    return true
func anvil():
    await open_house("hot")
    await put(Vector3(26, 1.45, 0), Vector3(20, 1.4, 0))
    return await leg_anvil()

func leg_wool() -> bool:
    if not await pierce("TwoBags", Vector3(-12, 1.4, -2.6), Vector3(-17.6, 2.9, -2.6), func(): return thing("TwoBags").get("Done"), "two bags"): return false
    check(not did("wool"), "that is only the beginning")
    if not await pierce("ThreeBags", Vector3(-12, 1.4, 2.8), Vector3(-18.6, 2.95, 2.8), func(): return thing("ThreeBags").get("Done"), "three bags"): return false
    check(did("wool") and await wait_until(func(): return is_open("WoolGate"), 100), "the gate goes up")
    await route([Vector3(-20, 1.4, 0), Vector3(-36, 1.4, 0), Vector3(-41, 1.4, 0)], "down the lane")
    return true
func wool():
    await open_house("loose")
    await put(Vector3(-11, 1.45, 0), Vector3(-20, 1.4, 0))
    return await leg_wool()

func leg_ranks() -> bool:
    await route([Vector3(-41, 1.4, -5.6), Vector3(-40.8, 2.6, -10)], "onto the step")
    await stand(Vector3(-40.8, 2.6, -11), Vector3(-47, 4, -11), .12)
    await hurl(SPEAR, Vector3(-46.6, 4.08, -11))
    await recall()
    check(not did("ranks") and thing("Ranks").get("Struck") < 3, "not all three: %d" % thing("Ranks").get("Struck"))
    await route([Vector3(-41, 1.4, -5.6), Vector3(-46, 1.4, -2)], "down again")
    if not await shove("RankCart", Vector3(0, 0, 1), 5.2): return false
    await route([Vector3(-46, 1.4, -4), Vector3(-41, 1.4, -5.6), Vector3(-40.8, 2.6, -10)], "back to the step")
    if not await pierce("Ranks", Vector3(-40.8, 2.6, -11), Vector3(-46.6, 4.08, -11), func(): return did("ranks"), "three ranks"): return false
    await route([Vector3(-41, 1.4, -5.6), Vector3(-45, 1.4, -8), Vector3(-48.5, 1.4, -15), Vector3(-48.5, 1.4, -22.4)], "to the shaft")
    return true
func ranks():
    await open_house("wool")
    await put(Vector3(-41, 1.45, 0), Vector3(-46, 1.4, -4))
    return await leg_ranks()

## Into a column of air, up to a height, and out of it to a place.
func rise(middle: Vector3, height: float, to: Vector3) -> bool:
    var up := false
    for i in 1500:
        var here := player.global_position
        up = up or here.y > height
        if player.is_on_floor() and here.y < height - 6.: up = false
        if talk and i % 20 == 0: print("   %4d %s %.1v state %d v %.1v" % [i, up, here, state(), player.velocity])
        var goal := to if up else middle
        var push := ["move_forward"]
        var way := (goal - here).slide(Vector3.UP)
        # Pulling straight back only brakes the glider: bank around instead.
        if state() == GLIDE and way.normalized().dot(player.get("Facing")) < -.5: way = player.get("Facing").cross(Vector3.UP)
        look(here + way if way.length() > .4 else here + player.get("Facing"))
        if player.is_on_floor():
            if up and flat(here, to) < 2.4: break
            if flat(here, middle) < 2.2: push.append("jump")
        elif state() == AIR and i % 4 == 0 and not (up and flat(here, to) < 1.4): push.append("jump")

        elif state() == GLIDE and up and flat(here, to) < 1.: push = ["jump"] if i % 4 == 0 else []
        await tick(1, push)
    keys([])
    await tick(20)
    return player.is_on_floor() and absf(player.global_position.y - to.y) < .4

func leg_stack() -> bool:
    var c := Vector3(-48.5, 1.4, -29)
    check(thing("LowWind").get("Active") and not thing("HighWind").get("Active"), "warm air up to the damper")
    if not check(await rise(c, 11.6, c + Vector3(-6.4, 9, 0)), "onto the lower shelf: %.1v" % player.global_position): return false
    await stand(c + Vector3(-6.2, 9, 0), thing("DamperFeather").global_position, .4)
    if not check(await pluck("DamperFeather", func(): return did("damper")), "an arrow opens the damper"): return false
    await stand(c + Vector3(-5.2, 9, 0), c, .3)
    await tick(60)
    # Off the shelf, and up in the taller column.
    if not check(await rise(c, 21., c + Vector3(6.4, 17, 0)), "onto the upper shelf: %.1v" % player.global_position): return false
    var first: Vector3 = thing("Stack1").global_position
    if not await pierce("StackRow", c + Vector3(6.2, 17, 0), first, func(): return did("stack"), "three on the slope"): return false
    check(await wait_until(func(): return is_open("FlueGate"), 120), "the flue is open")
    await route([c + Vector3(8.6, 17, 0), Vector3(-36.6, 18.4, -29)], "to the flue")
    return true
func stack():
    await open_house("ranks")
    await put(Vector3(-48.5, 1.45, -22.4), Vector3(-48.5, 1.4, -29))
    return await leg_stack()

func leg_flue() -> bool:
    await route([Vector3(-30, 14.5, -29), Vector3(-23.6, 9.6, -29), Vector3(-10.8, .8, -29), Vector3(0, -8, -29), Vector3(5, -8, -28), Vector3(14, -8, -20), Vector3(14, -8, -12.6)], "down the old flue", .6)
    return check(absf(player.global_position.y + 8.) < .12, "in the pattern shop, %.2f" % player.global_position.y)
func flue():
    await open_house("stack")
    await put(Vector3(-36.6, 18.45, -29), Vector3(-20, 10, -29))
    return await leg_flue()

# ---- the foundry ---------------------------------------------------------------------------------------------------------
func pull(bed: String, bar: String) -> bool:
    var post := thing(bed).get_node("Pull" + bar) as Node3D
    var out_: Vector3 = (post.position * Vector3(1, 0, 1)).normalized()
    out_ = Vector3(signf(out_.x), 0, 0) if absf(post.position.x) > absf(post.position.z) else Vector3(0, 0, signf(out_.z))
    await stand(post.global_position + out_ * 1.1, post.global_position, .2)
    if not check(player.get("OfferedPrompt") == "Pull the bar closer", "%s is within reach: '%s'" % [bar, player.get("OfferedPrompt")]): return false
    await press("use")
    await tick(50)
    return true

func leg_shop() -> bool:
    check(tower.get("ShopLetters") == "F../F.D/..D", "two bars: %s" % tower.get("ShopLetters"))
    if not await pull("SmallBed", "FS"): return false
    if not await pull("SmallBed", "DN"): return false
    check(thing("SmallBed").get("Bared"), "five studs lie bare: %s" % tower.get("ShopLetters"))
    if not await turn("ShopPour"): return false
    check(await wait_until(func(): return thing("SmallBed").get("Full"), 400), "the metal runs through")
    await route([Vector3(17, -8, -9.6), Vector3(26.8, -8, -9.4), Vector3(26.8, -8, -3)], "around the bed")
    if not await turn("ShopChute"): return false
    if not check(await wait_until(func(): return did("bent"), 400), "a handle with two corners"): return false
    await tick(120)
    await route([Vector3(26.8, -8, 1), Vector3(16, -8, 4)], "back again")
    await stand(Vector3(16, -8, 5.6), Vector3(16, -8, 7.4), .2)
    check(player.get("OfferedPrompt") == "Fit the handle", "it fits the cage: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    await tick(60)
    return check(did("handle") and not thing("Cage").get("Held") and is_open("FoundryGate"), "the cage is free, and the foundry open")
func shop():
    await open_house("stack")
    await put(Vector3(14, -7.95, -12.6), Vector3(18, -8, -5))
    if not await leg_shop(): return false
    # Up to the hall with the cage, and down again.
    thing("Cage").call("Go", false)
    await wait_until(func(): return not thing("Cage").get("Moving"), 500)
    await route([Vector3(18.5, -8, 9.5)], "onto the cage", .4)
    check(await wait_until(func(): return player.global_position.y > 1.3 and not thing("Cage").get("Moving"), 700), "up to the hall, %.1f" % player.global_position.y)
    await route([Vector3(18.5, 1.4, 5)], "and off", .5)
    return check(absf(player.global_position.y - 1.4) < .1, "in the hall, %.2f" % player.global_position.y)

## Around the rim, never across the sand.
func around_rim(to: Vector3) -> void:
    var c := Vector3(-3.5, 0, -2)
    for i in 8:
        var here := player.global_position - c
        var goal := to - c
        # Is the straight way clear of the bed?
        var clear := true
        for k in 21:
            var p := here.lerp(goal, k / 20.)
            if absf(p.x) < 6.9 and absf(p.z) < 6.9: clear = false
        if clear: break
        var a := atan2(here.z, here.x)
        var b := atan2(goal.z, goal.x)
        var next := snappedf(a, PI / 2.) + PI / 4. * signf(angle_difference(a, b)) if absf(angle_difference(a, b)) > .1 else b
        next = (floorf(a / (PI / 2.)) + .5) * PI / 2.
        if flat(player.global_position, c + Vector3(signf(cos(next)), 0, signf(sin(next))) * 8.3) < 2.4 or signf(angle_difference(a, next)) != signf(angle_difference(a, b)): next += signf(angle_difference(a, b)) * PI / 2.
        var corner := c + Vector3(signf(cos(next)) * 8.3, player.global_position.y, signf(sin(next)) * 8.3)
        await walk(corner, 500, .6)

func leg_bed() -> bool:
    await route([Vector3(12, -8, 0), Vector3(6.4, -8, 0), Vector3(6, -8, 12.4), Vector3(4.4, -8, 12.4), Vector3(-5, -12.6, 12.4), Vector3(-5, -12.6, 8.4)], "down to the bed")
    check(tower.get("BedLetters") == "FAAC./FBBC./.G.EE/.GHHD/....D", "the bed: %s" % tower.get("BedLetters"))
    for bar in SOLUTION:
        var post := thing("Bed").get_node("Pull" + bar) as Node3D
        await around_rim(post.global_position)
        if not await pull("Bed", bar): return false
        if talk: print(bar, " ", tower.get("BedLetters"), " %.1v" % player.global_position)
    check(thing("Bed").get("Bared") and tower.get("BedLetters") == "...AA/BB.CD/EE.CD/FG.HH/FG...", "nine studs lie bare: %s" % tower.get("BedLetters"))
    return true
func bed():
    await open_house("handle")
    await put(Vector3(12, -7.95, 0), Vector3(6, -8, 0))
    if not await leg_bed(): return false
    # What has been set stays set, even if the hero goes away.
    var before: String = tower.get("BedLetters")
    tower.free()
    root.get_node("GameInput").call("Settle")
    tower = load(FORGE).instantiate()
    root.add_child(tower)
    current_scene = tower
    bind()
    await tick(30)
    return check(tower.get("BedLetters") == before, "the bars stand where they stood: %s" % tower.get("BedLetters"))

func leg_bridge() -> bool:
    await around_rim(Vector3(-5, -12.6, 8.4))
    await route([Vector3(-5, -12.6, 8.4), Vector3(-6, -12.6, 12.4), Vector3(4.4, -8, 12.4), Vector3(6, -8, 9), Vector3(6, -8, -15)], "up to the row")
    check(await wait_until(func(): return absf(thing("Spill").global_position.y + 6.5) < .1, 200), "the third ring hangs in line")
    if not await pierce("PourRow", Vector3(5.6, -8, -15), Vector3(-1, -6.5, -15), func(): return thing("Bed").get("Pouring"), "feed, vent and spill"): return false
    check(await wait_until(func(): return thing("Bed").get("Full"), 700), "the metal reaches the bell")
    if not await turn("BedChute", Vector3(0, 0, -1.1)): return false
    if not check(await wait_until(func(): return did("cast"), 400), "what was empty is iron now"): return false
    check(await wait_until(func(): return is_open("BridgeGate"), 900), "it lies over the pit")
    await route([Vector3(5.2, -8, -12), Vector3(5.2, -8, 9), Vector3(6, -8, 12.4), Vector3(4.4, -8, 12.4), Vector3(-6, -12.6, 12.4), Vector3(-12.8, -12.6, 9), Vector3(-12.8, -11.2, 3), Vector3(-15.2, -11.2, 2.8), Vector3(-20, -11.2, 2.8), Vector3(-20, -11.2, -6.8), Vector3(-24.8, -11.2, -6.8), Vector3(-29, -11.2, -6.8)], "over the crooked bridge", .5)
    return check(absf(player.global_position.y + 11.2) < .12, "on the far side, %.2f" % player.global_position.y)
func bridge():
    await open_house("handle")
    await put(Vector3(-5, -12.55, 8.4), Vector3(-5, -12.6, 0))
    for bar in SOLUTION: thing("Bed").call("Pull", "ABCDEFGH".find(bar[0]), 1 if bar[1] in "ES" else -1)
    return await leg_bridge()

func leg_temper() -> bool:
    if not await pierce("Sleeves", Vector3(-29.4, -11.2, -2), Vector3(-34, -9.7, -2), func(): return did("sleeves"), "four sleeves"): return false
    check(await wait_until(func(): return is_open("CourtGate"), 120), "the court is open")
    await route([Vector3(-40, -11.2, -4.6), Vector3(-47.6, -11.2, -2)], "to the white line")
    return true
func temper():
    await open_house("cast")
    await put(Vector3(-29, -11.15, -6.8), Vector3(-34, -11.2, -2))
    return await leg_temper()

# ---- the Smith ------------------------------------------------------------------------------------------------------------
func smith() -> Node3D: return thing("Lair").get("Boss")
func doing() -> String: return smith().get("Doing")
func from_court(a: float, r: float) -> Vector3: return YARD + Vector3(cos(a), 0, sin(a)) * r

## Around the middle of the court, at this distance from it, to a turn.
func orbit(a: float, r: float, limit := 900) -> void:
    for i in limit:
        var off := player.global_position - YARD
        var here := atan2(off.z, off.x)
        var left := angle_difference(here, a)
        if absf(left) < .1 and absf(Vector2(off.x, off.z).length() - r) < 1.2: break
        look(from_court(here + clampf(left, -.35, .35), r))
        await tick(1, ["move_forward"])
    keys([])

## First lesson: outside while it glows, one shutter, across, and the spear on the haft.
func lesson1() -> bool:
    for attempt in 6:
        if smith().get("Stage") > 0: return true
        await orbit(PI * .25, 11.6)
        if not await wait_until(func(): return doing() == "Lean", 900): return false
        await shoot(func(): return thing("Shutter1").global_position)
        await equip(SPEAR)
        for i in 260:
            if doing() != "Lean": break
            var away := flat(player.global_position, YARD)
            look(YARD)
            if thing("Quarter1").get("Now") in [1, 2] and away < 11.: await tick(1, []); continue
            if away > 2.6: await tick(1, ["move_forward"])
            else:
                await tick(2, ["move_forward", "attack"])
                await tick(20, [])
        await wait_until(func(): return doing() in ["Rest", "Flinch", "Flood", "Shove"], 200)
    return smith().get("Stage") > 0

## Second lesson: stand on the lit plate, leave it in time, and throw.
func lesson2() -> bool:
    for attempt in 14:
        if smith().get("Stage") > 1: return true
        if talk: print("  try %d: %s, line %.1f, at %.1v" % [attempt, doing(), tower.get("InLine"), player.global_position])
        if tower.get("InLine") <= 0.:
            var armed := -1
            for i in 300:
                armed = tower.get("Armed")
                if armed >= 0: break
                await tick(1)
            if armed < 0: continue
            var plate: Vector3 = tower.get("Plates")[armed]
            var a := atan2(plate.z - YARD.z, plate.x - YARD.x)
            await orbit(a, 12.6)
            await stand(plate, YARD, .5)
            await wait_until(func(): return doing() == "Thrust" and smith().get("StateTimeNow") > .76, 400)
            for i in 40:
                look(player.global_position + Vector3(-sin(a), 0, cos(a)) * 4)
                await tick(1, ["move_forward", "sprint"])
            keys([])
            if not await wait_until(func(): return tower.get("InLine") > 0., 60): continue
        # To the mark at the north wall, around the ring.
        var mark := Vector3(-54.4, -11.2, -16.8)
        for i in 420:
            if flat(player.global_position, mark) < .5: break
            var off := player.global_position - YARD
            var goal := mark
            if player.global_position.x < -60. and player.global_position.z > -14.: goal = from_court(atan2(off.z, off.x) + .3 * signf(angle_difference(atan2(off.z, off.x), atan2(mark.z - YARD.z, mark.x - YARD.x))), 13.4)
            look(goal)
            await tick(1, ["move_forward", "sprint"])
        keys([])
        await stand(mark, Vector3(-61.5, -9.7, -16.8), .15)
        if talk: print("  throw with %.1f s left, %.1v" % [tower.get("InLine"), player.global_position])
        await hurl(SPEAR, Vector3(-61.5, -9.6, -16.8))
        if talk: print("  struck %d" % thing("Cuffs").get("Struck"))
        await recall()
        await tick(20)
    return smith().get("Stage") > 1

## Third lesson: onto the step while it is dull, and through everything.
func lesson3() -> bool:
    if not await wait_until(func(): return doing() == "Kneel", 900): return false
    for attempt in 12:
        if smith().get("Fallen"): return true
        # Wait in the north, where no iron lies.
        await walk(Vector3(-54.2, -11.2, -.6), 500, .5)
        await wait_until(func(): return thing("FloorIron").get("Now") in [1, 2], 1500)
        await route([Vector3(-54.2, -11.2, .4), Vector3(-54.2, -9, 5.6), Vector3(-53.6, -9, 8)], "onto the step", .3)
        await stand(Vector3(-53.4, -9, 8), Vector3(-60, -8, 8), .12)
        var eye := thing("HammerEye").global_position
        await hurl(SPEAR, thing("Nest1").global_position + (eye - thing("Nest1").global_position) * 0. + Vector3.UP * .12)
        await recall()
        await tick(10)
    return smith().get("Fallen")

func leg_line() -> bool:
    immortal = true
    wounds = 0
    await route([Vector3(-50.5, -11.2, -2), Vector3(-54, -11.2, -2)], "over the white line")
    check(await wait_until(func(): return doing() == "Rest", 300), "he gets up")
    var from := Engine.get_physics_frames()
    if not check(await lesson1(), "the first collar"): return false
    if not check(await lesson2(), "the second collar"): return false
    if not check(await lesson3(), "the third collar, after %d hearts lost" % wounds): return false
    if talk: print("  he has understood after %d seconds, %d hits taken" % [(Engine.get_physics_frames() - from) / Engine.physics_ticks_per_second, wounds])
    immortal = false
    check(await wait_until(func(): return did("warden"), 700), "he turns the point to the ground")
    await wait_until(func(): return is_open("CourtExit"), 200)
    await route([Vector3(-58, -11.2, -2), Vector3(-68, -11.2, -8), Vector3(-80, -11.2, -2), Vector3(-88, -11.2, -2)], "to the last room", .6)
    return true
func line():
    await open_house("sleeves")
    await put(Vector3(-47.6, -11.15, -2), YARD)
    return await leg_line()

func leg_cup() -> bool:
    check(thing("CupSmith").visible, "he sits at the table")
    check(not tower.get("Finished"), "not over yet")
    await stand(Vector3(-92.5, -11.2, -2.3), Vector3(-92.5, -11.2, -.8), .25)
    if not check(player.get("OfferedPrompt") == "Drink", "a second cup: '%s'" % player.get("OfferedPrompt")): return false
    await press("use")
    await tick(60)
    check(tower.get("Finished") and bag().call("Has", "spear") and is_open("ThawDoor"), "the spear is his, and the door opens")
    return true
func cup():
    await open_house("warden")
    await put(Vector3(-88, -11.15, -2), Vector3(-94, -11.2, -2))
    return await leg_cup()

# ---- the side rooms ----------------------------------------------------------------------------------------------------
func blue():
    await open_house("cold")
    await put(Vector3(42, 7.85, -34), Vector3(48, 7.8, -34))
    await route([Vector3(46.4, 7.8, -34), Vector3(47.4, 7.8, -31)], "in")
    check(not frozen("Rungs"), "a blank wall")
    if not await turn("BlueCrank"): return true
    check(await wait_until(func(): return frozen("Rungs"), 400), "the cold makes rungs")
    if not await climb_up(Vector3(51.2, 7.8, -33), Vector3(54, 7.8, -33), 14.4): return true
    return check(player.global_position.y > 14.2, "at the coffer, %.1f" % player.global_position.y)

func quiver():
    await open_house("stack")
    var c := Vector3(-48.5, 1.4, -29)
    await put(c + Vector3(3.6, .05, 3.6), c)
    if not check(await rise(c, 19.4, Vector3(-48.5, 14, -39.6)), "over to the niche: %.1v" % player.global_position): return true
    await homewards(Vector3(-51.1, 15.4, -47.9), Vector3(-47.4, 14, -41.4), Vector3(-51.1, 14, -41.4))
    check(cut("QuiverTie") and did("quiver"), "the axe comes home through the line")
    check(await wait_until(func(): return is_open("QuiverGate"), 100), "the grille is down")
    return check(await walk(Vector3(-47.9, 14, -45), 400), "in")

func rejects():
    await open_house("handle")
    await put(Vector3(-2, -12.55, 12), Vector3(-2, -12.6, 18))
    await route([Vector3(-2, -12.6, 16.6)], "in")
    if not await turn("RejectWinch", Vector3(-1.1, 0, 0)): return true
    check(not is_open("RejectGate"), "the winch turns in vain")
    await route([Vector3(-3, -12.6, 18)], "to the tray")
    if not await turn("TrayTap", Vector3(1.1, 0, .2)): return true
    await tick(130)
    await stand(Vector3(-4.6, -12.6, 17.6), Vector3(-6, -12.6, 17.4), .25)
    check(player.get("OfferedPrompt") == "Take the spiral", "cold enough: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    await tick(20)
    await route([Vector3(-1, -12.6, 18.6)], "to the winch")
    if not await turn("RejectWinch", Vector3(-1.1, 0, 0)): return true
    return check(did("rejects") and await wait_until(func(): return is_open("RejectGate"), 100), "the grate is up")

# ---- what may go wrong -------------------------------------------------------------------------------------------------
## Glowing metal costs a heart and brings the hero back.
func burnt():
    await open_house("latch")
    await put(Vector3(43, .05, 0), Vector3(36, 0, 0))
    if not await turn("StepTip"): return true
    await wait_until(func(): return thing("FirstStep").get("Full"), 300)
    var before: int = player.get("Hearts")
    await route([Vector3(40.6, 0, 0)], "to the edge", .4)
    for i in 200:
        look(Vector3(30, 0, 0))

        await tick(1, ["move_forward"])
        if player.get("Hearts") < before: break
    keys([])
    await tick(40)
    return check(player.get("Hearts") == before - 1 and player.global_position.x > 41., "one heart less, back on the bank: %d of %d at %.1v" % [player.get("Hearts"), before, player.global_position])

## Snow that comes too early: the casting stays short, and one can try again.
func early():
    await open_house("stack")
    await put(Vector3(14, -7.95, -12.6), Vector3(18, -8, -5))
    await pull("SmallBed", "FS")
    await pull("SmallBed", "DN")
    await turn("ShopPour")
    check(thing("SmallBed").get("Pouring"), "it runs")
    thing("ShopChute").emit_signal("tree_entered") if false else null
    thing("SmallBed").call("Quench")
    await tick(30)
    check(not thing("SmallBed").get("Pouring") and not did("bent"), "too short")
    check(thing("SmallBed").call("Pour"), "once more")
    check(await wait_until(func(): return thing("SmallBed").get("Full"), 400), "now to the end")
    thing("SmallBed").call("Quench")
    return check(await wait_until(func(): return did("bent"), 300), "a handle after all")

## The bars never go through each other, the furnace stays shut, and everything can be put back.
func stuck():
    await open_house("handle")
    var bed_ := thing("Bed")
    check(not bed_.call("Pull", 0, -1) and not bed_.call("Pull", 5, -1) and not bed_.call("Pull", 3, -1), "stag, snake and bird have no room")
    check(not bed_.call("Pour"), "the furnace stays shut")
    var dice := RandomNumberGenerator.new()
    dice.seed = 4
    var worst := 0
    for i in 400:
        bed_.call("Pull", dice.randi_range(0, 7), 1 if dice.randf() < .5 else -1)
        var letters_: String = bed_.get("Letters")
        for bar in "ABCDEFGH": worst = maxi(worst, absi(letters_.count(bar) - 2))
    check(worst == 0, "every bar keeps its two fields")
    bed_.call("Restore")
    return check(tower.get("BedLetters") == "FAAC./FBBC./.G.EE/.GHHD/....D", "all back: %s" % tower.get("BedLetters"))

## The spear is on loan: outside it is gone, and it lies on the anvil again.
func loan():
    await open_house("ranks")
    check(bag().call("Has", "spear"), "he has it in the forge")
    await to_island()
    check(not bag().call("Has", "spear"), "but not on the island")
    current_scene.free()
    root.get_node("GameInput").call("Settle")
    tower = load(FORGE).instantiate()
    root.add_child(tower)
    current_scene = tower
    bind()
    await tick(30)
    check(thing("Spear") != null and is_open("RailGate") and is_open("LaneGate"), "it lies on the anvil, and every door is still open")
    await open_house("end")
    await to_island()
    check(bag().call("Has", "spear"), "after the trial it is his")
    # Whoever owned one before the forge was built does not lose it.
    await open_house("hot+spear")
    check(thing("LaneGate") != null and not did("spear"), "his own does not count as the gift")
    await put(Vector3(3, 1.45, 0), Vector3(-.6, 1.4, -2))
    await stand(Vector3(-.6, 1.4, -1.1), Vector3(-.6, 1.4, -2.2), .2)
    await press("use")
    for i in 60:
        await tick(10)
        if state() != FIND: break
        await press("use")
    check(did("spear"), "he takes the other one")
    await to_island()
    return check(bag().call("Has", "spear"), "and still has one outside")

## Whoever starts with everything finds the spear all the same, once.
func gifted():
    await open_house("hot", true)
    check(bag().call("Has", "spear") and not did("spear") and thing("Spear") != null, "it waits on the anvil")
    await put(Vector3(3, 1.45, 0), Vector3(-.6, 1.4, -2))
    await stand(Vector3(-.6, 1.4, -1.1), Vector3(-.6, 1.4, -2.2), .2)
    await press("use")
    for i in 60:
        await tick(10)
        if state() != FIND: break
        await press("use")
    await wait_until(func(): return is_open("LaneGate"), 200)

    return check(did("spear") and is_open("LaneGate"), "taken")

## No gap is crossed on the wing.
func banks():
    for spot in [["quarry", Vector3(28.6, 6.4, -25), Vector3(37, 7.8, -25)], ["latch", Vector3(38.8, 0, 4.4), Vector3(33, 1.4, 4.4)], ["handle", Vector3(-13.6, -12.6, -12), Vector3(-25, -11.2, -6.8)], ["handle", Vector3(-13, -8, -13.4), Vector3(-25, -11.2, -6.8)]]:
        await open_house(spot[0])
        await put(spot[1] + Vector3.UP * .05, spot[2])
        var down := await leap(spot[1], spot[2])
        check(flat(down, spot[2]) > 2.2 or down.y < spot[2].y - .5, "%s: %.1v" % [spot[0], down])
    # Into the slag, and back for nothing.
    await open_house("handle")
    var before: int = player.get("Hearts")
    await put(Vector3(-13, -12.55, 10), Vector3(-20, -12.6, 10))
    for i in 300:
        look(Vector3(-20, 0, 10))
        await tick(1, ["move_forward"])
        if player.global_position.x > -12. and i > 60: break
    keys([])
    await tick(30)
    return check(player.global_position.y > -13. and player.get("Hearts") == before, "the pit hands the hero back: %.1v" % player.global_position)

## He never takes the last heart.
func mercy():
    await open_house("sleeves")
    await put(Vector3(-47.6, -11.15, -2), YARD)
    await route([Vector3(-50.5, -11.2, -2), Vector3(-54, -11.2, -2)], "over the line")
    await wait_until(func(): return doing() == "Rest", 300)
    var least := 99
    var halts := 0
    var was := ""
    for i in 5400:
        # Straight at him, without a shield.
        look(smith().global_position)
        await tick(1, ["move_forward"] if flat(player.global_position, smith().global_position) > 1.6 else [])
        least = mini(least, player.get("Hearts"))
        if doing() == "Halt" and was != "Halt": halts += 1
        was = doing()
        if halts == 2: break
    keys([])
    check(halts >= 1, "he lowers the hammer: %d times" % halts)
    return check(least >= 1 and player.get("Hearts") > 0, "nobody dies here, least %d" % least)

## A new attempt after a defeat, and nothing glows any more.
func again_():
    await open_house("sleeves")
    await put(Vector3(-47.6, -11.15, -2), YARD)
    await route([Vector3(-50.5, -11.2, -2), Vector3(-54, -11.2, -2)], "in")
    await wait_until(func(): return doing() == "Lean", 900)
    for i in 80:
        if player.get("Hearts") <= 0: break
        await tick(70, ["debug_hit"] if i % 2 == 0 else [])
    keys([])
    check(player.get("Hearts") <= 0, "the hero falls")
    await tick(280)
    check(player.get("Hearts") == player.get("MaxHearts") and player.global_position.x > -51., "and wakes before the court: %.1v" % player.global_position)
    return check(is_open("CourtGate") and smith().get("Asleep") and smith().get("Health") == 3, "the Smith waits again")

## Rooms do not overlap.
## Nothing of one room reaches into another one. The insides are given as west, east, floor, ceiling, north, south.
const INSIDES := {"BankedFire": [46, 60, 0, 6.5, -6, 6], "FirstCasting": [31, 45, -2.2, 8, -7, 7], "TwoChimneys": [8, 30, 1.4, 12, -13, 13], "IceQuarry": [2, 21, 1.4, 13.5, -36, -14],
    "SnowEngine": [22, 44, 1.4, 15, -38, -19], "BlueRoom": [45, 57, 7.8, 19.5, -39, -27], "CokeOvens": [2, 21, -1.6, 9, 14, 34], "SplitFlue": [22, 44, -1.6, 10, 19, 38], "AnvilAtTheRail": [-8, 7, 1.4, 9.4, -7, 7],
    "RingsInWool": [-38, -9, 1.4, 8.6, -6, 6], "CrookedRanks": [-58, -39, 1.4, 10, -18, 6], "Smokestack": [-54, -43, 1.4, 28.4, -34.5, -23.5], "OldQuiver": [-53, -44, 14, 20, -48, -39], "OldFlue": [-37.6, 1, -8, 23.4, -31, -27],
    "SootRoom": [2, 17, -8, -2, -31, -20.5], "PatternShop": [9, 29, -8, -1, -15, 13], "Foundry": [-26, 8, -17, -1, -17, 13.4], "CastingRejects": [-8, 4, -12.6, -6.4, 14.4, 26], "TemperWalk": [-50, -27, -11.2, -3.6, -14, 6],
    "WhiteLine": [-85, -51, -11.2, -1.2, -19, 15], "SecondCup": [-100, -86, -11.2, -4.4, -9, 5]}
func rooms():
    await open_house("end")
    var point := PhysicsPointQueryParameters3D.new()
    point.collision_mask = 1
    var found := {}
    var seen := 0
    for name in INSIDES:
        var b: Array = INSIDES[name]
        var low := Vector3(b[0], b[2], b[4]) + Vector3.ONE * .15
        var size := Vector3(b[1], b[3], b[5]) - Vector3.ONE * .15 - low
        var steps := Vector3i((size / .8).ceil())
        for i in steps.x + 1: for j in steps.y + 1: for k in steps.z + 1:
            # The way into the shop from above, and the cage in it, belong to both.
            point.position = low + size * Vector3(i, j, k) / Vector3(steps)
            for h in tower.get_world_3d().direct_space_state.intersect_point(point, 6):
                var other: Node = h.collider
                while other.get_parent() != tower and other != tower: other = other.get_parent()
                seen += 1
                if other.name == name: continue
                var pair := "%s in %s" % [other.name, name]
                if not found.has(pair): found[pair] = "%.1v" % point.position
    if talk: print("  ", found)
    found.erase("TwoChimneys in PatternShop")
    return check(found.is_empty() and seen > 4000 and INSIDES.keys().all(has), "rooms keep apart, %d points inside of something: %s" % [seen, found])

func downed():
    await open_house("end")
    check(thing("Lair").get("Boss") == null and is_open("CourtExit") and is_open("ThawDoor"), "nobody fights here any more")
    check(not thing("AnvilSmith").visible and not thing("FoundrySmith").visible and thing("CupSmith").visible, "he only sits with his cup")
    await put(Vector3(-54, -11.15, -2), Vector3(-80, -11.2, -2))
    await route([Vector3(-68, -11.2, -2), Vector3(-80, -11.2, -2), Vector3(-88, -11.2, -2)], "through the court")
    return check(player.get("Hearts") == player.get("MaxHearts"), "and nothing burns")

## What has been opened stays open, and the way back is short.
func kept():
    await open_house("cast")
    check(is_open("LatchGate") and thing("FirstStep").get("Now") == 2 and is_open("ColdGate") and is_open("HeatGate") and is_open("RailGate") and is_open("FlueGate") and is_open("BridgeGate"), "every gate is open")
    check(not thing("Cage").get("Held"), "the cage runs")
    await put(Vector3(-24.8, -11.15, -6.8), Vector3(-20, -11.2, -6.8))
    await route([Vector3(-20, -11.2, -6.8), Vector3(-20, -11.2, 2.8), Vector3(-13, -11.2, 2.8), Vector3(-12.8, -12.6, 9), Vector3(-6, -12.6, 12.4), Vector3(4.4, -8, 12.4), Vector3(6, -8, 9), Vector3(6, -8, 0), Vector3(12, -8, 0)], "back over the bridge to the shop", .5)
    return true

## On the island: the pass is free, the chain has fallen, and the hero stands above the forge.
func thaw():
    await open_house("end")
    await to_island()
    check(not has("PassIce") and has("ForgeSmoke2") and has("ChimneyWind"), "no ice, smoke from every chimney, wind in the great one")
    var pass_: Vector3 = thing("ForgePass").global_position
    check(absf(pass_.y - current_scene.call("HeightAt", pass_.x, pass_.z)) < .2, "he comes out on the pass: %.1v" % pass_)
    await put(pass_, pass_ + Vector3(-4, 0, -1))
    await tick(400)
    check(player.is_on_floor() and flat(player.global_position, pass_) < 1., "and stands there: %.1v" % player.global_position)
    return check(current_scene.get_node("TheSink/GreatSeal").get("Holding") == 0, "no chain holds any more")

func has(name: String) -> bool: return current_scene.find_child(name, true, false) != null

## From the tunnel into the forge, and out again.
func tied():
    await to_island()
    check(is_open("ForgeGrille"), "the grille is open")
    await put(Vector3(536, 76.05, 188), Vector3(532, 76, 186))
    check(not has("Find_spear"), "nothing lies on the rest")
    for i in 700:
        if not is_instance_valid(player) or current_scene.name != "World": break
        look(Vector3(524, 76, 186.2))
        await tick(1, ["move_forward"])
        if not current_scene: break
    keys([])
    await tick(90)
    tower = current_scene
    if not check(current_scene.name == "ForgeInTheSnow", "through the iron door: %s" % current_scene.name): return true
    bind()
    await tick(60)
    check(flat(player.global_position, Vector3(58.2, 0, 0)) < 1., "before the coals: %.1v" % player.global_position)
    for i in 700:
        if not is_instance_valid(player) or current_scene.name != "ForgeInTheSnow": break
        look(Vector3(66, 0, 0))
        await tick(1, ["move_forward"])
        if not current_scene: break
    keys([])
    await tick(120)
    bind()
    return check(current_scene.name == "World" and flat(player.global_position, Vector3(527.6, 0, 186)) < 1.5, "and back in the tunnel: %.1v" % player.global_position)

## The whole house in one go, without the side rooms.
func house():
    await put(Vector3(58.2, .05, 0), Vector3(50, 0, 0))
    for leg in ["banked", "casting", "quarry", "engine", "coke", "split", "anvil", "wool", "ranks", "stack", "flue", "shop", "bed", "bridge", "temper", "line", "cup"]:
        if not check(await call("leg_" + leg) == true, "leg " + leg): return true
        await come_back(leg)
        if talk: print("  after %s: %d minutes of play" % [leg, Engine.get_physics_frames() / 3600])
    return true
