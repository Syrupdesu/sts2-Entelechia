#!/usr/bin/env bash
# 并行录几段样片，每段用独立的游戏目录和前缀。用法: tests/showpar.sh siphon candle conv
# NOBUILD=1：用现成的 dist，不重新编译
# 一个实例约占 2.5 GB。可用内存低于 NEED（MB）时排队等，不硬开
cd "$(dirname "$0")/.."; . ./local.env; NEED="${NEED:-5500}"
[[ -n "${NOBUILD:-}" ]] || E="$( { ./build.sh; dotnet build tests/Show -c Release -v q -nologo; } 2>&1 | grep -E "error|warning CS" | sort -u | head -12)"
E="${E:-}"; [[ "$E" == *error* ]] && { echo "$E"; echo "编译没过，不录"; exit 1; }; [[ -n "$E" ]] && echo "$E"
i=0; T="$(mktemp -d)"
for m; do
  for _ in $(seq 60); do (( $(free -m | awk 'NR==2{print $NF}') >= NEED )) && break; sleep 2; done
  SLOT=$i NOBUILD=1 tests/show.sh "$m" > "$T/$i" 2>&1 & i=$((i+1)); (( i < $# )) && sleep 4
done; wait; cat "$T"/* | grep -v 已杀死; rm -rf "$T"
