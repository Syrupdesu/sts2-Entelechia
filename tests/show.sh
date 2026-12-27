#!/usr/bin/env bash
# 录卡牌动效的样片。在隔离的游戏目录和 Wine 前缀里跑，不碰真实存档、Steam 和 mods 目录。
# 用法: tests/show.sh [all|siphon|candle|conv|...] ；成片在 $TEST_DIR/show/out/<名字>/
set -euo pipefail
cd "$(dirname "$0")/.."; . ./local.env
PREFIX_FROM="${TEST_DIR:?见 local.env.example}/prefix"; TEST_DIR="$TEST_DIR/show"; mkdir -p "$TEST_DIR"
MODE="${1:-all}"; WORK="$TEST_DIR/${SLOT:-0}"; G="$WORK/game"; P="$WORK/prefix"; OUT="$TEST_DIR/out/$MODE"
PROTON="${PROTON:-$HOME/.local/share/Steam/steamapps/common/Proton - Experimental/proton}"
pgrep -af 'VRChat.exe|SlayTheSpire2.exe' | grep -v -- 'pgrep\|--fx-show=\|--en-test=' | grep -q . && { echo "有游戏在运行，先不录"; exit 2; }
[[ -n "${NOBUILD:-}" ]] || { ./build.sh | grep -E "error|warning CS" | sort -u || true; dotnet build tests/Show -c Release -v q -nologo | grep -E "error" | sort -u || true; }
mkdir -p "$G" "$WORK" "$OUT"; [[ -d "$P" ]] || cp -a --reflink=auto "$PREFIX_FROM" "$P"
shopt -s extglob; SKIP="@(mods|*.cache${SKIP_FILES:+|$SKIP_FILES})"
for f in "$GAME_DIR"/*; do b="$(basename "$f")"; [[ "$b" == $SKIP ]] || ln -sfn "$f" "$G/$b"; done
rm -rf "$G/mods"; mkdir -p "$G/mods/EntelechiaFXShow"
cp -r "$GAME_DIR/mods/BaseLib" dist/Entelechia "$G/mods/"
# 名字里带 allmods：连同本机装的其他模组一起加载，查兼容（复制过去，因为有的模组会往自己目录写文件）
if [[ "$MODE" == *allmods* ]]; then for m in "$GAME_DIR"/mods/*/; do b="$(basename "$m")"; [[ -e "$G/mods/$b" || " ${SKIP_MODS:-} " == *" $b "* ]] || cp -r "$m" "$G/mods/$b"; done; fi
cp tests/Show/bin/Release/net9.0/EntelechiaFXShow.dll tests/Show/EntelechiaFXShow.json "$G/mods/EntelechiaFXShow/"
A="$P/pfx/drive_c/users/steamuser/AppData/Roaming/SlayTheSpire2"; mkdir -p "$A/default/1"
cat > "$A/default/1/settings.save" <<J
{"schema_version":8,"language":"zhs","fullscreen":false,"fps_limit":60,"skip_intro_logo":true,"seen_ea_disclaimer":true,"volume_master":0,"vsync":"off","aspect_ratio":"sixteen_by_nine","window_size":{"X":1920,"Y":1080},"mod_settings":{"mods_enabled":true,"mod_list":[]}}
J
export STEAM_COMPAT_DATA_PATH="$P" STEAM_COMPAT_CLIENT_INSTALL_PATH="$HOME/.local/share/Steam" SteamAppId=0 PROTON_LOG=0
LOG="$A/logs/godot.log"; rm -f "$LOG" "$OUT"/raw.avi; cd "$G"
MOVIE=(--write-movie "Z:$OUT/raw.avi" --fixed-fps 60); [[ "$MODE" == *allmods* ]] && MOVIE=() # 模组多时录像会把启动拖到超时，只截图
rm -f "$A"/fx_*.png
setsid gamescope --backend headless -W 1920 -H 1080 -- "$PROTON" run "$G/SlayTheSpire2.exe" "${MOVIE[@]}" --force-steam=off --fx-show="$MODE" > "$WORK/out.log" 2>&1 & PID=$!
END=$((SECONDS + ${TMO:-420}))
while (( SECONDS < END )) && kill -0 $PID 2>/dev/null; do grep -q "\[FX\].*RESULT" "$LOG" 2>/dev/null && { sleep 3; break; }; sleep 1; done
kill -9 -- -$PID 2>/dev/null || true
WINEPREFIX="$P/pfx" "$(dirname "$PROTON")/files/bin/wineserver" -k 2>/dev/null || true
cp "$LOG" "$OUT/godot.log"; cp "$A"/fx_*.png "$OUT/" 2>/dev/null || true; echo "== $MODE ${SECONDS}s"; grep -E "\[FX\] .*(begin|end|RESULT|cannot)" "$LOG" | cut -c1-600
grep -E "Entelechia.*(rror|Exception)|SHADER ERROR|^ERROR|\[ERROR\]" "$LOG" | grep -v "leaked at exit\|never freed\|still in use at exit\|HRESULT\|save.backup" | cut -c1-400 | sort | uniq -c | head -12 || true
