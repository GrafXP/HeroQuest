# The Forge Peaks: the walled-up forge, the miners' way and its ropeway, the pass full of ice, the way to the summit, the three secrets.
#   godot --headless --path . --fixed-fps 60 --script tools/test_peaks.gd -- --only=forge,ladders
extends "res://tools/test_world.gd"

const PLACES := ["road_", "forge", "cord", "ladders", "ropeway", "pass_", "tarn", "summit", "chimney", "flues", "icicles", "gallery", "snow", "coffers"]
var peaks: Node3D

func run():
    var only := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--only="): only = Array(arg.trim_prefix("--only=").split(","))
    for name in PLACES:
        if only.is_empty() or only.has(name):
            scenario = name
            await load_world()
            check(await call(name) == true, "scenario did not reach its end")
            keys([])
            forget()
    print("Peaks %s - %d checks, %d failures" % [",".join(PackedStringArray(only)) if only else "all", checks, failures])
    if current_scene: current_scene.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit(1 if failures else 0)

func load_world():
    await super()
    peaks = world.get_node("ForgePeaks")
    var wild := world.get_node("Wildlife")
    wild.set("Active", false)
    for animal in wild.get_children(): animal.queue_free()

func plan() -> Dictionary: return JSON.parse_string(FileAccess.get_file_as_string("res://assets/world/island.json")).peaks

func spot(p: Array) -> Vector3: return Vector3(p[0], p[2], p[1])

## Walks a line of places [x, z, height] and looks how close to their height the hero stays.
func along(line: Array, what: String, off := 1.6) -> bool:
    var worst := 0.
    for p in line:
        if not await walk(Vector3(p[0], 0, p[1]), 420, .7): return check(false, "%s: stuck at %.1v on the way to %d, %d" % [what, player.global_position, p[0], p[1]])
        worst = maxf(worst, absf(player.global_position.y - p[2]))
    await tick(45)
    return check(worst < off and state() == MOVE, "%s, at most %.1f m off" % [what, worst])

## Climbs from where the hero stands towards a place above, until he stands on it. How much breath is left?
func climb_to(goal: Vector3, what: String) -> bool:
    var least := 100.
    var hung := false
    for i in 2400:
        look(goal)
        await tick(1, ["move_forward"])
        hung = hung or state() == CLIMB
        least = minf(least, player.get("Stamina"))
        if player.is_on_floor() and state() == MOVE and player.global_position.y > goal.y - .8: break
    keys([])
    await tick(30)
    return check(player.global_position.y > goal.y - .9 and hung, "%s: at %.1f of %.1f m, %d breath left" % [what, player.global_position.y, goal.y, least])

# ---- scenarios ----------------------------------------------------------------------------------------
## The road from the hut to the forecourt can be walked without a single jump.
func road_() -> bool:
    var road: Array = plan().road
    await put(road[0][0], road[0][1], spot(road[1]))
    await along(road.slice(1), "up the road")
    check(player.global_position.y > 75.5, "on the forecourt, %.1f" % player.global_position.y)
    return true

## The bricks only give way to the greatsword. Behind them: a fire, a warm door, and for now the spear.
func forge() -> bool:
    var wall: Node3D = peaks.get_node("ForgeWall")
    await put(536, 203, wall.global_position)
    await route([[536, 199.2]], "up to the wall", .4)
    await equip(SWORD)
    for i in 3:
        look(wall.global_position)
        await tick(2, ["attack"])
        await tick(45, [])
    check(not wall.get("Broken"), "the sword does nothing")
    await equip(GREAT)
    for i in 5:
        if wall.get("Broken"): break
        look(wall.global_position)
        await tick(2, ["attack"])
        await tick(90, [])
    check(wall.get("Broken"), "the greatsword breaks it")
    await tick(90)
    await route([[536, 195], [536, 191], [535.6, 186.4]], "in, whoever is fully equipped", .5)
    check(absf(player.global_position.y - 76.) < .4, "level ground, %.2f" % player.global_position.y)
    await route([[530.6, 186.2]], "around the corner", .5)
    await tick(10)
    await route([[527.8, 186]], "to the iron door", .3)
    await tick(10)
    check(player.get("OfferedPrompt") == "Look at it" and current_scene == world, "one can look at it: '%s'" % player.get("OfferedPrompt"))
    check(peaks.has_node("WayIn"), "it stands ajar")
    player.call("Teleport", Vector3(536, 100, 190), 0.)
    await tick(120)
    check(player.global_position.y > 83., "nobody falls through the rock over it, or into a hole: %.1f" % player.global_position.y)
    await load_world()
    check(peaks.get_node("ForgeWall").get("Broken"), "it stays broken")
    await put(536, 203, Vector3(536, 0, 190))
    await route([[536, 195], [535.6, 186.4]], "and one can walk in", .5)
    return true

## On a journey a grille stays shut behind the bricks until the fourth warden has let go.
func cord() -> bool:
    story = [["forge_wall"], false]
    await load_world()
    var grille: Node3D = peaks.get_node("ForgeGrille")
    check(not grille.get("IsOpen") and peaks.has_node("GrilleSight"), "the grille is down, with a cord around it")
    await put(536, 203, Vector3(536, 0, 190))
    await walk(Vector3(536, 0, 190), 200, .4)
    check(player.global_position.z > 191.8, "nobody gets past it, %.1f" % player.global_position.z)
    check(player.get("OfferedPrompt") == "Look at it", "one can look at the cord: '%s'" % player.get("OfferedPrompt"))
    story = [["forge_wall", "dungeon_4_crypt"], false]
    await load_world()
    check(peaks.get_node("ForgeGrille").get("IsOpen") and not peaks.has_node("GrilleSight"), "afterwards it is open")
    check(world.get_node_or_null("Finds/Find_spear") == null and world.get_node("Finds").has_node("EmptySpearRest"), "the spear has been taken down from its rest")
    return true

## From the camp up the south face: seven climbs, and between them ledges on which the breath comes back.
func ladders() -> bool:
    var way: Array = plan().way
    await put(621, 236, spot(way[0][-1]))
    await along(way[0], "to the foot of the wall")
    for i in range(1, way.size()):
        var ledge: Array = way[i]
        if i == 4: await climb_to(Vector3(606, 97.5, 209.2), "a hold half way")
        await climb_to(spot(ledge[0]), "climb %d" % i)
        await along(ledge, "ledge %d" % i)
        await tick(200)
        check(player.get("Stamina") > 99., "the breath comes back on ledge %d" % i)
    check(player.global_position.y > 149.5, "at the brink, %.1f" % player.global_position.y)
    return true

## The car hangs above until somebody loosens the brake. Then it carries the hero down, and up again.
func ropeway() -> bool:
    var car: Node3D = peaks.get_node("Ropeway")
    var deck: Node3D = car.get_node("Deck")
    check(car.get("Held") and car.get("Place") > .99, "it hangs at the upper end")
    await put(597.4, 186, deck.global_position)
    await route([[597, 191.6]], "onto the car", .5)
    await tick(150)
    check(not car.get("Moving") and player.is_on_floor(), "it does not move")
    await route([[597.4, 187.6]], "off again", .5)
    var brake: Node3D = peaks.get_node("RopewayBrake")
    await walk(brake.global_position + Vector3(-1.1, 0, .3), 200, .4)
    look(brake.global_position)
    await tick(5)
    check(player.get("OfferedPrompt") == "Loosen the brake", "a wheel beside the frame: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    await tick(30)
    check(not car.get("Held"), "the brake is loose")
    for way in [["down", 18.6], ["up", 150.]]:
        await walk(deck.global_position, 300, .4)
        var slips := 0
        var far := 0.
        for i in 3000:
            await tick(1)
            if car.get("Moving"):
                if not player.is_on_floor(): slips += 1
                far = maxf(far, flat(player.global_position, deck.global_position))
            elif i > 120: break
        check(absf(player.global_position.y - way[1]) < 1.2 and far < 1.3, "%s to %.1f m, never more than %.1f m off the middle, %d ticks in the air" % [way[0], player.global_position.y, far, slips])
        if way[0] == "down":
            await walk(deck.global_position + Vector3(0, 0, 4), 200, .5)
            check(player.global_position.z > 268., "off the car below")
            await tick(60)
    await walk(Vector3(597.4, 0, 187), 200, .5)
    check(player.global_position.y > 149.5, "back on the brink, %.1f" % player.global_position.y)
    await load_world()
    check(not peaks.get_node("Ropeway").get("Held"), "it stays loose")
    return true

## Nothing holds on the ice. Once the forge burns it is gone, and one climbs from step to step.
func pass_() -> bool:
    check(peaks.has_node("PassIce"), "ice from the brink down to the forge")
    # From above onto the middle of it: nothing to hold on to, all the way down.
    player.call("Teleport", Vector3(569, 112, 181), -PI / 2.)
    var held_ := 0
    var highest := 0.
    for i in 400:
        look(Vector3(585, 0, 180.6))
        await tick(1, ["move_forward"])
        if i > 60: highest = maxf(highest, player.global_position.y)
        if state() == CLIMB and player.global_position.z < 184.: held_ += 1
    keys([])
    check(held_ == 0 and highest < 108., "nobody gets a hold on it: %.1f m, now at %.1v" % [highest, player.global_position])
    story = [["dungeon_5_forge"], true]
    await load_world()
    check(not peaks.has_node("PassIce"), "the ice is gone")
    var steps: Array = plan().pass
    await put(steps[1][0], steps[1][1], spot(steps[2]))
    for i in range(2, steps.size() - 1, 2): 
        await climb_to(spot(steps[i]), "step %d" % (i / 2))
        await tick(200)
    await along([steps[-1]], "on the way to the lake")
    return true

## From the brink to the frozen lake, over the ice, and through the gap to the foot of the great chimney.
func tarn() -> bool:
    var high: Array = plan().high
    await put(high[0][2][0], high[0][2][1], spot(high[0][3]))
    await along(high[0].slice(3), "to the lake", 2.)
    await route([[613, 141], [612, 136]], "over the ice", .6)
    check(absf(player.global_position.y - 149.6) < .4, "it bears: %.2f" % player.global_position.y)
    await along(high[1], "through the gap in the north", 2.)
    await route([[634.6, 116.4]], "to the hatch", .5)
    await tick(5)
    check(player.get("OfferedPrompt") == "Look at it", "a hatch without a handle: '%s'" % player.get("OfferedPrompt"))
    for i in 400:
        look(Vector3(640, 0, 116))
        await tick(1, ["move_forward"])
    check(player.global_position.y < 146. and flat(player.global_position, Vector3(640, 0, 116)) > 3.6, "nobody climbs the chimney, %.1f" % player.global_position.y)
    return true

## Three short climbs to the ridge, along it to the lookout, and down on the other side to the shelf of the icicles.
func summit() -> bool:
    var up: Array = plan().summit
    await put(619.6, 141.8, spot(up[0][0]))
    await climb_to(spot(up[0][0]), "first")
    await along(up[0].slice(1), "first ledge")
    await climb_to(spot(up[1][0]), "second")
    await along(up[1].slice(1), "second ledge")
    await climb_to(Vector3(637.4, 196.5, 140), "third")
    await tick(120)
    await climb_to(spot(up[2][0]), "onto the ridge")
    await along(up[2].slice(1), "along the ridge", 2.)
    var ice: Array = plan().ice
    await along(ice[0], "past the lookout", 2.)
    for p in [ice[1][0], ice[1][1], [727.4, 121.4, 157.4]]:
        for i in 700:
            look(Vector3(p[0], 0, p[1]))
            await tick(1, ["move_forward"] if flat(player.global_position, Vector3(p[0], 0, p[1])) > .6 else [])
            if flat(player.global_position, Vector3(p[0], 0, p[1])) < .7 and player.is_on_floor(): break
        keys([])
        check(flat(player.global_position, Vector3(p[0], 0, p[1])) < 1.2, "down to %.1v" % player.global_position)
    await climb_to(spot(ice[1][1]), "up again")
    await route([[721.8, 129.5]], "along the lower ledge", .7)
    await climb_to(spot(ice[0][3]), "to the upper one")
    return true

## The chimney is open above. Whoever glides in finds a treasure, and a hatch that opens from the inside.
## Whoever glides into the mouth of a chimney without a door finds it closed a little below the rim, and gets out again.
func flues() -> bool:
    for mouth in [Vector3(540.6, 112, 186.4), Vector3(531.4, 118, 180.6), Vector3(547.4, 109, 180.2), Vector3(597.6, 129, 200.3)]:
        player.call("Teleport", mouth, 0.)
        await tick(100)
        var at_ := player.global_position
        check(player.is_on_floor() and mouth.y - at_.y < 8., "caught near the rim: %.1v" % at_)
        var far := 0.
        for k in 5:
            for i in 50:
                look(at_ + Vector3(cos(k * 1.3), 0, sin(k * 1.3)) * 9.)
                await tick(1, ["move_forward", "jump"] if i in range(6, 20) else ["move_forward"])
                far = maxf(far, flat(player.global_position, at_))
            if far > 2.: break
        keys([])
        check(far > 2., "and out of it again: %.1f m" % far)
    var ray := PhysicsRayQueryParameters3D.create(Vector3(551, 101.4, 180.2), Vector3(544, 101.4, 180.2), 1)
    var hit := world.get_world_3d().direct_space_state.intersect_ray(ray)
    return check(hit and absf(hit.position.x - 548.8) < .4, "the broken one stands in the way like the others: %s" % hit.get("position"))

func chimney() -> bool:
    var c := spot([plan().chimney[0], plan().chimney[2], plan().chimney[1]])
    await put(641.4, 138.4, c)
    await tick(20)
    # A jump, the glider, and circles down onto the mouth.
    look(c)
    await tick(14, ["move_forward"])
    await tick(2, ["jump", "move_forward"])
    await tick(16, ["move_forward"])
    var inside := false
    for i in 2400:
        var off := flat(player.global_position, c)
        var above := player.global_position.y - (c.y + 45.)
        # Too high and close by: fold the wings and fall. Otherwise glide on towards the middle.
        if state() == GLIDE and off < 1.6 and above < 26.: await tick(2, ["jump"])
        elif state() != GLIDE and off > 2.4 and above > 1.5 and not player.is_on_floor(): await tick(2, ["jump", "move_forward"])
        bank(c)
        await tick(1, ["move_forward"] if off > 1.2 else [])
        if player.is_on_floor() and player.global_position.y < c.y + 3.: inside = off < 3.8; break
    keys([])
    check(inside, "down through the mouth, %.1v" % player.global_position)
    check(player.is_on_floor() and absf(player.global_position.y - c.y) < .8, "on its floor, %.2f" % player.global_position.y)
    var before: float = player.get("MaxStamina")
    await walk(c + Vector3(.1, 0, 0), 240, .4)
    await walk(c + Vector3(1.2, 0, .9), 240, .9)
    look(c + Vector3(1.3, 0, 0))
    await tick(30)
    await press("use")
    await tick(400)
    check(peaks.get_node_or_null("ChimneyTreasure") == null or player.get("MaxStamina") > before, "a deep breath")
    await walk(c + Vector3(-2.9, 0, 0), 400, .5)
    await tick(5)
    check(player.get("OfferedPrompt") == "Push it open", "the hatch has a handle here: '%s'" % player.get("OfferedPrompt"))
    await press("use")
    await tick(120)
    await walk(c + Vector3(-6, 0, .2), 400, .6)
    check(flat(player.global_position, c) > 5.2, "and out")
    await load_world()
    check(peaks.get_node("ChimneyHatch").get("Open"), "it stays open")
    return true

func icicles() -> bool:
    var row: Node3D = peaks.get_node("IcicleRow")
    var first: Vector3 = row.get_node("Icicle1").global_position
    # Its bell is round: nobody hovers beside its top.
    var hollow: Vector3 = row.get("Hollow")
    for a in 8:
        var over := hollow + Vector3(cos(a * TAU / 8), 0, sin(a * TAU / 8)) * 1.75
        var hit := world.get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(over + Vector3.UP * 6., over + Vector3.DOWN * 3., 1))
        check(hit and hit.position.y < hollow.y + 1.8, "the bell of ice at %d degrees: %.2f" % [a * 45, hit.position.y - hollow.y])
    await put(727.4, 121.2, first)
    await shoot(first)
    check(not row.get("Broken") and row.get("Struck") == 0, "an arrow only makes it ring")
    await hurl(AXE, first)
    check(not row.get("Broken") and row.get("Struck") == 0, "the axe stops at the first")
    await put(729, 118.4, first)
    await hurl(SPEAR, first)
    check(not row.get("Broken"), "a slanting throw does not reach them all: %d" % row.get("Struck"))
    await put(727.4, 121.2, first)
    await hurl(SPEAR, first)
    check(row.get("Broken") and row.get("Struck") == 3, "one straight throw goes through all three: %d" % row.get("Struck"))
    await tick(200)
    var gift: Node3D = row.get_node_or_null("IceTreasure")
    check(gift != null and row.get_node_or_null("Bell") == null, "the bell of ice is gone")
    var p: Array = plan().icicles
    await route([[p[1][0] + 1.4, p[1][1]], [p[3][0] + 1.2, p[3][1]], [p[4][0] + .5, p[4][1] + 1.]], "along the shelf", .8)
    check(player.global_position.y > 154., "on firm ground, %.1f" % player.global_position.y)
    await load_world()
    check(peaks.get_node("IcicleRow").get("Broken"), "it stays that way")
    return true

func gallery() -> bool:
    var road: Array = plan().gallery_road
    await put(road[0][0], road[0][1], spot(road[1]))
    await along(road.slice(1), "up to the gallery")
    var wall: Node3D = peaks.get_node("GalleryWall")
    await route([[392, 209.4]], "into the mouth", .5)
    await equip(GREAT)
    for i in 5:
        if wall.get("Broken"): break
        look(wall.global_position)
        await tick(2, ["attack"])
        await tick(90, [])
    check(wall.get("Broken"), "the wall falls")
    await tick(90)
    await route([[392, 204], [392, 199], [392, 195.4]], "in", .6)
    check(absf(player.global_position.y - 64.) < .4 and peaks.get_node_or_null("GalleryTreasure") != null, "a treasure at the end, %.1f" % player.global_position.y)
    player.call("Teleport", Vector3(392, 92, 200), 0.)
    await tick(120)
    check(player.global_position.y > 67., "the rock above it holds: %.1f" % player.global_position.y)
    return true

## It snows up here and nowhere else.
func snow() -> bool:
    var flakes: Node = peaks.get_node("Snowfall")
    await put(612, 262, Vector3(612, 0, 200))
    await tick(60)
    check(flakes.get("Falls") < .02, "not at the hut: %.2f" % flakes.get("Falls"))
    await put(612, 146, Vector3(612, 0, 120))
    await tick(60)
    check(flakes.get("Falls") > .9, "but at the lake: %.2f" % flakes.get("Falls"))
    player.call("Teleport", Vector3(536, 76.2, 188), 0.)
    await tick(90)
    check(flakes.get("Falls") < .02, "and not in the tunnel: %.2f" % flakes.get("Falls"))
    return true

func coffers() -> bool:
    for name in ["TerraceCoffer", "SummitCoffer"]:
        var chest: Node3D = world.get_node("Finds/" + name)
        var ground: float = world.call("HeightAt", chest.global_position.x, chest.global_position.z)
        check(absf(chest.global_position.y - ground) < .1 and chest.global_basis.y.y > .93, "%s stands on level ground: %.2f" % [name, chest.global_basis.y.y])
    return true
