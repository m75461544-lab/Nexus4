extends Node3D
## Builds a lightweight, deterministic 3D wilderness at runtime.
## Geometry is generated once; the terrain receives a matching static trimesh collider.

const GRID_CELLS := 64
const CELL_SIZE := 2.5
const WORLD_SIZE := GRID_CELLS * CELL_SIZE
const TREE_COUNT := 26
const ROCK_COUNT := 54

var _rng := RandomNumberGenerator.new()
var _terrain_material: StandardMaterial3D
var _rock_material: StandardMaterial3D
var _bark_material: StandardMaterial3D
var _leaf_material: StandardMaterial3D


func _ready() -> void:
	_rng.seed = 280028
	_create_materials()
	_create_lighting()
	_create_terrain()
	_scatter_world()


func _create_materials() -> void:
	_terrain_material = StandardMaterial3D.new()
	_terrain_material.albedo_color = Color(0.20, 0.27, 0.23)
	_terrain_material.roughness = 1.0

	_rock_material = StandardMaterial3D.new()
	_rock_material.albedo_color = Color(0.24, 0.28, 0.30)
	_rock_material.roughness = 0.94

	_bark_material = StandardMaterial3D.new()
	_bark_material.albedo_color = Color(0.20, 0.15, 0.12)
	_bark_material.roughness = 1.0

	_leaf_material = StandardMaterial3D.new()
	_leaf_material.albedo_color = Color(0.12, 0.22, 0.19)
	_leaf_material.roughness = 1.0


func _create_lighting() -> void:
	var environment := Environment.new()
	environment.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	var sky_material := ProceduralSkyMaterial.new()
	sky_material.sky_top_color = Color(0.055, 0.10, 0.17)
	sky_material.sky_horizon_color = Color(0.42, 0.48, 0.49)
	sky_material.ground_bottom_color = Color(0.055, 0.065, 0.07)
	sky_material.ground_horizon_color = Color(0.25, 0.29, 0.28)
	sky.sky_material = sky_material
	environment.sky = sky
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	environment.ambient_light_color = Color(0.47, 0.54, 0.62)
	environment.ambient_light_energy = 0.62
	environment.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	environment.fog_enabled = true
	environment.fog_light_color = Color(0.43, 0.49, 0.51)
	environment.fog_density = 0.0045

	var world_environment := WorldEnvironment.new()
	world_environment.name = "WorldEnvironment"
	world_environment.environment = environment
	add_child(world_environment)

	var sun := DirectionalLight3D.new()
	sun.name = "Sun"
	sun.rotation_degrees = Vector3(-48.0, -32.0, 0.0)
	sun.light_color = Color(1.0, 0.86, 0.70)
	sun.light_energy = 1.15
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 65.0
	add_child(sun)


func _terrain_height(x: float, z: float) -> float:
	var broad := sin(x * 0.052) * 1.45 + sin(z * 0.047) * 1.15
	var rolling := sin((x + z) * 0.026) * 1.75
	var detail := sin(x * 0.13 + z * 0.08) * 0.24
	return broad + rolling + detail


func _create_terrain() -> void:
	var surface := SurfaceTool.new()
	surface.begin(Mesh.PRIMITIVE_TRIANGLES)

	for z in range(GRID_CELLS + 1):
		for x in range(GRID_CELLS + 1):
			var world_x := (float(x) / GRID_CELLS - 0.5) * WORLD_SIZE
			var world_z := (float(z) / GRID_CELLS - 0.5) * WORLD_SIZE
			var height := _terrain_height(world_x, world_z)
			var shade := clampf(0.90 + height * 0.018, 0.78, 1.08)
			surface.set_color(Color(shade, shade, shade, 1.0))
			surface.set_uv(Vector2(float(x) / GRID_CELLS, float(z) / GRID_CELLS) * 12.0)
			surface.add_vertex(Vector3(world_x, height, world_z))

	for z in range(GRID_CELLS):
		for x in range(GRID_CELLS):
			var a := z * (GRID_CELLS + 1) + x
			var b := a + 1
			var c := a + GRID_CELLS + 1
			var d := c + 1
			# Counter-clockwise winding keeps the visible face pointing upward.
			surface.add_index(a)
			surface.add_index(c)
			surface.add_index(b)
			surface.add_index(b)
			surface.add_index(c)
			surface.add_index(d)

	surface.generate_normals()
	var terrain_mesh := surface.commit()
	var mesh_instance := MeshInstance3D.new()
	mesh_instance.name = "TerrainMesh"
	mesh_instance.mesh = terrain_mesh
	mesh_instance.material_override = _terrain_material
	mesh_instance.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON
	add_child(mesh_instance)

	var ground_body := StaticBody3D.new()
	ground_body.name = "TerrainCollision"
	ground_body.collision_layer = 1
	ground_body.collision_mask = 1
	var collision := CollisionShape3D.new()
	collision.shape = terrain_mesh.create_trimesh_shape()
	ground_body.add_child(collision)
	add_child(ground_body)


func _scatter_world() -> void:
	for index in range(TREE_COUNT):
		var x := _rng.randf_range(-WORLD_SIZE * 0.46, WORLD_SIZE * 0.46)
		var z := _rng.randf_range(-WORLD_SIZE * 0.46, WORLD_SIZE * 0.46)
		if Vector2(x, z).length() < 12.0:
			continue
		_create_tree(Vector3(x, _terrain_height(x, z), z), _rng.randf_range(0.8, 1.35))

	for index in range(ROCK_COUNT):
		var x := _rng.randf_range(-WORLD_SIZE * 0.47, WORLD_SIZE * 0.47)
		var z := _rng.randf_range(-WORLD_SIZE * 0.47, WORLD_SIZE * 0.47)
		if Vector2(x, z).length() < 8.0:
			continue
		_create_rock(Vector3(x, _terrain_height(x, z), z), _rng.randf_range(0.45, 1.5))


func _create_tree(origin: Vector3, scale_factor: float) -> void:
	var tree := Node3D.new()
	tree.position = origin
	tree.rotation.y = _rng.randf_range(0.0, TAU)
	tree.scale = Vector3.ONE * scale_factor
	tree.name = "Pine"
	add_child(tree)

	var trunk_mesh := CylinderMesh.new()
	trunk_mesh.top_radius = 0.12
	trunk_mesh.bottom_radius = 0.22
	trunk_mesh.height = 1.8
	var trunk := MeshInstance3D.new()
	trunk.mesh = trunk_mesh
	trunk.material_override = _bark_material
	trunk.position.y = 0.9
	tree.add_child(trunk)

	for tier in range(3):
		# CylinderMesh with a zero-radius top forms a cone in Godot 4.8.
		var crown_mesh := CylinderMesh.new()
		crown_mesh.top_radius = 0.0
		crown_mesh.bottom_radius = 1.0 - tier * 0.19
		crown_mesh.height = 1.75
		crown_mesh.radial_segments = 7
		var crown := MeshInstance3D.new()
		crown.mesh = crown_mesh
		crown.material_override = _leaf_material
		crown.position.y = 1.55 + tier * 0.78
		tree.add_child(crown)


func _create_rock(origin: Vector3, scale_factor: float) -> void:
	var rock := MeshInstance3D.new()
	var rock_mesh := SphereMesh.new()
	rock_mesh.radius = 0.7
	rock_mesh.height = 1.0
	rock.mesh = rock_mesh
	rock.material_override = _rock_material
	rock.position = origin + Vector3(0.0, 0.20 * scale_factor, 0.0)
	rock.scale = Vector3(
		scale_factor * _rng.randf_range(0.8, 1.4),
		scale_factor * _rng.randf_range(0.45, 0.85),
		scale_factor * _rng.randf_range(0.8, 1.35)
	)
	rock.rotation = Vector3(
		_rng.randf_range(-0.3, 0.3),
		_rng.randf_range(0.0, TAU),
		_rng.randf_range(-0.3, 0.3)
	)
	rock.name = "FieldRock"
	add_child(rock)
