"""第一层对照模拟：同一套出牌算法，初始牌组 + 每战随机拿 1 张普通牌，连打 8 场，比剩余生命。
只看相对高低：没有药水、营火、升级、遗物掉落；敌人数值取自进阶 10，行动做了简化。
用法: act1.py [局数]"""
import random, sys
from functools import lru_cache
from concurrent.futures import ProcessPoolExecutor
# 牌: c费 d伤害 h段数 a群攻 b格挡 r抽 l流血 s萃血 e能量 v易伤 w虚弱 k心烛 g下一击加伤 x消耗 z消耗手牌 m本回合力量
def K(**k): return k
IRON = dict(基=[('打击', K(c=1, d=6))]*5 + [('防御', K(c=1, b=5))]*4 + [('痛击', K(c=2, d=8, v=2))], 普={
 '愤怒': K(c=0, d=6), '血墙': K(c=2, b=16, l=2), '突破': K(c=1, d=9, a=1, l=1), '余烬': K(c=2, d=18), '头槌': K(c=1, d=9), '铁斩波': K(c=1, d=5, b=5), '熔拳': K(c=1, d=10), '完美打击': K(c=2, d=16),
 '剑柄': K(c=1, d=9, r=1), '起手': K(c=1, d=7, m=2), '耸肩': K(c=1, b=8, r=1), '回旋镖': K(c=1, d=3, h=3), '挑衅': K(c=1, b=6, v=1), '雷霆': K(c=1, d=4, a=1, v=1), '颤抖': K(c=1, v=3), '坚毅': K(c=1, b=7, z=1), '双击': K(c=1, d=5, h=2)})
OLD = dict(基=[('打击', K(c=1, d=6))]*4 + [('防御', K(c=1, b=5))]*4 + [('以血为引', K(c=0, l=3, e=1)), ('萃取', K(c=1, d=6, s=3))], 普={
 '玫影': K(c=1, d=4, h=2, s=1), '横扫': K(c=1, d=6, a=1, s=2), '咽喉': K(c=1, d=7, g=2), '清扫': K(c=1, d=9, z=1), '一面': K(c=0, d=6, r=1, x=1), '烛剪': K(c=1, d=6, k=1), '浅尝': K(c=1, d=8, s=4), '血线': K(c=0, d=8, l=2),
 '沉镰': K(c=2, d=16, s=5), '见红': K(c=1, d=8, v=1), '石榴': K(c=1, d=4, a=1, b=4), '收镰': K(c=1, b=7, g=2), '点烛': K(c=1, k=2), '烛影': K(c=1, b=6, k=1), '善后': K(c=0, z=1, r=1), '安置': K(c=1, b=7), '血幕': K(c=1, b=11, l=2),
 '一滴': K(c=0, l=3, r=2, x=1), '提裙': K(c=1, b=7, r=1), '假耳': K(c=1, b=6, w=1)})
NEW = dict(基=[('打击', K(c=1, d=6))]*4 + [('防御', K(c=1, b=5))]*4 + [('以血为引', K(c=0, l=2, e=1)), ('萃取', K(c=1, d=8, s=3))], 普={
 '玫影': K(c=1, d=5, h=2, s=1), '横扫': K(c=1, d=7, a=1, s=1), '咽喉': K(c=1, d=8, g=3), '清扫': K(c=1, d=10, z=1), '一面': K(c=0, d=7, r=1, x=1), '烛剪': K(c=1, d=7, k=1), '浅尝': K(c=1, d=9, s=3), '血线': K(c=0, d=9, l=2),
 '沉镰': K(c=2, d=18, s=5), '见红': K(c=1, d=8, v=1), '石榴': K(c=1, d=5, a=1, b=5), '收镰': K(c=1, b=7, g=3), '点烛': K(c=1, k=2), '烛影': K(c=1, b=6, k=1), '善后': K(c=0, z=1, r=1, b=3), '安置': K(c=1, b=8), '血幕': K(c=1, b=12, l=2),
 '一滴': K(c=0, l=3, r=2, x=1), '提裙': K(c=1, b=8, r=1), '假耳': K(c=1, b=7, w=1)})
# rally: 敌人的伤害也成血痕; each: 每次命中白送的收血; keep: 干涸后留下的比例; end=(固定回复, 战斗结束最多收回); chain: 旧初始遗物; kb: 心烛每回合格挡
RULE = {'铁甲战士': (IRON, 80, dict(rally=0, each=0, keep=0, end=(6, 0), chain=0, kb=0)), '隐德来希旧版': (OLD, 72, dict(rally=0, each=0, keep=0, end=(0, 0), chain=6, kb=0)), '隐德来希新版': (NEW, 72, dict(rally=1, each=1, keep=.5, end=(4, 6), chain=0, kb=1))}
for a in [x for x in sys.argv[2:]]:   # 名字:键=值,... 试别的规则
    n, kv = a.split(':'); b = dict(RULE['隐德来希新版'][2]); b.update({k: eval(v) for k, v in (i.split('=') for i in kv.split('/'))}); RULE[n] = (NEW, 72, b)
# 敌人: 名, [生命...], 每回合总攻击 (每只的伤害序列)
F = [('软泥怪', [28, 28], [(5, 9), (9, 0)]), ('毛虫', [58], [(6, 0, 11)]), ('甲虫', [41], [(0, 8, 14)]), ('啃咬兽', [46], [(13, 7, 0)]), ('海朋克', [48], [(13, 8, 0)]), ('蛞蝓', [28, 28], [(6, 9, 0), (9, 0, 6)])]
N = [('蛤蜊', [58, 48], [(11, 11, 0), (0, 13, 8)]), ('佣兵', [50, 45], [(14, 8), (0, 14)]), ('三墨', [15, 15, 15, 15], [(4, 6, 11), (6, 11, 4), (11, 4, 6), (4, 6, 11)]), ('大壮', [92], [(16, 0, 20)])]
EL = [('电鳗', [150], [(18, 12, 0, 18, 16)]), ('雕像', [130], [(0, 15, 17, 19, 21)])]
def fight(deck, hp, top, R, foe, rng):
    _, H, A = foe; H = list(H); H = [int(x) for x in H]; vul = [0]*len(H); weak = [0]*len(H); draw = deck[:]; rng.shuffle(draw); disc = []; hold = 0; edge = 0; trace = 0; saved = 0; turn = 0
    while True:
        turn += 1
        if turn > 25: return 0, turn, 0
        hand = []
        def pull(n):
            for _ in range(n):
                if len(hand) + hold >= 10: return
                if not draw:
                    if not disc: return
                    draw.extend(disc); disc.clear(); rng.shuffle(draw)
                hand.append(draw.pop())
        pull(5); en = 3; blk = 0; st = 0
        inc = [A[i][(turn-1) % len(A[i])] for i in range(len(H))]
        def threat(H, w): return sum((int(inc[i]*.75) if w[i] else inc[i]) for i in range(len(H)) if H[i] > 0)
        def apply(s, k):
            en, H, vul, weak, blk, trace, hp, edge, st, hold, drew = s; H = list(H); vul = list(vul); weak = list(weak); en -= k['c']; l = k.get('l', 0); hp -= l; trace += l; en += k.get('e', 0)
            if 'd' in k:
                live = [i for i in range(len(H)) if H[i] > 0]
                if live:
                    t = min(live, key=lambda i: (-(inc[i] > 0), H[i])); ts = live if k.get('a') else [t]
                    for _ in range(k.get('h', 1)):
                        for i in ts:
                            if H[i] <= 0: continue
                            H[i] -= int((k['d'] + edge + st) * (1.5 if vul[i] else 1)); g = min(trace, k.get('s', 0) + R['each']); trace -= g; hp += g
                    edge = 0
                    for i in ts: vul[i] += k.get('v', 0); weak[i] += k.get('w', 0)
            elif k.get('v') or k.get('w'):
                live = [i for i in range(len(H)) if H[i] > 0]
                if live: t = min(live, key=lambda i: (-(inc[i] > 0), H[i])); vul[t] += k.get('v', 0); weak[t] += k.get('w', 0)
            blk += k.get('b', 0); edge += k.get('g', 0); st += k.get('m', 0); hold += k.get('k', 0); drew += k.get('r', 0) + (.5 if k.get('z') else 0)
            return en, tuple(H), tuple(vul), tuple(weak), blk, trace, hp, edge, st, hold, drew
        def val(s):
            en, H2, v, w, b, tr, h, e, _, ho, dr = s; alive = [x for x in H2 if x > 0]
            if not alive: return 1000 + h + min(tr, R['end'][1])
            t = threat(H2, w); b += ho * R['kb']; loss = max(0, t - b); left = h - loss
            if left <= 0: return -1000 + left
            fr = 1.6 if left < 25 else 1.25
            return -sum(alive) - 7*len(alive) + fr*(h - loss) + loss*.35*R["rally"] + tr*R['keep']*.5 + 5*sum(min(x, 2) for x, q in zip(v, H2) if q > 0) + min(e, 9)*.6 + ho*7 + dr*4
        s = (en, tuple(H), tuple(vul), tuple(weak), 0, trace, hp, edge, 0, hold, 0)
        while True:
            memo = {}
            def best(s, h):
                key = (s, h)
                if key in memo: return memo[key]
                r = (val(s), None)
                if len(memo) < 500 and any(x > 0 for x in s[1]):
                    for i, c in enumerate(h):
                        if i and h[i-1] == c or CARD[c]['c'] > s[0] or s[6] <= CARD[c].get('l', 0): continue
                        q = best(apply(s, CARD[c]), h[:i] + h[i+1:])[0]
                        if q > r[0]: r = (q, c)
                memo[key] = r; return r
            c = best(s, tuple(sorted(hand)))[1]
            if c is None: break
            k = CARD[c]; hand.remove(c); s = apply(s, k); s = s[:-1] + (0,); hold = s[9]
            if not k.get('x'): disc.append(c)
            if k.get('z') and k['c'] == 0 and not hand: continue   # 善后：没消耗到牌就不抽
            if k.get('z') and hand: hand.remove(min(hand, key=lambda c: (c not in ('打击', '防御'), CARD[c].get('d', 0) + CARD[c].get('b', 0))))
            pull(k.get('r', 0))
            if all(x <= 0 for x in s[1]): break
        en, H, vul, weak, blk, trace, hp, edge, st, hold, _ = s; H = list(H); vul = list(vul); weak = list(weak)
        for _ in range(hold):
            live = [i for i in range(len(H)) if H[i] > 0]
            if live: H[rng.choice(live)] -= 2
        blk += hold * R['kb']
        if all(x <= 0 for x in H): return min(top, hp + R['end'][0] + min(trace, R['end'][1])), turn, 0
        disc += hand
        if trace and R['chain'] and not saved: saved = 1; hp += min(trace, R['chain'])
        trace = int(trace * R['keep'])
        loss = max(0, threat(H, weak) - blk); hp -= loss
        trace += int(loss * R["rally"])
        if hp <= 0: return 0, turn, 1
        vul = [max(0, x-1) for x in vul]; weak = [max(0, x-1) for x in weak]
CARD = {}; SOFT = .85
def run(a):
    name, seed = a; D, top, R = RULE[name]; rng = random.Random(seed); CARD.clear(); CARD.update(dict(D['基'])); CARD.update(D['普']); deck = [n for n, _ in D['基']]; hp = int(top*.8); log = []
    for i in range(8):
        foe = rng.choice(F if i < 3 else EL if i == 6 else N)
        if i in (4, 6, 7): hp = min(top, hp + int(top*.3))  # 营火；敌人伤害统一打折，代替没算进来的药水、升级和遗物
        foe = foe[0], foe[1], [[int(x*SOFT) for x in a] for a in foe[2]]
        hp, t, _ = fight(deck, hp, top, R, foe, rng); log.append((hp, t))
        if hp <= 0: break
        three = rng.sample(sorted(D['普']), 3); nb = sum('b' in CARD[c] for c in deck) / len(deck)
        def worth(c): k = CARD[c]; return (k.get('d', 0)*k.get('h', 1)*(1.4 if k.get('a') else 1) + k.get('b', 0)*(1.6 if nb < .4 else .9) + 5*k.get('r', 0) + 5*k.get('k', 0) + 4*k.get('v', 0) + 3*k.get('w', 0) + 3*k.get('g', 0) + 1.5*k.get('s', 0)*k.get('h', 1) - k.get('l', 0)) / (k['c'] + .6)
        deck.append(max(three, key=worth))
    return log
if __name__ == '__main__':
    n = int(sys.argv[1]) if len(sys.argv) > 1 else 200
    with ProcessPoolExecutor(7) as ex:
        for name in RULE:
            L = list(ex.map(run, [(name, s) for s in range(n)], chunksize=5)); ok = [l for l in L if l[-1][0] > 0]
            print(f'{name}: 活过8场 {len(ok)/n:.0%}  结束时平均生命 {sum(l[-1][0] for l in ok)/max(1,len(ok)):.0f}  各场后存活', ' '.join(f'{sum(len(l)>i and l[i][0]>0 for l in L)/n:.0%}' for i in range(8)), ' 平均回合', ' '.join(f'{sum(l[i][1] for l in L if len(l)>i)/max(1,sum(len(l)>i for l in L)):.1f}' for i in range(8)), flush=True)
