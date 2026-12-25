import os
H=os.path.dirname(os.path.abspath(__file__)); R=[l.rstrip('\n').split('|') for l in open(H+'/cards.txt')]
G={'镰':'血镰','烛':'心烛','别':'告别','血':'鲜血','通':'通用'}; T={'攻':'攻击','技':'技能','能':'能力'}
o=[]
for r,n in (('C','普通'),('U','罕见'),('R','稀有')):
    q=[x for x in R if x[1]==r]; o+=[f'### {n}（{len(q)}）','','| 牌名 | 费用 | 类型 | 效果 | 升级 | 归属 |','|---|---|---|---|---|---|']
    o+=[f"| {a} | {c} | {T[t]} | {e} | {u} | {G[g[0]]}{' **终端**' if '★' in g else ''} |" for a,_,t,c,g,e,u in q]+['']
open(H+'/../DESIGN.md','w').write(open(H+'/head.md').read().replace('{{CARDS}}','\n'.join(o)))
