extends Node

const MOVE_RADIUS := 92.0
const JOYSTICK_DEADZONE := 0.12
const BUTTON_TOP_RATIO := 0.15
const BUTTON_LEFT_RATIO := 0.77
const BUTTON_SPLIT_FROM_RIGHT := 145.0

var move_vector := Vector2.ZERO
var _move_touch_id := -1
var _look_touch_id := -1
var _move_origin := Vector2.ZERO
var _look_delta := Vector2.ZERO
var _jump_requested := false
var _camera_toggle_requested := false


func _input(event: InputEvent) -> void:
	var screen_size := get_viewport().get_visible_rect().size

	if event is InputEventScreenTouch:
		var touch := event as InputEventScreenTouch
		if touch.pressed:
			# Route HUD touches directly by touch index. This supports a button
			# press while another finger continues moving or looking.
			if touch.position.y <= screen_size.y * BUTTON_TOP_RATIO and touch.position.x >= screen_size.x * BUTTON_LEFT_RATIO:
				if touch.position.x < screen_size.x - BUTTON_SPLIT_FROM_RIGHT:
					_camera_toggle_requested = true
				else:
					_jump_requested = true
				return

			if touch.position.x <= screen_size.x * 0.46 and _move_touch_id == -1:
				_move_touch_id = touch.index
				_move_origin = touch.position
				move_vector = Vector2.ZERO
			elif touch.position.x >= screen_size.x * 0.54 and _look_touch_id == -1:
				_look_touch_id = touch.index
		else:
			if touch.index == _move_touch_id:
				_move_touch_id = -1
				move_vector = Vector2.ZERO
			if touch.index == _look_touch_id:
				_look_touch_id = -1

	elif event is InputEventScreenDrag:
		var drag := event as InputEventScreenDrag
		if drag.index == _move_touch_id:
			var raw_vector := ((drag.position - _move_origin) / MOVE_RADIUS).limit_length(1.0)
			var strength := raw_vector.length()
			if strength <= JOYSTICK_DEADZONE:
				move_vector = Vector2.ZERO
			else:
				var remapped_strength := (strength - JOYSTICK_DEADZONE) / (1.0 - JOYSTICK_DEADZONE)
				move_vector = raw_vector.normalized() * remapped_strength
		elif drag.index == _look_touch_id:
			_look_delta += drag.relative


func _notification(what: int) -> void:
	if what == NOTIFICATION_APPLICATION_FOCUS_OUT or what == NOTIFICATION_APPLICATION_PAUSED:
		_reset_touch_state()


func _reset_touch_state() -> void:
	_move_touch_id = -1
	_look_touch_id = -1
	move_vector = Vector2.ZERO
	_look_delta = Vector2.ZERO
	_jump_requested = false
	_camera_toggle_requested = false


func consume_look_delta() -> Vector2:
	var result := _look_delta
	_look_delta = Vector2.ZERO
	return result


func request_jump() -> void:
	_jump_requested = true


func consume_jump() -> bool:
	var result := _jump_requested
	_jump_requested = false
	return result


func request_camera_toggle() -> void:
	_camera_toggle_requested = true


func consume_camera_toggle() -> bool:
	var result := _camera_toggle_requested
	_camera_toggle_requested = false
	return result


func is_move_active() -> bool:
	return _move_touch_id != -1


func get_move_origin() -> Vector2:
	return _move_origin
