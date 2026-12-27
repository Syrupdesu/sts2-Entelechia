"""一张关键牌 + 补齐抽牌，能不能轻易转成无限。旧版一一清点是考题：测不出它是问题牌，结论就不算数。
每局 8 回合；同一回合打出 60 张牌还活着就算无限。每局用多种打法各试一遍取最好的，偏乐观（高估无限）。
敌人不会死，每回合净打掉 3 点生命（算上防御）。用法: infinite.py [每组局数] [牌,牌]"""
import random, sys
from concurrent.futures import ProcessPoolExecutor
D = dict
# c费 l流血 e得能 r抽 h段 s额外萃血 x自带消耗 eat可消耗手牌 per每张给几能量 redraw抽等量 er消耗后抽 topeat看顶几张 leak收全部血痕 back放回顶 k心烛 fetch取回
C = {
 '打击': D(c=1, h=1, j=1), '防御': D(c=1, j=1), '灾': D(c=99, j=1), '过渡': D(c=1, h=1, j=1), '挡': D(c=1, j=1),
 '以血为引': D(c=0, l=2, e=1), '萃取': D(c=1, h=1, s=3), '烛': D(c=0, h=1, x=1),
 '每一滴血': D(c=0, l=3, r=2, x=1), '每一滴血+': D(c=0, l=3, r=2), '体检': D(c=1, r=3, back=1), '体检+': D(c=1, r=4, back=1), '提裙': D(c=1, r=1), '追血+': D(c=1, h=1, s=1, r=2), '赊血': D(c=1, r=3, x=1),
 '滴血不漏': D(c=2, h=1, leak=1), '血的馈赠': D(c=0, l=4, e=1), '血的馈赠+': D(c=0, l=4, e=2), '血线': D(c=0, l=2, h=1), '浅尝': D(c=1, h=1, s=3), '双镰+': D(c=1, h=4),
 '圆满实现': D(c=0, l=1, e=1, r=2, k=1, x=1, grow=4), '匆匆一面+': D(c=0, h=1, fetch=1), '重逢+': D(c=1, fetch=1),
 '旧清点': D(c=1, x=1, eat=10, redraw=1), '旧清点+': D(c=0, x=1, eat=10, redraw=1), '新清点': D(c=0, eat=2, per=1), '新清点+': D(c=0, eat=3, per=1),
 '打捞残骸': D(c=1, topeat=3, r=2, x=1), '打捞残骸+': D(c=0, topeat=3, r=2, x=1), '旧打捞': D(c=1, topeat=5, r=1), '旧打捞+': D(c=1, topeat=5, r=2), '善后': D(c=0, eat=1, er=1), '善后+': D(c=0, eat=1, er=1), '旧善后+': D(c=0, eat=1, er=2), '整理遗物': D(c=1, eat=3)}
def play(deck, seed, w):
    """w: 打法。各类牌的优先级随机扰动。返回第几回合无限，没有则 99"""
    rng = random.Random(seed); P = random.Random(w * 7919 + 1); jit = {k: P.uniform(-1.6, 1.6) if w else 0 for k in C}; keep = P.choice((0, 1, 2)) if w else 1; wait = P.randint(2, 7) if w else 3
    dr = list(deck); rng.shuffle(dr); di = []; ex = []; hp = 66; tr = 0; hand = []; grown = 0
    for t in range(1, 9):
        en = 3; n = 0
        def draw(k):
            for _ in range(k):
                if len(hand) >= 10: return
                if not dr:
                    if not di: return
                    dr.extend(di); di.clear(); rng.shuffle(dr)
                hand.append(dr.pop())
        draw(5)
        while n < 60:
            best = None; bv = 0; room = 10 - len(hand) + 1; pool = len(dr) + len(di); junk = [x for x in hand if C[x].get('j')]
            for x in set(hand):
                k = C[x]
                if k['c'] > en: continue
                l = k.get('l', 0) + (grown if 'grow' in k else 0)
                if l and hp - l < 12: continue
                v = 0
                if k.get('eat'): v = (9 if len(junk) >= (wait if k.get('redraw') else 1) else 0) if not k.get('per') or en < 6 else 0
                elif k.get('topeat'): v = 8 if pool else 0
                elif k.get('leak'): v = 7 if tr >= 6 else 2 if tr >= 3 else 0
                elif k.get('fetch'): v = 5 if any(C[y].get('r') or C[y].get('eat') for y in ex) else 3 if tr else 0
                elif k.get('r'): v = 6 if pool and room > 0 else 0
                elif k.get('e'): v = 5 if en < 3 else 0
                elif k.get('h'): v = (4 if tr else 1) - (3 if k['c'] and en <= keep and any(C[y].get('r') or C[y].get('leak') for y in hand if y != x) else 0)
                elif len(hand) >= 9 and k['c'] < 5: v = .5                       # 手牌快满，打掉没用的
                if v > 0: v += jit[x]
                if v > bv: best, bv = x, v
            if best is None: break
            k = C[best]; hand.remove(best); n += 1; en += k.get('e', 0) - k['c']; l = k.get('l', 0) + (grown if 'grow' in k else 0); hp -= l; tr += l; grown += k.get('grow', 0)
            (ex if k.get('x') else di if not k.get('r') else (hold := [])).append(best)
            def rec(a):
                nonlocal tr, hp
                a = min(a, tr); tr -= a; hp += a; return a
            if k.get('leak'): draw(rec(999) // 3)
            elif k.get('h'): rec(k['h'] * (1 + k.get('s', 0)))
            if k.get('eat'):
                g = junk[:k['eat']]
                for y in g: hand.remove(y); ex.append(y)
                en += k.get('per', 0) * len(g); draw(len(g) if k.get('redraw') else k.get('er', 0) if g else 0)
            if k.get('topeat'):
                if len(dr) < 1: dr.extend(di); di.clear(); rng.shuffle(dr)
                for y in [y for y in dr[-k['topeat']:] if C[y].get('j')]: dr.remove(y); ex.append(y)
            for _ in range(k.get('k', 0)):
                if len(hand) < 10: hand.append('烛')
            if k.get('fetch'):
                f = sorted((y for y in ex if not C[y].get('j') and not C[y].get('fetch')), key=lambda y: -(2 * bool(C[y].get('eat')) + C[y].get('r', 0)))
                if f and len(hand) < 10: ex.remove(f[0]); hand.append(f[0])
            draw(k.get('r', 0))
            if k.get('r') and not k.get('x'): di.append(best)                     # 抽完才进弃牌堆
            if k.get('back') and hand:
                y = next((y for y in hand if C[y].get('r')), hand[0]) if len(hand) < 4 else (junk or hand)[0]
                if y in hand: hand.remove(y); dr.append(y)
        if n >= 60: return t
        di += [y for y in hand if y != '烛']; hand[:] = [y for y in hand if y == '烛']
        hp -= 3; tr += 3; tr -= (tr + 2) // 3
        if hp <= 0: return 99
    return 99
BASE = ['打击'] * 3 + ['防御'] * 4 + ['以血为引', '萃取', '灾']
# 从配件齐全到随手能凑
PACK = {'齐全且升级': ['每一滴血+', '每一滴血+', '血的馈赠+', '体检+', '赊血', '双镰+', '滴血不漏'], '少一张滴血': ['每一滴血+', '血的馈赠+', '体检+', '赊血', '双镰+', '滴血不漏'],
        '没有滴血不漏': ['每一滴血+', '每一滴血+', '血的馈赠+', '体检+', '赊血', '双镰+'], '没有加费': ['每一滴血+', '每一滴血+', '体检+', '提裙', '追血+', '滴血不漏'], '带匆匆一面': ['每一滴血+', '每一滴血+', '血的馈赠+', '赊血', '双镰+', '滴血不漏', '匆匆一面+'], '都没升级': ['每一滴血', '每一滴血', '血的馈赠', '体检', '赊血', '滴血不漏']}
KEYS = sys.argv[2].split(',') if len(sys.argv) > 2 else ['旧清点+', '旧打捞', '旧打捞+', '新清点', '新清点+', '打捞残骸', '打捞残骸+', '旧善后+', '善后+', '整理遗物']
def group(a):
    key, pack, size, N = a; core = BASE + PACK[pack] + [key] * (key != '无'); assert len(core) <= size; deck = (core + ['过渡', '挡'] * 20)[:size]
    r = [min(play(deck, s, w) for w in range(14)) for s in range(N)]; return [sum(x <= k for x in r) / N for k in (3, 5)]
if __name__ == '__main__':
    N = int(sys.argv[1]) if len(sys.argv) > 1 else 200; J = [(k, p, z, N) for z in (20, 24) for k in ['无'] + KEYS for p in PACK]
    with ProcessPoolExecutor(4) as ex: R = dict(zip([j[:3] for j in J], ex.map(group, J)))
    for z in (20, 24):
        print(f'\n{z} 张牌：第 3 / 5 回合内无限的比例\n' + ' ' * 10 + '  '.join(PACK))
        for k in ['无'] + KEYS: print(f'{k:<9}', '   '.join('/'.join(f'{x:4.0%}' for x in R[k, p, z]) for p in PACK))
