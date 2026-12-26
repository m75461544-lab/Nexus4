extends Control

const JOYSTICK_DEFAULT_CENTER := Vector2(128.0, 0.0)
const JOYSTICK_BASE_RADIUS := 64.0
const JOYSTICK_KNOB_RADIUS := 27.0
const JOYSTICK_BOTTOM_MARGIN := 122.0


func _ready() -> void:
	_update_button_rects()
	queue_redraw()


func _notification(what: int) -> void:
	if what == NOTIFICATION_RESIZED:
		_update_button_rects()


func _process(_delta: float) -> void:
	queue_redraw()


func _update_button_rects() -> void:
	var camera_button := get_node_or_null("CameraButton") as Control
	var jump_button := get_node_or_null("JumpButton") as Control
	var attack_button := get_node_or_null("AttackButton") as Control
	var fire_button := get_node_or_null("FireButton") as Control
	var switch_button := get_node_or_null("SwitchButton") as Control
	if camera_button != null and jump_button != null and attack_button != null and fire_button != null and switch_button != null:
		MobileInput.set_hud_button_rects(camera_button.get_global_rect(), jump_button.get_global_rect(), attack_button.get_global_rect(), fire_button.get_global_rect(), switch_button.get_global_rect())


func _draw() -> void:
	var screen_size := get_rect().size
	var default_center := Vector2(JOYSTICK_DEFAULT_CENTER.x, screen_size.y - JOYSTICK_BOTTOM_MARGIN)
	var center: Vector2 = MobileInput.get_move_origin() if MobileInput.is_move_active() else default_center
	var knob_center: Vector2 = center + MobileInput.move_vector * 58.0
	draw_circle(center, JOYSTICK_BASE_RADIUS, Color(0.10, 0.13, 0.19, 0.42))
	draw_arc(center, JOYSTICK_BASE_RADIUS, 0.0, TAU, 48, Color(0.78, 0.84, 0.96, 0.62), 3.0)
	draw_circle(knob_center, JOYSTICK_KNOB_RADIUS, Color(0.48, 0.62, 0.82, 0.82))
	draw_arc(knob_center, JOYSTICK_KNOB_RADIUS, 0.0, TAU, 32, Color(0.90, 0.94, 1.0, 0.9), 2.0)

	var camera_button := get_node_or_null("CameraButton") as Control
	var jump_button := get_node_or_null("JumpButton") as Control
	var attack_button := get_node_or_null("AttackButton") as Control
	var fire_button := get_node_or_null("FireButton") as Control
	if camera_button != null and MobileInput.is_camera_touch_active():
		draw_rect(camera_button.get_global_rect(), Color(0.35, 0.55, 0.82, 0.35), true)
	if jump_button != null and MobileInput.is_jump_touch_active():
		draw_rect(jump_button.get_global_rect(), Color(0.35, 0.55, 0.82, 0.35), true)
	if attack_button != null and MobileInput.is_attack_touch_active():
		draw_rect(attack_button.get_global_rect(), Color(0.85, 0.25, 0.18, 0.38), true)
	if fire_button != null and MobileInput.is_fire_touch_active():
		draw_rect(fire_button.get_global_rect(), Color(0.12, 0.72, 0.95, 0.4), true)

	# Minimal center reticle, shared by first-person and third-person camera modes.
	var reticle_center: Vector2 = screen_size * 0.5
	var reticle_color := Color(0.72, 0.96, 1.0, 0.92)
	var reticle_gap := 6.0
	var reticle_length := 10.0
	draw_line(reticle_center + Vector2(-reticle_gap - reticle_length, 0.0), reticle_center + Vector2(-reticle_gap, 0.0), reticle_color, 2.0, true)
	draw_line(reticle_center + Vector2(reticle_gap, 0.0), reticle_center + Vector2(reticle_gap + reticle_length, 0.0), reticle_color, 2.0, true)
	draw_line(reticle_center + Vector2(0.0, -reticle_gap - reticle_length), reticle_center + Vector2(0.0, -reticle_gap), reticle_color, 2.0, true)
	draw_line(reticle_center + Vector2(0.0, reticle_gap), reticle_center + Vector2(0.0, reticle_gap + reticle_length), reticle_color, 2.0, true)
	draw_circle(reticle_center, 1.8, reticle_color)
