"""卡表统计、成形率粗估、无限组合搜索。没有敌人，只看相对高低。"""
import os,random,itertools,collections as K
H=os.path.dirname(os.path.abspath(__file__))
R=[l.rstrip('\n').split('|') for l in open(H+'/cards.txt')]
assert all(len(r)==7 for r in R) and len({r[0] for r in R})==len(R)
print('总数',len(R))
for r in 'CUR':
    q=[x for x in R if x[1]==r]; print(r,len(q),dict(K.Counter(x[2] for x in q)),'费用',dict(sorted(K.Counter(x[3] for x in q).items())),'自身消耗',sum(('。消耗' in x[5]) for x in q))
print('流派',{g:(sum(x[4][0]==g for x in R),[sum(x[4][0]==g and x[1]==r for x in R) for r in 'CUR'],'终端',[x[0] for x in R if x[4]==g+'★']) for g in '镰烛别血通'})
rng=random.Random(5); by={r:[x for x in R if x[1]==r] for r in 'CUR'}
def seq(pity,a7=False):
    off=-.05; out=[]
    for i in range(22):
        el=i%4==3; c=[]
        while len(c)<3:
            rare=(.05 if a7 else .1) if el else (.0149 if a7 else .03); p=rare+(off if pity else 0); u=rng.random()
            r='R' if u<p else 'U' if u<p+(.4 if el else .37) else 'C'
            if pity: off=-.05 if r=='R' else min(.4,off+(.005 if a7 else .01))
            x=rng.choice(by[r])
            if x not in c: c.append(x)
        out.append(c)
    return out
T=20000
for name,args in (('准则口径(固定3%)',(0,)),('真实保底,进阶0',(1,)),('真实保底,进阶7+',(1,True))):
    for need in (4,5):
        ok=K.Counter()
        for _ in range(T):
            s=seq(*args); hit=0
            for g in '镰烛别':
                x=y=0
                for o in s:
                    e=any(c[4]==g+'★' for c in o); h=any(c[4]==g for c in o)
                    if e and not y: y=1
                    elif e or h: x+=1
                f=x>=need and y; ok[g]+=f; hit|=f
            ok['至少一个']+=hit
        print(name,f'{need}组件+1终端',{g:f'{v/T:.0%}' for g,v in ok.items()})
# 循环: (费用, 抽牌, 流血, 单敌萃血), 升级后, 不含自带消耗的牌。以血为引是初始牌,不在奖励池,至多 1 张。
L={'以血为引+':(0,0,1,0),'十分钟体检+':(1,3,0,0),'追血+':(1,1,0,2),'提裙致意+':(1,1,0,0),'浅尝+':(1,0,0,5),'滴血不漏+':(1,0,0,99),'萃取+':(1,0,0,4),'玫影+':(1,0,0,2),'血线+':(0,0,2,0)}
def loops(rate=None,n=7):
    for k in range(1,n+1):
        f=[]
        for c in itertools.combinations_with_replacement(L,k):
            if c.count('以血为引+')>1 or sum(L[x][1] for x in c)<k: continue
            cost=sum(L[x][0] for x in c); bleed=sum(L[x][2] for x in c)
            if rate: bleed+=cost*rate                       # 以血代酬: 费用全改成流血
            elif cost>c.count('以血为引+'): continue         # 以血为引给 1 点能量
            if sum(L[x][3] for x in c)>=bleed: f.append(c)
        if f: return k,f[:4]
    return f'{n} 张以内没有'
print('平时的无限(不亏血)',loops()); print('以血代酬+ 当回合',loops(3))
