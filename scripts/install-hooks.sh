#!/usr/bin/env sh
set -eu

REPO_ROOT="$(git rev-parse --show-toplevel)"
chmod +x "$REPO_ROOT/.githooks/pre-commit" "$REPO_ROOT/scripts/lint.py" "$REPO_ROOT/scripts/install-hooks.sh"
git -C "$REPO_ROOT" config core.hooksPath .githooks
echo "[tilika] Git hooks enabled (core.hooksPath=.githooks)."
