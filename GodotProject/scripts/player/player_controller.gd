extends CharacterBody3D

@export var move_speed := 5.0
@export var jump_velocity := 5.2
@export var gravity_strength := 18.0
@export var acceleration := 18.0
@export var attack_range := 8.0
@export var attack_damage := 25.0
@export var attack_cooldown := 0.55

@onready var camera_rig = $CameraRig
@onready var visual: Node3D = $Visual

var _attack_cooldown_left := 0.0



func _physics_process(delta: float) -> void:
	_attack_cooldown_left = maxf(0.0, _attack_cooldown_left - delta)
	var mobile_attack: bool = MobileInput.consume_attack()
	if Input.is_action_just_pressed("attack") or mobile_attack:
		_perform_attack()
	if Input.is_action_just_pressed("fire") or MobileInput.consume_fire():
		$WeaponSystem.fire()
	if Input.is_action_just_pressed("switch_weapon") or MobileInput.consume_switch_weapon():
		$WeaponSystem.switch_weapon()
	var mobile_camera_toggle: bool = MobileInput.consume_camera_toggle()
	if Input.is_action_just_pressed("camera_toggle") or mobile_camera_toggle:
		camera_rig.toggle_mode()

	camera_rig.apply_look(MobileInput.consume_look_delta())

	var input_vector := Input.get_vector("move_left", "move_right", "move_forward", "move_back")
	input_vector = (input_vector + MobileInput.move_vector).limit_length(1.0)

	var camera_forward: Vector3 = -camera_rig.global_basis.z
	camera_forward.y = 0.0
	camera_forward = camera_forward.normalized()

	var camera_right: Vector3 = camera_rig.global_basis.x
	camera_right.y = 0.0
	camera_right = camera_right.normalized()

	var direction: Vector3 = camera_right * input_vector.x + camera_forward * -input_vector.y
	direction = direction.limit_length(1.0)

	var mobile_jump: bool = MobileInput.consume_jump()
	if not is_on_floor():
		velocity.y -= gravity_strength * delta
	elif Input.is_action_just_pressed("jump") or mobile_jump:
		velocity.y = jump_velocity
	else:
		velocity.y = 0.0

	if direction.length_squared() > 0.001:
		velocity.x = move_toward(velocity.x, direction.x * move_speed, acceleration * delta)
		velocity.z = move_toward(velocity.z, direction.z * move_speed, acceleration * delta)
		visual.look_at(visual.global_position + direction, Vector3.UP)
	else:
		velocity.x = move_toward(velocity.x, 0.0, acceleration * delta)
		velocity.z = move_toward(velocity.z, 0.0, acceleration * delta)

	move_and_slide()
	if visual.has_method("set_motion_amount"):
		var horizontal_speed := Vector2(velocity.x, velocity.z).length()
		visual.set_motion_amount(clampf(horizontal_speed / move_speed, 0.0, 1.0) if is_on_floor() else 0.0)

func _perform_attack() -> void:
	if _attack_cooldown_left > 0.0:
		return
	_attack_cooldown_left = attack_cooldown
	if visual.has_method("trigger_attack"):
		visual.trigger_attack()
	var camera := camera_rig.get_node_or_null("SpringArm3D/Camera3D") as Camera3D
	if camera == null:
		return
	# Use the active camera origin so melee aim matches the center reticle.
	var origin := camera.global_position
	var direction := -camera.global_basis.z
	var query := PhysicsRayQueryParameters3D.create(origin, origin + direction * attack_range, 2)
	query.exclude = [get_rid()]
	var hit := get_world_3d().direct_space_state.intersect_ray(query)
	if hit.is_empty():
		return
	var target: Object = hit.get("collider")
	if target != null and target.has_method("apply_damage"):
		target.apply_damage(attack_damage)
