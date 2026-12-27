# 卡牌动效：怎么改

代码在 `src/Effects/`，命名空间 `EntelechiaFX`。只加画面和音效，不改规则，也不拖慢结算。

## 结构

| 位置 | 内容 |
|---|---|
| `Main.cs` | 挂补丁。每个补丁类单独挂，挂不上只少那一样动效 |
| `Hooks.cs`、`PowerHooks.cs`、`CardHooks.cs` | 接进游戏的地方：攻击走 `AttackCommand` 自带的特效插槽，技能和能力牌看战斗记录，流血、收血、燃烧用 Harmony |
| `Stage.cs`、`Ink.cs`、`Bits.cs` | 逐帧驱动；赛璐璐画笔；血滴和花瓣 |
| `Strikes.cs` | 有专门编排的攻击牌 |
| `Aura.cs` | 常驻的血珠、蜡烛、机械足、血河 |
| `Fx/Act.cs`、`Fx/Props.cs` | 一小段演出的骨架和局部坐标画笔；镰刀、蜡烛、房子这些道具 |
| `Fx/Skills.cs`、`Fx/PowerCards.cs` | 技能牌、能力牌，一张牌一段 |
| `assets/sfx/`、`tools/synth.py` | 音效，全部合成，没有采样 |
| `Fx/Legs.cs` | 机械足什么时候抬、什么时候劈，两种外观共用 |
| `Fx/ChibiLegs.cs` | Q 版的机械足，全部现画，没有贴图 |
| `assets/legs.*`、`tools/legs.py` | 方舟小人的机械足，取自方舟，不进仓库 |

## 开关

`Settings.Effects` 关掉时 `Stage.Room` 为空，每个入口都要让回游戏自带的特效；正在放的由 `Stage` 收走。新加的入口如果会拦原版特效，要先确认自己真的会演，再拦。`tests/par.sh effects` 检查这件事。

## 写法上的约定

- 所有入口包在 `Main.Safe` 里：出错只记一次日志，绝不打断战斗。
- 动效跟着结算走，不加等待。只有绯红壁合例外。
- 模组里派生的 Godot 节点收不到 `_Process`，所以 `Fx` 是普通类，由 `Stage` 统一驱动。
- 坐标用 `Stage.Chest/Feet/Size` 现取，不缓存。敌人可能中途死掉，外观也可能中途切换。
- 等结算通知才退场的动效，都要有时限保险。
- 战斗结束时 `IsInProgress` 不会马上变，收场判断用 `IsOverOrEnding`。
- 机械足的原动画在不同片段里左右对调，按实际位置分侧，不要按部件名分。
- 机械足像翅膀一样从腰后张开，只在原地挥，不撑地、不伸到敌人身上。

## 补丁

- `AsyncLocal` 一律在前缀设、在后缀还原。被补的是异步方法，后缀在它第一次 `await` 返回时就执行。不要改成普通静态变量，也不要挪进异步辅助函数，否则嵌套和并行的结算会串。
- 等真正做完再收尾的，在后缀里另起一个 `Wait()` 去等 `__result`，只观察，不替换。
- 压缩等待要拦 `Cmd.Wait(float, CancellationToken, bool)`；`CustomScaledWait` 拦不全。
- `Blood.Bleed` 和斩断因缘的血花必须在第一个 `await` 之前放，动效只拦这一段；挪到后面会放两份。
- 只有补丁类能带 `[HarmonyPatch]`。普通类里叫 `Prepare`、`Prefix` 的方法不要被 Harmony 扫到。
- 按名字找方法的几处（`Bloom`、`OnPlay` 等），改名或加重载后编译不会报错，`tests/par.sh effects` 会报。

## 新牌

- 攻击：`Strike.Attach` 只接用斩击特效的攻击，另加点名的六足践踏和小石榴。没有专门编排的用通用弧光。
- 技能和能力：往 `Skills.Start/Block/End` 或 `PowerCards.Start` 里加一条。同一个键写两次会安静地覆盖。

## 声音

- 嗡嗡声、金属声只给镰刀招式；心烛只有气流和火。
- 流血不配音，用游戏获得血痕时自带的音效。游戏自己有声音的地方（格挡、抽牌、能量）不再叠。
- 新音效只能加在 `tools/synth.py` 最后：所有音效共用一个随机数序列，插在中间会改掉后面的。改完用 md5 对比，其余文件应当一个字节都不变。

## 录样片

```bash
tests/showpar.sh legs-stomp part                     # 编译后并行录几段
tests/showpar.sh set-line-Extract-HeavyScythe        # 逐张录，牌用类名
python tests/film.py 段目录 out.png                  # 每张牌排成一行小图
tests/sheet.sh 段目录/raw.avi out.png 640 3 4x4      # 一段连续画面
```

- 成片在 `$TEST_DIR/show/out/<名字>/`。`film.py` 要 Pillow，`mix.py` 要 numpy，都要 ffmpeg。
- `set-` 里可以夹：`line` 排开三个敌人，`fast` 快速模式，`up` 升级过的牌，`weak` 目标第一下就死，`again` 再触发每回合的能力，`chibi` Q 版，`swap` 每张牌换一次外观，`many`/`none` 如约归来有 14/0 支烛，`allmods` 连同本机的模组一起开（只截图）。
- 场景：`siphon` `candle` `conv` `legs` `river` `stomp` `flood` `throat` `letter` `guest` `part` `bye`；查收场的 `kill` `over` `die` `win`；真的结束回合的 `turn`。
- 合格的标准：日志有 `[FX] … RESULT ok`，没有报错；看得出是那张牌；不挡脸、血条和伤害数字；命中、刀光、声音在同一刻；没有残留。

常驻和主要动效里的位置、时长都是对着录像调的，改了要重录。
