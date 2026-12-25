# Plays the Overgrown Crypt with real inputs, on a journey with sword, shield, torch, glider, bow and axe. After dotnet build:
#   godot --headless --path . --fixed-fps 60 --script tools/test_crypt.gd -- --only=cut_,well
# Scenarios are independent, so run several processes side by side. Without --only all run in turn.
# Every room is a leg that starts at its entrance and is played on foot; "whole" joins all legs.
extends "res://tools/test_drowned_mill.gd"

const CRYPT := "res://scenes/OvergrownCrypt.tscn"
const VAULTS := ["cut_", "taper", "well", "nest", "train", "listen", "grave", "bench", "ash", "scribes", "leaf1", "leaf2", "leaf3", "carving", "rest_", "slabs_", "crown", "side",
    "garden", "name_", "niche", "crank_", "orders", "nine", "gaps", "trunk", "moss", "hoods", "bare", "seams", "apart", "fallen", "after", "sword_", "deep", "knot_", "whole"]
const MIDST := Vector3(-50, -19.6, -32)

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
        talk = talk or arg == "--talk"
    for name in VAULTS:
        if only.is_empty() or only.has(name):
            scenario = name
            await open_house("")
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
    print("Crypt %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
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
    tower = load(CRYPT).instantiate()
    tower.call("Prepare", step, full)
    root.add_child(tower)
    current_scene = tower
    bind()
    await tick(30)

func leaves() -> String: return tower.get("Leaves")
func open_(name: String) -> bool: return thing(name).get("Open")
func firm(name: String) -> bool: return thing(name).get("Firm")

## Two blows with the greatsword, from where the hero stands, until something is true.
func smash(at_: Vector3, toward: Vector3, done: Callable, what: String) -> bool:
    await stand(at_, toward, .2)
    await equip(GREAT)
    for i in 7:
        if done.call(): break
        await swing(toward)
        await tick(20)
    return check(done.call(), what)

# ---- the upper rooms ------------------------------------------------------------------------------------------
func leg_cut_() -> bool:
    await route([Vector3(0, 5, -61), Vector3(0, -1.5, -46.4)], "down the stair")
    var roots := thing("Sucker")
    var seen := {}
    for i in 900:
        seen[roots.get("Open")] = true
        await tick(1)
        if seen.size() == 2 and not roots.get("Open"): break
    check(seen.size() == 2, "the lamp lets the roots come and go")
    await stand(Vector3(0, -1.5, -45.4), Vector3(0, -1.5, -40), .2)
    await wait_until(func(): return roots.get("Open"), 700)
    await route([Vector3(0, -1.5, -41.6), Vector3(0, -1.5, -37.6)], "through while the lamp is there")
    return check(player.global_position.z > -38.4, "at %.1v" % player.global_position)
func cut_():
    return await leg_cut_()

func leg_taper() -> bool:
    check(not open_("TaperCurtain"), "the way is shut")
    await stand(Vector3(2.7, -1.5, -34.4), Vector3(2.7, -1.5, -32.8), .15)
    await equip(SWORD)
    await press("torch")
    await tick(50)
    check(player.get("TorchLit"), "a torch")
    await tick(80, ["block"])
    keys([])
    if not check(did("taper"), "the brazier burns"): return false
    check(await wait_until(func(): return open_("TaperCurtain"), 240), "and the roots stay away")
    await press("torch")
    await route([Vector3(.6, -1.5, -34), Vector3(0, -1.5, -31.6), Vector3(0, -1.5, -27.4)], "to the well")
    return true
func taper():
    await put(Vector3(0, -1.45, -37.6), Vector3(0, -1.5, -30))
    return await leg_taper()

func leg_well() -> bool:
    check(not firm("WellSpan") and thing("WellSpan").get("Lit"), "in the light there is no bridge")
    if not await turn("WellCrank"): return false
    check(await wait_until(func(): return firm("WellSpan"), 420) and did("well"), "in the shade it grows")
    await route([Vector3(0, -1.5, -25), Vector3(0, -1.5, -23.8), Vector3(0, 0, -14.6)], "over it")
    check(absf(player.global_position.y) < .12, "on the far side, %.2f" % player.global_position.y)
    check(not thing("TrunkDoor3").get("IsOpen"), "the trunk is shut from here")
    await route([Vector3(8.6, 0, -13), Vector3(14.6, 0, -13)], "on to the aisle")
    return true
func well():
    await open_house("taper")
    await put(Vector3(0, -1.45, -27.4), Vector3(0, -1.5, -20))
    return await leg_well()

func leg_nest() -> bool:
    immortal = true
    await route([Vector3(16.4, 0, -16.6), Vector3(22, 0, -17)], "down the aisle")
    check(foes().size() == 2, "two of them nest here: %d" % foes().size())
    await equip(SWORD)
    check(await brawl(4000) and await wait_until(func(): return did("nest"), 60), "not any more")
    immortal = false
    check(not open_("NestCurtain"), "the way on is shut")
    await route([Vector3(27.6, 0, -18), Vector3(27, 0, -23.4)], "to the rope")
    await stand(Vector3(25.9, 0, -23.8), Vector3(24.6, 0, -23.8), .15)
    await equip(AXE)
    await swing(thing("NestTie").global_position)
    if not check(await wait_until(func(): return did("reflector"), 60), "one blow with the axe"): return false
    check(await wait_until(func(): return open_("NestCurtain"), 400), "the mirror falls into the ray and sends it to the bud")
    await route([Vector3(28, 0, -20), Vector3(31, 0, -17), Vector3(37.4, 0, -17)], "to the caskets")
    return true
func nest():
    await open_house("well")
    await put(Vector3(14.6, .05, -13), Vector3(20, 0, -16))
    return await leg_nest()

func leg_train() -> bool:
    check(not firm("TrainSpan") and not open_("TrainCurtain"), "no way across, and none out")
    if not await turn("TrainCrankWest"): return false
    check(await wait_until(func(): return did("near"), 400), "the roots of the first casket let go")
    check(await wait_until(func(): return firm("TrainSpan"), 500), "in its shadow the span grows")
    check(not did("far") and not open_("TrainCurtain"), "but the exit is still dark")
    if not await turn("TrainCrankWest"): return false
    check(await wait_until(func(): return did("far"), 400), "then the second one falls")
    check(await wait_until(func(): return open_("TrainCurtain"), 300), "and its mirror lights the bud of the exit")
    await route([Vector3(39.6, 0, -18), Vector3(43, 0, -18), Vector3(47, .6, -18), Vector3(51, 1.2, -18), Vector3(54.4, 1.2, -17)], "over both lids", .3)
    check(absf(player.global_position.y - 1.2) < .12, "on the far bank, %.2f" % player.global_position.y)
    await route([Vector3(55, 1.2, -12.6), Vector3(55, 1.2, -7), Vector3(53, 1.2, -6), Vector3(35, -7, -6), Vector3(28, -7, -5.4)], "down to the graves")
    return true
func train():
    await open_house("reflector")
    await put(Vector3(37.4, .05, -17), Vector3(43, 0, -17))
    return await leg_train()

# ---- the graves -------------------------------------------------------------------------------------------------
func leg_listen() -> bool:
    if not await turn("HollowCrank"): return false
    check(did("hollow") and thing("TrunkDoor7").get("IsOpen") and thing("TrunkDoor3").get("IsOpen"), "the trunk opens, here and at the well")
    check(not thing("TrunkDoor11").get("IsOpen") and not thing("TrunkDoor15").get("IsOpen"), "but not further down")
    check(not open_("ListenCurtain"), "roots before the arch")
    await stand(Vector3(23.2, -7, 4.2), thing("ListenLamp").global_position, .2)
    check(player.get("OfferedPrompt") == "Turn up the wick", "a lamp with a wick: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    check(await wait_until(func(): return open_("ListenCurtain"), 240), "whoever has no torch turns up the lamp")
    await route([Vector3(22, -7, 5.4), Vector3(22, -7, 11)], "to the grave")
    return true
func listen():
    await open_house("near")
    await put(Vector3(28, -6.95, -5.4), Vector3(20, -7, 0))
    return await leg_listen()

func leg_grave() -> bool:
    check(not thing("GraveDoor").get("IsOpen"), "the way on is shut")
    await stand(Vector3(23.3, -7, 15.4), Vector3(23.3, -7, 16.6), .2)
    check(str(player.get("OfferedPrompt")).begins_with("Take"), "the greatsword is within reach: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    await tick(20)
    check(state() == FIND, "it is held up, state %d" % state())
    for i in 60:
        if state() != FIND: break
        await press("use")
        await tick(10)
    check(did("greatsword") and current_scene.get_node("UI/Hud/Satchel").call("Has", "greatsword"), "it is in the satchel")
    await tick(110)
    check(thing("GraveDoor").get("IsOpen"), "the door opens")
    await route([Vector3(27.6, -7, 14.8), Vector3(31, -7, 18), Vector3(37.4, -7, 18)], "to the mason")
    return true
func grave():
    await open_house("hollow")
    await put(Vector3(22, -6.95, 11), Vector3(24, -7, 18))
    return await leg_grave()

func leg_bench() -> bool:
    if not await smash(Vector3(39, -7, 18), Vector3(41, -7, 18), func(): return did("panel1"), "the first wall falls"): return false
    await route([Vector3(43.4, -7, 18), Vector3(46.6, -7, 12)], "behind it")
    check(not open_("BenchCurtain"), "roots before the next arch")
    if not await smash(Vector3(47, -7, 10.8), Vector3(47, -7, 8.7), func(): return did("panel2"), "and the second"): return false
    check(await wait_until(func(): return open_("BenchCurtain"), 300), "the lamp behind it shines through the whole room")
    await route([Vector3(46, -7, 14), Vector3(47, -7, 24.4), Vector3(47, -7, 30.6)], "through")
    return true
func bench():
    await open_house("greatsword")
    await put(Vector3(37.4, -6.95, 18), Vector3(41, -7, 18))
    return await leg_bench()

func leg_ash() -> bool:
    check(not open_("AshCurtain"), "roots before a wall")
    if not await turn("AshWick"): return false
    check(await wait_until(func(): return open_("AshCurtain"), 300), "the lamp draws them back")
    check(firm("AshSpan"), "behind the wall it is still dark")
    if not await smash(Vector3(36.8, -7, 39.7), Vector3(34.8, -7, 39.7), func(): return did("ash"), "the wall falls"): return false
    check(await wait_until(func(): return not firm("AshSpan"), 300), "and now the light takes the bridge away")
    await route([Vector3(35, -7, 39.8), Vector3(32, -7, 39.7)], "through the arch")
    check(await pluck("AshFeather", func(): return thing("AshLamp").get("Hooded")), "back through the arch: the hood falls")
    check(await wait_until(func(): return firm("AshSpan") and not open_("AshCurtain"), 400), "the way back closes, the way ahead grows")
    await route([Vector3(30.6, -7, 39), Vector3(20, -5.5, 39), Vector3(16, -5.5, 40), Vector3(11, -5.5, 40), Vector3(-7, -14, 40), Vector3(-9, -14, 39.4), Vector3(-9, -14, 33.6)], "over it and down to the scribes")
    return check(absf(player.global_position.y + 14.) < .12, "at %.1v" % player.global_position)
func ash():
    await open_house("panel2")
    await put(Vector3(47, -6.95, 30.6), Vector3(47, -7, 40))
    return await leg_ash()

# ---- the scribes and the theatre --------------------------------------------------------------------------------
func leg_scribes() -> bool:
    immortal = true
    await route([Vector3(-5, -14, 25)], "in")
    await wait_until(func(): return not foes().is_empty(), 90)
    check(foes().size() == 1, "something drops where the hero stood")
    await equip(GREAT)
    check(await brawl(3600) and await wait_until(func(): return did("weaver"), 60), "it does not get up again")
    immortal = false
    check(not open_("ScribeCurtain"), "the way on is shut")
    if not await smash(Vector3(10.2, -14, 30), Vector3(12.3, -14, 30), func(): return did("window"), "the plaster comes down"): return false
    check(thing("FloorLeaves").visible, "five leaves lie on the floor")
    check(await wait_until(func(): return open_("ScribeCurtain"), 300), "and the light opens the door across the hall")
    if not await smash(Vector3(0, -14, 12.4), Vector3(0, -14, 10.5), func(): return did("knock"), "through to the trunk"): return false
    check(thing("TrunkDoor11").get("IsOpen"), "the third door of the trunk is open")
    await route([Vector3(-4, -14, 27), Vector3(-9, -14, 30), Vector3(-14.6, -14, 30), Vector3(-23, -17.5, 30), Vector3(-27, -17.5, 30)], "down to the theatre")
    return true
func scribes():
    await open_house("ash")
    await put(Vector3(-9, -13.95, 33.6), Vector3(-5, -14, 25))
    return await leg_scribes()

func set_leaves(n: int, fronts: int, rears: int, from: Vector3, want: String) -> bool:
    for i in fronts:
        if not await turn("FrontWheel%d" % n): return false
        await tick(20)
    for i in rears:
        var before := leaves()
        var face: int = tower.get("RearFace")
        await stand(from, thing("RearFeather%d" % n).global_position, .3)
        if not check(await pluck("RearFeather%d" % n, func(): return tower.get("RearFace") != face), "the feather turns the rear drum"): return false
        await tick(40)
    return check(leaves() == want, "lit: %s" % leaves())

func leg_leaf1() -> bool:
    check(leaves() == "CD" and not open_("NearCurtain1") and open_("FarCurtain1"), "ivy and thorn: the first arch is shut")
    await stand(Vector3(-31.6, -17.5, 30.9), Vector3(-31.6, -17.5, 32.2), .15)
    await equip(AXE)
    await swing(thing("DrumTie").global_position)
    if not check(await wait_until(func(): return did("tie"), 60), "the rear drum is free"): return false
    await tick(40)
    check(leaves() == "BCD", "and has turned once: %s" % leaves())
    if not await set_leaves(1, 2, 1, Vector3(-30.4, -17.5, 27.4), "AC"): return false
    check(await wait_until(func(): return open_("NearCurtain1") and firm("Span1") and open_("FarCurtain1"), 400), "a light, a shadow, a light")
    await route([Vector3(-32.4, -17.5, 30), Vector3(-38, -17, 30), Vector3(-43.2, -16.1, 30), Vector3(-46, -16.1, 30)], "across the first gap", .35)
    check(did("leaf1"), "the first crossing counts")
    check(await wait_until(func(): return thing("StageBridge1").get("Place") == 0., 400), "a bridge comes down beside it")
    await route([Vector3(-49, -16.1, 30), Vector3(-53, -16.1, 30.1), Vector3(-58, -17.5, 30.6)], "to the names")
    return true
func leaf1():
    await open_house("knock")
    await put(Vector3(-27, -17.45, 30), Vector3(-34, -17, 30))
    return await leg_leaf1()

func leg_leaf2() -> bool:
    check(leaves() == "AC" and not open_("NearCurtain2"), "what was right before is wrong here: %s" % leaves())
    if not await set_leaves(2, 2, 2, Vector3(-60.4, -17.5, 31), "ABD"): return false
    check(await wait_until(func(): return open_("NearCurtain2") and firm("Span2") and open_("FarCurtain2"), 400), "a light, a shadow, a light")
    await route([Vector3(-58, -17.5, 27.6), Vector3(-58, -17, 21), Vector3(-58, -16.1, 16.2), Vector3(-57, -16.1, 14.6)], "across the second gap", .35)
    check(did("leaf2"), "the second crossing counts")
    await route([Vector3(-52, -16.1, 15), Vector3(-48, -16.1, 15), Vector3(-43.8, -17.5, 15)], "to the procession")
    return true
func leaf2():
    await open_house("leaf1")
    await put(Vector3(-58, -17.45, 30.6), Vector3(-58, -17, 20))
    return await leg_leaf2()

func leg_leaf3() -> bool:
    check(leaves() == "ABD" and not open_("NearCurtain3"), "and once more: %s" % leaves())
    # The feather is still behind its lid.
    await stand(Vector3(-43.6, -17.5, 10.4), thing("RearFeather3").global_position, .3)
    await shoot(thing("RearFeather3").global_position)
    check(tower.get("RearFace") == 1, "arrows stop at the lid")
    if not await smash(Vector3(-46.7, -17.5, 9.8), Vector3(-48.4, -17.5, 9.8), func(): return did("cap"), "the lid breaks"): return false
    if not await set_leaves(3, 1, 2, Vector3(-43.6, -17.5, 10.4), "CE"): return false
    check(await wait_until(func(): return open_("NearCurtain3") and firm("Span3") and open_("FarCurtain3"), 400), "a light, a shadow, a light")
    await route([Vector3(-42.4, -17.5, 15), Vector3(-37, -17, 15), Vector3(-31.6, -16.1, 15), Vector3(-30, -16.1, 15), Vector3(-26, -18.6, 15)], "across the third", .35)
    check(did("leaf3"), "the third crossing counts")
    await route([Vector3(-23.6, -18.6, 15), Vector3(-17.4, -21, 15), Vector3(-15.5, -21, 13), Vector3(-15.5, -21, 4.6)], "down to the carving")
    return true
func leaf3():
    await open_house("leaf2")
    await put(Vector3(-43.8, -17.45, 15), Vector3(-37, -17, 15))
    return await leg_leaf3()

# ---- the burial ------------------------------------------------------------------------------------------------------
func leg_carving() -> bool:
    if not await turn("LatchCrank"): return false
    check(did("latch") and thing("TrunkDoor15").get("IsOpen"), "the last door of the trunk")
    check(not thing("RestDoor").get("IsOpen"), "the way on is bolted")
    await route([Vector3(-16, -21, -3), Vector3(-19, -21, -7.2), Vector3(-23, -21, -7.2), Vector3(-25, -21, -2)], "around the carving")
    if not await smash(Vector3(-24, -21, 1.4), Vector3(-21.9, -21, 1.4), func(): return did("backing"), "the plaster on its back falls"): return false
    check(await wait_until(func(): return thing("RestDoor").get("IsOpen"), 60), "and the bolt with it")
    await tick(100)
    await route([Vector3(-26.4, -21, -2.6), Vector3(-33, -21, -3)], "to the garden")
    return true
func carving():
    await open_house("leaf3")
    await put(Vector3(-15.5, -20.95, 4.6), Vector3(-20, -21, 1))
    return await leg_carving()

func leg_rest_() -> bool:
    var fist := thing("RestFist")
    check(not firm("RestSpan") and thing("RestLamp").get("Hooded"), "no bridge, although it is dark")
    # In the dark nothing gets through the roots.
    await stand(Vector3(-36.6, -21, 1.4), fist.global_position, .2)
    await equip(GREAT)
    await swing(fist.global_position)
    check(fist.get("Left") == 4., "the roots hold the blade")
    await stand(Vector3(-37.4, -21, -3.4), thing("RestFeather").global_position, .3)
    if not check(await pluck("RestFeather", func(): return not thing("RestLamp").get("Hooded")), "the hood opens"): return false
    check(await wait_until(func(): return thing("RestWrap").get("Bare"), 200), "a hand of stone comes out")
    if not await smash(Vector3(-36.6, -21, 1.4), Vector3(-38.6, -21, 1.4), func(): return did("fist"), "two blows"): return false
    await tick(200)
    check(not firm("RestSpan") and thing("RestSpan").get("Lit"), "the bud under it feels the lamp")
    await stand(Vector3(-37.4, -21, -3.4), thing("RestFeather").global_position, .3)
    if not check(await pluck("RestFeather", func(): return thing("RestLamp").get("Hooded")), "the hood falls"): return false
    check(await wait_until(func(): return firm("RestSpan"), 400), "and the last bridge grows")
    await route([Vector3(-39.2, -21, -3), Vector3(-43.6, -20.4, -3), Vector3(-48, -19.6, -3), Vector3(-50, -19.6, -6)], "over it", .35)
    return check(absf(player.global_position.y + 19.6) < .12, "at %.1v" % player.global_position)
func rest_():
    await open_house("latch")
    await put(Vector3(-33, -20.95, -3), Vector3(-39, -21, -2))
    return await leg_rest_()

func on_ring(a: float, r: float) -> Vector3: return MIDST + Vector3(cos(a), 0, sin(a)) * r
func turn_of(at_: Vector3) -> float: return atan2(at_.z - MIDST.z, at_.x - MIDST.x)
func hand(i: int) -> float: return .2 + i * TAU / 3.

## Runs along the walk to an angle, at this distance from the middle.
func circle(a: float, r: float, limit := 700, stop := Callable()) -> bool:
    for i in limit:
        if stop.is_valid() and stop.call(): keys([]); return false
        var here := turn_of(player.global_position)
        var left := angle_difference(here, a)
        if absf(left) * r < .5 and absf(flat(player.global_position, MIDST) - r) < .5: await tick(1, []); return true
        look(on_ring(a if absf(left) < .1 else here + .1 * signf(left), r))
        await tick(1, ["move_forward", "sprint"])
    keys([])
    return false

## Out of the moss, up the nearest ramp.
func out_of_the_moss():
    for tries in 4:
        if player.global_position.y > MIDST.y - .3: return
        var a := turn_of(player.global_position)
        var best := .2 + 1.2
        for ramp in [.2 + 1.2, .2 + TAU / 3. + 1.35]: if absf(angle_difference(a, ramp)) < absf(angle_difference(a, best)): best = ramp
        for i in 500:
            var here := turn_of(player.global_position)
            var left := angle_difference(here, best - .12)
            if absf(left) < .06 and absf(flat(player.global_position, MIDST) - 12.6) < .5: break
            look(on_ring(here + clampf(left, -.12, .12), 11. if absf(left) > .2 else 12.8))
            await tick(1, ["move_forward", "sprint"])
        for k in 9: await walk(on_ring(best + .08 * k, 13.4), 90, .4)
        await walk(on_ring(best + .62, 16.4), 200, .5)

func duel_(limit: int) -> bool:
    var boss: Node3D = thing("Lair").get("Boss")
    for i in limit:
        if not is_instance_valid(boss) or boss.get("Health") <= 0: return true
        if player.global_position.y < MIDST.y - .5: await out_of_the_moss(); continue
        var mode: String = boss.get("Doing")
        var k: int = boss.get("Hand")
        var post := thing("Post%d" % (k + 1))
        var a := hand(k)
        if mode == "Tired":
            var over := func(): return not is_instance_valid(boss) or boss.get("Doing") != "Tired"
            if not post.get("Raised"):
                if k == 1 and thing("CrownTie") and not thing("CrownTie").get("Cut"):
                    await circle(a - .16, 17.1, 500, over)
                    await equip(AXE)
                    await swing(thing("CrownTie").global_position)
                    continue
                # The feather of the last hand is on the far side.
                var at_ := a + .13 if k < 2 else a + PI
                await circle(at_ - .12, 16., 700, over)
                if boss.call("Takes", k): await shoot(func(): return thing("CrownFeather%d" % (k + 1)).global_position)
                continue
            await equip(GREAT)
            await circle(a, 16.6, 700, func(): return over.call() or not post.get("Raised"))
            var span := thing("CrownSpan%d" % (k + 1))
            await wait_until(func(): return span.get("Firm") or not post.get("Raised"), 300)
            if not span.get("Firm"): continue
            await walk(on_ring(a, 7.4) + Vector3.UP * 2, 240, .4)
            for blow in 4:
                if post.get("Glove").get("Broken") or not post.get("Raised"): break
                await swing(on_ring(a, 5.2) + Vector3.UP * 2)
                await tick(12)
            continue
        if mode in ["Seam", "Fan"]:
            # Inwards or outwards, away from the line.
            var r := flat(player.global_position, MIDST)
            if mode == "Seam":
                if boss.get("StateTimeNow") < .25: await tick(1, []); continue
                var goal := 15.2 if r > 17.2 else 19.
                look(on_ring(turn_of(player.global_position) + .06, goal))
                await tick(1, ["move_forward"])
            else:
                # The shield stops thorns.
                if player.get("_weapon") != SWORD: await equip(SWORD)
                look(boss.global_position)
                await tick(1, ["block"])
            continue
        if flat(player.global_position, MIDST) < 8.5 and player.global_position.y > MIDST.y + 1.:
            await walk(on_ring(turn_of(player.global_position), 12.), 120, .5)
            continue
        look(boss.global_position)
        await tick(1, ["block"] if player.get("_weapon") == SWORD else [])
    return false

func leg_crown() -> bool:
    await route([Vector3(-50, -19.6, -9.6), Vector3(-50, -19.6, -14.4), Vector3(-50, -19.6, -15.4)], "into the crown")
    await tick(10)
    check(not thing("CrownGate").get("IsOpen"), "the gate falls shut")
    var boss: Node3D = thing("Lair").get("Boss")
    check(await wait_until(func(): return boss.get("Doing") == "Rest", 400), "he wakes")
    wounds = 0
    immortal = true
    var began := Engine.get_physics_frames()
    check(await duel_(9000), "three hands")
    if talk: print("  the fight took %.0f s and %d hits" % [(Engine.get_physics_frames() - began) / float(Engine.physics_ticks_per_second), wounds])
    immortal = false
    check(await wait_until(func(): return did("warden"), 700), "nobody holds the chain, after %d hits taken" % wounds)
    check(thing("CrownExit").get("IsOpen"), "the way out opens")
    await tick(120)
    return true
## The sill under the hand is a step, and the slab over the grave a slope of stone.
func slabs_():
    var y: float = await drop_on(Vector3(23.6, -6.6, 7.1), 1.)
    check(absf(y + 6.67) < .06, "on the sill: %.2f" % y)
    y = await drop_on(Vector3(23.4, -5.2, 18.6), 1.5)
    return check(y > -6.1, "on the slab: %.2f" % y)

func crown():
    await open_house("fist")
    await put(Vector3(-50, -19.55, -6), Vector3(-50, -19, -20))
    return await leg_crown()

func leg_side() -> bool:
    if player.global_position.x > -69 and player.global_position.z < -11.:
        for i in 6:
            if player.global_position.y > MIDST.y + 1.: await walk(on_ring(turn_of(player.global_position), 12.), 200, .5)
            await out_of_the_moss()
            if await circle(PI, 17.4, 1200): break
    await route([Vector3(-71, -19.6, -32), Vector3(-77.4, -19.6, -32)], "out of the crown")
    var c := Vector3(-85, 0, -32)
    var upper := thing("UpperHalf")
    var before := upper.rotation.y
    for i in 26:
        var a := .1 + i * (TAU - .5) / 25.
        if not await walk(c + Vector3(cos(a), 0, sin(a)) * 7.4, 260, .5): return check(false, "stuck on the stair at %.1f" % a)
    check(absf(player.global_position.y + 11.2) < .2, "at the top, %.2f" % player.global_position.y)
    check(before > 2. and await wait_until(func(): return tower.get("Finished"), 300) and absf(upper.rotation.y) < .02, "both halves meet: %.2f" % upper.rotation.y)
    await tick(100)
    await route([Vector3(-77.4, -11.2, -32.4)], "to the door")
    for i in 400:
        if not is_instance_valid(current_scene) or current_scene.name == "World": break
        look(Vector3(-70, -11.2, -32))
        await tick(1, ["move_forward"])
    keys([])
    check(await wait_until(func(): return not is_instance_valid(current_scene) or current_scene.name == "World", 600), "out onto the road")
    tower = current_scene
    bind()
    await tick(40)
    return check(player.is_on_floor() and flat(player.global_position, Vector3(940, 0, 305)) < 4., "on the old road through the wood: %.1v" % player.global_position)
func side():
    await open_house("warden")
    await put(Vector3(-68.6, -19.55, -32), Vector3(-72, -19, -32))
    return await leg_side()

# ---- side rooms -------------------------------------------------------------------------------------------------------
func garden():
    await open_house("well")
    await put(Vector3(-9, .05, -13), Vector3(-14, 0, -13))
    await route([Vector3(-13.6, 0, -13), Vector3(-14.4, 0, -15)], "into the garden")
    check(not firm("GardenFan1"), "nothing grows in the light")
    if not await turn("GardenCrank"): return false
    check(await wait_until(func(): return firm("GardenFan1") and firm("GardenFan2") and firm("GardenFan3"), 600), "with the lid on three fans grow")
    await route([Vector3(-15.6, 0, -17), Vector3(-20.4, 1.7, -17), Vector3(-25, 3.2, -17), Vector3(-30, 4.4, -17)], "up over the stones", .3)
    await stand(Vector3(-30.2, 4.4, -12.6), Vector3(-31.4, 4.4, -12.6), .2)
    return check(player.get("OfferedPrompt") == "Open", "night bulbs: '%s'" % player.get("OfferedPrompt"))

func name_():
    await open_house("panel2")
    await put(Vector3(52, -6.95, 36), Vector3(56, -7, 36))
    if not await smash(Vector3(53.4, -7, 36), Vector3(55.4, -7, 36), func(): return did("mason"), "a wall that was not one"): return false
    await route([Vector3(55.6, -7, 36), Vector3(58, -7, 35.4)], "in")
    check(not did("name") and thing("NameRoots").get("Place") < .1, "under the slab the roots feel the light")
    # The stone on the plate.
    if not check(await fetch("NameStone"), "a stone"): return false
    await stand(Vector3(59.6, -7, 40.2), Vector3(59.6, -7, 41.6), .3)
    await press("use")
    await tick(40)
    check(await wait_until(func(): return did("name"), 700), "in the shade they lift the slab")
    await stand(thing("NameCoffer").global_position + Vector3(1.3, 0, 0), thing("NameCoffer").global_position, .25)
    return check(player.get("OfferedPrompt") == "Open", "and sunwort: '%s'" % player.get("OfferedPrompt"))

func niche():
    await open_house("backing")
    await put(Vector3(-25, -20.95, -7.6), Vector3(-25, -21, -12))
    await route([Vector3(-25, -21, -13), Vector3(-23.4, -21, -16.8)], "into the niche")
    # Tree and Seed, and the feather over the willow.
    for i in 2: if not await turn("SmallFront"): return false
    await tick(40)
    for i in 2: if not await turn("SmallRear"): return false
    await tick(40)
    check(not did("niche"), "ivy and willow are one too many")
    if not await turn("SmallQuill"): return false
    check(await wait_until(func(): return did("niche"), 60), "only the ivy")
    await tick(90)
    await stand(thing("NicheCoffer").global_position + Vector3(0, 0, 1.3), thing("NicheCoffer").global_position, .3)
    return check(player.get("OfferedPrompt") == "Open", "honey: '%s'" % player.get("OfferedPrompt"))

# ---- trying to break it --------------------------------------------------------------------------------------------------
## Nobody needs a torch: the first rooms with empty hands.
func crank_():
    await put(Vector3(0, -1.45, -37.6), Vector3(0, -1.5, -30))
    if not await turn("TaperCrank"): return false
    check(await wait_until(func(): return did("taper"), 200) and await wait_until(func(): return open_("TaperCurtain"), 300), "the taper on the wall does it as well")
    # And a torch opens what is shaped like a hand, but nothing under glass.
    await open_house("ash")
    await put(Vector3(22, -6.95, 3.6), Vector3(22, -7, 8))
    await equip(SWORD)
    await press("torch")
    await tick(60)
    await stand(Vector3(22, -7, 5.4), Vector3(22, -7, 8), .2)
    check(await wait_until(func(): return open_("ListenCurtain"), 200, ["block"]), "a torch opens the hand")
    await open_house("near")
    await put(Vector3(47, -6.95, 24), Vector3(47, -7, 28))
    await equip(SWORD)
    await press("torch")
    await tick(60)
    await stand(Vector3(47, -7, 25.4), Vector3(47, -7, 28), .2)
    await tick(200, ["block"])
    return check(not open_("BenchCurtain"), "but not the bud under glass")

## Both caskets, first the far one. And the mirror from the other bank.
func orders():
    await open_house("reflector")
    await put(Vector3(37.4, .05, -17), Vector3(43, 0, -17))
    var mirror := thing("TrainMirror")
    mirror.call("Turn")
    await tick(20)
    mirror.call("Turn")
    check(await wait_until(func(): return did("far"), 500) and not did("near"), "the far one first")
    check(await wait_until(func(): return open_("TrainCurtain"), 300) and not firm("TrainSpan"), "the exit is open, but there is no way to it")
    # With the glider nobody gets to the far bank.
    var down := await leap(Vector3(40.4, 0, -14), Vector3(54, 1.2, -14))
    check(down.y < .6 or down.x < 45., "not by gliding either: %.1v" % down)
    await put(Vector3(38, .05, -24), Vector3(39.4, 0, -25))
    mirror.call("Turn")
    await tick(50)
    mirror.call("Turn")
    check(await wait_until(func(): return did("near") and firm("TrainSpan"), 700), "then the near one: both orders work")
    return true

## Nine settings of the drums, three gaps: each gap has exactly one that lets somebody across.
func nine():
    await open_house("knock")
    await put(Vector3(-30, -17.45, 28), Vector3(-34, -17, 28))
    var found := {}
    var sets := {}
    for f in 3:
        for r in 3:
            tower.call("SetLeaves", f, r)
            await tick(1)
            sets[leaves()] = true
            var lit := leaves()
            for n in 3:
                var need: String = ["ABC", "BCD", "CDE"][n]
                if lit.contains(need[0]) and not lit.contains(need[1]) and lit.contains(need[2]): found[n + 1] = found.get(n + 1, []) + [[f, r]]
    check(found == {1: [[2, 2]], 2: [[1, 1]], 3: [[2, 0]]}, "one each: %s" % found)
    # And the roots say the same as the letters.
    for pair in [[0, 0], [2, 1], [1, 1], [2, 2]]:
        tower.call("SetLeaves", pair[0], pair[1])
        await tick(260)
        var lit := leaves()
        check(open_("NearCurtain1") == lit.contains("A") and firm("Span1") != lit.contains("B") and open_("FarCurtain1") == lit.contains("C"), "%s: near %s, span %s, far %s" % [lit, open_("NearCurtain1"), firm("Span1"), open_("FarCurtain1")])
    return true

## No glider and no jump gets across a gap without its span, and nobody steps around an arch.
func gaps():
    # The span of the first gap stays away while oak, fern and ivy are lit.
    await open_house("knock")
    tower.call("SetLeaves", 2, 1)
    await put(Vector3(-31, -17.45, 30), Vector3(-34, -17, 30))
    await tick(260)
    check(open_("NearCurtain1") and not firm("Span1"), "both arches open and no floor: %s" % leaves())
    var down := await leap(Vector3(-32.6, -17.5, 30), Vector3(-45, -16.1, 30))
    check(down.y < -19., "the first gap: %.1v" % down)
    # Around the first arch, through the opening for the bridge.
    tower.call("SetLeaves", 0, 0)
    await put(Vector3(-32.4, -17.45, 24.4), Vector3(-36, -17, 24.4))
    await tick(200)
    down = await leap(Vector3(-32.8, -17.5, 24.4), Vector3(-39, -17, 29.4))
    check(down.y < -19., "not around the arch: %.1v" % down)
    for spot in [["taper", Vector3(-6, -1.5, -24.6), Vector3(-6, 0, -13)], ["ash", Vector3(30.4, -7, 36), Vector3(17, -5.5, 36)], ["latch", Vector3(-39.2, -21, -6.6), Vector3(-51, -19.6, -6.6)]]:
        await open_house(spot[0])
        await put(spot[1] + Vector3.UP * .05, spot[2])
        down = await leap(spot[1], spot[2])
        check(down.y < spot[2].y - .4, "%s: %.1v" % [spot[0], down])
    # And from the walk nobody gets to the hands.
    await open_house("fist")
    await put(on_ring(1., 17) + Vector3.UP * .05, MIDST)
    thing("Lair").get("Boss").process_mode = Node.PROCESS_MODE_DISABLED
    down = await leap(on_ring(1., 15.6), MIDST + Vector3.UP * 2)
    return check(down.y < MIDST.y - 1., "nor onto the island: %.1v" % down)

## From the well down the hollow trunk, past all four doors, and up again.
func trunk():
    await open_house("fist")
    await put(Vector3(0, .05, -12), Vector3(0, 0, -6))
    await route([Vector3(0, 0, -9), Vector3(0, 0, -5.7)], "in at the top")
    var a := -PI / 2.
    for flight in 3:
        for i in 25:
            a -= 1.5 * PI / 25.
            if not await walk(Vector3(cos(a), 0, sin(a)) * 5.7, 200, .5): return check(false, "stuck at %.1f, %.1v" % [a, player.global_position])
        var y: float = [-7., -14., -21.][flight]
        check(absf(player.global_position.y - y) < .2, "landing %d: %.2f" % [flight + 2, player.global_position.y])
        check(thing(["TrunkDoor7", "TrunkDoor11", "TrunkDoor15"][flight]).get("IsOpen"), "its door is open")
    await route([Vector3(-8, -21, 0), Vector3(-12, -21, 0)], "out at the bottom")
    # And the first flight upwards.
    await route([Vector3(-8, -21, 0), Vector3(-5.8, -21, 0)], "in again")
    for i in 25:
        a += 1.5 * PI / 25.
        if not await walk(Vector3(cos(a), 0, sin(a)) * 5.7, 200, .5): return check(false, "stuck on the way up")
    return check(absf(player.global_position.y + 14.) < .2, "up to the scribes: %.2f" % player.global_position.y)

## Whoever falls lands on moss, unhurt, and finds a stair.
func moss():
    for spot in [["taper", Vector3(-3, 1, -20), Vector3(9.4, 0, -17.6), Vector3(9.4, 0, -24.6), -1.5], ["reflector", Vector3(47, 3, -14), Vector3(42.5, 0, -22), Vector3(42.5, 0, -34), 0.], ["ash", Vector3(25, -5, 38), Vector3(21.8, 0, 45.2), Vector3(31, 0, 45.2), -7.],
            ["knock", Vector3(-38, -15, 32.8), Vector3(-41.6, 0, 35.6), Vector3(-32.2, 0, 35.6), -17.5], ["leaf1", Vector3(-58, -15, 22), Vector3(-52.4, 0, 18), Vector3(-52.4, 0, 27.4), -17.5], ["leaf2", Vector3(-37, -15, 15), Vector3(-33.4, 0, 20.6), Vector3(-42.6, 0, 20.6), -17.5],
            ["latch", Vector3(-43.6, -18, -4), Vector3(-46.8, 0, 5), Vector3(-38.8, 0, 5), -21.]]:
        await open_house(spot[0])
        await put(spot[1], spot[2])
        await wait_until(func(): return player.is_on_floor(), 300)
        await tick(60)
        var low := player.global_position.y
        check(player.get("Hearts") == player.get("MaxHearts") and low < spot[4] - 2.4, "%s: soft and deep, %.1f" % [spot[0], low])
        await walk(spot[2], 700, .5)
        await walk(spot[3], 700, .5)
        check(absf(player.global_position.y - spot[4]) < .15, "%s: up the stair to %.2f" % [spot[0], player.global_position.y])
    return true

## The chapel: whoever drops the hood too early has not lost anything, and nobody is shut in behind the arch.
func hoods():
    await open_house("panel2")
    await put(Vector3(44, -6.95, 36), Vector3(51, -7, 41))
    if not await turn("AshWick", Vector3(-1.05, 0, 0)): return false
    await wait_until(func(): return open_("AshCurtain"), 300)
    await stand(Vector3(41, -7, 39.6), thing("AshFeather").global_position, .3)
    check(await pluck("AshFeather", func(): return thing("AshLamp").get("Hooded")), "the hood falls while the wall still stands")
    check(await wait_until(func(): return not open_("AshCurtain"), 300), "the roots come back")
    check(await pluck("AshFeather", func(): return not thing("AshLamp").get("Hooded")), "and it opens again")
    check(await wait_until(func(): return open_("AshCurtain"), 300), "and they go")
    # A later visit: the wall is gone, the lamp still burns.
    await open_house("ash")
    await put(Vector3(38, -6.95, 39.7), Vector3(34, -7, 39.7))
    await tick(60)
    check(open_("AshCurtain") and not firm("AshSpan"), "later it is as the light has left it")
    return true

## The wrong moves of the last fight: no feather while the hand is fresh, no blade while the roots are there, no span while the lamp leaks.
func bare():
    await open_house("fist")
    await put(Vector3(-50, -19.55, -13), Vector3(-50, -19, -20))
    await route([Vector3(-50, -19.6, -15)], "in")
    var boss: Node3D = thing("Lair").get("Boss")
    immortal = true
    await wait_until(func(): return boss.get("Doing") == "Fan", 700)
    var first := thing("Post1")

    check(not boss.call("Takes", 0) and not first.get("Raised"), "while he strikes the feather does not move")
    await shoot(func(): return boss.get("LockPoint"))
    check(boss.get("Health") == 3, "arrows stay in the robe")
    await wait_until(func(): return boss.get("Doing") == "Tired", 1200)
    check(boss.call("Takes", 0) and not boss.call("Takes", 1) and not boss.call("Takes", 2), "then only the feather of the tired hand does")
    first.call("Turn")
    boss.call("Bare", 0)
    check(await wait_until(func(): return first.get("Wrap").get("Bare") and thing("CrownSpan1").get("Firm"), 300), "one lamp: the hand is bare and the span is there")
    var left: float = first.get("Left")
    check(left > 8., "with %.1f seconds to go" % left)
    check(await wait_until(func(): return not first.get("Raised"), 900) and await wait_until(func(): return not thing("CrownSpan1").get("Firm"), 200), "then it falls back")
    # The second hand.
    first.get("Glove").call("Remove")
    boss.call("Lose", 0)
    check(boss.get("Health") == 2 and boss.get("Hand") == 1, "the next hand")
    await wait_until(func(): return boss.get("Doing") == "Tired", 2400)
    var second := thing("Post2")
    second.call("Turn")
    boss.call("Bare", 1)
    await tick(330)
    check(second.get("Wrap").get("Bare") and not thing("CrownSpan2").get("Firm"), "the leak keeps the span away")
    return true

## A seam can be sidestepped, and whoever stays is hit once. On the walk and nowhere else.
func seams():
    await open_house("fist")
    await put(Vector3(-50, -19.55, -13), Vector3(-50, -19, -20))
    await route([Vector3(-50, -19.6, -14.6)], "in")
    var boss: Node3D = thing("Lair").get("Boss")
    for stay in [false, true]:
        immortal = true
        await wait_until(func(): return boss.get("Doing") == "Fan", 2400)
        await circle(1.2, 17.2)
        await wait_until(func(): return boss.get("Doing") == "Seam", 1200)
        await tick(10)
        wounds = 0
        if not stay:
            for i in 34:
                look(on_ring(turn_of(player.global_position), 15.))
                await tick(1, ["move_forward"])
            keys([])
        await wait_until(func(): return boss.get("Doing") != "Seam", 300)
        await tick(20)
        check(wounds == (1 if stay else 0), "%s: %d" % ["who stays is hit" if stay else "one step inwards", wounds])
    # Beside him nobody stays for long.
    await wait_until(func(): return boss.get("Doing") == "Rest", 1200)
    player.call("Teleport", on_ring(1.2, 4.) + Vector3.UP * 2.1, 0.)
    check(await wait_until(func(): return flat(player.global_position, MIDST) > 7.6, 900), "he shakes the hero off: %.1v" % player.global_position)
    return true

func fallen():
    await open_house("fist")
    await put(Vector3(-50, -19.55, -6), Vector3(-50, -19, -20))
    await route([Vector3(-50, -19.6, -10), Vector3(-50, -19.6, -14.6)], "in")
    await tick(200)
    for i in 60:
        if player.get("Hearts") <= 0: break
        await tick(70, ["debug_hit"] if i % 2 == 0 else [])
    keys([])
    check(player.get("Hearts") <= 0, "the hero falls")
    await tick(260)
    check(player.get("Hearts") == player.get("MaxHearts") and flat(player.global_position, Vector3(-50, -19.6, -6)) < 1.6, "and wakes before the crown: %.1v" % player.global_position)
    check(thing("CrownGate").get("IsOpen") and thing("Lair").get("Boss").get("Asleep") and thing("Lair").get("Boss").get("Health") == 3 and not thing("Glove1").get("Broken"), "the warden sleeps again")
    return true

## Everything that was opened stays open, and one can walk back through the theatre.
func after():
    await open_house("leaf3")
    check(leaves() == "CE" and thing("StageBridge1").get("Down") and thing("StageBridge2").get("Down") and thing("StageBridge3").get("Down"), "drums and bridges: %s" % leaves())
    await put(Vector3(-31, -16.05, 12), Vector3(-34, -16, 9.3))
    await route([Vector3(-31.4, -16.1, 9.3), Vector3(-42.4, -17.5, 9.3), Vector3(-44.4, -17.5, 14.8), Vector3(-48.4, -16.1, 15), Vector3(-53, -16.1, 15), Vector3(-60, -16.1, 15), Vector3(-63.7, -16.1, 16.2), Vector3(-63.7, -17.5, 26.8), Vector3(-59, -17.5, 30.1), Vector3(-53, -16.1, 30.1), Vector3(-48, -16.1, 30),
        Vector3(-43.4, -16.1, 24.3), Vector3(-32.4, -17.5, 24.3), Vector3(-27, -17.5, 30)], "back over all three", .45)
    check(thing("GraveDoor").get("IsOpen") and thing("CasketMirror") != null and thing("NearCasket").get("Down") and thing("FarCasket").get("Down") and firm("TrainSpan") and firm("WellSpan"), "caskets, spans and doors")
    await open_house("end")
    check(thing("Lair").get("Boss") == null and get_nodes_in_group("boss").is_empty() and thing("Glove2").get("Broken") and thing("RoadDoor").get("IsOpen"), "nobody holds the chain")
    return true

## Whoever starts with everything finds the greatsword all the same, once.
func sword_():
    await open_house("hollow", true)
    check(current_scene.get_node("UI/Hud/Satchel").call("Has", "greatsword") and not did("greatsword"), "the hero owns one from the start")
    check(tower.get_node_or_null("EmptyGrave/Greatsword") != null and not thing("GraveDoor").get("IsOpen"), "it holds up the slab all the same")
    await put(Vector3(24, -6.95, 14), Vector3(24, -7, 17))
    await stand(Vector3(23.3, -7, 15.4), Vector3(23.3, -7, 16.6), .2)
    await press("use")
    for i in 60:
        await tick(10)
        if state() != FIND: break
        await press("use")
    await tick(30)
    return check(did("greatsword") and tower.get_node_or_null("EmptyGrave/Greatsword") == null and thing("GraveDoor").get("IsOpen"), "taken: the slab stands on its block and the door opens")

func to_island():
    current_scene.free()
    root.get_node("GameInput").call("Settle")
    var land: Node = load("res://scenes/World.tscn").instantiate()
    root.add_child(land)
    current_scene = land
    tower = land
    land.get_node("Threats").set("Active", false)
    bind()
    await tick(20)

## From the round room under the Elder Root into the crypt, and back again.
func deep():
    await to_island()
    var roots := thing("DeepRoots")
    var arch: Vector3 = roots.global_position
    await put(Vector3(988, 30.7, 252.8), arch)
    check(not roots.get("Stubborn"), "the roots give way now")
    await stand(Vector3(987., 30.6, 252.5), thing("DeepLamp").global_position, .2)
    check(player.get("OfferedPrompt") == "Turn up the wick", "a lamp stands beside the arch: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    check(await wait_until(func(): return roots.get("Open"), 300), "they draw back")
    await stand(Vector3(988, 30.6, 253), arch, .3)
    for i in 500:
        if not is_instance_valid(player) or current_scene.name != "World": break
        look(Vector3(988, 30.6, 260))
        await tick(1, ["move_forward"])
    keys([])
    await tick(40)
    if not check(is_instance_valid(current_scene) and current_scene.name == "OvergrownCrypt", "through the arch into the house"): return true
    tower = current_scene
    bind()
    await tick(20)
    check(flat(player.global_position, Vector3(0, 5, -63.4)) < 1.5 and player.get("Facing").z > .9, "at the head of the stair: %.1v" % player.global_position)
    for i in 300:
        if not is_instance_valid(player) or current_scene.name != "OvergrownCrypt": break
        look(Vector3(0, 5, -70))
        await tick(1, ["move_forward"])
    keys([])
    await tick(90)
    if not check(is_instance_valid(current_scene) and current_scene.name == "World", "and out again"): return true
    tower = current_scene
    bind()
    await tick(30)
    return check(flat(player.global_position, Vector3(988, 0, 252.7)) < 2. and player.is_on_floor() and player.global_position.y < 32., "in the round room: %.1v" % player.global_position)

## Until the third warden has let go, a cord holds the lamp, and the roots stay stubborn. After the fourth the road is clear.
func knot_():
    for step in ["mill", "", "end"]:
        if step == "mill":
            current_scene.free()
            root.get_node("GameInput").call("Settle")
            var house: Node = load(MILL).instantiate()
            house.call("Prepare", "", false)
            house.free()
            var nothing := Node.new()
            root.add_child(nothing)
            current_scene = nothing
        else: await open_house(step)
        await to_island()
        var roots := thing("DeepRoots")
        check(roots.get("Stubborn") == (step == "mill"), "%s: stubborn %s" % [step, roots.get("Stubborn")])
        check((thing("DeepCord") != null) == (step == "mill"), "%s: a cord %s" % [step, thing("DeepCord") != null])
        check((thing("ClearRoad") != null) == (step == "end") and (thing("Tremor") != null) == (step == "end"), "%s: the road, and the Sink" % step)
    return true

## The whole house in one go, without the side rooms.
func whole():
    for leg in ["cut_", "taper", "well", "nest", "train", "listen", "grave", "bench", "ash", "scribes", "leaf1", "leaf2", "leaf3", "carving", "rest_", "crown", "side"]:
        if not check(await call("leg_" + leg) == true, "leg " + leg): return true
        await come_back(leg)
        if talk: print("  after %s: %d minutes of play" % [leg, Engine.get_physics_frames() / 3600])
    return true
