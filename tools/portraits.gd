# Paints the small pictures of the enemies for the menu of the arena: assets/ui/foes/<id>.png, 144 x 144 with nothing
# behind them. Opens a window for some seconds.
#   godot --path . --resolution 900x900 --script tools/portraits.gd -- [gnarling weft ...]
# Pass --roster to refresh the island portraits and art/previews/foes.png together.
# Afterwards run the project once with --import.
extends SceneTree

const OLD := {"gnarl": "res://scenes/Gnarl.tscn", "umber": "res://scenes/Umber.tscn", "clinker": "res://scenes/Clinker.tscn", "whistler": "res://scenes/Whistler.tscn"}
const POSE := {"shrike": "Hover"}
const SIDE := 144
const TILE := 360
const COLS := 7
const CAPTION := 40

func _initialize(): run.call_deferred()

func run():
    root.unfocusable = true
    root.transparent_bg = true
    var stage := Node3D.new()
    stage.physics_interpolation_mode = Node.PHYSICS_INTERPOLATION_MODE_OFF
    root.add_child(stage)
    current_scene = stage
    var env := WorldEnvironment.new()
    env.environment = Environment.new()
    env.environment.background_mode = Environment.BG_CLEAR_COLOR
    env.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    env.environment.ambient_light_color = Color("b4c6dc")
    env.environment.ambient_light_energy = .7
    env.environment.tonemap_mode = Environment.TONE_MAPPER_FILMIC
    stage.add_child(env)
    var sun := DirectionalLight3D.new()
    sun.rotation_degrees = Vector3(-38, 30, 0)
    sun.light_color = Color(1, .94, .84)
    sun.light_energy = 1.25
    stage.add_child(sun)
    var eye := Camera3D.new()
    eye.fov = 30
    eye.far = 900
    stage.add_child(eye)
    eye.make_current()
    var post: Node3D = load("res://scripts/Foes/Proving.cs").new()
    post.position = Vector3(0, -400, 0)
    stage.add_child(post)
    var wanted := OS.get_cmdline_user_args()
    var roster := wanted.has("--roster")
    var ids := OLD.keys()
    var titles: Array[String] = []
    for i in post.get("Count"):
        ids.append(post.call("IdOf", i))
        if roster: titles.append(post.call("TitleOf", i))
    var sheet: Image
    var tile: Image
    if roster:
        sheet = Image.create_empty(TILE * COLS, (TILE + CAPTION) * ceili(float(titles.size()) / COLS), false, Image.FORMAT_RGBA8)
        sheet.fill(Color("292637"))
        tile = Image.create_empty(TILE - 4, TILE - 4, false, Image.FORMAT_RGBA8)
        for y in tile.get_height():
            tile.fill_rect(Rect2i(0, y, tile.get_width(), 1), Color("eae5c9").lerp(Color("adbca8"), float(y) / TILE))
    var count := 0
    DirAccess.make_dir_recursive_absolute("res://assets/ui/foes")
    for id in ids:
        if roster:
            if OLD.has(id): continue
        elif not wanted.is_empty() and not wanted.has(id): continue
        var model: Node3D
        if OLD.has(id):
            model = load(OLD[id]).instantiate()
            stage.add_child(model)
            model.process_mode = Node.PROCESS_MODE_DISABLED
            model.rotation.y = PI
            model.position = Vector3.ZERO
        else:
            model = load("res://assets/characters/foes/%s.glb" % id).instantiate()
            stage.add_child(model)
            var paint := ShaderMaterial.new()
            paint.shader = load("res://shaders/wildlife.gdshader")
            for mesh in model.find_children("*", "MeshInstance3D", true, false):
                mesh.material_override = paint
                mesh.set_instance_shader_parameter("coat", Vector4(1, 1, 1, 0))
        var anim: AnimationPlayer = model.find_children("*", "AnimationPlayer", true, false)[0]
        anim.process_mode = Node.PROCESS_MODE_ALWAYS
        anim.play(POSE.get(id, "Idle"))
        anim.seek(.47 if id == "shrike" else .5, true)
        anim.pause()
        # Closer and closer, until it fills the picture.
        var look := Vector3(0, 2, 0)
        var far := 60.
        for step in 8:
            var way := Vector3(.54, .33, .95).normalized()
            eye.look_at_from_position(look + way * far, look)
            # Some arrive in a cloud of dust.
            for cloud in root.find_children("*", "", true, false): if cloud is CPUParticles3D or cloud is GPUParticles3D: cloud.visible = false
            await RenderingServer.frame_post_draw
            var picture := root.get_texture().get_image()
            var used := picture.get_used_rect()
            if used.size.x < 2: break
            if step == 7:
                var side: int = mini(int(maxi(used.size.x, used.size.y) * 1.06), picture.get_width())
                var middle := used.position + used.size / 2
                var from := Vector2i(clampi(middle.x - side / 2, 0, picture.get_width() - side), clampi(middle.y - side / 2, 0, picture.get_height() - side))
                var part := picture.get_region(Rect2i(from, Vector2i(side, side)))
                if roster:
                    var origin := tile_origin(count)
                    sheet.blit_rect(tile, Rect2i(Vector2i.ZERO, tile.get_size()), origin + Vector2i(2, 2))
                    var portrait := part.duplicate() as Image
                    portrait.resize(TILE - 20, TILE - 20, Image.INTERPOLATE_LANCZOS)
                    portrait.convert(Image.FORMAT_RGBA8)
                    sheet.blend_rect(portrait, Rect2i(Vector2i.ZERO, portrait.get_size()), origin + Vector2i(10, 10))
                part.resize(SIDE, SIDE, Image.INTERPOLATE_LANCZOS)
                if part.save_png("res://assets/ui/foes/%s.png" % id) != OK:
                    push_error("Could not save portrait for %s" % id)
                    quit(1)
                    return
                count += 1
                break
            var aim := Vector2(used.position) + Vector2(used.size) * .5
            look = eye.project_position(aim, far)
            far = maxf(.65, far * clampf(maxf(used.size.x, used.size.y) / (picture.get_width() * .81), .08, 1.4))
        model.free()
    if roster:
        if count != titles.size():
            push_error("Missing portraits")
            quit(1)
            return
        var labels := SubViewport.new()
        labels.size = sheet.get_size()
        labels.transparent_bg = true
        labels.disable_3d = true
        labels.render_target_update_mode = SubViewport.UPDATE_ONCE
        root.add_child(labels)
        var font := SystemFont.new()
        font.font_names = PackedStringArray(["Georgia", "DejaVu Serif", "serif"])
        for i in count:
            var label := Label.new()
            label.text = titles[i]
            label.position = tile_origin(i) + Vector2i(0, TILE)
            label.size = Vector2(TILE, CAPTION)
            label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
            label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
            label.add_theme_font_override("font", font)
            label.add_theme_font_size_override("font_size", 22)
            label.add_theme_color_override("font_color", Color("f7d8a1"))
            labels.add_child(label)
        await RenderingServer.frame_post_draw
        var captions := labels.get_texture().get_image()
        captions.convert(Image.FORMAT_RGBA8)
        sheet.blend_rect(captions, Rect2i(Vector2i.ZERO, sheet.get_size()), Vector2i.ZERO)
        labels.free()
        if sheet.save_png("res://art/previews/foes.png") != OK:
            push_error("Could not save roster")
            quit(1)
            return
    print("%d pictures" % count)
    stage.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit()

func tile_origin(index: int) -> Vector2i:
    return Vector2i((index % COLS) * TILE, floori(float(index) / COLS) * (TILE + CAPTION))
