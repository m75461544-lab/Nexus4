# NEXUS Godot Static Validation

Run from the repository root:

    python tools/validate_nexus.py

The check verifies:
- GodotProject/project.godot and the configured main scene.
- Compatibility renderer selection.
- Scene res:// resource paths.
- The MobileInput autoload.
- Presence of Godot scenes and GDScript files.
- Removal of Unity-only project files from the active migration branch.

It does not parse scripts with the Godot engine, run scenes, test touch input, profile performance, or export an APK. Those checks must be performed in Godot Android Editor on a device.
