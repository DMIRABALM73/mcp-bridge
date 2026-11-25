#!/usr/bin/env bash
# Create specs/NNN-<name>/ from the templates. Usage: scripts/new-feature.sh short-name
set -euo pipefail
name="${1:?usage: new-feature.sh short-name}"
root="$(cd "$(dirname "$0")/.." && pwd)"
last=$(ls -d "$root"/specs/[0-9][0-9][0-9]-* 2>/dev/null | sed -E 's#.*/([0-9]{3})-.*#\1#' | sort -n | tail -1)
next=$(printf "%03d" $(( 10#${last:-0} + 1 )))
dir="$root/specs/$next-$name"
mkdir -p "$dir/contracts" "$dir/checklists"
cp "$root/.specify/templates/spec-template.md"  "$dir/spec.md"
cp "$root/.specify/templates/plan-template.md"  "$dir/plan.md"
cp "$root/.specify/templates/tasks-template.md" "$dir/tasks.md"
cp "$root/.specify/templates/checklist-template.md" "$dir/checklists/requirements.md"
sed -i.bak "s/NNN-short-name/$next-$name/; s/NNN/$next/g" "$dir"/*.md && rm -f "$dir"/*.bak
echo "$dir"
