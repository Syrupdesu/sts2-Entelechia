# 隐德来希 Entelechia

《杀戮尖塔 2》的同人角色 mod，主角是《明日方舟》的隐德来希。

> A fan-made Slay the Spire 2 character mod featuring Entelechia from Arknights. Card text is available in Simplified Chinese and English.

![部分卡牌](docs/cards.jpg)

## 安装

1. 先装好 [BaseLib](https://github.com/Alchyr/BaseLib-StS2) 3.4.5 或更高版本。
2. 在 [Releases](https://github.com/Syrupdesu/sts2-Entelechia/releases) 下载压缩包，把里面的 `Entelechia` 文件夹放进游戏目录的 `mods` 文件夹。

> To install, get BaseLib first, then extract the `Entelechia` folder from the latest release into the game's `mods` folder.

## 编译

需要 .NET SDK 9 或更高版本、Godot 4.5.1、Python 3、Bash，以及装好 BaseLib 的游戏。

```bash
cp local.env.example local.env   # 填上游戏目录和 Godot 的位置
./build.sh --install             # 编译并装进游戏的 mods 目录
```

改过卡面后加 `--art` 重新生成图片，另需 `rsvg-convert`。

### 角色模型

有两种外观，动作都在游戏里实时计算，适配任意帧数：

- **Q 版小人**：本项目自己画的，画风和卡面一致。自己编译得到的就是它。
- **明日方舟小人**：只在 Releases 的预编译包里，源码仓库**不包含**明日方舟的素材。

预编译包默认用明日方舟小人，可以在模组设置的“角色外观”里换成 Q 版，马上生效，只影响自己的画面。BaseLib 和 RitsuLib 的设置页里都有这一项。

> Building from source gives you the original chibi model. The prebuilt package also includes the Arknights model; switch between them under "Character Model" in the mod settings.

Q 版的零件由 `tools/parts.py` 生成，动作在 `src/Character/Chibi.cs`；方舟小人的渲染在 `src/Character/Model.cs`，读取 Spine 3.8 骨骼。

### 卡牌动效

每张牌都有自己的演出，样子照卡图来，另有一套合成音效。动效只加画面和声音，不影响规则。

在模组设置里可以关掉“卡牌动效”，或单独调“动效音量”，战斗中也马上生效。关掉后使用游戏自带的特效。

> Every card has its own visual effects. Turn them off or change their volume in the mod settings; the game's own effects are used when they are off.

六足形态的机械足跟着角色外观走：Q 版小人用自己画的，明日方舟小人用方舟的（同样只在预编译包里）。怎么改动效、怎么录样片，见 [docs/effects.md](docs/effects.md)。

## 目录

| 位置 | 内容 |
|---|---|
| `src/` | mod 代码；`src/Effects/` 是卡牌动效 |
| `assets/` | Q 版小人的零件、动效的音效和着色器 |
| `design/` | 卡表和设计文档的来源，`DESIGN.md` 由它生成 |
| `tools/` | 生成卡面、文案和音效的脚本，以及骨骼工具 |
| `godot/` | 打包进 mod 的图片、场景和文案 |
| `tests/` | 在隔离环境里启动真实游戏跑的测试（Linux + Proton） |

## 许可与版权

- **代码**：[MIT](LICENSE)。
- **原创卡面、图标、Q 版小人和音效**（`godot/Entelechia/images/`、`assets/`、`docs/`）：[CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/deed.zh-hans)，禁止商用。其中的角色形象和游戏卡框不在授权范围内。
- **明日方舟小人和机械足**（仅在预编译包中）：模型、贴图与动画取自《明日方舟》，**著作权归上海鹰角网络科技有限公司所有**，不适用以上任何许可，请勿提取、转载或商用。
- 隐德来希及《明日方舟》相关权利归鹰角网络，《杀戮尖塔 2》相关权利归 Mega Crit。

这是非官方、非营利的同人作品，与鹰角网络、Mega Crit 无关，也未获其授权或认可。权利人如有异议，请提交 issue，相关内容会被移除。完整声明见 [NOTICE.txt](NOTICE.txt)。

> Unofficial, non-commercial fan work, not affiliated with or endorsed by Hypergryph or Mega Crit. The Arknights model and mechanical legs in the prebuilt package are © Hypergryph and are not covered by this project's licenses.

代码和卡面在 Claude 协助下完成。
