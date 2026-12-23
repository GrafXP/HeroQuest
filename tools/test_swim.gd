# Plays everything that has to do with water, with real key presses: first in the pond of the test meadow, then in the
# lake, the rivers and the sea of the island.
#   godot --headless --path . --fixed-fps 60 --script tools/test_swim.gd -- --only=wade,swim
extends "res://tools/test_mechanics.gd"

const SWIMS := ["wade", "swim", "outs", "rock", "plunge", "race", "drown", "satchel_swim", "shy", "lake", "stream", "sea", "teeth"]
const AFIELD := ["lake", "stream", "sea", "teeth"]
const POND := Vector3(-30, 0, 31)
const LEVEL := -.35

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
    for name in SWIMS:
        if only.is_empty() or only.has(name):
            scenario = name
            if name in AFIELD:
                await load_world()
                clock_ = world.get_node("DayNight")
            else: await load_meadow()
            clock_.get_node("NightWatch").set("Active", false)
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
            forget()
    print("Swim %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

# ---- helpers ------------------------------------------------------------------------------------
func stamina() -> float: return player.get("Stamina")
func depth() -> float: return player.get("Under")
func pace() -> float: return player.get("HorizontalSpeed")
func plays(sound: String) -> int: return root.get_node("Audio").call("CountOf", sound)

## Drop the hero into the pond, at a place seen from its middle, looking along a direction.
func dip(x: float, z: float, toward: Vector3):
    keys([])
    var at_ := POND + Vector3(x, LEVEL - 1.2, z)
    player.call("Teleport", at_, atan2(-toward.x, -toward.z))
    await tick(30)

## Swim straight on for so many ticks, or until something is true.
func ahead(toward: Vector3, ticks: int, extra := [], until := Callable()) -> bool:
    for i in ticks:
        look(player.global_position + toward * 10.)
        await tick(1, ["move_forward"] + extra)
        if until.is_valid() and until.call(): return true
    return not until.is_valid()

# ---- the pond -----------------------------------------------------------------------------------
## Down the beach: slower and slower, and then the ground is gone.
func wade() -> bool:
    var beach := Vector3(cos(deg_to_rad(-46.)), 0, sin(deg_to_rad(-46.)))
    await stand(POND + beach * 13.6, POND)
    await press("torch")
    await tick(50)
    check(player.get("TorchLit"), "the torch burns")
    await ahead(-beach, 300, [], func(): return depth() > .5)
    var wet := plays("step_water")
    var dry := plays("step_sand") + plays("step_earth") + plays("step_stone") + plays("step_grass")
    await ahead(-beach, 12)
    var knee := pace()
    await ahead(-beach, 300, [], func(): return depth() > 1.05)
    var chest := pace()
    check(knee > chest + .6 and chest > 1.8, "wading gets slower: %.1f, then %.1f m/s" % [knee, chest])
    check(not player.get("TorchLit"), "the water puts out the torch")
    await tick(1, ["move_forward", "roll"])
    await tick(6, ["move_forward"])
    check(state() == MOVE, "nobody rolls chest-deep")
    check(await ahead(-beach, 200, [], func(): return state() == SWIM), "then the hero swims")
    check(plays("step_water") > wet, "wading has wet footfalls")
    check(plays("step_sand") + plays("step_earth") + plays("step_stone") + plays("step_grass") == dry, "no dry steps underwater")
    wet = plays("step_water")
    await tick(60, [])
    check(plays("step_water") == wet, "no footfalls while floating")
    check(absf(depth() - 1.25) < .06 and state() == SWIM, "the shoulders stay at the surface: %.2f" % depth())
    await ahead(beach, 400, [], func(): return state() == MOVE)
    await tick(4)
    check(state() == MOVE and player.is_on_floor() and depth() < 1.2, "and on the beach the feet find the ground, %.2f deep" % depth())
    await ahead(beach, 200, [], func(): return depth() < 0.)
    await tick(20, [])
    check(player.is_on_floor() and state() == MOVE, "out again")
    return true

## Speed, strength, and what the hands cannot do meanwhile.
func swim() -> bool:
    await dip(4.4, 6, Vector3(-1, 0, 0))
    check(state() == SWIM, "deep water")
    await ahead(Vector3(0, 0, -1), 80)
    var calm := pace()
    var before := stamina()
    var from := player.global_position
    await ahead(Vector3(0, 0, -1), 60)
    var spent := before - stamina()
    check(absf(calm - 2.1) < .15 and spent > 2. and spent < 4.5, "breaststroke: %.1f m/s for %.1f a second" % [calm, spent])
    check(player.get("Animator").get("Current") == "Swim", "with its own movement")
    await dip(4.4, 6, Vector3(0, 0, -1))
    before = stamina()
    await ahead(Vector3(0, 0, -1), 90, ["sprint"])
    check(pace() > 3.6 and before - stamina() > 12., "crawl: %.1f m/s for %.1f a second" % [pace(), (before - stamina()) / 1.5])
    check(player.get("Animator").get("Current") == "SwimFast", "looks different")
    await tick(90, [])
    before = stamina()
    await tick(240, [])
    check(is_equal_approx(before, stamina()) and pace() < .2 and state() == SWIM, "holding still costs nothing and gives nothing back")
    for key in ["attack", "block", "throw_weapon", "torch", "sheathe", "weapon_2", "roll", "lock_on", "crouch"]:
        await tick(3, [key])
        await tick(5, [])
        check(state() == SWIM, "%s does nothing in the water" % key)
    check(not player.get("WeaponAway") and not player.get("TorchOut"), "everything is still on the back")
    await tick(200, [])
    check(state() == SWIM and absf(depth() - 1.25) < .06, "still afloat")
    return true

## Every way out: a steep bank, the island, the pier, from all sides.
func outs() -> bool:
    for bank in [[80., "the southern bank"], [130., "the western bank"], [175., "the bank behind the island"]]:
        var out_ := Vector3(cos(deg_to_rad(bank[0])), 0, sin(deg_to_rad(bank[0])))
        await dip(out_.x * 9.5, out_.z * 9.5, out_)
        await ahead(out_, 300, [], func(): return state() == MANTLE)
        await tick(90, [])
        check(state() == MOVE and player.global_position.y > -.1, "%s: up at %.1v" % [bank[1], player.global_position])
    var isle := POND + Vector3(-6.2, 0, -2.6)
    for a in [0., 1.6, 3.2, 4.8]:
        var from: Vector3 = Vector3(-6.2, 0, -2.6) + Vector3(cos(a), 0, sin(a)) * 4.4
        await dip(from.x, from.z, Vector3(-cos(a), 0, -sin(a)))
        await ahead(Vector3(-cos(a), 0, -sin(a)), 240, [], func(): return state() == MANTLE)
        await tick(90, [])
        check(state() == MOVE and flat(player.global_position, isle) < 2.4 and player.global_position.y > .2, "the island, from %.0f degrees: %.1v" % [rad_to_deg(a), player.global_position])
    # The deck is 65 cm above the water.
    var way := Vector3(cos(deg_to_rad(20.)), 0, sin(deg_to_rad(20.)))
    var side := way.cross(Vector3.UP)
    for from in [way * 9.5 + side * 3., way * 9.5 - side * 3., way * 4.]:
        var goal: Vector3 = way * (9.5 if from.length() > 5 else 7.4)
        var to: Vector3 = (goal - from).normalized()
        await dip(from.x, from.z, to)
        await ahead(to, 240, [], func(): return state() == MANTLE)
        await tick(90, [])
        check(state() == MOVE and player.global_position.y > .2, "the pier, from %.1v: %.1v" % [from, player.global_position])
    return true

## From the water up the rock, and with a leap back in.
func rock() -> bool:
    var turn := deg_to_rad(-150.)
    var out_ := Vector3(cos(turn), 0, sin(turn))
    await dip(out_.x * 10., out_.z * 10., out_)
    check(await ahead(out_, 300, [], func(): return state() == CLIMB), "the hands find the rock")
    await ahead(out_, 40)
    check(state() == CLIMB, "and hold on")
    # Down again into the water, without ground below.
    for i in 300:
        await tick(1, ["move_back"])
        if state() == SWIM: break
    keys([])
    await tick(20)
    check(state() == SWIM, "climbing down ends in the water")
    player.call("Digest", "ringcap")
    await ahead(out_, 1500, [], func(): return player.global_position.y > 4.4 and state() == MOVE)
    check(player.global_position.y > 4.4, "up to the top: %.1f m" % player.global_position.y)
    # A hop reaches higher than an arm.
    await dip(4, 4, Vector3(0, 0, -1))
    var low := player.global_position.y
    var top := low
    for i in 70:
        await tick(1, ["jump"] if i < 16 else [])
        top = maxf(top, player.global_position.y)
    check(top - low > .4 and top - low < .9 and state() == SWIM, "a hop of %.2f m, and back in" % (top - low))
    return true

## Falls of every height end softly, whatever the hero was doing.
func plunge() -> bool:
    var hearts: int = player.get("Hearts")
    for h in [3., 9., 25., 60.]:
        var splashes := plays("splash") + plays("plunge_water")
        player.call("Teleport", POND + Vector3(4, h, 3), 0.)
        var deepest := 0.
        var landed := false
        for i in 420:
            await tick(1)
            landed = landed or state() == LAND
            if state() == SWIM: deepest = maxf(deepest, depth())
        check(state() == SWIM and not landed and player.get("Hearts") == hearts, "from %.0f m: %.1f m under, then up again" % [h, deepest])
        check(plays("splash") + plays("plunge_water") == splashes + 1, "a single splash from %.0f m" % h)
        check(deepest < 2.6 and absf(depth() - 1.25) < .06, "never far under")
    # Striking down, gliding, and in the middle of a roll.
    player.call("Teleport", POND + Vector3(4, 7, 3), 0.)
    await tick(10)
    await tick(2, ["attack"])
    keys([])
    await tick(150)
    check(state() == SWIM, "a plunging strike ends in the water too")
    player.call("Teleport", POND + Vector3(6, 7, 6), 0.)
    await tick(12)
    await tick(2, ["jump"])
    await tick(20, [])
    check(state() == GLIDE, "the glider is open")
    for i in 500:
        if state() == SWIM: break
        look(player.global_position + (POND - player.global_position).slide(Vector3.UP).rotated(Vector3.UP, 1.2))
        await tick(1, ["move_forward"])
    keys([])
    await tick(60)
    check(state() == SWIM, "and closes in the water")
    await stand(POND + Vector3(cos(deg_to_rad(20.)), 0, sin(deg_to_rad(20.))) * 8. + Vector3.UP * .32, POND)
    await tick(10)
    await tick(2, ["roll"])
    keys([])
    await tick(100)
    check(state() == SWIM, "a roll off the end of the pier")
    return true

## The current is faster than a calm swimmer.
func race() -> bool:
    await dip(.8, -6, Vector3(0, 0, -1))
    var from := player.global_position
    await tick(90)
    check(player.global_position.z > from.z + 2.5, "it carries the hero along: %.1f m" % (player.global_position.z - from.z))
    check(pace() < .3, "without giving speed of its own")
    await dip(.2, 0, Vector3(0, 0, -1))
    from = player.global_position
    await ahead(Vector3(0, 0, -1), 120)
    var calm := from.z - player.global_position.z
    await dip(.2, 0, Vector3(0, 0, -1))
    from = player.global_position
    await ahead(Vector3(0, 0, -1), 120, ["sprint"])
    var fast := from.z - player.global_position.z
    check(calm < 0. and fast > .15, "against it: %.1f m calmly, %.1f m fast" % [calm, fast])
    # At the grille one hangs, and gets away sideways.
    await dip(-1., 7, Vector3(0, 0, 1))
    await tick(300)
    check(state() == SWIM, "the grille holds the hero")
    await ahead(Vector3(1, 0, 0), 240)
    check(player.global_position.x > POND.x + 2.2, "and lets go sideways: %.1v" % (player.global_position - POND))
    return true

## Without strength.
func drown() -> bool:
    var shore := POND + Vector3(cos(deg_to_rad(-46.)), 0, sin(deg_to_rad(-46.))) * 15.
    await stand(shore, POND)
    await tick(90)
    await dip(5, 6, Vector3(0, 0, -1))
    var hearts: int = player.get("Hearts")
    var ticks := 0
    while state() == SWIM and ticks < 6000:
        ticks += 1
        look(player.global_position + (POND + Vector3(5, 0, 0) - player.global_position).slide(Vector3.UP).rotated(Vector3.UP, 1.35))
        await tick(1, ["move_forward"])
    check(state() == DROWN and stamina() <= 0., "after %.0f s the strength is gone" % (ticks / 60.))
    check(ticks > 60 * 28 and ticks < 60 * 45, "that is long enough for some 60 m")
    keys([])
    await tick(132)
    check(player.get("DeathFade") > .5, "it gets dark")
    await tick(38)
    check(state() == WASH and player.get("Drowned") == 1, "and light again")
    check(flat(player.global_position, shore) < 2., "on the shore: %.1v" % player.global_position)
    await tick(150)
    check(state() == MOVE and player.is_on_floor() and player.get("Hearts") == hearts - 1, "it costs one heart")
    # The last heart stays.
    for i in 12:
        if player.get("Hearts") == 1: break
        await tick(2, ["debug_hit"])
        await tick(130, [])
    check(player.get("Hearts") == 1, "one heart left")
    await dip(5, 6, Vector3(0, 0, -1))
    for i in 4000:
        look(player.global_position + (POND + Vector3(5, 0, 0) - player.global_position).slide(Vector3.UP).rotated(Vector3.UP, 1.35))
        await tick(1, ["move_forward", "sprint"])
        if state() == DROWN: break
    keys([])
    await tick(330)
    check(player.get("Hearts") == 1 and state() == MOVE, "the last heart is left to the hero")
    return true

## In the middle of the water the satchel still opens, and honey helps.
func satchel_swim() -> bool:
    bag().call("Put", "honey", 1)
    await dip(5, 6, Vector3(0, 0, -1))
    await ahead(Vector3(-.3, 0, -1), 240, ["sprint"])
    keys([])
    await tick(30)
    var before := stamina()
    check(before < 70, "tired: %.0f" % before)
    await press("eat")
    await tick(40)
    check(state() == SWIM and bag().call("Count", "honey") == 1, "no hand is free for eating")
    await press("satchel")
    for i in 6: await process_frame
    check(paused, "but the satchel opens")
    var portrait := bag().find_child("Portrait", true, false)
    check(portrait.get_node("Studio/Animator").get("Current") == "Idle" and state() == SWIM, "the portrait stands even over deep water")
    bag().call("Turn", 1)
    for i in 4: await process_frame
    await press("ui_accept")
    for i in 4: await process_frame
    await press("satchel")
    await tick(20)
    check(not paused and bag().call("Count", "honey") == 0 and stamina() > before + 20., "honey brings the strength back: %.0f" % stamina())
    return true

## Neither Umbers nor Gnarls go into deep water.
func shy() -> bool:
    await night()
    await stand(POND + Vector3(9.7, 0, -10.2), POND)
    await tick(30)
    var foes := []
    var foe := await send(2)
    foes = umbers()
    check(foes.size() == 2, "two come")
    player.call("Teleport", POND + Vector3(4, LEVEL - 1.2, 0), 0.)
    await tick(30)
    var hearts: int = player.get("Hearts")
    var deepest := 0.
    var gone := 0
    for i in 60 * 24:
        await tick(1)
        gone = i
        if umbers().is_empty(): break
        for u in umbers():
            var off: Vector3 = u.global_position - POND
            # Below the ground they may go wherever they like.
            if u.get("Current") in [DIVE, UNDER, RISE]: continue
            if Vector2(off.x, off.z).length() < 12.9 and u.global_position.y < LEVEL: deepest = maxf(deepest, LEVEL - u.global_position.y)
    check(deepest < 1.0, "they stay on the shore: %.1f m deep at most" % deepest)
    check(umbers().is_empty() and player.get("Hearts") == hearts, "and give up after %.0f s, %d of %d hearts" % [gone / 60., player.get("Hearts"), hearts])
    var gnarl: Node3D = load("res://scenes/Gnarl.tscn").instantiate()
    gnarl.position = POND + Vector3(9.9, .1, -9.9)
    world.add_child(gnarl)
    deepest = 0.
    for i in 900:
        await tick(1)
        if gnarl.global_position.y < LEVEL: deepest = maxf(deepest, LEVEL - gnarl.global_position.y)
    check(deepest < 1.0 and state() == SWIM, "a Gnarl stops too: %.1f m" % deepest)
    return true

# ---- the island ---------------------------------------------------------------------------------
## From the northern shore to the island where the mill will stand, and back.
func lake() -> bool:
    await put(876, 503, Vector3(884, 0, 590))
    var goal := Vector3(884, 0, 580)
    var full := stamina()
    var dry := false
    for i in 4000:
        look(goal)
        await tick(1, ["move_forward"])
        if state() == SWIM: dry = true
        if dry and state() == MOVE and player.get("Under") < 0.: break
        if player.get("Drowned") > 0: break
    keys([])
    check(player.get("Drowned") == 0 and flat(player.global_position, Vector3(886, 0, 590)) < 30, "the hero reaches the island with %.0f of %.0f stamina" % [stamina(), full])
    var box: Node3D = world.get_node("Finds/MillCoffer")
    player.call("Teleport", box.global_position + box.global_basis.z * 1.25 + Vector3.UP * .6, 0.)
    await tick(50)
    check(player.is_on_floor() and player.get("OfferedPrompt") == "Open", "the coffer can be opened from the front")
    await press("use")
    await tick(100)
    check(state() == FIND and player.get("MaxStamina") > full, "a deep breath for a swimmer")
    await press("use")
    await tick(50)
    # Two ways onto the pier of the ferry house.
    player.call("Teleport", Vector3(764, 10.8, 606), 0.)
    await tick(40)
    check(state() == SWIM or depth() > .6, "in the water off the ferry house: %.1f deep" % depth())
    return true

## A river carries the hero along, and one can leave it.
func stream() -> bool:
    var tried := 0
    var carried := 0
    var out_ := 0
    for spot in [[872, 700], [884, 768], [846, 870]]:
        # The deepest place near this bend.
        var best := Vector3.ZERO
        var deep := 0.
        for x in range(-9, 10):
            for z in range(-9, 10):
                var d: float = world.call("WaterAt", spot[0] + x, spot[1] + z) - world.call("HeightAt", spot[0] + x, spot[1] + z)
                if d > deep and d < 90.:
                    deep = d
                    best = Vector3(spot[0] + x, 0, spot[1] + z)
        if deep < 1.4: continue
        tried += 1
        best.y = world.call("WaterAt", best.x, best.z) - 1.1
        player.call("Teleport", best, 0.)
        var high := best.y
        await tick(150)
        if flat(player.global_position, best) > 1.8 and player.global_position.y < high + .2: carried += 1
        for turn in 4:
            var side := Vector3.RIGHT.rotated(Vector3.UP, turn * PI / 2)
            for i in 260:
                look(player.global_position + side * 5)
                await tick(1, ["move_forward"])
                if depth() < .8 and state() == MOVE: break
            if depth() < .8 and state() == MOVE: break
        keys([])
        await tick(20)
        if depth() < .9 and state() == MOVE: out_ += 1
    check(tried == 3, "%d deep places in the river" % tried)
    check(carried == tried, "carried along in %d of them" % carried)
    check(out_ == tried and player.get("Drowned") == 0, "and out again from %d" % out_)
    return true

## The sea lets nobody go far.
func sea() -> bool:
    await put(540, 940)
    # South, straight out.
    for z in range(900, 1020):
        if world.call("WaterAt", 540., float(z)) == 0. and world.call("HeightAt", 540., float(z)) < -1.6:
            player.call("Teleport", Vector3(540, -1.2, z), 0.)
            break
    await tick(20)
    var from := player.global_position
    check(state() == SWIM, "in the sea at %.0v" % from)
    var furthest := 0.
    for i in 1500:
        player.call("Digest", "ringcap")
        look(player.global_position + Vector3(0, 0, 10))
        await tick(1, ["move_forward", "sprint"])
        furthest = maxf(furthest, flat(player.global_position, from))
    check(furthest > 20 and furthest < 60, "even the fastest gets only %.0f m out" % furthest)
    keys([])
    # Far outside of everything, for example after a long glide.
    player.call("Teleport", Vector3(540, 3, 1160), 0.)
    await tick(60)
    from = player.global_position
    await tick(1200)
    check(state() == SWIM and player.global_position.z < from.z - 60, "from far away the tide brings the hero home: %.0f m in 20 s" % (from.z - player.global_position.z))
    return true

## Nobody climbs onto the skerry out of the water, and the glider still lands there.
func teeth() -> bool:
    var middle := Vector3(112, 0, 706)
    player.call("Teleport", Vector3(128, -1.2, 706), 0.)
    await tick(30)
    check(state() == SWIM, "in the surf")
    var highest := -9.
    var turn := 0.
    var last := 0.
    for i in 3600:
        player.call("Digest", "ringcap")
        var off: Vector3 = (player.global_position - middle).slide(Vector3.UP)
        turn += angle_difference(last, atan2(off.z, off.x))
        last = atan2(off.z, off.x)
        # Along the columns, and every now and then straight against them.
        look(middle + off.normalized().rotated(Vector3.UP, .4) * (12.6 if i % 120 < 80 else 9.))
        await tick(1, ["move_forward", "sprint"] + (["jump"] if i % 70 == 0 else []))
        highest = maxf(highest, player.global_position.y)
    keys([])
    check(highest < 1. and state() in [SWIM, AIR] and absf(turn) > TAU, "%.1f times around the skerry, never higher than %.1f m" % [absf(turn) / TAU, highest])
    player.call("Teleport", middle + Vector3(1, 30, 1), 0.)
    await tick(200)
    check(player.is_on_floor() and player.global_position.y > 13, "from above it is still open")
    return true
