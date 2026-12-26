extends Node3D
## Fictional energy-weapon controller. Uses abstract ray hits, no projectile physics.

@export var max_range := 42.0
@export var sidearm_damage := 18.0
@export var pulse_damage := 32.0
@export var sidearm_cooldown := 0.32
@export var pulse_cooldown := 0.62

var _weapon_index := 0
var _cooldown_left := 0.0
var _flash_left := 0.0
var _muzzle_flash: MeshInstance3D
var _label: Label3D
var _camera: Camera3D
var _player: CharacterBody3D

const WEAPON_NAMES := ["NEXUS SIDEARM", "PULSE CARBINE"]

func _ready() -> void:
	_player = get_parent() as CharacterBody3D
	_camera = _player.get_node("CameraRig/SpringArm3D/Camera3D") as Camera3D
	_create_muzzle_flash()
	_update_label()

func _process(delta: float) -> void:
	_cooldown_left = maxf(0.0, _cooldown_left - delta)
	_flash_left = maxf(0.0, _flash_left - delta)
	if is_instance_valid(_muzzle_flash):
		_muzzle_flash.visible = _flash_left > 0.0

func switch_weapon() -> void:
	_weapon_index = (_weapon_index + 1) % WEAPON_NAMES.size()
	_update_label()

func fire() -> void:
	if _cooldown_left > 0.0 or not is_instance_valid(_camera):
		return
	_cooldown_left = sidearm_cooldown if _weapon_index == 0 else pulse_cooldown
	_flash_left = 0.075
	var origin := _camera.global_position
	var direction := -_camera.global_basis.z
	var query := PhysicsRayQueryParameters3D.create(origin, origin + direction * max_range, 2)
	query.exclude = [_player.get_rid()]
	var hit := get_world_3d().direct_space_state.intersect_ray(query)
	if hit.is_empty():
		return
	var target: Object = hit.get("collider")
	if target != null and target.has_method("apply_damage"):
		var damage := sidearm_damage if _weapon_index == 0 else pulse_damage
		target.apply_damage(damage)
	_spawn_impact(hit.get("position", origin + direction * max_range))

func _create_muzzle_flash() -> void:
	_muzzle_flash = MeshInstance3D.new()
	var mesh := SphereMesh.new()
	mesh.radius = 0.075
	mesh.height = 0.15
	_muzzle_flash.mesh = mesh
	var material := StandardMaterial3D.new()
	material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	material.albedo_color = Color(0.15, 0.8, 1.0, 0.9)
	material.emission_enabled = true
	material.emission = Color(0.08, 0.65, 1.0)
	_muzzle_flash.material_override = material
	add_child(_muzzle_flash)
	_muzzle_flash.position = Vector3(0.28, 1.05, -0.55)
	_muzzle_flash.visible = false

func _spawn_impact(point: Vector3) -> void:
	var impact := MeshInstance3D.new()
	var mesh := SphereMesh.new()
	mesh.radius = 0.12 if _weapon_index == 0 else 0.2
	mesh.height = mesh.radius * 2.0
	impact.mesh = mesh
	var material := StandardMaterial3D.new()
	material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	material.albedo_color = Color(0.1, 0.8, 1.0)
	material.emission_enabled = true
	material.emission = Color(0.05, 0.55, 1.0)
	impact.material_override = material
	get_tree().current_scene.add_child(impact)
	impact.global_position = point
	var timer := get_tree().create_timer(0.16)
	timer.timeout.connect(impact.queue_free)

func _update_label() -> void:
	if not is_instance_valid(_label):
		_label = Label3D.new()
		_label.name = "WeaponName"
		_label.position = Vector3(0.0, 1.95, 0.0)
		_label.billboard = BaseMaterial3D.BILLBOARD_ENABLED
		_label.font_size = 24
		_label.pixel_size = 0.003
		add_child(_label)
	_label.text = WEAPON_NAMES[_weapon_index]
