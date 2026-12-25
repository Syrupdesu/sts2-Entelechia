"""起始牌组 + 2~5 张过渡牌，能不能打过第一层的精英和首领。
每个牌包各打一批，比活下来的比例和掉血；敌人数值取自进阶 10，行动做了简化，没有药水、升级、遗物。用法: package.py [每组局数]"""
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
for a in []:   # 名字:键=值,... 试别的规则
    n, kv = a.split(':'); b = dict(RULE['隐德来希新版'][2]); b.update({k: eval(v) for k, v in (i.split('=') for i in kv.split('/'))}); RULE[n] = (NEW, 72, b)
# 敌人: 名, [生命...], 每回合总攻击 (每只的伤害序列)
F = [('软泥怪', [28, 28], [(5, 9), (9, 0)]), ('毛虫', [58], [(6, 0, 11)]), ('甲虫', [41], [(0, 8, 14)]), ('啃咬兽', [46], [(13, 7, 0)]), ('海朋克', [48], [(13, 8, 0)]), ('蛞蝓', [28, 28], [(6, 9, 0), (9, 0, 6)])]
N = [('蛤蜊', [58, 48], [(11, 11, 0), (0, 13, 8)]), ('佣兵', [50, 45], [(14, 8), (0, 14)]), ('三墨', [15, 15, 15, 15], [(4, 6, 11), (6, 11, 4), (11, 4, 6), (4, 6, 11)]), ('大壮', [92], [(16, 0, 20)])]
EL = [('电鳗', [150], [(18, 12, 0, 18, 16)]), ('雕像', [130], [(0, 15, 17, 19, 21)])]
PLAY = dict(c=0, d=4, candle=1)
def junk(h): return min(h, key=lambda c: (c != '打击', c != '防御', CARD[c].get('d', 0) + CARD[c].get('b', 0)))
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
        pull(5); en = 3; blk = 0; st = 0; ex = 0
        inc = [A[i][(turn-1) % len(A[i])] for i in range(len(H))]
        def threat(H, w): return sum((int(inc[i]*.75) if w[i] else inc[i]) for i in range(len(H)) if H[i] > 0)
        def apply(s, k):
            en, H, vul, weak, blk, trace, hp, edge, st, hold, drew, ex = s; H = list(H); vul = list(vul); weak = list(weak); en -= k['c']; l = k.get('l', 0); hp -= l; trace += l; en += k.get('e', 0)
            if 'd' in k:
                live = [i for i in range(len(H)) if H[i] > 0]
                if live:
                    t = min(live, key=lambda i: (-(inc[i] > 0), H[i])); ts = live if k.get('a') else [t]
                    for _ in range(k.get('h', 1) + (1 if k.get('ck') and hold else 0) + (1 if k.get('co') and ex >= 100 else 0)):
                        for i in ts:
                            if H[i] <= 0: continue
                            H[i] -= int((k['d'] + k.get('pk', 0)*hold + edge + st) * (1.5 if vul[i] else 1)); g = min(trace, k.get('s', 0) + R['each']); trace -= g; hp += g; blk += g if k.get('sb') else 0
                    edge = 0
                    for i in ts: vul[i] += k.get('v', 0); weak[i] += k.get('w', 0)
            elif k.get('v') or k.get('w'):
                live = [i for i in range(len(H)) if H[i] > 0]
                if live: t = min(live, key=lambda i: (-(inc[i] > 0), H[i])); vul[t] += k.get('v', 0); weak[t] += k.get('w', 0)
            def burn(n):
                got = 0
                for _ in range(n):
                    live = [i for i in range(len(H)) if H[i] > 0]
                    if not live: break
                    H[min(live, key=lambda i: H[i])] -= 2; got += R['kb']
                return got
            if k.get('ck') and hold == 0: hold += 1
            z = k.get('z', 0) if k.get('fuel') else 0
            if k.get('candle'): hold -= 1; ex += 1
            if k.get('fuel') == '烛':
                n = min(hold, k['z']) if k.get('zmax') else 1; hold -= n; ex += n; blk += burn(R['snuff']*n) + (n*k['bz'] if 'bz' in k else 0)
            elif k.get('fuel') == '废': ex += 1; blk += k.get('bz', 0); drew += -1.5 if k.get('good') else .6
            if k.get('x'): ex += 1
            if k.get('fa') and k.get('fuel'):
                live = [i for i in range(len(H)) if H[i] > 0]
                if (k['fuel'] == '烛' or k.get('was') == '攻') and live: H[min(live, key=lambda i: H[i])] -= k['fa']
                elif k['fuel'] != '烛': blk += k['fa']
            if 'd' in k: ex += 100
            blk += k.get('b', 0) + k.get('bx', 0)*(ex % 100) + k.get('bk', 0)*hold; edge += k.get('g', 0); st += k.get('m', 0); hold = min(8, hold + k.get('k', 0)); drew += k.get('r', 0)
            blk += burn(k.get('burn', 0)*hold)
            return en, tuple(H), tuple(vul), tuple(weak), blk, trace, hp, edge, st, hold, drew, ex
        def val(s):
            en, H2, v, w, b, tr, h, e, _, ho, dr, _x = s; alive = [x for x in H2 if x > 0]
            if not alive: return 1000 + h + min(tr, R['end'][1])
            t = threat(H2, w); b += ho * R['kb']; loss = max(0, t - b); left = h - loss
            if left <= 0: return -1000 + left
            fr = 1.6 if left < 25 else 1.25
            return -sum(alive) - 7*len(alive) + fr*(h - loss) + loss*.35*R["rally"] + tr*R['keep']*.5 + 5*sum(min(x, 2) for x, q in zip(v, H2) if q > 0) + min(e, 9)*.6 + min(ho, 6)*R['hv'] + dr*4
        s = (en, tuple(H), tuple(vul), tuple(weak), 0, trace, hp, edge, 0, hold, 0, 0)
        while True:
            memo = {}
            def best(s, h):
                key = (s, h)
                if key in memo: return memo[key]
                r = (val(s), None)
                if len(memo) < 260 and any(x > 0 for x in s[1]):
                    for i, c in enumerate(h):
                        if i and h[i-1] == c or CARD[c]['c'] > s[0] or s[6] <= CARD[c].get('l', 0): continue
                        rest = h[:i] + h[i+1:]
                        if CARD[c].get('z'): opts = ([dict(CARD[c], fuel='烛')] if s[9] else []) + ([dict(CARD[c], fuel='废')] if rest else [])
                        else: opts = [CARD[c]]
                        for o in opts:
                            rr = rest
                            if o.get('fuel') == '废': rr = list(rest); w = junk(rest); rr.remove(w); rr = tuple(rr); o['was'] = '攻' if 'd' in CARD[w] else '技'; o['good'] = w not in ('打击', '防御')
                            q = best(apply(s, o), rr)[0]
                            if q > r[0]: r = (q, (c, o.get('fuel')))
                    if s[9] > 0:
                        q = best(apply(s, PLAY), h)[0]
                        if q > r[0]: r = (q, ('心烛', None))
                memo[key] = r; return r
            c = best(s, tuple(sorted(hand)))[1]
            if c is None: break
            c, fuel = c
            if c == '心烛': s = apply(s, PLAY); s = s[:10] + (0, s[11]); continue
            k = dict(CARD[c], fuel=fuel); hand.remove(c)
            if fuel == '废': k['was'] = '攻' if 'd' in CARD[junk(hand)] else '技'
            s = apply(s, k); s = s[:10] + (0, s[11]); hold = s[9]
            if not k.get('x'): disc.append(c)
            if fuel == '废': hand.remove(junk(hand))
            pull(k.get('r', 0))
            if all(x <= 0 for x in s[1]): break
        en, H, vul, weak, blk, trace, hp, edge, st, hold, _, _ = s; H = list(H); vul = list(vul); weak = list(weak)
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
CARD = {}
# 精英与首领：生命和攻击循环（进阶 10）
FOE = [('多尼斯', [90], [(19, 12, 20, 15, 22, 18)]), ('聚落', [80], [(11, 16, 18, 15, 20, 24)]), ('电鳗', [150], [(18, 12, 0, 18, 16)]), ('仪兽', [262], [(0, 20, 22, 24, 0, 17, 19, 21, 0, 21, 23)]), ('灵鱼', [221], [(0, 8, 18, 0, 15, 8, 18)])]
v2 = NEW['普']; base2 = NEW['基']
v3 = dict(v2, 清扫=K(c=1, d=10, z=1), 善后=K(c=0, z=1, r=1, b=3), 点烛=K(c=1, k=2, burn=1), 烛剪=K(c=1, d=7, ck=1), 烛影=K(c=1, b=6, k=1), 安置=K(c=1, b=7, bx=2, x=0), 整理=K(c=1, z=3, zmax=1, bz=5), 借火=K(c=1, d=7, pk=3))
v3.update(清扫=K(c=1, d=8, z=1, fa=5), 横扫=K(c=1, d=5, a=1, s=1, co=1), 浅尝=K(c=1, d=9, s=3, sb=1))
v2 = dict(v2, 整理=v3['整理'], 借火=v3['借火'])
R2 = dict(rally=.5, each=1, keep=.5, end=(0, 8), chain=0, kb=1, snuff=0, hv=6); R3 = dict(R2, snuff=2); RI = dict(rally=0, each=0, keep=0, end=(6, 0), chain=0, kb=0, snuff=0, hv=0)
P = {'只有起始牌': [], '烛2': ['点烛', '烛影'], '烛3': ['点烛', '烛影', '烛剪'], '烛4+告别': ['点烛', '烛影', '烛剪', '善后'], '烛5+告别': ['点烛', '烛影', '烛剪', '善后', '清扫'],
     '告别4': ['清扫', '善后', '安置', '一面'], '镰4': ['咽喉', '玫影', '收镰', '横扫'], '血4': ['浅尝', '血线', '血幕', '沉镰'], '烛告4': ['点烛', '烛影', '善后', '安置'], '镰血4': ['玫影', '收镰', '浅尝', '血线'], '告镰4': ['清扫', '横扫', '收镰', '安置'], '杂4': ['点烛', '收镰', '玫影', '安置'], '杂5': ['见红', '提裙', '烛剪', '善后', '沉镰']}
PI = {'铁甲起始': [], '铁甲2': ['耸肩', '双击'], '铁甲4': ['耸肩', '双击', '剑柄', '挑衅'], '铁甲5': ['耸肩', '余烬', '剑柄', '挑衅', '血墙']}
SET = [('铁甲', n, IRON['基'], IRON['普'], p, RI, 80) for n, p in PI.items()] + [(v, n, base2, t, p, R, 72) for n, p in P.items() for v, t, R in (('v2', v2, R2), ('v3', v3, R3))]
def one(a):
    i, f, seed = a; _, _, b, t, p, R, top = SET[i]; CARD.clear(); CARD.update(dict(b)); CARD.update(t); foe = FOE[f]; foe = foe[0], foe[1], [[int(x*.85) for x in q] for q in foe[2]]
    start = int(top*(.8 if f < 3 else .9)); h, t, _ = fight([n for n, _ in b] + p, start, top, R, foe, random.Random(seed)); return i, f, start - h, h > 0, t
if __name__ == '__main__':
    n = int(sys.argv[1]) if len(sys.argv) > 1 else 40; res = {}
    with ProcessPoolExecutor(7) as ex:
        for i, f, l, ok, t in ex.map(one, [(i, f, s) for i in range(len(SET)) for f in range(len(FOE)) for s in range(n)], chunksize=4): res.setdefault((i, f), []).append((l, ok, t))
    print('牌包 | 每格: 存活% 平均掉血 回合 |', ' '.join(f[0] for f in FOE))
    for i, q in enumerate(SET):
        g = [res[i, f] for f in range(len(FOE))]; print(q[0], q[1].ljust(8, '　'), ' | '.join(f'{sum(o for _, o, _ in x)/len(x):4.0%} {sum(l for l, _, _ in x)/len(x):3.0f} {sum(t for *_, t in x)/len(x):4.1f}' for x in g))
