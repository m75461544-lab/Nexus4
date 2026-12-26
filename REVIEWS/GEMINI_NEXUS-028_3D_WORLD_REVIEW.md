# NEXUS-028: Independent Review Mission

## Role
Act as an independent Godot 4.8 reviewer. Review only the NEXUS-028 implementation on branch `nexus-028-3d-character-world`.

## Objective
Assess the new procedural 3D player character and generated outdoor world for correctness, mobile suitability, and likely runtime issues.

## Scope
Review these files:
- `GodotProject/scripts/world/world_generator.gd`
- `GodotProject/scripts/player/character_visual.gd`
- `GodotProject/scenes/main.tscn`
- `GodotProject/scenes/player/player.tscn`

You may inspect referenced player/camera scripts for compatibility, but do not modify any files, create commits, push changes, or open a pull request.

## Review checklist
1. Godot 4.8 GDScript syntax and API compatibility.
2. ArrayMesh/SurfaceTool vertex, index, normal, and triangle winding correctness.
3. Terrain mesh and trimesh collision alignment; player spawn and capsule grounding.
4. Character proportions, visual/collision alignment, and camera clearance.
5. Runtime allocation, draw calls, shadow cost, terrain collision cost, and suitability for a mid-range Android phone.
6. Tree/rock placement, deterministic generation, and any obvious clipping or performance hazards.
7. Scene resource counts, resource paths, node paths, and load dependencies.
8. Any errors that could prevent the main scene from opening.

## Required output
Create a review report only in your response (do not edit the repository):
- Verdict: PASS / PASS WITH CONDITIONS / FAIL.
- Findings table: ID, severity, file:line, evidence, user impact, recommended fix.
- Separate sections for verified-by-inspection, needs-Godot-runtime-test, and Android-device-test.
- Explicitly state that you made no repository changes.

Do not claim to have run Godot or tested Android unless you actually did.
