# Plays the mechanics that are tried out in the yard of the test meadow, with real inputs. After dotnet build:
#   godot --headless --path . --fixed-fps 60 --script tools/test_mechanics.gd -- --only=clock,torch
# Scenarios are independent, so run several processes side by side. Without --only all run in turn.
extends "res://tools/test_world.gd"

const PARTS := ["clock", "rest", "torch", "burning", "hunt", "fear", "watch", "dawn", "island"]
const REST := 17
enum {RISE, HUNT, SWIPE, SLAM, DIVE, UNDER, COWER, STAGGER, CRUMBLE, FALLEN}

var clock_: Node
var yard: Node3D

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
    for name in PARTS:
        if only.is_empty() or only.has(name):
            scenario = name
            if name != "island": await load_meadow()
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
    print("Mechanics %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

func load_meadow():
    keys([])
    if current_scene: current_scene.free()
    world = load("res://scenes/TestRoom.tscn").instantiate()
    root.add_child(world)
    current_scene = world
    bind()
    clock_ = world.get_node("DayNight")
    yard = world.get_node("TrialGround")
    await tick(5)

func stand(at_: Vector3, toward: Vector3):
    keys([])
    player.call("Teleport", at_ + Vector3.UP * .05, atan2(-(toward - at_).x, -(toward - at_).z))
    look(toward)
    await tick(4)

func night(monsters := false):
    clock_.get_node("NightWatch").set("Active", monsters)
    clock_.set("Hour", .5)
    await tick(3)

func umbers() -> Array: return get_nodes_in_group("umbers")

func send(count := 1) -> Node3D:
    for i in 5:
        clock_.get_node("NightWatch").call("Send", player, count)
        if umbers().size() >= count: break
    return umbers()[0] if umbers().size() else null

# ---- scenarios ------------------------------------------------------------------------------
## The hours pass, the light follows, and a dungeon knows nothing of it.
func clock() -> bool:
    var sun: DirectionalLight3D = world.get_node("Sun")
    var air: Environment = world.get_node("WorldEnvironment").environment
    var noon := sun.light_energy
    check(absf(sun.rotation_degrees.x + 40.) < 3. and absf(noon - 1.52) < .02, "it begins in the light the scene was painted in: %.0f degrees, %.2f" % [sun.rotation_degrees.x, noon])
    await tick(300)
    check(absf(clock_.get("Hour") - 15.76) < .01, "the clock stands still in the meadow")
    clock_.set("Running", true)
    var from: float = clock_.get("Hour")
    await tick(1800)
    check(absf(clock_.get("Hour") - from - .5) < .02, "half a minute is half an hour: %.2f" % (clock_.get("Hour") - from))
    clock_.set("Running", false)
    var last := 99.
    for hour in [15., 18., 20., 21.]:
        clock_.set("Hour", hour)
        await tick(3)
        check(sun.light_energy < last + .001, "the sun fades towards evening, %.2f at %d" % [sun.light_energy, hour])
        last = sun.light_energy
    var bright := air.ambient_light_energy
    clock_.set("Hour", 1.)
    await tick(3)
    check(clock_.get("Night") and clock_.get("Daylight") < .01, "one o'clock is night")
    check(sun.visible and sun.light_color.b > sun.light_color.r and sun.light_energy < .8, "the moon shines")
    check(air.ambient_light_energy < bright, "the shade is darker")
    check(sun.global_basis.z.y > .3, "the moon stands above the horizon")
    # The highland tune belongs to the day.
    var music := root.get_node("Audio/Music")
    await tick(500)
    check(not music.call("Playing").contains("highland"), "the tune of the day is over: %s" % music.call("Playing"))
    var waited := 0
    while not music.call("Playing").contains("night") and waited < 5000:
        waited += 20
        await tick(20)
    check(music.call("Playing").contains("night"), "the night has its own, after %.0f s" % (waited / 60.))
    # The dial.
    clock_.set("Hour", 10.)
    await stand(yard.to_global(Vector3(-4.2, 0, 7.4)), yard.to_global(Vector3(-4.2, 0, 5.6)))
    await tick(4)
    check(player.get("OfferedPrompt") != "", "the dial can be turned")
    await press("use")
    await tick(150)
    check(absf(clock_.get("Hour") - 12.) < .1 and clock_.get("Running"), "it moves the hours on: %.2f" % clock_.get("Hour"))
    return true

func rest() -> bool:
    await stand(yard.to_global(Vector3(0, .05, 2.2)), yard.position)
    await tick(6)
    check(player.get("OfferedPrompt") != "", "the fire offers a rest")
    player.set("MaxHearts", 5)
    await tick(2, ["debug_hit"])
    await tick(120, [])
    check(player.get("Hearts") == 4, "the hero is hurt")
    await walk(yard.to_global(Vector3(0, .05, 2.2)), 200, .4)
    await tick(10)
    clock_.set("Hour", 16.)
    await press("use")
    await tick(3)
    check(paused and world.has_node("RestMenu"), "the game waits for the answer")
    check(root.gui_get_focus_owner() != null and root.gui_get_focus_owner().name == "Evening", "in the afternoon the evening is suggested")
    await press("ui_accept")
    await tick(20)
    check(not paused and state() == REST and clock_.get("Skipping"), "the hero sits down")
    var hours := []
    for i in 400:
        await tick(1)
        hours.append(clock_.get("Hour"))
        if state() == MOVE: break
    check(absf(clock_.get("Hour") - 19.5) < .05, "evening: %.2f" % clock_.get("Hour"))
    check(player.get("Hearts") == 5 and hours.size() < 400, "rested and healed after %.1f s" % (hours.size() / 60.))
    # Overnight, with the way back to this place.
    await press("use")
    await press("ui_cancel")
    await tick(5)
    check(not paused and state() == MOVE and not world.has_node("RestMenu"), "one can get up again")
    await press("use")
    await tick(3)
    check(root.gui_get_focus_owner().name == "Morning", "in the evening the morning is suggested")
    await press("ui_accept")
    await tick(430)
    check(state() == MOVE and absf(clock_.get("Hour") - 6.5) < .05 and not clock_.get("Night"), "morning: %.2f" % clock_.get("Hour"))
    await stand(Vector3(0, 0, 0), Vector3(0, 0, -5))
    player.call("FallBack", 0)
    await tick(30)
    check(flat(player.global_position, yard.position) < 3.2, "who falls wakes at this fire")
    return true

func torch() -> bool:
    await night()
    await stand(Vector3(30, 0, 44), Vector3(30, 0, 50))
    await equip(SWORD)
    await press("torch")
    await tick(40)
    check(player.get("TorchOut") and player.get("TorchLit"), "the torch burns")
    # It takes the place of the shield.
    await tick(20, ["block"])
    check(player.get("Brandishing") and not player.call("Guards", player.global_position + player.get("Facing") * 2.), "stretched out, and no guard")
    var hearts: int = player.get("Hearts")
    await tick(2, ["block", "debug_hit"])
    await tick(100, [])
    check(player.get("Hearts") == hearts - 1, "a blow goes through")
    for i in 3:
        await tick(2, ["attack"])
        await tick(18, [])
    check(player.get("TorchLit"), "it stays in the hand while striking")
    await tick(60)
    # Both hands: torch away. And the other way around the weapon goes on the back.
    await equip(GREAT)
    check(not player.get("TorchOut") and player.get("Drawn"), "a greatsword needs both hands")
    await press("torch")
    await tick(110)
    check(player.get("TorchLit") and not player.get("Drawn"), "the greatsword goes on the back for the torch")
    await tick(20, ["block"])
    check(player.get("Brandishing"), "and the torch can still be stretched out")
    await tick(10, [])
    await press("torch")
    await tick(10)
    check(not player.get("TorchOut"), "away again")
    await equip(SWORD)
    # While both hands climb, it burns on the back.
    await press("torch")
    await tick(30)
    await stand(Vector3(38.8, 0, -11.2), Vector3(50, 0, -7.35))
    var climbed := false
    for i in 500:
        look(player.global_position + Vector3(10, 0, 3.4))
        await tick(1, ["move_forward"])
        if state() == CLIMB and player.global_position.y > 1.5:
            climbed = true
            break
    check(climbed and player.get("TorchLit"), "it burns on while climbing")
    return true

func burning() -> bool:
    await night()
    await equip(SWORD)
    var gate: Node3D = yard.get_node("Gate")
    check(not gate.get("IsOpen"), "the gate is shut")
    await stand(yard.to_global(Vector3(3.6, 0, -6.4)), yard.to_global(Vector3(6.4, 0, -6.4)))
    for i in 3:
        var pot: Node3D = yard.get_node("Brazier%d" % (i + 1))
        check(pot.get("Cold"), "brazier %d is cold" % (i + 1))
        var before := pot.global_position - yard.global_basis.x * 1.5
        await walk(before, 300, .3)
        look(pot.global_position)
        if i == 0:
            await tick(50, ["block"])
            check(pot.get("Cold"), "a shield lights nothing")
            await tick(10, [])
            await press("torch")
            await tick(40)
        for k in 80:
            look(pot.global_position)
            await tick(1, ["block", "move_forward"])
            if not pot.get("Cold"): break
        await tick(12, [])
        check(not pot.get("Cold"), "the torch lights it")
    await tick(110)
    check(gate.get("IsOpen"), "three fires open the gate")
    # Thorns.
    var thorns: Node3D = yard.get_node("Thorns")
    await stand(thorns.global_position + yard.global_basis.z * 2.4, thorns.global_position)
    await equip(SWORD)
    for i in 3:
        await tick(2, ["attack"])
        await tick(20, [])
    check(is_instance_valid(thorns), "a blade does nothing to the thorns")
    await tick(30)
    for i in 160:
        look(thorns.global_position)
        await tick(1, ["block", "move_forward"])
        if thorns.get("Burning"): break
    keys([])
    check(thorns.get("Burning"), "fire does")
    var where := thorns.global_position
    await tick(200)
    check(not is_instance_valid(thorns), "they burn down")
    await walk(where - yard.global_basis.z * 2.2, 300, .5)
    check((player.global_position - where).dot(yard.global_basis.z) < -1.5, "and the way is free")
    return true

## One of them, from the first claw to the last clod.
func hunt() -> bool:
    await night()
    await stand(Vector3(30, 0, 44), Vector3(30, 0, 50))
    await equip(SWORD)
    var foe := await send()
    if not check(foe != null, "one climbs out of the ground"): return true
    check(foe.get("Current") == RISE and not foe.get("CanLock") and flat(foe.global_position, player.global_position) > 6., "at a distance, and untouchable at first")
    await tick(110)
    check(foe.get("Current") != RISE and foe.get("CanLock") and foe.get("Hostile"), "then it hunts")
    var hearts: int = player.get("Hearts")
    for i in 700:
        await tick(1)
        if player.get("Hearts") < hearts: break
    check(player.get("Hearts") < hearts, "its claws hurt")
    # Behind the shield nothing happens.
    player.call("Heal", 9)
    hearts = player.get("Hearts")
    var blows := 0
    var was := -1
    for i in 900:
        look(foe.global_position)
        await tick(1, ["block"])
        var now: int = foe.get("Current")
        if now != was and now in [SWIPE, SLAM]: blows += 1
        was = now
        if blows >= 3 and now not in [SWIPE, SLAM]: break
    check(blows >= 2 and player.get("Hearts") == hearts, "a shield holds %d blows" % blows)
    # It dives and comes up somewhere else.
    var dived := false
    foe.set("_dig", 0.)
    for i in 900:
        foe.set("_dig", minf(foe.get("_dig"), 0.) if not dived else 9.)
        look(foe.global_position)
        await tick(1, ["block"])
        if foe.get("Current") == UNDER:
            if not dived: check(foe.get("collision_layer") == 0 and not foe.get("CanLock"), "under the ground nothing can strike it")
            dived = true
        elif dived and foe.get("Current") == HUNT: break
    check(dived and foe.get("Current") in [HUNT, SWIPE, SLAM] and flat(foe.global_position, player.global_position) < 7., "it digs itself in and comes up near the hero")
    check(foe.global_position.y > -.3 and foe.is_on_floor(), "on firm ground")
    for i in 1200:
        if not is_instance_valid(foe) or foe.get("Health") <= 0: break
        look(foe.global_position)
        var far := flat(foe.global_position, player.global_position)
        await tick(1, ["move_forward"] if far > 1.7 else (["attack"] if i % 16 < 2 else []))
    keys([])
    await tick(100)
    check(umbers().is_empty(), "four hits turn it into earth again")
    return true

func fear() -> bool:
    await night()
    # At the fire of the yard nobody comes close.
    await stand(yard.to_global(Vector3(0, .05, 2.4)), yard.position)
    player.call("Heal", 9)
    var hearts: int = player.get("Hearts")
    var foe := await send(2)
    if not check(foe != null, "they come up outside of the light"): return true
    var closest := 99.
    for i in 1100:
        await tick(1)
        for u in umbers(): closest = minf(closest, flat(u.global_position, yard.position))
    check(closest > 10. and player.get("Hearts") == hearts, "none comes closer to the fire than %.1f m" % closest)
    for i in 1500:
        if umbers().is_empty(): break
        await tick(1)
    check(umbers().is_empty(), "in the end they give up")
    # In the open: the torch holds one at a distance.
    await stand(Vector3(30, 0, 44), Vector3(30, 0, 50))
    await equip(SWORD)
    await press("torch")
    await tick(40)
    foe = await send()
    var quailed := 0
    var hurt := false
    var health: int = foe.get("Health")
    for i in 1100:
        if not is_instance_valid(foe) or foe.get("Health") <= 0: break
        look(foe.global_position)
        await tick(1, ["block"])
        if not is_instance_valid(foe): break
        if foe.get("Current") == COWER: quailed += 1
        hurt = hurt or foe.get("Health") < health
    check(quailed > 60, "it cowers before the flame, %.1f s" % (quailed / 60.))
    return true

## The watch: nobody by day or at a fire, somebody in the dark, more of them after every dungeon.
func watch() -> bool:
    var sentry := clock_.get_node("NightWatch")
    await stand(Vector3(30, 0, 44), Vector3(30, 0, 50))
    clock_.set("Hour", 12.)
    await tick(2400)
    check(umbers().is_empty(), "nobody comes by day")
    await stand(yard.to_global(Vector3(0, .05, 2.4)), yard.position)
    clock_.set("Hour", 23.)
    await tick(2400)
    check(umbers().is_empty(), "nobody comes to the fire")
    await stand(Vector3(30, 0, 44), Vector3(30, 0, 50))
    var waited := 0
    while umbers().is_empty() and waited < 2400:
        waited += 1
        await tick(1)
    check(waited > 300 and waited < 1700, "in the dark somebody comes after %.0f s" % (waited / 60.))
    check(umbers().size() <= sentry.get("Most") and sentry.get("Most") == 2, "few in the beginning: %d" % umbers().size())
    check(player.get("Remarked") != "", "the hero notices")
    await tick(130)
    check(root.get_node("Audio/Music").call("Playing").contains("battle"), "battle music: %s" % root.get_node("Audio/Music").call("Playing"))
    return true

func dawn() -> bool:
    await night()
    await stand(Vector3(30, 0, 44), Vector3(30, 0, 50))
    await send(2)
    await tick(130)
    var many := umbers().size()
    player.set("MaxHearts", 40)
    player.call("Heal", 40)
    clock_.set("Hour", 4.97)
    clock_.set("Running", true)
    var waited := 0
    while umbers().size() and waited < 900:
        waited += 1
        await tick(1)
    check(many == 2 and umbers().is_empty() and waited < 600, "%d of them turn to earth %.1f s after half past four" % [many, waited / 60.])
    return true

## The same things out in the land.
func island() -> bool:
    await load_world()
    clock_ = world.get_node("DayNight")
    await night()
    await put(506, 822.4, Vector3(506, 0, 820))
    await tick(8)
    check(player.get("OfferedPrompt") != "", "one can rest at the Home fire")
    # Water puts the torch out.
    await put(676, 862, Vector3(600, 0, 862))
    await press("torch")
    await tick(40)
    check(player.get("TorchLit"), "the torch burns on the beach")
    for i in 500:
        look(player.global_position + Vector3(-10, 0, 0))
        await tick(1, ["move_forward"])
        if not player.get("TorchLit"): break
    keys([])
    check(player.get("TorchOut") and not player.get("TorchLit") and world.get("Rescues") == 0, "waist deep it goes out")
    # They find their places on uneven ground and never in water or in the barrow.
    var bad := 0
    var came := 0
    for spot in [[560, 760], [600, 700], [470, 760], [420, 620], [520, 560], [330, 392], [700, 740]]:
        await put(spot[0], spot[1])
        await tick(5)
        clock_.get_node("NightWatch").call("Send", player, 2)
        for u in umbers():
            came += 1
            if absf(u.global_position.y - world.call("HeightAt", u.global_position.x, u.global_position.z)) > .4 or world.call("WaterAt", u.global_position.x, u.global_position.z) > u.global_position.y: bad += 1
            u.free()
    check(came >= 10 and bad == 0, "%d came up in the open land, %d of them in bad places" % [came, bad])
    # In the grave one is safe.
    clock_.get_node("NightWatch").set("Active", true)
    player.call("Teleport", Vector3(474, world.call("HeightAt", 474, 706) + .1, 706), 0.)
    await tick(2400)
    check(umbers().is_empty(), "nobody comes into the barrow")
    return true
