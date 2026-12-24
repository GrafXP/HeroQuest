# Takes pictures of the island and measures the frame time at each place. Opens a window:
#   godot --path . --resolution 1600x900 --disable-vsync --script tools/look_world.gd -- --to=<folder> start fire 474,730,3,180,-5
# A place is a name from PLACES or x,z,metres above the ground,yaw (0 = north, 90 = west),pitch. With a
# sixth number the third one is the height above the sea. Put an hour in front to see it at another time: 22.5@start
extends SceneTree

const PLACES := {
    "sealdoor": [574.6, 474.4, -59.6, 22, -4, 1], "sealshaft": [578, 484.6, -56.4, 41, -20, 1], "vestibule": [570.6, 465.6, -60.4, -160, -4, 1], "vestibulein": [572, 469.6, -60.6, 0, -4, 1],
    "start": [540, 795, 2.25, 0, -7], "startwest": [544, 791, 2.2, 70, -6], "fire": [506, 811, 2.2, 175, -5], "barrow": [474, 725, 2, 0, 4], "chamber": [474, 709.2, 1.7, 0, -8],
    "mural": [474, 707, 1.55, 0, -4], "westroad": [515, 780, 1.85, 63, -5], "circle": [329, 391, 4, 0, -12],
    "ferry": [749, 628, 2.6, 61, -3], "landing": [756, 592, 4.7, 135, -10], "salt": [972, 721, 2.7, -115, 0], "arch": [1054, 459, 4, -72, -16],
    "tower": [958, 414, 12, 43, 12], "farm": [724, 386, 2.6, 8, 1], "beacon": [790, 217, 10, 10, 11],
    "chimes": [672, 786, 2.37, 11, 19], "pier": [745, 616, 2, -12, -5],
    "saltworks": [930, 818, 4, 14, -9], "miner": [607, 273, 2.5, -34, 1], "heath": [235, 392, 2, -90, 1],
    "oak": [668, 806, 3.5, 0, 14], "wreck": [584, 846, 3.4, -124, -2], "beach": [640, 822, 3, 160, -6], "den": [452, 674, 2.6, 25, -4], "sink": [515, 524, 3, -50, -8], "warden": [599, 522, 38, -125, 6, 1], "seals": [572, 411.6, 37.2, 180, 4, 1], "ledge": [517, 480, 27, -20, -14, 1], "veil": [525.7, 446.1, 12.6, 55, 0, 1], "seal": [556, 462, -43, -140, 4, 1], "house": [632, 455, 4, 20, -6], "peaks": [560, 330, 5, 0, 6],
    "gatehouse": [251.6, 636.2, 57.4, 97, -12, 1], "gap": [246.6, 634.4, 57, 82, -14, 1], "shafthead": [257, 629, 58, 48, -8, 1], "winds": [276, 652, 66, 60, -10, 1], "cliffs": [420, 720, 3, 80, 5], "lake": [750, 640, 4, -60, -8], "millshore": [733, 584, 2.6, -90, -2], "mill": [846, 584, 3.2, -118, 4], "millside": [866, 632, 13.6, 10, 2, 1], "millair": [768, 640, 46, -62, -24, 1], "dam": [870.5, 706, 11.5, -20, 0, 1], "dambow": [872, 660, 15.5, 200, -4, 1], "hall": [864.6, 596, 9.7, -90, -4, 1], "miller": [871.8, 599.2, 15.2, 50, -12, 1], "yard": [893, 606, 2.4, 60, -6], "chapel": [805, 594.5, 13.4, 142, 2, 1], "altar": [794, 612.5, 9.6, 180, -8, 1], "elder": [968, 296, 5, -30, 16], "eldertop": [988, 246.6, 58.7, 70, -10, 1], "crypt": [988, 277, 2.2, 0, 8], "cryptdoor": [990.5, 268, 2, 14, 4], "roundroom": [988.4, 254.2, 37.2, 74, -46, 1], "deep": [990.4, 252.6, 32.3, 140, 0, 1], "nave": [956, 294, 2, -62, 4], "canopy": [962, 258, 54.3, 125, -6, 1], "nestview": [930.6, 278.6, 49.2, -160, -6, 1], "yard5": [881, 341, 2.6, 25, -2], "slide": [846, 339, 4, -40, 10], "giant": [1001, 281.5, 3.4, -148, 6], "giantin": [1004.4, 296.2, 33.4, -71, 24, 1], "knots": [1039.8, 296.8, 1.9, -125, -3], "fist": [1070, 309, 3, 130, -4], "hunters": [1070, 191, 3, 28, -3], "overwood": [905, 390, 40, -35, -6], "lane": [752, 587, 10.2, -98, -2, 1], "vault": [748, 340, 2.4, -98, 2], "bellview": [777, 334, 2, -50, 8], "stack": [848, 797, 23.2, -114, -7, 1], "ferryride": [775, 588.2, 14.4, -84, -10, 1], "gorge": [850, 775, 4, -50, -8], "wood": [903, 337, 2, -34, 0], "moor": [330, 420, 3, 40, -2], "air": [540, 960, 170, 0, -22], "top": [690, 128, 4, 180, -14],
    "bog": [256, 389, 3.4, -28, -9], "bogeast": [306, 352, 17, 78, -14], "bogwalk": [262, 380.4, 13.3, -20, -10, 1], "hut": [276, 356.4, 14.4, -14, -4, 1], "hutin": [280.4, 347.4, 13.9, 24, -8, 1], "peat": [294.4, 347, 14.2, -84, 10, 1], "peattop": [317, 338, 24, 100, -20, 1],
    "cellar": [286.4, 294.4, 21.7, -70, 4, 1], "cellarin": [296.2, 292.6, 21.4, -84, -5, 1], "row": [258.4, 273.6, 28.9, 84, 3, 1], "rowside": [247, 281, 28.8, 14, 2, 1], "stair": [272, 247, 19.8, 160, 14, 1], "bentpine": [207, 346, 35.4, 132, 0, 1], "moorair": [236, 402, 46, -38, -28, 1],
    "jaws": [994, 738.6, 11.5, -122, -6, 1], "lagoon": [1006, 752, 6.4, -98, -8, 1], "post": [1007, 744.6, 4.6, 142, -6, 1], "pierend": [1008, 768, 5, -80, -10, 1], "whale": [1035, 772, 1.6, -52, 6, 1], "whalein": [1052, 766, -.4, 100, 8, 1], "seawall": [1077, 733, 4.6, -52, -10, 1], "seawallout": [1096, 722, 3, 104, -2, 1],
    "spit": [1086, 744, 6.6, -170, -8, 1], "bow": [1086, 768, 6.6, -48, 6, 1], "bowtop": [1093, 760.6, 11.4, 90, -14, 1], "pans": [944, 812, 14, 62, -8, 1], "pump": [914, 786, 13.5, -150, 8, 1], "shed": [920, 812, 13, 60, -4, 1], "leap": [1113, 527, 41, -80, -6, 1], "whiterock": [1172, 527, 13, -40, -10, 1], "pilot": [1156, 604, 11, -30, -10, 1], "saltair": [1000, 700, 60, -140, -36, 1], "beachsouth": [1022, 800, 4, 20, -4],
    "forgepass": [585, 262, 3, 38, 20], "forge": [546, 205, 2, 50, 9], "forgefar": [541, 330, 42, 1, 13, 1], "forgewall": [536.4, 201.6, 1.7, 3, 2], "forgein": [536.3, 195.6, 77.7, 2, -1, 1], "forgedoor": [533.4, 187.2, 77.7, 78, -3, 1], "forgeroad": [571, 243, 3, 30, 14], "highpass": [550, 203, 79, -44, 24, 1],
    "face": [612, 250, 3, -12, 34], "shelter": [615.6, 214.6, 66, -66, -3, 1], "ledge2": [607, 226, 42, -75, 8, 1], "terrace": [605.6, 207, 108.2, 58, 8, 1], "seat": [601.4, 203.4, 108.2, 180, -9, 1], "brink": [606, 181, 153.4, 128, 6, 1], "ropeway": [606, 276, 3, 32, 30],
    "frozenlake": [619.6, 150.4, 153, 32, -8, 1], "northgap": [611.6, 128, 157, -68, 6, 1], "chimney": [641.4, 137.4, 209.2, 4, -30, 1], "chimneyin": [637.6, 116.6, 144.8, -84, 6, 1], "ridge": [654, 136, 213.6, -78, -4, 1],
    "icicles": [728.4, 124.6, 159.4, 12, 0, 1], "eastfall": [694, 246, 5, -6, 18], "westfall": [434, 224, 4, 14, 18], "gallery": [394, 222.6, 66.2, 10, 3, 1], "galleryin": [392.4, 205.6, 65.8, 4, -2, 1], "galleryroad": [378, 264, 3, -16, 14],
}

func _initialize(): run.call_deferred()

func run():
    root.unfocusable = true         # it must not take the keys away from anybody
    root.position = DisplayServer.screen_get_position(DisplayServer.get_primary_screen()) + (DisplayServer.screen_get_size(DisplayServer.get_primary_screen()) - root.size) / 2
    var folder := ""
    var places := []
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--to="): folder = arg.substr(5)
        elif not arg.begins_with("--"): places.append(arg)
    if places.is_empty(): places = PLACES.keys()
    var clock := Time.get_ticks_msec()
    var world = load("res://scenes/World.tscn").instantiate()
    # --done=dungeon_1_monastery,chain_1: what has happened already.
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--done="): world.call("Prepare", PackedStringArray(arg.substr(7).split(",")), true)
    root.add_child(world)
    current_scene = world
    var clock_: Node = world.get_node("DayNight")
    clock_.set("Running", false)
    if not Array(OS.get_cmdline_user_args()).any(func(a): return a.begins_with("--hour=")): clock_.set("Hour", 15.76)
    print("world ready after %d ms, land built in %.0f ms" % [Time.get_ticks_msec() - clock, world.get("BuildTime")])
    # --low: after the dam has been opened.
    if "--low" in OS.get_cmdline_user_args(): world.call("Ebb", true)
    var hero: Node3D = get_first_node_in_group("player")
    # Settle onto the pavement and enter the idle pose before freezing the simulation.
    for i in 24: await physics_frame
    hero.process_mode = Node.PROCESS_MODE_DISABLED
    for layer in world.find_children("*", "CanvasLayer", true, false): layer.visible = false
    var eye := Camera3D.new()
    eye.fov = 62
    eye.near = .08
    eye.far = 2400
    root.add_child(eye)
    var space := hero.get_world_3d().direct_space_state
    await physics_frame
    for entry in places:
        var place: String = entry
        if "@" in entry:
            clock_.set("Hour", float(entry.split("@")[0]))
            place = entry.split("@")[1]
        var p: Array = PLACES[place] if PLACES.has(place) else Array(place.split(",")).map(func(v): return float(v))
        var hit := space.intersect_ray(PhysicsRayQueryParameters3D.create(Vector3(p[0], 400, p[1]), Vector3(p[0], -90, p[1]), 1))
        var ground: float = max(hit.position.y if hit else 0., world.call("WaterAt", p[0], p[1]))
        if place in ["chamber", "mural"]: ground = world.call("HeightAt", 474., 706.)
        world.get_node("HomeMeadows/BarrowTreasure").visible = place != "mural"
        if p.size() > 5: ground = 0.     # a sixth number: the third is the height above the sea
        eye.position = Vector3(p[0], ground + p[2], p[1])
        eye.rotation = Vector3(deg_to_rad(p[4]), deg_to_rad(p[3]), 0)
        eye.make_current()
        for i in 40: await process_frame
        var from := Time.get_ticks_usec()
        for i in 60: await process_frame
        var ms := (Time.get_ticks_usec() - from) / 60000.
        print("%-10s %5.2f ms, %4d fps, %5.2f M triangles, %4d draw calls" % [str(entry).left(10), ms, 1000. / ms, RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_PRIMITIVES_IN_FRAME) / 1e6,
            RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME)])
        if folder != "":
            root.get_texture().get_image().save_jpg("%s/%s.jpg" % [folder, str(entry).replace(",", "_").replace("@", "h_")], .88)
    quit()
