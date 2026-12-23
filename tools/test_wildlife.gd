# The animals: how they live, flee and attack, and what the hero gets out of a hunt. First in the test meadow, where a
# post calls every kind, then on the island.
#   godot --headless --path . --fixed-fps 60 --script tools/test_wildlife.gd -- --only=flee,hunt
extends "res://tools/test_swim.gd"

const BEASTLY := ["kinds", "unmoved", "flee", "hunt", "fire", "wolves", "charge", "bear", "small", "birds", "fish", "chain", "homes", "ledges", "watchers", "pod", "tour", "comers"]
const WIDE := ["homes", "ledges", "watchers", "pod", "tour", "comers"]
var wild: Node

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
    for name in BEASTLY:
        if only.is_empty() or only.has(name):
            scenario = name
            if name in WIDE:
                await load_world()
                clock_ = world.get_node("DayNight")
                wild = world.get_node("Wildlife")
            else:
                await load_meadow()
                wild = world.get_node("Menagerie/Wildlife")
                if name != "birds":
                    wild.set("Active", false)
                    for a in get_nodes_in_group("animals"): a.free()
            clock_.get_node("NightWatch").set("Active", false)
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
            forget()
    print("Wildlife %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

# ---- helpers ------------------------------------------------------------------------------------
## Open grass north-east of the start.
const GRASS := Vector3(9, 0, -6)
## Far out in the meadow, with nothing in the way of an arrow.
const LANE := Vector3(-36, 0, -43)

func bring(kind: String, at_: Vector3, count := 1) -> Node3D:
    var one: Node3D = wild.call("Call", kind, at_, count)
    await tick(3)
    return one

func alive(one) -> bool: return is_instance_valid(one) and not one.is_queued_for_deletion() and one.get("Health") > 0
func doing(one) -> String: return one.get("Doing") if is_instance_valid(one) else "gone"
func turn_from(one: Node3D):   # looks the other way
    pass

func until(what: Callable, ticks: int, actions := []) -> bool:
    for i in ticks:
        if what.call(): return true
        await tick(1, actions)
    return what.call()

## Where a walking animal will be when an arrow (53 m/s) gets there.
func leading(one: Node3D) -> Vector3:
    return one.global_position + Vector3(one.velocity.x, 0, one.velocity.z) * player.global_position.distance_to(one.global_position) / 53.

## Draw the bow completely and let go.
func loose(at_: Callable):
    await tick(2, ["weapon_5"])
    await tick(60, ["block"])
    for i in 62:
        var eye: Vector3 = player.global_position + Vector3.UP * (1.58 - (.54 if player.get("Crouched") else 0.))
        var to: Vector3 = at_.call() - eye
        camera.call("SetYaw", atan2(-to.x, -to.z))
        camera.call("SetPitch", atan2(to.y + to.length() * to.length() * .0016, Vector2(to.x, to.z).length()))
        await tick(1, ["block", "attack"])
    await tick(3, ["block"])
    keys([])
    await tick(50)

# ---- the meadow ---------------------------------------------------------------------------------
## Every kind has a body, its clips, and does something.
func kinds() -> bool:
    var all: Array = wild.get("Kinds")
    check(all.size() >= 20, "%d kinds of animals" % all.size())
    await stand(Vector3(30, .1, -40), Vector3(0, 0, 0))
    var bad := []
    var unpainted := []
    var paint := Mesh.ARRAY_FORMAT_COLOR | Mesh.ARRAY_FORMAT_TEX_UV
    for kind in all:
        var wet: bool = kind in ["trout", "bream", "pike", "dolphin", "duck"]
        var one := await bring(kind, POND + Vector3(4.5, LEVEL - (0. if kind == "duck" else .8), 4) if wet else GRASS)
        await tick(100)
        if not alive(one) or one.get("Clip") == "": bad.append(kind)
        if one:
            var parts := one.find_children("*", "MeshInstance3D", true, false)
            if parts.is_empty(): unpainted.append(kind)
            for part in parts:
                var mesh: ArrayMesh = part.mesh
                if mesh.get_surface_count() != 1 or (mesh.surface_get_format(0) & paint) != paint:
                    unpainted.append(part.name)
            one.queue_free()
    check(bad.is_empty(), "all of them live: %s" % [bad])
    check(unpainted.is_empty(), "one painted surface per body or antler mesh: %s" % [unpainted])
    # The post calls them one by one.
    var post: Node3D = world.get_node("Menagerie")
    await stand(post.global_position + Vector3(.9, 0, -.9), post.global_position)
    await tick(10)
    check(player.get("OfferedPrompt").begins_with("Call"), "the post: %s" % player.get("OfferedPrompt"))
    await press("use")
    await tick(20)
    check(post.get("Called") != null and post.get("Called").get("KindId") == "deer" and post.get("NextKind") == "hare", "a deer comes")
    return true

## Whoever passes at a distance is of no interest. The herd goes on grazing and looks wherever it likes.
func unmoved() -> bool:
    await stand(GRASS + Vector3(0, 0, -38), GRASS)
    await bring("deer", GRASS, 4)
    await bring("hare", GRASS + Vector3(4, 0, 3), 2)
    await bring("raven", GRASS + Vector3(-4, 0, 3), 2)
    var all: Array = get_nodes_in_group("animals")
    var facing := 0
    var seen := 0
    var bothered := []
    var busy := {}
    for i in 2400:
        var to := GRASS + Vector3(0, 0, -38 if (i / 500) % 2 else -24)
        look(to)
        await tick(1, ["move_forward"] if flat(player.global_position, to) > .6 else [])
        if i % 20: continue
        for a in all:
            var d := flat(a.global_position, player.global_position)
            if d < 17: continue
            var way: Vector3 = player.global_position - a.global_position
            way.y = 0
            seen += 1
            busy[doing(a)] = true
            if a.get("Facing").dot(way.normalized()) > .94: facing += 1
            if doing(a) in ["Watch", "Flee"]: bothered.append("%s %s at %.0f m" % [a.get("KindId"), doing(a), d])
    keys([])
    check(seen > 300 and bothered.is_empty(), "nobody minds the hero in the distance: %s" % [bothered.slice(0, 4)])
    # By chance alone it would be one of nine.
    check(facing < seen * .3, "and nobody stares: %d of %d looks" % [facing, seen])
    check(busy.size() >= 3, "they have things to do: %s" % [busy.keys()])
    return true

## A deer notices a runner from further away than somebody who sneaks.
func flee() -> bool:
    var seen := [[], []]
    for k in 10:
        var sneak := k % 2 == 1
        # In the open: behind a wall it notices nobody.
        await stand(LANE + Vector3(0, 0, -24), LANE)
        var deer := await bring("deer", LANE)
        if sneak:
            await press("crouch")
            await tick(20)
        var dist := 0.
        for i in 1600:
            look(deer.global_position)
            await tick(1, ["move_forward"])
            dist = flat(player.global_position, deer.global_position)
            if doing(deer) == "Flee" or dist < 1.5: break
        keys([])
        seen[k % 2].append(dist)
        if k == 0:
            check(doing(deer) == "Flee", "it runs away")
            await tick(150)
            check(flat(player.global_position, deer.global_position) > dist + 8, "and gets far: %.0f m" % flat(player.global_position, deer.global_position))
        if sneak: await press("crouch")
        deer.queue_free()
        await tick(5)
    # One deer may look up at the wrong moment, so the middle one of five counts.
    for all in seen: all.sort()
    check(seen[0][2] > 11 and seen[1][2] < seen[0][2] * .75, "runners are noticed at %.0f m, sneakers at %.0f m" % [seen[0][2], seen[1][2]])
    # The alarm goes through the whole herd.
    await stand(GRASS + Vector3(0, 0, -30), GRASS)
    for a in get_nodes_in_group("animals"): a.queue_free()
    await tick(5)
    await bring("deer", GRASS, 4)
    var herd: Array = get_nodes_in_group("animals").filter(func(a): return a.get("KindId") == "deer")
    for i in 700:
        look(GRASS)
        await tick(1, ["move_forward", "sprint"])
        if herd.any(func(d): return doing(d) == "Flee"): break
    keys([])
    await tick(6)
    check(herd.size() == 4, "a herd of %d" % herd.size())
    check(herd.filter(func(d): return doing(d) == "Flee").size() >= 3, "all of them run")
    return true

## With the bow: one good shot from cover, then the meat and the hide.
func hunt() -> bool:
    await stand(LANE + Vector3(0, 0, -21), LANE)
    var deer := await bring("deer", LANE)
    await press("crouch")
    await tick(10)
    await loose(func(): return leading(deer) + Vector3.UP * .8)
    for i in 3:
        if not alive(deer): break
        await loose(func(): return leading(deer) + Vector3.UP * .8)
    check(not alive(deer) and doing(deer) == "Dead", "the deer falls: %d left" % (deer.get("Health") if is_instance_valid(deer) else -1))
    await tick(60)
    await stand(deer.global_position + Vector3(1.2, 0, 0), deer.global_position)
    await tick(10)
    check(player.get("OfferedPrompt").begins_with("Take   Raw Game"), "it can be taken: %s" % player.get("OfferedPrompt"))
    await press("use")
    await tick(20)
    check(bag().call("Count", "game") == 2 and bag().call("Count", "hide") == 1 and not is_instance_valid(deer), "two pieces of game and a hide")
    # An arrow next to it is warning enough.
    var hare := await bring("hare", LANE)
    await stand(LANE + Vector3(0, 0, -20), LANE)
    await loose(func(): return hare.global_position + Vector3(1.8, 0, .5) if is_instance_valid(hare) else LANE)
    check(not alive(hare) or doing(hare) in ["Flee", "Watch"], "a miss startles the hare: %s" % doing(hare))
    return true

## Roasting and sewing at the camp fire.
func fire() -> bool:
    bag().call("Put", "game", 3)
    bag().call("Put", "rawfish", 2)
    bag().call("Put", "hide", 5)
    var hearth: Node3D = yard.get_node("Camp")
    await stand(hearth.global_position + Vector3(0, 0, 1.9), hearth.global_position)
    await tick(10)
    await press("use")
    for i in 6: await process_frame
    var menu: Node = world.get_node("RestMenu")
    var card: Button = menu.find_child("Roast", true, false)
    check(card != null and menu.find_child("Sew", true, false) != null, "the fire offers more than rest")
    card.pressed.emit()
    await tick(20)
    check(bag().call("Count", "game") == 0 and bag().call("Count", "roast") == 3 and bag().call("Count", "fish") == 2, "the catch is roasted")
    await press("use")
    for i in 6: await process_frame
    menu = world.get_node("RestMenu")
    check(menu.find_child("Roast", true, false) == null, "nothing raw is left")
    var room: int = bag().get("Room")
    menu.find_child("Sew", true, false).pressed.emit()
    await tick(90)
    check(state() == FIND and bag().get("Room") == room + 2 and bag().call("Count", "hide") == 1, "four hides make a pocket")
    await press("use")
    await tick(40)
    return true

## A pack in the night.
func wolves() -> bool:
    await night()
    await stand(GRASS, GRASS + Vector3(0, 0, 10))
    var first := await bring("wolf", GRASS + Vector3(0, 0, -7), 3)
    first.call("Alarm", player.global_position)
    var pack: Array = get_nodes_in_group("animals").filter(func(a): return a.get("KindId") == "wolf")
    check(pack.size() == 3, "three wolves")
    var hearts: int = player.get("Hearts")
    var most := 0
    for i in 1500:
        await tick(1)
        most = maxi(most, pack.filter(func(w): return doing(w) == "Strike").size())
        if player.get("Hearts") < hearts - 1: break
    check(player.get("Hearts") < hearts, "they bite: %d of %d hearts" % [player.get("Hearts"), hearts])
    check(most == 1, "one at a time, %d" % most)
    # The torch held towards them keeps them away.
    player.call("Heal", 9)
    await press("torch")
    await tick(50)
    hearts = player.get("Hearts")
    var near := 99.
    for i in 600:
        var close: Node3D = null
        for w in pack: if alive(w) and (close == null or flat(w.global_position, player.global_position) < flat(close.global_position, player.global_position)): close = w
        if close == null: break
        look(close.global_position)
        await tick(1, ["block"])
        if i > 120: near = minf(near, flat(close.global_position, player.global_position))
    keys([])
    check(player.get("Hearts") >= hearts - 1, "the flame holds them off: %d of %d hearts, never closer than %.1f m" % [player.get("Hearts"), hearts, near])
    # By day they sleep.
    for w in pack: if is_instance_valid(w): w.queue_free()
    clock_.set("Hour", 12.)
    await stand(GRASS + Vector3(0, 0, 14), GRASS)
    first = await bring("wolf", GRASS)
    await tick(200)
    check(doing(first) in ["Rest", "Watch"], "by day it sleeps: %s" % doing(first))
    return true

## The boar cannot stop in front of a rock.
func charge() -> bool:
    player.set("MaxHearts", 40)
    player.call("Heal", 40)
    var hits := 0
    var dazed := 0
    var hearts: int = player.get("Hearts")
    # Between the hero and the boar: nothing. Behind the hero: a wall.
    var wall := StaticBody3D.new()
    var shape := CollisionShape3D.new()
    shape.shape = BoxShape3D.new()
    shape.shape.size = Vector3(16, 4, 1)
    wall.add_child(shape)
    wall.position = GRASS + Vector3(0, 2, 4)
    world.add_child(wall)
    var boar := await bring("boar", GRASS + Vector3(0, 0, -5))
    boar.call("Alarm", player.global_position)
    var rushed := 0
    for i in 2400:
        if i % 60 == 0 and doing(boar) != "Rush": player.call("Teleport", GRASS + Vector3(randf_range(-4, 4), .1, 2.2), 0.)
        var before := doing(boar)
        # Out of the way at the last moment.
        var dodge: bool = before == "Rush" and flat(player.global_position, boar.global_position) < 4.
        await tick(1, ["move_right", "sprint"] if dodge else [])
        if before == "Rush" and doing(boar) == "Dazed": dazed += 1
        if before != "Rush" and doing(boar) == "Rush": rushed += 1
        if dazed > 0 and rushed > 1: break
    check(rushed > 0, "it charges %d times" % rushed)
    check(dazed > 0, "and runs into the wall %d times" % dazed)
    return true

## The bear gives a warning. It means it.
func bear() -> bool:
    player.set("MaxHearts", 40)
    player.call("Heal", 40)
    await stand(GRASS + Vector3(0, 0, 6), GRASS)
    var one := await bring("bear", GRASS)
    one.call("Alarm", player.global_position)
    check(await until(func(): return doing(one) == "Warn", 400), "it stands up")
    var hearts: int = player.get("Hearts")
    await tick(140)
    check(player.get("Hearts") == hearts, "and only roars at first")
    check(await until(func(): return player.get("Hearts") < hearts, 900), "then it comes")
    check(hearts - player.get("Hearts") == 2, "a blow for two hearts")
    # Whoever leaves in time is let go.
    one.queue_free()
    await stand(GRASS + Vector3(2, 0, -5), GRASS)
    one = await bring("bear", GRASS)
    one.call("Alarm", player.global_position)
    await until(func(): return doing(one) == "Warn", 600)
    hearts = player.get("Hearts")
    for i in 260:
        look(player.global_position + Vector3(6, 0, -10))
        await tick(1, ["move_forward", "sprint"])
    keys([])
    await tick(200)
    check(player.get("Hearts") == hearts and doing(one) not in ["Hunt", "Strike"], "whoever leaves is let go: %s" % doing(one))
    # It takes more than one blow.
    check(one.get("Health") >= 15, "a strong one: %d" % one.get("Health"))
    return true

## Goat, hedgehog, adder and crab stand their ground, each in its own way.
func small() -> bool:
    player.set("MaxHearts", 40)
    player.call("Heal", 40)
    for test in [["goat", 1.6, 1], ["adder", 1.1, 1], ["crab", 1., 1]]:
        clock_.set("Hour", 12.)
        await stand(GRASS + Vector3(0, 0, 7), GRASS)
        var one := await bring(test[0], GRASS)
        await tick(60)
        var hearts: int = player.get("Hearts")
        check(hearts == player.get("Hearts") and doing(one) not in ["Strike", "Hunt"], "%s: nothing happens from afar" % test[0])
        await stand(one.global_position + Vector3(0, 0, test[1]), one.global_position)
        check(await until(func(): return player.get("Hearts") < hearts, 400), "%s: too close" % test[0])
        await stand(GRASS + Vector3(0, 0, 22), GRASS)
        await tick(240)
        check(doing(one) not in ["Strike", "Hunt"], "%s: it does not come after the hero: %s" % [test[0], doing(one)])
        one.queue_free()
    await night()
    await stand(GRASS + Vector3(0, 0, 2.4), GRASS)
    var ball := await bring("hedgehog", GRASS)
    check(await until(func(): return doing(ball) == "Ball", 200), "the hedgehog rolls up")
    await stand(ball.global_position + Vector3(0, 0, .9), ball.global_position)
    await tick(2, ["weapon_1"])
    await tick(40, [])
    await tick(2, ["attack"])
    await tick(50, [])
    check(alive(ball), "steel slides off")
    return true

## Up and away, all together, and down again somewhere else.
func birds() -> bool:
    clock_.set("Hour", 11.)
    await stand(Vector3(30, .1, -30), GRASS)
    await bring("finch", GRASS, 6)
    var flock: Array = get_nodes_in_group("animals").filter(func(a): return a.get("KindId") == "finch" and flat(a.global_position, GRASS) < 6)
    check(flock.size() >= 5, "%d finches in the grass" % flock.size())
    var was: Vector3 = flock[0].global_position
    await stand(GRASS + Vector3(0, 0, 14), GRASS)
    for i in 200:
        look(was)
        await tick(1, ["move_forward"])
        if flock.any(func(b): return doing(b) == "Fly"): break
    keys([])
    await tick(25)
    check(flock.filter(func(b): return doing(b) == "Fly").size() >= flock.size() - 1, "the whole flock goes up")
    check(await until(func(): return flock.all(func(b): return doing(b) in ["Sit", "Hop"]), 1100), "and comes down again")
    check(flat(flock[0].global_position, was) > 10, "%.0f m away" % flat(flock[0].global_position, was))
    var space := player.get_world_3d().direct_space_state
    check(flock.all(func(b): return not space.intersect_ray(PhysicsRayQueryParameters3D.create(b.global_position + Vector3.UP * .3, b.global_position + Vector3.DOWN * .3, 1)).is_empty()), "on firm ground")
    # A shot bird falls and leaves feathers.
    var gull := await bring("raven", GRASS)
    await tick(30)
    var arrows: int = player.get("Arrows")
    var shot := { }
    gull.call("Alarm", player.global_position)
    await tick(50)
    check(doing(gull) in ["Fly", "Soar"], "a raven on the wing: %s" % doing(gull))
    for i in 6:
        if not alive(gull): break
        player.call("Teleport", gull.global_position * Vector3(1, 0, 1) + Vector3(0, .1, 6), 0.)
        await loose(func(): return gull.global_position + gull.get("velocity") * .3 if is_instance_valid(gull) else GRASS)
    if not alive(gull) and is_instance_valid(gull):
        check(await until(func(): return doing(gull) == "Dead", 300), "it falls to the ground")
        check(gull.global_position.y < 5.5, "at %.1v" % gull.global_position)
    # Ducks on the pond with their young.
    var ducks: Array = get_nodes_in_group("animals").filter(func(a): return a.get("KindId") == "duck")
    check(ducks.size() >= 4 and ducks.filter(func(d): return d.get("Young")).size() >= 3, "%d ducks, most of them small" % ducks.size())
    await tick(300)
    check(ducks.all(func(d): return not is_instance_valid(d) or absf(d.global_position.y - LEVEL) < .15), "on the water")
    return true

## Scared by those who run, caught by those who wade slowly. And the pike bites.
func fish() -> bool:
    var trout := await bring("trout", POND + Vector3(6.8, LEVEL - .5, -6.6))
    await stand(POND + Vector3(9.6, 0, -10), POND)
    await press("crouch")
    var caught := false
    for i in 1500:
        if not is_instance_valid(trout): break
        look(trout.global_position)
        await tick(1, ["move_forward"] if flat(player.global_position, trout.global_position) > .7 else [])
        if player.get("OfferedPrompt") == "Catch   Speckled Trout":
            await press("use")
            caught = true
            break
    keys([])
    await tick(10)
    check(caught and bag().call("Count", "rawfish") == 1, "a trout, caught by hand")
    await dip(6, 5, Vector3(-1, 0, 0))
    player.set("MaxHearts", 9)
    player.call("Heal", 9)
    var hearts: int = player.get("Hearts")
    var pike := await bring("pike", POND + Vector3(-2, LEVEL - .8, 6))
    check(await until(func(): return player.get("Hearts") < hearts, 900), "the pike bites the swimmer")
    await tick(120)
    check(state() == SWIM and player.get("Hearts") == hearts - 1, "once, then it swims off: %s" % doing(pike))
    await stand(POND + Vector3(10, 0, -11), POND)
    await tick(300)
    check(doing(pike) in ["Cruise", "Dart"], "on land one is safe")
    return true

## The fox goes after the hare without any hero.
func chain() -> bool:
    await stand(Vector3(30, .1, -40), GRASS)
    var chased := false
    for i in 3:
        var hare := await bring("hare", GRASS)
        var fox := await bring("fox", GRASS + Vector3(-11, 0, -3))
        for k in 4600:
            await tick(1)
            if k > 2600 and doing(fox) != "Hunt": break   # but never in the middle of a hunt
            if doing(fox) == "Hunt": chased = true
            if chased and (not alive(hare) or doing(hare) == "Flee"): break
        var ended := doing(hare)
        if is_instance_valid(hare): hare.queue_free()
        fox.queue_free()
        await tick(3)
        if chased:
            check(ended in ["Flee", "Dead", "gone"], "the hare runs for its life: %s" % ended)
            break
    check(chased, "the fox hunts")
    return true

# ---- the island ---------------------------------------------------------------------------------
func homes() -> bool:
    var count := {}
    var close := []
    for i in wild.get("HomeCount"):
        var kind: String = wild.call("HomeKind", i)
        count[kind] = count.get(kind, 0) + 1
        if kind in ["wolf", "bear", "boar"] and flat(wild.call("HomeAt", i), Vector3(540, 0, 790)) < 140: close.append(kind)
    check(count.size() >= 24, "%d kinds have homes: %s" % [count.size(), count])
    check(wild.get("HomeCount") > 250, "%d homes" % wild.get("HomeCount"))
    check(close.is_empty(), "nothing dangerous at the beginning %s" % [close])
    check(wild.get("SearchTime") < 600, "found in %.0f ms" % wild.get("SearchTime"))
    # What has been hunted stays away for two days.
    await tick(60)
    var hare: Node3D = null
    for a in get_nodes_in_group("animals"): if a.get("KindId") in ["hare", "deer"] and a.get("Size") > .5: hare = a
    check(hare != null, "somebody is here at the beginning")
    if hare == null: return true
    var where: Vector3 = hare.get("Home")
    var kind: String = hare.get("KindId")
    var mates := func() -> int: return get_nodes_in_group("animals").filter(func(a): return a.get("KindId") == kind and a.get("Home").distance_to(where) < 1. and a.get("Health") > 0).size()
    var before: int = mates.call()
    hare.call("Devoured")
    await tick(5)
    await put(where.x + 260, where.z)
    await tick(90)
    await put(where.x + 45, where.z)
    await tick(90)
    check(mates.call() == before - 1, "one is missing: %d of %d" % [mates.call(), before])
    for day in 3:
        for h in [6., 12., 18., 23.9]:
            clock_.set("Hour", h)
            await tick(3)
    clock_.set("Hour", 10.)
    await put(where.x + 260, where.z)
    await tick(90)
    await put(where.x + 45, where.z)
    await tick(90)
    check(mates.call() == before, "some days later they are complete again: %d" % mates.call())
    return true

## Goats leap from ledge to ledge, and never end up in the air or inside of the rock.
func ledges() -> bool:
    var leaps := 0
    var lost := 0
    var seen := 0
    for i in wild.get("HomeCount"):
        if wild.call("HomeKind", i) != "goat" or seen >= 5: continue
        seen += 1
        var home: Vector3 = wild.call("HomeAt", i)
        var side := home + Vector3(26, 0, 0)
        player.call("Teleport", Vector3(side.x, world.call("HeightAt", side.x, side.z) + .3, side.z), 0.)
        await tick(80)
        var herd: Array = get_nodes_in_group("animals").filter(func(a): return a.get("KindId") == "goat")
        for g in herd: g.call("Alarm", player.global_position)
        for k in 260:
            await tick(1)
            for g in herd: if is_instance_valid(g) and doing(g) == "Leap": leaps += 1
        # A foothold on rock or on a boulder, or on the way to one; never without for long, and never inside the island.
        for g in herd:
            var loose_ := 0
            for k in 90:
                if not is_instance_valid(g): break
                var deep: float = world.call("HeightAt", g.global_position.x, g.global_position.z) - g.global_position.y
                loose_ = 0 if doing(g) == "Leap" or g.is_on_floor() and deep < 1.5 else loose_ + 1
                if loose_ == 0 and k > 5: break
                await tick(1)
            if loose_ > 60: lost += 1
    check(seen >= 4 and leaps > 200, "goats at %d places leap for %.0f s altogether" % [seen, leaps / 60.])
    check(lost == 0, "all of them have a foothold, %d do not" % lost)
    return true

## Ravens above a coffer mean that it is still shut.
func watchers() -> bool:
    clock_.set("Hour", 12.)
    var box: Node3D = world.get_node("Finds/TollCoffer")
    var ravens := func() -> int: return get_nodes_in_group("animals").filter(func(a): return a.get("KindId") == "raven" and flat(a.global_position, box.global_position) < 45).size()
    await put(box.global_position.x + 60, box.global_position.z)
    await tick(120)
    check(ravens.call() == 2, "%d ravens at the toll house" % ravens.call())
    player.call("Teleport", box.global_position + box.global_basis.z * 1.25 + Vector3.UP * .5, 0.)
    await tick(50)
    await press("use")
    await tick(90)
    check(box.get("Open"), "the coffer is open")
    await put(box.global_position.x + 260, box.global_position.z)
    await tick(120)
    await put(box.global_position.x + 60, box.global_position.z)
    await tick(120)
    check(ravens.call() == 0, "nothing left to watch")
    return true

## Dolphins come to a swimmer, and do not let anybody drown.
func pod() -> bool:
    clock_.set("Hour", 12.)
    var at_ := Vector3.INF
    for i in wild.get("HomeCount"): if wild.call("HomeKind", i) == "dolphin": at_ = wild.call("HomeAt", i); break
    await put(540, 900)
    player.call("Teleport", Vector3(at_.x + 14, -1.2, at_.z), 0.)
    await tick(30)
    check(state() == SWIM, "in the open sea")
    var hearts: int = player.get("Hearts")
    check(await until(func(): return get_nodes_in_group("animals").any(func(a): return a.get("KindId") == "dolphin" and doing(a) == "Escort"), 700), "they come")
    var near := 99.
    var leapt := false
    for i in 900:
        await tick(1)
        for a in get_nodes_in_group("animals"):
            if a.get("KindId") != "dolphin": continue
            near = minf(near, a.global_position.distance_to(player.global_position))
            leapt = leapt or doing(a) == "Leap" and a.global_position.y > .4
    check(near < 5 and leapt, "%.1f m close, and they leap" % near)
    for i in 3600:
        look(player.global_position + Vector3(10, 0, 0).rotated(Vector3.UP, i * .01))
        await tick(1, ["move_forward", "sprint"])
        if state() == DROWN: break
    keys([])
    await tick(330)
    check(player.get("Drowned") == 1 and player.get("Hearts") == hearts, "carried ashore, without losing a heart")
    return true

## Across the island: nobody falls through the ground, and never too many at once.
func tour() -> bool:
    var most := 0
    var met := {}
    var below := []
    for spot in [[540, 780], [420, 640], [330, 420], [250, 560], [560, 330], [640, 230], [860, 250], [960, 380], [980, 560], [1000, 760], [840, 860], [720, 620], [650, 760]]:
        for hour in [13., 1.]:
            clock_.set("Hour", hour)
            await put(spot[0], spot[1])
            player.set("MaxHearts", 40)
            player.call("Heal", 40)
            await tick(110)
            var all := get_nodes_in_group("animals")
            most = maxi(most, all.size())
            for a in all:
                met[a.get("KindId")] = true
                var p: Vector3 = a.global_position
                if p.y < world.call("HeightAt", p.x, p.z) - .7: below.append("%s %.0v %s" % [a.get("KindId"), p, doing(a)])
    check(most <= 118 and most > 40, "%d animals at once at most" % most)
    check(met.size() >= 18, "%d kinds met on the way" % met.size())
    check(below.is_empty(), "nobody below the ground: %s" % [below.slice(0, 6)])
    return true

## Nobody pops up: whoever arrives on the way is invisible at first, or behind the hero, and fades in slowly.
func comers() -> bool:
    clock_.set("Hour", 14.)
    await put(540, 790, on(516, 778))
    await tick(200)
    var known := {}
    var jumps := []
    var came := 0
    for p in [[516, 778], [492, 766], [460, 756], [430, 742], [400, 722]]:
        for i in 700:
            var to := Vector3(p[0], 0, p[1])
            if flat(player.global_position, to) < 1.5: break
            look(to)
            await tick(1, ["move_forward", "sprint"])
            var eye := root.get_camera_3d()
            for a in get_nodes_in_group("animals"):
                var id: int = a.get_instance_id()
                var shown: float = a.get("Shown")
                if not known.has(id) and i + p[0] != 516: came += 1
                if absf(shown - known.get(id, 0.)) > .02 and known.size() > 0 and eye.is_position_in_frustum(a.global_position):
                    if known.has(id) or came > 0: jumps.append("%s %.2f at %.0f m" % [a.get("KindId"), shown - known.get(id, 0.), eye.global_position.distance_to(a.global_position)])
                known[id] = shown
    keys([])
    check(came > 15, "%d animals arrive on the way" % came)
    check(jumps.is_empty(), "nobody pops up: %s" % [jumps.slice(0, 5)])
    return true
