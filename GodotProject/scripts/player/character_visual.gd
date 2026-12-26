extends Node3D
## Procedural NEXUS field-operative character. No external model assets required.

var _armor := StandardMaterial3D.new()
var _dark_armor := StandardMaterial3D.new()
var _visor := StandardMaterial3D.new()
var _accent := StandardMaterial3D.new()


func _ready() -> void:
	_setup_materials()
	_build_character()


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
		_add_sphere("Shoulder", 0.19, Vector3(side * 0.39, 0.43, 0.0), _armor)
		_add_capsule("UpperArm", 0.115, 0.54, Vector3(side * 0.43, 0.12, 0.0), _dark_armor)
		_add_sphere("Elbow", 0.12, Vector3(side * 0.43, -0.14, 0.0), _armor)
		_add_capsule("Forearm", 0.105, 0.48, Vector3(side * 0.43, -0.34, -0.015), _armor)
		_add_box("HipArmor", Vector3(0.25, 0.24, 0.30), Vector3(side * 0.15, -0.25, 0.0), _dark_armor)
		_add_capsule("Thigh", 0.145, 0.55, Vector3(side * 0.16, -0.55, 0.0), _armor)
		_add_capsule("Shin", 0.12, 0.48, Vector3(side * 0.16, -0.79, -0.015), _dark_armor)
		_add_box("Boot", Vector3(0.25, 0.16, 0.38), Vector3(side * 0.16, -0.88, -0.075), _dark_armor)
		_add_box("KneeGuard", Vector3(0.23, 0.18, 0.10), Vector3(side * 0.16, -0.58, -0.13), _accent)

	_add_box("Backpack", Vector3(0.43, 0.55, 0.22), Vector3(0.0, 0.25, 0.27), _dark_armor)
	_add_box("BackpackSignal", Vector3(0.12, 0.34, 0.045), Vector3(0.0, 0.28, 0.395), _accent)


func _add_box(part_name: String, dimensions: Vector3, local_position: Vector3, material: Material) -> void:
	var mesh := BoxMesh.new()
	mesh.size = dimensions
	_add_part(part_name, mesh, local_position, material)


func _add_sphere(part_name: String, radius: float, local_position: Vector3, material: Material) -> void:
	var mesh := SphereMesh.new()
	mesh.radius = radius
	mesh.height = radius * 2.0
	mesh.radial_segments = 16
	mesh.rings = 8
	_add_part(part_name, mesh, local_position, material)


func _add_capsule(part_name: String, radius: float, total_height: float, local_position: Vector3, material: Material) -> void:
	var mesh := CapsuleMesh.new()
	mesh.radius = radius
	mesh.height = total_height
	mesh.radial_segments = 12
	mesh.rings = 4
	_add_part(part_name, mesh, local_position, material)


func _add_part(part_name: String, mesh: Mesh, local_position: Vector3, material: Material) -> void:
	var part := MeshInstance3D.new()
	part.name = part_name
	part.mesh = mesh
	part.material_override = material
	part.position = local_position
	part.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON
	add_child(part)
