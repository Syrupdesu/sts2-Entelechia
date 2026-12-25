#!/usr/bin/env bash
# 战斗小人由 src/Character/Model.cs 实时渲染；这里只烘焙火堆、商店、选角用的静止图。需要 dotnet SDK。
# 高清图集 assets/spine/model.png 由 tools/hdatlas.py 从本机的明日方舟生成。
set -euo pipefail
cd "$(dirname "$0")/.."
O=godot/Entelechia/images/model; T="$(mktemp -d)"; trap 'rm -rf "$T"' EXIT
cp "$(ls assets/spine/*.skel | head -1)" "$T/m.skel"; cp assets/spine/model.png "$T/m.png"; cp assets/spine/model.atlas "$T/m.atlas"
dotnet build tools/spinebake -c Release -v q -nologo | grep -E 'error' || true
run() { dotnet tools/spinebake/bin/Release/net10.0/spinebake.dll "$T/m" "$@"; }
# 按两倍大小烘焙，场景里缩回一半（1.1 倍率），高分屏才清楚
run "$T" 2.2 1 rest=Skill_3_Idle:0-1 shop=Skill_2_Loop:0-1; cp "$T"/{rest,shop}.png "$O/"
run "$T" 3.4 1 big=Skill_2_Loop:0-1; cp "$T/big.png" assets/select_model.png
