#!/usr/bin/env bash
# Capture the GL terrain views from a Release build. Set GL_REFERENCE_DIR to
# a prior capture directory to check the first run of each view pixel by pixel.
# Usage: scripts/gl-compare.sh OUT_DIR [meadow wood-dusk cave torches shore under village grass]
# GL_RUNS repeats each capture for timings. GL_QUALITY defaults to high.
set -euo pipefail
OUT="$1"; shift
VIEWS=("$@"); [ "${#VIEWS[@]}" -gt 0 ] || VIEWS=(meadow wood-dusk cave torches shore under village grass)
RUNS="${GL_RUNS:-1}"
QUALITY="${GL_QUALITY:-high}"
REPO="$(cd "$(dirname "$0")/.." && pwd)"
BIN="${GAME_BIN:-$REPO/src/Vocaterra.Game/bin/Release/net10.0/Vocaterra.Game}"
export DISPLAY="${DISPLAY:-:0}"
export VOCATERRA_MODELS_DIR="${VOCATERRA_MODELS_DIR:-$HOME/.local/share/vocaterra/models}"
mkdir -p "$OUT"

# The options and the steps of a view: world, hour, extra options, steps.
view_options() {
  case "$1" in
    meadow) echo "--time 13 --grass 0 --teleport 380,217 --look 90,-6 --wait 3" ;;
    wood-dusk) echo "--world valley --time 21 --grass 0 --teleport 196,206 --look 100,-3 --wait 3" ;;
    cave) echo "--time 13 --grass 0 --teleport-to 468,62,153 --look 340,-4 --wait 3" ;; # the cave's landing, B12's darkening under the open sky (a scripted --place of torches there stalls the run since B21: see the report)
    torches) echo "--world valley --time 0 --grass 0 --teleport 266,223 --look 80,2 --wait 3" ;; # the village street at midnight: the lit pieces of the torch posts and lanterns, and their glow
    shore) echo "--world valley --time 13 --grass 0 --teleport 258,106 --look 180,-12 --wait 3" ;;
    under) echo "--world valley --time 13 --grass 0 --teleport-to 262,88,136 --look 0,-10 --wait 3" ;;
    village) echo "--world valley --time 13 --grass 0 --teleport 266,223 --look 80,2 --wait 3" ;;
    grass) echo "--time 13 --grass 60 --teleport 380,217 --look 90,-14 --wait 3" ;;
    *) echo "unknown view $1" >&2; return 1 ;;
  esac
}

for view in "${VIEWS[@]}"; do
  options="$(view_options "$view")" || exit 2
  for run in $(seq 1 "$RUNS"); do
    picture="$OUT/$view-gl-run$run.png"
    log="$OUT/$view-gl-run$run.stdout.txt"
    work="$(mktemp -d)"
    trap 'rm -rf "$work"' EXIT
    # shellcheck disable=SC2086
    "$REPO/scripts/limited.sh" timeout "${GL_TIMEOUT:-600}" "$BIN" --session-dir "$work/session" --seed 42 --mute --needs off --pass open --quality "$QUALITY" --size 1280x720 --stream-stats $options --screenshot "$picture" --frames 240 > "$log" 2>&1 || { tail -20 "$log"; exit 1; }
    rm -rf "$work"
    trap - EXIT
    echo "$view run $run"
    grep -E "chunk passes|gl: the last frame" "$log"
  done
  cp "$OUT/$view-gl-run1.png" "$OUT/$view-gl.png"
  if [[ -n "${GL_REFERENCE_DIR:-}" ]]; then
    python3 -I "$REPO/scripts/gl-compare-images.py" "$GL_REFERENCE_DIR/$view-gl.png" "$OUT/$view-gl.png" "$OUT/$view-diff.png"
  fi
done
