#!/usr/bin/env bash
# 依次跑一批测试；要同时跑多个用 tests/par.sh。用法: tests/suite.sh 名字... ；名字见下面的 case
cd "$(dirname "$0")/.."; [[ -f local.env ]] && . ./local.env
export WORK="${WORK:-${TEST_DIR:?见 local.env.example}}"; L="${LOCK:-${GAME_LOCK:-$WORK/lock}}"; mkdir -p "$WORK"; KEEP="${KEEP:-$WORK/keep}"
U="$WORK/prefix/pfx/drive_c/users/steamuser/AppData/Roaming/SlayTheSpire2"
t() { n=$1; shift; pgrep -af 'VRChat.exe|SlayTheSpire2.exe' | grep -v -- '--en-test=\|--fx-show=\|pgrep' | grep -q . && { echo "### $n 没跑：有别的游戏在运行"; return; }
  echo "### $n"; rm -f "$U"/en_*.png; "$@" 2>&1 | grep -v '已杀死\|save.backup\|rules .* done'; mkdir -p "$KEEP/$n"; cp "$U"/en_*.png "$U/logs/godot.log" "$KEEP/$n/" 2>/dev/null; sleep 2; }
r() { flock -o $L tests/run.sh "$@"; }
for x; do case $x in
  zhs1) HEADLESS=1 SPEED=8 TMO=120 EXTRA=--en-instant t $x r scenario SEED1 zhs;;
  foes3) HEADLESS=1 SPEED=8 TMO=120 EXTRA="--en-instant --en-foes=3" t $x r scenario SEED1 zhs;;
  eng) ALL_MODS=1 HEADLESS=1 SPEED=8 TMO=150 EXTRA=--en-instant t $x r scenario SEED2 eng;;
  look_zhs|look_eng) SPEED=4 TMO=120 t $x r look SEED1 ${x#look_};;
  cover) HEADLESS=1 SPEED=8 TMO=120 EXTRA=--en-instant t $x r cover SEED1 zhs;;
  dump) ALL_MODS=1 HEADLESS=1 SPEED=4 TMO=90 t $x r dump SEED1 zhs;;
  arena) ALL_MODS=1 HEADLESS=1 SPEED=8 EXTRA="--en-instant --en-char=$CHAR --en-jobs=Z:$JOBS ${ARENA:-}" t $x r arena SEED1 zhs;;
  victory) HEADLESS=1 SPEED=4 TMO=60 t $x r victory SEED1 zhs;;
  nofx) HEADLESS=1 SPEED=8 TMO=120 EXTRA="--en-instant --en-nofx" t $x r scenario SEED1 zhs;;
  ending|model|chibi|effects|select) SPEED=1 TMO=120 t $x r $x SEED1 zhs;;
  settings) ALL_MODS=1 SPEED=1 TMO=90 t $x r settings SEED1 zhs;;
  over*) SPEED=1 TMO=60 EXTRA="--en-room=${x#over_}" t $x r over SEED1 zhs;;
  RUN*) HEADLESS=1 SPEED=8 TMO=900 EXTRA=--en-instant t $x r run $x zhs;;
esac; done
