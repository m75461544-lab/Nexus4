extends Control

@onready var camera_button: Button = $CameraButton
@onready var jump_button: Button = $JumpButton

const JOYSTICK_DEFAULT_CENTER := Vector2(128.0, 0.0)
const JOYSTICK_BASE_RADIUS := 64.0
const JOYSTICK_KNOB_RADIUS := 27.0
const JOYSTICK_BOTTOM_MARGIN := 122.0


func _ready() -> void:
	camera_button.pressed.connect(_on_camera_pressed)
	jump_button.pressed.connect(_on_jump_pressed)
	queue_redraw()


func _process(_delta: float) -> void:
	queue_redraw()


func _draw() -> void:
	var screen_size := get_rect().size
	var default_center := Vector2(JOYSTICK_DEFAULT_CENTER.x, screen_size.y - JOYSTICK_BOTTOM_MARGIN)
	var center: Vector2 = MobileInput.get_move_origin() if MobileInput.is_move_active() else default_center
	var knob_center := center + MobileInput.move_vector * 58.0
	draw_circle(center, JOYSTICK_BASE_RADIUS, Color(0.10, 0.13, 0.19, 0.42))
	draw_arc(center, JOYSTICK_BASE_RADIUS, 0.0, TAU, 48, Color(0.78, 0.84, 0.96, 0.62), 3.0)
	draw_circle(knob_center, JOYSTICK_KNOB_RADIUS, Color(0.48, 0.62, 0.82, 0.82))
	draw_arc(knob_center, JOYSTICK_KNOB_RADIUS, 0.0, TAU, 32, Color(0.90, 0.94, 1.0, 0.9), 2.0)


func _on_camera_pressed() -> void:
	MobileInput.request_camera_toggle()


func _on_jump_pressed() -> void:
	MobileInput.request_jump()
