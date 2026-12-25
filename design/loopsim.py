"""无限实际多容易。无敌人；只数'其余牌被消耗到能塞进手牌'的回合。贪心打法,偏乐观。
循环件: 引+(+1能,血1) 每滴+x2(抽2,血2) 浅尝+(1费,收5)。能自持 = 循环件外的剩余牌 <=6 张(手牌上限10)。"""
import random
rng=random.Random(7)
def fight(deck,maxt=10):
    draw=deck[:]; rng.shuffle(draw); disc=[]; exh=0
    LOOP={'引','滴','尝'}
    def d(n):
        nonlocal draw,disc
        for _ in range(n):
            if len(hand)>=10: return
            if not draw: draw,disc=disc,[]; rng.shuffle(draw)
            if not draw: return
            hand.append(draw.pop())
    def junk(): return next((c for c in ('打','防','填') if c in hand),None)
    for t in range(1,maxt+1):
        hand=[]; e=3; d(5); go=True
        while go:
            go=False
            if len([c for c in draw+disc+hand if c not in LOOP])<=6: return t
            for c in ('引','滴','善','清','整','妥','捞'):
                if c not in hand: continue
                cost={'引':-1,'滴':0,'善':0,'清':0}.get(c,1)
                if cost>e or (c in '善清整' and not junk()): continue
                hand.remove(c); e-=cost
                if c=='清':
                    k=0
                    while junk(): hand.remove(junk()); k+=1
                    d(k)                      # 自带消耗
                else:
                    if c=='滴': d(2)
                    if c=='善': hand.remove(junk()); d(1)
                    if c=='整':
                        for _ in range(3):
                            if junk(): hand.remove(junk())
                    if c=='妥':
                        j=next((x for x in ('打','防','填') if x in disc),None)
                        if j: disc.remove(j)
                    if c=='捞':
                        for x in draw[-5:]:
                            if x in('打','防','填'): draw.remove(x)
                        d(1)
                    disc.append(c)
                go=True; break
        disc+=hand
    return 99
core=['引','滴','滴','尝']
for name,ex,n in (('24张,2件消耗牌',['善','妥'],24),('24张,4件',['善','善','妥','整'],24),('24张,6件',['善','善','妥','整','捞','清'],24),('16张,4件',['善','善','妥','整'],16)):
    base=core+ex; deck=base+(['打']*4+['防']*4+['填']*20)[:n-len(base)]
    r=[fight(deck) for _ in range(5000)]
    print(name,{f'第{k}回合内':f'{sum(x<=k for x in r)/50:.0f}%' for k in (3,4,5,6,8)})
