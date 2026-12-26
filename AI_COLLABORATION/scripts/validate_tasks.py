#!/usr/bin/env python3
"""Validate NEXUS task contracts without calling external AI services."""
from __future__ import annotations

import hashlib
import json
import os
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TASK_DIR = ROOT / "AI_COLLABORATION" / "tasks"
REQUIRED = ("task_id", "title", "status", "scope", "deliverables", "acceptance_criteria")
ALLOWED_STATUS = {"DRAFT", "READY_FOR_REVIEW", "IN_PROGRESS", "REVIEWED", "DONE"}


def fail(message: str) -> None:
    print(f"::error::{message}")
    raise SystemExit(1)


def main() -> None:
    prompt = os.environ.get("NEXUS_PROMPT", "").strip()
    if not prompt:
        fail("ورودی prompt خالی است.")
    if len(prompt) > 4000:
        fail("طول prompt نباید بیشتر از 4000 نویسه باشد.")

    if not TASK_DIR.is_dir():
        fail(f"پوشه مأموریت‌ها پیدا نشد: {TASK_DIR.relative_to(ROOT)}")

    files = sorted(TASK_DIR.glob("*.json"))
    if not files:
        fail("هیچ فایل JSON مأموریتی در AI_COLLABORATION/tasks پیدا نشد.")

    seen_ids: set[str] = set()
    errors: list[str] = []
    for path in files:
        try:
            data = json.loads(path.read_text(encoding="utf-8"))
        except (OSError, UnicodeError, json.JSONDecodeError) as exc:
            errors.append(f"{path.name}: JSON نامعتبر یا غیرقابل‌خواندن ({exc})")
            continue

        if not isinstance(data, dict):
            errors.append(f"{path.name}: ریشه JSON باید object باشد.")
            continue

        missing = [key for key in REQUIRED if key not in data]
        if missing:
            errors.append(f"{path.name}: فیلدهای ضروری غایب: {', '.join(missing)}")
            continue

        task_id = data.get("task_id")
        if not isinstance(task_id, str) or not task_id.strip():
            errors.append(f"{path.name}: task_id باید رشته غیرخالی باشد.")
        elif task_id in seen_ids:
            errors.append(f"{path.name}: task_id تکراری است: {task_id}")
        else:
            seen_ids.add(task_id)

        if data.get("status") not in ALLOWED_STATUS:
            errors.append(f"{path.name}: status ناشناخته: {data.get('status')!r}")

        for key in ("scope", "deliverables", "acceptance_criteria"):
            value = data.get(key)
            if not isinstance(value, list) or not value:
                errors.append(f"{path.name}: {key} باید آرایه غیرخالی باشد.")

    summary_path = os.environ.get("GITHUB_STEP_SUMMARY")
    prompt_hash = hashlib.sha256(prompt.encode("utf-8")).hexdigest()
    lines = [
        "## گزارش اعتبارسنجی NEXUS",
        "",
        f"- فایل‌های مأموریت بررسی‌شده: **{len(files)}**",
        f"- طول ورودی prompt: **{len(prompt)} نویسه**",
        f"- SHA-256 ورودی (برای شناسایی بدون چاپ متن): `{prompt_hash}`",
        "- اجرای Gemini API: **انجام نشد**",
        "",
    ]
    if errors:
        lines += ["### خطاها", *[f"- {item}" for item in errors], ""]
    else:
        lines += ["### نتیجه", "تمام فایل‌های مأموریت از نظر ساختار پایه معتبرند.", ""]

    if summary_path:
        with open(summary_path, "a", encoding="utf-8") as summary:
            summary.write("\n".join(lines))

    if errors:
        for error in errors:
            print(f"::error::{error}")
        raise SystemExit(1)

    print(f"اعتبارسنجی موفق: {len(files)} فایل مأموریت بررسی شد.")
    print("متن prompt چاپ یا به سرویس خارجی ارسال نشد.")


if __name__ == "__main__":
    main()
