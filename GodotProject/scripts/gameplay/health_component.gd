extends Node

signal health_changed(current_health: float, maximum_health: float)
signal depleted

@export_range(1.0, 1000.0, 1.0) var maximum_health := 100.0
var current_health := 100.0
var _depleted_emitted := false


func _ready() -> void:
	maximum_health = maxf(maximum_health, 1.0)
	current_health = maximum_health
	health_changed.emit(current_health, maximum_health)


func apply_damage(amount: float) -> float:
	if not is_finite(amount) or amount <= 0.0 or current_health <= 0.0:
		return 0.0

	var previous_health := current_health
	current_health = maxf(0.0, current_health - amount)
	var applied_damage := previous_health - current_health
	if applied_damage <= 0.0:
		return 0.0

	health_changed.emit(current_health, maximum_health)
	if current_health <= 0.0 and not _depleted_emitted:
		_depleted_emitted = true
		depleted.emit()

	return applied_damage


func restore_health(amount: float) -> float:
	if not is_finite(amount) or amount <= 0.0 or current_health <= 0.0:
		return 0.0

	var previous_health := current_health
	current_health = minf(maximum_health, current_health + amount)
	var restored := current_health - previous_health
	if restored > 0.0:
		health_changed.emit(current_health, maximum_health)
	return restored


func reset_health() -> void:
	current_health = maximum_health
	_depleted_emitted = false
	health_changed.emit(current_health, maximum_health)
