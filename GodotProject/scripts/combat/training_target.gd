extends StaticBody3D
## Simple reusable training target for validating the first combat loop.

@export var max_health := 100.0
@export var respawn_delay := 1.5

var health := 100.0
var _respawn_timer := 0.0
var _normal_material := StandardMaterial3D.new()
var _hit_material := StandardMaterial3D.new()
var _label: Label3D
var _mesh: MeshInstance3D

func _ready() -> void:
	health = max_health
	collision_layer = 2
	collision_mask = 0
	_normal_material.albedo_color = Color(0.16, 0.34, 0.40)
	_normal_material.metallic = 0.5
	_normal_material.roughness = 0.42
	_hit_material.albedo_color = Color(1.0, 0.28, 0.12)
	_hit_material.emission_enabled = true
	_hit_material.emission = Color(0.8, 0.08, 0.015)
	_mesh = get_node("Visual") as MeshInstance3D
	_mesh.material_override = _normal_material
	_label = Label3D.new()
	_label.name = "HealthLabel"
	_label.position = Vector3(0.0, 1.45, 0.0)
	_label.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	_label.font_size = 48
	_label.pixel_size = 0.004
	add_child(_label)
	_update_label()

func _process(delta: float) -> void:
	if _respawn_timer <= 0.0:
		return
	_respawn_timer -= delta
	if _respawn_timer <= 0.0:
		health = max_health
		collision_layer = 2
		_mesh.visible = true
		_mesh.material_override = _normal_material
		_update_label()

func apply_damage(amount: float) -> void:
	if amount <= 0.0 or _respawn_timer > 0.0:
		return
	health = maxf(0.0, health - amount)
	_mesh.material_override = _hit_material
	_update_label()
	if health <= 0.0:
		collision_layer = 0
		_mesh.visible = false
		_label.text = "TARGET DOWN"
		_respawn_timer = respawn_delay

func _update_label() -> void:
	_label.text = "TRAINING TARGET\n%d HP" % int(health)
