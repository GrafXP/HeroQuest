# Run with --fixed-fps 30 --script tools/test_climb.gd [-- --shots=movie/side]
# Exercise the actual west cliff with the player controller and both IK modifiers.
extends SceneTree

var player: CharacterBody3D
var skeleton: Skeleton3D
var animation: AnimationPlayer
var frame := 0
var measured := -1
var count := 0
var reversed_knees := 0
var observed := {}

func _initialize():
    run.call_deferred()

func run():
    var shots := ""
    for arg in OS.get_cmdline_user_args():
        if arg.begins_with("--shots="):
            shots = arg.trim_prefix("--shots=")
            DirAccess.make_dir_recursive_absolute(shots)
    var level = load("res://scenes/TestRoom.tscn").instantiate()
    root.add_child(level)
    current_scene = level
    level.get_node("UI").visible = false
    player = level.get_node("Player")
    skeleton = player.find_children("*", "Skeleton3D", true, false)[0]
    animation = player.find_children("*", "AnimationPlayer", true, false)[0]
    var camera := Camera3D.new()
    level.add_child(camera)
    camera.current = true
    camera.fov = 35
    skeleton.skeleton_updated.connect(check_knees)
    for f in range(316):
        frame = f
        match f:
            2: player.call("Teleport", Vector3(38.8, 0, -11.2), deg_to_rad(-109))
            16: Input.action_press("move_forward")
            126: Input.action_release("move_forward")
            159: Input.action_press("move_right")
            202:
                Input.action_release("move_right")
                Input.action_press("move_left")
            238:
                Input.action_release("move_left")
                Input.action_press("move_back")
            284: Input.action_release("move_back")
        await process_frame
        var pivot := player.global_position + Vector3.UP * .89
        var back: Vector3 = player.get_node("Visual").global_basis.z.slide(Vector3.UP).normalized()
        camera.global_position = pivot + Vector3.UP.cross(back) * 3.08 + back * 1.21 + Vector3.UP * .04
        camera.look_at(pivot)
        if shots and f in [47, 54, 63, 72, 81, 90, 100, 115, 153, 177, 189, 220, 267, 296]:
            await RenderingServer.frame_post_draw
            root.get_texture().get_image().save_png("%s/%03d_side.png" % [shots, f])
    print("Climb knee samples %d, reversed %d, clips %s" % [count, reversed_knees, observed.keys()])
    for clip in ["ClimbUp", "ClimbIdle", "ClimbLeft", "ClimbRight", "ClimbDown"]:
        if not observed.has(clip):
            push_error("Missing coverage for " + clip)
            quit(1)
            return
    quit(0 if count >= 400 and reversed_knees == 0 else 1)

func bone(name: String) -> Vector3:
    return skeleton.global_transform * skeleton.get_bone_global_pose(skeleton.find_bone(name)).origin

func check_knees():
    var clip := animation.current_animation
    if measured == frame or not clip.begins_with("Climb") or frame < 44:
        return
    observed[clip] = true
    measured = frame
    var forward := skeleton.global_basis.z.normalized()
    for side in ["Right", "Left"]:
        var hip := bone(side + "UpperLeg")
        var knee := bone(side + "LowerLeg")
        var ankle := bone(side + "Foot")
        # Signed distance from the hip-ankle line in the character's forward
        # direction. Allow 2 mm of solver noise at full extension.
        var bend := (knee - hip).slide((ankle - hip).normalized()).dot(forward)
        count += 1
        if not is_finite(bend) or bend < -.002:
            reversed_knees += 1
