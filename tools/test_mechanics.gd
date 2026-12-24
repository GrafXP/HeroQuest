# Plays the mechanics that are tried out in the yard of the test meadow, with real inputs. After dotnet build:
#   godot --headless --path . --fixed-fps 60 --script tools/test_mechanics.gd -- --only=clock,torch
# Scenarios are independent, so run several processes side by side. Without --only all run in turn.
extends "res://tools/test_world.gd"

const PARTS := ["clock", "rest", "torch", "burning", "hunt", "fear", "watch", "dawn", "island", "forage", "eating", "satchel", "finding", "larder", "mural", "journey"]
const OPEN_AIR := ["island", "larder", "mural", "journey"]
const REST := 17
const FIND := 18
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
            if name not in OPEN_AIR: await load_meadow()
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
            forget()
    print("Mechanics %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

func load_meadow():
    keys([])
    leave()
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
    check(not paused and state() == REST, "the hero sits down")
    await tick(60)
    check(clock_.get("Skipping"), "and the hours fly")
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
    var audio := root.get_node("Audio")
    var sparks: int = audio.call("CountOf", "torch_light")
    await press("satchel")
    var portrait := bag().find_child("Portrait", true, false)
    check(portrait.get_node("Studio/Animator").get("Torch").get("Lit"), "the preview shows the flame")
    check(audio.call("CountOf", "torch_light") == sparks, "the portrait does not light another torch in the world")
    await press("satchel")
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
    # It only digs between two blows and not too close, so it can take a while.
    for i in 2400:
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
    check(player.get("TorchOut") and not player.get("TorchLit") and player.get("Swims") == 0, "waist deep it goes out")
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

# ---- the satchel ------------------------------------------------------------------------------
func bag() -> Node: return world.get_node("UI/Hud/Satchel")

func reach(node: Node3D, away := 1.0):
    var d := ((yard.position if yard and is_instance_valid(yard) else player.global_position) - node.global_position) * Vector3(1, 0, 1)
    if d.length() < .2: d = Vector3.BACK
    await stand(node.global_position + d.normalized() * away, node.global_position)
    await tick(8)

## Things that lie on the ground go into the satchel, as long as there is room.
func forage() -> bool:
    var apple: Node3D = yard.get_node("Sample_apple")
    await reach(apple)
    check(player.get("OfferedPrompt").contains("Meadow Apple"), "it can be taken: %s" % player.get("OfferedPrompt"))
    await press("use")
    await tick(30)
    check(bag().call("Count", "apple") == 1 and not is_instance_valid(apple), "it is in the satchel")
    check(bag().get("AtHandNow") == "apple", "the first one is at hand")
    # On the keyboard eating has a key of its own, which works in front of other things too.
    await reach(yard.get_node("Sample_bread"))
    await hurt(1)
    await press("eat")
    await tick(70)
    check(bag().call("Count", "apple") == 0 and is_instance_valid(yard.get_node_or_null("Sample_bread")), "the apple is eaten, the bread still lies there")
    bag().call("Put", "apple", 1)
    # Five of a kind, six kinds.
    check(bag().call("Put", "apple", 9) == 4 and bag().call("Count", "apple") == 5, "five of a kind at most")
    for id in ["berries", "bread", "jerky", "fish", "honey"]: bag().call("Put", id, 1)
    var wort: Node3D = yard.get_node("Sample_sunwort")
    await reach(wort)
    await press("use")
    await tick(30)
    check(is_instance_valid(wort) and bag().call("Count", "sunwort") == 0, "a seventh kind stays outside")
    check(player.get("Remarked").contains("room"), "the hero says why: %s" % player.get("Remarked"))
    return true

func hurt(times: int):
    for i in times:
        await tick(2, ["debug_hit"])
        await tick(130, [])

func eating() -> bool:
    bag().call("Put", "bread", 2)
    await stand(Vector3(12, 0, -14), Vector3(12, 0, -20))
    var full: int = player.get("Hearts")
    await press("eat")
    await tick(80)
    check(bag().call("Count", "bread") == 2 and player.get("Hearts") == full, "nobody eats without need")
    await hurt(3)
    check(player.get("Hearts") == full - 3, "three hearts are gone")
    await press("eat")
    await tick(20)
    check(player.get("Eating") == "bread" and bag().call("Count", "bread") == 2, "eating takes a moment")
    # A blow in the middle of it: nothing is lost, nothing is won.
    await tick(2, ["debug_hit"])
    await tick(10, [])
    check(player.get("Eating") == "" and bag().call("Count", "bread") == 2, "a blow interrupts it")
    await tick(130)
    await press("eat")
    await tick(30, ["move_forward", "sprint"])
    check(player.get("Eating") == "bread" and player.get("HorizontalSpeed") < 2.6, "one walks while eating, %.1f m/s" % player.get("HorizontalSpeed"))
    await tick(70, [])
    check(player.get("Hearts") == full - 2 and bag().call("Count", "bread") == 1, "bread brings back two hearts: %d of %d" % [player.get("Hearts"), full])
    check(player.get("Drawn") and state() == MOVE, "and the sword is back in the hand")
    # Remedies work for a while.
    bag().call("Put", "sunwort", 1)
    player.call("Digest", "sunwort")
    var before: int = player.get("Hearts")
    await tick(90)
    check(player.get("Hearts") == before + 1 and player.get("Mending") > 0, "sunwort heals slowly")
    await tick(400)
    check(player.get("Hearts") == full, "until all is well")
    player.call("Digest", "ringcap")
    var least := 999.
    for i in 420:
        look(player.global_position + Vector3(sin(i * .02), 0, cos(i * .02)))
        await tick(1, ["move_forward", "sprint"])
        least = minf(least, player.get("Stamina"))
    check(least > 99., "a ring cap takes the fatigue away, %.0f" % least)
    keys([])
    # The night bulb hides from the Umbers.
    await night()
    var foe := await send()
    await tick(120)
    player.call("Digest", "nightbulb")
    await tick(120)
    check(umbers().is_empty(), "whoever smells of earth is left alone")
    return true

func inspect_portrait():
    var portrait: Control = bag().find_child("Portrait", true, false)
    var eye: Camera3D = portrait.get_node("Studio/Orbit")
    var rig := portrait.get_node("Studio/Animator")
    var live: Node = player.get_node("Animator")
    var pose: float = live.get("Position")
    var start: float = rig.get("Position")
    var front := eye.transform
    var world_camera := root.get_camera_3d().global_transform
    check(eye.get_world_3d() != player.get_world_3d(), "the inventory has its own scene")
    await tick(12, ["look_right"])
    keys([])
    check(rig.get("Current") == "Idle" and rig.get("Position") > start, "the portrait idles while the game waits")
    check(eye.position.distance_to(front.origin) > .5, "the right stick orbits the portrait")
    var side := eye.transform
    var cursor := portrait.get_global_transform_with_canvas() * (portrait.size * .5)
    var click := InputEventMouseButton.new()
    click.button_index = MOUSE_BUTTON_LEFT
    click.pressed = true
    click.position = cursor
    root.push_input(click, true)
    var motion := InputEventMouseMotion.new()
    motion.button_mask = MOUSE_BUTTON_MASK_LEFT
    motion.relative = portrait.get_global_transform_with_canvas().basis_xform(Vector2(90, 38))
    motion.position = cursor + motion.relative
    root.push_input(motion, true)
    click.pressed = false
    click.position = motion.position
    root.push_input(click, true)
    check(eye.position.distance_to(side.origin) > 1. and eye.position.y > side.origin.y, "dragging turns and tilts the camera")
    click.double_click = true
    click.pressed = true
    root.push_input(click, true)
    click.pressed = false
    root.push_input(click, true)
    check(eye.transform.is_equal_approx(front), "double click returns to the front")
    check(live.get("Position") == pose and root.get_camera_3d().global_transform == world_camera, "the live pose and camera are untouched")

func satchel() -> bool:
    for id in ["bread", "honey", "ringcap"]: bag().call("Put", id, 2)
    await stand(Vector3(12, 0, -14), Vector3(12, 0, -20))
    await hurt(2)
    await press("satchel")
    await tick(2)
    check(bag().get("Open") and paused, "it opens and the game waits")
    await inspect_portrait()
    check(bag().get("PageName") == "Arms" and bag().get("Chosen") == "sword" and bag().get("Places") == 7, "arms and tools first")
    await press("ui_right")
    await press("ui_accept")
    check(player.get("_weapon") == GREAT, "the greatsword is taken")
    var studio := bag().find_child("Portrait", true, false).get_node("Studio")
    check(studio.find_children("Greatsword*", "MeshInstance3D", true, false).any(func(m): return m.is_visible_in_tree()), "the new weapon appears in the portrait")
    var bill := func(key: int):
        for down in [true, false]:
            var e := InputEventKey.new()
            e.physical_keycode = key
            e.pressed = down
            Input.parse_input_event(e)
            await tick(2)
    await bill.call(KEY_E)
    check(bag().get("PageName") == "Provisions" and bag().get("Places") == 6 and bag().get("Chosen") == "bread", "provisions, six places")
    var hearts: int = player.get("Hearts")
    await press("ui_accept")
    check(player.get("Hearts") == hearts + 2 and bag().call("Count", "bread") == 1, "without danger one eats at once")
    await press("ui_right")
    await press("eat")
    check(bag().get("AtHandNow") == "honey", "honey is at hand now")
    var before := get_nodes_in_group("forage").size()
    await bill.call(KEY_G)
    check(bag().call("Count", "honey") == 1 and get_nodes_in_group("forage").size() == before + 1, "one of them lies on the ground")
    await bill.call(KEY_Q)
    await bill.call(KEY_Q)
    check(bag().get("PageName") == "Treasures", "the pages go round")
    await press("ui_cancel")
    await tick(3)
    check(not bag().get("Open") and not paused and state() == MOVE, "closed again")
    check(not is_instance_valid(studio), "closing frees the portrait")
    await tick(20)
    check(player.get("Drawn") and player.get("_weapon") == GREAT, "with the greatsword in the hands")
    await press("pause")
    await press("satchel")
    check(not bag().get("Open"), "not on top of the pause menu")
    await press("pause")
    return true

## A key, a lock, and the moment in which something is held up.
func finding() -> bool:
    var coffer: Node3D = yard.get_node("YardCoffer")
    var front := coffer.global_position + coffer.global_basis.z * 1.3
    await stand(front, coffer.global_position)
    await tick(8)
    check(player.get("OfferedPrompt") == "Open", "a coffer")
    await press("use")
    await tick(30)
    check(not coffer.get("Open") and player.get("Remarked").contains("Locked"), "it is locked")
    var key: Node3D = yard.get_node("YardKey")
    await stand(yard.to_global(Vector3(-1.3, 0, -10.2)), key.global_position)
    await tick(8)
    await press("use")
    await tick(20)
    check(state() == FIND and player.get("Beheld") == "yard_key" and bag().call("Has", "yard_key"), "the key is held up")
    await press("use")
    await tick(10)
    check(state() == FIND, "for a moment at least")
    await tick(60)
    await press("use")
    await tick(50)
    check(state() == MOVE and root.get_camera_3d() == player.call("get_node", "CameraRig").get("Camera"), "then the game goes on with its own camera")
    check(not is_instance_valid(key), "the key is gone from the ground")
    await stand(front, coffer.global_position)
    await tick(8)
    await press("use")
    await tick(80)
    check(coffer.get("Open") and not bag().call("Has", "yard_key"), "it opens, and the key stays in the lock")
    check(state() == FIND and player.get("Beheld") == "pocket" and bag().call("Count", "bread") == 2, "bread, and a new pocket")
    check(bag().get("Room") == 8, "room for eight kinds now")
    await tick(60)
    await press("attack")
    await tick(40)
    check(state() == MOVE and player.get("OfferedPrompt") == "", "an open coffer is only a box")
    return true

## What grows on the island, and grows again.
func larder() -> bool:
    await load_world()
    clock_ = world.get_node("DayNight")
    var store: Node = world.get_node("Larder")
    check(store.get("Places") > 350 and store.get("Places") < 2200, "%d places on the island" % store.get("Places"))
    bag().call("Put", "pocket", 1)
    for id in ["apple", "berries", "ringcap", "sunwort", "honey", "bread", "fish"]:
        var at_: Vector3 = store.call("Closest", id, Vector3(540, 0, 790))
        await put(at_.x + 1., at_.z, at_)
        await tick(35)
        check(player.get("OfferedPrompt").begins_with("Take"), "%s at %.0f, %.0f: %s" % [id, at_.x, at_.z, player.get("OfferedPrompt")])
        await press("use")
        await tick(20)
        check(bag().call("Count", id) >= 1, "%s is taken" % id)
    # Bread is there again the next day, not earlier.
    var loaf: Vector3 = store.call("Closest", "bread", Vector3(540, 0, 790))
    await put(loaf.x + 1., loaf.z, loaf)
    await tick(60)
    var there := func() -> bool: return get_nodes_in_group("forage").any(func(f): return f.global_position.distance_to(loaf) < .5)
    check(not there.call(), "the loaf is gone")
    clock_.set("Hour", 23.9)
    await tick(500)
    check(not there.call(), "still in the first night")
    for h in [6., 12., 18., 23.9]:
        clock_.set("Hour", h)
        await tick(3)
    await tick(500)
    check(there.call(), "the next day there is a new one")
    return true

func mural() -> bool:
    await load_world()
    var wall: Node3D = world.get_node("TheSink/Mural")
    var inward: Vector3 = wall.global_basis.x
    var at_ := wall.global_position - inward * 1.2 + Vector3.UP * .1
    player.call("Teleport", at_, atan2(-inward.x, -inward.z))
    await tick(12)
    check(player.get("OfferedPrompt") == "", "without a piece there is nothing to do")
    for i in 3:
        bag().call("Put", "shard_%d" % (i + 1), 1)
        await tick(10)
        check(player.get("OfferedPrompt") == "Set the piece in", "a piece fits")
        await press("use")
        await tick(60)
        check(wall.get("Placed") == i + 1 and not bag().call("Has", "shard_%d" % (i + 1)), "piece %d is in its place" % (i + 1))
    var most: float = player.get("MaxStamina")
    await tick(260)
    check(state() == FIND and player.get("MaxStamina") > most, "the whole picture is worth something")
    await press("use")
    await tick(40)
    return true

## From the menu, with nothing but sword and shield.
func journey() -> bool:
    await open("res://scenes/MainMenu.tscn")
    var card := root.gui_get_focus_owner()
    check(card != null and card.name in ["Journey", "GoOn"], "the journey is suggested first")
    (current_scene.find_child("Journey", true, false) as Button).pressed.emit()
    if not check(await arrive("res://scenes/World.tscn", 900), "the island opens"): return true
    world = current_scene
    clock_ = world.get_node("DayNight")
    bind()
    await tick(20)
    check(flat(player.global_position, Vector3(540, 0, 790)) < 1. and absf(clock_.get("Hour") - 9.) < .1, "a new morning at the five stones")
    for id in ["greatsword", "spear", "axe", "bow", "torch", "glider"]: check(not bag().call("Has", id), "no %s yet" % id)
    await tick(2, ["weapon_2"])
    await tick(60, [])
    check(player.get("_weapon") == SWORD, "nothing to change to")
    await press("weapon_next")
    await tick(60)
    check(player.get("_weapon") == SWORD, "not that way either")
    await tick(40, ["throw_weapon"])
    await tick(30, [])
    check(not player.get("WeaponAway"), "and nobody has taught the hero to throw")
    await press("torch")
    await tick(40)
    check(not player.get("TorchOut"), "no torch")
    player.call("Teleport", player.global_position + Vector3.UP * 12., 0.)
    await tick(20)
    await tick(3, ["jump"])
    await tick(10, [])
    check(state() != GLIDE, "no glider")
    await tick(120)
    # The first find waits at the first fire.
    var light: Node3D = world.get_node("Finds/Find_torch")
    await put(light.global_position.x + 1.2, light.global_position.z, light.global_position)
    await tick(10)
    await press("use")
    await tick(90)
    check(state() == FIND and player.get("Beheld") == "torch", "the torch at the Home fire")
    await press("use")
    await tick(50)
    await press("torch")
    await tick(50)
    check(player.get("TorchLit"), "and it burns")
    # The other tools stand on firm ground, where one can get at them.
    check(world.get_node_or_null("Finds/Find_glider") == null, "the glider is inside the monastery")
    check(world.get_node_or_null("Finds/Find_bow") == null, "and the bow below the lighthouse")
    for id in ["axe", "greatsword", "spear"]:
        var tool: Node3D = world.get_node("Finds/Find_" + id)
        if id == "axe":
            # This one lies in the drowned hall of the mill. The bow comes before it, and lets the lake fall.
            player.call("Teleport", tool.global_position + Vector3(0, 2.5, 0), 0.)
            await tick(60)
            check(state() == SWIM and not player.get("OfferedPrompt").begins_with("Take"), "nobody dives for the axe: '%s'" % player.get("OfferedPrompt"))
            world.call("Ebb", true)
            await tick(5)
        player.call("Teleport", tool.global_position + Vector3(0, .3, 0), 0.)
        await tick(40)
        check(player.is_on_floor() and player.get("OfferedPrompt").begins_with("Take") and player.global_position.distance_to(tool.global_position) < 1.5, "%s can be reached: %.1v, %s" % [id, player.global_position, player.get("OfferedPrompt")])
        await press("use")
        await tick(80)
        check(state() == FIND, "%s is held up" % id)
        await press("use")
        await tick(40)
    await tick(2, ["weapon_3"])
    await tick(70, [])
    check(player.get("_weapon") == SPEAR, "now there is a spear to choose")
    for name in ["PilgrimCoffer", "TollCoffer", "WreckCoffer", "RidgeCoffer", "SinkCoffer", "SummitCoffer"]:
        var box: Node3D = world.get_node("Finds/" + name)
        var front := box.global_position + box.global_basis.z * 1.25
        player.call("Teleport", front + Vector3.UP * .6, 0.)
        await tick(50)
        check(player.is_on_floor() and player.get("OfferedPrompt") == "Open", "%s can be opened from the front: %.1v, %s" % [name, player.global_position, player.get("OfferedPrompt")])
    # Open one, rest at a fire, leave for the menu and go on.
    await press("use")
    await tick(90)
    check(world.get_node("Finds/SummitCoffer").get("Open") and bag().call("Count", "honey") == 2, "honey in the coffer on the summit")
    clock_.set("Hour", 11.)
    await put(508., 822., Vector3(506, 0, 820))
    await tick(20)
    await press("use")
    await tick(20)
    await press("ui_accept")
    await tick(700)
    var rested: Vector3 = player.global_position
    var hour: float = clock_.get("Hour")
    await open("res://scenes/MainMenu.tscn")
    card = root.gui_get_focus_owner()
    if not check(card != null and card.name == "GoOn", "the menu offers to go on"): return true
    await press("ui_accept")
    if not check(await arrive("res://scenes/World.tscn", 900), "back to the island"): return true
    world = current_scene
    clock_ = world.get_node("DayNight")
    bind()
    await tick(20)
    check(flat(player.global_position, rested) < 3., "at the fire of the last rest: %.1v, rested at %.1v" % [player.global_position, rested])
    check(absf(clock_.get("Hour") - hour) < .3, "at the same hour: %.1f, was %.1f" % [clock_.get("Hour"), hour])
    check(bag().call("Has", "spear") and bag().call("Count", "honey") == 2, "with everything in the satchel")
    check(world.get_node_or_null("Finds/Find_torch") == null and world.get_node("Finds/SummitCoffer").get("Open"), "what is taken stays taken")
    return true
