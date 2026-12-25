"""穷举小牌组，找“本回合无限”。牌组已洗净（只剩这几张），抽牌按最有利的结果算，偏乐观。
状态 = 手牌/抽牌堆/弃牌堆/能量/血痕/心烛；能回到同一状态且途中造成过伤害，就是不亏血的无限。
以血为引只有初始 1 张，所以牌组里至多 1 张。“赊血”因为参与 4 张无限，已改为消耗，不在表里。
用法: loops.py 最大张数 敌人数 回旋层数 [pay]"""
import sys
from itertools import combinations_with_replacement as cwr, combinations
from collections import Counter
# 牌: 费, 流血, 每段萃血, 段数, 群攻, 抽, 得能, 得烛, 特殊。全部取升级后
C = {'引': (0,1,0,0,0,0,1,0,''), '检': (1,0,0,0,0,4,0,0,'top'), '捞': (1,0,0,0,0,2,0,0,''), '裙': (1,0,0,0,0,1,0,0,''),
     '追': (1,0,2,1,0,1,0,0,''), '漏': (2,0,99,1,0,0,0,0,''), '尝': (1,0,5,1,0,0,0,0,''), '线': (0,2,1,1,0,0,0,0,''), '影': (1,0,2,2,0,0,0,0,''), '扫': (1,0,2,2,1,0,0,0,''),
     '善': (0,0,0,0,0,1,0,0,'ex'), '点': (1,0,0,0,0,0,0,3,''), '剪': (1,0,1,1,0,0,0,1,'')}
DRAW = {'检', '捞', '裙', '追', '善'}
EMAX, TMAX, KMAX = 5, 24, 4
def subs(cards, n):
    if n >= len(cards): return [cards]
    return set(combinations(cards, n))
def minus(a, b):
    c = Counter(a); c.subtract(b); return tuple(sorted(c.elements()))
def draw(hand, dr, di, n, room):
    n = min(n, room)
    if n <= len(dr): return [(tuple(sorted(hand + s)), minus(dr, s), di) for s in subs(dr, n)]
    hand = hand + dr; n -= len(dr)
    return [(tuple(sorted(hand + s)), minus(di, s), ()) for s in subs(di, n)]
def moves(s, foes, whirl, pay):
    hand, dr, di, e, t, k = s
    if k: yield (hand, dr, di, e, max(0, t - 1), k - 1), 1          # 打出心烛
    for c in set(hand):
        cost, bleed, si, hits, aoe, n, en, kn, sp = C[c]
        if sp == 'ex' and not k: continue              # 只拿心烛当燃料，否则牌组越打越少
        if pay: bleed += cost * 3; cost = 0
        if cost > e: continue
        h = minus(hand, (c,)); T = t + bleed
        if hits >= 2: hits += whirl
        if c == '剪' and k: hits, kn = 2, 0             # 手里有心烛就再命中一次，不再给心烛
        T = max(0, T - si * hits * (foes if aoe else 1))
        if T > TMAX: continue
        K = min(KMAX, k + kn) - (sp == 'ex'); E = min(EMAX, e - cost + en)
        for h2, d2, i2 in draw(h, dr, di, n, 10 - len(h) - K) if n else [(h, dr, di)]:
            i3 = tuple(sorted(i2 + (c,)))
            if sp == 'top':
                for x in set(h2): yield (minus(h2, (x,)), tuple(sorted(d2 + (x,))), i3, E, T, K), hits > 0
                if not h2: yield (h2, d2, i3, E, T, K), hits > 0 or c in '善点'
            else: yield (h2, d2, i3, E, T, K), hits > 0 or c in '善点'
def infinite(deck, foes, whirl, pay):
    start = (tuple(sorted(deck)), (), (), 3, 0, 0); idx = {start: 0}; states = [start]; g = []
    for s in states:                                    # 迭代时追加：广度优先
        out = []
        for n, d in moves(s, foes, whirl, pay):
            if n not in idx: idx[n] = len(states); states.append(n)
            out.append((idx[n], d))
        g.append(out)
    # 迭代版 Tarjan：强连通分量内有伤害边即无限
    n = len(g); low = [0]*n; num = [0]*n; comp = [-1]*n; st = []; cnt = 0; cc = 0
    for r in range(n):
        if num[r]: continue
        work = [(r, 0)]
        while work:
            v, i = work.pop()
            if not num[v]: cnt += 1; num[v] = low[v] = cnt; st.append(v)
            for j in range(i, len(g[v])):
                w = g[v][j][0]
                if not num[w]: work += [(v, j), (w, 0)]; break
                if comp[w] < 0: low[v] = min(low[v], low[w])
            else:
                if low[v] == num[v]:
                    while True:
                        w = st.pop(); comp[w] = cc
                        if w == v: break
                    cc += 1
                continue
    return any(d and comp[v] == comp[w] for v in range(n) for w, d in g[v])
if __name__ == '__main__':
    top, pay = int(sys.argv[1]), 'pay' in sys.argv
    foes, whirl = int(sys.argv[2]), int(sys.argv[3])
    found = []
    for size in range(2, top + 1):
        for deck in cwr(C, size):
            if deck.count('引') > 1 or not DRAW & set(deck) or max(Counter(deck).values()) > 3: continue
            if any(not Counter(f) - Counter(deck) for f in found): continue
            if infinite(deck, foes, whirl, pay): found.append(deck)
    print(f'敌人{foes} 回旋{whirl} 以血代酬{pay}: {len(found)} 种最小组合', ' '.join(''.join(f) for f in found[:25]), flush=True)
