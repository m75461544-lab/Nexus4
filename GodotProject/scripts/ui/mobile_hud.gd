extends Control

@onready var camera_button: Button = $CameraButton
@onready var jump_button: Button = $JumpButton


func _ready() -> void:
	camera_button.pressed.connect(_on_camera_pressed)
	jump_button.pressed.connect(_on_jump_pressed)


func _on_camera_pressed() -> void:
	MobileInput.request_camera_toggle()


func _on_jump_pressed() -> void:
	MobileInput.request_jump()
