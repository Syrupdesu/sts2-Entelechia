#!/usr/bin/env bash
# 把录像的一段拼成一张联系表。用法: tests/sheet.sh raw.avi 输出.png 起始帧 间隔 列x行 [裁剪 w:h:x:y] [每格宽]
set -euo pipefail
IFS=x read -r C R <<< "$5"; N=$((C*R)); CROP="${6:-1500:760:230:110}"; W="${7:-640}"
ffmpeg -v error -y -ss "$(awk "BEGIN{print $3/60}")" -i "$1" -vf "select='not(mod(n,$4))',crop=$CROP,scale=$W:-1,tile=${C}x${R}:padding=4" -frames:v 1 "$2"
