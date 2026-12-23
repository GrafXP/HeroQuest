# Paints the small pictures of the enemies for the menu of the arena: assets/ui/foes/<id>.png, 144 x 144 with nothing
# behind them. Opens a window for some seconds.
#   godot --path . --resolution 900x900 --script tools/portraits.gd -- [gnarling weft ...]
# Afterwards run the project once with --import.
extends SceneTree

const OLD := {"gnarl": "res://scenes/Gnarl.tscn", "umber": "res://scenes/Umber.tscn", "clinker": "res://scenes/Clinker.tscn", "whistler": "res://scenes/Whistler.tscn"}
const POSE := {"shrike": "Hover"}
const SIDE := 144

func _initialize(): run.call_deferred()

func run():
    root.unfocusable = true
    root.transparent_bg = true
    var stage := Node3D.new()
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
    var ids := OLD.keys()
    for i in post.get("Count"): ids.append(post.call("IdOf", i))
    DirAccess.make_dir_recursive_absolute("res://assets/ui/foes")
    for id in ids:
        if not wanted.is_empty() and not wanted.has(id): continue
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
        anim.seek(.5, true)
        # Closer and closer, until it fills the picture.
        var look := Vector3(0, 2, 0)
        var far := 60.
        for step in 8:
            var way := Vector3(.6, .24, .95).normalized()
            eye.look_at_from_position(look + way * far, look)
            # Some arrive in a cloud of dust.
            for cloud in root.find_children("*", "", true, false): if cloud is CPUParticles3D or cloud is GPUParticles3D: cloud.visible = false
            for i in 3: await process_frame
            var picture := root.get_texture().get_image()
            var used := picture.get_used_rect()
            if used.size.x < 2: break
            if step == 7:
                var side: int = mini(int(maxi(used.size.x, used.size.y) * 1.06), picture.get_width())
                var middle := used.position + used.size / 2
                var from := Vector2i(clampi(middle.x - side / 2, 0, picture.get_width() - side), clampi(middle.y - side / 2, 0, picture.get_height() - side))
                var part := picture.get_region(Rect2i(from, Vector2i(side, side)))
                part.resize(SIDE, SIDE, Image.INTERPOLATE_LANCZOS)
                part.save_png("res://assets/ui/foes/%s.png" % id)
                break
            var aim := Vector2(used.position) + Vector2(used.size) * .5
            look = eye.project_position(aim, far)
            far *= clampf(maxf(used.size.x, used.size.y) / (picture.get_width() * .8), .08, 1.4)
        model.free()
    print("%d pictures" % DirAccess.get_files_at("res://assets/ui/foes").size())
    stage.free()
    if root.has_node("Audio"): root.get_node("Audio").free()
    OS.delay_msec(75)
    await process_frame
    quit()
