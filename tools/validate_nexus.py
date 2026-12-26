#!/usr/bin/env python3
"""Static repository checks for NEXUS. This does not compile or run Unity code."""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "UnityProject" / "Assets"
errors: list[str] = []
warnings: list[str] = []


def fail(message: str) -> None:
    errors.append(message)


def warn(message: str) -> None:
    warnings.append(message)


def main() -> int:
    if not ASSETS.is_dir():
        fail(f"Unity Assets directory not found: {ASSETS}")
        return report()

    asmdef_paths = sorted(ASSETS.rglob("*.asmdef"))
    assembly_names: dict[str, Path] = {}
    parsed_assemblies: list[tuple[Path, dict]] = []

    for path in asmdef_paths:
        try:
            data = json.loads(path.read_text(encoding="utf-8"))
        except (OSError, json.JSONDecodeError) as exc:
            fail(f"Invalid asmdef JSON: {path.relative_to(ROOT)} ({exc})")
            continue

        name = data.get("name")
        if not isinstance(name, str) or not name.strip():
            fail(f"asmdef has no valid assembly name: {path.relative_to(ROOT)}")
            continue
        if name in assembly_names:
            fail(
                f"Duplicate assembly name '{name}': "
                f"{assembly_names[name].relative_to(ROOT)} and {path.relative_to(ROOT)}"
            )
        else:
            assembly_names[name] = path
        parsed_assemblies.append((path, data))

    for path, data in parsed_assemblies:
        for reference in data.get("references", []):
            if not isinstance(reference, str):
                fail(f"Non-string assembly reference in {path.relative_to(ROOT)}")
                continue
            if reference.startswith(("UnityEngine.", "UnityEditor.", "Unity.")):
                continue
            if reference not in assembly_names:
                fail(
                    f"Unresolved assembly reference '{reference}' in "
                    f"{path.relative_to(ROOT)}"
                )

    meta_paths = sorted(ASSETS.rglob("*.meta"))
    guid_to_path: dict[str, Path] = {}
    guid_pattern = re.compile(r"^guid:\\s*([0-9a-fA-F]{32})\\s*$", re.MULTILINE)

    for path in meta_paths:
        try:
            content = path.read_text(encoding="utf-8")
        except OSError as exc:
            fail(f"Cannot read meta file {path.relative_to(ROOT)} ({exc})")
            continue
        match = guid_pattern.search(content)
        if not match:
            fail(f"Missing or malformed GUID: {path.relative_to(ROOT)}")
            continue
        guid = match.group(1).lower()
        if guid in guid_to_path:
            fail(
                f"Duplicate GUID {guid}: {guid_to_path[guid].relative_to(ROOT)} "
                f"and {path.relative_to(ROOT)}"
            )
        else:
            guid_to_path[guid] = path

    unity_assets = sorted(list(ASSETS.rglob("*.cs")) + list(ASSETS.rglob("*.asmdef")))
    for path in unity_assets:
        meta = path.with_name(path.name + ".meta")
        if not meta.is_file():
            fail(f"Missing companion .meta: {meta.relative_to(ROOT)}")

    directive_pattern = re.compile(r"^\\s*#\\s*(if|endif)\\b")
    for path in sorted(ASSETS.rglob("*.cs")):
        stack: list[int] = []
        try:
            lines = path.read_text(encoding="utf-8").splitlines()
        except OSError as exc:
            fail(f"Cannot read C# file {path.relative_to(ROOT)} ({exc})")
            continue
        for line_number, line in enumerate(lines, start=1):
            match = directive_pattern.match(line)
            if not match:
                continue
            directive = match.group(1)
            if directive == "if":
                stack.append(line_number)
            elif not stack:
                fail(f"Unmatched #endif at {path.relative_to(ROOT)}:{line_number}")
            else:
                stack.pop()
        if stack:
            fail(
                f"Unclosed #if at {path.relative_to(ROOT)}:"
                + ", ".join(str(number) for number in stack)
            )

    touch_source = ASSETS / "_NEXUS" / "Input" / "MobileTouchInputSource.cs"
    if touch_source.is_file():
        source = touch_source.read_text(encoding="utf-8")
        if "UnityEngine.Input" not in source:
            fail("MobileTouchInputSource no longer shows the expected Legacy Input API.")
        for doc in (ROOT / "GEMINI_REVIEW.md", ROOT / "GEMINI_UNITY_TASK.md"):
            if not doc.is_file() or "Legacy Input" not in doc.read_text(encoding="utf-8"):
                fail(f"Collaboration document does not explain Legacy Input: {doc.relative_to(ROOT)}")

    manifest = ROOT / "UnityProject" / "Packages" / "manifest.json"
    project_version = ROOT / "UnityProject" / "ProjectSettings" / "ProjectVersion.txt"
    if not manifest.is_file() or not project_version.is_file():
        warn(
            "Unity project shell is incomplete: Packages/manifest.json and/or "
            "ProjectSettings/ProjectVersion.txt are missing. Unity Editor validation remains blocked."
        )
    else:
        try:
            json.loads(manifest.read_text(encoding="utf-8"))
        except (OSError, json.JSONDecodeError) as exc:
            fail(f"Invalid Unity package manifest ({exc})")

    print(f"Checked {len(asmdef_paths)} asmdef files, {len(unity_assets)} C#/asmdef assets, "
          f"and {len(meta_paths)} meta files.")
    return report()


def report() -> int:
    for message in warnings:
        print(f"WARNING: {message}")
    for message in errors:
        print(f"ERROR: {message}")
    if errors:
        print(f"FAILED: {len(errors)} error(s), {len(warnings)} warning(s).")
        return 1
    print(f"PASSED: no static integrity errors ({len(warnings)} warning(s)).")
    print("NOTE: This check does not compile C# or validate a Unity scene/build.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
