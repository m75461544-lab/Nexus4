# GEMINI REVIEW TASK — NEXUS-031: Crosshair & Current Combat/HUD Integration

## Role
Act as an independent senior Godot 4.8 reviewer. This is a **read-only review**. Do not edit files, create commits, push changes, open PRs, or modify the repository.

## Repository baseline
- Repository: `m75461544-lab/Nexus4`
- Branch: `nexus-028-3d-character-world`
- Exact HEAD to review: `945b427f752e332ea15f5b97aeea6149eb1dd28a`
- Engine target: Godot 4.8 stable
- Renderer: Compatibility
- Target: Android touch device, landscape
- Main scene: `res://scenes/main.tscn`

First verify that the branch still points to the exact SHA above. If it has moved, stop and report the actual HEAD; do not silently review a different revision.

## Review objective
Review the newly added center reticle and its interaction with the existing mobile HUD, camera modes, aiming ray, weapon firing, and touch controls. Look for real defects, not stylistic preferences.

## Primary files
1. `GodotProject/scripts/ui/mobile_hud.gd`
2. `GodotProject/scenes/ui/mobile_hud.tscn`
3. `GodotProject/scripts/player/player_controller.gd`
4. `GodotProject/scripts/combat/weapon_system.gd`
5. `GodotProject/scripts/input/mobile_input.gd`
6. `GodotProject/scenes/player/player.tscn`
7. `GodotProject/project.godot`
8. `GodotProject/scenes/main.tscn`

Read the full current versions of these files from the specified branch. Trace relevant call paths rather than reviewing isolated snippets.

## Specific questions to investigate
1. Does the reticle draw at the actual viewport center across supported aspect ratios, stretch settings, and Android landscape resolutions?
2. Is drawing performed in the correct coordinate space? In particular, check any use of global control rectangles inside a Control's `_draw()`.
3. Is the reticle visible and correctly layered in both first-person and third-person modes? Does it remain centered when the camera rotates?
4. Does the weapon firing ray originate from and follow the same camera/aim point that the reticle communicates? Identify any camera-to-player-origin mismatch that could cause visible aim discrepancy.
5. Are all referenced nodes and methods valid in the current scenes/scripts?
6. Check keyboard action mappings carefully. In particular, determine whether `attack` and `fire` sharing a key causes both melee and ranged firing on one press, and whether that is intended or a defect.
7. Check touch routing and HUD button rectangles for regressions: joystick, camera drag/toggle, jump, melee, fire, and weapon switch. Consider multi-touch and screen resize.
8. Check for per-frame performance problems introduced by drawing or updating HUD elements.
9. Check Godot 4.8 GDScript typing, API compatibility, null safety, and likely runtime errors.
10. Determine which findings can be proven statically and which require actual Android device testing.

## Validation expectations
If you have a legitimate Godot 4.8 environment, you may run editor import/parse and headless main-scene boot against a local checkout. Do not claim tests were run unless they actually were. Do not claim Android touch behavior is validated by headless CI.

Known CI result at the time this task was created:
- GitHub Actions run 52010819368: SUCCESS
  - Import project and parse scripts: success
  - Boot main scene headlessly: success
- GitHub Actions run 52010819385: SUCCESS
  - Project integrity checks: success

These CI results are evidence of import/parse/headless boot only, not device-level correctness.

## Required report format
Create a report in your response (do not write it into the repository) with:

### 1. Verdict
PASS / PASS WITH CONDITIONS / FAIL

### 2. Findings
For each finding include:
- ID
- Severity: Critical / High / Medium / Low / Informational
- Exact file and line(s)
- Evidence and reasoning
- User-visible impact
- Recommended minimal fix

### 3. Verified behavior
Separate code-proven behavior from behavior not verified.

### 4. Tests
List exact commands/environment and outcomes. Mark anything not run as NOT RUN.

### 5. Regression risks
Mention any existing mobile-control behavior that may be affected.

### 6. Next actions
Prioritize only necessary fixes. Do not propose broad rewrites or new features.

## Important constraints
- Read-only. No code changes, commits, pushes, or pull requests.
- Do not invent test results or claim device testing.
- Do not assume the CI success proves visual correctness.
- Cite exact paths and line numbers from the reviewed HEAD.
- If a suspected issue cannot be confirmed, label it as a question/verification item rather than a defect.
