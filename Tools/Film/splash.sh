#!/usr/bin/env bash
# Records the screen while the game starts, for the "Made with Unity" picture that Unity itself shows.
set -euo pipefail
mkdir -p result
powershell -Command "Set-DisplayResolution -Width 1920 -Height 1080 -Force" || true
player=$(find game -name '*.exe' ! -name 'UnityCrashHandler*' | head -1)
ffmpeg=$(python -c "import imageio_ffmpeg; print(imageio_ffmpeg.get_ffmpeg_exe())" | tr -d '\r')
"$ffmpeg" -v error -y -f gdigrab -framerate 30 -draw_mouse 0 -t 40 -i desktop -c:v libx264 -preset ultrafast -crf 8 -pix_fmt yuv420p result/splash.mp4 &
recorder=$!
sleep 3
"$player" -screen-fullscreen 1 -screen-width 1920 -screen-height 1080 -force-d3d11 -force-driver-type-warp -logFile "$(cygpath -w result/log.txt)" &
game=$!
wait "$recorder"
kill "$game" || true
