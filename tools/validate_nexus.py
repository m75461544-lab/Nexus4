#!/usr/bin/env python3
"""Static structure checks for the NEXUS Godot project; does not run Godot."""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / "GodotProject"
ERRORS: list[str] = []
WARNINGS: list[str] = []


def fail(message: str) -> None:
    ERRORS.append(message)


def main() -> int:
    project_file = PROJECT / "project.godot"
    if not project_file.is_file():
        fail("GodotProject/project.godot is missing.")
        return report()

    project_text = project_file.read_text(encoding="utf-8")
    if 'config/name="NEXUS"' not in project_text:
        fail("Project name is not configured as NEXUS.")
    if 'renderer/rendering_method="gl_compatibility"' not in project_text:
        fail("Compatibility renderer is not configured.")

    main_scene_match = re.search(r'^run/main_scene="([^"]+)"$', project_text, re.MULTILINE)
    if not main_scene_match:
        fail("run/main_scene is missing from project.godot.")
    else:
        main_scene = PROJECT / main_scene_match.group(1).removeprefix("res://")
        if not main_scene.is_file():
            fail(f"Main scene does not exist: {main_scene_match.group(1)}")

    resource_pattern = re.compile(r'path="res://([^"]+)"')
    scene_files = sorted((PROJECT / "scenes").rglob("*.tscn"))
    script_files = sorted((PROJECT / "scripts").rglob("*.gd"))
    for scene in scene_files:
        content = scene.read_text(encoding="utf-8")
        for resource_path in resource_pattern.findall(content):
            target = PROJECT / resource_path
            if not target.is_file():
                fail(f"Missing scene resource {resource_path} referenced by {scene.relative_to(ROOT)}")

    autoload_match = re.search(r'^MobileInput="\*res://([^"]+)"$', project_text, re.MULTILINE)
    if not autoload_match:
        fail("MobileInput autoload is not configured.")
    elif not (PROJECT / autoload_match.group(1)).is_file():
        fail("MobileInput autoload script is missing.")

    if (ROOT / "UnityProject").exists():
        fail("UnityProject directory remains in the active migration branch.")
    unity_files = [
        path for path in ROOT.rglob("*")
        if path.is_file() and path.suffix.lower() in {".cs", ".asmdef", ".meta"}
        and ".git" not in path.parts
    ]
    if unity_files:
        fail("Unity-specific files remain: " + ", ".join(str(p.relative_to(ROOT)) for p in unity_files[:8]))

    if not scene_files:
        fail("No Godot scenes were found.")
    if not script_files:
        fail("No GDScript files were found.")

    print(f"Checked {len(scene_files)} scenes, {len(script_files)} GDScript files, and project.godot.")
    return report()


def report() -> int:
    for message in WARNINGS:
        print(f"WARNING: {message}")
    for message in ERRORS:
        print(f"ERROR: {message}")
    if ERRORS:
        print(f"FAILED: {len(ERRORS)} error(s), {len(WARNINGS)} warning(s).")
        return 1
    print(f"PASSED: no static structure errors ({len(WARNINGS)} warning(s)).")
    print("NOTE: This check does not parse GDScript with Godot, run scenes, or export an Android APK.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
