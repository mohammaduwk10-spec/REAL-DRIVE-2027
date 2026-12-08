extends Node3D

const TRACK_RADIUS_X := 115.0
const TRACK_RADIUS_Z := 190.0
const TRACK_WIDTH := 19.0
const SEGMENTS := 96
const LAPS_TO_WIN := 3

var player: CharacterBody3D
var rivals: Array[CharacterBody3D] = []
var camera_3d: Camera3D
var hud_label: Label
var message_label: Label
var race_time := 0.0
var race_started := false
var race_finished := false
var player_lap := 1
var last_player_angle := 0.0
var controls := {"left": false, "right": false, "gas": false, "brake": false, "nitro": false}
var nitro_amount := 100.0
var player_speed := 0.0

func _ready() -> void:
	_build_environment()
	_build_track()
	_build_player()
	_build_rivals()
	_build_camera()
	_build_ui()
	last_player_angle = _track_angle(player.global_position)
	message_label.text = "REAL-DRIVE  |  اضغط تسارع لبدء السباق"

func _process(delta: float) -> void:
	if race_started and not race_finished:
		race_time += delta
	_update_camera(delta)
	_update_hud()

func _physics_process(delta: float) -> void:
	if player == null or race_finished:
		return
	if controls.gas or controls.brake or absf(player_speed) > 0.5:
		race_started = true
		message_label.text = ""
	_drive_player(delta)
	_drive_rivals(delta)
	_check_lap()

func _build_environment() -> void:
	var world := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = Color(0.42, 0.58, 0.72)
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.72, 0.78, 0.86)
	env.ambient_light_energy = 0.8
	world.environment = env
	add_child(world)
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-48, -25, 0)
	sun.light_energy = 1.2
	add_child(sun)
	var ground := MeshInstance3D.new()
	var plane := PlaneMesh.new()
	plane.size = Vector2(900, 900)
	ground.mesh = plane
	ground.position.y = -0.3
	ground.material_override = _material(Color(0.12, 0.25, 0.15), 0.0)
	add_child(ground)

func _build_track() -> void:
	for i in range(SEGMENTS):
		var a := TAU * float(i) / SEGMENTS
		var b := TAU * float(i + 1) / SEGMENTS
		var p1 := _track_point(a)
		var p2 := _track_point(b)
		var midpoint := (p1 + p2) * 0.5
		var length := p1.distance_to(p2) + 2.0
		_add_box("Road_%03d" % i, Vector3(TRACK_WIDTH, 0.35, length), midpoint, p1.direction_to(p2), Color(0.075, 0.085, 0.10))
		var edge_offset := TRACK_WIDTH * 0.5 + 0.45
		var side := Vector3(p2.z - p1.z, 0, -(p2.x - p1.x)).normalized()
		_add_box("EdgeL_%03d" % i, Vector3(0.65, 0.16, length), midpoint + side * edge_offset + Vector3.UP * 0.22, p1.direction_to(p2), Color(0.85, 0.08, 0.06))
		_add_box("EdgeR_%03d" % i, Vector3(0.65, 0.16, length), midpoint - side * edge_offset + Vector3.UP * 0.22, p1.direction_to(p2), Color(0.92, 0.92, 0.92))
		if i % 4 == 0:
			_add_box("Lane_%03d" % i, Vector3(0.22, 0.035, 4.0), midpoint + Vector3.UP * 0.20, p1.direction_to(p2), Color(0.92, 0.88, 0.62))

func _build_player() -> void:
	player = _make_car("PLAYER", Color(0.025, 0.22, 0.92))
	var start := _track_point(0.0) + Vector3(0, 0.65, 0)
	player.position = start
	player.rotation.y = PI
	add_child(player)

func _build_rivals() -> void:
	var colors := [Color(0.82, 0.06, 0.04), Color(0.68, 0.72, 0.78)]
	for i in range(2):
		var rival := _make_car("RIVAL_%d" % (i + 1), colors[i])
		var angle := -0.08 - float(i) * 0.14
		rival.position = _track_point(angle) + Vector3(0, 0.65, 0)
		rival.rotation.y = PI * 0.5
		rival.set_meta("track_angle", angle)
		rival.set_meta("ai_speed", 48.0 - float(i) * 3.0)
		add_child(rival)
		rivals.append(rival)

func _make_car(car_name: String, color: Color) -> CharacterBody3D:
	var body := CharacterBody3D.new()
	body.name = car_name
	var chassis := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = Vector3(2.2, 0.72, 4.3)
	chassis.mesh = box
	chassis.position.y = 0.2
	chassis.material_override = _material(color, 0.35)
	body.add_child(chassis)
	var cabin := MeshInstance3D.new()
	var cabin_mesh := BoxMesh.new()
	cabin_mesh.size = Vector3(1.65, 0.68, 1.85)
	cabin.mesh = cabin_mesh
	cabin.position = Vector3(0, 0.82, -0.15)
	cabin.material_override = _material(Color(0.045, 0.09, 0.14), 0.2)
	body.add_child(cabin)
	for x in [-1.12, 1.12]:
		for z in [-1.35, 1.35]:
			var wheel := MeshInstance3D.new()
			var wheel_mesh := CylinderMesh.new()
			wheel_mesh.top_radius = 0.42
			wheel_mesh.bottom_radius = 0.42
			wheel_mesh.height = 0.28
			wheel.mesh = wheel_mesh
			wheel.rotation_degrees.z = 90
			wheel.position = Vector3(x, -0.05, z)
			wheel.material_override = _material(Color(0.025, 0.025, 0.03), 0.0)
			body.add_child(wheel)
	var collision := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = Vector3(2.2, 1.4, 4.3)
	collision.shape = shape
	collision.position.y = 0.2
	body.add_child(collision)
	return body

func _build_camera() -> void:
	camera_3d = Camera3D.new()
	camera_3d.current = true
	camera_3d.fov = 72
	add_child(camera_3d)
	camera_3d.global_position = player.global_position + Vector3(0, 7, 13)
	camera_3d.look_at(player.global_position, Vector3.UP)

func _update_camera(delta: float) -> void:
	var desired := player.global_position + player.global_transform.basis.z * 11.0 + Vector3.UP * 6.0
	camera_3d.global_position = camera_3d.global_position.lerp(desired, 1.0 - exp(-4.5 * delta))
	camera_3d.look_at(player.global_position + Vector3.UP * 1.1, Vector3.UP)

func _drive_player(delta: float) -> void:
	var steer := (1.0 if controls.right else 0.0) - (1.0 if controls.left else 0.0)
	var acceleration := 0.0
	if controls.gas:
		acceleration += 34.0
	if controls.brake:
		acceleration -= 48.0
	player_speed = clampf(player_speed + acceleration * delta, -16.0, 68.0)
	if not controls.gas and not controls.brake:
		player_speed = move_toward(player_speed, 0.0, 5.5 * delta)
	var boost := controls.nitro and nitro_amount > 0.0 and player_speed > 8.0
	if boost:
		player_speed = minf(player_speed + 26.0 * delta, 82.0)
		nitro_amount = maxf(0.0, nitro_amount - 28.0 * delta)
	else:
		nitro_amount = minf(100.0, nitro_amount + 8.0 * delta)
	var steer_factor := clampf(absf(player_speed) / 18.0, 0.15, 1.0)
	player.rotate_y(-steer * 1.65 * steer_factor * delta)
	var forward := -player.global_transform.basis.z
	player.velocity.x = forward.x * player_speed
	player.velocity.z = forward.z * player_speed
	player.velocity.y = -0.2
	player.move_and_slide()

func _drive_rivals(delta: float) -> void:
	for rival in rivals:
		var angle: float = rival.get_meta("track_angle")
		angle += float(rival.get_meta("ai_speed")) / TRACK_RADIUS_Z * delta
		rival.set_meta("track_angle", angle)
		var target := _track_point(angle)
		target.y = 0.65
		rival.global_position = rival.global_position.lerp(target, minf(1.0, delta * 2.2))
		var next_point := _track_point(angle + 0.02)
		rival.look_at(Vector3(next_point.x, rival.global_position.y, next_point.z), Vector3.UP)

func _check_lap() -> void:
	var angle := _track_angle(player.global_position)
	if last_player_angle > 5.2 and angle < 1.0 and race_started:
		player_lap += 1
		if player_lap > LAPS_TO_WIN:
			race_finished = true
			message_label.text = "فزت بالسباق!  الزمن: %s" % _format_time(race_time)
	last_player_angle = angle

func _build_ui() -> void:
	var layer := CanvasLayer.new()
	add_child(layer)
	hud_label = Label.new()
	hud_label.position = Vector2(24, 18)
	hud_label.add_theme_font_size_override("font_size", 27)
	hud_label.add_theme_color_override("font_color", Color.WHITE)
	layer.add_child(hud_label)
	message_label = Label.new()
	message_label.anchor_left = 0.5
	message_label.anchor_right = 0.5
	message_label.offset_left = -350
	message_label.offset_right = 350
	message_label.position.y = 80
	message_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	message_label.add_theme_font_size_override("font_size", 25)
	message_label.add_theme_color_override("font_color", Color.WHITE)
	layer.add_child(message_label)
	_add_touch_button(layer, "◀", Vector2(30, -150), "left", Vector2(95, 95))
	_add_touch_button(layer, "▶", Vector2(140, -150), "right", Vector2(95, 95))
	_add_touch_button(layer, "فرامل", Vector2(-245, -145), "brake", Vector2(105, 90))
	_add_touch_button(layer, "تسارع", Vector2(-125, -165), "gas", Vector2(115, 110))
	_add_touch_button(layer, "نيترو", Vector2(-125, -55), "nitro", Vector2(115, 70))

func _add_touch_button(layer: CanvasLayer, caption: String, offset: Vector2, action: String, size: Vector2) -> void:
	var button := Button.new()
	button.text = caption
	button.anchor_left = 1.0 if offset.x < 0 else 0.0
	button.anchor_right = button.anchor_left
	button.anchor_top = 1.0
	button.anchor_bottom = 1.0
	button.offset_left = offset.x
	button.offset_top = offset.y
	button.offset_right = offset.x + size.x
	button.offset_bottom = offset.y + size.y
	button.add_theme_font_size_override("font_size", 22)
	button.modulate = Color(1, 1, 1, 0.82)
	button.button_down.connect(func(): controls[action] = true)
	button.button_up.connect(func(): controls[action] = false)
	layer.add_child(button)

func _update_hud() -> void:
	var kmh := int(absf(player_speed) * 3.6)
	hud_label.text = "REAL-DRIVE     %03d km/h\nاللفة: %d / %d     نيترو: %d%%\nالزمن: %s" % [kmh, mini(player_lap, LAPS_TO_WIN), LAPS_TO_WIN, int(nitro_amount), _format_time(race_time)]

func _format_time(value: float) -> String:
	var minutes := int(value) / 60
	var seconds := fmod(value, 60.0)
	return "%02d:%05.2f" % [minutes, seconds]

func _track_point(angle: float) -> Vector3:
	return Vector3(cos(angle) * TRACK_RADIUS_X, 0, sin(angle) * TRACK_RADIUS_Z)

func _track_angle(point: Vector3) -> float:
	var normalized := Vector2(point.x / TRACK_RADIUS_X, point.z / TRACK_RADIUS_Z)
	var angle := atan2(normalized.y, normalized.x)
	return fposmod(angle, TAU)

func _add_box(object_name: String, dimensions: Vector3, position: Vector3, direction: Vector3, color: Color) -> void:
	var mesh_instance := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = dimensions
	mesh_instance.mesh = box
	mesh_instance.name = object_name
	mesh_instance.position = position
	mesh_instance.look_at(position + direction, Vector3.UP)
	mesh_instance.material_override = _material(color, 0.0)
	add_child(mesh_instance)

func _material(color: Color, metallic: float) -> StandardMaterial3D:
	var material := StandardMaterial3D.new()
	material.albedo_color = color
	material.metallic = metallic
	material.roughness = 0.48
	return material
