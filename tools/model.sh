#!/usr/bin/env bash
# 战斗小人由 src/Character/Model.cs 实时渲染；这里只烘焙选角用的静止图。需要 dotnet SDK。
# 高清图集 assets/spine/model.png 由 tools/hdatlas.py 从本机的明日方舟生成。
set -euo pipefail
cd "$(dirname "$0")/.."
T="$(mktemp -d)"; trap 'rm -rf "$T"' EXIT
cp "$(ls assets/spine/char_4010*.skel)" "$T/m.skel"; cp assets/spine/model.png "$T/m.png"; cp assets/spine/model.atlas "$T/m.atlas"
dotnet build tools/spinebake -c Release -v q -nologo | grep -E 'error' || true
run() { dotnet tools/spinebake/bin/Release/net10.0/spinebake.dll "$T/m" "$@"; }
run "$T" 3.4 1 big=Skill_2_Loop:0-1; cp "$T/big.png" assets/select_model.png
