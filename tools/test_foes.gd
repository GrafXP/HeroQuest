# The enemies of the open land: whether each one keeps to its verse, whether every answer to it works, how the giants
# stay in their lairs, and how camps and groups come and go. First on an empty floor, then on the island.
#   godot --headless --path . --fixed-fps 60 --script tools/test_foes.gd -- --only=shields,flyers
extends "res://tools/test_wildlife.gd"

const FOES := ["elbows", "lens", "openings", "table", "patterns_a", "patterns_b", "patterns_c", "shields", "slag", "swarms", "shells", "flyers", "ghosts", "packs", "leashes", "giants_a", "giants_b", "giants_c", "post", "strongholds", "spoils", "roamers", "rounds", "peace", "arena", "arena_menu", "arena_crowd", "arena_giants", "arena_hush"]
const OUTSIDE := ["giants_a", "giants_b", "giants_c", "strongholds", "spoils", "roamers", "rounds", "peace"]
var pit: Node3D
var keeper: Node3D
var band_ := 100

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
    threats = true
    for name in FOES:
        if only.is_empty() or only.has(name):
            scenario = name
            if name in OUTSIDE:
                await load_world()
                clock_ = world.get_node("DayNight")
                clock_.set("Running", false)
                clock_.get_node("NightWatch").set("Active", false)
                world.get_node("Wildlife").set("Active", false)
                keeper = world.get_node("Threats")
            elif name.begins_with("arena"): await load_arena()
            elif name == "post":
                await load_meadow()
                clock_.get_node("NightWatch").set("Active", false)
            else: await load_pit()
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
            forget()
    print("Foes %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

# ---- room to fight -------------------------------------------------------------------------------
## The smallest distance over the ground between the hero's axis and a bone of the body. Arms, claws and weapons may touch.
func nearest_bone(foe: Node3D) -> float:
    var bones: Skeleton3D = foe.find_children("*", "Skeleton3D", true, false)[0]
    var best := 9.
    for b in bones.get_bone_count():
        var name := bones.get_bone_name(b)
        if not ["Hips", "Spine", "Chest", "Back", "Neck", "Head", "Mantle", "Stem1", "Stem2", "Top"].has(name): continue
        var p: Vector3 = bones.global_transform * bones.get_bone_global_pose(b).origin - player.global_position
        if p.y > .1 and p.y < 1.75: best = minf(best, Vector2(p.x, p.z).length())
    return best

## Three of a kind, and a hero who runs into them and strikes without a pause: nobody stands inside of anybody else.
func elbows() -> bool:
    for id in ["gnarling", "knight", "rimeback", "gulper", "weaver", "bogling", "gloomhound", "mosshorn", "deckhand", "sentinel"]:
        await clean()
        var three := []
        for i in 3: three.append(await face(id, 5. + i * .6, true, (i - 1) * 2.))
        for foe in three: foe.set("MaxHealth", 999); foe.set("Health", 999)
        var inside := 0
        var closest := 9.
        for t in 420:
            player.call("Heal", 9)
            three.sort_custom(func(a, b): return flat(a.global_position, player.global_position) < flat(b.global_position, player.global_position))
            look(three[0].global_position)
            await tick(1, ["move_forward"] + (["attack"] if t % 26 < 2 else []))
            var here := minf(nearest_bone(three[0]), nearest_bone(three[1]))
            closest = minf(closest, here)
            if here < .27: inside += 1
        keys([])
        var struck := 0
        for foe in three: struck += 999 - life(foe)
        check(inside <= 6, "%s: %d of 420 steps inside of each other, closest %.2f m" % [id, inside, closest])
        check(struck > 0, "%s: and the blade still gets there, %d" % [id, struck])
    check(player.get_node("Elbowroom").get("Longest") < 40., "measuring a new kind holds nobody up: %.1f ms" % player.get_node("Elbowroom").get("Longest"))
    return true

## Metres between the lens and the hero, taken as a line from his knees to the top of his head.
func lens_gap() -> float:
    var lens_: Vector3 = camera.get("Camera").global_position
    return lens_.distance_to(Geometry3D.get_closest_point_to_segment(lens_, player.global_position + Vector3.UP * .4, player.global_position + Vector3.UP * 1.62))

## With the back to a wall, in a corner, in a passage and in a low room the camera never ends up in the hero's head, and it does not jump.
func lens() -> bool:
    slab(Vector3(0, 2, -3.), Vector3(12, 4, .5))
    slab(Vector3(20, 2, -3.), Vector3(12, 4, .5)); slab(Vector3(26, 2, 2), Vector3(.5, 4, 12))
    slab(Vector3(40, 2, 1.1), Vector3(20, 4, .5)); slab(Vector3(40, 2, -1.1), Vector3(20, 4, .5))
    slab(Vector3(60, 2.6, 0), Vector3(6, .5, 6)); slab(Vector3(60, 1.3, 3), Vector3(6, 2.6, .5)); slab(Vector3(60, 1.3, -3), Vector3(6, 2.6, .5)); slab(Vector3(63, 1.3, 0), Vector3(.5, 2.6, 6)); slab(Vector3(57, 1.3, 0), Vector3(.5, 2.6, 6))
    await tick(3)
    for spot in [["back to a wall", Vector3(0, .05, -2.4), 1.], ["in a corner", Vector3(25.4, .05, -2.4), 1.], ["in a passage", Vector3(40, .05, 0), 1.], ["in a low room", Vector3(60, .05, 2.4), .35], ["locked on, back to a wall", Vector3(0, .05, -2.4), 1.]]:
        var locked: bool = spot[0].begins_with("locked")
        player.call("Teleport", spot[1], PI if locked else 0.)
        await tick(40)
        var foe: Node3D
        if locked:
            foe = await face("knight", -4.)
            foe.set("MaxHealth", 999); foe.set("Health", 999)
            await tick(8)
            await press("lock_on")
        var worst := 9.
        var jump := 0.
        var solid := 0
        var last := Vector3.INF
        for i in 390:
            if not locked: camera.call("SetYaw", i * TAU / 360.)
            else: player.call("Heal", 9)
            await tick(1, ["move_back"] if locked and i % 50 < 40 else ["attack"] if locked else [])
            await process_frame
            if i < 30: continue
            var here: Vector3 = camera.get("Camera").global_position - player.global_position
            if last != Vector3.INF: jump = maxf(jump, here.distance_to(last))
            last = here
            worst = minf(worst, lens_gap())
            if lens_gap() < .6 and camera.get("Veil") < .5: solid += 1
        keys([])
        check(worst > spot[2], "%s: never closer than %.2f m" % [spot[0], worst])
        check(solid == 0, "%s: so close only when one can look through him" % spot[0])
        check(jump < .7, "%s: at most %.2f m from one picture to the next" % [spot[0], jump])
        if foe: foe.free()
    return true

# ---- helpers ------------------------------------------------------------------------------------
func slab(at_: Vector3, size: Vector3) -> StaticBody3D:
    var body := StaticBody3D.new()
    body.position = at_
    var shape := CollisionShape3D.new()
    shape.shape = BoxShape3D.new()
    shape.shape.size = size
    body.add_child(shape)
    world.add_child(body)
    return body

## An empty floor of 300 metres, the hero, and the post that calls the enemies.
func load_pit():
    keys([])
    leave()
    world = Node3D.new()
    root.add_child(world)
    current_scene = world
    slab(Vector3(0, -1, 0), Vector3(300, 2, 300))
    player = load("res://scenes/Player.tscn").instantiate()
    player.position = Vector3(0, .05, 0)
    world.add_child(player)
    camera = player.get_node("CameraRig")
    pit = load("res://scripts/Foes/Proving.cs").new()
    pit.position = Vector3(120, 0, 120)
    world.add_child(pit)
    await tick(20)
    # Whatever the scenario before has left in the hand.
    await equip(0)

func load_arena():
    await open("res://scenes/Arena.tscn")
    world = current_scene
    bind()
    world.call("Forget")
    player.set("MaxHearts", 60)
    player.call("Heal", 99)
    await tick(5)

## Everybody who stands in the arena, old kinds and new ones.
func guests() -> Array:
    return get_nodes_in_group("enemies").filter(func(f): return not f.is_queued_for_deletion() and f.get("Health") > 0 and f.get("Leaving") != true)

## One foe, some metres in front of the hero, awake and turned to the hero.
func face(id: String, far := 5., wake := true, side := 0.) -> Node3D:
    band_ += 1
    var foe: Node3D = pit.call("Call", id, Vector3(side, 0, -far), PI, band_)
    foe.call("AtOnce")
    await tick(2)
    if wake: foe.call("Provoke")
    return foe

func clean():
    keys([])
    for foe in get_nodes_in_group("enemies"): foe.free()
    for shot_ in get_nodes_in_group("shots"): shot_.free()
    for thing in get_nodes_in_group("cargo") + get_nodes_in_group("eggs"): thing.free()
    player.call("Teleport", Vector3(0, .05, 0), 0.)
    player.call("Heal", 99)
    look(Vector3(0, 0, -10))
    await tick(70)

func now(foe) -> String: return foe.get("NowClip") if is_instance_valid(foe) else ""
func mode(foe) -> String: return foe.get("ModeName") if is_instance_valid(foe) else "gone"
func life(foe) -> int: return foe.get("Health") if is_instance_valid(foe) else 0
func strike(foe, how: String, damage: int, degrees := 0.) -> bool: return pit.call("Strike", foe, how, damage, degrees)

## Waits until it is in the middle of this blow, and then some seconds more.
func during(foe, clip: String, after := 0., limit := 1200) -> bool:
    var ok := await until(func(): return not is_instance_valid(foe) or now(foe) == clip and foe.get("IntoBlow") >= after, limit)
    return ok and is_instance_valid(foe)

## Every blow in its order, for as long as somebody watches. The hero stands there and heals.
func recited(foe: Node3D, seconds: float) -> Array:
    var said := []
    var was := ""
    var into := 0.
    for i in int(seconds * 60):
        if not is_instance_valid(foe) or foe.get("Health") <= 0: break
        var clip := now(foe)
        if clip != "" and (clip != was or foe.get("IntoBlow") < into): said.append(clip)
        was = clip
        into = foe.get("IntoBlow")
        if player.get("Hearts") < 3: player.call("Heal", 9)
        await tick(1)
    return said

# ---- the table ----------------------------------------------------------------------------------------
## At least 25 kinds, and all of them keep what the table promises.
func table() -> bool:
    check(pit.get("Count") >= 25, "at least 25 kinds: %d" % pit.get("Count"))
    var faults: Array = pit.call("Faults")
    check(faults.is_empty(), "the table is sound: %s" % ", ".join(PackedStringArray(faults)))
    var ways := {}
    for i in pit.get("Count"):
        var id: String = pit.call("IdOf", i)
        ways[pit.call("WayOf", id)] = true
        var path := "res://assets/characters/foes/%s.glb" % id
        check(ResourceLoader.exists(path), "%s has a model" % id)
        if not ResourceLoader.exists(path): continue
        var model: Node3D = load(path).instantiate()
        var anim: AnimationPlayer = model.find_children("*", "AnimationPlayer", true, false)[0]
        var fault := motion_fault(anim)
        check(fault.is_empty(), "%s moves smoothly %s" % [id, fault])
        model.free()
    check(ways.size() >= 9, "they do not all fight in the same way: %d ways" % ways.size())
    return true

## A leg can flip when the foot passes too close to the hip. Sample at the
## authored 30 fps, since the importer can remove intermediate keys.
func motion_fault(anim: AnimationPlayer) -> String:
    for clip in ["Idle", "Walk", "Run", "Fly", "Hover", "Glide"]:
        if not anim.has_animation(clip): continue
        var take := anim.get_animation(clip)
        var frames := roundi(take.length * 30)
        for track in take.get_track_count():
            if take.track_get_type(track) != Animation.TYPE_ROTATION_3D: continue
            var start := take.rotation_track_interpolate(track, 0.)
            var prev := start
            for frame in range(1, frames + 1):
                var rot := take.rotation_track_interpolate(track, take.length * frame / frames)
                if not rot.is_finite() or prev.angle_to(rot) > PI * .5:
                    return "%s flips in %s at frame %d" % [take.track_get_path(track), clip, frame]
                prev = rot
            if prev.angle_to(start) > deg_to_rad(1.):
                return "%s jumps at the seam of %s" % [take.track_get_path(track), clip]
    return ""

# ---- patterns -------------------------------------------------------------------------------------------
## Told twice, a verse is the same verse, and it is the one in the table.
func patterns(names: Array):
    for id in names:
        await clean()
        # The boar of the wood must not find a wall, and nobody else wants one either.
        var far := minf(6., pit.call("ReachOf", id) * .8 + 1.)
        var foe := await face(id, far)
        var said := await recited(foe, 17.)
        var lines: Array = []
        var known := false
        for distance in [far, 1., 2.4, 4.5, 7.]:
            var verse := []
            for line in pit.call("LinesAt", id, distance): if not line.is_valid_float(): verse.append(line)
            if verse.is_empty() or said.size() < verse.size(): continue
            if said.slice(0, verse.size()) == verse:
                known = true
                lines = verse
        check(known, "%s says its verse: %s" % [id, " ".join(PackedStringArray(said))])
        if not known or id == "cinderling": continue
        # From then on every line is followed by the one that belongs there, wherever the hero has been pushed to.
        var rounds := 0
        for i in said.size() - lines.size() + 1: if said.slice(i, i + lines.size()) == lines: rounds += 1
        check(rounds >= 1 and said.size() >= lines.size(), "%s: %d rounds in 17 s" % [id, rounds])

func patterns_a() -> bool:
    await patterns(["gnarling", "slinger", "drummer", "bulwark", "chief", "bogling", "knight"])
    return true

func patterns_b() -> bool:
    await patterns(["cinderling", "rimeback", "golem", "thornling", "spiderling", "weaver", "mosshorn"])
    return true

func patterns_c() -> bool:
    await patterns(["jelly", "deckhand", "spouter", "gloomhound", "sentinel", "lantern"])
    # A flower that nobody touches does not snap.
    await clean()
    var foe := await face("gulper", 6., false)
    await tick(200)
    check(mode(foe) == "Hidden" and not foe.get("CanLock"), "a gulper lies in wait, and nobody can aim at it")
    await stand(Vector3(0, 0, -3.4), foe.global_position)
    check(await during(foe, "Snap", 0., 300), "it snaps when somebody comes near")
    player.call("Teleport", Vector3(0, 0, 6), 0.)
    check(await during(foe, "Snap", 1.4, 200), "and then it chews")
    var before := life(foe)
    strike(foe, "blade", 1)
    check(before - life(foe) == 2, "with its head down it takes twice as much: %d" % (before - life(foe)))
    return true

# ---- answers ----------------------------------------------------------------------------------------------
func shields() -> bool:
    # The bulwark.
    var foe := await face("bulwark", 5.)
    await until(func(): return mode(foe) == "Hunt", 200)
    check(foe.get("Guarding"), "a bulwark comes behind its shield")
    check(not strike(foe, "blade", 1) and life(foe) == 9, "a blade does not get through")
    check(strike(foe, "blade", 1, 180.) and life(foe) == 8, "from behind it does")
    await until(func(): return mode(foe) == "Hunt", 100)
    strike(foe, "axe", 3)
    check(mode(foe) == "Stagger" and foe.get("Dazed") > 1.5 and life(foe) == 8, "an axe breaks the guard: %s" % mode(foe))
    strike(foe, "blade", 1)
    check(life(foe) == 6, "and then every blow counts twice: %d" % life(foe))
    await clean()
    foe = await face("bulwark", 5.)
    await until(func(): return mode(foe) == "Hunt", 200)
    strike(foe, "stone", 2)
    check(foe.get("Dazed") > 1.5 and life(foe) < 9, "a thrown stone breaks it as well, and hurts")
    await clean()
    foe = await face("bulwark", 2.6)
    check(await during(foe, "Swing", .8, 900), "after the shove comes the swing")
    check(not foe.get("Guarding") and foe.get("Bared"), "and the shield is out of the way")
    # The knight answers whoever strikes its shield.
    await clean()
    foe = await face("knight", 3.)
    await until(func(): return mode(foe) == "Hunt" or now(foe) != "", 200)
    await until(func(): return foe.get("Guarding") and now(foe) == "", 900)
    strike(foe, "blade", 1)
    check(now(foe) == "Riposte" and life(foe) == 11, "a knight answers a blow on its shield with a thrust: %s" % now(foe))
    # And staggers when its lunge meets a shield.
    await clean()
    foe = await face("knight", 3.)
    keys(["block"])
    check(await during(foe, "Lunge", 0., 1500), "it lunges")
    for i in 60:
        look(foe.global_position)
        await tick(1, ["block"])
        if now(foe) == "Reel": break
    check(now(foe) == "Reel" and foe.get("Bared"), "blocked, it reels and stands open: %s" % now(foe))
    keys([])
    # A stone comes back to the one who has thrown it.
    await clean()
    foe = await face("slinger", 8.)
    var stood := false
    for i in 900:
        look(foe.global_position if is_instance_valid(foe) else Vector3(0, 0, -8))
        await tick(1, ["block"])
        if life(foe) <= 0:
            stood = true
            break
    check(stood and player.get("Hearts") == player.get("MaxHearts"), "a raised shield sends the stones back")
    # In front of its feet it does not dare to.
    await clean()
    foe = await face("slinger", 3.)
    var ran := 0.
    for i in 400:
        await tick(1)
        ran = maxf(ran, flat(foe.global_position, player.global_position))
        if now(foe) == "Sling": break
    check(ran > 4., "it wants distance before it whirls: %.1f m" % ran)
    return true

func slag() -> bool:
    # Ice throws back whoever strikes it.
    var foe := await face("rimeback", 2.2)
    check(await during(foe, "Folded", .5, 900), "a rimeback folds up")
    player.call("Teleport", foe.global_position + Vector3(0, 0, 1.5), 0.)
    await tick(2)
    var before := life(foe)
    var at_ := player.global_position
    strike(foe, "blade", 2)
    await tick(25)
    check(life(foe) == before and flat(player.global_position, at_) > 1.2, "its ice throws the hero back: %.1f m" % flat(player.global_position, at_))
    check(await during(foe, "Bare", .5, 400), "then it lies there with its belly up")
    before = life(foe)
    strike(foe, "blade", 1)
    check(before - life(foe) == 2, "and that is the moment: %d" % (before - life(foe)))
    # The golem carries its core on its back.
    await clean()
    foe = await face("golem", 9.)
    await until(func(): return mode(foe) == "Hunt", 200)
    strike(foe, "axe", 4)
    check(life(foe) == 16, "slag in front takes half of a blow: %d" % life(foe))
    strike(foe, "axe", 4, 180.)
    check(life(foe) == 8, "the core takes twice as much: %d" % life(foe))
    # The ring of its smash passes below somebody who jumps.
    await clean()
    foe = await face("golem", 6.5)
    check(await during(foe, "Smash", 1.2, 900), "both fists come down")
    var ringed := player.get("Hearts") as int
    await tick(4)
    await press("jump")
    await tick(50)
    check(player.get("Hearts") == ringed, "a jump takes the hero over the ring")
    # A rock in its way turns the mosshorn over.
    await clean()
    slab(Vector3(0, 1.5, 3.), Vector3(6, 3, 1))
    foe = await face("mosshorn", 8.)
    check(await during(foe, "Scrape", 1.85, 600), "it scrapes three times")
    player.call("Teleport", Vector3(5, 0, 0), 0.)
    check(await during(foe, "Upside", 0., 300), "it runs into the wall and lies on its back")
    check(foe.get("Bared"), "belly up")
    return true

func swarms() -> bool:
    # The last of a horde runs.
    var pack_ := []
    band_ += 1
    for i in 4:
        pack_.append(pit.call("Call", "gnarling", Vector3(i * 1.4 - 2.1, 0, -6), PI, band_))
    await tick(2)
    pack_[0].call("Provoke")
    await tick(60)
    var up := 0
    for one in pack_: if mode(one) != "Idle" and mode(one) != "Roam": up += 1
    check(up == 4, "one of them calls the others: %d" % up)
    var most := 0
    for i in 500:
        var busy := 0
        for one in pack_: if mode(one) == "Strike": busy += 1
        most = maxi(most, busy)
        if player.get("Hearts") < 3: player.call("Heal", 9)
        await tick(1)
    check(most in [2, 3], "never more than three of them strike: %d" % most)
    for i in 3: strike(pack_[i], "axe", 3)
    check(await until(func(): return mode(pack_[3]) == "Flee", 400), "the last one runs: %s" % mode(pack_[3]))
    # The drum makes them faster.
    await clean()
    var drum := await face("drummer", 12.)
    var one: Node3D = pit.call("Call", "gnarling", Vector3(4, 0, -11), PI, band_)
    check(await until(func(): return is_instance_valid(one) and one.get("Haste") > 6., 500), "the drum drives the others on")
    check(drum.get("Haste") == 0., "but not itself")
    # A bogling falls apart into two.
    await clean()
    var bog := await face("bogling", 9.)
    strike(bog, "axe", 9)
    await tick(5)
    var halves := get_nodes_in_group("enemies").filter(func(f): return f.get("Health") > 0)
    check(halves.size() == 2, "a bogling falls apart into two: %d" % halves.size())
    if halves.size() == 2:
        strike(halves[0], "blade", 1)
        await tick(5)
        check(get_nodes_in_group("enemies").filter(func(f): return f.get("Health") > 0).size() == 1, "and those stay down")
    # One spark is enough for all of them.
    await clean()
    band_ += 1
    var sparks := []
    for i in 5: sparks.append(pit.call("Call", "cinderling", Vector3(i * 1.9 - 3.8, 0, -14), PI, band_))
    await tick(3)
    strike(sparks[2], "arrow", 1)
    await tick(140)
    var left := sparks.filter(func(f): return life(f) > 0).size()
    check(left == 0, "a shot cinderling lights the others: %d left" % left)
    # Whoever strikes a trembling jelly feels it.
    await clean()
    var jelly := await face("jelly", 1.7)
    check(await during(jelly, "Spark", .3, 600), "it trembles")
    var hearts: int = player.get("Hearts")
    strike(jelly, "blade", 1)
    check(player.get("Hearts") == hearts - 1, "a blade in a trembling jelly is a bad idea")
    return true

func shells() -> bool:
    # A shut spouter is stone, but not a heavy one.
    var foe := await face("spouter", 6., false)
    player.call("Teleport", Vector3(0, 0, 14), 0.)
    await tick(30)
    check(mode(foe) == "Hidden", "far away it is only a shell: %s" % mode(foe))
    check(not strike(foe, "axe", 4) and life(foe) == 5, "blows glance off")
    await until(func(): return now(foe) == "Shut", 1500)
    await stand(foe.global_position + Vector3(0, 0, 1.1), foe.global_position)
    await until(func(): return now(foe) == "Shut" and foe.get("IntoBlow") < 1., 1200)
    await stand(foe.global_position + Vector3(0, 0, 1.1), foe.global_position)
    await tick(3)
    check(player.get("OfferedPrompt") == "Lift", "it can be lifted while it is shut: %s" % player.get("OfferedPrompt"))
    await press("use")
    await tick(60)
    check(player.get("Burden") != null, "up it goes")
    look(player.global_position + Vector3(0, 0, -10))
    await press("throw_weapon")
    await tick(120)
    check(life(foe) <= 0, "it does not survive the throw")
    # Webs hold the feet. A roll tears them.
    await clean()
    foe = await face("weaver", 6.)
    check(await until(func(): return player.get("Snared") > 0., 900), "a web catches the hero")
    var slow := 0.
    for i in 30:
        await tick(1, ["move_forward"])
        slow = pace()
    check(slow < 3.4, "and holds the feet: %.1f m/s" % slow)
    await tick(2, ["move_forward", "roll"])
    await tick(6)
    check(player.get("Snared") == 0., "a roll tears it")
    # Fire for whatever is made of wood.
    await clean()
    foe = await face("thornling", 7., false)
    await stand(foe.global_position + Vector3(0, 0, 1.2), foe.global_position)
    await press("torch")
    await tick(40)
    var before := life(foe)
    for i in 300:
        look(foe.global_position if is_instance_valid(foe) else Vector3(0, 0, -7))
        await tick(1, ["block"])
        if life(foe) <= 0: break
    check(life(foe) <= 0, "a torch burns a thornling: %d of %d left" % [life(foe), before])
    # A jar in its throat.
    await clean()
    foe = await face("gulper", 3., true)
    await until(func(): return mode(foe) != "Alert", 200)
    var was := life(foe)
    strike(foe, "jar", 1)
    check(foe.get("Dazed") > 4. and was - life(foe) >= 5, "a jar chokes a gulper: %d" % (was - life(foe)))
    return true

func flyers() -> bool:
    var foe := await face("shrike", 6.)
    var phases := []
    for i in 900:
        var p: int = foe.get("Flight")
        if phases.is_empty() or phases[-1] != p: phases.append(p)
        await tick(1)
        if player.get("Hearts") < 3: player.call("Heal", 9)
    check(phases.slice(0, 3) == [0, 1, 2], "it circles, cries and dives: %s" % str(phases))
    # Aside at the cry, and it hits the ground.
    await clean()
    foe = await face("shrike", 6.)
    await until(func(): return foe.get("Flight") == 2, 900)
    player.call("Teleport", player.global_position + Vector3(4, 0, 4), 0.)
    check(await until(func(): return foe.get("Flight") == 3, 120), "whoever steps aside sees it crash")
    check(foe.global_position.y < 1.2 or await until(func(): return foe.global_position.y < 1.2, 60), "it lies on the ground")
    # An arrow out of the air.
    await clean()
    foe = await face("shrike", 6.)
    await until(func(): return foe.get("Flight") == 0 and foe.global_position.y > 7., 300)
    strike(foe, "arrow", 1)
    check(foe.get("Flight") == 3, "an arrow takes it out of the air")
    check(await until(func(): return foe.global_position.y < .8, 120), "down it comes: %.1f" % foe.global_position.y)
    return true

func ghosts() -> bool:
    # The sentinel: behind the hero, and exactly one second.
    var foe := await face("sentinel", 7.)
    var times := []
    for k in 3:
        if not await during(foe, "Cut", 0., 900): break
        var d := foe.global_position - player.global_position
        var facing: Vector3 = player.get("Facing")
        check(flat(foe.global_position, player.global_position) < 3. and facing.dot(d.normalized()) < -.4, "it stands behind the hero: %.1f m, %.2f" % [d.length(), facing.dot(d.normalized())])
        var hearts: int = player.get("Hearts")
        var waited := 0
        while player.get("Hearts") == hearts and waited < 120:
            await tick(1)
            waited += 1
        times.append(waited / 60.)
        player.call("Heal", 9)
        await until(func(): return now(foe) != "Cut", 100)
    check(times.size() == 3 and times.max() - times.min() < .05 and absf(times[0] - 1.) < .08, "always after one second: %s" % str(times))
    check(await during(foe, "Kneel", .5, 300), "after the third it kneels")
    var before := life(foe)
    strike(foe, "blade", 1)
    check(before - life(foe) == 2, "and can be struck")
    # The light of a lantern can be sent back.
    await clean()
    foe = await face("lantern", 7.)
    await until(func(): return get_nodes_in_group("shots").size() > 0, 900)
    check(get_nodes_in_group("shots").size() > 0, "it sends a light")
    var back := false
    for i in 500:
        look(foe.global_position if is_instance_valid(foe) else Vector3(0, 0, -9))
        await tick(1, ["block"])
        if life(foe) <= 0:
            back = true
            break
    check(back, "a shield sends it home")
    return true

func packs() -> bool:
    band_ += 1
    var hounds := []
    for i in 3: hounds.append(pit.call("Call", "gloomhound", Vector3(i * 2. - 2., 0, -9), PI, band_))
    await tick(2)
    hounds[0].call("Provoke")
    var leaps := 0
    var behind := 0
    var were := {}
    for i in 1500:
        look(player.global_position + Vector3(0, 0, -10))
        await tick(1)
        if player.get("Hearts") < 3: player.call("Heal", 9)
        for hound in hounds:
            var leaping := now(hound) == "Leap"
            if leaping and not were.get(hound, false):
                leaps += 1
                var d: Vector3 = (hound.global_position - player.global_position).normalized()
                if player.get("Facing").dot(d) < .1: behind += 1
            were[hound] = leaping
    check(leaps >= 4 and behind >= leaps - 2, "they come from behind: %d of %d leaps" % [behind, leaps])
    # Fire holds them off.
    await press("torch")
    await tick(60)
    leaps = 0
    were.clear()
    for i in 400:
        var near: Node3D = hounds[0]
        for hound in hounds: if flat(hound.global_position, player.global_position) < flat(near.global_position, player.global_position): near = hound
        look(near.global_position)
        await tick(1, ["block"])
        for hound in hounds:
            if now(hound) == "Leap" and not were.get(hound, false) and player.get("Facing").dot((hound.global_position - player.global_position).normalized()) > .3: leaps += 1
            were[hound] = now(hound) == "Leap"
    check(leaps <= 1, "nobody leaps into a torch: %d" % leaps)
    return true

## Nobody follows for ever.
func leashes() -> bool:
    for id in ["gnarling", "knight", "golem", "gloomhound", "mosshorn"]:
        await clean()
        var foe := await face(id, 7.)
        var home := foe.global_position
        await tick(60)
        strike(foe, "blade", 1, 180.)
        var far := 0.
        var hurt := life(foe)
        for i in 3400:
            look(player.global_position + Vector3(0, 0, 20))
            await tick(1, ["move_forward", "sprint"] if player.global_position.z < 130 else [])
            if not is_instance_valid(foe): break
            far = maxf(far, flat(foe.global_position, home))
            if i % 200 == 0: player.call("Heal", 9)
            if mode(foe) in ["Idle", "Roam"]: break
        check(far < 80. and mode(foe) in ["Idle", "Roam"], "%s turns back after %.0f m: %s" % [id, far, mode(foe)])
        check(life(foe) > hurt, "%s is well again at home" % id)
    return true

## Where each giant can be hurt, and what brings it down.
func openings() -> bool:
    # A shell of stone, a head that is not, and a belly.
    var hill := await face("barrowback", 9.)
    check(await during(hill, "StompL", .2, 900), "Barrowback stomps")
    var before := life(hill)
    pit.call("StrikePart", hill, "Back", "blade", 3)
    await tick(14)
    check(life(hill) == before, "his shell is stone")
    pit.call("StrikePart", hill, "Head", "arrow", 3)
    await tick(14)
    check(before - life(hill) == 3, "his head is not: %d" % (before - life(hill)))
    check(await during(hill, "Snap", 1.8, 900), "he bites")
    before = life(hill)
    pit.call("StrikePart", hill, "Head", "blade", 2)
    await tick(14)
    check(before - life(hill) == 4, "with the neck on the ground it counts twice: %d" % (before - life(hill)))
    hill.call("Bruise", 24)
    slab(Vector3(0, 3, 16), Vector3(30, 6, 2))
    check(await during(hill, "Over", .3, 2600), "a wall turns him over when he rolls")
    before = life(hill)
    pit.call("StrikePart", hill, "Hips", "blade", 2)
    await tick(14)
    check(before - life(hill) == 4, "belly up: %d" % (before - life(hill)))
    # A real arrow at Mother Weft on her thread.
    await clean()
    var weft := await face("weft", 13.)
    await equip(4)
    check(await until(func(): return now(weft) == "Hang" and weft.get("IntoBlow") > .4, 2400), "Mother Weft climbs up")
    # Up on her thread she goes back to the middle first. There she holds still.
    check(weft.global_position.y > 7., "high up: %.1f m" % weft.global_position.y)
    player.call("Heal", 99)
    player.call("Teleport", weft.get("Home") * Vector3(1, 0, 1) + Vector3(0, .05, 9), 0.)
    for i in 170:
        var d: Vector3 = weft.get("LockPoint") + Vector3.UP * .4 - player.get("EyePosition")
        camera.call("SetYaw", atan2(-d.x, -d.z))
        camera.call("SetPitch", atan2(d.y, Vector2(d.x, d.z).length()))
        await tick(1, ["block", "attack"] if i > 12 else ["block"])
        if player.get("DrawAmount") >= 1. and flat(weft.global_position, weft.get("Home")) < .3: break
    await tick(3, ["block"])
    check(await until(func(): return now(weft) == "Stuck", 60), "an arrow takes her off it: %s" % now(weft))
    check(await until(func(): return weft.global_position.y < .5, 90) and weft.get("Bared"), "she lies on the ground, wide open")
    keys([])
    # Galewing, while it hangs in the air.
    await clean()
    var gale := await face("galewing", 14.)
    check(await until(func(): return gale.get("Flight") == 6, 2400), "Galewing hangs in the air before the third dive")
    pit.call("StrikePart", gale, "Hips", "arrow", 2)
    check(await until(func(): return now(gale) == "Down" and gale.global_position.y < .6, 120), "an arrow brings it down")
    check(gale.get("Bared"), "and there it lies")
    # The way out of the closing stones leads to the middle of the circle.
    await clean()
    var ninth := await face("ninth", 8.)
    ninth.call("Bruise", 41)
    check(await until(func(): return now(ninth) == "Alert" and ninth.get("IntoBlow") > .9, 3600), "the Ninth Stone falls apart")
    player.call("Heal", 99)
    var hearts: int = player.get("Hearts")
    var home: Vector3 = ninth.get("Home")
    for i in 110:
        look(home)
        await tick(1, ["move_forward", "sprint"])
    check(player.get("Hearts") == hearts, "towards the middle of the circle there is a gap")
    return true

# ---- the giants --------------------------------------------------------------------------------------------------
func hold_of(key: String) -> int:
    for i in keeper.get("HoldCount"): if keeper.call("KeyAt", i) == key: return i
    return -1

func above(p: Vector3) -> Vector3: return Vector3(p.x, world.call("HeightAt", p.x, p.z) + .1, p.z)

## A lair: the giant sleeps, wakes, fights in its order, lets the hero go, and when it has fallen it stays that way.
func lair(id: String, from: float, order: Array, seconds: float):
    var hold := hold_of("titan_" + id)
    var home: Vector3 = keeper.call("PlaceAt", hold)
    var way := Vector3.FORWARD.rotated(Vector3.UP, from)
    await stand(above(home + way * 26.), home)
    await tick(120)
    var out: Array = keeper.call("OutOf", hold)
    check(out.size() == 1, "%s is in its lair" % id)
    if out.is_empty(): return
    var foe: Node3D = out[0]
    check(foe.get("Sleeping") and not foe.get("CanLock"), "%s sleeps, and nobody can aim at it" % id)
    check(not foe.get("Hostile"), "and there is no music yet")
    # Up to it, until it wakes.
    var woke := false
    for i in 900:
        look(home)
        await tick(1, ["move_forward"])
        if not foe.get("Sleeping"):
            woke = true
            break
    check(woke, "%s wakes at %.1f m" % [id, flat(player.global_position, home)])
    player.set("MaxHearts", 40)
    player.call("Heal", 99)
    var said := []
    var was := ""
    var into := 0.
    var far := 0.
    var high := 0.
    var inside := 0
    var worst := 0
    for i in int(seconds * 60):
        var to := foe.global_position - player.global_position
        to.y = 0
        var want := []
        if to.length() > 11.: want = ["move_forward"]
        look(foe.global_position)
        await tick(1, want)
        var clip := now(foe)
        if clip != "" and (clip != was or foe.get("IntoBlow") < into): said.append(clip)
        was = clip
        into = foe.get("IntoBlow")
        far = maxf(far, flat(foe.global_position, home))
        if clip == "Hang" or foe.get("Flight") == 2: high = maxf(high, foe.global_position.y - world.call("HeightAt", foe.global_position.x, foe.global_position.z))
        # Nobody stays under or inside of its body for long.
        inside = inside + 1 if to.length() < 1.1 and not clip in ["Gone", "Sink", "Climb", "Hang", "Alert"] and absf(player.global_position.y - foe.global_position.y) < 2. else 0
        worst = maxi(worst, inside)
        if player.get("Hearts") < 9: player.call("Heal", 99)
    check(worst < 60, "%s does not stand on the hero: %.1f s" % [id, worst / 60.])
    check(player.global_position.y > world.call("HeightAt", player.global_position.x, player.global_position.z) - .8, "and nobody is pressed into the ground")
    if not order.is_empty(): check(said.slice(0, order.size()) == order, "%s: %s" % [id, " ".join(PackedStringArray(said))])
    check(far < 65., "%s stays at its place: %.0f m" % [id, far])
    if id in ["weft", "galewing"]: check(high > 7., "%s is high up in between: %.1f m" % [id, high])
    # Away from it: it turns back, sleeps and heals.
    foe.call("Bruise", 5)
    var hurt := life(foe)
    var flee_: Vector3 = above(home + way * 92.)
    for i in 8:
        if world.call("HeightAt", flee_.x, flee_.z) > .5 and world.call("WaterAt", flee_.x, flee_.z) < world.call("HeightAt", flee_.x, flee_.z): break
        way = way.rotated(Vector3.UP, .7)
        flee_ = above(home + way * 92.)
    await stand(flee_, home)
    var followed := 0.
    for i in 3600:
        await tick(1)
        if not is_instance_valid(foe): break
        followed = maxf(followed, flat(foe.global_position, home))
        if foe.get("Sleeping"): break
    check(is_instance_valid(foe) and foe.get("Sleeping") and followed < 95., "%s lets go: %s, %.0f m from its place at most" % [id, mode(foe), followed])
    check(life(foe) > hurt and life(foe) == foe.get("MaxHealth"), "%s heals" % id)
    # And its end.
    await stand(above(home + way * 24.), home)
    foe.call("Provoke")
    await tick(260)
    foe.call("Bruise", 999)
    check(life(foe) == 0, "%s falls" % id)
    await tick(330)
    check(world.find_children("*", "", true, false).filter(func(n): return n.get("Id") == "titan_%s_vessel" % id).size() == 1, "%s leaves a vessel" % id)
    await stand(above(home + way * 300.), home)
    await tick(60)
    await stand(above(home + way * 26.), home)
    await tick(120)
    check(keeper.call("OutOf", hold).filter(func(f): return life(f) > 0).is_empty() and not keeper.call("StandingAt", hold), "%s does not come back" % id)

func giants_a() -> bool:
    await lair("barrowback", 0., ["StompL", "StompR", "Snap", "StompL", "StompR", "Snap"], 28.)
    await lair("weft", 0., ["Leap", "Leap", "Stuck", "Spit", "Climb", "Hang"], 30.)
    return true

func giants_b() -> bool:
    await lair("harbour", -1.5, ["ClawL", "ClawR", "Both", "Hide", "Hidden", "ClawL"], 34.)
    await lair("ninth", 1.5, ["FistR", "FistL", "Sweep", "FistR", "FistL", "Sweep"], 32.)
    return true

func giants_c() -> bool:
    await lair("skarn", -2.5, ["Gone", "Rise", "BiteL", "BiteR", "BiteM", "Breath", "Sink", "Gone"], 25.)
    await lair("galewing", 1., ["Gust"], 24.)
    return true

# ---- places --------------------------------------------------------------------------------------------------------
## The post in the meadow calls one kind after the other.
func post() -> bool:
    var caller: Node3D = world.get_node("Proving")
    var seen := {}
    for i in caller.get("Count"):
        await stand(caller.global_position + Vector3(0, 0, 1.4), caller.global_position)
        player.call("Heal", 9)
        var next: String = caller.get("NextKind")
        await press("use")
        await tick(12)
        var one = caller.get("Called")
        if is_instance_valid(one) and one.get("KindId") == next: seen[next] = true
    check(seen.size() == caller.get("Count"), "the post calls all %d kinds: %d" % [caller.get("Count"), seen.size()])
    return true

## Everybody in a camp stands on the ground, the coffer waits, and it opens when the last one has fallen.
func strongholds() -> bool:
    var camps_ := 0
    var folk := 0
    for i in keeper.get("HoldCount"):
        var key: String = keeper.call("KeyAt", i)
        if not key.begins_with("camp_"): continue
        camps_ += 1
        var at_: Vector3 = keeper.call("PlaceAt", i)
        player.set("MaxHearts", 40)
        # Behind the fence, where nobody looks.
        var spot := Vector3.INF
        for k in 16:
            var p := at_ + Vector3.FORWARD.rotated(Vector3.UP, k * TAU / 16.) * 40.
            if world.call("HeightAt", p.x, p.z) > .5 and absf(world.call("HeightAt", p.x, p.z) - at_.y) < 14.:
                spot = above(p)
                break
        await stand(spot, at_)
        await tick(110)
        var out: Array = keeper.call("OutOf", i)
        check(out.size() == keeper.call("SizeOf", i), "%s is manned: %d of %d" % [key, out.size(), keeper.call("SizeOf", i)])
        folk += out.size()
        for foe in out:
            var gap: float = foe.global_position.y - world.call("HeightAt", foe.global_position.x, foe.global_position.z)
            if foe.get("KindId") != "shrike": check(absf(gap) < .6, "%s of %s stands on the ground: %.2f" % [foe.get("KindId"), key, gap])
    check(camps_ >= 8 and folk >= 60, "%d camps with %d enemies" % [camps_, folk])
    return true

func spoils() -> bool:
    var hold := hold_of("camp_smoke")
    var at_: Vector3 = keeper.call("PlaceAt", hold)
    player.set("MaxHearts", 40)
    player.call("Heal", 99)
    var chest: Node3D = world.find_child("smokeSpoils", true, false)
    check(chest != null, "there is a coffer")
    await stand(chest.global_position + chest.global_basis.z * 1.2, chest.global_position)
    await tick(30)
    await press("use")
    await tick(40)
    check(not chest.get("Open"), "nobody opens it while they are watching")
    var fire_: Node3D = null
    for one in get_nodes_in_group("usable"): if one.get("Camp") == true and flat(one.global_position, at_) < 4.: fire_ = one
    check(fire_ != null and not fire_.call("CanUse", player), "and nobody rests at their fire")
    var out: Array = keeper.call("OutOf", hold)
    check(out.size() == 6, "six of them: %d" % out.size())
    for foe in out: foe.call("Bruise", 99)
    await tick(30)
    check(not keeper.call("StandingAt", hold), "the camp is empty")
    check(fire_.call("CanUse", player), "now the fire is free")
    await stand(chest.global_position + chest.global_basis.z * 1.2, chest.global_position)
    await tick(10)
    await press("use")
    await tick(60)
    check(chest.get("Open"), "and the coffer opens")
    # They come back, but the coffer stays empty.
    await stand(above(at_ + Vector3(60, 0, -200)), at_)
    await tick(400)
    await stand(above(at_ + Vector3(20, 0, -34)), at_)
    await tick(60)
    check(keeper.call("OutOf", hold).is_empty(), "on the same day nobody comes back")
    await stand(above(at_ + Vector3(60, 0, -200)), at_)
    clock_.set("Running", true)
    for day in 4:
        clock_.set("Hour", 23.98)
        await tick(180)
    clock_.set("Hour", 10.)
    clock_.set("Running", false)
    await tick(60)
    await stand(above(at_ + Vector3(20, 0, -34)), at_)
    await tick(90)
    check(keeper.call("OutOf", hold).size() == 6 and chest.get("Open"), "after three days they do: %d" % keeper.call("OutOf", hold).size())
    # Whoever clears it again and rests there does not wake up among them.
    for foe in keeper.call("OutOf", hold): foe.call("Bruise", 99)
    await tick(20)
    player.call("SetCheckpoint", fire_.global_position + Vector3(1.5, .1, 1.5), 0.)
    await stand(above(at_ + Vector3(60, 0, -200)), at_)
    clock_.set("Running", true)
    for day in 4:
        clock_.set("Hour", 23.98)
        await tick(180)
    clock_.set("Hour", 10.)
    clock_.set("Running", false)
    await stand(above(at_ + Vector3(20, 0, -34)), at_)
    await tick(90)
    check(keeper.call("OutOf", hold).is_empty() and fire_.call("CanUse", player), "a camp in which the hero has rested stays free")
    return true

## The groups on the land: not where the hero starts or rests, not too many at once, and gone when nobody is near.
func roamers() -> bool:
    var start: Vector3 = player.global_position
    var near := 9999.
    var kinds_ := {}
    for i in keeper.get("HoldCount"):
        near = minf(near, flat(keeper.call("PlaceAt", i), start))
        for id in keeper.call("FolkOf", i): kinds_[id] = true
    check(near >= 150., "the first steps are safe: %.0f m" % near)
    check(kinds_.size() >= 25, "%d kinds live on the island" % kinds_.size())
    check(keeper.get("HoldCount") >= 100, "%d groups" % keeper.get("HoldCount"))
    # Across the island, as fast as the eye can follow.
    var most := 0
    var met := 0
    for leg in [[Vector2(740, 760), Vector2(1000, 640)], [Vector2(1000, 560), Vector2(1040, 330)], [Vector2(900, 300), Vector2(620, 400)], [Vector2(400, 330), Vector2(300, 440)]]:
        for k in 14:
            var p: Vector2 = leg[0].lerp(leg[1], k / 13.)
            if world.call("HeightAt", p.x, p.y) < .5: continue
            player.call("Teleport", above(Vector3(p.x, 0, p.y)), 0.)
            await tick(26)
            most = maxi(most, keeper.get("Awake"))
            met = maxi(met, get_nodes_in_group("enemies").size())
            player.call("Heal", 9)
    check(most > 6 and most <= 40, "never too many at once: %d" % most)
    await stand(above(start), start + Vector3(0, 0, -5))
    await tick(500)
    var left := 0
    for foe in get_nodes_in_group("enemies"): if foe.get("KindId") != null and flat(foe.global_position, player.global_position) > 270.: left += 1
    check(left == 0, "whoever is far away is gone: %d" % left)
    # One that has fallen stays away for two days.
    var hold := -1
    for i in keeper.get("HoldCount"):
        if keeper.call("KeyAt", i).begins_with("foragers"):
            hold = i
            break
    var at_: Vector3 = keeper.call("PlaceAt", hold)
    await stand(above(at_ + Vector3(0, 0, 40)), at_)
    await tick(110)
    var out: Array = keeper.call("OutOf", hold)
    check(out.size() == 3, "three foragers: %d" % out.size())
    if out.size() > 0: out[0].call("Bruise", 99)
    await tick(10)
    await stand(above(at_ + Vector3(0, 0, 200)), at_)
    await tick(400)
    await stand(above(at_ + Vector3(0, 0, 40)), at_)
    await tick(110)
    check(keeper.call("OutOf", hold).size() == 2, "and only two on the way back: %d" % keeper.call("OutOf", hold).size())
    return true

## Most groups walk a round through the country, all of them together, and nobody ends up in the water.
func rounds() -> bool:
    var walkers := []
    for i in keeper.get("HoldCount"): if keeper.call("RoundOf", i).size() > 1: walkers.append(i)
    check(walkers.size() >= 25, "%d groups go round the country" % walkers.size())
    var tried := 0
    for i in walkers:
        var key: String = keeper.call("KeyAt", i)
        if not (key.begins_with("foragers") or key.begins_with("patrol") or key.begins_with("horn")) or tried >= 4: continue
        tried += 1
        var home: Vector3 = keeper.call("PlaceAt", i)
        var stops: Array = keeper.call("RoundOf", i)
        # Somewhere from where they cannot see the hero.
        var spot := Vector3.INF
        for k in 24:
            var p := home + Vector3.FORWARD.rotated(Vector3.UP, k * TAU / 24.) * 80.
            if world.call("HeightAt", p.x, p.z) < .5 or world.call("WaterAt", p.x, p.z) > world.call("HeightAt", p.x, p.z): continue
            if stops.all(func(s): return flat(s, p) > 40.):
                spot = above(p)
                break
        if spot == Vector3.INF: continue
        await stand(spot, home)
        await tick(110)
        var out: Array = keeper.call("OutOf", i)
        check(out.size() == keeper.call("SizeOf", i), "%s is there: %d" % [key, out.size()])
        var gone := 0.
        var wet := 0
        for t in 4200:
            await tick(1)
            for foe in out:
                if life(foe) <= 0: wet += 1
                else: gone = maxf(gone, flat(foe.global_position, home))
            if gone > 24.: break
        check(gone > 18. and wet == 0, "%s walks on: %.0f m" % [key, gone])
        # The slowest needs its time.
        var arrived := await until(func(): return out.all(func(f): return life(f) <= 0 or flat(f.global_position, f.get("Home")) < 12.), 3600)
        check(arrived, "and all of them arrive: %s" % ", ".join(PackedStringArray(out.map(func(f): return "%.0f m" % flat(f.global_position, f.get("Home"))))))
    return true

## Nobody disturbs a hero at a camp fire, at the start or in front of a dungeon.
func peace() -> bool:
    var places := {}
    for one in get_nodes_in_group("usable"):
        if one.get("Camp") == true and one.call("CanUse", player): places["fire at %d, %d" % [one.global_position.x, one.global_position.z]] = one.global_position
    check(places.size() == 12, "twelve fires of the hero: %s" % "; ".join(PackedStringArray(places.keys())))
    places["start"] = player.global_position
    for hour in [12., 1.]:
        clock_.set("Hour", hour)
        for name in places:
            await stand(above(places[name] + Vector3(1.8, 0, 1.8)), places[name])
            await tick(200)
            var after := get_nodes_in_group("enemies").filter(func(f): return f.get("KindId") != null and f.get("Hostile") == true and f.get("ModeName") != null)
            check(after.is_empty(), "%s at %d o'clock: %d are after the hero" % [name, hour, after.size()])
    return true

# ---- the arena -----------------------------------------------------------------------------------------------------
## Every kind comes, in the number that was asked for, finds a free place and attacks.
func arena() -> bool:
    var all: Array = world.get("Everybody")
    check(all.size() == 32, "everybody can be called: %d" % all.size())
    check(world.get("Wall") >= 75., "there is room: %.0f m from the middle to the wall" % world.get("Wall"))
    for where in 3:
        world.call("Forget")
        world.call("Opt", 0, where)
        player.set("MaxHearts", 60)
        player.call("Heal", 99)
        for id in all: world.call("Want", id, 2)
        check(world.get("Wanted") == 64, "two of each are on the list: %d" % world.get("Wanted"))
        world.call("Send", true)
        var spots := {}
        for i in 60:
            await tick(1)
            for one in guests(): if not spots.has(one): spots[one] = one.global_position
        check(spots.size() == 64, "and all of them come: %d" % spots.size())
        var close := 999.
        var out_ := 0
        for one in spots:
            var at_: Vector3 = spots[one]
            close = minf(close, flat(at_, player.global_position))
            if Vector2(at_.x, at_.z).length() > world.get("Wall") - 3.: out_ += 1
            for block in world.get("Blocks"): if Vector2(at_.x - block.x, at_.z - block.y).length() < block.z: out_ += 1
        check(close > 9. and out_ == 0, "nobody appears on the hero, in a rock or in the wall: %.1f m, %d" % [close, out_])
        await tick(120)
        var idle := []
        for one in guests(): if one.get("ModeName") in ["Idle", "Roam", "Return", "Hidden"]: idle.append(one.get("KindId"))
        check(idle.is_empty(), "they attack at once: %s" % ", ".join(PackedStringArray(idle)))
        world.call("Clear")
        await tick(90)
        check(guests().is_empty() and world.get("Standing") == 0, "and go when they are sent away: %d" % guests().size())
    # They follow to the other end, and do not lose heart on the way.
    world.call("Forget")
    for id in ["gnarling", "knight", "golem", "gnarl"]: world.call("Want", id, 1)
    player.set("MaxHearts", 60)
    player.call("Heal", 99)
    world.call("Send", true)
    await tick(60)
    # A golem walks slowly.
    for i in 3400:
        look(Vector3(-60, 0, -40))
        await tick(1, ["move_forward", "sprint"] if flat(player.global_position, Vector3(-60, 0, -40)) > 4. else [])
        if i % 100 == 0: player.call("Heal", 99)
    var behind := []
    for one in guests(): if flat(one.global_position, player.global_position) > 18.: behind.append("%s %.0f m" % [one.name, flat(one.global_position, player.global_position)])
    check(guests().size() >= 4 and behind.is_empty(), "they follow through the whole arena: %s" % ", ".join(PackedStringArray(behind)))
    # The end of a fight is counted.
    for one in guests():
        if one.has_method("Bruise"): one.call("Bruise", 999)
        else: one.free()
    await tick(200)
    check(world.get("Standing") == 0, "everybody is down")
    return true

## The menu, with real keys: M, numbers, Enter, and the keys for once more and away.
func arena_menu() -> bool:
    await press("muster")
    await tick(4)
    check(paused and world.get("Choosing"), "M opens the menu, and the game waits")
    check(root.gui_get_focus_owner().name == "gnarling", "the first card is chosen")
    for key in [KEY_1, KEY_2]:
        for down in [true, false]:
            var e := InputEventKey.new()
            e.physical_keycode = key
            e.keycode = key
            e.unicode = key
            e.pressed = down
            Input.parse_input_event(e)
            await tick(2)
    check(world.get("Wanted") == 12, "1 and 2 are twelve: %d" % world.get("Wanted"))
    await press("ui_right")
    await press("ui_accept")
    await press("ui_accept")
    check(root.gui_get_focus_owner().name == "slinger" and world.get("Wanted") == 14, "Enter adds one: %d" % world.get("Wanted"))
    # The mouse: one more, one less.
    var menu_: Node = world.get_node("MusterMenu")
    for button in [MOUSE_BUTTON_LEFT, MOUSE_BUTTON_LEFT, MOUSE_BUTTON_RIGHT]:
        for down in [true, false]:
            var e := InputEventMouseButton.new()
            e.button_index = button
            e.pressed = down
            e.position = menu_.call("CardAt", "chief")
            e.global_position = e.position
            root.push_input(e, true)
            await tick(2)
    check(world.get("Wanted") == 15, "two clicks and a right click are one Warchief: %d" % world.get("Wanted"))
    # Over to the button. It lies on the right side.
    for i in 9:
        if root.gui_get_focus_owner().name == "Send": break
        await press("ui_right" if root.gui_get_focus_owner().get("Id") != null else "ui_down")
    check(root.gui_get_focus_owner().name == "Send", "the arrows lead to the button: %s" % root.gui_get_focus_owner().name)
    await press("ui_accept")
    await tick(30)
    check(not paused and guests().size() == 15, "fifteen come: %d" % guests().size())
    await press("muster_again")
    await tick(70)
    check(guests().size() == 15, "N brings the same ones anew, not twice as many: %d" % guests().size())
    await press("muster_out")
    await tick(70)
    check(guests().is_empty(), "K sends them away: %d" % guests().size())
    await press("muster")
    await tick(4)
    await press("ui_cancel")
    await tick(4)
    check(not paused and not world.get("Choosing"), "Esc shuts the menu and does not open the pause")
    # The gong does the same for a gamepad.
    var gong: Node3D = world.get_node("Gong")
    await stand(gong.global_position + Vector3(0, 0, -1.4), gong.global_position)
    await press("use")
    await tick(4)
    check(world.get("Choosing"), "the gong opens it as well")
    await press("ui_cancel")
    return true

## Many at once, and the rules of the fight.
func arena_crowd() -> bool:
    world.call("Want", "gnarling", 99)
    world.call("Opt", 0, 1)
    world.call("Send", true)
    await tick(90)
    check(guests().size() == 99, "ninety-nine Gnarlings: %d" % guests().size())
    var most := 0
    for i in 400:
        most = maxi(most, guests().filter(func(f): return f.get("ModeName") == "Strike").size())
        if i % 60 == 0: player.call("Heal", 99)
        await tick(1)
    check(most in [2, 3], "three of them strike at once: %d" % most)
    world.call("Opt", 4, 1)
    most = 0
    for i in 400:
        most = maxi(most, guests().filter(func(f): return f.get("ModeName") == "Strike").size())
        if i % 30 == 0: player.call("Heal", 99)
        await tick(1)
    check(most > 6, "or all of them, if one wants it: %d" % most)
    # Hearts, wounds, light.
    world.call("Opt", 4, 0)
    world.call("Opt", 2, 3)
    check(player.get("MaxHearts") == 20 and player.get("Hearts") == 20, "twenty hearts: %d" % player.get("MaxHearts"))
    world.call("Opt", 3, 1)
    for i in 500:
        await tick(1)
    check(player.get("Hearts") == 20 and state() != 10, "wounds heal at once")
    world.call("Opt", 5, 2)
    await tick(3)
    check(world.get_node("DayNight").get("Night"), "it is night")
    await tick(1500)
    check(get_nodes_in_group("umbers").is_empty(), "but nobody comes who was not called")
    # Whoever waits, waits.
    world.call("Forget")
    world.call("Opt", 1, 1)
    world.call("Want", "bulwark", 3)
    world.call("Clear")
    await tick(60)
    player.call("Teleport", Vector3(0, .05, 58), 0.)
    world.call("Send", true)
    await tick(240)
    check(guests().size() == 3 and guests().all(func(f): return f.get("ModeName") in ["Idle", "Roam"]), "the others stand there until they notice somebody")
    # And whoever falls finds an empty arena.
    world.call("Opt", 1, 0)
    world.call("Opt", 2, 0)
    world.call("Want", "chief", 4)
    world.call("Send", true)
    check(await until(func(): return player.get("Hearts") == 0, 3600), "four Warchiefs are too many for five hearts")
    check(await until(func(): return player.get("Hearts") > 0, 900), "the hero is back")
    await tick(80)
    check(guests().is_empty(), "and the arena is empty: %d" % guests().size())
    return true

## All six giants in one place. The bar goes from one to the next, and nothing of it is remembered.
func arena_giants() -> bool:
    for id in ["barrowback", "weft", "harbour", "ninth", "skarn", "galewing"]: world.call("Want", id, 1)
    world.call("Opt", 0, 2)
    world.call("Send", true)
    await tick(30)
    check(guests().size() == 6, "all six are there: %d" % guests().size())
    var far := 0.
    var low := 0.
    for i in 2400:
        if i % 60 == 0: player.call("Heal", 99)
        look(Vector3.ZERO)
        await tick(1, ["move_forward"] if player.global_position.length() > 30. else [])
        for one in guests():
            far = maxf(far, Vector2(one.global_position.x, one.global_position.z).length())
            low = minf(low, one.global_position.y)
    check(far < world.get("Wall") + 1. and low > -2., "nobody leaves through the wall or the floor: %.0f m, %.1f m" % [far, low])
    check(guests().filter(func(f): return f.get("ModeName") in ["Hidden", "Return"]).is_empty(), "nobody has given up")
    for one in guests():
        # What Mother Weft has laid goes with her.
        if is_instance_valid(one): one.call("Bruise", 9999)
        await tick(20)
    await tick(200)
    check(world.get("Standing") == 0, "all six fall")
    # The arena leaves no traces in the memory of a journey.
    await load_world()
    await tick(20)
    keeper = world.get_node("Threats")
    check(keeper.call("StandingAt", hold_of("titan_weft")) and keeper.call("StandingAt", hold_of("titan_skarn")), "on the island they still sleep in their lairs")
    return true

## Voices that play one of the recordings that never end by themselves.
func endless() -> Array:
    return root.get_node("Audio").get_children().filter(func(v): return v is AudioStreamPlayer3D and v.playing and v.stream is AudioStreamWAV and v.stream.loop_mode != 0)

## A warning ends with its blow, and with whoever gave it. Nobody goes on humming after death.
func arena_hush() -> bool:
    world.call("Opt", 0, 1)
    world.call("Opt", 4, 1)
    world.call("Opt", 3, 1)
    var heard := 0
    for kind in [["slinger", 10], ["lantern", 6], ["golem", 3], ["deckhand", 4], ["knight", 4], ["skarn", 1], ["ninth", 1]]:
        world.call("Forget")
        world.call("Opt", 0, 1)
        world.call("Opt", 4, 1)
        world.call("Opt", 3, 1)
        world.call("Want", kind[0], kind[1])
        world.call("Send", true)
        var most := 0
        for i in 900:
            await tick(1)
            most = maxi(most, endless().size())
        heard += most
        check(most <= kind[1] + 2, "%d %s make at most as many lasting sounds: %d" % [kind[1], kind[0], most])
        # Half of them fall, the others are sent away.
        var all := guests()
        for i in all.size():
            if i % 2 == 0: all[i].call("Die", Vector3.ZERO)
        world.call("Clear")
        await tick(150)
        check(endless().is_empty(), "and none when they are gone: %d" % endless().size())
    check(heard > 6, "they were to be heard: %d" % heard)
    return true
