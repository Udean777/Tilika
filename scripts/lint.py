#!/usr/bin/env python3
"""Static check & lint script for Tilika (local pre-commit & GitHub Actions PR CI).

Uses only Python 3 standard library so it runs fast with zero external installs
on both macOS developer machines and Ubuntu GitHub Actions runners.
"""

from __future__ import annotations

import argparse
import json
import os
import re
import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parent.parent
UNITY_DIR = REPO_ROOT / "unity"
PROJECT_ASSETS = UNITY_DIR / "Assets" / "_Project"
COMPONENTS_JSON = PROJECT_ASSETS / "Resources" / "Data" / "laptop_components.json"
PROJECT_VERSION_TXT = UNITY_DIR / "ProjectSettings" / "ProjectVersion.txt"

EXPECTED_UNITY_VERSION = "6000.6.9f1"
EXPECTED_COMPONENT_IDS = [
    "Processor",
    "RAM",
    "Storage",
    "Battery",
    "Mainboard",
    "Cooling",
    "LCD",
    "KeyboardIO",
]
REQUIRED_COMPONENT_FIELDS = [
    "id",
    "name",
    "category",
    "function",
    "maintenance",
    "damageSymptoms",
    "references",
]
REQUIRED_SCENES = [
    "unity/Assets/_Project/Scenes/01_MainMenu.unity",
    "unity/Assets/_Project/Scenes/02_AR_Markerless.unity",
    "unity/Assets/_Project/Scenes/03_AR_ScanMitra.unity",
]

FORBIDDEN_SDK_PATTERNS = [
    (re.compile(r"\busing\s+Vuforia\b|\bVuforia\.", re.IGNORECASE), "Vuforia SDK is forbidden by AGENTS.md"),
    (re.compile(r"\busing\s+Wikitude\b|\bWikitude\.", re.IGNORECASE), "Wikitude SDK is forbidden by AGENTS.md"),
]

CONFLICT_MARKER_RE = re.compile(r"^(<<<<<<< |=======$|>>>>>>> )", re.MULTILINE)

FORBIDDEN_FILE_PATTERNS = [
    re.compile(r"\.(apk|aab|keystore|jks|pem|p12|ulf)$", re.IGNORECASE),
    re.compile(r"(^|/)(keystore\.properties|local\.properties|\.env(\..+)?)$", re.IGNORECASE),
    re.compile(r"(^|/)~\$.*\.(docx|doc|xlsx|pptx)$", re.IGNORECASE),
]

ALLOWED_ENV_EXAMPLES = {".env.example"}
MAX_FILE_SIZE_BYTES = 25 * 1024 * 1024  # 25 MB


def git_staged_files() -> list[Path]:
    result = subprocess.run(
        ["git", "diff", "--cached", "--name-only", "--diff-filter=ACM"],
        cwd=REPO_ROOT,
        capture_output=True,
        text=True,
        check=False,
    )
    if result.returncode != 0:
        return []
    files: list[Path] = []
    for line in result.stdout.splitlines():
        line = line.strip()
        if line:
            p = REPO_ROOT / line
            if p.exists():
                files.append(p)
    return files


def check_unity_version(errors: list[str]) -> None:
    if not PROJECT_VERSION_TXT.exists():
        errors.append(f"Missing Unity ProjectVersion.txt: {PROJECT_VERSION_TXT.relative_to(REPO_ROOT)}")
        return
    content = PROJECT_VERSION_TXT.read_text(encoding="utf-8", errors="replace")
    if EXPECTED_UNITY_VERSION not in content:
        errors.append(
            f"Unity version mismatch in {PROJECT_VERSION_TXT.relative_to(REPO_ROOT)}: "
            f"expected '{EXPECTED_UNITY_VERSION}'"
        )


def check_required_scenes(errors: list[str]) -> None:
    for rel in REQUIRED_SCENES:
        if not (REPO_ROOT / rel).exists():
            errors.append(f"Missing required Unity scene: {rel}")


def check_json_files(errors: list[str]) -> None:
    if not COMPONENTS_JSON.exists():
        errors.append(f"Missing required data file: {COMPONENTS_JSON.relative_to(REPO_ROOT)}")
        return

    for json_path in sorted(PROJECT_ASSETS.rglob("*.json")):
        rel = json_path.relative_to(REPO_ROOT)
        try:
            data = json.loads(json_path.read_text(encoding="utf-8"))
        except Exception as exc:
            errors.append(f"Invalid JSON in {rel}: {exc}")
            continue

        if json_path == COMPONENTS_JSON:
            if not isinstance(data, dict) or not isinstance(data.get("components"), list):
                errors.append(f"{rel} must contain a top-level 'components' list")
                continue
            components = data["components"]
            found_ids: list[str] = []
            for idx, item in enumerate(components):
                if not isinstance(item, dict):
                    errors.append(f"{rel}: components[{idx}] must be an object")
                    continue
                for field in REQUIRED_COMPONENT_FIELDS:
                    val = item.get(field)
                    if val is None or val == "" or val == []:
                        errors.append(f"{rel}: component '{item.get('id', idx)}' missing/empty field '{field}'")
                cid = item.get("id")
                if isinstance(cid, str):
                    found_ids.append(cid)
            missing_ids = [cid for cid in EXPECTED_COMPONENT_IDS if cid not in found_ids]
            if missing_ids:
                errors.append(f"{rel}: missing required component IDs: {', '.join(missing_ids)}")


def check_unity_meta_consistency(errors: list[str]) -> None:
    if not PROJECT_ASSETS.exists():
        errors.append(f"Missing Unity _Project folder: {PROJECT_ASSETS.relative_to(REPO_ROOT)}")
        return

    for path in sorted(PROJECT_ASSETS.rglob("*")):
        name = path.name
        if name.startswith(".") or name.endswith("~"):
            continue
        rel = path.relative_to(REPO_ROOT)
        if name.endswith(".meta"):
            asset_path = path.with_name(name[:-5])
            if not asset_path.exists():
                errors.append(f"Orphaned Unity .meta file (target missing): {rel}")
        else:
            meta_path = path.with_name(name + ".meta")
            if not meta_path.exists():
                errors.append(f"Missing Unity .meta file for: {rel}")


def check_csharp_scripts(errors: list[str], target_files: list[Path] | None) -> None:
    scripts_dir = PROJECT_ASSETS / "Scripts"
    if not scripts_dir.exists():
        errors.append(f"Missing Scripts directory: {scripts_dir.relative_to(REPO_ROOT)}")
        return

    if target_files is not None:
        cs_files = [p for p in target_files if p.suffix == ".cs" and scripts_dir in p.parents]
    else:
        cs_files = sorted(scripts_dir.rglob("*.cs"))

    for cs_path in cs_files:
        rel = cs_path.relative_to(REPO_ROOT)
        try:
            text = cs_path.read_text(encoding="utf-8")
        except UnicodeDecodeError as exc:
            errors.append(f"Non-UTF-8 C# file {rel}: {exc}")
            continue

        if CONFLICT_MARKER_RE.search(text):
            errors.append(f"Git merge conflict marker found in {rel}")

        for pattern, reason in FORBIDDEN_SDK_PATTERNS:
            if pattern.search(text):
                errors.append(f"{rel}: {reason}")

        # Basic brace balance check (stripping line/block comments and string literals)
        stripped = re.sub(r"//.*?$", "", text, flags=re.MULTILINE)
        stripped = re.sub(r"/\*.*?\*/", "", stripped, flags=re.DOTALL)
        stripped = re.sub(r'"(?:\\.|[^"\\])*"', '""', stripped)
        stripped = re.sub(r"'(?:\\.|[^'\\])*'", "''", stripped)
        if stripped.count("{") != stripped.count("}"):
            errors.append(
                f"{rel}: unbalanced curly braces ({{={stripped.count('{')}, }}={stripped.count('}')})"
            )


def check_forbidden_and_large_files(errors: list[str], staged_only: bool) -> None:
    if staged_only:
        candidates = git_staged_files()
    else:
        result = subprocess.run(
            ["git", "ls-files"],
            cwd=REPO_ROOT,
            capture_output=True,
            text=True,
            check=False,
        )
        candidates = [
            REPO_ROOT / line.strip()
            for line in result.stdout.splitlines()
            if line.strip() and (REPO_ROOT / line.strip()).exists()
        ]

    for path in candidates:
        rel = path.relative_to(REPO_ROOT).as_posix()
        if path.name in ALLOWED_ENV_EXAMPLES:
            continue
        for pat in FORBIDDEN_FILE_PATTERNS:
            if pat.search(rel):
                errors.append(f"Forbidden build/secret/lock file tracked or staged: {rel}")
                break
        try:
            size = path.stat().st_size
            if size > MAX_FILE_SIZE_BYTES:
                mb = size / (1024 * 1024)
                errors.append(f"File exceeds {MAX_FILE_SIZE_BYTES // (1024 * 1024)} MB limit ({mb:.1f} MB): {rel}")
        except OSError:
            pass


def check_workflows(errors: list[str]) -> None:
    workflows_dir = REPO_ROOT / ".github" / "workflows"
    if not workflows_dir.exists():
        return
    try:
        import yaml  # type: ignore
    except ImportError:
        yaml = None

    for wf in sorted(workflows_dir.glob("*.yml")) + sorted(workflows_dir.glob("*.yaml")):
        rel = wf.relative_to(REPO_ROOT)
        text = wf.read_text(encoding="utf-8")
        if CONFLICT_MARKER_RE.search(text):
            errors.append(f"Git merge conflict marker found in {rel}")
        if yaml is not None:
            try:
                yaml.safe_load(text)
            except Exception as exc:
                errors.append(f"Invalid YAML in {rel}: {exc}")


def main() -> int:
    parser = argparse.ArgumentParser(description="Tilika project check & lint")
    parser.add_argument(
        "--staged",
        action="store_true",
        help="Optimize file-level checks for staged files (used by pre-commit hook)",
    )
    args = parser.parse_args()

    errors: list[str] = []
    staged_files = git_staged_files() if args.staged else None

    check_unity_version(errors)
    check_required_scenes(errors)
    check_json_files(errors)
    check_unity_meta_consistency(errors)
    check_csharp_scripts(errors, staged_files)
    check_forbidden_and_large_files(errors, staged_only=args.staged)
    check_workflows(errors)

    if errors:
        print(f"[tilika-lint] FAILED with {len(errors)} issue(s):", file=sys.stderr)
        for err in errors:
            print(f"  - {err}", file=sys.stderr)
        return 1

    mode = "pre-commit (staged)" if args.staged else "full repository"
    print(f"[tilika-lint] OK ({mode}) — all checks passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
