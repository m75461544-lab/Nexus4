# NEXUS-009 — Combat Test Scene & Gameplay Bug Fixes

## Objective
Implement the narrowly scoped Unity 6.3 LTS fixes below. Make only the four listed C# files changes. Preserve every existing Unity `.meta` file and all existing GUIDs. Do not perform unrelated rewrites.

## Branch policy
- Work only on branch `gemini-review-nexus009`.
- Never push to or merge into `main` or `unity-android-foundation`.
- Do not create or modify other branches.
- Preserve all existing `.meta` files and GUIDs. Do not regenerate assets or metadata.

## Required files and changes

### 1. `UnityProject/Assets/_NEXUS/Testing/Combat/Editor/CombatTestSceneBuilder.cs`
- In `BuildUi` (around lines 420–424), change `attackRect`'s `anchorMin`, `anchorMax`, and `pivot` from `Vector2.one` to `new Vector2(1f, 0f)`, keeping the attack button anchored at the bottom-right inside the screen.
- In `CreateButton` (around lines 494–501), assign `labelText.text = label;` so generated buttons display their labels.
- In `BuildEnemy` (around line 290), call `enemy.transform.LookAt(new Vector3(target.position.x, enemy.transform.position.y, target.position.z))` so the enemy faces the target without introducing pitch/tilt.
- Add and wire the Jump controls (`PressJump` / `ReleaseJump`), Camera Toggle (`PressCameraToggle`), and Reset Player controls in `BuildUi`.

### 2. `UnityProject/Assets/_NEXUS/Gameplay/Combat/EnemyBrain.cs`
- Add a bounded timeout for the `returningHome` state. If the enemy cannot reach home (for example, because an obstacle blocks it), it must leave the return state and resume detection/appropriate idle behavior instead of remaining stuck indefinitely.
- In the `distance > detectionRange` branch, when the enemy is already within its home radius (around lines 152–154), set `state = BrainState.Idle` and call `meleeAttack?.CancelAttack()`.

### 3. `UnityProject/Assets/_NEXUS/Camera/NexusCameraController.cs`
- In `CameraMode.FirstPerson`, assign the camera transform position directly to `desired` instead of using `Vector3.Lerp`, preventing rapid movement from leaving the first-person camera temporarily inside/behind the player model.
- Preserve existing behavior in other camera modes.

### 4. `UnityProject/Assets/_NEXUS/Testing/Combat/CombatTestHarness.cs`
- Before indexing `enemyWasAlive[i]`, validate its length against `enemies.Length` and handle Inspector-time array-size changes safely. Do not assume both arrays always have equal lengths.
- Add `ResetPlayer()` to restore the player's health and reset the player's position. Temporarily disable the `CharacterController` while changing the transform, then restore its previous enabled state safely.

## Implementation constraints
- Change only the four C# files listed above. Do not add, delete, rename, or modify any other files.
- In particular, do not modify, regenerate, or delete any `.meta` files.
- Inspect the actual current source before editing; line numbers above are approximate and may have shifted.
- Follow existing project conventions and APIs. Avoid introducing new packages or paid services.
- If any target file is missing from this branch, stop and report the missing path. Do not recreate missing project files from guesses or copy files from another branch.
- Keep changes minimal and compatible with Unity 6.3 LTS.
- Do not merge or open a pull request unless explicitly requested.

## Required final report
Use the structure and standards in `GEMINI_REVIEW.md` and include:

1. **Verdict** — PASS, PASS WITH CONDITIONS, or BLOCKED.
2. **Branch and baseline** — confirm `gemini-review` and record the exact starting commit SHA.
3. **Files inspected**.
4. **Files changed** — list each changed file and explain the reason for every change.
5. **Metadata integrity** — confirm no `.meta` file or GUID was modified.
6. **Remaining risks** — identify edge cases or behavior that still needs validation.
7. **Tests** — list tests actually run and their results.
8. **Unity compilation** — report `NOT_RUN` if Unity 6.3 Editor was not actually run. Never claim compilation or runtime success without executing it in Unity 6.3.
9. **Final commit** — provide the resulting commit SHA, or state that no commit was made.

## Important execution note
The repository branch must contain the four target source files before implementation can proceed. If they are absent, report BLOCKED with the exact missing paths and make no speculative replacements.
