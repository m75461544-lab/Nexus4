extends Node3D

@export var look_sensitivity := 0.003
@export var min_pitch_degrees := -55.0
@export var max_pitch_degrees := 35.0
@export var third_person_distance := 3.8
@export var first_person_distance := 0.12

@onready var spring_arm: SpringArm3D = $SpringArm3D

var is_first_person := false


func _ready() -> void:
	spring_arm.spring_length = third_person_distance


func apply_look(pointer_delta: Vector2) -> void:
	rotate_y(-pointer_delta.x * look_sensitivity)
	rotation.x = clampf(
		rotation.x - pointer_delta.y * look_sensitivity,
		deg_to_rad(min_pitch_degrees),
		deg_to_rad(max_pitch_degrees)
	)


func toggle_mode() -> void:
	is_first_person = not is_first_person
	spring_arm.spring_length = first_person_distance if is_first_person else third_person_distance
