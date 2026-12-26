extends Node

const MOVE_RADIUS := 92.0
const HUD_RESERVED_HEIGHT_RATIO := 0.18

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
			if touch.position.y <= screen_size.y * HUD_RESERVED_HEIGHT_RATIO:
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
			move_vector = ((drag.position - _move_origin) / MOVE_RADIUS).limit_length(1.0)
		elif drag.index == _look_touch_id:
			_look_delta += drag.relative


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
