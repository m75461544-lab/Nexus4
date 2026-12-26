# NEXUS-025 — Independent Claude Review: Android Touch Controls

## Role
You are an independent senior Godot 4.8 / Android gameplay engineer reviewing the NEXUS mobile prototype.

## Repository context
- Repository: m75461544-lab/Nexus4
- Review branch: nexus-025-claude-touch-review
- Baseline commit: f235719f499adaa6ed7c91622d24e9d64f622a90
- Engine: Godot 4.8 stable, GDScript, Compatibility renderer
- Target: Android phone, landscape gameplay
- Current prototype: third-person/first-person camera toggle, jump button, virtual joystick, right-side drag camera look.
- The owner has tested the current touch controls on a phone and reports that movement, camera look, jump, and camera toggle work.

## Mission
Perform a careful, independent, read-only code review of the Android touch-control implementation. Focus on correctness, reliability, and mobile usability before the next gameplay systems are added.

Inspect at minimum:
- GodotProject/project.godot
- GodotProject/scripts/input/mobile_input.gd
- GodotProject/scripts/ui/mobile_hud.gd
- GodotProject/scenes/ui/mobile_hud.tscn
- GodotProject/scripts/player/player_controller.gd
- GodotProject/scripts/camera/camera_rig.gd
- Related scenes and project settings where relevant.

## Review questions
1. Does multi-touch correctly allow simultaneous joystick movement and camera drag?
2. Can touches intended for HUD buttons accidentally be captured by the movement/look handlers? Check event routing and GUI input behavior.
3. Does the joystick origin/knob drawing remain correct across aspect ratios, safe areas, orientation changes, and touch-start positions?
4. Are touch IDs reliably released on touch-up, cancellation, app pause/resume, or focus loss?
5. Is camera drag sensitivity and delta accumulation stable at different device refresh rates and resolutions?
6. Are there race/order issues between _input, UI button signals, and _physics_process?
7. Are there performance or allocation concerns in the HUD drawing/update loop?
8. Are first-person/third-person transitions and camera collision behavior robust?
9. Are there missing project settings or Android-specific settings that could cause issues?
10. Identify any critical or high-severity bug that could explain inconsistent controls on other Android devices.

## Constraints
- READ ONLY. Do not edit files, commit, push, create a PR, or change any branch.
- Do not claim to have run Godot or tested on a device unless you actually did.
- Do not invent line numbers, APIs, or project settings. Verify each finding against the checked-out source and Godot 4.8 behavior.
- Do not broaden scope into weapons, enemies, monetization, or unrelated game design.
- Prefer minimal, actionable recommendations. Avoid speculative refactors.

## Required report format
Return a concise but technically rigorous report:
1. Overall verdict: PASS / PASS WITH CONDITIONS / BLOCKED.
2. Findings table with severity (Critical/High/Medium/Low), exact file and line(s), evidence, user impact, and recommended fix.
3. Multi-touch and UI event-routing analysis.
4. Android lifecycle / safe-area / orientation risks.
5. A prioritized fix list limited to the top 5 items.
6. Explicit test status: what you inspected, what you executed (if anything), and what remains NOT TESTED.
7. State clearly that no files were changed.

The report will be independently checked by ChatGPT before any recommendation is implemented.
