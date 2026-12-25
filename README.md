# 隐德来希 Entelechia

《杀戮尖塔 2》的同人角色 mod，主角是《明日方舟》的隐德来希。

> A fan-made Slay the Spire 2 character mod featuring Entelechia from Arknights. Card text is available in Simplified Chinese and English.

![部分卡牌](docs/cards.jpg)

## 怎么玩

**每回合都在算：这回合敢流多少血，趁它没干，靠攻击收回多少。**

- **流血**：失去生命，换来能量、抽牌和高数值。流掉的血变成**血痕**。
- **血痕**：还能收回的生命。攻击每次命中并造成伤害，就收回 1 点；回合结束时会干涸三分之一。
- **心烛**：0 费的小攻击，留在手里会自己燃烧。

三个流派：**血镰**（多段攻击，一回合爆发）、**心烛**（持续燃烧，最后一次吹熄）、**告别**（精简牌组，让少数几张牌从消耗牌堆反复回来）。

全部卡牌和设计思路见 [DESIGN.md](DESIGN.md)。

## 安装

1. 先装好 [BaseLib](https://github.com/Alchyr/BaseLib-StS2) 3.4.5 或更高版本。
2. 在 [Releases](https://github.com/Syrupdesu/sts2-Entelechia/releases) 下载压缩包，把里面的 `Entelechia` 文件夹放进游戏目录的 `mods` 文件夹。

> To install, get BaseLib first, then extract the `Entelechia` folder from the latest release into the game's `mods` folder.

## 现状

- 在游戏 v0.111.0（Windows 版，经 Proton 运行）上测试。
- 平衡还在按试玩反馈调整。联机专属牌没有专门测过。
- 音效暂时借用原版的亡灵契约师。

## 自己编译

需要 .NET SDK 9 或更高版本、Godot 4.5.1、Python 3、Bash，以及装好 BaseLib 的游戏。

```bash
cp local.env.example local.env   # 填上游戏目录和 Godot 的位置
./build.sh --install             # 编译并装进游戏的 mods 目录
```

改过卡面后加 `--art` 重新生成图片，另需 `rsvg-convert`。

### 角色模型

源码仓库**不包含**明日方舟的素材，只有 Releases 里的预编译包带有角色模型。自己编译时，战斗、火堆和商店里显示的是原版亡灵契约师的占位模型，其余功能不受影响。

战斗小人的渲染代码在 `src/Character/Model.cs`：读取 Spine 3.8 骨骼，在游戏里实时计算并绘制。

## 目录

| 位置 | 内容 |
|---|---|
| `src/` | mod 代码 |
| `design/` | 卡表和设计文档的来源，`DESIGN.md` 由它生成 |
| `tools/` | 生成卡面和文案的脚本，以及骨骼工具 |
| `godot/` | 打包进 mod 的图片、场景和文案 |
| `tests/` | 在隔离环境里启动真实游戏跑的测试（Linux + Proton）；`model` 和 `over_*` 需要角色模型素材 |

## 许可与版权

- **代码**：[MIT](LICENSE)。
- **原创卡面和图标**（`godot/Entelechia/images/`、`assets/`、`docs/`）：[CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/deed.zh-hans)，禁止商用。其中的角色形象和游戏卡框不在授权范围内。
- **角色模型**（仅在预编译包中）：模型、贴图与动画取自《明日方舟》，**著作权归上海鹰角网络科技有限公司所有**，不适用以上任何许可，请勿提取、转载或商用。
- 隐德来希及《明日方舟》相关权利归鹰角网络，《杀戮尖塔 2》相关权利归 Mega Crit。

这是非官方、非营利的同人作品，与鹰角网络、Mega Crit 无关，也未获其授权或认可。权利人如有异议，请提交 issue，相关内容会被移除。完整声明见 [NOTICE.txt](NOTICE.txt)。

> Unofficial, non-commercial fan work, not affiliated with or endorsed by Hypergryph or Mega Crit. The character model in the prebuilt package is © Hypergryph and is not covered by this project's licenses.

代码和卡面在 Claude 协助下完成。
