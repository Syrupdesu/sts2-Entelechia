#!/usr/bin/env bash
# 用法: ./build.sh [--art] [--install]
# 需要: dotnet SDK 9+、Godot 4.5.x（版本不能高于游戏的 4.5.1）；--art 另需 rsvg-convert
# 游戏目录和 Godot 的位置写在 local.env（见 local.env.example）
set -euo pipefail
cd "$(dirname "$0")"
if [[ -f local.env ]]; then . ./local.env; fi
: "${GAME_DIR:?把 local.env.example 复制成 local.env 并填好}" "${GODOT:?}"
[[ " $* " == *" --art "* ]] && python3 tools/art.py
python3 tools/loc.py
# 没有方舟素材时，两张选角图都用 Q 版小人
B=godot/Entelechia/images/character/select_bg.png; [[ -f $B ]] || cp godot/Entelechia/images/character/select_bg_chibi.png $B
dotnet build -c Release -v q -nologo "-p:GameDir=$GAME_DIR"
rm -rf dist; mkdir -p dist/Entelechia
"$GODOT" --headless --path godot --import >/dev/null 2>&1 || true
"$GODOT" --headless --path godot --export-pack pack "$PWD/dist/Entelechia/Entelechia.pck" 2>&1 | grep -iE "error" || true
cp bin/Release/net9.0/Entelechia.dll Entelechia.json LICENSE NOTICE.txt dist/Entelechia/
ls -la dist/Entelechia
if [[ " $* " == *" --install "* ]]; then
  mkdir -p "$GAME_DIR/mods/Entelechia" && cp dist/Entelechia/* "$GAME_DIR/mods/Entelechia/" && echo "已安装到 $GAME_DIR/mods/Entelechia"
fi
