"""“以血为引+、赊血+ x2、追血+”这个无限实际多容易成形。假设 4 件都已拿到并升级；无敌人、不需要防御，偏乐观。
成形 = 循环外的剩余牌 <=6 张。善后/妥善/整理/打捞/清点优先消耗基础牌。"""
import random
from concurrent.futures import ProcessPoolExecutor
LOOP = {'引', '赊', '追'}; JUNK = ('打', '防', '填')
def fight(deck, rng, maxt=8):
    draw = deck[:]; rng.shuffle(draw); disc = []
    for t in range(1, maxt + 1):
        hand = []; e = 3
        def d(n):
            nonlocal draw, disc
            for _ in range(n):
                if len(hand) >= 10: return
                if not draw: draw, disc = disc, []; rng.shuffle(draw)
                if not draw: return
                hand.append(draw.pop())
        d(5); go = True
        while go:
            go = False
            if sum(c not in LOOP for c in draw + disc + hand) <= 6: return t
            for c in '引善清捞赊整追妥':
                junk = [x for x in hand if x in JUNK]; cost = {'引': 0, '善': 0, '清': 0}.get(c, 1)
                if c not in hand or cost > e or (c in '善清整' and not junk): continue
                hand.remove(c); e += (1 if c == '引' else -cost)
                if c == '清':
                    for x in junk: hand.remove(x)
                    d(len(junk)); go = True; break
                if c == '善': hand.remove(junk[0]); d(1)
                if c == '整': [hand.remove(x) for x in junk[:3]]
                if c == '妥' and (j := [x for x in disc if x in JUNK]): disc.remove(j[0])
                if c == '捞':
                    for x in [x for x in draw[-5:] if x in JUNK]: draw.remove(x)
                    d(2)
                if c == '赊': d(3)
                if c == '追': d(1)
                disc.append(c); go = True; break
        disc += hand
    return 99
def case(a):
    name, ex, n = a; rng = random.Random(7); base = list('引赊赊追') + list(ex)
    deck = base + (['打']*4 + ['防']*4 + ['填']*20)[:n - len(base)]; r = [fight(deck, rng) for _ in range(4000)]
    return name, {f'第{k}回合内': f'{sum(x <= k for x in r) / 40:.0f}%' for k in (3, 4, 5, 6)}
if __name__ == '__main__':
    with ProcessPoolExecutor(4) as ex:
        for r in ex.map(case, [('24张,2件消耗', '善妥', 24), ('24张,4件', '善善妥整', 24), ('24张,6件', '善善妥整捞清', 24), ('28张,4件', '善善妥整', 28), ('16张,4件', '善善妥整', 16)]): print(*r)
