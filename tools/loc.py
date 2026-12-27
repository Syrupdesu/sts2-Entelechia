#!/usr/bin/env python3
"""生成中英文本地化 JSON。简写：[[词]] -> 金色；<E> -> 能量图标；!X! -> 可升级数值。"""
import json, os, re
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'godot', 'Entelechia', 'localization')
slug = lambda n: re.sub(r'(?<!^)(?=[A-Z])', '_', n).upper()
def fmt(s):
    s = re.sub(r'\[\[(.+?)\]\]', r'[gold]\1[/gold]', s)
    s = re.sub(r'!(\w+)!', r'{\1:diff()}', s)
    return s.replace('<E>', '{Energy:energyIcons()}').replace('\\n', '\n')
T = {l: {} for l in ('zhs', 'eng')}
def put(table, key, zh, en):
    T['zhs'].setdefault(table, {})[key] = fmt(zh); T['eng'].setdefault(table, {})[key] = fmt(en)

# ─── 卡牌：类名 | 中文名 | 英文名 | 中文描述 | 英文描述 ───
CARDS = r'''
StrikeEntelechia|打击|Strike|造成!Damage!点伤害。|Deal !Damage! damage.
DefendEntelechia|防御|Defend|获得!Block!点[[格挡]]。|Gain !Block! [[Block]].
BloodPrimer|以血为引|Blood Primer|[[流血]]!Bleed!。\n获得<E>。|[[Bleed]] !Bleed!.\nGain <E>.
Extract|萃取|Extract|造成!Damage!点伤害。\n[[萃血]]!Siphon!。|Deal !Damage! damage.\n[[Siphon]] !Siphon!.
Candle|心烛|Heart Candle|造成!Damage!点伤害。\n回合结束时若在[[手牌]]中，[[燃烧]]!Burn!。\n被其他效果[[消耗]]时，[[燃烧]]!Burn!两次。|Deal !Damage! damage.\nIf in your [[Hand]] at end of turn, [[Burn]] !Burn!.\nIf [[Exhausted]] without being played, [[Burn]] !Burn! twice.
RiverFerriesYou|血河为你引渡|The River Ferries You|造成!Damage!点伤害。\n[[萃血]]!Siphon!。|Deal !Damage! damage.\n[[Siphon]] !Siphon!.
ValleyOfRoses|玫瑰盛放的山谷|Valley of Roses|在你的回合开始时，[[流血]]!Amount!，获得<E>并抽1张牌。|At the start of your turn, [[Bleed]] !Amount!, gain <E>, and draw 1 card.
RoseShadow|玫影|Rose Shadow|造成!Damage!点伤害2次。\n[[萃血]]!Siphon!。|Deal !Damage! damage twice.\n[[Siphon]] !Siphon!.
ScytheSweep|镰刃横扫|Scythe Sweep|对所有敌人造成!Damage!点伤害。\n[[萃血]]!Siphon!。\n如果你在本回合打出过其他攻击牌，再命中一次。|Deal !Damage! damage to ALL enemies.\n[[Siphon]] !Siphon!.\nIf you played another Attack this turn, hits an additional time.
BladeAtThroat|镰抵咽喉|Blade at the Throat|造成!Damage!点伤害。\n你的下一张攻击牌额外造成!Edge!点伤害。|Deal !Damage! damage.\nYour next Attack deals !Edge! additional damage.
SweepAway|清扫痕迹|Sweep Away|造成!Damage!点伤害。\n[[消耗]]1张手牌。若为攻击牌，再造成!More!点伤害；若为技能牌，获得!Block!点[[格挡]]。|Deal !Damage! damage.\n[[Exhaust]] 1 card from your [[Hand]]. If it is an Attack, deal !More! more damage. If it is a Skill, gain !Block! [[Block]].
PassingGlance|匆匆一面|Passing Glance|造成!Damage!点伤害。\n将[[消耗牌堆]]中的1张牌放入你的[[手牌]]。没有可选的牌时，改为抽!Cards!张牌。|Deal !Damage! damage.\nPut a card from your [[Exhaust Pile]] into your [[Hand]]. If there are none to choose, draw !Cards! card instead.
CandleSnips|烛剪|Candle Snips|造成!Damage!点伤害。\n如果[[手牌]]中有[[心烛]]，再命中一次；否则将!Candles!张[[心烛]]加入[[手牌]]。|Deal !Damage! damage.\nIf you have a [[Heart Candle]] in your [[Hand]], hits an additional time. Otherwise, add !Candles! into your [[Hand]].
SmallSip|浅尝|A Small Sip|造成!Damage!点伤害。\n[[萃血]]!Siphon!。\n每收回1点[[血痕]]，获得!Guard!点[[格挡]]。|Deal !Damage! damage.\n[[Siphon]] !Siphon!.\nGain !Guard! [[Block]] for each [[Blood Trace]] recovered.
BloodThread|血线|Blood Thread|[[流血]]!Bleed!。\n造成!Damage!点伤害。|[[Bleed]] !Bleed!.\nDeal !Damage! damage.
HeavyScythe|沉镰|Heavy Scythe|造成!Damage!点伤害。\n[[萃血]]!Siphon!。|Deal !Damage! damage.\n[[Siphon]] !Siphon!.
DrawBlood|见红|Draw Blood|造成!Damage!点伤害。\n给予!VulnerablePower!层[[易伤]]。|Deal !Damage! damage.\nApply !VulnerablePower! [[Vulnerable]].
LittlePomegranate|小石榴|Little Pomegranate|对所有敌人造成!Damage!点伤害。\n获得!Block!点[[格挡]]。|Deal !Damage! damage to ALL enemies.\nGain !Block! [[Block]].
LowerTheScythe|收镰|Lower the Scythe|获得!Block!点[[格挡]]。\n你的下一张攻击牌额外造成!Edge!点伤害。|Gain !Block! [[Block]].\nYour next Attack deals !Edge! additional damage.
LightCandles|点烛|Light Candles|将!Candles!张[[心烛]]加入你的[[手牌]]。\n你[[手牌]]中的每张[[心烛]][[燃烧]]一次。|Add !Candles! [[Heart Candles]] into your [[Hand]].\nEach [[Heart Candle]] in your [[Hand]] [[Burns]] once.
CandleShadow|烛影|Candle Shadow|获得!Block!点[[格挡]]。\n将!Candles!张[[心烛]]加入你的[[手牌]]。|Gain !Block! [[Block]].\nAdd !Candles! [[Heart Candle]] into your [[Hand]].
TidyUp|善后|Tidy Up|[[消耗]]1张手牌。\n如果[[消耗]]了牌，获得!Block!点[[格挡]]并抽!Cards!张牌。|[[Exhaust]] 1 card from your [[Hand]].\nIf you do, gain !Block! [[Block]] and draw !Cards! {Cards:plural:card|cards}.
LayToRest|妥善安置|Lay to Rest|你可以[[消耗]][[弃牌堆]]中的1张牌。\n获得!CalculatedBlock!点[[格挡]]。本回合每[[消耗]]过一张牌，[[格挡]]增加!CalculationExtra!点。|You may [[Exhaust]] a card in your [[Discard Pile]].\nGain !CalculatedBlock! [[Block]], plus !CalculationExtra! for each card [[Exhausted]] this turn.
BloodVeil|血幕|Blood Veil|[[流血]]!Bleed!。\n获得!Block!点[[格挡]]。|[[Bleed]] !Bleed!.\nGain !Block! [[Block]].
EveryDropSpeaks|每一滴血|Every Drop Speaks|[[流血]]!Bleed!。\n抽!Cards!张牌。|[[Bleed]] !Bleed!.\nDraw !Cards! cards.
Curtsy|提裙致意|Curtsy|获得!Block!点[[格挡]]。\n抽!Cards!张牌。|Gain !Block! [[Block]].\nDraw !Cards! card.
FalseEars|假耳朵|False Ears|获得!Block!点[[格挡]]。\n给予!WeakPower!层[[虚弱]]。|Gain !Block! [[Block]].\nApply !WeakPower! [[Weak]].
CrossedScythes|双镰交错|Crossed Scythes|造成!Damage!点伤害!Hits!次。|Deal !Damage! damage !Hits! times.
RiverOfBlood|血流成河|River of Blood|对所有敌人造成!Damage!点伤害。\n每有!Per!点[[血痕]]，再命中一次。|Deal !Damage! damage to ALL enemies.\nHits an additional time for every !Per! [[Blood Trace]].
Twirl|起舞|Twirl|对所有敌人造成!Damage!点伤害X次。\n[[萃血]]!Siphon!。|Deal !Damage! damage to ALL enemies X times.\n[[Siphon]] !Siphon!.
FallingScythe|坠镰|Falling Scythe|造成!Damage!点伤害3次。\n你每有!Per!点[[血痕]]，耗能减少1{energyPrefix:energyIcons(1)}。|Deal !Damage! damage 3 times.\nCosts 1 {energyPrefix:energyIcons(1)} less for every !Per! [[Blood Trace]].
BorrowedFlame|借火|Borrowed Flame|造成!CalculatedDamage!点伤害。\n[[手牌]]中每有一张[[心烛]]，伤害增加!ExtraDamage!点。|Deal !CalculatedDamage! damage.\nDeals !ExtraDamage! additional damage for each [[Heart Candle]] in your [[Hand]].
LastLetter|遗信|Last Letter|造成!Damage!点伤害。\n每当这张牌从[[消耗牌堆]]回到你的[[手牌]]，本场战斗中伤害增加!Growth!点。|Deal !Damage! damage.\nWhenever this returns from your [[Exhaust Pile]] to your [[Hand]], it deals !Growth! more damage this combat.
UninvitedGuest|不速之客|Uninvited Guest|造成!Damage!点伤害。\n在[[消耗牌堆]]中时，你每[[消耗]]!Every!张牌，这张牌就回到你的[[手牌]]。|Deal !Damage! damage.\nWhile in your [[Exhaust Pile]], returns to your [[Hand]] after you [[Exhaust]] !Every! cards.
NotADropSpilled|滴血不漏|Not a Drop Spilled|造成!Damage!点伤害。\n如果造成了未被格挡的伤害，收回你的全部[[血痕]]。每收回!Per!点，抽1张牌。|Deal !Damage! damage.\nIf unblocked, recover all of your [[Blood Trace]]. Draw 1 card for every !Per! recovered.
BloodPursuit|追血|Blood Pursuit|造成!Damage!点伤害。\n[[萃血]]!Siphon!。\n如果你有[[血痕]]，抽!Cards!张牌。|Deal !Damage! damage.\n[[Siphon]] !Siphon!.\nIf you have [[Blood Trace]], draw !Cards! {Cards:plural:card|cards}.
CeilingAmbush|倒悬奇袭|Ceiling Ambush|造成!Damage!点伤害。\n如果目标打算攻击，获得!Block!点[[格挡]]。|Deal !Damage! damage.\nIf the enemy intends to attack, gain !Block! [[Block]].
GentleInterrogation|温柔审讯|Gentle Interrogation|造成!Damage!点伤害。\n给予!WeakPower!层[[虚弱]]和!VulnerablePower!层[[易伤]]。|Deal !Damage! damage.\nApply !WeakPower! [[Weak]] and !VulnerablePower! [[Vulnerable]].
Wither|枯萎|Wither|造成!Damage!点伤害。\n敌人失去!Loss!点[[力量]]。|Deal !Damage! damage.\nEnemy loses !Loss! [[Strength]].
SixLeggedTrample|六足践踏|Six-Legged Trample|对所有敌人造成!Damage!点伤害。\n每命中一名敌人，获得!Block!点[[格挡]]。|Deal !Damage! damage to ALL enemies.\nGain !Block! [[Block]] for each enemy hit.
WhetWithBlood|引血成刃|Whet with Blood|[[流血]]!Bleed!。\n本回合你的攻击每次命中额外造成!Edge!点伤害。|[[Bleed]] !Bleed!.\nYour Attacks deal !Edge! additional damage per hit this turn.
BoxOfCandles|整盒蜡烛|Box of Candles|将[[心烛]]加入你的[[手牌]]，直到[[手牌]]有!Full!张牌。|Add [[Heart Candles]] into your [[Hand]] until it has !Full! cards.
RoomfulOfLight|满室烛光|Roomful of Light|你[[手牌]]中的每张[[心烛]]立刻[[燃烧]]!Times!次。|Each [[Heart Candle]] in your [[Hand]] [[Burns]] !Times! times.
TendTheFlame|续烛|Tend the Flame|获得!CalculatedBlock!点[[格挡]]。\n[[手牌]]中每有一张[[心烛]]，[[格挡]]增加!CalculationExtra!点。|Gain !CalculatedBlock! [[Block]].\nGain !CalculationExtra! additional [[Block]] for each [[Heart Candle]] in your [[Hand]].
Reunion|重逢|Reunion|将[[消耗牌堆]]中的1张牌放入你的[[手牌]]，它在本回合可以免费打出。\n（不能选择会取回牌的牌）|Put a card from your [[Exhaust Pile]] into your [[Hand]]. It is free to play this turn.\n(Cannot choose cards that return cards.)
SortBelongings|整理遗物|Sort Belongings|[[消耗]]至多!Max!张手牌。\n每[[消耗]]一张，获得!Block!点[[格挡]]。|[[Exhaust]] up to !Max! cards from your [[Hand]].\nGain !Block! [[Block]] for each.
SalvageWreckage|打捞残骸|Salvage Wreckage|查看[[抽牌堆]]顶的!Look!张牌，[[消耗]]其中任意张。\n抽!Cards!张牌。|Look at the top !Look! cards of your [[Draw Pile]]. [[Exhaust]] any number of them.\nDraw !Cards! {Cards:plural:card|cards}.
BloodGift|血的馈赠|Gift of Blood|[[流血]]!Bleed!。\n获得<E>。|[[Bleed]] !Bleed!.\nGain <E>.
Scab|血痂|Scab|获得!CalculatedBlock!点[[格挡]]。\n移去你的全部[[血痕]]，每移去1点，多获得1点[[格挡]]。|Gain !CalculatedBlock! [[Block]].\nRemove all of your [[Blood Trace]]. Gain 1 more [[Block]] for each removed.
BloodOnCredit|赊血|Blood on Credit|抽!Cards!张牌。\n你的[[血痕]]在本回合结束时不会干涸。|Draw !Cards! cards.\nYour [[Blood Trace]] does not dry at the end of this turn.
TenMinuteCheckup|十分钟体检|Ten-Minute Checkup|抽!Cards!张牌。\n将1张手牌放到[[抽牌堆]]顶部。|Draw !Cards! cards.\nPut a card from your [[Hand]] on top of your [[Draw Pile]].
DonTheSkin|披上血皮|Don the Blood Skin|获得!Block!点[[格挡]]。\n你打出的下一张能力牌免费。|Gain !Block! [[Block]].\nThe next Power you play is free.
Safehouse|安全屋|Safehouse|获得!Block!点[[格挡]]。\n选择至多!Keep!张手牌，在本回合[[保留]]它们。|Gain !Block! [[Block]].\nChoose up to !Keep! cards in your [[Hand]] to [[Retain]] this turn.
AGoodStory|步步生花|Steps in Bloom|你的攻击每次命中，额外造成!Amount!点伤害，并获得!Guard!点[[格挡]]。|Each hit of your Attacks deals !Amount! additional damage and gains you !Guard! [[Block]].
WhirlingScythes|血镰回旋|Whirling Scythes|你命中2次以上的攻击，以及每回合你打出的第一张攻击牌，额外命中!Amount!次。|Your Attacks that hit multiple times, and the first Attack you play each turn, hit !Amount! additional time.
CandleMaker|蜡烛匠人|Candle Maker|在你的回合开始时，将!Amount!张[[心烛]]加入你的[[手牌]]。|At the start of your turn, add !Amount! [[Heart Candle]] into your [[Hand]].
CandleWax|烛泪|Candle Wax|将!Candles!张[[心烛]]加入你的[[手牌]]。\n[[心烛]]燃烧时，敌人额外失去!Amount!点生命。|Add !Candles! [[Heart Candle]] into your [[Hand]].\n[[Heart Candles]] burn for !Amount! more HP.
UsedToGoodbyes|习惯告别|Used to Goodbyes|在你的回合开始时，你可以[[消耗]]1张手牌。\n每回合你前!Amount!次[[消耗]]牌时，抽1张牌。|At the start of your turn, you may [[Exhaust]] 1 card from your [[Hand]].\nThe first !Amount! times you [[Exhaust]] a card each turn, draw 1 card.
BloodMemory|血的记忆|Memory of Blood|在你的回合开始时，[[流血]]!Bleed!。\n每回合你前!Amount!次收回[[血痕]]时，抽1张牌。|At the start of your turn, [[Bleed]] !Bleed!.\nThe first !Amount! times you recover [[Blood Trace]] each turn, draw 1 card.
RoseColoredTales|玫瑰色故事|Rose-Colored Tales|每回合你打出第3张攻击牌时，获得<E>。|Each turn, when you play your third Attack, gain <E>.
MechanicalLegs|机械足|Mechanical Legs|在你的回合开始时，获得!Amount!点[[格挡]]。|At the start of your turn, gain !Amount! [[Block]].
RoseRiverIntel|玫瑰河畔的情报|Rose River Intel|将[[抽牌堆]]中的!Cards!张牌放入你的[[手牌]]。|Put !Cards! card from your [[Draw Pile]] into your [[Hand]].
CrimsonConvergence|绯红壁合|Crimson Convergence|对所有敌人造成!Damage!点伤害!Hits!次。|Deal !Damage! damage to ALL enemies !Hits! times.
ScatteredPetals|葬花|Scattered Petals|造成!Damage!点伤害2次。\n本回合你每打出过一张其他攻击牌，再命中一次。{InCombat:\n（命中{Hits:diff()}次）|}|Deal !Damage! damage twice.\nHits an additional time for each other Attack played this turn.{InCombat:\n(Hits {Hits:diff()} times)|}
FarewellInTurn|依次道别|Farewell, One by One|选择你[[消耗牌堆]]中至多!Cards!张其他攻击牌，对目标免费打出。|Choose up to !Cards! other Attacks in your [[Exhaust Pile]]. Play them for free on the enemy.
SeverTies|斩断因缘|Sever Ties|造成!Damage!点伤害。\n这张牌被[[消耗]]时，对所有敌人造成等量伤害。|Deal !Damage! damage.\nWhen this is [[Exhausted]], deal that much damage to ALL enemies.
BurnedOut|燃尽|Burned Out|打出你[[手牌]]中的所有[[心烛]]。\n每打出一张，抽!Cards!张牌。|Play all [[Heart Candles]] in your [[Hand]].\nDraw !Cards! card for each played.
FerryAcross|引渡|Ferry Across|对所有敌人造成!Damage!点伤害。\n[[斩杀]]时，每杀死一名敌人，回复!Heal!点生命。|Deal !Damage! damage to ALL enemies.\n[[Fatal]]: Heal !Heal! HP for each enemy killed.
BloodlessDeath|圆满实现|Full Actuality|[[流血]]!Bleed!。\n获得<E>，抽!Cards!张牌，将!Candles!张[[心烛]]加入你的[[手牌]]。\n本场战斗中，这张牌的[[流血]]增加!More!。|[[Bleed]] !Bleed!.\nGain <E>, draw !Cards! cards, and add !Candles! [[Heart Candle]] into your [[Hand]].\nIncrease this card's [[Bleed]] by !More! this combat.
LongWait|久候|The Long Wait|造成!Damage!点伤害。\n这张牌在[[手牌]]中时，你每打出一张其他牌，本场战斗中它的伤害增加!Growth!点。|Deal !Damage! damage.\nWhile this is in your [[Hand]], playing another card increases its damage by !Growth! this combat.
PartingOfSoulAndFlesh|灵与欲的惜别|Parting of Soul and Flesh|[[消耗]]你[[手牌]]中的所有[[心烛]]。\n每[[消耗]]一张，敌人失去!Loss!点生命。|[[Exhaust]] all [[Heart Candles]] in your [[Hand]].\nEnemy loses !Loss! HP for each.
CandlelitDinner|烛光晚宴|Candlelit Dinner|随机对敌人打出{IfUpgraded:show:3X+2|3X}张[[心烛]]。|Play {IfUpgraded:show:3X+2|3X} [[Heart Candles]] on random enemies.
CountEachOne|一一清点|Count Each One|[[消耗]]至多!Max!张手牌。\n每[[消耗]]一张，获得<E>。|[[Exhaust]] up to !Max! cards from your [[Hand]].\nGain <E> for each.
AsPromised|如约归来|As Promised|将你[[消耗牌堆]]中的所有[[心烛]]{IfUpgraded:show:[[升级]]然后|}对一名敌人打出。{InCombat:\n（打出{Spent:diff()}张[[心烛]]）|}|{IfUpgraded:show:[[Upgrade]] and play|Play} every [[Heart Candle]] in your [[Exhaust Pile]] on the enemy.{InCombat:\n(Plays {Spent:diff()} [[{Spent:plural:Heart Candle|Heart Candles}]])|}
Replenish|重盈|Replenish|收回你的全部[[血痕]]。\n如果你的生命值低于一半，回复!Heal!点生命。|Recover all of your [[Blood Trace]].\nIf you are below half HP, heal !Heal! HP.
PayInBlood|以血代酬|Pay in Blood|本回合你的牌不再消耗能量，改为每1点耗能[[流血]]!Bleed!。\n（X费牌除外）|This turn, your cards cost no Energy. Instead, [[Bleed]] !Bleed! for each Energy they would cost.\n(Except X-cost cards.)
LayDownTheScythe|放下镰刀|Lay Down the Scythe|获得!Block!点[[格挡]]。\n你在本回合不能再打出攻击牌。|Gain !Block! [[Block]].\nYou cannot play Attacks this turn.
AnotherName|另一个名字|Another Name|选择1张手牌，将!Copies!张带有[[消耗]]的复制品加入你的[[手牌]]。|Choose a card in your [[Hand]]. Add {Copies:plural:a copy|{Copies:diff()} copies} with [[Exhaust]] into your [[Hand]].
DeeperTheDance|越舞越深|Deeper the Dance|你的攻击每命中!Every!次，获得!Amount!点[[力量]]。|Every !Every! times your Attacks hit, gain !Amount! [[Strength]].
EverburningLight|长明|Everburning Light|将!Candles!张[[心烛]]加入你的[[手牌]]。\n[[心烛]]现在会对所有敌人燃烧。|Add !Candles! [[Heart Candles]] into your [[Hand]].\n[[Heart Candles]] now burn ALL enemies.
MissCandler|坎德勒小姐|Miss Candler|将!Candles!张[[心烛]]加入你的[[手牌]]。\n你每打出一张[[心烛]]，或在回合结束时[[手牌]]中每有一张[[心烛]]，获得!Amount!点[[格挡]]。|Add !Candles! [[Heart Candles]] into your [[Hand]].\nGain !Amount! [[Block]] for each [[Heart Candle]] you play, and for each one in your [[Hand]] at the end of your turn.
WhereRosesBloom|玫瑰盛开之处|Where Roses Bloom|每当你[[消耗]]牌，或有牌从[[消耗牌堆]]回到你的[[手牌]]，获得!Amount!点[[格挡]]并对所有敌人造成!Amount!点伤害。|Whenever you [[Exhaust]] a card or a card returns from your [[Exhaust Pile]] to your [[Hand]], gain !Amount! [[Block]] and deal !Amount! damage to ALL enemies.
MemoriesAreReal|回忆不是假的|Memories Are Real|在你的回合开始时，你可以将[[消耗牌堆]]中的!Amount!张牌放入你的[[手牌]]。\n（不能选择会取回牌的牌）|At the start of your turn, you may put !Amount! card from your [[Exhaust Pile]] into your [[Hand]].\n(Cannot choose cards that return cards.)
SheIsTheRiver|她就是血河|She Is the River|在本回合和接下来的!More!个回合中，你失去生命时，改为获得等量[[血痕]]，且[[血痕]]不会干涸。\n到期时，失去等同于[[血痕]]的生命。|This turn and the next !More! turns, HP you would lose becomes [[Blood Trace]] instead, and it does not dry.\nWhen this ends, lose HP equal to your [[Blood Trace]].
GoodbyesMatter|不否认告别|Goodbyes Matter|回合结束时，如果你有[[血痕]]，下个回合获得<E>{IfUpgraded:show:并抽1张牌|}。|If you have [[Blood Trace]] at the end of your turn, gain <E>{IfUpgraded:show: and draw 1 card|} next turn.
SixLeggedForm|六足形态|Six-Legged Form|在你的回合开始时，攻击随机敌人6次，每次造成!Amount!点伤害。\n此后每回合，每次伤害增加1点。|At the start of your turn, attack random enemies 6 times for !Amount! damage each.\nThis damage increases by 1 every turn.
FinePlanning|卓越规划|Fine Planning|在你的回合开始时，额外抽!Amount!张牌。|At the start of your turn, draw !Amount! additional card.
Transfusion|输血|Transfusion|[[流血]]!Bleed!。\n另一名玩家获得<E>并抽!Cards!张牌。|[[Bleed]] !Bleed!.\nAnother player gains <E> and draws !Cards! card.
DanceTogether|共舞|Dance Together|本回合，另一名玩家的攻击每次命中额外造成!Edge!点伤害，并为你收回!Siphon!点[[血痕]]。|This turn, another player's Attacks deal !Edge! additional damage per hit and recover !Siphon! of your [[Blood Trace]].
CandleForYou|分你一支烛|A Candle for You|将!Candles!张[[心烛]]加入所有玩家的[[手牌]]。|Add !Candles! [[Heart Candles]] into ALL players' [[Hands]].
HauntingScythe|血镰附身|Haunting Scythe|另一名玩家的回合结束时，对所有敌人造成!Amount!点伤害。|At the end of another player's turn, deal !Amount! damage to ALL enemies.
HighnessVision|殿下的愿景|Her Highness's Vision|所有玩家各将自己[[消耗牌堆]]中的1张随机牌放入[[手牌]]，它在本回合可以免费打出。\n（不会取回同类的牌）|ALL players put a random card from their [[Exhaust Pile]] into their [[Hand]]. It is free to play this turn.\n(Never returns cards of this kind.)
'''
CARD_NAMES = {}
for line in filter(None, CARDS.strip().split('\n')):
    # 描述里的 {..|..} 也含竖线，所以从两端拆：前三段是名字，中英描述以“中文结尾|英文开头”分界
    cls, zt, et, rest = line.split('|', 3)
    depth = cut = 0
    for i, ch in enumerate(rest):
        depth += (ch == '{') - (ch == '}')
        if ch == '|' and depth == 0: cut = i; break
    CARD_NAMES[cls] = zt
    k = 'ENTELECHIA-' + slug(cls)
    put('cards', k + '.title', zt, et); put('cards', k + '.description', rest[:cut], rest[cut + 1:])

for key, zh, en in [
    ('TO_RECALL', '选择要放入[gold]手牌[/gold]的牌。', 'Choose cards to put into your [gold]Hand[/gold].'),
    ('TO_DRAW_TOP', '选择1张牌放到[gold]抽牌堆[/gold]顶部。', 'Choose a card to put on top of your [gold]Draw Pile[/gold].'),
    ('TO_KEEP', '选择要[gold]保留[/gold]的牌。', 'Choose cards to [gold]Retain[/gold].'),
    ('TO_COPY', '选择1张牌来复制。', 'Choose a card to copy.'),
    ('TO_FAREWELL', '选择要打出的攻击牌。', 'Choose Attacks to play.'),
]: put('card_selection', 'ENTELECHIA-' + key, zh, en)

for key, zt, et, zd, ed in [
    ('BLEED', '流血', 'Bleed', '失去等量生命，并获得等量[[血痕]]。', 'Lose that much HP and gain that much [[Blood Trace]].'),
    ('BURN', '燃烧', 'Burn', '随机一名敌人失去等量生命，你获得1点[[格挡]]。', 'A random enemy loses that much HP. You gain 1 [[Block]].'),
    ('SIPHON', '萃血', 'Siphon', '每次命中敌人并造成未被格挡的伤害时，额外收回等量的[[血痕]]。', 'Each hit that deals unblocked damage recovers that much additional [[Blood Trace]].'),
]:
    put('card_keywords', 'ENTELECHIA-' + key + '.title', zt, et); put('card_keywords', 'ENTELECHIA-' + key + '.description', zd, ed)

# ─── 能力 ───
def power(cls, zt, et, zd, ed, dumb=('若干', 'some')):
    k = 'ENTELECHIA-' + slug(cls); b = '[blue]{Amount}[/blue]'
    put('powers', k + '.title', zt, et)
    put('powers', k + '.description', zd.replace('{A}', dumb[0]), ed.replace('{A}', dumb[1]))
    put('powers', k + '.smartDescription', zd.replace('{A}', b), ed.replace('{A}', b))
power('BloodTracePower', '血痕', 'Blood Trace', '还能收回的生命：{A}点。\n你的攻击每次命中并造成未被格挡的伤害时，收回1点，回复等量生命。\n敌人对你造成的生命损失，有一半化为[[血痕]]。\n在你的回合结束时干涸三分之一。', 'HP you can still recover: {A}.\nEach Attack hit that deals unblocked damage recovers 1 of it, healing you.\nHalf of the HP enemies take from you becomes [[Blood Trace]].\nA third of it dries at the end of your turn.', ('等同层数', 'equal to its amount'))
power('ReadyScythePower', '蓄镰', 'Readied Scythe', '你的下一张攻击牌每次命中额外造成{A}点伤害。', 'Your next Attack deals {A} additional damage per hit.')
power('WhettedPower', '引血成刃', 'Whetted', '本回合你的攻击每次命中额外造成{A}点伤害。', 'Your Attacks deal {A} additional damage per hit this turn.')
power('WhirlingScythesPower', '血镰回旋', 'Whirling Scythes', '你命中2次以上的攻击，以及每回合你打出的第一张攻击牌，额外命中{A}次。', 'Your Attacks that hit multiple times, and the first Attack you play each turn, hit {A} additional times.')
power('DeeperTheDancePower', '越舞越深', 'Deeper the Dance', '再命中[blue]{Left}[/blue]次，获得{A}点[[力量]]。', 'After [blue]{Left}[/blue] more hits, gain {A} [[Strength]].')
T['zhs']['powers']['ENTELECHIA-DEEPER_THE_DANCE_POWER.description'] = '你的攻击每命中若干次，获得[gold]力量[/gold]。'
T['eng']['powers']['ENTELECHIA-DEEPER_THE_DANCE_POWER.description'] = 'Gain [gold]Strength[/gold] every several hits.'
power('CandleMakerPower', '蜡烛匠人', 'Candle Maker', '在你的回合开始时，将{A}张[[心烛]]加入你的[[手牌]]。', 'At the start of your turn, add {A} [[Heart Candles]] into your [[Hand]].')
power('CandleWaxPower', '烛泪', 'Candle Wax', '[[心烛]]燃烧时，敌人额外失去{A}点生命。', 'When [[Heart Candles]] burn, enemies lose {A} additional HP.')
power('EverburningLightPower', '长明', 'Everburning Light', '[[心烛]]会对所有敌人燃烧。', '[[Heart Candles]] burn ALL enemies.')
power('MissCandlerPower', '坎德勒小姐', 'Miss Candler', '每当你打出一张[[心烛]]，获得{A}点[[格挡]]。回合结束时，[[手牌]]中每有一张[[心烛]]，获得{A}点[[格挡]]。', 'Whenever you play a [[Heart Candle]], gain {A} [[Block]]. At the end of your turn, gain {A} [[Block]] for each one in your [[Hand]].')
power('UsedToGoodbyesPower', '习惯告别', 'Used to Goodbyes', '在你的回合开始时，你可以[[消耗]]1张手牌。每回合你前{A}次[[消耗]]牌时，抽1张牌。', 'At the start of your turn, you may [[Exhaust]] 1 card from your [[Hand]]. The first {A} times you [[Exhaust]] a card each turn, draw 1 card.')
power('WhereRosesBloomPower', '玫瑰盛开之处', 'Where Roses Bloom', '每当你[[消耗]]牌，或有牌从[[消耗牌堆]]回到你的[[手牌]]，获得{A}点[[格挡]]并对所有敌人造成{A}点伤害。', 'Whenever you [[Exhaust]] a card or a card returns from your [[Exhaust Pile]] to your [[Hand]], gain {A} [[Block]] and deal {A} damage to ALL enemies.')
power('MemoriesAreRealPower', '回忆不是假的', 'Memories Are Real', '在你的回合开始时，你可以将[[消耗牌堆]]中的{A}张牌放入你的[[手牌]]。', 'At the start of your turn, you may put {A} cards from your [[Exhaust Pile]] into your [[Hand]].')
power('BloodOnCreditPower', '赊血', 'Blood on Credit', '本回合结束时，你的[[血痕]]不会干涸。', 'Your [[Blood Trace]] does not dry at the end of this turn.')
power('SheIsTheRiverPower', '她就是血河', 'She Is the River', '你失去生命时，改为获得等量[[血痕]]，且[[血痕]]不会干涸。还剩{A}个回合（含本回合）。到期时，失去等同于[[血痕]]的生命。', 'HP you would lose becomes [[Blood Trace]] instead, and it does not dry. {A} turns left, counting this one. When this ends, lose HP equal to your [[Blood Trace]].')
power('BloodMemoryPower', '血的记忆', 'Memory of Blood', '在你的回合开始时，[[流血]]1。每回合你前{A}次收回[[血痕]]时，抽1张牌。', 'At the start of your turn, [[Bleed]] 1. The first {A} times you recover [[Blood Trace]] each turn, draw 1 card.')
power('RoseColoredTalesPower', '玫瑰色故事', 'Rose-Colored Tales', '每回合你打出第3张攻击牌时，获得{A}点能量。', 'Each turn, when you play your third Attack, gain {A} Energy.')
power('GoodbyesMatterPower', '不否认告别', 'Goodbyes Matter', '回合结束时，如果你有[[血痕]]，下个回合获得{A}点能量。', 'If you have [[Blood Trace]] at the end of your turn, gain {A} Energy next turn.')
power('GoodbyesDrawPower', '不否认告别+', 'Goodbyes Matter+', '回合结束时，如果你有[[血痕]]，下个回合多抽{A}张牌。', 'If you have [[Blood Trace]] at the end of your turn, draw {A} additional cards next turn.')
power('PayInBloodPower', '以血代酬', 'Pay in Blood', '本回合你的牌不消耗能量，改为每1点耗能[[流血]]{A}。\n（X费牌除外）', 'Your cards cost no Energy this turn. Instead, [[Bleed]] {A} for each Energy they would cost.\n(Except X-cost cards.)')
power('MechanicalLegsPower', '机械足', 'Mechanical Legs', '在你的回合开始时，获得{A}点[[格挡]]。', 'At the start of your turn, gain {A} [[Block]].')
power('ScytheLaidDownPower', '放下镰刀', 'Scythe Laid Down', '你在本回合不能打出攻击牌。', 'You cannot play Attacks this turn.')
power('SixLeggedFormPower', '六足形态', 'Six-Legged Form', '在你的回合开始时，攻击随机敌人6次，每次造成{A}点伤害。然后伤害增加1点。', 'At the start of your turn, attack random enemies 6 times for {A} damage each. Then increase this damage by 1.')
power('FinePlanningPower', '卓越规划', 'Fine Planning', '在你的回合开始时，额外抽{A}张牌。', 'At the start of your turn, draw {A} additional cards.')
power('StepsInBloomPower', '步步生花', 'Steps in Bloom', '你的攻击每次命中，额外造成{A}点伤害，并获得[blue]{Guard}[/blue]点[[格挡]]。', 'Each hit of your Attacks deals {A} additional damage and gains you [blue]{Guard}[/blue] [[Block]].')
power('ValleyOfRosesPower', '玫瑰盛放的山谷', 'Valley of Roses', '在你的回合开始时，[[流血]]{A}，获得1点能量并抽1张牌。', 'At the start of your turn, [[Bleed]] {A}, gain 1 Energy, and draw 1 card.')
power('DanceTogetherPower', '共舞', 'Dance Together', '本回合攻击每次命中额外造成{A}点伤害，并为舞伴收回2点[[血痕]]。', 'Attacks deal {A} additional damage per hit this turn and recover 2 of the dance partner\'s [[Blood Trace]].')
power('HauntingScythePower', '血镰附身', 'Haunting Scythe', '在你的回合结束时，对所有敌人造成{A}点伤害。', 'At the end of your turn, deal {A} damage to ALL enemies.')

# ─── 遗物 ───
B = lambda v: '[blue]{%s}[/blue]' % v
for cls, zt, et, zd, ed, zf, ef in [
    ('BareSilverChain', '空银链', 'Bare Silver Chain', f'战斗结束时，收回至多{B("Save")}点[[血痕]]。', f'At the end of combat, recover up to {B("Save")} [[Blood Trace]].', '上面什么也没挂。暂时。', 'Nothing hangs from it. Not yet.'),
    ('BloodCrystalChain', '凝血银链', 'Blood-Crystal Chain', f'战斗结束时，收回全部[[血痕]]，并回复{B("Heal")}点生命。', f'At the end of combat, recover all of your [[Blood Trace]] and heal {B("Heal")} HP.', '一段记忆，凝成了一粒血晶。', 'One memory, set into a single red crystal.'),
    ('DroneWingBrooch', '无人机翅膀胸针', 'Drone-Wing Brooch', '每场战斗中你第一次[[流血]]时，获得<E>。', 'The first time you [[Bleed]] each combat, gain <E>.', '工程部还在找它缺的那片翅膀。', 'Engineering is still looking for that wing.'),
    ('OldCandleSnuffer', '旧烛剪', 'Old Candle Snuffer', f'每场战斗开始时，将{B("Candles")}张[[心烛]]加入你的[[手牌]]。', f'At the start of each combat, add {B("Candles")} [[Heart Candle]] into your [[Hand]].', '坎德勒小姐用惯的那一把。', 'The one Miss Candler always used.'),
    ('BrokenRing', '碎戒指', 'Broken Ring', f'每场战斗中你第一次[[消耗]]牌时，抽{B("Cards")}张牌。', f'The first time you [[Exhaust]] a card each combat, draw {B("Cards")} cards.', '碎掉以后，反而更适合戴了。', 'It suits the hand better broken.'),
    ('GaulishRoseCandle', '高卢玫瑰蜡烛', 'Gaulish Rose Candle', f'每当有[[心烛]]被[[消耗]]，获得{B("Block")}点[[格挡]]。', f'Whenever a [[Heart Candle]] is [[Exhausted]], gain {B("Block")} [[Block]].', '老主顾说，味道和从前一样。', 'The old regular said it smelled just as it used to.'),
    ('BloodVial', '血样试管', 'Blood Sample', f'每回合你第一次收回[[血痕]]时，抽{B("Cards")}张牌。', f'The first time you recover [[Blood Trace]] each turn, draw {B("Cards")} card.', '标签上写着：请勿带走。', 'The label reads: Do not remove.'),
    ('SafehouseKey', '安全屋钥匙', 'Safehouse Key', f'每当有牌从[[消耗牌堆]]回到你的[[手牌]]，获得{B("Block")}点[[格挡]]。', f'Whenever a card returns from your [[Exhaust Pile]] to your [[Hand]], gain {B("Block")} [[Block]].', '花房的门从不上锁，这把钥匙是给客人的。', 'The greenhouse is never locked. The key is for guests.'),
    ('TornContract', '残缺的雇佣合同', 'Torn Contract', f'每回合你的攻击第{B("Hits")}次命中敌人时，对所有敌人造成{B("Damage")}点伤害。', f'Each turn, when your Attacks hit for the {B("Hits")}rd time, deal {B("Damage")} damage to ALL enemies.', '并非正式合约，视作私人委托。', 'Not a formal contract. Consider it a private commission.'),
]:
    k = 'ENTELECHIA-' + slug(cls)
    put('relics', k + '.title', zt, et); put('relics', k + '.description', zd, ed); put('relics', k + '.flavor', zf, ef)

# ─── 药水 ───
for cls, zt, et, zd, ed in [
    ('CrystalBottle', '血晶瓶', 'Crystal Bottle', f'收回你的全部[[血痕]]，获得{B("Block")}点[[格挡]]。', f'Recover all of your [[Blood Trace]] and gain {B("Block")} [[Block]].'),
    ('HandfulOfFlames', '一捧烛火', 'Handful of Flames', f'将{B("Candles")}张[[心烛]]加入你的[[手牌]]。', f'Add {B("Candles")} [[Heart Candles]] into your [[Hand]].'),
    ('UnsentLetter', '未寄出的信', 'Unsent Letter', '将[[消耗牌堆]]中的1张牌放入你的[[手牌]]，它在本回合可以免费打出。\n（不能选择会取回牌的牌）', 'Put a card from your [[Exhaust Pile]] into your [[Hand]]. It is free to play this turn.\n(Cannot choose cards that return cards.)'),
]:
    k = 'ENTELECHIA-' + slug(cls)
    put('potions', k + '.title', zt, et); put('potions', k + '.description', zd, ed)

# ─── 角色 ───
C = 'ENTELECHIA-THE_ENTELECHIA.'
for key, zh, en in [
    ('title', '隐德来希', 'Entelechia'), ('titleObject', '隐德来希', 'Entelechia'),
    ('description', '玫瑰河畔的善后人，习惯替别人告别。\n以自己的血换取力量，再用镰刀把它收回来。', 'The one who cleans up after Rose River, and says its goodbyes.\nSpends her own blood for power, then reaps it back.'),
    ('pronounObject', '她', 'her'), ('pronounSubject', '她', 'she'), ('pronounPossessive', '她的', 'hers'), ('possessiveAdjective', '她的', 'her'),
    ('aromaPrinciple', '[sine][red]……玫瑰……与血……[/red][/sine]', '[sine][red]...roses... and blood...[/red][/sine]'),
    ('banter.alive.endTurnPing', '该道别了。', 'Time to say goodbye.'), ('banter.dead.endTurnPing', '……不必送我。', '...No need to see me off.'),
    ('bestiaryQuote', '每一滴血，都记得自己的主人。', 'Every drop remembers whose it was.'),
    ('eventDeathPrevention', '还不到我告别的时候。', 'It is not yet my turn to say goodbye.'),
    ('goldMonologue', '[sine]够买下一整间花房了……[/sine]', '[sine]Enough for a whole greenhouse...[/sine]'),
    ('cardsModifierTitle', '隐德来希卡牌', 'Entelechia Cards'), ('cardsModifierDescription', '隐德来希的卡牌现在会出现在奖励和商店中。', 'Entelechia cards will now appear in rewards and shops.'),
    ('unlockText', '进行一局游戏来解锁这个角色。', 'Play a run to unlock this character.'),
]: put('characters', C + key, zh, en)

# ─── 先古之民对话。建筑师的对话必须存在，否则通关后无法进入结算。 ───
TALK = {
 'THE_ARCHITECT': [
  [('ancient', '你身上全是血的味道。', 'You reek of blood.'), ('next', '行礼', 'Curtsy'), ('char', '大半是我自己的。\n请别介意。', 'Most of it is my own.\nPray, do not mind it.')],
  [('ancient', '你又回来了。', 'You have returned.'), ('next', '回答', 'Answer'), ('char', '上次走得匆忙，\n没来得及同您道别。', 'I left in such a hurry last time.\nWe never said goodbye.')],
  [('ancient', '这座塔没有尽头。你也一样。', 'This Spire has no end. Nor do you.'), ('next', '反驳', 'Object'), ('char', '凡事都有尽头。\n我只是负责善后。', 'Everything ends.\nI merely tidy up afterwards.')],
  [('char', '我为您带了一支蜡烛。', 'I have brought you a candle.'), ('next', '继续', 'Continue'), ('ancient', '[jitter]拿走！！[/jitter]', '[jitter]TAKE IT AWAY!![/jitter]')],
 ],
 'NEOW': [
  [('ancient', '[sine]...你的.. 血...\n..闻起来像... 花...[/sine]', '[sine]...your.. blood...\n..smells of... flowers...[/sine]')],
  [('ancient', '[sine]..又一次... 告别..\n...又一次... 重逢...[/sine]', '[sine]..another... goodbye..\n...another... reunion...[/sine]')],
  [('ancient', '[sine]...你.. 不怕... 么...？[/sine]', '[sine]...are you.. not... afraid...?[/sine]'), ('next', '回答', 'Respond'), ('char', '怕的。所以才要好好说再见。', 'I am. That is why one says it properly.'), ('next', '继续', 'Continue'), ('ancient', '[sine]..那么.. 再见...[/sine]', '[sine]..then.. goodbye...[/sine]')],
 ],
 'DARV': [
  [('ancient', '嘿，你那条链子上怎么什么都没有？\n我这儿的宝贝，挑一件挂上去！', 'Hey, there is nothing on that chain of yours!\nPick one of my treasures to hang on it!')],
 ],
}
for who, talks in TALK.items():
    for i, lines in enumerate(talks):
        r, n = 'r' if who == 'THE_ARCHITECT' else '', 0
        for kind, zh, en in lines:
            if kind == 'next': put('ancients', f'{who}.talk.{C}{i}-{n - 1}{r}.next', zh, en); continue
            put('ancients', f'{who}.talk.{C}{i}-{n}{r}.{kind}', zh, en); n += 1
        if who == 'THE_ARCHITECT': put('ancients', f'{who}.talk.{C}{i}-endattack', 'Both', 'Both')

# ─── 模组设置（BaseLib 和 RitsuLib 都读这几条） ───
for key, zh, en in [('.mod_title', '隐德来希', 'Entelechia'), ('-FIGURE.title', '角色外观', 'Character Model'), ('-FIGURE.Arknights', '明日方舟小人', 'Arknights'), ('-FIGURE.Chibi', 'Q版小人', 'Chibi'),
    ('-FIGURE.hover.desc', '战斗、火堆、商店和选角画面里的隐德来希用哪种外观，六足形态的机械足也跟着换。马上生效，只影响你自己的画面。', 'Which model Entelechia uses in combat, at rest sites, in shops and on the character select screen. Her mechanical legs change to match. Applies immediately and only affects your own screen.'),
    ('-EFFECTS.title', '卡牌动效', 'Card Effects'), ('-EFFECTS.hover.desc', '隐德来希的牌和能力自带的画面与音效。关掉后改用游戏自带的特效，战斗中也马上生效。只影响你自己的画面，不影响规则。', 'Custom visuals and sounds for Entelechia\'s cards and powers. When off, the game\'s own effects are used instead. Applies immediately, only affects your own screen and never changes the rules.'),
    ('-EFFECT_VOLUME.title', '动效音量', 'Card Effect Volume'), ('-EFFECT_VOLUME.hover.desc', '只调动效自己的声音，同时也跟随游戏的音效音量。拉到 0 就是静音。', 'Volume of the custom effect sounds only. It also follows the game\'s SFX volume. Set to 0 to mute them.')]: put('settings_ui', 'ENTELECHIA' + key, zh, en)

if __name__ == '__main__':
    for lang, tables in T.items():
        os.makedirs(f'{ROOT}/{lang}', exist_ok=True)
        for t, d in tables.items():
            json.dump(d, open(f'{ROOT}/{lang}/{t}.json', 'w'), ensure_ascii=False, indent=2)
    print({t: len(d) for t, d in T['zhs'].items()})
