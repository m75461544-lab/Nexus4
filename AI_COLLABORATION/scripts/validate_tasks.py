#!/usr/bin/env python3
"""Dependency-free structural validation for NEXUS AI task packets."""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TASK_DIR = ROOT / "AI_COLLABORATION" / "tasks"
SCHEMA_FILE = ROOT / "AI_COLLABORATION" / "schemas" / "task.schema.json"
STATUSES = {"DRAFT", "READY_FOR_REVIEW", "REVIEWED", "ACCEPTED", "REJECTED", "IMPLEMENTED", "VERIFIED", "BLOCKED"}
OWNERS = {"PROJECT_OWNER", "CHATGPT_LEAD", "EXTERNAL_REVIEWER"}
TEST_STATUSES = {"PASS", "FAIL", "NOT_RUN"}

def fail(path, message):
    print(f"FAIL: {path.relative_to(ROOT)}: {message}")
    raise SystemExit(1)

def main():
    try:
        schema = json.loads(SCHEMA_FILE.read_text(encoding="utf-8"))
    except Exception as exc:
        fail(SCHEMA_FILE, f"schema is not valid JSON: {exc}")
    if schema.get("$schema") != "https://json-schema.org/draft/2020-12/schema":
        fail(SCHEMA_FILE, "unexpected JSON Schema draft")
    task_files = sorted(TASK_DIR.glob("*.json")) if TASK_DIR.exists() else []
    if not task_files:
        print("No task JSON files found; nothing to validate.")
        return
    required = {"task_id", "title", "status", "owner", "target", "scope", "deliverables", "acceptance_criteria"}
    allowed = required | {"base_branch", "out_of_scope", "tests", "security_notes"}
    for path in task_files:
        try:
            task = json.loads(path.read_text(encoding="utf-8"))
        except Exception as exc:
            fail(path, f"invalid JSON: {exc}")
        if not isinstance(task, dict): fail(path, "top-level value must be an object")
        if required - task.keys(): fail(path, f"missing required keys: {', '.join(sorted(required-task.keys()))}")
        if task.keys() - allowed: fail(path, f"unknown keys: {', '.join(sorted(task.keys()-allowed))}")
        if not re.fullmatch(r"NEXUS-[0-9]{3,}", str(task["task_id"])): fail(path, "invalid task_id")
        if not isinstance(task["title"], str) or len(task["title"]) < 5: fail(path, "title must contain at least 5 characters")
        if task["status"] not in STATUSES: fail(path, "invalid status")
        if task["owner"] not in OWNERS: fail(path, "invalid owner")
        target = task["target"]
        if not isinstance(target, dict) or target.get("engine") != "Unity 6.3 LTS" or target.get("platform") != "Android": fail(path, "target must specify Unity 6.3 LTS and Android")
        if set(target) - {"engine", "language", "platform"}: fail(path, "target contains unsupported keys")
        if "language" in target and target["language"] != "C#": fail(path, "target.language must be C#")
        for key in ("scope", "deliverables", "acceptance_criteria"):
            value = task[key]
            if not isinstance(value, list) or not value or not all(isinstance(x, str) and x.strip() for x in value): fail(path, f"{key} must be a non-empty array of strings")
        for key in ("out_of_scope", "security_notes"):
            value = task.get(key, [])
            if not isinstance(value, list) or not all(isinstance(x, str) for x in value): fail(path, f"{key} must be an array of strings")
        tests = task.get("tests", [])
        if not isinstance(tests, list): fail(path, "tests must be an array")
        for test in tests:
            if not isinstance(test, dict) or set(test) - {"name", "status", "evidence"}: fail(path, "test object contains unsupported keys")
            if not isinstance(test.get("name"), str) or not test["name"].strip(): fail(path, "each test requires a name")
            if test.get("status") not in TEST_STATUSES: fail(path, "invalid test status")
            if "evidence" in test and not isinstance(test["evidence"], str): fail(path, "test evidence must be a string")
        print(f"PASS: {path.relative_to(ROOT)}")
    print(f"Validated {len(task_files)} task file(s).")

if __name__ == "__main__":
    main()
