#!/usr/bin/env bash
# 同时跑多个测试，每个实例用独立的游戏目录和 Wine 前缀。用法: tests/par.sh 名字...
# MAX=最多几个（默认 3）；NEED=开新实例前至少要有多少 MB 可用内存（默认 6500：一个实例约 2200，另留 4 GB 给系统）
cd "$(dirname "$0")/.."; [[ -f local.env ]] && . ./local.env
BASE="${TEST_DIR:?见 local.env.example}"; MAX="${MAX:-3}"; NEED="${NEED:-6500}"; Q="$(mktemp -d)"; export KEEP="$BASE/keep"
i=0; for n; do echo "$n" > "$Q/$(printf %03d $i)"; i=$((i+1)); done
worker() { local w="$BASE"; [[ $1 == 0 ]] || w="$BASE-$1"; mkdir -p "$w"
  [[ -d "$w/prefix" ]] || cp -a --reflink=auto "$BASE/prefix" "$w/prefix"
  while :; do local n; n="$(flock "$Q" bash -c 'f=$(ls "$0" | grep -v out | head -1); [ -n "$f" ] && cat "$0/$f" && rm "$0/$f"' "$Q")"; [[ -n "$n" ]] || return
    # 逐个启动：内存够了才开；开了以后占住锁 15 秒，等它把内存用上，下一个再查
    exec 9> "$BASE/start.lock"; flock 9
    for _ in $(seq 150); do (( $(free -m | awk 'NR==2{print $NF}') >= NEED )) && break; sleep 2; done
    ( sleep 15 ) & exec 9>&-
    WORK="$w" LOCK="$w/lock" tests/suite.sh "$n" > "$Q/out.$n" 2>&1; cat "$Q/out.$n"
  done; }
[[ -d "$BASE/prefix" ]] || { echo 先单独跑一次 suite.sh 建好前缀; exit 1; }
for k in $(seq 0 $((MAX-1))); do worker $k & done; wait; rm -rf "$Q"
