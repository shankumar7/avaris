#!/usr/bin/env bash
# Plays the clips named in CLIPS with the build in game/ and leaves one film per clip in result/.
# SIZE is the size of the pictures, EVERY keeps only every so many, EXTRA are more arguments for the player.
set -euo pipefail
mkdir -p result film
player=$(find game -name '*.exe' ! -name 'UnityCrashHandler*' | head -1)
files=""
for clip in $CLIPS; do files="$files,$(cygpath -w "Tools/Film/clips/$clip.clip")"; done
start=$SECONDS
# WARP is the renderer that Windows has for machines without a graphics card.
code=0
timeout 80m "$player" -screen-fullscreen 0 -screen-width 320 -screen-height 180 -force-d3d11 -force-driver-type-warp -logFile "$(cygpath -w result/log.txt)" \
  -film "${files#,}" -film-out "$(cygpath -w film)" -film-size "$SIZE" -film-every "$EVERY" ${EXTRA:-} || code=$?
echo "The player ended with $code after $((SECONDS - start)) s"
grep -E "^Film:|Exception|Renderer:" result/log.txt || true
ffmpeg=$(python -c "import imageio_ffmpeg; print(imageio_ffmpeg.get_ffmpeg_exe())" | tr -d '\r')
for folder in film/*/; do
  name=$(basename "$folder")
  count=$(ls "$folder" | grep -c '\.jpg$' || true)
  echo "$name: $count pictures"
  if [ "$count" = 0 ]; then continue; fi
  if [ "$EVERY" = 1 ]; then
    # Nearly lossless, because it is cut and encoded once more afterwards.
    "$ffmpeg" -v error -y -framerate 30 -i "$folder/%05d.jpg" -c:v libx264 -preset slow -crf 10 -pix_fmt yuv420p "result/$name.mp4"
  else
    mkdir -p "result/$name" && cp "$folder"/*.jpg "result/$name/"
  fi
  if [ -f "$folder/sounds.txt" ]; then cp "$folder/sounds.txt" "result/$name.sounds.txt"; fi
done
cp film/*.f32 result/ 2>/dev/null || true
exit "$code"
