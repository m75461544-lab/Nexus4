extends Node3D
## Procedural NEXUS field-operative with lightweight procedural locomotion.

var _armor := StandardMaterial3D.new()
var _dark_armor := StandardMaterial3D.new()
var _visor := StandardMaterial3D.new()
var _accent := StandardMaterial3D.new()
var _legs: Array[Node3D] = []
var _shins: Array[Node3D] = []
var _arms: Array[Node3D] = []
var _forearms: Array[Node3D] = []
var _walk_phase := 0.0
var _motion_amount := 0.0
var _attack_remaining := 0.0

func _ready() -> void:
	_setup_materials()
	_build_character()

func set_motion_amount(amount: float) -> void:
	_motion_amount = clampf(amount, 0.0, 1.0)

func trigger_attack() -> void:
	_attack_remaining = 0.28

func _process(delta: float) -> void:
	_attack_remaining = maxf(0.0, _attack_remaining - delta)
	_walk_phase = fposmod(_walk_phase + delta * lerpf(2.0, 10.0, _motion_amount), TAU)
	var stride := sin(_walk_phase) * 0.62 * _motion_amount
	var other_stride := sin(_walk_phase + PI) * 0.62 * _motion_amount
	var idle := sin(Time.get_ticks_msec() * 0.0018) * 0.018 * (1.0 - _motion_amount)
	if _legs.size() == 2:
		_legs[0].rotation.x = stride + idle
		_legs[1].rotation.x = other_stride - idle
		_shins[0].rotation.x = maxf(0.0, -stride) * 0.72
		_shins[1].rotation.x = maxf(0.0, -other_stride) * 0.72
		_arms[0].rotation.x = -stride * 0.48
		var attack_swing := sin((1.0 - _attack_remaining / 0.28) * PI) if _attack_remaining > 0.0 else 0.0
		_arms[1].rotation.x = -other_stride * 0.48 - attack_swing * 0.95
		_forearms[0].rotation.x = 0.12 + maxf(0.0, stride) * 0.22
		_forearms[1].rotation.x = 0.12 + maxf(0.0, other_stride) * 0.22 + attack_swing * 0.35
	position.y = absf(sin(_walk_phase * 2.0)) * 0.035 * _motion_amount

func _setup_materials() -> void:
	_armor.albedo_color = Color(0.19, 0.25, 0.31)
	_armor.metallic = 0.68
	_armor.roughness = 0.38
	_dark_armor.albedo_color = Color(0.045, 0.065, 0.085)
	_dark_armor.metallic = 0.52
	_dark_armor.roughness = 0.48
	_visor.albedo_color = Color(0.025, 0.12, 0.17)
	_visor.metallic = 0.82
	_visor.roughness = 0.16
	_accent.albedo_color = Color(0.08, 0.72, 0.92)
	_accent.emission_enabled = true
	_accent.emission = Color(0.025, 0.34, 0.58)
	_accent.emission_energy_multiplier = 1.7

func _build_character() -> void:
	_add_capsule("Torso", 0.29, 0.78, Vector3(0.0, 0.20, 0.0), _armor)
	_add_box("ChestPlate", Vector3(0.58, 0.48, 0.16), Vector3(0.0, 0.27, -0.205), _dark_armor)
	_add_box("AbdomenPlate", Vector3(0.48, 0.25, 0.15), Vector3(0.0, -0.08, -0.19), _armor)
	_add_sphere("ChestCore", 0.075, Vector3(0.0, 0.30, -0.30), _accent)
	_add_capsule("Neck", 0.105, 0.22, Vector3(0.0, 0.66, 0.0), _dark_armor)
	_add_sphere("Helmet", 0.235, Vector3(0.0, 0.88, 0.0), _dark_armor)
	_add_box("HelmetVisor", Vector3(0.31, 0.105, 0.055), Vector3(0.0, 0.91, -0.205), _visor)
	_add_box("HelmetLight", Vector3(0.09, 0.025, 0.025), Vector3(0.0, 0.91, -0.239), _accent)

	for side in [-1.0, 1.0]:
		var arm := Node3D.new()
		arm.name = "LeftArmPivot" if side < 0.0 else "RightArmPivot"
		arm.position = Vector3(side * 0.43, 0.28, 0.0)
		add_child(arm)
		_add_sphere_to(arm, "Shoulder", 0.19, Vector3(0.0, 0.15, 0.0), _armor)
		_add_capsule_to(arm, "UpperArm", 0.115, 0.54, Vector3(0.0, -0.16, 0.0), _dark_armor)
		var forearm := Node3D.new()
		forearm.position.y = -0.42
		arm.add_child(forearm)
		_add_sphere_to(forearm, "Elbow", 0.12, Vector3.ZERO, _armor)
		_add_capsule_to(forearm, "Forearm", 0.105, 0.48, Vector3(0.0, -0.20, -0.015), _armor)

		var leg := Node3D.new()
		leg.name = "LeftLegPivot" if side < 0.0 else "RightLegPivot"
		leg.position = Vector3(side * 0.16, -0.32, 0.0)
		add_child(leg)
		_add_box_to(leg, "HipArmor", Vector3(0.25, 0.24, 0.30), Vector3(0.0, 0.07, 0.0), _dark_armor)
		_add_capsule_to(leg, "Thigh", 0.145, 0.55, Vector3(0.0, -0.23, 0.0), _armor)
		_add_box_to(leg, "KneeGuard", Vector3(0.23, 0.18, 0.10), Vector3(0.0, -0.26, -0.13), _accent)
		var shin := Node3D.new()
		shin.position.y = -0.43
		leg.add_child(shin)
		_add_capsule_to(shin, "Shin", 0.12, 0.48, Vector3(0.0, -0.04, -0.015), _dark_armor)
		_add_box_to(shin, "Boot", Vector3(0.25, 0.16, 0.38), Vector3(0.0, -0.13, -0.075), _dark_armor)
		_arms.append(arm)
		_forearms.append(forearm)
		_legs.append(leg)
		_shins.append(shin)

	_add_box("Backpack", Vector3(0.43, 0.55, 0.22), Vector3(0.0, 0.25, 0.27), _dark_armor)
	_add_box("BackpackSignal", Vector3(0.12, 0.34, 0.045), Vector3(0.0, 0.28, 0.395), _accent)

func _add_box(name: String, size: Vector3, pos: Vector3, mat: Material) -> void:
	_add_box_to(self, name, size, pos, mat)

func _add_box_to(parent: Node3D, name: String, size: Vector3, pos: Vector3, mat: Material) -> void:
	var mesh := BoxMesh.new()
	mesh.size = size
	_add_part_to(parent, name, mesh, pos, mat)

func _add_sphere(name: String, radius: float, pos: Vector3, mat: Material) -> void:
	_add_sphere_to(self, name, radius, pos, mat)

func _add_sphere_to(parent: Node3D, name: String, radius: float, pos: Vector3, mat: Material) -> void:
	var mesh := SphereMesh.new()
	mesh.radius = radius
	mesh.height = radius * 2.0
	mesh.radial_segments = 16
	mesh.rings = 8
	_add_part_to(parent, name, mesh, pos, mat)

func _add_capsule(name: String, radius: float, height: float, pos: Vector3, mat: Material) -> void:
	_add_capsule_to(self, name, radius, height, pos, mat)

func _add_capsule_to(parent: Node3D, name: String, radius: float, height: float, pos: Vector3, mat: Material) -> void:
	var mesh := CapsuleMesh.new()
	mesh.radius = radius
	mesh.height = height
	mesh.radial_segments = 12
	mesh.rings = 4
	_add_part_to(parent, name, mesh, pos, mat)

func _add_part_to(parent: Node3D, name: String, mesh: Mesh, pos: Vector3, mat: Material) -> void:
	var part := MeshInstance3D.new()
	part.name = name
	part.mesh = mesh
	part.material_override = mat
	part.position = pos
	part.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON
	parent.add_child(part)
