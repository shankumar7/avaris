#!/usr/bin/env bash
# Usage: play.sh game.zip steps-file level output-folder        (on a Mac)
# Steps, separated by semicolons: wait SECONDS | click X Y | double X Y | drag X1 Y1 X2 Y2 | hold KEY SECONDS | key NAME | shot NAME
#        level ID (stores a journey that stands in that level, starts anew and presses Continue)
#        gate ID (the same, with every puzzle solved, in front of the lit ring)
#        found ID (the same, and everything in the level is found)
#        at ID X,Y,Z PUZZLE (every puzzle but this one is solved, standing there)
set -uo pipefail
zip=$1; steps=$2; level=$3; out=$4
mkdir -p "$out" game && ditto -x -k "$zip" game
ls -la game; app=$(find game -maxdepth 3 -name "*.app" | head -1); echo "app: $app"
[ -n "$app" ] || exit 1
binary=$(find "$app/Contents/MacOS" -type f | head -1)
echo "--- what it is"; ls -l "$binary"; lipo -archs "$binary"; plutil -p "$app/Contents/Info.plist" | grep -E "Identifier|ShortVersion|MinimumSystem|BundleName"
echo "--- signature"; codesign -dv "$app" 2>&1 | grep -E "Signature|Identifier|flags|not signed"; codesign --verify --deep --strict "$app" 2>&1 | head -5; spctl -a -vv "$app" 2>&1 | head -3
chmod +x "$binary"   # In case the archive has lost it.
brew install -q cliclick > /dev/null 2>&1
saves="$HOME/Library/Application Support/Avaris/Avaris/saves"; mkdir -p "$saves"
stand_in() {
python3 - "$@" > "$saves/slot_0.json" <<'PY'
import hashlib, json, sys
levels = ["1-1", "1-2", "1-3", "1-4", "1-5", "1-6", "2-1", "2-2", "2-3", "2-4", "2-5", "2-6"]
save = {"Level": sys.argv[1], "Unlocked": levels, "UpdatedUtc": 1}
if len(sys.argv) > 2:
    gate = json.load(open("Tools/gates.json"))[sys.argv[1]]
    x, y, z = map(float, sys.argv[3].split(",")) if sys.argv[2] == "at" else gate["at"]
    ahead = sys.argv[4] if sys.argv[2] == "at" else None
    save["Levels"] = {sys.argv[1]: {"Puzzles": {name: {"Solved": True} for name in gate["puzzles"] if name != ahead}, "Player": {"X": x, "Y": y, "Z": z}}}
    if sys.argv[2] == "found":
        save.update(Stories=gate["stories"], Artifacts=gate["items"], Inventory=gate["items"])
payload = json.dumps(save)
print(json.dumps({"format": "avaris-save", "version": 1, "checksum": hashlib.sha256(payload.encode()).hexdigest(), "payload": payload}))
PY
}
runs=0
start() { runs=$((runs + 1)); "$binary" -logFile "$out/log$runs.txt" < /dev/null & echo $! > game.pid; sleep "$1"; }
stand_in "$level"; echo "--- starting"; start 20; osascript -e 'tell application "Finder" to get bounds of window of desktop'
tr ';' '\n' < "$steps" | while read -r what a b c d; do
  case $what in
    '') ;;
    wait) sleep "$a" ;;
    click) cliclick -w 60 "c:$a,$b" < /dev/null ;;
    double) cliclick -w 60 "c:$a,$b" w:120 "c:$a,$b" < /dev/null ;;
    drag) cliclick -w 40 -e 30 "dd:$a,$b" "dm:$c,$d" "du:$c,$d" < /dev/null ;;
    hold) osascript -e "tell application \"System Events\"" -e "key down \"$a\"" -e "delay $b" -e "key up \"$a\"" -e "end tell" < /dev/null ;;
    key) cliclick "kp:$a" < /dev/null ;;
    level|gate|found|at) kill "$(cat game.pid)"; sleep 2; if [ "$what" = gate ]; then stand_in "$a" lit; elif [ "$what" = found ]; then stand_in "$a" found; elif [ "$what" = at ]; then stand_in "$a" at "$b" "$c"; else stand_in "$a"; fi; start 9; cliclick -w 60 c:335,248 < /dev/null ;;
    shot) screencapture -x "$out/$a.png" < /dev/null ;;
    *) echo "unknown step: $what" ;;
  esac
done
game=$(cat game.pid)
kill -0 $game 2>/dev/null && echo "still running" || echo "NOT RUNNING ANY MORE"
grep -iE "exception|error|crash" "$out"/log*.txt | sort | uniq -c | head -30
kill $game 2>/dev/null; true
