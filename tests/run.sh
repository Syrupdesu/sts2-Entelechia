#!/usr/bin/env bash
# 在隔离的 Wine 前缀与隔离的游戏目录里跑测试，不接触真实存档、Steam 或 mods 目录。
# 用法: tests/run.sh <scenario|run> [seed] [lang]
set -euo pipefail
cd "$(dirname "$0")/.."
[[ -f local.env ]] && . ./local.env
SRC="${GAME_DIR:?见 local.env.example}"; WORK="${WORK:?set WORK to a temp dir}"
PROTON="${PROTON:-$HOME/.local/share/Steam/steamapps/common/Proton - Experimental/proton}"
MODE="$1"; SEED="${2:-SEED1}"; LANG_="${3:-zhs}"; G="$WORK/game"; P="$WORK/prefix"
mkdir -p "$G/mods" "$P"
shopt -s extglob; SKIP="@(mods|*.cache${SKIP_FILES:+|$SKIP_FILES})"
for f in "$SRC"/*; do b="$(basename "$f")"; [[ "$b" == $SKIP ]] || ln -sfn "$f" "$G/$b"; done
rm -rf "$G/mods"; mkdir -p "$G/mods"; cp -r "$SRC/mods/BaseLib" "$G/mods/BaseLib"
# ALL_MODS=1：连同本机已安装的其他 mod 一起加载，测兼容性（复制，因为有的 mod 会往自己目录写文件）
if [[ -n "${ALL_MODS:-}" ]]; then for m in "$SRC"/mods/*; do b="$(basename "$m")"; [[ "$b" == Entelechia || "$b" == BaseLib || " ${SKIP_MODS:-} " == *" $b "* ]] || cp -r "$m" "$G/mods/$b"; done; fi
rm -rf "$G/mods/Entelechia" "$G/mods/EntelechiaTests"; mkdir -p "$G/mods/EntelechiaTests"; cp -r dist/Entelechia "$G/mods/"
cp tests/Harness/bin/Release/net9.0/EntelechiaTests.dll tests/Harness/EntelechiaTests.json "$G/mods/EntelechiaTests/"
# 先单独执行: dotnet build tests/Harness -c Release
U="$P/pfx/drive_c/users/steamuser/AppData/Roaming/SlayTheSpire2/default/1"; mkdir -p "$U"
cat > "$U/settings.save" <<J
{"schema_version":8,"language":"$LANG_","fullscreen":false,"fps_limit":60,"skip_intro_logo":true,"seen_ea_disclaimer":true,"volume_master":0,"vsync":"off","aspect_ratio":"sixteen_by_nine","window_size":{"X":1920,"Y":1080},"mod_settings":{"mods_enabled":true,"mod_list":[]}}
J
export STEAM_COMPAT_DATA_PATH="$P" STEAM_COMPAT_CLIENT_INSTALL_PATH="$HOME/.local/share/Steam" SteamAppId=0 PROTON_LOG=0
cd "$G"
LOG="$P/pfx/drive_c/users/steamuser/AppData/Roaming/SlayTheSpire2/logs/godot.log"; rm -f "$LOG"
ARGS=(--force-steam=off --en-test="$MODE" --en-seed="$SEED" --en-speed="${SPEED:-4}" ${EXTRA:-})
# HEADLESS=1：不渲染，更快，用于覆盖测试；否则在 gamescope 离屏渲染，可截图
if [[ -n "${HEADLESS:-}" ]]; then CMD=("$PROTON" run "$G/SlayTheSpire2.exe" --headless "${ARGS[@]}")
else CMD=(gamescope --backend headless -W 1920 -H 1080 -- "$PROTON" run "$G/SlayTheSpire2.exe" "${ARGS[@]}"); fi
setsid "${CMD[@]}" > "$WORK/out.log" 2>&1 & PID=$!
END=$((SECONDS + ${TMO:-300}))
while (( SECONDS < END )) && kill -0 $PID 2>/dev/null; do
  grep -qE "\[EN\] RESULT|Quitting game with exit code" "$LOG" 2>/dev/null && { sleep 2; break; }
  sleep 1
done
kill -9 -- -$PID 2>/dev/null || true
WINEPREFIX="$P/pfx" "$(dirname "$PROTON")/files/bin/wineserver" -k 2>/dev/null || true
echo "== $MODE $SEED ${EXTRA:-} (${SECONDS}s)"; grep -E "\[EN\] (FAIL|RESULT|cover|TIMEOUT|rules|cannot)|Run (failed|completed)" "$LOG" | cut -c1-400 | sort | uniq -c | head -40
grep -E "Exception|\[ERROR\]" "$LOG" | grep -v "AsyncTaskMethodBuilder\|TrySetException\|HRESULT" | cut -c1-300 | sort | uniq -c | head -15
