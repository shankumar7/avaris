#!/usr/bin/env bash
# Usage: play.sh game.apk steps-file launch-arguments-file output-folder [android-api-level] [graphics-mode]
# Steps, separated by semicolons: wait SECONDS | tap X Y | drag X1 Y1 X2 Y2 MILLISECONDS | key CODE | shot NAME | restart
#        net (shows whether the emulator and the game can use the network)
#        update (installs the game over the older version in $BEFORE and starts it)
#        level ID (stores a journey that stands in that level, starts anew and touches Continue)
#        gate ID (the same, with every puzzle solved, in front of the lit ring)
#        found ID (the same, and everything in the level is found)
#        at ID X,Y,Z PUZZLE (every puzzle but this one is solved, standing there)
set -uo pipefail
apk=$1; steps=$2; launch=$(cat "$3"); out=$4
package=com.shankumar7.avaris
image="system-images;android-${5:-35};google_apis;x86_64"   # These also run apps made for ARM phones.
sdk=${ANDROID_HOME:-/usr/local/lib/android/sdk}
export PATH="$sdk/cmdline-tools/latest/bin:$sdk/platform-tools:$sdk/emulator:$PATH"
export ANDROID_AVD_HOME="$HOME/.android/avd"
mkdir -p "$out" "$ANDROID_AVD_HOME"
adb() { timeout "${limit:-60}" "$sdk/platform-tools/adb" "$@"; }   # Nothing may hang.

echo 'KERNEL=="kvm", GROUP="kvm", MODE="0666", OPTIONS+="static_node=kvm"' | sudo tee /etc/udev/rules.d/99-kvm4all.rules >/dev/null
sudo udevadm control --reload-rules; sudo udevadm trigger --name-match=kvm
yes | sdkmanager --install "$image" emulator platform-tools > "$out/sdk.txt" 2>&1
echo no | avdmanager create avd -n phone -k "$image" -d pixel_4 --force >> "$out/sdk.txt" 2>&1
emulator -avd phone -no-window -no-audio -no-boot-anim -no-snapshot -gpu "${6:-swangle_indirect}" -memory 4096 -cores 4 > "$out/emulator.txt" 2>&1 &
limit=120 adb wait-for-device || { echo "The emulator did not start:"; cat "$out/emulator.txt"; exit 1; }
for _ in $(seq 80); do [ "$(adb shell getprop sys.boot_completed | tr -d '\r')" = 1 ] && break; sleep 3; done
adb shell getprop ro.product.cpu.abilist
adb shell settings put system accelerometer_rotation 0
adb shell settings put system user_rotation 1
adb shell settings put global window_animation_scale 0
adb shell settings put secure immersive_mode_confirmations confirmed   # Its notice would cover the game.
adb shell wm size 720x1520
adb root; sleep 3; limit=60 adb wait-for-device
adb logcat -G 16M; adb logcat -c
limit=240 adb install -r "${BEFORE:-$apk}" || exit 1

start() {
  if [ -n "$launch" ]; then adb shell am start -W -n "$activity" -e unity "'$launch'"; else adb shell am start -W -n "$activity"; fi
}
# A save with every level open. The checksum is the one SaveCodec makes.
stand_in() {
  python3 - "$@" > "$out/slot_0.json" <<'PY'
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
  local folder=/storage/emulated/0/Android/data/$package/files/saves
  adb shell am force-stop "$package"; adb shell rm -rf "$folder"; adb shell mkdir -p "$folder"
  adb push "$out/slot_0.json" "$folder/slot_0.json"; adb shell chmod -R 777 "$folder"
  start; sleep 26; adb shell input tap 300 229
}
activity=$(adb shell cmd package resolve-activity --brief "$package" | tail -1 | tr -d '\r')
echo "activity $activity"; start
tr ';' '\n' < "$steps" | while read -r what a b c d e; do
  case $what in
    '') ;;
    wait) sleep "$a" ;;
    tap) adb shell input tap "$a" "$b" < /dev/null ;;
    drag) adb shell input swipe "$a" "$b" "$c" "$d" "${e:-400}" < /dev/null ;;
    key) adb shell input keyevent "$a" < /dev/null ;;
    shot) adb exec-out screencap -p < /dev/null > "$out/$a.png" ;;
    restart) adb shell am force-stop "$package" < /dev/null; start < /dev/null ;;
    net)
      adb shell dumpsys package "$package" < /dev/null | grep "permission.INTERNET" | sort -u
      adb shell ping -c 2 -W 5 raw.githubusercontent.com < /dev/null | head -4
      adb shell dumpsys connectivity < /dev/null | grep -oE "NetworkAgentInfo\{.{0,60}|IS_VALIDATED|everValidated.{0,8}" | sort | uniq -c | head ;;
    update)
      adb shell am force-stop "$package" < /dev/null
      limit=240 adb install -r "$apk" < /dev/null && echo "updated to $(adb shell dumpsys package "$package" < /dev/null | grep -m1 -o 'versionName=[0-9.]*')"
      start < /dev/null ;;
    level) stand_in "$a" < /dev/null ;;
    gate) stand_in "$a" lit < /dev/null ;;
    found) stand_in "$a" found < /dev/null ;;
    at) stand_in "$a" at "$b" "$c" < /dev/null ;;
    *) echo "unknown step: $what" ;;
  esac
done
adb logcat -d -v time > "$out/log.txt"
adb shell dumpsys meminfo "$package" > "$out/memory.txt"
adb shell pidof "$package" > /dev/null && echo "still running" || echo "NOT RUNNING ANY MORE"
grep -E " (E|F|W|I)/(Unity|CRASH|AndroidRuntime|libc|DEBUG)" "$out/log.txt" | tail -150
adb emu kill || true
