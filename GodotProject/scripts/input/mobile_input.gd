extends Node

const MOVE_RADIUS := 92.0
const JOYSTICK_DEADZONE := 0.12

var move_vector := Vector2.ZERO
var _move_touch_id := -1
var _look_touch_id := -1
var _move_origin := Vector2.ZERO
var _look_delta := Vector2.ZERO
var _jump_requested := false
var _camera_toggle_requested := false
var _attack_requested := false
var _fire_requested := false
var _switch_weapon_requested := false
var _jump_touch_active := false
var _camera_touch_active := false
var _attack_touch_active := false
var _fire_touch_active := false
var _jump_button_rect := Rect2()
var _camera_button_rect := Rect2()
var _attack_button_rect := Rect2()
var _fire_button_rect := Rect2()
var _switch_button_rect := Rect2()


func set_hud_button_rects(camera_rect: Rect2, jump_rect: Rect2, attack_rect: Rect2, fire_rect: Rect2, switch_rect: Rect2) -> void:
	_camera_button_rect = camera_rect
	_jump_button_rect = jump_rect
	_attack_button_rect = attack_rect
	_fire_button_rect = fire_rect
	_switch_button_rect = switch_rect


func _input(event: InputEvent) -> void:
	if event is InputEventScreenTouch:
		var touch := event as InputEventScreenTouch
		if touch.pressed:
			if _camera_button_rect.has_point(touch.position):
				_camera_toggle_requested = true
				_camera_touch_active = true
				return
			if _jump_button_rect.has_point(touch.position):
				_jump_requested = true
				_jump_touch_active = true
				return
			if _fire_button_rect.has_point(touch.position):
				_fire_requested = true
				_fire_touch_active = true
				return
			if _switch_button_rect.has_point(touch.position):
				_switch_weapon_requested = true
				return
			if _attack_button_rect.has_point(touch.position):
				_attack_requested = true
				_attack_touch_active = true
				return

			var screen_size := get_viewport().get_visible_rect().size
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
			if _camera_button_rect.has_point(touch.position):
				_camera_touch_active = false
			if _jump_button_rect.has_point(touch.position):
				_jump_touch_active = false
			if _attack_button_rect.has_point(touch.position):
				_attack_touch_active = false
	_fire_touch_active = false
			if _fire_button_rect.has_point(touch.position):
				_fire_touch_active = false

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
	_attack_requested = false
	_fire_requested = false
	_switch_weapon_requested = false
	_jump_touch_active = false
	_camera_touch_active = false
	_attack_touch_active = false
	_fire_touch_active = false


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


func is_jump_touch_active() -> bool:
	return _jump_touch_active


func is_camera_touch_active() -> bool:
	return _camera_touch_active

func consume_attack() -> bool:
	var result := _attack_requested
	_attack_requested = false
	return result

func is_attack_touch_active() -> bool:
	return _attack_touch_active

func consume_fire() -> bool:
	var result := _fire_requested
	_fire_requested = false
	return result

func consume_switch_weapon() -> bool:
	var result := _switch_weapon_requested
	_switch_weapon_requested = false
	return result

func is_fire_touch_active() -> bool:
	return _fire_touch_active
